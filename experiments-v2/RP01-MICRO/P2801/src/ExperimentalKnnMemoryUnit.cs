// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// A NARROW EXPERIMENTAL COPY of the product learner
// 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs (the design snapshot of the passport).
//
// What is kept as in the product:
//   * the order and the codes of the checks of the training input (lines 113-123 of the product);
//   * the refusal TRAINING_EXAMPLES_REQUIRED on an empty set of lessons (line 121);
//   * the measurement of the training: a stopwatch and the allocated bytes (lines 133-134, 157-158);
//   * the writing of a lesson into the memory by its identifier (lines 143-154);
//   * the passport of the trained model (lines 161-178);
//   * the answer by ONE nearest neighbour: the confidence = the proximity clipped and rounded
//     to four digits, a warning at a confidence below the threshold,
//     the identifiers of the neighbours in the evidence (lines 221-256);
//   * the refusal codes of an answer: CANCELLED, INPUT_REQUIRED, NO_KNN_NEIGHBOURS (lines 208-225);
//   * the normalization of a vector before the comparison (lines 291-299).
//
// There are exactly two differences from the product, THE SAME in both arms, so they are not
// a factor of the comparison:
//   1) building a vector is moved outside into an external encoder. In the product
//      the method Vectorize is private (private static, lines 266-300) and rigidly sews in
//      the subword tokenizer BPE and the hash layout of features. The card directly
//      requires that BPE does not take part in this comparison, and the lower limit
//      of the vector size 16 (lines 41 and 126) makes the assigned 10 coordinates
//      unreachable through the public entry point of the product;
//   2) the index is an exact enumeration by the cosine instead of the approximate HNSW
//      (line 142 of the product). The card requires the same EXACT index in
//      both arms.
//
// This is the shell of the experiment: by a direct relaxation of Luba throw and
// simple types are permitted here. The product contracts of an answer are not replaced by copies: they
// are taken from 00.Core.

namespace P2801Experiment;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

// One lesson of the trained memory. It repeats the form of the product
// LogicalKnnTrainingExample (lines 14-20 of the product).
public sealed record MemoryTrainingExample(
    string ExampleId,
    string Input,
    string Output,
    string[] EvidenceIds);

// The passport of the trained memory. It repeats the form of the product
// LogicalKnnModelManifest (lines 23-35 of the product) except for the fields of the tokenizer and
// of the kind of the index, which are replaced in this experiment by their actual values.
public sealed record MemoryModelManifest(
    string UnitId,
    string UnitRole,
    string DomainTag,
    int TrainingExampleCount,
    int VectorDimensions,
    int K,
    double ConfidenceFloor,
    double TrainingTimeMs,
    long ManagedAllocationBytes,
    string EncoderKind,
    string VectorIndexKind,
    string[] IngredientIds);

// One row of the ordered list of neighbours is raw evidence of an answer.
public sealed record NeighbourHit(string ExampleId, string Form, string Output, double Score);

// The trained memory of nearest neighbours. It answers through the product contract
// of a logical unit ILogicalUnit from 00.Core.
public sealed class ExperimentalKnnMemoryUnit : ILogicalUnit<string, string>
{
    private readonly string _unitId;
    private readonly string _unitRole;
    private readonly string _domainTag;

    // The external encoder is the only point where the arms diverge.
    private readonly MorphologyVectorAdapter _adapter;

    // The lessons by their identifier (like _examples in the product, line 59).
    private readonly Dictionary<string, MemoryTrainingExample> _examples;

    // The exact index: the normalized vector of every lesson in the order of writing.
    private readonly List<(string Id, float[] Vector)> _index;

    private readonly int _vectorDimensions;
    private readonly int _k;
    private readonly double _confidenceFloor;

    public MemoryModelManifest Manifest { get; }

    // The full ordered list of neighbours of the last real answer. This is
    // a side trace of the same single search and not a second request to the memory.
    public IReadOnlyList<NeighbourHit> LastRanked { get; private set; } = [];

