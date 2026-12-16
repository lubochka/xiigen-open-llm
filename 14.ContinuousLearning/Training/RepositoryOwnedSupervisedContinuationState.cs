// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// The policy of the supervised training scheduler in the continuation description.
/// There is one value: a new session. The measured experiment carried over the
/// moments and the optimizer step, not the private counter of the scheduler, so the
/// continuation declares outright that the scheduler starts anew, and this field has no other value.
/// </summary>
public enum RepositoryOwnedSupervisedSchedulerPolicy
{
    /// <summary>The scheduler starts anew in a new session.</summary>
    NewSession = 0,
}

/// <summary>
/// The optimizer settings under which the carried-over state was written. They
/// enter the continuation description together with the hash of the state: the very
/// same moments under a different learning rate or a different decay continue an
/// already different training trajectory.
/// </summary>
/// <remarks>
/// This is the own type of settings of the supervised-only path. The optimizer
/// settings of preference training live in their own project with their own type;
/// they are not renamed or reused here.
/// </remarks>
public sealed class RepositoryOwnedSupervisedOptimizerSettings
{
    /// <summary>Creates the set of optimizer settings of the continuation description.</summary>
    public RepositoryOwnedSupervisedOptimizerSettings(
        float learningRate,
        float beta1,
        float beta2,
        float weightDecay,
        float epsilon,
        float gradientClipNorm)
    {
        // The learning rate with which the optimizer step was applied.
        LearningRate = learningRate;
        // The smoothing coefficient of the first moment.
        Beta1 = beta1;
        // The smoothing coefficient of the second moment.
        Beta2 = beta2;
        // The weight decay, separated from the gradient.
        WeightDecay = weightDecay;
        // The addend in the denominator of the step that protects against division by zero.
        Epsilon = epsilon;
        // The limit of the gradient norm before the optimizer step.
        GradientClipNorm = gradientClipNorm;
    }

    /// <summary>The learning rate.</summary>
    public float LearningRate { get; }

    /// <summary>The smoothing coefficient of the first moment.</summary>
    public float Beta1 { get; }

    /// <summary>The smoothing coefficient of the second moment.</summary>
    public float Beta2 { get; }

    /// <summary>The weight decay.</summary>
    public float WeightDecay { get; }

    /// <summary>The addend in the denominator of the step.</summary>
    public float Epsilon { get; }

    /// <summary>The limit of the gradient norm.</summary>
    public float GradientClipNorm { get; }

    /// <summary>
    /// The settings are fit if every number is finite and lies in its own range: the
    /// learning rate and the addend are strictly positive, the moment coefficients
    /// lie in the half-open interval from zero to one, the decay is non-negative, and
    /// the limit of the gradient norm is positive.
    /// </summary>
    public bool IsWellFormed
        => float.IsFinite(LearningRate) && LearningRate > 0f
           && float.IsFinite(Beta1) && Beta1 >= 0f && Beta1 < 1f
           && float.IsFinite(Beta2) && Beta2 >= 0f && Beta2 < 1f
           && float.IsFinite(WeightDecay) && WeightDecay >= 0f
           && float.IsFinite(Epsilon) && Epsilon > 0f
           && float.IsFinite(GradientClipNorm) && GradientClipNorm > 0f;
}

/// <summary>
/// The continuation description of supervised-only training: the identity of the
/// weights, the optimizer state together with its settings and step, the random
/// number generator state, the identity of the domain, the model, the vocabulary,
/// the runtime settings, the topology and the low-rank adapter, the hash of the
/// sealed lesson set, the cursor, the objective mode, the framing of the material
/// and the scheduler policy.
/// </summary>
/// <remarks>
/// The record does not contain a hash of itself and cannot contain one: the hash
/// of the description is computed over its ready bytes from outside, and the
/// top-level manifest refers to that hash together with the number of bytes. A
/// field with the hash of the record itself inside it would make the hash recursive.
/// The two step scales here are deliberately different fields with different
/// names. The step of the checkpoint store is the parent step plus one; it numbers
/// the published versions of the model. The optimizer step is a value of its own:
/// the number of updates it has applied, which came from the carried-over state.
/// One number is not substituted for the other.
/// </remarks>
public sealed class RepositoryOwnedSupervisedContinuationDescriptor
{
    // The description is assembled only after all the checks, by its own verified assembly.
    internal RepositoryOwnedSupervisedContinuationDescriptor(
        string schemaVersion,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        int parentCheckpointStep,
        int checkpointStep,
        string weightsSha256,
        int optimizerStep,
        string optimizerStateSha256,
        long optimizerStateByteLength,
        RepositoryOwnedSupervisedOptimizerSettings optimizerSettings,
        IReadOnlyList<string> orderedOptimizerBindingKeys,
        string randomStateSha256,
        long randomStateByteLength,
        string tokenizerSha256,
        string runtimeConfigSha256,
        ModelConfigurationIdentity topology,
        LoraConfigurationIdentity lora,
        string sealedDatasetManifestSha256,
        int cursor,
        SupervisedTargetMode targetMode,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
    {
        // The version name of the description: it separates it from the neighbouring documents of the path.
        SchemaVersion = schemaVersion;
        // The domain of the continuation as a verified part of the path.
        DomainSlug = domainSlug;
        // The design pattern as a verified part of the path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a verified part of the path.
        ModelIdSlug = modelIdSlug;
        // The model version as a verified part of the path.
        ModelVersion = modelVersion;
        // The parent step in the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The step of this checkpoint: the parent step plus one.
        CheckpointStep = checkpointStep;
        // The hash of the weights to which this continuation is bound.
        WeightsSha256 = weightsSha256;
        // The optimizer step: a scale of its own, the number of its very own updates.
        OptimizerStep = optimizerStep;
        // The hash of the bytes of the carried-over optimizer state.
        OptimizerStateSha256 = optimizerStateSha256;
        // The number of bytes of the carried-over optimizer state.
        OptimizerStateByteLength = optimizerStateByteLength;
        // The settings under which this optimizer state was written.
        OptimizerSettings = optimizerSettings;
        // The names of the keys by which the optimizer state is bound to the parameters.
        OrderedOptimizerBindingKeys = orderedOptimizerBindingKeys;
        // The hash of the bytes of the random number generator state.
        RandomStateSha256 = randomStateSha256;
        // The number of bytes of the random number generator state.
        RandomStateByteLength = randomStateByteLength;
        // The hash of the vocabulary: the continuation encodes the lessons with that same vocabulary.
        TokenizerSha256 = tokenizerSha256;
        // The hash of the runtime settings of the selected model.
        RuntimeConfigSha256 = runtimeConfigSha256;
        // The topology of the model: its sizes and its own hash.
        Topology = topology;
        // The settings of the low-rank adapter and the names of its targets.
        Lora = lora;
        // The hash of the manifest of the sealed lesson set of this continuation.
        SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        // The cursor: from which row of the sealed set to continue.
        Cursor = cursor;
        // The training objective mode that entered the identity of the continuation.
        TargetMode = targetMode;
        // The framing of the material that entered the identity of the continuation.
        MaterialFraming = materialFraming;
        // The scheduler policy: a new session, and there is no other value.
        SchedulerPolicy = schedulerPolicy;
    }

    /// <summary>The version name of the continuation description.</summary>
    public string SchemaVersion { get; }

    /// <summary>The domain of the continuation.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern of the continuation.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string ModelVersion { get; }

    /// <summary>The parent step in the scale of the checkpoint store.</summary>
    public int ParentCheckpointStep { get; }

    /// <summary>
    /// The step of this checkpoint in the scale of the store: the parent step plus one.
    /// This is not the optimizer step.
    /// </summary>
    public int CheckpointStep { get; }

    /// <summary>The hash of the weights of the continuation.</summary>
    public string WeightsSha256 { get; }

    /// <summary>
    /// The optimizer step: its very own scale of updates, which came from the
    /// carried-over state. This is not the step of the checkpoint store.
    /// </summary>
    public int OptimizerStep { get; }

    /// <summary>The hash of the bytes of the optimizer state.</summary>
    public string OptimizerStateSha256 { get; }

    /// <summary>The number of bytes of the optimizer state.</summary>
    public long OptimizerStateByteLength { get; }

    /// <summary>The optimizer settings of this state.</summary>
    public RepositoryOwnedSupervisedOptimizerSettings OptimizerSettings { get; }

    /// <summary>The names of the keys of the optimizer state in their order.</summary>
    public IReadOnlyList<string> OrderedOptimizerBindingKeys { get; }

    /// <summary>The hash of the bytes of the random number generator state.</summary>
    public string RandomStateSha256 { get; }

    /// <summary>The number of bytes of the random number generator state.</summary>
    public long RandomStateByteLength { get; }

    /// <summary>The hash of the vocabulary.</summary>
    public string TokenizerSha256 { get; }

    /// <summary>The hash of the runtime settings.</summary>
    public string RuntimeConfigSha256 { get; }

    /// <summary>The topology of the model.</summary>
    public ModelConfigurationIdentity Topology { get; }

    /// <summary>The settings of the low-rank adapter.</summary>
    public LoraConfigurationIdentity Lora { get; }

    /// <summary>The hash of the manifest of the sealed lesson set.</summary>
    public string SealedDatasetManifestSha256 { get; }

    /// <summary>The cursor of the sealed lesson set.</summary>
    public int Cursor { get; }

    /// <summary>The training objective mode.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The framing of the material.</summary>
    public RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }

