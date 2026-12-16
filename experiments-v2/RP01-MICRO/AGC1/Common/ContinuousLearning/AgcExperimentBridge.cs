// The bridge of experiment GRAD-ACCUM-COPY-01 (number 37 in the queue of cards).
//
// The card changes exactly one place: at the first arrival of a gradient the accumulation
// of the gradient in the tensor core created an outer copy of the array through ToArray, although
// the tensor constructor makes a protective copy anyway. In arm B the outer copy is removed.
// Everything else (the model, the preference trainer, the reference, the adapters, the masks, the data,
// the optimizer, the random numbers and the publication) is the same in both arms.
//
// There are two assigned roles in this file:
//   1. the producer of the common trained start of the family h512-postfix-one
//      (exactly 1000 supervised trainings on one pinned row);
//   2. the consumer: restoring this start and one real preference
//      update per arm, around which the cost and the states are taken.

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

public static class AgcExperimentBridge
{
    public const string CompiledVariant =
#if AGC_ARM_B
        "B";
#else
        "A";
#endif

    private const string ExperimentId = "GRAD-ACCUM-COPY-01";
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1";
    private const string StudyRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/results/attempt-0001";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1";
    private const string FamilyId = "h512-postfix-one";
    private const string FixturePath = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/in/train.jsonl";
    private const string SourcePin = "883496bca18113bf37e0afe683c75b05a0075048";
    private const string FixtureSha256 = "5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string TokenizerFileSha256 = "e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";

    // The preparation: exactly 1000 presentations of the only pinned row.
    private const int CommonUpdates = 1000;
    private const int TotalSteps = 1004;
    private const float SftLearningRate = 0.001f;
    private const int PreparationStep = 1000;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record ResponseScore(int ResponseTargets, int CorrectTargets, bool ResponseExact,
        float MeanNll, double MeanGoldRank, int[] PerTokenGoldRank, bool[] PerTokenExact,
        int[] GoldIds, int[] PredictedIds, float[] TargetWeights, double TargetWeightSum,
        double ReadoutElapsedMs, long ReadoutAllocatedBytes);

    private sealed record CarrierInfo(IReadOnlyList<int> Ids, float[] Mask, int PromptLength, int Length,
        int RejectedLength, int SequenceLength, IReadOnlyList<int> ResponseTargets, string DigestSha256);

    // A refusal of the consumer: the common trained start is absent or is not qualified.
    private sealed class SharedStartUnavailableException(string message) : Exception(message);

    // ── --prepare-shared: the only producer of the common trained start ────────────────────────