    private ExperimentalKnnMemoryUnit(
        string unitId,
        string unitRole,
        string domainTag,
        MorphologyVectorAdapter adapter,
        Dictionary<string, MemoryTrainingExample> examples,
        List<(string Id, float[] Vector)> index,
        int vectorDimensions,
        int k,
        double confidenceFloor,
        MemoryModelManifest manifest)
    {
        _unitId = unitId;
        _unitRole = unitRole;
        _domainTag = domainTag;
        _adapter = adapter;
        _examples = examples;
        _index = index;
        _vectorDimensions = vectorDimensions;
        _k = k;
        _confidenceFloor = confidenceFloor;
        Manifest = manifest;
    }

    // Train the memory by lessons. The order of the checks repeats the product Train.
    public static OperationResult<ExperimentalKnnMemoryUnit> Train(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<MemoryTrainingExample> examples,
        MorphologyVectorAdapter adapter,
        int k,
        double confidenceFloor)
    {
        // The checks of the identifiers are as in the product, lines 113-119.
        if (string.IsNullOrWhiteSpace(unitId))
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");
        if (string.IsNullOrWhiteSpace(unitRole))
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail("Unit role is required.", "UNIT_ROLE_REQUIRED");
        if (string.IsNullOrWhiteSpace(domainTag))
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail("Domain tag is required.", "DOMAIN_TAG_REQUIRED");

        // An empty set of lessons is a refusal with the same code as in the product (line 121).
        // Exactly it makes the observation "there is no trained unit yet" a real
        // behaviour of the copied learner and not an invention of the experiment.
        if (examples is null || examples.Count == 0)
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");
        if (adapter is null)
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail("Vector adapter is required.", "TEXT_SELECTOR_REQUIRED");

        // The number of neighbours and the threshold are brought to admissible values the same way
        // as in the product (lines 127-128). There is no lower limit of the vector size
        // here: the ten coordinates assigned by the card are kept.
        var dimensions = MorphologyVectorAdapter.VectorDimensions;
        var safeK = Math.Max(1, Math.Min(k, examples.Count));
        var safeConfidenceFloor = Math.Clamp(confidenceFloor, 0.0, 1.0);

        try
        {
            // The measurement of the training is as in the product, lines 133-134.
            var allocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            var exampleMap = new Dictionary<string, MemoryTrainingExample>(StringComparer.Ordinal);
            var index = new List<(string Id, float[] Vector)>();

            foreach (var example in examples)
            {
                // A lesson without an identifier is rejected, as in the product, line 148.
                if (string.IsNullOrWhiteSpace(example.ExampleId))
                    return OperationResult<ExperimentalKnnMemoryUnit>.Fail("Training example id is required.", "TRAINING_EXAMPLE_ID_REQUIRED");

                var trimmedId = example.ExampleId.Trim();
                exampleMap[trimmedId] = example with { ExampleId = trimmedId };

                // A lesson whose form the encoder does not know does not get into the
                // memory: writing an accidental zero vector into the memory would be
                // a substitution of the data.
                var encoded = adapter.Encode(example.Input);
                if (!encoded.Known || encoded.Vector is null)
                    return OperationResult<ExperimentalKnnMemoryUnit>.Fail(encoded.RefusalMessage ?? "Unknown training form.", "TRAINING_FORM_NOT_IN_TABLE");

                index.Add((trimmedId, Normalize(encoded.Vector)));
            }

            stopwatch.Stop();
            var allocationAfter = GC.GetAllocatedBytesForCurrentThread();

            var manifest = new MemoryModelManifest(
                unitId.Trim(),
                unitRole.Trim(),
                domainTag.Trim(),
                exampleMap.Count,
                dimensions,
                safeK,
                safeConfidenceFloor,
                stopwatch.Elapsed.TotalMilliseconds,
                Math.Max(0, allocationAfter - allocationBefore),
                $"P2801:MorphologyVectorAdapter:arm-{adapter.Arm}",
                "P2801:ExactCosineIndex",
                [
                    "P2801:surface-one-hot-vocab-8",
                    $"P2801:extra-channel-arm-{adapter.Arm}",
                    "P2801:exact-cosine-index",
                    "knn-nearest-neighbour-selection"
                ]);

            return OperationResult<ExperimentalKnnMemoryUnit>.Ok(new ExperimentalKnnMemoryUnit(
                unitId.Trim(),
                unitRole.Trim(),
                domainTag.Trim(),
                adapter,
                exampleMap,
                index,
                dimensions,
                safeK,
                safeConfidenceFloor,
                manifest));
        }
        catch (Exception ex)
        {
            return OperationResult<ExperimentalKnnMemoryUnit>.Fail(ex.Message, "KNN_LOGICAL_UNIT_TRAINING_FAILED");
        }
    }

