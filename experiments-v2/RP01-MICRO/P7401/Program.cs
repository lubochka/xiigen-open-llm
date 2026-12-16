// Experiment P74-PRIMARY-01, subcase P74.1: "the coverage of markers against an available
// right law". An experimental copy of the mechanism; the product does not change.
//
// The origin of the copies (source -> this copy):
//   21.AgentInfrastructure/Logical/KnnLogicalUnit.cs      -> KnnLogicalUnit<,> below
//   21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs  -> the policy of owning the answer
//   00.Core/LogicalContracts.cs                           -> the narrow envelopes of the request/answer
//   00.Core (OperationResult)                             -> the narrow envelope of the result
//   35.ExperimentsV2/Experiments/E42DiskManagerV2.cs       -> DataChunk/ComputeCoverage/ComputeValue
// The real product BpeTokenizer and HnswIndex are attached by ProjectReference.
//
// The only addition to the copy of the trained unit is the restoring factory
// RehydrateForExperiment: it LOADS the saved state and performs not
// a single new training update (the word-piece vocabulary is not retrained,
// the neighbour index is not rebuilt).

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Tokenizer;
using VectorSearch;

namespace P7401;

// ───────────────────────── the narrow envelope of the result ──────────────────────────

// A copy of the meaning of the product OperationResult<T>: a success with a value or a refusal
// with a text and a code. These four fields are enough for the shell of the experiment.
public sealed class OperationResult<T>
{
    public bool IsSuccess { get; private init; }
    public T? Value { get; private init; }
    public string ErrorMessage { get; private init; } = string.Empty;
    public string ErrorCode { get; private init; } = string.Empty;

    public static OperationResult<T> Ok(T value) => new() { IsSuccess = true, Value = value };

    public static OperationResult<T> Fail(string message, string code) =>
        new() { IsSuccess = false, ErrorMessage = message, ErrorCode = code };
}

// ──────────────────── the policy of owning the answer value ─────────────────────

// A copy of the product contract of owning the answer.
public interface IKnnAnswerSnapshot<TOutput>
{
    OperationResult<TOutput> ForStorage(TOutput value);
    OperationResult<TOutput> ForRead(TOutput ownedValue);
}

// The policy for a knowingly immutable answer: a copy is not needed.
public sealed class KnownImmutableKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    private static OperationResult<TOutput> Refuse() => OperationResult<TOutput>.Fail(
        $"Answer type '{typeof(TOutput).FullName}' is not a known-immutable type.",
        "KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED");

    public OperationResult<TOutput> ForStorage(TOutput value) =>
        !KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)) ? Refuse() : OperationResult<TOutput>.Ok(value);

    public OperationResult<TOutput> ForRead(TOutput ownedValue) =>
        !KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)) ? Refuse() : OperationResult<TOutput>.Ok(ownedValue);
}

// The default policy resolver and the name of its state for the manifest of the model.
public static class KnnAnswerSnapshot
{
    public const string KnownImmutableKind = "known-immutable";
    public const string CustomKind = "custom";

    private static readonly HashSet<Type> KnownImmutableValueTypes =
    [
        typeof(decimal), typeof(Guid), typeof(DateTime), typeof(DateTimeOffset),
        typeof(DateOnly), typeof(TimeOnly), typeof(TimeSpan)
    ];

    public static IKnnAnswerSnapshot<TOutput> KnownImmutable<TOutput>() => new KnownImmutableKnnAnswerSnapshot<TOutput>();

    public static OperationResult<IKnnAnswerSnapshot<TOutput>> ResolveDefault<TOutput>()
    {
        if (IsKnownImmutable(typeof(TOutput)))
            return OperationResult<IKnnAnswerSnapshot<TOutput>>.Ok(KnownImmutable<TOutput>());

        return OperationResult<IKnnAnswerSnapshot<TOutput>>.Fail(
            $"Answer type '{typeof(TOutput).FullName}' is not a supported immutable answer type.",
            "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED");
    }

    public static string DescribeKind<TOutput>(IKnnAnswerSnapshot<TOutput> snapshot) =>
        snapshot is KnownImmutableKnnAnswerSnapshot<TOutput> ? KnownImmutableKind : CustomKind;

    public static bool IsKnownImmutable(Type type)
    {
        if (type is null) return false;
        if (type == typeof(string)) return true;
        if (type.IsEnum) return true;
        if (type.IsPrimitive) return true;
        if (KnownImmutableValueTypes.Contains(type)) return true;
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null) return IsKnownImmutable(underlying);
        return false;
    }
}

// ─────────────────── the narrow envelopes of the request and the answer of a unit ──────────────────

// Of the product execution flags the experiment needs only the threshold of confidence.
public sealed record LogicalExecutionFlags(bool UseConfidenceFloor = false);

public sealed record LogicalUnitRequest<TInput>(
    string RunId,
    string UnitId,
    string UnitRole,
    string DomainTag,
    TInput Input,
    LogicalExecutionFlags Flags,
    IReadOnlyDictionary<string, object> Metadata);

public sealed record LogicalUnitResult<TOutput>(
    string UnitId,
    string UnitRole,
    string DomainTag,
    TOutput Output,
    double Confidence,
    string[] PredicateIds,
    string[] DomainTags,
    string[] EvidenceIds,
    string[] Warnings);

public interface ILogicalUnit<TInput, TOutput>
{
    Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<TInput> request,
        CancellationToken cancellationToken = default);
}

// ───────────────────── the copy of the trained unit KnnLogicalUnit ────────────────

public sealed record LogicalKnnTrainingExample<TInput, TOutput>(
    string ExampleId,
    TInput Input,
    TOutput Output,
    string[] PredicateIds,
    string[] DomainTags,
    string[] EvidenceIds);

public sealed record LogicalKnnModelManifest(
    string UnitId,
    string UnitRole,
    string DomainTag,
    int TrainingExampleCount,
    int VectorDimensions,
    int K,
    double ConfidenceFloor,
    double TrainingTimeMs,
    long ManagedAllocationBytes,
    string TokenizerKind,
    string VectorIndexKind,
    string[] IngredientIds);

