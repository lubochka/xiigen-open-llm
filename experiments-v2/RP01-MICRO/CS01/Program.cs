// Experiment ATTN-CAUSAL-SCORES-01: do not compute the future QK scores inside real training.
// Three modes: prepare is the one-time producer of the common trained start (400 real
// native updates); A and B are the consumer arms that restore one and the same
// start and make four updates each.
// The card: docs/plans/replanning-possible-diffs/experimets/cards/ATTN-CAUSAL-SCORES-01.md

using System.Diagnostics;                 // a monotonic clock and the processor time of the process
using System.Security.Cryptography;       // the fingerprints of the weights, the states and the files of the set
using System.Text;                        // the exact UTF-8 bytes of the prompts
using System.Text.Json;                   // the saving of the states and the readings
using AgentInfrastructure;                // the canonical result of the typed check of a snapshot
using TensorCore.Core;                    // the tensors and the core of operations
using TensorCore.Init;                    // the deterministic seed of the construction
using TrainingLoop;                       // the trainer and the training settings
using TrainingLoop.Optimizers;            // the optimizer and its portable state
using TransformerModel;                   // the model, the checkpoint and the state of randomness
using TransformerModel.Config;            // the configuration of the architecture
using TransformerModel.Layers;            // the switch of the only factor
using LoRA;                               // the low-rank adapters

