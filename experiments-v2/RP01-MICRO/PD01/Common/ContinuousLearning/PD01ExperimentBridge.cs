// The bridge of experiment PD01 by card E-DPO-VALID-LENGTH.
//
// The card checks the price of the padding at a real exact preference update.
// In the checked exact carrier both sides of the pair are aligned to the common length
// max(ChosenLength, RejectedLength), so the shorter side is executed over the empty
// tail. Arm A executes the sides by the aligned length (the original behaviour), arm B
// exactly by the own length of each side. Everything else in the arms is the same.
//
// This host is at the same time the only producer of the common trained start
// of the family h512-pad-segmented: the preparation is performed by a separate command --prepare-shared
// and is paid once, the arms do not call it.

namespace ContinuousLearning;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using ModelServer;
using TensorCore.Core;
using Tokenizer;
using TrainableRouter.Training;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;

public static class PD01ExperimentBridge
{
    public const string CompiledVariant =
#if PD01_VARIANT_B
        "B";
#else
        "A";
#endif

    private const string ExperimentId = "E-DPO-VALID-LENGTH";
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PD01";
    private const string StudyRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PD01/results/attempt-0001";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-pad-segmented/v1";
    private const string FamilyId = "h512-pad-segmented";
    private const string SourcePin = "ab583032562d6656de9dd5ca6fa0a325fd4b1f30";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string TokenizerFileSha256 = "e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";

    // The common preparation: exactly 1000 updates, 500 presentations of each row, alternating.
    private const int CommonUpdates = 1000;
    private const int TotalSteps = 1004;
    private const float SftLearningRate = 0.001f;
    private const int PreparationStep = 1000;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record Row(string Id, string Prompt, string Chosen, string Rejected);

    private sealed record ResponseScore(int ResponseTargets, int CorrectTargets, bool ResponseExact,
        float MeanNll, double MeanGoldRank);

    // Two PAD pairs pinned by the card. The lengths of the sides of each are different, so the aligned
    // length leaves an empty tail to exactly one side; this is the measured price of the padding.
    private static readonly Row[] Rows =
    [
        new("PAD1",
            "Explain in one short English sentence what the method returns. Describe argument order. Code: int Delta(int first,int second){return first-second;}",
            "Returns the first argument minus the second argument.",
            "Returns the second argument minus the first argument and then takes the absolute value of that result."),
        new("PAD2",
            "Explain in one short English sentence what the method returns. Describe argument order. Code: int Delta(int first,int second){return second-first;}",
            "Returns the second argument minus the first argument without taking the absolute value or changing the sign afterward.",
            "Returns the first argument minus the second argument.")
    ];

    // ── --prepare-shared: the only producer of the common trained start ───────────────────────────

