// The bridge of experiment DPO-TOKENIZER-SNAPSHOT-01.
//
// The card checks the price of the closed copy of the tokenizer when preparing the training pairs.
// Before encoding every pair the original code serializes the whole tokenizer into memory,
// loads a closed copy and computes its fingerprint. On two pairs these are two copies in a row.
// Arm A is the original behaviour, arm B is one closed snapshot for the whole preparation,
// created lazily already after the original checks of the text. Everything else is the same.
//
// This same host is the only producer of the common trained start of the family
// h512-dt-segmented: a thousand steps of supervised training are paid once by a separate
// command, the arms do not call it and start from the restored state.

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

public static class TokenizerSnapshotExperimentBridge
{
    public const string CompiledVariant =
#if TS01_VARIANT_B
        "B";
#else
        "A";
#endif

    private const string ExperimentId = "DPO-TOKENIZER-SNAPSHOT-01";
    private const string RunIdPrefix = "DPO-TOKENIZER-SNAPSHOT-01-0001:";
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TS01";
    private const string StudyRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TS01/results/attempt-0001";
    private const string FixturePath = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TS01/in/train.jsonl";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1";
    private const string FamilyId = "h512-dt-segmented";
    private const string SourcePin = "ab583032562d6656de9dd5ca6fa0a325fd4b1f30";
    private const string FixtureSha256 = "91f9409b03dce081e9cd8f431f52fa4157715c44c9d8d22d561fe87fd79a8a95";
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

    private sealed record ResponseScore(int ResponseTargets, int CorrectTargets, bool ResponseExact,
        float MeanNll, double MeanGoldRank);

    private sealed record CarrierInfo(IReadOnlyList<int> Ids, float[] Mask, int PromptLength, int Length,
        int RejectedLength, int SequenceLength, IReadOnlyList<int> ResponseTargets, string DigestSha256);

    // ── --prepare-shared: the only producer of the common trained start ────────────────────

