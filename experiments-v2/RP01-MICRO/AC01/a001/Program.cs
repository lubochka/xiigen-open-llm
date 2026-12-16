// Experiment ATTN-SOFTMAX-COPY-01: the cost of an extra copying of the input into the softmax of attention.
// The common trained start is taken ready (zero new common lessons); each arm restores it
// and makes four real updates. The only factor is switched on in the training of arm B and
// stays switched on for its reading after the training.
// The card: docs/plans/replanning-possible-diffs/experimets/cards/ATTN-SOFTMAX-COPY-01.md

using System.Diagnostics;                 // a monotonic clock and the processor time of the process
using System.Security.Cryptography;       // the fingerprints of the weights, the states and the donor's files
using System.Text;                        // the exact UTF-8 bytes of the prompts
using System.Text.Json;                   // reading the donor and writing the states
using AgentInfrastructure;                // the canonical result of the typed check of a snapshot
using TensorCore.Core;                    // the tensors, the core of operations and the switch of the factor
using TensorCore.Init;                    // the deterministic seed of the construction
using TrainingLoop;                       // the trainer and the training settings
using TrainingLoop.Optimizers;            // the optimizer and its portable state
using TransformerModel;                   // the model, the checkpoint and the state of randomness
using TransformerModel.Config;            // the configuration of the architecture
using LoRA;                               // the low-rank adapters

internal static class Program
{
    private const string CardId = "ATTN-SOFTMAX-COPY-01";
    private const string DonorFamily = "h64-rms-row";
    private const string DonorVersion = "v1";
    private const string DonorRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string SourcePin = "43e2337d68dad0e4ab8d7fbb0cea38406b592b61";
    private const ulong BaseSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;
    private const string StreamDomain = "rms-row-reduce-probe-v1";
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1";

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private sealed record Row(string Id, string Split, string Prompt, char Answer);

    private static readonly Row[] Panel =
    [
        new("T1", "TRAIN", "C# result sign: 9-4 =", '+'),
        new("T2", "TRAIN", "C# result sign: 4-9 =", '-'),
        new("E1", "EXAM", "C# result sign: 8-3 =", '+'),
        new("E2", "EXAM", "C# result sign: 3-8 =", '-'),
    ];