internal static class Program
{
    // ── The unchangeable configuration of the experiment ─────────────────────
    private const string CardId = "ATTN-CAUSAL-SCORES-01";
    private const string FamilyId = "h64-causal-scores";
    private const string FamilyVersion = "v1";
    private const string CorePin = "26332500f76ea8345256c73ecfd44c0023b7e883";
    private const ulong ConstructionSeed = 62001UL;   // the seed of the model's construction
    private const ulong LoraSeed = 62002UL;           // the seed of the adapters
    private const string StreamDomain = "frozen-transpose-probe-v1";
    private const int PreparationCycles = 200;        // 200 cycles of two rows each = 400 updates
    private const long MaxArtifactBytes = 8388608;    // the limit of the snapshot size assigned by the card
    private const string TopologyLiteral = "CS01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "CS01|alpha8|dropout0|seed62002|frozen-transpose-probe-v1";

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };
    private static readonly JsonSerializerOptions JsonLine = new() { WriteIndented = false };
    private static readonly UTF8Encoding Utf8NoBom = new(false);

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

    // ── The assigned set: one topic, two classes of sign ─────────────────────
    private sealed record Fixture(string Id, string Prompt, char Answer, string Split);

    private static readonly Fixture[] Rows =
    [
        new("T1", "C# result sign: 9-4 =", '+', "TRAIN"),
        new("T2", "C# result sign: 4-9 =", '-', "TRAIN"),
        new("E1", "C# result sign: 8-3 =", '+', "EXAM"),
        new("E2", "C# result sign: 3-8 =", '-', "EXAM"),
    ];

    private static Fixture Row(string id) => Rows.First(r => r.Id == id);
    private static int[] PromptTokens(Fixture row) => Encoding.UTF8.GetBytes(row.Prompt).Select(b => (int)b).ToArray();
    private static int[] FullTokens(Fixture row) => PromptTokens(row).Append((int)(byte)row.Answer).ToArray();

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0) throw new ArgumentException("MODE_MISSING");
            return args[0] switch
            {
                "prepare" => Prepare(args[1], args[2]),
                "A" or "B" => RunArm(args[0], args[1], args[2]),
                _ => throw new ArgumentException("MODE_UNKNOWN:" + args[0]),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 2;
        }
    }

    // ── Common helpers ───────────────────────────────────────────────────────

    private static string Sha256Hex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Sha256Hex(string text) => Sha256Hex(Utf8NoBom.GetBytes(text));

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

    private static void WriteCreateNew(string path, string text) => WriteCreateNew(path, Utf8NoBom.GetBytes(text));

    private static void WriteJsonCreateNew(string path, object value) =>
        WriteCreateNew(path, JsonSerializer.Serialize(value, JsonOut));

    // Building the model: the deterministic seed covers only the constructor.
    private static (LlmModel Model, IReadOnlyList<LoraLinear> Adapters) BuildModel()
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
            model = new LlmModel(Cfg());
        var adapters = LoraApplicator.ApplySeeded(model, LoraCfg(), LoraSeed, StreamDomain);
        return (model, adapters);
    }

    // The four trainable adapter arrays and their native checkpoint keys.
    private static List<AdamWParameterBinding> Bindings(LlmModel model, IReadOnlyList<LoraLinear> adapters)
    {
        var adapterParameters = adapters.SelectMany(a => a.AdapterParameters.Select(p => p.Parameter)).ToList();
        var entries = model.GetCheckpointParameterEntries();
        var bindings = new List<AdamWParameterBinding>();
        foreach (var parameter in adapterParameters)
        {
            var entry = entries.FirstOrDefault(e => ReferenceEquals(e.Parameter, parameter))
                        ?? throw new InvalidOperationException("ADAPTER_PARAMETER_HAS_NO_CHECKPOINT_KEY");
            bindings.Add(new AdamWParameterBinding(entry.Key, parameter));
        }
        if (bindings.Count != 4)
            throw new InvalidOperationException("EXPECTED_FOUR_TRAINABLE_ARRAYS_GOT_" + bindings.Count);
        return bindings;
    }

    // One named weight state: the key, the shape, the bits and the trainability flag.
    private sealed record NamedWeight(string Key, int[] Shape, int Count, bool RequiresGrad, byte[] Bits);

    private static List<NamedWeight> NamedWeights(LlmModel model) =>
        model.GetCheckpointParameterEntries()
             .Select(e => new NamedWeight(
                 e.Key, e.Parameter.Value.Shape.Dimensions, e.Parameter.Value.Data.Length,
                 e.Parameter.Value.RequiresGrad, FloatBits(e.Parameter.Value.Data)))
             .ToList();

    private static string CombinedWeightSha(List<NamedWeight> weights) =>
        Sha256Hex(string.Join("|", weights.Select(w => w.Key + ":" + Sha256Hex(w.Bits))));

    // The full named state with the bits is only for the saved start.
    private static object FullWeightState(List<NamedWeight> weights) => new Dictionary<string, object?>
    {
        ["entry_count"] = weights.Count,
        ["combined_sha256"] = CombinedWeightSha(weights),
        ["entries"] = weights.Select(w => new Dictionary<string, object?>
        {
            ["key"] = w.Key,
            ["shape"] = w.Shape,
            ["element_count"] = w.Count,
            ["requires_grad"] = w.RequiresGrad,
            ["sha256"] = Sha256Hex(w.Bits),
            ["float_bits_base64"] = Convert.ToBase64String(w.Bits),
        }).ToArray(),
    };

    // The compact named state is for the arms, where only a comparison is needed.
    private static object WeightDigest(List<NamedWeight> weights) => new Dictionary<string, object?>
    {
        ["entry_count"] = weights.Count,
        ["combined_sha256"] = CombinedWeightSha(weights),
        ["entries"] = weights.Select(w => new Dictionary<string, object?>
        {
            ["key"] = w.Key, ["shape"] = w.Shape, ["sha256"] = Sha256Hex(w.Bits),
        }).ToArray(),
    };

    private static bool BitsAreFinite(byte[] bits)
    {
        for (int i = 0; i < bits.Length; i += 4)
            if (!float.IsFinite(BitConverter.ToSingle(bits, i))) return false;
        return true;
    }

    // One diagnostic run over the prompt without an update.
    private sealed record Readout(
        string Id, string Split, int GoldId, int PredictedId, bool Exact,
        double Nll, int StrictRank, int TieOrderedRank, float[] LastLogits, float[] AllLogits);

    private static Readout ReadoutRow(LlmModel model, Fixture row)
    {
        int[] prompt = PromptTokens(row);
        var input = new Tensor(prompt.Select(t => (float)t).ToArray(), new TensorShape(1, prompt.Length));
        var logits = model.Forward(input, training: false);
        int vocab = Cfg().VocabSize;
        int positions = prompt.Length;
        var all = new float[positions * vocab];
        Array.Copy(logits.Data, 0, all, 0, all.Length);
        var last = new float[vocab];
        Array.Copy(logits.Data, (positions - 1) * vocab, last, 0, vocab);

        int gold = (int)(byte)row.Answer;
        int best = 0;
        for (int id = 1; id < vocab; id++)
            if (last[id] > last[best]) best = id;          // ties are resolved by the smaller number

        double max = last.Max();
        double sumExp = last.Sum(value => Math.Exp(value - max));
        double logSumExp = max + Math.Log(sumExp);
        double nll = logSumExp - last[gold];

        int strict = 1 + last.Count(value => value > last[gold]);
        int tieOrdered = strict;
        for (int id = 0; id < gold; id++)
            if (last[id] == last[gold]) tieOrdered++;

        return new Readout(row.Id, row.Split, gold, best, best == gold, nll, strict, tieOrdered, last, all);
    }

    private static Dictionary<string, object?> ReadoutJson(Readout readout) => new()
    {
        ["id"] = readout.Id,
        ["split"] = readout.Split,
        ["prompt"] = Row(readout.Id).Prompt,
        ["gold_id"] = readout.GoldId,
        ["gold_char"] = ((char)readout.GoldId).ToString(),
        ["predicted_id"] = readout.PredictedId,
        ["predicted_char"] = ((char)readout.PredictedId).ToString(),
        ["exact"] = readout.Exact,
        ["nll"] = readout.Nll,
        ["strict_gold_rank"] = readout.StrictRank,
        ["tie_ordered_gold_rank"] = readout.TieOrderedRank,
        ["last_position_logits_base64"] = Convert.ToBase64String(FloatBits(readout.LastLogits)),
        ["all_positions_logits_sha256"] = Sha256Hex(FloatBits(readout.AllLogits)),
    };

    private static object OptimizerStateJson(AdamWPortableState state) => new Dictionary<string, object?>
    {
        ["format_version"] = state.FormatVersion,
        ["step"] = state.Step,
        ["entries"] = state.Entries.Select(e => new Dictionary<string, object?>
        {
            ["key"] = e.Key,
            ["dimensions"] = e.Dimensions,
            ["first_moment_bits_base64"] = Convert.ToBase64String(FloatBits(e.FirstMoment)),
            ["second_moment_bits_base64"] = Convert.ToBase64String(FloatBits(e.SecondMoment)),
        }).ToArray(),
    };

    private static object GenerationJson() => new Dictionary<string, object?>
    {
        ["model"] = new Dictionary<string, object?>
        {
            ["VocabSize"] = 256, ["ContextLen"] = 64, ["HiddenDim"] = 64, ["NumLayers"] = 1,
            ["NumHeads"] = 4, ["NumKvHeads"] = 2, ["FfnHiddenDim"] = 176,
            ["RopeTheta"] = 10000, ["RmsNormEps"] = 1e-5, ["HeadDim"] = 16, ["KvGroupSize"] = 2,
        },
        ["baseSeed"] = ConstructionSeed,
        ["loraSeed"] = LoraSeed,
        ["stream"] = StreamDomain,
        ["lora"] = new Dictionary<string, object?>
        {
            ["rank"] = 4, ["alpha"] = 8, ["dropout"] = 0, ["targets"] = new[] { "q_proj", "v_proj" },
        },
        ["training"] = new Dictionary<string, object?>
        {
            ["batchSize"] = 1, ["seqLen"] = 64, ["warmup"] = 0, ["totalSteps"] = 404,
            ["maxLr"] = 0.001, ["minLr"] = 0.001, ["gradClipNorm"] = 1, ["gradAccumSteps"] = 1, ["weightDecay"] = 0,
        },
        ["optimizer"] = new Dictionary<string, object?>
        {
            ["name"] = "AdamW", ["beta1"] = 0.9, ["beta2"] = 0.95, ["weightDecay"] = 0, ["eps"] = 1e-8,
        },
        ["updates"] = PreparationCycles * 2,
    };

    // ── The producer mode: the only paid common start ────────────────────────

    private static int Prepare(string bundleDir, string hostRoot)
    {
        if (File.Exists(Path.Combine(bundleDir, "bundle.json")) || File.Exists(Path.Combine(bundleDir, "preparation.claim")))
        {
            Console.WriteLine("EXISTING_ATTEMPT: общий старт уже начат или готов в " + bundleDir);
            return 0;
        }

        Directory.CreateDirectory(bundleDir);
        var startedUtc = DateTimeOffset.UtcNow;
        WriteCreateNew(Path.Combine(bundleDir, "preparation.claim"), JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["family"] = FamilyId,
            ["version"] = FamilyVersion,
            ["producerHost"] = hostRoot.Replace('\\', '/'),
            ["producerCard"] = CardId,
            ["pid"] = Environment.ProcessId,
            ["startedUtc"] = startedUtc.ToString("o"),
            ["noRetry"] = true,
        }, JsonLine));

        CausalSelfAttention.UseCausalScoresExperiment = false;   // the producer works in the semantics of the "control" arm
        CausalSelfAttention.ResetExperimentCounters();

        var (model, adapters) = BuildModel();
        var bindings = Bindings(model, adapters);
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var trainer = new Trainer(TrainCfg());
        var train = Rows.Where(r => r.Split == "TRAIN").ToArray();

        var beforeWeights = NamedWeights(model);
        var w0 = train.Select(r => ReadoutRow(model, r)).ToArray();   // two diagnostic runs on W0

        var losses = new List<float>(PreparationCycles * train.Length);
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        long allocStart = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (int cycle = 0; cycle < PreparationCycles; cycle++)
            foreach (var row in train)
                losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, FullTokens(row), 1f));
        watch.Stop();
        long allocEnd = GC.GetAllocatedBytesForCurrentThread();
        process.Refresh();
        var cpuEnd = process.TotalProcessorTime;

        var s0 = train.Select(r => ReadoutRow(model, r)).ToArray();   // two diagnostic runs on S0

        var afterWeights = NamedWeights(model);
        var acquired = train.Where((r, i) => !w0[i].Exact && s0[i].Exact).Select(r => r.Id).ToArray();
        bool qualified = acquired.Length > 0;
        bool weightsChanged = CombinedWeightSha(beforeWeights) != CombinedWeightSha(afterWeights);
        bool allFinite = afterWeights.All(w => BitsAreFinite(w.Bits));

        var randomState = model.CaptureRandomState(Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), 400);
        var portable = optimizer.ExportPortableState(bindings);

        // 1) the weights are written first
        string weightsPath = Path.Combine(bundleDir, "S0.weights.bin");
        using (var stream = new FileStream(weightsPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        {
            model.SaveCheckpointToStream(stream);
            stream.Flush(flushToDisk: true);
        }

        // 2) independently, the other states and the receipt, before any check of the weights
        WriteCreateNew(Path.Combine(bundleDir, "S0.optimizer.bin"), portable.ToBytes());
        WriteCreateNew(Path.Combine(bundleDir, "S0.rng.json"), JsonSerializer.SerializeToUtf8Bytes(randomState, JsonOut));

        string sourceJsonl = string.Join("\n", train.Select(r =>
            JsonSerializer.Serialize(new Dictionary<string, object?>
            { ["id"] = r.Id, ["prompt"] = r.Prompt, ["answer"] = r.Answer.ToString() }, JsonLine))) + "\n";

        var preparation = new Dictionary<string, object?>
        {
            ["family"] = FamilyId,
            ["version"] = FamilyVersion,
            ["producerCard"] = CardId,
            ["producerHost"] = hostRoot.Replace('\\', '/'),
            ["corePin"] = CorePin,
            ["framework"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["pid"] = Environment.ProcessId,
            ["startedUtc"] = startedUtc.ToString("o"),
            ["completedUtc"] = DateTimeOffset.UtcNow.ToString("o"),
            ["config"] = GenerationJson(),
            ["fixture"] = Rows.Select(r => new Dictionary<string, object?>
            {
                ["id"] = r.Id, ["split"] = r.Split, ["prompt"] = r.Prompt,
                ["prompt_token_ids"] = PromptTokens(r), ["prompt_length"] = PromptTokens(r).Length,
                ["answer_token_id"] = (int)(byte)r.Answer, ["total_length"] = FullTokens(r).Length,
            }).ToArray(),
            ["plannedUpdates"] = PreparationCycles * train.Length,
            ["completed_updates"] = losses.Count,
            ["commonReadoutForwards"] = w0.Length + s0.Length,
            ["trainingForwardCalls"] = losses.Count,
            ["backwardCalls"] = losses.Count,
            ["generateCalls"] = 0,
            ["exact_by_id_W0"] = train.Select((r, i) => new { r.Id, w0[i].Exact }).ToDictionary(x => x.Id, x => x.Exact),
            ["exact_by_id_S0"] = train.Select((r, i) => new { r.Id, s0[i].Exact }).ToDictionary(x => x.Id, x => x.Exact),
            ["acquired_ids"] = acquired,
            ["learning_qualified"] = qualified,
            ["failure_reason"] = qualified ? null : "PREPARATION_COMPLETED_LEARNING_UNQUALIFIED",
            ["w0_panel"] = w0.Select(ReadoutJson).ToArray(),
            ["s0_panel"] = s0.Select(ReadoutJson).ToArray(),
            ["losses"] = losses,
            ["loss_bits"] = losses.Select(BitConverter.SingleToInt32Bits).ToArray(),
            ["trainable_weights_changed"] = weightsChanged,
            ["all_values_finite"] = allFinite,
            ["weight_state_snapshot"] = FullWeightState(afterWeights),
            ["optimizer_state"] = OptimizerStateJson(portable),
            ["optimizerStep"] = portable.Step,
            ["randomStateStep"] = randomState.RandomStateStep,
            ["data_source_sha256"] = Sha256Hex(sourceJsonl),
            ["costs"] = new Dictionary<string, object?>
            {
                ["train_wall_ms"] = watch.Elapsed.TotalMilliseconds,
                ["train_allocated_bytes_current_thread"] = allocEnd - allocStart,
                ["train_process_cpu_ms"] = (cpuEnd - cpuStart).TotalMilliseconds,
            },
            ["counters"] = new Dictionary<string, object?>
            {
                ["eligible_score_forward_calls"] = CausalSelfAttention.ExperimentEligibleForwardCalls,
                ["dense_candidate_dots"] = CausalSelfAttention.ExperimentDenseCandidateDots,
                ["computed_dots"] = CausalSelfAttention.ExperimentComputedDots,
                ["last_seq_len"] = CausalSelfAttention.ExperimentLastSeqLen,
                ["factor_disabled_during_preparation"] = true,
            },
            ["artifacts"] = new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json" },
            ["limitation"] = "Приобретение одной короткой строки одной темы. Это не доказательство обобщения " +
                             "на незнакомые выражения и не умение писать C#; постоянный ответ даёт 1 из 2.",
        };
        WriteJsonCreateNew(Path.Combine(bundleDir, "preparation.json"), preparation);

        // 3) the description of the set, the vocabulary, the provenance and the sources
        WriteJsonCreateNew(Path.Combine(bundleDir, "generation.json"), GenerationJson());
        WriteJsonCreateNew(Path.Combine(bundleDir, "tokenizer.json"), new Dictionary<string, object?>
        {
            ["codec"] = "byte-identity-256",
            ["description"] = "Идентификаторы 0..255 равны байтам UTF-8; обучения словаря нет, " +
                              "начальный и конечный маркеры не добавляются, разделитель не используется.",
            ["vocabSize"] = 256, ["bos"] = null, ["eos"] = null, ["separator"] = null, ["notBpe"] = true,
        });
        WriteCreateNew(Path.Combine(bundleDir, "data.source.jsonl"), sourceJsonl);
        WriteJsonCreateNew(Path.Combine(bundleDir, "data.material.json"), new Dictionary<string, object?>
        {
            ["order"] = new[] { "T1", "T2" },
            ["cycles"] = PreparationCycles,
            ["weightPerRow"] = 1,
            ["rows"] = train.Select(r => new Dictionary<string, object?>
            {
                ["id"] = r.Id, ["prompt"] = r.Prompt, ["answer"] = r.Answer.ToString(),
                ["rawUtf8Base64"] = Convert.ToBase64String(Utf8NoBom.GetBytes(r.Prompt + r.Answer)),
                ["tokenIds"] = FullTokens(r), ["promptLength"] = PromptTokens(r).Length,
                ["totalLength"] = FullTokens(r).Length, ["answerTokenId"] = (int)(byte)r.Answer,
            }).ToArray(),
            ["examRows"] = Rows.Where(r => r.Split == "EXAM").Select(r => new Dictionary<string, object?>
            {
                ["id"] = r.Id, ["prompt"] = r.Prompt, ["answer"] = r.Answer.ToString(),
                ["promptLength"] = PromptTokens(r).Length, ["answerTokenId"] = (int)(byte)r.Answer,
                ["role"] = "EXAM: не обучается, не выбирает снимок, не является допуском",
            }).ToArray(),
            ["sourceCard"] = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/" + CardId + ".md",
            ["sourceDigestSha256"] = Sha256Hex(sourceJsonl),
            ["note"] = "Байтовый кодек: идентификаторы 0..255 из UTF-8, без начального и конечного маркера, без разделителя.",
        });
        WriteJsonCreateNew(Path.Combine(bundleDir, "authority.json"), new Dictionary<string, object?>
        {
            ["origin"] = "private SFT-derived start produced by the A branch of this card",
            ["producerCard"] = CardId,
            ["topologySha256"] = Sha256Hex(TopologyLiteral),
            ["loraConfigurationSha256"] = Sha256Hex(LoraLiteral),
            ["randomStateStreamDomain"] = StreamDomain,
            ["namedBindings"] = bindings.Select(b => b.Key).ToArray(),
            ["baseSeed"] = ConstructionSeed,
            ["loraSeed"] = LoraSeed,
            ["transferableAdmissionOrLease"] = false,
            ["note"] = "Никакой переносимой лицензии, аренды обучения или разрешения на публикацию здесь нет. " +
                       "Два отпечатка — частные опознаватели этой карточки; они не заявляют авторитет продуктовой топологии.",
        });

        string hostManifestPath = Path.Combine(hostRoot, "source-copy-manifest.json");
        WriteJsonCreateNew(Path.Combine(bundleDir, "source-manifest.json"), new Dictionary<string, object?>
        {
            ["pin"] = CorePin,
            ["producerHostManifest"] = hostManifestPath.Replace('\\', '/'),
            ["producerHostManifestSha256"] = File.Exists(hostManifestPath)
                ? Sha256Hex(File.ReadAllBytes(hostManifestPath)) : null,
            ["nativeFileCount"] = 36,
            ["generatedProducer"] = new Dictionary<string, object?>
            {
                ["program"] = "Program.cs::Prepare",
                ["factorDisabledDuringPreparation"] = true,
            },
        });

        // 4) the typed check of the saved weights, only after all the writes
        bool weightsValidated;
        string weightsValidationCode;
        using (var verify = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            verify.Position = 0;
            OperationResult<bool> checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(
                verify, Cfg(), new FullCheckpointLoraTopology(4, ["q_proj", "v_proj"]), MaxArtifactBytes);
            weightsValidated = checkedArtifact.IsSuccess && checkedArtifact.Value;
            weightsValidationCode = checkedArtifact.IsSuccess
                ? "OK" : checkedArtifact.ErrorCode + ": " + checkedArtifact.ErrorMessage;
        }

        // 5) bundle.json last: COMPLETE only with checked weights and an acquisition that took place
        string[] names =
        [
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json",
            "generation.json", "tokenizer.json", "data.source.jsonl", "data.material.json",
            "authority.json", "source-manifest.json",
        ];
        string status = !weightsValidated ? "INCOMPLETE_WEIGHTS_VALIDATION_FAILED"
                      : !qualified ? "INCOMPLETE_LEARNING_UNQUALIFIED"
                      : "COMPLETE";
        WriteJsonCreateNew(Path.Combine(bundleDir, "bundle.json"), new Dictionary<string, object?>
        {
            ["family_id"] = FamilyId,
            ["version"] = FamilyVersion,
            ["status"] = status,
            ["learning_qualified"] = qualified,
            ["weights_artifact_validated"] = weightsValidated,
            ["weights_artifact_validation"] = weightsValidationCode,
            ["optimizerStep"] = portable.Step,
            ["qualificationUnit"] = "at least one pinned whole TRAIN response exact=false before training and exact=true after training",
            ["acquired_ids"] = acquired,
            ["topologySha256"] = Sha256Hex(TopologyLiteral),
            ["loraConfigurationSha256"] = Sha256Hex(LoraLiteral),
            ["sourceOrigin"] = new Dictionary<string, object?>
            {
                ["pin"] = CorePin, ["card"] = CardId, ["dataSourceSha256"] = Sha256Hex(sourceJsonl),
            },
            ["files"] = names.Select(n => new Dictionary<string, object?>
            {
                ["name"] = n,
                ["sha256"] = Sha256Hex(File.ReadAllBytes(Path.Combine(bundleDir, n))),
                ["bytes"] = new FileInfo(Path.Combine(bundleDir, n)).Length,
            }).ToArray(),
            ["publishedUtc"] = DateTimeOffset.UtcNow.ToString("o"),
        });

        Console.WriteLine($"prepare: status={status} updates={losses.Count} qualified={qualified} " +
                          $"acquired=[{string.Join(",", acquired)}] firstLoss={losses.First():F6} lastLoss={losses.Last():F6} " +
                          $"weightsValidated={weightsValidated} weightsChanged={weightsChanged} finite={allFinite}");
        return status == "COMPLETE" ? 0 : 3;
    }

    // ── The arm mode: restoring the common start and four updates ────────────

    private static int RunArm(string arm, string domain, string resultsDir)
    {
        if (domain != "code-sign") throw new ArgumentException("DOMAIN_UNEXPECTED:" + domain);
        string armDir = Path.Combine(resultsDir, arm);
        if (File.Exists(Path.Combine(armDir, "result.json")) || File.Exists(Path.Combine(armDir, "training.claim")))
        {
            Console.WriteLine("EXISTING_ATTEMPT: " + armDir);
            return 0;
        }

        // The consumer reads only the five named files of the input copy of the common start.
        string bundleDir = Path.Combine(resultsDir, "common");
        foreach (string name in new[] { "bundle.json", "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json" })
            if (!File.Exists(Path.Combine(bundleDir, name)))
                throw new InvalidOperationException("SHARED_START_UNAVAILABLE: нет файла " + name + " в " + bundleDir);

        var bundle = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(bundleDir, "bundle.json")))!;
        if (bundle["status"].GetString() != "COMPLETE")
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: статус общего старта " + bundle["status"].GetString());
        if (!bundle["learning_qualified"].GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: обучение общего старта не квалифицировано");

        Directory.CreateDirectory(armDir);
        WriteCreateNew(Path.Combine(armDir, "training.claim"), JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["card"] = CardId, ["arm"] = arm, ["domain"] = domain,
            ["pid"] = Environment.ProcessId, ["startedUtc"] = DateTimeOffset.UtcNow.ToString("o"), ["noRetry"] = true,
        }, JsonLine));

        // The construction and the adapters come strictly before the loading; after the loading there are no seeds.
        var (model, adapters) = BuildModel();
        var bindings = Bindings(model, adapters);
        using (var stream = new FileStream(Path.Combine(bundleDir, "S0.weights.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            stream.Position = 0;
            model.LoadCheckpoint(stream);
        }

        // The comparison of all the named weights, shapes and bits with the saved start.
        var preparation = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(bundleDir, "preparation.json")))!;
        var expected = preparation["weight_state_snapshot"].GetProperty("entries").EnumerateArray()
            .ToDictionary(e => e.GetProperty("key").GetString()!, e => e);
        var loaded = NamedWeights(model);
        int keysMatched = 0, shapesMatched = 0, bitsMatched = 0;
        foreach (var weight in loaded)
        {
            if (!expected.TryGetValue(weight.Key, out var entry)) continue;
            keysMatched++;
            if (entry.GetProperty("shape").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual(weight.Shape))
                shapesMatched++;
            if (Convert.FromBase64String(entry.GetProperty("float_bits_base64").GetString()!).AsSpan()
                    .SequenceEqual(weight.Bits))
                bitsMatched++;
        }
        bool weightsMatch = keysMatched == loaded.Count && keysMatched == expected.Count
                            && shapesMatched == loaded.Count && bitsMatched == loaded.Count;

        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portableIn = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(bundleDir, "S0.optimizer.bin")))
                         ?? throw new InvalidOperationException("SHARED_START_UNAVAILABLE: состояние оптимизатора нечитаемо");
        bool optimizerImported = optimizer.TryImportPortableState(bindings, portableIn);
        var portableBack = optimizer.ExportPortableState(bindings);
        bool optimizerRoundTrip = portableBack.Step == portableIn.Step
            && portableBack.Entries.Count == portableIn.Entries.Count
            && portableBack.Entries.Zip(portableIn.Entries).All(pair =>
                   pair.First.Key == pair.Second.Key
                   && pair.First.Dimensions.SequenceEqual(pair.Second.Dimensions)
                   && pair.First.FirstMoment.SequenceEqual(pair.Second.FirstMoment)
                   && pair.First.SecondMoment.SequenceEqual(pair.Second.SecondMoment));

        var restored = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(bundleDir, "S0.rng.json")))!;
        model.RestoreRandomState(restored, new LlmModelRandomStateIdentity(Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral)));
        var recaptured = model.CaptureRandomState(Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), 400);
        bool randomStateMatch = recaptured.FormatVersion == restored.FormatVersion
            && recaptured.Algorithm == restored.Algorithm
            && recaptured.TopologySha256 == restored.TopologySha256
            && recaptured.LoraConfigurationSha256 == restored.LoraConfigurationSha256
            && recaptured.RandomStateStep == restored.RandomStateStep
            && recaptured.Entries.Count == restored.Entries.Count
            && recaptured.Entries.Zip(restored.Entries).All(pair =>
                   pair.First.AdapterKey == pair.Second.AdapterKey
                   && pair.First.StreamDomain == pair.Second.StreamDomain
                   && pair.First.InitializationSeed == pair.Second.InitializationSeed
                   && pair.First.DropoutSeed == pair.Second.DropoutSeed
                   && pair.First.ConsumedCursor == pair.Second.ConsumedCursor);

        // The only factor is switched on in arm B, including both diagnostic runs.
        CausalSelfAttention.UseCausalScoresExperiment = arm == "B";

        var trainer = new Trainer(TrainCfg());
        var before = Rows.Select(row => ReadoutRow(model, row)).ToArray();

        // The measurement window covers exactly four real native updates.
        var order = new[] { Row("T1"), Row("T2"), Row("T1"), Row("T2") };
        CausalSelfAttention.ResetExperimentCounters();
        var process = Process.GetCurrentProcess();
        var watch = new Stopwatch();
        process.Refresh();
        TimeSpan cpuStart = process.TotalProcessorTime;
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        long allocStart = GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        var losses = order.Select(row => trainer.TrainSupervisedNextTokenStep(model, optimizer, FullTokens(row), 1f)).ToArray();
        watch.Stop();
        long allocEnd = GC.GetAllocatedBytesForCurrentThread();
        process.Refresh();
        TimeSpan cpuEnd = process.TotalProcessorTime;
        int gcDelta0 = GC.CollectionCount(0) - gen0;
        int gcDelta1 = GC.CollectionCount(1) - gen1;
        int gcDelta2 = GC.CollectionCount(2) - gen2;
        long eligibleCalls = CausalSelfAttention.ExperimentEligibleForwardCalls;
        long denseDots = CausalSelfAttention.ExperimentDenseCandidateDots;
        long computedDots = CausalSelfAttention.ExperimentComputedDots;
        long lastSeq = CausalSelfAttention.ExperimentLastSeqLen;

        var after = Rows.Select(row => ReadoutRow(model, row)).ToArray();

        var portableAfter = optimizer.ExportPortableState(bindings);
        var finalWeights = NamedWeights(model);
        process.Refresh();

        // The full logits of all positions are saved in a separate file, outside the measurement window.
        var logitsStream = new List<byte>();
        foreach (var readout in before.Concat(after))
            logitsStream.AddRange(FloatBits(readout.AllLogits));
        byte[] logitsBytes = logitsStream.ToArray();
        WriteCreateNew(Path.Combine(armDir, "logits.bin"), logitsBytes);

        var result = new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["arm"] = arm,
            ["domain"] = domain,
            ["utc"] = DateTimeOffset.UtcNow.ToString("o"),
            ["pid"] = Environment.ProcessId,
            ["framework"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["causal_scores_switch"] = CausalSelfAttention.UseCausalScoresExperiment,
            ["shared_start"] = new Dictionary<string, object?>
            {
                ["family_id"] = bundle["family_id"].GetString(),
                ["status"] = bundle["status"].GetString(),
                ["optimizerStep"] = bundle["optimizerStep"].GetInt32(),
                ["acquired_ids"] = bundle["acquired_ids"].EnumerateArray().Select(v => v.GetString()).ToArray(),
            },
            ["restore"] = new Dictionary<string, object?>
            {
                ["weights_match_shared_start"] = weightsMatch,
                ["named_keys_checked"] = keysMatched,
                ["named_keys_expected"] = expected.Count,
                ["shapes_equal"] = shapesMatched,
                ["float_bits_equal"] = bitsMatched,
                ["optimizer_imported"] = optimizerImported,
                ["optimizer_round_trip_identical"] = optimizerRoundTrip,
                ["optimizer_step_after_restore"] = portableIn.Step,
                ["optimizer_keys"] = portableIn.Entries.Select(e => e.Key).ToArray(),
                ["random_state_match"] = randomStateMatch,
                ["trainable_array_count"] = bindings.Count,
            },
            ["before"] = before.Select(ReadoutJson).ToArray(),
            ["after"] = after.Select(ReadoutJson).ToArray(),
            ["online_losses"] = losses,
            ["online_loss_bits"] = losses.Select(BitConverter.SingleToInt32Bits).ToArray(),
            ["train_cost"] = new Dictionary<string, object?>
            {
                ["wall_ms"] = watch.Elapsed.TotalMilliseconds,
                ["allocated_bytes_current_thread"] = allocEnd - allocStart,
                ["process_cpu_ms"] = (cpuEnd - cpuStart).TotalMilliseconds,
                ["gc0"] = gcDelta0, ["gc1"] = gcDelta1, ["gc2"] = gcDelta2,
            },
            ["process_peak_working_set_bytes_context_only"] = process.PeakWorkingSet64,
            ["score_counters_train_window"] = new Dictionary<string, object?>
            {
                ["eligible_forward_calls"] = eligibleCalls,
                ["last_seq_len"] = lastSeq,
                ["dense_candidate_dots"] = denseDots,
                ["computed_dots"] = computedDots,
                ["skipped_dots"] = denseDots - computedDots,
            },
            ["loaded_state_weights"] = WeightDigest(loaded),
            ["final_state"] = new Dictionary<string, object?>
            {
                ["optimizer_step"] = portableAfter.Step,
                ["optimizer_state"] = OptimizerStateJson(portableAfter),
                ["weights"] = WeightDigest(finalWeights),
                ["trainable_weights_changed"] = CombinedWeightSha(finalWeights) != CombinedWeightSha(loaded),
                ["all_values_finite"] = finalWeights.All(w => BitsAreFinite(w.Bits)),
                ["logits_file_sha256"] = Sha256Hex(logitsBytes),
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["updates"] = losses.Length,
                ["training_forward"] = losses.Length,
                ["backward"] = losses.Length,
                ["diagnostic_forward"] = before.Length + after.Length,
                ["training_targets"] = losses.Length * (FullTokens(Row("T1")).Length - 1),
                ["common_updates_here"] = 0,
            },
        };
        WriteJsonCreateNew(Path.Combine(armDir, "result.json"), result);

        Console.WriteLine($"arm={arm} switch={CausalSelfAttention.UseCausalScoresExperiment} " +
                          $"exactBefore={before.Count(r => r.Exact)}/4 exactAfter={after.Count(r => r.Exact)}/4 " +
                          $"calls={eligibleCalls} T={lastSeq} dense={denseDots} computed={computedDots} " +
                          $"wall={watch.Elapsed.TotalMilliseconds:F3}ms alloc={allocEnd - allocStart} " +
                          $"restore[weights={weightsMatch},optimizer={optimizerImported && optimizerRoundTrip},rng={randomStateMatch}]");
        return 0;
    }
}
