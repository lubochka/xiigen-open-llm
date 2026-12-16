// The module of the accepted trained SFT parent for experiment PARENT-ADOPTION-01.
// It solves exactly one task: to make an already trained state the parent model
// that the next experiment finds by itself and does not receive by a hard-coded path.
// The full bundle is published (the weights, the optimizer moments, the vocabulary, the state
// of randomness, the provenance receipt); the reader re-checks the files, not the manifest.
namespace ContinuousLearning;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

/// <summary>A snapshot of the untrained base: created only by the factory of this same module.</summary>
public sealed class SftBaselineSnapshot
{
    // The constructor is closed: the caller cannot replace the role or the step of the snapshot.
    private SftBaselineSnapshot(
        byte[] weights, byte[] optimizer, byte[] tokenizer, byte[] rng, string modelStateSha256)
    {
        Weights = weights;                      // The bytes of the checkpoint of the base and the adapters.
        Optimizer = optimizer;                  // The portable state of AdamW, step 0.
        Tokenizer = tokenizer;                  // The canonical vocabulary of 256 byte IDs.
        Rng = rng;                              // The snapshot of the adapters' randomness cursors.
        ModelStateSha256 = modelStateSha256;    // The hash of the weight state by names/bits.
    }

    public byte[] Weights { get; }
    public byte[] Optimizer { get; }
    public byte[] Tokenizer { get; }
    public byte[] Rng { get; }
    public string ModelStateSha256 { get; }

    /// <summary>Creates the untrained base of the pinned configuration without a single update.</summary>
    public static SftBaselineSnapshot CreateBaseline()
    {
        LlmModel model;
        // The seed and the stream are pinned by the card: the base must be reproducible.
        using (Initializers.UseDeterministicSeed(SftAcceptedParent.BaselineSeed))
            model = new LlmModel(SftAcceptedParent.CreateModelConfig());
        LoraApplicator.ApplySeeded(
            model, SftAcceptedParent.CreateLoraConfig(),
            SftAcceptedParent.BaselineSeed, SftAcceptedParent.StreamDomain);

        // Step 0: the optimizer is created but has not made a single update.
        var optimizer = new AdamW(
            beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var bindings = SftAcceptedParent.Bindings(model);

        using var weightsStream = new MemoryStream();
        model.SaveCheckpointToStream(weightsStream);

        return new SftBaselineSnapshot(
            weightsStream.ToArray(),
            optimizer.ExportPortableState(bindings).ToBytes(),
            SftAcceptedParent.CanonicalTokenizerBytes(),
            SftAcceptedParent.CaptureRngBytes(model, randomStateStep: 0),
            SftAcceptedParent.StateHash(model));
    }
}

/// <summary>A candidate that is already checked by the donor receipts and re-read from disk.</summary>
public sealed class VerifiedSftCandidate
{
    // A closed constructor: the role, the step and the parent are not taken from the caller on trust.
    private VerifiedSftCandidate(
        string candidateDirectory, byte[] weights, byte[] optimizer, byte[] tokenizer,
        byte[] rng, byte[] sourceAttempt, int optimizerStep, string modelStateSha256)
    {
        CandidateDirectory = candidateDirectory;
        Weights = weights;
        Optimizer = optimizer;
        Tokenizer = tokenizer;
        Rng = rng;
        SourceAttempt = sourceAttempt;
        OptimizerStep = optimizerStep;
        ModelStateSha256 = modelStateSha256;
    }

    public string CandidateDirectory { get; }
    public byte[] Weights { get; }
    public byte[] Optimizer { get; }
    public byte[] Tokenizer { get; }
    public byte[] Rng { get; }
    public byte[] SourceAttempt { get; }
    public int OptimizerStep { get; }
    public string ModelStateSha256 { get; }

    // Only the checking method of the module is allowed to create a candidate.
    internal static VerifiedSftCandidate Create(
        string candidateDirectory, byte[] weights, byte[] optimizer, byte[] tokenizer,
        byte[] rng, byte[] sourceAttempt, int optimizerStep, string modelStateSha256)
        => new(candidateDirectory, weights, optimizer, tokenizer, rng, sourceAttempt,
            optimizerStep, modelStateSha256);
}

/// <summary>The receipt for the accepted bundle: what exactly landed on disk and with which hashes.</summary>
public sealed class SftAcceptedReceipt
{
    internal SftAcceptedReceipt(
        int acceptedOrdinal, string manifestPath, string manifestSha256,
        string weightsSha256, string optimizerSha256, string tokenizerSha256,
        string modelStateSha256, int optimizerStep)
    {
        AcceptedOrdinal = acceptedOrdinal;
        ManifestPath = manifestPath;
        ManifestSha256 = manifestSha256;
        WeightsSha256 = weightsSha256;
        OptimizerSha256 = optimizerSha256;
        TokenizerSha256 = tokenizerSha256;
        ModelStateSha256 = modelStateSha256;
        OptimizerStep = optimizerStep;
    }