    public static Task<int> PrepareSharedAsync(string sharedRoot, string ownerNonce, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (!string.Equals(Normalize(sharedRoot), SharedRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"PD01_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("PD01_PREPARE_SHARED_REQUIRES_VARIANT_A");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new ArgumentException("PD01_OWNER_NONCE_REQUIRED");
            if (File.Exists($"{SharedRoot}/bundle.json"))
                throw new IOException("PD01_SHARED_BUNDLE_EXISTS: existing bundle is reused, never rebuilt");
            Directory.CreateDirectory(SharedRoot);

            // The only owner reserves the common root before any load and pass of the model.
            using (var claim = new FileStream($"{SharedRoot}/execution.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var text = new UTF8Encoding(false).GetBytes(
                    $"family={FamilyId}\nproducer={HostRoot}\nnonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                claim.Write(text);
                claim.Flush(flushToDisk: true);
            }

            // The data of the family: two PAD rows of the card, UTF-8 without BOM, LF, one final LF.
            var sourceBytes = SourceJsonlBytes();
            using (var stream = new FileStream($"{SharedRoot}/data.source.jsonl", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(sourceBytes); stream.Flush(flushToDisk: true); }

            var sourceSha = Sha(sourceBytes);
            Beat("producer: canonical load of the saved root");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;

            var batches = Materialize(models, sourceSha, startedUtc, out var content);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();
            var w0Base = BaseDigests(models.Policy);

            // The W0 panel: one reading per row, there is no training here.
            var commonForwards = 0;
            var w0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            Beat($"producer: W0 readout done, exact={string.Join(",", w0.Select(score => score.ResponseExact))}");

            // Exactly 1000 native steps of supervised training, alternating two rows.
            var trainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = TotalSteps,
                MaxLr = SftLearningRate, MinLr = SftLearningRate,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
            });
            var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var bindings = AdapterBindings(models.Policy, models.LoraConfig);
            var order = new List<int>(CommonUpdates);
            var losses = new List<float>(CommonUpdates);
            var watch = Stopwatch.StartNew();
            var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
            for (var update = 0; update < CommonUpdates; update++)
            {
                ct.ThrowIfCancellationRequested();
                var index = update % Rows.Length;
                order.Add(index);
                losses.Add(trainer.TrainSupervisedNextTokenStep(models.Policy, optimizer, carriers[index].Ids, 1f));
                if ((update + 1) % 50 == 0)
                    Beat($"producer: update {update + 1}/{CommonUpdates} loss={losses[^1]:F6}");
            }

            watch.Stop();
            var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
            var optimizerState = optimizer.ExportPortableState(bindings);
            if (optimizerState.Step != PreparationStep)
                throw new InvalidOperationException($"PD01_PREPARATION_STEP_UNEXPECTED: {optimizerState.Step}");

            // The S0 panel on the same carrier and the same answer mask.
            var s0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            var acquired = Rows.Where((row, i) => !w0[i].ResponseExact && s0[i].ResponseExact).Select(row => row.Id).ToArray();
            var qualified = acquired.Length > 0;
            Beat($"producer: S0 readout done, qualified={qualified}, acquired={string.Join(",", acquired)}");

            // The order of saving the final state: first the independent writes, then the checks.
            var writeOutcomes = new List<object>();
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(models.Policy.Config, models.LoraConfig, models.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(models.LoraConfig, models.Seeds);
            var rngSnapshot = models.Policy.CaptureRandomState(topology, loraIdentity, PreparationStep);
            var liveS0 = NamedDigests(models.Policy);

            string? weightsError = null;
            try
            {
                using var stream = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                models.Policy.SaveCheckpointToStream(stream);
                stream.Flush(flushToDisk: true);
            }
            catch (Exception error) { weightsError = error.GetType().Name + ": " + error.Message; }

            writeOutcomes.Add(new { artifact = "S0.weights.bin", written = weightsError is null, error = weightsError });

            var optimizerBytes = optimizerState.ToBytes();
            using (var stream = new FileStream($"{SharedRoot}/S0.optimizer.bin", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(optimizerBytes); stream.Flush(flushToDisk: true); }

            writeOutcomes.Add(new { artifact = "S0.optimizer.bin", written = true, error = (string?)null });

            var rngBytes = JsonSerializer.SerializeToUtf8Bytes(rngSnapshot);
            using (var stream = new FileStream($"{SharedRoot}/S0.rng.json", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(rngBytes); stream.Flush(flushToDisk: true); }

            writeOutcomes.Add(new { artifact = "S0.rng.json", written = true, error = (string?)null });

            process.Refresh();
            WriteNew($"{SharedRoot}/preparation.json", new
            {
                familyId = FamilyId,
                stage = "SHARED_LEARNED_START_PRODUCER",
                producerCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/E-DPO-VALID-LENGTH.md",
                learning_qualified = qualified,
                completed_updates = CommonUpdates,
                failure_reason = qualified ? null : "no pinned TRAIN response moved from exact=false in W0 to exact=true in S0",
                acquired_ids = acquired,
                exact_by_id_W0 = Rows.Select((row, i) => new { id = row.Id, exact = w0[i].ResponseExact }).ToArray(),
                exact_by_id_S0 = Rows.Select((row, i) => new { id = row.Id, exact = s0[i].ResponseExact }).ToArray(),
                panel = new
                {
                    W0 = Rows.Select((row, i) => new { id = row.Id, score = w0[i] }).ToArray(),
                    S0 = Rows.Select((row, i) => new { id = row.Id, score = s0[i] }).ToArray()
                },
                carrier = new
                {
                    rule = "segmented exact DPO material; supervised rows are the validated chosen-side ids [0..ChosenLength)",
                    rows = Rows.Select((row, i) => new
                    {
                        id = row.Id,
                        promptLength = carriers[i].PromptLength,
                        chosenLength = carriers[i].Length,
                        rejectedLength = carriers[i].RejectedLength,
                        sequenceLength = carriers[i].SequenceLength,
                        responseTargets = carriers[i].ResponseTargets.Count,
                        digestSha256 = carriers[i].DigestSha256
                    }).ToArray()
                },
                supervisedLoss = new { first = losses[0], last = losses[^1], min = losses.Min(), max = losses.Max() },
                costs = new
                {
                    wallMs = watch.Elapsed.TotalMilliseconds,
                    allocatedBytes = allocated,
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    updates = CommonUpdates,
                    commonReadoutForwards = commonForwards
                },
                policyOrigin = "SFT-derived policy from the pinned W0 root; not a canonical DPO parent manifest",
                origin = new { sourcePin = SourcePin, dataSourceSha256 = sourceSha, b0ManifestSha256 = B0ManifestSha256, b0WeightsSha256 = B0WeightsSha256 },
                rng = new { topologySha256 = topology, loraConfigurationSha256 = loraIdentity, randomStateStep = PreparationStep },
                optimizerStep = optimizerState.Step,
                order = new { pattern = "alternating PAD1,PAD2", perRow = CommonUpdates / Rows.Length },
                writeOutcomes,
                limitation = "Narrow whole-response memorisation of two pinned PAD rows; not a general rule and not a held-out result."
            });

            if (weightsError is not null)
                throw new InvalidOperationException("PD01_SHARED_WEIGHTS_WRITE_FAILED: " + weightsError);

            // The typed check, a fresh load and a comparison of the states, without new passes of the model.
            Beat("producer: typed validation and fresh readback");
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                    new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("PD01_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            var fresh = LoadModels(ct);
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; fresh.Policy.LoadCheckpoint(load); }

            var loadedS0 = NamedDigests(fresh.Policy);
            if (loadedS0.Count != 55 || liveS0.Count != 55)
                throw new InvalidOperationException($"PD01_SHARED_KEY_COUNT_UNEXPECTED: {loadedS0.Count}");
            foreach (var pair in liveS0)
                if (!loadedS0.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("PD01_SHARED_WEIGHTS_READBACK_MISMATCH: " + pair.Key);

            var freshBase = BaseDigests(fresh.Policy);
            foreach (var pair in w0Base)
                if (!freshBase.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("PD01_SHARED_FROZEN_BASE_CHANGED: " + pair.Key);

            var freshBindings = AdapterBindings(fresh.Policy, fresh.LoraConfig);
            var importedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(optimizerBytes)
                ?? throw new InvalidOperationException("PD01_SHARED_OPTIMIZER_UNREADABLE");
            if (!importedOptimizer.TryImportPortableState(freshBindings, portable))
                throw new InvalidOperationException("PD01_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var reexported = importedOptimizer.ExportPortableState(freshBindings);
            if (reexported.Step != PreparationStep || !reexported.ToBytes().SequenceEqual(optimizerBytes))
                throw new InvalidOperationException("PD01_SHARED_OPTIMIZER_ROUNDTRIP_MISMATCH");

            var freshTopology = LoraRandomStateIdentity.ComputeTopologySha256(fresh.Policy.Config, fresh.LoraConfig, fresh.Seeds);
            var freshLora = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fresh.LoraConfig, fresh.Seeds);
            var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
                ?? throw new InvalidOperationException("PD01_SHARED_RNG_UNREADABLE");
            fresh.Policy.RestoreRandomState(restored, new LlmModelRandomStateIdentity(freshTopology, freshLora));
            var recaptured = fresh.Policy.CaptureRandomState(freshTopology, freshLora, PreparationStep);
            if (!JsonSerializer.SerializeToUtf8Bytes(recaptured).SequenceEqual(rngBytes))
                throw new InvalidOperationException("PD01_SHARED_RNG_ROUNDTRIP_MISMATCH");

            // The other mandatory files of the family.
            File.Copy($"{RepositoryRoot}/config/code-documentation/generation-v1.json", $"{SharedRoot}/generation.json");
            File.Copy($"{RepositoryRoot}/config/code-documentation/tokenizer.json", $"{SharedRoot}/tokenizer.json");
            WriteNew($"{SharedRoot}/data.material.json", new
            {
                familyId = FamilyId,
                origin = "materialized by the producer from the pinned card rows",
                sourcePath = $"{SharedRoot}/data.source.jsonl",
                sourceSha256 = sourceSha,
                tokenizerStateSha256 = models.Tokenizer.ComputeStateSha256(),
                order = order,
                weight = 1f,
                rows = Rows.Select((row, i) => new
                {
                    id = row.Id,
                    promptUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Prompt)),
                    chosenUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Chosen)),
                    rejectedUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Rejected)),
                    promptLength = carriers[i].PromptLength,
                    chosenLength = carriers[i].Length,
                    rejectedLength = carriers[i].RejectedLength,
                    sequenceLength = carriers[i].SequenceLength,
                    chosenIds = carriers[i].Ids,
                    chosenResponseMask = carriers[i].Mask,
                    digestSha256 = carriers[i].DigestSha256
                }).ToArray()
            });

            WriteNew($"{SharedRoot}/authority.json", new
            {
                familyId = FamilyId,
                b0 = new { manifestSha256 = B0ManifestSha256, weightsSha256 = B0WeightsSha256, weightsPath = models.SourceWeightsPath },
                referenceOrigin = "independent canonical B0 load, frozen",
                policyOrigin = "SFT-derived from B0 by this producer; 1000 supervised updates on the pinned PAD chosen sides",
                topologySha256 = topology,
                loraConfigurationSha256 = loraIdentity,
                bindings = bindings.Select(binding => new { binding.Key, elements = binding.Parameter.Value.Data.Length }).ToArray(),
                dataProvenance = new { sourcePath = $"{SharedRoot}/data.source.jsonl", sourceSha256 = sourceSha, card = "E-DPO-VALID-LENGTH" },
                note = "No transferable admission, lease or capability is serialized here."
            });

            WriteNew($"{SharedRoot}/source-manifest.json", new
            {
                familyId = FamilyId,
                pin = SourcePin,
                producerHost = HostRoot,
                copiedSources = HostSourceFingerprints(),
                configSha256 = ConfigSha256,
                tokenizerFileSha256 = TokenizerFileSha256
            });

            // The manifest of the package is published last and only after all the checks.
            var files = new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json",
                "generation.json", "tokenizer.json", "data.source.jsonl", "data.material.json",
                "authority.json", "source-manifest.json" };
            WriteNew($"{SharedRoot}/bundle.json", new
            {
                family_id = FamilyId,
                version = "v1",
                status = "COMPLETE",
                learning_qualified = qualified,
                optimizerStep = PreparationStep,
                qualificationUnit = "at least one pinned whole TRAIN response exact=false in W0 and exact=true in S0",
                acquired_ids = acquired,
                sourceOrigin = new { pin = SourcePin, card = "E-DPO-VALID-LENGTH", dataSourceSha256 = sourceSha },
                files = files.Select(name => new
                {
                    name,
                    sha256 = Sha(File.ReadAllBytes($"{SharedRoot}/{name}")),
                    bytes = new FileInfo($"{SharedRoot}/{name}").Length
                }).ToArray(),
                publishedUtc = DateTimeOffset.UtcNow
            });

            Console.WriteLine($"PREPARE_SHARED_DONE updates={CommonUpdates} qualified={qualified} " +
                              $"acquired={acquired.Length} forwards={commonForwards} wallMs={watch.Elapsed.TotalMilliseconds:F0}");
            return Task.FromResult(qualified ? 0 : 7);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"PREPARE_SHARED_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── --prepare: freezing the inputs of the consumer, without a model pass and updates ──────────

    public static Task<int> PrepareStudyAsync(string studyRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            if (!string.Equals(Normalize(studyRoot), StudyRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"PD01_STUDY_ROOT_NOT_ASSIGNED: expected {StudyRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("PD01_PREPARE_REQUIRES_VARIANT_A");
            if (File.Exists($"{studyRoot}/study.json"))
                throw new IOException("PD01_STUDY_EXISTS_OR_UNKNOWN: the existing study is preserved");

            var bundle = ReadCompleteBundle();
            Directory.CreateDirectory(studyRoot);
            Directory.CreateDirectory($"{studyRoot}/common");
            foreach (var file in Directory.GetFiles(SharedRoot))
            {
                var name = Path.GetFileName(file);
                if (name is "execution.claim" or "Prepare.ps1") continue;
                File.Copy(file, $"{studyRoot}/common/{name}", overwrite: false);
            }

            // The canonical load without a model pass: only the tokenization of the carrier is needed.
            var models = LoadModels(ct);
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            var batches = Materialize(models, sourceSha, DateTimeOffset.UtcNow, out _);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();
            var surplus = carriers.Sum(carrier => (carrier.SequenceLength - carrier.Length) + (carrier.SequenceLength - carrier.RejectedLength));
            foreach (var carrier in carriers)
                if (carrier.Length == carrier.RejectedLength || carrier.ResponseTargets.Count == 0)
                    throw new InvalidOperationException("PD01_NO_CONTRAST: both sides have the same length or no active targets");

            WriteNew($"{studyRoot}/inputs.json", new
            {
                train = Rows.Select((row, i) => new
                {
                    row.Id, row.Prompt, row.Chosen, row.Rejected,
                    promptLength = carriers[i].PromptLength,
                    chosenLength = carriers[i].Length,
                    rejectedLength = carriers[i].RejectedLength,
                    paddedLength = carriers[i].SequenceLength,
                    chosenPadding = carriers[i].SequenceLength - carriers[i].Length,
                    rejectedPadding = carriers[i].SequenceLength - carriers[i].RejectedLength,
                    activeChosenTargets = carriers[i].Length - carriers[i].PromptLength,
                    activeRejectedTargets = carriers[i].RejectedLength - carriers[i].PromptLength,
                    digestSha256 = carriers[i].DigestSha256
                }).ToArray(),
                paddingSurplusPositions = surplus,
                dataSource = new { path = $"{SharedRoot}/data.source.jsonl", sha256 = sourceSha },
                tokenizerStateSha256 = models.Tokenizer.ComputeStateSha256()
            });

            WriteNew($"{studyRoot}/study.json", new
            {
                experimentId = ExperimentId,
                attemptRoot = StudyRoot,
                factor = "execution view of an exact DPO side: arm A runs both sides at the padded length max(Lc,Lr), arm B runs each side at its own valid length",
                sharedStart = new
                {
                    familyId = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    bundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                    status = bundle.GetProperty("status").GetString(),
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    optimizerStep = bundle.GetProperty("optimizerStep").GetInt32(),
                    restoreMode = "weights and RNG restored; a fresh DPO optimizer starts at step 0 in both arms"
                },
                armOrder = new[] { "A", "B" },
                budget = new { commonUpdates = 0, commonReadouts = 0, armUpdates = 2, trainingForwardsPerArm = 8, backwardsPerArm = 4, diagTrainForwardsPerArm = 4, generate = 0 },
                noRetry = true,
                owner = new { pid = process.Id, startedUtc = DateTimeOffset.UtcNow }
            });

            Console.WriteLine($"PREPARE_DONE modelForwards=0 updates=0 generations=0 paddingSurplus={surplus}");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"PREPARE_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── --arm A|B: two real preference updates on one restored start ──────────────────────────────

    public static Task<int> RunArmAsync(string arm, string armRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (arm != CompiledVariant)
                throw new InvalidOperationException($"PD01_VARIANT_MISMATCH: binary is {CompiledVariant}, arm {arm} requested");
            if (!string.Equals(Normalize(armRoot), $"{StudyRoot}/{arm}", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"PD01_ARM_ROOT_NOT_ASSIGNED: expected {StudyRoot}/{arm}");
            if (Directory.Exists(armRoot)) throw new IOException("PD01_ARM_EXISTS_OR_UNKNOWN: preserved");
            if (!File.Exists($"{StudyRoot}/study.json")) throw new InvalidOperationException("PD01_STUDY_NOT_PREPARED");

            var bundle = ReadCompleteBundle();
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(armRoot);
            var checkpointRoot = $"{armRoot}/checkpoints";
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot);
            WriteNew($"{armRoot}/issued.json", new
            {
                experimentId = ExperimentId, arm, compiledVariant = CompiledVariant,
                factor = arm == "A" ? "padded execution length max(Lc,Lr) for both sides" : "valid execution length of each side",
                sharedBundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                pid = process.Id, issuedUtc = startedUtc
            });

            Beat($"arm {arm}: canonical load and restore of the shared learned start");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;
            models.Policy.LoadCheckpoint($"{SharedRoot}/S0.weights.bin");
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(models.Policy.Config, models.LoraConfig, models.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(models.LoraConfig, models.Seeds);
            var sharedRng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("PD01_RNG_UNREADABLE");
            models.Policy.RestoreRandomState(sharedRng, new LlmModelRandomStateIdentity(topology, loraIdentity));

            var startWeights = AdapterValues(models.Policy, models.LoraConfig);
            var startDigest = Sha(Bytes(startWeights));
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            var batches = Materialize(models, sourceSha, startedUtc, out var content);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();

            var forwards = 0;
            Beat($"arm {arm}: training readout of the restored start");
            var diagBefore = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();

            // The recipient, the profile, the lawful authority and the lease are created anew after S0 is loaded.
            var adapters = AttachedAdapters(models.Policy, models.LoraConfig);
            var recipient = DpoProjectLoraRecipient.Capture(models.Policy, models.Reference, adapters, models.LoraConfig);
            var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);
            var salt = AuthoritySalt();
            var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
            var live = true;
            var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
                legal.ValidateBatch, () => live, null,
                legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
                legal.SealLogicalCapabilityExecutableManifest,
                legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

            var traces = new List<object>();
            var stepRecords = new List<object>();
            double trainWallMs;
            long trainAllocated;
            int finalStep;

            using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
                .AcquireCodeDocumentationTrainingLease(content, ExperimentId + ":" + arm));
            try
            {
                var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
                var observer = new DpoTrainerPublicationObserver
                {
                    BeforePolicyFinalMove = bundleState =>
                    {
                        _ = Require(RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                            checkpointRoot, bundleState.Step, bundleState.OptimizerState, ct));
                        if (bundleState.RandomState is null) throw new InvalidOperationException("PD01_RANDOM_STATE_MISSING");
                        _ = Require(RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
                            Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundleState.Step)),
                            bundleState.RandomState));
                    }
                };

                // A fresh preference optimizer from step 0: the moments of supervised training are not imported.
                var trainer = DpoTrainer.CreateForProjectLora(models.Policy, models.Reference, checkpointRoot,
                    mutation, recipient, profile, null, observer,
                    step => models.Policy.CaptureRandomState(topology, loraIdentity, step),
                    state => models.Policy.RestoreRandomState(state, new(topology, loraIdentity)));
                if (trainer.ExportOptimizerState().Step != 0)
                    throw new InvalidOperationException("PD01_DPO_OPTIMIZER_NOT_FRESH");

                // The observer is the same in both arms: it only copies already computed values.
                DpoTrainer.PD01BeforeApplyOptimizer = (step, chosenLogits, rejectedLogits, chosenLength, rejectedLength) =>
                    traces.Add(new
                    {
                        step,
                        chosenExecutionLength = chosenLength,
                        rejectedExecutionLength = rejectedLength,
                        activeChosenTargets = chosenLogits.Length,
                        activeRejectedTargets = rejectedLogits.Length,
                        activeChosenLogits = chosenLogits,
                        activeRejectedLogits = rejectedLogits,
                        gradients = AdapterBindings(models.Policy, models.LoraConfig).Select(binding => new
                        {
                            binding.Key,
                            l2 = L2(binding.Parameter.Value.Grad),
                            sha256 = binding.Parameter.Value.Grad is null ? null : Sha(Bytes(binding.Parameter.Value.Grad!.Data.ToArray()))
                        }).ToArray()
                    });

                var watch = Stopwatch.StartNew();
                var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
                for (var index = 0; index < batches.Count; index++)
                {
                    ct.ThrowIfCancellationRequested();
                    var step = index + 1;
                    Beat($"arm {arm}: preference update {step} on {Rows[index].Id}");
                    var timing = new DpoStepVectorTiming();
                    var before = AdapterValues(models.Policy, models.LoraConfig);
                    var stepWatch = Stopwatch.StartNew();
                    var metrics = trainer.StepVector(new[] { batches[index] }, step, timing);
                    stepWatch.Stop();
                    var after = AdapterValues(models.Policy, models.LoraConfig);
                    stepRecords.Add(new
                    {
                        step, id = Rows[index].Id, metrics,
                        wallMs = stepWatch.Elapsed.TotalMilliseconds,
                        timing = timing.Snapshot(),
                        weightDelta = Delta(before, after),
                        optimizerStep = trainer.ExportOptimizerState().Step
                    });
                }

                watch.Stop();
                trainWallMs = watch.Elapsed.TotalMilliseconds;
                trainAllocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
                finalStep = trainer.ExportOptimizerState().Step;
            }
            finally
            {
                DpoTrainer.PD01BeforeApplyOptimizer = null;
                live = false;
            }

