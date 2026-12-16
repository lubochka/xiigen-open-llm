// The host of experiment ROPE-TRAIN-TABLE-01, one arm per launch.
//
// The arm restores the common trained start of the family (the weights, the state of the optimizer and
// the state of the random number generator), makes four real training steps and takes
// readings before and after. The only factor is where the training pass takes the tables
// of positional coefficients from; it is switched on only before the measured training.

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
using TransformerModel.Layers;

internal static class Program
{
    private const string ExperimentId = "ROPE-TRAIN-TABLE-01";
    private const string CoreCommit = "0b76ab950d82534f5904005dda096545505ae307";
    private const string Stream = "rope-training-table-probe-v1";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rope-table/v1";
    private const string TopologyLiteral = "RPE01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RPE01|alpha8|dropout0|seed62002|rope-training-table-probe-v1";
    private const int SharedOptimizerStep = 400;

    private static readonly (string Prompt, string Answer)[] Train =
        [("C# result sign: 9-4 =", "+"), ("C# result sign: 4-9 =", "-")];
    private static readonly (string Prompt, string Answer)[] Exam =
        [("C# result sign: 8-3 =", "+"), ("C# result sign: 3-8 =", "-")];

    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--prepare-shared")
            return PrepareShared(args[1]);

        if (args.Length != 3 || (args[0] != "A" && args[0] != "B") || args[1] != "code-sign")
            throw new ArgumentException("Usage: <A|B> code-sign <new-result.json> | --prepare-shared <shared-root>");
        var arm = args[0];
        var armRoot = Path.GetDirectoryName(Path.GetFullPath(args[2]))
            ?? throw new ArgumentException("Result path must have a directory.");
        Directory.CreateDirectory(armRoot);