    public static Task<int> PrepareSharedAsync(string sharedRoot, string ownerNonce, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (!string.Equals(Normalize(sharedRoot), SharedRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"AGC_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("AGC_PREPARE_SHARED_REQUIRES_VARIANT_A");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new ArgumentException("AGC_OWNER_NONCE_REQUIRED");
            if (File.Exists($"{SharedRoot}/bundle.json"))
                throw new IOException("AGC_SHARED_BUNDLE_EXISTS: existing bundle is reused, never rebuilt");
            Directory.CreateDirectory(SharedRoot);

            // The owner of the family is marked before any load of a model and any pass.
            if (!File.Exists($"{SharedRoot}/execution.claim"))
            {
                using var claim = new FileStream($"{SharedRoot}/execution.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None);
                var text = new UTF8Encoding(false).GetBytes(
                    $"family={FamilyId}\nproducer={HostRoot}\nnonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                claim.Write(text);
                claim.Flush(flushToDisk: true);
            }

            // The data of the family: an exact byte copy of the card's pinned file.
            if (!File.Exists($"{SharedRoot}/data.source.jsonl")) File.Copy(FixturePath, $"{SharedRoot}/data.source.jsonl");
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            if (sourceSha != FixtureSha256) throw new InvalidOperationException($"AGC_FIXTURE_SHA_MISMATCH: {sourceSha}");

            var rows = Rows();
            Beat("производитель: канонический загрузчик сохранённого корня");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;

            var batches = Materialize(models, rows, sourceSha, startedUtc, out _);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();
            var w0Base = BaseDigests(models.Policy);

            // The panel before the training: one reading of the only row, there is no training here.
            var commonForwards = 0;
            var w0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            Beat($"производитель: панель до обучения снята, точный ответ={w0[0].ResponseExact}");

            // Exactly 1000 native supervised training steps on one row.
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
                order.Add(0);
                losses.Add(trainer.TrainSupervisedNextTokenStep(models.Policy, optimizer, carriers[0].Ids, 1f));
                if ((update + 1) % 50 == 0)
                    Beat($"производитель: обновление {update + 1}/{CommonUpdates} потеря={losses[^1]:F6}");
            }

            watch.Stop();
            var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
            var optimizerState = optimizer.ExportPortableState(bindings);
            if (optimizerState.Step != PreparationStep)
                throw new InvalidOperationException($"AGC_PREPARATION_STEP_UNEXPECTED: {optimizerState.Step}");

            // The panel after the training on the same carrier and the same answer mask.
            var s0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            var acquired = rows.Where((row, i) => !w0[i].ResponseExact && s0[i].ResponseExact).Select(row => row.Id).ToArray();
            var qualified = acquired.Length > 0;
            Beat($"производитель: панель после обучения снята, квалифицировано={qualified}");

            // The order of saving: first the independent records, then the checks.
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
                producerCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/GRAD-ACCUM-COPY-01.md",
                learning_qualified = qualified,
                completed_updates = CommonUpdates,
                failure_reason = qualified ? null : "the pinned TRAIN response did not move from exact=false before training to exact=true after training",
                acquired_ids = acquired,
                exact_by_id_W0 = rows.Select((row, i) => new { id = row.Id, exact = w0[i].ResponseExact }).ToArray(),
                exact_by_id_S0 = rows.Select((row, i) => new { id = row.Id, exact = s0[i].ResponseExact }).ToArray(),
                panel = new
                {
                    W0 = rows.Select((row, i) => new { id = row.Id, score = w0[i] }).ToArray(),
                    S0 = rows.Select((row, i) => new { id = row.Id, score = s0[i] }).ToArray()
                },
                carrier = new
                {
                    rule = "segmented exact DPO material; supervised rows are the validated chosen-side ids [0..ChosenLength)",
                    rows = rows.Select((row, i) => new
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
                policyOrigin = "SFT-derived policy from the pinned saved root; not a canonical DPO parent manifest",
                origin = new { sourcePin = SourcePin, dataSourceSha256 = sourceSha, b0ManifestSha256 = B0ManifestSha256, b0WeightsSha256 = B0WeightsSha256 },
                rng = new { topologySha256 = topology, loraConfigurationSha256 = loraIdentity, randomStateStep = PreparationStep },
                optimizerStep = optimizerState.Step,
                order = new { pattern = "single pinned row simulation-csharp-doc-f06-008", perRow = CommonUpdates },
                writeOutcomes,
                limitation = "Narrow whole-response memorisation of one pinned row; not a general rule and not a held-out result."
            });

            if (weightsError is not null)
                throw new InvalidOperationException("AGC_SHARED_WEIGHTS_WRITE_FAILED: " + weightsError);

            // The typed check, a fresh load and a comparison of the states, without new passes of the model.
            Beat("производитель: типизированная проверка и повторное чтение");
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                    new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("AGC_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            var fresh = LoadModels(ct);
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; fresh.Policy.LoadCheckpoint(load); }

            var loadedS0 = NamedDigests(fresh.Policy);
            if (loadedS0.Count != 55 || liveS0.Count != 55)
                throw new InvalidOperationException($"AGC_SHARED_KEY_COUNT_UNEXPECTED: {loadedS0.Count}");
            foreach (var pair in liveS0)
                if (!loadedS0.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("AGC_SHARED_WEIGHTS_READBACK_MISMATCH: " + pair.Key);

            var freshBase = BaseDigests(fresh.Policy);
            foreach (var pair in w0Base)
                if (!freshBase.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("AGC_SHARED_FROZEN_BASE_CHANGED: " + pair.Key);

            var freshBindings = AdapterBindings(fresh.Policy, fresh.LoraConfig);
            var importedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(optimizerBytes)
                ?? throw new InvalidOperationException("AGC_SHARED_OPTIMIZER_UNREADABLE");
            if (!importedOptimizer.TryImportPortableState(freshBindings, portable))
                throw new InvalidOperationException("AGC_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var reexported = importedOptimizer.ExportPortableState(freshBindings);
            if (reexported.Step != PreparationStep || !reexported.ToBytes().SequenceEqual(optimizerBytes))
                throw new InvalidOperationException("AGC_SHARED_OPTIMIZER_ROUNDTRIP_MISMATCH");

            var freshTopology = LoraRandomStateIdentity.ComputeTopologySha256(fresh.Policy.Config, fresh.LoraConfig, fresh.Seeds);
            var freshLora = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fresh.LoraConfig, fresh.Seeds);
            var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
                ?? throw new InvalidOperationException("AGC_SHARED_RNG_UNREADABLE");
            fresh.Policy.RestoreRandomState(restored, new LlmModelRandomStateIdentity(freshTopology, freshLora));
            var recaptured = fresh.Policy.CaptureRandomState(freshTopology, freshLora, PreparationStep);
            if (!JsonSerializer.SerializeToUtf8Bytes(recaptured).SequenceEqual(rngBytes))
                throw new InvalidOperationException("AGC_SHARED_RNG_ROUNDTRIP_MISMATCH");

            // The other mandatory files of the family.
            File.Copy($"{RepositoryRoot}/config/code-documentation/generation-v1.json", $"{SharedRoot}/generation.json");
            File.Copy($"{RepositoryRoot}/config/code-documentation/tokenizer.json", $"{SharedRoot}/tokenizer.json");
            WriteNew($"{SharedRoot}/data.material.json", new
            {
                familyId = FamilyId,
                origin = "materialized by the producer from the pinned fixture row",
                sourcePath = $"{SharedRoot}/data.source.jsonl",
                sourceSha256 = sourceSha,
                tokenizerStateSha256 = models.Tokenizer.ComputeStateSha256(),
                order,
                weight = 1f,
                rows = rows.Select((row, i) => new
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
                referenceOrigin = "independent canonical saved-root load, frozen",
                policyOrigin = "SFT-derived from the saved root by this producer; 1000 supervised updates on the pinned chosen side",
                topologySha256 = topology,
                loraConfigurationSha256 = loraIdentity,
                bindings = bindings.Select(binding => new { binding.Key, elements = binding.Parameter.Value.Data.Length }).ToArray(),
                dataProvenance = new { sourcePath = $"{SharedRoot}/data.source.jsonl", sourceSha256 = sourceSha, card = ExperimentId },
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
                qualificationUnit = "the pinned whole TRAIN response is exact=false before training and exact=true after training",
                acquired_ids = acquired,
                sourceOrigin = new { pin = SourcePin, card = ExperimentId, dataSourceSha256 = sourceSha },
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

    // ── run-arm A|B: one real preference update on the restored start ───────────────────────────

    public static Task<int> RunArmAsync(string arm, string armRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (arm != CompiledVariant)
                throw new InvalidOperationException($"AGC_VARIANT_MISMATCH: binary is {CompiledVariant}, arm {arm} requested");
            if (!string.Equals(Normalize(armRoot), $"{StudyRoot}/{arm}", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"AGC_ARM_ROOT_NOT_ASSIGNED: expected {StudyRoot}/{arm}");
            Directory.CreateDirectory(StudyRoot);
            if (Directory.Exists(armRoot)) throw new IOException("AGC_ARM_EXISTS_OR_UNKNOWN: preserved");

            // The mark of an arm's start is created once and is never rewritten.
            var markerPath = $"{StudyRoot}/{arm}.started.json";
            if (File.Exists(markerPath))
                throw new IOException("AGC_ATTEMPT_EXISTS_OR_UNKNOWN: prior attempt preserved, not replayed");

            using (var marker = new FileStream(markerPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var text = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
                {
                    experimentId = ExperimentId,
                    runId = ExperimentId + ":" + arm,
                    arm,
                    compiledVariant = CompiledVariant,
                    pid = process.Id,
                    startedUtc = startedUtc.ToString("O")
                }, Json));
                marker.Write(text);
                marker.Flush(flushToDisk: true);
            }

            // The precondition of the consumer: the common trained start must be ready and qualified.
            var bundle = ReadCompleteBundle(arm, startedUtc, process.Id);
            var rows = Rows();

            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(armRoot);
            var checkpointRoot = $"{armRoot}/checkpoints";
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot);

            // The mark of the arm's training is created before the model is loaded and checks the same owner.
            var ownerNonce = Environment.GetEnvironmentVariable("RP01_OWNER_NONCE");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new InvalidOperationException("AGC_OWNER_NONCE_MISSING");
            using (var ownerClaim = JsonDocument.Parse(File.ReadAllText($"{HostRoot}/host/execution.claim")))
            {
                if (ownerClaim.RootElement.GetProperty("owner_nonce").GetString() != ownerNonce)
                    throw new InvalidOperationException("AGC_OWNER_NONCE_MISMATCH");
            }

            using (var training = new FileStream($"{armRoot}/training.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var claimText = new UTF8Encoding(false).GetBytes(
                    $"experiment={ExperimentId}\narm={arm}\nowner_nonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                training.Write(claimText);
                training.Flush(flushToDisk: true);
            }
            WriteNew($"{armRoot}/issued.json", new
            {
                experimentId = ExperimentId, runId = ExperimentId + ":" + arm, arm,
                compiledVariant = CompiledVariant,
                factor = arm == "A"
                    ? "original first-gradient acceptance: the incoming array is copied by ToArray before the tensor constructor copies it again"
                    : "the outer ToArray copy is removed; the tensor constructor still makes its defensive copy",
                sharedBundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                trainJsonlSha256 = Sha(File.ReadAllBytes(FixturePath)),
                sourceFingerprints = HostSourceFingerprints(),
                pid = process.Id, issuedUtc = startedUtc
            });

            Beat($"плечо {arm}: канонический загрузчик и восстановление общего обученного старта");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;

            // Restoring the assigned snapshot: first the typed check of the file,
            // then the native load from a new stream.
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                    new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("AGC_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; models.Policy.LoadCheckpoint(load); }

            var topology = LoraRandomStateIdentity.ComputeTopologySha256(models.Policy.Config, models.LoraConfig, models.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(models.LoraConfig, models.Seeds);
            var sharedRng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("AGC_RNG_UNREADABLE");
            models.Policy.RestoreRandomState(sharedRng, new LlmModelRandomStateIdentity(topology, loraIdentity));

            var startWeights = AdapterValues(models.Policy, models.LoraConfig);
            var startDigest = Sha(Bytes(startWeights));
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            var batches = Materialize(models, rows, sourceSha, startedUtc, out var content);
            if (batches.Count != 1) throw new InvalidOperationException($"AGC_BATCH_COUNT_UNEXPECTED: {batches.Count}");
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();

            // The state A0/B0: the named weights of the adapters and the snapshot of the generator before the update.
            WriteNew($"{armRoot}/state.before.json", new
            {
                adapterValuesSha256 = startDigest,
                named = NamedAdapterValues(models.Policy, models.LoraConfig),
                randomState = models.Policy.CaptureRandomState(topology, loraIdentity, 0)
            });

            var forwards = 0;
            Beat($"плечо {arm}: чтение обучающей панели до обновления");
            var diagBefore = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();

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

            var stepRecords = new List<object>();
            double trainWallMs;
            long trainAllocated;
            double trainCpuMs;
            int finalStep;
            long gradientCallsInStep;
            long gradientElementsInStep;
            long retainedBeforeStep;
            long retainedAfterStep;
            var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };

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
                        if (bundleState.RandomState is null) throw new InvalidOperationException("AGC_RANDOM_STATE_MISSING");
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
                    throw new InvalidOperationException("AGC_DPO_OPTIMIZER_NOT_FRESH");

                var watch = Stopwatch.StartNew();
                var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
                var cpu0 = process.TotalProcessorTime;
                ct.ThrowIfCancellationRequested();
                Beat($"плечо {arm}: единственное обновление предпочтений на уроке {rows[0].Id}");
                var timing = new DpoStepVectorTiming();
                var before = AdapterValues(models.Policy, models.LoraConfig);

                // The counter of the gradient's first arrivals is taken around the transition itself:
                // it gives the computed size of the copy being removed and not the measured memory.
                var gradient0 = GradientFirstCopyDiagnostics.Read();
                retainedBeforeStep = GC.GetTotalMemory(forceFullCollection: false);
                var stepAllocated0 = GC.GetTotalAllocatedBytes(precise: true);
                var stepCpu0 = process.TotalProcessorTime;
                var stepWatch = Stopwatch.StartNew();
                var metrics = trainer.StepVector(new[] { batches[0] }, 1, timing);
                stepWatch.Stop();
                var stepCpuMs = (process.TotalProcessorTime - stepCpu0).TotalMilliseconds;
                var stepAllocated = GC.GetTotalAllocatedBytes(precise: true) - stepAllocated0;
                retainedAfterStep = GC.GetTotalMemory(forceFullCollection: false);
                var gradient1 = GradientFirstCopyDiagnostics.Read();
                gradientCallsInStep = gradient1.Calls - gradient0.Calls;
                gradientElementsInStep = gradient1.Elements - gradient0.Elements;

                var after = AdapterValues(models.Policy, models.LoraConfig);
                stepRecords.Add(new
                {
                    step = 1, id = rows[0].Id, metrics,
                    metricsNote = "StepVector returns the pre-update loss and margin of this transition (TRAIN_STEP_PRE_UPDATE).",
                    wallMs = stepWatch.Elapsed.TotalMilliseconds,
                    elapsedTicks = stepWatch.ElapsedTicks,
                    stopwatchFrequency = Stopwatch.Frequency,
                    cpuMs = stepCpuMs,
                    allocatedBytes = stepAllocated,
                    retainedHeapBeforeBytes = retainedBeforeStep,
                    retainedHeapAfterBytes = retainedAfterStep,
                    firstGradientCalls = gradientCallsInStep,
                    firstGradientElements = gradientElementsInStep,
                    firstGradientPayloadBytesCalculated = gradientElementsInStep * sizeof(float),
                    timing = timing.Snapshot(),
                    weightDelta = Delta(before, after),
                    optimizerStep = trainer.ExportOptimizerState().Step
                });

                watch.Stop();
                trainWallMs = watch.Elapsed.TotalMilliseconds;
                trainAllocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
                trainCpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
                finalStep = trainer.ExportOptimizerState().Step;

                // The state A1/B1: the weights of the adapters, the moments of the optimizer and of the generator after the training.
                WriteNew($"{armRoot}/state.after.json", new
                {
                    adapterValuesSha256 = Sha(Bytes(AdapterValues(models.Policy, models.LoraConfig))),
                    named = NamedAdapterValues(models.Policy, models.LoraConfig),
                    optimizer = trainer.ExportOptimizerState(),
                    randomState = models.Policy.CaptureRandomState(topology, loraIdentity, finalStep)
                });
            }
            finally
            {
                live = false;
            }

            Beat($"плечо {arm}: чтение обучающей панели после обновления");
            var diagAfter = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();
            var endWeights = AdapterValues(models.Policy, models.LoraConfig);
            var finalPath = $"{armRoot}/final.weights.bin";
            using (var stream = new FileStream(finalPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            { models.Policy.SaveCheckpointToStream(stream); stream.Flush(flushToDisk: true); }

            process.Refresh();
            var gcAfter = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var totalGradient = GradientFirstCopyDiagnostics.Read();

            WriteNew($"{armRoot}/metrics.json", new
            {
                experimentId = ExperimentId, runId = ExperimentId + ":" + arm, arm,
                compiledVariant = CompiledVariant,
                factor = arm == "A"
                    ? "first-gradient acceptance copies the incoming array with ToArray before the tensor constructor copies it again"
                    : "first-gradient acceptance passes the incoming array straight to the tensor constructor, which still copies it",
                sharedStart = new
                {
                    family = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    acquiredIds = bundle.GetProperty("acquired_ids").EnumerateArray().Select(value => value.GetString()).ToArray(),
                    commonUpdatesHere = 0, commonReadoutsHere = 0,
                    startWeightsSha256 = startDigest
                },
                carriers = rows.Select((row, i) => new
                {
                    row.Id,
                    promptLength = carriers[i].PromptLength,
                    chosenLength = carriers[i].Length,
                    rejectedLength = carriers[i].RejectedLength,
                    paddedLength = carriers[i].SequenceLength,
                    scoredRows = carriers[i].ResponseTargets.Count,
                    digestSha256 = carriers[i].DigestSha256
                }).ToArray(),
                steps = stepRecords,
                diagTrain = new
                {
                    before = rows.Select((row, i) => new { id = row.Id, score = diagBefore[i] }).ToArray(),
                    after = rows.Select((row, i) => new { id = row.Id, score = diagAfter[i] }).ToArray(),
                    forwards,
                    note = "Диагностическое чтение одинаково в обоих плечах: та же маска ответа, те же логиты, без обратного прохода."
                },
                learningSignal = new[] { LearningSignal($"{arm}0", rows[0].Id, carriers[0], diagBefore[0], forwards),
                                         LearningSignal($"{arm}1", rows[0].Id, carriers[0], diagAfter[0], forwards) },
                firstGradient = new
                {
                    processCalls = totalGradient.Calls,
                    processElements = totalGradient.Elements,
                    stepCalls = gradientCallsInStep,
                    stepElements = gradientElementsInStep,
                    stepPayloadBytesCalculated = gradientElementsInStep * sizeof(float),
                    note = "Счётчик одинаков в обоих плечах и ничего не вычисляет; расчётная величина не является измеренной памятью."
                },
                finalWeights = new
                {
                    path = finalPath,
                    sha256 = Sha(File.ReadAllBytes(finalPath)),
                    persistedBytes = new FileInfo(finalPath).Length,
                    adapterValuesSha256 = Sha(Bytes(endWeights)),
                    deltaFromStart = Delta(startWeights, endWeights)
                },
                costs = new
                {
                    trainingWallMs = trainWallMs,
                    trainingCpuMs = trainCpuMs,
                    trainingAllocatedBytes = trainAllocated,
                    retainedHeapBeforeStepBytes = retainedBeforeStep,
                    retainedHeapAfterStepBytes = retainedAfterStep,
                    retainedHeapAfterFullCollectBytes = GC.GetTotalMemory(forceFullCollection: true),
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    totalProcessorMs = process.TotalProcessorTime.TotalMilliseconds,
                    gcCollections = new
                    {
                        gen0 = gcAfter[0] - gcBefore[0],
                        gen1 = gcAfter[1] - gcBefore[1],
                        gen2 = gcAfter[2] - gcBefore[2]
                    }
                },
                budgetActual = new
                {
                    updates = 1,
                    trainingForwards = 4,
                    backwards = 2,
                    diagTrainForwards = forwards,
                    generate = 0
                },
                finalOptimizerStep = finalStep,
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "Одно обновление предпочтений на одной закреплённой паре после общего старта; " +
                             "отложенная выборка, свободная генерация и устойчивая пропускная способность не измеряются."
            });

            Console.WriteLine($"ARM_{arm}_DONE updates=1 optimizerStep={finalStep} wallMs={trainWallMs:F0} " +
                              $"firstGradientCalls={gradientCallsInStep} firstGradientElements={gradientElementsInStep}");
            return Task.FromResult(0);
        }
        catch (SharedStartUnavailableException blocked)
        {
            Console.Error.WriteLine($"ARM_{arm}_BLOCKED SHARED_START_UNAVAILABLE: {blocked.Message}");
            return Task.FromResult(7);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ARM_{arm}_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── auxiliary parts that repeat the original native chain ───────────────────────────────────

    private static JsonElement ReadCompleteBundle(string arm, DateTimeOffset startedUtc, int pid)
    {
        var path = $"{SharedRoot}/bundle.json";
        string? reason = null;
        if (!Directory.Exists(SharedRoot)) reason = "каталог семейства отсутствует";
        else if (!File.Exists(path)) reason = "набор семейства не опубликован";

        JsonElement root = default;
        if (reason is null)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            root = document.RootElement.Clone();
            if (root.GetProperty("status").GetString() != "COMPLETE") reason = "набор не в состоянии COMPLETE";
            else if (!root.GetProperty("learning_qualified").GetBoolean()) reason = "обучение производителя не квалифицировано";
        }

        if (reason is null) return root;

        var blockedPath = $"{StudyRoot}/{arm}.blocked.json";
        if (!File.Exists(blockedPath))
        {
            WriteNew(blockedPath, new
            {
                experimentId = ExperimentId, runId = ExperimentId + ":" + arm, arm,
                compiledVariant = CompiledVariant,
                status = "SHARED_START_UNAVAILABLE",
                family = FamilyId,
                expectedBundle = path,
                reason,
                producerCard = ExperimentId,
                producerEntry = $"{SharedRoot}/Prepare.ps1",
                localPreparationAllowed = false,
                alternateDonorAllowed = false,
                nativeTrainCalls = 0, modelForwards = 0, optimizerUpdates = 0,
                pid, startedUtc = startedUtc.ToString("O"),
                note = "Потребитель не готовит общий старт сам и не выбирает другой чекпойнт."
            });
        }

        throw new SharedStartUnavailableException($"{reason}; ожидался {path}");
    }

    // The only pinned row is read by the canonical Inspect and is not set in the code.
    private static IReadOnlyList<SimulationDpoInputRow> Rows()
    {
        var inspected = CodeDocumentationSimulationDpoExperiment.Inspect(
            FixturePath, FixtureSha256, 1, SimulationDpoDomain.CodeDocumentation);
        return Require(inspected);
    }

    private static IReadOnlyList<DpoVectorBatch> Materialize(
        SimulationDpoModelContext models, IReadOnlyList<SimulationDpoInputRow> rows,
        string sourceSha, DateTimeOffset utc, out DpoTrainingContentBatch content)
    {
        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
        var rich = rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, "code-documentation", utc)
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
        if (batches.Count != rows.Count) throw new InvalidOperationException("AGC_BATCH_COUNT_UNEXPECTED");
        foreach (var batch in batches)
            _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return batches;
    }

    private static CarrierInfo Carrier(DpoBatch batch)
    {
        var material = batch.ExactMaterial ?? throw new InvalidOperationException("AGC_EXACT_MATERIAL_MISSING");
        var ids = new int[material.ChosenLength];
        for (var i = 0; i < ids.Length; i++) ids[i] = (int)batch.ChosenIds.Data[i];
        var mask = new float[material.ChosenLength];
        for (var i = 0; i < mask.Length; i++) mask[i] = batch.ChosenResponseMask!.Data[i];
        var targets = new List<int>();
        for (var i = 0; i < ids.Length - 1; i++) if (mask[i + 1] != 0f) targets.Add(i);
        if (targets.Count == 0) throw new InvalidOperationException("AGC_NO_RESPONSE_TARGETS");
        return new CarrierInfo(ids, mask, material.PromptLength, material.ChosenLength,
            material.RejectedLength, material.SequenceLength, targets, material.DigestSha256);
    }

    // The diagnostic reading of the panel: one and the same formula in both arms and in the producer.
    private static ResponseScore Score(LlmModel model, CarrierInfo carrier, ref int forwards)
    {
        var inputs = new float[carrier.Ids.Count - 1];
        for (var i = 0; i < inputs.Length; i++) inputs[i] = carrier.Ids[i];

        // The cost of reading the panel is declared separately and is not subtracted from the cost of the training.
        var readoutAllocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var readoutWatch = Stopwatch.StartNew();
        var logits = model.Forward(new Tensor(inputs, new TensorShape(1, inputs.Length)), training: false);
        readoutWatch.Stop();
        var readoutAllocated = GC.GetTotalAllocatedBytes(precise: true) - readoutAllocated0;
        forwards++;

        var vocabulary = logits.Shape.Dimensions[2];
        var sum = 0f;
        var correct = 0;
        long rankSum = 0;
        var ranks = new List<int>();
        var exact = new List<bool>();
        var goldIds = new List<int>();
        var predictedIds = new List<int>();
        var weights = new List<float>();
        var weightSum = 0.0;
        foreach (var i in carrier.ResponseTargets)
        {
            var target = carrier.Ids[i + 1];
            goldIds.Add(target);
            weights.Add(carrier.Mask[i + 1]);
            weightSum += carrier.Mask[i + 1];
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
            predictedIds.Add(best);
            exact.Add(best == target);
            var goldLogit = logits.Data[i * vocabulary + target];
            var above = 0;
            for (var j = 0; j < vocabulary; j++) if (logits.Data[i * vocabulary + j] > goldLogit) above++;
            rankSum += above + 1;
            ranks.Add(above + 1);
        }

        var count = carrier.ResponseTargets.Count;
        return new ResponseScore(count, correct, correct == count, sum / count, (double)rankSum / count,
            ranks.ToArray(), exact.ToArray(), goldIds.ToArray(), predictedIds.ToArray(),
            weights.ToArray(), weightSum, readoutWatch.Elapsed.TotalMilliseconds, readoutAllocated);
    }

    // The section learning_signal by section 6 of the contract: one and the same carrier and the same mask
    // in each state, an honest cost of the reading and the full row-by-row readings.
    private static object LearningSignal(string stage, string rowId, CarrierInfo carrier, ResponseScore score, int diagForwardCount)
        => new
        {
            stage,
            row_id = rowId,
            row_role = "TRAIN",
            input_ids = carrier.Ids,
            response_target_positions = carrier.ResponseTargets,
            response_target_ids = score.GoldIds,
            response_target_weights = score.TargetWeights,
            token_count = carrier.Ids.Count,
            target_weight_sum = score.TargetWeightSum,
            token_top1_correct = score.CorrectTargets,
            token_top1_total = score.ResponseTargets,
            teacher_forced_response_exact = score.ResponseExact,
            target_mean_nll = score.MeanNll,
            gold_mean_rank = score.MeanGoldRank,
            gold_rank_by_position = score.PerTokenGoldRank,
            exact_by_position = score.PerTokenExact,
            predicted_ids = score.PredictedIds,
            readout_elapsed_ms = score.ReadoutElapsedMs,
            readout_allocated_bytes = score.ReadoutAllocatedBytes,
            diag_forward_count = diagForwardCount,
            note = "Показания сняты из тех же логитов одного прохода без обратного распространения; цена чтения не вычитается из цены обучения."
        };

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
            throw new InvalidOperationException($"AGC_BINDINGS_UNEXPECTED: {bindings.Length}");
        return bindings;
    }

    private static float[] AdapterValues(LlmModel policy, LoraConfig config) =>
        AdapterBindings(policy, config).SelectMany(binding => binding.Parameter.Value.Data).ToArray();

    private static object[] NamedAdapterValues(LlmModel policy, LoraConfig config) =>
        AdapterBindings(policy, config)
            .Select(binding => (object)new
            {
                name = binding.Key,
                values = binding.Parameter.Value.Data.Length,
                value = binding.Parameter.Value.Data.ToArray()
            })
            .ToArray();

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
            if (existing.Length != 32) throw new InvalidOperationException("AGC_AUTHORITY_SALT_INVALID");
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
                throw new InvalidOperationException("AGC_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value;
        }

        var policy = Load();
        var reference = Load();
        var weights = Path.GetFullPath(Path.Combine(RepositoryRoot, policy.ParentManifest!.RepositoryRelativeWeightsPath));
        return new(policy.Model, reference.Model, options.Tokenizer, options.StartRequest.LoraConfig!,
            options.StartRequest.AdapterSeedAuthority!, weights, B0WeightsSha256,
            token => { token.ThrowIfCancellationRequested(); return Load().Model; });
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
