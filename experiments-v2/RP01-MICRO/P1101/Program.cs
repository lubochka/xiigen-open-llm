// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P11-PRIMARY-01, subcase P11.1: does the training signal reach back
// to the embedding table.
//
// The statement in human terms. The model reads text byte by byte: each byte is first
// turned into a vector from the embedding table. The question of the experiment: does this
// table itself change when the model is trained, that is, does the backward pass reach it.
//
// One factor, the link "output of the embedding layer → parent table":
//   Arm A is the assigned experimental ablation: the link is broken, so
//             the backward pass cannot reach the table.
//   Arm B is the current product backward pass, where the link exists and the contributions
//             of repeating bytes are added into one row of the table.
//
// In both arms there is exactly one trainable, the embedding table; all the other weights
// and the adapters are frozen, the training material, the order of the lessons, the settings
// of the optimizer and the reading of the panel match completely.
//
// The expectation: A gives exactly a zero change of the table, B gives a nonzero one that
// matches the independent addition oracle. A growth of the accuracy of the answers is not
// required and is not promised.
//
// The traps closed explicitly here:
//   1) the reference sign is computed independently and is written to disk BEFORE the consumer;
//   2) 0 -> 0 is not passed off as training or retention;
//   3) the oracle invents its own numbers and does not take them from the code under check;
//   4) the constancy of the frozen base and of the reference model is proven by fingerprints;
//   5) exceeding the budget is an honest partial result and not a raising of the dose.
//
// The product code, the product tests and the former results are not changed.

using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed to parse numbers in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop; // The supervised training step and its settings live here.
using TrainingLoop.Optimizers; // The AdamW optimizer lives here.
using TrainingLoop.Schedulers; // The learning rate schedule lives here.
using TransformerModel; // The model and the snapshot of its generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P1101Experiment;

