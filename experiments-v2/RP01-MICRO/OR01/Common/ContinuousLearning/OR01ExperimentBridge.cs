// The bridge of experiment OR01 by the card E-DPO-SFT-ORDER.
//
// The card changes exactly one thing: the order of two real training stages on one and the same
// restored state.
//   arm A: an update on preference pairs -> the supervised lesson S1 -> the supervised lesson S2;
//   arm B: lesson S1 -> lesson S2 -> an update on preference pairs.
// The composition of the stages, the texts, the reference, both optimizers and all the checks are the same. Both optimizers
// are created before the first edit on the same parameter objects: the preference optimizer
// starts from zero, the supervised training optimizer continues from step 1000 of the common start.
//
// This host is at the same time the only producer of the common start of the family h512-order-mixed:
// 250 cycles of four rows each = 1000 lessons, paid for once by a separate command.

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

public static class OR01ExperimentBridge
{
    public const string CompiledVariant =
#if OR01_VARIANT_B
        "B";
#else
        "A";
#endif

    private const string ExperimentId = "E-DPO-SFT-ORDER";
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OR01";
    private const string StudyRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OR01/results/attempt-0001";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-order-mixed/v1";
    private const string FamilyId = "h512-order-mixed";
    private const string SourcePin = "ab583032562d6656de9dd5ca6fa0a325fd4b1f30";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string TokenizerFileSha256 = "e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";

    private const int Cycles = 250;
    private const int CommonUpdates = 1000;
    private const int TotalSteps = 1004;
    private const float LearningRate = 0.001f;
    private const int PreparationStep = 1000;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record Pair(string Id, string Prompt, string Chosen, string Rejected);

    private sealed record Supervised(string Id, string Prompt, string Response);

    private sealed record ResponseScore(int ResponseTargets, int CorrectTargets, bool ResponseExact,
        float MeanNll, double MeanGoldRank);

    // The two preference pairs of this card: a carrier without a separator, materialised by the original chain.
    private static readonly Pair[] Pairs =
    [
        new("D-T1", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Delta(int first,int second){return first-second;}",
            "Returns the first argument minus the second argument.", "Returns the second argument minus the first argument."),
        new("D-T2", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Delta(int first,int second){return second-first;}",
            "Returns the second argument minus the first argument.", "Returns the first argument minus the second argument.")
    ];

    // The two full sources for the supervised lessons: a joint encoding of "query, line break, answer".
    private static readonly Supervised[] Sources =
    [
        new("S1", "// file: FirstDelta.cs", "class FirstDelta { static int Delta(int first,int second){return first-second;} }"),
        new("S2", "// file: SecondDelta.cs", "class SecondDelta { static int Delta(int first,int second){return second-first;} }")
    ];

    // The exam: four close transfers, the reference is not passed into the training.
    private static readonly Pair[] Exam =
    [
        new("D1", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Gap(int a,int b){return a-b;}",
            "Returns the first argument minus the second argument.", "Returns the second argument minus the first argument."),
        new("D2", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Gap(int a,int b){return b-a;}",
            "Returns the second argument minus the first argument.", "Returns the first argument minus the second argument."),
        new("D3", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Diff(int left,int right)=>left-right;",
            "Returns the first argument minus the second argument.", "Returns the second argument minus the first argument."),
        new("D4", "Explain in one short English sentence what the method returns. Describe argument order. Code: int Diff(int left,int right)=>right-left;",
            "Returns the second argument minus the first argument.", "Returns the first argument minus the second argument.")
    ];

    private static readonly CodeDocumentationStudentGenerationSettings GenerationSettings =
        new(MaxNewTokens: 64, Temperature: 0f, TopK: 0, TopP: 1f, Seed: 17, MaxAnswerChars: 160);

    // ── --prepare-shared: the only producer of the common trained start ───────────────────────────