    /// <summary>The scheduler policy.</summary>
    public RepositoryOwnedSupervisedSchedulerPolicy SchedulerPolicy { get; }
}

/// <summary>
/// The own typed record of the continuation description of supervised-only
/// training, its canonical serializer and its strict reader. The record binds the
/// published weights with the carried-over optimizer state and with the random
/// number generator state, with the sealed lesson set and with the identity of the
/// model, the vocabulary, the runtime and the low-rank adapter.
/// </summary>
/// <remarks>
/// The optimizer algorithm and its portable format are not rewritten here.
/// The bytes of the optimizer state are produced by the existing export of the
/// portable state <c>AdamW.ExportPortableState</c> and accepted by the existing
/// atomic import <c>AdamW.ImportPortableState</c>; this description only
/// refers to those same bytes by their hash and their number of bytes. The
/// canonical constraints on the parts of the path are taken from the existing
/// training artifact layout: its very own slug check
/// <see cref="RepositoryOwnedTrainingArtifactLayout.ValidateSlug"/>. The framing
/// of the material and the objective mode are named by the description with the same
/// canonical names that the manifest of the sealed lesson set already writes, so one
/// document of the path cannot be read by the names of another.
/// This slice writes nothing to disk. File ownership, temporary files and the
/// atomic write belong to the future store of supervised training
/// transactions; here the assembly returns ready bytes, and the strict read accepts
/// the presented bytes together with the bytes of both states and checks them.
/// </remarks>
public static class RepositoryOwnedSupervisedContinuationState
{
    /// <summary>
    /// The version name of the continuation description. It is deliberately its own:
    /// the version names of the manifest of the sealed lesson set and of the
    /// executable admission set are not renamed and keep their values.
    /// </summary>
    public const string SchemaVersionName = "xiigen.supervised-only-continuation.v1";

    /// <summary>The canonical name of the framing prompt, line break, answer.</summary>
    public const string PromptLineFeedResponseFramingName = "prompt-linefeed-response";

    /// <summary>The canonical name of the objective mode over all shifted targets.</summary>
    public const string AllTargetsModeName = "AllTargets";

    /// <summary>The canonical name of the objective mode over the answer only.</summary>
    public const string ResponseTargetsModeName = "ResponseTargets";

    /// <summary>The canonical name of the scheduler policy "a new session".</summary>
    public const string NewSessionSchedulerPolicyName = "NewSession";

    /// <summary>A part of the path or the domain of the description is unfit.</summary>
    public const string AddressInvalidCode = "SFT_CONTINUATION_ADDRESS_INVALID";

    /// <summary>The continuation description is unfit: parsing, fields or the version name.</summary>
    public const string DocumentInvalidCode = "SFT_CONTINUATION_DOCUMENT_INVALID";

    /// <summary>There is an unknown field in the description: the strict read does not take it.</summary>
    public const string UnknownPropertyCode = "SFT_CONTINUATION_UNKNOWN_PROPERTY";

    /// <summary>There is a hash of itself in the description: this is forbidden.</summary>
    public const string SelfHashForbiddenCode = "SFT_CONTINUATION_SELF_HASH_FORBIDDEN";

    /// <summary>The hash of the optimizer state did not match the written one.</summary>
    public const string OptimizerStateHashMismatchCode =
        "SFT_CONTINUATION_OPTIMIZER_STATE_HASH_MISMATCH";

    /// <summary>The number of bytes of the optimizer state did not match the written one.</summary>
    public const string OptimizerStateByteLengthMismatchCode =
        "SFT_CONTINUATION_OPTIMIZER_STATE_BYTE_LENGTH_MISMATCH";

    /// <summary>The hash of the generator state did not match the written one.</summary>
    public const string RandomStateHashMismatchCode =
        "SFT_CONTINUATION_RANDOM_STATE_HASH_MISMATCH";

    /// <summary>The number of bytes of the generator state did not match the written one.</summary>
    public const string RandomStateByteLengthMismatchCode =
        "SFT_CONTINUATION_RANDOM_STATE_BYTE_LENGTH_MISMATCH";

    /// <summary>The framing of the material is not recognized or did not match the expected one.</summary>
    public const string FramingMismatchCode = "SFT_CONTINUATION_FRAMING_MISMATCH";

    /// <summary>The objective mode is not recognized or did not match the expected one.</summary>
    public const string TargetModeMismatchCode =
        "SFT_CONTINUATION_TARGET_MODE_MISMATCH";

    /// <summary>The scheduler policy is not equal to "a new session".</summary>
    public const string SchedulerPolicyInvalidCode =
        "SFT_CONTINUATION_SCHEDULER_POLICY_INVALID";

    /// <summary>The two step scales are not consistent with each other.</summary>
    public const string StepScaleInvalidCode = "SFT_CONTINUATION_STEP_SCALE_INVALID";

    /// <summary>The bytes of one of the states are unfit for the description.</summary>
    public const string StateBytesInvalidCode =
        "SFT_CONTINUATION_STATE_BYTES_INVALID";

    // The byte limit of the continuation description itself on assembly and on read.
    // The limit is exposed inside the assembly because the layer of names and bytes
    // must measure the same part by the same numbers, and not introduce a second pair of limits.
    internal const long MaximumDescriptorUtf8Bytes = 1L * 1024L * 1024L;

    // The byte limit of the optimizer state: the same order as that of its format.
    internal const long MaximumOptimizerStateBytes = 1024L * 1024L * 1024L;

    // The byte limit of the random number generator state.
    internal const long MaximumRandomStateBytes = 16L * 1024L * 1024L;

    // The limit on the number of key names of the optimizer state.
    private const int MaximumOptimizerBindingKeyCount = 100_000;

    // The length limit of one key name: it repeats the limit of the portable format.
    private const int MaximumOptimizerBindingKeyByteLength = 1024;

    // The limit on the number of targets of the low-rank adapter.
    private const int MaximumLoraTargetModuleCount = 1024;

    // The length limit of the name of one target of the low-rank adapter.
    private const int MaximumLoraTargetModuleByteLength = 1024;

    // The nesting limit of the description: there is nothing deeper than the topology and the adapter.
    private const int DescriptorJsonMaxDepth = 8;

    // The field names of the description in canonical order: the write and the read go by them.
    private const string SchemaVersionProperty = "schemaVersion";
    private const string DomainProperty = "domain";
    private const string DesignPatternProperty = "designPattern";
    private const string ModelIdProperty = "modelId";
    private const string ModelVersionProperty = "modelVersion";
    private const string ParentCheckpointStepProperty = "parentCheckpointStep";
    private const string CheckpointStepProperty = "checkpointStep";
    private const string WeightsSha256Property = "weightsSha256";
    private const string OptimizerStepProperty = "optimizerStep";
    private const string OptimizerStateSha256Property = "optimizerStateSha256";
    private const string OptimizerStateByteLengthProperty =
        "optimizerStateByteLength";
    private const string OptimizerSettingsProperty = "optimizerSettings";
    private const string OptimizerBindingKeysProperty = "optimizerBindingKeys";
    private const string RandomStateSha256Property = "randomStateSha256";
    private const string RandomStateByteLengthProperty = "randomStateByteLength";
    private const string TokenizerSha256Property = "tokenizerSha256";
    private const string RuntimeConfigSha256Property = "runtimeConfigSha256";
    private const string TopologyProperty = "topology";
    private const string LoraProperty = "lora";
    private const string SealedDatasetManifestSha256Property =
        "sealedDatasetManifestSha256";
    private const string CursorProperty = "cursor";
    private const string TargetModeProperty = "targetMode";
    private const string MaterialFramingProperty = "materialFraming";
    private const string SchedulerPolicyProperty = "schedulerPolicy";

    // The field names of the optimizer settings inside their own nested object.
    private const string LearningRateProperty = "learningRate";
    private const string Beta1Property = "beta1";
    private const string Beta2Property = "beta2";
    private const string WeightDecayProperty = "weightDecay";
    private const string EpsilonProperty = "epsilon";
    private const string GradientClipNormProperty = "gradientClipNorm";

