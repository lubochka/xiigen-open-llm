// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// EXPERIMENT 88 (host P8801). This is a VERBATIM COPY of the product logic carried over
// into the project of the experiments so that the only edit of the experiment lives on the copy and not in
// the product. The product files are not changed by this experiment.
//
// Where every piece is taken from (the file and the lines at the moment of the transfer):
//   1. The envelope of an operation result is carried over into the neighbouring file of this same directory
//      src/CopiedOperationResult.cs from
//      C:/Projects/llm_mvp_core/00.Core/OperationResult.cs, lines 6-26.
//   2. The contracts of logical units and flows (only the used parts are taken)
//      C:/Projects/llm_mvp_core/00.Core/LogicalContracts.cs:
//        the execution flags      lines 48-67,
//        the request of a unit    lines 70-77,
//        the answer of a unit     lines 80-89 (without the optional carrier
//                                 of the transition signal: it pulls in the enumeration
//                                 of the subject areas, not used in the experiment),
//        the interface of a unit  lines 105-110,
//        the request of a flow    lines 113-119,
//        the description of a flow run  lines 122-136,
//        the answer of a flow     lines 614-622 (without three optional
//                                 carriers: the transition signals, the passing of the target
//                                 of a trained edge, the origin of the training
//                                 material; not used in the experiment),
//        the interface of a flow  lines 658-663.
//   3. The contract of owning the answer of the trained nearest-neighbour block
//      C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs,
//      lines 60-297 (the body without the header of explanations).
//   4. The trained nearest-neighbour block (the real learner of this experiment)
//      C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs,
//      lines 13-511.
//
// The component parts of the training (the word-piece vocabulary and the neighbour index) are taken
// by references to the product projects 01.Tokenizer and 06.VectorSearch: exactly they
// are named in the manifest of the trained model, so they must not be copied, otherwise the manifest
// would cease to describe the real component parts.

using System.Diagnostics;
using Tokenizer;
using VectorSearch;

namespace AgentInfrastructure.Logical;

using AgentInfrastructure;

// A copy of 00.Core/LogicalContracts.cs:48-67 (only the used flags).
// The execution flags switch parts of the execution path on and off.
public sealed record LogicalExecutionFlags
{
    public bool UseCompiledPredicateRepresentation { get; init; } = true;
    public bool UseDomainScopedRetrieval { get; init; } = true;
    public bool UseConfidenceFloor { get; init; } = true;
    public bool UseLearnedUnitWhenAvailable { get; init; } = true;
    public bool UseTraceEvidence { get; init; } = true;
    public bool UseContextCarryForward { get; init; } = true;
}

// A copy of 00.Core/LogicalContracts.cs:70-77. The input envelope of any logical unit.
public sealed record LogicalUnitRequest<TInput>(
    string RunId,
    string UnitId,
    string UnitRole,
    string DomainTag,
    TInput Input,
    LogicalExecutionFlags Flags,
    IReadOnlyDictionary<string, object> Metadata);

// A copy of 00.Core/LogicalContracts.cs:80-89. The output envelope of any logical unit.
// The optional carrier of the transition signal of lines 91-93 is omitted: it pulls in
// the enumeration of the subject areas, which this experiment does not use.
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

// A copy of 00.Core/LogicalContracts.cs:105-110. The smallest executable contract of a cell of a flow.
public interface ILogicalUnit<TInput, TOutput>
{
    Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<TInput> request,
        CancellationToken cancellationToken = default);
}

// A copy of 00.Core/LogicalContracts.cs:113-119. The request to execute one flow.
public sealed record LogicalFlowRequest<TInput>(
    string RunId,
    string FlowId,
    string ScenarioId,
    TInput Input,
    LogicalExecutionFlags Flags,
    IReadOnlyDictionary<string, object> Metadata);

// A copy of 00.Core/LogicalContracts.cs:122-136. The description of a flow run without a binding to an environment.
public sealed record LogicalFlowSummary(
    string SummaryId,
    int Tier,
    double BaselinePrimary,
    double EnhancedPrimary,
    string PrimaryMetricName,
    bool LowerIsBetter,
    bool Passed,
    bool ShouldScaleUp,
    string NextAction,
    double ScalingSignal,
    string ScalingSignalNote,
    string Notes,
    double BaselineTimeMs,
    double EnhancedTimeMs);