    public int AcceptedOrdinal { get; }
    public string ManifestPath { get; }
    public string ManifestSha256 { get; }
    public string WeightsSha256 { get; }
    public string OptimizerSha256 { get; }
    public string TokenizerSha256 { get; }
    public string ModelStateSha256 { get; }
    public int OptimizerStep { get; }
}

/// <summary>A start ready for training, restored from the chosen accepted bundle.</summary>
public sealed class SftStartedState
{
    internal SftStartedState(
        LlmModel model, BpeTokenizer tokenizer, AdamW optimizer, TrainingConfig trainingConfig,
        string parentManifestPath, string parentManifestSha256, int acceptedOrdinal,
        int optimizerStep, string weightsSha256, string tokenizerSha256, string modelStateSha256)
    {
        Model = model;
        Tokenizer = tokenizer;
        Optimizer = optimizer;
        TrainingConfig = trainingConfig;
        ParentManifestPath = parentManifestPath;
        ParentManifestSha256 = parentManifestSha256;
        AcceptedOrdinal = acceptedOrdinal;
        OptimizerStep = optimizerStep;
        WeightsSha256 = weightsSha256;
        TokenizerSha256 = tokenizerSha256;
        ModelStateSha256 = modelStateSha256;
    }

    public LlmModel Model { get; }
    public BpeTokenizer Tokenizer { get; }
    public AdamW Optimizer { get; }
    public TrainingConfig TrainingConfig { get; }
    public string ParentManifestPath { get; }
    public string ParentManifestSha256 { get; }
    public int AcceptedOrdinal { get; }
    public int OptimizerStep { get; }
    public string WeightsSha256 { get; }
    public string TokenizerSha256 { get; }
    public string ModelStateSha256 { get; }
}

/// <summary>
/// The owner of the accepted SFT parent: it publishes bundles, finds the latest
/// compatible one and restores from it a start ready for training.
/// </summary>
public static class SftAcceptedParent
{
    // The pinned identity record of the profile; not one field comes from the caller.
    public const string DomainSlug = "code-documentation";
    public const string DesignPatternSlug = "sft";
    public const string ModelIdSlug = "rp01-ingress-h16";
    public const string ModelVersion = "v1";
    public const string Schema = "rp01-reviewed-sft-accepted-bundle-v1";
    public const string StreamDomain = "restore-minimal-set";
    public const ulong BaselineSeed = 20261020UL;
    public const string RoleBaseline = "FreshSftBaseline";
    public const string RoleImported = "ImportedReviewedSftSnapshot";

    // The expected receipts of the assigned donor. The executor does not search for a donor.
    public const string DonorWeightsSha256 = "ba8ec8c20250bc431da4bf9993ff22c508422cd7224b5c57cec33ce7b98c6e0e";
    public const string DonorOptimizerSha256 = "603cf13423f7c6ae5af073a4ea824f49009175b145ce551f6c1b5cf59b66842a";
    public const string DonorModelStateSha256 = "db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386";
    public const int DonorOptimizerStep = 1000;
    public const long MaximumWeightsBytes = 1048576;

    // The six fixed names of the bundle; absolute paths do not get into the manifest.
    private static readonly string[] PayloadNames =
        ["weights.bin", "optimizer.bin", "tokenizer.json", "rng.json", "source-attempt.json"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>The pinned configuration of the H16 model from the donor program.</summary>
    public static ModelConfig CreateModelConfig() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 16, NumLayers = 1,
        NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 32,
        RopeTheta = 10000f, RmsNormEps = 1e-5f
    };

    /// <summary>The pinned adapters: rank 2, only q_proj and v_proj, zero dropout.</summary>
    public static LoraConfig CreateLoraConfig() => new()
    {
        Rank = 2, Alpha = 4f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"]
    };

    /// <summary>The pinned training settings of the donor: a constant rate, without a warm-up.</summary>
    public static TrainingConfig CreateTrainingConfig() => new()
    {
        BatchSize = 1, SeqLen = 64, MaxLr = 3e-4f, MinLr = 3e-4f,
        WarmupSteps = 0, TotalSteps = 2000, GradAccumSteps = 1,
        GradClipNorm = 1f, WeightDecay = 0f
    };

    /// <summary>The bindings "parameter name, tensor" for the transfer of the optimizer moments.</summary>
    internal static AdamWParameterBinding[] Bindings(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();

    /// <summary>The hash of the weight state: the names in order plus the exact bits of the values.</summary>
    internal static string StateHash(LlmModel model)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            foreach (var entry in model.GetCheckpointParameterEntries()
                .OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                writer.Write(entry.Key);
                writer.Write(entry.Parameter.Value.Data.Length);
                foreach (var value in entry.Parameter.Value.Data)
                    writer.Write(BitConverter.SingleToInt32Bits(value));
            }
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    /// <summary>Hexadecimal SHA256 in lower case is the only hash format.</summary>
    internal static string Sha256Hex(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The canonical vocabulary: 256 single-byte values, zero merges, without training.</summary>
    internal static byte[] CanonicalTokenizerBytes()
    {
        // We write exactly the structure that the native vocabulary loader reads.
        var vocab = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var id = 0; id < 256; id++)
            vocab[id.ToString(CultureInfo.InvariantCulture)] = Convert.ToBase64String([(byte)id]);
        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new { Vocab = vocab, Merges = Array.Empty<object>() }, Json);

        // We re-read it with the native loader and save it by the loader's own canonical writing,
        // so that exactly the bytes that the tokenizer itself produces land on disk.
        using var probe = new MemoryStream(payload, writable: false);
        var reopened = BpeTokenizer.Load(probe);
        using var canonical = new MemoryStream();
        reopened.Save(canonical);
        return canonical.ToArray();
    }