    public static Task<int> PrepareSharedAsync(string sharedRoot, string ownerNonce, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (!string.Equals(Normalize(sharedRoot), SharedRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"TS01_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("TS01_PREPARE_SHARED_REQUIRES_VARIANT_A");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new ArgumentException("TS01_OWNER_NONCE_REQUIRED");
            if (File.Exists($"{SharedRoot}/bundle.json"))
                throw new IOException("TS01_SHARED_BUNDLE_EXISTS: existing bundle is reused, never rebuilt");
            Directory.CreateDirectory(SharedRoot);

            // The only owner reserves the common root before any load and pass of the model.
            using (var claim = new FileStream($"{SharedRoot}/execution.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var text = new UTF8Encoding(false).GetBytes(
                    $"family={FamilyId}\nproducer={HostRoot}\nnonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                claim.Write(text);
                claim.Flush(flushToDisk: true);
            }

            // The data of the family: an exact byte copy of the pinned file, without reserialization.
            File.Copy(FixturePath, $"{SharedRoot}/data.source.jsonl");
            var sourceBytes = File.ReadAllBytes($"{SharedRoot}/data.source.jsonl");
            var sourceSha = Sha(sourceBytes);
            if (sourceSha != FixtureSha256)
                throw new InvalidOperationException($"TS01_FIXTURE_SHA_MISMATCH: {sourceSha}");

            var rows = Rows();
            Beat("производитель: канонический загрузчик сохранённого корня");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;

            var batches = Materialize(models, rows, sourceSha, startedUtc, out _);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();
            var w0Base = BaseDigests(models.Policy);

            // The panel before training: one reading per row, there is no training here.
            var commonForwards = 0;
            var w0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            Beat($"производитель: панель до обучения снята, точные ответы={string.Join(",", w0.Select(score => score.ResponseExact))}");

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
                var index = update % rows.Count;
                order.Add(index);
                losses.Add(trainer.TrainSupervisedNextTokenStep(models.Policy, optimizer, carriers[index].Ids, 1f));
                if ((update + 1) % 50 == 0)
                    Beat($"производитель: обновление {update + 1}/{CommonUpdates} потеря={losses[^1]:F6}");
            }

            watch.Stop();
            var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
            var optimizerState = optimizer.ExportPortableState(bindings);
            if (optimizerState.Step != PreparationStep)
                throw new InvalidOperationException($"TS01_PREPARATION_STEP_UNEXPECTED: {optimizerState.Step}");

            // The panel after the training on the same carrier and the same answer mask.
            var s0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            var acquired = rows.Where((row, i) => !w0[i].ResponseExact && s0[i].ResponseExact).Select(row => row.Id).ToArray();
            var qualified = acquired.Length > 0;
            Beat($"производитель: панель после обучения снята, квалифицировано={qualified}, освоено={string.Join(",", acquired)}");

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
                producerCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/DPO-TOKENIZER-SNAPSHOT-01.md",
                learning_qualified = qualified,
                completed_updates = CommonUpdates,
                failure_reason = qualified ? null : "no pinned TRAIN response moved from exact=false before training to exact=true after training",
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
                order = new { pattern = "alternating D-T1,D-T2", perRow = CommonUpdates / rows.Count },
                writeOutcomes,
                limitation = "Narrow whole-response memorisation of two pinned rows; not a general rule and not a held-out result."
            });

            if (weightsError is not null)
                throw new InvalidOperationException("TS01_SHARED_WEIGHTS_WRITE_FAILED: " + weightsError);

            // The typed check, a fresh load and a comparison of the states, without new passes of the model.
            Beat("производитель: типизированная проверка и повторное чтение");
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                    new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("TS01_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            var fresh = LoadModels(ct);
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; fresh.Policy.LoadCheckpoint(load); }

            var loadedS0 = NamedDigests(fresh.Policy);
            if (loadedS0.Count != 55 || liveS0.Count != 55)
                throw new InvalidOperationException($"TS01_SHARED_KEY_COUNT_UNEXPECTED: {loadedS0.Count}");
            foreach (var pair in liveS0)
                if (!loadedS0.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("TS01_SHARED_WEIGHTS_READBACK_MISMATCH: " + pair.Key);

            var freshBase = BaseDigests(fresh.Policy);
            foreach (var pair in w0Base)
                if (!freshBase.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("TS01_SHARED_FROZEN_BASE_CHANGED: " + pair.Key);

            var freshBindings = AdapterBindings(fresh.Policy, fresh.LoraConfig);
            var importedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(optimizerBytes)
                ?? throw new InvalidOperationException("TS01_SHARED_OPTIMIZER_UNREADABLE");
            if (!importedOptimizer.TryImportPortableState(freshBindings, portable))
                throw new InvalidOperationException("TS01_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var reexported = importedOptimizer.ExportPortableState(freshBindings);
            if (reexported.Step != PreparationStep || !reexported.ToBytes().SequenceEqual(optimizerBytes))
                throw new InvalidOperationException("TS01_SHARED_OPTIMIZER_ROUNDTRIP_MISMATCH");

            var freshTopology = LoraRandomStateIdentity.ComputeTopologySha256(fresh.Policy.Config, fresh.LoraConfig, fresh.Seeds);
            var freshLora = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fresh.LoraConfig, fresh.Seeds);
            var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
                ?? throw new InvalidOperationException("TS01_SHARED_RNG_UNREADABLE");
            fresh.Policy.RestoreRandomState(restored, new LlmModelRandomStateIdentity(freshTopology, freshLora));
            var recaptured = fresh.Policy.CaptureRandomState(freshTopology, freshLora, PreparationStep);
            if (!JsonSerializer.SerializeToUtf8Bytes(recaptured).SequenceEqual(rngBytes))
                throw new InvalidOperationException("TS01_SHARED_RNG_ROUNDTRIP_MISMATCH");

            // The other mandatory files of the family.
            File.Copy($"{RepositoryRoot}/config/code-documentation/generation-v1.json", $"{SharedRoot}/generation.json");
            File.Copy($"{RepositoryRoot}/config/code-documentation/tokenizer.json", $"{SharedRoot}/tokenizer.json");
            WriteNew($"{SharedRoot}/data.material.json", new
            {
                familyId = FamilyId,
                origin = "materialized by the producer from the pinned fixture rows",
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
                policyOrigin = "SFT-derived from the saved root by this producer; 1000 supervised updates on the pinned chosen sides",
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
                qualificationUnit = "at least one pinned whole TRAIN response exact=false before training and exact=true after training",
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

    // ── run-pair: the controller that does not train but launches the two arms once each ───────────

    public static async Task<int> RunPairAsync(string peerDll, string fixturePath, string attempt, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            if (CompiledVariant != "A") throw new InvalidOperationException("TS01_RUN_PAIR_REQUIRES_VARIANT_A");
            if (attempt != "0001") throw new ArgumentException("TS01_ATTEMPT_NOT_ASSIGNED: expected 0001");
            if (!string.Equals(Normalize(fixturePath), FixturePath, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"TS01_FIXTURE_NOT_ASSIGNED: expected {FixturePath}");
            if (!File.Exists(peerDll)) throw new FileNotFoundException("TS01_PEER_MISSING", peerDll);
            if (File.Exists($"{StudyRoot}/intent.json")) throw new IOException("TS01_ATTEMPT_EXISTS_NO_REPLAY");

            var bundle = ReadCompleteBundle();
            Directory.CreateDirectory(StudyRoot);
            Directory.CreateDirectory($"{StudyRoot}/common");
            foreach (var file in Directory.GetFiles(SharedRoot))
            {
                var name = Path.GetFileName(file);
                if (name is "execution.claim") continue;
                File.Copy(file, $"{StudyRoot}/common/{name}", overwrite: false);
            }

            WriteNew($"{StudyRoot}/intent.json", new
            {
                experimentId = ExperimentId,
                attempt,
                factor = "one private tokenizer snapshot per preparation instead of one per exact pair",
                armOrder = new[] { "A", "B" },
                fixture = new { path = FixturePath, sha256 = Sha(File.ReadAllBytes(FixturePath)) },
                sharedStart = new
                {
                    family = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    bundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean()
                },
                b0 = new { manifestSha256 = B0ManifestSha256, weightsSha256 = B0WeightsSha256 },
                configSha256 = ConfigSha256,
                budget = new { commonUpdates = 0, commonReadouts = 0, rowsPerArm = 2, updatesPerArm = 1, diagTrainForwardsPerArm = 4, generate = 0 },
                noRetry = true,
                owner = new { pid = process.Id, startedUtc = DateTimeOffset.UtcNow }
            });

            var selfDll = Path.Combine(AppContext.BaseDirectory, "TokenizerSnapshotRunner.dll").Replace('\\', '/');
            foreach (var (arm, dll) in new[] { ("A", selfDll), ("B", peerDll.Replace('\\', '/')) })
            {
                Beat($"контроллер: запуск плеча {arm}");
                var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
                info.ArgumentList.Add(dll);
                info.ArgumentList.Add("run-arm");
                info.ArgumentList.Add("--arm");
                info.ArgumentList.Add(arm);
                info.ArgumentList.Add("--output");
                info.ArgumentList.Add($"{StudyRoot}/{arm}");
                using var child = Process.Start(info) ?? throw new InvalidOperationException("TS01_CHILD_NOT_STARTED");
                await child.WaitForExitAsync(ct);
                if (child.ExitCode != 0)
                {
                    Console.Error.WriteLine($"RUN_PAIR_STOPPED arm={arm} exit={child.ExitCode}; partial artifacts preserved; no retry");
                    return child.ExitCode;
                }
            }

            Console.WriteLine("RUN_PAIR_DONE arms=A,B");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"RUN_PAIR_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // ── run-arm: one arm, one measured preparation and one real update ──────────────

    public static Task<int> RunArmAsync(string arm, string armRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (arm != CompiledVariant)
                throw new InvalidOperationException($"TS01_VARIANT_MISMATCH: binary is {CompiledVariant}, arm {arm} requested");
            if (!string.Equals(Normalize(armRoot), $"{StudyRoot}/{arm}", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"TS01_ARM_ROOT_NOT_ASSIGNED: expected {StudyRoot}/{arm}");
            if (Directory.Exists(armRoot)) throw new IOException("TS01_ARM_EXISTS_OR_UNKNOWN: preserved");
            if (!File.Exists($"{StudyRoot}/intent.json")) throw new InvalidOperationException("TS01_INTENT_MISSING");

            var bundle = ReadCompleteBundle();
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(armRoot);
            var checkpointRoot = $"{armRoot}/checkpoints";
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot);

            // The original check of the input: duplicates, ties, texts and the origin are checked by the native code.
            var rows = Rows();
            WriteNew($"{armRoot}/issued.json", new
            {
                experimentId = ExperimentId, runId = RunIdPrefix + arm, arm,
                compiledVariant = CompiledVariant,
                factor = arm == "A"
                    ? "private tokenizer copy captured for every exact pair"
                    : "one lazy private tokenizer snapshot reused inside a single preparation",
                sharedBundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                pid = process.Id, issuedUtc = startedUtc
            });

            Beat($"плечо {arm}: канонический загрузчик и восстановление общего обученного старта");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;
            models.Policy.LoadCheckpoint($"{SharedRoot}/S0.weights.bin");
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(models.Policy.Config, models.LoraConfig, models.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(models.LoraConfig, models.Seeds);
            var sharedRng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("TS01_RNG_UNREADABLE");
            models.Policy.RestoreRandomState(sharedRng, new LlmModelRandomStateIdentity(topology, loraIdentity));

            var startWeights = AdapterValues(models.Policy, models.LoraConfig);
            var startDigest = Sha(Bytes(startWeights));
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));

            // The admission of data and the typed authors are outside the measured interval.
            var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
            var rich = rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, "code-documentation", startedUtc)
            {
                GovernanceDecision = governance,
                ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
                RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator)
            }).ToArray();
            _ = Require(TrainingDataGovernanceAdmission.Validate(rich));
            var content = Require(DpoPairTrainingContentAuthority.Project(rich));
            var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
            {
                ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind,
                RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind
            }).ToArray();

            // The only measured preparation: exactly one call for both lessons.
            Beat($"плечо {arm}: измеряемая подготовка двух пар");
            TokenizerCaptureTelemetry.Reset();
            var prepareAllocated0 = GC.GetTotalAllocatedBytes(precise: true);
            var prepareCpu0 = process.TotalProcessorTime;
            var prepareWatch = Stopwatch.StartNew();
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, models.Tokenizer);
            prepareWatch.Stop();
            var prepareCpuMs = (process.TotalProcessorTime - prepareCpu0).TotalMilliseconds;
            var prepareAllocated = GC.GetTotalAllocatedBytes(precise: true) - prepareAllocated0;
            var tokenizerCaptures = TokenizerCaptureTelemetry.Captures;

            var batches = Require(prepared);
            if (batches.Count != rows.Count) throw new InvalidOperationException("TS01_BATCH_COUNT_UNEXPECTED");
            foreach (var batch in batches)
                _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                    models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
            var carriers = batches.Select(batch => Carrier(batch.Batch)).ToArray();

            var forwards = 0;
            Beat($"плечо {arm}: чтение обучающей панели до обновления");
            var diagBefore = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();

            var adapters = AttachedAdapters(models.Policy, models.LoraConfig);
            var recipient = DpoProjectLoraRecipient.Capture(models.Policy, models.Reference, adapters, models.LoraConfig);
            var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);
            var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, RandomNumberGenerator.GetBytes(32)));
            var live = true;
            var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
                legal.ValidateBatch, () => live, null,
                legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
                legal.SealLogicalCapabilityExecutableManifest,
                legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

            object stepRecord;
            double trainWallMs;
            double trainCpuMs;
            long trainAllocated;
            int finalStep;

            using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
                .AcquireCodeDocumentationTrainingLease(content, RunIdPrefix + arm));
            try
            {
                var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
                var observer = new DpoTrainerPublicationObserver
                {
                    BeforePolicyFinalMove = bundleState =>
                    {
                        _ = Require(RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                            checkpointRoot, bundleState.Step, bundleState.OptimizerState, ct));
                        if (bundleState.RandomState is null) throw new InvalidOperationException("TS01_RANDOM_STATE_MISSING");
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
                    throw new InvalidOperationException("TS01_DPO_OPTIMIZER_NOT_FRESH");

                Beat($"плечо {arm}: одно обновление предпочтений на обоих уроках");
                var timing = new DpoStepVectorTiming();
                var before = AdapterValues(models.Policy, models.LoraConfig);
                var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
                var cpu0 = process.TotalProcessorTime;
                var watch = Stopwatch.StartNew();
                var metrics = trainer.StepVector(batches.ToArray(), 1, timing);
                watch.Stop();
                trainCpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
                trainAllocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
                trainWallMs = watch.Elapsed.TotalMilliseconds;
                var after = AdapterValues(models.Policy, models.LoraConfig);
                finalStep = trainer.ExportOptimizerState().Step;
                stepRecord = new
                {
                    step = 1,
                    rows = rows.Select(row => row.Id).ToArray(),
                    metrics,
                    timing = timing.Snapshot(),
                    weightDelta = Delta(before, after),
                    optimizerStep = finalStep,
                    note = "возвращённая потеря измерена до применения этого обновления"
                };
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
            WriteNew($"{armRoot}/metrics.json", new
            {
                experimentId = ExperimentId, runId = RunIdPrefix + arm, arm,
                compiledVariant = CompiledVariant,
                sharedStart = new
                {
                    family = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    commonUpdatesHere = 0, commonReadoutsHere = 0,
                    startWeightsSha256 = startDigest
                },
                preparation = new
                {
                    calls = 1,
                    rows = rows.Count,
                    tokenizerCaptures,
                    wallMs = prepareWatch.Elapsed.TotalMilliseconds,
                    cpuMs = prepareCpuMs,
                    allocatedBytes = prepareAllocated,
                    note = "единственный измеряемый вызов подготовки; загрузка модели и проверки вне интервала"
                },
                carriers = rows.Select((row, i) => new
                {
                    row.Id,
                    promptLength = carriers[i].PromptLength,
                    chosenLength = carriers[i].Length,
                    rejectedLength = carriers[i].RejectedLength,
                    paddedLength = carriers[i].SequenceLength,
                    digestSha256 = carriers[i].DigestSha256,
                    tokenizerStateSha256 = batches[i].Batch.ExactMaterial!.TokenizerSha256
                }).ToArray(),
                step = stepRecord,
                diagTrain = new
                {
                    before = rows.Select((row, i) => new { id = row.Id, score = diagBefore[i] }).ToArray(),
                    after = rows.Select((row, i) => new { id = row.Id, score = diagAfter[i] }).ToArray(),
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
                    trainingCpuMs = trainCpuMs,
                    trainingAllocatedBytes = trainAllocated,
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    totalProcessorMs = process.TotalProcessorTime.TotalMilliseconds
                },
                budgetActual = new
                {
                    updates = 1, trainingForwards = rows.Count * 4, backwards = rows.Count * 2,
                    diagTrainForwards = forwards, generate = 0
                },
                finalOptimizerStep = finalStep,
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "Одно обновление предпочтений на двух закреплённых парах после общего старта; " +
                             "отложенная выборка и свободная генерация не измеряются."
            });

            Console.WriteLine($"ARM_{arm}_DONE captures={tokenizerCaptures} prepareMs={prepareWatch.Elapsed.TotalMilliseconds:F3} " +
                              $"optimizerStep={finalStep}");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ARM_{arm}_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── auxiliary parts ────────────────────────────────────────────────────────────────────

    // The rows are taken by the native checking reading of the pinned file and not by manual parsing.
    private static IReadOnlyList<SimulationDpoInputRow> Rows()
    {
        var inspected = CodeDocumentationSimulationDpoExperiment.Inspect(
            FixturePath, FixtureSha256, 2, SimulationDpoDomain.CodeDocumentation);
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
        if (batches.Count != rows.Count) throw new InvalidOperationException("TS01_BATCH_COUNT_UNEXPECTED");
        foreach (var batch in batches)
            _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return batches;
    }

    private static CarrierInfo Carrier(DpoBatch batch)
    {
        var material = batch.ExactMaterial ?? throw new InvalidOperationException("TS01_EXACT_MATERIAL_MISSING");
        var ids = new int[material.ChosenLength];
        for (var i = 0; i < ids.Length; i++) ids[i] = (int)batch.ChosenIds.Data[i];
        var mask = new float[material.ChosenLength];
        for (var i = 0; i < mask.Length; i++) mask[i] = batch.ChosenResponseMask!.Data[i];
        var targets = new List<int>();
        for (var i = 0; i < ids.Length - 1; i++) if (mask[i + 1] != 0f) targets.Add(i);
        if (targets.Count == 0) throw new InvalidOperationException("TS01_NO_RESPONSE_TARGETS");
        return new CarrierInfo(ids, mask, material.PromptLength, material.ChosenLength,
            material.RejectedLength, material.SequenceLength, targets, material.DigestSha256);
    }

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
            throw new InvalidOperationException($"TS01_BINDINGS_UNEXPECTED: {bindings.Length}");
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

    private static byte[] Bytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static object[] HostSourceFingerprints() =>
        Directory.GetFiles($"{HostRoot}/common", "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles($"{HostRoot}/{CompiledVariant}", "*.cs", SearchOption.AllDirectories))
            .Concat(Directory.GetFiles($"{HostRoot}/bridge", "*.cs", SearchOption.AllDirectories))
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
                throw new InvalidOperationException("TS01_SAVED_ROOT_IDENTITY_MISMATCH");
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
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement.Clone();
        if (root.GetProperty("status").GetString() != "COMPLETE" || !root.GetProperty("learning_qualified").GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: the bundle is not COMPLETE and qualified");
        return root;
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
