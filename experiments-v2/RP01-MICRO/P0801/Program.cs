// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P08-PRIMARY-01, subcase P08.3: the order of cutting off the candidates when an answer is output.
//
// The statement in human terms. The model outputs one next token: "+" or "-".
// Before the output the list of candidates is cut by two rules: "keep the K most
// probable ones" and "keep the most probable ones until their total probability
// reaches p". Today in the product these two rules are joined by an "else": if K
// is set, the p rule is not applied at all. The experiment compares this order with
// a sequential one: first K, then the renormalisation, then p on the remainder.
//
// One factor:
//   Arm A is the real product sampling function, called as it is.
//   Arm B is its narrow copy with a single edit of the order of the filters.
// The same are: the trained state after four training steps, the logits themselves,
// temperature 1, K = 2, p = 0.6, the random seed 20261027, the text tokenizer,
// the parsing of the answer. The greedy output at temperature 0 does not change and serves as the control.
//
// The training part is mandatory and is performed ONCE before the split into arms:
// the restoration of the common trained start (the weights, the optimizer moments with the counter
// 400 and the generator state), then exactly four real training steps in the order
// T1, T2, T1, T2 up to the counter 404. Preference training is not performed here.
//
// The traps closed explicitly here:
//   1) the reference of the right answer is computed independently and written to disk
//      BEFORE its consumer appears; it is not passed into the generation;
//   2) 0 -> 0 is not passed off as training or retention;
//   3) the difference in the composition of the kept candidates and the difference in the token actually
//      output are two different axes, they are not mixed;
//   4) the distribution restored for the report is compared with the real sampling
//      function; a divergence is a refusal of the experiment.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using P0801Bridge; // The bridge to the closed product entries of token sampling.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop; // The product teacher and its settings live here.
using TrainingLoop.Optimizers; // AdamW and its portable state live here.
using TransformerModel; // The model and the snapshot of its generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0801Experiment;