    // One real request to the trained memory through the product contract.
    public Task<OperationResult<LogicalUnitResult<string>>> ExecuteAsync(
        LogicalUnitRequest<string> request,
        CancellationToken cancellationToken = default)
    {
        // A cancellation and an empty input are as in the product, lines 207-212.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Fail("Cancelled.", "CANCELLED"));
        if (request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Fail("Input is required.", "INPUT_REQUIRED"));

        try
        {
            LastRanked = [];

            // The refusal by the table happens BEFORE the memory is called and is the same in
            // both arms: their table of families is common.
            var encoded = _adapter.Encode(request.Input);
            if (!encoded.Known || encoded.Vector is null)
            {
                return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Fail(
                    encoded.RefusalMessage ?? "Unknown surface form.",
                    encoded.RefusalCode ?? "UNKNOWN_SURFACE_FORM"));
            }

            var query = Normalize(encoded.Vector);

            // An exact enumeration: the proximity is the cosine between normalized
            // vectors. Ties are resolved by the order of writing the lessons because
            // the LINQ sorting is stable. The rule is the same in both arms.
            var ranked = _index
                .Select(entry => new NeighbourHit(
                    entry.Id,
                    _examples[entry.Id].Input,
                    _examples[entry.Id].Output,
                    Math.Round(Dot(query, entry.Vector), 6)))
                .OrderByDescending(hit => hit.Score)
                .ToList();

            LastRanked = ranked;

            // An empty memory is as in the product, lines 224-225.
            if (ranked.Count == 0)
                return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Fail("No learned neighbours were found.", "NO_KNN_NEIGHBOURS"));

            var hits = ranked.Take(_k).ToList();
            var best = hits[0];

            // The confidence is computed as in the product, line 229.
            var confidence = Math.Round(Math.Clamp(best.Score, 0.0, 1.0), 4);
            var bestExample = _examples[best.ExampleId];

            // The warning about a low confidence is as in the product, lines 233-235.
            var warnings = request.Flags.UseConfidenceFloor && confidence < _confidenceFloor
                ? new[] { "knowledge_edge: learned-unit confidence below floor" }
                : Array.Empty<string>();

            // The identifiers of the neighbours in the evidence are as in the product, lines 238-242.
            var evidenceIds = hits
                .Select(hit => hit.ExampleId)
                .Concat(bestExample.EvidenceIds)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            var result = new LogicalUnitResult<string>(
                _unitId,
                _unitRole,
                _domainTag,
                bestExample.Output,
                confidence,
                [],
                [_domainTag],
                evidenceIds,
                warnings);

            return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Ok(result));
        }
        catch (Exception ex)
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_INFERENCE_FAILED"));
        }
    }

    // Save the trained state for the raw evidence.
    public object ExportState()
    {
        return new
        {
            unit_id = _unitId,
            unit_role = _unitRole,
            domain_tag = _domainTag,
            arm = _adapter.Arm,
            extra_channel = _adapter.ExtraChannelDescription,
            vector_dimensions = _vectorDimensions,
            k = _k,
            confidence_floor = _confidenceFloor,
            index_kind = Manifest.VectorIndexKind,
            encoder_kind = Manifest.EncoderKind,
            vectors_in_memory = _index.Count,
            entries = _index.Select(entry => new
            {
                example_id = entry.Id,
                form = _examples[entry.Id].Input,
                label = _examples[entry.Id].Output,
                normalized_vector = entry.Vector.Select(value => Math.Round(value, 6)).ToArray()
            }).ToArray()
        };
    }

    // The normalization of a vector is a copy of product lines 291-299.
    private static float[] Normalize(float[] vector)
    {
        var copy = (float[])vector.Clone();
        var norm = MathF.Sqrt(copy.Sum(value => value * value));
        if (norm <= 1e-6f)
            return copy;

        for (var i = 0; i < copy.Length; i++)
            copy[i] /= norm;

        return copy;
    }

    // The cosine between already normalized vectors is their scalar product.
    private static double Dot(float[] left, float[] right)
    {
        double sum = 0.0;
        for (var i = 0; i < left.Length; i++)
            sum += (double)left[i] * right[i];

        return sum;
    }
}
