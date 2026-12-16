// The host of experiment ATTN-TRANSPOSE-STRIDES-01, one arm per launch.
//
// An arm restores the common trained start of the family (the weights, the full state
// of the optimizer and the state of the random number generator), makes four real
// training steps and takes the readings before and after. The only factor is how
// the transposition of the second and the third axes of a four-axis tensor computes the address:
// through an array of coordinates for each element or by direct integer arithmetic.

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
    // The identifiers of the experiment: the pinned state of the sources and the random number stream.
    private const string ExperimentId = "ATTN-TRANSPOSE-STRIDES-01";
    private const string CoreCommit = "66947785d1318f7cbbc88118f3156cdc75001e16";
    private const string Stream = "attention-transpose-probe-v1";
    private const string Host = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1";
    private const string Family = "h64-attn-transpose";

    // The identity of the topology and the adapter settings for the snapshot of the random number generator.
    private const string TopologyLiteral = "AT01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "AT01|alpha8|dropout0|seed62002|attention-transpose-probe-v1";

    // The common start is paid for by 400 updates once; an arm must receive precisely it.
    private const int SharedOptimizerStep = 400;

    // The two training rows of the card: the sign of a positive and of a negative difference.
    private static readonly (string Id, string Prompt, string Answer)[] Train =
        [("T1", "C# result sign: 9-4 =", "+"), ("T2", "C# result sign: 4-9 =", "-")];

    // The two check rows of the card: other numbers of the same kind.
    private static readonly (string Id, string Prompt, string Answer)[] Exam =
        [("E1", "C# result sign: 8-3 =", "+"), ("E2", "C# result sign: 3-8 =", "-")];

    public static int Main(string[] args)
    {
        // A separate mode of the one-time preparation of the family's common start.
        // The owner (the only entry of the experiment) passes the root of the family and its own mark here,
        // so the preparation cannot begin without a claim issued by the owner.
        if (args.Length == 4 && args[0] == "--prepare-shared" && args[2] == "--owner-nonce")
            return PrepareShared(args[1], args[3]);

        // There are no other modes: the arm, the name of the check profile and a new result file.
        if (args.Length != 3 || (args[0] != "A" && args[0] != "B") || args[1] != "code-sign")
            throw new ArgumentException(
                "Usage: <A|B> code-sign <new-result.json> | --prepare-shared <shared-root> --owner-nonce <nonce>");
        var arm = args[0];
        var armRoot = Path.GetDirectoryName(Path.GetFullPath(args[2]))
            ?? throw new ArgumentException("Result path must have a directory.");
        Directory.CreateDirectory(armRoot);

        // The result file is opened exclusively BEFORE the model is built and before any reads:
        // an occupied path must stop the arm earlier than the work of the model begins.
        using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write, FileShare.None);

        // The claim of the arm is created before the state is restored and before the training.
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

        // The precondition of the consumer: a ready qualified common start of the family.
        // There is no training of its own here, another checkpoint is not picked.
        var bundle = RequireCompleteBundle();

        // The model is built exactly by the configuration pinned by the card.
        var cfg = new ModelConfig { VocabSize = 256, ContextLen = 64, HiddenDim = 64,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
            RopeTheta = 10000f, RmsNormEps = 1e-5f };
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, Stream);

        // Restoring the common start: first the weights, then the full state of the optimizer,
        // then the state of the random number generator with the assigned identifiers.
        model.LoadCheckpoint($"{SharedRoot}/S0.weights.bin");
        var bindings = AdapterBindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes($"{SharedRoot}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("ATTN_OPTIMIZER_STATE_UNREADABLE");
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException("ATTN_OPTIMIZER_IMPORT_REFUSED");
        if (portable.Step != SharedOptimizerStep)
            throw new InvalidOperationException($"ATTN_OPTIMIZER_STEP_UNEXPECTED: {portable.Step}");

        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var randomState = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json"))
            ?? throw new InvalidOperationException("ATTN_RANDOM_STATE_UNREADABLE");
        model.RestoreRandomState(randomState, new LlmModelRandomStateIdentity(topologySha, loraSha));

        // The order of the parameters is fixed once and is used as the ordinal number.
        var allParameters = model.Parameters().ToArray();
        var ordinalOf = new Dictionary<Parameter, int>(ReferenceEqualityComparer.Instance as IEqualityComparer<Parameter>
                                                       ?? EqualityComparer<Parameter>.Default);
        for (var index = 0; index < allParameters.Length; index++) ordinalOf[allParameters[index]] = index;
        var trainable = allParameters.Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = allParameters.Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("Missing actual trainable/frozen state.");

        // The initial state: a bitwise record of each array and a snapshot of the optimizer.
        var parametersInitial = DescribeParameters(allParameters, ordinalOf);
        var optimizerInitial = DescribeOptimizer(optimizer.CaptureState(), ordinalOf);
        var trainableBeforeSha = ParametersHash(trainable);
        var frozenBeforeSha = ParametersHash(frozen);

        var trainer = new Trainer(new TrainingConfig { BatchSize = 1, SeqLen = 64,
            WarmupSteps = 0, TotalSteps = 404, MaxLr = 1e-3f, MinLr = 1e-3f,
            GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f });
        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();

        using var process = Process.GetCurrentProcess();

        // The readings before the training. The factor is off in both arms, as the card assigns.
        TensorOps.ExperimentAttentionTransposeOffsets = false;
        var before = Readout(model, process);

        // The factor is switched on immediately before the measured training and is kept
        // until the readings after the training, as the card assigns.
        TensorOps.ExperimentAttentionTransposeOffsets = arm == "B";

        // The counters of reachability are reset outside the measurement, before the four steps.
        TensorOps.ExperimentEligibleCalls = 0;
        TensorOps.ExperimentEligibleElements = 0;
        var losses = new float[4];
        process.Refresh();
        var cpu0 = process.TotalProcessorTime;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var watch = new Stopwatch();
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        for (int step = 0; step < 4; step++)
            losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[step % 2], weight: 1f);
        watch.Stop();
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - alloc0;
        process.Refresh();
        var trainCpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
        var trainGc = new[] { GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2 };
        var trainEligibleCalls = TensorOps.ExperimentEligibleCalls;
        var trainEligibleElements = TensorOps.ExperimentEligibleElements;

        // The peak of the working set is taken before the readings after the training and before the serialization.
        var peakWorkingSet = process.PeakWorkingSet64;

        // The final state: the same bitwise records and a snapshot of the optimizer outside the training.
        var parametersFinal = DescribeParameters(allParameters, ordinalOf);
        var optimizerFinalState = optimizer.CaptureState();
        var optimizerFinal = DescribeOptimizer(optimizerFinalState, ordinalOf);
        var trainableAfterSha = ParametersHash(trainable);
        var frozenAfterSha = ParametersHash(frozen);

        // The readings after the training: the value of the factor is kept from the moment of the training.
        var after = Readout(model, process);

        var readout = new
        {
            id = ExperimentId, core_commit = CoreCommit, arm,
            // The name of the check profile and the domain topic of the training are deliberately separated.
            profile = args[1], domain = "programming-language-csharp",
            subject = "programming-language-csharp", task = "integer-subtraction-sign",
            student = "XIIGEN-native-1block-SFT-LoRA-64",
            actual_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            actual_update_rule = "native SFT next-token CE -> native backward -> native AdamW",
            shared_start = new
            {
                family = Family, version = "v1", root = SharedRoot,
                bundle_sha256 = bundle.BundleSha256,
                learning_qualified = bundle.LearningQualified,
                imported_optimizer_step = portable.Step,
                topology_sha256 = topologySha, lora_configuration_sha256 = loraSha,
                common_updates_here = 0, common_readouts_here = 0
            },
            dpo_steps = 0, actual_optimizer_steps = optimizerFinalState.Step - SharedOptimizerStep,
            optimizer_steps_total = optimizerFinalState.Step, external_teacher_calls = 0,
            transformer_layers = cfg.NumLayers, trainable_adapter_layers = 2,
            trainable_parameter_arrays = trainable.Length, frozen_parameter_arrays = frozen.Length,
            native_learner_instances = 1, logical_unit_flow_scope = "not used",
            model_config = cfg, base_seed = 62001UL, lora_seed = 62002UL, lora_stream = Stream,
            byte_tokenizer = "UTF-8 byte IDs 0..255 via Encoding.UTF8; no BPE Train/Encode; no EOS",
            train = Train.Select(x => new { id = x.Id, prompt = x.Prompt, answer = x.Answer }),
            exam = Exam.Select(x => new { id = x.Id, prompt = x.Prompt, answer = x.Answer }),
            train_order = new[] { "T1", "T2", "T1", "T2" }, full_sequence_sft = true,
            before, after,
            training_losses = losses,
            training_losses_meaning = "online loss of each training call, computed before its own update",
            actual_parameter_write = trainableBeforeSha != trainableAfterSha,
            frozen_state_unchanged = frozenBeforeSha == frozenAfterSha,
            trainable_before_sha256 = trainableBeforeSha, trainable_after_sha256 = trainableAfterSha,
            frozen_before_sha256 = frozenBeforeSha, frozen_after_sha256 = frozenAfterSha,
            parameters_initial = parametersInitial, parameters_final = parametersFinal,
            optimizer_initial = optimizerInitial, optimizer_final = optimizerFinal,
            train_cost = new
            {
                allocated_bytes = trainAllocated,
                elapsed_ms = watch.Elapsed.TotalMilliseconds,
                elapsed_ticks = watch.ElapsedTicks,
                stopwatch_frequency = Stopwatch.Frequency,
                process_cpu_ms = trainCpuMs,
                gc_collections = trainGc,
                eligible_transpose_calls = trainEligibleCalls,
                eligible_transpose_elements = trainEligibleElements
            },
            process_peak_working_set_bytes = peakWorkingSet,
            mechanism = new
            {
                attention_transpose_offsets_enabled = arm == "B",
                factor_value_kept_through_after_readout = true,
                counters_meaning = "eligible = rank-4 transpose of axes 1 and 2; identical code in both arms"
            },
            limitations = new[]
            {
                "Короткий учебный зонд на двух строках; это не заявление об освоении арифметики",
                "Один процесс на плечо и фиксированный порядок A -> B; время и процессорное время шумные",
                "Изменена только адресация перестановки; порядок копирования элементов сохранён",
                "Ответ здесь ровно один байт, поэтому argmax задаёт весь ответ только для этого набора"
            }
        };

        JsonSerializer.Serialize(output, readout, JsonOptions);
        return 0;
    }

    // One diagnostic point: exactly four passes without training
    // are performed inside the window, the metrics are computed already after the window is closed by the same tensors.
    private static object Readout(LlmModel model, Process process)
    {
        TensorOps.ExperimentEligibleCalls = 0;
        TensorOps.ExperimentEligibleElements = 0;
        var rows = Train.Concat(Exam).ToArray();
        var tensors = new Tensor[rows.Length];
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (var index = 0; index < rows.Length; index++)
            tensors[index] = Forward(model, rows[index].Prompt);
        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocBefore;
        var eligibleCalls = TensorOps.ExperimentEligibleCalls;
        var eligibleElements = TensorOps.ExperimentEligibleElements;

        // Outside the measurement window: parsing the already received tensors into metrics and bits.
        var described = new object[rows.Length];
        for (var index = 0; index < rows.Length; index++)
            described[index] = Describe(rows[index], tensors[index], model.Config.VocabSize);

        return new
        {
            readout_cost = new
            {
                allocated_bytes = allocated,
                elapsed_ms = watch.Elapsed.TotalMilliseconds,
                forward_calls = rows.Length,
                eligible_transpose_calls = eligibleCalls,
                eligible_transpose_elements = eligibleElements,
                note = "окно охватывает только проходы; метрики и биты считаны после его закрытия"
            },
            train_panel = described.Take(Train.Length).ToArray(),
            exam_panel = described.Skip(Train.Length).ToArray()
        };
    }

    // One pass without training over an already set prompt row.
    private static Tensor Forward(LlmModel model, string prompt)
    {
        var ids = Bytes(prompt);
        var tensor = new Tensor(ids.Select(value => (float)value).ToArray(), new TensorShape(1, ids.Length));
        return model.Forward(tensor, training: false);
    }

    // The parsing of one pass: the prediction, the exactness, the loss, the rank and the bits of the logits.
    private static object Describe((string Id, string Prompt, string Answer) row, Tensor logits, int vocabSize)
    {
        var promptLength = Bytes(row.Prompt).Length;
        var offset = (promptLength - 1) * vocabSize;
        var last = new float[vocabSize];
        Array.Copy(logits.Data, offset, last, 0, vocabSize);

        var target = Bytes(row.Answer)[0];
        var best = 0;
        for (var index = 1; index < vocabSize; index++)
            if (last[index] > last[best]) best = index;

        double max = last[0];
        for (var index = 1; index < vocabSize; index++) if (last[index] > max) max = last[index];
        double sum = 0;
        for (var index = 0; index < vocabSize; index++) sum += Math.Exp(last[index] - max);
        var targetLogit = last[target];
        var nll = max + Math.Log(sum) - targetLogit;

        var strictlyGreater = 0;
        var equalWithSmallerId = 0;
        for (var index = 0; index < vocabSize; index++)
        {
            if (last[index] > targetLogit) strictlyGreater++;
            else if (last[index] == targetLogit && index < target) equalWithSmallerId++;
        }

        return new
        {
            id = row.Id, prompt = row.Prompt, gold_token_id = target, predicted_token_id = best,
            exact = best == target, target_nll = nll,
            target_rank = 1 + strictlyGreater + equalWithSmallerId,
            strictly_greater_count = strictlyGreater, equal_with_smaller_id_count = equalWithSmallerId,
            logits_shape = logits.Shape.Dimensions, last_logits = last,
            last_logits_bits_base64 = BitsBase64(last)
        };
    }

    private sealed record SharedBundle(string BundleSha256, bool LearningQualified);

    // The consumer reads only the ready set of the family. Its absence or incompleteness is
    // a specific refusal without training; a preparation of its own is forbidden in this mode.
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

        return new SharedBundle(Sha(bytes), true);
    }

    // The bindings of the optimizer state are built only by the actually attached
    // adapters q_proj and v_proj, by the reference identity of their parameters.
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
            throw new InvalidOperationException("ATTN_ADAPTER_BINDINGS_EMPTY");
        return bindings;
    }

    // ── The one-time preparation of the family's common trained start ──────────────────
    //
    // The preparation goes by the original branch A of this same card and is paid for separately:
    // 400 updates, 400 training passes forward and back, four common readings.

    private static int PrepareShared(string sharedRootArgument, string ownerNonce)
    {
        var sharedRoot = Path.GetFullPath(sharedRootArgument).Replace('\\', '/').TrimEnd('/');
        if (sharedRoot != SharedRoot)
            throw new ArgumentException($"ATTN_SHARED_ROOT_NOT_ASSIGNED: expected {SharedRoot}");
        if (File.Exists($"{sharedRoot}/bundle.json"))
        {
            Console.WriteLine("SHARED_START_ALREADY_COMPLETE: reuse, not repeat");
            return 0;
        }

        // The claim to the root of the family is created by the owner; the preparation only compares the mark
        // and does not create a second root claim.
        var ownerClaimPath = $"{sharedRoot}/execution.claim";
        if (!File.Exists(ownerClaimPath))
            throw new InvalidOperationException("ATTN_SHARED_OWNER_CLAIM_MISSING");
        using (var ownerClaim = JsonDocument.Parse(File.ReadAllBytes(ownerClaimPath)))
        {
            if (ownerClaim.RootElement.GetProperty("nonce").GetString() != ownerNonce)
                throw new InvalidOperationException("ATTN_SHARED_OWNER_NONCE_MISMATCH");
        }

        using (var claim = new FileStream($"{sharedRoot}/study.claim",
                   FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var text = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
            {
                family = Family, version = "v1", producerHost = Host,
                producerCard = ExperimentId, ownerNonce, pid = Environment.ProcessId,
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

        // The preparation goes by the original branch A: the direct computation of the address is off.
        TensorOps.ExperimentAttentionTransposeOffsets = false;

        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var bindings = AdapterBindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var trainer = new Trainer(new TrainingConfig { BatchSize = 1, SeqLen = 64,
            WarmupSteps = 0, TotalSteps = 404, MaxLr = 1e-3f, MinLr = 1e-3f,
            GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f });

        // Two common readings before the training and two after: four in all, as assigned.
        var w0 = CommonPanel(model, cfg.VocabSize);

        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();
        var losses = new List<float>(400);
        var watch = Stopwatch.StartNew();
        process.Refresh();
        var cpu0 = process.TotalProcessorTime;
        for (var cycle = 0; cycle < 200; cycle++)
        {
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[0], weight: 1f));
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[1], weight: 1f));
        }
        watch.Stop();
        process.Refresh();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;

        var s0 = CommonPanel(model, cfg.VocabSize);
        var completedUpdates = losses.Count;

        // The qualification: at least one pinned row moved from wrong to right.
        var acquired = new List<string>();
        for (var index = 0; index < Train.Length; index++)
        {
            if (!Exact(w0[index]) && Exact(s0[index])) acquired.Add(Train[index].Id);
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
            family = Family, version = "v1",
            producerCard = ExperimentId, producerHost = Host,
            branch = "original A semantics; attention transpose offsets disabled",
            completed_updates = completedUpdates,
            plannedUpdates = 400,
            commonReadoutForwards = 4,
            backwardCalls = completedUpdates,
            generateCalls = 0,
            learning_qualified = qualified,
            acquired_ids = acquired.ToArray(),
            failure_reason = qualified ? null
                : "PREPARATION_COMPLETED_LEARNING_UNQUALIFIED: ни одна закреплённая строка не перешла из неверной в верную",
            exact_by_id_W0 = Train.Select((row, index) => new
                { id = row.Id, row.Prompt, exact = Exact(w0[index]) }).ToArray(),
            exact_by_id_S0 = Train.Select((row, index) => new
                { id = row.Id, row.Prompt, exact = Exact(s0[index]) }).ToArray(),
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

        // The check of what was written: a typed check of the artifact by the declared
        // scheme of the adapters, a fresh load into a new model and a comparison of the weights.
        using (var check = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            check.Position = 0;
            var validated = LlmModel.ValidateFullCheckpointArtifact(check, cfg,
                new FullCheckpointLoraTopology(4, new[] { "q_proj", "v_proj" }));
            if (!validated.IsSuccess || validated.Value != true)
                throw new InvalidOperationException($"ATTN_WEIGHTS_VALIDATION_FAILED: {validated.ErrorCode}");
        }

        LlmModel fresh;
        using (Initializers.UseDeterministicSeed(62001UL)) fresh = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(fresh,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, Stream);
        using (var load = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            load.Position = 0;
            fresh.LoadCheckpoint(load);
        }
        if (ParametersHash(fresh.Parameters()) != ParametersHash(model.Parameters()))
            throw new InvalidOperationException("ATTN_FRESH_LOAD_WEIGHTS_MISMATCH");

        // The reverse reading of the optimizer state: the same keys, moments and step number.
        var freshBindings = AdapterBindings(fresh);
        var reread = AdamWPortableState.FromBytes(File.ReadAllBytes($"{sharedRoot}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("ATTN_OPTIMIZER_READBACK_UNREADABLE");
        var freshOptimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        if (!freshOptimizer.TryImportPortableState(freshBindings, reread))
            throw new InvalidOperationException("ATTN_OPTIMIZER_READBACK_REFUSED");
        if (OptimizerHash(freshOptimizer.CaptureState()) != OptimizerHash(optimizer.CaptureState()))
            throw new InvalidOperationException("ATTN_OPTIMIZER_READBACK_MISMATCH");

        // The reverse reading of the random number generator state with the same identity.
        var rngBytes = File.ReadAllBytes($"{sharedRoot}/S0.rng.json");
        var rngReread = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngBytes)
            ?? throw new InvalidOperationException("ATTN_RANDOM_STATE_READBACK_UNREADABLE");
        fresh.RestoreRandomState(rngReread, new LlmModelRandomStateIdentity(topologySha, loraSha));
        var recaptured = fresh.CaptureRandomState(topologySha, loraSha, completedUpdates);
        if (JsonSerializer.Serialize(recaptured, JsonOptions) != JsonSerializer.Serialize(capturedRandomState, JsonOptions))
            throw new InvalidOperationException("ATTN_RANDOM_STATE_READBACK_MISMATCH");

        // The descriptive files of the set: the data, their material, the numeric configuration,
        // the byte codec, the provenance and the sources.
        var sourceText = string.Concat(Train.Select(row => JsonSerializer.Serialize(new
        {
            id = row.Id, prompt = row.Prompt, answer = row.Answer
        }) + "\n"));
        File.WriteAllBytes($"{sharedRoot}/data.source.jsonl", new UTF8Encoding(false).GetBytes(sourceText));

        WriteNew($"{sharedRoot}/data.material.json", new
        {
            order = new[] { "T1", "T2" },
            cycles = 200, weightPerRow = 1,
            rows = Train.Select(row => new
            {
                id = row.Id, prompt = row.Prompt, answer = row.Answer,
                rawUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Prompt + row.Answer)),
                tokenIds = Bytes(row.Prompt + row.Answer),
                promptLength = Bytes(row.Prompt).Length,
                totalLength = Bytes(row.Prompt + row.Answer).Length,
                answerTokenId = Bytes(row.Answer)[0]
            }).ToArray(),
            sourceCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/ATTN-TRANSPOSE-STRIDES-01.md",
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
            pin = CoreCommit,
            producerHostManifest = $"{Host}/source-copy-manifest.json",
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
            family_id = Family,
            version = "v1",
            status = "COMPLETE",
            learning_qualified = true,
            optimizerStep = exported.Step,
            qualificationUnit = "at least one pinned whole TRAIN response exact=false before training and exact=true after training",
            acquired_ids = acquired.ToArray(),
            sourceOrigin = new
            {
                pin = CoreCommit,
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

    // The common panel of the preparation: two passes over the training rows without training.
    private static object[] CommonPanel(LlmModel model, int vocabSize)
    {
        var tensors = Train.Select(row => Forward(model, row.Prompt)).ToArray();
        return Train.Select((row, index) => Describe(row, tensors[index], vocabSize)).ToArray();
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

    // Reading the exact match field from the record of the panel without a repeated pass of the model.
    private static bool Exact(object row) =>
        (bool)row.GetType().GetProperty("exact")!.GetValue(row)!;

    // The bitwise record of an array of values: exactly the same four bytes per number.
    private static byte[] RawBytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static string BitsBase64(float[] values) => Convert.ToBase64String(RawBytes(values));

    // The full description of all the parameters: the ordinal number, the shape and the exact bits.
    private static object[] DescribeParameters(Parameter[] parameters, Dictionary<Parameter, int> ordinalOf)
    {
        return parameters.Select(parameter =>
        {
            var raw = RawBytes(parameter.Value.Data);
            return (object)new
            {
                ordinal = ordinalOf[parameter],
                trainable = parameter.Value.RequiresGrad,
                shape = parameter.Value.Shape.Dimensions,
                element_count = parameter.Value.Data.Length,
                sha256 = Sha(raw),
                bits_base64 = Convert.ToBase64String(raw)
            };
        }).ToArray();
    }

    // The full description of the optimizer state: the step number and both moments by parameters.
    private static object DescribeOptimizer(AdamWStateSnapshot snapshot, Dictionary<Parameter, int> ordinalOf)
    {
        return new
        {
            step = snapshot.Step,
            entry_count = snapshot.Entries.Count,
            entries = snapshot.Entries.Select(entry => new
            {
                parameter_ordinal = ordinalOf.TryGetValue(entry.Parameter, out var ordinal) ? ordinal : -1,
                element_count = entry.FirstMoment.Length,
                first_moment_sha256 = Sha(RawBytes(entry.FirstMoment)),
                second_moment_sha256 = Sha(RawBytes(entry.SecondMoment)),
                first_moment_bits_base64 = BitsBase64(entry.FirstMoment),
                second_moment_bits_base64 = BitsBase64(entry.SecondMoment)
            }).ToArray()
        };
    }

    // The fingerprint of a set of parameters: the shape and all the values in the declared order.
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);
            foreach (float value in parameter.Value.Data) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of the optimizer state: the step number and both moments of each binding.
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