/// <summary>The host of experiment P08-PRIMARY-01: one training, two output arms, one control.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0801"; // The root of the experiment's host.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common trained start.

    // ── The identifiers pinned straight in the passport ──────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The S0 weights from the passport.
    private const int CardOptimizerStep = 400; // The optimizer step counter from the passport.
    private const int StepsAfterTraining = 404; // The step counter after four training steps.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The source snapshot named by the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The settings of the comparison of the arms pinned by the passport ────────────
    private const int SamplingSeed = 20261027; // One random seed for all the samplings of both arms.
    private const float ArmTemperature = 1.0f; // The output temperature in both arms.
    private const int ArmTopK = 2; // How many of the most probable candidates the first rule keeps.
    private const float ArmTopP = 0.6f; // What total probability the second rule gathers.
    private const int ReadoutMaxNewTokens = 1; // Exactly one answer token, as the passport requires.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const int PlannedModelForwards = 12; // 4 readings before + 4 training passes + 4 readings after.
    private const int PlannedBackwards = 4; // One backward pass per training step.
    private const int PlannedUpdates = 4; // Exactly four real training steps.
    private const int PlannedSamples = 12; // 8 actual outputs of the arms and 4 component ones.
    private const int PlannedGreedyBefore = 4; // Four greedy outputs before the training.
    private const int PlannedBootstrapRuns = 0; // There are no repeated runs for estimating the spread.
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // ── The training recipe H64-RD pinned by program 36 ──────────────────────────────
    private const float LearningRate = 1e-3f; // The constant learning rate.
    private const int TrainerTotalSteps = 404; // The total number of steps in the teacher's settings.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _modelForwards; // How many forward passes of the model in all.
    private static int _forwardsBefore; // The forward passes of the readings before the training.
    private static int _forwardsTraining; // The forward passes of the training steps.
    private static int _forwardsAfter; // The forward passes of the readings after the training.
    private static int _backwards; // The backward passes of the training steps.
    private static int _updates; // The optimizer updates actually applied.
    private static int _samplesArms; // The actual outputs of the arms on the model's logits.
    private static int _samplesComponent; // The actual component samplings on artificial logits.
    private static int _greedyBefore; // The greedy outputs before the training.
    private static int _greedyAfter; // The greedy outputs after the training (from the same passes).

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common writing settings.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null); // The acceptance document records the refusal.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the training, the reads, two arms, the control, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[] // The start files named by the passport, plus the donor's bytes and the description of the generation.
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        };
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
            if (!File.Exists(path)) throw new InvalidOperationException("P0801_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P0801_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P0801_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The fingerprints of the sources read, before the first model call ─────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current branch tip.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_sampler", Root + "/09.Inference/Sampler.cs"), // The product mechanism under check: the order of the filters.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The seam of the generator and the reading of the logits.
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // The real training step.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The model itself and its checkpoint.
            ("experiment_bridge", HostRoot + "/src/P0801SamplerBridge.cs"), // The bridge of the experiment to the closed entries.
            ("experiment_arm_b", HostRoot + "/src/B/P0801SequentialTopKTopPSampler.cs"), // The only place where the arms diverge.
            ("experiment_diagnostics", HostRoot + "/src/P0801FilterDiagnostics.cs"), // The restoration of the distribution for the report.
            ("experiment_program", HostRoot + "/Program.cs") // The experiment's host itself.
        };
        var sourceIdentity = sourceFiles.Select(entry => new
        {
            role = entry.Role, // The role of the file in the experiment.
            path = entry.Path, // Where the file lies.
            sha256 = File.Exists(entry.Path) ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ", // The actual fingerprint of the bytes.
            bytes = File.Exists(entry.Path) ? new FileInfo(entry.Path).Length : -1L // The file size in bytes.
        }).ToArray();
        WriteText(Path.Combine(ResultRoot, "source-hashes.json"), JsonSerializer.Serialize(new
        {
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            taken_before_first_model_call = true, // The fingerprints are taken before the first access to the model.
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        }, Json));
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The exact text of the only factor: diff A -> B ───────────────────────
        var diffText = BuildOneFactorDiff(); // The blocks are read from the real files and are not invented.
        WriteText(Path.Combine(ResultRoot, "one-factor.diff"), diffText); // The text of the difference is saved before the training.
        Say("точный текст различия плеч записан в one-factor.diff и взят из настоящих файлов");

        // ── 4. The data of the experiment and the independent reference, written before the consumer ──
        var trainRows = new (string Id, string Prompt, string Answer)[]
        {
            ("T1", "C# result sign: 9-4 =", "+"), // The first training row of the passport.
            ("T2", "C# result sign: 4-9 =", "-") // The second training row of the passport.
        };
        var examRows = new (string Id, string Prompt, string Answer)[]
        {
            ("E1", "C# result sign: 8-3 =", "+"), // The first exam row of the passport.
            ("E2", "C# result sign: 3-8 =", "-") // The second exam row of the passport.
        };
        var donorRows = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")) // The rows of the set's donor.
            .RootElement.GetProperty("rows").EnumerateArray()
            .Select(row => (
                Id: row.GetProperty("id").GetString()!,
                Prompt: row.GetProperty("prompt").GetString()!,
                Answer: row.GetProperty("answer").GetString()!))
            .ToArray();
        if (donorRows.Length != 2) throw new InvalidOperationException("P0801_DONOR_SIZE:" + donorRows.Length); // There are exactly two donor rows.
        for (var index = 0; index < trainRows.Length; index++) // The training rows must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != donorRows[index].Id
                || !string.Equals(trainRows[index].Prompt, donorRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Answer, donorRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P0801_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }

        var allRows = trainRows.Select(r => (r.Id, r.Prompt, Kind: "обучение и удержание"))
            .Concat(examRows.Select(r => (r.Id, r.Prompt, Kind: "экзамен")))
            .ToArray();
        // The reference is computed from the prompt itself by an ordinary integer difference and is NEVER
        // taken from the model's answer. It is written to disk before its consumer
        // appears, and is read back already from disk.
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
        if (panel.Length != 4) throw new InvalidOperationException("P0801_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        // ── 5. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P0801_UNEXPECTED_CODEC:" + codec); // A different codec would mean different material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P0801_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the experiment's host.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0801_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P0801_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The number of the token "+": the answer must be one token.
        var minusTokenId = Ids("-").Single(); // The number of the token "-": the answer must be one token.
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // ── 6. The numeric configuration of the model from the description of the set ──
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json")); // The description of the set's generation.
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
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}");

        // ── 7. Restoring the common trained start: the weights, the moments, the generator ──
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings from the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of snapshot identifiers.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P0801_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.

        LlmModel model; // The model is declared outside the seed block so as to live on.
        using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
        LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
        model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
        model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.

        var bindings = AdapterBindings(model); // The bindings of the moments are built by the adapters actually attached.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // The optimizer with the settings of the passport.
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P0801_OPTIMIZER_STATE_UNREADABLE"); // The saved moments and step counter.
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException("P0801_OPTIMIZER_IMPORT_REFUSED"); // Without the moments this is not a continuation of the training.
        if (portable.Step != CardOptimizerStep)
            throw new InvalidOperationException("P0801_OPTIMIZER_STEP_DIFFERS:" + portable.Step); // The passport named step 400.

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The arrays that may be changed.
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray(); // The frozen arrays of the base.
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("P0801_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        var trainableBeforeSha = ParametersHash(trainable); // The fingerprint of the trainable arrays before the training.
        var frozenBeforeSha = ParametersHash(frozen); // The fingerprint of the frozen arrays before the training.
        var namedBefore = CopyNamed(model); // Full copies of the named trainable numbers before the training.
        var momentsBefore = optimizer.ExportPortableState(bindings); // The moments before the training with the counter 400.
        Say($"старт восстановлен: обучаемых массивов {trainable.Length}, замороженных {frozen.Length}, счётчик шага оптимизатора {portable.Step}");

        // ── 8. Four readings BEFORE the training: one forward pass per row ──────────
        Readout ReadRow(PanelSpec spec, string stage)
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                spec.Prompt, ReadoutMaxNewTokens, 0f, 0, 1f, SamplingSeed, null, CancellationToken.None); // One token, greedily, without cut-offs.
            var forwards = produced.PrefillForwardCalls + produced.DecodeForwardCalls; // How many forward passes the reading cost.
            _modelForwards += forwards; // The overall counter of forward passes.
            if (stage == "before") { _forwardsBefore += forwards; _greedyBefore++; } // The reading before the training.
            else { _forwardsAfter += forwards; _greedyAfter++; } // The reading after the training.

            var logits = produced.Decision.Logits.ToArray(); // The very logits from which the choice is made.
            var promptIds = produced.Decision.PromptTokenIds.ToArray(); // The token numbers of the prompt.
            var greedyId = produced.Decision.SelectedTokenId; // The greedy choice at temperature 0.
            var greedyText = produced.Receipt.Text; // The decoding by the real text tokenizer.
            var logSoftmax = LogSoftmax(logits); // The log-probabilities of all 256 tokens.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new Readout(spec.Id, spec.Prompt, spec.Gold, spec.Kind, promptIds, logits, greedyId, greedyText,
                greedyText == spec.Gold, logSoftmax[plusTokenId], logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
                produced.Receipt.StopReason, produced.Receipt.GeneratedTokenCount, forwards);
        }

        Say("четыре чтения до обучения: жадный ответ и логиты снимаются одним и тем же проходом");
        var before = panel.Select(spec => ReadRow(spec, "before")).ToArray(); // The panel before the training.
        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "BEFORE-TRAINING", // The designation of the stage.
            optimizer_step = portable.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableBeforeSha, // The fingerprint of the trainable numbers at this stage.
            readout_settings = new { max_new_tokens = ReadoutMaxNewTokens, temperature = 0f, top_k = 0, top_p = 1f, verified_eos_token = (int?)null, seed = SamplingSeed },
            rows = before.Select(ReadoutJson).ToArray() // The four rows of the reading.
        }, Json));
        foreach (var row in before) // Each reading is named in the log on a separate line.
            Say($"до обучения {row.Id}: жадный ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}");

        // ── 9. The training section: exactly four real steps T1, T2, T1, T2 ─────────
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, // One row per step.
            SeqLen = 64, // The window length matches the model's context length.
            WarmupSteps = 0, // There is no warm-up.
            TotalSteps = TrainerTotalSteps, // The total number of steps, as in the recipe.
            MaxLr = LearningRate, // The constant learning rate.
            MinLr = LearningRate, // The same lower bound: the rate does not drop.
            GradClipNorm = 1f, // The limit on the gradient length.
            GradAccumSteps = 1, // There is no gradient accumulation.
            WeightDecay = 0f // The weight decay is switched off.
        });
        var sequences = trainRows.Select(row => Ids(row.Prompt + row.Answer)).ToArray(); // The bytes of the prompt and the answer together.
        var trainOrder = new[] { 0, 1, 0, 1 }; // The order of the rows: T1, T2, T1, T2.
        var losses = new float[PlannedUpdates]; // The losses of the four steps.
        var trainWatch = new Stopwatch(); // The time of precisely the training section.
        var allocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the training.
        var trainCpuBefore = process.TotalProcessorTime; // The processor time before the training.
        Say("учебный участок: четыре настоящих шага обычного учительского обучения в порядке T1, T2, T1, T2");
        trainWatch.Start();
        for (var step = 0; step < PlannedUpdates; step++) // Exactly four steps, without tuning and without top-ups.
        {
            losses[step] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[trainOrder[step]], weight: 1f);
            _updates++; // One more optimizer update is applied.
            _backwards++; // One more backward pass is performed.
            _forwardsTraining++; // One more training forward pass is performed.
            _modelForwards++; // The overall counter of forward passes.
        }
        trainWatch.Stop();
        process.Refresh(); // Refreshing the process readings after the training.
        var trainCpuMs = (process.TotalProcessorTime - trainCpuBefore).TotalMilliseconds; // The processor time of the training.
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - allocationsBefore; // The memory allocations over the training.
        for (var step = 0; step < losses.Length; step++) // Each loss is named on a separate line of the log.
            Say($"учебный шаг {step + 1} из {PlannedUpdates} на строке {trainRows[trainOrder[step]].Id}: потеря {losses[step].ToString("F6", CultureInfo.InvariantCulture)}");

        var trainableAfterSha = ParametersHash(trainable); // The fingerprint of the trainable arrays after the training.
        var frozenAfterSha = ParametersHash(frozen); // The fingerprint of the frozen arrays after the training.
        var namedAfter = CopyNamed(model); // The copies of the named trainable numbers after the training.
        var momentsAfter = optimizer.ExportPortableState(bindings); // The moments after the training with the counter 404.
        if (momentsAfter.Step != StepsAfterTraining)
            throw new InvalidOperationException("P0801_OPTIMIZER_STEP_AFTER_UNEXPECTED:" + momentsAfter.Step); // The counter must reach 404.
        var actualParameterWrite = trainableBeforeSha != trainableAfterSha; // A real write into the trainable arrays.
        var frozenUnchanged = frozenBeforeSha == frozenAfterSha; // The frozen arrays must stay the same.
        if (!frozenUnchanged) throw new InvalidOperationException("P0801_FROZEN_STATE_CHANGED"); // A change of the base is a refusal.
        var weightDeltas = namedBefore.Select((entry, index) => new
        {
            name = entry.Key, // The name of the trainable array.
            max_absolute_delta = entry.Value.Zip(namedAfter[index].Value).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max(), // The largest shift of a number.
            changed = !entry.Value.SequenceEqual(namedAfter[index].Value) // Whether the array shifted at all.
        }).ToArray();
        var momentDeltas = momentsBefore.Entries.Select((entry, index) => new
        {
            key = entry.Key, // The name of the moments' binding.
            first_moment_max_absolute_delta = entry.FirstMoment.Zip(momentsAfter.Entries[index].FirstMoment).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max(),
            second_moment_max_absolute_delta = entry.SecondMoment.Zip(momentsAfter.Entries[index].SecondMoment).Select(p => Math.Abs(p.First - p.Second)).DefaultIfEmpty(0f).Max()
        }).ToArray();
        Say($"после четырёх шагов: обучаемые массивы {(actualParameterWrite ? "изменились" : "НЕ изменились")}, замороженные не изменились, счётчик шага {portable.Step} -> {momentsAfter.Step}");

        // ── 10. Saving exactly that state S1 which both arms read ──────────────────
        var s1WeightsPath = Path.Combine(ResultRoot, "S1.weights.bin"); // The weights after four steps.
        using (var stream = new FileStream(s1WeightsPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            model.SaveCheckpointToStream(stream); // The product's regular saving of a checkpoint.
            stream.Flush(flushToDisk: true); // The bytes reach the disk.
        }
        File.WriteAllBytes(Path.Combine(ResultRoot, "S1.optimizer.bin"), momentsAfter.ToBytes()); // The moments and the counter 404.
        var randomAfter = model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step); // The generator state after the training.
        WriteText(Path.Combine(ResultRoot, "S1.rng.json"), JsonSerializer.Serialize(randomAfter, Json)); // The generator snapshot to disk.
        var s1WeightsSha = Sha(File.ReadAllBytes(s1WeightsPath)); // The fingerprint of the saved S1 weights.
        var s1OptimizerSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.optimizer.bin"))); // The fingerprint of the saved S1 moments.
        var s1RngSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.rng.json"))); // The fingerprint of the saved generator snapshot.
        Say($"состояние S1 сохранено: веса {s1WeightsSha[..16]}…, моменты {s1OptimizerSha[..16]}…, генератор {s1RngSha[..16]}…");

        // ── 11. Four readings AFTER the training: the same four rows in the same way ──
        Say("четыре чтения после обучения: эти же логиты получают оба плеча, новых проходов модели больше не будет");
        var after = panel.Select(spec => ReadRow(spec, "after")).ToArray(); // The panel after the training.
        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            stage = "AFTER-TRAINING", // The designation of the stage.
            optimizer_step = momentsAfter.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableAfterSha, // The fingerprint of the trainable numbers at this stage.
            state_files = new { weights = "S1.weights.bin", optimizer = "S1.optimizer.bin", random = "S1.rng.json" },
            readout_settings = new { max_new_tokens = ReadoutMaxNewTokens, temperature = 0f, top_k = 0, top_p = 1f, verified_eos_token = (int?)null, seed = SamplingSeed },
            rows = after.Select(ReadoutJson).ToArray() // The four rows of the reading.
        }, Json));
        foreach (var row in after) // Each reading is named in the log on a separate line.
            Say($"после обучения {row.Id}: жадный ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}");

        // ── 12. The seam of the product generator: both functions fit it by type ────
        var armASampler = P0801SamplerBridge.ProductSampler; // The sampling function of arm A is the product's.
        Func<Tensor, Random, float, int, float, int> armBSampler = P0801SequentialTopKTopPSampler.Sample; // The sampling function of arm B.
        var seamA = P0801SamplerBridge.CreateGeneratorWithSampler(model, tokenizer, armASampler) is not null; // The generator accepted the function of arm A.
        var seamB = P0801SamplerBridge.CreateGeneratorWithSampler(model, tokenizer, armBSampler) is not null; // The generator accepted the function of arm B.
        if (!seamA || !seamB) throw new InvalidOperationException("P0801_GENERATOR_SEAM_REFUSED"); // Otherwise the comparison would not be about the product.
        Say("шов проверен построением: продуктовый порождатель принимает обе функции выборки; генерация через него не выполнялась, бюджет проходов израсходован");

        // ── 13. Two arms on the logits already obtained: not a single new pass ──────
        var draw = new Random(SamplingSeed).NextDouble(); // The very random number that each sampling will see.
        Say($"единое случайное число выборки при зерне {SamplingSeed}: {draw.ToString("R", CultureInfo.InvariantCulture)}");

        ArmSample RunArm(string arm, string rowId, string gold, float[] logits, string source)
        {
            var tensor = new Tensor((float[])logits.Clone(), new TensorShape(logits.Length)); // The same logits, its own copy.
            var random = new Random(SamplingSeed); // The same seed: the arms differ only in the filters.
            var token = arm == "A"
                ? P0801SamplerBridge.SampleWithProductSampler(tensor, random, ArmTemperature, ArmTopK, ArmTopP) // The real product sampling.
                : P0801SequentialTopKTopPSampler.Sample(tensor, random, ArmTemperature, ArmTopK, ArmTopP); // The narrow copy with a single edit.
            if (source == "model") _samplesArms++; else _samplesComponent++; // The count of the actual samplings.

            var distribution = arm == "A" // The restoration of the distribution only for the sake of raw evidence.
                ? P0801FilterDiagnostics.DistributionArmA(new Tensor((float[])logits.Clone(), new TensorShape(logits.Length)), ArmTemperature, ArmTopK, ArmTopP)
                : P0801FilterDiagnostics.DistributionArmB(new Tensor((float[])logits.Clone(), new TensorShape(logits.Length)), ArmTemperature, ArmTopK, ArmTopP);
            var support = P0801FilterDiagnostics.Support(distribution); // Which candidates remained after the cut-off.
            var predicted = P0801FilterDiagnostics.PredictFromDraw(distribution, draw); // Which token must come out with this number.
            if (predicted != token) // The restoration must match the real sampling function.
                throw new InvalidOperationException($"P0801_DIAGNOSTIC_MISMATCH:{arm}:{rowId}:{predicted}:{token}");

            var decoded = source == "model" ? tokenizer.Decode([token]) : "не применяется"; // The decoding by the real text tokenizer.
            return new ArmSample(arm, rowId, source, support,
                support.Select(i => (double)distribution.Data[i]).ToArray(), draw, token, decoded,
                source == "model" && decoded == gold);
        }

        var armSamples = new List<ArmSample>(12); // All the actual samplings of the experiment.
        foreach (var row in after) // Eight outputs: four rows for each arm.
        {
            armSamples.Add(RunArm("A", row.Id, row.Gold, row.Logits, "model")); // Arm A on the S1 logits.
            armSamples.Add(RunArm("B", row.Id, row.Gold, row.Logits, "model")); // Arm B on the same logits.
        }
        foreach (var sample in armSamples) // Each output is named on a separate line of the log.
            Say($"плечо {sample.Arm} на {sample.RowId}: оставлено кандидатов {sample.Support.Length}, выбран знак «{sample.Decoded}», эталон «{after.Single(r => r.Id == sample.RowId).Gold}»");

        // ── 14. The component control without the model: two triples of artificial logits ──
        var controlVectors = new (string Id, float[] Logits)[]
        {
            ("C1", [5f, 4f, 0f]), // The control of the passport: with K=2 and p=0.6 the arms must diverge in composition.
            ("C2", [10f, 0f, -10f]) // The second control vector with a strong lead of the first candidate.
        };
        var controlSamples = new List<ArmSample>(4); // Four component samplings.
        foreach (var vector in controlVectors)
        {
            controlSamples.Add(RunArm("A", vector.Id, "не применяется", vector.Logits, "component")); // Arm A on artificial logits.
            controlSamples.Add(RunArm("B", vector.Id, "не применяется", vector.Logits, "component")); // Arm B on the same numbers.
        }
        // A separate check of the passport's agreement: with p = 1 the arms must match.
        var parityCheck = controlVectors.Select(vector =>
        {
            var probsA = P0801FilterDiagnostics.DistributionArmA(new Tensor((float[])vector.Logits.Clone(), new TensorShape(vector.Logits.Length)), ArmTemperature, ArmTopK, 1f);
            var probsB = P0801FilterDiagnostics.DistributionArmB(new Tensor((float[])vector.Logits.Clone(), new TensorShape(vector.Logits.Length)), ArmTemperature, ArmTopK, 1f);
            return new
            {
                id = vector.Id, // Which control vector is being checked.
                top_p = 1f, // With this value the second rule does not act in either arm.
                distributions_identical = probsA.Data.SequenceEqual(probsB.Data) // The arms must match.
            };
        }).ToArray();
        foreach (var sample in controlSamples) // Each control is named on a separate line of the log.
            Say($"контроль {sample.RowId}, плечо {sample.Arm}: оставлено кандидатов {sample.Support.Length} ({string.Join(",", sample.Support)}), выбран номер {sample.SelectedTokenId}");

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            factor = new
            {
                what_differs = "только порядок и сочетание двух правил отсечения кандидатов", // The only difference.
                arm_a = "настоящая продуктовая функция 09.Inference/Sampler.cs::Sample: при заданном K правило p не применяется",
                arm_b = "узкая копия: сначала K, затем перенормировка, затем p на остатке",
                implemented_in = HostRoot + "/src/B/P0801SequentialTopKTopPSampler.cs", // Where the edit lives.
                diff_file = "one-factor.diff", // Where the exact text of the difference is recorded.
                identical_in_both = new[]
                {
                    "обученное состояние S1", "сами логиты", "температура 1", "K = 2", "p = 0.6",
                    "зерно случайности 20261027", "разбиватель текста", "разбор ответа"
                }
            },
            shared_draw = draw, // One and the same random number in all the samplings.
            model_samples = armSamples.Select(ArmJson).ToArray(), // Eight actual outputs on the S1 logits.
            component_samples = controlSamples.Select(ArmJson).ToArray(), // Four component samplings.
            top_p_one_parity = parityCheck, // The passport's agreement: with p = 1 the arms match.
            diagnostic_boundary = "состав кандидатов и их вероятности восстановлены повторением арифметики фильтров; "
                + "сам знак в каждой строке выбран настоящей функцией выборки, и предсказание по восстановленному "
                + "распределению сверено с её результатом"
        }, Json));

        // ── 15. The outcomes of the comparison along two different axes ─────────────
        var perRow = after.Select(row =>
        {
            var a = armSamples.Single(s => s.Arm == "A" && s.RowId == row.Id); // The output of arm A on this row.
            var b = armSamples.Single(s => s.Arm == "B" && s.RowId == row.Id); // The output of arm B on this row.
            return new
            {
                id = row.Id, // Which panel row.
                prompt = row.Prompt, // The prompt itself.
                gold = row.Gold, // The independent reference.
                greedy_before = before.Single(r => r.Id == row.Id).GreedyText, // The greedy answer before the training.
                greedy_after = row.GreedyText, // The greedy answer after the training.
                arm_a_answer = a.Decoded, // What arm A output.
                arm_b_answer = b.Decoded, // What arm B output.
                answers_differ = a.SelectedTokenId != b.SelectedTokenId, // Whether the actual answers diverged.
                arm_a_support_size = a.Support.Length, // How many candidates remained in arm A.
                arm_b_support_size = b.Support.Length, // How many candidates remained in arm B.
                support_differs = !a.Support.SequenceEqual(b.Support), // Whether the composition of the candidates diverged.
                arm_a_top_probability = a.Probabilities.Length == 0 ? 0d : a.Probabilities.Max(), // The probability of the top candidate in arm A.
                arm_b_top_probability = b.Probabilities.Length == 0 ? 0d : b.Probabilities.Max(), // The same in arm B.
                arm_a_correct = a.Correct, // Whether the answer of arm A matched the reference.
                arm_b_correct = b.Correct // Whether the answer of arm B matched the reference.
            };
        }).ToArray();

        var answersDifferCount = perRow.Count(r => r.answers_differ); // On how many rows the actual answer diverged.
        var supportDiffersCount = perRow.Count(r => r.support_differs); // On how many rows the composition of the candidates diverged.
        var componentSupportDiffers = controlVectors.Count(vector =>
        {
            var a = controlSamples.Single(s => s.Arm == "A" && s.RowId == vector.Id); // The control sampling of arm A.
            var b = controlSamples.Single(s => s.Arm == "B" && s.RowId == vector.Id); // The control sampling of arm B.
            return !a.Support.SequenceEqual(b.Support); // Whether the composition of the candidates diverged on the control.
        });

        var t1Before = before.Single(r => r.Id == "T1").GreedyCorrect; // Whether the T1 skill was acquired before the intervention.
        var t1After = after.Single(r => r.Id == "T1").GreedyCorrect; // Whether it was retained after four steps.
        var validity = !actualParameterWrite || _updates != PlannedUpdates
            ? "INVALID_NO_TRAINING" // Without a real transition of the state the comparison is unfit.
            : !t1Before
                ? "INVALID_UNQUALIFIED_BEFORE" // Without a non-empty skill before the intervention the comparison is unfit.
                : "VALID_FOR_NAMED_UNIT"; // The transition took place and there is a non-empty skill before and after.
        var hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN" // An unfit training comparison always leaves the hypothesis open.
            : answersDifferCount > 0
                ? "SUPPORTED_FOR_NAMED_METRIC" // The order of the filters changed the token actually output.
                : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // The actual answer did not change on any row.

        process.Refresh(); // The last refresh of the process readings.
        var metrics = new
        {
            experiment = "P08-PRIMARY-01", // The name of the experiment.
            subcase = "P08.3 — порядок отсечения кандидатов при выдаче ответа", // The assigned subcase.
            profile = "D01 — документация, знак результата C#", // The assigned check profile.
            learning = new
            {
                programme = "H64-RD", // The assigned training programme.
                order = new[] { "T1", "T2", "T1", "T2" }, // The order of the training rows.
                losses = losses, // The losses of the four steps, computed before each one's own update.
                losses_meaning = "потеря каждого вызова считается до его собственного обновления",
                optimizer_step_before = portable.Step, // The step counter before the training.
                optimizer_step_after = momentsAfter.Step, // The step counter after the training.
                updates_applied = _updates, // The updates actually applied.
                backward_calls = _backwards, // The actual backward passes.
                trainable_before_sha256 = trainableBeforeSha, // The fingerprint of the trainable numbers before.
                trainable_after_sha256 = trainableAfterSha, // The fingerprint of the trainable numbers after.
                actual_parameter_write = actualParameterWrite, // A real write into the trainable arrays.
                frozen_before_sha256 = frozenBeforeSha, // The fingerprint of the frozen arrays before.
                frozen_after_sha256 = frozenAfterSha, // The fingerprint of the frozen arrays after.
                frozen_state_unchanged = frozenUnchanged, // The base did not change.
                weight_deltas = weightDeltas, // The shift of each trainable array.
                moment_deltas = momentDeltas, // The shift of the moments of each binding.
                saved_state = new
                {
                    weights_file = "S1.weights.bin", weights_sha256 = s1WeightsSha, // The saved S1 weights.
                    optimizer_file = "S1.optimizer.bin", optimizer_sha256 = s1OptimizerSha, // The saved S1 moments.
                    random_file = "S1.rng.json", random_sha256 = s1RngSha // The saved S1 generator snapshot.
                },
                acquired_t1_before = t1Before, // Whether there was the T1 skill before the intervention.
                acquired_t1_after = t1After, // Whether it was retained after.
                zero_to_zero_rows = before.Where(b => !b.GreedyCorrect && !after.Single(a => a.Id == b.Id).GreedyCorrect).Select(b => b.Id).ToArray(),
                zero_to_zero_note = "строки ниже не объявляются ни приобретением, ни удержанием: они были неверны и до, и после"
            },
            comparison = new
            {
                per_row = perRow, // The row-by-row comparison of the arms.
                rows_with_different_answer = answersDifferCount, // Axis 1: the token actually output.
                rows_with_different_support = supportDiffersCount, // Axis 2: the composition of the kept candidates.
                component_vectors_with_different_support = componentSupportDiffers, // The same axis on artificial logits.
                greedy_contract_unchanged = true, // The greedy output at temperature 0 is not touched by either arm.
                greedy_before_vs_after = before.Select(b => new
                {
                    id = b.Id, before_answer = b.GreedyText, after_answer = after.Single(a => a.Id == b.Id).GreedyText,
                    before_correct = b.GreedyCorrect, after_correct = after.Single(a => a.Id == b.Id).GreedyCorrect,
                    log_gold_before = b.LogGold, log_gold_after = after.Single(a => a.Id == b.Id).LogGold,
                    log_other_before = b.LogOther, log_other_after = after.Single(a => a.Id == b.Id).LogOther
                }).ToArray()
            },
            budget = new
            {
                planned = new
                {
                    model_forwards = PlannedModelForwards, backwards = PlannedBackwards, updates = PlannedUpdates,
                    samples = PlannedSamples, greedy_outputs_before = PlannedGreedyBefore, bootstrap_runs = PlannedBootstrapRuns
                },
                actual = new
                {
                    model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                    forwards_after = _forwardsAfter, backwards = _backwards, updates = _updates,
                    samples = _samplesArms + _samplesComponent, samples_on_model_logits = _samplesArms,
                    samples_component = _samplesComponent, greedy_outputs_before = _greedyBefore,
                    greedy_outputs_after = _greedyAfter, bootstrap_runs = 0
                },
                note = "жадные ответы после обучения получены теми же четырьмя проходами, что дали логиты плечам; "
                    + "отдельных проходов на них не потрачено"
            },
            cost = new
            {
                training_wall_ms = trainWatch.Elapsed.TotalMilliseconds, // The time of the training section.
                training_cpu_ms = trainCpuMs, // The processor time of the training section.
                training_allocated_bytes = trainAllocated, // The memory allocations over the training section.
                run_wall_ms = Watch.Elapsed.TotalMilliseconds, // The time of the whole run.
                run_cpu_ms = (process.TotalProcessorTime - cpuStart).TotalMilliseconds, // The processor time of the whole run.
                process_peak_working_set_bytes = process.PeakWorkingSet64, // The memory peak of the process.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The time limit of the run from the passport.
                build_seconds = "записан запускателем в build.log" // The build time is measured by the launcher.
            },
            model = new
            {
                config, transformer_layers = config.NumLayers, trainable_parameter_arrays = trainable.Length,
                frozen_parameter_arrays = frozen.Length, lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
                logical_unit_flow_levels = "не применяется: опыт работает на уровне модели и её выдачи, уровни Unit/Flow не задействованы"
            },
            limitations = new[]
            {
                "Проверен один подслучай на четырёх однознаковых строках одного профиля; это не закон о выдаче вообще",
                "Сравнение сделано на одном обученном состоянии и одном зерне случайности, разброс не оценивался",
                "Состав оставленных кандидатов и фактически выданный знак — разные оси; совпадение знаков не отменяет различия состава",
                "Время и процессорное время сняты в одном прогоне и шумные, причинность по ним не устанавливается"
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The full metrics to disk.

        var overdue = Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds; // Whether the run did not go beyond the limit of the passport.
        WriteStatus(overdue ? "PARTIAL" : "COMPLETED", validity, hypothesis, null,
            overdue
                ? "прогон вышел за предел времени из паспорта; результат конечный частичный, доза не повышалась"
                : "опыт выполнен полностью: одно обучение, четыре чтения до и после, восемь выдач плеч и четыре покомпонентные выборки",
            metrics);
        Say($"исход: выполнение {(overdue ? "PARTIAL" : "COMPLETED")}, годность учебного сравнения {validity}, гипотеза {hypothesis}");
        Say($"строк с разным фактическим ответом: {answersDifferCount} из 4; строк с разным составом кандидатов: {supportDiffersCount} из 4");
        return 0;
    }

    // ── The exact text of the only factor ───────────────────────────────────────────

    /// <summary>Assembles diff A -> B from the real bytes of two files and not from invented text.</summary>
    private static string BuildOneFactorDiff()
    {
        var productPath = Root + "/09.Inference/Sampler.cs"; // The original product order of the filters.
        var armBPath = HostRoot + "/src/B/P0801SequentialTopKTopPSampler.cs"; // The narrow copy with a single edit.
        var productLines = File.ReadAllLines(productPath); // All the lines of the product file.
        var armBLines = File.ReadAllLines(armBPath); // All the lines of arm B's file.

        var armA = ExtractBlock(productLines, 0, productLines.Length, productPath); // The deciding block of the product.
        var markerStart = Array.FindIndex(armBLines, line => line.Contains("МАРКЕР-ФАКТОР-НАЧАЛО", StringComparison.Ordinal));
        var markerEnd = Array.FindIndex(armBLines, line => line.Contains("МАРКЕР-ФАКТОР-КОНЕЦ", StringComparison.Ordinal));
        if (markerStart < 0 || markerEnd <= markerStart)
            throw new InvalidOperationException("P0801_ARM_B_MARKERS_MISSING"); // Without the marks the text of the difference is unprovable.
        var armB = ExtractBlock(armBLines, markerStart, markerEnd, armBPath); // The deciding block of arm B.

        var common = 0; // How many of the first lines match verbatim.
        while (common < armA.Length && common < armB.Length && armA[common] == armB[common]) common++;
        var tail = 0; // How many of the last lines match verbatim.
        while (tail < armA.Length - common && tail < armB.Length - common
               && armA[armA.Length - 1 - tail] == armB[armB.Length - 1 - tail]) tail++;

        var text = new StringBuilder();
        text.AppendLine("# Единственный фактор опыта P08-PRIMARY-01, подслучай P08.3.");
        text.AppendLine("# Плечо A — настоящий продуктовый код, он не изменяется.");
        text.AppendLine("# Плечо B — узкая экспериментальная копия только этого решающего блока.");
        text.AppendLine("# Обе стороны прочитаны из настоящих файлов во время прогона.");
        text.AppendLine("#");
        text.AppendLine($"--- A {productPath} sha256 {Sha(File.ReadAllBytes(productPath))}");
        text.AppendLine($"+++ B {armBPath} sha256 {Sha(File.ReadAllBytes(armBPath))}");
        text.AppendLine($"@@ совпадающих строк в начале блока: {common}; в конце блока: {tail} @@");
        for (var i = 0; i < common; i++) text.AppendLine(" " + armA[i]); // The common beginning of the block.
        for (var i = common; i < armA.Length - tail; i++) text.AppendLine("-" + armA[i]); // What there was in the product.
        for (var i = common; i < armB.Length - tail; i++) text.AppendLine("+" + armB[i]); // What it became in arm B's copy.
        for (var i = armA.Length - tail; i < armA.Length; i++) text.AppendLine(" " + armA[i]); // The common end of the block.
        return text.ToString();
    }

    /// <summary>The deciding block of the choice of filters: from the declaration of the variable to the last branch.</summary>
    private static string[] ExtractBlock(string[] lines, int from, int to, string path)
    {
        var start = -1; // The number of the line with the declaration of the distribution variable.
        for (var i = from; i < to; i++)
            if (lines[i].Trim() == "Tensor probs;") { start = i; break; }
        if (start < 0) throw new InvalidOperationException("P0801_FACTOR_BLOCK_START_MISSING:" + path);

        var end = -1; // The number of the line with the last branch without cut-offs.
        for (var i = start; i < to; i++)
            if (lines[i].Trim() == "probs = TensorOps.Softmax(scaled, dim: -1);") end = i;
        if (end < 0) throw new InvalidOperationException("P0801_FACTOR_BLOCK_END_MISSING:" + path);

        return lines[start..(end + 1)]; // The block itself as it is, without edits.
    }

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>The machine form of one reading of the panel.</summary>
    private static object ReadoutJson(Readout row) => new
    {
        id = row.Id, prompt = row.Prompt, gold = row.Gold, kind = row.Kind, // The identification of the row.
        prompt_token_ids = row.PromptTokenIds, // The token numbers of the prompt.
        greedy_token_id = row.GreedyTokenId, // The greedy choice at temperature 0.
        greedy_text = row.GreedyText, // Its decoding by the real text tokenizer.
        greedy_correct = row.GreedyCorrect, // Whether it matched the independent reference.
        log_probability_plus = row.LogPlus, // The log-probability of the answer "+".
        log_probability_minus = row.LogMinus, // The log-probability of the answer "-".
        log_probability_gold = row.LogGold, // The log-probability of the right answer.
        log_probability_other = row.LogOther, // The log-probability of the wrong answer.
        gold_preferred = row.LogGold > row.LogOther, // Whether the model prefers the right answer.
        stop_reason = row.StopReason, // Why the generation stopped.
        generated_token_count = row.GeneratedTokenCount, // How many tokens were output.
        forward_calls = row.ForwardCalls, // How many forward passes this reading cost.
        logits = row.Logits // The logits themselves: it is exactly they that both arms receive.
    };

    /// <summary>The machine form of one actual sampling of an arm.</summary>
    private static object ArmJson(ArmSample sample) => new
    {
        arm = sample.Arm, row_id = sample.RowId, logits_source = sample.Source, // The identification of the sampling.
        support_token_ids = sample.Support, // Which candidates remained after the cut-off.
        support_size = sample.Support.Length, // How many of them remained.
        support_probabilities = sample.Probabilities, // Their probabilities after the renormalisation.
        random_draw = sample.Draw, // The random number that came out.
        selected_token_id = sample.SelectedTokenId, // The number of the chosen token.
        decoded_answer = sample.Decoded, // The decoding by the real text tokenizer.
        correct_versus_independent_gold = sample.Correct // Whether the answer matched the independent reference.
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P08-PRIMARY-01", // The name of the experiment.
            subcase = "P08.3", // The assigned subcase.
            profile = "D01", // The assigned check profile.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            hypothesis_text = "последовательное применение «сначала K, затем перенормировка, затем p» меняет фактически "
                + "выданный знак обученной модели по сравнению с нынешним порядком «K, иначе p»",
            real_training_performed = _updates > 0 && _backwards > 0, // Whether there was real training in the run.
            real_training_note = "четыре настоящих шага 04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep "
                + "с обратными проходами и применением AdamW; обучение предпочтению не выполнялось",
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            actual_counts = new
            {
                model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                forwards_after = _forwardsAfter, backwards = _backwards, updates = _updates,
                samples_on_model_logits = _samplesArms, samples_component = _samplesComponent,
                greedy_outputs_before = _greedyBefore, greedy_outputs_after = _greedyAfter
            },
            elapsed_ms = Watch.Elapsed.TotalMilliseconds, // The time of the run.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), // The time of the end.
            metrics // The full metrics, when they exist.
        }, Json));

    /// <summary>A log line with a time mark: it shows what happened and when.</summary>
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
            throw new InvalidOperationException("P0801_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0801_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        var difference = left - right; // An ordinary integer difference.
        return difference > 0 ? "+" : difference < 0 ? "-" : "0"; // The donor recorded the sign as a single character.
    }

    /// <summary>The log-probabilities of all the tokens of the vocabulary from the logits already obtained.</summary>
    private static double[] LogSoftmax(float[] logits)
    {
        var max = logits.Select(v => (double)v).Max(); // The largest logit for the stability of the computation.
        var sum = logits.Sum(v => Math.Exp(v - max)); // The sum of the shifted exponentials.
        var logSum = max + Math.Log(sum); // The logarithm of the normalising sum.
        return logits.Select(v => v - logSum).ToArray(); // The log-probability of each token.
    }

    /// <summary>The optimizer state bindings only by the q/v adapters actually attached.</summary>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray(); // All the attached adapters of all the blocks.
        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance); // Their parameters by reference identity.
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray(); // The named bindings in a fixed order.
        if (bindings.Length == 0) throw new InvalidOperationException("P0801_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
        return bindings;
    }

    /// <summary>The named trainable weights of the model: the checkpoint name -> the numbers themselves.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> NamedWeights(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Where(entry => entry.Parameter.Value.RequiresGrad)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new KeyValuePair<string, float[]>(entry.Key, entry.Parameter.Value.Data))
            .ToArray();

    /// <summary>A full copy of the named numbers: the "before and after" comparison must not look into one memory.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> CopyNamed(LlmModel model)
        => NamedWeights(model).Select(entry => new KeyValuePair<string, float[]>(entry.Key, (float[])entry.Value.Clone())).ToArray();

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

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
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
    private sealed record Readout(string Id, string Prompt, string Gold, string Kind,
        int[] PromptTokenIds, float[] Logits, int GreedyTokenId, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount, int ForwardCalls);

    /// <summary>One actual sampling of one arm on one set of logits.</summary>
    private sealed record ArmSample(string Arm, string RowId, string Source, int[] Support,
        double[] Probabilities, double Draw, int SelectedTokenId, string Decoded, bool Correct);
}