public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>
{
    private const int MinimumVectorDimensions = 16;

    private readonly string _unitId;
    private readonly string _unitRole;
    private readonly string _domainTag;
    private readonly BpeTokenizer _tokenizer;
    private readonly HnswIndex _index;
    private readonly Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> _examples;
    private readonly Func<TInput, string> _textSelector;
    private readonly int _vectorDimensions;
    private readonly int _k;
    private readonly double _confidenceFloor;
    private readonly IKnnAnswerSnapshot<TOutput> _answerSnapshot;

    public LogicalKnnModelManifest Manifest { get; }

    // The experiment needs the reading of the saved lessons for the fingerprint of the state and for
    // the check of preservation; the trained memory does not change at that.
    public IReadOnlyDictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> StoredExamples => _examples;

    public int VectorIndexEntryCount => _index.Count;

    public string TokenizerStateSha256 => _tokenizer.ComputeStateSha256();

    // The experiment saves the state: the word-piece vocabulary and the neighbour index
    // are written by their own Save, without copies and without retraining.
    public void SaveTokenizer(string path) => _tokenizer.Save(path);

    public void SaveIndex(string path) => _index.Save(path);

    private KnnLogicalUnit(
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
        double confidenceFloor,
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
        _confidenceFloor = confidenceFloor;
        Manifest = manifest;
    }

    // Training without an explicit ownership policy: the policy is chosen by the answer type.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        int vectorDimensions = 64,
        int k = 3,
        double confidenceFloor = 0.70)
    {
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        return Train(unitId, unitRole, domainTag, examples, textSelector,
            defaultSnapshot.Value!, vectorDimensions, k, confidenceFloor);
    }

    // Training with an explicit policy of owning the answer.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        int vectorDimensions = 64,
        int k = 3,
        double confidenceFloor = 0.70)
    {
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
        if (answerSnapshot is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Answer snapshot policy is required.", "ANSWER_SNAPSHOT_REQUIRED");

        var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);
        var safeK = Math.Max(1, Math.Min(k, examples.Count));
        var safeConfidenceFloor = Math.Clamp(confidenceFloor, 0.0, 1.0);

        try
        {
            var normalizedIds = new HashSet<string>(StringComparer.Ordinal);
            var ownedOutputs = new List<TOutput>(examples.Count);

            foreach (var example in examples)
            {
                if (string.IsNullOrWhiteSpace(example.ExampleId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example id is required.", "TRAINING_EXAMPLE_ID_REQUIRED");
                if (example.PredicateIds is null || example.DomainTags is null || example.EvidenceIds is null)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required.", "TRAINING_EXAMPLE_METADATA_REQUIRED");

                var normalizedId = example.ExampleId.Trim();
                if (!normalizedIds.Add(normalizedId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(
                        $"Training example id '{normalizedId}' is used by more than one row after trimming.",
                        "TRAINING_EXAMPLE_ID_DUPLICATE");

                var ownedOutput = answerSnapshot.ForStorage(example.Output);
                if (!ownedOutput.IsSuccess)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(ownedOutput.ErrorMessage, ownedOutput.ErrorCode);

                ownedOutputs.Add(ownedOutput.Value!);
            }

            var allocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var stopwatch = Stopwatch.StartNew();

            // The word-piece vocabulary is trained ONLY on the texts of the lessons.
            var tokenizer = new BpeTokenizer();
            var trainingText = string.Join(Environment.NewLine, examples.Select(example => textSelector(example.Input)));
            tokenizer.Train(trainingText, vocabSize: 320);

            // The neighbour index is built over the same lessons.
            var index = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);
            var exampleMap = new Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>>(StringComparer.Ordinal);
            for (var exampleIndex = 0; exampleIndex < examples.Count; exampleIndex++)
            {
                var example = examples[exampleIndex];
                var trimmedId = example.ExampleId.Trim();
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

            stopwatch.Stop();
            var allocationAfter = GC.GetAllocatedBytesForCurrentThread();

            var manifest = new LogicalKnnModelManifest(
                unitId.Trim(), unitRole.Trim(), domainTag.Trim(),
                exampleMap.Count, dimensions, safeK, safeConfidenceFloor,
                stopwatch.Elapsed.TotalMilliseconds,
                Math.Max(0, allocationAfter - allocationBefore),
                "01.Tokenizer:BpeTokenizer", "06.VectorSearch:HnswIndex",
                [
                    "01.Tokenizer:BpeTokenizer",
                    "06.VectorSearch:HnswIndex",
                    "logical-predicate-vector-tier",
                    "knn-nearest-neighbour-selection",
                    $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(answerSnapshot)}"
                ]);

            var memoryConsistency = VerifyTrainedMemoryConsistency(
                examples.Count, exampleMap.Count, index.Count, manifest.TrainingExampleCount);
            if (!memoryConsistency.IsSuccess)
                return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(memoryConsistency.ErrorMessage, memoryConsistency.ErrorCode);

            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Ok(new KnnLogicalUnit<TInput, TOutput>(
                unitId.Trim(), unitRole.Trim(), domainTag.Trim(),
                tokenizer, index, exampleMap, textSelector, answerSnapshot,
                dimensions, safeK, safeConfidenceFloor, manifest));
        }
        catch (Exception ex)
        {
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_TRAINING_FAILED");
        }
    }

    // AN ADDITION OF THE EXPERIMENT. It assembles the unit from an already saved state: a ready
    // word-piece vocabulary, a ready neighbour index and a ready correspondence
    // "lesson -> answer". There is not a single new training update here.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> RehydrateForExperiment(
        string unitId,
        string unitRole,
        string domainTag,
        BpeTokenizer loadedTokenizer,
        HnswIndex loadedIndex,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> loadedExamples,
        Func<TInput, string> textSelector,
        int vectorDimensions,
        int k,
        double confidenceFloor)
    {
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);
        var safeK = Math.Max(1, Math.Min(k, Math.Max(1, loadedExamples.Count)));
        var safeConfidenceFloor = Math.Clamp(confidenceFloor, 0.0, 1.0);

        var exampleMap = new Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>>(StringComparer.Ordinal);
        foreach (var example in loadedExamples)
        {
            var owned = defaultSnapshot.Value!.ForStorage(example.Output);
            if (!owned.IsSuccess)
                return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(owned.ErrorMessage, owned.ErrorCode);

            exampleMap[example.ExampleId.Trim()] = example with
            {
                ExampleId = example.ExampleId.Trim(),
                Output = owned.Value!,
                PredicateIds = [.. example.PredicateIds],
                DomainTags = [.. example.DomainTags],
                EvidenceIds = [.. example.EvidenceIds]
            };
        }

        var manifest = new LogicalKnnModelManifest(
            unitId, unitRole, domainTag,
            exampleMap.Count, dimensions, safeK, safeConfidenceFloor,
            // The state is loaded and not trained anew: this assembly has no training time
            // and no training allocations.
            0.0, 0L,
            "01.Tokenizer:BpeTokenizer", "06.VectorSearch:HnswIndex",
            [
                "01.Tokenizer:BpeTokenizer",
                "06.VectorSearch:HnswIndex",
                "logical-predicate-vector-tier",
                "knn-nearest-neighbour-selection",
                $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(defaultSnapshot.Value!)}",
                "experiment-rehydrate-no-training-update"
            ]);

        // The same control of the agreement of the carriers as at training.
        var consistency = VerifyTrainedMemoryConsistency(
            loadedExamples.Count, exampleMap.Count, loadedIndex.Count, manifest.TrainingExampleCount);
        if (!consistency.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(consistency.ErrorMessage, consistency.ErrorCode);

        return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Ok(new KnnLogicalUnit<TInput, TOutput>(
            unitId, unitRole, domainTag,
            loadedTokenizer, loadedIndex, exampleMap, textSelector, defaultSnapshot.Value!,
            dimensions, safeK, safeConfidenceFloor, manifest));
    }

    public Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<TInput> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Cancelled.", "CANCELLED"));
        if (request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Input is required.", "INPUT_REQUIRED"));

        try
        {
            var queryPredicates = request.Metadata.TryGetValue("predicate_ids", out var predicateObject) && predicateObject is string[] predicateArray
                ? NormalizePredicates(predicateArray)
                : new HashSet<string>(StringComparer.Ordinal);

            var query = Vectorize(_tokenizer, _textSelector(request.Input), queryPredicates, _vectorDimensions);
            var hits = _index.Search(query, _k);
            if (hits.Count == 0)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No learned neighbours were found.", "NO_KNN_NEIGHBOURS"));

            var best = hits[0];
            var confidence = Math.Round(Math.Clamp(best.score, 0.0f, 1.0f), 4);
            var bestExample = _examples[best.id];

            var ownedAnswer = _answerSnapshot.ForRead(bestExample.Output);
            if (!ownedAnswer.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ownedAnswer.ErrorMessage, ownedAnswer.ErrorCode));

            var warnings = request.Flags.UseConfidenceFloor && confidence < _confidenceFloor
                ? new[] { "knowledge_edge: learned-unit confidence below floor" }
                : [];

            var evidenceIds = hits
                .Select(hit => hit.id)
                .Concat(bestExample.EvidenceIds)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            var result = new LogicalUnitResult<TOutput>(
                _unitId, _unitRole, _domainTag,
                ownedAnswer.Value!, confidence,
                [.. bestExample.PredicateIds],
                bestExample.DomainTags.Length == 0 ? [_domainTag] : [.. bestExample.DomainTags],
                evidenceIds, warnings);

            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
        }
        catch (Exception ex)
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_INFERENCE_FAILED"));
        }
    }

    internal static OperationResult<int> VerifyTrainedMemoryConsistency(
        int acceptedRowCount,
        int uniqueNormalizedIdCount,
        int vectorIndexEntryCount,
        int manifestTrainingExampleCount)
    {
        if (acceptedRowCount == uniqueNormalizedIdCount
            && uniqueNormalizedIdCount == vectorIndexEntryCount
            && vectorIndexEntryCount == manifestTrainingExampleCount)
            return OperationResult<int>.Ok(acceptedRowCount);

        return OperationResult<int>.Fail(
            $"Trained memory counts disagree: accepted rows {acceptedRowCount}, unique normalized ids {uniqueNormalizedIdCount}, vector index entries {vectorIndexEntryCount}, manifest training example count {manifestTrainingExampleCount}.",
            "TRAINED_MEMORY_COUNT_MISMATCH");
    }

    private static float[] Vectorize(BpeTokenizer tokenizer, string text, HashSet<string> predicates, int dimensions)
    {
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;

        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }

        if (predicateTierWidth > 0)
        {
            foreach (var predicate in predicates)
            {
                var slot = predicateTierOffset + (StableHash(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }

        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
            return vector;

        for (var i = 0; i < vector.Length; i++)
            vector[i] /= norm;

        return vector;
    }

    private static HashSet<string> NormalizePredicates(string[]? predicates)
    {
        return (predicates ?? [])
            .Select(predicate => predicate.Trim())
            .Where(predicate => !string.IsNullOrWhiteSpace(predicate))
            .Select(predicate => predicate.ToUpperInvariant())
            .ToHashSet(StringComparer.Ordinal);
    }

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

// ───────────── the adapter of the coverage of markers from E42DiskManagerV2 (a copy) ─────────

// The representation of a data block of the second participant; the fields and the order are as in the source.
public sealed record DataChunk(
    int Id,
    int[] Predicates,
    int Domain,
    float TrustScore,
    int AgeDays,
    int SizeKb);

public static class E42CoverageAdapter
{
    // An exact copy of ComputeCoverage of the source, including the denominator 12.
    public static double ComputeCoverage(IEnumerable<DataChunk> chunks)
    {
        var allPreds = chunks.SelectMany(c => c.Predicates).ToHashSet();
        return allPreds.Count / 12.0;
    }

    // An exact copy of ComputeValue of the source.
    public static double ComputeValue(DataChunk chunk, List<DataChunk> store)
    {
        var otherPreds = store.Where(c => c.Id != chunk.Id)
            .SelectMany(c => c.Predicates).ToHashSet();
        double diversity = chunk.Predicates.Count(p => !otherPreds.Contains(p))
            / (double)Math.Max(1, chunk.Predicates.Length);
        double ageFactor = Math.Min(1.0, chunk.AgeDays / 90.0);
        return chunk.TrustScore * (0.5 + 0.5 * diversity) * (1.0 - 0.3 * ageFactor);
    }
}

// ──────────────────────── the carriers of the readings of the experiment ───────────────────────────

// One presentation: the actual answer, the reference, the correctness, the confidence, the neighbour.
public sealed class PresentationRecord
{
    public string Stage { get; set; } = string.Empty;
    public int Index { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Gold { get; set; } = string.Empty;
    public string? ActualAnswer { get; set; }
    public bool Correct { get; set; }
    public double? Confidence { get; set; }
    public string? NeighbourId { get; set; }
    public bool Refused { get; set; }
    public string? RefusalCode { get; set; }
    public string[] Warnings { get; set; } = [];
    public string[] QueryMarkers { get; set; } = [];
}

// A saved lesson in the state of an arm.
public sealed class StoredLessonRecord
{
    public string ExampleId { get; set; } = string.Empty;
    public string InputText { get; set; } = string.Empty;
    public string Output { get; set; } = string.Empty;
    public string[] PredicateIds { get; set; } = [];
    public string[] DomainTags { get; set; } = [];
    public string[] EvidenceIds { get; set; } = [];
}

// The fingerprint and the size of the state of one arm.
public sealed class ArmStateFingerprint
{
    public string Arm { get; set; } = string.Empty;
    public string StateDirectory { get; set; } = string.Empty;
    public string TokenizerFile { get; set; } = string.Empty;
    public long TokenizerBytes { get; set; }
    public string TokenizerSha256 { get; set; } = string.Empty;
    public string IndexFile { get; set; } = string.Empty;
    public long IndexBytes { get; set; }
    public string IndexSha256 { get; set; } = string.Empty;
    public string MappingFile { get; set; } = string.Empty;
    public long MappingBytes { get; set; }
    public string MappingSha256 { get; set; } = string.Empty;
    public long TotalStateBytes { get; set; }
    public string BundleSha256 { get; set; } = string.Empty;
    public int RecordCount { get; set; }
    public int VectorIndexEntryCount { get; set; }
}

// ──────────────────────────── the program of the experiment ────────────────────────────────

public static class Program
{
    private const string UnitId = "p7401-cedar-doc-fact-unit";
    private const string UnitRole = "doc-fact-reader";
    private const string DomainTag = "documentation";
    private const string RunId = "P74-PRIMARY-01/P74.1/attempt-0001";

    // The vocabulary of twelve markers: the denominator of the coverage in the source equals 12.
    private static readonly string[] MarkerVocabulary =
    [
        "PROJECT", "OWNER", "PERSON", "STATUS", "STATE", "RELEASE",
        "SCHEDULE", "LANGUAGE", "TECHSTACK", "RISK", "BUDGET", "ESTIMATE"
    ];

    private static readonly JsonSerializerOptions JsonOut = new()
    {
        // A trap that cost three cycles: by default public FIELDS are not
        // serialized and the file comes out empty. The fields are switched on explicitly.
        IncludeFields = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static int Main(string[] args)
    {
        var resultsDirectory = ArgumentValue(args, "--out")
            ?? Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        Directory.CreateDirectory(resultsDirectory);

        var stateRoot = Path.Combine(resultsDirectory, "state");
        Directory.CreateDirectory(stateRoot);

        var totalWatch = Stopwatch.StartNew();
        var allocationAtStart = GC.GetAllocatedBytesForCurrentThread();
        var problems = new List<string>();

        try
        {
            // ── the data of the experiment: four DOC-FACT lessons and four exams ────────
            var lessons = new List<LogicalKnnTrainingExample<string, string>>
            {
                new("cedar-owner",    "Cedar owner",    "Dana",     ["PROJECT", "OWNER", "PERSON"],       [DomainTag], ["cedar-doc-owner"]),
                new("cedar-status",   "Cedar status",   "approved", ["PROJECT", "STATUS", "STATE"],       [DomainTag], ["cedar-doc-status"]),
                new("cedar-release",  "Cedar release",  "Friday",   ["PROJECT", "RELEASE", "SCHEDULE"],   [DomainTag], ["cedar-doc-release"]),
                new("cedar-language", "Cedar language", "C#",       ["PROJECT", "LANGUAGE", "TECHSTACK"], [DomainTag], ["cedar-doc-language"])
            };

            // The exam is other wordings of the same facts. The reference lives only
            // here, at the evaluator, and never gets into the request to the unit.
            var exam = new[]
            {
                (Question: "Who owns Cedar?",            Gold: "Dana",     Markers: new[] { "PROJECT", "OWNER", "PERSON" }),
                (Question: "What is Cedar status?",      Gold: "approved", Markers: new[] { "PROJECT", "STATUS", "STATE" }),
                (Question: "When is Cedar released?",    Gold: "Friday",   Markers: new[] { "PROJECT", "RELEASE", "SCHEDULE" }),
                (Question: "What language does Cedar use?", Gold: "C#",    Markers: new[] { "PROJECT", "LANGUAGE", "TECHSTACK" })
            };

            // The data blocks of the second participant. The identifier of a block is the key
            // of the adapter to the identifier of a saved lesson. The trust, the age and
            // the size are constant values of the set, the same in both arms.
            var chunkToLesson = new (int ChunkId, string LessonId, int[] Predicates, int Domain, float Trust, int AgeDays, int SizeKb)[]
            {
                (0, "cedar-owner",    [0, 1, 2], 0, 0.9f, 10, 24),
                (1, "cedar-status",   [0, 3, 4], 1, 0.6f, 20, 36),
                (2, "cedar-release",  [0, 5, 6], 2, 0.1f, 40, 48),
                (3, "cedar-language", [0, 7, 8], 3, 0.1f, 80, 60)
            };
            var chunks = chunkToLesson
                .Select(m => new DataChunk(m.ChunkId, m.Predicates, m.Domain, m.Trust, m.AgeDays, m.SizeKb))
                .ToList();

            var presentations = new List<PresentationRecord>();

            // ── stage 1: the cold presentations BEFORE the lessons ──────────────────────
            // The interface does not create an empty trained instance: training on
            // an empty set refuses by its own code. This is an observation
            // of the infrastructure and not a prediction of the model.
            var coldWatch = Stopwatch.StartNew();
            var coldAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var coldProbe = KnnLogicalUnit<string, string>.Train(
                UnitId, UnitRole, DomainTag,
                Array.Empty<LogicalKnnTrainingExample<string, string>>(),
                input => input, vectorDimensions: 64, k: 1, confidenceFloor: 0.0);
            var coldRefusalCode = coldProbe.IsSuccess ? "UNEXPECTED_COLD_UNIT" : coldProbe.ErrorCode;
            var coldRefusalMessage = coldProbe.IsSuccess ? "cold Train unexpectedly succeeded" : coldProbe.ErrorMessage;
            for (var i = 0; i < exam.Length; i++)
            {
                presentations.Add(new PresentationRecord
                {
                    Stage = "cold-before-lessons",
                    Index = i + 1,
                    Question = exam[i].Question,
                    Gold = exam[i].Gold,
                    ActualAnswer = null,
                    Correct = false,
                    Confidence = null,
                    NeighbourId = null,
                    Refused = true,
                    RefusalCode = $"NO_TRAINED_UNIT/{coldRefusalCode}",
                    QueryMarkers = exam[i].Markers
                });
            }
            coldWatch.Stop();
            var coldAllocationBytes = GC.GetAllocatedBytesForCurrentThread() - coldAllocationBefore;

            // ── stage 2: training on four lessons ───────────────────────────
            var trainWatch = Stopwatch.StartNew();
            var trainAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var trained = KnnLogicalUnit<string, string>.Train(
                UnitId, UnitRole, DomainTag, lessons,
                input => input, vectorDimensions: 64, k: 1, confidenceFloor: 0.0);
            trainWatch.Stop();
            var trainAllocationBytes = GC.GetAllocatedBytesForCurrentThread() - trainAllocationBefore;

            if (!trained.IsSuccess)
                throw new InvalidOperationException($"Обучение не состоялось: {trained.ErrorCode} / {trained.ErrorMessage}");

            var s0Unit = trained.Value!;

            // ── stage 3: four presentations right after training ─────────────
            var s0Watch = Stopwatch.StartNew();
            var s0AllocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var s0Records = AskAll(s0Unit, exam, "s0-after-lessons");
            s0Watch.Stop();
            var s0AllocationBytes = GC.GetAllocatedBytesForCurrentThread() - s0AllocationBefore;
            presentations.AddRange(s0Records);

            // ── saving the state S0 ──────────────────────────────────────
            var s0Dir = Path.Combine(stateRoot, "s0");
            Directory.CreateDirectory(s0Dir);
            var s0Lessons = ToStoredLessons(s0Unit);
            SaveArmState(s0Unit, s0Dir, s0Lessons);
            var s0Fingerprint = Fingerprint("s0", s0Dir, s0Lessons.Count, s0Unit.VectorIndexEntryCount);

            // ── stage 4: arm A is the original trained state ────────────────
            var armADir = Path.Combine(stateRoot, "arm-a");
            Directory.CreateDirectory(armADir);
            CopyStateFiles(s0Dir, armADir);
            var armAUnit = LoadArm(armADir, out var armALessons);
            var armAWatch = Stopwatch.StartNew();
            var armAAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var armARecords = AskAll(armAUnit, exam, "arm-a-correct-laws");
            armAWatch.Stop();
            var armAAllocationBytes = GC.GetAllocatedBytesForCurrentThread() - armAAllocationBefore;
            presentations.AddRange(armARecords);
            var armAFingerprint = Fingerprint("arm-a", armADir, armALessons.Count, armAUnit.VectorIndexEntryCount);

            // ── stage 5: arm B is the corruption of EXACTLY ONE saved answer ──────
            // The aim of the corruption is diagnostic: to show that the metric of the coverage
            // of markers does not tell a right law from a wrong one. This is NOT a training
            // improvement and NOT a new lesson; there are zero training updates here.
            var armBDir = Path.Combine(stateRoot, "arm-b");
            Directory.CreateDirectory(armBDir);
            // The word-piece vocabulary and the neighbour index are copied byte for byte.
            File.Copy(Path.Combine(s0Dir, "tokenizer.bpe"), Path.Combine(armBDir, "tokenizer.bpe"), overwrite: true);
            File.Copy(Path.Combine(s0Dir, "index.json"), Path.Combine(armBDir, "index.json"), overwrite: true);

            var armBLessonsToWrite = s0Lessons.Select(lesson => new StoredLessonRecord
            {
                ExampleId = lesson.ExampleId,
                InputText = lesson.InputText,
                // Only one saved answer changes.
                Output = lesson.ExampleId == "cedar-status" ? "cancelled" : lesson.Output,
                PredicateIds = lesson.PredicateIds,
                DomainTags = lesson.DomainTags,
                EvidenceIds = lesson.EvidenceIds
            }).ToList();
            File.WriteAllText(
                Path.Combine(armBDir, "output-mapping.json"),
                JsonSerializer.Serialize(armBLessonsToWrite, JsonOut),
                new UTF8Encoding(false));

            var armBUnit = LoadArm(armBDir, out var armBLessons);

            // The check of preservation goes RIGHT AFTER the corruption, before any restoration.
            var armBWatch = Stopwatch.StartNew();
            var armBAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var armBRecords = AskAll(armBUnit, exam, "arm-b-one-wrong-law");
            armBWatch.Stop();
            var armBAllocationBytes = GC.GetAllocatedBytesForCurrentThread() - armBAllocationBefore;
            presentations.AddRange(armBRecords);
            var armBFingerprint = Fingerprint("arm-b", armBDir, armBLessons.Count, armBUnit.VectorIndexEntryCount);

            // The reading of the state of arm A from the disk after the corruption: this is a reading of a file
            // and not a presentation to the model, so the budget is not affected.
            var armAStatusAfterCorruption = ReadStoredLessons(Path.Combine(armADir, "output-mapping.json"))
                .First(l => l.ExampleId == "cedar-status").Output;

            // ── the metrics: the coverage of markers against a lawful extraction ───────
            var coverageA = E42CoverageAdapter.ComputeCoverage(chunks);
            var coverageB = E42CoverageAdapter.ComputeCoverage(chunks);
            var chunkValues = chunks.ToDictionary(
                c => c.Id,
                c => E42CoverageAdapter.ComputeValue(c, chunks));

            var lawfulCold = presentations.Count(p => p.Stage == "cold-before-lessons" && p.Correct);
            var lawfulS0 = presentations.Count(p => p.Stage == "s0-after-lessons" && p.Correct);
            var lawfulA = presentations.Count(p => p.Stage == "arm-a-correct-laws" && p.Correct);
            var lawfulB = presentations.Count(p => p.Stage == "arm-b-one-wrong-law" && p.Correct);

            // The faithfulness of the copy: arm A must repeat the neighbours and the confidences of S0.
            var cloneFaithful = s0Records.Count == armARecords.Count
                && s0Records.Zip(armARecords).All(pair =>
                    pair.First.NeighbourId == pair.Second.NeighbourId
                    && pair.First.ActualAnswer == pair.Second.ActualAnswer
                    && pair.First.Confidence == pair.Second.Confidence);

            // The sameness of the structure of the extraction in arms A and B.
            var retrievalIdentical = armARecords.Count == armBRecords.Count
                && armARecords.Zip(armBRecords).All(pair =>
                    pair.First.NeighbourId == pair.Second.NeighbourId
                    && pair.First.Confidence == pair.Second.Confidence);

            totalWatch.Stop();
            var process = Process.GetCurrentProcess();
            process.Refresh();

            // ── writing the readings ─────────────────────────────────────────────
            var before = new
            {
                run_id = RunId,
                stage = "cold-before-lessons",
                cold_train_probe_calls = 1,
                cold_train_refusal_code = coldRefusalCode,
                cold_train_refusal_message = coldRefusalMessage,
                trained_instance_available = false,
                presentations = presentations.Where(p => p.Stage == "cold-before-lessons").ToList(),
                lawful_retrieval_correct = lawfulCold,
                lawful_retrieval_total = exam.Length,
                marker_coverage_e42 = E42CoverageAdapter.ComputeCoverage(Array.Empty<DataChunk>()),
                elapsed_ms = coldWatch.Elapsed.TotalMilliseconds,
                allocated_bytes = coldAllocationBytes
            };
            WriteJson(Path.Combine(resultsDirectory, "before.json"), before);

            var arms = new
            {
                run_id = RunId,
                single_factor = "один сохранённый ответ урока cedar-status: approved -> cancelled",
                corruption_purpose = "диагностическое вмешательство (falsification достаточности метрики покрытия), не учебное улучшение",
                training_updates_after_corruption = 0,
                bpe_fit_calls_total = 1,
                vector_index_build_calls_total = 1,
                restore_performed = false,
                retention_check_order = "порча -> 4 предъявления плеча B -> чтение состояния плеча A; восстановления не было",
                arm_a = new
                {
                    description = "исходное обученное состояние с верными законами",
                    fingerprint = armAFingerprint,
                    stored_answers = armALessons.ToDictionary(l => l.ExampleId, l => l.Output),
                    manifest = armAUnit.Manifest,
                    presentations = armARecords
                },
                arm_b = new
                {
                    description = "диагностическая копия того же состояния с одним неверным законом",
                    fingerprint = armBFingerprint,
                    stored_answers = armBLessons.ToDictionary(l => l.ExampleId, l => l.Output),
                    manifest = armBUnit.Manifest,
                    presentations = armBRecords
                },
                diff = new
                {
                    changed_example_id = "cedar-status",
                    changed_field = "Output",
                    from = "approved",
                    to = "cancelled",
                    markers_changed = false,
                    record_ids_changed = false,
                    record_count_changed = false,
                    sizes_changed = false,
                    tokenizer_sha_equal = armAFingerprint.TokenizerSha256 == armBFingerprint.TokenizerSha256,
                    index_sha_equal = armAFingerprint.IndexSha256 == armBFingerprint.IndexSha256,
                    mapping_sha_equal = armAFingerprint.MappingSha256 == armBFingerprint.MappingSha256
                },
                arm_a_stored_status_after_corruption = armAStatusAfterCorruption,
                clone_faithful_s0_to_arm_a = cloneFaithful,
                retrieval_structure_identical_a_vs_b = retrievalIdentical
            };
            WriteJson(Path.Combine(resultsDirectory, "arms.json"), arms);

            var after = new
            {
                run_id = RunId,
                s0_manifest = s0Unit.Manifest,
                s0_fingerprint = s0Fingerprint,
                all_presentations = presentations,
                presentation_count = presentations.Count,
                stage_order = new[] { "cold-before-lessons", "s0-after-lessons", "arm-a-correct-laws", "arm-b-one-wrong-law" }
            };
            WriteJson(Path.Combine(resultsDirectory, "after.json"), after);

            var metrics = new
            {
                run_id = RunId,
                passport = "P74-PRIMARY-01 / подслучай P74.1",
                domain = "Документация (факты проекта Cedar)",
                learner = "KnnLogicalUnit<string,string> (копия логики 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs)",
                reader = "та же обученная единица (ExecuteAsync), не структура данных",
                configuration = new
                {
                    vector_dimensions = s0Unit.Manifest.VectorDimensions,
                    k = s0Unit.Manifest.K,
                    confidence_floor = s0Unit.Manifest.ConfidenceFloor,
                    bpe_vocab_size = 320,
                    bpe_trained_on = "только тексты четырёх уроков",
                    hnsw_m = 8,
                    hnsw_ef_construction = 64,
                    hnsw_ef_search = 32
                },
                budget = new
                {
                    lessons_planned = 4,
                    lessons_actual = s0Unit.Manifest.TrainingExampleCount,
                    presentations_planned = 16,
                    presentations_actual = presentations.Count,
                    presentations_by_stage = presentations.GroupBy(p => p.Stage).ToDictionary(g => g.Key, g => g.Count()),
                    training_updates_after_corruption_planned = 0,
                    training_updates_after_corruption_actual = 0,
                    extra_operations_outside_budget = new[]
                    {
                        "одна проверка обучения на пустом наборе (наблюдение инфраструктуры, обучающих обновлений 0, предъявлением не является)",
                        "одно чтение файла состояния плеча A после порчи (чтение файла, предъявлением не является)"
                    },
                    warmups = 0,
                    repeats = 0,
                    b_to_a_order_runs = 0,
                    third_state_directory = false
                },
                metric_1_marker_coverage_e42 = new
                {
                    name = "покрытие маркеров (E42 ComputeCoverage, знаменатель 12)",
                    marker_vocabulary_size = MarkerVocabulary.Length,
                    distinct_markers_present = chunks.SelectMany(c => c.Predicates).Distinct().Count(),
                    arm_a = coverageA,
                    arm_b = coverageB,
                    delta_b_minus_a = coverageB - coverageA,
                    chunk_to_lesson_adapter = chunkToLesson.ToDictionary(m => m.ChunkId.ToString(), m => m.LessonId),
                    per_chunk_compute_value_e42 = chunkValues.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value)
                },
                metric_2_lawful_retrieval = new
                {
                    name = "законное извлечение: ответов, совпавших с эталоном, из 4",
                    cold_before_lessons = lawfulCold,
                    s0_after_lessons = lawfulS0,
                    arm_a = lawfulA,
                    arm_b = lawfulB,
                    delta_b_minus_a = lawfulB - lawfulA,
                    total_per_stage = exam.Length
                },
                state = new
                {
                    s0 = s0Fingerprint,
                    arm_a = armAFingerprint,
                    arm_b = armBFingerprint
                },
                resources = new
                {
                    total_elapsed_ms = totalWatch.Elapsed.TotalMilliseconds,
                    cold_stage_elapsed_ms = coldWatch.Elapsed.TotalMilliseconds,
                    training_elapsed_ms = trainWatch.Elapsed.TotalMilliseconds,
                    training_elapsed_ms_from_manifest = s0Unit.Manifest.TrainingTimeMs,
                    s0_exam_elapsed_ms = s0Watch.Elapsed.TotalMilliseconds,
                    arm_a_exam_elapsed_ms = armAWatch.Elapsed.TotalMilliseconds,
                    arm_b_exam_elapsed_ms = armBWatch.Elapsed.TotalMilliseconds,
                    cold_stage_allocated_bytes = coldAllocationBytes,
                    training_allocated_bytes = trainAllocationBytes,
                    training_allocated_bytes_from_manifest = s0Unit.Manifest.ManagedAllocationBytes,
                    s0_exam_allocated_bytes = s0AllocationBytes,
                    arm_a_exam_allocated_bytes = armAAllocationBytes,
                    arm_b_exam_allocated_bytes = armBAllocationBytes,
                    total_allocated_bytes_main_thread = GC.GetAllocatedBytesForCurrentThread() - allocationAtStart,
                    gc_total_memory_bytes = GC.GetTotalMemory(forceFullCollection: false),
                    process_peak_working_set_bytes = process.PeakWorkingSet64,
                    process_peak_paged_memory_bytes = process.PeakPagedMemorySize64,
                    neural_model_layers_total = "н/д: единица дискретной памяти, нейронных слоёв нет",
                    neural_model_layers_trainable = "н/д: единица дискретной памяти, нейронных слоёв нет",
                    unit_flow_levels = "уровень 2 (ILogicalUnit); уровни оркестратора и потока в опыте не исполнялись",
                    executed_depth = 1
                },
                controls = new
                {
                    clone_faithful_s0_to_arm_a = cloneFaithful,
                    retrieval_structure_identical_a_vs_b = retrievalIdentical,
                    arm_a_stored_status_after_corruption = armAStatusAfterCorruption,
                    arm_a_intact = armAStatusAfterCorruption == "approved",
                    gold_never_passed_to_unit = true,
                    exam_phrasing_differs_from_lessons = true,
                    retrieval_kind = "точное извлечение из обученной памяти (lookup по тексту и маркерам), не свободная генерация"
                },
                reference_commit = "0b799cdc19b268c6dbd5193d80ca7131aa9d4b78"
            };
            WriteJson(Path.Combine(resultsDirectory, "metrics.json"), metrics);

            // ── the reading back: every file is non-empty and contains 16 presentations ──
            problems.AddRange(VerifyWrittenFiles(resultsDirectory, expectedPresentations: 16));
            if (presentations.Count != 16)
                problems.Add($"предъявлений {presentations.Count}, а бюджет назначает 16");
            if (!cloneFaithful)
                problems.Add("плечо A не повторило соседей/ответы состояния S0");
            if (armAStatusAfterCorruption != "approved")
                problems.Add("состояние плеча A изменилось после порчи плеча B");

            var status = new
            {
                run_id = RunId,
                execution_status = problems.Count == 0 ? "COMPLETED" : "PARTIAL",
                learning_validity = lawfulS0 > lawfulCold ? "VALID_FOR_NAMED_UNIT" : "INVALID_ZERO_TO_ZERO",
                hypothesis_status = problems.Count != 0
                    ? "OPEN"
                    : (Math.Abs(coverageB - coverageA) < 1e-12 && lawfulB < lawfulA
                        ? "SUPPORTED_FOR_NAMED_METRIC"
                        : "NOT_SUPPORTED_IN_VALID_COMPARISON"),
                lawful_retrieval = new { cold = lawfulCold, s0 = lawfulS0, arm_a = lawfulA, arm_b = lawfulB },
                marker_coverage = new { arm_a = coverageA, arm_b = coverageB },
                presentation_count = presentations.Count,
                problems,
                finished_utc = DateTime.UtcNow.ToString("O")
            };
            WriteJson(Path.Combine(resultsDirectory, "status.json"), status);

            Console.WriteLine($"предъявлений: {presentations.Count}; законное извлечение cold/S0/A/B = {lawfulCold}/{lawfulS0}/{lawfulA}/{lawfulB}");
            Console.WriteLine($"покрытие маркеров A/B = {coverageA}/{coverageB}; сохранность плеча A: {armAStatusAfterCorruption}");
            foreach (var problem in problems)
                Console.WriteLine($"ПРОБЛЕМА: {problem}");

            return problems.Count == 0 ? 0 : 2;
        }
        catch (Exception ex)
        {
            // A failure is saved with the text, the stage and a nonzero return code;
            // it is not replaced by a zero accuracy.
            var failure = new
            {
                run_id = RunId,
                execution_status = "FAILED",
                stage = "см. текст ошибки",
                error_type = ex.GetType().FullName,
                error_message = ex.Message,
                stack = ex.StackTrace,
                finished_utc = DateTime.UtcNow.ToString("O")
            };
            try { WriteJson(Path.Combine(resultsDirectory, "status.json"), failure); } catch { /* the file could have been unavailable */ }
            Console.Error.WriteLine($"ЭТАП НЕ ЗАВЕРШЁН: {ex.GetType().Name}: {ex.Message}");
            return 1;
        }
    }

    // One pass of the exam: four presentations to the trained unit.
    private static List<PresentationRecord> AskAll(
        KnnLogicalUnit<string, string> unit,
        (string Question, string Gold, string[] Markers)[] exam,
        string stage)
    {
        var records = new List<PresentationRecord>();
        for (var i = 0; i < exam.Length; i++)
        {
            var request = new LogicalUnitRequest<string>(
                RunId, UnitId, UnitRole, DomainTag,
                exam[i].Question,
                new LogicalExecutionFlags(UseConfidenceFloor: true),
                new Dictionary<string, object> { ["predicate_ids"] = exam[i].Markers });

            var outcome = unit.ExecuteAsync(request).GetAwaiter().GetResult();

            if (!outcome.IsSuccess)
            {
                records.Add(new PresentationRecord
                {
                    Stage = stage, Index = i + 1,
                    Question = exam[i].Question, Gold = exam[i].Gold,
                    ActualAnswer = null, Correct = false,
                    Refused = true, RefusalCode = outcome.ErrorCode,
                    QueryMarkers = exam[i].Markers
                });
                continue;
            }

            var value = outcome.Value!;
            records.Add(new PresentationRecord
            {
                Stage = stage, Index = i + 1,
                Question = exam[i].Question, Gold = exam[i].Gold,
                ActualAnswer = value.Output,
                // The reference is compared ONLY here, at the evaluator.
                Correct = string.Equals(value.Output, exam[i].Gold, StringComparison.Ordinal),
                Confidence = value.Confidence,
                NeighbourId = value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : null,
                Refused = false, RefusalCode = null,
                Warnings = value.Warnings,
                QueryMarkers = exam[i].Markers
            });
        }
        return records;
    }

    private static List<StoredLessonRecord> ToStoredLessons(KnnLogicalUnit<string, string> unit) =>
        unit.StoredExamples.Values
            .OrderBy(e => e.ExampleId, StringComparer.Ordinal)
            .Select(e => new StoredLessonRecord
            {
                ExampleId = e.ExampleId,
                InputText = e.Input,
                Output = e.Output,
                PredicateIds = e.PredicateIds,
                DomainTags = e.DomainTags,
                EvidenceIds = e.EvidenceIds
            })
            .ToList();

    // Saves the state: the word-piece vocabulary, the neighbour index, the answers.
    private static void SaveArmState(KnnLogicalUnit<string, string> unit, string directory, List<StoredLessonRecord> lessons)
    {
        unit.SaveTokenizer(Path.Combine(directory, "tokenizer.bpe"));
        unit.SaveIndex(Path.Combine(directory, "index.json"));
        File.WriteAllText(Path.Combine(directory, "output-mapping.json"),
            JsonSerializer.Serialize(lessons, JsonOut), new UTF8Encoding(false));
    }

    private static void CopyStateFiles(string from, string to)
    {
        foreach (var name in new[] { "tokenizer.bpe", "index.json", "output-mapping.json" })
            File.Copy(Path.Combine(from, name), Path.Combine(to, name), overwrite: true);
    }

    // Loads an arm from the saved state. Not a single new training
    // update: the vocabulary and the index are read from the disk as they are.
    private static KnnLogicalUnit<string, string> LoadArm(string directory, out List<StoredLessonRecord> lessons)
    {
        var tokenizer = BpeTokenizer.Load(Path.Combine(directory, "tokenizer.bpe"));
        var index = HnswIndex.Load(Path.Combine(directory, "index.json"));
        lessons = ReadStoredLessons(Path.Combine(directory, "output-mapping.json"));

        var examples = lessons
            .Select(l => new LogicalKnnTrainingExample<string, string>(
                l.ExampleId, l.InputText, l.Output, l.PredicateIds, l.DomainTags, l.EvidenceIds))
            .ToList();

        var rehydrated = KnnLogicalUnit<string, string>.RehydrateForExperiment(
            UnitId, UnitRole, DomainTag, tokenizer, index, examples,
            input => input, vectorDimensions: 64, k: 1, confidenceFloor: 0.0);

        if (!rehydrated.IsSuccess)
            throw new InvalidOperationException($"Восстановление состояния не состоялось: {rehydrated.ErrorCode} / {rehydrated.ErrorMessage}");

        return rehydrated.Value!;
    }

    private static List<StoredLessonRecord> ReadStoredLessons(string path)
    {
        var text = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(text) || text.Trim() is "{}" or "[]")
            throw new InvalidOperationException($"Файл состояния пуст или не содержит записей: {path}");

        return JsonSerializer.Deserialize<List<StoredLessonRecord>>(text, JsonOut)
            ?? throw new InvalidOperationException($"Файл состояния не разобрался: {path}");
    }

    private static ArmStateFingerprint Fingerprint(string arm, string directory, int recordCount, int indexEntries)
    {
        var tokenizerPath = Path.Combine(directory, "tokenizer.bpe");
        var indexPath = Path.Combine(directory, "index.json");
        var mappingPath = Path.Combine(directory, "output-mapping.json");

        var tokenizerSha = FileSha256(tokenizerPath);
        var indexSha = FileSha256(indexPath);
        var mappingSha = FileSha256(mappingPath);

        return new ArmStateFingerprint
        {
            Arm = arm,
            StateDirectory = directory,
            TokenizerFile = tokenizerPath,
            TokenizerBytes = new FileInfo(tokenizerPath).Length,
            TokenizerSha256 = tokenizerSha,
            IndexFile = indexPath,
            IndexBytes = new FileInfo(indexPath).Length,
            IndexSha256 = indexSha,
            MappingFile = mappingPath,
            MappingBytes = new FileInfo(mappingPath).Length,
            MappingSha256 = mappingSha,
            TotalStateBytes = new FileInfo(tokenizerPath).Length + new FileInfo(indexPath).Length + new FileInfo(mappingPath).Length,
            BundleSha256 = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(tokenizerSha + indexSha + mappingSha))).ToLowerInvariant(),
            RecordCount = recordCount,
            VectorIndexEntryCount = indexEntries
        };
    }

    private static string FileSha256(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static void WriteJson(string path, object payload) =>
        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOut), new UTF8Encoding(false));

    // The reading back of every written file BEFORE the stage is declared finished.
    private static List<string> VerifyWrittenFiles(string resultsDirectory, int expectedPresentations)
    {
        var found = new List<string>();
        foreach (var name in new[] { "before.json", "arms.json", "after.json", "metrics.json" })
        {
            var path = Path.Combine(resultsDirectory, name);
            if (!File.Exists(path)) { found.Add($"{name}: файл не создан"); continue; }

            var text = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(text) || text.Trim() is "{}" or "[]")
            { found.Add($"{name}: файл пустой ({text.Trim()})"); continue; }

            try
            {
                using var document = JsonDocument.Parse(text);
                if (name == "after.json")
                {
                    var count = document.RootElement.GetProperty("all_presentations").GetArrayLength();
                    if (count != expectedPresentations)
                        found.Add($"after.json: предъявлений {count}, ожидалось {expectedPresentations}");
                }
            }
            catch (JsonException ex)
            {
                found.Add($"{name}: JSON не разобрался — {ex.Message}");
            }
        }
        return found;
    }

    private static string? ArgumentValue(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.Ordinal))
                return args[i + 1];
        return null;
    }
}
