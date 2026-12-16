// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P03-PRIMARY-01: does the backward pass really change the same small student.
//
// One factor: whether the training step has a backward pass.
//   Arm A is a narrow ablation: the forward pass and the loss are the same, there is no backward pass,
//             all the allowed gradients are zeroed before the optimizer step.
//   Arm B is the product's real native training step with a backward pass.
// The same are: the starting weights, the forward pass, the loss function, the optimizer call,
// the learning rate, the clipping of the gradient norm and the zero weight decay.
//
// An important subtlety of the passport: both arms take the weights and the state of the random number
// generator from the saved point S0, but the optimizer moments and its step counter equal
// zero. Otherwise the accumulated momentum would let arm A change the weights without a new
// backward pass, and the control would no longer prove anything.
//
// The product code, the product tests and the former results are not changed.

using System.Diagnostics; // Needed to measure the time, the processor time and the memory peak of the process.
using System.Globalization; // Needed to write the time and the numbers in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs, the sources and the weights.
using System.Text; // Needed for the UTF-8 encoding without a byte order mark.
using System.Text.Json; // Needed to read the descriptions of the set and to write the machine readings.
using Inference; // The product's own text generator is taken from here.
using LoRA; // The q/v adapters, their application and settings live here.
using TensorCore.Core; // The tensor and its shape for the scoring pass are taken from here.
using TensorCore.Init; // The deterministic seed of the base's initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop; // The native next-token teacher lives here.
using TrainingLoop.Optimizers; // The AdamW optimizer and its portable state live here.
using TrainingLoop.Schedulers; // The native teacher's learning rate schedule lives here.
using TransformerModel; // The model itself and the snapshot of its random number generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0301Experiment;