// A copy of 00.Core/LogicalContracts.cs:614-622. The normalized answer of a flow.
// The optional carriers of lines 624-634 are omitted as not used by the experiment.
public sealed record LogicalFlowResult(
    string FlowId,
    string ScenarioId,
    string OverallVerdict,
    string FinalHumanResult,
    LogicalFlowSummary Summary,
    IReadOnlyDictionary<string, string> Metrics,
    string[] EvidenceIds,
    string[] Warnings);

// A copy of 00.Core/LogicalContracts.cs:658-663. The executable contract of a topology of logical units.
public interface ILogicalFlow<TInput>
{
    Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<TInput> request,
        CancellationToken cancellationToken = default);
}

// A copy of 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:64-73.
// The contract of owning the answer value of the trained nearest-neighbour block.
// Two actions: take the value into the ownership of the memory and give the value out.
public interface IKnnAnswerSnapshot<TOutput>
{
    // Return a value that the memory owns alone: after training the caller
    // must not have the possibility to change the saved answer.
    OperationResult<TOutput> ForStorage(TOutput value);

    // Return a value for giving out: the recipient of the answer must not have
    // the possibility to change what stayed lying in the memory.
    OperationResult<TOutput> ForRead(TOutput ownedValue);
}

// A copy of 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:75-110.
// The identity policy for knowingly immutable answers: there are no extra copies.
// On any other type it refuses and does not pretend to own the value.
public sealed class KnownImmutableKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // The refusal is worded once and identically for the acceptance and for the output.
    private static OperationResult<TOutput> Refuse()
    {
        // The name of the type is stated directly in the message so that the caller at once
        // sees for which answer its own typed policy is needed.
        return OperationResult<TOutput>.Fail(
            $"Answer type '{typeof(TOutput).FullName}' is not a known-immutable type, so this unit cannot own its answers. Supply an explicit IKnnAnswerSnapshot<{typeof(TOutput).Name}> implementation that copies the top-level object and its nested collections.",
            "KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED");
    }

    // Accepting a lesson into the memory: an immutable value is saved as it is.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // An unknown mutable type stops the training by a clear refusal.
        if (!KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)))
            return Refuse();

        // A knowingly immutable value is given as the same object: a copy is not needed.
        return OperationResult<TOutput>.Ok(value);
    }

    // Giving an answer out: an immutable value is given as it is.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // The same refusal acts on the output too so that the reading path is not weaker.
        if (!KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)))
            return Refuse();

        // A string or a number cannot be spoiled from outside, so no copy is created.
        return OperationResult<TOutput>.Ok(ownedValue);
    }
}

// A copy of 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:112-131.
// The policy "ownership is declared shared": the memory and the caller share one
// reference, and this is recorded explicitly and not implied.
public sealed class DeclaredSharedKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // Accepting a lesson into the memory: the reference is saved as it is, ownership is not claimed.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // There is no copy and no promise of ownership: the state is named in the manifest of the model.
        return OperationResult<TOutput>.Ok(value);
    }

    // Giving an answer out: the same reference, ownership is still not claimed.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // There is no copy and no promise of ownership: the state is named in the manifest of the model.
        return OperationResult<TOutput>.Ok(ownedValue);
    }
}

// A copy of 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:133-178.
// A policy on top of a copying function set by the caller.
public sealed class DelegatingKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // The function that creates an independent copy of the answer value.
    private readonly Func<TOutput, TOutput> _copy;

    // The policy is assembled around one copying function.
    public DelegatingKnnAnswerSnapshot(Func<TOutput, TOutput> copy)
    {
        // The absence of a copying function is an error of the assembly of the policy and not of the answer.
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
    }

    // Accepting a lesson into the memory: the memory receives its own copy of the value.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // The copy is created by the given function and returned by the common envelope.
        return Copy(value);
    }

    // Giving an answer out: a separate copy goes out and not the memory.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // The copy is created by the same function, so both paths are equally reliable.
        return Copy(ownedValue);
    }

    // The one place where the given copying function is called and checked.
    private OperationResult<TOutput> Copy(TOutput value)
    {
        // A failure of the user's copying function stays inside the envelope.
        try
        {
            // Create an independent copy of the answer value.
            return OperationResult<TOutput>.Ok(_copy(value));
        }
        catch (Exception ex)
        {
            // A clear named refusal instead of throwing an exception out.
            return OperationResult<TOutput>.Fail(ex.Message, "KNN_ANSWER_SNAPSHOT_COPY_FAILED");
        }
    }
}