    // The field names of the model topology inside their own nested object.
    private const string VocabSizeProperty = "vocabSize";
    private const string ContextLengthProperty = "contextLength";
    private const string HiddenDimProperty = "hiddenDim";
    private const string LayerCountProperty = "layerCount";
    private const string HeadCountProperty = "headCount";
    private const string KeyValueHeadCountProperty = "keyValueHeadCount";
    private const string FeedForwardHiddenDimProperty = "feedForwardHiddenDim";
    private const string RopeThetaProperty = "ropeTheta";
    private const string RmsNormEpsilonProperty = "rmsNormEpsilon";

    // The field names of the low-rank adapter inside its own object.
    private const string RankProperty = "rank";
    private const string AlphaProperty = "alpha";
    private const string ScalingProperty = "scaling";
    private const string DropoutProperty = "dropout";
    private const string OrderedTargetModulesProperty = "orderedTargetModules";

    // The name of the hash inside the nested objects of the topology and of the adapter.
    private const string Sha256Property = "sha256";

    // The names by which the description could refer to its very own hash. Any of
    // them at the top level is a named rejection, not an unknown field.
    private static readonly string[] SelfHashPropertyNames =
    {
        "sha256",
        "selfsha256",
        "continuationsha256",
        "descriptorsha256",
        "manifestsha256",
    };