        // The claim of the arm is created before the model is built, the readings and the training.
        using (var claim = new FileStream(Path.Combine(armRoot, $"training-{arm}.claim"),
                   FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var text = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
            {
                experimentId = ExperimentId, arm, pid = Environment.ProcessId,
                startedUtc = DateTimeOffset.UtcNow.ToString("O"), noRetry = true
            }));
            claim.Write(text);
            claim.Flush(flushToDisk: true);
        }

        // The precondition of the consumer: the common trained start must be ready and qualified.
        // A preparation is forbidden here, another checkpoint is not chosen.
        var bundle = RequireCompleteBundle();

        var cfg = new ModelConfig { VocabSize = 256, ContextLen = 64, HiddenDim = 64,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
            RopeTheta = 10000f, RmsNormEps = 1e-5f };
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, Stream);

        // Restoring the common start: the weights, then the full state of the optimizer,
        // then the state of the random number generator with the assigned identifiers.
        model.LoadCheckpoint($"{SharedRoot}/S0.weights.bin");
        var bindings = AdapterBindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes($"{SharedRoot}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("ROPE_OPTIMIZER_STATE_UNREADABLE");
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException("ROPE_OPTIMIZER_IMPORT_REFUSED");
        if (portable.Step != SharedOptimizerStep)
            throw new InvalidOperationException($"ROPE_OPTIMIZER_STEP_UNEXPECTED: {portable.Step}");

        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var randomState = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json"))
            ?? throw new InvalidOperationException("ROPE_RANDOM_STATE_UNREADABLE");
        model.RestoreRandomState(randomState, new LlmModelRandomStateIdentity(topologySha, loraSha));

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("Missing actual trainable/frozen state.");

        var trainer = new Trainer(new TrainingConfig { BatchSize = 1, SeqLen = 64,
            WarmupSteps = 0, TotalSteps = 404, MaxLr = 1e-3f, MinLr = 1e-3f,
            GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f });
        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();
        var frozenBefore = ParametersHash(frozen);
        var trainedBefore = ParametersHash(trainable);

        // The readings before training go by the former path and do not fill the cache of arm B for free.
        RotaryEmbedding.ExperimentReuseTrainingTables = false;
        RotaryEmbedding.TrainingFrequencyBuilds = 0;
        RotaryEmbedding.TrainingFrequencyReuses = 0;
        RotaryEmbedding.TrainingFrequencyRetainedFloats = 0;
        var before = Observe(model, Exam);
        var trainBefore = Observe(model, Train);

        // The factor is switched on right before the measured training.
        RotaryEmbedding.ExperimentReuseTrainingTables = arm == "B";
        using var process = Process.GetCurrentProcess();
        var cpu0 = process.TotalProcessorTime;
        var watch = new Stopwatch();
        var losses = new float[4];
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        for (int step = 0; step < 4; step++)
            losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[step % 2], weight: 1f);
        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - alloc0;
        process.Refresh();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
        var gcCounts = new[] { GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2 };
        var builds = RotaryEmbedding.TrainingFrequencyBuilds;
        var reuses = RotaryEmbedding.TrainingFrequencyReuses;
        var retainedFloats = RotaryEmbedding.TrainingFrequencyRetainedFloats;
        var peakWorkingSet = process.PeakWorkingSet64;
        var frozenAfter = ParametersHash(frozen);
        var trainedAfter = ParametersHash(trainable);
        var optimizerState = optimizer.CaptureState();
        var optimizerHash = OptimizerHash(optimizerState);

        // The readings after training: the same path without training, the cache is not filled up.
        RotaryEmbedding.ExperimentReuseTrainingTables = false;
        var after = Observe(model, Exam);
        var trainAfter = Observe(model, Train);

        var readout = new
        {
            id = ExperimentId, core_commit = CoreCommit, arm, domain = args[1],
            actual_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            actual_update_rule = "native SFT next-token CE -> native backward -> native AdamW",
            shared_start = new
            {
                family = "h64-rope-table", version = "v1", root = SharedRoot,
                bundle_sha256 = bundle.BundleSha256,
                learning_qualified = bundle.LearningQualified,
                imported_optimizer_step = portable.Step,
                topology_sha256 = topologySha, lora_configuration_sha256 = loraSha,
                common_updates_here = 0, common_readouts_here = 0
            },
            dpo_steps = 0, optimizer_steps = optimizerState.Step, external_teacher_calls = 0,
            transformer_layers = cfg.NumLayers, trainable_adapter_layers = 2,
            trainable_parameter_arrays = trainable.Length, frozen_parameter_arrays = frozen.Length,
            native_learner_instances = 1, unit_flow_levels = "Unit/Flow не используются этим нативным учебным зондом",
            model_config = cfg, base_seed = 62001UL, lora_seed = 62002UL, lora_stream = Stream,
            byte_tokenizer = "UTF-8 bytes0..255; no tokenizer Train/Encode invoked; no EOS",
            train = Train.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            exam = Exam.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            train_order = new[] { 0, 1, 0, 1 }, full_sequence_sft = true,
            frozen_before_sha256 = frozenBefore, frozen_after_sha256 = frozenAfter,
            trainable_before_sha256 = trainedBefore, trainable_after_sha256 = trainedAfter,
            optimizer_after_sha256 = optimizerHash,
            actual_parameter_write = trainedBefore != trainedAfter,
            frozen_state_unchanged = frozenBefore == frozenAfter,
            before, after, train_before = trainBefore, train_after = trainAfter,
            training_losses = losses,
            train_cost = new { allocated_bytes = allocated, elapsed_ms = watch.Elapsed.TotalMilliseconds,
                elapsed_ticks = watch.ElapsedTicks, stopwatch_frequency = Stopwatch.Frequency,
                process_cpu_ms = cpuMs, gc_collections = gcCounts },
            process_peak_working_set_bytes = peakWorkingSet,
            mechanism = new
            {
                training_frequency_builds = builds,
                training_frequency_reuses = reuses,
                retained_table_float_payload_bytes = retainedFloats * sizeof(float),
                note = "Счётчики описывают механизм и не заменяют выделенные байты."
            },
            limitations = new[]
            {
                "Короткий учебный зонд на двух строках; это не заявление об освоении арифметики",
                "Один процесс на плечо; время и процессорное время шумные",
                "Показания до и после идут без обучения и кэш не наполняют",
                "Путь вывода и путь с кэшем ключей не менялись"
            }
        };

        using var stream = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, readout, new JsonSerializerOptions { WriteIndented = true });
        return 0;
    }

    private sealed record SharedBundle(string BundleSha256, bool LearningQualified);

    // The consumer reads only a ready set of the family. An absence or an incompleteness
    // is a concrete refusal without training; an own preparation is forbidden here.
    private static SharedBundle RequireCompleteBundle()
    {
        var path = $"{SharedRoot}/bundle.json";
        if (!File.Exists(path))
            throw new InvalidOperationException($"SHARED_START_UNAVAILABLE: {path} отсутствует");

        var bytes = File.ReadAllBytes(path);
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        if (root.GetProperty("status").GetString() != "COMPLETE")
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: набор не в состоянии COMPLETE");
        if (!root.GetProperty("learning_qualified").GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: обучение производителя не квалифицировано");

        foreach (var name in new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json" })
        {
            if (!File.Exists($"{SharedRoot}/{name}"))
                throw new InvalidOperationException($"SHARED_START_UNAVAILABLE: нет файла {name}");
        }

        return new SharedBundle(
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            true);
    }

    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();
        if (bindings.Length == 0)
            throw new InvalidOperationException("ROPE_ADAPTER_BINDINGS_EMPTY");
        return bindings;
    }

    // ── Preparing the common trained start of the family: branch A of the same card ─────────
    //
    // It is performed once. It does not launch arms A/B and does not change their budget: its own
    // expense is 400 updates, 400 training passes forward and backward and four common readings.

    private static int PrepareShared(string sharedRootArgument)
    {
        var sharedRoot = Path.GetFullPath(sharedRootArgument).Replace('\\', '/').TrimEnd('/');
        if (sharedRoot != SharedRoot)
            throw new ArgumentException($"ROPE_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
        if (File.Exists($"{sharedRoot}/bundle.json"))
        {
            Console.WriteLine("SHARED_START_ALREADY_COMPLETE: reuse, not repeat");
            return 0;
        }

        Directory.CreateDirectory(sharedRoot);
        using (var claim = new FileStream($"{sharedRoot}/preparation.claim",
                   FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var text = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
            {
                family = "h64-rope-table", version = "v1",
                producerHost = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001",
                producerCard = ExperimentId, pid = Environment.ProcessId,
                startedUtc = DateTimeOffset.UtcNow.ToString("O"), noRetry = true
            }));
            claim.Write(text);
            claim.Flush(flushToDisk: true);
        }

        using var process = Process.GetCurrentProcess();
        var startedUtc = DateTimeOffset.UtcNow;

        var cfg = new ModelConfig { VocabSize = 256, ContextLen = 64, HiddenDim = 64,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
            RopeTheta = 10000f, RmsNormEps = 1e-5f };
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, Stream);

        // The preparation goes by the original branch A: the reuse of the tables is off.
        RotaryEmbedding.ExperimentReuseTrainingTables = false;

        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var bindings = AdapterBindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var trainer = new Trainer(new TrainingConfig { BatchSize = 1, SeqLen = 64,
            WarmupSteps = 0, TotalSteps = 404, MaxLr = 1e-3f, MinLr = 1e-3f,
            GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f });

        // Two common readings before the training and two after: four in all, as assigned.
        var w0 = Observe(model, Train);

        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();
        var losses = new List<float>(400);
        var watch = Stopwatch.StartNew();
        var cpu0 = process.TotalProcessorTime;
        for (var cycle = 0; cycle < 200; cycle++)
        {
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[0], weight: 1f));
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[1], weight: 1f));
        }
        watch.Stop();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;

        var s0 = Observe(model, Train);
        var completedUpdates = losses.Count;

        // The qualification: at least one pinned row moved from wrong to right.
        var acquired = new List<string>();
        for (var index = 0; index < Train.Length; index++)
        {
            var before = (bool)w0[index].GetType().GetProperty("exact")!.GetValue(w0[index])!;
            var after = (bool)s0[index].GetType().GetProperty("exact")!.GetValue(s0[index])!;
            if (!before && after) acquired.Add($"T{index + 1}");
        }
        var qualified = acquired.Count > 0;

        // First the weights, the state of the optimizer, the state
        // of the generator and the passport of the preparation are written independently; the check goes only after this.
        var weightsPath = $"{sharedRoot}/S0.weights.bin";
        using (var stream = new FileStream(weightsPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        {
            model.SaveCheckpointToStream(stream);
            stream.Flush(flushToDisk: true);
        }

        var exported = optimizer.ExportPortableState(bindings);
        File.WriteAllBytes($"{sharedRoot}/S0.optimizer.bin", exported.ToBytes());

        var capturedRandomState = model.CaptureRandomState(topologySha, loraSha, completedUpdates);
        File.WriteAllBytes($"{sharedRoot}/S0.rng.json",
            JsonSerializer.SerializeToUtf8Bytes(capturedRandomState, JsonOptions));

        WriteNew($"{sharedRoot}/preparation.json", new
        {
            family = "h64-rope-table", version = "v1",
            producerCard = ExperimentId,
            producerHost = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001",
            branch = "original A semantics; training-table reuse disabled",
            completed_updates = completedUpdates,
            plannedUpdates = 400,
            commonReadoutForwards = 4,
            backwardCalls = completedUpdates,
            generateCalls = 0,
            learning_qualified = qualified,
            acquired_ids = acquired.ToArray(),
            failure_reason = qualified ? null : "PREPARATION_COMPLETED_LEARNING_UNQUALIFIED: ни одна закреплённая строка не перешла из неверной в верную",
            exact_by_id_W0 = Train.Select((row, index) => new { id = $"T{index + 1}", row.Prompt, exact = w0[index].GetType().GetProperty("exact")!.GetValue(w0[index]) }).ToArray(),
            exact_by_id_S0 = Train.Select((row, index) => new { id = $"T{index + 1}", row.Prompt, exact = s0[index].GetType().GetProperty("exact")!.GetValue(s0[index]) }).ToArray(),
            w0_panel = w0, s0_panel = s0,
            losses_first_ten = losses.Take(10).ToArray(),
            losses_last_ten = losses.Skip(Math.Max(0, losses.Count - 10)).ToArray(),
            costs = new
            {
                wallMilliseconds = watch.Elapsed.TotalMilliseconds,
                cpuMilliseconds = cpuMs,
                peakWorkingSetBytes = process.PeakWorkingSet64
            },
            optimizerStep = exported.Step,
            randomStateStep = completedUpdates,
            startedUtc, completedUtc = DateTimeOffset.UtcNow,
            limitation = "Узкая квалификация запоминания закреплённой строки, не общий закон знака; " +
                         "один прогон, отложенной выборки нет."
        });

        if (!qualified)
        {
            Console.Error.WriteLine("PREPARATION_COMPLETED_LEARNING_UNQUALIFIED: плечи не выдаются");
            return 8;
        }

        // The check of what was written: a typed check of the artifact, a fresh load,
        // a comparison of the weights, a read-back of the state of the optimizer and of the generator.
        using (var check = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            check.Position = 0;
            var validated = LlmModel.ValidateFullCheckpointArtifact(check, cfg,
                new FullCheckpointLoraTopology(4, new[] { "q_proj", "v_proj" }));
            if (!validated.IsSuccess || validated.Value != true)
                throw new InvalidOperationException($"ROPE_WEIGHTS_VALIDATION_FAILED: {validated.ErrorCode}");
        }

        LlmModel fresh;
        using (Initializers.UseDeterministicSeed(62001UL)) fresh = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(fresh,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, Stream);
        fresh.LoadCheckpoint(weightsPath);
        if (ParametersHash(fresh.Parameters()) != ParametersHash(model.Parameters()))
            throw new InvalidOperationException("ROPE_FRESH_LOAD_WEIGHTS_MISMATCH");

        var freshBindings = AdapterBindings(fresh);
        var reread = AdamWPortableState.FromBytes(File.ReadAllBytes($"{sharedRoot}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("ROPE_OPTIMIZER_READBACK_UNREADABLE");
        var freshOptimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        if (!freshOptimizer.TryImportPortableState(freshBindings, reread))
            throw new InvalidOperationException("ROPE_OPTIMIZER_READBACK_REFUSED");
        if (OptimizerHash(freshOptimizer.CaptureState()) != OptimizerHash(optimizer.CaptureState()))
            throw new InvalidOperationException("ROPE_OPTIMIZER_READBACK_MISMATCH");

        var rngBytes = File.ReadAllBytes($"{sharedRoot}/S0.rng.json");
        var rngReread = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
            ?? throw new InvalidOperationException("ROPE_RANDOM_STATE_READBACK_UNREADABLE");
        fresh.RestoreRandomState(rngReread, new LlmModelRandomStateIdentity(topologySha, loraSha));
        var recaptured = fresh.CaptureRandomState(topologySha, loraSha, completedUpdates);
        if (JsonSerializer.Serialize(recaptured, JsonOptions) != JsonSerializer.Serialize(capturedRandomState, JsonOptions))
            throw new InvalidOperationException("ROPE_RANDOM_STATE_READBACK_MISMATCH");

        // The descriptive files of the set: the data, their material, the numeric configuration,
        // the byte codec, the provenance and the sources.
        var sourceText = string.Concat(Train.Select((row, index) => JsonSerializer.Serialize(new
        {
            id = $"T{index + 1}", prompt = row.Prompt, answer = row.Answer
        }) + "\n"));
        File.WriteAllBytes($"{sharedRoot}/data.source.jsonl", new UTF8Encoding(false).GetBytes(sourceText));

        WriteNew($"{sharedRoot}/data.material.json", new
        {
            order = new[] { "T1", "T2" },
            cycles = 200, weightPerRow = 1,
            rows = Train.Select((row, index) => new
            {
                id = $"T{index + 1}", prompt = row.Prompt, answer = row.Answer,
                rawUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Prompt + row.Answer)),
                tokenIds = Bytes(row.Prompt + row.Answer),
                promptLength = Bytes(row.Prompt).Length,
                totalLength = Bytes(row.Prompt + row.Answer).Length,
                answerTokenId = Bytes(row.Answer)[0]
            }).ToArray(),
            sourceCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/ROPE-TRAIN-TABLE-01.md",
            sourceDigestSha256 = Sha256Text(sourceText),
            note = "Байтовый кодек: идентификаторы 0..255 из UTF-8, без начального и конечного маркера, без разделителя."
        });

        WriteNew($"{sharedRoot}/generation.json", new
        {
            model = cfg, baseSeed = 62001UL, loraSeed = 62002UL, stream = Stream,
            lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
            training = new { batchSize = 1, seqLen = 64, warmup = 0, totalSteps = 404,
                maxLr = 0.001, minLr = 0.001, gradClipNorm = 1, gradAccumSteps = 1, weightDecay = 0 },
            optimizer = new { name = "AdamW", beta1 = 0.9, beta2 = 0.95, weightDecay = 0, eps = 1e-8 },
            updates = 400
        });

        WriteNew($"{sharedRoot}/tokenizer.json", new
        {
            codec = "byte-identity-256",
            description = "Идентификаторы 0..255 равны байтам UTF-8; обучения словаря нет, " +
                          "начальный и конечный маркеры не добавляются, разделитель не используется.",
            vocabSize = 256, bos = (string?)null, eos = (string?)null, separator = (string?)null,
            notBpe = true
        });

        WriteNew($"{sharedRoot}/authority.json", new
        {
            origin = "private SFT-derived start produced by the A branch of this card",
            producerCard = ExperimentId,
            topologySha256 = topologySha, loraConfigurationSha256 = loraSha,
            randomStateStreamDomain = Stream,
            namedBindings = bindings.Select(binding => binding.Key).ToArray(),
            baseSeed = 62001UL, loraSeed = 62002UL,
            transferableAdmissionOrLease = false,
            note = "Никакой переносимой лицензии, аренды обучения или разрешения на публикацию здесь нет."
        });

        WriteNew($"{sharedRoot}/source-manifest.json", new
        {
            pin = "0b76ab950d82534f5904005dda096545505ae307",
            producerHostManifest = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001/source-manifest.json",
            nativeFileCount = 36,
            generatedProducer = new
            {
                program = "Program.cs::PrepareShared",
                factorDisabledDuringPreparation = true
            }
        });

        // The set is published last and only after successful checks.
        WriteNew($"{sharedRoot}/bundle.json", new
        {
            family_id = "h64-rope-table",
            version = "v1",
            status = "COMPLETE",
            learning_qualified = true,
            optimizerStep = exported.Step,
            qualificationUnit = "at least one pinned whole TRAIN response exact=false before training and exact=true after training",
            acquired_ids = acquired.ToArray(),
            sourceOrigin = new
            {
                pin = "0b76ab950d82534f5904005dda096545505ae307",
                card = ExperimentId,
                dataSourceSha256 = Sha256Text(sourceText)
            },
            files = new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json",
                "generation.json", "tokenizer.json", "data.source.jsonl", "data.material.json",
                "authority.json", "source-manifest.json" }
                .Select(name => new
                {
                    name,
                    sha256 = Sha(File.ReadAllBytes($"{sharedRoot}/{name}")),
                    bytes = new FileInfo($"{sharedRoot}/{name}").Length
                }).ToArray(),
            publishedUtc = DateTimeOffset.UtcNow
        });

        Console.WriteLine($"SHARED_START_PREPARED updates={completedUpdates} qualified=true acquired={string.Join(",", acquired)}");
        return 0;
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    // The record of an immutable receipt: an existing file is not overwritten.
    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, JsonOptions);
    }

    private static string Sha(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static int[] Bytes(string text) => Encoding.UTF8.GetBytes(text).Select(x => (int)x).ToArray();

    private static string Sha256Text(string literal) =>
        Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(literal))).ToLowerInvariant();

    // One reading without training per row: the last 256 logits are already computed, the prediction,
    // the loss and both ranks are taken from them; there are no additional passes.
    private static object[] Observe(LlmModel model, IReadOnlyList<(string Prompt, string Answer)> rows)
    {
        return rows.Select(row =>
        {
            var ids = Bytes(row.Prompt);
            var tensor = new Tensor(ids.Select(i => (float)i).ToArray(), new TensorShape(1, ids.Length));
            var logits = model.Forward(tensor, training: false);
            var offset = (ids.Length - 1) * model.Config.VocabSize;
            var max = double.NegativeInfinity;
            var best = 0;
            for (int i = 0; i < model.Config.VocabSize; i++)
                if (logits.Data[offset + i] > max) { max = logits.Data[offset + i]; best = i; }
            double sum = 0;
            for (int i = 0; i < model.Config.VocabSize; i++) sum += Math.Exp(logits.Data[offset + i] - max);
            int target = Bytes(row.Answer)[0];
            double nll = max + Math.Log(sum) - logits.Data[offset + target];
            var targetLogit = logits.Data[offset + target];
            var goldRank = 1;
            var argmaxOrderRank = 1;
            for (int i = 0; i < model.Config.VocabSize; i++)
            {
                var value = logits.Data[offset + i];
                if (value > targetLogit) { goldRank++; argmaxOrderRank++; }
                else if (value == targetLogit && i < target) argmaxOrderRank++;
            }
            var values = logits.Data.AsSpan(offset, model.Config.VocabSize).ToArray();
            return (object)new { prompt = row.Prompt, gold_token_id = target, predicted_token_id = best,
                exact = best == target, target_nll = nll, gold_rank = goldRank,
                argmax_order_rank = argmaxOrderRank, last_logits = values };
        }).ToArray();
    }

    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var d in parameter.Value.Shape.Dimensions) writer.Write(d);
            foreach (float value in parameter.Value.Data) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    private static string OptimizerHash(AdamWStateSnapshot snapshot)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(snapshot.Step);
        foreach (var entry in snapshot.Entries)
        {
            writer.Write(entry.FirstMoment.Length);
            foreach (float value in entry.FirstMoment) writer.Write(value);
            foreach (float value in entry.SecondMoment) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }
}