// A copy of 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:180-297.
// The assembly of the policies of owning the answer and the only place where it is decided which
// answer type is considered knowingly immutable.
public static class KnnAnswerSnapshot
{
    // The name of the state "the memory owns the answer because it is immutable".
    public const string KnownImmutableKind = "known-immutable";

    // The name of the state "ownership of the answer is declared shared and not claimed by the memory".
    public const string DeclaredSharedKind = "declared-shared";

    // The name of the state "the caller passed its own typed policy".
    public const string CustomKind = "custom";

    // A closed list of value types that cannot be spoiled from outside.
    // The list is exactly a closed one: guesses about an arbitrary type are forbidden here.
    private static readonly HashSet<Type> KnownImmutableValueTypes =
    [
        typeof(decimal),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(TimeSpan)
    ];

    // The identity policy for a knowingly immutable answer.
    public static IKnnAnswerSnapshot<TOutput> KnownImmutable<TOutput>()
    {
        // The policy has no separate state, so a new instance is created.
        return new KnownImmutableKnnAnswerSnapshot<TOutput>();
    }

    // A policy with an explicitly declared shared ownership of the answer.
    public static IKnnAnswerSnapshot<TOutput> DeclaredShared<TOutput>()
    {
        // The policy has no separate state, so a new instance is created.
        return new DeclaredSharedKnnAnswerSnapshot<TOutput>();
    }

    // A policy on top of a copying function set by the caller.
    public static IKnnAnswerSnapshot<TOutput> FromCopy<TOutput>(Func<TOutput, TOutput> copy)
    {
        // The check of the function itself lives inside the policy, here is only the assembly.
        return new DelegatingKnnAnswerSnapshot<TOutput>(copy);
    }

    // The default policy when the caller did not pass its own.
    public static OperationResult<IKnnAnswerSnapshot<TOutput>> ResolveDefault<TOutput>()
    {
        // A knowingly immutable answer: the memory owns it without a single copy.
        if (IsKnownImmutable(typeof(TOutput)))
            return OperationResult<IKnnAnswerSnapshot<TOutput>>.Ok(KnownImmutable<TOutput>());

        // Any other answer type is stopped here by a named refusal.
        return OperationResult<IKnnAnswerSnapshot<TOutput>>.Fail(
            $"Answer type '{typeof(TOutput).FullName}' is not a supported immutable answer type, so the default overload cannot own its answers. Call the overload that takes an explicit IKnnAnswerSnapshot<{typeof(TOutput).Name}>: use KnnAnswerSnapshot.FromCopy for a typed copy owner that also copies nested collections, or KnnAnswerSnapshot.DeclaredShared to state shared access explicitly (declared shared access is not ownership).",
            "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED");
    }

    // The name of the state of the policy for the manifest of the trained model.
    public static string DescribeKind<TOutput>(IKnnAnswerSnapshot<TOutput> snapshot)
    {
        // The built-in identity policy for immutable answers.
        if (snapshot is KnownImmutableKnnAnswerSnapshot<TOutput>)
            return KnownImmutableKind;

        // The built-in policy with an explicitly declared shared ownership.
        if (snapshot is DeclaredSharedKnnAnswerSnapshot<TOutput>)
            return DeclaredSharedKind;

        // Any typed policy passed by the caller.
        return CustomKind;
    }

    // The only decision about whether a value of this type can be given out
    // without a copy. The answer "yes" is given only by the closed list and not by a guess.
    public static bool IsKnownImmutable(Type type)
    {
        // Without a type there is no decision, so the answer is conservative.
        if (type is null)
            return false;

        // A string is immutable by the design of the runtime.
        if (type == typeof(string))
            return true;

        // An enumeration is a value, it cannot be changed through a received reference.
        if (type.IsEnum)
            return true;

        // Simple types of the runtime: integers, floating-point numbers, the logical one, the character.
        if (type.IsPrimitive)
            return true;

        // Several known value types of the closed list above.
        if (KnownImmutableValueTypes.Contains(type))
            return true;

        // A nullable wrapper is immutable exactly as far as its content is.
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null)
            return IsKnownImmutable(underlying);

        // Everything else is an arbitrary type, and it must not be silently considered immutable.
        return false;
    }
}

// A copy of 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:13-20.
// One supervised lesson by which the nearest-neighbour block is trained.
public sealed record LogicalKnnTrainingExample<TInput, TOutput>(
    string ExampleId,
    TInput Input,
    TOutput Output,
    string[] PredicateIds,
    string[] DomainTags,
    string[] EvidenceIds);