            Beat($"arm {arm}: training readout after the two preference updates");
            var diagAfter = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();
            var endWeights = AdapterValues(models.Policy, models.LoraConfig);
            var finalPath = $"{armRoot}/final.weights.bin";
            using (var stream = new FileStream(finalPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            { models.Policy.SaveCheckpointToStream(stream); stream.Flush(flushToDisk: true); }

            process.Refresh();
            WriteNew($"{armRoot}/metrics.json", new
            {
                experimentId = ExperimentId, arm, compiledVariant = CompiledVariant,
                sharedStart = new
                {
                    bundle = $"{SharedRoot}/bundle.json",
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    commonUpdatesHere = 0, commonReadoutsHere = 0,
                    startWeightsSha256 = startDigest
                },
                carriers = Rows.Select((row, i) => new
                {
                    row.Id,
                    promptLength = carriers[i].PromptLength,
                    chosenLength = carriers[i].Length,
                    rejectedLength = carriers[i].RejectedLength,
                    paddedLength = carriers[i].SequenceLength,
                    digestSha256 = carriers[i].DigestSha256
                }).ToArray(),
                steps = stepRecords,
                observer = traces,
                diagTrain = new
                {
                    before = Rows.Select((row, i) => new { id = row.Id, score = diagBefore[i] }).ToArray(),
                    after = Rows.Select((row, i) => new { id = row.Id, score = diagAfter[i] }).ToArray(),
                    forwards
                },
                finalWeights = new
                {
                    path = finalPath,
                    sha256 = Sha(File.ReadAllBytes(finalPath)),
                    adapterValuesSha256 = Sha(Bytes(endWeights)),
                    deltaFromStart = Delta(startWeights, endWeights)
                },
                costs = new
                {
                    trainingWallMs = trainWallMs,
                    trainingAllocatedBytes = trainAllocated,
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    totalProcessorMs = process.TotalProcessorTime.TotalMilliseconds
                },
                budgetActual = new
                {
                    updates = batches.Count, trainingForwards = batches.Count * 4,
                    backwards = batches.Count * 2, diagTrainForwards = forwards, generate = 0
                },
                finalOptimizerStep = finalStep,
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "Two preference updates on two pinned PAD pairs after a shared start; held-out accuracy is not measured."
            });

            var executed = traces.Count == 0 ? "none" : string.Join(";", traces.Select(trace =>
                JsonSerializer.SerializeToElement(trace).GetProperty("chosenExecutionLength").GetInt32() + "/" +
                JsonSerializer.SerializeToElement(trace).GetProperty("rejectedExecutionLength").GetInt32()));
            Console.WriteLine($"ARM_{arm}_DONE updates={batches.Count} optimizerStep={finalStep} executionLengths={executed} wallMs={trainWallMs:F0}");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ARM_{arm}_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── --summarize: only reading the receipts ────────────────────────────────────────────────────

    public static Task<int> SummarizeAsync(string studyRoot, CancellationToken ct)
    {
        try
        {
            if (!string.Equals(Normalize(studyRoot), StudyRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"PD01_STUDY_ROOT_NOT_ASSIGNED: expected {StudyRoot}");
            if (File.Exists($"{studyRoot}/pair-summary.json"))
                throw new IOException("PD01_SUMMARY_EXISTS: preserved");

            var documents = new Dictionary<string, JsonElement>();
            foreach (var arm in new[] { "A", "B" })
            {
                var path = $"{studyRoot}/{arm}/metrics.json";
                if (!File.Exists(path)) throw new InvalidOperationException($"PD01_ARM_METRICS_MISSING: {arm}");
                documents[arm] = JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone();
            }

            var comparisons = new List<object>();
            var equivalent = true;
            for (var index = 0; index < 2; index++)
            {
                var a = documents["A"].GetProperty("steps")[index];
                var b = documents["B"].GetProperty("steps")[index];
                var traceA = documents["A"].GetProperty("observer")[index];
                var traceB = documents["B"].GetProperty("observer")[index];
                var lossA = a.GetProperty("metrics").GetProperty("Loss").GetSingle();
                var lossB = b.GetProperty("metrics").GetProperty("Loss").GetSingle();
                var marginA = a.GetProperty("metrics").GetProperty("RewardMargin").GetSingle();
                var marginB = b.GetProperty("metrics").GetProperty("RewardMargin").GetSingle();
                var logitsA = traceA.GetProperty("activeChosenLogits").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                var logitsB = traceB.GetProperty("activeChosenLogits").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                var logitsClose = logitsA.Length == logitsB.Length &&
                    logitsA.Zip(logitsB).All(pair => Close(pair.First, pair.Second));
                var lossClose = Close(lossA, lossB);
                var marginClose = Close(marginA, marginB);
                equivalent &= lossClose && marginClose && logitsClose;
                comparisons.Add(new
                {
                    step = index + 1,
                    chosenExecutionLengthA = traceA.GetProperty("chosenExecutionLength").GetInt32(),
                    chosenExecutionLengthB = traceB.GetProperty("chosenExecutionLength").GetInt32(),
                    rejectedExecutionLengthA = traceA.GetProperty("rejectedExecutionLength").GetInt32(),
                    rejectedExecutionLengthB = traceB.GetProperty("rejectedExecutionLength").GetInt32(),
                    activeTargetsEqual =
                        traceA.GetProperty("activeChosenTargets").GetInt32() == traceB.GetProperty("activeChosenTargets").GetInt32() &&
                        traceA.GetProperty("activeRejectedTargets").GetInt32() == traceB.GetProperty("activeRejectedTargets").GetInt32(),
                    lossA, lossB, lossClose,
                    marginA, marginB, marginClose,
                    activeChosenLogitsClose = logitsClose,
                    wallMsA = a.GetProperty("wallMs").GetDouble(),
                    wallMsB = b.GetProperty("wallMs").GetDouble()
                });
            }

            var weightsA = documents["A"].GetProperty("finalWeights").GetProperty("adapterValuesSha256").GetString();
            var weightsB = documents["B"].GetProperty("finalWeights").GetProperty("adapterValuesSha256").GetString();
            var startA = documents["A"].GetProperty("sharedStart").GetProperty("startWeightsSha256").GetString();
            var startB = documents["B"].GetProperty("sharedStart").GetProperty("startWeightsSha256").GetString();
            var wallA = documents["A"].GetProperty("costs").GetProperty("trainingWallMs").GetDouble();
            var wallB = documents["B"].GetProperty("costs").GetProperty("trainingWallMs").GetDouble();
            var allocA = documents["A"].GetProperty("costs").GetProperty("trainingAllocatedBytes").GetInt64();
            var allocB = documents["B"].GetProperty("costs").GetProperty("trainingAllocatedBytes").GetInt64();

            WriteNew($"{studyRoot}/pair-summary.json", new
            {
                experimentId = ExperimentId,
                status = "MEASURED_PAIR_SUMMARY",
                producedBy = "receipt reader; no model call, no arm re-run",
                negativeControl = new
                {
                    description = "both arms start from the same restored weights and see the same active targets; only the execution view may differ",
                    startWeightsSha256A = startA, startWeightsSha256B = startB,
                    startIdentical = startA == startB,
                    activeTargetsEqualEveryStep = comparisons.All(row => (bool)row.GetType().GetProperty("activeTargetsEqual")!.GetValue(row)!)
                },
                equivalence = new
                {
                    description = "the valid-length view is expected to be numerically equivalent: the padded tail is masked out anyway",
                    tolerance = "abs(a-b) <= 1e-6 + 1e-4*max(abs(a),abs(b))",
                    allStepsClose = equivalent,
                    finalAdapterValuesSha256A = weightsA,
                    finalAdapterValuesSha256B = weightsB,
                    finalWeightsBitIdentical = weightsA == weightsB
                },
                cost = new
                {
                    trainingWallMsA = wallA, trainingWallMsB = wallB,
                    trainingWallMsDelta = wallB - wallA,
                    trainingWallMsPercent = wallA > 0 ? (wallB - wallA) / wallA * 100d : 0d,
                    trainingAllocatedBytesA = allocA, trainingAllocatedBytesB = allocB,
                    trainingAllocatedBytesDelta = allocB - allocA,
                    trainingAllocatedBytesPercent = allocA > 0 ? (double)(allocB - allocA) / allocA * 100d : 0d,
                    note = "one process per arm in a fixed order; wall time and peak memory are observations without an established causal effect"
                },
                steps = comparisons,
                arms = documents.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
            });

            Console.WriteLine($"SUMMARIZE_DONE equivalent={equivalent} weightsIdentical={(weightsA == weightsB)} " +
                              $"wallMsA={wallA:F0} wallMsB={wallB:F0} allocA={allocA} allocB={allocB}");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"SUMMARIZE_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── common helpers ────────────────────────────────────────────────────────────────────────────

    private sealed record CarrierInfo(IReadOnlyList<int> Ids, float[] Mask, int PromptLength, int Length,
        int RejectedLength, int SequenceLength, IReadOnlyList<int> ResponseTargets, string DigestSha256);

    private static byte[] SourceJsonlBytes()
    {
        var text = string.Concat(Rows.Select(row => JsonSerializer.Serialize(new
        { id = row.Id, prompt = row.Prompt, chosen = row.Chosen, rejected = row.Rejected }) + "\n"));
        return new UTF8Encoding(false).GetBytes(text);
    }

    // The carrier and the admission are built by the original native chain: the data governance decision,
    // the typed admission of the pair, the projection of the content and the real materializer.
    private static IReadOnlyList<DpoVectorBatch> Materialize(
        SimulationDpoModelContext models, string sourceSha, DateTimeOffset utc, out DpoTrainingContentBatch content)
    {
        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
        var rich = Rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, "code-documentation", utc)
        {
            GovernanceDecision = governance,
            ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
            RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator)
        }).ToArray();
        _ = Require(TrainingDataGovernanceAdmission.Validate(rich));
        content = Require(DpoPairTrainingContentAuthority.Project(rich));
        var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
        {
            ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind,
            RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind
        }).ToArray();
        var batches = Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, models.Tokenizer));
        if (batches.Count != Rows.Length) throw new InvalidOperationException("PD01_BATCH_COUNT_UNEXPECTED");
        foreach (var batch in batches)
            _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return batches;
    }

    // A row of training and reading: the checked identifiers of the chosen side without the tail of the padding.
    private static CarrierInfo Carrier(DpoBatch batch)
    {
        var material = batch.ExactMaterial ?? throw new InvalidOperationException("PD01_EXACT_MATERIAL_MISSING");
        var ids = new int[material.ChosenLength];
        for (var i = 0; i < ids.Length; i++) ids[i] = (int)batch.ChosenIds.Data[i];
        var mask = new float[material.ChosenLength];
        for (var i = 0; i < mask.Length; i++) mask[i] = batch.ChosenResponseMask!.Data[i];
        var targets = new List<int>();
        for (var i = 0; i < ids.Length - 1; i++) if (mask[i + 1] != 0f) targets.Add(i);
        if (targets.Count == 0) throw new InvalidOperationException("PD01_NO_RESPONSE_TARGETS");
        return new CarrierInfo(ids, mask, material.PromptLength, material.ChosenLength,
            material.RejectedLength, material.SequenceLength, targets, material.DigestSha256);
    }

    // Reading the training panel: a shifted input, the target ids[i+1], only the assigned answer positions.
    private static ResponseScore Score(LlmModel model, CarrierInfo carrier, ref int forwards)
    {
        var inputs = new float[carrier.Ids.Count - 1];
        for (var i = 0; i < inputs.Length; i++) inputs[i] = carrier.Ids[i];
        var logits = model.Forward(new Tensor(inputs, new TensorShape(1, inputs.Length)), training: false);
        forwards++;

        var vocabulary = logits.Shape.Dimensions[2];
        var sum = 0f;
        var correct = 0;
        long rankSum = 0;
        foreach (var i in carrier.ResponseTargets)
        {
            var target = carrier.Ids[i + 1];
            var maxValue = float.NegativeInfinity;
            var best = 0;
            for (var j = 0; j < vocabulary; j++)
            {
                var value = logits.Data[i * vocabulary + j];
                if (value > maxValue) { maxValue = value; best = j; }
            }

            var logSumExp = 0f;
            for (var j = 0; j < vocabulary; j++) logSumExp += MathF.Exp(logits.Data[i * vocabulary + j] - maxValue);
            sum += -(logits.Data[i * vocabulary + target] - maxValue - MathF.Log(logSumExp));
            if (best == target) correct++;
            var goldLogit = logits.Data[i * vocabulary + target];
            var above = 0;
            for (var j = 0; j < vocabulary; j++) if (logits.Data[i * vocabulary + j] > goldLogit) above++;
            rankSum += above + 1;
        }

        var count = carrier.ResponseTargets.Count;
        return new ResponseScore(count, correct, correct == count, sum / count, (double)rankSum / count);
    }

    private static LoraLinear[] AttachedAdapters(LlmModel policy, LoraConfig config) =>
        Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => config.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();

    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel policy, LoraConfig config)
    {
        var allowed = AttachedAdapters(policy, config)
            .SelectMany(adapter => adapter.AdapterParameters).Select(parameter => parameter.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var bindings = policy.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();
        if (bindings.Length != 16 || bindings.Select(binding => binding.Key).Distinct(StringComparer.Ordinal).Count() != 16)
            throw new InvalidOperationException($"PD01_BINDINGS_UNEXPECTED: {bindings.Length}");
        return bindings;
    }

    private static float[] AdapterValues(LlmModel policy, LoraConfig config) =>
        AdapterBindings(policy, config).SelectMany(binding => binding.Parameter.Value.Data).ToArray();

    private static Dictionary<string, string> NamedDigests(LlmModel model) =>
        model.GetCheckpointParameterEntries().ToDictionary(
            entry => entry.Key,
            entry => Sha(Bytes(entry.Parameter.Value.Data.ToArray())),
            StringComparer.Ordinal);

    private static Dictionary<string, string> BaseDigests(LlmModel model)
    {
        var baseParameters = model.BaseParameters.Select(parameter => parameter.Value).ToHashSet(ReferenceEqualityComparer.Instance);
        return model.GetCheckpointParameterEntries()
            .Where(entry => baseParameters.Contains(entry.Parameter.Value))
            .ToDictionary(entry => entry.Key, entry => Sha(Bytes(entry.Parameter.Value.Data.ToArray())), StringComparer.Ordinal);
    }

    private static object Delta(float[] before, float[] after)
    {
        var norm = 0.0;
        var maximum = 0.0;
        for (var i = 0; i < before.Length; i++)
        {
            var difference = (double)after[i] - before[i];
            norm += difference * difference;
            maximum = Math.Max(maximum, Math.Abs(difference));
        }

        return new { values = before.Length, l2 = Math.Sqrt(norm), maxAbsolute = maximum };
    }

    private static double L2(Tensor? gradient)
    {
        if (gradient is null) return 0d;
        var sum = 0.0;
        foreach (var value in gradient.Data) sum += (double)value * value;
        return Math.Sqrt(sum);
    }

    private static bool Close(float a, float b) => Math.Abs(a - b) <= 1e-6 + 1e-4 * Math.Max(Math.Abs(a), Math.Abs(b));

    private static byte[] Bytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    // The salt of the lawful authority is one per study and is the same in both arms.
    private static byte[] AuthoritySalt()
    {
        var path = $"{StudyRoot}/authority-salt.bin";
        if (File.Exists(path))
        {
            var existing = File.ReadAllBytes(path);
            if (existing.Length != 32) throw new InvalidOperationException("PD01_AUTHORITY_SALT_INVALID");
            return existing;
        }

        var salt = RandomNumberGenerator.GetBytes(32);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(salt);
        stream.Flush(flushToDisk: true);
        return salt;
    }

    private static object[] HostSourceFingerprints() =>
        Directory.GetFiles($"{HostRoot}/Common", "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles($"{HostRoot}/{CompiledVariant}", "*.cs", SearchOption.AllDirectories))
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => (object)new
            {
                path = path.Replace('\\', '/'),
                sha256 = Sha(File.ReadAllBytes(path))
            })
            .ToArray();

    private static SimulationDpoModelContext LoadModels(CancellationToken cancellationToken)
    {
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null) throw new InvalidOperationException(verified.ErrorCode);
        var options = verified.Value;

        CodeDocumentationRepositoryOwnedModelCheckpointStart Load()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null) throw new InvalidOperationException(loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.Step != 1 || parent.ParentCheckpoint is not null ||
                parent.ManifestSha256 != B0ManifestSha256 || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate ||
                loaded.Value.Model.GetCheckpointParameterEntries().Count != 55 ||
                loaded.Value.Model.BaseParameters.Count != 39)
                throw new InvalidOperationException("PD01_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value;
        }

        var policy = Load();
        var reference = Load();
        var weights = Path.GetFullPath(Path.Combine(RepositoryRoot, policy.ParentManifest!.RepositoryRelativeWeightsPath));
        return new(policy.Model, reference.Model, options.Tokenizer, options.StartRequest.LoraConfig!,
            options.StartRequest.AdapterSeedAuthority!, weights, B0WeightsSha256,
            token => { token.ThrowIfCancellationRequested(); return Load().Model; });
    }

    private static JsonElement ReadCompleteBundle()
    {
        var path = $"{SharedRoot}/bundle.json";
        if (!File.Exists(path))
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: the family bundle is missing; no local preparation is allowed");
        var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (root.GetProperty("status").GetString() != "COMPLETE" || !root.GetProperty("learning_qualified").GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: the bundle is not COMPLETE and qualified");
        return root.Clone();
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException(result.ErrorCode + ":" + result.ErrorMessage);

    private static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static void Beat(string message) => Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss}] {message}");
}