/// <summary>The host of experiment P03-PRIMARY-01: two arms, one readout panel, one factor.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0301"; // The root of the isolated host of the experiment.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The saved common starting point.

    // ── The fingerprints of the inputs pinned by the passport ────────────────────────
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The fingerprint of the S0 weights straight from the passport.
    private const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0"; // The fingerprint of the saved S0 optimizer state.
    private const string RandomSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc"; // The fingerprint of the S0 random number generator snapshot.
    private const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a"; // The fingerprint of the vocabulary declaration.
    private const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514"; // The fingerprint of the bytes of the donor's training rows.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters with which the set is assembled.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.
    private const int GenerationSeed = 62001; // The seed of the text generator on the readout panel.

    // ── The native sources that this experiment examines ─────────────────────────────
    private const string NativeTrainerPath = Root + "/04.TrainingLoop/Trainer.cs"; // The native training step and the backward pass.
    private const string NativeOptimizerPath = Root + "/04.TrainingLoop/Optimizers/AdamW.cs"; // The native optimizer step.
    private const string AblationPatchPath = HostRoot + "/src/A/NoBackwardAblationStep.cs"; // The patch of arm A: the same logic without a backward pass.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const float SftLearningRate = 0.001f; // The constant rate of the ordinary training.
    private const float SftWeight = 1f; // The weight of the only ordinary lesson.
    private const int PlannedOptimizerCalls = 2; // Exactly two optimizer calls: one per arm.
    private const int PlannedTrainingForwards = 2; // Exactly two training forward passes: one per arm.
    private const int PlannedBackwardPasses = 1; // Exactly one backward pass: only in arm B.
    private const int PlannedGenerations = 16; // Four panel captures of four generations each.
    private const int PlannedScoringForwards = 16; // Four panel captures of four scoring passes each.

    // ── The tolerance of numeric equality from the passport ──────────────────────────
    private const double ToleranceAbsolute = 1e-5; // The limit of the absolute difference.
    private const double ToleranceRelative = 1e-4; // The limit of the relative difference.
    private const double ToleranceFloor = 1e-6; // Below this quantity only the absolute difference is compared.

    // ── The time limits from the passport ────────────────────────────────────────────
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _optimizerCalls; // How many optimizer calls were actually performed.
    private static int _trainingForwards; // How many training forward passes were actually performed.
    private static int _backwardPasses; // How many backward passes were actually performed.
    private static int _generations; // How many generations were actually performed on the panel.
    private static int _scoringForwards; // How many scoring passes were actually performed on the panel.
    private static int _trainingTokenPresentations; // How many tokens were actually presented on the training passes.
    private static int _panelTokenPresentations; // How many tokens were actually presented on the readout panel.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings for writing the readings.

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
            WriteStatus("TERMINAL_FAILED", "UNKNOWN", "UNKNOWN", error.GetType().Name, error.Message, null); // The acceptance document records the refusal.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the restoration of the start, two arms, the control, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        var inputs = new (string Name, string Path, string Expected)[] // The five inputs whose fingerprints the passport assigned.
        {
            ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256), // The weights of the trained starting point.
            ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256), // The saved moments and step counter.
            ("S0.rng.json", Bundle + "/S0.rng.json", RandomSha256), // The snapshot of the random number generator state.
            ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256), // The declaration of the byte vocabulary.
            ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256) // The bytes of the donor's training rows.
        };
        var inputManifest = new List<object>(inputs.Length); // The inventory of the inputs for the machine file of readings.
        foreach (var (name, path, expected) in inputs) // Each input is read and compared separately.
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P0301_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            inputManifest.Add(new { name, path, expected_sha256 = expected, actual_sha256 = actual, matches = actual == expected }); // The inventory row.
            if (actual != expected) throw new InvalidOperationException("P0301_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        Say("все пять входов совпали с объявленными отпечатками; веса S0 подтверждены до первого вызова модели");

        // ── 2. The identities of the sources and of the A/B patch before the first model call ──
        var sourceIdentity = new[] // The passport requires the actual fingerprints of the examined sources to be pinned.
        {
            ("native_trainer", NativeTrainerPath), // The native training step with a backward pass.
            ("native_optimizer", NativeOptimizerPath), // The native optimizer step.
            ("arm_a_ablation_patch", AblationPatchPath) // The patch of arm A.
        }.Select(entry => new
        {
            role = entry.Item1, // The role of the file in the experiment.
            path = entry.Item2, // Where the file lies.
            sha256 = File.Exists(entry.Item2) ? Sha(File.ReadAllBytes(entry.Item2)) : "ОТСУТСТВУЕТ", // The actual fingerprint of the bytes.
            bytes = File.Exists(entry.Item2) ? new FileInfo(entry.Item2).Length : -1L // The file size in bytes.
        }).ToArray();
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The donor's training rows and the independent reference of the right answer ──
        var donorRows = File.ReadAllLines(Bundle + "/data.source.jsonl") // The training rows are taken exactly from the donor's bytes.
            .Where(line => !string.IsNullOrWhiteSpace(line)) // Empty lines of the file are skipped.
            .Select(line => JsonDocument.Parse(line).RootElement) // Each line is a separate record.
            .Select(row => (
                Id: row.GetProperty("id").GetString()!, // The identifying name of the row.
                Prompt: row.GetProperty("prompt").GetString()!, // The prompt of the row.
                Answer: row.GetProperty("answer").GetString()!)) // The answer recorded by the donor.
            .ToArray();
        if (donorRows.Length != 2) throw new InvalidOperationException("P0301_TRAIN_SIZE:" + donorRows.Length); // There are exactly two training rows.

        var examPrompts = new[] { ("E1", "C# result sign: 8-3 ="), ("E2", "C# result sign: 3-8 =") }; // The exam prompts from the passport.
        var panel = donorRows.Select(row => (row.Id, row.Prompt, Gold: GoldSign(row.Prompt), Retention: true)) // The training rows are checked for retention.
            .Concat(examPrompts.Select(row => (Id: row.Item1, Prompt: row.Item2, Gold: GoldSign(row.Item2), Retention: false))) // The exam rows are new.
            .ToArray(); // The readout panel of four rows, one and the same in all the captures.

        foreach (var row in donorRows) // The independent reference must match the donor's answer on the training rows.
            if (GoldSign(row.Prompt) != row.Answer)
                throw new InvalidOperationException($"P0301_GOLD_DISAGREES_WITH_DONOR:{row.Id}:{GoldSign(row.Prompt)}!={row.Answer}");
        if (GoldSign("C# result sign: 8-3 =") != "+" || GoldSign("C# result sign: 3-8 =") != "-") // And the passport on the exam ones.
            throw new InvalidOperationException("P0301_GOLD_DISAGREES_WITH_CARD");
        Say("эталон правильного ответа посчитан независимо от модели и совпал и с донором, и с паспортом");

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json"))) // The codec declaration is read as it is.
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256")) // A different codec would mean different material.
                throw new InvalidOperationException("P0301_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null) // The passport requires the absence of the end marker to be checked.
                throw new InvalidOperationException("P0301_EOS_NOT_NULL");
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0301_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in new[] { "C# result sign: 9-4 =", "+", "-" }) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected)) // A divergence would mean a different codec.
                throw new InvalidOperationException("P0301_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        Say("переходник словаря проверен: номера знаков равны байтам UTF-8, конечного маркера нет");

        // ── 5. The numeric configuration of the model from the description of the set ──
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json")); // The description of the set's generation.
        var modelBlock = generationDocument.RootElement.GetProperty("model"); // The section of the numeric configuration.
        var config = new ModelConfig // The configuration is taken from the set and not from this file.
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

        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings from the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of identifiers with which the snapshot is signed.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json")) // The generator snapshot from the set.
            ?? throw new InvalidOperationException("P0301_RANDOM_STATE_UNREADABLE");
        var savedOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin")) // The saved optimizer state of the set is only for writing into the readings.
            ?? throw new InvalidOperationException("P0301_OPTIMIZER_STATE_UNREADABLE");

        // ── 6. Restoring independent copies of the saved start ──────────────────────
        // Each call gives a SEPARATE model: its own weights from S0, its own restored
        // generator state and a FRESH optimizer with zero moments and a zero
        // step counter. This is exactly what the passport prescribed for this diagnostic
        // experiment: it is a new epoch of the optimizer and not a continuation of step 400.
        LlmModel RestoreStart(out AdamW optimizer)
        {
            LlmModel model; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
            LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and the same stream.
            model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
            optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // A fresh optimizer: zero moments, a zero step counter.
            model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.
            return model; // The ready independent copy of the saved start.
        }

        Say("восстановление трёх независимых копий сохранённого старта (плечо A, плечо B, неизменный эталон)");
        var policyA = RestoreStart(out var optimizerA); // The trainable model of arm A.
        var policyB = RestoreStart(out var optimizerB); // The trainable model of arm B.
        var reference = RestoreStart(out _); // An unchanged separate copy of the original S0.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is frozen before any training.

        var startHash = ParametersHash(policyA.Parameters()); // The fingerprint of all the numbers of the restored start.
        if (ParametersHash(policyB.Parameters()) != startHash) throw new InvalidOperationException("P0301_ARM_START_DIFFERS"); // The arms must start from one state.
        var referenceHashBefore = ParametersHash(reference.Parameters()); // The fingerprint of the reference copy before the arms.
        if (referenceHashBefore != startHash) throw new InvalidOperationException("P0301_REFERENCE_NOT_S0"); // The reference must be exactly the original S0.

        var trainableCount = policyA.Parameters().Count(p => p.Value.RequiresGrad); // How many arrays may be changed.
        var frozenCount = policyA.Parameters().Count(p => !p.Value.RequiresGrad); // How many arrays are frozen.
        if (trainableCount == 0 || frozenCount == 0) throw new InvalidOperationException("P0301_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.

        var bindingsA = AdapterBindings(policyA); // The named bindings of the allowed arrays of arm A.
        var bindingsB = AdapterBindings(policyB); // The named bindings of the allowed arrays of arm B.
        var optimizerStateBeforeA = optimizerA.ExportPortableState(bindingsA); // The optimizer state of arm A before the lesson.
        var optimizerStateBeforeB = optimizerB.ExportPortableState(bindingsB); // The optimizer state of arm B before the lesson.
        if (optimizerStateBeforeA.Step != 0 || optimizerStateBeforeA.Entries.Count != 0) throw new InvalidOperationException("P0301_OPTIMIZER_NOT_FRESH_A"); // The moments must be zero.
        if (optimizerStateBeforeB.Step != 0 || optimizerStateBeforeB.Entries.Count != 0) throw new InvalidOperationException("P0301_OPTIMIZER_NOT_FRESH_B"); // The same for arm B.

        var namedBefore = NamedWeights(policyA); // The named weights of the start: name -> numbers.
        var namedBeforeDigests = namedBefore.ToDictionary(entry => entry.Key, entry => Sha(ToBytes(entry.Value))); // The fingerprint of each named weight.
        Say($"старт восстановлен: отпечаток весов {startHash[..16]}…, счётчик шага оптимизатора 0, моментов 0, обучаемых массивов {trainableCount}, замороженных {frozenCount}");
        Say($"сохранённый в наборе оптимизатор имел шаг {savedOptimizer.Step}; он НЕ загружается: паспорт требует новую эпоху с нулевыми моментами");

        // ── 7. The readout panel: one and the same for all four captures ────────────
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusId = Ids("+")[0]; // The token number of the plus sign.
        var minusId = Ids("-")[0]; // The token number of the minus sign.

        (float LogPlus, float LogMinus) Scores(LlmModel model, string prompt) // One scoring pass per prompt.
        {
            var ids = Ids(prompt); // The prompt in token numbers.
            var input = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length)); // The input as one sequence.
            var logits = model.Forward(input, training: false); // A forward pass without training.
            _scoringForwards++; // The counter of scoring passes grows by one.
            _panelTokenPresentations += ids.Length; // So many tokens are presented on this pass.
            var width = logits.Shape.Dimensions[2]; // The width of the distribution equals the vocabulary size.
            var row = logits.Shape.Dimensions[1] - 1; // The position of the last token of the prompt is taken.
            var max = float.NegativeInfinity; // The largest value is needed for a stable logarithm of the sum.
            for (var v = 0; v < width; v++) max = MathF.Max(max, logits.Data[row * width + v]); // The search for the largest value.
            var sum = 0f; // The sum of exponentials with a shift by the largest value.
            for (var v = 0; v < width; v++) sum += MathF.Exp(logits.Data[row * width + v] - max); // Accumulating the sum.
            var logSumExp = max + MathF.Log(sum); // The logarithm of the full sum.
            return (logits.Data[row * width + plusId] - logSumExp, logits.Data[row * width + minusId] - logSumExp); // The log-probabilities of the two sides.
        }

        List<PanelRow> Readout(LlmModel model) // A full capture of the panel: four generations and four scorings.
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator.
            var rows = new List<PanelRow>(panel.Length); // The rows of the capture by the number of rows of the panel.
            foreach (var (id, prompt, gold, retention) in panel) // The order of the panel rows is always one and the same.
            {
                var receipt = generator.GenerateDetailed(prompt, 1, 0f, 0, 1f, GenerationSeed, null, CancellationToken.None); // One token, without a random choice, there is no end marker.
                _generations++; // The counter of generations grows by one.
                _panelTokenPresentations += Ids(prompt).Length; // So many tokens are presented to this generation.
                var produced = receipt.Text.Length > prompt.Length ? receipt.Text[prompt.Length..] : receipt.Text; // Only the appended part is taken from the full text.
                var (logPlus, logMinus) = Scores(model, prompt); // The log-probabilities on the same prompt; the reference was not passed into the generation.
                var goldLog = gold == "+" ? logPlus : logMinus; // The log-probability of exactly the right token.
                rows.Add(new PanelRow(id, prompt, gold, retention, produced, produced == gold, logPlus, logMinus, -goldLog, receipt.StopReason)); // The row of the reading.
            }
            return rows; // The ready capture of the panel.
        }

        Say("снятие панели на сохранённом старте отдельно для каждого плеча");
        var beforeA = Readout(policyA); // Capture A before the intervention: this is the state of the saved start.
        var beforeB = Readout(policyB); // Capture B before the intervention: the very same state, measured separately.
        if (!PanelsEqual(beforeA, beforeB)) throw new InvalidOperationException("P0301_START_PANEL_DIFFERS"); // Different readings with the same weights would be a measurement error.
        Say($"старт обоих плеч одинаков: верных строк {beforeA.Count(r => r.Correct)} из {beforeA.Count}");

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "S0", // The designation of the state: the saved start.
            inputs = inputManifest, // The inventory of the inputs with the fingerprints.
            source_identity = sourceIdentity, // The fingerprints of the native sources and of arm A's patch.
            weights_sha256 = startHash, // The fingerprint of the model's numbers at the start.
            named_weight_digests = namedBeforeDigests, // The fingerprint of each named weight.
            optimizer = new
            {
                moments_entry_count = optimizerStateBeforeA.Entries.Count, // There are no moments at the start.
                step = optimizerStateBeforeA.Step, // The step counter at the start is zero.
                saved_bundle_step_not_loaded = savedOptimizer.Step, // What lay in the set and was deliberately not loaded.
                note = "паспорт требует новую эпоху оптимизатора: моменты 0 и шаг 0 в обоих плечах" // Why the saved moments are not taken.
            },
            random_state = new
            {
                restored_from = Bundle + "/S0.rng.json", // Where the generator snapshot is taken from.
                snapshot_sha256 = RandomSha256, // The fingerprint of the snapshot's bytes.
                random_state_step = randomSnapshot.RandomStateStep, // The step number written in the snapshot.
                entries = randomSnapshot.Entries.Count // How many adapters the snapshot describes.
            },
            reference_sha256 = referenceHashBefore, // The fingerprint of the separate unchanged copy of the original S0.
            trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
            frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
            start_panels_identical = true, // The confirmation that the starting readings are equal.
            arm_a = beforeA, // The full capture of arm A.
            arm_b = beforeB // The full capture of arm B.
        }, Json));

        // ── 8. The only ordinary lesson: row T1, weight 1, rate 0.001 ─────────────
        var t1 = donorRows.Single(row => row.Id == "T1"); // The passport assigned exactly row T1.
        var lessonIds = Ids(t1.Prompt + t1.Answer); // The framing of the prompt plus the answer without an invented line break.
        var expectedIds = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")).RootElement // The description of the donor's material.
            .GetProperty("rows").EnumerateArray().Single(row => row.GetProperty("id").GetString() == "T1")
            .GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray(); // The token numbers recorded by the donor.
        if (!lessonIds.SequenceEqual(expectedIds)) throw new InvalidOperationException("P0301_LESSON_TOKENS_DIFFER"); // The framing must match the donor.
        Say($"учебная строка T1: {lessonIds.Length} знаков, предсказываемых позиций {lessonIds.Length - 1}, маска ответа на последней позиции");

        var trainingConfig = new TrainingConfig // One and the same settings record for both arms.
        {
            BatchSize = 1, // One sequence per step.
            SeqLen = config.ContextLen, // The window length matches the model.
            WarmupSteps = 0, // There is no warm-up of the rate.
            TotalSteps = 1, // A new epoch of the optimizer: exactly one assigned lesson.
            MaxLr = SftLearningRate, // The constant learning rate.
            MinLr = SftLearningRate, // The same value from below: the schedule is constant.
            GradAccumSteps = 1, // There is no gradient accumulation.
            GradClipNorm = 1f, // The clipping of the gradient length.
            WeightDecay = 0f // There is no weight decay: the passport directly requires this.
        };
        var declaredLearningRate = new CosineWithWarmup(trainingConfig.WarmupSteps, trainingConfig.TotalSteps,
            trainingConfig.MaxLr, trainingConfig.MinLr).GetLr(0); // The rate that the schedule will give at step zero.

        // ── 9. Arm A: the same step without a backward pass ──────────────────────────
        Say("плечо A: один учебный шаг БЕЗ обратного прохода, все разрешённые градиенты обнулены перед шагом оптимизатора");
        var valuesBeforeA = CopyNamed(policyA); // A full copy of arm A's named numbers before the lesson.
        var watchA = Stopwatch.StartNew(); // The time of this training transition only.
        var outcomeA = NoBackwardAblationStep.Run(policyA, optimizerA, trainingConfig, lessonIds, SftWeight); // The narrow ablation.
        watchA.Stop(); // The measurement is finished before any processing of the outcome.
        _optimizerCalls++; // The optimizer call took place.
        _trainingForwards++; // The training forward pass took place.
        _trainingTokenPresentations += lessonIds.Length; // So many tokens are presented to this pass.
        var hashAfterA = ParametersHash(policyA.Parameters()); // The fingerprint of arm A's numbers after the lesson.
        var deltaA = NamedDelta(valuesBeforeA, CopyNamed(policyA)); // The shift of each named weight of arm A.
        var optimizerStateAfterA = optimizerA.ExportPortableState(bindingsA); // The optimizer state of arm A after the lesson.
        Say($"плечо A: потеря {outcomeA.Loss.ToString("F6", CultureInfo.InvariantCulture)}, скорость {outcomeA.LearningRate.ToString("G9", CultureInfo.InvariantCulture)}, наибольший сдвиг веса {deltaA.MaxAbsolute:E3}");

        // ── 10. Arm B: the real native training step ─────────────────────────────────
        Say("плечо B: один настоящий нативный учебный шаг с обратным проходом");
        var valuesBeforeB = CopyNamed(policyB); // A full copy of arm B's named numbers before the lesson.
        var nativeTrainer = new Trainer(trainingConfig); // The native teacher with the same settings.
        var watchB = Stopwatch.StartNew(); // The time of this training transition only.
        var lossB = nativeTrainer.TrainSupervisedNextTokenStep(policyB, optimizerB, lessonIds, SftWeight); // The real step of the product.
        watchB.Stop(); // The measurement is finished before any processing of the outcome.
        _optimizerCalls++; // The optimizer call took place.
        _trainingForwards++; // The training forward pass took place.
        _backwardPasses++; // The backward pass took place: it is performed inside the native step.
        _trainingTokenPresentations += lessonIds.Length; // So many tokens are presented to this pass.
        var hashAfterB = ParametersHash(policyB.Parameters()); // The fingerprint of arm B's numbers after the lesson.
        var deltaB = NamedDelta(valuesBeforeB, CopyNamed(policyB)); // The shift of each named weight of arm B.
        var optimizerStateAfterB = optimizerB.ExportPortableState(bindingsB); // The optimizer state of arm B after the lesson.
        Say($"плечо B: потеря {lossB.ToString("F6", CultureInfo.InvariantCulture)}, наибольший сдвиг веса {deltaB.MaxAbsolute:E3}");

        // ── 11. The harness control: arm A must leave the weights unchanged ──────────
        var armAUnchangedByHash = hashAfterA == startHash; // The fingerprint of arm A's numbers must match the start.
        var armAWithinTolerance = WithinTolerance(deltaA); // And the shift must fit into the tolerance of the passport.
        var fixtureValid = armAUnchangedByHash && armAWithinTolerance; // The harness is fit only if both are fulfilled.
        var referenceHashAfter = ParametersHash(reference.Parameters()); // The fingerprint of the reference copy after both arms.
        var referenceIntact = referenceHashAfter == referenceHashBefore; // The reference must stay unchanged.
        Say(fixtureValid
            ? "контроль пройден: плечо A без обратного прохода не сдвинуло ни одного разрешённого веса"
            : $"КОНТРОЛЬ НЕ ПРОЙДЕН: плечо A сдвинуло веса (наибольший сдвиг {deltaA.MaxAbsolute:E3}) — оснастка негодна");
        if (!referenceIntact) throw new InvalidOperationException("P0301_REFERENCE_MUTATED"); // A spoiled reference makes the whole run worthless.

        // ── 12. The final panel captures ─────────────────────────────────────────────
        Say("конечное снятие панели для каждого плеча");
        var afterA = Readout(policyA); // The final panel capture of arm A.
        var afterB = Readout(policyB); // The final panel capture of arm B.

        var randomAfterA = policyA.CaptureRandomState(topologySha, loraSha, randomSnapshot.RandomStateStep); // The generator state of arm A after everything.
        var randomAfterB = policyB.CaptureRandomState(topologySha, loraSha, randomSnapshot.RandomStateStep); // The generator state of arm B after everything.

        // ── 13. The summary of the readings ──────────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the whole run.
        process.Refresh(); // The process values are refreshed before the memory peak is read.
        var peakBytes = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            shared = new
            {
                lesson_row = "T1", // Which row the lesson used.
                lesson_prompt = t1.Prompt, // The prompt of the lesson.
                lesson_answer = t1.Answer, // The answer of the lesson from the donor's bytes.
                lesson_token_ids = lessonIds, // The token numbers of the lesson.
                lesson_predicted_positions = lessonIds.Length - 1, // How many positions are predicted.
                weight = SftWeight, // The weight of the lesson.
                declared_learning_rate = declaredLearningRate, // The rate assigned by the schedule.
                weight_decay = trainingConfig.WeightDecay, // The weight decay equals zero.
                grad_clip_norm = trainingConfig.GradClipNorm // The clipping of the gradient length.
            },
            arm_a = new
            {
                design = "тот же прямой проход и та же потеря, обратного прохода нет, все разрешённые градиенты обнулены перед шагом оптимизатора", // What arm A does.
                backward_called = false, // The backward pass was not called.
                train_loss = outcomeA.Loss, // The loss of the training step.
                learning_rate_used = outcomeA.LearningRate, // The learning rate actually applied.
                trainable_parameter_count = outcomeA.TrainableParameterCount, // How many arrays were allowed to be changed.
                optimizer_step_before = optimizerStateBeforeA.Step, // The step counter before the lesson.
                optimizer_step_after = optimizerStateAfterA.Step, // The step counter after the lesson.
                optimizer_moment_entries_after = optimizerStateAfterA.Entries.Count, // How many arrays received moments.
                optimizer_moments_all_zero_after = AllMomentsZero(optimizerStateAfterA), // Whether the moments stayed zero.
                weights_sha256_before = startHash, // The fingerprint of the numbers before the lesson.
                weights_sha256_after = hashAfterA, // The fingerprint of the numbers after the lesson.
                weights_unchanged_by_digest = armAUnchangedByHash, // Whether the fingerprints matched.
                max_absolute_weight_delta = deltaA.MaxAbsolute, // The largest absolute shift of a weight.
                max_relative_weight_delta = deltaA.MaxRelative, // The largest relative shift of a weight.
                changed_named_weights = deltaA.ChangedNames, // Which named weights shifted.
                named_weight_deltas = deltaA.PerName, // The shift for each named weight.
                wall_ms = watchA.Elapsed.TotalMilliseconds // The time of arm A's training step.
            },
            arm_b = new
            {
                design = "настоящий нативный учебный шаг продукта с обратным проходом", // What arm B does.
                backward_called = true, // The backward pass is called inside the native step.
                native_entry_point = "TrainingLoop.Trainer.TrainSupervisedNextTokenStep", // Which exact native entry is called.
                train_loss = lossB, // The loss of the training step.
                learning_rate_used = declaredLearningRate, // The rate given by the same schedule at step zero.
                trainable_parameter_count = trainableCount, // How many arrays were allowed to be changed.
                optimizer_step_before = optimizerStateBeforeB.Step, // The step counter before the lesson.
                optimizer_step_after = optimizerStateAfterB.Step, // The step counter after the lesson.
                optimizer_moment_entries_after = optimizerStateAfterB.Entries.Count, // How many arrays received moments.
                optimizer_moments_all_zero_after = AllMomentsZero(optimizerStateAfterB), // Whether the moments stayed zero.
                weights_sha256_before = startHash, // The fingerprint of the numbers before the lesson.
                weights_sha256_after = hashAfterB, // The fingerprint of the numbers after the lesson.
                weights_unchanged_by_digest = hashAfterB == startHash, // Whether the fingerprints matched.
                max_absolute_weight_delta = deltaB.MaxAbsolute, // The largest absolute shift of a weight.
                max_relative_weight_delta = deltaB.MaxRelative, // The largest relative shift of a weight.
                changed_named_weights = deltaB.ChangedNames, // Which named weights shifted.
                named_weight_deltas = deltaB.PerName, // The shift for each named weight.
                wall_ms = watchB.Elapsed.TotalMilliseconds // The time of arm B's training step.
            },
            control = new
            {
                rule = "плечо A при нулевых моментах, нулевых градиентах и нулевом затухании весов обязано оставить разрешённые веса неизменными", // The rule of the control.
                arm_a_unchanged_by_digest = armAUnchangedByHash, // Fulfilled by the fingerprint.
                arm_a_within_tolerance = armAWithinTolerance, // Fulfilled by the tolerance.
                fixture_valid = fixtureValid, // The outcome of the harness control.
                reference_sha256_before = referenceHashBefore, // The fingerprint of the reference copy before the arms.
                reference_sha256_after = referenceHashAfter, // The fingerprint of the reference copy after the arms.
                reference_intact = referenceIntact // The reference stayed the same.
            }
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            arm_a = new
            {
                stage = "A-NO-BACKWARD", // The designation of arm A's final state.
                weights_sha256 = hashAfterA, // The fingerprint of arm A's numbers.
                named_weight_digests = CopyNamed(policyA).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = optimizerStateAfterA.Step, moment_entries = optimizerStateAfterA.Entries.Count }, // The optimizer state.
                random_state = new { random_state_step = randomAfterA.RandomStateStep, entries = randomAfterA.Entries.Count }, // The generator state.
                rows = afterA // The final panel capture.
            },
            arm_b = new
            {
                stage = "B-NATIVE-BACKWARD", // The designation of arm B's final state.
                weights_sha256 = hashAfterB, // The fingerprint of arm B's numbers.
                named_weight_digests = CopyNamed(policyB).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = optimizerStateAfterB.Step, moment_entries = optimizerStateAfterB.Entries.Count }, // The optimizer state.
                random_state = new { random_state_step = randomAfterB.RandomStateStep, entries = randomAfterB.Entries.Count }, // The generator state.
                rows = afterB // The final panel capture.
            },
            reference = new { stage = "S0-IMMUTABLE", weights_sha256 = referenceHashAfter } // The unchanged copy of the original S0.
        }, Json));

        var budgetMatches = _optimizerCalls == PlannedOptimizerCalls // The optimizer calls matched.
            && _trainingForwards == PlannedTrainingForwards // The training passes matched.
            && _backwardPasses == PlannedBackwardPasses // The backward passes matched.
            && _generations == PlannedGenerations // The generations matched.
            && _scoringForwards == PlannedScoringForwards; // The scoring passes matched.

        var answerChangedA = afterA.Zip(beforeA).Any(pair => pair.First.Produced != pair.Second.Produced); // Whether at least one answer of arm A changed.
        var answerChangedB = afterB.Zip(beforeB).Any(pair => pair.First.Produced != pair.Second.Produced); // Whether at least one answer of arm B changed.
        var nllChangedA = afterA.Zip(beforeA).Any(pair => Math.Abs(pair.First.AnswerNll - pair.Second.AnswerNll) > ToleranceAbsolute); // Whether the confidence of arm A shifted.
        var nllChangedB = afterB.Zip(beforeB).Any(pair => Math.Abs(pair.First.AnswerNll - pair.Second.AnswerNll) > ToleranceAbsolute); // Whether the confidence of arm B shifted.

        var hypothesis = fixtureValid && deltaB.MaxAbsolute > 0d && nllChangedB // The conditions for confirming the hypothesis of the passport.
            ? "CONFIRMED_FOR_NAMED_UNIT"
            : fixtureValid ? "NOT_CONFIRMED" : "INVALID_FIXTURE";

        var metrics = new
        {
            experiment = "P03-PRIMARY-01", // The name of the experiment.
            factor = "наличие обратного прохода в одном и том же учебном шаге", // The only distinguishing factor.
            domain = "знак результата целочисленной разности в C#", // The domain topic of the training.
            native_path = new
            {
                trainer = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep", // The native training step.
                backward = "04.TrainingLoop/Trainer.cs::BackwardLoss", // The native backward pass.
                optimizer = "04.TrainingLoop/Optimizers/AdamW.cs::Step", // The native optimizer step.
                source_identity = sourceIdentity // The actual fingerprints of these files and of arm A's patch.
            },
            start = new
            {
                bundle = Bundle, // Where the saved start is taken from.
                weights_sha256 = WeightsSha256, // The declared fingerprint of the start's weights.
                restored_weights_sha256 = startHash, // The actual fingerprint of the restored numbers.
                optimizer_moments = "нулевые", // The optimizer moments at the start.
                optimizer_step = 0, // The optimizer step counter at the start.
                bundle_optimizer_step_not_loaded = savedOptimizer.Step, // What lay in the set and was not loaded.
                random_state_step = randomSnapshot.RandomStateStep, // The step number of the generator snapshot.
                continuation_of_step_400 = false, // This is explicitly not a continuation of step 400.
                arms_start_identical = true // Both arms started from one state.
            },
            budget_planned = new
            {
                optimizer_calls = PlannedOptimizerCalls, // The assigned number of optimizer calls.
                training_forwards = PlannedTrainingForwards, // The assigned number of training forward passes.
                backward_passes = PlannedBackwardPasses, // The assigned number of backward passes.
                generations = PlannedGenerations, // The assigned number of generations.
                scoring_forwards = PlannedScoringForwards // The assigned number of scoring passes.
            },
            budget_actual = new
            {
                optimizer_calls = _optimizerCalls, // The actual number of optimizer calls.
                training_forwards = _trainingForwards, // The actual number of training forward passes.
                backward_passes = _backwardPasses, // The actual number of backward passes.
                generations = _generations, // The actual number of generations.
                scoring_forwards = _scoringForwards, // The actual number of scoring passes.
                training_token_presentations = _trainingTokenPresentations, // How many tokens are presented on the training passes.
                panel_token_presentations = _panelTokenPresentations, // How many tokens are presented on the readout panel.
                matches_plan = budgetMatches // Whether the fact matched the plan.
            },
            panel = new
            {
                rows = panel.Select(row => new { row.Id, row.Prompt, gold = row.Gold, retention_row = row.Retention }).ToArray(), // The composition of the panel.
                gold_source = "буквальный знак обычной целочисленной разности, посчитанный независимо от модели", // Where the reference is taken from.
                generation = new { max_new_tokens = 1, temperature = 0f, top_k = 0, top_p = 1f, verified_eos = (int?)null, seed = GenerationSeed } // The generation settings.
            },
            arm_a = ArmSummary(beforeA, afterA, outcomeA.Loss, deltaA, answerChangedA, nllChangedA), // The summary of arm A.
            arm_b = ArmSummary(beforeB, afterB, lossB, deltaB, answerChangedB, nllChangedB), // The summary of arm B.
            oracle = new
            {
                rule = "настоящий сдвиг именованных весов и изменение нативной потери или ответа, а не отметка PASS и не название сохранённой точки", // The oracle of usefulness from the passport.
                arm_a_named_weight_shift = deltaA.MaxAbsolute, // The shift of arm A's named weights.
                arm_b_named_weight_shift = deltaB.MaxAbsolute, // The shift of arm B's named weights.
                arm_a_answer_changed = answerChangedA, // Whether the answer of arm A changed.
                arm_b_answer_changed = answerChangedB, // Whether the answer of arm B changed.
                arm_a_answer_confidence_changed = nllChangedA, // Whether the confidence of arm A changed.
                arm_b_answer_confidence_changed = nllChangedB, // Whether the confidence of arm B changed.
                tolerance = new { absolute = ToleranceAbsolute, relative = ToleranceRelative, floor = ToleranceFloor } // The tolerance of numeric equality.
            },
            control = new
            {
                fixture_valid = fixtureValid, // The outcome of the harness control.
                arm_a_unchanged_by_digest = armAUnchangedByHash, // The fingerprint of arm A matched the start.
                arm_a_within_tolerance = armAWithinTolerance, // The shift of arm A fitted into the tolerance.
                reference_intact = referenceIntact // The unchanged copy of S0 stayed the same.
            },
            cost = new
            {
                wall_ms_total = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_ms_total = cpuMs, // The processor time of the run.
                peak_working_set_bytes = peakBytes, // The working set peak of the process.
                wall_ms_arm_a_training = watchA.Elapsed.TotalMilliseconds, // The time of arm A's training step.
                wall_ms_arm_b_training = watchB.Elapsed.TotalMilliseconds, // The time of arm B's training step.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The assigned time limit of the run.
                runtime_within_deadline = Watch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds // Whether the run fitted into the limit.
            },
            model_layers = new
            {
                total_parameter_arrays = policyA.Parameters().Count(), // Number arrays in the model in all.
                trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
                frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
                transformer_blocks = policyA.Blocks.Count, // How many blocks the model has.
                unit_flow_levels = "не применяется: опыт работает прямым вызовом нативного учителя, уровни Unit/Flow не задействованы" // An honest mark.
            },
            not_proven = new[]
            {
                "независимый контроль конечными разностями не выполнялся: он потребовал бы дополнительных проходов сверх точного бюджета паспорта", // What the experiment did not do.
                "обобщение на другие предметные области и другие модели не проверялось", // The boundaries of the domain.
                "исторические 49/50 этим опытом не подтверждаются и не опровергаются: нет согласованной родословной" // A direct requirement of the passport.
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The machine metrics as a separate file.

        if (!budgetMatches) throw new InvalidOperationException( // A divergence of plan and fact is a refusal directly by the passport.
            $"P0301_BUDGET_MISMATCH:opt{_optimizerCalls}/fwd{_trainingForwards}/bwd{_backwardPasses}/gen{_generations}/score{_scoringForwards}");

        Say($"A: верных {beforeA.Count(r => r.Correct)} -> {afterA.Count(r => r.Correct)}; B: верных {beforeB.Count(r => r.Correct)} -> {afterB.Count(r => r.Correct)}");
        Say($"бюджет: вызовов оптимизатора {_optimizerCalls}/{PlannedOptimizerCalls}, учебных проходов {_trainingForwards}/{PlannedTrainingForwards}, обратных проходов {_backwardPasses}/{PlannedBackwardPasses}, порождений {_generations}/{PlannedGenerations}, оценивающих проходов {_scoringForwards}/{PlannedScoringForwards}");

        var validity = fixtureValid // The fitness of the training comparison.
            ? (deltaB.MaxAbsolute > 0d ? "VALID_FOR_NAMED_UNIT" : "VALID_BUT_NO_LEARNING_OBSERVED")
            : "INVALID_FIXTURE";
        WriteStatus(fixtureValid ? "TERMINAL_OK" : "TERMINAL_INVALID_FIXTURE", validity, hypothesis, null,
            fixtureValid
                ? "оба плеча выполнены полностью; панель снята четыре раза; контроль оснастки пройден"
                : "оба плеча выполнены, но плечо A сдвинуло веса без обратного прохода: оснастка негодна",
            metrics);
        Say($"готово за {Watch.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)} с");
        return fixtureValid ? 0 : 5; // An unfit harness does not hide behind a zero exit code.
    }

    /// <summary>The summary of one arm: what was on the panel before and what it became after.</summary>
    private static object ArmSummary(List<PanelRow> before, List<PanelRow> after, float trainLoss,
        NamedDeltaResult delta, bool answerChanged, bool nllChanged) => new
        {
            train_loss_at_step = trainLoss, // The loss of the training step: read on the weights before the update.
            correct_before = before.Count(r => r.Correct), // Right rows before.
            correct_after = after.Count(r => r.Correct), // Right rows after.
            retention_correct_before = before.Count(r => r.RetentionRow && r.Correct), // Right training rows before.
            retention_correct_after = after.Count(r => r.RetentionRow && r.Correct), // Right training rows after.
            exam_correct_before = before.Count(r => !r.RetentionRow && r.Correct), // Right exam rows before.
            exam_correct_after = after.Count(r => !r.RetentionRow && r.Correct), // Right exam rows after.
            named_weight_shift_max_absolute = delta.MaxAbsolute, // The largest shift of the named weights.
            named_weight_shift_max_relative = delta.MaxRelative, // The largest relative shift.
            any_answer_changed = answerChanged, // Whether at least one answer changed.
            any_answer_confidence_changed = nllChanged, // Whether at least one confidence changed.
            rows = after.Select(row => new
            {
                row.Id, // The name of the panel row.
                gold = row.Gold, // The right answer computed independently.
                retention_row = row.RetentionRow, // A training row or an exam row.
                produced_before = before.First(x => x.Id == row.Id).Produced, // What the model output before.
                produced_after = row.Produced, // What the model outputs after.
                correct_before = before.First(x => x.Id == row.Id).Correct, // Whether the answer was right before.
                correct_after = row.Correct, // Whether the answer is right after.
                log_p_plus_before = before.First(x => x.Id == row.Id).LogPlus, // The log-probability of the plus before.
                log_p_plus_after = row.LogPlus, // The same quantity after.
                log_p_minus_before = before.First(x => x.Id == row.Id).LogMinus, // The log-probability of the minus before.
                log_p_minus_after = row.LogMinus, // The same quantity after.
                answer_nll_before = before.First(x => x.Id == row.Id).AnswerNll, // The loss at the answer position before.
                answer_nll_after = row.AnswerNll, // The same loss after.
                answer_nll_delta = row.AnswerNll - before.First(x => x.Id == row.Id).AnswerNll // How much the loss of the answer changed.
            }).ToArray()
        };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P03-PRIMARY-01", // The name of the experiment.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            real_training_performed = _backwardPasses > 0, // Whether there was real training in the run.
            real_training_note = "плечо B выполнило настоящий нативный учебный шаг с обратным проходом; плечо A — назначенная абляция того же шага", // An honest explanation.
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            optimizer_calls = _optimizerCalls, // How many optimizer calls were performed.
            training_forwards = _trainingForwards, // How many training forward passes were performed.
            backward_passes = _backwardPasses, // How many backward passes were performed.
            generations = _generations, // How many generations were performed.
            scoring_forwards = _scoringForwards, // How many scoring passes were performed.
            elapsed_ms = Watch.Elapsed.TotalMilliseconds, // The time of the run.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), // The time of the end.
            metrics // The full metrics, when they exist.
        }, Json));

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>A log line with a time mark: it shows what happened and when.</summary>
    private static void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

    /// <summary>The fingerprint of the bytes in lower-case hexadecimal characters.</summary>
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of the text in the UTF-8 encoding without a byte order mark.</summary>
    private static string Sha256Text(string literal) => Sha(new UTF8Encoding(false).GetBytes(literal));

    /// <summary>
    /// The reference of the right answer. It is computed from the prompt itself by an ordinary integer
    /// difference and is NEVER taken from the answer of the model under check.
    /// </summary>
    private static string GoldSign(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this domain.
        const string tail = " ="; // The unchanging tail of the prompt of this domain.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P0301_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // Between the head and the tail stands the task itself.
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0301_PROMPT_NO_MINUS:" + prompt); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        var difference = left - right; // An ordinary integer difference.
        return difference > 0 ? "+" : difference < 0 ? "-" : "0"; // The literal sign of the result.
    }

    /// <summary>The optimizer state bindings only by the q/v adapters actually attached.</summary>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var attached = Enumerable.Range(0, model.Blocks.Count) // All the blocks of the model are walked through.
            .SelectMany(block => new[] { "q_proj", "v_proj" } // For each block, both assigned outputs.
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!)) // The really applied adapter is taken.
            .ToArray();
        var allowed = attached.SelectMany(adapter => adapter.AdapterParameters) // All the parameters of these adapters.
            .Select(entry => entry.Parameter) // The number arrays themselves.
            .ToHashSet(ReferenceEqualityComparer.Instance); // The comparison is by reference and not by value.
        return model.GetCheckpointParameterEntries() // The named entries of the checkpoint.
            .Where(entry => allowed.Contains(entry.Parameter)) // Only the adapter ones remain.
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter)) // The binding of a name to an array.
            .OrderBy(entry => entry.Key, StringComparer.Ordinal) // The order of the names is pinned.
            .ToArray();
    }

    /// <summary>The named weights of the model: the checkpoint name -> the numbers themselves.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> NamedWeights(LlmModel model)
        => model.GetCheckpointParameterEntries() // The named entries of the checkpoint.
            .Where(entry => entry.Parameter.Value.RequiresGrad) // Only those allowed to be changed are taken.
            .OrderBy(entry => entry.Key, StringComparer.Ordinal) // The order of the names is pinned.
            .Select(entry => new KeyValuePair<string, float[]>(entry.Key, entry.Parameter.Value.Data)) // The name and the reference to the numbers.
            .ToArray();

    /// <summary>A full copy of the named numbers: needed so that the "before and after" comparison does not look at one and the same memory.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> CopyNamed(LlmModel model)
        => NamedWeights(model).Select(entry => new KeyValuePair<string, float[]>(entry.Key, (float[])entry.Value.Clone())).ToArray();

    /// <summary>The numbers of the array in bytes: needed for the fingerprint of a named weight.</summary>
    private static byte[] ToBytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)]; // The place for all the numbers.
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length); // The numbers are carried over as they are, without conversions.
        return bytes; // The ready bytes.
    }

    /// <summary>The shift of the named weights between two snapshots of one and the same model.</summary>
    private static NamedDeltaResult NamedDelta(
        IReadOnlyList<KeyValuePair<string, float[]>> before,
        IReadOnlyList<KeyValuePair<string, float[]>> after)
    {
        var perName = new Dictionary<string, object>(before.Count); // The readings for each name.
        var changed = new List<string>(); // The names of the weights that really shifted.
        var maxAbsolute = 0d; // The largest absolute difference over all the numbers.
        var maxRelative = 0d; // The largest relative difference over all the numbers.
        for (var index = 0; index < before.Count; index++) // The names go in one and the same pinned order.
        {
            var name = before[index].Key; // The name of the weight.
            if (after[index].Key != name) throw new InvalidOperationException("P0301_NAMED_ORDER_DIFFERS:" + name); // The order of the names must match.
            var left = before[index].Value; // The numbers before.
            var right = after[index].Value; // The numbers after.
            var localMaxAbsolute = 0d; // The largest absolute difference of this weight.
            var localMaxRelative = 0d; // The largest relative difference of this weight.
            var changedCount = 0; // How many numbers of this weight shifted.
            for (var position = 0; position < left.Length; position++) // Each number is compared separately.
            {
                var difference = Math.Abs((double)right[position] - left[position]); // The absolute difference.
                if (difference > 0d) changedCount++; // Any nonzero shift is counted.
                if (difference > localMaxAbsolute) localMaxAbsolute = difference; // The update of the largest absolute one.
                var baseline = Math.Abs((double)left[position]); // The magnitude of the original number.
                if (baseline >= ToleranceFloor) // The relative difference makes sense only outside the neighbourhood of zero.
                {
                    var relative = difference / baseline; // The relative difference.
                    if (relative > localMaxRelative) localMaxRelative = relative; // The update of the largest relative one.
                }
            }
            perName[name] = new
            {
                values = left.Length, // How many numbers are in this weight.
                changed_values = changedCount, // How many numbers shifted.
                max_absolute_delta = localMaxAbsolute, // The largest absolute difference.
                max_relative_delta = localMaxRelative, // The largest relative difference.
                sha256_before = Sha(ToBytes(left)), // The fingerprint of the numbers before.
                sha256_after = Sha(ToBytes(right)) // The fingerprint of the numbers after.
            };
            if (changedCount > 0) changed.Add(name); // The name gets into the list of the shifted ones.
            if (localMaxAbsolute > maxAbsolute) maxAbsolute = localMaxAbsolute; // The overall largest absolute one.
            if (localMaxRelative > maxRelative) maxRelative = localMaxRelative; // The overall largest relative one.
        }
        return new NamedDeltaResult(maxAbsolute, maxRelative, changed, perName); // The ready reading of the shift.
    }

    /// <summary>Whether the shift fits into the passport's tolerance of numeric equality.</summary>
    private static bool WithinTolerance(NamedDeltaResult delta)
        => delta.MaxAbsolute <= ToleranceAbsolute && delta.MaxRelative <= ToleranceRelative;

    /// <summary>Whether all the optimizer moments stayed zero.</summary>
    private static bool AllMomentsZero(AdamWPortableState state)
        => state.Entries.All(entry => entry.FirstMoment.All(value => value == 0f) && entry.SecondMoment.All(value => value == 0f));

    /// <summary>The fingerprint of all the numbers of the model: it shows whether the state has changed.</summary>
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream(); // The buffer into which the shapes and the numbers are put in order.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // Binary write without conversions.
        foreach (var parameter in parameters) // The order of the arrays is set by the model itself, and it is the same in the copies.
        {
            writer.Write(parameter.Value.Shape.Rank); // The fingerprint includes the number of axes of the array.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension); // And the length of each axis.
            foreach (var value in parameter.Value.Data) writer.Write(value); // And all the numbers of the array.
        }
        writer.Flush(); // The buffer is flushed completely before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant(); // The fingerprint in lower-case characters.
    }

    /// <summary>The equality of two panel captures by the answers and both log-probabilities.</summary>
    private static bool PanelsEqual(List<PanelRow> left, List<PanelRow> right)
        => left.Count == right.Count && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.Produced == pair.Second.Produced &&
            pair.First.LogPlus.Equals(pair.Second.LogPlus) && pair.First.LogMinus.Equals(pair.Second.LogMinus));

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n') // Any line breaks are converted to LF.
            .Select(line => line.TrimEnd()) // Trailing spaces are removed from each line.
            .ToArray();
        var body = string.Join("\n", lines).TrimEnd('\n'); // Extra empty lines at the end are removed.
        File.WriteAllText(path, body.Length == 0 ? string.Empty : body + "\n", new UTF8Encoding(false)); // One line break at the end of the file.
    }

    /// <summary>One row of a panel capture: what was asked, what was received and how confidently.</summary>
    private sealed record PanelRow(string Id, string Prompt, string Gold, bool RetentionRow,
        string Produced, bool Correct, float LogPlus, float LogMinus, double AnswerNll, string StopReason);

    /// <summary>The reading of the shift of the named weights between two snapshots.</summary>
    private sealed record NamedDeltaResult(double MaxAbsolute, double MaxRelative,
        IReadOnlyList<string> ChangedNames, IReadOnlyDictionary<string, object> PerName);
}
