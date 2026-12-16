// The host of experiment SILU-SIGMOID-REUSE-01 (number 46 in the execution index).
//
// One process performs two phases. The first phase is a separately paid producer
// of the common trained start of the family h64-silu: 400 real training steps by the original
// semantics of arm A, eight common readings and the publication of an immutable set. The second
// phase is the consumer: both arms are restored from the same bytes, make
// four real training steps each and take readings before and after.
//
// The only factor is keeping the SiLU denominator between the forward and the backward pass.
// It is switched on only for the four measured updates of arm B and is off everywhere else.

using System.Diagnostics;
using System.Globalization;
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
    // The immutable addresses and identifiers assigned by the card.
    private const string ExperimentId = "SILU-SIGMOID-REUSE-01";
    private const string RunId = "SILU01-R1";
    private const string CoreCommit = "fb9175cc752d41e1cb525e0609b7c96140940217";
    private const string SourceTreeSha = "e448640bd1f2fe2c65adcc0b5ffcb02e7f5539e6";
    private const string Stream = "frozen-transpose-probe-v1";
    private const string Host = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1";
    private const string S0Root = Host + "/s0/" + RunId;
    private const string ResultRoot = Host + "/results/" + RunId;
    private const string TopologyLiteral = "SILU01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "SILU01|alpha8|dropout0|seed62002|frozen-transpose-probe-v1";

    // The finite limits of the budget and the emergency time wall of the card.
    private const int PreparationUpdates = 400;
    private const int ArmUpdates = 4;
    private const int SharedOptimizerStep = 400;
    private const double NativePhaseWallSeconds = 300.0;

    // The fixed data set of the card. The minus in the identifiers is written as an ordinary
    // hyphen; in the card the same rows are denoted T− and E−.
    private static readonly (string Id, string Prompt, string Answer)[] Train =
        [("T+", "C# result sign: 9-4 =", "+"), ("T-", "C# result sign: 4-9 =", "-")];
    private static readonly (string Id, string Prompt, string Answer)[] Exam =
        [("E+", "C# result sign: 8-3 =", "+"), ("E-", "C# result sign: 3-8 =", "-")];

    // The reading panel: both training rows and both examination rows, always in this order.
    private static readonly (string Id, string Prompt, string Answer)[] Panel =
        [.. Train, .. Exam];

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static int Main(string[] args)
    {
        // The assigned command has no arguments; any argument means a foreign launch.
        if (args.Length != 0)
        {
            Console.Error.WriteLine("SILU_UNEXPECTED_ARGUMENTS: назначенная команда запускается без аргументов");
            return 64;
        }

        try
        {
            return Run();
        }
        catch (Exception exception)
        {
            // Any unhandled error stays visible and is not passed off as training.
            Console.Error.WriteLine($"SILU_UNHANDLED: {exception.GetType().Name}: {exception.Message}");
            Console.Error.WriteLine(exception.StackTrace);
            return 70;
        }
    }

    private static int Run()
    {
        var startedUtc = DateTimeOffset.UtcNow;

        // ── Early protection: the owner, then the claim on the native input ──────────────────
        // The check of the owner goes before the model is created and before any reading of the weights.
        var ownerNonce = Environment.GetEnvironmentVariable("SILU01_OWNER_NONCE");
        var executionClaimPath = $"{Host}/execution-{RunId}.claim";
        if (!File.Exists(executionClaimPath))
        {
            Console.Error.WriteLine($"SILU_LAUNCHER_CLAIM_MISSING: {executionClaimPath}");
            return 65;
        }

        using var executionClaimDocument = JsonDocument.Parse(File.ReadAllBytes(executionClaimPath));
        var executionClaim = executionClaimDocument.RootElement;
        var claimNonce = executionClaim.GetProperty("ownerNonce").GetString();
        if (string.IsNullOrEmpty(ownerNonce) || !string.Equals(ownerNonce, claimNonce, StringComparison.Ordinal))
        {
            Console.Error.WriteLine("SILU_OWNER_NONCE_MISMATCH: прямой повторный запуск программы не использует чужую заявку");
            return 65;
        }

        // The identification of the launching process: it must be alive and have the same start time.
        var launcherPid = executionClaim.GetProperty("launcherPid").GetInt32();
        var launcherStartUtc = executionClaim.GetProperty("launcherStartUtc").GetDateTimeOffset();
        string launcherIdentity;
        try
        {
            using var launcher = Process.GetProcessById(launcherPid);
            var actualStart = new DateTimeOffset(launcher.StartTime.ToUniversalTime(), TimeSpan.Zero);
            var drift = Math.Abs((actualStart - launcherStartUtc).TotalSeconds);
            if (drift > 1.5)
            {
                Console.Error.WriteLine($"SILU_LAUNCHER_IDENTITY_MISMATCH: расхождение времени старта {drift:F3} с");
                return 65;
            }

            launcherIdentity = $"pid={launcherPid};start={actualStart:O};drift_seconds={drift:F3}";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            Console.Error.WriteLine($"SILU_LAUNCHER_NOT_ALIVE: {exception.GetType().Name}: {exception.Message}");
            return 65;
        }

        // Existing results or claims forbid a repeat even before the model.
        var studyClaimPath = $"{Host}/study-{RunId}.claim";
        var guard = InspectExistingState(studyClaimPath);
        if (guard is not null)
        {
            Console.Error.WriteLine($"EXISTS_OR_UNKNOWN: {guard}");
            return 66;
        }

        // The one-time claim of the native input. It is created before the model is built and loaded.
        using (var studyClaim = new FileStream(studyClaimPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var payload = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
            {
                experimentId = ExperimentId,
                runId = RunId,
                pid = Environment.ProcessId,
                startedUtc = startedUtc.ToString("O"),
                launcherIdentity,
                noRetry = true
            }));
            studyClaim.Write(payload);
            studyClaim.Flush(flushToDisk: true);
        }

        Directory.CreateDirectory(S0Root);
        Directory.CreateDirectory(ResultRoot);

        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);

        // ── Phase 1: the separately paid producer of the common start ────────────────
        object preparationSummary;
        var producerUpdatesHere = 0;
        if (File.Exists($"{SharedRoot}/bundle.json"))
        {
            // A ready checked set is reused and not produced again.
            preparationSummary = new { performed_here = false, reason = "SHARED_START_ALREADY_COMPLETE" };
            Console.WriteLine("SHARED_START_ALREADY_COMPLETE: повторная подготовка не выполняется");
        }
        else
        {
            var prepared = PrepareSharedStart(topologySha, loraSha);
            if (prepared is null)
                return 8;
            preparationSummary = prepared;
            producerUpdatesHere = PreparationUpdates;
        }

        // ── Phase 2: the consumer, two arms from the same bytes ────────────────
        var bundle = RequireCompleteBundle();

        var consumerWatch = Stopwatch.StartNew();
        var armA = RunArm("A", reuseDenominator: false, topologySha, loraSha);
        var armB = RunArm("B", reuseDenominator: true, topologySha, loraSha);
        consumerWatch.Stop();

        // The comparison of the bitwise match of the training of the two arms without new model calls.
        var parity = new
        {
            losses = CompareFloats(armA.Losses, armB.Losses),
            named_weights_after_updates = CompareNamedWeights(armA.NamedWeightsAfter, armB.NamedWeightsAfter),
            portable_optimizer_bytes = new
            {
                equal = armA.PortableOptimizerBytes.AsSpan().SequenceEqual(armB.PortableOptimizerBytes),
                a_bytes = armA.PortableOptimizerBytes.Length,
                b_bytes = armB.PortableOptimizerBytes.Length,
                a_sha256 = Sha(armA.PortableOptimizerBytes),
                b_sha256 = Sha(armB.PortableOptimizerBytes)
            },
            logits_before = CompareFloats(Flatten(armA.Before), Flatten(armB.Before)),
            logits_after = CompareFloats(Flatten(armA.After), Flatten(armB.After))
        };

        var consumerWallExceeded = consumerWatch.Elapsed.TotalSeconds > NativePhaseWallSeconds;

        // ── Saving the raw readings, the rows, the cost and the state ───────────────
        WriteNew($"{ResultRoot}/raw.json", new
        {
            id = ExperimentId,
            run_id = RunId,
            core_commit = CoreCommit,
            source_tree_sha = SourceTreeSha,
            started_utc = startedUtc,
            completed_utc = DateTimeOffset.UtcNow,
            actual_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            actual_update_rule = "native SFT next-token CE -> native backward -> native AdamW",
            factor = new
            {
                file = "src/00.TensorCore/Core/TensorOps.cs",
                method = "Silu(Tensor, CancellationToken)",
                switch_name = "TensorOps.ExperimentReuseSiluDenominator",
                description = "сохранённый знаменатель 1f + MathF.Exp(-x) читается обратным проходом",
                enabled_only_in = "четыре измеряемых обновления плеча B"
            },
            shared_start = new
            {
                family = "h64-silu",
                version = "v1",
                root = SharedRoot,
                bundle_sha256 = bundle.BundleSha256,
                learning_qualified = bundle.LearningQualified,
                acquired_ids = bundle.AcquiredIds,
                optimizer_step = bundle.OptimizerStep,
                topology_sha256 = topologySha,
                lora_configuration_sha256 = loraSha,
                common_updates_here = 0,
                common_readouts_here = 0
            },
            preparation = preparationSummary,
            arms = new[] { armA.ToPayload(), armB.ToPayload() },
            parity,
            consumer_wall_seconds = consumerWatch.Elapsed.TotalSeconds,
            consumer_wall_cap_seconds = NativePhaseWallSeconds,
            consumer_wall_cap_exceeded = consumerWallExceeded,
            dpo_steps = 0,
            external_teacher_calls = 0,
            quality_model_calls = 0,
            generated_dpo_pairs = 0,
            limitations = new[]
            {
                "Короткий учебный зонд на двух учебных строках; это не заявление об усвоении правила знака",
                "Один прогон каждого плеча; время по часам и процессорное время шумные",
                "Порядок плеч закреплён A то B, поэтому пик рабочего набора процесса накопителен",
                "Показания до и после идут с выключенным фактором и массив знаменателя не создают"
            }
        });

        WritePerRowCsv(armA, armB, preparationSummary);
        WriteCostsCsv(armA, armB, preparationSummary, consumerWatch.Elapsed.TotalSeconds);

        // The final three statuses are recorded separately and without embellishment.
        var learningValid = bundle.LearningQualified
                            && armA.TrainableChanged
                            && armB.TrainableChanged
                            && armA.FrozenUnchanged
                            && armB.FrozenUnchanged
                            && armA.Losses.All(float.IsFinite)
                            && armB.Losses.All(float.IsFinite)
                            && armA.OptimizerStepAfter == SharedOptimizerStep + ArmUpdates
                            && armB.OptimizerStepAfter == SharedOptimizerStep + ArmUpdates;

        var elapsedImproved = armB.TrainElapsedMs < armA.TrainElapsedMs;
        var allocationsImproved = armB.TotalAllocatedDelta < armA.TotalAllocatedDelta;
        var anyUsefulImprovement = elapsedImproved || allocationsImproved;

        var terminalStatus = !learningValid
            ? "LEARNING_COMPARISON_INVALID"
            : consumerWallExceeded
                ? "BUDGET_EXHAUSTED"
                : anyUsefulImprovement
                    ? "MEASURED_SUCCESS_BY_METRIC"
                    : "MEASURED_NO_IMPROVEMENT";

        WriteNew($"{ResultRoot}/status.json", new
        {
            id = ExperimentId,
            run_id = RunId,
            execution_status = "COMPLETED",
            learning_validity = learningValid ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            hypothesis_status = !learningValid
                ? "OPEN"
                : anyUsefulImprovement
                    ? "SUPPORTED_FOR_NAMED_METRIC"
                    : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            terminal_status = terminalStatus,
            named_unit = "native H64 SFT student: LlmModel + q/v LoRA rank4, обучается Trainer.TrainSupervisedNextTokenStep",
            counts = new
            {
                producer_native_updates = producerUpdatesHere,
                producer_scoring_forwards = producerUpdatesHere > 0 ? 8 : 0,
                arm_native_updates_each = ArmUpdates,
                arm_backward_calls_each = ArmUpdates,
                consumer_scoring_forwards = 16,
                teacher_calls = 0,
                generate_calls = 0
            },
            improvement = new
            {
                train_elapsed_ms_a = armA.TrainElapsedMs,
                train_elapsed_ms_b = armB.TrainElapsedMs,
                elapsed_improved = elapsedImproved,
                total_allocated_bytes_a = armA.TotalAllocatedDelta,
                total_allocated_bytes_b = armB.TotalAllocatedDelta,
                allocations_improved = allocationsImproved
            },
            bitwise_training_equal = parity.losses.Equal
                                     && parity.named_weights_after_updates.Equal
                                     && parity.portable_optimizer_bytes.equal
                                     && parity.logits_after.Equal,
            completed_utc = DateTimeOffset.UtcNow
        });

        Console.WriteLine($"SILU01_DONE terminal={terminalStatus} elapsedA={armA.TrainElapsedMs:F3} elapsedB={armB.TrainElapsedMs:F3}");
        return 0;
    }

    // ── The early check of existing results ────────────────────────────────────
    //
    // Any claim, a partial common set or a ready results root forbid
    // a repeat before the model is built. A ready checked common set is an input and not
    // an old result of this launch, so it is permitted.
    private static string? InspectExistingState(string studyClaimPath)
    {
        if (File.Exists(studyClaimPath))
            return $"уже существует заявка нативного входа {studyClaimPath}";

        if (Directory.Exists(ResultRoot) && Directory.EnumerateFileSystemEntries(ResultRoot).Any())
            return $"корень результатов {ResultRoot} не пуст";

        if (Directory.Exists(S0Root) && Directory.EnumerateFileSystemEntries(S0Root).Any())
            return $"корень сохранённого старта {S0Root} не пуст";

        if (Directory.Exists(SharedRoot)
            && Directory.EnumerateFileSystemEntries(SharedRoot).Any()
            && !File.Exists($"{SharedRoot}/bundle.json"))
        {
            return $"общий набор {SharedRoot} частичный: есть файлы, но нет bundle.json";
        }

        return null;
    }

    // ── Phase 1: the producer of the common trained start ─────────────────────────────
    private static object? PrepareSharedStart(string topologySha, string loraSha)
    {
        Directory.CreateDirectory(SharedRoot);

        // The claim of the family owner is created before the native preparation.
        using (var claim = new FileStream($"{SharedRoot}/preparation.claim",
                   FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var payload = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(new
            {
                family = "h64-silu",
                version = "v1",
                producerHost = Host,
                producerCard = ExperimentId,
                pid = Environment.ProcessId,
                startedUtc = DateTimeOffset.UtcNow.ToString("O"),
                noRetry = true
            }));
            claim.Write(payload);
            claim.Flush(flushToDisk: true);
        }

        using var process = Process.GetCurrentProcess();
        var startedUtc = DateTimeOffset.UtcNow;

        var cfg = Config();
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model, Lora(), 62002UL, Stream);

        // The preparation goes by the original semantics of arm A: the factor is off.
        TensorOps.ExperimentReuseSiluDenominator = false;

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length != 4 || frozen.Length != 12)
            throw new InvalidOperationException($"SILU_TOPOLOGY_UNEXPECTED: trainable={trainable.Length} frozen={frozen.Length}");

        var bindings = Bindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = 64,
            WarmupSteps = 0,
            TotalSteps = PreparationUpdates,
            MaxLr = 1e-3f,
            MinLr = 1e-3f,
            GradClipNorm = 1f,
            GradAccumSteps = 1,
            WeightDecay = 0f
        });

        // Four common readings before training: both training and both examination rows.
        var w0 = Observe(model, Panel);
        var trainableBefore = ParametersHash(trainable);

        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();
        var losses = new List<float>(PreparationUpdates);
        var watch = Stopwatch.StartNew();
        var cpu0 = process.TotalProcessorTime;
        var wallExceeded = false;
        for (var cycle = 0; cycle < PreparationUpdates / 2; cycle++)
        {
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[0], weight: 1f));
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[1], weight: 1f));
            if (watch.Elapsed.TotalSeconds > NativePhaseWallSeconds)
            {
                // The emergency time wall: the expense is kept as it is, the budget is not extended.
                wallExceeded = true;
                break;
            }
        }

        watch.Stop();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;

        // Four common readings after training: together with the first ones this makes eight.
        var s0 = Observe(model, Panel);
        var completedUpdates = losses.Count;
        var trainableAfter = ParametersHash(trainable);

        // Qualification: at least one training row moved from wrong to right,
        // there is at least one right training answer after training, the weights changed.
        var acquired = Train
            .Select((row, index) => (row.Id, Before: w0[index].Exact, After: s0[index].Exact))
            .Where(x => !x.Before && x.After)
            .Select(x => x.Id)
            .ToArray();
        var correctAfter = Train.Where((_, index) => s0[index].Exact).Select(x => x.Id).ToArray();
        var exported = optimizer.ExportPortableState(bindings);
        var qualified = acquired.Length > 0
                        && correctAfter.Length > 0
                        && trainableBefore != trainableAfter
                        && losses.All(float.IsFinite)
                        && exported.Step == PreparationUpdates
                        && completedUpdates == PreparationUpdates;

        // The independent write of the states: a refusal of one write does not cancel the others.
        var weightsPath = $"{S0Root}/S0.weights.bin";
        using (var stream = new FileStream(weightsPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        {
            model.SaveCheckpointToStream(stream);
            stream.Flush(flushToDisk: true);
        }

        var optimizerBytes = exported.ToBytes();
        using (var stream = new FileStream($"{S0Root}/S0.optimizer.bin", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(optimizerBytes);
            stream.Flush(flushToDisk: true);
        }

        var capturedRandomState = model.CaptureRandomState(topologySha, loraSha, completedUpdates);
        var rngBytes = JsonSerializer.SerializeToUtf8Bytes(capturedRandomState, JsonOptions);
        using (var stream = new FileStream($"{S0Root}/S0.rng.json", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(rngBytes);
            stream.Flush(flushToDisk: true);
        }

        var preparationPayload = new
        {
            family = "h64-silu",
            version = "v1",
            producerCard = ExperimentId,
            producerHost = Host,
            branch = "original A semantics; SiLU denominator reuse disabled",
            completed_updates = completedUpdates,
            plannedUpdates = PreparationUpdates,
            commonReadoutForwards = 8,
            backwardCalls = completedUpdates,
            generateCalls = 0,
            wall_cap_seconds = NativePhaseWallSeconds,
            wall_cap_exceeded = wallExceeded,
            learning_qualified = qualified,
            acquired_ids = acquired,
            correct_train_ids_after = correctAfter,
            failure_reason = qualified
                ? null
                : "PREPARATION_COMPLETED_LEARNING_UNQUALIFIED: условия допуска карточки не выполнены",
            trainable_before_sha256 = trainableBefore,
            trainable_after_sha256 = trainableAfter,
            w0_panel = w0,
            s0_panel = s0,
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
            startedUtc,
            completedUtc = DateTimeOffset.UtcNow,
            limitation = "Узкая квалификация запоминания закреплённой строки, не общий закон знака; "
                         + "один прогон, отложенной выборки нет."
        };
        WriteNew($"{S0Root}/preparation.json", preparationPayload);

        if (!qualified)
        {
            Console.Error.WriteLine("BASELINE_NOT_LEARNED_AT_FIXED_BOUND: плечи A и B не выдаются");
            return null;
        }

        // The check of what was written: a typed check, a fresh load, a read-back
        // of the state of the optimizer and of the random number generator. Without training.
        using (var check = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            check.Position = 0;
            var validated = LlmModel.ValidateFullCheckpointArtifact(check, cfg,
                new FullCheckpointLoraTopology(4, new[] { "q_proj", "v_proj" }));
            if (!validated.IsSuccess || validated.Value != true)
                throw new InvalidOperationException($"SILU_WEIGHTS_VALIDATION_FAILED: {validated.ErrorCode}");
        }

        LlmModel fresh;
        using (Initializers.UseDeterministicSeed(62001UL)) fresh = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(fresh, Lora(), 62002UL, Stream);
        fresh.LoadCheckpoint(weightsPath);
        if (ParametersHash(fresh.Parameters()) != ParametersHash(model.Parameters()))
            throw new InvalidOperationException("SILU_FRESH_LOAD_WEIGHTS_MISMATCH");

        var freshOptimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var reread = AdamWPortableState.FromBytes(File.ReadAllBytes($"{S0Root}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("SILU_OPTIMIZER_READBACK_UNREADABLE");
        if (!freshOptimizer.TryImportPortableState(Bindings(fresh), reread))
            throw new InvalidOperationException("SILU_OPTIMIZER_READBACK_REFUSED");
        if (!freshOptimizer.ExportPortableState(Bindings(fresh)).ToBytes().AsSpan().SequenceEqual(optimizerBytes))
            throw new InvalidOperationException("SILU_OPTIMIZER_READBACK_MISMATCH");

        var rngReread = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes($"{S0Root}/S0.rng.json"))
            ?? throw new InvalidOperationException("SILU_RANDOM_STATE_READBACK_UNREADABLE");
        fresh.RestoreRandomState(rngReread, new LlmModelRandomStateIdentity(topologySha, loraSha));
        if (JsonSerializer.Serialize(fresh.CaptureRandomState(topologySha, loraSha, completedUpdates), JsonOptions)
            != JsonSerializer.Serialize(capturedRandomState, JsonOptions))
        {
            throw new InvalidOperationException("SILU_RANDOM_STATE_READBACK_MISMATCH");
        }

        // The export into the common root of the family: the bytes of the state are carried over without a change.
        File.Copy(weightsPath, $"{SharedRoot}/S0.weights.bin");
        File.Copy($"{S0Root}/S0.optimizer.bin", $"{SharedRoot}/S0.optimizer.bin");
        File.Copy($"{S0Root}/S0.rng.json", $"{SharedRoot}/S0.rng.json");
        File.Copy($"{S0Root}/preparation.json", $"{SharedRoot}/preparation.json");

        var sourceText = string.Concat(Train.Select(row => JsonSerializer.Serialize(new
        {
            id = row.Id,
            prompt = row.Prompt,
            answer = row.Answer
        }) + "\n"));
        File.WriteAllBytes($"{SharedRoot}/data.source.jsonl", new UTF8Encoding(false).GetBytes(sourceText));

        WriteNew($"{SharedRoot}/data.material.json", new
        {
            order = Train.Select(row => row.Id).ToArray(),
            cycles = PreparationUpdates / 2,
            weightPerRow = 1,
            rows = Train.Select(row => new
            {
                id = row.Id,
                prompt = row.Prompt,
                answer = row.Answer,
                rawUtf8Base64 = Convert.ToBase64String(new UTF8Encoding(false).GetBytes(row.Prompt + row.Answer)),
                tokenIds = Bytes(row.Prompt + row.Answer),
                promptLength = Bytes(row.Prompt).Length,
                totalLength = Bytes(row.Prompt + row.Answer).Length,
                answerTokenId = Bytes(row.Answer)[0]
            }).ToArray(),
            examRows = Exam.Select(row => new
            {
                id = row.Id,
                prompt = row.Prompt,
                answer = row.Answer,
                promptLength = Bytes(row.Prompt).Length,
                answerTokenId = Bytes(row.Answer)[0],
                role = "EXAM: не обучается, не выбирает снимок, не является допуском"
            }).ToArray(),
            sourceCard = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/SILU-SIGMOID-REUSE-01.md",
            sourceDigestSha256 = Sha256Text(sourceText),
            idNote = "T- и E- соответствуют строкам T− и E− карточки; минус записан обычным дефисом",
            note = "Байтовый кодек: идентификаторы 0..255 из UTF-8, без начального и конечного маркера, без разделителя."
        });

        WriteNew($"{SharedRoot}/generation.json", new
        {
            model = cfg,
            baseSeed = 62001UL,
            loraSeed = 62002UL,
            stream = Stream,
            lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
            training = new
            {
                batchSize = 1,
                seqLen = 64,
                warmup = 0,
                totalSteps = PreparationUpdates,
                maxLr = 0.001,
                minLr = 0.001,
                gradClipNorm = 1,
                gradAccumSteps = 1,
                weightDecay = 0
            },
            optimizer = new { name = "AdamW", beta1 = 0.9, beta2 = 0.95, weightDecay = 0, eps = 1e-8 },
            updates = PreparationUpdates
        });

        WriteNew($"{SharedRoot}/tokenizer.json", new
        {
            codec = "byte-identity-256",
            description = "Идентификаторы 0..255 равны байтам UTF-8; обучения словаря нет, "
                          + "начальный и конечный маркеры не добавляются, разделитель не используется.",
            vocabSize = 256,
            bos = (string?)null,
            eos = (string?)null,
            separator = (string?)null,
            notBpe = true
        });

        WriteNew($"{SharedRoot}/authority.json", new
        {
            origin = "private SFT-derived start produced by the A branch of this card",
            producerCard = ExperimentId,
            topologySha256 = topologySha,
            loraConfigurationSha256 = loraSha,
            randomStateStreamDomain = Stream,
            namedBindings = exported.Entries.Select(entry => entry.Key).ToArray(),
            baseSeed = 62001UL,
            loraSeed = 62002UL,
            transferableAdmissionOrLease = false,
            note = "Никакой переносимой лицензии, аренды обучения или разрешения на публикацию здесь нет."
        });

        WriteNew($"{SharedRoot}/source-manifest.json", new
        {
            pin = CoreCommit,
            sourceTreeSha = SourceTreeSha,
            producerHostManifest = $"{Host}/source-manifest.tsv",
            nativeFileCount = 36,
            generatedProducer = new
            {
                program = "Program.cs::PrepareSharedStart",
                factorDisabledDuringPreparation = true
            }
        });

        // The set is published last and only after all successful checks.
        var bundleFiles = new[]
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json",
            "generation.json", "tokenizer.json", "data.source.jsonl", "data.material.json",
            "authority.json", "source-manifest.json"
        };
        WriteNew($"{SharedRoot}/bundle.json", new
        {
            family_id = "h64-silu",
            version = "v1",
            status = "COMPLETE",
            learning_qualified = true,
            optimizerStep = exported.Step,
            qualificationUnit = "at least one pinned whole TRAIN response exact=false before training and exact=true after training",
            acquired_ids = acquired,
            sourceOrigin = new { pin = CoreCommit, card = ExperimentId, dataSourceSha256 = Sha256Text(sourceText) },
            files = bundleFiles.Select(name => new
            {
                name,
                sha256 = Sha(File.ReadAllBytes($"{SharedRoot}/{name}")),
                bytes = new FileInfo($"{SharedRoot}/{name}").Length
            }).ToArray(),
            publishedUtc = DateTimeOffset.UtcNow
        });

        Console.WriteLine($"SHARED_START_PREPARED updates={completedUpdates} qualified=true acquired={string.Join(",", acquired)}");

        return new
        {
            performed_here = true,
            completed_updates = completedUpdates,
            scoring_forwards = 8,
            backward_calls = completedUpdates,
            wall_milliseconds = watch.Elapsed.TotalMilliseconds,
            cpu_milliseconds = cpuMs,
            wall_cap_exceeded = wallExceeded,
            learning_qualified = true,
            acquired_ids = acquired,
            correct_train_ids_after = correctAfter,
            optimizer_step = exported.Step,
            w0_panel = w0,
            s0_panel = s0,
            losses_first_ten = losses.Take(10).ToArray(),
            losses_last_ten = losses.Skip(Math.Max(0, losses.Count - 10)).ToArray()
        };
    }

    // ── Phase 2: one arm ─────────────────────────────────────────────────────────
    //
    // The arm creates its own model and its own optimizer, restores the same
    // bytes of the common start, reads the panel, makes four real updates and reads
    // the panel again. The state of one arm never becomes the beginning of the other.
    private static ArmResult RunArm(string arm, bool reuseDenominator, string topologySha, string loraSha)
    {
        var cfg = Config();
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);

        // The adapters are assigned before the weights are loaded: loading does not create the topology.
        LoraApplicator.ApplySeeded(model, Lora(), 62002UL, Stream);
        model.LoadCheckpoint($"{SharedRoot}/S0.weights.bin");

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length != 4 || frozen.Length != 12)
            throw new InvalidOperationException($"SILU_ARM_TOPOLOGY_UNEXPECTED: {arm} trainable={trainable.Length} frozen={frozen.Length}");

        var bindings = Bindings(model);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes($"{SharedRoot}/S0.optimizer.bin"))
            ?? throw new InvalidOperationException($"SILU_ARM_OPTIMIZER_UNREADABLE: {arm}");
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException($"SILU_ARM_OPTIMIZER_IMPORT_REFUSED: {arm}");
        if (portable.Step != SharedOptimizerStep)
            throw new InvalidOperationException($"SILU_ARM_OPTIMIZER_STEP_UNEXPECTED: {arm} {portable.Step}");

        var randomState = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes($"{SharedRoot}/S0.rng.json"))
            ?? throw new InvalidOperationException($"SILU_ARM_RANDOM_STATE_UNREADABLE: {arm}");
        model.RestoreRandomState(randomState, new LlmModelRandomStateIdentity(topologySha, loraSha));

        var namedBefore = NamedWeights(model);
        var trainableBefore = ParametersHash(trainable);
        var frozenBefore = ParametersHash(frozen);

        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = 64,
            WarmupSteps = 0,
            TotalSteps = PreparationUpdates,
            MaxLr = 1e-3f,
            MinLr = 1e-3f,
            GradClipNorm = 1f,
            GradAccumSteps = 1,
            WeightDecay = 0f
        });

        // The reading before training goes with the factor off: the array of the denominator is not created.
        TensorOps.ExperimentReuseSiluDenominator = false;
        ResetMechanismCounters();
        var before = Observe(model, Panel);
        var readoutBeforeMechanism = CaptureMechanism();

        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();
        var perUpdateMs = new double[ArmUpdates];
        var losses = new float[ArmUpdates];

        using var process = Process.GetCurrentProcess();
        var heapBefore = GC.GetTotalMemory(forceFullCollection: false);

        // The factor is switched on right before the measured training.
        ResetMechanismCounters();
        TensorOps.ExperimentReuseSiluDenominator = reuseDenominator;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var totalAllocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var threadAllocated0 = GC.GetAllocatedBytesForCurrentThread();
        var cpu0 = process.TotalProcessorTime;
        var watch = new Stopwatch();
        var perUpdate = new Stopwatch();
        watch.Start();
        for (var step = 0; step < ArmUpdates; step++)
        {
            perUpdate.Restart();
            losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[step % 2], weight: 1f);
            perUpdate.Stop();
            perUpdateMs[step] = perUpdate.Elapsed.TotalMilliseconds;
        }

        watch.Stop();
        var totalAllocatedDelta = GC.GetTotalAllocatedBytes(precise: true) - totalAllocated0;
        var threadAllocatedDelta = GC.GetAllocatedBytesForCurrentThread() - threadAllocated0;
        process.Refresh();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
        var trainMechanism = CaptureMechanism();
        var gcCounts = new[] { GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2 };

        // The factor is switched off right after the measured training, before any reading.
        TensorOps.ExperimentReuseSiluDenominator = false;
        var heapAfter = GC.GetTotalMemory(forceFullCollection: false);

        var trainableAfter = ParametersHash(trainable);
        var frozenAfter = ParametersHash(frozen);
        var namedAfter = NamedWeights(model);
        var exportedAfter = optimizer.ExportPortableState(bindings);

        ResetMechanismCounters();
        var after = Observe(model, Panel);
        var readoutAfterMechanism = CaptureMechanism();

        return new ArmResult
        {
            Arm = arm,
            ReuseDenominator = reuseDenominator,
            Losses = losses,
            PerUpdateMs = perUpdateMs,
            TrainElapsedMs = watch.Elapsed.TotalMilliseconds,
            TrainElapsedTicks = watch.ElapsedTicks,
            CpuMs = cpuMs,
            TotalAllocatedDelta = totalAllocatedDelta,
            ThreadAllocatedDelta = threadAllocatedDelta,
            HeapBefore = heapBefore,
            HeapAfter = heapAfter,
            GcCounts = gcCounts,
            PeakWorkingSetBytes = process.PeakWorkingSet64,
            TrainableBefore = trainableBefore,
            TrainableAfter = trainableAfter,
            FrozenBefore = frozenBefore,
            FrozenAfter = frozenAfter,
            NamedWeightsBefore = namedBefore,
            NamedWeightsAfter = namedAfter,
            PortableOptimizerBytes = exportedAfter.ToBytes(),
            OptimizerStepBefore = portable.Step,
            OptimizerStepAfter = exportedAfter.Step,
            Before = before,
            After = after,
            ReadoutBeforeMechanism = readoutBeforeMechanism,
            TrainMechanism = trainMechanism,
            ReadoutAfterMechanism = readoutAfterMechanism
        };
    }

    // ── Common parts ─────────────────────────────────────────────────────────────

    private static ModelConfig Config() => new()
    {
        VocabSize = 256,
        ContextLen = 64,
        HiddenDim = 64,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 176,
        RopeTheta = 10000f,
        RmsNormEps = 1e-5f
    };

    private static LoraConfig Lora() => new()
    {
        Rank = 4,
        Alpha = 8f,
        Dropout = 0f,
        TargetModules = ["q_proj", "v_proj"]
    };

    // The bindings are taken exactly from the records of the checkpoint and not by a random order
    // of the arrays. Parameters without accumulated state are skipped by the native export itself.
    private static IReadOnlyList<AdamWParameterBinding> Bindings(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();

    // The named values of the trained arrays: they are needed for the bitwise comparison of the two arms.
    private static Dictionary<string, float[]> NamedWeights(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .Where(entry => entry.Parameter.Value.RequiresGrad)
            .ToDictionary(entry => entry.Key, entry => entry.Parameter.Value.Data.ToArray(), StringComparer.Ordinal);

    private sealed record Readout(
        string Id,
        string Prompt,
        int GoldTokenId,
        int PredictedTokenId,
        bool Exact,
        double TargetNll,
        int GoldRank,
        int ArgmaxOrderRank,
        float[] LastLogits);

    // One reading without training per row. The logits of the last position of the prompt are already
    // computed: the prediction, the loss of the right token and its rank are taken from them.
    private static Readout[] Observe(LlmModel model, IReadOnlyList<(string Id, string Prompt, string Answer)> rows)
    {
        return rows.Select(row =>
        {
            var ids = Bytes(row.Prompt);
            var tensor = new Tensor(ids.Select(value => (float)value).ToArray(), new TensorShape(1, ids.Length));
            var logits = model.Forward(tensor, training: false);
            var offset = (ids.Length - 1) * model.Config.VocabSize;

            var max = double.NegativeInfinity;
            var best = 0;
            for (var i = 0; i < model.Config.VocabSize; i++)
            {
                if (logits.Data[offset + i] > max)
                {
                    max = logits.Data[offset + i];
                    best = i;
                }
            }

            double sum = 0;
            for (var i = 0; i < model.Config.VocabSize; i++)
                sum += Math.Exp(logits.Data[offset + i] - max);

            var target = Bytes(row.Answer)[0];
            var targetLogit = logits.Data[offset + target];
            var nll = max + Math.Log(sum) - targetLogit;
            var goldRank = 1;
            var argmaxOrderRank = 1;
            for (var i = 0; i < model.Config.VocabSize; i++)
            {
                var value = logits.Data[offset + i];
                if (value > targetLogit)
                {
                    goldRank++;
                    argmaxOrderRank++;
                }
                else if (value == targetLogit && i < target)
                {
                    argmaxOrderRank++;
                }
            }

            return new Readout(
                row.Id,
                row.Prompt,
                target,
                best,
                best == target,
                nll,
                goldRank,
                argmaxOrderRank,
                logits.Data.AsSpan(offset, model.Config.VocabSize).ToArray());
        }).ToArray();
    }

    // The counters of the mechanism are the same in both arms; they are reset before every section.
    private static void ResetMechanismCounters()
    {
        TensorOps.SiluDenominatorArrays = 0;
        TensorOps.SiluDenominatorPayloadBytes = 0;
        TensorOps.SiluMaxForwardPayloadBytes = 0;
        TensorOps.SiluBackwardCalls = 0;
        TensorOps.SiluGraphNodes = 0;
        TensorOps.SiluGraphElements = 0;
    }

    private static object CaptureMechanism() => new
    {
        denominator_arrays = TensorOps.SiluDenominatorArrays,
        denominator_payload_bytes = TensorOps.SiluDenominatorPayloadBytes,
        denominator_max_single_forward_payload_bytes = TensorOps.SiluMaxForwardPayloadBytes,
        silu_backward_calls = TensorOps.SiluBackwardCalls,
        silu_graph_nodes = TensorOps.SiluGraphNodes,
        silu_graph_elements = TensorOps.SiluGraphElements
    };

    private sealed class ArmResult
    {
        public required string Arm { get; init; }
        public required bool ReuseDenominator { get; init; }
        public required float[] Losses { get; init; }
        public required double[] PerUpdateMs { get; init; }
        public required double TrainElapsedMs { get; init; }
        public required long TrainElapsedTicks { get; init; }
        public required double CpuMs { get; init; }
        public required long TotalAllocatedDelta { get; init; }
        public required long ThreadAllocatedDelta { get; init; }
        public required long HeapBefore { get; init; }
        public required long HeapAfter { get; init; }
        public required int[] GcCounts { get; init; }
        public required long PeakWorkingSetBytes { get; init; }
        public required string TrainableBefore { get; init; }
        public required string TrainableAfter { get; init; }
        public required string FrozenBefore { get; init; }
        public required string FrozenAfter { get; init; }
        public required Dictionary<string, float[]> NamedWeightsBefore { get; init; }
        public required Dictionary<string, float[]> NamedWeightsAfter { get; init; }
        public required byte[] PortableOptimizerBytes { get; init; }
        public required int OptimizerStepBefore { get; init; }
        public required int OptimizerStepAfter { get; init; }
        public required Readout[] Before { get; init; }
        public required Readout[] After { get; init; }
        public required object ReadoutBeforeMechanism { get; init; }
        public required object TrainMechanism { get; init; }
        public required object ReadoutAfterMechanism { get; init; }

        public bool TrainableChanged => TrainableBefore != TrainableAfter;
        public bool FrozenUnchanged => FrozenBefore == FrozenAfter;

        public object ToPayload() => new
        {
            arm = Arm,
            reuse_denominator_during_updates = ReuseDenominator,
            native_updates = Losses.Length,
            shifted_targets = Losses.Length * 21,
            scoring_forwards = Before.Length + After.Length,
            training_losses = Losses,
            per_update_elapsed_ms = PerUpdateMs,
            train_elapsed_ms = TrainElapsedMs,
            train_elapsed_ticks = TrainElapsedTicks,
            stopwatch_frequency = Stopwatch.Frequency,
            process_cpu_ms = CpuMs,
            targets_per_second = TrainElapsedMs > 0 ? Losses.Length * 21 / (TrainElapsedMs / 1000.0) : (double?)null,
            total_allocated_bytes_delta = TotalAllocatedDelta,
            thread_allocated_bytes_delta = ThreadAllocatedDelta,
            managed_heap_before_bytes = HeapBefore,
            managed_heap_after_bytes = HeapAfter,
            gc_collections = GcCounts,
            process_peak_working_set_bytes = PeakWorkingSetBytes,
            peak_working_set_note = "Пик рабочего набора процесса накопителен: после плеча A он не обнуляется.",
            trainable_before_sha256 = TrainableBefore,
            trainable_after_sha256 = TrainableAfter,
            frozen_before_sha256 = FrozenBefore,
            frozen_after_sha256 = FrozenAfter,
            actual_parameter_write = TrainableChanged,
            frozen_state_unchanged = FrozenUnchanged,
            optimizer_step_before = OptimizerStepBefore,
            optimizer_step_after = OptimizerStepAfter,
            portable_optimizer_sha256 = Sha(PortableOptimizerBytes),
            named_weights_after_sha256 = NamedWeightsAfter.ToDictionary(
                pair => pair.Key,
                pair => Sha(FloatBytes(pair.Value)),
                StringComparer.Ordinal),
            before = Before,
            after = After,
            mechanism_readout_before = ReadoutBeforeMechanism,
            mechanism_train = TrainMechanism,
            mechanism_readout_after = ReadoutAfterMechanism
        };
    }

    private sealed record FloatComparison(
        bool Equal,
        int Compared,
        int DifferingBitPatterns,
        double MaxAbsoluteError,
        double MaxRelativeError);

    // The comparison of two sets of floating-point numbers: a match is considered bitwise.
    private static FloatComparison CompareFloats(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        if (left.Count != right.Count)
            return new FloatComparison(false, Math.Min(left.Count, right.Count), -1, double.NaN, double.NaN);

        var differing = 0;
        double maxAbs = 0;
        double maxRel = 0;
        for (var i = 0; i < left.Count; i++)
        {
            if (BitConverter.SingleToInt32Bits(left[i]) == BitConverter.SingleToInt32Bits(right[i]))
                continue;
            differing++;
            var abs = Math.Abs((double)left[i] - right[i]);
            if (abs > maxAbs) maxAbs = abs;
            var scale = Math.Max(Math.Abs((double)left[i]), Math.Abs((double)right[i]));
            var rel = scale > 0 ? abs / scale : 0;
            if (rel > maxRel) maxRel = rel;
        }

        return new FloatComparison(differing == 0, left.Count, differing, maxAbs, maxRel);
    }

    private static FloatComparison CompareNamedWeights(
        Dictionary<string, float[]> left,
        Dictionary<string, float[]> right)
    {
        var keys = left.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
        if (!keys.SequenceEqual(right.Keys.OrderBy(key => key, StringComparer.Ordinal), StringComparer.Ordinal))
            return new FloatComparison(false, 0, -1, double.NaN, double.NaN);

        var flatLeft = keys.SelectMany(key => left[key]).ToArray();
        var flatRight = keys.SelectMany(key => right[key]).ToArray();
        return CompareFloats(flatLeft, flatRight);
    }

    private static float[] Flatten(IEnumerable<Readout> readouts) =>
        readouts.SelectMany(readout => readout.LastLogits).ToArray();

    private static byte[] FloatBytes(IReadOnlyList<float> values)
    {
        var bytes = new byte[values.Count * sizeof(float)];
        for (var i = 0; i < values.Count; i++)
            BitConverter.TryWriteBytes(bytes.AsSpan(i * sizeof(float)), values[i]);
        return bytes;
    }

    private sealed record SharedBundle(string BundleSha256, bool LearningQualified, int OptimizerStep, string[] AcquiredIds);

    // The consumer reads only a ready checked set of the family.
    private static SharedBundle RequireCompleteBundle()
    {
        var path = $"{SharedRoot}/bundle.json";
        if (!File.Exists(path))
            throw new InvalidOperationException($"SHARED_START_UNAVAILABLE: нет {path}");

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

        var acquired = root.GetProperty("acquired_ids").EnumerateArray()
            .Select(element => element.GetString() ?? string.Empty).ToArray();
        return new SharedBundle(Sha(bytes), true, root.GetProperty("optimizerStep").GetInt32(), acquired);
    }

    // ── Result tables ────────────────────────────────────────────────────────────

    private static void WritePerRowCsv(ArmResult armA, ArmResult armB, object preparationSummary)
    {
        var lines = new List<string>
        {
            "phase,arm,readout,row_id,prompt,gold_token_id,predicted_token_id,exact,gold_nll,gold_rank,argmax_order_rank"
        };

        void Append(string phase, string arm, string readout, IEnumerable<Readout> rows)
        {
            foreach (var row in rows)
            {
                lines.Add(string.Join(',', new[]
                {
                    phase,
                    arm,
                    readout,
                    row.Id,
                    "\"" + row.Prompt + "\"",
                    row.GoldTokenId.ToString(CultureInfo.InvariantCulture),
                    row.PredictedTokenId.ToString(CultureInfo.InvariantCulture),
                    row.Exact ? "true" : "false",
                    row.TargetNll.ToString("R", CultureInfo.InvariantCulture),
                    row.GoldRank.ToString(CultureInfo.InvariantCulture),
                    row.ArgmaxOrderRank.ToString(CultureInfo.InvariantCulture)
                }));
            }
        }

        // The readings of the producer are available only when the preparation went in this launch.
        var preparationJson = JsonSerializer.Serialize(preparationSummary, JsonOptions);
        using (var document = JsonDocument.Parse(preparationJson))
        {
            if (document.RootElement.TryGetProperty("w0_panel", out var w0)
                && document.RootElement.TryGetProperty("s0_panel", out var s0))
            {
                Append("producer", "A-semantics", "W0", ReadPanel(w0));
                Append("producer", "A-semantics", "S0", ReadPanel(s0));
            }
        }

        Append("consumer", "A", "A0", armA.Before);
        Append("consumer", "A", "A1", armA.After);
        Append("consumer", "B", "B0", armB.Before);
        Append("consumer", "B", "B1", armB.After);

        WriteNewText($"{ResultRoot}/per-row.csv", string.Join('\n', lines) + "\n");
    }

    private static IEnumerable<Readout> ReadPanel(JsonElement panel) =>
        panel.EnumerateArray().Select(element => new Readout(
            element.GetProperty("Id").GetString() ?? string.Empty,
            element.GetProperty("Prompt").GetString() ?? string.Empty,
            element.GetProperty("GoldTokenId").GetInt32(),
            element.GetProperty("PredictedTokenId").GetInt32(),
            element.GetProperty("Exact").GetBoolean(),
            element.GetProperty("TargetNll").GetDouble(),
            element.GetProperty("GoldRank").GetInt32(),
            element.GetProperty("ArgmaxOrderRank").GetInt32(),
            []));

    private static void WriteCostsCsv(ArmResult armA, ArmResult armB, object preparationSummary, double consumerWallSeconds)
    {
        var lines = new List<string> { "scope,measure,unit,value" };

        void Add(string scope, string measure, string unit, string value) =>
            lines.Add($"{scope},{measure},{unit},{value}");

        var preparationJson = JsonSerializer.Serialize(preparationSummary, JsonOptions);
        using (var document = JsonDocument.Parse(preparationJson))
        {
            var root = document.RootElement;
            if (root.TryGetProperty("completed_updates", out var updates))
            {
                Add("producer", "native_updates", "count", updates.GetInt32().ToString(CultureInfo.InvariantCulture));
                Add("producer", "wall", "ms", root.GetProperty("wall_milliseconds").GetDouble().ToString("R", CultureInfo.InvariantCulture));
                Add("producer", "cpu", "ms", root.GetProperty("cpu_milliseconds").GetDouble().ToString("R", CultureInfo.InvariantCulture));
                Add("producer", "scoring_forwards", "count", "8");
            }
        }

        foreach (var arm in new[] { armA, armB })
        {
            Add(arm.Arm, "native_updates", "count", arm.Losses.Length.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "train_elapsed", "ms", arm.TrainElapsedMs.ToString("R", CultureInfo.InvariantCulture));
            Add(arm.Arm, "train_elapsed", "ticks", arm.TrainElapsedTicks.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "process_cpu", "ms", arm.CpuMs.ToString("R", CultureInfo.InvariantCulture));
            Add(arm.Arm, "total_allocated_delta", "bytes", arm.TotalAllocatedDelta.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "thread_allocated_delta", "bytes", arm.ThreadAllocatedDelta.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "managed_heap_before", "bytes", arm.HeapBefore.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "managed_heap_after", "bytes", arm.HeapAfter.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "process_peak_working_set_cumulative", "bytes", arm.PeakWorkingSetBytes.ToString(CultureInfo.InvariantCulture));
            Add(arm.Arm, "targets_per_second", "targets/s",
                (arm.Losses.Length * 21 / (arm.TrainElapsedMs / 1000.0)).ToString("R", CultureInfo.InvariantCulture));
            for (var step = 0; step < arm.PerUpdateMs.Length; step++)
                Add(arm.Arm, $"update_{step + 1}_elapsed", "ms", arm.PerUpdateMs[step].ToString("R", CultureInfo.InvariantCulture));
        }

        Add("consumer", "wall_total", "s", consumerWallSeconds.ToString("R", CultureInfo.InvariantCulture));
        WriteNewText($"{ResultRoot}/costs.csv", string.Join('\n', lines) + "\n");
    }

    // ── Service records and hashes ───────────────────────────────────────────────

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, JsonOptions);
    }

    private static void WriteNewText(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static string Sha(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string Sha256Text(string literal) =>
        Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(literal))).ToLowerInvariant();

    private static int[] Bytes(string text) =>
        Encoding.UTF8.GetBytes(text).Select(value => (int)value).ToArray();

    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }

        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }
}