    public static Task<int> PrepareSharedAsync(string sharedRoot, string ownerNonce, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (!string.Equals(Normalize(sharedRoot), SharedRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"OR01_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("OR01_PREPARE_SHARED_REQUIRES_VARIANT_A");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new ArgumentException("OR01_OWNER_NONCE_REQUIRED");
            if (File.Exists($"{SharedRoot}/bundle.json"))
                throw new IOException("OR01_SHARED_BUNDLE_EXISTS: existing bundle is reused, never rebuilt");
            Directory.CreateDirectory(SharedRoot);

            using (var claim = new FileStream($"{SharedRoot}/execution.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var text = new UTF8Encoding(false).GetBytes(
                    $"family={FamilyId}\nproducer={HostRoot}\nnonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                claim.Write(text);
                claim.Flush(flushToDisk: true);
            }

            var sourceBytes = SourceJsonlBytes();
            using (var stream = new FileStream($"{SharedRoot}/data.source.jsonl", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(sourceBytes); stream.Flush(flushToDisk: true); }

            var sourceSha = Sha(sourceBytes);
            Beat("producer: canonical load of the saved root");
            var models = LoadModels(ct);
            foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;

            var batches = Materialize(models, sourceSha, startedUtc, out _);
            var carriers = TrainingCarriers(models, batches);
            var w0Base = BaseDigests(models.Policy);

            var commonForwards = 0;
            var w0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            Beat($"producer: W0 readout done, exact={string.Join(",", w0.Select(score => score.ResponseExact))}");

            // 250 cycles of four rows each: pair D-T1, pair D-T2, source S1, source S2.
            var trainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = TotalSteps,
                MaxLr = LearningRate, MinLr = LearningRate,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
            });
            var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var bindings = AdapterBindings(models.Policy, models.LoraConfig);
            var losses = new List<float>(CommonUpdates);
            var watch = Stopwatch.StartNew();
            var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
            for (var cycle = 0; cycle < Cycles; cycle++)
            {
                ct.ThrowIfCancellationRequested();
                foreach (var carrier in carriers)
                    losses.Add(trainer.TrainSupervisedNextTokenStep(models.Policy, optimizer, carrier.Ids, 1f));
                if ((cycle + 1) % 25 == 0)
                    Beat($"producer: cycle {cycle + 1}/{Cycles}, updates {losses.Count}/{CommonUpdates} loss={losses[^1]:F6}");
            }

            watch.Stop();
            if (losses.Count != CommonUpdates) throw new InvalidOperationException($"OR01_UPDATE_COUNT_UNEXPECTED: {losses.Count}");
            var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
            var optimizerState = optimizer.ExportPortableState(bindings);
            if (optimizerState.Step != PreparationStep)
                throw new InvalidOperationException($"OR01_PREPARATION_STEP_UNEXPECTED: {optimizerState.Step}");

            var s0 = carriers.Select(carrier => Score(models.Policy, carrier, ref commonForwards)).ToArray();
            var ids = carriers.Select(carrier => carrier.Id).ToArray();
            var acquired = ids.Where((id, i) => !w0[i].ResponseExact && s0[i].ResponseExact).ToArray();
            var qualified = s0.All(score => score.ResponseExact) && acquired.Length > 0;
            Beat($"producer: S0 readout done, qualified={qualified}, acquired={string.Join(",", acquired)}");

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
                producerCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/E-DPO-SFT-ORDER.md",
                learning_qualified = qualified,
                completed_updates = losses.Count,
                failure_reason = qualified ? null : "the four pinned TRAIN responses are not all exact at S0 with at least one acquired",
                acquired_ids = acquired,
                exact_by_id_W0 = ids.Select((id, i) => new { id, exact = w0[i].ResponseExact }).ToArray(),
                exact_by_id_S0 = ids.Select((id, i) => new { id, exact = s0[i].ResponseExact }).ToArray(),
                panel = new
                {
                    W0 = ids.Select((id, i) => new { id, score = w0[i] }).ToArray(),
                    S0 = ids.Select((id, i) => new { id, score = s0[i] }).ToArray()
                },
                carrier = new
                {
                    rule = "D-T rows are the validated chosen-side ids of the segmented exact material; S rows are the native joint Encode(Prompt + LF + Response)",
                    order = "250 cycles of D-T1, D-T2, S1, S2",
                    rows = carriers.Select(carrier => new
                    {
                        id = carrier.Id, kind = carrier.Kind, tokens = carrier.Ids.Count,
                        responseTargets = carrier.ResponseTargets.Count
                    }).ToArray()
                },
                supervisedLoss = new { first = losses[0], last = losses[^1], min = losses.Min(), max = losses.Max() },
                costs = new
                {
                    wallMs = watch.Elapsed.TotalMilliseconds,
                    allocatedBytes = allocated,
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    updates = losses.Count,
                    commonReadoutForwards = commonForwards
                },
                policyOrigin = "SFT-derived policy from the pinned W0 root; not a canonical DPO parent manifest",
                origin = new { sourcePin = SourcePin, dataSourceSha256 = sourceSha, b0ManifestSha256 = B0ManifestSha256, b0WeightsSha256 = B0WeightsSha256 },
                rng = new { topologySha256 = topology, loraConfigurationSha256 = loraIdentity, randomStateStep = PreparationStep },
                optimizerStep = optimizerState.Step,
                writeOutcomes,
                limitation = "Narrow whole-response memorisation of four pinned rows; not a general rule and not a held-out result."
            });

            if (weightsError is not null)
                throw new InvalidOperationException("OR01_SHARED_WEIGHTS_WRITE_FAILED: " + weightsError);

            Beat("producer: typed validation and fresh readback");
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                    new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("OR01_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            var fresh = LoadModels(ct);
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; fresh.Policy.LoadCheckpoint(load); }

            var loadedS0 = NamedDigests(fresh.Policy);
            if (loadedS0.Count != 55 || liveS0.Count != 55)
                throw new InvalidOperationException($"OR01_SHARED_KEY_COUNT_UNEXPECTED: {loadedS0.Count}");
            foreach (var pair in liveS0)
                if (!loadedS0.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("OR01_SHARED_WEIGHTS_READBACK_MISMATCH: " + pair.Key);

            var freshBase = BaseDigests(fresh.Policy);
            foreach (var pair in w0Base)
                if (!freshBase.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("OR01_SHARED_FROZEN_BASE_CHANGED: " + pair.Key);

            var freshBindings = AdapterBindings(fresh.Policy, fresh.LoraConfig);
            var importedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(optimizerBytes)
                ?? throw new InvalidOperationException("OR01_SHARED_OPTIMIZER_UNREADABLE");
            if (!importedOptimizer.TryImportPortableState(freshBindings, portable))
                throw new InvalidOperationException("OR01_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var reexported = importedOptimizer.ExportPortableState(freshBindings);
            if (reexported.Step != PreparationStep || !reexported.ToBytes().SequenceEqual(optimizerBytes))
                throw new InvalidOperationException("OR01_SHARED_OPTIMIZER_ROUNDTRIP_MISMATCH");

            var freshTopology = LoraRandomStateIdentity.ComputeTopologySha256(fresh.Policy.Config, fresh.LoraConfig, fresh.Seeds);
            var freshLora = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fresh.LoraConfig, fresh.Seeds);
            var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
                ?? throw new InvalidOperationException("OR01_SHARED_RNG_UNREADABLE");
            fresh.Policy.RestoreRandomState(restored, new LlmModelRandomStateIdentity(freshTopology, freshLora));
            var recaptured = fresh.Policy.CaptureRandomState(freshTopology, freshLora, PreparationStep);
            if (!JsonSerializer.SerializeToUtf8Bytes(recaptured).SequenceEqual(rngBytes))
                throw new InvalidOperationException("OR01_SHARED_RNG_ROUNDTRIP_MISMATCH");

            File.Copy($"{RepositoryRoot}/config/code-documentation/generation-v1.json", $"{SharedRoot}/generation.json");
            File.Copy($"{RepositoryRoot}/config/code-documentation/tokenizer.json", $"{SharedRoot}/tokenizer.json");
            WriteNew($"{SharedRoot}/data.material.json", new
            {
                familyId = FamilyId,
                origin = "materialized by the producer from the pinned card rows",
                sourcePath = $"{SharedRoot}/data.source.jsonl",
                sourceSha256 = sourceSha,
                tokenizerStateSha256 = models.Tokenizer.ComputeStateSha256(),
                order = new { pattern = "D-T1, D-T2, S1, S2", cycles = Cycles, updates = CommonUpdates },
                weight = 1f,
                rows = carriers.Select(carrier => new
                {
                    id = carrier.Id, kind = carrier.Kind,
                    textUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(carrier.Text)),
                    tokens = carrier.Ids.Count,
                    ids = carrier.Ids,
                    responseMask = carrier.Mask,
                    responseTargets = carrier.ResponseTargets.Count,
                    digestSha256 = carrier.DigestSha256
                }).ToArray()
            });

            WriteNew($"{SharedRoot}/authority.json", new
            {
                familyId = FamilyId,
                b0 = new { manifestSha256 = B0ManifestSha256, weightsSha256 = B0WeightsSha256, weightsPath = models.SourceWeightsPath },
                referenceOrigin = "independent canonical B0 load, frozen",
                policyOrigin = "SFT-derived from B0 by this producer; 1000 supervised updates over the four pinned rows",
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
                qualificationUnit = "all four pinned whole TRAIN responses exact at S0, at least one of them not exact at W0",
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

            Console.WriteLine($"PREPARE_SHARED_DONE updates={losses.Count} qualified={qualified} " +
                              $"acquired={acquired.Length} forwards={commonForwards} wallMs={watch.Elapsed.TotalMilliseconds:F0}");
            return Task.FromResult(qualified ? 0 : 7);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"PREPARE_SHARED_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── --prepare: freezing the inputs of the consumer ────────────────────────────────────────────

    public static Task<int> PrepareStudyAsync(string studyRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            if (!string.Equals(Normalize(studyRoot), StudyRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"OR01_STUDY_ROOT_NOT_ASSIGNED: expected {StudyRoot}");
            if (CompiledVariant != "A") throw new InvalidOperationException("OR01_PREPARE_REQUIRES_VARIANT_A");
            if (File.Exists($"{studyRoot}/study.json"))
                throw new IOException("OR01_STUDY_EXISTS_OR_UNKNOWN: the existing study is preserved");

            var bundle = ReadCompleteBundle();
            Directory.CreateDirectory(studyRoot);
            Directory.CreateDirectory($"{studyRoot}/inputs");
            Directory.CreateDirectory($"{studyRoot}/common");
            foreach (var file in Directory.GetFiles(SharedRoot))
            {
                var name = Path.GetFileName(file);
                if (name is "execution.claim" or "Prepare.ps1") continue;
                File.Copy(file, $"{studyRoot}/common/{name}", overwrite: false);
            }

            var examText = string.Concat(Exam.Select(row => JsonSerializer.Serialize(new
            { id = row.Id, prompt = row.Prompt, chosen = row.Chosen, rejected = row.Rejected }) + "\n"));
            var examBytes = new UTF8Encoding(false).GetBytes(examText);
            using (var stream = new FileStream($"{studyRoot}/inputs/exam.jsonl", FileMode.CreateNew, FileAccess.Write, FileShare.None))
                stream.Write(examBytes);

            var models = LoadModels(ct);
            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            var batches = Materialize(models, sourceSha, DateTimeOffset.UtcNow, out _);
            var carriers = TrainingCarriers(models, batches);

            WriteNew($"{studyRoot}/inputs.json", new
            {
                train = carriers.Select(carrier => new
                {
                    id = carrier.Id, kind = carrier.Kind, tokens = carrier.Ids.Count,
                    responseTargets = carrier.ResponseTargets.Count, digestSha256 = carrier.DigestSha256
                }).ToArray(),
                pairs = Pairs.Select(pair => new { pair.Id, pair.Prompt, pair.Chosen, pair.Rejected }).ToArray(),
                supervised = Sources.Select(row => new { row.Id, row.Prompt, row.Response }).ToArray(),
                exam = Exam.Select(row => new { row.Id, row.Prompt, row.Chosen, row.Rejected }).ToArray(),
                panel = new { path = $"{studyRoot}/inputs/exam.jsonl", sha256 = Sha(examBytes), bytes = examBytes.Length },
                generationSettings = GenerationSettings,
                dataSource = new { path = $"{SharedRoot}/data.source.jsonl", sha256 = sourceSha },
                tokenizerStateSha256 = models.Tokenizer.ComputeStateSha256()
            });

            WriteNew($"{studyRoot}/study.json", new
            {
                experimentId = ExperimentId,
                attemptRoot = StudyRoot,
                factor = "order of the two real stages: arm A runs the preference update first and the two supervised lessons after it, arm B runs the two supervised lessons first and the preference update last",
                sharedStart = new
                {
                    familyId = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    bundleSha256 = Sha(File.ReadAllBytes($"{SharedRoot}/bundle.json")),
                    status = bundle.GetProperty("status").GetString(),
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    optimizerStep = bundle.GetProperty("optimizerStep").GetInt32(),
                    restoreMode = "weights, random state and the supervised optimizer at step 1000 are restored; the preference optimizer is fresh at step 0"
                },
                armOrder = new[] { "A", "B" },
                expectedSteps = new { preference = 1, supervisedAfterBoth = 1002 },
                budget = new { commonUpdates = 0, commonReadouts = 0, preferenceUpdatesPerArm = 1, supervisedUpdatesPerArm = 2, diagTrainForwardsPerArm = 8, evaluationStatesPerArm = 2 },
                noRetry = true,
                owner = new { pid = process.Id, startedUtc = DateTimeOffset.UtcNow }
            });

            Console.WriteLine("PREPARE_DONE modelForwards=0 updates=0 generations=0");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"PREPARE_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── --arm A|B: the same stages in a different order ───────────────────────────────────────────

    public static Task<int> RunArmAsync(string arm, string armRoot, CancellationToken ct)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (arm != CompiledVariant)
                throw new InvalidOperationException($"OR01_VARIANT_MISMATCH: binary is {CompiledVariant}, arm {arm} requested");
            if (!string.Equals(Normalize(armRoot), $"{StudyRoot}/{arm}", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"OR01_ARM_ROOT_NOT_ASSIGNED: expected {StudyRoot}/{arm}");
            if (Directory.Exists(armRoot)) throw new IOException("OR01_ARM_EXISTS_OR_UNKNOWN: preserved");
            if (!File.Exists($"{StudyRoot}/study.json")) throw new InvalidOperationException("OR01_STUDY_NOT_PREPARED");

            var bundle = ReadCompleteBundle();
            var panelPath = $"{StudyRoot}/inputs/exam.jsonl";
            var panelSha = Sha(File.ReadAllBytes(panelPath));
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(armRoot);
            var checkpointRoot = $"{armRoot}/checkpoints";
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot);
            WriteNew($"{armRoot}/issued.json", new
            {
                experimentId = ExperimentId, arm, compiledVariant = CompiledVariant,
                factor = arm == "A" ? "preference update first, then the two supervised lessons" : "the two supervised lessons first, then the preference update",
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
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("OR01_RNG_UNREADABLE");
            models.Policy.RestoreRandomState(sharedRng, new LlmModelRandomStateIdentity(topology, loraIdentity));

            var referenceBefore = NamedDigests(models.Reference);
            var baseBefore = BaseDigests(models.Policy);
            var startWeights = AdapterValues(models.Policy, models.LoraConfig);
            var startDigest = Sha(Bytes(startWeights));

            var initialPath = $"{checkpointRoot}/initial.weights.bin";
            File.Copy($"{SharedRoot}/S0.weights.bin", initialPath);
            var initialSha = Sha(File.ReadAllBytes(initialPath));

            var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
            var batches = Materialize(models, sourceSha, startedUtc, out var content);
            var carriers = TrainingCarriers(models, batches);

            var forwards = 0;
            Beat($"arm {arm}: training readout of the restored start");
            var diagBefore = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();
            var stateBefore = CodeDocumentationSimulationDpoExperiment.EvaluateResearch(
                EvaluationOptions(models, panelPath, panelSha, initialPath, initialSha), StudyRoot, arm, arm + "0", ct);

            // Both optimizers are created before the first edit on the same parameter objects.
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

            var bindings = AdapterBindings(models.Policy, models.LoraConfig);
            var supervisedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var sharedState = AdamWPortableState.FromBytes(File.ReadAllBytes($"{SharedRoot}/S0.optimizer.bin"))
                ?? throw new InvalidOperationException("OR01_SHARED_OPTIMIZER_UNREADABLE");
            if (!supervisedOptimizer.TryImportPortableState(bindings, sharedState))
                throw new InvalidOperationException("OR01_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var importedState = supervisedOptimizer.ExportPortableState(bindings);
            if (importedState.Step != PreparationStep || !importedState.ToBytes().SequenceEqual(sharedState.ToBytes()))
                throw new InvalidOperationException($"OR01_SHARED_OPTIMIZER_IMPORT_MISMATCH: step {importedState.Step}");

            var supervisedTrainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = TotalSteps,
                MaxLr = LearningRate, MinLr = LearningRate,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
            });
            var session = new IncrementalTrainingSession(models.Policy, models.Tokenizer, supervisedTrainer, supervisedOptimizer,
                B0WeightsSha256, models.Tokenizer.ComputeStateSha256(), TrainingSourceProvenance.Identify(models.Policy.Config));
            var executor = new ProductionSupervisedTrainingStepExecutor();
            var adapterParameters = adapters.SelectMany(adapter => adapter.AdapterParameters)
                .Select(parameter => parameter.Parameter).ToArray();

            var stages = new List<object>();
            int preferenceStep;
            int supervisedStep;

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
                        if (bundleState.RandomState is null) throw new InvalidOperationException("OR01_RANDOM_STATE_MISSING");
                        _ = Require(RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
                            Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundleState.Step)),
                            bundleState.RandomState));
                    }
                };

                var preferenceTrainer = DpoTrainer.CreateForProjectLora(models.Policy, models.Reference, checkpointRoot,
                    mutation, recipient, profile, null, observer,
                    step => models.Policy.CaptureRandomState(topology, loraIdentity, step),
                    state => models.Policy.RestoreRandomState(state, new(topology, loraIdentity)));
                if (preferenceTrainer.ExportOptimizerState().Step != 0)
                    throw new InvalidOperationException("OR01_PREFERENCE_OPTIMIZER_NOT_FRESH");

                void PreferenceStage()
                {
                    Beat($"arm {arm}: preference update on both pairs");
                    var before = AdapterValues(models.Policy, models.LoraConfig);
                    var timing = new DpoStepVectorTiming();
                    var watch = Stopwatch.StartNew();
                    var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
                    var metrics = preferenceTrainer.StepVector(batches.ToArray(), 1, timing);
                    watch.Stop();
                    var after = AdapterValues(models.Policy, models.LoraConfig);
                    stages.Add(new
                    {
                        ordinal = stages.Count + 1, stage = "preference", ids = Pairs.Select(pair => pair.Id).ToArray(),
                        metrics, wallMs = watch.Elapsed.TotalMilliseconds,
                        allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated0,
                        timing = timing.Snapshot(), weightDelta = Delta(before, after),
                        preferenceOptimizerStep = preferenceTrainer.ExportOptimizerState().Step,
                        supervisedOptimizerStep = supervisedOptimizer.ExportPortableState(bindings).Step
                    });
                }

                void SupervisedStage(int index)
                {
                    var row = Sources[index];
                    Beat($"arm {arm}: supervised lesson on {row.Id}");
                    var carrier = carriers.First(item => item.Id == row.Id);
                    var before = AdapterValues(models.Policy, models.LoraConfig);
                    var watch = Stopwatch.StartNew();
                    var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
                    var loss = executor.Execute(session, carrier.Ids, 1f, adapterParameters);
                    watch.Stop();
                    var after = AdapterValues(models.Policy, models.LoraConfig);
                    stages.Add(new
                    {
                        ordinal = stages.Count + 1, stage = "supervised", ids = new[] { row.Id },
                        loss, wallMs = watch.Elapsed.TotalMilliseconds,
                        allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated0,
                        weightDelta = Delta(before, after),
                        preferenceOptimizerStep = preferenceTrainer.ExportOptimizerState().Step,
                        supervisedOptimizerStep = supervisedOptimizer.ExportPortableState(bindings).Step
                    });
                }

                // ── the only factor: the order of the stages ─────────────────────────────────────
                if (CompiledVariant == "A")
                {
                    PreferenceStage();
                    SupervisedStage(0);
                    SupervisedStage(1);
                }
                else
                {
                    SupervisedStage(0);
                    SupervisedStage(1);
                    PreferenceStage();
                }

                preferenceStep = preferenceTrainer.ExportOptimizerState().Step;
                supervisedStep = supervisedOptimizer.ExportPortableState(bindings).Step;
                recipient.RequireValid();
            }
            finally
            {
                live = false;
            }

            if (preferenceStep != 1 || supervisedStep != 1002)
                throw new InvalidOperationException($"OR01_STEP_BUDGET_UNEXPECTED: preference {preferenceStep}, supervised {supervisedStep}");

            Beat($"arm {arm}: training readout after both stages");
            var diagAfter = carriers.Select(carrier => Score(models.Policy, carrier, ref forwards)).ToArray();
            var endWeights = AdapterValues(models.Policy, models.LoraConfig);

            var finalPath = $"{checkpointRoot}/final.weights.bin";
            using (var stream = new FileStream(finalPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            { models.Policy.SaveCheckpointToStream(stream); stream.Flush(flushToDisk: true); }

            var finalSha = Sha(File.ReadAllBytes(finalPath));
            File.WriteAllBytes($"{checkpointRoot}/final.supervised-optimizer.bin", supervisedOptimizer.ExportPortableState(bindings).ToBytes());
            File.WriteAllBytes($"{checkpointRoot}/final.rng.json",
                JsonSerializer.SerializeToUtf8Bytes(models.Policy.CaptureRandomState(topology, loraIdentity, supervisedStep)));

            var stateAfter = CodeDocumentationSimulationDpoExperiment.EvaluateResearch(
                EvaluationOptions(models, panelPath, panelSha, finalPath, finalSha), StudyRoot, arm, arm + "1", ct);

            var referenceAfter = NamedDigests(models.Reference);
            var baseAfter = BaseDigests(models.Policy);
            var referenceUnchanged = referenceBefore.Count == referenceAfter.Count &&
                referenceBefore.All(pair => referenceAfter.TryGetValue(pair.Key, out var digest) && digest == pair.Value);
            var baseUnchanged = baseBefore.Count == baseAfter.Count &&
                baseBefore.All(pair => baseAfter.TryGetValue(pair.Key, out var digest) && digest == pair.Value);

            process.Refresh();
            WriteNew($"{armRoot}/metrics.json", new
            {
                experimentId = ExperimentId, arm, compiledVariant = CompiledVariant,
                order = CompiledVariant == "A" ? new[] { "preference", "S1", "S2" } : new[] { "S1", "S2", "preference" },
                sharedStart = new
                {
                    bundle = $"{SharedRoot}/bundle.json",
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    commonUpdatesHere = 0, commonReadoutsHere = 0,
                    startWeightsSha256 = startDigest,
                    supervisedOptimizerStepImported = importedState.Step,
                    preferenceOptimizerStepInitial = 0
                },
                stages,
                finalSteps = new { preference = preferenceStep, supervised = supervisedStep },
                negativeControls = new
                {
                    frozenReferenceUnchanged = referenceUnchanged,
                    frozenBaseUnchanged = baseUnchanged,
                    recipientStillValid = true
                },
                diagTrain = new
                {
                    before = carriers.Select((carrier, i) => new { id = carrier.Id, score = diagBefore[i] }).ToArray(),
                    after = carriers.Select((carrier, i) => new { id = carrier.Id, score = diagAfter[i] }).ToArray(),
                    forwards
                },
                evaluation = new
                {
                    beforeState = arm + "0", beforeReceipt = stateBefore.IsSuccess ? stateBefore.Value : null,
                    beforeError = stateBefore.IsSuccess ? null : stateBefore.ErrorMessage,
                    afterState = arm + "1", afterReceipt = stateAfter.IsSuccess ? stateAfter.Value : null,
                    afterError = stateAfter.IsSuccess ? null : stateAfter.ErrorMessage
                },
                candidates = new
                {
                    initial = new { path = initialPath, sha256 = initialSha },
                    final = new { path = finalPath, sha256 = finalSha },
                    finalAdapterValuesSha256 = Sha(Bytes(endWeights)),
                    deltaFromStart = Delta(startWeights, endWeights)
                },
                costs = new
                {
                    stageWallMs = stages.Sum(stage => (double)stage.GetType().GetProperty("wallMs")!.GetValue(stage)!),
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    totalProcessorMs = process.TotalProcessorTime.TotalMilliseconds
                },
                budgetActual = new
                {
                    preferenceUpdates = 1, supervisedUpdates = 2,
                    preferenceForwards = 8, preferenceBackwards = 4,
                    supervisedForwards = 2, supervisedBackwards = 2,
                    diagTrainForwards = forwards, evaluationStates = 2
                },
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "One preference update over two pinned pairs and two supervised lessons after a shared start; the exam panel is a near transfer."
            });

            Console.WriteLine($"ARM_{arm}_DONE order={(CompiledVariant == "A" ? "DPO,S1,S2" : "S1,S2,DPO")} " +
                              $"preferenceStep={preferenceStep} supervisedStep={supervisedStep} " +
                              $"evaluation={(stateBefore.IsSuccess && stateAfter.IsSuccess ? "ok" : "partial")}");
            return Task.FromResult(stateBefore.IsSuccess && stateAfter.IsSuccess ? 0 : 6);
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
                throw new ArgumentException($"OR01_STUDY_ROOT_NOT_ASSIGNED: expected {StudyRoot}");
            if (File.Exists($"{studyRoot}/pair-summary.json"))
                throw new IOException("OR01_SUMMARY_EXISTS: preserved");

            var documents = new Dictionary<string, JsonElement>();
            foreach (var arm in new[] { "A", "B" })
            {
                var path = $"{studyRoot}/{arm}/metrics.json";
                if (!File.Exists(path)) throw new InvalidOperationException($"OR01_ARM_METRICS_MISSING: {arm}");
                documents[arm] = JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone();
            }

            var startA = documents["A"].GetProperty("sharedStart").GetProperty("startWeightsSha256").GetString();
            var startB = documents["B"].GetProperty("sharedStart").GetProperty("startWeightsSha256").GetString();
            var finalA = documents["A"].GetProperty("candidates").GetProperty("finalAdapterValuesSha256").GetString();
            var finalB = documents["B"].GetProperty("candidates").GetProperty("finalAdapterValuesSha256").GetString();

            // The same measure as in the arms: the retention of the four training rows and the exam from the scoring receipts.
            var retention = new List<object>();
            foreach (var arm in new[] { "A", "B" })
            {
                var before = documents[arm].GetProperty("diagTrain").GetProperty("before");
                var after = documents[arm].GetProperty("diagTrain").GetProperty("after");
                for (var index = 0; index < before.GetArrayLength(); index++)
                    retention.Add(new
                    {
                        arm,
                        id = before[index].GetProperty("id").GetString(),
                        nllBefore = before[index].GetProperty("score").GetProperty("MeanNll").GetSingle(),
                        nllAfter = after[index].GetProperty("score").GetProperty("MeanNll").GetSingle(),
                        exactBefore = before[index].GetProperty("score").GetProperty("ResponseExact").GetBoolean(),
                        exactAfter = after[index].GetProperty("score").GetProperty("ResponseExact").GetBoolean()
                    });
            }

            var exam = new List<object>();
            foreach (var arm in new[] { "A", "B" })
                foreach (var state in new[] { arm + "0", arm + "1" })
                {
                    var receipt = $"{studyRoot}/{arm}/evaluation/{state}/evaluation-receipt.json";
                    if (!File.Exists(receipt)) continue;
                    var root = JsonDocument.Parse(File.ReadAllText(receipt)).RootElement;
                    var margins = root.GetProperty("scores").EnumerateArray()
                        .Select(score => new
                        {
                            id = score.GetProperty("id").GetString(),
                            margin = score.GetProperty("normalizedMargin").GetDouble()
                        }).ToArray();
                    exam.Add(new
                    {
                        arm, state,
                        correctDirections = margins.Count(row => row.margin > 0),
                        marginSum = margins.Sum(row => row.margin),
                        margins
                    });
                }

            WriteNew($"{studyRoot}/pair-summary.json", new
            {
                experimentId = ExperimentId,
                status = "MEASURED_PAIR_SUMMARY",
                producedBy = "receipt reader; no model call, no arm re-run",
                negativeControl = new
                {
                    description = "both arms start from the same restored weights; the frozen reference and the base tensors must be unchanged in both",
                    startWeightsSha256A = startA, startWeightsSha256B = startB,
                    startIdentical = startA == startB,
                    frozenReferenceUnchangedA = documents["A"].GetProperty("negativeControls").GetProperty("frozenReferenceUnchanged").GetBoolean(),
                    frozenReferenceUnchangedB = documents["B"].GetProperty("negativeControls").GetProperty("frozenReferenceUnchanged").GetBoolean(),
                    frozenBaseUnchangedA = documents["A"].GetProperty("negativeControls").GetProperty("frozenBaseUnchanged").GetBoolean(),
                    frozenBaseUnchangedB = documents["B"].GetProperty("negativeControls").GetProperty("frozenBaseUnchanged").GetBoolean()
                },
                order = new
                {
                    A = documents["A"].GetProperty("order"),
                    B = documents["B"].GetProperty("order"),
                    finalStepsA = documents["A"].GetProperty("finalSteps"),
                    finalStepsB = documents["B"].GetProperty("finalSteps")
                },
                finalWeights = new
                {
                    adapterValuesSha256A = finalA, adapterValuesSha256B = finalB,
                    identical = finalA == finalB,
                    deltaFromStartA = documents["A"].GetProperty("candidates").GetProperty("deltaFromStart"),
                    deltaFromStartB = documents["B"].GetProperty("candidates").GetProperty("deltaFromStart")
                },
                retention,
                exam,
                cost = new
                {
                    stageWallMsA = documents["A"].GetProperty("costs").GetProperty("stageWallMs").GetDouble(),
                    stageWallMsB = documents["B"].GetProperty("costs").GetProperty("stageWallMs").GetDouble(),
                    peakWorkingSetBytesA = documents["A"].GetProperty("costs").GetProperty("peakWorkingSetBytes").GetInt64(),
                    peakWorkingSetBytesB = documents["B"].GetProperty("costs").GetProperty("peakWorkingSetBytes").GetInt64(),
                    note = "one process per arm in a fixed order; time and peak memory are observations without an established causal effect"
                },
                arms = documents.ToDictionary(pair => pair.Key, pair => (object)pair.Value),
                note = "A difference between the arms is not required to be nonzero; the same stages in a different order may converge to the same place."
            });

            Console.WriteLine($"SUMMARIZE_DONE startIdentical={(startA == startB)} finalIdentical={(finalA == finalB)}");
            return Task.FromResult(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"SUMMARIZE_FAILED {error.GetType().Name}: {error.Message}");
            return Task.FromResult(5);
        }
    }

    // ── common helpers ────────────────────────────────────────────────────────────────────────────

    private sealed record CarrierInfo(string Id, string Kind, string Text, IReadOnlyList<int> Ids, float[] Mask,
        IReadOnlyList<int> ResponseTargets, string DigestSha256);

    private static byte[] SourceJsonlBytes()
    {
        var text = string.Concat(Pairs.Select(pair => JsonSerializer.Serialize(new
            { id = pair.Id, prompt = pair.Prompt, chosen = pair.Chosen, rejected = pair.Rejected }) + "\n"))
            + string.Concat(Sources.Select(row => JsonSerializer.Serialize(new
            { id = row.Id, prompt = row.Prompt, response = row.Response }) + "\n"));
        return new UTF8Encoding(false).GetBytes(text);
    }

    private static IReadOnlyList<DpoVectorBatch> Materialize(
        SimulationDpoModelContext models, string sourceSha, DateTimeOffset utc, out DpoTrainingContentBatch content)
    {
        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
        var rich = Pairs.Select(pair => new DpoPair(pair.Prompt, pair.Chosen, pair.Rejected, "code-documentation", utc)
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
        if (batches.Count != Pairs.Length) throw new InvalidOperationException("OR01_BATCH_COUNT_UNEXPECTED");
        foreach (var batch in batches)
            _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return batches;
    }

    // Four training rows: two preference sides without a separator and two joint sources.
    private static CarrierInfo[] TrainingCarriers(SimulationDpoModelContext models, IReadOnlyList<DpoVectorBatch> batches)
    {
        var vocabulary = TokenBytes(models.Tokenizer);
        var carriers = new List<CarrierInfo>();
        for (var index = 0; index < Pairs.Length; index++)
        {
            var material = batches[index].Batch.ExactMaterial ?? throw new InvalidOperationException("OR01_EXACT_MATERIAL_MISSING");
            var ids = new int[material.ChosenLength];
            for (var i = 0; i < ids.Length; i++) ids[i] = (int)batches[index].Batch.ChosenIds.Data[i];
            var mask = new float[material.ChosenLength];
            for (var i = 0; i < mask.Length; i++) mask[i] = batches[index].Batch.ChosenResponseMask!.Data[i];
            var targets = new List<int>();
            for (var i = 0; i < ids.Length - 1; i++) if (mask[i + 1] != 0f) targets.Add(i);
            if (targets.Count == 0) throw new InvalidOperationException("OR01_NO_RESPONSE_TARGETS");
            carriers.Add(new CarrierInfo(Pairs[index].Id, "preference-chosen-side",
                Pairs[index].Prompt + Pairs[index].Chosen, ids, mask, targets, material.DigestSha256));
        }

        foreach (var row in Sources)
            carriers.Add(JointCarrier(row, models.Tokenizer, vocabulary, models.Policy.Config.ContextLen));

        return carriers.ToArray();
    }

    // The joint encoding of a source: the boundary of the answer is taken by the bytes of the query plus the line break.
    private static CarrierInfo JointCarrier(Supervised row, BpeTokenizer tokenizer,
        Dictionary<int, byte[]> vocabulary, int contextLength)
    {
        var text = row.Prompt + "\n" + row.Response;
        var utf8 = new UTF8Encoding(false, true);
        var textBytes = utf8.GetBytes(text);
        var ids = tokenizer.Encode(text);
        if (ids.Count < 2 || ids.Count > contextLength + 1)
            throw new InvalidOperationException("OR01_CARRIER_LENGTH_OUT_OF_RANGE");

        var spans = new List<(int Start, int End)>(ids.Count);
        var cursor = 0;
        foreach (var id in ids)
        {
            if (!vocabulary.TryGetValue(id, out var bytes))
                throw new InvalidOperationException($"OR01_TOKEN_NOT_IN_VOCABULARY: {id}");
            spans.Add((cursor, cursor + bytes.Length));
            cursor += bytes.Length;
        }

        if (cursor != textBytes.Length) throw new InvalidOperationException("OR01_CARRIER_BYTES_MISMATCH");
        var boundary = utf8.GetByteCount(row.Prompt) + 1;
        var targets = new List<int>();
        var mask = new float[ids.Count];
        for (var i = 0; i < ids.Count - 1; i++)
            if (spans[i + 1].Start >= boundary) { targets.Add(i); mask[i + 1] = 1f; }

        if (targets.Count == 0) throw new InvalidOperationException("OR01_NO_RESPONSE_TARGETS");
        return new CarrierInfo(row.Id, "supervised-joint", text, ids, mask, targets,
            Sha(utf8.GetBytes(text)));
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

    private static Dictionary<int, byte[]> TokenBytes(BpeTokenizer tokenizer)
    {
        using var stream = new MemoryStream();
        tokenizer.Save(stream);
        var document = JsonDocument.Parse(stream.ToArray());
        var vocabulary = new Dictionary<int, byte[]>();
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (!property.NameEquals("Vocab") && !property.NameEquals("vocab")) continue;
            foreach (var entry in property.Value.EnumerateObject())
                vocabulary[int.Parse(entry.Name)] = Convert.FromBase64String(entry.Value.GetString()!);
        }

        if (vocabulary.Count == 0) throw new InvalidOperationException("OR01_TOKENIZER_VOCABULARY_EMPTY");
        return vocabulary;
    }

    private static SimulationDpoEvaluationOptions EvaluationOptions(
        SimulationDpoModelContext models, string panelPath, string panelSha, string candidatePath, string candidateSha) =>
        new(RepositoryRoot, ExperimentId, panelPath, panelSha, candidatePath, candidateSha,
            GenerationSettings, token => { token.ThrowIfCancellationRequested(); return models; });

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
            throw new InvalidOperationException($"OR01_BINDINGS_UNEXPECTED: {bindings.Length}");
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

    private static byte[] AuthoritySalt()
    {
        var path = $"{StudyRoot}/authority-salt.bin";
        if (File.Exists(path))
        {
            var existing = File.ReadAllBytes(path);
            if (existing.Length != 32) throw new InvalidOperationException("OR01_AUTHORITY_SALT_INVALID");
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
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => (object)new { path = path.Replace('\\', '/'), sha256 = Sha(File.ReadAllBytes(path)) })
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
                throw new InvalidOperationException("OR01_SAVED_ROOT_IDENTITY_MISMATCH");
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
