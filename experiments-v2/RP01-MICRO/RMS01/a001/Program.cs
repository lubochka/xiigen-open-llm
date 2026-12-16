// The host of experiment RMS-COORD-ALLOC-01.
//
// The card checks the price of the service array of coordinates inside real training.
// The normalization calls an element-wise multiplication with broadcasting of the shape, and for every
// element a small array of coordinates is created. Arm A keeps this behaviour,
// arm B computes the same index by integer division without an array. Everything else
// is the same: the data, the order of the operations on numbers, the graph, the backward pass, the optimizer.
//
// This same host is the only producer of the common trained start of the family
// h64-rms-coordinate: four hundred training steps are paid once by a separate
// command, the arms do not call it and start from the restored state.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    private const string ExperimentId = "RMS-COORD-ALLOC-01";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RMS01/a001";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-coordinate/v1";
    private const string FamilyId = "h64-rms-coordinate";
    private const string CoreCommit = "ab583032562d6656de9dd5ca6fa0a325fd4b1f30";
    private const string DropoutStream = "rms-coordinate-probe-v1";
    private const ulong BaseSeed = 62001UL;
    private const ulong LoraRootSeed = 62002UL;
    private const int PreparationUpdates = 400;
    private const int PreparationStep = 400;
    private const int ArmUpdates = 4;

    // The exact identifying strings of the random number generator of this family.
    private const string TopologyLiteral = "RMS01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RMS01|alpha8|dropout0|seed62002|rms-coordinate-probe-v1";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record Row(string Id, string Prompt, string Answer);

    // Two training rows and two examination rows: the sign of an integer subtraction.
    private static readonly Row[] Train =
    [
        new("T1", "C# result sign: 9-4 =", "+"),
        new("T2", "C# result sign: 4-9 =", "-")
    ];

    private static readonly Row[] Exam =
    [
        new("E1", "C# result sign: 8-3 =", "+"),
        new("E2", "C# result sign: 3-8 =", "-")
    ];

    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "prepare-shared")
            return PrepareShared(args[1], args[2]);
        if (args.Length == 3 && (args[0] == "A" || args[0] == "B") && args[1] == "code-sign")
            return RunArm(args[0], args[2]);

        Console.Error.WriteLine("RMS01_USAGE: prepare-shared <shared-root> <owner-nonce> | A|B code-sign <output-json>");
        return 2;
    }

    // ── the producer of the common trained start ──────────────────────────────────────────────────

    private static int PrepareShared(string sharedRoot, string ownerNonce)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (Normalize(sharedRoot) != SharedRoot)
                throw new ArgumentException($"RMS01_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
            if (string.IsNullOrWhiteSpace(ownerNonce)) throw new ArgumentException("RMS01_OWNER_NONCE_REQUIRED");
            if (File.Exists($"{SharedRoot}/bundle.json"))
                throw new IOException("RMS01_SHARED_BUNDLE_EXISTS: existing bundle is reused, never rebuilt");
            Directory.CreateDirectory(SharedRoot);

            using (var claim = new FileStream($"{SharedRoot}/execution.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var text = new UTF8Encoding(false).GetBytes(
                    $"family={FamilyId}\nproducer={HostRoot}\nnonce={ownerNonce}\npid={process.Id}\nstartedUtc={startedUtc:O}\n");
                claim.Write(text);
                claim.Flush(flushToDisk: true);
            }

            // The data of the family: two pinned rows, UTF-8 without a byte order mark.
            var sourceBytes = SourceJsonlBytes();
            using (var stream = new FileStream($"{SharedRoot}/data.source.jsonl", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(sourceBytes); stream.Flush(flushToDisk: true); }

            var sourceSha = Sha(sourceBytes);

            // The preparation goes by the semantics of arm A: the original path without the factor.
            TensorOps.ExperimentUseArithmeticBroadcastIndex = false;
            var model = BuildModel();
            var baseBefore = BaseDigests(model);

            var commonForwards = 0;
            var w0 = Train.Select(row => Score(model, row, ref commonForwards)).ToArray();
            Beat($"производитель: панель до обучения снята, точных ответов {w0.Count(score => score.Exact)} из {w0.Length}");

            var trainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 64, WarmupSteps = 0, TotalSteps = 404,
                MaxLr = 0.001f, MinLr = 0.001f,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
            });
            var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var bindings = AdapterBindings(model);
            var losses = new List<float>(PreparationUpdates);
            var order = new List<int>(PreparationUpdates);
            var watch = Stopwatch.StartNew();
            for (var update = 0; update < PreparationUpdates; update++)
            {
                var index = update % Train.Length;
                order.Add(index);
                losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, TrainIds(Train[index]), 1f));
                if ((update + 1) % 50 == 0)
                    Beat($"производитель: обновление {update + 1}/{PreparationUpdates} потеря={losses[^1]:F6}");
            }

            watch.Stop();
            var optimizerState = optimizer.ExportPortableState(bindings);
            if (optimizerState.Step != PreparationStep)
                throw new InvalidOperationException($"RMS01_PREPARATION_STEP_UNEXPECTED: {optimizerState.Step}");

            var s0 = Train.Select(row => Score(model, row, ref commonForwards)).ToArray();
            var acquired = Train.Where((row, i) => !w0[i].Exact && s0[i].Exact).Select(row => row.Id).ToArray();
            var qualified = acquired.Length > 0;
            Beat($"производитель: панель после обучения снята, квалифицировано={qualified}, освоено={string.Join(",", acquired)}");

            // First the independent writes of the final state, then the checks.
            var topologySha = Sha(new UTF8Encoding(false).GetBytes(TopologyLiteral));
            var loraSha = Sha(new UTF8Encoding(false).GetBytes(LoraLiteral));
            var rngSnapshot = model.CaptureRandomState(topologySha, loraSha, PreparationStep);
            var liveS0 = NamedDigests(model);
            var writeOutcomes = new List<object>();

            string? weightsError = null;
            try
            {
                using var stream = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                model.SaveCheckpointToStream(stream);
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
                producerCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/RMS-COORD-ALLOC-01.md",
                learning_qualified = qualified,
                completed_updates = PreparationUpdates,
                failure_reason = qualified ? null : "no pinned TRAIN answer moved from exact=false before training to exact=true after training",
                acquired_ids = acquired,
                exact_by_id_W0 = Train.Select((row, i) => new { id = row.Id, exact = w0[i].Exact }).ToArray(),
                exact_by_id_S0 = Train.Select((row, i) => new { id = row.Id, exact = s0[i].Exact }).ToArray(),
                panel = new
                {
                    W0 = Train.Select((row, i) => new { id = row.Id, score = w0[i] }).ToArray(),
                    S0 = Train.Select((row, i) => new { id = row.Id, score = s0[i] }).ToArray()
                },
                supervisedLoss = new { first = losses[0], last = losses[^1], min = losses.Min(), max = losses.Max() },
                costs = new { wallMs = watch.Elapsed.TotalMilliseconds, peakWorkingSetBytes = process.PeakWorkingSet64, updates = PreparationUpdates, commonReadoutForwards = commonForwards },
                origin = new { coreCommit = CoreCommit, dataSourceSha256 = sourceSha, baseSeed = BaseSeed, loraRootSeed = LoraRootSeed, dropoutStream = DropoutStream },
                rng = new { topologySha256 = topologySha, loraConfigurationSha256 = loraSha, randomStateStep = PreparationStep },
                optimizerStep = optimizerState.Step,
                order = new { pattern = "alternating T1,T2", perRow = PreparationUpdates / Train.Length },
                writeOutcomes,
                limitation = "Narrow single-byte answer memorisation of two pinned rows; not a general sign rule and not a held-out result."
            });

            if (weightsError is not null)
                throw new InvalidOperationException("RMS01_SHARED_WEIGHTS_WRITE_FAILED: " + weightsError);

            Beat("производитель: типизированная проверка и повторное чтение");
            using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                verify.Position = 0;
                var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, Config(),
                    new FullCheckpointLoraTopology(4, new[] { "q_proj", "v_proj" }));
                if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                    throw new InvalidOperationException("RMS01_SHARED_WEIGHTS_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
            }

            var fresh = BuildModel();
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; fresh.LoadCheckpoint(load); }

            var loadedS0 = NamedDigests(fresh);
            foreach (var pair in liveS0)
                if (!loadedS0.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("RMS01_SHARED_WEIGHTS_READBACK_MISMATCH: " + pair.Key);

            var freshBase = BaseDigests(fresh);
            foreach (var pair in baseBefore)
                if (!freshBase.TryGetValue(pair.Key, out var digest) || digest != pair.Value)
                    throw new InvalidOperationException("RMS01_SHARED_FROZEN_BASE_CHANGED: " + pair.Key);

            var freshBindings = AdapterBindings(fresh);
            var importedOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(optimizerBytes)
                ?? throw new InvalidOperationException("RMS01_SHARED_OPTIMIZER_UNREADABLE");
            if (!importedOptimizer.TryImportPortableState(freshBindings, portable))
                throw new InvalidOperationException("RMS01_SHARED_OPTIMIZER_IMPORT_REFUSED");
            var reexported = importedOptimizer.ExportPortableState(freshBindings);
            if (reexported.Step != PreparationStep || !reexported.ToBytes().SequenceEqual(optimizerBytes))
                throw new InvalidOperationException("RMS01_SHARED_OPTIMIZER_ROUNDTRIP_MISMATCH");

            var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
                ?? throw new InvalidOperationException("RMS01_SHARED_RNG_UNREADABLE");
            fresh.RestoreRandomState(restored, new LlmModelRandomStateIdentity(topologySha, loraSha));
            var recaptured = fresh.CaptureRandomState(topologySha, loraSha, PreparationStep);
            if (!JsonSerializer.SerializeToUtf8Bytes(recaptured).SequenceEqual(rngBytes))
                throw new InvalidOperationException("RMS01_SHARED_RNG_ROUNDTRIP_MISMATCH");

            // The other mandatory files of the family.
            WriteNew($"{SharedRoot}/generation.json", new
            {
                familyId = FamilyId,
                vocabSize = 256, contextLen = 64, hiddenDim = 64, numLayers = 1,
                numHeads = 4, numKvHeads = 2, ffnHiddenDim = 176,
                ropeTheta = 10000f, rmsNormEps = 1e-5f,
                baseSeed = BaseSeed,
                lora = new { rank = 4, alpha = 8f, dropout = 0f, targets = new[] { "q_proj", "v_proj" }, rootSeed = LoraRootSeed, dropoutStream = DropoutStream },
                note = "numeric config of this producer; there is no external generation config file for this family"
            });

            WriteNew($"{SharedRoot}/tokenizer.json", new
            {
                familyId = FamilyId,
                codec = "utf8-byte-identity-256",
                vocabSize = 256,
                addsBeginOfSequence = false,
                addsEndOfSequence = false,
                addsSeparator = false,
                note = "byte identity codec, not a BPE tokenizer: token id equals the UTF-8 byte value"
            });

            WriteNew($"{SharedRoot}/data.material.json", new
            {
                familyId = FamilyId,
                origin = "materialized by the producer from the pinned card rows",
                sourcePath = $"{SharedRoot}/data.source.jsonl",
                sourceSha256 = sourceSha,
                order,
                weight = 1f,
                rows = Train.Select(row => new
                {
                    id = row.Id,
                    promptUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Prompt)),
                    answerUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Answer)),
                    promptIds = PromptIds(row),
                    trainIds = TrainIds(row),
                    promptLength = PromptIds(row).Count,
                    trainLength = TrainIds(row).Count
                }).ToArray()
            });

            WriteNew($"{SharedRoot}/authority.json", new
            {
                familyId = FamilyId,
                policyOrigin = "SFT-derived from the deterministic base seed by this producer; 400 supervised updates on the pinned rows",
                topologySha256 = topologySha,
                loraConfigurationSha256 = loraSha,
                topologyLiteral = TopologyLiteral,
                loraLiteral = LoraLiteral,
                bindings = bindings.Select(binding => new { binding.Key, elements = binding.Parameter.Value.Data.Length }).ToArray(),
                dataProvenance = new { sourcePath = $"{SharedRoot}/data.source.jsonl", sourceSha256 = sourceSha, card = ExperimentId },
                note = "No transferable admission, lease or capability is serialized here."
            });

            WriteNew($"{SharedRoot}/source-manifest.json", new
            {
                familyId = FamilyId,
                coreCommit = CoreCommit,
                producerHost = HostRoot,
                copiedSources = Directory.GetFiles($"{HostRoot}/src", "*.cs", SearchOption.AllDirectories)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => new { path = path.Replace('\\', '/'), sha256 = Sha(File.ReadAllBytes(path)) })
                    .ToArray()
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
                qualificationUnit = "at least one pinned single-byte answer exact=false before training and exact=true after training",
                acquired_ids = acquired,
                sourceOrigin = new { coreCommit = CoreCommit, card = ExperimentId, dataSourceSha256 = sourceSha },
                files = files.Select(name => new
                {
                    name,
                    sha256 = Sha(File.ReadAllBytes($"{SharedRoot}/{name}")),
                    bytes = new FileInfo($"{SharedRoot}/{name}").Length
                }).ToArray(),
                publishedUtc = DateTimeOffset.UtcNow
            });

            Console.WriteLine($"PREPARE_SHARED_DONE updates={PreparationUpdates} qualified={qualified} " +
                              $"acquired={acquired.Length} forwards={commonForwards} wallMs={watch.Elapsed.TotalMilliseconds:F0}");
            return qualified ? 0 : 7;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"PREPARE_SHARED_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // ── one arm: restoring the common start and four real updates ─────────────────────────────────

    private static int RunArm(string arm, string outputPath)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            var bundle = ReadCompleteBundle();

            // The adapters are built and applied strictly before the state is loaded.
            TensorOps.ExperimentUseArithmeticBroadcastIndex = false;
            var model = BuildModel();
            using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
            { load.Position = 0; model.LoadCheckpoint(load); }

            var topologySha = Sha(new UTF8Encoding(false).GetBytes(TopologyLiteral));
            var loraSha = Sha(new UTF8Encoding(false).GetBytes(LoraLiteral));
            var snapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("RMS01_RNG_UNREADABLE");
            model.RestoreRandomState(snapshot, new LlmModelRandomStateIdentity(topologySha, loraSha));

            var bindings = AdapterBindings(model);
            var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
            var portable = AdamWPortableState.FromBytes(File.ReadAllBytes($"{SharedRoot}/S0.optimizer.bin"))
                ?? throw new InvalidOperationException("RMS01_OPTIMIZER_UNREADABLE");
            if (!optimizer.TryImportPortableState(bindings, portable))
                throw new InvalidOperationException("RMS01_OPTIMIZER_IMPORT_REFUSED");
            if (optimizer.ExportPortableState(bindings).Step != PreparationStep)
                throw new InvalidOperationException("RMS01_OPTIMIZER_STEP_NOT_RESTORED");

            // The state before training: both panels are read by the original branch.
            var forwards = 0;
            var trainBefore = Train.Select(row => Score(model, row, ref forwards)).ToArray();
            var examBefore = Exam.Select(row => Score(model, row, ref forwards)).ToArray();
            var trainableBefore = TrainableDigest(model);
            var frozenBefore = BaseDigests(model);

            // The factor is switched on only for the time of the four real updates and stays until the reading after.
            TensorOps.ExperimentUseArithmeticBroadcastIndex = arm == "B";

            var trainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 64, WarmupSteps = 0, TotalSteps = 404,
                MaxLr = 0.001f, MinLr = 0.001f,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
            });

            var losses = new List<float>(ArmUpdates);
            var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var cpuBefore = process.TotalProcessorTime;
            var watch = Stopwatch.StartNew();
            for (var update = 0; update < ArmUpdates; update++)
            {
                var row = Train[update % Train.Length];
                losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, TrainIds(row), 1f));
            }

            watch.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            process.Refresh();
            var cpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
            var gcAfter = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };

            var trainAfter = Train.Select(row => Score(model, row, ref forwards)).ToArray();
            var examAfter = Exam.Select(row => Score(model, row, ref forwards)).ToArray();
            var trainableAfter = TrainableDigest(model);
            var frozenAfter = BaseDigests(model);
            var finalOptimizer = optimizer.ExportPortableState(bindings);

            var frozenUnchanged = frozenBefore.Count == frozenAfter.Count &&
                frozenBefore.All(pair => frozenAfter.TryGetValue(pair.Key, out var digest) && digest == pair.Value);

            process.Refresh();
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            WriteNew(outputPath, new
            {
                experimentId = ExperimentId,
                arm,
                profile = "code-sign",
                subject = "programming-language-csharp",
                task = "integer-subtraction-sign",
                mechanism = new { arithmetic_broadcast_index_enabled = arm == "B" },
                sharedStart = new
                {
                    family = FamilyId,
                    bundle = $"{SharedRoot}/bundle.json",
                    learningQualified = bundle.GetProperty("learning_qualified").GetBoolean(),
                    restoredOptimizerStep = PreparationStep,
                    commonUpdatesHere = 0, commonReadoutsHere = 0
                },
                before = new
                {
                    train = Train.Select((row, i) => new { id = row.Id, score = trainBefore[i] }).ToArray(),
                    exam = Exam.Select((row, i) => new { id = row.Id, score = examBefore[i] }).ToArray(),
                    trainableSha256 = trainableBefore
                },
                after = new
                {
                    train = Train.Select((row, i) => new { id = row.Id, score = trainAfter[i] }).ToArray(),
                    exam = Exam.Select((row, i) => new { id = row.Id, score = examAfter[i] }).ToArray(),
                    trainableSha256 = trainableAfter
                },
                training = new
                {
                    updates = ArmUpdates,
                    order = new[] { "T1", "T2", "T1", "T2" },
                    training_losses = losses,
                    training_losses_note = "online loss measured before the matching update, not an evaluation after the fourth update",
                    actual_optimizer_step = finalOptimizer.Step,
                    actual_parameter_write = trainableBefore != trainableAfter,
                    frozen_state_unchanged = frozenUnchanged
                },
                costs = new
                {
                    allocatedBytes = allocated,
                    wallMs = watch.Elapsed.TotalMilliseconds,
                    cpuMs,
                    gcCollections = new { gen0 = gcAfter[0] - gcBefore[0], gen1 = gcAfter[1] - gcBefore[1], gen2 = gcAfter[2] - gcBefore[2] },
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    scope = "measured strictly around the four real training updates; load, readouts and file writes are outside"
                },
                budgetActual = new { optimizerUpdates = ArmUpdates, diagnosticForwards = forwards, generate = 0, dpoSteps = 0 },
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "Four supervised updates on two pinned rows after a shared start; a narrow panel, not general arithmetic competence."
            });

            Console.WriteLine($"ARM_{arm}_DONE updates={ArmUpdates} allocated={allocated} wallMs={watch.Elapsed.TotalMilliseconds:F1} " +
                              $"optimizerStep={finalOptimizer.Step}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ARM_{arm}_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // ── common parts ──────────────────────────────────────────────────────────────────────────────

    private sealed record ReadoutScore(int PromptLength, int GoldId, int ArgmaxId, bool Exact, float Nll,
        int StrictGreaterRank, int OrderRankWithTies);

    private static ModelConfig Config() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
        NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
        RopeTheta = 10000f, RmsNormEps = 1e-5f
    };

    private static LlmModel BuildModel()
    {
        Initializers.UseDeterministicSeed(BaseSeed);
        var model = new LlmModel(Config());
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        _ = LoraApplicator.ApplySeeded(model, lora, LoraRootSeed, DropoutStream);
        return model;
    }

    private static List<int> PromptIds(Row row) =>
        new UTF8Encoding(false).GetBytes(row.Prompt).Select(value => (int)value).ToList();

    private static List<int> TrainIds(Row row) =>
        new UTF8Encoding(false).GetBytes(row.Prompt + row.Answer).Select(value => (int)value).ToList();

    // A reading: one pass over the prompt, the answer is the last logit out of 256.
    private static ReadoutScore Score(LlmModel model, Row row, ref int forwards)
    {
        var prompt = PromptIds(row);
        var inputs = new float[prompt.Count];
        for (var i = 0; i < inputs.Length; i++) inputs[i] = prompt[i];
        var logits = model.Forward(new Tensor(inputs, new TensorShape(1, inputs.Length)), training: false);
        forwards++;

        var vocabulary = logits.Shape.Dimensions[2];
        var offset = (prompt.Count - 1) * vocabulary;
        var gold = new UTF8Encoding(false).GetBytes(row.Answer)[0];

        var best = 0;
        var bestValue = float.NegativeInfinity;
        for (var j = 0; j < vocabulary; j++)
        {
            var value = logits.Data[offset + j];
            if (value > bestValue) { bestValue = value; best = j; }
        }

        var logSumExp = 0f;
        for (var j = 0; j < vocabulary; j++) logSumExp += MathF.Exp(logits.Data[offset + j] - bestValue);
        var nll = -(logits.Data[offset + gold] - bestValue - MathF.Log(logSumExp));

        var goldLogit = logits.Data[offset + gold];
        var strictGreater = 0;
        var ties = 0;
        for (var j = 0; j < vocabulary; j++)
        {
            if (logits.Data[offset + j] > goldLogit) strictGreater++;
            else if (logits.Data[offset + j] == goldLogit && j != gold) ties++;
        }

        return new ReadoutScore(prompt.Count, gold, best, best == gold, nll, strictGreater + 1, strictGreater + ties + 1);
    }

    private static LoraLinear[] AttachedAdapters(LlmModel model) =>
        Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();

    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var allowed = AttachedAdapters(model)
            .SelectMany(adapter => adapter.AdapterParameters).Select(parameter => parameter.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();
    }

    private static string TrainableDigest(LlmModel model) =>
        Sha(Bytes(AdapterBindings(model).SelectMany(binding => binding.Parameter.Value.Data).ToArray()));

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

    private static byte[] SourceJsonlBytes()
    {
        var text = string.Concat(Train.Select(row => JsonSerializer.Serialize(new
        {
            id = row.Id,
            prompt = row.Prompt,
            chosen = row.Answer,
            rejected = (string?)null
        }) + "\n"));
        return new UTF8Encoding(false).GetBytes(text);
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

    private static byte[] Bytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static void Beat(string message) => Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss}] {message}");
}
