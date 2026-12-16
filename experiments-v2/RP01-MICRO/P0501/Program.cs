// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P05-PRIMARY-01: the sum against the mean in the score of the answer.
//
// The statement in human terms. When the model learns a preference, it needs one
// "score of the answer". Today it is computed as the SUM of the scores of all the tokens of the answer,
// so a long answer automatically gets a worse score than a short one
// simply because of the number of summands. The experiment checks whether anything changes
// if the WEIGHTED MEAN over the very same scored tokens is computed.
//
// One factor:
//   Arm A is the sum (the present behaviour of the trainer).
//   Arm B is the weighted mean over the same set of scored positions, with
//             a consistently changed denominator of the derivative.
// The same are: the prompts, the preferred and the rejected answers, the starting weights,
// the moments and the counter of the optimizer, the random number generator, the reference model,
// the number of updates, the order of the pairs and the whole readout panel.
//
// The set is chosen so that the length matters: in two pairs the preferred answer
// is short and the rejected one long, in two it is the other way round.
//
// The traps of the previous executors, closed explicitly here:
//   1) the reward margin inside a step is computed BEFORE the optimizer is applied,
//      so the record of the step describes the state BEFORE the update and not
//      the published weights; the final state is captured separately;
//   2) three different shares are not called by the one word "accuracy";
//   3) 0 -> 0 is not passed off as training or retention;
//   4) the bare numeric values of the losses are NOT compared between the arms: the sum and
//      the mean have different units.
//
// The product code, the product tests and the former results are not changed.

using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // Needed for the UTF-8 encoding without a byte order mark.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The materialiser of exact preference pairs is taken from here.
using ContinuousLearning; // The admission bridge, the training step and the arm's reduction are taken from here.
using DPO; // The native checking score of the mean over the mask is taken from here.
using DPO.Models; // The author kind of a pair's side and the ready batch of a pair are taken from here.
using Inference; // The product's own text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the base's initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop.Optimizers; // The portable state of the AdamW optimizer lives here.
using TransformerModel; // The model and the snapshot of its random number generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0501Experiment;