    /// <summary>Two identity records of the random stream: the topology and the adapter setting.</summary>
    internal static (string Topology, string Lora) RandomStateIdentity()
    {
        var authority = new LoraPairRandomSeedAuthority(BaselineSeed, StreamDomain, StreamDomain);
        return (
            LoraRandomStateIdentity.ComputeTopologySha256(
                CreateModelConfig(), CreateLoraConfig(), authority),
            LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
                CreateLoraConfig(), authority));
    }

    /// <summary>The snapshot of the randomness cursors after the adapters are installed.</summary>
    internal static byte[] CaptureRngBytes(LlmModel model, int randomStateStep)
    {
        var (topology, lora) = RandomStateIdentity();
        var snapshot = model.CaptureRandomState(topology, lora, randomStateStep);
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            formatVersion = snapshot.FormatVersion,
            algorithm = snapshot.Algorithm,
            topologySha256 = snapshot.TopologySha256,
            loraConfigurationSha256 = snapshot.LoraConfigurationSha256,
            randomStateStep = snapshot.RandomStateStep,
            entries = snapshot.Entries.Select(e => new
            {
                adapterKey = e.AdapterKey,
                streamDomain = e.StreamDomain,
                initializationSeed = e.InitializationSeed.ToString(CultureInfo.InvariantCulture),
                dropoutSeed = e.DropoutSeed.ToString(CultureInfo.InvariantCulture),
                consumedCursor = e.ConsumedCursor.ToString(CultureInfo.InvariantCulture)
            }).ToArray()
        }, Json);
    }

    /// <summary>Returns the randomness cursors from the saved snapshot into the new graph.</summary>
    internal static void RestoreRngBytes(LlmModel model, byte[] rngBytes)
    {
        using var document = JsonDocument.Parse(rngBytes);
        var root = document.RootElement;
        var entries = root.GetProperty("entries").EnumerateArray().Select(e =>
            new LlmModelRandomStateEntry(
                e.GetProperty("adapterKey").GetString()!,
                e.GetProperty("streamDomain").GetString()!,
                ulong.Parse(e.GetProperty("initializationSeed").GetString()!, CultureInfo.InvariantCulture),
                ulong.Parse(e.GetProperty("dropoutSeed").GetString()!, CultureInfo.InvariantCulture),
                ulong.Parse(e.GetProperty("consumedCursor").GetString()!, CultureInfo.InvariantCulture)))
            .ToList();
        var topology = root.GetProperty("topologySha256").GetString()!;
        var lora = root.GetProperty("loraConfigurationSha256").GetString()!;
        var snapshot = new LlmModelRandomStateSnapshot(
            root.GetProperty("formatVersion").GetUInt32(),
            root.GetProperty("algorithm").GetString()!,
            entries, topology, lora,
            root.GetProperty("randomStateStep").GetInt32());
        model.RestoreRandomState(snapshot, new LlmModelRandomStateIdentity(topology, lora));
    }

    /// <summary>The address of the bundle with the given ordinal number inside the private root.</summary>
    private static OperationResult<RepositoryOwnedModelCheckpointAddress> Address(
        string repositoryRoot, int ordinal) =>
        RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
            repositoryRoot, DomainSlug, DesignPatternSlug, ModelIdSlug, ModelVersion, ordinal);

    /// <summary>The profile directory: the parent of the checkpoints directory.</summary>
    private static string ProfileRoot(RepositoryOwnedModelCheckpointAddress address) =>
        Path.GetDirectoryName(Path.GetDirectoryName(address.CheckpointRoot))!;

    /// <summary>The directory of all the accepted bundles of the profile.</summary>
    private static string CheckpointsRoot(RepositoryOwnedModelCheckpointAddress address) =>
        Path.GetDirectoryName(address.CheckpointRoot)!;

    /// <summary>Writes a file only as a new one, with a forced flush to disk.</summary>
    private static void WriteNew(string path, byte[] bytes)
    {
        using var stream = new FileStream(
            path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
            bufferSize: 4096, FileOptions.WriteThrough);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    /// <summary>Checks that the bytes re-read from disk matched the written ones.</summary>
    private static bool ReopenMatches(string path, byte[] expected)
    {
        var actual = File.ReadAllBytes(path);
        return actual.Length == expected.Length && actual.AsSpan().SequenceEqual(expected);
    }

    /// <summary>The check of the checkpoint's format and shape without building a model and without training.</summary>
    private static bool WeightsArtifactValid(byte[] weights)
    {
        using var stream = new MemoryStream(weights, writable: false);
        stream.Position = 0;
        var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(
            stream, CreateModelConfig(),
            new FullCheckpointLoraTopology(2, ["q_proj", "v_proj"]),
            maximumArtifactBytes: MaximumWeightsBytes);
        return checkedArtifact.IsSuccess && checkedArtifact.Value == true;
    }

    /// <summary>The inventory of the checkpoint's parameters: stable names and dimensions.</summary>
    private static object[] ParameterInventory(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .OrderBy(e => e.Key, StringComparer.Ordinal)
            .Select(e => (object)new
            {
                key = e.Key,
                dimensions = e.Parameter.Value.Shape.Dimensions.ToArray(),
                length = e.Parameter.Value.Data.Length
            })
            .ToArray();

    /// <summary>The canonical SHA256 of a settings object: UTF8 without a BOM, the order of the fields is fixed.</summary>
    private static string ConfigHash(object value) =>
        Sha256Hex(JsonSerializer.SerializeToUtf8Bytes(value, Json));

    /// <summary>
    /// Writes one accepted bundle: first the intermediate directory and a check
    /// by re-reading, then the move of the files, and only last the manifest.
    /// </summary>
    private static OperationResult<SftAcceptedReceipt> WriteBundle(
        string repositoryRoot, int ordinal, string role, int optimizerStep,
        int historicalUpdates, byte[] weights, byte[] optimizer, byte[] tokenizer,
        byte[] rng, byte[] sourceAttempt, string modelStateSha256,
        object? previousAccepted, object provenance, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var address = Address(repositoryRoot, ordinal);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<SftAcceptedReceipt>();
        var target = address.Value;

        // We never touch a ready directory: a repeated publication is forbidden.
        if (Directory.Exists(target.CheckpointRoot))
            return OperationResult<SftAcceptedReceipt>.Fail(
                "Accepted checkpoint already exists.", "SFT_PARENT_ALREADY_PUBLISHED");

        var staging = Path.Combine(CheckpointsRoot(target), ".staging-" + target.StepSlug);
        if (Directory.Exists(staging))
            return OperationResult<SftAcceptedReceipt>.Fail(
                "Staging directory already exists.", "SFT_PARENT_PARTIAL_BUNDLE");
        Directory.CreateDirectory(staging);

        // The bytes of an imported candidate are not re-serialised: we put them as they are.
        var payloads = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["weights.bin"] = weights,
            ["optimizer.bin"] = optimizer,
            ["tokenizer.json"] = tokenizer,
            ["rng.json"] = rng,
            ["source-attempt.json"] = sourceAttempt
        };
        foreach (var name in PayloadNames)
        {
            WriteNew(Path.Combine(staging, name), payloads[name]);
            if (!ReopenMatches(Path.Combine(staging, name), payloads[name]))
                return OperationResult<SftAcceptedReceipt>.Fail(
                    "Payload reopen mismatch: " + name, "SFT_PARENT_PAYLOAD_MISMATCH");
        }

        // The format and the shape of the weights are checked before the bundle becomes accepted.
        if (!WeightsArtifactValid(weights))
            return OperationResult<SftAcceptedReceipt>.Fail(
                "Weights artifact failed declared-topology validation.", "SFT_PARENT_ARTIFACT_INVALID");

        var manifest = new
        {
            schema = Schema,
            role,
            domain = DomainSlug,
            designPattern = DesignPatternSlug,
            modelId = ModelIdSlug,
            modelVersion = ModelVersion,
            acceptedOrdinal = ordinal,
            optimizerStep,
            historicalUpdates,
            localUpdates = 0,
            previousAccepted,
            sourceTrainingParentUnknown = role == RoleImported,
            sourceTrainingParent = (object?)null,
            modelStateSha256,
            rngContinuity = "ResetAtAdoptionDropoutZero",
            modelConfig = CreateModelConfig(),
            loraConfig = new
            {
                rank = 2, alpha = 4f, dropout = 0f,
                targetModules = new[] { "q_proj", "v_proj" }
            },
            trainingConfig = new
            {
                batchSize = 1, seqLen = 64, maxLr = 3e-4f, minLr = 3e-4f,
                warmupSteps = 0, totalSteps = 2000, gradAccumSteps = 1,
                gradClipNorm = 1f, weightDecay = 0f
            },
            optimizerHyperparameters = new
            {
                beta1 = 0.9f, beta2 = 0.95f, eps = 1e-8f, weightDecay = 0f
            },
            parameterInventory = ParameterInventoryFromWeights(weights),
            configHashes = new
            {
                modelConfigSha256 = ConfigHash(CreateModelConfig()),
                loraConfigSha256 = ConfigHash(new
                {
                    rank = 2, alpha = 4f, dropout = 0f,
                    targetModules = new[] { "q_proj", "v_proj" }
                }),
                trainingConfigSha256 = ConfigHash(new
                {
                    batchSize = 1, seqLen = 64, maxLr = 3e-4f, minLr = 3e-4f,
                    warmupSteps = 0, totalSteps = 2000, gradAccumSteps = 1,
                    gradClipNorm = 1f, weightDecay = 0f
                }),
                optimizerHyperparametersSha256 = ConfigHash(new
                {
                    beta1 = 0.9f, beta2 = 0.95f, eps = 1e-8f, weightDecay = 0f
                })
            },
            payloads = PayloadNames.Select(name => new
            {
                name,
                byteLength = payloads[name].Length,
                sha256 = Sha256Hex(payloads[name])
            }).ToArray(),
            provenance
        };

        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, Json);
        WriteNew(Path.Combine(staging, "manifest.json"), manifestBytes);

        // A move without overwriting: first the payload files, the manifest last.
        Directory.CreateDirectory(target.CheckpointRoot);
        foreach (var name in PayloadNames)
            File.Move(Path.Combine(staging, name), Path.Combine(target.CheckpointRoot, name));
        File.Move(Path.Combine(staging, "manifest.json"), target.ManifestPath);
        Directory.Delete(staging);

        return OperationResult<SftAcceptedReceipt>.Ok(new SftAcceptedReceipt(
            ordinal, target.ManifestPath, Sha256Hex(manifestBytes),
            Sha256Hex(weights), Sha256Hex(optimizer), Sha256Hex(tokenizer),
            modelStateSha256, optimizerStep));
    }

    /// <summary>The inventory of the parameters is read from the weights themselves and not from an unrelated model.</summary>
    private static object[] ParameterInventoryFromWeights(byte[] weights)
    {
        var model = NewAttachedModel(freshBaseSeed: 777UL);
        using var stream = new MemoryStream(weights, writable: false);
        model.LoadCheckpoint(stream);
        return ParameterInventory(model);
    }

    /// <summary>A new graph with the adapters installed before the weights are loaded.</summary>
    private static LlmModel NewAttachedModel(ulong freshBaseSeed)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(freshBaseSeed))
            model = new LlmModel(CreateModelConfig());
        LoraApplicator.ApplySeeded(model, CreateLoraConfig(), BaselineSeed, StreamDomain);
        return model;
    }

    /// <summary>Publishes the untrained base as accepted bundle number one.</summary>
    public static OperationResult<SftAcceptedReceipt> PublishInitialBaseline(
        string repositoryRoot, SftBaselineSnapshot baseline, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        return WriteBundle(
            repositoryRoot, ordinal: 1, role: RoleBaseline, optimizerStep: 0,
            historicalUpdates: 0, baseline.Weights, baseline.Optimizer, baseline.Tokenizer,
            baseline.Rng,
            JsonSerializer.SerializeToUtf8Bytes(new
            {
                kind = "FreshSftBaseline",
                note = "База создана фабрикой модуля, ни одного обновления не выполнено",
                seed = BaselineSeed.ToString(CultureInfo.InvariantCulture),
                streamDomain = StreamDomain,
                historicalUpdates = 0,
                optimizerStep = 0
            }, Json),
            baseline.ModelStateSha256,
            previousAccepted: null,
            provenance: new
            {
                provenanceKind = "FreshLocalBaseline",
                sourceRoot = (string?)null,
                donorWeightsSha256 = (string?)null,
                donorOptimizerSha256 = (string?)null
            },
            token);
    }

    /// <summary>
    /// Checks the assigned donor by its receipts and puts it down as a pending
    /// candidate. No passed roles, steps or parents are taken on trust.
    /// </summary>
    public static OperationResult<VerifiedSftCandidate> ImportReviewedCandidate(
        string repositoryRoot, string donorDirectory, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var weightsPath = Path.Combine(donorDirectory, "trained-weights.bin");
        var optimizerPath = Path.Combine(donorDirectory, "trained-optimizer.bin");
        var receiptPath = Path.Combine(donorDirectory, "restore-minimal-set.json");
        if (!File.Exists(weightsPath) || !File.Exists(optimizerPath) || !File.Exists(receiptPath))
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor directory is incomplete.", "SFT_DONOR_INCOMPLETE");

        var weights = File.ReadAllBytes(weightsPath);
        var optimizerBytes = File.ReadAllBytes(optimizerPath);
        // The receipts of the donor must match byte for byte, otherwise the attempt ends.
        if (Sha256Hex(weights) != DonorWeightsSha256 || weights.Length != 43500)
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor weights receipt mismatch.", "SOURCE_OR_DEPENDENCY_DRIFT");
        if (Sha256Hex(optimizerBytes) != DonorOptimizerSha256 || optimizerBytes.Length != 1112)
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor optimizer receipt mismatch.", "SOURCE_OR_DEPENDENCY_DRIFT");
        if (!WeightsArtifactValid(weights))
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor weights failed declared-topology validation.", "SFT_PARENT_ARTIFACT_INVALID");

        // The full round of loading: a new graph, the installation of the adapters, the load, the hash.
        var model = NewAttachedModel(freshBaseSeed: 777UL);
        var hashBeforeLoad = StateHash(model);
        using (var stream = new MemoryStream(weights, writable: false))
            model.LoadCheckpoint(stream);
        var hashAfterLoad = StateHash(model);
        if (hashAfterLoad != DonorModelStateSha256 || hashBeforeLoad == hashAfterLoad)
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor model state hash mismatch.", "SFT_PARENT_STATE_MISMATCH");

        var portable = AdamWPortableState.FromBytes(optimizerBytes);
        if (portable is null || portable.Step != DonorOptimizerStep)
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor optimizer step mismatch.", "SFT_PARENT_STATE_MISMATCH");
        var optimizer = new AdamW(weightDecay: 0f);
        if (!optimizer.TryImportPortableState(Bindings(model), portable))
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Donor optimizer state did not import.", "SFT_PARENT_STATE_MISMATCH");

        // The randomness epoch is declared anew at the acceptance: there is no historical cursor.
        var rng = CaptureRngBytes(model, randomStateStep: DonorOptimizerStep);
        var tokenizer = CanonicalTokenizerBytes();

        var sourceAttempt = JsonSerializer.SerializeToUtf8Bytes(new
        {
            kind = "ReviewedHistoricalSftImport",
            learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            historicalUpdates = DonorOptimizerStep,
            optimizerStep = DonorOptimizerStep,
            localUpdates = 0,
            sourceRoot = Path.GetFullPath(donorDirectory),
            donorWeightsSha256 = DonorWeightsSha256,
            donorOptimizerSha256 = DonorOptimizerSha256,
            donorReceiptSha256 = Sha256Hex(File.ReadAllBytes(receiptPath)),
            nativeDpoManifest = (object?)null,
            nativeDpoLease = (object?)null,
            historicalParentKnown = false,
            historicalRandomStateKnown = false,
            note = "Исторический обученный снимок принят как родитель; обучение здесь не выполнялось"
        }, Json);

        var address = Address(repositoryRoot, 1);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<VerifiedSftCandidate>();
        var candidateDirectory = Path.Combine(
            ProfileRoot(address.Value), "candidates", "import-restore-1000");
        if (Directory.Exists(candidateDirectory))
            return OperationResult<VerifiedSftCandidate>.Fail(
                "Candidate already imported.", "SFT_PARENT_ALREADY_PUBLISHED");
        Directory.CreateDirectory(candidateDirectory);
        WriteNew(Path.Combine(candidateDirectory, "weights.bin"), weights);
        WriteNew(Path.Combine(candidateDirectory, "optimizer.bin"), optimizerBytes);
        WriteNew(Path.Combine(candidateDirectory, "tokenizer.json"), tokenizer);
        WriteNew(Path.Combine(candidateDirectory, "rng.json"), rng);
        WriteNew(Path.Combine(candidateDirectory, "source-attempt.json"), sourceAttempt);
        WriteNew(Path.Combine(candidateDirectory, "candidate.json"),
            JsonSerializer.SerializeToUtf8Bytes(new
            {
                schema = Schema,
                status = "PENDING_REVIEWED_CANDIDATE",
                modelStateSha256 = hashAfterLoad,
                optimizerStep = DonorOptimizerStep,
                hashBeforeLoad,
                weightsSha256 = DonorWeightsSha256,
                optimizerSha256 = DonorOptimizerSha256
            }, Json));

        return OperationResult<VerifiedSftCandidate>.Ok(VerifiedSftCandidate.Create(
            candidateDirectory, weights, optimizerBytes, tokenizer, rng, sourceAttempt,
            DonorOptimizerStep, hashAfterLoad));
    }

    /// <summary>Accepts the checked candidate as bundle number two.</summary>
    public static OperationResult<SftAcceptedReceipt> PublishAccepted(
        string repositoryRoot, VerifiedSftCandidate candidate, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        // The reference to the previous accepted bundle is the order of acceptance, not the training parent.
        var baseline = Address(repositoryRoot, 1);
        if (!baseline.IsSuccess || baseline.Value is null)
            return baseline.MapError<SftAcceptedReceipt>();
        if (!File.Exists(baseline.Value.ManifestPath))
            return OperationResult<SftAcceptedReceipt>.Fail(
                "Baseline accepted bundle is missing.", "SFT_PARENT_NOT_FOUND");
        var baselineManifest = File.ReadAllBytes(baseline.Value.ManifestPath);

        return WriteBundle(
            repositoryRoot, ordinal: 2, role: RoleImported, optimizerStep: candidate.OptimizerStep,
            historicalUpdates: candidate.OptimizerStep, candidate.Weights, candidate.Optimizer,
            candidate.Tokenizer, candidate.Rng, candidate.SourceAttempt, candidate.ModelStateSha256,
            previousAccepted: new
            {
                relativeManifestPath = baseline.Value.ManifestRelativePath,
                manifestSha256 = Sha256Hex(baselineManifest),
                acceptedOrdinal = 1
            },
            provenance: new
            {
                provenanceKind = "ReviewedHistoricalSftImport",
                sourceRoot = Path.GetFullPath(Path.Combine(candidate.CandidateDirectory)),
                donorWeightsSha256 = DonorWeightsSha256,
                donorOptimizerSha256 = DonorOptimizerSha256
            },
            token);
    }

    /// <summary>The size limits for each file of the bundle; more than that is a refusal without a search for a replacement.</summary>
    private static long PayloadLimit(string name) => name switch
    {
        "tokenizer.json" => 65536,
        _ => 1048576
    };

    /// <summary>
    /// Finds the latest accepted compatible bundle, re-checks its files
    /// and returns the restored start. The manifest is not a witness for itself.
    /// </summary>
    public static OperationResult<SftStartedState> PrepareStartLatest(
        string repositoryRoot, string? expectedHandoffPath, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var anchor = Address(repositoryRoot, 1);
        if (!anchor.IsSuccess || anchor.Value is null)
            return anchor.MapError<SftStartedState>();
        var checkpointsRoot = CheckpointsRoot(anchor.Value);
        if (!Directory.Exists(checkpointsRoot))
            return OperationResult<SftStartedState>.Fail(
                "No accepted checkpoints directory.", "SFT_PARENT_NOT_FOUND");

        // We list only the six-digit directories: candidates and staging are not visible.
        var found = new List<(int Ordinal, string Directory)>();
        foreach (var directory in Directory.EnumerateDirectories(checkpointsRoot))
        {
            var name = Path.GetFileName(directory);
            if (name.Length != 6 || !name.All(char.IsAsciiDigit))
                continue;
            found.Add((int.Parse(name, CultureInfo.InvariantCulture), directory));
        }
        if (found.Count == 0)
            return OperationResult<SftStartedState>.Fail(
                "No accepted bundle for the fixed profile.", "SFT_PARENT_NOT_FOUND");

        // The choice is by the greatest acceptance order and not by the optimizer step number.
        var selected = found.OrderByDescending(entry => entry.Ordinal).First();
        var address = Address(repositoryRoot, selected.Ordinal);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<SftStartedState>();
        var target = address.Value;
        if (!File.Exists(target.ManifestPath))
            return OperationResult<SftStartedState>.Fail(
                "Selected bundle has no manifest.", "SFT_PARENT_SEALED_MISMATCH");

        var manifestInfo = new FileInfo(target.ManifestPath);
        if (manifestInfo.Length <= 0 || manifestInfo.Length > 1048576)
            return OperationResult<SftStartedState>.Fail(
                "Manifest exceeds the canonical budget.", "SFT_PARENT_SEALED_MISMATCH");
        var manifestBytes = File.ReadAllBytes(target.ManifestPath);
        using var manifest = JsonDocument.Parse(manifestBytes);
        var root = manifest.RootElement;

        // The full compatibility binding is checked before any reading of the weights.
        if (root.GetProperty("schema").GetString() != Schema
            || root.GetProperty("domain").GetString() != DomainSlug
            || root.GetProperty("designPattern").GetString() != DesignPatternSlug
            || root.GetProperty("modelId").GetString() != ModelIdSlug
            || root.GetProperty("modelVersion").GetString() != ModelVersion
            || root.GetProperty("acceptedOrdinal").GetInt32() != selected.Ordinal
            || root.GetProperty("configHashes").GetProperty("modelConfigSha256").GetString()
                != ConfigHash(CreateModelConfig()))
            return OperationResult<SftStartedState>.Fail(
                "Selected bundle is not compatible with the fixed profile.",
                "SFT_PARENT_SEALED_MISMATCH");

        var role = root.GetProperty("role").GetString();
        if (role != RoleBaseline && role != RoleImported)
            return OperationResult<SftStartedState>.Fail(
                "Unknown accepted role.", "SFT_PARENT_SEALED_MISMATCH");

        // The chain of acceptance must be monotonic: the second refers to the first.
        var previous = root.GetProperty("previousAccepted");
        if (selected.Ordinal == 1)
        {
            if (previous.ValueKind != JsonValueKind.Null)
                return OperationResult<SftStartedState>.Fail(
                    "Baseline must not declare a previous accepted bundle.",
                    "SFT_PARENT_SEALED_MISMATCH");
        }
        else
        {
            if (previous.ValueKind != JsonValueKind.Object
                || previous.GetProperty("acceptedOrdinal").GetInt32() != selected.Ordinal - 1)
                return OperationResult<SftStartedState>.Fail(
                    "Accepted chain is not monotonic.", "SFT_PARENT_SEALED_MISMATCH");
        }

        // Each file is re-read and compared with the declared length and hash.
        var payloadBytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var declared in root.GetProperty("payloads").EnumerateArray())
        {
            var name = declared.GetProperty("name").GetString()!;
            if (!PayloadNames.Contains(name, StringComparer.Ordinal))
                return OperationResult<SftStartedState>.Fail(
                    "Unknown payload name in manifest.", "SFT_PARENT_SEALED_MISMATCH");
            var path = Path.Combine(target.CheckpointRoot, name);
            if (!File.Exists(path))
                return OperationResult<SftStartedState>.Fail(
                    "Declared payload is missing: " + name, "SFT_PARENT_SEALED_MISMATCH");
            var info = new FileInfo(path);
            if (info.Length <= 0 || info.Length > PayloadLimit(name))
                return OperationResult<SftStartedState>.Fail(
                    "Payload exceeds its budget: " + name, "SFT_PARENT_SEALED_MISMATCH");
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length != declared.GetProperty("byteLength").GetInt32()
                || Sha256Hex(bytes) != declared.GetProperty("sha256").GetString())
                return OperationResult<SftStartedState>.Fail(
                    "Payload hash mismatch: " + name, "SFT_PARENT_SEALED_MISMATCH");
            payloadBytes[name] = bytes;
        }
        if (payloadBytes.Count != PayloadNames.Length)
            return OperationResult<SftStartedState>.Fail(
                "Manifest does not declare the complete payload set.",
                "SFT_PARENT_SEALED_MISMATCH");

        var weights = payloadBytes["weights.bin"];
        if (!WeightsArtifactValid(weights))
            return OperationResult<SftStartedState>.Fail(
                "Selected weights failed declared-topology validation.",
                "SFT_PARENT_ARTIFACT_INVALID");

        // The adapters are installed before the load; the base is deliberately created with another seed,
        // so a hash match after the load proves exactly the restoration.
        var model = NewAttachedModel(freshBaseSeed: 777UL);
        var hashBeforeLoad = StateHash(model);
        using (var stream = new MemoryStream(weights, writable: false))
            model.LoadCheckpoint(stream);
        var hashAfterLoad = StateHash(model);
        var declaredState = root.GetProperty("modelStateSha256").GetString();
        if (hashAfterLoad != declaredState || hashBeforeLoad == hashAfterLoad)
            return OperationResult<SftStartedState>.Fail(
                "Restored model state does not match the sealed manifest.",
                "SFT_PARENT_STATE_MISMATCH");

        using var tokenizerStream = new MemoryStream(payloadBytes["tokenizer.json"], writable: false);
        var tokenizer = BpeTokenizer.Load(tokenizerStream);

        var optimizer = new AdamW(weightDecay: 0f);
        var bindings = Bindings(model);
        var portable = AdamWPortableState.FromBytes(payloadBytes["optimizer.bin"]);
        if (portable is null || !optimizer.TryImportPortableState(bindings, portable))
            return OperationResult<SftStartedState>.Fail(
                "Optimizer state did not import.", "SFT_PARENT_STATE_MISMATCH");

        // A logical "the import passed" is not enough: we compare the format, the step, the names, the dimensions
        // and each bit of both moments with what was in the accepted bundle.
        var roundTrip = optimizer.ExportPortableState(bindings);
        if (roundTrip.FormatVersion != portable.FormatVersion
            || roundTrip.Step != portable.Step
            || roundTrip.Entries.Count != portable.Entries.Count)
            return OperationResult<SftStartedState>.Fail(
                "Optimizer round trip shape mismatch.", "SFT_PARENT_STATE_MISMATCH");
        var before = portable.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
        var after = roundTrip.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
        for (var index = 0; index < before.Length; index++)
        {
            if (!StringComparer.Ordinal.Equals(before[index].Key, after[index].Key)
                || !before[index].Dimensions.SequenceEqual(after[index].Dimensions)
                || before[index].FirstMoment.Count != after[index].FirstMoment.Count
                || before[index].SecondMoment.Count != after[index].SecondMoment.Count)
                return OperationResult<SftStartedState>.Fail(
                    "Optimizer entry mismatch.", "SFT_PARENT_STATE_MISMATCH");
            for (var slot = 0; slot < before[index].FirstMoment.Count; slot++)
                if (BitConverter.SingleToInt32Bits(before[index].FirstMoment[slot])
                        != BitConverter.SingleToInt32Bits(after[index].FirstMoment[slot])
                    || BitConverter.SingleToInt32Bits(before[index].SecondMoment[slot])
                        != BitConverter.SingleToInt32Bits(after[index].SecondMoment[slot]))
                    return OperationResult<SftStartedState>.Fail(
                        "Optimizer moment bits differ after import.", "SFT_PARENT_STATE_MISMATCH");
        }

        // The randomness cursors are returned from the saved snapshot of this same bundle.
        RestoreRngBytes(model, payloadBytes["rng.json"]);

        var manifestSha = Sha256Hex(manifestBytes);
        // The passed receipt path checks a choice already made and does not replace it.
        if (!string.IsNullOrEmpty(expectedHandoffPath))
        {
            if (!File.Exists(expectedHandoffPath))
                return OperationResult<SftStartedState>.Fail(
                    "Expected handoff is missing.", "SFT_PARENT_HANDOFF_MISMATCH");
            using var handoff = JsonDocument.Parse(File.ReadAllBytes(expectedHandoffPath));
            if (handoff.RootElement.GetProperty("manifestSha256").GetString() != manifestSha
                || handoff.RootElement.GetProperty("acceptedOrdinal").GetInt32() != selected.Ordinal)
                return OperationResult<SftStartedState>.Fail(
                    "Selected bundle does not match the handoff.", "SFT_PARENT_HANDOFF_MISMATCH");
        }

        return OperationResult<SftStartedState>.Ok(new SftStartedState(
            model, tokenizer, optimizer, CreateTrainingConfig(),
            target.ManifestPath, manifestSha, selected.Ordinal, roundTrip.Step,
            Sha256Hex(weights), Sha256Hex(payloadBytes["tokenizer.json"]), hashAfterLoad));
    }
}