    private static ModelConfig Cfg() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
        NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
        RopeTheta = 10_000f, RmsNormEps = 1e-5f,
    };

    private static LoraConfig LoraCfg() => new()
    {
        Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"],
    };

    private static TrainingConfig TrainCfg() => new()
    {
        BatchSize = 1, SeqLen = 64, GradAccumSteps = 1, GradClipNorm = 1f,
        WarmupSteps = 0, TotalSteps = 404, MaxLr = 0.001f, MinLr = 0.001f, WeightDecay = 0f,
    };

    private static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 2; }
    }

    private static string Sha256Hex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Sha256Hex(string text) => Sha256Hex(Utf8NoBom.GetBytes(text));
    private static string Norm(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (int i = 0; i < values.Count; i++)
            BitConverter.GetBytes(values[i]).CopyTo(buffer, i * 4);
        return buffer;
    }

    private static void WriteCreateNew(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static void WriteJsonCreateNew(string path, object value) =>
        WriteCreateNew(path, Utf8NoBom.GetBytes(JsonSerializer.Serialize(value, JsonOut)));

    private sealed record NamedWeight(string Key, int[] Shape, bool RequiresGrad, byte[] Bits);

    private static List<NamedWeight> NamedWeights(LlmModel model) =>
        model.GetCheckpointParameterEntries()
             .Select(e => new NamedWeight(e.Key, e.Parameter.Value.Shape.Dimensions,
                                          e.Parameter.Value.RequiresGrad, FloatBits(e.Parameter.Value.Data)))
             .ToList();

    private static string CombinedSha(List<NamedWeight> weights) =>
        Sha256Hex(string.Join("|", weights.Select(w => w.Key + ":" + Sha256Hex(w.Bits))));

    private static object WeightDigest(List<NamedWeight> weights) => new Dictionary<string, object?>
    {
        ["entry_count"] = weights.Count,
        ["combined_sha256"] = CombinedSha(weights),
        ["entries"] = weights.Select(w => new Dictionary<string, object?>
        {
            ["key"] = w.Key, ["shape"] = w.Shape, ["requires_grad"] = w.RequiresGrad,
            ["sha256"] = Sha256Hex(w.Bits),
        }).ToArray(),
    };

    private static object OptimizerJson(AdamWPortableState state) => new Dictionary<string, object?>
    {
        ["format_version"] = state.FormatVersion,
        ["step"] = state.Step,
        ["entries"] = state.Entries.Select(e => new Dictionary<string, object?>
        {
            ["key"] = e.Key,
            ["dimensions"] = e.Dimensions,
            ["first_moment_sha256"] = Sha256Hex(FloatBits(e.FirstMoment)),
            ["second_moment_sha256"] = Sha256Hex(FloatBits(e.SecondMoment)),
            ["first_moment_bits_base64"] = Convert.ToBase64String(FloatBits(e.FirstMoment)),
            ["second_moment_bits_base64"] = Convert.ToBase64String(FloatBits(e.SecondMoment)),
        }).ToArray(),
    };

    private sealed record Readout(string Id, string Split, int GoldId, int PredictedId, bool Exact,
                                  double Nll, int GoldRank, float[] LastLogits);

    // One diagnostic reading per prompt without an update.
    private static Readout Observe(LlmModel model, Row row)
    {
        int[] prompt = Encoding.UTF8.GetBytes(row.Prompt).Select(b => (int)b).ToArray();
        var input = new Tensor(prompt.Select(t => (float)t).ToArray(), new TensorShape(1, prompt.Length));
        var logits = model.Forward(input, training: false);
        int vocab = Cfg().VocabSize;
        var last = new float[vocab];
        Array.Copy(logits.Data, (prompt.Length - 1) * vocab, last, 0, vocab);

        int gold = (int)(byte)row.Answer;
        int best = 0;
        for (int id = 1; id < vocab; id++)
            if (last[id] > last[best]) best = id;          // ties are resolved by the smaller number

        double max = last.Max();
        double logSumExp = max + Math.Log(last.Sum(v => Math.Exp(v - max)));
        int rank = 1 + last.Count(v => v > last[gold]);
        return new Readout(row.Id, row.Split, gold, best, best == gold, logSumExp - last[gold], rank, last);
    }

    private static object ReadoutJson(Readout r) => new Dictionary<string, object?>
    {
        ["id"] = r.Id,
        ["split"] = r.Split,
        ["prompt"] = Panel.First(p => p.Id == r.Id).Prompt,
        ["gold_id"] = r.GoldId,
        ["gold_char"] = ((char)r.GoldId).ToString(),
        ["predicted_id"] = r.PredictedId,
        ["predicted_char"] = ((char)r.PredictedId).ToString(),
        ["exact"] = r.Exact,
        ["nll"] = r.Nll,
        ["gold_rank"] = r.GoldRank,
        ["last_logits_sha256"] = Sha256Hex(FloatBits(r.LastLogits)),
        ["last_logits_base64"] = Convert.ToBase64String(FloatBits(r.LastLogits)),
    };

    private static int Run(string[] args)
    {
        if (args.Length != 5) throw new ArgumentException("ARGUMENT_COUNT_EXPECTED_5_GOT_" + args.Length);
        string arm = args[0];
        if (arm != "A" && arm != "B") throw new ArgumentException("ARM_UNEXPECTED:" + arm);
        if (args[1] != "code-sign") throw new ArgumentException("MODE_UNEXPECTED:" + args[1]);
        string outputArg = args[2];
        if (outputArg != $"results/{arm}/code-sign.json") throw new ArgumentException("OUTPUT_UNEXPECTED:" + outputArg);
        if (args[3] != "--owner-nonce") throw new ArgumentException("FLAG_UNEXPECTED:" + args[3]);
        string nonce = args[4];

        string host = Norm(Directory.GetCurrentDirectory());
        string resultRoot = Norm(Path.Combine(host, "results"));
        string armRoot = Path.Combine(resultRoot, arm);
        string claimPath = Path.Combine(host, "execution.claim");

        // ── The ownership of the launch is checked before the donor is read and before any model ──
        if (!File.Exists(claimPath)) throw new InvalidOperationException("EXECUTION_CLAIM_MISSING:" + claimPath);
        var claim = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllBytes(claimPath))!;
        if (claim["ownerNonce"].GetString() != nonce) throw new InvalidOperationException("NONCE_MISMATCH");
        if (Norm(claim["host"].GetString()!) != host) throw new InvalidOperationException("HOST_MISMATCH");
        if (Norm(claim["resultRoot"].GetString()!) != resultRoot) throw new InvalidOperationException("RESULT_ROOT_MISMATCH");
        if (claim["sourcePin"].GetString() != SourcePin) throw new InvalidOperationException("SOURCE_PIN_MISMATCH");
        if (Norm(claim["donorRoot"].GetString()!) != Norm(DonorRoot)) throw new InvalidOperationException("DONOR_ROOT_MISMATCH");
        if (!claim["expectedArms"].EnumerateArray().Any(a => a.GetString() == arm))
            throw new InvalidOperationException("ARM_NOT_EXPECTED:" + arm);

        int launcherPid = claim["launcherPid"].GetInt32();
        var launcherStartClaimed = DateTimeOffset.Parse(claim["launcherStartUtc"].GetString()!).UtcDateTime;
        DateTime launcherStartActual;
        try { launcherStartActual = Process.GetProcessById(launcherPid).StartTime.ToUniversalTime(); }
        catch (Exception ex) { throw new InvalidOperationException("LAUNCHER_NOT_ALIVE:" + ex.GetType().Name); }
        double startDelta = Math.Abs((launcherStartActual - launcherStartClaimed).TotalSeconds);
        if (startDelta > 2.0) throw new InvalidOperationException($"LAUNCHER_START_MISMATCH:{startDelta:F3}s");

        string armClaimPath = Path.Combine(host, "claims", arm + ".claim");
        if (File.Exists(armClaimPath))
        {
            Console.WriteLine("EXISTING_ATTEMPT: заявка плеча уже выдана: " + armClaimPath);
            return 0;
        }
        var self = Process.GetCurrentProcess();
        WriteCreateNew(armClaimPath, Utf8NoBom.GetBytes(JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["card"] = CardId, ["arm"] = arm, ["ownerNonce"] = nonce,
            ["childPid"] = Environment.ProcessId,
            ["childStartUtc"] = self.StartTime.ToUniversalTime().ToString("o"),
            ["boundOutput"] = Norm(Path.Combine(host, outputArg)),
            ["startedUtc"] = DateTimeOffset.UtcNow.ToString("o"), ["noRetry"] = true,
        }, JsonOut)));

        var startedUtc = DateTimeOffset.UtcNow;

        // ── Step 1: checking the donor; nothing is written back to the donor ────
        var bundle = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(DonorRoot, "bundle.json")))!;
        if (bundle["family_id"].GetString() != DonorFamily) throw new InvalidOperationException("DONOR_FAMILY_MISMATCH");
        if (bundle["version"].GetString() != DonorVersion) throw new InvalidOperationException("DONOR_VERSION_MISMATCH");
        if (bundle["status"].GetString() != "COMPLETE") throw new InvalidOperationException("DONOR_NOT_COMPLETE");
        if (!bundle["learning_qualified"].GetBoolean()) throw new InvalidOperationException("DONOR_NOT_QUALIFIED");
        if (bundle["optimizerStep"].GetInt32() != 400) throw new InvalidOperationException("DONOR_STEP_NOT_400");

        var donorFiles = new List<Dictionary<string, object?>>();
        foreach (var entry in bundle["files"].EnumerateArray())
        {
            string name = entry.GetProperty("name").GetString()!;
            byte[] data = File.ReadAllBytes(Path.Combine(DonorRoot, name));
            bool shaOk = Sha256Hex(data) == entry.GetProperty("sha256").GetString();
            bool lenOk = data.Length == entry.GetProperty("bytes").GetInt64();
            if (!shaOk || !lenOk) throw new InvalidOperationException("DONOR_FILE_CORRUPT:" + name);
            donorFiles.Add(new Dictionary<string, object?> { ["name"] = name, ["bytes"] = data.Length, ["sha256"] = Sha256Hex(data) });
        }

        var donorAuthority = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(DonorRoot, "authority.json")))!;
        string topologySha = Sha256Hex(TopologyLiteral);
        string loraSha = Sha256Hex(LoraLiteral);
        bool identityOk = donorAuthority["topologySha256"].GetString() == topologySha
                       && donorAuthority["loraConfigurationSha256"].GetString() == loraSha
                       && donorAuthority["randomStateStreamDomain"].GetString() == StreamDomain
                       && donorAuthority["baseSeed"].GetUInt64() == BaseSeed
                       && donorAuthority["loraSeed"].GetUInt64() == LoraSeed;
        if (!identityOk) throw new InvalidOperationException("DONOR_IDENTITY_MISMATCH");

        var donorPrep = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(DonorRoot, "preparation.json")))!;
        var acquired = bundle["acquired_ids"].EnumerateArray().Select(v => v.GetString()).ToArray();

        // The donor's prompts are compared with the panel of this card: the lessons are the same, without new common trainings.
        var donorMaterial = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(DonorRoot, "data.material.json")))!;
        var donorPrompts = donorMaterial["rows"].EnumerateArray()
            .Select(r => r.GetProperty("prompt").GetString()!).ToArray();
        bool promptsMatch = donorPrompts.Length == 2
                            && donorPrompts[0] == Panel[0].Prompt && donorPrompts[1] == Panel[1].Prompt;

        string donorWeights = Path.Combine(DonorRoot, "S0.weights.bin");
        bool donorArtifactValidated;
        string donorValidation;
        using (var verify = new FileStream(donorWeights, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            verify.Position = 0;
            OperationResult<bool> checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(
                verify, Cfg(), new FullCheckpointLoraTopology(4, ["q_proj", "v_proj"]));
            donorArtifactValidated = checkedArtifact.IsSuccess && checkedArtifact.Value;
            donorValidation = checkedArtifact.IsSuccess ? "OK" : checkedArtifact.ErrorCode + ": " + checkedArtifact.ErrorMessage;
        }
        if (!donorArtifactValidated) throw new InvalidOperationException("DONOR_WEIGHTS_INVALID:" + donorValidation);

        // ── Step 2: the model is built and receives the adapters strictly before the load ──
        LlmModel model;
        using (Initializers.UseDeterministicSeed(BaseSeed)) model = new LlmModel(Cfg());
        var adapters = LoraApplicator.ApplySeeded(model, LoraCfg(), LoraSeed, StreamDomain);
        using (var stream = new FileStream(donorWeights, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            stream.Position = 0;
            model.LoadCheckpoint(stream);
        }
        var loadedWeights = NamedWeights(model);

        // ── Step 3: the optimizer is restored from the donor ─────────────────
        var entries = model.GetCheckpointParameterEntries();
        var adapterParameters = adapters.SelectMany(a => a.AdapterParameters.Select(p => p.Parameter)).ToList();
        var bindings = adapterParameters.Select(parameter =>
        {
            var entry = entries.FirstOrDefault(e => ReferenceEquals(e.Parameter, parameter))
                        ?? throw new InvalidOperationException("ADAPTER_KEY_NOT_FOUND");
            return new AdamWParameterBinding(entry.Key, parameter);
        }).ToList();
        if (bindings.Count != 4) throw new InvalidOperationException("EXPECTED_FOUR_BINDINGS_GOT_" + bindings.Count);

        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portableIn = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(DonorRoot, "S0.optimizer.bin")))
                         ?? throw new InvalidOperationException("DONOR_OPTIMIZER_UNREADABLE");
        bool optimizerImported = optimizer.TryImportPortableState(bindings, portableIn);
        if (!optimizerImported) throw new InvalidOperationException("DONOR_OPTIMIZER_IMPORT_FAILED");
        var portableBack = optimizer.ExportPortableState(bindings);
        bool optimizerRoundTrip = portableBack.Step == portableIn.Step && portableIn.Step == 400
            && portableBack.Entries.Count == portableIn.Entries.Count
            && portableBack.Entries.Zip(portableIn.Entries).All(p =>
                   p.First.Key == p.Second.Key
                   && p.First.Dimensions.SequenceEqual(p.Second.Dimensions)
                   && p.First.FirstMoment.SequenceEqual(p.Second.FirstMoment)
                   && p.First.SecondMoment.SequenceEqual(p.Second.SecondMoment));

        // ── Step 4: the state of randomness ─────────────────────────────────
        var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(DonorRoot, "S0.rng.json")))!;
        model.RestoreRandomState(restored, new LlmModelRandomStateIdentity(topologySha, loraSha));
        var recaptured = model.CaptureRandomState(topologySha, loraSha, restored.RandomStateStep);
        bool rngMatch = recaptured.FormatVersion == restored.FormatVersion
            && recaptured.Algorithm == restored.Algorithm
            && recaptured.TopologySha256 == restored.TopologySha256
            && recaptured.LoraConfigurationSha256 == restored.LoraConfigurationSha256
            && recaptured.RandomStateStep == restored.RandomStateStep
            && recaptured.Entries.Count == restored.Entries.Count
            && recaptured.Entries.Zip(restored.Entries).All(p =>
                   p.First.AdapterKey == p.Second.AdapterKey
                   && p.First.StreamDomain == p.Second.StreamDomain
                   && p.First.InitializationSeed == p.Second.InitializationSeed
                   && p.First.DropoutSeed == p.Second.DropoutSeed
                   && p.First.ConsumedCursor == p.Second.ConsumedCursor);
        if (!rngMatch) throw new InvalidOperationException("DONOR_RNG_MISMATCH");

        var frozenKeys = loadedWeights.Where(w => !bindings.Any(b => b.Key == w.Key)).ToList();
        string frozenHashBefore = CombinedSha(frozenKeys);

        // ── Step 5: the panel before the training; the factor is off in both arms ──
        TensorOps.ExperimentSkipSoftmaxInputCopy = false;
        var trainer = new Trainer(TrainCfg());
        var before = Panel.Select(row => Observe(model, row)).ToArray();

        // ── Step 6: exactly four real updates; only they are measured ────────
        var order = new[] { Panel[0], Panel[1], Panel[0], Panel[1] };
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        long allocStart = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();

        TensorOps.ExperimentSkipSoftmaxInputCopy = arm == "B";
        var losses = order.Select(row =>
        {
            int[] tokens = Encoding.UTF8.GetBytes(row.Prompt + row.Answer).Select(b => (int)b).ToArray();
            return trainer.TrainSupervisedNextTokenStep(model, optimizer, tokens, 1f);
        }).ToArray();

        watch.Stop();
        long allocEnd = GC.GetAllocatedBytesForCurrentThread();
        process.Refresh();
        var cpuEnd = process.TotalProcessorTime;
        int gcDelta0 = GC.CollectionCount(0) - gen0, gcDelta1 = GC.CollectionCount(1) - gen1, gcDelta2 = GC.CollectionCount(2) - gen2;

        // ── Step 7: the panel after the training; in arm B the factor stays switched on ──
        var after = Panel.Select(row => Observe(model, row)).ToArray();
        TensorOps.ExperimentSkipSoftmaxInputCopy = false;

        var finalWeights = NamedWeights(model);
        var portableAfter = optimizer.ExportPortableState(bindings);
        var finalRng = model.CaptureRandomState(topologySha, loraSha, 404);
        string frozenHashAfter = CombinedSha(finalWeights.Where(w => !bindings.Any(b => b.Key == w.Key)).ToList());
        bool allFinite = finalWeights.All(w => BitsFinite(w.Bits));
        bool trainableChanged = bindings.All(b =>
            loadedWeights.First(w => w.Key == b.Key).Bits.SequenceEqual(
                finalWeights.First(w => w.Key == b.Key).Bits) == false);

        // ── Step 8: saving the state; each artifact is written separately ────
        var writes = new List<Dictionary<string, object?>>();
        void Attempt(string name, Action action)
        {
            try { action(); writes.Add(new Dictionary<string, object?> { ["artifact"] = name, ["written"] = true, ["error"] = null }); }
            catch (Exception ex) { writes.Add(new Dictionary<string, object?> { ["artifact"] = name, ["written"] = false, ["error"] = ex.GetType().Name + ": " + ex.Message }); }
        }

        string s1Weights = Path.Combine(armRoot, "S1.weights.bin");
        Attempt("S1.weights.bin", () =>
        {
            Directory.CreateDirectory(armRoot);
            using var stream = new FileStream(s1Weights, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            model.SaveCheckpointToStream(stream);
            stream.Flush(flushToDisk: true);
        });
        Attempt("S1.optimizer.bin", () => WriteCreateNew(Path.Combine(armRoot, "S1.optimizer.bin"), portableAfter.ToBytes()));
        Attempt("S1.rng.json", () => WriteCreateNew(Path.Combine(armRoot, "S1.rng.json"),
            JsonSerializer.SerializeToUtf8Bytes(finalRng, JsonOut)));

        bool s1Validated = false;
        string s1Validation = "NOT_RUN";
        Attempt("S1.weights.validation", () =>
        {
            using var verify = new FileStream(s1Weights, FileMode.Open, FileAccess.Read, FileShare.Read);
            verify.Position = 0;
            OperationResult<bool> checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(
                verify, Cfg(), new FullCheckpointLoraTopology(4, ["q_proj", "v_proj"]));
            s1Validated = checkedArtifact.IsSuccess && checkedArtifact.Value;
            s1Validation = checkedArtifact.IsSuccess ? "OK" : checkedArtifact.ErrorCode + ": " + checkedArtifact.ErrorMessage;
        });

        var codeSign = new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["arm"] = arm,
            ["startedUtc"] = startedUtc.ToString("o"),
            ["completedUtc"] = DateTimeOffset.UtcNow.ToString("o"),
            ["childPid"] = Environment.ProcessId,
            ["launcherPid"] = launcherPid,
            ["framework"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["factor_enabled_during_train"] = arm == "B",
            ["factor_enabled_during_after_readout"] = arm == "B",
            ["source_pin"] = SourcePin,
            ["donor"] = new Dictionary<string, object?>
            {
                ["root"] = Norm(DonorRoot),
                ["family"] = DonorFamily, ["version"] = DonorVersion,
                ["status"] = bundle["status"].GetString(),
                ["learning_qualified"] = bundle["learning_qualified"].GetBoolean(),
                ["acquired_ids"] = acquired,
                ["completed_updates"] = donorPrep["completed_updates"].GetInt32(),
                ["optimizer_step"] = bundle["optimizerStep"].GetInt32(),
                ["topology_sha256"] = topologySha,
                ["lora_configuration_sha256"] = loraSha,
                ["files_verified"] = donorFiles,
                ["weights_artifact_validated"] = donorArtifactValidated,
                ["weights_artifact_validation"] = donorValidation,
                ["prompts_match_card_panel"] = promptsMatch,
            },
            ["restore"] = new Dictionary<string, object?>
            {
                ["loaded_weights"] = WeightDigest(loadedWeights),
                ["optimizer_imported"] = optimizerImported,
                ["optimizer_round_trip_identical"] = optimizerRoundTrip,
                ["optimizer_step_after_restore"] = portableIn.Step,
                ["optimizer_state_restored"] = OptimizerJson(portableIn),
                ["rng_match"] = rngMatch,
                ["rng_step_restored"] = restored.RandomStateStep,
                ["trainable_array_count"] = bindings.Count,
                ["trainable_keys"] = bindings.Select(b => b.Key).ToArray(),
                ["frozen_hash_before"] = frozenHashBefore,
            },
            ["before"] = before.Select(ReadoutJson).ToArray(),
            ["after"] = after.Select(ReadoutJson).ToArray(),
            ["online_losses"] = losses,
            ["online_loss_bits"] = losses.Select(BitConverter.SingleToInt32Bits).ToArray(),
            ["train_cost"] = new Dictionary<string, object?>
            {
                ["allocated_bytes_current_thread"] = allocEnd - allocStart,
                ["wall_ms"] = watch.Elapsed.TotalMilliseconds,
                ["process_cpu_ms"] = (cpuEnd - cpuStart).TotalMilliseconds,
                ["gc0"] = gcDelta0, ["gc1"] = gcDelta1, ["gc2"] = gcDelta2,
            },
            ["process_peak_working_set_bytes_context_only"] = process.PeakWorkingSet64,
            ["final_state"] = new Dictionary<string, object?>
            {
                ["weights"] = WeightDigest(finalWeights),
                ["optimizer_step"] = portableAfter.Step,
                ["optimizer_state"] = OptimizerJson(portableAfter),
                ["rng_step"] = finalRng.RandomStateStep,
                ["frozen_hash_after"] = frozenHashAfter,
                ["frozen_unchanged"] = frozenHashBefore == frozenHashAfter,
                ["all_trainable_changed"] = trainableChanged,
                ["all_values_finite"] = allFinite,
                ["any_zero_loss"] = losses.Any(l => l == 0f),
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["optimizer_updates"] = losses.Length,
                ["training_forward"] = losses.Length,
                ["backward"] = losses.Length,
                ["diagnostic_forward"] = before.Length + after.Length,
                ["common_retraining"] = 0, ["generate"] = 0, ["dpo"] = 0, ["teacher"] = 0,
            },
            ["s1_weights_validated"] = s1Validated,
            ["s1_weights_validation"] = s1Validation,
            ["limitation"] = "Донор приобрёл один полный однотокенный ответ из двух; это не превосходит " +
                             "постоянную метку 1/2 и не доказывает общий закон знака. Схема экзамена " +
                             "повторяет учебную, поэтому перенос на произвольную арифметику не доказан.",
        };

        Attempt("code-sign.json", () => WriteJsonCreateNew(Path.Combine(host, outputArg), codeSign));
        WriteJsonCreateNew(Path.Combine(armRoot, "artifact-write.json"), new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["writes"] = writes,
            ["all_written"] = writes.All(w => (bool)w["written"]!),
            ["s1_weights_validated"] = s1Validated,
        });

        Console.WriteLine($"arm={arm} factor={arm == "B"} exactBefore={before.Count(r => r.Exact)}/4 " +
                          $"exactAfter={after.Count(r => r.Exact)}/4 alloc={allocEnd - allocStart} " +
                          $"wall={watch.Elapsed.TotalMilliseconds:F3}ms step={portableAfter.Step} " +
                          $"frozenUnchanged={frozenHashBefore == frozenHashAfter} finite={allFinite} " +
                          $"writes={writes.Count(w => (bool)w["written"]!)}/{writes.Count}");
        return writes.All(w => (bool)w["written"]!) && s1Validated ? 0 : 3;
    }

    private static bool BitsFinite(byte[] bits)
    {
        for (int i = 0; i < bits.Length; i += 4)
            if (!float.IsFinite(BitConverter.ToSingle(bits, i))) return false;
        return true;
    }
}