/// <summary>The host of experiment P11-PRIMARY-01: the reachability of the embedding table for the training.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P1101"; // The root of the experiment's host.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common start.

    // ── The identifiers pinned straight in the passport ──────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The weights of S0.
    private const int CardOptimizerStep = 400; // The step counter of the donor optimizer.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The source snapshot of the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The text of the set's topology.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The panel reading settings pinned by the passport ───────────────────────────
    private const int ReadoutSeed = 20261028; // One output seed for the whole experiment; with a zero temperature it has no influence.
    private const int ReadoutMaxNewTokens = 1; // Exactly one token of the answer.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const int PlannedStepsPerArm = 4; // Four lessons per arm in the order T1, T2, T1, T2.
    private const int PlannedUpdates = 8; // Eight optimizer updates for both arms.
    private const int PlannedTrainForwards = 8; // Eight training forward passes.
    private const int PlannedTrainBackwards = 8; // Eight training backward passes.
    private const int PlannedGenerations = 16; // Sixteen generations of one token each.
    private const int PlannedScoringForwards = 16; // Sixteen scoring forward passes.
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // ── The full expenditure of the run: the control phases are part of the budget and do not stand beside it ──
    private const int PlannedTotalModelForwards = 59; // Forty main forward passes of the model plus nineteen control ones.
    private const int PlannedTotalModelBackwards = 9; // Eight training backward passes plus one control one.
    private const int PlannedTotalLayerForwards = 3; // Two proofs of the factor and one forward pass of the layer for the oracle.
    private const int PlannedTotalLayerBackwards = 1; // One backward pass of the layer for the oracle.

    // ── The tolerances pinned by the passport and named in advance ─────────────────────────
    private const double MaxAbsoluteTolerance = 1e-5; // The maximal absolute error of a numeric identity.
    private const double MaxRelativeTolerance = 1e-4; // The maximal relative error of a numeric identity.
    private const double NearZeroThreshold = 1e-6; // Below this a value is considered near zero.
    private const double FiniteDifferenceEpsilon = 1e-2; // The perturbation step of the independent brute-force control.
    private const double FiniteDifferenceRelativeTolerance = 0.15d; // The control's own relative tolerance.
    private const double FiniteDifferenceAbsoluteTolerance = 2e-4; // The control's own absolute tolerance.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _generations; // The generations of one token each.
    private static int _scoringForwards; // The scoring forward passes of the panel.
    private static int _trainForwards; // The training forward passes inside the training step.
    private static int _trainBackwards; // The training backward passes inside the training step.
    private static int _updates; // The optimizer calls actually performed.
    private static int _controlModelForwards; // The forward passes of the model in the controls.
    private static int _controlModelBackwards; // The backward passes of the model in the controls.
    private static int _controlLayerForwards; // The forward passes of the embedding layer alone in the controls.
    private static int _controlLayerBackwards; // The backward passes of the embedding layer alone in the controls.
    private static int _tokenPresentations; // The actual presentations of tokens in the lessons.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common writing settings.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main(string[] args)
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        if (args.Length == 1 && string.Equals(args[0], P1101AuditCorrectionR29.ModeName, StringComparison.Ordinal))
            return P1101AuditCorrectionR29.Run(ResultRoot); // The recomputation of the receipt by the saved data: the model is not called.
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (MissingNativeCapabilityException missing) // The missing capability of the product is named exactly.
        {
            Say("ОСТАНОВКА: " + missing.Message); // The human line of the stop in the run log.
            WriteStatus("FAILED", "NOT_EVALUATED", "OPEN", "P1101_MISSING_NATIVE_CAPABILITY", missing.Message, null);
            Console.Error.WriteLine(missing); // The full trace of the stop goes into the error stream.
            return 5; // A nonzero exit code: the needed member of the product is unavailable.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null);
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, two arms, the guards, the independent controls, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.
        var allocatedStart = GC.GetTotalAllocatedBytes(precise: true); // The mark of the total allocations before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[]
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        }; // The files of the start named by the passport.
        var inputManifest = new List<object>(inputNames.Length + 1); // The inventory of the inputs for the machine file of readings.
        inputManifest.Add(new
        {
            name = "bundle.json", // The set's inventory itself.
            path = Bundle + "/bundle.json", // Where it lies.
            declared_sha256 = (string?)null, // The inventory does not declare its own fingerprint.
            actual_sha256 = Sha(File.ReadAllBytes(Bundle + "/bundle.json")), // The actual fingerprint of its bytes.
            matches = true // There is nothing to compare with: this is the very source of the declared fingerprints.
        });
        foreach (var name in inputNames) // Each input is read and compared separately.
        {
            var path = Bundle + "/" + name; // The full path of the input.
            if (!File.Exists(path)) throw new InvalidOperationException("P1101_INPUT_MISSING:" + name); // The input is missing.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P1101_INCOMPATIBLE_INPUT:" + name); // A foreign input.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P1101_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha);
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком паспорта до первого вызова модели");

        // ── 2. The fingerprints of the sources read, before the first model call ─────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The snapshot of the branch tip is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current tip.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_embedding", Root + "/00.TensorCore/Layers/Embedding.cs"), // The embedding layer, the place of the only factor.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The composite model and its forward pass.
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // The supervised training step.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_scheduler", Root + "/04.TrainingLoop/Schedulers/CosineWithWarmup.cs"), // The learning rate schedule.
            ("product_tensor", Root + "/00.TensorCore/Core/Tensor.cs"), // The tensor and the backward pass of the graph.
            ("product_tensor_ops", Root + "/00.TensorCore/Core/TensorOps.cs"), // The operations, the losses and the gradient clipping.
            ("product_parameter", Root + "/00.TensorCore/Layers/Parameter.cs"), // The trainable number array.
            ("product_module", Root + "/00.TensorCore/Layers/Module.cs"), // The registration of the model parameters.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary answer generator.
            ("product_lora_applicator", Root + "/10.LoRA/LoraApplicator.cs"), // The application of the q/v adapters.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("experiment_program", HostRoot + "/Program.cs"), // The experiment's host itself.
            ("experiment_native_access", HostRoot + "/src/NativeAccess.cs"), // The narrow shim to the members of the product.
            ("experiment_ablation", HostRoot + "/src/EmbeddingReachabilityAblation.cs"), // The assigned ablation of arm A.
            ("experiment_oracle", HostRoot + "/src/ScatterAddOracle.cs"), // The independent addition oracle.
            ("experiment_loss_seam", HostRoot + "/src/ProductLossSeam.cs") // The verbatim loss formulas for the control.
        };
        var sourceIdentity = sourceFiles.Select(entry => new
        {
            role = entry.Role, // The role of the file in the experiment.
            path = entry.Path, // Where the file lies.
            sha256 = File.Exists(entry.Path) ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ", // The actual fingerprint.
            bytes = File.Exists(entry.Path) ? new FileInfo(entry.Path).Length : -1L // The file size in bytes.
        }).ToArray();
        WriteText(Path.Combine(ResultRoot, "source-hashes.json"), JsonSerializer.Serialize(new
        {
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            taken_before_first_model_call = true, // The fingerprints are taken before the first access to the model.
            product_copy_made = false, // There is no copy of the product training algorithm in the experiment.
            product_copy_note = "обучение целиком выполняется настоящим Trainer.TrainSupervisedNextTokenStep на настоящей "
                + "LlmModel; в src/ перенесены дословно только две продуктовые формулы потерь (средняя перекрёстная энтропия "
                + "и начальный градиент логитов), чтобы независимый контроль «в лоб» считал тот же скаляр",
            ab_difference = new
            {
                single_factor = "связь «выход слоя вложений → родительская таблица вложений» в обратном проходе",
                arm_a = "слою вложений подсунут необучаемый вид той же таблицы (общее хранилище чисел), поэтому "
                    + "продуктовый Embedding.Forward идёт по своей ветви для незамороженного получателя и создаёт выход "
                    + "без связи с таблицей — это историческое detached-поведение",
                arm_b = "нынешний продуктовый обратный проход: выход связан с таблицей, вклады повторяющихся знаков "
                    + "складываются в одну строку",
                product_sources_unchanged = true, // Not a single product file was edited.
                everything_else_identical = true // Nothing more differs between the arms.
            },
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        }, Json));
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The data of the experiment and the independent reference, written before the consumer ──
        var sourceRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray(); // The donor's bytes of the training rows.
        if (sourceRows.Length != 2) throw new InvalidOperationException("P1101_DONOR_SIZE:" + sourceRows.Length);

        var trainRows = new (string Id, string Prompt, string Chosen, string Rejected)[]
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The first lesson of the passport.
            ("T2", "C# result sign: 4-9 =", "-", "+") // The second lesson of the passport.
        };
        for (var index = 0; index < trainRows.Length; index++) // The lessons must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Chosen, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P1101_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
        var examRows = new (string Id, string Prompt)[]
        {
            ("E1", "C# result sign: 8-3 ="), // The first exam row of the passport.
            ("E2", "C# result sign: 3-8 =") // The second exam row of the passport.
        };

        var allRows = trainRows.Select(r => (r.Id, r.Prompt, Kind: "обучение и удержание"))
            .Concat(examRows.Select(r => (r.Id, r.Prompt, Kind: "экзамен")))
            .ToArray(); // All four rows of the panel.
        var goldPath = Path.Combine(ResultRoot, "gold-oracle.json"); // The path of the independent reference.
        WriteText(goldPath, JsonSerializer.Serialize(new
        {
            rule = "буквальный знак обычной целочисленной разности из самого запроса", // How the reference is computed.
            independent_of_model = true, // The reference does not depend on the model's answer.
            never_passed_into_generation = true, // The reference is not passed into the generation.
            written_before_consumer = true, // The file is created before the consumer.
            rows = allRows.Select(row => new { id = row.Id, prompt = row.Prompt, kind = row.Kind, gold = GoldFor(row.Prompt) }).ToArray()
        }, Json));
        var goldByPrompt = JsonDocument.Parse(File.ReadAllBytes(goldPath)).RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(x => x.GetProperty("prompt").GetString()!, x => x.GetProperty("gold").GetString()!); // The consumer reads the reference from disk.
        Say("независимый эталон записан на диск раньше потребителя и прочитан обратно уже из файла");

        var panel = allRows.Select(row => new PanelSpec(row.Id, row.Prompt, goldByPrompt[row.Prompt], row.Kind)).ToArray();
        if (panel.Length != 4) throw new InvalidOperationException("P1101_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P1101_UNEXPECTED_CODEC:" + codec); // Another codec is another material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P1101_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim inside the experiment's host.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json));
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P1101_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P1101_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The token number of "+".
        var minusTokenId = Ids("-").Single(); // The token number of "-".
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // ── 5. The numeric configuration of the model and the training settings from the description of the set ─
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json")); // The description of the generation.
        var modelBlock = generationDocument.RootElement.GetProperty("model"); // The section of the numeric configuration.
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(), // Vocabulary size.
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(), // Attention window length.
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(), // Hidden layer width.
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(), // Number of layers.
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(), // The number of attention heads.
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(), // The number of key and value heads.
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(), // Width of the fully connected layer.
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(), // Base of the rotary positions.
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle() // Normalization smoothing.
        };
        if (config.VocabSize != 256 || config.ContextLen != 64 || config.HiddenDim != 64 || config.NumLayers != 1
            || config.NumHeads != 4 || config.NumKvHeads != 2 || config.FfnHiddenDim != 176)
            throw new InvalidOperationException("P1101_CONFIG_DIFFERS_FROM_CARD"); // The passport named exactly this configuration.

        var trainingBlock = generationDocument.RootElement.GetProperty("training"); // The section of the set's training settings.
        var optimizerBlock = generationDocument.RootElement.GetProperty("optimizer"); // The section of the set's optimizer settings.
        var trainingConfig = new TrainingConfig
        {
            BatchSize = trainingBlock.GetProperty("batchSize").GetInt32(), // The batch size.
            SeqLen = trainingBlock.GetProperty("seqLen").GetInt32(), // The length of the training sequence.
            MaxLr = trainingBlock.GetProperty("maxLr").GetSingle(), // The upper learning rate.
            MinLr = trainingBlock.GetProperty("minLr").GetSingle(), // The lower learning rate.
            WarmupSteps = trainingBlock.GetProperty("warmup").GetInt32(), // The warm-up of the schedule.
            TotalSteps = trainingBlock.GetProperty("totalSteps").GetInt32(), // The total length of the schedule.
            GradAccumSteps = trainingBlock.GetProperty("gradAccumSteps").GetInt32(), // The gradient accumulation.
            GradClipNorm = trainingBlock.GetProperty("gradClipNorm").GetSingle(), // The gradient norm clipping.
            WeightDecay = trainingBlock.GetProperty("weightDecay").GetSingle(), // The weight decay of the schedule.
            CheckpointDir = ResultRoot, // The supervised training step does not use this folder.
            CheckpointEvery = int.MaxValue, // Checkpoints are not saved in this experiment.
            LogEvery = int.MaxValue // The journal of the product cycle is not used in this experiment.
        };
        if (Math.Abs(trainingConfig.MaxLr - 0.001f) > 0f || Math.Abs(trainingConfig.MinLr - 0.001f) > 0f
            || trainingConfig.WarmupSteps != 0 || Math.Abs(trainingConfig.GradClipNorm - 1f) > 0f
            || Math.Abs(trainingConfig.WeightDecay - 0f) > 0f)
            throw new InvalidOperationException("P1101_TRAINING_SETTINGS_DIFFER_FROM_CARD"); // The passport named LR .001, clipping 1, decay 0.
        var optimizerBeta1 = optimizerBlock.GetProperty("beta1").GetSingle(); // The first coefficient of the moments.
        var optimizerBeta2 = optimizerBlock.GetProperty("beta2").GetSingle(); // The second coefficient of the moments.
        var optimizerDecay = optimizerBlock.GetProperty("weightDecay").GetSingle(); // The weight decay of the optimizer.
        var optimizerEps = optimizerBlock.GetProperty("eps").GetSingle(); // The smoothing of the denominator.
        if (Math.Abs(optimizerDecay - 0f) > 0f)
            throw new InvalidOperationException("P1101_OPTIMIZER_DECAY_NOT_ZERO"); // The guard of arm A needs a zero decay.
        var scheduler = new CosineWithWarmup(
            trainingConfig.WarmupSteps, trainingConfig.TotalSteps, trainingConfig.MaxLr, trainingConfig.MinLr); // The same formula as in the step.
        var scheduledRates = Enumerable.Range(0, PlannedStepsPerArm).Select(step => (double)scheduler.GetLr(step)).ToArray();
        if (scheduledRates.Any(rate => rate != (double)trainingConfig.MaxLr))
            throw new InvalidOperationException("P1101_LEARNING_RATE_NOT_CONSTANT"); // The passport requires a constant rate of .001.
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}"
            + $"/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}; скорость обучения постоянная 0.001");

        // ── 6. The restoration of the common start: separate policies A and B plus the reference ────
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapters of the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P1101_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.
        using (var recorded = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/S0.rng.json")))
        {
            var recordedTopology = recorded.RootElement.GetProperty("TopologySha256").GetString(); // The recorded topology identifier.
            var recordedLora = recorded.RootElement.GetProperty("LoraConfigurationSha256").GetString(); // The recorded adapter identifier.
            if (recordedTopology != topologySha || recordedLora != loraSha)
                throw new InvalidOperationException("P1101_RANDOM_STATE_IDENTITY_MISMATCH"); // The identifiers must match.
        }

        LlmModel BuildModel() // The same assembly of the model for both policies, the reference and the copies of the control.
        {
            LlmModel built; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(SeedBase)) built = new LlmModel(config); // The base is built with the same seed.
            LoraApplicator.ApplySeeded(built, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
            built.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved weights of the start are put on top of the initial values.
            built.RestoreRandomState(randomSnapshot, new LlmModelRandomStateIdentity(topologySha, loraSha)); // The generator is restored.
            return built; // A ready copy of the common start.
        }

        Parameter TableOf(LlmModel model) // The embedding table as a registered trainable array of the model.
        {
            var table = NativeAccess.TokenEmbedding(model).Weight; // The very table that the embedding layer uses.
            if (!model.Parameters().Any(parameter => ReferenceEquals(parameter, table)))
                throw new InvalidOperationException("P1101_TOKEN_EMBEDDING_PARAMETER_NOT_REGISTERED"); // It must be in the model.
            if (table.Value.Shape.Dimensions[0] != config.VocabSize || table.Value.Shape.Dimensions[1] != config.HiddenDim)
                throw new InvalidOperationException("P1101_TOKEN_EMBEDDING_SHAPE_UNEXPECTED"); // The shape must match the passport.
            return table; // The assigned recipient of the lesson.
        }

        void TrainOnlyTable(LlmModel model) // There is exactly one trainable: the embedding table.
        {
            var table = TableOf(model); // The assigned recipient of the lesson.
            foreach (var parameter in model.Parameters())
                parameter.Value.RequiresGrad = ReferenceEquals(parameter, table); // Everything else is frozen.
        }

        var policyA = BuildModel(); // The trainable model of arm A.
        var policyB = BuildModel(); // The trainable model of arm B.
        var reference = BuildModel(); // An immutable reference copy of the original start.
        var oracleModel = BuildModel(); // A separate copy for the independent addition oracle.
        var differenceModel = BuildModel(); // A separate copy for the finite difference control.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.
        TrainOnlyTable(policyA); // In arm A only the embedding table is trainable.
        TrainOnlyTable(policyB); // In arm B only the embedding table is trainable.
        TrainOnlyTable(oracleModel); // The oracle needs a trainable table in order to see its gradient.
        TrainOnlyTable(differenceModel); // The control needs the same trainable table.

        var tableA = TableOf(policyA); // The table of arm A.
        var tableB = TableOf(policyB); // The table of arm B.
        var startTable = tableA.Value.Data.ToArray(); // A snapshot of the table's numbers at the start.
        if (!startTable.SequenceEqual(tableB.Value.Data))
            throw new InvalidOperationException("P1101_ARMS_START_DIFFER"); // Both arms must start from the same numbers.
        var trainableA = policyA.Parameters().Count(p => p.Value.RequiresGrad); // Trainable arrays in arm A.
        var trainableB = policyB.Parameters().Count(p => p.Value.RequiresGrad); // Trainable arrays in arm B.
        if (trainableA != 1 || trainableB != 1)
            throw new InvalidOperationException($"P1101_TRAINABLE_COUNT:{trainableA}/{trainableB}"); // Exactly one trainable.

        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P1101_DONOR_OPTIMIZER_UNREADABLE"); // The donor's moments of the adapters.
        if (donorOptimizer.Step != CardOptimizerStep)
            throw new InvalidOperationException("P1101_DONOR_OPTIMIZER_STEP:" + donorOptimizer.Step); // The passport named step 400.
        Say($"старт восстановлен: обучаемый массив один (таблица вложений), донорский шаг оптимизатора {donorOptimizer.Step} "
            + "сохранён как происхождение и НЕ импортирован — паспорт требует новой эпохи оптимизатора с нулевыми моментами");

        // ── 7. The setting of the only difference between the arms and the direct proof of the fact ───
        var ablationB = EmbeddingReachabilityAblation.KeepNativeLink(); // Arm B stays as it is in the product.
        var ablationA = EmbeddingReachabilityAblation.BreakOutputToTableLink(policyA, tableA); // Arm A receives the ablation.
        var t1Tokens = Ids(trainRows[0].Prompt + trainRows[0].Chosen); // Lesson T1 as a whole: the prompt and the answer without an invented line break.
        var t2Tokens = Ids(trainRows[1].Prompt + trainRows[1].Chosen); // Lesson T2 as a whole.
        if (t1Tokens.Length < 2 || t1Tokens.Length > config.ContextLen + 1)
            throw new InvalidOperationException("P1101_T1_LENGTH:" + t1Tokens.Length); // The length of the lesson must fit into the window.
        var t1Inputs = t1Tokens[..^1]; // The inputs of lesson T1: everything except the last token.
        var t1Targets = t1Tokens[1..]; // The targets of lesson T1: everything except the first token.
        var t2Inputs = t2Tokens[..^1]; // The inputs of lesson T2.
        var linkedInA = EmbeddingReachabilityAblation.OutputIsLinkedToTable(policyA, t1Inputs); // The direct check of arm A.
        _controlLayerForwards++; // This is one forward pass of the embedding layer only.
        var linkedInB = EmbeddingReachabilityAblation.OutputIsLinkedToTable(policyB, t1Inputs); // The direct check of arm B.
        _controlLayerForwards++; // And one more forward pass of the same kind.
        if (linkedInA || !linkedInB)
            throw new InvalidOperationException($"P1101_FACTOR_NOT_INSTALLED:A={linkedInA},B={linkedInB}"); // The factor was not installed.
        Say($"единственный фактор установлен: в плече A выход слоя вложений НЕ связан с таблицей, в плече B связан");

        var reachableRows = t1Inputs.Concat(t2Inputs).Distinct().OrderBy(x => x).ToArray(); // The rows reachable by the lessons.
        var repeatCounts = t1Inputs.Concat(t2Inputs).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count()); // How many times a token was met.
        var repeatedRows = repeatCounts.Count(pair => pair.Value > 1); // How many rows receive more than one contribution.
        Say($"уроки достигают {reachableRows.Length} строк таблицы из {config.VocabSize}; "
            + $"строк с повторяющимися знаками {repeatedRows}; знак «+» среди входов отсутствует: {!reachableRows.Contains(plusTokenId)}");

        // ── 8. The panel BEFORE the training: four readings for each arm ─────────────────
        Readout ReadRow(LlmModel model, PanelSpec spec, string state)
        {
            var generator = new TextGenerator(model, tokenizer); // The product generator on the current state of the model.
            var receipt = generator.GenerateDetailed(
                spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The reading of the answer assigned by the passport.
            _generations++; // One generation of one token.

            var promptIds = Ids(spec.Prompt); // The token ids of the prompt.
            var scored = model.Forward(
                new Tensor(promptIds.Select(id => (float)id).ToArray(), new TensorShape(1, promptIds.Length)),
                training: false); // A scoring forward pass on the same prompt.
            _scoringForwards++; // One conditional forward pass.
            var vocabulary = scored.Shape.Dimensions[2]; // The vocabulary size in the logits.
            var lastPosition = promptIds.Length - 1; // The last position of the prompt decides the next token.
            var lastLogits = new float[vocabulary]; // The logits of the last position.
            Array.Copy(scored.Data, lastPosition * vocabulary, lastLogits, 0, vocabulary); // A copy of the numbers of the last position.
            var logSoftmax = LogSoftmax(lastLogits); // The log probabilities of all the tokens.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new Readout(
                spec.Id, spec.Prompt, spec.Gold, spec.Kind, state, promptIds,
                receipt.Text, string.Equals(receipt.Text, spec.Gold, StringComparison.Ordinal),
                logSoftmax[plusTokenId], logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
                receipt.StopReason, receipt.GeneratedTokenCount);
        }

        var beforeA = panel.Select(spec => ReadRow(policyA, spec, "A:до")).ToArray(); // The panel of arm A before the training.
        var beforeB = panel.Select(spec => ReadRow(policyB, spec, "B:до")).ToArray(); // The panel of arm B before the training.
        for (var index = 0; index < panel.Length; index++) // Both arms start from one state, so they are also read in the same way.
        {
            if (!string.Equals(beforeA[index].GreedyText, beforeB[index].GreedyText, StringComparison.Ordinal)
                || Math.Abs(beforeA[index].LogPlus - beforeB[index].LogPlus) > 0d
                || Math.Abs(beforeA[index].LogMinus - beforeB[index].LogMinus) > 0d)
                throw new InvalidOperationException("P1101_ARMS_BEFORE_PANEL_DIFFER:" + panel[index].Id);
        }
        var startReferenceSha = ParametersHash(reference.Parameters()); // The fingerprint of the reference model before the training.
        var startFrozenShaA = ParametersHash(policyA.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of A.
        var startFrozenShaB = ParametersHash(policyB.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of B.
        var startRngShaA = Sha256Text(JsonSerializer.Serialize(policyA.CaptureRandomState(topologySha, loraSha, 0), Json)); // The generator of A.
        var startRngShaB = Sha256Text(JsonSerializer.Serialize(policyB.CaptureRandomState(topologySha, loraSha, 0), Json)); // The generator of B.
        Say("панель до обучения прочитана обоими плечами и совпала знак в знак");

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            start_bundle = Bundle, // Where the common start is taken from.
            weights_sha256 = weightsSha, // The fingerprint of the start's weights.
            donor_optimizer_step = donorOptimizer.Step, // The donor's step counter, kept as provenance.
            optimizer_epoch = "новая: моменты 0, счётчик шага 0, получатель — только таблица вложений", // The exception of the passport.
            trainable_parameters = new { arm_a = trainableA, arm_b = trainableB }, // Trainable arrays in each arm.
            table_shape = new { rows = config.VocabSize, columns = config.HiddenDim }, // The shape of the embedding table.
            table_coordinates = startTable.Length, // The total count of numbers in the table.
            reachable_rows = reachableRows, // The rows reachable by the lessons.
            reachable_row_count = reachableRows.Length, // How many rows are reachable.
            repeated_rows = repeatedRows, // How many rows receive more than one contribution.
            repeat_counts = repeatCounts.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key.ToString(CultureInfo.InvariantCulture), pair => pair.Value),
            plus_token_id = plusTokenId, // The token number of "+".
            minus_token_id = minusTokenId, // The token number of "-".
            plus_row_is_reachable = reachableRows.Contains(plusTokenId), // Whether the row of the "+" token is reachable.
            lessons = new[]
            {
                new { id = "T1", text = trainRows[0].Prompt + trainRows[0].Chosen, token_ids = t1Tokens, prompt_length = Ids(trainRows[0].Prompt).Length, answer_token_id = Ids(trainRows[0].Chosen).Single() },
                new { id = "T2", text = trainRows[1].Prompt + trainRows[1].Chosen, token_ids = t2Tokens, prompt_length = Ids(trainRows[1].Prompt).Length, answer_token_id = Ids(trainRows[1].Chosen).Single() }
            }, // The exact lessons in token numbers.
            response_mask_note = "назначенный продуктовый шаг Trainer.TrainSupervisedNextTokenStep считает потери по ВСЕЙ "
                + "последовательности следующего знака и не принимает маску ответа; точная граница ответа записана здесь "
                + "(ответ — последний знак, его предсказывает позиция prompt_length-1) и используется при чтении панели",
            scheduled_learning_rates = scheduledRates, // The learning rate by steps.
            optimizer = new { beta1 = optimizerBeta1, beta2 = optimizerBeta2, weight_decay = optimizerDecay, eps = optimizerEps },
            start_hashes = new
            {
                reference = startReferenceSha, // The fingerprint of the reference model.
                frozen_arm_a = startFrozenShaA, // The fingerprint of the frozen base of A.
                frozen_arm_b = startFrozenShaB, // The fingerprint of the frozen base of B.
                rng_arm_a = startRngShaA, // The fingerprint of the generator state of A.
                rng_arm_b = startRngShaB, // The fingerprint of the generator state of B.
                table = Sha(FloatBytes(startTable)) // The fingerprint of the embedding table itself.
            },
            panel_before = beforeA.Concat(beforeB).ToArray() // Both readings of the panel before the training.
        }, Json));

        // ── 9. The training: four lessons per arm in the order T1, T2, T1, T2 ──────────
        var lessonOrder = new[] { (Id: "T1", Tokens: t1Tokens), (Id: "T2", Tokens: t2Tokens), (Id: "T1", Tokens: t1Tokens), (Id: "T2", Tokens: t2Tokens) };
        var steps = new List<StepRecord>(PlannedUpdates); // The records of all eight lessons.

        StepRecord RunStep(string arm, int index, LlmModel model, Parameter table, Trainer trainer, AdamW optimizer, string lessonId, int[] tokens)
        {
            var before = table.Value.Data.ToArray(); // The table's numbers before the lesson.
            _trainForwards++; // The counter is taken at the entry: a refusal of the step must stay visible in the budget.
            _trainBackwards++; // The same order for the backward pass.
            _updates++; // An optimizer call is counted by the call and not by a successful return.
            _tokenPresentations += tokens.Length - 1; // So many tokens are presented to the embedding layer by this lesson.
            var loss = trainer.TrainSupervisedNextTokenStep(model, optimizer, tokens, 1f); // The real product training step.
            var after = table.Value.Data; // The table's numbers after the lesson.
            var changedCoordinates = 0; // How many numbers changed.
            var sumOfSquares = 0d; // The sum of the squares of the changes.
            var maxAbsolute = 0d; // The largest change by absolute value.
            var changedRows = new HashSet<int>(); // Which rows changed.
            for (var position = 0; position < before.Length; position++)
            {
                var delta = (double)after[position] - before[position]; // The change of one number.
                if (delta != 0d)
                {
                    changedCoordinates++; // The number changed.
                    changedRows.Add(position / config.HiddenDim); // The row of this number changed.
                }

                sumOfSquares += delta * delta; // Accumulating the length of the change vector.
                maxAbsolute = Math.Max(maxAbsolute, Math.Abs(delta)); // The worst change.
            }

            return new StepRecord(arm, index, lessonId, tokens.Length, tokens.Length - 1, loss,
                Math.Sqrt(sumOfSquares), maxAbsolute, changedCoordinates, changedRows.Count,
                (double)scheduler.GetLr(index - 1));
        }

        var optimizerA = new AdamW(optimizerBeta1, optimizerBeta2, optimizerDecay, optimizerEps); // A new optimizer epoch of A.
        var optimizerB = new AdamW(optimizerBeta1, optimizerBeta2, optimizerDecay, optimizerEps); // A new optimizer epoch of B.
        var trainerA = new Trainer(trainingConfig); // Arm A has a schedule step counter of its own.
        var trainerB = new Trainer(trainingConfig); // Arm B has a schedule step counter of its own.
        var bindingsA = new[] { new AdamWParameterBinding("base.token_embedding.weight", tableA) }; // The name of the recipient of the lesson in arm A.
        var bindingsB = new[] { new AdamWParameterBinding("base.token_embedding.weight", tableB) }; // The name of the recipient of the lesson in arm B.
        var freshA = optimizerA.ExportPortableState(bindingsA); // The state of optimizer A before the first lesson.
        var freshB = optimizerB.ExportPortableState(bindingsB); // The state of optimizer B before the first lesson.
        if (freshA.Step != 0 || freshA.Entries.Count != 0 || freshB.Step != 0 || freshB.Entries.Count != 0)
            throw new InvalidOperationException("P1101_OPTIMIZER_NOT_FRESH"); // The moments and the counter must be zero.

        for (var index = 0; index < lessonOrder.Length; index++) // Four lessons of arm A.
            steps.Add(RunStep("A", index + 1, policyA, tableA, trainerA, optimizerA, lessonOrder[index].Id, lessonOrder[index].Tokens));
        Say("плечо A: четыре урока выполнены");
        for (var index = 0; index < lessonOrder.Length; index++) // Four lessons of arm B.
            steps.Add(RunStep("B", index + 1, policyB, tableB, trainerB, optimizerB, lessonOrder[index].Id, lessonOrder[index].Tokens));
        Say("плечо B: четыре урока выполнены");

        var finalTableA = tableA.Value.Data.ToArray(); // The numbers of arm A's table after the training.
        var finalTableB = tableB.Value.Data.ToArray(); // The numbers of arm B's table after the training.
        var totalA = SummarizeDelta(startTable, finalTableA, config.HiddenDim); // The outcome of the change of arm A's table.
        var totalB = SummarizeDelta(startTable, finalTableB, config.HiddenDim); // The outcome of the change of arm B's table.
        var stateA = optimizerA.ExportPortableState(bindingsA); // The state of optimizer A after the training.
        var stateB = optimizerB.ExportPortableState(bindingsB); // The state of optimizer B after the training.

        // ── 10. The panel AFTER the training ───────────────────────────────────────────────
        var afterA = panel.Select(spec => ReadRow(policyA, spec, "A:после")).ToArray(); // The panel of arm A after the training.
        var afterB = panel.Select(spec => ReadRow(policyB, spec, "B:после")).ToArray(); // The panel of arm B after the training.
        Say("панель после обучения прочитана обоими плечами");

        // ── 11. The independent oracle of addition over the rows of the table ──────────────────────
        var oracleTable = TableOf(oracleModel); // The table of a separate copy for the oracle.
        oracleTable.ZeroGrad(); // There must be no accumulations.
        var oracleEmbedding = NativeAccess.TokenEmbedding(oracleModel); // The real product embedding layer.
        var oracleIdsTensor = new Tensor(t1Inputs.Select(id => (float)id).ToArray(), new TensorShape(1, t1Inputs.Length));
        var oracleOutput = oracleEmbedding.Forward(oracleIdsTensor); // The real product forward pass of the embedding layer.
        _controlLayerForwards++; // One more forward pass of the embedding layer only.
        var upstream = ScatterAddOracle.Upstream(t1Inputs.Length, config.HiddenDim); // The upstream gradient invented by the oracle.
        oracleOutput.Backward(new Tensor(upstream, oracleOutput.Shape)); // The real product backward pass of the layer.
        _controlLayerBackwards++; // One backward pass of the embedding layer only.
        var oracleActual = oracleTable.Grad is null
            ? new float[startTable.Length]
            : oracleTable.Grad.Data.ToArray(); // The actual gradient of the table from the product.
        var oracleExpected = ScatterAddOracle.Expected(t1Inputs, upstream, config.VocabSize, config.HiddenDim); // The independent expectation.
        var oracle = ScatterAddOracle.Compare(oracleExpected, oracleActual, t1Inputs, config.VocabSize, config.HiddenDim,
            MaxAbsoluteTolerance, MaxRelativeTolerance, NearZeroThreshold); // The comparison with the declared tolerance.
        Say($"независимый оракул сложения: расхождений {oracle.MismatchedCoordinates} из {oracle.ComparedCoordinates}, "
            + $"строк с повторами {oracle.RepeatedIdRows}, отсутствующие строки ровно нулевые: {oracle.AbsentRowsAreExactlyZero}");

        // ── 12. The independent brute-force control: a central finite difference ─────────
        var differenceTable = TableOf(differenceModel); // The table of a separate copy for the control.
        var analytic = ProductLossSeam.AnalyticTableGradient(differenceModel, differenceTable, t1Inputs, t1Targets); // The analytic gradient.
        _controlModelForwards++; // One forward pass of the model.
        _controlModelBackwards++; // One backward pass of the model.
        var busiestRow = t1Inputs.GroupBy(id => id)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).First().Key; // The most frequent token of lesson T1.
        var firstRow = t1Inputs[0]; // The first token of the prompt: it occurs once.
        var digitRow = Ids("9").Single(); // The digit "9" from the body of the prompt.
        var probeCoordinates = new (int Row, int Column, string Why)[]
        {
            (busiestRow, 0, "самый частый знак урока, столбец 0"),
            (busiestRow, 31, "самый частый знак урока, столбец 31"),
            (firstRow, 0, "первый знак запроса, столбец 0"),
            (firstRow, 31, "первый знак запроса, столбец 31"),
            (minusTokenId, 0, "знак «-» внутри запроса, столбец 0"),
            (minusTokenId, 31, "знак «-» внутри запроса, столбец 31"),
            (digitRow, 0, "цифра «9» внутри запроса, столбец 0"),
            (digitRow, 31, "цифра «9» внутри запроса, столбец 31"),
            (plusTokenId, 0, "знак «+» во входах отсутствует: ожидается ровно ноль")
        }; // Nine coordinates pinned in advance; they are not picked by the result.
        if (probeCoordinates.Select(p => p.Row * config.HiddenDim + p.Column).Distinct().Count() != probeCoordinates.Length)
            throw new InvalidOperationException("P1101_FD_COORDINATES_NOT_DISTINCT"); // The coordinates of the control must be different.
        var differences = new List<DifferenceRecord>(probeCoordinates.Length); // The records of the control.
        foreach (var probe in probeCoordinates)
        {
            var index = probe.Row * config.HiddenDim + probe.Column; // The place of the number in the table.
            var original = differenceTable.Value.Data[index]; // The original value of the number.
            differenceTable.Value.Data[index] = (float)(original + FiniteDifferenceEpsilon); // A perturbation to plus.
            var lossPlus = ProductLossSeam.Loss(differenceModel, t1Inputs, t1Targets); // The loss with a perturbation to plus.
            _controlModelForwards++; // One forward pass of the model.
            differenceTable.Value.Data[index] = (float)(original - FiniteDifferenceEpsilon); // A perturbation to minus.
            var lossMinus = ProductLossSeam.Loss(differenceModel, t1Inputs, t1Targets); // The loss with a perturbation to minus.
            _controlModelForwards++; // One more forward pass of the model.
            differenceTable.Value.Data[index] = original; // The number is returned exactly to its place.
            var numeric = (lossPlus - lossMinus) / (2d * FiniteDifferenceEpsilon); // The brute-force derivative.
            var analyticValue = (double)analytic[index]; // The derivative taken by the backward pass.
            var absolute = Math.Abs(numeric - analyticValue); // The absolute divergence.
            var scale = Math.Abs(analyticValue); // The scale of the analytic value.
            var agrees = absolute <= FiniteDifferenceAbsoluteTolerance
                || (scale >= NearZeroThreshold && absolute <= FiniteDifferenceRelativeTolerance * scale); // The control's own tolerance.
            differences.Add(new DifferenceRecord(probe.Row, probe.Column, probe.Why, analyticValue, numeric, absolute,
                scale >= NearZeroThreshold ? absolute / scale : 0d, agrees));
        }
        var differencesAgreed = differences.Count(d => d.Agrees); // How many coordinates agreed.
        Say($"независимая конечная разность: сошлось {differencesAgreed} из {differences.Count} координат "
            + $"при шаге {FiniteDifferenceEpsilon.ToString(CultureInfo.InvariantCulture)} и собственном допуске "
            + $"{FiniteDifferenceRelativeTolerance.ToString(CultureInfo.InvariantCulture)} относительных");

        // ── 13. The guards ─────────────────────────────────────────────────────────────
        var finalReferenceSha = ParametersHash(reference.Parameters()); // The fingerprint of the reference model after everything.
        var finalFrozenShaA = ParametersHash(policyA.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of A.
        var finalFrozenShaB = ParametersHash(policyB.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of B.
        var changedRowsOutsideReachableB = totalB.ChangedRows.Except(reachableRows).OrderBy(x => x).ToArray(); // The extra rows of B.
        var guardArmAZero = totalA.ChangedCoordinates == 0 && finalTableA.SequenceEqual(startTable); // Arm A must not change.
        var guardArmBMoved = totalB.ChangedCoordinates > 0; // Arm B must change.
        var guardArmBRowsConfined = changedRowsOutsideReachableB.Length == 0; // Only the reachable rows changed.
        var guardFrozenIntact = startFrozenShaA == finalFrozenShaA && startFrozenShaB == finalFrozenShaB; // The base is untouched.
        var guardReferenceIntact = startReferenceSha == finalReferenceSha; // The reference is untouched.
        var guardOptimizerA = stateA.Entries.Count == 0; // In arm A the optimizer never created the moments of the table.
        var guardOptimizerB = stateB.Entries.Count == 1; // In arm B the moments of the table appeared.
        var guardPanelAUnchanged = beforeA.Zip(afterA).All(pair =>
            string.Equals(pair.First.GreedyText, pair.Second.GreedyText, StringComparison.Ordinal)
            && pair.First.LogPlus == pair.Second.LogPlus
            && pair.First.LogMinus == pair.Second.LogMinus); // With a zero change of the table the panel must match.
        var totalModelForwards = _trainForwards + _scoringForwards + _generations + _controlModelForwards; // All the forward passes of the model.
        var totalModelBackwards = _trainBackwards + _controlModelBackwards; // All the backward passes of the model.
        var budgetHeld = _updates == PlannedUpdates && _trainForwards == PlannedTrainForwards
            && _trainBackwards == PlannedTrainBackwards && _generations == PlannedGenerations
            && _scoringForwards == PlannedScoringForwards
            && totalModelForwards == PlannedTotalModelForwards && totalModelBackwards == PlannedTotalModelBackwards
            && _controlLayerForwards == PlannedTotalLayerForwards
            && _controlLayerBackwards == PlannedTotalLayerBackwards; // The budget is kept exactly, together with the control phases.
        var elapsedSeconds = Watch.Elapsed.TotalSeconds; // How many seconds the run took.
        var deadlineHeld = elapsedSeconds <= RuntimeDeadlineSeconds; // Whether the run fitted into the time limit.

        var guards = new
        {
            arm_a_table_exactly_unchanged = guardArmAZero, // Guard 2 of the passport.
            arm_b_table_changed = guardArmBMoved, // The training really reached the table.
            arm_b_changed_rows_confined_to_reachable = guardArmBRowsConfined, // Guard 1 of the passport.
            arm_b_rows_outside_reachable = changedRowsOutsideReachableB, // Which rows went beyond the reachable ones.
            repeated_ids_sum_into_one_row = oracle.Agrees && oracle.RepeatedIdRows > 0, // Guard 1 of the passport on the oracle.
            absent_byte_rows_exactly_zero = oracle.AbsentRowsAreExactlyZero, // Guard 1 of the passport: the absent tokens are zero.
            independent_scatter_add_oracle_agrees = oracle.Agrees, // Guard 3 of the passport.
            finite_difference_agreed = differencesAgreed, // How many coordinates agreed by brute force.
            finite_difference_total = differences.Count, // How many coordinates were checked by brute force.
            frozen_base_intact = guardFrozenIntact, // The frozen base did not change.
            reference_intact = guardReferenceIntact, // The reference model did not change.
            optimizer_arm_a_never_created_table_moments = guardOptimizerA, // There was no gradient in arm A at all.
            optimizer_arm_b_created_table_moments = guardOptimizerB, // In arm B the moments of the table appeared.
            arm_a_panel_unchanged = guardPanelAUnchanged, // A zero change of the table does not change the answers.
            budget_held_exactly = budgetHeld, // The budget is kept.
            deadline_held = deadlineHeld // The time limit is kept.
        };

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            single_factor = "связь «выход слоя вложений → родительская таблица вложений» в обратном проходе",
            ablation = new { arm_a = ablationA, arm_b = ablationB }, // What exactly is done in each arm.
            factor_proof = new
            {
                method = "прямой продуктовый вызов Embedding.Forward на входах урока T1; связанный выход требует градиента",
                arm_a_output_linked_to_table = linkedInA, // Arm A: there is no link.
                arm_b_output_linked_to_table = linkedInB // Arm B: there is a link.
            },
            native_members_reached = NativeAccess.ReachedMembers, // Which private members of the product are opened by reflection.
            steps, // All eight lessons with their numbers.
            totals = new { arm_a = totalA, arm_b = totalB }, // The final changes of the table by arms.
            optimizer_after = new
            {
                arm_a = new { step = stateA.Step, moment_entries = stateA.Entries.Count },
                arm_b = new { step = stateB.Step, moment_entries = stateB.Entries.Count, first_moment_l2 = L2(stateB.Entries.SelectMany(e => e.FirstMoment)), second_moment_l2 = L2(stateB.Entries.SelectMany(e => e.SecondMoment)) }
            },
            oracle = new
            {
                independence = "верхний градиент и ожидаемый результат оракул вычислил сам по закреплённому правилу; "
                    + "ни одно число не взято у проверяемого кода",
                tolerance = new { absolute = MaxAbsoluteTolerance, relative = MaxRelativeTolerance, near_zero = NearZeroThreshold },
                result = oracle // The outcome of the comparison.
            },
            finite_difference = new
            {
                method = "центральная конечная разность той же средней перекрёстной энтропии урока T1 на отдельной копии старта",
                epsilon = FiniteDifferenceEpsilon, // The perturbation step.
                own_tolerance = new { relative = FiniteDifferenceRelativeTolerance, absolute = FiniteDifferenceAbsoluteTolerance },
                agreed = differencesAgreed, // How many coordinates agreed.
                total = differences.Count, // How many coordinates were checked.
                coordinates = differences // All the coordinates with their numbers.
            },
            guards // All the guards in one block.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            panel_after = afterA.Concat(afterB).ToArray(), // Both readings of the panel after the training.
            final_hashes = new
            {
                reference = finalReferenceSha, // The fingerprint of the reference model.
                frozen_arm_a = finalFrozenShaA, // The fingerprint of the frozen base of A.
                frozen_arm_b = finalFrozenShaB, // The fingerprint of the frozen base of B.
                rng_arm_a = Sha256Text(JsonSerializer.Serialize(policyA.CaptureRandomState(topologySha, loraSha, 0), Json)),
                rng_arm_b = Sha256Text(JsonSerializer.Serialize(policyB.CaptureRandomState(topologySha, loraSha, 0), Json)),
                table_arm_a = Sha(FloatBytes(finalTableA)), // The fingerprint of arm A's table.
                table_arm_b = Sha(FloatBytes(finalTableB)) // The fingerprint of arm B's table.
            },
            table_change = new { arm_a = totalA, arm_b = totalB } // The final changes of the table.
        }, Json));

        var cpuMilliseconds = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the work.
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedStart; // How many bytes were allocated during the work.
        process.Refresh(); // The refresh of the process counters before the peak is read.
        var peakWorkingSet = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(new
        {
            budget = new
            {
                planned = new
                {
                    steps_per_arm = PlannedStepsPerArm, updates = PlannedUpdates, train_forwards = PlannedTrainForwards,
                    train_backwards = PlannedTrainBackwards, generations = PlannedGenerations, scoring_forwards = PlannedScoringForwards,
                    warmup_runs = 0, repeat_runs = 0
                },
                actual = new
                {
                    updates = _updates, train_forwards = _trainForwards, train_backwards = _trainBackwards,
                    generations = _generations, scoring_forwards = _scoringForwards,
                    token_presentations = _tokenPresentations, warmup_runs = 0, repeat_runs = 0
                },
                control_calls_outside_training_and_panel = new
                {
                    note = "обязательные сторожа паспорта: доказательство фактора, независимый оракул сложения и "
                        + "независимая конечная разность; к дозе обучения они не относятся и в основной бюджет не включены",
                    model_forwards = _controlModelForwards, model_backwards = _controlModelBackwards,
                    embedding_layer_forwards = _controlLayerForwards, embedding_layer_backwards = _controlLayerBackwards
                },
                held_exactly = budgetHeld // The budget is kept exactly.
            },
            training_losses = steps.Select(step => new { arm = step.Arm, index = step.Index, lesson = step.RowId, loss = step.Loss, learning_rate = step.LearningRate }).ToArray(),
            table_change = new { arm_a = totalA, arm_b = totalB }, // The change of the table by arms.
            panel = new
            {
                before = beforeA.Concat(beforeB).ToArray(), // The panel before the training.
                after = afterA.Concat(afterB).ToArray(), // The panel after the training.
                correct_before = new { arm_a = beforeA.Count(r => r.GreedyCorrect), arm_b = beforeB.Count(r => r.GreedyCorrect) },
                correct_after = new { arm_a = afterA.Count(r => r.GreedyCorrect), arm_b = afterB.Count(r => r.GreedyCorrect) },
                total_rows = panel.Length // How many rows are in the panel.
            },
            cost = new
            {
                wall_milliseconds = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_milliseconds = cpuMilliseconds, // The processor time of the run.
                peak_working_set_bytes = peakWorkingSet, // The working set peak of the process.
                allocated_bytes = allocated, // The total allocations of the run.
                managed_heap_bytes_at_end = GC.GetTotalMemory(false) // The managed heap at the end.
            },
            guards // The same guards next to the metrics.
        }, Json));

        // ── 14. The acceptance document of the attempt ───────────────────────────────────────────
        // The verdict is assembled by the common builder: each mandatory control affects the outcome,
        // and the local conclusion of the oracle lives separately from the common "all the checks are accepted".
        var executionStatus = budgetHeld && deadlineHeld ? "COMPLETED" : "PARTIAL"; // The execution of the experiment.
        P1101PanelAnswer[] Answers(Readout[] rows) => rows
            .Select(row => new P1101PanelAnswer { RowId = row.Id, Kind = row.Kind, Gold = row.Gold, Produced = row.GreedyText })
            .ToArray(); // The panel answers in a form understandable to the builder of the receipt.
        int Effective(string arm) => steps.Count(step => step.Arm == arm && step.ChangedCoordinates > 0); // The effective changes.
        var beforePanelsAgree = beforeA.Zip(beforeB).All(pair =>
            string.Equals(pair.First.Id, pair.Second.Id, StringComparison.Ordinal)
            && string.Equals(pair.First.GreedyText, pair.Second.GreedyText, StringComparison.Ordinal)); // Compared by the answers.
        var receipt = P1101DiagnosticReceipt.Build(new P1101DiagnosticObservation
        {
            ExperimentId = "P11-PRIMARY-01", // Whose run this is.
            ExecutionStatus = executionStatus, // How it is executed.
            ArmA = new P1101ArmObservation
            {
                Arm = "A", Before = Answers(beforeA), After = Answers(afterA), // The panel of the assigned ablation.
                OptimizerCalls = steps.Count(step => step.Arm == "A"), EffectiveUpdates = Effective("A"),
                ChangedCoordinates = totalA.ChangedCoordinates, FrozenBaseIntact = startFrozenShaA == finalFrozenShaA
            },
            ArmB = new P1101ArmObservation
            {
                Arm = "B", Before = Answers(beforeB), After = Answers(afterB), // The panel of the product backward pass.
                OptimizerCalls = steps.Count(step => step.Arm == "B"), EffectiveUpdates = Effective("B"),
                ChangedCoordinates = totalB.ChangedCoordinates, FrozenBaseIntact = startFrozenShaB == finalFrozenShaB
            },
            Controls = new P1101ControlObservation
            {
                ScatterOracleAgrees = oracle.Agrees, // The independent addition oracle.
                AbsentRowsExactlyZero = oracle.AbsentRowsAreExactlyZero, // The rows of the absent tokens are exactly zero.
                RepeatedIdRows = oracle.RepeatedIdRows, // How many rows received a repeated contribution.
                FiniteDifferenceAgreed = differencesAgreed, // The coordinates of the brute-force control that agreed.
                FiniteDifferenceTotal = differences.Count, // The coordinates of the brute-force control that were checked.
                ArmBChangedRowsConfined = guardArmBRowsConfined, // Only the reachable rows changed.
                ReferenceIntact = guardReferenceIntact, // The reference model is intact.
                BeforePanelsAgreeAcrossArms = beforePanelsAgree // The panels before the training matched character for character.
            },
            Budget = new P1101BudgetObservation
            {
                TrainForwards = _trainForwards, TrainBackwards = _trainBackwards, // The training passes.
                Generations = _generations, ScoringForwards = _scoringForwards, // The reading of the panel.
                ControlModelForwards = _controlModelForwards, ControlModelBackwards = _controlModelBackwards,
                ControlLayerForwards = _controlLayerForwards, ControlLayerBackwards = _controlLayerBackwards,
                DeadlineHeld = deadlineHeld // The time limit is kept.
            },
            ExpectedBudget = new P1101BudgetExpectation
            {
                TotalModelForwards = PlannedTotalModelForwards, TotalModelBackwards = PlannedTotalModelBackwards,
                TotalLayerForwards = PlannedTotalLayerForwards, TotalLayerBackwards = PlannedTotalLayerBackwards
            }
        });
        WriteText(Path.Combine(ResultRoot, "terminal-receipt.json"), JsonSerializer.Serialize(receipt, Json)); // The receipt separately.
        var learningValidity = receipt.ArmB.LearningQualification; // The qualification of the assigned recipient of the lesson.
        var hypothesisStatus = receipt.HypothesisStatus; // The outcome of the hypothesis: only with all the controls accepted.
        var hypothesisHolds = receipt.AllMandatoryControlsAccepted; // One failure of a mandatory control lowers the outcome.
        WriteStatus(executionStatus, learningValidity, hypothesisStatus, null, null, new
        {
            terminal_receipt = receipt, // The separate claims of the acceptance.
            guards, // All the guards.
            arm_a_changed_coordinates = totalA.ChangedCoordinates, // How many numbers changed in arm A.
            arm_b_changed_coordinates = totalB.ChangedCoordinates, // How many numbers changed in arm B.
            arm_b_changed_rows = totalB.ChangedRows.Length, // How many rows changed in arm B.
            reachable_rows = reachableRows.Length, // How many rows are reachable by the lessons.
            table_coordinates = startTable.Length, // The total count of numbers in the table.
            oracle_mismatched = oracle.MismatchedCoordinates, // The divergences of the oracle.
            finite_difference_agreed = differencesAgreed, // The coordinates that agreed by brute force.
            finite_difference_total = differences.Count, // The coordinates checked by brute force.
            panel_correct_after = new { arm_a = afterA.Count(r => r.GreedyCorrect), arm_b = afterB.Count(r => r.GreedyCorrect) },
            wall_milliseconds = Watch.Elapsed.TotalMilliseconds // The time of the run.
        });

        Say($"итог: плечо A изменило {totalA.ChangedCoordinates} чисел таблицы, плечо B — {totalB.ChangedCoordinates} "
            + $"в {totalB.ChangedRows.Length} строках; исполнение {executionStatus}, учебная квалификация {learningValidity}, "
            + $"гипотеза {hypothesisStatus}");
        return hypothesisHolds && executionStatus == "COMPLETED" ? 0 : 6; // A zero exit code only with a full success.
    }

    /// <summary>The outcome of the table's change: how many numbers and rows moved and by how much.</summary>
    private static DeltaSummary SummarizeDelta(float[] before, float[] after, int hiddenDim)
    {
        var changedCoordinates = 0; // How many numbers changed.
        var sumOfSquares = 0d; // The sum of the squares of the changes.
        var maxAbsolute = 0d; // The largest change by absolute value.
        var changedRows = new SortedSet<int>(); // Which rows changed.
        for (var position = 0; position < before.Length; position++)
        {
            var delta = (double)after[position] - before[position]; // The change of one number.
            if (delta != 0d)
            {
                changedCoordinates++; // The number changed.
                changedRows.Add(position / hiddenDim); // The row of this number changed.
            }

            sumOfSquares += delta * delta; // Accumulating the length of the change vector.
            maxAbsolute = Math.Max(maxAbsolute, Math.Abs(delta)); // The worst change.
        }

        return new DeltaSummary(before.Length, changedCoordinates, changedRows.Count, Math.Sqrt(sumOfSquares),
            maxAbsolute, changedRows.ToArray());
    }

    /// <summary>The length of a vector of numbers, needed to describe the optimizer moments.</summary>
    private static double L2(IEnumerable<float> values)
        => Math.Sqrt(values.Sum(value => (double)value * value));

    /// <summary>The bytes of an array of numbers for the fingerprint of the table's state.</summary>
    private static byte[] FloatBytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)]; // A buffer for all the numbers.
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length); // The numbers are carried over as they are.
        return bytes; // The ready bytes for the fingerprint.
    }

    /// <summary>The acceptance document of the attempt: the separate execution, training qualification and hypothesis.</summary>
    private static void WriteStatus(
        string executionStatus, string learningValidity, string hypothesisStatus,
        string? errorCode, string? errorMessage, object? evidence)
    {
        WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P11-PRIMARY-01", // The identifier of the experiment.
            subcase = "P11.1", // The assigned subcase.
            queue_position = "Q012", // Row twelve of the queue.
            host = HostRoot, // The experiment's host.
            results = ResultRoot, // The folder of the attempt.
            execution_status = executionStatus, // The execution.
            learning_validity = learningValidity, // The training qualification.
            hypothesis_status = hypothesisStatus, // The outcome of the hypothesis.
            error_code = errorCode, // The refusal code, if there was one.
            error_message = errorMessage, // The refusal text, if there was one.
            wall_milliseconds = Watch.Elapsed.TotalMilliseconds, // The time by the moment of the writing.
            counters = new
            {
                updates = _updates, train_forwards = _trainForwards, train_backwards = _trainBackwards,
                generations = _generations, scoring_forwards = _scoringForwards,
                control_model_forwards = _controlModelForwards, control_model_backwards = _controlModelBackwards,
                control_layer_forwards = _controlLayerForwards, control_layer_backwards = _controlLayerBackwards,
                token_presentations = _tokenPresentations
            },
            evidence // Compressed evidence for a quick reading.
        }, Json));
    }

    /// <summary>A human line of the run journal.</summary>
    private static void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

    /// <summary>The fingerprint of the bytes in lower-case hexadecimal characters.</summary>
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of the text in the UTF-8 encoding without a byte order mark.</summary>
    private static string Sha256Text(string literal) => Sha(new UTF8Encoding(false).GetBytes(literal));

    /// <summary>The independent reference for prompts of the form "C# result sign: A-B =".</summary>
    private static string GoldFor(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this profile.
        const string tail = " ="; // The unchanging tail of the prompt of this profile.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P1101_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P1101_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        var difference = left - right; // An ordinary integer difference.
        return difference > 0 ? "+" : difference < 0 ? "-" : "0"; // The donor recorded the sign as a single character.
    }

    /// <summary>The log-probabilities of all the tokens of the vocabulary from the numbers already obtained.</summary>
    private static double[] LogSoftmax(float[] logits)
    {
        var max = logits.Select(v => (double)v).Max(); // The largest number, for the stability of the computation.
        var sum = logits.Sum(v => Math.Exp(v - max)); // The sum of the shifted exponentials.
        var logSum = max + Math.Log(sum); // The logarithm of the normalising sum.
        return logits.Select(v => v - logSum).ToArray(); // The log probability of each token.
    }

    /// <summary>The fingerprint of a set of parameters: the shape and all the values in the declared order.</summary>
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream(); // Buffer for the shapes and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // Binary write without conversions.
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank); // Number of axes of the array.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension); // Length of each axis.
            foreach (var value in parameter.Value.Data) writer.Write(value); // All the numbers of the array.
        }

        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    /// <summary>Writing text: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.TrimEnd())
            .ToArray(); // Any line breaks are converted to LF, trailing spaces are removed.
        var body = string.Join("\n", lines).TrimEnd('\n'); // Extra empty lines at the end are removed.
        File.WriteAllText(path, body.Length == 0 ? string.Empty : body + "\n", new UTF8Encoding(false));
    }

    /// <summary>The description of one row of the readout panel.</summary>
    private sealed record PanelSpec(string Id, string Prompt, string Gold, string Kind);

    /// <summary>One reading of the panel: what was asked, what was received and how confidently.</summary>
    private sealed record Readout(
        string Id, string Prompt, string Gold, string Kind, string State,
        int[] PromptTokenIds, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount);

    /// <summary>One lesson: what was taught and how far the table moved.</summary>
    private sealed record StepRecord(
        string Arm, int Index, string RowId, int TokenCount, int InputCount, float Loss,
        double TableDeltaL2, double TableMaxAbsoluteDelta, int ChangedCoordinates, int ChangedRows,
        double LearningRate);

    /// <summary>The final change of the embedding table.</summary>
    private sealed record DeltaSummary(
        int TotalCoordinates, int ChangedCoordinates, int ChangedRowCount,
        double DeltaL2, double MaxAbsoluteDelta, int[] ChangedRows);

    /// <summary>One coordinate of the independent brute-force control.</summary>
    private sealed record DifferenceRecord(
        int Row, int Column, string Why, double Analytic, double Numeric,
        double AbsoluteDifference, double RelativeDifference, bool Agrees);
}