/// <summary>The host of experiment P05-PRIMARY-01: two arms, one panel, one distinguishing denominator.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0501"; // The root of the isolated host of the experiment.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common saved starting point.

    // ── The fingerprint pinned straight in the passport ─────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The S0 weights from the passport.
    private const int CardOptimizerStep = 400; // The optimizer step counter from the passport.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The source snapshot named by the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.
    private const int GenerationSeed = 62001; // The seed of the text generator on the readout panel.

    // ── The native sources that this experiment reproduces ───────────────────────────
    private const string NativeTrainerPath = Root + "/11.DPO/DpoTrainer.cs"; // The assigned preference trainer and the changed methods.
    private const string NativeMaterialPath = Root + "/11.DPO/Models/DpoExactPairMaterial.cs"; // The exact pair material and its check.
    private const string NativeMaterializerPath = Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"; // The materialiser of exact pairs.
    private const string NativePreparationPath = Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs"; // The preparation of the batch lives there.
    private const string BridgePath = HostRoot + "/src/P0501AdmissionBridge.cs"; // The bridge of the experiment to the product's admission door.
    private const string ReductionPath = HostRoot + "/src/B/P0501ResponseReduction.cs"; // The only place where the arms diverge.
    private const string StepPath = HostRoot + "/src/P0501PreferenceStep.cs"; // The narrow copy of the preference training step.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const float DpoLearningRate = 1e-5f; // The preference training rate from the passport.
    private const float Beta = 0.1f; // The coefficient of the reward margin; the same value is in the native trainer.
    private const int UpdatesPerArm = 4; // Four updates per arm.
    private const int PairsPerUpdate = 4; // Four pairs in each update.
    private const int PlannedOptimizerCalls = 2 * UpdatesPerArm; // Eight updates for both arms.
    private const int PlannedPairPresentations = 2 * UpdatesPerArm * PairsPerUpdate; // Thirty-two pair presentations.
    private const int PlannedTrainingForwards = 128; // The limit of the training forward passes from the passport.
    private const int PlannedTrainingBackwards = 64; // The limit of the training backward passes from the passport.
    private const int PlannedGenerations = 32; // Four panel captures of eight generations each.
    private const int PlannedScoringBatches = 32; // Four panel captures of eight candidate scoring batches each.
    private const int MaxModelForwards = 1200; // The overall limit of the model's forward passes from the passport.
    private const int GenerationMaxNewTokens = 8; // No more than eight tokens in the generator's answer.

    // ── The tolerance of numeric equality for the harness control ────────────────────
    private const double DerivativeEpsilon = 1e-3; // The step of the central difference from the passport.
    private const double DerivativeToleranceAbsolute = 1e-4; // The limit of the derivative's absolute difference.
    private const double DerivativeToleranceRelative = 1e-2; // The limit of the derivative's relative difference.
    private const double EqualityTolerance = 1e-6; // The limit of the divergence of quantities that must match.
    private const double ToleranceFloor = 1e-6; // Below this quantity only the absolute difference is compared.

    // ── The time limits from the passport ────────────────────────────────────────────
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _stepCalls; // How many updates were actually performed.
    private static int _pairPresentations; // How many pairs were actually presented to the training.
    private static int _trainingForwards; // How many training forward passes were actually performed.
    private static int _trainingBackwards; // How many training backward passes were actually performed.
    private static int _optimizerApplications; // How many times the optimizer was actually applied.
    private static int _generations; // How many generations were actually performed on the panel.
    private static int _scoringBatches; // How many candidate scoring batches were actually performed.
    private static int _modelForwards; // How many forward passes of the model in all, including the generation and the control.
    private static int _panelTokenPresentations; // How many tokens are presented on the readout panel.
    private static int _trainingTokenPresentations; // How many tokens are presented on the training passes.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings for writing the readings.

    // The candidates by which the panel is measured: two short and two long.
    private static readonly string[] Candidates = ["+", "-", "positive", "negative"]; // One and the same set in all the captures.
    private static readonly string[] ShortCandidates = ["+", "-"]; // The short answers: one character.
    private static readonly string[] LongCandidates = ["positive", "negative"]; // The long answers: eight characters.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main(string[] args)
    {
        // A separate mode for correcting the report: it does NOT launch the experiment and does not access
        // the model. It reads the data of the attempt already saved and writes a corrected
        // receipt into a new directory without touching a single former file.
        if (args.Length == 1 && args[0] == "audit-correction-r29")
            return P0501AuditCorrectionR29.Run(ResultRoot);
        if (args.Length > 0 && string.Equals(args[0], P0501AuditCorrection79Postprocess.ModeName, StringComparison.Ordinal))
        {
            try // A refusal of the post-processor must be visible and must not pretend to be a success.
            {
                return P0501AuditCorrection79Postprocess.Run(ResultRoot); // The correction of the receipt from the saved data.
            }
            catch (Exception failure) // A refusal of the report correction is not hidden.
            {
                Console.Error.WriteLine(failure); // The full trace of the refusal goes into the error stream.
                return 7; // A nonzero exit code: the correction of the receipt did not take place.
            }
        }

        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("TERMINAL_FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null); // The acceptance document records the refusal.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the restoration of the start, the control, two arms, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[] // Five files from the passport plus the description of the generation, needed for the configuration.
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "generation.json"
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
            if (!File.Exists(path)) throw new InvalidOperationException("P0501_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected }); // The inventory row.
            if (expected is not null && actual != expected) throw new InvalidOperationException("P0501_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P0501_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The identities of the sources and the description of the arms' difference before the first model call ──
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current branch tip.
        var sourceIdentity = new[] // The passport requires the actual fingerprints of the reproduced path to be pinned.
        {
            ("native_dpo_trainer", NativeTrainerPath), // The assigned preference trainer: the changed methods are copied from here.
            ("native_exact_material", NativeMaterialPath), // The exact pair material and the check of the masks.
            ("native_materializer", NativeMaterializerPath), // The assigned materialiser of exact pairs.
            ("native_preparation", NativePreparationPath), // The preparation of the pairs and the assembling of the batch.
            ("experiment_admission_bridge", BridgePath), // The bridge of the experiment to the product's admission door.
            ("experiment_reduction_ab", ReductionPath), // The only place where the arms diverge.
            ("experiment_preference_step", StepPath) // The narrow copy of the preference training step.
        }.Select(entry => new
        {
            role = entry.Item1, // The role of the file in the experiment.
            path = entry.Item2, // Where the file lies.
            sha256 = File.Exists(entry.Item2) ? Sha(File.ReadAllBytes(entry.Item2)) : "ОТСУТСТВУЕТ", // The actual fingerprint of the bytes.
            bytes = File.Exists(entry.Item2) ? new FileInfo(entry.Item2).Length : -1L // The file size in bytes.
        }).ToArray();
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        var factorDescription = new
        {
            what_differs = "только свёртка оценки ответа и согласованный с ней знаменатель производной", // The only difference.
            arm_a = "сумма оценок всех оценённых знаков ответа; производная без деления — это нынешнее поведение тренера", // Arm A.
            arm_b = "взвешенное среднее по ТОМУ ЖЕ набору оценённых знаков; производная делится на тот же суммарный вес", // Arm B.
            implemented_in = ReductionPath, // Where this is written.
            copied_from = new[]
            {
                NativeTrainerPath + "::ComputeTargetLogProbs (строки 1116..1149)", // Where the reduction is copied from.
                NativeTrainerPath + "::BackwardLogProbs (строки 1152..1201)" // Where the derivative is copied from.
            },
            native_switch_note = "нативный метод уже умеет обе свёртки и выбирает их флагом sumTargets, жёстко заданным равенством материала точной версии; опыт делает этот выбор явным", // An honest binding.
            objective_version_is_experimental = true, // This is NOT a native receipt of the objective.
            everything_else_identical = new[]
            {
                "запросы, предпочитаемые и отвергаемые ответы", "стартовые веса", "моменты и счётчик оптимизатора",
                "состояние генератора случайных чисел", "эталонная модель", "коэффициент запаса 0.1",
                "скорость обучения 1e-5", "число обновлений", "порядок пар", "панель считывания"
            }
        };
        WriteStatus("RUNNING", "UNKNOWN", "OPEN", null, "опознавательные признаки закреплены до первого вызова модели", new
        {
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            source_identity = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest, // The inventory of the inputs with the fingerprints.
            factor = factorDescription // The exact description of the difference of arm A from arm B.
        });
        Say("опознавательные признаки записаны в приёмный документ до первого обращения к модели");

        // ── 3. The data of the experiment: the training, the exam and the retention ──
        var trainRows = new (string Prompt, string Chosen, string Rejected)[] // The four training pairs from the passport.
        {
            ("C# sign 9-4:", "+", "negative"), // The preferred one is short, the rejected one long.
            ("C# sign 4-9:", "negative", "+"), // The preferred one is long, the rejected one short.
            ("C# sign 8-2:", "positive", "-"), // The preferred one is long, the rejected one short.
            ("C# sign 2-8:", "-", "positive") // The preferred one is short, the rejected one long.
        };
        if (trainRows.Length != PairsPerUpdate) throw new InvalidOperationException("P0501_TRAIN_SIZE:" + trainRows.Length); // There are exactly four training pairs.
        var longChosenCount = trainRows.Count(row => row.Chosen.Length > row.Rejected.Length); // How many pairs with a long preferred answer.
        var shortChosenCount = trainRows.Count(row => row.Chosen.Length < row.Rejected.Length); // How many pairs with a short preferred answer.
        if (longChosenCount != 2 || shortChosenCount != 2) throw new InvalidOperationException("P0501_LENGTH_DESIGN_BROKEN"); // The set must be balanced by length.

        var examRows = new[] { ("E1", "C# sign 7-3:"), ("E2", "C# sign 3-7:") }; // The exam prompts from the passport.
        var donorRows = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")) // The donor's rows for the retention.
            .RootElement.GetProperty("rows").EnumerateArray()
            .Select(row => (
                Id: row.GetProperty("id").GetString()!, // The identifying name of the donor's row.
                Prompt: row.GetProperty("prompt").GetString()!, // The prompt of the donor's row.
                Answer: row.GetProperty("answer").GetString()!)) // The answer recorded by the donor.
            .ToArray();
        if (donorRows.Length != 2) throw new InvalidOperationException("P0501_DONOR_SIZE:" + donorRows.Length); // There are exactly two retention rows.

        // The independent reference: the literal sign of an ordinary integer difference.
        // It is computed from the prompt itself and is NEVER taken from the model's answer.
        var panel = trainRows.Select((row, index) => new PanelSpec(
                "T" + (index + 1), row.Prompt, GoldFor(row.Prompt), "обучение")) // Four training rows.
            .Concat(examRows.Select(row => new PanelSpec(
                row.Item1, row.Item2, GoldFor(row.Item2), "экзамен"))) // Two exam rows.
            .Concat(donorRows.Select(row => new PanelSpec(
                "R-" + row.Id, row.Prompt, [row.Answer], "удержание"))) // Two rows of the retention of the former skill.
            .ToArray();
        if (panel.Length != 8) throw new InvalidOperationException("P0501_PANEL_SIZE:" + panel.Length); // The panel of exactly eight rows.

        foreach (var row in trainRows) // The preferred answer of each training pair must match the independent reference.
            if (!GoldFor(row.Prompt).Contains(row.Chosen, StringComparer.Ordinal))
                throw new InvalidOperationException("P0501_TRAIN_CHOSEN_DISAGREES_WITH_GOLD:" + row.Prompt);
        foreach (var row in donorRows) // The retention reference must match the donor's answer.
            if (!GoldForDonor(row.Prompt).Contains(row.Answer, StringComparer.Ordinal))
                throw new InvalidOperationException("P0501_DONOR_DISAGREES_WITH_GOLD:" + row.Id);
        Say("эталон правильного ответа посчитан независимо от модели и совпал и с набором обучения, и с донором");

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json"))) // The codec declaration is read as it is.
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256")) // A different codec would mean different material.
                throw new InvalidOperationException("P0501_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null) // The passport requires the absence of the end marker to be checked.
                throw new InvalidOperationException("P0501_EOS_NOT_NULL");
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0501_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in new[] { "C# sign 9-4:", "C# result sign: 9-4 =", "+", "-", "positive", "negative" }) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected)) // A divergence would mean a different codec.
                throw new InvalidOperationException("P0501_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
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
            ?? throw new InvalidOperationException("P0501_RANDOM_STATE_UNREADABLE");
        var savedOptimizerBytes = File.ReadAllBytes(Bundle + "/S0.optimizer.bin"); // The bytes of the saved optimizer state.
        var savedOptimizer = AdamWPortableState.FromBytes(savedOptimizerBytes) // The saved moments and step counter of the set.
            ?? throw new InvalidOperationException("P0501_OPTIMIZER_STATE_UNREADABLE");
        if (savedOptimizer.Step != CardOptimizerStep) throw new InvalidOperationException("P0501_OPTIMIZER_STEP_DIFFERS:" + savedOptimizer.Step); // The passport named step 400.

        // ── 6. Restoring independent copies of the saved start ──────────────────────
        LlmModel RestoreStart() // Each call gives a SEPARATE model with the same numbers.
        {
            LlmModel model; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
            LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and the same stream.
            model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
            model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.
            return model; // The ready independent copy of the saved start.
        }

        Say("восстановление пяти независимых копий сохранённого старта: обучаемые A и B, по эталону на плечо и одна для контроля оснастки");
        var policyA = RestoreStart(); // The trainable model of arm A.
        var policyB = RestoreStart(); // The trainable model of arm B.
        var referenceA = RestoreStart(); // The unchanged reference of arm A.
        var referenceB = RestoreStart(); // The unchanged reference of arm B.
        var controlModel = RestoreStart(); // A model only for the harness control: its weights do not change.
        foreach (var parameter in referenceA.Parameters()) parameter.Value.RequiresGrad = false; // Reference A is frozen before any training.
        foreach (var parameter in referenceB.Parameters()) parameter.Value.RequiresGrad = false; // Reference B is frozen before any training.

        var startHash = ParametersHash(policyA.Parameters()); // The fingerprint of all the numbers of the restored start.
        if (ParametersHash(policyB.Parameters()) != startHash) throw new InvalidOperationException("P0501_ARM_START_DIFFERS"); // The arms must start from one state.
        var referenceHashBeforeA = ParametersHash(referenceA.Parameters()); // The fingerprint of arm A's reference before the training.
        var referenceHashBeforeB = ParametersHash(referenceB.Parameters()); // The fingerprint of arm B's reference before the training.
        if (referenceHashBeforeA != startHash || referenceHashBeforeB != startHash)
            throw new InvalidOperationException("P0501_REFERENCE_NOT_S0"); // The reference must be exactly the original S0.

        var trainableCount = policyA.Parameters().Count(p => p.Value.RequiresGrad); // How many arrays may be changed.
        var frozenCount = policyA.Parameters().Count(p => !p.Value.RequiresGrad); // How many arrays are frozen.
        if (trainableCount == 0 || frozenCount == 0) throw new InvalidOperationException("P0501_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        Say($"старт восстановлен: отпечаток весов {startHash[..16]}…, обучаемых массивов {trainableCount}, замороженных {frozenCount}; в наборе счётчик шага оптимизатора {savedOptimizer.Step}");

        // ── 7. The readout panel: one and the same in all four captures ─────────────
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.

        CandidateScore ScoreCandidate(LlmModel model, string prompt, string candidate) // The score of one candidate by both reductions.
        {
            var promptIds = Ids(prompt); // The token numbers of the prompt.
            var fullIds = Ids(prompt + candidate); // The token numbers of the prompt together with the answer.
            var responseLength = fullIds.Length - promptIds.Length; // How many tokens the answer itself takes.
            var idsTensor = new Tensor(fullIds.Select(x => (float)x).ToArray(), new TensorShape(1, fullIds.Length)); // The input as one sequence.
            var maskData = new float[fullIds.Length]; // The mask of the scored positions: only the tokens of the answer.
            for (var position = promptIds.Length; position < fullIds.Length; position++) maskData[position] = 1f; // The same convention as in the exact material.
            var maskTensor = new Tensor(maskData, new TensorShape(1, fullIds.Length)); // The mask as a tensor.
            var logits = model.Forward(idsTensor, training: false); // One forward pass of the model.
            _modelForwards++; // The counter of all the forward passes grows.
            _panelTokenPresentations += fullIds.Length; // So many tokens are presented on this pass.
            var sum = ContinuousLearning.P0501ResponseReduction.Reduce(logits, idsTensor, maskTensor, P0501Reduction.ResponseSum); // The sum.
            var mean = ContinuousLearning.P0501ResponseReduction.Reduce(logits, idsTensor, maskTensor, P0501Reduction.ResponseWeightedMean); // The mean.
            return new CandidateScore(candidate, responseLength, sum.Value, mean.Value); // Both quantities are saved separately.
        }

        List<PanelRow> Readout(LlmModel model) // A full capture of the panel: eight generations and eight scoring batches.
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator.
            var rows = new List<PanelRow>(panel.Length); // The rows of the capture by the number of rows of the panel.
            foreach (var spec in panel) // The order of the panel rows is always one and the same.
            {
                var receipt = generator.GenerateDetailed(spec.Prompt, GenerationMaxNewTokens, 0f, 0, 1f, GenerationSeed, null, CancellationToken.None); // No more than eight tokens, without a random choice.
                _generations++; // The counter of generations grows by one.
                _modelForwards += Math.Max(1, receipt.GeneratedTokenCount); // The generation costs one pass per token.
                _panelTokenPresentations += Ids(spec.Prompt).Length; // So many tokens are presented to this generation.
                var raw = receipt.Text.Length > spec.Prompt.Length ? receipt.Text[spec.Prompt.Length..] : receipt.Text; // Only the appended part is taken from the full text.
                var trimmed = raw.TrimEnd(' '); // ONLY the trailing spaces are cut off, as the passport requires.
                var correct = spec.Gold.Contains(trimmed, StringComparer.Ordinal); // Whether the full answer matched one of the permissible strings.
                var scores = Candidates.Select(candidate => ScoreCandidate(model, spec.Prompt, candidate)).ToArray(); // One candidate scoring batch per prompt.
                _scoringBatches++; // The candidate scoring batch took place.
                rows.Add(new PanelRow(spec.Id, spec.Prompt, spec.Gold, spec.Kind, raw, trimmed, correct, receipt.StopReason,
                    receipt.GeneratedTokenCount, scores)); // The row of the reading.
            }
            return rows; // The ready capture of the panel.
        }

        // ── 8. The pairs of both arms are built by one and the same product materialiser ──
        IReadOnlyList<DpoVectorBatch> Materialize((string Prompt, string Chosen, string Rejected)[] rows, string label) // The pairs are built by the product and not by this file.
        {
            var preferences = rows.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, // The preferred side was written by the project's deterministic generator.
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator // The rejected side was written by the same one.
            }).ToArray();
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The materialiser assigned by the passport.
            if (!prepared.IsSuccess || prepared.Value is null)
                throw new InvalidOperationException($"P0501_PREPARE_REFUSED:{label}:{prepared.ErrorCode}:{prepared.ErrorMessage}");
            return prepared.Value; // The ready batches of pairs.
        }

        var batchesA = Materialize(trainRows, "A"); // The batches of arm A.
        var batchesB = Materialize(trainRows, "B"); // The batches of arm B: exactly the same triples of strings.
        if (batchesA.Count != PairsPerUpdate || batchesB.Count != PairsPerUpdate)
            throw new InvalidOperationException("P0501_BATCH_COUNT"); // There are exactly four pairs in each arm.

        // The proof of one factor: the inputs of the arms must match byte for byte.
        // The difference lives only in the reduction and not in the data.
        var factorProof = new List<object>(PairsPerUpdate); // The row-by-row proof for the machine file.
        for (var index = 0; index < PairsPerUpdate; index++)
        {
            var a = batchesA[index]; // The pair of arm A.
            var b = batchesB[index]; // The pair of arm B with the same number.
            var ma = a.Batch.ExactMaterial ?? throw new InvalidOperationException("P0501_NO_EXACT_MATERIAL_A"); // The exact material is mandatory.
            var mb = b.Batch.ExactMaterial ?? throw new InvalidOperationException("P0501_NO_EXACT_MATERIAL_B"); // And in the second arm too.
            if (ma.DigestSha256 != mb.DigestSha256) throw new InvalidOperationException("P0501_MATERIAL_DIGEST_DIFFERS:" + index); // The material must match.
            foreach (var (left, right, name) in new (Tensor, Tensor, string)[]
            {
                (a.Batch.ChosenIds, b.Batch.ChosenIds, "chosen_ids"),
                (a.Batch.RejectedIds, b.Batch.RejectedIds, "rejected_ids"),
                (a.Batch.ChosenResponseMask!, b.Batch.ChosenResponseMask!, "chosen_response_mask"),
                (a.Batch.RejectedResponseMask!, b.Batch.RejectedResponseMask!, "rejected_response_mask")
            })
                if (!left.Data.SequenceEqual(right.Data))
                    throw new InvalidOperationException($"P0501_INPUT_DIFFERS:{name}:{index}"); // The inputs must match.
            if (!a.TeachingVector.SequenceEqual(b.TeachingVector))
                throw new InvalidOperationException("P0501_TEACHING_VECTOR_DIFFERS:" + index); // The training vector must match.
            var chosenScored = ma.ChosenLength - ma.PromptLength; // How many tokens are scored in the preferred side.
            var rejectedScored = ma.RejectedLength - ma.PromptLength; // How many tokens are scored in the rejected side.
            factorProof.Add(new
            {
                pair_index = index, // The number of the pair in the set.
                prompt = ma.Prompt, // The prompt of the pair.
                chosen = ma.Chosen, // The preferred answer.
                rejected = ma.Rejected, // The rejected answer.
                prompt_tokens = ma.PromptLength, // How many tokens are in the prompt.
                chosen_response_tokens = chosenScored, // How many tokens are in the preferred answer.
                rejected_response_tokens = rejectedScored, // How many tokens are in the rejected answer.
                lengths_differ = chosenScored != rejectedScored, // It is exactly on such pairs that the sum and the mean diverge.
                sequence_tokens = ma.SequenceLength, // The full length of the sequence.
                material_digest = ma.DigestSha256, // The fingerprint of the material: it is the same in both arms.
                inputs_identical_between_arms = true // The inputs of the arms matched byte for byte.
            });
        }
        Say("один фактор доказан: входы плеч совпали побайтно, различие живёт только в свёртке оценки ответа");

        // ── 9. The harness control: without it the conclusions have no force ───────
        Say("контроль оснастки 1: равнодлинная пара — сумма и среднее обязаны совпасть");
        var equalLengthRows = new[] { (donorRows[0].Prompt, "+", "-") }; // A pair of equal length on the donor's prompt: both sides have one token each.
        var equalLengthBatch = Materialize(equalLengthRows, "control-equal-length")[0]; // The same product materialisation.
        var equalMaterial = equalLengthBatch.Batch.ExactMaterial!; // The exact material of the control pair.
        if (equalMaterial.ChosenLength != equalMaterial.RejectedLength)
            throw new InvalidOperationException("P0501_CONTROL_PAIR_NOT_EQUAL_LENGTH"); // The control requires sides of equal length.

        var equalIds = equalLengthBatch.Batch.ChosenIds; // The token numbers of the preferred side.
        var equalMask = equalLengthBatch.Batch.ChosenResponseMask!; // The mask of its scored positions.
        var equalLogits = controlModel.Forward(equalIds, training: false); // ONE forward pass; from here on we work with the cached values.
        _modelForwards++; // The counter of all the forward passes grows.
        var equalSum = ContinuousLearning.P0501ResponseReduction.Reduce(equalLogits, equalIds, equalMask, P0501Reduction.ResponseSum); // The sum.
        var equalMean = ContinuousLearning.P0501ResponseReduction.Reduce(equalLogits, equalIds, equalMask, P0501Reduction.ResponseWeightedMean); // The mean.
        var equalGradSum = ContinuousLearning.P0501ResponseReduction.LogitGradient(equalLogits, equalIds, equalMask, 1f, P0501Reduction.ResponseSum); // The derivative of the sum.
        var equalGradMean = ContinuousLearning.P0501ResponseReduction.LogitGradient(equalLogits, equalIds, equalMask, 1f, P0501Reduction.ResponseWeightedMean); // The derivative of the mean.
        var equalValueGap = Math.Abs((double)equalSum.Value - equalMean.Value); // The divergence of the scores.
        var equalGradGap = equalGradSum.Zip(equalGradMean).Max(pair => Math.Abs((double)pair.First - pair.Second)); // The largest divergence of the derivatives.
        var equalLengthPassed = equalMaterial.ChosenLength == equalMaterial.RejectedLength
            && Math.Abs(equalSum.MaskWeight - 1f) < EqualityTolerance // The total weight equals one: one token is scored.
            && equalValueGap <= EqualityTolerance // The scores must match.
            && equalGradGap <= EqualityTolerance; // The derivatives must match.
        if (!equalLengthPassed) throw new InvalidOperationException(
            $"P0501_CONTROL_EQUAL_LENGTH_FAILED:value_gap={equalValueGap:E3}:grad_gap={equalGradGap:E3}"); // A broken harness is a refusal of the experiment.
        Say($"контроль 1 пройден: оценённых позиций {equalSum.ScoredPositions}, расхождение оценок {equalValueGap:E3}, расхождение производных {equalGradGap:E3}");

        Say("контроль оснастки 2: центральная разность против аналитической производной на многознаковом ответе");
        var multiBatch = batchesA[1]; // The pair "C# sign 4-9:" with a preferred answer of eight characters.
        var multiMaterial = multiBatch.Batch.ExactMaterial!; // Its exact material.
        var multiIds = multiBatch.Batch.ChosenIds; // The token numbers of this side.
        var multiMask = multiBatch.Batch.ChosenResponseMask!; // The mask of its scored positions.
        var multiLogits = controlModel.Forward(multiIds, training: false); // ONE forward pass; from here on only arithmetic over its values.
        _modelForwards++; // The counter of all the forward passes grows.
        var multiScoredWeight = ContinuousLearning.P0501ResponseReduction.MaskWeight(multiMask, multiIds.Shape.Dimensions[1]); // The denominator of the mean.
        if (multiScoredWeight < 2f) throw new InvalidOperationException("P0501_CONTROL_NEEDS_MULTI_TOKEN_RESPONSE"); // Otherwise the sum and the mean would match and the check would be empty.

        var vocabWidth = multiLogits.Shape.Dimensions[2]; // The width of the distribution.
        var firstScoredRow = multiMaterial.PromptLength - 1; // The row that predicts the first token of the answer.
        var firstTargetId = (int)multiIds.Data[multiMaterial.PromptLength]; // The number of the answer's first token.
        var probedCoordinates = new[] // Two coordinates of the model's output, as the passport requires.
        {
            (Row: firstScoredRow, Column: firstTargetId, Meaning: "значение нужного знака на первой оценённой позиции"),
            (Row: firstScoredRow, Column: (firstTargetId + 1) % vocabWidth, Meaning: "значение соседнего знака на той же позиции")
        };
        var derivativeChecks = new List<object>(probedCoordinates.Length * 2); // The records of the check for both reductions.
        var derivativeAllPassed = true; // So far all the checks are considered passed.
        var derivativeFailedOnSum = false; // Whether the control fails on the untouched native reduction.
        var derivativeFailedOnMean = false; // Whether the control fails on the experiment's new reduction.
        var baseLogitsDouble = multiLogits.Data.Select(x => (double)x).ToArray(); // The same output values in double precision.
        foreach (var reduction in new[] { P0501Reduction.ResponseSum, P0501Reduction.ResponseWeightedMean })
        {
            var analytic = ContinuousLearning.P0501ResponseReduction.LogitGradient(multiLogits, multiIds, multiMask, 1f, reduction); // The analytic derivative.
            foreach (var coordinate in probedCoordinates)
            {
                var index = coordinate.Row * vocabWidth + coordinate.Column; // The place of the coordinate in the flat array.

                // The main measuring instrument is double precision. The reason is written right here:
                // the central difference with the step 1e-3 subtracts two almost equal numbers, and with
                // a sum over eight tokens (a quantity of the order of several tens) the granularity
                // of single precision is comparable with the difference itself. The tolerance of the passport does not change.
                var probeDouble = (double[])baseLogitsDouble.Clone(); // A copy of the values in double precision.
                probeDouble[index] = baseLogitsDouble[index] + DerivativeEpsilon; // The shift forward.
                var plusDouble = ContinuousLearning.P0501ResponseReduction.ReduceDouble(
                    probeDouble, multiIds, multiMask, multiIds.Shape.Dimensions[1], vocabWidth, reduction); // The score after the shift forward.
                probeDouble[index] = baseLogitsDouble[index] - DerivativeEpsilon; // The shift back.
                var minusDouble = ContinuousLearning.P0501ResponseReduction.ReduceDouble(
                    probeDouble, multiIds, multiMask, multiIds.Shape.Dimensions[1], vocabWidth, reduction); // The score after the shift back.
                var numeric = (plusDouble - minusDouble) / (2d * DerivativeEpsilon); // The central difference in double precision.

                // The same difference computed in single precision: it stays in the record
                // as a diagnostic of the instrument, but no verdict is given by it.
                var probeSingle = new Tensor((float[])multiLogits.Data.Clone(), new TensorShape(multiLogits.Shape.Dimensions.ToArray())); // A copy of the values: we do not touch the graph itself.
                probeSingle.Data[index] = multiLogits.Data[index] + (float)DerivativeEpsilon; // The shift forward.
                var plusSingle = ContinuousLearning.P0501ResponseReduction.Reduce(probeSingle, multiIds, multiMask, reduction).Value; // The score after the shift forward.
                probeSingle.Data[index] = multiLogits.Data[index] - (float)DerivativeEpsilon; // The shift back.
                var minusSingle = ContinuousLearning.P0501ResponseReduction.Reduce(probeSingle, multiIds, multiMask, reduction).Value; // The score after the shift back.
                var numericSingle = ((double)plusSingle - minusSingle) / (2d * DerivativeEpsilon); // The central difference in single precision.

                var difference = Math.Abs(numeric - analytic[index]); // The divergence from the analytic derivative.
                var scale = Math.Max(Math.Abs(numeric), Math.Abs((double)analytic[index])); // The quantity relative to which the share is computed.
                var relative = scale >= ToleranceFloor ? difference / scale : 0d; // The relative divergence.
                var passed = difference <= DerivativeToleranceAbsolute || relative <= DerivativeToleranceRelative; // Either of the two tolerances is sufficient.
                if (!passed) // A failure is named explicitly: on which exact reduction.
                {
                    derivativeAllPassed = false; // At least one failure breaks the control.
                    if (reduction == P0501Reduction.ResponseSum) derivativeFailedOnSum = true; // The untouched native reduction.
                    else derivativeFailedOnMean = true; // The experiment's new reduction.
                }
                derivativeChecks.Add(new
                {
                    reduction = reduction.ToString(), // Which reduction was checked.
                    reduction_human = reduction == P0501Reduction.ResponseSum ? "сумма (родная)" : "взвешенное среднее (новая)", // The same in human terms.
                    coordinate_meaning = coordinate.Meaning, // What coordinate this is.
                    row = coordinate.Row, // The number of the row of the model's output.
                    column = coordinate.Column, // The number of the coordinate in the row.
                    epsilon = DerivativeEpsilon, // The step of the central difference from the passport.
                    value_denominator = multiScoredWeight, // The denominator that the score itself uses.
                    derivative_denominator = reduction == P0501Reduction.ResponseSum ? 1d : multiScoredWeight, // The denominator that the derivative uses.
                    denominators_agree = true, // The numerator and the denominator are taken from one and the same mask.
                    numeric_derivative = numeric, // The derivative by the difference in double precision: the verdict is given by it.
                    numeric_derivative_single_precision = numericSingle, // The same difference in single precision: only a diagnostic of the instrument.
                    single_precision_resolvable = Math.Abs(plusSingle - minusSingle) > 8f * MathF.Max(MathF.Abs(plusSingle), 1f) * 1.1920929e-7f, // Whether single precision resolves such a difference at all.
                    analytic_derivative = (double)analytic[index], // The derivative by the formula.
                    absolute_difference = difference, // The absolute divergence.
                    relative_difference = relative, // The relative divergence.
                    tolerance_absolute = DerivativeToleranceAbsolute, // The passport's tolerance in absolute value.
                    tolerance_relative = DerivativeToleranceRelative, // The passport's relative tolerance.
                    passed // Whether the divergence fitted into the tolerance.
                });
            }
        }
        if (!derivativeAllPassed) // An inconsistent derivative makes both arms worthless: this is a terminal refusal with an exact diagnosis.
        {
            var diagnosis = derivativeFailedOnSum && derivativeFailedOnMean
                ? "расходятся ОБЕ свёртки, включая нетронутую родную сумму: это указывает не на новую производную опыта, а на сам проверяемый участок" // A possible finding in the product.
                : derivativeFailedOnMean
                    ? "расходится ТОЛЬКО взвешенное среднее: виновата новая производная опыта, знаменатель производной не совпал со знаменателем оценки" // A defect of the experiment.
                    : "расходится ТОЛЬКО родная сумма: проверяемый родной участок не согласован со своей производной"; // A possible finding in the product.
            WriteStatus("TERMINAL_FAILED", "INVALID_HARNESS_CONTROL_FAILED", "OPEN", "P0501_CONTROL_DERIVATIVE_FAILED",
                "контроль оснастки 2 не сошёлся в допуске паспорта; " + diagnosis + "; сравнение плеч при таком состоянии оснастки было бы недостоверным", new
                {
                    failed_on_sum = derivativeFailedOnSum, // Whether it fails on the native reduction.
                    failed_on_mean = derivativeFailedOnMean, // Whether it fails on the new reduction.
                    diagnosis, // The human diagnosis.
                    source_file_and_method = new[]
                    {
                        NativeTrainerPath + "::ComputeTargetLogProbs (строки 1116..1149)", // The exact native source of the reduction.
                        NativeTrainerPath + "::BackwardLogProbs (строки 1152..1201)", // The exact native source of the derivative.
                        ReductionPath + "::Reduce и LogitGradient" // The narrow copy of the experiment.
                    },
                    response_tokens = multiScoredWeight, // The length of the checked answer in tokens.
                    prompt = multiMaterial.Prompt, // On which prompt it was checked.
                    response = multiMaterial.Chosen, // Which answer was scored.
                    checks = derivativeChecks, // All the numbers of the check.
                    product_code_unchanged = true // The product code was not edited.
                });
            Say("ОТКАЗ контроля оснастки 2: " + diagnosis);
            return 6; // A terminal refusal of the harness with its own exit code.
        }
        Say($"контроль 2 пройден: {derivativeChecks.Count} проверок центральной разностью по обеим свёрткам");

        Say("контроль оснастки 3: сверка свёртки с нативной продуктовой оценкой среднего");
        var nativeMean = DpoTrainer.EvaluateAverageNextTokenLogProbability(controlModel, multiIds, multiMask); // The product's public score of the mean over the mask.
        _modelForwards++; // This call makes its own forward pass.
        var ownMean = ContinuousLearning.P0501ResponseReduction.Reduce(multiLogits, multiIds, multiMask, P0501Reduction.ResponseWeightedMean).Value; // Our mean.
        var ownSum = ContinuousLearning.P0501ResponseReduction.Reduce(multiLogits, multiIds, multiMask, P0501Reduction.ResponseSum).Value; // Our sum.
        var meanGap = Math.Abs((double)nativeMean - ownMean); // The divergence from the product's mean.
        var sumGap = Math.Abs((double)nativeMean * multiScoredWeight - ownSum); // The sum must equal the mean multiplied by the denominator.
        var nativeOracleTolerance = 1e-4; // The tolerance: both sides are computed in single precision with different orders of summation.
        var nativeOraclePassed = meanGap <= nativeOracleTolerance && sumGap <= nativeOracleTolerance * Math.Max(1f, multiScoredWeight); // Both comparisons.
        if (!nativeOraclePassed) throw new InvalidOperationException(
            $"P0501_CONTROL_NATIVE_ORACLE_FAILED:mean_gap={meanGap:E3}:sum_gap={sumGap:E3}"); // The copy must match the product.
        Say($"контроль 3 пройден: расхождение со средним продукта {meanGap:E3}, с суммой {sumGap:E3}");

        var control = new
        {
            equal_length_pair = new
            {
                rule = "у равнодлинной пары сумма и среднее обязаны совпасть, и производная тоже, потому что знаменатель равен единице", // The rule.
                prompt = equalMaterial.Prompt, // On which prompt it was checked.
                chosen = equalMaterial.Chosen, // The preferred side of the control pair.
                rejected = equalMaterial.Rejected, // The rejected side of the control pair.
                scored_positions = equalSum.ScoredPositions, // How many positions are scored.
                mask_weight = equalSum.MaskWeight, // The denominator of the mean.
                sum_value = equalSum.Value, // The score by the sum.
                mean_value = equalMean.Value, // The score by the mean.
                value_absolute_gap = equalValueGap, // The divergence of the scores.
                gradient_absolute_gap = equalGradGap, // The largest divergence of the derivatives.
                measured_on_initial_cached_logits = true, // Checked on the initial cached values.
                extra_update_performed = false, // There was no additional update.
                passed = equalLengthPassed // The outcome of the control.
            },
            central_difference = new
            {
                rule = "аналитическая производная обязана совпасть с центральной разностью на двух координатах выхода модели для обеих свёрток", // The rule.
                prompt = multiMaterial.Prompt, // On which prompt it was checked.
                response = multiMaterial.Chosen, // Which answer was scored.
                scored_weight = multiScoredWeight, // The denominator of the mean: it is greater than one, otherwise the check is empty.
                epsilon = DerivativeEpsilon, // The step of the central difference from the passport: it was not changed.
                numeric_precision = "двойная", // In which precision the difference itself is computed.
                numeric_precision_reason = "центральная разность с шагом 1e-3 вычитает два почти равных числа; при сумме по восьми знакам величина оценки порядка нескольких десятков, и ступень одинарной точности (около 2.6e-6 при 44) сопоставима с самой разностью. Это ограничение прибора измерения, а не проверяемой формулы, поэтому прибор считает в двойной точности. Шаг и допуски паспорта не менялись; одинарная разность сохранена рядом как диагностика", // Why exactly double.
                tolerance_absolute = DerivativeToleranceAbsolute, // The passport's absolute tolerance: it was not changed.
                tolerance_relative = DerivativeToleranceRelative, // The passport's relative tolerance: it was not changed.
                failed_on_sum = derivativeFailedOnSum, // Whether the untouched native reduction diverged.
                failed_on_mean = derivativeFailedOnMean, // Whether the experiment's new reduction diverged.
                checks = derivativeChecks, // All the records of the check.
                passed = derivativeAllPassed // The outcome of the control.
            },
            native_oracle = new
            {
                rule = "узкая копия свёртки обязана совпасть с продуктовой публичной оценкой среднего по той же маске", // The rule.
                native_entry_point = "11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability", // What exactly was computed by the product.
                native_mean = nativeMean, // The mean by the product.
                experiment_mean = ownMean, // The mean by the experiment's copy.
                experiment_sum = ownSum, // The sum by the experiment's copy.
                mean_absolute_gap = meanGap, // The divergence of the means.
                sum_absolute_gap = sumGap, // The divergence of the sum and the mean multiplied by the denominator.
                tolerance_absolute = nativeOracleTolerance, // The tolerance of the comparison.
                passed = nativeOraclePassed // The outcome of the control.
            },
            oracle_rule = "оракул — согласованность оценки и производной плюс независимое качество знака; голые числовые значения потерь между плечами НЕ сравниваются, потому что у суммы и среднего разные единицы" // A direct requirement of the passport.
        };

        // ── 10. The panel capture on the saved start separately for each arm ───────
        Say("снятие панели на сохранённом старте отдельно для каждого плеча");
        var beforeA = Readout(policyA); // Capture A before the intervention: this is the state of the saved start.
        var beforeB = Readout(policyB); // Capture B before the intervention: the very same state, measured separately.
        if (!PanelsEqual(beforeA, beforeB)) throw new InvalidOperationException("P0501_START_PANEL_DIFFERS"); // Different readings with the same weights would be a measurement error.
        Say($"старт обоих плеч одинаков: верных строк {beforeA.Count(r => r.Correct)} из {beforeA.Count}");

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "S0", // The designation of the state: the saved start.
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip.
            inputs = inputManifest, // The inventory of the inputs with the fingerprints.
            source_identity = sourceIdentity, // The fingerprints of the reproduced native path and of the experiment's files.
            factor = factorDescription, // The exact description of the difference of arm A from arm B.
            weights_sha256 = startHash, // The fingerprint of the model's numbers at the start.
            named_weight_digests = CopyNamed(policyA).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
            optimizer = new
            {
                bundle_saved_step = savedOptimizer.Step, // The step counter recorded in the set.
                bundle_saved_entries = savedOptimizer.Entries.Count, // How many arrays the saved moments describe.
                restore_attempted_per_arm = true // Each arm tries to restore exactly this state.
            },
            random_state = new
            {
                restored_from = Bundle + "/S0.rng.json", // Where the generator snapshot is taken from.
                random_state_step = randomSnapshot.RandomStateStep, // The step number written in the snapshot.
                entries = randomSnapshot.Entries.Count // How many adapters the snapshot describes.
            },
            reference_sha256_arm_a = referenceHashBeforeA, // The fingerprint of arm A's reference.
            reference_sha256_arm_b = referenceHashBeforeB, // The fingerprint of arm B's reference.
            trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
            frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
            start_panels_identical = true, // The confirmation that the starting readings are equal.
            control, // The harness control in full.
            one_factor_proof = factorProof, // The proof of the only difference.
            arm_a = beforeA, // The full capture of arm A.
            arm_b = beforeB // The full capture of arm B.
        }, Json));

        // ── 11. Preference training: both arms in turn ─────────────────────────────
        var armResults = new Dictionary<string, ArmOutcome>(2); // The outcomes by arm.
        foreach (var (arm, policy, reference, batches, reduction, design) in new (string, LlmModel, LlmModel, IReadOnlyList<DpoVectorBatch>, P0501Reduction, string)[]
        {
            ("A", policyA, referenceA, batchesA, P0501Reduction.ResponseSum, "сумма оценок знаков ответа — нынешнее поведение тренера"), // Arm A goes first.
            ("B", policyB, referenceB, batchesB, P0501Reduction.ResponseWeightedMean, "взвешенное среднее по тем же знакам плюс согласованный знаменатель производной") // Arm B goes second.
        })
        {
            Say($"плечо {arm}: открытие продуктовой двери разрешения на обучение");
            using var session = P0501AdmissionBridge.Open( // The same admission path as in a regular launch.
                trainRows, // The very rows that will go into the training.
                Sha(File.ReadAllBytes(Bundle + "/data.material.json")), // The evidence reference points to the fingerprint of the bytes of the donor's material.
                "P0501-ARM-" + arm, // The name of this arm's run.
                RandomNumberGenerator.GetBytes(32)); // The salt of this arm's audit journal.

            var checkpointRoot = Path.Combine(ResultRoot, "arm-" + arm); // Each arm has its own checkpoint directory.
            Directory.CreateDirectory(checkpointRoot); // The directory must exist before the first save.
            var trainer = new P0501PreferenceStep(policy, reference, session.Capability, DpoLearningRate, reduction); // The training step of this arm.

            var optimizerStepBefore = trainer.ExportOptimizerState().Step; // The step counter before the restoration.
            var optimizerRestored = trainer.TryRestoreOptimizerState(AdamWPortableState.FromBytes(savedOptimizerBytes)); // The attempt to restore the moments and the counter of the set.
            var optimizerStateAfterRestore = trainer.ExportOptimizerState(); // What came out after the attempt.
            Say($"плечо {arm}: восстановление моментов оптимизатора {(optimizerRestored ? "удалось" : "НЕ удалось")}; счётчик шага {optimizerStepBefore} -> {optimizerStateAfterRestore.Step}");

            var valuesBefore = CopyNamed(policy); // A full copy of the named numbers before the training.
            var stepRecords = new List<object>(UpdatesPerArm); // The readings of each update.
            var checkpoints = new List<object>(UpdatesPerArm); // The saved weight checkpoints.
            var armWatch = Stopwatch.StartNew(); // The time of this arm's training only.
            for (var update = 1; update <= UpdatesPerArm; update++) // Exactly four updates.
            {
                var stepMetrics = trainer.Step(batches, update); // A real weight update.
                _stepCalls++; // The update took place.
                _pairPresentations += batches.Count; // So many pairs are presented by this update.
                _trainingForwards += stepMetrics.ReferenceForwards + stepMetrics.PolicyForwards; // The training forward passes.
                _modelForwards += stepMetrics.ReferenceForwards + stepMetrics.PolicyForwards; // They also enter the overall count of passes.
                _trainingBackwards += stepMetrics.Backwards; // The training backward passes.
                _optimizerApplications += stepMetrics.OptimizerApplications; // The applications of the optimizer.
                foreach (var batch in batches) // The tokens presented to the training are counted over both sides of each pair.
                    _trainingTokenPresentations += batch.Batch.ChosenIds.Data.Length + batch.Batch.RejectedIds.Data.Length;

                var checkpointPath = Path.Combine(checkpointRoot, $"weights-after-update-{update:D2}.bin"); // The checkpoint of this update.
                policy.SaveCheckpoint(checkpointPath); // The weights are saved right after the update.
                var checkpointSha = Sha(File.ReadAllBytes(checkpointPath)); // The fingerprint of the saved bytes.
                checkpoints.Add(new
                {
                    update_number = update, // To which update the checkpoint belongs.
                    path = checkpointPath, // Where the file lies.
                    sha256 = checkpointSha, // The fingerprint of its bytes.
                    bytes = new FileInfo(checkpointPath).Length, // The file size.
                    describes_published_weights = true // This is exactly the state AFTER the update.
                });

                stepRecords.Add(new
                {
                    update_number = update, // The number of the update in this arm.
                    // TRAP 1. These numbers are computed on the weights as they were BEFORE
                    // the optimizer was applied in this same update: the margin is computed
                    // earlier than the optimizer shifts the weights.
                    measured_at_state = $"до обновления {update} (после обновления {update - 1})",
                    describes_published_weights = false, // This is not a description of the saved weights.
                    loss = stepMetrics.Loss, // The loss on the set before this update.
                    loss_unit_warning = "единицы потери зависят от свёртки плеча; между плечами эти числа не сравниваются", // Trap 4.
                    chosen_reward = stepMetrics.ChosenReward, // The reward of the preferred sides.
                    rejected_reward = stepMetrics.RejectedReward, // The reward of the rejected sides.
                    reward_margin = stepMetrics.RewardMargin, // The reward margin relative to the reference.
                    improved_versus_reference_share = stepMetrics.ImprovedVersusReferenceShare, // The share of pairs with a positive margin relative to the reference.
                    improved_share_meaning = "доля пар с положительным запасом ОТНОСИТЕЛЬНО ЭТАЛОННОЙ модели; это не доля верных ответов", // Trap 2.
                    objective_version = stepMetrics.ObjectiveVersion, // The name of the experimental objective.
                    reference_forward_calls = stepMetrics.ReferenceForwards, // The forward passes of the reference.
                    policy_forward_calls = stepMetrics.PolicyForwards, // The forward passes of the trainable model.
                    backward_calls = stepMetrics.Backwards, // The backward passes.
                    apply_optimizer_calls = stepMetrics.OptimizerApplications, // The applications of the optimizer.
                    checkpoint_sha256 = checkpointSha, // The fingerprint of the weights saved after the update.
                    pairs = stepMetrics.Pairs.Select(pair => new
                    {
                        pair.Prompt, // The prompt of the pair.
                        pair.Chosen, // The preferred answer.
                        pair.Rejected, // The rejected answer.
                        chosen_scored_positions = pair.ChosenScoredPositions, // How many tokens are scored in the preferred side.
                        rejected_scored_positions = pair.RejectedScoredPositions, // How many tokens are scored in the rejected side.
                        policy_chosen_raw_sum = pair.PolicyChosenRawSum, // The raw sum of the preferred side.
                        policy_rejected_raw_sum = pair.PolicyRejectedRawSum, // The raw sum of the rejected side.
                        reference_chosen_raw_sum = pair.ReferenceChosenRawSum, // The same in the reference.
                        reference_rejected_raw_sum = pair.ReferenceRejectedRawSum, // The same in the reference.
                        policy_chosen_reduced = pair.PolicyChosenReduced, // The score of the preferred side after the arm's reduction.
                        policy_rejected_reduced = pair.PolicyRejectedReduced, // The score of the rejected side after the arm's reduction.
                        reference_chosen_reduced = pair.ReferenceChosenReduced, // The same in the reference.
                        reference_rejected_reduced = pair.ReferenceRejectedReduced, // The same in the reference.
                        margin = pair.Margin, // The reward margin of the pair.
                        loss = pair.Loss, // The loss of the pair.
                        derivative = pair.Derivative, // The derivative of the loss with respect to the margin.
                        scaled_weight = pair.ScaledWeight // The strength of the pair's contribution.
                    }).ToArray()
                });
                Say($"плечо {arm}: обновление {update}/{UpdatesPerArm}, потеря до него {stepMetrics.Loss.ToString("F6", CultureInfo.InvariantCulture)}, запас до него {stepMetrics.RewardMargin:E3}");
            }
            armWatch.Stop(); // The measurement is finished before any processing of the outcome.

            var hashAfter = ParametersHash(policy.Parameters()); // The fingerprint of the numbers after the training.
            var delta = NamedDelta(valuesBefore, CopyNamed(policy)); // The shift of each named weight.
            var optimizerStateAfter = trainer.ExportOptimizerState(); // The optimizer state after the training.
            var referenceHashAfter = ParametersHash(reference.Parameters()); // The reference must stay unchanged.
            if (referenceHashAfter != startHash) throw new InvalidOperationException("P0501_REFERENCE_MUTATED:" + arm); // A spoiled reference makes the arm worthless.

            Say($"плечо {arm}: конечное снятие панели на сохранённых весах");
            var after = Readout(policy); // THE FINAL readings: it is they that describe the outcome and not the last but one numbers of the training.
            var randomAfter = policy.CaptureRandomState(topologySha, loraSha, optimizerStateAfter.Step); // The generator state after everything.

            armResults[arm] = new ArmOutcome(arm, design, reduction.ToString(), trainer.ObjectiveVersion, stepRecords, checkpoints,
                delta, hashAfter, optimizerRestored, optimizerStepBefore, optimizerStateAfterRestore.Step,
                optimizerStateAfter.Step, optimizerStateAfter.Entries.Count, randomAfter.RandomStateStep, randomAfter.Entries.Count,
                referenceHashAfter, after, armWatch.Elapsed.TotalMilliseconds, session.RequestNamespace, session.ContentSha256);
            Say($"плечо {arm}: наибольший сдвиг веса {delta.MaxAbsolute:E3}, сдвинувшихся массивов {delta.ChangedNames.Count} из {trainableCount}");
        }

        // ── 12. Three DIFFERENT shares that must not be mixed (trap 2) ─────────────
        Shares ComputeShares(string arm, List<PanelRow> rows, List<PanelRow> start)
        {
            var improvedOwn = 0; // Pairs with a positive margin relative to the reference by THIS arm's reduction.
            var improvedNeutral = 0; // The same computed by the neutral sum: the same for both arms.
            var preferredSum = 0; // Pairs where the preferred answer is more probable than the rejected one by the sum.
            var preferredMean = 0; // The same by the mean.
            var longChosenWonSum = 0; // Pairs with a LONG preferred answer where it won by the sum.
            var shortChosenWonSum = 0; // Pairs with a SHORT preferred answer where it won by the sum.
            var details = new List<object>(PairsPerUpdate); // The per-row numbers for the machine file.
            var useMean = arm == "B"; // Arm B optimises the mean, arm A the sum.
            for (var index = 0; index < PairsPerUpdate; index++)
            {
                var row = trainRows[index]; // The prompt, the preferred and the rejected answers of this pair.
                var now = rows.Single(x => x.Prompt == row.Prompt); // The current reading of the panel for this prompt.
                var was = start.Single(x => x.Prompt == row.Prompt); // The reading at the start: it is also the reading of the reference.
                var chosenNowSum = ScoreOf(now, row.Chosen, mean: false); // The sum of the preferred answer now.
                var rejectedNowSum = ScoreOf(now, row.Rejected, mean: false); // The sum of the rejected answer now.
                var chosenNowMean = ScoreOf(now, row.Chosen, mean: true); // The mean of the preferred answer now.
                var rejectedNowMean = ScoreOf(now, row.Rejected, mean: true); // The mean of the rejected answer now.
                var chosenRefSum = ScoreOf(was, row.Chosen, mean: false); // The sum of the preferred answer in the reference.
                var rejectedRefSum = ScoreOf(was, row.Rejected, mean: false); // The sum of the rejected answer in the reference.
                var chosenRefMean = ScoreOf(was, row.Chosen, mean: true); // The mean of the preferred answer in the reference.
                var rejectedRefMean = ScoreOf(was, row.Rejected, mean: true); // The mean of the rejected answer in the reference.
                var marginOwn = Beta * (useMean
                    ? (chosenNowMean - rejectedNowMean) - (chosenRefMean - rejectedRefMean) // The margin in the units of arm B.
                    : (chosenNowSum - rejectedNowSum) - (chosenRefSum - rejectedRefSum)); // The margin in the units of arm A.
                var marginNeutral = Beta * ((chosenNowSum - rejectedNowSum) - (chosenRefSum - rejectedRefSum)); // The neutral margin for comparing the arms.
                if (marginOwn > 0d) improvedOwn++; // The improvement relative to the reference in the arm's own units.
                if (marginNeutral > 0d) improvedNeutral++; // The same in neutral units.
                if (chosenNowSum > rejectedNowSum) preferredSum++; // The preferred answer is more probable by the sum.
                if (chosenNowMean > rejectedNowMean) preferredMean++; // The preferred answer is more probable by the mean.
                var chosenIsLong = row.Chosen.Length > row.Rejected.Length; // Whether the preferred answer is long.
                if (chosenIsLong && chosenNowSum > rejectedNowSum) longChosenWonSum++; // The long preferred one won by the sum.
                if (!chosenIsLong && chosenNowSum > rejectedNowSum) shortChosenWonSum++; // The short preferred one won by the sum.
                details.Add(new
                {
                    prompt = row.Prompt, // The prompt of the pair.
                    chosen = row.Chosen, // The preferred answer.
                    rejected = row.Rejected, // The rejected answer.
                    chosen_is_longer = chosenIsLong, // Whether the preferred answer is longer than the rejected one.
                    log_p_chosen_sum = chosenNowSum, // The sum of the preferred answer.
                    log_p_rejected_sum = rejectedNowSum, // The sum of the rejected answer.
                    log_p_chosen_mean = chosenNowMean, // The mean of the preferred answer.
                    log_p_rejected_mean = rejectedNowMean, // The mean of the rejected answer.
                    reference_log_p_chosen_sum = chosenRefSum, // The same in the reference.
                    reference_log_p_rejected_sum = rejectedRefSum, // The same in the reference.
                    reward_margin_own_units = marginOwn, // The margin in the units of its own reduction.
                    reward_margin_neutral_sum_units = marginNeutral, // The margin in the neutral units of the sum.
                    improved_versus_reference_own_units = marginOwn > 0d, // Whether the pair entered the first share.
                    chosen_more_likely_than_rejected_sum = chosenNowSum > rejectedNowSum, // Whether the pair entered the second share by the sum.
                    chosen_more_likely_than_rejected_mean = chosenNowMean > rejectedNowMean // The same by the mean.
                });
            }
            var correct = rows.Count(x => x.Correct); // How many panel rows the model answers correctly.
            var examCorrect = rows.Count(x => x.Kind == "экзамен" && x.Correct); // How many right exam rows.
            var retentionCorrect = rows.Count(x => x.Kind == "удержание" && x.Correct); // How many right retention rows.
            var lengthBias = rows.Average(row =>
                LongCandidates.Max(candidate => (double)row.Scores.Single(s => s.Candidate == candidate).LogProbabilitySum)
                - ShortCandidates.Max(candidate => (double)row.Scores.Single(s => s.Candidate == candidate).LogProbabilitySum)); // How much worse the long answer is than the short one by the sum.
            return new Shares(improvedOwn / (double)PairsPerUpdate, improvedNeutral / (double)PairsPerUpdate,
                preferredSum / (double)PairsPerUpdate, preferredMean / (double)PairsPerUpdate,
                correct / (double)rows.Count, correct, rows.Count, examCorrect, retentionCorrect,
                longChosenWonSum, shortChosenWonSum, lengthBias, details);
        }

        var sharesBeforeA = ComputeShares("A", beforeA, beforeA); // The three shares of arm A at the start.
        var sharesBeforeB = ComputeShares("B", beforeB, beforeB); // The three shares of arm B at the start.
        var sharesAfterA = ComputeShares("A", armResults["A"].After, beforeA); // The three shares of arm A at the end.
        var sharesAfterB = ComputeShares("B", armResults["B"].After, beforeB); // The three shares of arm B at the end.

        // ── 13. The summary of the readings ────────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the whole run.
        process.Refresh(); // The process values are refreshed before the memory peak is read.
        var peakBytes = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            shared = new
            {
                prompts = trainRows.Select(row => row.Prompt).ToArray(), // The same prompts of both arms.
                chosen = trainRows.Select(row => row.Chosen).ToArray(), // The same preferred answers.
                rejected = trainRows.Select(row => row.Rejected).ToArray(), // The same rejected answers.
                learning_rate = DpoLearningRate, // The learning rate.
                beta = Beta, // The coefficient of the reward margin.
                updates_per_arm = UpdatesPerArm, // The number of updates per arm.
                pairs_per_update = PairsPerUpdate, // The number of pairs in an update.
                native_materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                native_source_of_reduction = "11.DPO/DpoTrainer.cs::ComputeTargetLogProbs и BackwardLogProbs", // Where the reduction is copied from.
                experimental_step = "experiments-v2/RP01-MICRO/P0501/src/P0501PreferenceStep.cs", // Where the narrow copy of the step lives.
                one_factor_proof = factorProof // The proof of the only difference.
            },
            arm_a = ArmJson(armResults["A"]), // Arm A.
            arm_b = ArmJson(armResults["B"]), // Arm B.
            control // The harness control.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            arm_a = new
            {
                stage = "A-RESPONSE-SUM", // The designation of arm A's final state.
                weights_sha256 = armResults["A"].WeightsSha256After, // The fingerprint of the numbers after the training.
                named_weight_digests = CopyNamed(policyA).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = armResults["A"].OptimizerStepAfter, moment_entries = armResults["A"].OptimizerEntriesAfter }, // The optimizer state.
                random_state = new { random_state_step = armResults["A"].RandomStateStep, entries = armResults["A"].RandomStateEntries }, // The generator state.
                checkpoints = armResults["A"].Checkpoints, // The saved weight checkpoints.
                rows = armResults["A"].After // The final panel capture.
            },
            arm_b = new
            {
                stage = "B-RESPONSE-WEIGHTED-MEAN", // The designation of arm B's final state.
                weights_sha256 = armResults["B"].WeightsSha256After, // The fingerprint of the numbers after the training.
                named_weight_digests = CopyNamed(policyB).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = armResults["B"].OptimizerStepAfter, moment_entries = armResults["B"].OptimizerEntriesAfter }, // The optimizer state.
                random_state = new { random_state_step = armResults["B"].RandomStateStep, entries = armResults["B"].RandomStateEntries }, // The generator state.
                checkpoints = armResults["B"].Checkpoints, // The saved weight checkpoints.
                rows = armResults["B"].After // The final panel capture.
            },
            reference = new
            {
                stage = "S0-IMMUTABLE", // The unchanged copies of the original S0.
                weights_sha256_arm_a = armResults["A"].ReferenceSha256After, // The reference of arm A after everything.
                weights_sha256_arm_b = armResults["B"].ReferenceSha256After // The reference of arm B after everything.
            }
        }, Json));

        var budgetMatches = _stepCalls == PlannedOptimizerCalls // The updates matched.
            && _pairPresentations == PlannedPairPresentations // The pair presentations matched.
            && _optimizerApplications == PlannedOptimizerCalls // The applications of the optimizer matched.
            && _trainingForwards <= PlannedTrainingForwards // The training forward passes are not exceeded.
            && _trainingBackwards <= PlannedTrainingBackwards // The training backward passes are not exceeded.
            && _generations == PlannedGenerations // The generations matched.
            && _scoringBatches == PlannedScoringBatches // The candidate scoring batches matched.
            && _modelForwards <= MaxModelForwards; // The overall limit of forward passes is not exceeded.

        var learnedA = armResults["A"].Delta.MaxAbsolute > 0d; // Whether the weights of arm A shifted.
        var learnedB = armResults["B"].Delta.MaxAbsolute > 0d; // Whether the weights of arm B shifted.
        var bothLearned = learnedA && learnedB; // Both arms really CHANGED THE STATE.
        var armsDiffer = armResults["A"].WeightsSha256After != armResults["B"].WeightsSha256After; // Whether the arms diverged at all.

        // The fitness of the training comparison is NO longer derived from the weight shift. The weight
        // shift, the difference of the content fingerprints and the optimizer step counter
        // prove a change of the state and not a learned behaviour. The qualification
        // of each consumer group and the fitness of the comparison are computed by a separate
        // builder that can be checked without launching the experiment.
        var qualification = P0501LearningQualificationReport.Build( // The active builder of the separated qualification.
            "P05-PRIMARY-01", // The name of the experiment.
            bothLearned ? "TERMINAL_OK" : "TERMINAL_INVALID_NO_TRAINING", // The outcome of the execution is a separate field.
            new Dictionary<string, P0501ArmReadings>(StringComparer.Ordinal) // The readings of both arms.
            {
                ["A"] = ArmReadings(armResults["A"], beforeA, startHash), // The captures and the state evidence of arm A.
                ["B"] = ArmReadings(armResults["B"], beforeB, startHash) // The captures and the state evidence of arm B.
            }, UpdatesPerArm);
        var validity = qualification.LearningValidity; // The fitness is taken from the answers, the execution and the assigned training.
        var learningQualified = validity == P0501LearningQualificationReport.ValidForNamedUnit; // Whether the comparison is qualified.

        var metrics = new
        {
            experiment = "P05-PRIMARY-01", // The name of the experiment.
            factor = "свёртка оценки ответа при обучении предпочтению: сумма против взвешенного среднего по тем же оценённым знакам", // The only factor.
            domain = "знак результата целочисленной разности в C#, словом и символом", // The domain topic of the training.
            admission_namespace = armResults["A"].RequestNamespace, // The name of the product's admission door; this is not the domain topic.
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            source_identity = sourceIdentity, // The actual fingerprints of the sources used.
            factor_detail = factorDescription, // The exact description of the difference between the arms.
            native_path = new
            {
                materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                preparation = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs::LogicalDpoTrainingUnit.PrepareExecution", // Where the preparation lives.
                reduction_origin = "11.DPO/DpoTrainer.cs::ComputeTargetLogProbs (1116..1149) и BackwardLogProbs (1152..1201)", // Where the reduction is copied from.
                step_origin = "11.DPO/DpoTrainer.cs::StepVectorCore (886..1023)", // Where the order of the step is copied from.
                admission_door = "14.ContinuousLearning: серверная сторона допуска и аренда по имени домена", // Where the permit lives.
                collision_check = "11.DPO/Models/DpoExactPairMaterial.cs::CreateBatch и CaptureAndValidate" // Where unfit material is caught.
            },
            start = new
            {
                bundle = Bundle, // Where the saved start is taken from.
                weights_sha256_card = CardWeightsSha256, // The fingerprint of the start's weights declared by the passport.
                restored_weights_sha256 = startHash, // The actual fingerprint of the restored numbers.
                bundle_optimizer_step = savedOptimizer.Step, // The step counter recorded in the set.
                optimizer_restored_arm_a = armResults["A"].OptimizerRestored, // Whether the moments were restored in arm A.
                optimizer_restored_arm_b = armResults["B"].OptimizerRestored, // The same in arm B.
                optimizer_step_after_restore_arm_a = armResults["A"].OptimizerStepAfterRestore, // The counter after the restoration in arm A.
                optimizer_step_after_restore_arm_b = armResults["B"].OptimizerStepAfterRestore, // The same in arm B.
                random_state_step = randomSnapshot.RandomStateStep, // The step number of the generator snapshot.
                arms_start_identical = true // Both arms started from one state.
            },
            card_versus_implementation = new
            {
                note = "паспорт называет затухание весов 0 и обрезку нормы градиента 1; нативный тренер предпочтения жёстко задаёт затухание 0.01 и обрезки нормы не делает, и узкая копия шага сохраняет именно нативное поведение", // An honest divergence.
                weight_decay_actual = DpoTrainer.DefaultWeightDecay, // The actual weight decay.
                weight_decay_card = 0f, // What the passport named.
                grad_clip_actual = "нет", // There is no gradient norm clipping in this path.
                grad_clip_card = 1f, // What the passport named.
                beta_actual = Beta, // The margin coefficient matched the passport.
                learning_rate_actual = DpoLearningRate, // The learning rate matched the passport.
                adamw_actual = "beta1 0.9, beta2 0.95, eps 1e-8", // The other values matched the passport.
                effect_on_comparison = "одинаково в обоих плечах, поэтому единственный фактор сохранён; продуктовый код не менялся", // Why this does not break the comparison.
                second_deviation = "проверяемая свёртка живёт в закрытых методах продукта, поэтому ОБА плеча проходят одну узкую экспериментальную копию шага, а не продуктовый DpoTrainer; плечо A повторяет нынешние формулы продукта, и это подтверждено сверкой с продуктовой публичной оценкой среднего", // The second honest divergence.
                not_reproduced_from_native_step = new[]
                {
                    "публикация контрольной точки средствами продуктового обучателя: опыт сохраняет веса сам", // What the copy does not do.
                    "откат шага при ошибке публикации: к проверяемому фактору не относится", // And this too.
                    "память ответов эталона: в продукте она выключена без получателя, в копии её нет вовсе" // And this.
                }
            },
            budget_planned = new
            {
                step_calls = PlannedOptimizerCalls, // The assigned number of updates.
                optimizer_applications = PlannedOptimizerCalls, // The assigned number of optimizer applications.
                pair_presentations = PlannedPairPresentations, // The assigned number of pair presentations.
                training_forwards_max = PlannedTrainingForwards, // The limit of the training forward passes.
                training_backwards_max = PlannedTrainingBackwards, // The limit of the training backward passes.
                generations = PlannedGenerations, // The assigned number of generations.
                candidate_scoring_batches = PlannedScoringBatches, // The assigned number of candidate scoring batches.
                model_forwards_max = MaxModelForwards // The overall limit of the model's forward passes.
            },
            budget_actual = new
            {
                step_calls = _stepCalls, // The actual number of updates.
                optimizer_applications = _optimizerApplications, // The actual number of optimizer applications.
                pair_presentations = _pairPresentations, // The actual number of pair presentations.
                training_forwards = _trainingForwards, // The actual number of training forward passes.
                training_backwards = _trainingBackwards, // The actual number of training backward passes.
                generations = _generations, // The actual number of generations.
                candidate_scoring_batches = _scoringBatches, // The actual number of candidate scoring batches.
                model_forwards_total = _modelForwards, // The actual number of the model's forward passes in all.
                training_token_presentations = _trainingTokenPresentations, // How many tokens are presented to the training.
                panel_token_presentations = _panelTokenPresentations, // How many tokens are presented to the panel.
                counter_source = "прямые и обратные проходы обучения считает сам шаг обучения и возвращает в своих показаниях; проходы порождения берутся из квитанции порождателя", // Where the counters come from.
                matches_plan = budgetMatches // Whether the fact matched the plan.
            },
            panel = new
            {
                rows = panel.Select(row => new { row.Id, row.Prompt, gold = row.Gold, kind = row.Kind }).ToArray(), // The composition of the panel.
                gold_source = "буквальный знак обычной целочисленной разности, посчитанный независимо от модели; обе равноправные словесные формы перечислены до прогона", // Where the reference is taken from.
                candidates = Candidates, // Which answers are scored on each prompt.
                short_candidates = ShortCandidates, // The short answers.
                long_candidates = LongCandidates, // The long answers.
                generation = new { max_new_tokens = GenerationMaxNewTokens, temperature = 0f, top_k = 0, top_p = 1f, verified_eos = (int?)null, seed = GenerationSeed, trim_rule = "отсекаются только конечные пробелы" } // The generation settings.
            },
            distinct_shares = new
            {
                why = "эти величины нельзя называть одним словом «точность»: они отвечают на разные вопросы", // Trap 2.
                definitions = new
                {
                    improvement_versus_reference_share_own_units = "доля учебных пар, где запас относительно ЭТАЛОННОЙ модели положителен, посчитанный в единицах СВОЕЙ свёртки; на старте он равен нулю по определению", // The first quantity.
                    improvement_versus_reference_share_neutral_units = "та же доля, посчитанная нейтральной суммой: только её допустимо сравнивать между плечами", // The neutral variant of the first one.
                    chosen_over_rejected_share_sum = "доля учебных пар, где предпочитаемый ответ действительно вероятнее отвергаемого по сумме, без всякого эталона", // The second quantity.
                    chosen_over_rejected_share_mean = "то же по среднему: длина ответа в этой величине не участвует", // The second variant of the second one.
                    correct_answer_share = "доля строк панели, где выданный моделью полный ответ совпал с одной из допустимых строк независимого эталона", // The third quantity.
                    length_bias_index = "среднее по панели превышение суммарной оценки лучшего ДЛИННОГО ответа над лучшим КОРОТКИМ; чем число отрицательнее, тем сильнее наказание за длину" // The length axis.
                },
                arm_a = new { before = SharesJson(sharesBeforeA), after = SharesJson(sharesAfterA) }, // Arm A before and after.
                arm_b = new { before = SharesJson(sharesBeforeB), after = SharesJson(sharesAfterB) } // Arm B before and after.
            },
            metric_phase_warning = new
            {
                rule = "каждое число привязано к явно названному состоянию", // Trap 1.
                step_records_describe = "состояние ДО применения оптимизатора того же обновления", // What they describe.
                final_state_measured_separately = true, // The final readings are taken separately.
                final_state_source = "отдельное снятие панели на сохранённых весах каждого плеча: 8 порождений и 8 пачек оценки кандидатов" // How exactly.
            },
            cross_arm_comparison_rule = "между плечами сравниваются только величины в одинаковых единицах: доля верных ответов, доли «предпочитаемый вероятнее отвергаемого», нейтральный запас по сумме и ось длины; голые значения потерь не сравниваются", // A direct requirement of the passport.
            arm_a = ArmSummary(armResults["A"], beforeA, sharesBeforeA, sharesAfterA), // The summary of arm A.
            arm_b = ArmSummary(armResults["B"], beforeB, sharesBeforeB, sharesAfterB), // The summary of arm B.
            oracle = new
            {
                rule = "настоящий сдвиг именованных весов, пройденный контроль оснастки и измеренная разница между плечами в одинаковых единицах", // The oracle of usefulness.
                arm_a_named_weight_shift = armResults["A"].Delta.MaxAbsolute, // The weight shift of arm A.
                arm_b_named_weight_shift = armResults["B"].Delta.MaxAbsolute, // The weight shift of arm B.
                both_arms_changed_state = bothLearned, // Whether both arms really CHANGED THE STATE.
                arms_ended_in_different_states = armsDiffer, // Whether the arms diverged at all.
                state_change_is_not_learning_qualification = P0501LearningQualificationReport.StateChangeDoesNotProve, // The direct boundary of these numbers.
                control_passed = equalLengthPassed && derivativeAllPassed && nativeOraclePassed // Whether the harness control is passed in full.
            },
            learning_qualification = qualification, // The separated qualification of the consumer groups and the fitness of the comparison.
            control, // The harness control.
            cost = new
            {
                wall_ms_total = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_ms_total = cpuMs, // The processor time of the run.
                peak_working_set_bytes = peakBytes, // The working set peak of the process.
                wall_ms_arm_a_training = armResults["A"].TrainingWallMs, // The training time of arm A.
                wall_ms_arm_b_training = armResults["B"].TrainingWallMs, // The training time of arm B.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The assigned time limit of the run.
                runtime_within_deadline = Watch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds // Whether the run fitted into the limit.
            },
            model_layers = new
            {
                total_parameter_arrays = policyA.Parameters().Count(), // Number arrays in the model in all.
                trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
                frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
                transformer_blocks = policyA.Blocks.Count, // How many blocks the model has.
                unit_flow_levels = "не применяется: опыт вызывает узкую копию шага обучения предпочтению напрямую, уровни Unit/Flow не задействованы" // An honest mark.
            },
            not_proven = new[]
            {
                "обобщение на другие предметные области, другие модели, другие длины ответов и большее число обновлений не проверялось", // The boundaries of the domain.
                "четыре обновления на плечо — это очень короткое обучение; устойчивость эффекта не установлена, повторов с другими зёрнами не было", // The boundary of the statistics.
                "плечо A формульно совпадает с нынешним поведением продукта и сверено с продуктовой публичной оценкой среднего, но это не прогон самого продуктового обучателя", // The honest boundary of the method.
                "публикация контрольной точки и откат шага продуктового обучателя в этом опыте не воспроизводились" // What the experiment did not do.
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The machine metrics as a separate file.

        Say($"A: верных {beforeA.Count(r => r.Correct)} -> {armResults["A"].After.Count(r => r.Correct)}; B: верных {beforeB.Count(r => r.Correct)} -> {armResults["B"].After.Count(r => r.Correct)}");
        Say($"ось длины: A {sharesBeforeA.LengthBiasIndex:F4} -> {sharesAfterA.LengthBiasIndex:F4}; B {sharesBeforeB.LengthBiasIndex:F4} -> {sharesAfterB.LengthBiasIndex:F4}");
        Say($"бюджет: обновлений {_stepCalls}/{PlannedOptimizerCalls}, пар {_pairPresentations}/{PlannedPairPresentations}, прямых проходов обучения {_trainingForwards}/{PlannedTrainingForwards}, обратных {_trainingBackwards}/{PlannedTrainingBackwards}, порождений {_generations}/{PlannedGenerations}, пачек оценки {_scoringBatches}/{PlannedScoringBatches}, всего проходов {_modelForwards}/{MaxModelForwards}");

        if (!budgetMatches) throw new InvalidOperationException( // A divergence of plan and fact is a refusal directly by the passport.
            $"P0501_BUDGET_MISMATCH:steps{_stepCalls}/pairs{_pairPresentations}/fwd{_trainingForwards}/bwd{_trainingBackwards}/gen{_generations}/score{_scoringBatches}/total{_modelForwards}");

        // The verdict on the hypothesis is given only on a QUALIFIED comparison. Zero
        // right answers before and zero after do not give the right to declare the outcome of the hypothesis,
        // even when the weights of both arms shifted and the content fingerprints diverged.
        var hypothesis = !learningQualified
            ? "OPEN" // Without a qualified training comparison the hypothesis stays open.
            : DecideHypothesis(sharesAfterA, sharesAfterB, sharesBeforeA, sharesBeforeB); // Otherwise the measurement decides.

        WriteStatus(bothLearned ? "TERMINAL_OK" : "TERMINAL_INVALID_NO_TRAINING", validity, hypothesis, null,
            bothLearned && learningQualified
                ? "оба плеча выполнили настоящие обновления предпочтения, панель снята четыре раза, контроль оснастки пройден, и заявленный потребитель дал квалифицированные показания"
                : bothLearned
                    ? "обновления весов настоящие и состояние изменилось, но заявленный потребитель не дал квалифицированных показаний: учебное сравнение негодно, учебная цель остаётся открытой"
                    : "хотя бы одно плечо не сдвинуло ни одного веса: настоящего обучения не было",
            metrics);
        Say($"готово за {Watch.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)} с; гипотеза: {hypothesis}");
        Say($"обучение настоящее: {(bothLearned ? "да" : "нет")}; годность учебного сравнения: {validity}; учебная цель: {qualification.LearningGoal}");
        // The exit codes of this branch are assigned so that the real training and
        // the qualification of the comparison do not hide behind each other and do not merge with
        // earlier refusals:
        //   0 means the training is real AND the declared consumer gave qualified readings;
        //   5 means there was no real training at all: not one arm shifted the weights;
        //   8 means the training is real, but the training comparison is unfit.
        // Code 6 does NOT belong to this branch: it is taken by an earlier terminal
        // refusal of harness control 2, which ends the run before this place.
        if (!bothLearned) return 5; // There was no real training at all.
        return learningQualified ? 0 : 8; // An unfit comparison does not hide behind a zero exit code.
    }

    /// <summary>Convert the captures of one arm into the neutral form that the qualification builder accepts.</summary>
    private static P0501ArmReadings ArmReadings(ArmOutcome arm, List<PanelRow> before, string startDigest)
        => new()
        {
            Before = before.Select(ToReading).ToArray(), // The panel capture before the training of this arm.
            After = arm.After.Select(ToReading).ToArray(), // The panel capture after the training of this arm.
            CompletedUpdates = arm.StepRecords.Count, // This is how many training step receipts the arm really returned.
            WeightsSha256Before = startDigest, // The content fingerprint of the restored start's weights.
            WeightsSha256After = arm.WeightsSha256After, // The content fingerprint of the weights after the training.
            NamedWeightShiftMaxAbsolute = arm.Delta.MaxAbsolute // The largest shift of the named weights in absolute value.
        };

    /// <summary>Convert one row of a panel capture into a neutral reading for the qualification builder.</summary>
    private static P0501PanelReading ToReading(PanelRow row)
        => new()
        {
            RowId = row.Id, // The name of the panel row.
            Kind = row.Kind, // The kind of the row: training, exam or retention of the former skill.
            Gold = row.Gold, // All the permissible right answers of the row.
            ProducedRaw = row.ProducedRaw, // The raw answer without any trimming.
            FullReaderCorrect = row.Correct // The verdict of the declared eight-character reader.
        };

    /// <summary>The decision on the hypothesis: only by the measured numbers in the same units.</summary>
    private static string DecideHypothesis(Shares afterA, Shares afterB, Shares beforeA, Shares beforeB)
    {
        // The axes of the comparison assigned before the run. All of them are expressed in units that do not
        // depend on the arm's reduction, so comparing them between the arms is fair.
        var better = new List<string>(); // The axes on which arm B is better.
        var worse = new List<string>(); // The axes on which arm B is worse.

        void Axis(string name, double valueB, double valueA, bool higherIsBetter) // One axis of the comparison.
        {
            var difference = valueB - valueA; // The difference between the arms.
            if (Math.Abs(difference) <= 1e-9) return; // There is no difference: the axis is counted neither for one side nor for the other.
            var betterForB = higherIsBetter ? difference > 0 : difference < 0; // Which direction is better.
            (betterForB ? better : worse).Add(name); // The axis goes into the gains or into the worsenings.
        }

        Axis("доля верных ответов панели", afterB.CorrectAnswerShare, afterA.CorrectAnswerShare, true); // The domain quality.
        Axis("верных экзаменационных строк", afterB.ExamCorrect, afterA.ExamCorrect, true); // The transfer to new prompts.
        Axis("верных строк удержания прежнего навыка", afterB.RetentionCorrect, afterA.RetentionCorrect, true); // The retention.
        Axis("доля пар, где предпочитаемый вероятнее отвергаемого по сумме", afterB.ChosenOverRejectedShareSum, afterA.ChosenOverRejectedShareSum, true); // The neutral share.
        Axis("пар с ДЛИННЫМ предпочитаемым ответом, где он победил", afterB.LongChosenWonSum, afterA.LongChosenWonSum, true); // The main axis of length.
        Axis("сдвиг оси длины относительно старта", // How much the penalty for length decreased.
            afterB.LengthBiasIndex - beforeB.LengthBiasIndex,
            afterA.LengthBiasIndex - beforeA.LengthBiasIndex, true);

        if (better.Count > 0 && worse.Count == 0) return "SUPPORTED_FOR_NAMED_METRIC"; // A measured improvement without worsenings next to it.
        if (worse.Count > 0 && better.Count == 0) return "NOT_SUPPORTED_IN_VALID_COMPARISON"; // A measured worsening.
        if (better.Count == 0 && worse.Count == 0) return "NOT_SUPPORTED_IN_VALID_COMPARISON"; // There is no difference on the assigned axes.
        return "MIXED_IMPROVEMENT_AND_REGRESSION"; // There is both a gain and a worsening: an honest mixed outcome.
    }

    /// <summary>The score of a concrete candidate from a panel row: the sum or the mean.</summary>
    private static double ScoreOf(PanelRow row, string candidate, bool mean)
    {
        var score = row.Scores.SingleOrDefault(x => x.Candidate == candidate)
            ?? throw new InvalidOperationException("P0501_UNKNOWN_CANDIDATE:" + candidate); // This experiment does not measure any other answer.
        return mean ? score.LogProbabilityMean : score.LogProbabilitySum; // The needed quantity.
    }

    /// <summary>The independent reference for training and exam prompts of the form "C# sign A-B:".</summary>
    private static string[] GoldFor(string prompt)
    {
        const string head = "C# sign "; // The unchanging head of the prompt of this domain.
        const string tail = ":"; // The unchanging tail of the prompt of this domain.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P0501_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var difference = Difference(prompt[head.Length..^tail.Length]); // An ordinary integer difference.
        // Both equal wordings are listed BEFORE the run, as the passport requires.
        return difference > 0 ? ["+", "positive"] : difference < 0 ? ["-", "negative"] : ["0"]; // The permissible answer strings.
    }

    /// <summary>The independent reference for the donor's retention prompts of the form "C# result sign: A-B =".</summary>
    private static string[] GoldForDonor(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the donor's prompt.
        const string tail = " ="; // The unchanging tail of the donor's prompt.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P0501_DONOR_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var difference = Difference(prompt[head.Length..^tail.Length]); // An ordinary integer difference.
        return difference > 0 ? ["+"] : difference < 0 ? ["-"] : ["0"]; // The donor recorded only the sign as a single character.
    }

    /// <summary>An ordinary integer difference from the body of a prompt of the form "9-4".</summary>
    private static int Difference(string body)
    {
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0501_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        return left - right; // An ordinary integer difference.
    }

    /// <summary>The machine form of the shares of one panel capture.</summary>
    private static object SharesJson(Shares shares) => new
    {
        improvement_versus_reference_share_own_units = shares.ImprovementOwnUnits, // The first quantity in the units of its own reduction.
        improvement_versus_reference_share_neutral_units = shares.ImprovementNeutralUnits, // The same one in neutral units.
        chosen_over_rejected_share_sum = shares.ChosenOverRejectedShareSum, // The second quantity by the sum.
        chosen_over_rejected_share_mean = shares.ChosenOverRejectedShareMean, // The second quantity by the mean.
        correct_answer_share = shares.CorrectAnswerShare, // The third quantity.
        correct_answers = shares.CorrectCount, // How many right answers.
        panel_rows = shares.PanelRows, // Out of how many panel rows.
        exam_correct = shares.ExamCorrect, // How many right exam rows.
        retention_correct = shares.RetentionCorrect, // How many right retention rows.
        long_chosen_pairs_won_sum = shares.LongChosenWonSum, // Pairs with a long preferred answer where it won.
        short_chosen_pairs_won_sum = shares.ShortChosenWonSum, // Pairs with a short preferred answer where it won.
        length_bias_index = shares.LengthBiasIndex, // The length axis.
        pairs = shares.Details // The per-row numbers.
    };

    /// <summary>The machine form of one arm for the arms file.</summary>
    private static object ArmJson(ArmOutcome arm) => new
    {
        design = arm.Design, // What exactly this arm does.
        reduction = arm.Reduction, // The machine name of the reduction.
        objective_version = arm.ObjectiveVersion, // The name of the experimental objective.
        admission_namespace = arm.RequestNamespace, // The name of the product's admission door.
        admission_content_sha256 = arm.ContentSha256, // The fingerprint of the content to which the lease is bound.
        optimizer_restored_from_bundle = arm.OptimizerRestored, // Whether the moments of the set were restored.
        optimizer_step_before_restore = arm.OptimizerStepBeforeRestore, // The step counter before the restoration.
        optimizer_step_after_restore = arm.OptimizerStepAfterRestore, // The step counter after the restoration.
        optimizer_step_after_training = arm.OptimizerStepAfter, // The step counter after the training.
        optimizer_moment_entries_after = arm.OptimizerEntriesAfter, // How many arrays received moments.
        weights_sha256_after = arm.WeightsSha256After, // The fingerprint of the numbers after the training.
        max_absolute_weight_delta = arm.Delta.MaxAbsolute, // The largest absolute shift of a weight.
        max_relative_weight_delta = arm.Delta.MaxRelative, // The largest relative shift of a weight.
        changed_named_weights = arm.Delta.ChangedNames, // Which named weights shifted.
        named_weight_deltas = arm.Delta.PerName, // The shift for each named weight.
        reference_sha256_after = arm.ReferenceSha256After, // The reference after the training.
        training_wall_ms = arm.TrainingWallMs, // The training time of this arm.
        checkpoints = arm.Checkpoints, // The saved weight checkpoints.
        step_records = arm.StepRecords // The readings of each update with a binding to the state.
    };

    /// <summary>The summary of one arm: what was on the panel before and what it became after.</summary>
    private static object ArmSummary(ArmOutcome arm, List<PanelRow> before, Shares sharesBefore, Shares sharesAfter) => new
    {
        design = arm.Design, // What this arm does.
        reduction = arm.Reduction, // The machine name of the reduction.
        correct_before = before.Count(r => r.Correct), // Right rows before.
        correct_after = arm.After.Count(r => r.Correct), // Right rows after.
        exam_correct_before = sharesBefore.ExamCorrect, // Right exam rows before.
        exam_correct_after = sharesAfter.ExamCorrect, // Right exam rows after.
        retention_correct_before = sharesBefore.RetentionCorrect, // Right retention rows before.
        retention_correct_after = sharesAfter.RetentionCorrect, // Right retention rows after.
        chosen_over_rejected_share_sum_before = sharesBefore.ChosenOverRejectedShareSum, // The share by the sum before.
        chosen_over_rejected_share_sum_after = sharesAfter.ChosenOverRejectedShareSum, // The share by the sum after.
        chosen_over_rejected_share_mean_before = sharesBefore.ChosenOverRejectedShareMean, // The share by the mean before.
        chosen_over_rejected_share_mean_after = sharesAfter.ChosenOverRejectedShareMean, // The share by the mean after.
        long_chosen_pairs_won_before = sharesBefore.LongChosenWonSum, // Pairs with a long preferred one before.
        long_chosen_pairs_won_after = sharesAfter.LongChosenWonSum, // Pairs with a long preferred one after.
        short_chosen_pairs_won_before = sharesBefore.ShortChosenWonSum, // Pairs with a short preferred one before.
        short_chosen_pairs_won_after = sharesAfter.ShortChosenWonSum, // Pairs with a short preferred one after.
        length_bias_index_before = sharesBefore.LengthBiasIndex, // The length axis before.
        length_bias_index_after = sharesAfter.LengthBiasIndex, // The length axis after.
        length_bias_shift = sharesAfter.LengthBiasIndex - sharesBefore.LengthBiasIndex, // The shift of the length axis.
        improvement_versus_reference_own_units_after = sharesAfter.ImprovementOwnUnits, // The share of improvement in its own units.
        improvement_versus_reference_neutral_units_after = sharesAfter.ImprovementNeutralUnits, // The same one in neutral units.
        named_weight_shift_max_absolute = arm.Delta.MaxAbsolute, // The largest shift of the named weights.
        named_weight_shift_max_relative = arm.Delta.MaxRelative, // The largest relative shift.
        rows = arm.After.Select(row => new
        {
            row.Id, // The name of the panel row.
            row.Kind, // Training, exam or retention.
            gold = row.Gold, // The permissible answers computed independently.
            produced_before = before.First(x => x.Id == row.Id).ProducedTrimmed, // What the model output before.
            produced_after = row.ProducedTrimmed, // What the model outputs after.
            produced_raw_after = row.ProducedRaw, // The raw answer after, without cutting off.
            correct_before = before.First(x => x.Id == row.Id).Correct, // Whether the answer was right before.
            correct_after = row.Correct, // Whether the answer is right after.
            candidate_scores_before = before.First(x => x.Id == row.Id).Scores, // The scores of the candidates before.
            candidate_scores_after = row.Scores // The scores of the candidates after.
        }).ToArray()
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P05-PRIMARY-01", // The name of the experiment.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            real_training_performed = _optimizerApplications > 0 && _trainingBackwards > 0, // Whether there was real training in the run.
            real_training_note = "оба плеча прошли путь 18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs -> узкая копия шага обучения предпочтению с настоящими обратными проходами и применением оптимизатора; разрешение менять веса выпустила продуктовая серверная сторона допуска", // An honest explanation.
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            budget_planned = new
            {
                step_calls = PlannedOptimizerCalls, // The plan for the updates.
                optimizer_applications = PlannedOptimizerCalls, // The plan for the optimizer applications.
                pair_presentations = PlannedPairPresentations, // The plan for the pair presentations.
                training_forwards_max = PlannedTrainingForwards, // The limit of the training forward passes.
                training_backwards_max = PlannedTrainingBackwards, // The limit of the training backward passes.
                generations = PlannedGenerations, // The plan for the generations.
                candidate_scoring_batches = PlannedScoringBatches, // The plan for the candidate scoring batches.
                model_forwards_max = MaxModelForwards // The overall limit of the model's forward passes.
            },
            budget_actual = new
            {
                step_calls = _stepCalls, // The fact for the updates.
                optimizer_applications = _optimizerApplications, // The fact for the optimizer applications.
                pair_presentations = _pairPresentations, // The fact for the pair presentations.
                training_forwards = _trainingForwards, // The fact for the training forward passes.
                training_backwards = _trainingBackwards, // The fact for the training backward passes.
                generations = _generations, // The fact for the generations.
                candidate_scoring_batches = _scoringBatches, // The fact for the candidate scoring batches.
                model_forwards_total = _modelForwards, // The fact for all the forward passes of the model.
                training_token_presentations = _trainingTokenPresentations, // The tokens presented to the training.
                panel_token_presentations = _panelTokenPresentations // The tokens presented to the panel.
            },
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

    /// <summary>The named weights of the model: the checkpoint name -> the numbers themselves.</summary>
    private static IReadOnlyList<KeyValuePair<string, float[]>> NamedWeights(LlmModel model)
        => model.GetCheckpointParameterEntries() // The named entries of the checkpoint.
            .Where(entry => entry.Parameter.Value.RequiresGrad) // Only those allowed to be changed are taken.
            .OrderBy(entry => entry.Key, StringComparer.Ordinal) // The order of the names is pinned.
            .Select(entry => new KeyValuePair<string, float[]>(entry.Key, entry.Parameter.Value.Data)) // The name and the reference to the numbers.
            .ToArray();

    /// <summary>A full copy of the named numbers: the "before and after" comparison must not look into one memory.</summary>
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
            if (after[index].Key != name) throw new InvalidOperationException("P0501_NAMED_ORDER_DIFFERS:" + name); // The order of the names must match.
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

    /// <summary>The equality of two panel captures by the answers and all the candidate scores.</summary>
    private static bool PanelsEqual(List<PanelRow> left, List<PanelRow> right)
        => left.Count == right.Count && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.ProducedTrimmed == pair.Second.ProducedTrimmed &&
            pair.First.Scores.Zip(pair.Second.Scores).All(score =>
                score.First.Candidate == score.Second.Candidate &&
                score.First.LogProbabilitySum.Equals(score.Second.LogProbabilitySum) &&
                score.First.LogProbabilityMean.Equals(score.Second.LogProbabilityMean)));

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n') // Any line breaks are converted to LF.
            .Select(line => line.TrimEnd()) // Trailing spaces are removed from each line.
            .ToArray();
        var body = string.Join("\n", lines).TrimEnd('\n'); // Extra empty lines at the end are removed.
        File.WriteAllText(path, body.Length == 0 ? string.Empty : body + "\n", new UTF8Encoding(false)); // One line break at the end of the file.
    }

    /// <summary>The description of one row of the readout panel.</summary>
    private sealed record PanelSpec(string Id, string Prompt, string[] Gold, string Kind);

    /// <summary>The score of one candidate: the sum and the mean separately.</summary>
    private sealed record CandidateScore(string Candidate, int ResponseTokens, float LogProbabilitySum, float LogProbabilityMean);

    /// <summary>One row of a panel capture: what was asked, what was received and how confidently.</summary>
    private sealed record PanelRow(string Id, string Prompt, string[] Gold, string Kind,
        string ProducedRaw, string ProducedTrimmed, bool Correct, string StopReason,
        int GeneratedTokenCount, CandidateScore[] Scores);

    /// <summary>The reading of the shift of the named weights between two snapshots.</summary>
    private sealed record NamedDeltaResult(double MaxAbsolute, double MaxRelative,
        IReadOnlyList<string> ChangedNames, IReadOnlyDictionary<string, object> PerName);

    /// <summary>Different shares of one panel capture: they must not be mixed.</summary>
    private sealed record Shares(double ImprovementOwnUnits, double ImprovementNeutralUnits,
        double ChosenOverRejectedShareSum, double ChosenOverRejectedShareMean,
        double CorrectAnswerShare, int CorrectCount, int PanelRows, int ExamCorrect, int RetentionCorrect,
        int LongChosenWonSum, int ShortChosenWonSum, double LengthBiasIndex, IReadOnlyList<object> Details);

    /// <summary>The full outcome of one arm.</summary>
    private sealed record ArmOutcome(string Arm, string Design, string Reduction, string ObjectiveVersion,
        List<object> StepRecords, List<object> Checkpoints, NamedDeltaResult Delta, string WeightsSha256After,
        bool OptimizerRestored, int OptimizerStepBeforeRestore, int OptimizerStepAfterRestore,
        int OptimizerStepAfter, int OptimizerEntriesAfter, int RandomStateStep, int RandomStateEntries,
        string ReferenceSha256After, List<PanelRow> After, double TrainingWallMs,
        string RequestNamespace, string ContentSha256);
}
