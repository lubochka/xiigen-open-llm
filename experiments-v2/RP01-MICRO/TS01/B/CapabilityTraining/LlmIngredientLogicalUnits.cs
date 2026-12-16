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

    private TransformerEmbeddingKnnLogicalUnit(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        EmbeddingModel embeddingModel,
        HnswIndex index,
        Dictionary<string, TransformerKnnTrainingExample<TOutput>> examples,
        LlmIngredientManifest manifest)
    {
        _unitId = unitId;
        _unitRole = unitRole;
        _domainTag = domainTag;
        _model = model;
        _tokenizer = tokenizer;
        _embeddingModel = embeddingModel;
        _index = index;
        _examples = examples;
        Manifest = manifest;
    }

    // The manifest identifies the transformer, embedding, index, and fixed retrieval ingredients.
    public LlmIngredientManifest Manifest { get; }

    // Return a narrow immutable handle to the same model and tokenizer already used by this unit.
    internal TransformerEmbeddingKnnRuntime GetServingRuntime()
        => new(_model, _tokenizer);

    // Train the unit by embedding examples with the real transformer-backed embedding model.
    public static OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples)
    {
        // Reject missing ingredients through the shared envelope.
        if (model is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Transformer model is required.", "TRANSFORMER_MODEL_REQUIRED");
        if (tokenizer is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Tokenizer is required.", "TOKENIZER_REQUIRED");
        if (examples is null || examples.Count == 0)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");

        // Build the transformer-backed embedding model.
        var embeddingModel = new EmbeddingModel(model, tokenizer, maxLen: Math.Min(64, model.Config.ContextLen));

        // Build a small HNSW index over the produced embeddings.
        var index = new HnswIndex(m: 8, efConstruction: 32, efSearch: 16);
        var exampleMap = new Dictionary<string, TransformerKnnTrainingExample<TOutput>>(StringComparer.Ordinal);
        foreach (var example in examples)
        {
            // Reject incomplete examples before indexing.
            if (string.IsNullOrWhiteSpace(example.ExampleId) || string.IsNullOrWhiteSpace(example.Text))
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training examples require id and text.", "INVALID_TRAINING_EXAMPLE");
            if (exampleMap.ContainsKey(example.ExampleId))
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training example ids must be unique.", "INVALID_TRAINING_EXAMPLE");

            // Embed and index the example.
            var vector = embeddingModel.Embed(example.Text);
            index.Add(vector, example.ExampleId, new Dictionary<string, string>
            {
                ["unit_id"] = unitId,
                ["domain_tag"] = domainTag
            });
            exampleMap[example.ExampleId] = example;
        }

        // Build the manifest with every concrete ingredient used by this path.
        var manifest = new LlmIngredientManifest(
            [
                "01.Tokenizer:BpeTokenizer",
                "03.TransformerModel:LlmModel",
                "05.Embeddings:EmbeddingModel",
                "06.VectorSearch:HnswIndex",
                "E15:SEMANTIC_ROOT_TOKENIZATION",
                "E25:PATTERN_CLASSIFIER",
                "E25:PATTERN_CLASSIFIER_FUSION",
                "E34V2:BM25_KNN_FUSION"
            ],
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
            manifest));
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

        // Embed the input with the transformer-backed embedding model.
        var queryVector = _embeddingModel.Embed(request.Input);

        // Retrieve a candidate set, then apply the locked E34V2 BM25+KNN fusion decision.
        var candidates = _index.Search(queryVector, topK: Math.Max(1, _examples.Count))
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && _examples.ContainsKey(candidate.id))
            .ToArray();
        if (candidates.Length == 0)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No nearest example was found.", "NO_NEAREST_EXAMPLE"));

        var scored = ScoreCandidates(request.Input, candidates);
        var selected = scored[0];
        var example = _examples[selected.ExampleId];

        // Convert the fused score into the logical confidence range.
        var confidence = Math.Round(Math.Clamp(0.50 + (selected.FusedScore * 0.49), 0.0, 0.99), 2);

        // Return the selected stored example output verbatim.
        var result = new LogicalUnitResult<TOutput>(
            _unitId,
            _unitRole,
            _domainTag,
            example.Output,
            confidence,
            example.PredicateIds,
            example.DomainTags,
            [example.ExampleId, "E34V2:BM25_KNN_FUSION"],
            []);

        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
    }

    private static readonly Lazy<SemanticCompiler29.PatternClassifier> PatternClassifier = new(
        () => new SemanticCompiler29.PatternClassifier(new InMemoryCompilerStorage(), new NoopCompilerEventLogger()));

    // Score HNSW candidates with vector, lexical BM25-like, and structural pattern evidence.
    private ScoredTransformerCandidate[] ScoreCandidates(string query, IReadOnlyList<(string id, float score)> candidates)
    {
        var queryTokens = Tokenize(query);
        var queryPattern = ClassifyPattern(query);
        var rawScores = new List<(string id, double vectorScore, double lexicalScore, double patternScore)>();
        foreach (var candidate in candidates)
        {
            var example = _examples[candidate.id];
            var vectorScore = Math.Clamp((candidate.score + 1.0) / 2.0, 0.0, 1.0);
            var lexicalScore = ComputeBm25LikeScore(queryTokens, example.Text);
            var patternScore = string.Equals(queryPattern, ClassifyPattern(example.Text), StringComparison.Ordinal)
                ? 1.0
                : 0.0;
            rawScores.Add((candidate.id, vectorScore, lexicalScore, patternScore));
        }

        var maxLexical = rawScores.Count == 0 ? 1.0 : Math.Max(1.0e-9, rawScores.Max(score => score.lexicalScore));
        return rawScores
            .Select(score =>
            {
                var normalizedLexical = Math.Clamp(score.lexicalScore / maxLexical, 0.0, 1.0);
                var fused = (score.vectorScore * 0.45) + (normalizedLexical * 0.35) + (score.patternScore * 0.20);
                return new ScoredTransformerCandidate(score.id, fused);
            })
            .OrderByDescending(score => score.FusedScore)
            .ThenBy(score => score.ExampleId, StringComparer.Ordinal)
            .ToArray();
    }

    // Compute a tiny BM25-style lexical score without adding a new project dependency.
    private double ComputeBm25LikeScore(IReadOnlyDictionary<string, int> queryTokens, string document)
    {
        if (queryTokens.Count == 0 || string.IsNullOrWhiteSpace(document))
            return 0.0;

        var documentTokens = Tokenize(document);
        if (documentTokens.Count == 0)
            return 0.0;

        var documentLength = Math.Max(1, documentTokens.Values.Sum());
        var averageLength = Math.Max(1.0, _examples.Values.Select(example => Tokenize(example.Text).Values.Sum()).DefaultIfEmpty(1).Average());
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            var documentFrequency = _examples.Values.Count(example => Tokenize(example.Text).ContainsKey(token));
            var idf = Math.Log(1.0 + ((_examples.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    // Tokenize text through the same project-23 root normalizer used by teaching vectors.
    private static Dictionary<string, int> Tokenize(string text)
    {
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length > 1))
        {
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        return tokens;
    }

    private static string ClassifyPattern(string text)
    {
        var tokens = TrainingVectorBuilder.NormalizeRoots(text).ToArray();
        return tokens.Length == 0
            ? "UNKNOWN"
            : PatternClassifier.Value.Classify(tokens);
    }

    private sealed record ScoredTransformerCandidate(string ExampleId, double FusedScore);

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
    // The authorship of the sides is stored next to the raw rows: the DPO batch receives
    // a passport without guesses by the domain or the position of the call.
    public DpoPairSideAuthorKind? ChosenAuthorKind { get; init; }

    // The rejected side is obligatory separately, because the ban on a paid model
    // in the future door of the trainer must look at both sides of the pair.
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
    float LastLoss,
    float LastAccuracy,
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
        var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(request.Input.ConvergenceThreshold, windowSteps);
        var stepsTaken = 0;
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
                if (step % windowSteps == 0 && monitor.ShouldStop(lastMetrics.Loss))
                    break;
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
            lastMetrics?.Loss ?? 0f,
            lastMetrics?.Accuracy ?? 0f,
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
            // Variant B: the closed snapshot lives only inside this call of the preparation.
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
            if (input.SeededTopologyPreparedByRepositoryStart)
                return OperationResult<DpoTrainer>.Ok(DpoTrainer.CreateForPreparedContinuation(
                    input.PolicyModel, input.ReferenceModel, input.CheckpointDirectory,
                    input.AdmissionCapabilities!.DpoTrainerMutationAdmissionCapability,
                    DpoTrainer.DefaultLearningRate, publicationObserver, captureRandomState, restoreRandomState));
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

        // The passport is computed from the raw Prompt/Chosen/Rejected before Compact: the legal
        // fingerprint must be bound to the original bytes and not to the shortened
        // form created only for a stable tokenization.
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            preference.Prompt,
            preference.Chosen,
            preference.Rejected,
            chosenAuthor,
            rejectedAuthor,
            nameof(LogicalDpoTrainingUnit));

        // The test seam stands right before Encode: the negative author path must
        // stop at the passport of the pair, before any tokenizer-derived state.
        var tokenizationObserver = BatchTokenizationObserver.Value;
        tokenizationObserver?.Invoke(preference);

        if (materialVersion == DpoExactPairMaterial.Version)
        {
            // With an active observer the snapshot is not reused: the observer could
            // change the tokenizer, so the next row starts anew.
            if (tokenizationObserver is not null)
            {
                invocationSnapshot = null;
                return DpoExactPairMaterial.CreateBatch(tokenizer, preference.Prompt,
                    preference.Chosen, preference.Rejected, admitted.Admission);
            }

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