    // Strict parsing of the description: no comments, no trailing commas, with a
    // nesting limit.
    private static readonly JsonDocumentOptions DescriptorJsonDocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = DescriptorJsonMaxDepth,
    };

    /// <summary>
    /// Assembles the continuation description from parts that are already ready. The
    /// hashes and the numbers of bytes of both states are computed here over their own
    /// bytes, so the record cannot diverge from the bytes it was assembled from.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
        Create(
            string? domainSlug,
            string? designPatternSlug,
            string? modelIdSlug,
            string? modelVersion,
            int parentCheckpointStep,
            int checkpointStep,
            string? weightsSha256,
            int optimizerStep,
            ReadOnlyMemory<byte> optimizerStateBytes,
            RepositoryOwnedSupervisedOptimizerSettings? optimizerSettings,
            IReadOnlyList<string>? orderedOptimizerBindingKeys,
            ReadOnlyMemory<byte> randomStateBytes,
            string? tokenizerSha256,
            string? runtimeConfigSha256,
            ModelConfigurationIdentity? topology,
            LoraConfigurationIdentity? lora,
            string? sealedDatasetManifestSha256,
            int cursor,
            SupervisedTargetMode targetMode,
            RepositoryOwnedSupervisedMaterialFraming materialFraming)
    {
        // The parts of the path are checked by exactly the same slug check as the layout.
        if (!IsValidSlug(domainSlug)
            || !IsValidSlug(designPatternSlug)
            || !IsValidSlug(modelIdSlug)
            || !IsValidSlug(modelVersion))
        {
            return InvalidAddress<RepositoryOwnedSupervisedContinuationDescriptor>();
        }

        // The bytes of the optimizer state must be non-empty and within their own limit.
        if (optimizerStateBytes.Length <= 0
            || optimizerStateBytes.Length > MaximumOptimizerStateBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Байты состояния оптимизатора выходят за предел описания.",
                    StateBytesInvalidCode);
        }

        // The bytes of the generator state must also be non-empty and within the limit.
        if (randomStateBytes.Length <= 0
            || randomStateBytes.Length > MaximumRandomStateBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Байты состояния генератора случайных чисел выходят за предел описания.",
                    StateBytesInvalidCode);
        }

        // The hash of the optimizer state is computed over its exact bytes.
        var optimizerStateSha256 = Sha256Hex(optimizerStateBytes.Span);
        // The hash of the generator state is computed over its exact bytes.
        var randomStateSha256 = Sha256Hex(randomStateBytes.Span);
        // The assembled description is checked by the same validator as the read one.
        var descriptor = new RepositoryOwnedSupervisedContinuationDescriptor(
            SchemaVersionName,
            domainSlug!,
            designPatternSlug!,
            modelIdSlug!,
            modelVersion!,
            parentCheckpointStep,
            checkpointStep,
            weightsSha256!,
            optimizerStep,
            optimizerStateSha256,
            optimizerStateBytes.Length,
            optimizerSettings!,
            orderedOptimizerBindingKeys is null
                ? Array.Empty<string>()
                : orderedOptimizerBindingKeys.ToArray(),
            randomStateSha256,
            randomStateBytes.Length,
            tokenizerSha256!,
            runtimeConfigSha256!,
            topology!,
            lora!,
            sealedDatasetManifestSha256!,
            cursor,
            targetMode,
            materialFraming,
            RepositoryOwnedSupervisedSchedulerPolicy.NewSession);
        // The composition check is one and the same for the assembly and for the strict read.
        var validation = Validate(descriptor);
        if (validation is not null)
            return validation;

        // The continuation description is assembled as a whole.
        return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>.Ok(
            descriptor);
    }

    /// <summary>
    /// Writes the canonical bytes of the continuation description in a fixed order of
    /// fields. There is no hash of the record itself among these fields.
    /// </summary>
    public static OperationResult<byte[]> WriteCanonicalBytes(
        RepositoryOwnedSupervisedContinuationDescriptor? descriptor)
    {
        // With no description there is nothing to write, and this is a request error.
        if (descriptor is null)
        {
            return OperationResult<byte[]>.Fail(
                "Канонические байты требуют самого описания продолжения.",
                DocumentInvalidCode);
        }

        // The composition of the description is checked before the write, not after it.
        var validation = Validate(descriptor);
        if (validation is not null)
            return validation.MapError<byte[]>();

        // The framing of the material must be recognized: a nameless one is not written.
        var framingName = ToMaterialFramingName(descriptor.MaterialFraming);
        // The objective mode must also be recognized.
        var targetModeName = ToTargetModeName(descriptor.TargetMode);
        // The scheduler policy must be recognized.
        var schedulerPolicyName = ToSchedulerPolicyName(descriptor.SchedulerPolicy);
        // An unrecognized name of any of the three is not written by the description.
        if (framingName is null
            || targetModeName is null
            || schedulerPolicyName is null)
        {
            return OperationResult<byte[]>.Fail(
                "Описание требует распознанных рамки подачи, режима целей и политики планировщика.",
                DocumentInvalidCode);
        }

        try
        {
            // The stream assembles the bytes of the description.
            using var buffer = new MemoryStream();
            // The description is written without indentation, with a check of document validity.
            using (var writer = new Utf8JsonWriter(
                buffer,
                new JsonWriterOptions { Indented = false, SkipValidation = false }))
            {
                // The object of the description is opened.
                writer.WriteStartObject();
                // The version name of the description stands as the first field.
                writer.WriteString(SchemaVersionProperty, descriptor.SchemaVersion);
                // The domain of the continuation.
                writer.WriteString(DomainProperty, descriptor.DomainSlug);
                // The design pattern.
                writer.WriteString(
                    DesignPatternProperty,
                    descriptor.DesignPatternSlug);
                // The model identity.
                writer.WriteString(ModelIdProperty, descriptor.ModelIdSlug);
                // The model version.
                writer.WriteString(ModelVersionProperty, descriptor.ModelVersion);
                // The parent step in the scale of the checkpoint store.
                writer.WriteNumber(
                    ParentCheckpointStepProperty,
                    descriptor.ParentCheckpointStep);
                // The step of this checkpoint in that same scale of the store.
                writer.WriteNumber(CheckpointStepProperty, descriptor.CheckpointStep);
                // The hash of the weights of the continuation.
                writer.WriteString(WeightsSha256Property, descriptor.WeightsSha256);
                // The optimizer step in its very own scale.
                writer.WriteNumber(OptimizerStepProperty, descriptor.OptimizerStep);
                // The hash of the bytes of the optimizer state.
                writer.WriteString(
                    OptimizerStateSha256Property,
                    descriptor.OptimizerStateSha256);
                // The number of bytes of the optimizer state.
                writer.WriteNumber(
                    OptimizerStateByteLengthProperty,
                    descriptor.OptimizerStateByteLength);
                // The optimizer settings as their own nested object.
                writer.WriteStartObject(OptimizerSettingsProperty);
                // The learning rate.
                writer.WriteNumber(
                    LearningRateProperty,
                    descriptor.OptimizerSettings.LearningRate);
                // The smoothing coefficient of the first moment.
                writer.WriteNumber(Beta1Property, descriptor.OptimizerSettings.Beta1);
                // The smoothing coefficient of the second moment.
                writer.WriteNumber(Beta2Property, descriptor.OptimizerSettings.Beta2);
                // The weight decay.
                writer.WriteNumber(
                    WeightDecayProperty,
                    descriptor.OptimizerSettings.WeightDecay);
                // The addend in the denominator of the step.
                writer.WriteNumber(
                    EpsilonProperty,
                    descriptor.OptimizerSettings.Epsilon);
                // The limit of the gradient norm.
                writer.WriteNumber(
                    GradientClipNormProperty,
                    descriptor.OptimizerSettings.GradientClipNorm);
                // The optimizer settings are closed.
                writer.WriteEndObject();
                // The names of the keys of the optimizer state in their order.
                writer.WriteStartArray(OptimizerBindingKeysProperty);
                // Every key name is written as a whole and in its own place in the order.
                foreach (var key in descriptor.OrderedOptimizerBindingKeys)
                    writer.WriteStringValue(key);
                // The list of key names is closed.
                writer.WriteEndArray();
                // The hash of the bytes of the random number generator state.
                writer.WriteString(
                    RandomStateSha256Property,
                    descriptor.RandomStateSha256);
                // The number of bytes of the random number generator state.
                writer.WriteNumber(
                    RandomStateByteLengthProperty,
                    descriptor.RandomStateByteLength);
                // The hash of the vocabulary.
                writer.WriteString(
                    TokenizerSha256Property,
                    descriptor.TokenizerSha256);
                // The hash of the runtime settings.
                writer.WriteString(
                    RuntimeConfigSha256Property,
                    descriptor.RuntimeConfigSha256);
                // The topology of the model as its own nested object.
                writer.WriteStartObject(TopologyProperty);
                // The vocabulary size of the model.
                writer.WriteNumber(VocabSizeProperty, descriptor.Topology.VocabSize);
                // The window of the model.
                writer.WriteNumber(
                    ContextLengthProperty,
                    descriptor.Topology.ContextLen);
                // The size of the hidden state.
                writer.WriteNumber(HiddenDimProperty, descriptor.Topology.HiddenDim);
                // The number of layers.
                writer.WriteNumber(LayerCountProperty, descriptor.Topology.NumLayers);
                // The number of attention heads.
                writer.WriteNumber(HeadCountProperty, descriptor.Topology.NumHeads);
                // The number of key and value heads.
                writer.WriteNumber(
                    KeyValueHeadCountProperty,
                    descriptor.Topology.NumKvHeads);
                // The size of the hidden layer of the forward pass.
                writer.WriteNumber(
                    FeedForwardHiddenDimProperty,
                    descriptor.Topology.FfnHiddenDim);
                // The base of the rotary encoding of positions.
                writer.WriteNumber(RopeThetaProperty, descriptor.Topology.RopeTheta);
                // The addend of the root mean square normalization.
                writer.WriteNumber(
                    RmsNormEpsilonProperty,
                    descriptor.Topology.RmsNormEps);
                // The own hash of the topology.
                writer.WriteString(Sha256Property, descriptor.Topology.Sha256);
                // The topology is closed.
                writer.WriteEndObject();
                // The low-rank adapter as its own nested object.
                writer.WriteStartObject(LoraProperty);
                // The rank of the adapter.
                writer.WriteNumber(RankProperty, descriptor.Lora.Rank);
                // The multiplier of the adapter.
                writer.WriteNumber(AlphaProperty, descriptor.Lora.Alpha);
                // The resulting scaling of the adapter.
                writer.WriteNumber(ScalingProperty, descriptor.Lora.Scaling);
                // The fraction of connections dropped during training.
                writer.WriteNumber(DropoutProperty, descriptor.Lora.Dropout);
                // The targets of the adapter in their order.
                writer.WriteStartArray(OrderedTargetModulesProperty);
                // Every target is written as a whole and in its own place in the order.
                foreach (var module in descriptor.Lora.OrderedTargetModules)
                    writer.WriteStringValue(module);
                // The list of targets is closed.
                writer.WriteEndArray();
                // The own hash of the settings of the adapter.
                writer.WriteString(Sha256Property, descriptor.Lora.Sha256);
                // The adapter is closed.
                writer.WriteEndObject();
                // The hash of the manifest of the sealed lesson set.
                writer.WriteString(
                    SealedDatasetManifestSha256Property,
                    descriptor.SealedDatasetManifestSha256);
                // The cursor of the sealed set.
                writer.WriteNumber(CursorProperty, descriptor.Cursor);
                // The objective mode by its own name.
                writer.WriteString(TargetModeProperty, targetModeName);
                // The framing of the material by its own name.
                writer.WriteString(MaterialFramingProperty, framingName);
                // The scheduler policy by its own name; there is no hash of the record itself.
                writer.WriteString(SchedulerPolicyProperty, schedulerPolicyName);
                // The object of the description is closed.
                writer.WriteEndObject();
                // The write is flushed into the stream.
                writer.Flush();
            }

            // The ready bytes of the continuation description.
            var bytes = buffer.ToArray();
            // The assembled bytes must fit into the limit of the description.
            if (bytes.LongLength > MaximumDescriptorUtf8Bytes)
            {
                return OperationResult<byte[]>.Fail(
                    "Описание продолжения выходит за предел своих байтов.",
                    DocumentInvalidCode);
            }

            // The bytes of the description are returned to the caller as they are, without a write to disk.
            return OperationResult<byte[]>.Ok(bytes);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure is a request rejection and not an exception thrown outwards.
            return OperationResult<byte[]>.Fail(
                "Канонические байты описания продолжения не могут быть собраны.",
                DocumentInvalidCode);
        }
    }

    /// <summary>
    /// Strictly reads the continuation description from the presented bytes and checks
    /// it against the presented bytes of the optimizer state and of the random number
    /// generator state. It rejects with named codes on a mismatch of the hash or of the
    /// number of bytes of either of the two states, an unfit part of the path or domain,
    /// a mismatch of the framing of the material, a mismatch of the objective mode, a
    /// scheduler policy not equal to "a new session", and any unknown field.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
        ReadStrict(
            ReadOnlyMemory<byte> descriptorUtf8Bytes,
            ReadOnlyMemory<byte> presentedOptimizerStateBytes,
            ReadOnlyMemory<byte> presentedRandomStateBytes,
            RepositoryOwnedSupervisedMaterialFraming expectedMaterialFraming,
            SupervisedTargetMode expectedTargetMode)
    {
        // The expected framing of the material must be recognized.
        if (ToMaterialFramingName(expectedMaterialFraming) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Ожидаемая рамка подачи учебного материала не распознана.",
                    FramingMismatchCode);
        }

        // The expected objective mode must also be recognized.
        if (ToTargetModeName(expectedTargetMode) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Ожидаемый режим целей обучения не распознан.",
                    TargetModeMismatchCode);
        }

        // The presented bytes of the optimizer state must be within the limit.
        if (presentedOptimizerStateBytes.Length <= 0
            || presentedOptimizerStateBytes.Length > MaximumOptimizerStateBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Предъявленные байты состояния оптимизатора выходят за предел чтения.",
                    StateBytesInvalidCode);
        }

        // The presented bytes of the generator state must also be within the limit.
        if (presentedRandomStateBytes.Length <= 0
            || presentedRandomStateBytes.Length > MaximumRandomStateBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Предъявленные байты состояния генератора выходят за предел чтения.",
                    StateBytesInvalidCode);
        }

        // The description is parsed strictly: unknown fields and a self-hash are not taken.
        var parsed = Parse(descriptorUtf8Bytes);
        if (!parsed.IsSuccess || parsed.Value is null)
            return parsed;

        // The read continuation description.
        var descriptor = parsed.Value;
        // The framing of the description must coincide with the framing expected by the consumer.
        if (descriptor.MaterialFraming != expectedMaterialFraming)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Рамка подачи материала в описании не совпадает с ожидаемой.",
                    FramingMismatchCode);
        }

        // The objective mode of the description must coincide with the mode expected by the consumer.
        if (descriptor.TargetMode != expectedTargetMode)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Режим целей в описании не совпадает с ожидаемым.",
                    TargetModeMismatchCode);
        }

        // The number of bytes of the optimizer state is checked before its hash, so that
        // a mismatch of the length is rejected by its very own code, and not by the code
        // of the hash.
        if (descriptor.OptimizerStateByteLength
            != presentedOptimizerStateBytes.Length)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Число байтов состояния оптимизатора не совпадает с описанием.",
                    OptimizerStateByteLengthMismatchCode);
        }

        // The hash of the optimizer state is checked over the presented bytes.
        if (!StringComparer.Ordinal.Equals(
                descriptor.OptimizerStateSha256,
                Sha256Hex(presentedOptimizerStateBytes.Span)))
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Отпечаток состояния оптимизатора не совпадает с описанием.",
                    OptimizerStateHashMismatchCode);
        }

        // The number of bytes of the generator state is checked the same way, before its hash.
        if (descriptor.RandomStateByteLength != presentedRandomStateBytes.Length)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Число байтов состояния генератора не совпадает с описанием.",
                    RandomStateByteLengthMismatchCode);
        }

        // The hash of the generator state is checked over the presented bytes.
        if (!StringComparer.Ordinal.Equals(
                descriptor.RandomStateSha256,
                Sha256Hex(presentedRandomStateBytes.Span)))
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Отпечаток состояния генератора не совпадает с описанием.",
                    RandomStateHashMismatchCode);
        }

        // The description is read and has come together with the presented bytes of both states.
        return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>.Ok(
            descriptor);
    }

    // Strictly parses the continuation description from the presented bytes.
    private static OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
        Parse(ReadOnlyMemory<byte> descriptorUtf8Bytes)
    {
        // An empty or oversized description is not parsed.
        if (descriptorUtf8Bytes.Length <= 0
            || descriptorUtf8Bytes.Length > MaximumDescriptorUtf8Bytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Предъявленное описание продолжения выходит за предел чтения.",
                    DocumentInvalidCode);
        }

        try
        {
            // The description is parsed by strict parsing rules.
            using var document = JsonDocument.Parse(
                descriptorUtf8Bytes,
                DescriptorJsonDocumentOptions);
            // The description must be an object and not a list or a number.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Описание продолжения обязано быть объектом.",
                        DocumentInvalidCode);
            }

            // The root object of the description.
            var root = document.RootElement;
            // The fields are checked before the values are read: the self-hash is named separately.
            foreach (var property in root.EnumerateObject())
            {
                // A hash of the record itself inside it would make the hash recursive.
                if (IsSelfHashPropertyName(property.Name))
                {
                    return OperationResult<
                            RepositoryOwnedSupervisedContinuationDescriptor>
                        .Fail(
                            "Описание продолжения не содержит отпечатка самого себя.",
                            SelfHashForbiddenCode);
                }

                // A field outside the canonical composition of the description is not accepted silently.
                if (!IsKnownDescriptorProperty(property.Name))
                {
                    return OperationResult<
                            RepositoryOwnedSupervisedContinuationDescriptor>
                        .Fail(
                            "Описание продолжения содержит неизвестное поле.",
                            UnknownPropertyCode);
                }
            }

            // The version name of the description must be exactly its own.
            if (!TryReadString(root, SchemaVersionProperty, out var schemaVersion)
                || !StringComparer.Ordinal.Equals(schemaVersion, SchemaVersionName))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Имя версии описания продолжения не совпадает с собственным.",
                        DocumentInvalidCode);
            }

            // The parts of the path are read as strings and checked by the slug check.
            if (!TryReadString(root, DomainProperty, out var domainSlug)
                || !TryReadString(
                    root,
                    DesignPatternProperty,
                    out var designPatternSlug)
                || !TryReadString(root, ModelIdProperty, out var modelIdSlug)
                || !TryReadString(root, ModelVersionProperty, out var modelVersion))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Описание требует предмета, образца проектирования, модели и версии.",
                        DocumentInvalidCode);
            }

            // The steps of both scales are read as integers.
            if (!TryReadInt32(
                    root,
                    ParentCheckpointStepProperty,
                    out var parentCheckpointStep)
                || !TryReadInt32(root, CheckpointStepProperty, out var checkpointStep)
                || !TryReadInt32(root, OptimizerStepProperty, out var optimizerStep)
                || !TryReadInt32(root, CursorProperty, out var cursor))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Описание требует шагов обеих шкал и курсора.",
                        DocumentInvalidCode);
            }

            // The hashes and the numbers of bytes of the states are read by their own kinds of values.
            if (!TryReadString(root, WeightsSha256Property, out var weightsSha256)
                || !TryReadString(
                    root,
                    OptimizerStateSha256Property,
                    out var optimizerStateSha256)
                || !TryReadInt64(
                    root,
                    OptimizerStateByteLengthProperty,
                    out var optimizerStateByteLength)
                || !TryReadString(
                    root,
                    RandomStateSha256Property,
                    out var randomStateSha256)
                || !TryReadInt64(
                    root,
                    RandomStateByteLengthProperty,
                    out var randomStateByteLength)
                || !TryReadString(
                    root,
                    TokenizerSha256Property,
                    out var tokenizerSha256)
                || !TryReadString(
                    root,
                    RuntimeConfigSha256Property,
                    out var runtimeConfigSha256)
                || !TryReadString(
                    root,
                    SealedDatasetManifestSha256Property,
                    out var sealedDatasetManifestSha256))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Описание требует отпечатков весов, состояний, словаря, среды и набора.",
                        DocumentInvalidCode);
            }

            // The objective mode is read by its own name, without a silent default.
            if (!TryReadString(root, TargetModeProperty, out var targetModeName)
                || !TryParseTargetMode(targetModeName, out var targetMode))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Режим целей в описании не распознан.",
                        TargetModeMismatchCode);
            }

            // The framing of the material is read by its own name, without a silent default.
            if (!TryReadString(root, MaterialFramingProperty, out var framingName)
                || !TryParseMaterialFraming(framingName, out var materialFraming))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Рамка подачи материала в описании не распознана.",
                        FramingMismatchCode);
            }

            // The scheduler policy is read by its own name and must be a new session.
            if (!TryReadString(
                    root,
                    SchedulerPolicyProperty,
                    out var schedulerPolicyName)
                || !TryParseSchedulerPolicy(
                    schedulerPolicyName,
                    out var schedulerPolicy))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedContinuationDescriptor>
                    .Fail(
                        "Политика планировщика в описании не равна новой сессии.",
                        SchedulerPolicyInvalidCode);
            }

            // The optimizer settings are read as their own nested object.
            var optimizerSettings = ReadOptimizerSettings(root);
            if (!optimizerSettings.IsSuccess || optimizerSettings.Value is null)
            {
                return optimizerSettings
                    .MapError<RepositoryOwnedSupervisedContinuationDescriptor>();
            }

            // The names of the keys of the optimizer state are read as a list of strings.
            var bindingKeys = ReadOptimizerBindingKeys(root);
            if (!bindingKeys.IsSuccess || bindingKeys.Value is null)
            {
                return bindingKeys
                    .MapError<RepositoryOwnedSupervisedContinuationDescriptor>();
            }

            // The topology of the model is read as its own nested object.
            var topology = ReadTopology(root);
            if (!topology.IsSuccess || topology.Value is null)
            {
                return topology
                    .MapError<RepositoryOwnedSupervisedContinuationDescriptor>();
            }

            // The settings of the adapter are read as their own nested object.
            var lora = ReadLora(root);
            if (!lora.IsSuccess || lora.Value is null)
            {
                return lora
                    .MapError<RepositoryOwnedSupervisedContinuationDescriptor>();
            }

            // The read description is assembled in the same form as the written one.
            var descriptor = new RepositoryOwnedSupervisedContinuationDescriptor(
                schemaVersion!,
                domainSlug!,
                designPatternSlug!,
                modelIdSlug!,
                modelVersion!,
                parentCheckpointStep,
                checkpointStep,
                weightsSha256!,
                optimizerStep,
                optimizerStateSha256!,
                optimizerStateByteLength,
                optimizerSettings.Value,
                bindingKeys.Value,
                randomStateSha256!,
                randomStateByteLength,
                tokenizerSha256!,
                runtimeConfigSha256!,
                topology.Value,
                lora.Value,
                sealedDatasetManifestSha256!,
                cursor,
                targetMode,
                materialFraming,
                schedulerPolicy);
            // The composition of the read description is checked by that same validator.
            var validation = Validate(descriptor);
            if (validation is not null)
                return validation;

            // The description is read as a whole and in canonical form.
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Ok(descriptor);
        }
        catch (JsonException)
        {
            // An unparsable description is a named rejection and not an exception thrown outwards.
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Описание продолжения не разбирается как строгий документ.",
                    DocumentInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a request rejection and not an exception thrown outwards.
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Описание продолжения не может быть прочитано.",
                    DocumentInvalidCode);
        }
    }

    // Checks the composition of the description: one and the same validator for assembly and read.
    private static OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>?
        Validate(RepositoryOwnedSupervisedContinuationDescriptor descriptor)
    {
        // The version name of the description must be its own.
        if (!StringComparer.Ordinal.Equals(
                descriptor.SchemaVersion,
                SchemaVersionName))
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Имя версии описания продолжения не совпадает с собственным.",
                    DocumentInvalidCode);
        }

        // The parts of the path are checked by the same slug check as the existing layout.
        if (!IsValidSlug(descriptor.DomainSlug)
            || !IsValidSlug(descriptor.DesignPatternSlug)
            || !IsValidSlug(descriptor.ModelIdSlug)
            || !IsValidSlug(descriptor.ModelVersion))
        {
            return InvalidAddress<RepositoryOwnedSupervisedContinuationDescriptor>();
        }

        // The scale of the store: the step of this point is exactly the parent step plus one.
        if (descriptor.ParentCheckpointStep < 0
            || descriptor.CheckpointStep < 1
            || descriptor.ParentCheckpointStep == int.MaxValue
            || descriptor.CheckpointStep != descriptor.ParentCheckpointStep + 1)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Шаг хранилища контрольных точек обязан быть шагом родителя плюс один.",
                    StepScaleInvalidCode);
        }

        // The optimizer scale is its own: there is no such thing as a negative number of updates.
        if (descriptor.OptimizerStep < 0)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Шаг оптимизатора обязан быть неотрицательным.",
                    StepScaleInvalidCode);
        }

        // The cursor of the sealed set cannot be negative.
        if (descriptor.Cursor < 0)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Курсор запечатанного набора обязан быть неотрицательным.",
                    DocumentInvalidCode);
        }

        // All five hashes of the description must be canonical hashes.
        if (!TrainingSourceProvenance.IsCanonicalSha256(descriptor.WeightsSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                descriptor.OptimizerStateSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                descriptor.RandomStateSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(descriptor.TokenizerSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                descriptor.RuntimeConfigSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                descriptor.SealedDatasetManifestSha256))
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Описание требует канонических отпечатков своих частей.",
                    DocumentInvalidCode);
        }

        // The numbers of bytes of both states must lie within their own limits.
        if (descriptor.OptimizerStateByteLength <= 0
            || descriptor.OptimizerStateByteLength > MaximumOptimizerStateBytes
            || descriptor.RandomStateByteLength <= 0
            || descriptor.RandomStateByteLength > MaximumRandomStateBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Числа байтов состояний выходят за пределы описания.",
                    StateBytesInvalidCode);
        }

        // The optimizer settings must be present and must be fit.
        if (descriptor.OptimizerSettings is null
            || !descriptor.OptimizerSettings.IsWellFormed)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Описание требует пригодных настроек оптимизатора.",
                    DocumentInvalidCode);
        }

        // The names of the keys of the optimizer state must be present and must be fit.
        var bindingKeys = ValidateNameSequence(
            descriptor.OrderedOptimizerBindingKeys,
            MaximumOptimizerBindingKeyCount,
            MaximumOptimizerBindingKeyByteLength);
        if (bindingKeys is not null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Имена ключей состояния оптимизатора непригодны: " + bindingKeys,
                    DocumentInvalidCode);
        }

        // The topology must be present and must be fit by its sizes and its hash.
        var topologyProblem = ValidateTopology(descriptor.Topology);
        if (topologyProblem is not null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Топология модели в описании непригодна: " + topologyProblem,
                    DocumentInvalidCode);
        }

        // The settings of the adapter must be present and must be fit.
        var loraProblem = ValidateLora(descriptor.Lora);
        if (loraProblem is not null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Настройки низкорангового приспособления непригодны: " + loraProblem,
                    DocumentInvalidCode);
        }

        // The framing of the material, the objective mode and the scheduler policy must have names.
        if (ToMaterialFramingName(descriptor.MaterialFraming) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Рамка подачи материала в описании не распознана.",
                    FramingMismatchCode);
        }

        // The objective mode must be recognized.
        if (ToTargetModeName(descriptor.TargetMode) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Режим целей в описании не распознан.",
                    TargetModeMismatchCode);
        }

        // The scheduler policy must be exactly a new session.
        if (descriptor.SchedulerPolicy
            != RepositoryOwnedSupervisedSchedulerPolicy.NewSession)
        {
            return OperationResult<RepositoryOwnedSupervisedContinuationDescriptor>
                .Fail(
                    "Политика планировщика в описании не равна новой сессии.",
                    SchedulerPolicyInvalidCode);
        }

        // The composition of the description passed the check: there is no rejection.
        return null;
    }

    // Reads the optimizer settings from their own nested object.
    private static OperationResult<RepositoryOwnedSupervisedOptimizerSettings>
        ReadOptimizerSettings(JsonElement root)
    {
        // The optimizer settings must be a nested object.
        if (!root.TryGetProperty(OptimizerSettingsProperty, out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "Описание требует настроек оптимизатора.",
                DocumentInvalidCode);
        }

        // Inside the settings only the six named fields are allowed.
        foreach (var property in element.EnumerateObject())
        {
            // An unknown field of the settings is not accepted silently.
            if (!StringComparer.Ordinal.Equals(property.Name, LearningRateProperty)
                && !StringComparer.Ordinal.Equals(property.Name, Beta1Property)
                && !StringComparer.Ordinal.Equals(property.Name, Beta2Property)
                && !StringComparer.Ordinal.Equals(property.Name, WeightDecayProperty)
                && !StringComparer.Ordinal.Equals(property.Name, EpsilonProperty)
                && !StringComparer.Ordinal.Equals(
                    property.Name,
                    GradientClipNormProperty))
            {
                return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>
                    .Fail(
                        "Настройки оптимизатора содержат неизвестное поле.",
                        UnknownPropertyCode);
            }
        }

        // All six numbers are read as numbers and must be finite.
        if (!TryReadSingle(element, LearningRateProperty, out var learningRate)
            || !TryReadSingle(element, Beta1Property, out var beta1)
            || !TryReadSingle(element, Beta2Property, out var beta2)
            || !TryReadSingle(element, WeightDecayProperty, out var weightDecay)
            || !TryReadSingle(element, EpsilonProperty, out var epsilon)
            || !TryReadSingle(
                element,
                GradientClipNormProperty,
                out var gradientClipNorm))
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "Настройки оптимизатора требуют всех шести конечных чисел.",
                DocumentInvalidCode);
        }

        // The read optimizer settings.
        var settings = new RepositoryOwnedSupervisedOptimizerSettings(
            learningRate,
            beta1,
            beta2,
            weightDecay,
            epsilon,
            gradientClipNorm);
        // Unfit settings are not accepted by the description.
        if (!settings.IsWellFormed)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "Настройки оптимизатора в описании непригодны.",
                DocumentInvalidCode);
        }

        // The optimizer settings are read as a whole.
        return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Ok(
            settings);
    }

    // Reads the names of the keys of the optimizer state in their order.
    private static OperationResult<IReadOnlyList<string>> ReadOptimizerBindingKeys(
        JsonElement root)
        => ReadNameSequence(
            root,
            OptimizerBindingKeysProperty,
            MaximumOptimizerBindingKeyCount,
            MaximumOptimizerBindingKeyByteLength,
            "Описание требует имён ключей состояния оптимизатора.");

    // Reads the topology of the model from its nested object.
    private static OperationResult<ModelConfigurationIdentity> ReadTopology(
        JsonElement root)
    {
        // The topology must be a nested object.
        if (!root.TryGetProperty(TopologyProperty, out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<ModelConfigurationIdentity>.Fail(
                "Описание требует топологии модели.",
                DocumentInvalidCode);
        }

        // Inside the topology only its ten named fields are allowed.
        foreach (var property in element.EnumerateObject())
        {
            // An unknown field of the topology is not accepted silently.
            if (!IsKnownTopologyProperty(property.Name))
            {
                return OperationResult<ModelConfigurationIdentity>.Fail(
                    "Топология модели содержит неизвестное поле.",
                    UnknownPropertyCode);
            }
        }

        // The seven sizes are read as integers.
        if (!TryReadInt32(element, VocabSizeProperty, out var vocabSize)
            || !TryReadInt32(element, ContextLengthProperty, out var contextLength)
            || !TryReadInt32(element, HiddenDimProperty, out var hiddenDim)
            || !TryReadInt32(element, LayerCountProperty, out var layerCount)
            || !TryReadInt32(element, HeadCountProperty, out var headCount)
            || !TryReadInt32(
                element,
                KeyValueHeadCountProperty,
                out var keyValueHeadCount)
            || !TryReadInt32(
                element,
                FeedForwardHiddenDimProperty,
                out var feedForwardHiddenDim))
        {
            return OperationResult<ModelConfigurationIdentity>.Fail(
                "Топология модели требует всех своих размеров.",
                DocumentInvalidCode);
        }

        // The two floating-point numbers are read by their own values.
        if (!TryReadSingle(element, RopeThetaProperty, out var ropeTheta)
            || !TryReadSingle(element, RmsNormEpsilonProperty, out var rmsNormEpsilon))
        {
            return OperationResult<ModelConfigurationIdentity>.Fail(
                "Топология модели требует конечных чисел кодирования и нормировки.",
                DocumentInvalidCode);
        }

        // The own hash of the topology is read as a string.
        if (!TryReadString(element, Sha256Property, out var sha256))
        {
            return OperationResult<ModelConfigurationIdentity>.Fail(
                "Топология модели требует своего отпечатка.",
                DocumentInvalidCode);
        }

        // The read topology of the model.
        var topology = new ModelConfigurationIdentity(
            vocabSize,
            contextLength,
            hiddenDim,
            layerCount,
            headCount,
            keyValueHeadCount,
            feedForwardHiddenDim,
            ropeTheta,
            rmsNormEpsilon,
            sha256!);
        // An unfit topology is not accepted by the description.
        var problem = ValidateTopology(topology);
        if (problem is not null)
        {
            return OperationResult<ModelConfigurationIdentity>.Fail(
                "Топология модели в описании непригодна: " + problem,
                DocumentInvalidCode);
        }

        // The topology is read as a whole.
        return OperationResult<ModelConfigurationIdentity>.Ok(topology);
    }

    // Reads the settings of the low-rank adapter from its nested object.
    private static OperationResult<LoraConfigurationIdentity> ReadLora(
        JsonElement root)
    {
        // The adapter must be a nested object.
        if (!root.TryGetProperty(LoraProperty, out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<LoraConfigurationIdentity>.Fail(
                "Описание требует настроек низкорангового приспособления.",
                DocumentInvalidCode);
        }

        // Inside the adapter only its six named fields are allowed.
        foreach (var property in element.EnumerateObject())
        {
            // An unknown field of the adapter is not accepted silently.
            if (!StringComparer.Ordinal.Equals(property.Name, RankProperty)
                && !StringComparer.Ordinal.Equals(property.Name, AlphaProperty)
                && !StringComparer.Ordinal.Equals(property.Name, ScalingProperty)
                && !StringComparer.Ordinal.Equals(property.Name, DropoutProperty)
                && !StringComparer.Ordinal.Equals(
                    property.Name,
                    OrderedTargetModulesProperty)
                && !StringComparer.Ordinal.Equals(property.Name, Sha256Property))
            {
                return OperationResult<LoraConfigurationIdentity>.Fail(
                    "Настройки приспособления содержат неизвестное поле.",
                    UnknownPropertyCode);
            }
        }

        // The rank is read as an integer.
        if (!TryReadInt32(element, RankProperty, out var rank))
        {
            return OperationResult<LoraConfigurationIdentity>.Fail(
                "Настройки приспособления требуют ранга.",
                DocumentInvalidCode);
        }

        // The three floating-point numbers are read by their own values.
        if (!TryReadSingle(element, AlphaProperty, out var alpha)
            || !TryReadSingle(element, ScalingProperty, out var scaling)
            || !TryReadSingle(element, DropoutProperty, out var dropout))
        {
            return OperationResult<LoraConfigurationIdentity>.Fail(
                "Настройки приспособления требуют конечных чисел множителя и доли.",
                DocumentInvalidCode);
        }

        // The own hash of the settings of the adapter is read as a string.
        if (!TryReadString(element, Sha256Property, out var sha256))
        {
            return OperationResult<LoraConfigurationIdentity>.Fail(
                "Настройки приспособления требуют своего отпечатка.",
                DocumentInvalidCode);
        }

        // The targets of the adapter are read as a list of names in their order.
        var modules = ReadNameSequence(
            element,
            OrderedTargetModulesProperty,
            MaximumLoraTargetModuleCount,
            MaximumLoraTargetModuleByteLength,
            "Настройки приспособления требуют списка своих целей.");
        if (!modules.IsSuccess || modules.Value is null)
            return modules.MapError<LoraConfigurationIdentity>();

        // The read settings of the adapter.
        var lora = new LoraConfigurationIdentity(
            rank,
            alpha,
            scaling,
            dropout,
            modules.Value,
            sha256!);
        // Unfit settings of the adapter are not accepted by the description.
        var problem = ValidateLora(lora);
        if (problem is not null)
        {
            return OperationResult<LoraConfigurationIdentity>.Fail(
                "Настройки приспособления в описании непригодны: " + problem,
                DocumentInvalidCode);
        }

        // The settings of the adapter are read as a whole.
        return OperationResult<LoraConfigurationIdentity>.Ok(lora);
    }

    // Reads a sequence of names from the named list, preserving its order.
    private static OperationResult<IReadOnlyList<string>> ReadNameSequence(
        JsonElement element,
        string propertyName,
        int maximumCount,
        int maximumByteLength,
        string missingMessage)
    {
        // The sequence of names must be a list.
        if (!element.TryGetProperty(propertyName, out var sequence)
            || sequence.ValueKind != JsonValueKind.Array)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                missingMessage,
                DocumentInvalidCode);
        }

        // An empty or overlong list is unfit.
        var count = sequence.GetArrayLength();
        if (count <= 0 || count > maximumCount)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                missingMessage,
                DocumentInvalidCode);
        }

        // The names are gathered in their own order.
        var names = new string[count];
        // The place in the sequence that is being read right now.
        var index = 0;
        // The names are read in the order of the list.
        foreach (var item in sequence.EnumerateArray())
        {
            // A name must be a string and not a number or an object.
            if (item.ValueKind != JsonValueKind.String)
            {
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "Имя в последовательности описания обязано быть строкой.",
                    DocumentInvalidCode);
            }

            // The value of the name at this place.
            names[index] = item.GetString() ?? string.Empty;
            // The next place of the sequence.
            index++;
        }

        // The composition of the sequence is checked by the same rules as on assembly.
        var problem = ValidateNameSequence(names, maximumCount, maximumByteLength);
        if (problem is not null)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "Последовательность имён в описании непригодна: " + problem,
                DocumentInvalidCode);
        }

        // The sequence of names is read as a whole.
        return OperationResult<IReadOnlyList<string>>.Ok(Array.AsReadOnly(names));
    }

    // Checks the sequence of names: non-empty, without repetitions, within the limits.
    private static string? ValidateNameSequence(
        IReadOnlyList<string>? names,
        int maximumCount,
        int maximumByteLength)
    {
        // An absent, empty or overlong sequence is unfit.
        if (names is null || names.Count == 0 || names.Count > maximumCount)
            return "список отсутствует, пуст или выходит за предел числа имён";

        // A repeated name would make the sequence ambiguous.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        // The names are checked in order.
        foreach (var name in names)
        {
            // An empty name, a name framed by spaces or a control name is unfit.
            if (string.IsNullOrWhiteSpace(name)
                || !StringComparer.Ordinal.Equals(name, name.Trim())
                || name.Any(char.IsControl))
            {
                return "имя пусто, обрамлено пробелами или содержит управляющий знак";
            }

            // An overlong name does not fit into its own field.
            if (Encoding.UTF8.GetByteCount(name) > maximumByteLength)
                return "имя выходит за предел своей длины";

            // A repeated name is forbidden.
            if (!seen.Add(name))
                return "имя повторяется";
        }

        // The sequence of names is fit.
        return null;
    }

    // Checks the topology of the model: the sizes are positive, the hash is canonical.
    private static string? ValidateTopology(ModelConfigurationIdentity? topology)
    {
        // An absent topology is unfit.
        if (topology is null)
            return "топология отсутствует";

        // All seven sizes must be positive.
        if (topology.VocabSize <= 0
            || topology.ContextLen <= 0
            || topology.HiddenDim <= 0
            || topology.NumLayers <= 0
            || topology.NumHeads <= 0
            || topology.NumKvHeads <= 0
            || topology.FfnHiddenDim <= 0)
        {
            return "размер топологии не положителен";
        }

        // The base of the encoding of positions must be finite and positive.
        if (!float.IsFinite(topology.RopeTheta) || topology.RopeTheta <= 0f)
            return "основание кодирования позиций непригодно";

        // The addend of the normalization must be finite and positive.
        if (!float.IsFinite(topology.RmsNormEps) || topology.RmsNormEps <= 0f)
            return "добавка нормировки непригодна";

        // The hash of the topology must be a canonical hash.
        if (!TrainingSourceProvenance.IsCanonicalSha256(topology.Sha256))
            return "отпечаток топологии не канонический";

        // The topology is fit.
        return null;
    }

    // Checks the settings of the adapter: the rank, the numbers, the targets and the hash.
    private static string? ValidateLora(LoraConfigurationIdentity? lora)
    {
        // Absent settings of the adapter are unfit.
        if (lora is null)
            return "настройки отсутствуют";

        // The rank of the adapter must be positive.
        if (lora.Rank <= 0)
            return "ранг не положителен";

        // The multiplier and the scaling must be finite and positive.
        if (!float.IsFinite(lora.Alpha) || lora.Alpha <= 0f
            || !float.IsFinite(lora.Scaling) || lora.Scaling <= 0f)
        {
            return "множитель или масштабирование непригодны";
        }

        // The fraction of dropped connections must lie from zero to one.
        if (!float.IsFinite(lora.Dropout) || lora.Dropout < 0f || lora.Dropout >= 1f)
            return "доля выбрасываемых связей непригодна";

        // The hash of the settings must be a canonical hash.
        if (!TrainingSourceProvenance.IsCanonicalSha256(lora.Sha256))
            return "отпечаток настроек не канонический";

        // The targets of the adapter are checked by the same rules as the key names.
        return ValidateNameSequence(
            lora.OrderedTargetModules,
            MaximumLoraTargetModuleCount,
            MaximumLoraTargetModuleByteLength);
    }

    // Checks that the field name belongs to the canonical composition of the description.
    private static bool IsKnownDescriptorProperty(string name)
        => StringComparer.Ordinal.Equals(name, SchemaVersionProperty)
           || StringComparer.Ordinal.Equals(name, DomainProperty)
           || StringComparer.Ordinal.Equals(name, DesignPatternProperty)
           || StringComparer.Ordinal.Equals(name, ModelIdProperty)
           || StringComparer.Ordinal.Equals(name, ModelVersionProperty)
           || StringComparer.Ordinal.Equals(name, ParentCheckpointStepProperty)
           || StringComparer.Ordinal.Equals(name, CheckpointStepProperty)
           || StringComparer.Ordinal.Equals(name, WeightsSha256Property)
           || StringComparer.Ordinal.Equals(name, OptimizerStepProperty)
           || StringComparer.Ordinal.Equals(name, OptimizerStateSha256Property)
           || StringComparer.Ordinal.Equals(name, OptimizerStateByteLengthProperty)
           || StringComparer.Ordinal.Equals(name, OptimizerSettingsProperty)
           || StringComparer.Ordinal.Equals(name, OptimizerBindingKeysProperty)
           || StringComparer.Ordinal.Equals(name, RandomStateSha256Property)
           || StringComparer.Ordinal.Equals(name, RandomStateByteLengthProperty)
           || StringComparer.Ordinal.Equals(name, TokenizerSha256Property)
           || StringComparer.Ordinal.Equals(name, RuntimeConfigSha256Property)
           || StringComparer.Ordinal.Equals(name, TopologyProperty)
           || StringComparer.Ordinal.Equals(name, LoraProperty)
           || StringComparer.Ordinal.Equals(
               name,
               SealedDatasetManifestSha256Property)
           || StringComparer.Ordinal.Equals(name, CursorProperty)
           || StringComparer.Ordinal.Equals(name, TargetModeProperty)
           || StringComparer.Ordinal.Equals(name, MaterialFramingProperty)
           || StringComparer.Ordinal.Equals(name, SchedulerPolicyProperty);

    // Checks that the field name belongs to the canonical composition of the topology.
    private static bool IsKnownTopologyProperty(string name)
        => StringComparer.Ordinal.Equals(name, VocabSizeProperty)
           || StringComparer.Ordinal.Equals(name, ContextLengthProperty)
           || StringComparer.Ordinal.Equals(name, HiddenDimProperty)
           || StringComparer.Ordinal.Equals(name, LayerCountProperty)
           || StringComparer.Ordinal.Equals(name, HeadCountProperty)
           || StringComparer.Ordinal.Equals(name, KeyValueHeadCountProperty)
           || StringComparer.Ordinal.Equals(name, FeedForwardHiddenDimProperty)
           || StringComparer.Ordinal.Equals(name, RopeThetaProperty)
           || StringComparer.Ordinal.Equals(name, RmsNormEpsilonProperty)
           || StringComparer.Ordinal.Equals(name, Sha256Property);

    // Checks whether a top-level field name refers to the hash of the record itself.
    private static bool IsSelfHashPropertyName(string name)
    {
        // The comparison goes without regard to case: the spelling of the name plays no role.
        foreach (var forbidden in SelfHashPropertyNames)
        {
            // A match with any of the forbidden names is a self-hash.
            if (string.Equals(name, forbidden, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // The name does not refer to the hash of the record itself.
        return false;
    }

    // A part of the path is checked by exactly the same slug check as the artifact layout.
    private static bool IsValidSlug(string? value)
        => value is not null
           && RepositoryOwnedTrainingArtifactLayout.ValidateSlug(value);

    // Reads a string field of an object without accepting other kinds of values.
    private static bool TryReadString(
        JsonElement element,
        string propertyName,
        out string? value)
    {
        // The default value: there is no field.
        value = null;
        // The field must exist and be a string.
        if (!element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        // The value of the field as a string.
        value = property.GetString();
        // A missing value does not count as a string.
        return value is not null;
    }

    // Reads an integer field of an object without accepting fractional and string values.
    private static bool TryReadInt32(
        JsonElement element,
        string propertyName,
        out int value)
    {
        // The default value: there is no field.
        value = 0;
        // The field must exist, be a number and fit into an integer.
        return element.TryGetProperty(propertyName, out var property)
               && property.ValueKind == JsonValueKind.Number
               && property.TryGetInt32(out value);
    }

    // Reads a long integer field of an object by those same rules.
    private static bool TryReadInt64(
        JsonElement element,
        string propertyName,
        out long value)
    {
        // The default value: there is no field.
        value = 0;
        // The field must exist, be a number and fit into a long integer.
        return element.TryGetProperty(propertyName, out var property)
               && property.ValueKind == JsonValueKind.Number
               && property.TryGetInt64(out value);
    }

    // Reads a floating-point number and requires it to be finite.
    private static bool TryReadSingle(
        JsonElement element,
        string propertyName,
        out float value)
    {
        // The default value: there is no field.
        value = 0f;
        // The field must exist, be a number and be read as a finite number.
        return element.TryGetProperty(propertyName, out var property)
               && property.ValueKind == JsonValueKind.Number
               && property.TryGetSingle(out value)
               && float.IsFinite(value);
    }

    // Converts the framing of the material into its canonical name.
    private static string? ToMaterialFramingName(
        RepositoryOwnedSupervisedMaterialFraming framing)
        => framing switch
        {
            // The join of prompt, line break, answer: the only framing of the product.
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse =>
                PromptLineFeedResponseFramingName,
            // An unrecognized framing does not get a name and will not silently become a default.
            _ => null,
        };

    // Parses the canonical name of the framing of the material.
    private static bool TryParseMaterialFraming(
        string? name,
        out RepositoryOwnedSupervisedMaterialFraming framing)
    {
        // The default value: the name is not recognized.
        framing = RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse;
        // Only the own name of the framing of the product is recognized.
        return StringComparer.Ordinal.Equals(name, PromptLineFeedResponseFramingName);
    }

    // Converts the objective mode into its canonical name.
    private static string? ToTargetModeName(SupervisedTargetMode targetMode)
        => targetMode switch
        {
            // All shifted targets: the former mode of the product.
            SupervisedTargetMode.AllTargets => AllTargetsModeName,
            // The answer only: the mode selected by a server setting.
            SupervisedTargetMode.ResponseTargets => ResponseTargetsModeName,
            // An unrecognized mode does not get a name.
            _ => null,
        };

    // Parses the canonical name of the objective mode.
    private static bool TryParseTargetMode(
        string? name,
        out SupervisedTargetMode targetMode)
    {
        // All shifted targets are recognized by their own name.
        if (StringComparer.Ordinal.Equals(name, AllTargetsModeName))
        {
            // The mode over all shifted targets.
            targetMode = SupervisedTargetMode.AllTargets;
            return true;
        }

        // The answer only is recognized by its own name.
        if (StringComparer.Ordinal.Equals(name, ResponseTargetsModeName))
        {
            // The mode over the answer only.
            targetMode = SupervisedTargetMode.ResponseTargets;
            return true;
        }

        // An unknown name of a mode does not silently become a default.
        targetMode = SupervisedTargetMode.AllTargets;
        return false;
    }

    // Converts the scheduler policy into its canonical name.
    private static string? ToSchedulerPolicyName(
        RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
        => schedulerPolicy switch
        {
            // A new session: the only policy of this description.
            RepositoryOwnedSupervisedSchedulerPolicy.NewSession =>
                NewSessionSchedulerPolicyName,
            // Any other policy does not get a name.
            _ => null,
        };

    // Parses the canonical name of the scheduler policy.
    private static bool TryParseSchedulerPolicy(
        string? name,
        out RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
    {
        // The default value: the name is not recognized.
        schedulerPolicy = RepositoryOwnedSupervisedSchedulerPolicy.NewSession;
        // Only the name of a new session is recognized; any other name is a rejection.
        return StringComparer.Ordinal.Equals(name, NewSessionSchedulerPolicyName);
    }

    // Computes the hash of a set of bytes as lowercase hexadecimal digits.
    private static string Sha256Hex(ReadOnlySpan<byte> bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The rejection of an unfit part of the path or domain by its own named code.
    private static OperationResult<T> InvalidAddress<T>()
        => OperationResult<T>.Fail(
            "Часть пути или предмет описания продолжения непригодны.",
            AddressInvalidCode);
}