// A copy of 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:22-35.
// The manifest of the local trained model of one logical unit.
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

// A copy of 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:37-511.
// The trained block: the word-piece vocabulary + the features of conditions + the search for nearest neighbours.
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
    private readonly double _confidenceFloor;

    // The policy of owning the answer value. One and the same instance is fixed in
    // the owner of the model and is applied both at accepting a lesson into the memory and at every
    // output of an answer, otherwise one of the two paths would stay a hole.
    private readonly IKnnAnswerSnapshot<TOutput> _answerSnapshot;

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
        // The policy of owning the answer lives as long as the memory itself.
        _answerSnapshot = answerSnapshot;
        _vectorDimensions = vectorDimensions;
        _k = k;
        _confidenceFloor = confidenceFloor;
        Manifest = manifest;
    }

    // Train one learned logical unit from labelled examples.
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
        // The decision about the policy is made in one place: the default resolver
        // answers either with a policy for a supported immutable type or
        // with a named refusal for any other answer type.
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();

        // A refusal of the resolver is returned immediately and by the same envelope.
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        // Further on the training does not differ at all from the one to which the policy
        // was passed explicitly: there is exactly one path of accepting and giving out an answer.
        return Train(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            defaultSnapshot.Value!,
            vectorDimensions,
            k,
            confidenceFloor);
    }

    // Train one learned logical unit with an explicit answer-ownership policy.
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
        // Without a policy of owning the answer there is nothing to train with.
        if (answerSnapshot is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Answer snapshot policy is required.", "ANSWER_SNAPSHOT_REQUIRED");

        // Normalize model parameters.
        var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);
        var safeK = Math.Max(1, Math.Min(k, examples.Count));
        var safeConfidenceFloor = Math.Clamp(confidenceFloor, 0.0, 1.0);

        try
        {
            // One lesson must own exactly one name.
            var normalizedIds = new HashSet<string>(StringComparer.Ordinal);

            // The own values of the answers are put here in the order of the rows.
            var ownedOutputs = new List<TOutput>(examples.Count);

            // Check every row before the expensive preparation starts.
            foreach (var example in examples)
            {
                // Reject examples without stable identity.
                if (string.IsNullOrWhiteSpace(example.ExampleId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example id is required.", "TRAINING_EXAMPLE_ID_REQUIRED");

                // All three metadata carriers are mandatory.
                if (example.PredicateIds is null || example.DomainTags is null || example.EvidenceIds is null)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required.", "TRAINING_EXAMPLE_METADATA_REQUIRED");

                // Normalize the id exactly the way the storage loop below normalizes it.
                var normalizedId = example.ExampleId.Trim();

                // A repeated normalized id means two different lessons claim one memory key.
                if (!normalizedIds.Add(normalizedId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(
                        $"Training example id '{normalizedId}' is used by more than one row after trimming.",
                        "TRAINING_EXAMPLE_ID_DUPLICATE");

                // The memory takes the answer to itself already here, before the tokenizer and the neighbour index.
                var ownedOutput = answerSnapshot.ForStorage(example.Output);

                // A refusal of the policy is returned by the same envelope with its own code.
                if (!ownedOutput.IsSuccess)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(ownedOutput.ErrorMessage, ownedOutput.ErrorCode);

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
                    // The value accepted into ownership by the policy is put into the memory.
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
                safeConfidenceFloor,
                stopwatch.Elapsed.TotalMilliseconds,
                Math.Max(0, allocationAfter - allocationBefore),
                "01.Tokenizer:BpeTokenizer",
                "06.VectorSearch:HnswIndex",
                [
                    "01.Tokenizer:BpeTokenizer",
                    "06.VectorSearch:HnswIndex",
                    "logical-predicate-vector-tier",
                    "knn-nearest-neighbour-selection",
                    // The state of owning the answer is visible in the manifest of the trained model.
                    $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(answerSnapshot)}"
                ]);

            // Four carriers now describe the same batch, so they are compared.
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
                // The same policy passes into the owner of the model.
                answerSnapshot,
                dimensions,
                safeK,
                safeConfidenceFloor,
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

            // A refusal of the policy on the output is returned by the same envelope with its code.
            if (!ownedAnswer.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ownedAnswer.ErrorMessage, ownedAnswer.ErrorCode));

            // Low-confidence results remain visible in warnings.
            var warnings = request.Flags.UseConfidenceFloor && confidence < _confidenceFloor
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
                // The answer is given from the ownership policy and not from the memory directly.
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
