// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P06-PRIMARY-01: the signs of the training vector at one and the same density.
//
// The statement in human terms. Each training pair has a "training vector",
// a small set of numbers by which the pair brings its meaning into the training. Today
// the trainer derives ONE multiplier of the strength of the pair's contribution from this vector and computes
// it like this: how many cells of the vector are filled. The signs of the numbers are not part of the formula.
// The experiment checks this by a direct measurement and not by reading the code.
//
// One factor:
//   Arm A is the training vector [-1, +1] in both pairs.
//   Arm B is the training vector [+1, -1] in the same pairs.
// The density is the same: both cells are filled in both arms. The signs are mirrored.
// The same are: the prompts, the preferred and the rejected answers, the weight of the pair (1),
// the starting weights, the moments and the counter of the optimizer, the random number generator,
// the reference model, the number of updates, the order of the pairs and the whole readout panel.
//
// What counts as the result. If the multiplier, the gradient, the weights, the moments, the state
// of the generator and the readout match in both arms, then the present path reads
// only the DENSITY of the vector and loses the meaning of the signs. If they diverge, the difference
// is localised exactly and is NOT called "semantic training" by one number.
//
// The traps of the previous executors, closed explicitly here:
//   1) the readings of a step are computed BEFORE the optimizer is applied, so the record of the step
//      describes the state BEFORE the update; the final state is captured separately
//      on the published weights;
//   2) three different shares are not called by the one word "accuracy";
//   3) 0 -> 0 is not passed off as training or retention;
//   4) a match of the arms is a measured observation about the reading of the vector and not
//      a proof of a broken optimizer.
//
// The product code, the product tests and the former results are not changed.

using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // Needed for the UTF-8 encoding without a byte order mark.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The materialiser of exact preference pairs is taken from here.
using ContinuousLearning; // The admission bridge, the training step and the factor of the arm are taken from here.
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

namespace P0601Experiment;

/// <summary>The host of experiment P06-PRIMARY-01: two arms, one panel, one distinguishing vector.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0601"; // The root of the isolated host of the experiment.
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
    private const string NativeTrainerPath = Root + "/11.DPO/DpoTrainer.cs"; // The assigned preference trainer and its VectorSignal.
    private const string NativeMaterialPath = Root + "/11.DPO/Models/DpoExactPairMaterial.cs"; // The exact pair material and its check.
    private const string NativeMaterializerPath = Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"; // The materialiser of exact pairs.
    private const string NativePreparationPath = Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs"; // The values of the training vector are materialised there.
    private const string BridgePath = HostRoot + "/src/P0601AdmissionBridge.cs"; // The bridge of the experiment to the product's admission door.
    private const string LogProbsPath = HostRoot + "/src/P0601ResponseLogProbs.cs"; // The native score of the answer: one for both arms.
    private const string StepPath = HostRoot + "/src/P0601PreferenceStep.cs"; // The narrow copy of the preference training step.
    private const string FactorPath = HostRoot + "/src/B/P0601TeachingVectorFactor.cs"; // The only place where the arms diverge.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const float DpoLearningRate = 1e-5f; // The preference training rate from the passport.
    private const float Beta = 0.1f; // The coefficient of the reward margin; the same value is in the native trainer.
    private const int UpdatesPerArm = 1; // The passport: one StepVector with a set of two pairs per arm.
    private const int PairsPerUpdate = 2; // Two training pairs: T1 and T2.
    private const int PlannedOptimizerCalls = 2 * UpdatesPerArm; // Two updates for both arms.
    private const int PlannedPairPresentations = 2 * UpdatesPerArm * PairsPerUpdate; // Four pair presentations.
    private const int PlannedTrainingForwards = 16; // The limit of the training forward passes from the passport.
    private const int PlannedTrainingBackwards = 8; // The limit of the training backward passes from the passport.
    private const int PanelRows = 4; // The panel: T1, T2, E1, E2.
    private const int PlannedReadouts = 4; // The panel captures: start A, start B, end A, end B.
    private const int PlannedGenerations = PlannedReadouts * PanelRows; // Sixteen generations of one token each.
    private const int PlannedScoringForwards = PlannedReadouts * PanelRows; // Sixteen conditional forward passes of the scoring.
    private const int PlannedControlForwards = 3; // Three forward passes of the harness control, declared separately.
    private const int GenerationMaxNewTokens = 1; // Exactly one answer token, as the passport requires.

    // ── The tolerances of the passport ───────────────────────────────────────────────
    private const double EqualityToleranceAbsolute = 1e-5; // The limit of the absolute difference of quantities that must match.
    private const double EqualityToleranceRelative = 1e-4; // The limit of the relative difference of the same quantities.
    private const double ToleranceFloor = 1e-6; // Below this quantity only the absolute difference is compared.

    // ── The own tolerance of the independent control by a finite difference ─────────
    private const double DerivativeEpsilon = 1e-3; // The step of the central difference.
    private const double DerivativeToleranceAbsolute = 1e-4; // The limit of the derivative's absolute difference.
    private const double DerivativeToleranceRelative = 1e-2; // The limit of the derivative's relative difference.
    private const double NativeOracleTolerance = 1e-4; // The tolerance of the comparison with the product's score.
    private const double DistributionIdentityTolerance = 1e-6; // The tolerance of the match of the distributions with different appended tokens.

    // ── The time limits from the passport ────────────────────────────────────────────
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _stepCalls; // How many updates were actually performed.
    private static int _pairPresentations; // How many pairs were actually presented to the training.
    private static int _trainingForwards; // How many training forward passes were actually performed.
    private static int _trainingBackwards; // How many training backward passes were actually performed.
    private static int _optimizerApplications; // How many times the optimizer was actually applied.
    private static int _generations; // How many generations were actually performed on the panel.
    private static int _scoringForwards; // How many conditional forward passes of the scoring were actually performed.
    private static int _controlForwards; // How many forward passes the harness control spent.
    private static int _modelForwards; // How many forward passes of the model in all.
    private static int _panelTokenPresentations; // How many tokens are presented on the readout panel.
    private static int _trainingTokenPresentations; // How many tokens are presented on the training passes.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings for writing the readings.

    private static readonly string[] Candidates = ["+", "-"]; // The two equal single-character answers of the domain.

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
        var inputNames = new[] // Six files from the passport plus the donor's bytes and the description of the generation.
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
            if (!File.Exists(path)) throw new InvalidOperationException("P0601_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected }); // The inventory row.
            if (expected is not null && actual != expected) throw new InvalidOperationException("P0601_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P0601_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The identities of the sources and the description of the arms' difference before the first model call ──
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current branch tip.
        var sourceIdentity = new[] // The passport requires the actual fingerprints of the reproduced path to be pinned.
        {
            ("native_dpo_trainer", NativeTrainerPath), // The assigned preference trainer: VectorSignal and the order of the step are copied from here.
            ("native_exact_material", NativeMaterialPath), // The exact pair material and the check of the masks.
            ("native_materializer", NativeMaterializerPath), // The assigned materialiser of exact pairs.
            ("native_preparation", NativePreparationPath), // The values of the training vector are materialised there.
            ("experiment_admission_bridge", BridgePath), // The bridge of the experiment to the product's admission door.
            ("experiment_response_logprobs", LogProbsPath), // The native score of the answer: it is the same in both arms.
            ("experiment_preference_step", StepPath), // The narrow copy of the preference training step.
            ("experiment_factor_ab", FactorPath) // The only place where the arms diverge.
        }.Select(entry => new
        {
            role = entry.Item1, // The role of the file in the experiment.
            path = entry.Item2, // Where the file lies.
            sha256 = File.Exists(entry.Item2) ? Sha(File.ReadAllBytes(entry.Item2)) : "ОТСУТСТВУЕТ", // The actual fingerprint of the bytes.
            bytes = File.Exists(entry.Item2) ? new FileInfo(entry.Item2).Length : -1L // The file size in bytes.
        }).ToArray();
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        var vectorA = P0601TeachingVectorFactor.ArmA(); // The training vector of arm A.
        var vectorB = P0601TeachingVectorFactor.ArmB(); // The training vector of arm B.
        var factorDescription = new
        {
            what_differs = "только материализованные значения обучающего вектора пары", // The only difference.
            arm_a = "обучающий вектор " + P0601TeachingVectorFactor.Render(vectorA) + " у обеих учебных пар", // Arm A.
            arm_b = "обучающий вектор " + P0601TeachingVectorFactor.Render(vectorB) + " у тех же пар: те же заполненные ячейки, зеркальные знаки", // Arm B.
            implemented_in = FactorPath, // Where this is written.
            materialized_by = NativePreparationPath + "::LogicalDpoTrainingUnit.PrepareExecution (строки 1805..1839)", // Who puts the values into the pair batch.
            read_by = NativeTrainerPath + "::VectorSignal (строки 1240..1247)", // Who reads them during the training.
            native_formula_quote = "Math.Clamp(1f + (activeSlots / 60f), 1f, 2f), где activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f)", // The native formula as it is.
            formula_not_modified_in_either_arm = true, // The experiment does not edit the formula in either arm.
            everything_else_identical = new[]
            {
                "запросы, предпочитаемые и отвергаемые ответы", "вес пары 1", "стартовые веса",
                "моменты и счётчик оптимизатора", "состояние генератора случайных чисел", "эталонная модель",
                "коэффициент запаса 0.1", "скорость обучения 1e-5", "свёртка оценки ответа",
                "число обновлений", "порядок пар", "панель считывания", "соль проверочного журнала"
            },
            known_non_factor_difference = "имя прогона аренды допуска: «P0601-ARM-A» и «P0601-ARM-B». Это запись в журнале допуска; ни в одном численном вычислении она не участвует" // An honest reservation.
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

        // ── 3. The data of the experiment: the training, the retention and the exam ──
        var donorRows = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")) // The rows of the set's donor.
            .RootElement.GetProperty("rows").EnumerateArray()
            .Select(row => (
                Id: row.GetProperty("id").GetString()!, // The identifying name of the donor's row.
                Prompt: row.GetProperty("prompt").GetString()!, // The prompt of the donor's row.
                Answer: row.GetProperty("answer").GetString()!)) // The answer recorded by the donor.
            .ToArray();
        if (donorRows.Length != 2) throw new InvalidOperationException("P0601_DONOR_SIZE:" + donorRows.Length); // There are exactly two donor rows.

        var trainRows = new (string Id, string Prompt, string Chosen, string Rejected)[] // Two training pairs from the passport.
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The preferred one is "+", the rejected one "-".
            ("T2", "C# result sign: 4-9 =", "-", "+") // The preferred one is "-", the rejected one "+".
        };
        if (trainRows.Length != PairsPerUpdate) throw new InvalidOperationException("P0601_TRAIN_SIZE:" + trainRows.Length); // There are exactly two training pairs.

        // The training rows must be EXACTLY the donor's bytes, as the passport requires.
        for (var index = 0; index < trainRows.Length; index++)
        {
            if (trainRows[index].Id != donorRows[index].Id
                || !string.Equals(trainRows[index].Prompt, donorRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Chosen, donorRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P0601_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id); // Foreign material is a refusal.
        }

        var examRows = new[] { ("E1", "C# result sign: 8-3 ="), ("E2", "C# result sign: 3-8 =") }; // The exam prompts from the passport.

        // The independent reference: the literal sign of an ordinary integer difference.
        // It is computed from the prompt itself and is NEVER taken from the model's answer.
        var panel = trainRows.Select(row => new PanelSpec(row.Id, row.Prompt, GoldFor(row.Prompt), "обучение и удержание"))
            .Concat(examRows.Select(row => new PanelSpec(row.Item1, row.Item2, GoldFor(row.Item2), "экзамен")))
            .ToArray();
        if (panel.Length != PanelRows) throw new InvalidOperationException("P0601_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        foreach (var row in trainRows) // The preferred answer of each training pair must match the independent reference.
        {
            if (!GoldFor(row.Prompt).Contains(row.Chosen, StringComparer.Ordinal))
                throw new InvalidOperationException("P0601_TRAIN_CHOSEN_DISAGREES_WITH_GOLD:" + row.Prompt);
            if (GoldFor(row.Prompt).Contains(row.Rejected, StringComparer.Ordinal))
                throw new InvalidOperationException("P0601_TRAIN_REJECTED_AGREES_WITH_GOLD:" + row.Prompt); // The rejected one must be wrong.
        }
        Say("эталон правильного ответа посчитан независимо от модели и совпал с донорскими байтами учебных строк");

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json"))) // The codec declaration is read as it is.
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256")) // A different codec would mean different material.
                throw new InvalidOperationException("P0601_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null) // The passport requires the absence of the end marker to be checked.
                throw new InvalidOperationException("P0601_EOS_NOT_NULL");
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0601_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in new[] { "C# result sign: 9-4 =", "C# result sign: 8-3 =", "+", "-" }) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected)) // A divergence would mean a different codec.
                throw new InvalidOperationException("P0601_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The number of the token "+": the answer must be one token.
        var minusTokenId = Ids("-").Single(); // The number of the token "-": the answer must be one token.
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8, конечного маркера нет; «+»={plusTokenId}, «-»={minusTokenId}");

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
            ?? throw new InvalidOperationException("P0601_RANDOM_STATE_UNREADABLE");
        var savedOptimizerBytes = File.ReadAllBytes(Bundle + "/S0.optimizer.bin"); // The bytes of the saved optimizer state.
        var savedOptimizer = AdamWPortableState.FromBytes(savedOptimizerBytes) // The saved moments and step counter of the set.
            ?? throw new InvalidOperationException("P0601_OPTIMIZER_STATE_UNREADABLE");
        if (savedOptimizer.Step != CardOptimizerStep) throw new InvalidOperationException("P0601_OPTIMIZER_STEP_DIFFERS:" + savedOptimizer.Step); // The passport named step 400.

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
        if (ParametersHash(policyB.Parameters()) != startHash) throw new InvalidOperationException("P0601_ARM_START_DIFFERS"); // The arms must start from one state.
        var referenceHashBeforeA = ParametersHash(referenceA.Parameters()); // The fingerprint of arm A's reference before the training.
        var referenceHashBeforeB = ParametersHash(referenceB.Parameters()); // The fingerprint of arm B's reference before the training.
        if (referenceHashBeforeA != startHash || referenceHashBeforeB != startHash)
            throw new InvalidOperationException("P0601_REFERENCE_NOT_S0"); // The reference must be exactly the original S0.

        var trainableCount = policyA.Parameters().Count(p => p.Value.RequiresGrad); // How many arrays may be changed.
        var frozenCount = policyA.Parameters().Count(p => !p.Value.RequiresGrad); // How many arrays are frozen.
        if (trainableCount == 0 || frozenCount == 0) throw new InvalidOperationException("P0601_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        Say($"старт восстановлен: отпечаток весов {startHash[..16]}…, обучаемых массивов {trainableCount}, замороженных {frozenCount}; в наборе счётчик шага оптимизатора {savedOptimizer.Step}");

        // ── 7. The readout panel: one generated token and one conditional pass per row ────
        PanelRow ReadRow(LlmModel model, PanelSpec spec) // One row of a panel capture.
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator.
            var receipt = generator.GenerateDetailed(spec.Prompt, GenerationMaxNewTokens, 0f, 0, 1f, GenerationSeed, null, CancellationToken.None); // Exactly one token, without a random choice.
            _generations++; // The counter of generations grows by one.
            _modelForwards += Math.Max(1, receipt.GeneratedTokenCount); // The generation costs one pass per token.
            _panelTokenPresentations += Ids(spec.Prompt).Length; // So many tokens are presented to this generation.
            var raw = receipt.Text.Length > spec.Prompt.Length ? receipt.Text[spec.Prompt.Length..] : receipt.Text; // Only the appended part is taken from the full text.
            var trimmed = raw.TrimEnd(' '); // ONLY the trailing spaces are cut off, as the passport requires.
            var correct = spec.Gold.Contains(trimmed, StringComparer.Ordinal); // Whether the answer matched a permissible string of the independent reference.

            var promptIds = Ids(spec.Prompt); // The token numbers of the prompt.
            var fullIds = Ids(spec.Prompt + "+"); // The prompt together with one appended token.
            if (fullIds.Length != promptIds.Length + 1) throw new InvalidOperationException("P0601_CANDIDATE_NOT_SINGLE_TOKEN:" + spec.Id); // The answer must be one token.
            var idsTensor = new Tensor(fullIds.Select(x => (float)x).ToArray(), new TensorShape(1, fullIds.Length)); // The input as one sequence.
            var maskData = new float[fullIds.Length]; // The mask of the scored positions: only the token of the answer.
            maskData[promptIds.Length] = 1f; // The same convention as in the exact material.
            var maskTensor = new Tensor(maskData, new TensorShape(1, fullIds.Length)); // The mask as a tensor.
            var logits = model.Forward(idsTensor, training: false); // ONE conditional forward pass for the whole panel row.
            _scoringForwards++; // The conditional scoring pass took place.
            _modelForwards++; // The counter of all the forward passes grows.
            _panelTokenPresentations += fullIds.Length; // So many tokens are presented to this pass.

            // The output row with the number promptIds.Length-1 predicts the token of the answer and by
            // causality depends ONLY on the prompt. Therefore both quantities are honestly
            // read from one pass at once: logP(+) and logP(-). The equality of the distributions
            // with different appended tokens is checked separately by control 3.
            var distribution = P0601ResponseLogProbs.RowLogSoftmax(logits, promptIds.Length - 1); // The log probabilities of all the tokens.
            var logPlus = distribution[plusTokenId]; // The log-probability of the answer "+".
            var logMinus = distribution[minusTokenId]; // The log-probability of the answer "-".
            var reduceCheck = P0601ResponseLogProbs.Reduce(logits, idsTensor, maskTensor).Value; // The same quantity by the native reduction.
            if (Math.Abs(reduceCheck - logPlus) > DistributionIdentityTolerance) // Two roads to one number must meet.
                throw new InvalidOperationException($"P0601_READOUT_INCONSISTENT:{spec.Id}:{reduceCheck:E6}:{logPlus:E6}");

            var goldIsPlus = spec.Gold.Contains("+", StringComparer.Ordinal); // Which token is considered right.
            var logGold = goldIsPlus ? logPlus : logMinus; // The score of the right answer.
            var logOther = goldIsPlus ? logMinus : logPlus; // The score of the wrong answer.
            return new PanelRow(spec.Id, spec.Prompt, spec.Gold, spec.Kind, raw, trimmed, correct, receipt.StopReason,
                receipt.GeneratedTokenCount, logPlus, logMinus, logGold, logOther, logGold > logOther);
        }

        List<PanelRow> Readout(LlmModel model) => panel.Select(spec => ReadRow(model, spec)).ToList(); // A full capture of the panel.

        // ── 8. The pairs of both arms are built by one and the same product materialiser ──
        IReadOnlyList<DpoVectorBatch> Materialize(float[] teachingVector, string label) // The pairs are built by the product and not by this file.
        {
            var preferences = trainRows.Select(row =>
                new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected, (float[])teachingVector.Clone())
                {
                    ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, // The preferred side was written by the project's deterministic generator.
                    RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator // The rejected side was written by the same one.
                }).ToArray();
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The materialiser assigned by the passport.
            if (!prepared.IsSuccess || prepared.Value is null)
                throw new InvalidOperationException($"P0601_PREPARE_REFUSED:{label}:{prepared.ErrorCode}:{prepared.ErrorMessage}");
            return prepared.Value; // The ready batches of pairs.
        }

        var batchesA = Materialize(vectorA, "A"); // The batches of arm A: the training vector [-1, +1].
        var batchesB = Materialize(vectorB, "B"); // The batches of arm B: the training vector [+1, -1].
        if (batchesA.Count != PairsPerUpdate || batchesB.Count != PairsPerUpdate)
            throw new InvalidOperationException("P0601_BATCH_COUNT"); // There are exactly two pairs in each arm.

        // The proof of one factor: everything except the values of the vector matches byte for byte.
        var factorProof = new List<object>(PairsPerUpdate); // The row-by-row proof for the machine file.
        for (var index = 0; index < PairsPerUpdate; index++)
        {
            var a = batchesA[index]; // The pair of arm A.
            var b = batchesB[index]; // The pair of arm B with the same number.
            var ma = a.Batch.ExactMaterial ?? throw new InvalidOperationException("P0601_NO_EXACT_MATERIAL_A"); // The exact material is mandatory.
            var mb = b.Batch.ExactMaterial ?? throw new InvalidOperationException("P0601_NO_EXACT_MATERIAL_B"); // And in the second arm too.
            if (ma.DigestSha256 != mb.DigestSha256) throw new InvalidOperationException("P0601_MATERIAL_DIGEST_DIFFERS:" + index); // The material must match.
            foreach (var (left, right, name) in new (Tensor, Tensor, string)[]
            {
                (a.Batch.ChosenIds, b.Batch.ChosenIds, "chosen_ids"),
                (a.Batch.RejectedIds, b.Batch.RejectedIds, "rejected_ids"),
                (a.Batch.ChosenResponseMask!, b.Batch.ChosenResponseMask!, "chosen_response_mask"),
                (a.Batch.RejectedResponseMask!, b.Batch.RejectedResponseMask!, "rejected_response_mask")
            })
                if (!left.Data.SequenceEqual(right.Data))
                    throw new InvalidOperationException($"P0601_INPUT_DIFFERS:{name}:{index}"); // The inputs must match.
            if (a.TeachingVector.SequenceEqual(b.TeachingVector))
                throw new InvalidOperationException("P0601_FACTOR_NOT_APPLIED:" + index); // The factor must be applied.
            if (!a.TeachingVector.SequenceEqual(vectorA) || !b.TeachingVector.SequenceEqual(vectorB))
                throw new InvalidOperationException("P0601_TEACHING_VECTOR_NOT_MATERIALIZED:" + index); // The vector must reach the batch without changes.
            if (Math.Abs(a.Weight - 1f) > 1e-9f || Math.Abs(b.Weight - 1f) > 1e-9f)
                throw new InvalidOperationException("P0601_PAIR_WEIGHT_NOT_ONE:" + index); // The passport requires a pair weight of 1.
            var slotsA = P0601PreferenceStep.CountActiveSlots(a.TeachingVector); // The density of arm A's vector.
            var slotsB = P0601PreferenceStep.CountActiveSlots(b.TeachingVector); // The density of arm B's vector.
            if (slotsA != 2 || slotsB != 2) throw new InvalidOperationException($"P0601_ACTIVE_SLOTS_NOT_TWO:{slotsA}:{slotsB}"); // The passport requires 2 out of 2.
            factorProof.Add(new
            {
                pair_index = index, // The number of the pair in the set.
                pair_id = trainRows[index].Id, // The name of the pair from the set.
                prompt = ma.Prompt, // The prompt of the pair.
                chosen = ma.Chosen, // The preferred answer.
                rejected = ma.Rejected, // The rejected answer.
                prompt_tokens = ma.PromptLength, // How many tokens are in the prompt.
                chosen_response_tokens = ma.ChosenLength - ma.PromptLength, // How many tokens are in the preferred answer.
                rejected_response_tokens = ma.RejectedLength - ma.PromptLength, // How many tokens are in the rejected answer.
                sequence_tokens = ma.SequenceLength, // The full length of the sequence.
                material_digest = ma.DigestSha256, // The fingerprint of the material: it is the same in both arms.
                inputs_identical_between_arms = true, // The inputs of the arms matched byte for byte.
                teaching_vector_arm_a = P0601TeachingVectorFactor.Render(a.TeachingVector), // The vector of arm A.
                teaching_vector_arm_b = P0601TeachingVectorFactor.Render(b.TeachingVector), // The vector of arm B.
                active_slots_arm_a = slotsA, // The density of arm A.
                active_slots_arm_b = slotsB, // The density of arm B.
                densities_equal = slotsA == slotsB, // The density is the same: this is exactly the condition of the experiment.
                pair_weight = a.Weight // The weight of the pair: the passport requires one.
            });
        }
        Say("один фактор доказан: входы совпали побайтно, плотность вектора 2 из 2 в обоих плечах, различаются только знаки");

        // ── 9. Control 1: whether the native formula reads the signs or only the density ──
        Say("контроль 1: нативный множитель обучающего вектора на векторах A, B и контрольном [+1, +1]");
        var signalA = P0601PreferenceStep.NativeVectorSignal(vectorA); // The multiplier of arm A.
        var signalB = P0601PreferenceStep.NativeVectorSignal(vectorB); // The multiplier of arm B.
        var signalUniform = P0601PreferenceStep.NativeVectorSignal(P0601TeachingVectorFactor.ControlUniform()); // The multiplier of the uniform vector [+1, +1].
        var signalGap = Math.Abs((double)signalA - signalB); // The divergence of the arms' multipliers.
        var signalsEqual = signalA.Equals(signalB); // The exact bitwise equality of single precision numbers.
        var signalsWithinTolerance = WithinTolerance(signalA, signalB); // The equality within the tolerance of the passport.
        var uniformEqualsArms = signalUniform.Equals(signalA) && signalUniform.Equals(signalB); // The uniform vector gives the same multiplier.
        Say($"контроль 1: сигнал A {signalA:R}, сигнал B {signalB:R}, сигнал [+1,+1] {signalUniform:R}; расхождение A и B {signalGap:E3}");
        Say(signalsEqual
            ? "контроль 1: множители совпали — нынешняя формула видит только плотность вектора"
            : "контроль 1: множители РАЗОШЛИСЬ — формула чувствительна к знакам, различие локализуется ниже");

        // ── 10. Control 2: the central difference against the analytic derivative ───
        Say("контроль 2: прибор производной — центральная разность против аналитической формулы");
        var probeBatch = batchesA[0]; // The pair T1: the instrument is checked on it.
        var probeMaterial = probeBatch.Batch.ExactMaterial!; // Its exact material.
        var probeIds = probeBatch.Batch.ChosenIds; // The token numbers of the preferred side.
        var probeMask = probeBatch.Batch.ChosenResponseMask!; // The mask of its scored positions.
        var probeLogits = controlModel.Forward(probeIds, training: false); // ONE forward pass; from here on only arithmetic.
        _controlForwards++; // The control pass took place.
        _modelForwards++; // The counter of all the forward passes grows.
        var vocabWidth = probeLogits.Shape.Dimensions[2]; // The width of the distribution.
        var firstScoredRow = probeMaterial.PromptLength - 1; // The row that predicts the token of the answer.
        var firstTargetId = (int)probeIds.Data[probeMaterial.PromptLength]; // The number of the answer's token.
        var analytic = P0601ResponseLogProbs.LogitGradient(probeLogits, probeIds, probeMask, 1f); // The analytic derivative.
        var baseLogitsDouble = probeLogits.Data.Select(x => (double)x).ToArray(); // The same values in double precision.
        var probedCoordinates = new[] // Two coordinates of the model's output, as the passport requires.
        {
            (Row: firstScoredRow, Column: firstTargetId, Meaning: "значение нужного знака на оценённой позиции"),
            (Row: firstScoredRow, Column: (firstTargetId + 1) % vocabWidth, Meaning: "значение соседнего знака на той же позиции")
        };
        var derivativeChecks = new List<object>(probedCoordinates.Length); // The records of the check.
        var derivativeAllPassed = true; // So far all the checks are considered passed.
        foreach (var coordinate in probedCoordinates)
        {
            var index = coordinate.Row * vocabWidth + coordinate.Column; // The place of the coordinate in the flat array.
            var probeDouble = (double[])baseLogitsDouble.Clone(); // A copy of the values in double precision.
            probeDouble[index] = baseLogitsDouble[index] + DerivativeEpsilon; // The shift forward.
            var plusDouble = P0601ResponseLogProbs.ReduceDouble(probeDouble, probeIds, probeMask,
                probeIds.Shape.Dimensions[1], vocabWidth); // The score after the shift forward.
            probeDouble[index] = baseLogitsDouble[index] - DerivativeEpsilon; // The shift back.
            var minusDouble = P0601ResponseLogProbs.ReduceDouble(probeDouble, probeIds, probeMask,
                probeIds.Shape.Dimensions[1], vocabWidth); // The score after the shift back.
            var numeric = (plusDouble - minusDouble) / (2d * DerivativeEpsilon); // The central difference in double precision.
            var difference = Math.Abs(numeric - analytic[index]); // The divergence from the analytic derivative.
            var scale = Math.Max(Math.Abs(numeric), Math.Abs((double)analytic[index])); // The quantity relative to which the share is computed.
            var relative = scale >= ToleranceFloor ? difference / scale : 0d; // The relative divergence.
            var passed = difference <= DerivativeToleranceAbsolute || relative <= DerivativeToleranceRelative; // Either of the two tolerances is sufficient.
            if (!passed) derivativeAllPassed = false; // At least one failure breaks the instrument.
            derivativeChecks.Add(new
            {
                coordinate_meaning = coordinate.Meaning, // What coordinate this is.
                row = coordinate.Row, // The number of the row of the model's output.
                column = coordinate.Column, // The number of the coordinate in the row.
                epsilon = DerivativeEpsilon, // The step of the central difference.
                numeric_precision = "двойная", // In which precision the difference is computed.
                numeric_derivative = numeric, // The derivative by the difference.
                analytic_derivative = (double)analytic[index], // The derivative by the formula.
                absolute_difference = difference, // The absolute divergence.
                relative_difference = relative, // The relative divergence.
                tolerance_absolute = DerivativeToleranceAbsolute, // The instrument's own tolerance in absolute value.
                tolerance_relative = DerivativeToleranceRelative, // The instrument's own relative tolerance.
                passed // Whether the divergence fitted into the tolerance.
            });
        }
        if (!derivativeAllPassed) // An inconsistent derivative makes both arms worthless.
        {
            WriteStatus("TERMINAL_FAILED", "INVALID_HARNESS_CONTROL_FAILED", "OPEN", "P0601_CONTROL_DERIVATIVE_FAILED",
                "контроль прибора производной не сошёлся в собственном допуске; сравнение плеч при таком состоянии оснастки было бы недостоверным", new
                {
                    source_file_and_method = new[]
                    {
                        NativeTrainerPath + "::ComputeTargetLogProbs (строки 1116..1149)", // The exact native source of the reduction.
                        NativeTrainerPath + "::BackwardLogProbs (строки 1152..1201)", // The exact native source of the derivative.
                        LogProbsPath + "::Reduce и LogitGradient" // The narrow copy of the experiment.
                    },
                    prompt = probeMaterial.Prompt, // On which prompt it was checked.
                    response = probeMaterial.Chosen, // Which answer was scored.
                    checks = derivativeChecks, // All the numbers of the check.
                    product_code_unchanged = true // The product code was not edited.
                });
            Say("ОТКАЗ контроля 2: аналитическая производная разошлась с центральной разностью");
            return 6; // A terminal refusal of the harness with its own exit code.
        }
        Say($"контроль 2 пройден: {derivativeChecks.Count} проверки центральной разностью");

        // ── 11. Control 3: the comparison with the product and the causality of the readout ──
        Say("контроль 3: сверка узкой копии с продуктовой оценкой и проверка причинности считывания");
        var nativeMean = DpoTrainer.EvaluateAverageNextTokenLogProbability(controlModel, probeIds, probeMask); // The product's public score.
        _controlForwards++; // This call makes its own forward pass.
        _modelForwards++; // The counter of all the forward passes grows.
        var ownValue = P0601ResponseLogProbs.Reduce(probeLogits, probeIds, probeMask); // Our score on the same values.
        var nativeGap = Math.Abs((double)nativeMean - ownValue.Value); // The divergence from the product: with one scored position the sum equals the mean.
        var nativeOraclePassed = Math.Abs(ownValue.MaskWeight - 1f) < 1e-6f && nativeGap <= NativeOracleTolerance; // Both parts of the comparison.
        if (!nativeOraclePassed) throw new InvalidOperationException(
            $"P0601_CONTROL_NATIVE_ORACLE_FAILED:gap={nativeGap:E3}:mask_weight={ownValue.MaskWeight:R}"); // The copy must match the product.

        var causalityPromptIds = Ids(probeMaterial.Prompt); // The token numbers of the same prompt.
        var minusIds = Ids(probeMaterial.Prompt + "-"); // The same prompt with an appended "-".
        var minusTensor = new Tensor(minusIds.Select(x => (float)x).ToArray(), new TensorShape(1, minusIds.Length)); // The input for the causality check.
        var minusLogits = controlModel.Forward(minusTensor, training: false); // The second forward pass of the control.
        _controlForwards++; // The control pass took place.
        _modelForwards++; // The counter of all the forward passes grows.
        var distributionPlus = P0601ResponseLogProbs.RowLogSoftmax(probeLogits, causalityPromptIds.Length - 1); // The distribution with an appended "+".
        var distributionMinus = P0601ResponseLogProbs.RowLogSoftmax(minusLogits, causalityPromptIds.Length - 1); // The distribution with an appended "-".
        var distributionGap = distributionPlus.Zip(distributionMinus).Max(pair => Math.Abs((double)pair.First - pair.Second)); // The largest divergence.
        var causalityPassed = distributionGap <= DistributionIdentityTolerance; // The appended token does not affect the predicting row.
        if (!causalityPassed) throw new InvalidOperationException(
            $"P0601_CONTROL_CAUSALITY_FAILED:gap={distributionGap:E3}"); // Otherwise one readout does not honestly give both quantities.
        Say($"контроль 3 пройден: расхождение с продуктовой оценкой {nativeGap:E3}, расхождение распределений {distributionGap:E3}");

        var control = new
        {
            vector_signal_sign_sensitivity = new
            {
                rule = "нативный множитель обучающего вектора считается на векторах A и B с одинаковой плотностью; при density-only формуле он обязан совпасть, и это равенство не доказывает поломку оптимизатора", // The rule.
                formula = "Math.Clamp(1f + (activeSlots / 60f), 1f, 2f)", // The native formula.
                vector_arm_a = P0601TeachingVectorFactor.Render(vectorA), // The vector of arm A.
                vector_arm_b = P0601TeachingVectorFactor.Render(vectorB), // The vector of arm B.
                vector_control_uniform = P0601TeachingVectorFactor.Render(P0601TeachingVectorFactor.ControlUniform()), // The control vector.
                active_slots_arm_a = P0601PreferenceStep.CountActiveSlots(vectorA), // The density of arm A.
                active_slots_arm_b = P0601PreferenceStep.CountActiveSlots(vectorB), // The density of arm B.
                active_slots_control_uniform = P0601PreferenceStep.CountActiveSlots(P0601TeachingVectorFactor.ControlUniform()), // The density of the control vector.
                signal_arm_a = signalA, // The multiplier of arm A.
                signal_arm_b = signalB, // The multiplier of arm B.
                signal_control_uniform = signalUniform, // The multiplier of the control vector.
                absolute_gap = signalGap, // The divergence of the arms' multipliers.
                bitwise_equal = signalsEqual, // The exact equality of single precision numbers.
                equal_within_card_tolerance = signalsWithinTolerance, // The equality within the tolerance of the passport.
                uniform_vector_matches_arms = uniformEqualsArms, // The uniform vector gives the same multiplier.
                uniform_vector_recomputed_analytically = true, // The control vector is recomputed by the formula.
                extra_update_performed = false, // There was no third weight update.
                passed = signalsEqual // The outcome of the control: the equality is expected with a density-only formula.
            },
            central_difference = new
            {
                rule = "аналитическая производная обязана совпасть с центральной разностью на двух координатах выхода модели", // The rule.
                tolerance_source = "собственный допуск независимого контроля конечной разностью; допуск равенства паспорта (1e-5 / 1e-4) им не заменяется и не ослабляется", // An honest reservation.
                prompt = probeMaterial.Prompt, // On which prompt it was checked.
                response = probeMaterial.Chosen, // Which answer was scored.
                scored_weight = ownValue.MaskWeight, // How many positions are scored.
                checks = derivativeChecks, // All the records of the check.
                passed = derivativeAllPassed // The outcome of the control.
            },
            native_oracle_and_readout_causality = new
            {
                rule = "узкая копия оценки обязана совпасть с продуктовой публичной оценкой на той же маске; распределение предсказывающей строки не должно зависеть от дописанного знака", // The rule.
                native_entry_point = "11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability", // What exactly was computed by the product.
                native_value = nativeMean, // The score by the product.
                experiment_value = ownValue.Value, // The score by the experiment's copy.
                mask_weight = ownValue.MaskWeight, // With one scored position the sum equals the mean.
                absolute_gap = nativeGap, // The divergence.
                tolerance_absolute = NativeOracleTolerance, // The tolerance of the comparison.
                readout_distribution_absolute_gap = distributionGap, // The divergence of the distributions with "+" and "-".
                readout_distribution_tolerance = DistributionIdentityTolerance, // The tolerance of this equality.
                one_forward_gives_both_log_probabilities = causalityPassed, // One pass honestly gives both quantities.
                passed = nativeOraclePassed && causalityPassed // The outcome of the control.
            },
            oracle_rule = "оракул опыта — совпадение множителя вектора, производной, весов, моментов, состояния генератора и считывания у обоих плеч; различие локализуется и не называется семантическим обучением по одному числу" // A direct requirement of the passport.
        };

        // ── 12. The panel capture on the saved start separately for each arm ────────
        Say("снятие панели на сохранённом старте отдельно для каждого плеча");
        var beforeA = Readout(policyA); // Capture A before the intervention.
        var beforeB = Readout(policyB); // Capture B before the intervention: the same state, measured separately.
        if (!PanelsEqual(beforeA, beforeB)) throw new InvalidOperationException("P0601_START_PANEL_DIFFERS"); // Different readings with the same weights would be a measurement error.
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
                bundle_saved_bytes_sha256 = Sha(savedOptimizerBytes), // The fingerprint of the bytes of the saved state.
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
            acquired_before_training = new[] { "T1" }, // The set proved only T1 to be acquired.
            acquired_note = "сохранённый старт доказал приобретённым только T1; T2 и обобщение им не доказаны", // The honest boundary of the retention.
            control, // The harness control in full.
            one_factor_proof = factorProof, // The proof of the only difference.
            arm_a = beforeA, // The full capture of arm A.
            arm_b = beforeB // The full capture of arm B.
        }, Json));

        // ── 13. Preference training: both arms in turn ──────────────────────────────
        // The salt of the audit journal is one and the same in both arms: this is one more quantity
        // that must not distinguish the arms.
        var auditSalt = SHA256.HashData(new UTF8Encoding(false).GetBytes("P0601-AUDIT-SALT-v1"));
        var donorDigest = Sha(File.ReadAllBytes(Bundle + "/data.source.jsonl")); // The fingerprint of the donor's bytes as the evidence reference.
        var armResults = new Dictionary<string, ArmOutcome>(2); // The outcomes by arm.
        foreach (var (arm, policy, reference, batches, vector) in new (string, LlmModel, LlmModel, IReadOnlyList<DpoVectorBatch>, float[])[]
        {
            ("A", policyA, referenceA, batchesA, vectorA), // Arm A goes first.
            ("B", policyB, referenceB, batchesB, vectorB) // Arm B goes second.
        })
        {
            Say($"плечо {arm}: открытие продуктовой двери разрешения на обучение");
            using var session = P0601AdmissionBridge.Open( // The same admission path as in a regular launch.
                trainRows.Select(row => (row.Prompt, row.Chosen, row.Rejected)).ToArray(), // The very rows that will go into the training.
                donorDigest, // The evidence reference points to the fingerprint of the donor's bytes.
                "P0601-ARM-" + arm, // The name of this arm's run.
                auditSalt); // One and the same salt of the audit journal in both arms.

            var checkpointRoot = Path.Combine(ResultRoot, "arm-" + arm); // Each arm has its own checkpoint directory.
            Directory.CreateDirectory(checkpointRoot); // The directory must exist before the first save.
            var trainer = new P0601PreferenceStep(policy, reference, session.Capability, DpoLearningRate); // The training step of this arm.

            var optimizerStepBefore = trainer.ExportOptimizerState().Step; // The step counter before the restoration.
            var optimizerRestored = trainer.TryRestoreOptimizerState(AdamWPortableState.FromBytes(savedOptimizerBytes)); // The attempt to restore the moments and the counter of the set.
            var optimizerStateAfterRestore = trainer.ExportOptimizerState(); // What came out after the attempt.
            Say($"плечо {arm}: восстановление моментов оптимизатора {(optimizerRestored ? "удалось" : "НЕ удалось")}; счётчик шага {optimizerStepBefore} -> {optimizerStateAfterRestore.Step}");
            if (!optimizerRestored) throw new InvalidOperationException("P0601_OPTIMIZER_RESTORE_FAILED:" + arm); // The passport requires the moments to be restored.

            var valuesBefore = CopyNamed(policy); // A full copy of the named numbers before the training.
            var stepRecords = new List<object>(UpdatesPerArm); // The readings of each update.
            var checkpoints = new List<object>(UpdatesPerArm); // The saved weight checkpoints.
            P0601StepMetrics? lastStepMetrics = null; // The typed readings of the last update: the arms are compared by them.
            var armWatch = Stopwatch.StartNew(); // The time of this arm's training only.
            for (var update = 1; update <= UpdatesPerArm; update++) // Exactly one update per arm.
            {
                var stepMetrics = trainer.Step(batches, update); // A real weight update.
                lastStepMetrics = stepMetrics; // The same numbers go into the comparison of the arms without parsing JSON back.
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
                var optimizerPath = Path.Combine(checkpointRoot, $"optimizer-after-update-{update:D2}.bin"); // The moments and the step counter after the update.
                var optimizerBytes = trainer.ExportOptimizerState().ToBytes(); // The portable optimizer state in bytes.
                File.WriteAllBytes(optimizerPath, optimizerBytes); // Saving the optimizer state as raw evidence.
                checkpoints.Add(new
                {
                    update_number = update, // To which update the checkpoint belongs.
                    weights_path = checkpointPath, // Where the weights lie.
                    weights_sha256 = checkpointSha, // The fingerprint of their bytes.
                    weights_bytes = new FileInfo(checkpointPath).Length, // The size of the weights file.
                    optimizer_path = optimizerPath, // Where the optimizer state lies.
                    optimizer_sha256 = Sha(optimizerBytes), // The fingerprint of the optimizer state.
                    describes_published_weights = true // This is exactly the state AFTER the update.
                });

                stepRecords.Add(new
                {
                    update_number = update, // The number of the update in this arm.
                    // TRAP 1. These numbers are computed on the weights as they were BEFORE
                    // the optimizer was applied in this same update.
                    measured_at_state = $"до обновления {update} (после обновления {update - 1})",
                    describes_published_weights = false, // This is not a description of the saved weights.
                    loss = stepMetrics.Loss, // The loss on the set before this update.
                    chosen_reward = stepMetrics.ChosenReward, // The reward of the preferred sides.
                    rejected_reward = stepMetrics.RejectedReward, // The reward of the rejected sides.
                    reward_margin = stepMetrics.RewardMargin, // The reward margin relative to the reference.
                    improved_versus_reference_share = stepMetrics.ImprovedVersusReferenceShare, // The share of pairs with a positive margin.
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
                        teaching_vector = P0601TeachingVectorFactor.Render(pair.TeachingVector), // The materialised values of the vector.
                        active_slots = pair.ActiveSlots, // The density of the vector.
                        vector_signal = pair.VectorSignalValue, // The multiplier derived from the vector.
                        pair_weight = pair.PairWeight, // The weight of the pair before the normalisation.
                        normalized_weight = pair.NormalizedWeight, // The weight of the pair after the normalisation.
                        scaled_weight = pair.ScaledWeight, // The final strength of the pair's contribution.
                        chosen_scored_positions = pair.ChosenScoredPositions, // How many tokens are scored in the preferred side.
                        rejected_scored_positions = pair.RejectedScoredPositions, // How many tokens are scored in the rejected side.
                        policy_chosen_log_probability = pair.PolicyChosenLogP, // The score of the preferred side in the trainable model.
                        policy_rejected_log_probability = pair.PolicyRejectedLogP, // The score of the rejected side in the trainable model.
                        reference_chosen_log_probability = pair.ReferenceChosenLogP, // The same in the reference.
                        reference_rejected_log_probability = pair.ReferenceRejectedLogP, // The same in the reference.
                        margin = pair.Margin, // The reward margin of the pair.
                        loss = pair.Loss, // The loss of the pair.
                        derivative = pair.Derivative, // The derivative of the loss with respect to the margin.
                        upstream_chosen = pair.UpstreamChosen, // The multiplier from above of the preferred side.
                        upstream_rejected = pair.UpstreamRejected // The multiplier from above of the rejected side.
                    }).ToArray()
                });
                Say($"плечо {arm}: обновление {update}/{UpdatesPerArm}, потеря до него {stepMetrics.Loss.ToString("F6", CultureInfo.InvariantCulture)}, запас до него {stepMetrics.RewardMargin:E3}");
            }
            armWatch.Stop(); // The measurement is finished before any processing of the outcome.

            var hashAfter = ParametersHash(policy.Parameters()); // The fingerprint of the numbers after the training.
            var delta = NamedDelta(valuesBefore, CopyNamed(policy)); // The shift of each named weight.
            var optimizerStateAfter = trainer.ExportOptimizerState(); // The optimizer state after the training.
            var optimizerBytesAfter = optimizerStateAfter.ToBytes(); // Its bytes for the fingerprint.
            var referenceHashAfter = ParametersHash(reference.Parameters()); // The reference must stay unchanged.
            if (referenceHashAfter != startHash) throw new InvalidOperationException("P0601_REFERENCE_MUTATED:" + arm); // A spoiled reference makes the arm worthless.

            Say($"плечо {arm}: конечное снятие панели на сохранённых весах");
            var after = Readout(policy); // THE FINAL readings: it is they that describe the outcome.
            var randomAfter = policy.CaptureRandomState(topologySha, loraSha, optimizerStateAfter.Step); // The generator state after everything.
            var randomAfterJson = JsonSerializer.Serialize(randomAfter, Json); // The generator snapshot in machine form.
            var randomPath = Path.Combine(checkpointRoot, "rng-after-training.json"); // Where it is saved.
            WriteText(randomPath, randomAfterJson); // Saving the generator snapshot as raw evidence.

            if (lastStepMetrics is null) throw new InvalidOperationException("P0601_NO_STEP_METRICS:" + arm); // Without the readings of the step there is nothing to compare.

            armResults[arm] = new ArmOutcome(arm, P0601TeachingVectorFactor.Render(vector),
                P0601TeachingVectorFactor.Describe(arm == "A" ? P0601Arm.SignsMinusPlus : P0601Arm.SignsPlusMinus),
                trainer.ObjectiveVersion, stepRecords, lastStepMetrics, checkpoints, delta, hashAfter,
                optimizerRestored, optimizerStepBefore, optimizerStateAfterRestore.Step,
                optimizerStateAfter.Step, optimizerStateAfter.Entries.Count, Sha(optimizerBytesAfter),
                randomAfter.RandomStateStep, randomAfter.Entries.Count, Sha256Text(randomAfterJson),
                referenceHashAfter, after, armWatch.Elapsed.TotalMilliseconds,
                session.RequestNamespace, session.ContentSha256);
            Say($"плечо {arm}: наибольший сдвиг веса {delta.MaxAbsolute:E3}, сдвинувшихся массивов {delta.ChangedNames.Count} из {trainableCount}; счётчик шага оптимизатора {optimizerStateAfterRestore.Step} -> {optimizerStateAfter.Step}");
        }

        // ── 14. The comparison of the arms: exactly what the oracle of the passport named ──
        var comparisons = new List<object>(); // The line-by-line comparison of the quantities.
        var differingNames = new List<string>(); // Which exact quantities diverged.
        void Compare(string name, string left, string right) // The comparison of two text quantities.
        {
            var same = string.Equals(left, right, StringComparison.Ordinal); // Whether they matched.
            if (!same) differingNames.Add(name); // The divergence gets into the list.
            comparisons.Add(new { quantity = name, arm_a = left, arm_b = right, identical = same }); // The line of the comparison.
        }

        var stepA = armResults["A"].LastStep; // The typed readings of arm A's only update.
        var stepB = armResults["B"].LastStep; // The typed readings of arm B's only update.
        static string SignalKey(P0601StepMetrics step) => JsonSerializer.Serialize(step.Pairs
            .Select(p => new { p.ActiveSlots, signal = p.VectorSignalValue.ToString("R", CultureInfo.InvariantCulture), scaled = p.ScaledWeight.ToString("R", CultureInfo.InvariantCulture) }).ToArray());
        static string UpstreamKey(P0601StepMetrics step) => JsonSerializer.Serialize(step.Pairs
            .Select(p => new { chosen = p.UpstreamChosen.ToString("R", CultureInfo.InvariantCulture), rejected = p.UpstreamRejected.ToString("R", CultureInfo.InvariantCulture) }).ToArray());
        static string StepKey(P0601StepMetrics step) => JsonSerializer.Serialize(new
        {
            loss = step.Loss.ToString("R", CultureInfo.InvariantCulture),
            margin = step.RewardMargin.ToString("R", CultureInfo.InvariantCulture),
            chosen = step.ChosenReward.ToString("R", CultureInfo.InvariantCulture),
            rejected = step.RejectedReward.ToString("R", CultureInfo.InvariantCulture)
        });
        Compare("множитель обучающего вектора и сила вклада пар", SignalKey(stepA), SignalKey(stepB));
        Compare("множители сверху, ушедшие в обратный проход", UpstreamKey(stepA), UpstreamKey(stepB));
        Compare("потеря, запас и вознаграждения на обновлении", StepKey(stepA), StepKey(stepB));
        Compare("отпечаток всех чисел модели после обучения", armResults["A"].WeightsSha256After, armResults["B"].WeightsSha256After);
        Compare("отпечатки именованных весов после обучения",
            JsonSerializer.Serialize(armResults["A"].Delta.PerName), JsonSerializer.Serialize(armResults["B"].Delta.PerName));
        Compare("счётчик шага оптимизатора после обучения",
            armResults["A"].OptimizerStepAfter.ToString(CultureInfo.InvariantCulture),
            armResults["B"].OptimizerStepAfter.ToString(CultureInfo.InvariantCulture));
        Compare("отпечаток моментов оптимизатора после обучения", armResults["A"].OptimizerBytesSha256After, armResults["B"].OptimizerBytesSha256After);
        Compare("отпечаток состояния генератора случайных чисел", armResults["A"].RandomStateSha256, armResults["B"].RandomStateSha256);
        Compare("считывание панели после обучения",
            JsonSerializer.Serialize(armResults["A"].After.Select(PanelKey).ToArray()),
            JsonSerializer.Serialize(armResults["B"].After.Select(PanelKey).ToArray()));

        var armsIdentical = differingNames.Count == 0; // Whether the arms matched in all the named quantities.
        Say(armsIdentical
            ? "плечи совпали по всем величинам оракула: множитель, градиент, веса, моменты, генератор и считывание"
            : "плечи РАЗОШЛИСЬ по величинам: " + string.Join("; ", differingNames));

        // ── 15. Three DIFFERENT shares that must not be mixed (trap 2) ──────────────
        Shares ComputeShares(List<PanelRow> rows, List<PanelRow> start)
        {
            var improvedNeutral = 0; // Pairs with a positive margin relative to the reference.
            var preferred = 0; // Pairs where the preferred answer is more probable than the rejected one.
            var details = new List<object>(PairsPerUpdate); // The per-row numbers.
            foreach (var row in trainRows)
            {
                var now = rows.Single(x => x.Prompt == row.Prompt); // The current reading of the panel.
                var was = start.Single(x => x.Prompt == row.Prompt); // The reading at the start: it is also the reading of the reference.
                var chosenNow = row.Chosen == "+" ? now.LogProbabilityPlus : now.LogProbabilityMinus; // The score of the preferred answer now.
                var rejectedNow = row.Rejected == "+" ? now.LogProbabilityPlus : now.LogProbabilityMinus; // The score of the rejected answer now.
                var chosenRef = row.Chosen == "+" ? was.LogProbabilityPlus : was.LogProbabilityMinus; // The same in the reference.
                var rejectedRef = row.Rejected == "+" ? was.LogProbabilityPlus : was.LogProbabilityMinus; // The same in the reference.
                var margin = Beta * ((chosenNow - rejectedNow) - (chosenRef - rejectedRef)); // The reward margin relative to the reference.
                if (margin > 0d) improvedNeutral++; // The improvement relative to the reference.
                if (chosenNow > rejectedNow) preferred++; // The preferred answer is more probable than the rejected one.
                details.Add(new
                {
                    pair_id = row.Id, // The name of the pair.
                    prompt = row.Prompt, // The prompt of the pair.
                    chosen = row.Chosen, // The preferred answer.
                    rejected = row.Rejected, // The rejected answer.
                    log_p_chosen = chosenNow, // The score of the preferred answer.
                    log_p_rejected = rejectedNow, // The score of the rejected answer.
                    reference_log_p_chosen = chosenRef, // The same in the reference.
                    reference_log_p_rejected = rejectedRef, // The same in the reference.
                    reward_margin_versus_reference = margin, // The margin relative to the reference.
                    improved_versus_reference = margin > 0d, // Whether the pair entered the first share.
                    chosen_more_likely_than_rejected = chosenNow > rejectedNow // Whether the pair entered the second share.
                });
            }
            var correct = rows.Count(x => x.Correct); // How many panel rows the model answers correctly.
            var examCorrect = rows.Count(x => x.Kind == "экзамен" && x.Correct); // How many right exam rows.
            var retentionCorrect = rows.Count(x => x.Kind == "обучение и удержание" && x.Correct); // How many right retention rows.
            return new Shares(improvedNeutral / (double)PairsPerUpdate, preferred / (double)PairsPerUpdate,
                correct / (double)rows.Count, correct, rows.Count, examCorrect, retentionCorrect, details);
        }

        var sharesBeforeA = ComputeShares(beforeA, beforeA); // The shares of arm A at the start.
        var sharesBeforeB = ComputeShares(beforeB, beforeB); // The shares of arm B at the start.
        var sharesAfterA = ComputeShares(armResults["A"].After, beforeA); // The shares of arm A at the end.
        var sharesAfterB = ComputeShares(armResults["B"].After, beforeB); // The shares of arm B at the end.

        // ── 16. The summary of the readings ─────────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the whole run.
        process.Refresh(); // The process values are refreshed before the memory peak is read.
        var peakBytes = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            shared = new
            {
                pairs = trainRows.Select(row => new { row.Id, row.Prompt, row.Chosen, row.Rejected }).ToArray(), // The same pairs of both arms.
                learning_rate = DpoLearningRate, // The learning rate.
                beta = Beta, // The coefficient of the reward margin.
                updates_per_arm = UpdatesPerArm, // The number of updates per arm.
                pairs_per_update = PairsPerUpdate, // The number of pairs in an update.
                native_materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                native_vector_reader = "11.DPO/DpoTrainer.cs::VectorSignal (строки 1240..1247)", // Who reads the training vector.
                native_step_origin = "11.DPO/DpoTrainer.cs::StepVectorCore (строки 886..1023)", // Where the order of the step is copied from.
                experimental_step = "experiments-v2/RP01-MICRO/P0601/src/P0601PreferenceStep.cs", // Where the narrow copy of the step lives.
                experimental_factor = "experiments-v2/RP01-MICRO/P0601/src/B/P0601TeachingVectorFactor.cs", // Where the factor lives.
                audit_salt_sha256 = Sha(auditSalt), // One and the same salt of the admission journal in both arms.
                one_factor_proof = factorProof // The proof of the only difference.
            },
            arm_a = ArmJson(armResults["A"]), // Arm A.
            arm_b = ArmJson(armResults["B"]), // Arm B.
            between_arms = new
            {
                rule = "сравниваются ровно те величины, которые назвал оракул паспорта", // The rule of the comparison.
                comparisons, // The line-by-line comparison.
                differing_quantities = differingNames, // What exactly diverged.
                all_identical = armsIdentical // Whether the arms matched fully.
            },
            control // The harness control.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            arm_a = AfterJson(armResults["A"], policyA), // The final state of arm A.
            arm_b = AfterJson(armResults["B"], policyB), // The final state of arm B.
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
            && _scoringForwards == PlannedScoringForwards // The conditional scoring passes matched.
            && _controlForwards == PlannedControlForwards; // The control passes matched the declared ones.

        var learnedA = armResults["A"].Delta.MaxAbsolute > 0d; // Whether the weights of arm A shifted.
        var learnedB = armResults["B"].Delta.MaxAbsolute > 0d; // Whether the weights of arm B shifted.
        var bothLearned = learnedA && learnedB; // Both arms must really learn.
        var optimizerAdvanced = armResults["A"].OptimizerStepAfter == CardOptimizerStep + UpdatesPerArm
            && armResults["B"].OptimizerStepAfter == CardOptimizerStep + UpdatesPerArm; // The step counter advanced by exactly the number of updates.
        var validity = bothLearned && optimizerAdvanced ? "VALID_FOR_NAMED_UNIT" : "INVALID_NO_TRAINING"; // The fitness of the training comparison.

        // The pre-registered rule of the verdict. It is written BEFORE the run and is not rewritten.
        var hypothesis = !bothLearned
            ? "OPEN" // Without real training the hypothesis stays open.
            : armsIdentical
                ? "SUPPORTED_FOR_NAMED_METRIC" // All the named quantities matched: the path reads only the density.
                : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // At least one quantity diverged.

        var metrics = new
        {
            experiment = "P06-PRIMARY-01", // The name of the experiment.
            factor = "материализованные значения обучающего вектора пары: [-1, +1] против [+1, -1] при одной плотности 2 из 2", // The only factor.
            domain = "знак результата целочисленной разности в C#", // The domain topic of the training.
            admission_namespace = armResults["A"].RequestNamespace, // The name of the product's admission door; this is not the domain topic.
            designed_source_snapshot = DesignSourceSnapshot, // The source snapshot named by the passport.
            actual_head = actualHead, // The actual branch tip at the moment of the run.
            source_identity = sourceIdentity, // The actual fingerprints of the sources used.
            factor_detail = factorDescription, // The exact description of the difference between the arms.
            hypothesis_text = "нынешний путь обучения читает только ПЛОТНОСТЬ обучающего вектора и нечувствителен к перестановке его знаков", // What exactly was checked.
            preregistered_decision_rule = "если при настоящем обучении обоих плеч совпали множитель вектора, множители сверху, потеря/запас, отпечаток весов, отпечатки именованных весов, счётчик и моменты оптимизатора, состояние генератора и считывание панели — SUPPORTED_FOR_NAMED_METRIC; если разошлась хотя бы одна величина — NOT_SUPPORTED_IN_VALID_COMPARISON; без обучения — OPEN", // The rule is written before the run.
            native_path = new
            {
                materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                vector_materialization = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs::LogicalDpoTrainingUnit.PrepareExecution (строки 1805..1839)", // Where the values of the vector get into the batch.
                vector_reader = "11.DPO/DpoTrainer.cs::VectorSignal (строки 1240..1247)", // Who reads the vector during the training.
                step_origin = "11.DPO/DpoTrainer.cs::StepVectorCore (строки 886..1023)", // Where the order of the step is copied from.
                reduction_origin = "11.DPO/DpoTrainer.cs::ComputeTargetLogProbs (1116..1149) и BackwardLogProbs (1152..1201)", // Where the score of the answer is copied from.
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
                optimizer_step_after_training_arm_a = armResults["A"].OptimizerStepAfter, // The counter after the training in arm A.
                optimizer_step_after_training_arm_b = armResults["B"].OptimizerStepAfter, // The same in arm B.
                random_state_step = randomSnapshot.RandomStateStep, // The step number of the generator snapshot.
                arms_start_identical = true, // Both arms started from one state.
                acquired_before_training = new[] { "T1" }, // What is proven as acquired by the saved start.
                acquired_note = "сохранённый старт доказал приобретённым только T1; T2 и обобщение им не доказаны" // The honest boundary.
            },
            card_versus_implementation = new
            {
                weight_decay_note = "паспорт называет затухание весов 0 и обрезку нормы градиента 1; нативный тренер предпочтения жёстко задаёт затухание 0.01 и обрезки нормы не делает, и узкая копия шага сохраняет именно нативное поведение", // The first divergence.
                weight_decay_actual = DpoTrainer.DefaultWeightDecay, // The actual weight decay.
                weight_decay_card = 0f, // What the passport named.
                grad_clip_actual = "нет", // There is no gradient norm clipping in this path.
                grad_clip_card = 1f, // What the passport named.
                beta_actual = Beta, // The margin coefficient matched the passport.
                learning_rate_actual = DpoLearningRate, // The learning rate matched the passport.
                adamw_actual = "beta1 0.9, beta2 0.95, eps 1e-8", // The other values matched the passport.
                budget_note = "паспорт назначает «один StepVector batch 2 на плечо: 2 обновления / 4 предъявления пар; обучающих прямых проходов ≤16, обратных ≤8». Это ровно ОДНО обновление на плечо и два на оба, поэтому счётчик шага оптимизатора идёт 400 -> 401 в каждом плече. Формулировка «400 -> 402 при 2 обновлениях на плечо» из сопроводительного наряда противоречит бюджету паспорта: два обновления на плечо дали бы 8 предъявлений пар и 32 прямых прохода обучения, то есть вдвое выше предела. Доза не повышалась; исполнено по паспорту", // The second divergence, named directly.
                step_copy_note = "проверяемый путь живёт в закрытых методах продукта, поэтому ОБА плеча проходят одну узкую экспериментальную копию шага, а не продуктовый DpoTrainer; формулы копии сверены с продуктовой публичной оценкой", // The third divergence.
                not_reproduced_from_native_step = new[]
                {
                    "публикация контрольной точки средствами продуктового обучателя: опыт сохраняет веса сам", // What the copy does not do.
                    "откат шага при ошибке публикации: к проверяемому фактору не относится", // And this too.
                    "память ответов эталона: в продукте она выключена без получателя, в копии её нет вовсе" // And this.
                },
                effect_on_comparison = "все перечисленные отличия одинаковы в обоих плечах, поэтому единственный фактор сохранён; продуктовый код не менялся" // Why this does not break the comparison.
            },
            budget_planned = new
            {
                step_calls = PlannedOptimizerCalls, // The assigned number of updates.
                optimizer_applications = PlannedOptimizerCalls, // The assigned number of optimizer applications.
                pair_presentations = PlannedPairPresentations, // The assigned number of pair presentations.
                training_forwards_max = PlannedTrainingForwards, // The limit of the training forward passes.
                training_backwards_max = PlannedTrainingBackwards, // The limit of the training backward passes.
                generations = PlannedGenerations, // The assigned number of generations.
                scoring_forwards = PlannedScoringForwards, // The assigned number of conditional scoring passes.
                control_forwards_declared = PlannedControlForwards // The passes of the harness control, declared separately.
            },
            budget_actual = new
            {
                step_calls = _stepCalls, // The actual number of updates.
                optimizer_applications = _optimizerApplications, // The actual number of optimizer applications.
                pair_presentations = _pairPresentations, // The actual number of pair presentations.
                training_forwards = _trainingForwards, // The actual number of training forward passes.
                training_backwards = _trainingBackwards, // The actual number of training backward passes.
                generations = _generations, // The actual number of generations.
                scoring_forwards = _scoringForwards, // The actual number of conditional scoring passes.
                control_forwards = _controlForwards, // The actual number of the harness control passes.
                model_forwards_total = _modelForwards, // The actual number of the model's forward passes in all.
                training_token_presentations = _trainingTokenPresentations, // How many tokens are presented to the training.
                panel_token_presentations = _panelTokenPresentations, // How many tokens are presented to the panel.
                counter_source = "прямые и обратные проходы обучения считает сам шаг обучения и возвращает в своих показаниях; проходы порождения берутся из квитанции порождателя", // Where the counters come from.
                beyond_passport_operations = "сверх назначенного паспортом бюджета выполнены только три прямых прохода контроля оснастки; они перечислены отдельной строкой и не входят в учебный бюджет", // An honest listing.
                matches_plan = budgetMatches // Whether the fact matched the plan.
            },
            panel = new
            {
                rows = panel.Select(row => new { row.Id, row.Prompt, gold = row.Gold, kind = row.Kind }).ToArray(), // The composition of the panel.
                gold_source = "буквальный знак обычной целочисленной разности, посчитанный независимо от модели и не переданный в порождение", // Where the reference is taken from.
                candidates = Candidates, // Which answers are scored on each prompt.
                generation = new { max_new_tokens = GenerationMaxNewTokens, temperature = 0f, top_k = 0, top_p = 1f, verified_eos = (int?)null, seed = GenerationSeed, trim_rule = "отсекаются только конечные пробелы" }, // The generation settings.
                scoring = new { forwards_per_row = 1, note = "строка выхода, предсказывающая знак ответа, зависит только от запроса, поэтому один условный проход даёт сразу logP(+) и logP(-); это отдельно проверено контролем 3" } // How both quantities are computed.
            },
            distinct_shares = new
            {
                why = "эти величины нельзя называть одним словом «точность»: они отвечают на разные вопросы", // Trap 2.
                definitions = new
                {
                    correct_answer_share = "доля строк панели, где порождённый моделью знак совпал с независимым эталоном", // The first quantity.
                    improvement_versus_reference_share = "доля учебных пар, где запас относительно ЭТАЛОННОЙ модели положителен; на старте он равен нулю по определению. Единицы нейтральны: свёртка оценки у обоих плеч одна и та же", // The second quantity.
                    chosen_over_rejected_share = "доля учебных пар, где предпочитаемый ответ действительно вероятнее отвергаемого, без всякого эталона" // The third quantity.
                },
                arm_a = new { before = SharesJson(sharesBeforeA), after = SharesJson(sharesAfterA) }, // Arm A before and after.
                arm_b = new { before = SharesJson(sharesBeforeB), after = SharesJson(sharesAfterB) } // Arm B before and after.
            },
            metric_phase_warning = new
            {
                rule = "каждое число привязано к явно названному состоянию", // Trap 1.
                step_records_describe = "состояние ДО применения оптимизатора того же обновления", // What they describe.
                final_state_measured_separately = true, // The final readings are taken separately.
                final_state_source = "отдельное снятие панели на сохранённых весах каждого плеча: 4 порождения и 4 условных прохода оценки" // How exactly.
            },
            between_arms = new
            {
                comparisons, // The line-by-line comparison of the oracle's quantities.
                differing_quantities = differingNames, // What exactly diverged.
                all_identical = armsIdentical, // Whether the arms matched fully.
                meaning = armsIdentical
                    ? "перестановка знаков обучающего вектора при той же плотности не изменила НИ ОДНОЙ измеренной величины: нынешний путь читает только плотность" // The meaning of a match.
                    : "перестановка знаков изменила перечисленные величины; различие локализовано и само по себе не является семантическим обучением" // The meaning of a divergence.
            },
            arm_a = ArmSummary(armResults["A"], beforeA, sharesBeforeA, sharesAfterA), // The summary of arm A.
            arm_b = ArmSummary(armResults["B"], beforeB, sharesBeforeB, sharesAfterB), // The summary of arm B.
            oracle = new
            {
                rule = "настоящий сдвиг именованных весов и продвинутый счётчик оптимизатора в обоих плечах, пройденный контроль оснастки и сравнение плеч по названным величинам", // The oracle of usefulness.
                arm_a_named_weight_shift = armResults["A"].Delta.MaxAbsolute, // The weight shift of arm A.
                arm_b_named_weight_shift = armResults["B"].Delta.MaxAbsolute, // The weight shift of arm B.
                both_arms_actually_trained = bothLearned, // Whether both arms really learned.
                optimizer_step_advanced_in_both_arms = optimizerAdvanced, // Whether the step counter advanced.
                arms_ended_in_identical_states = armsIdentical, // Whether the arms matched.
                control_passed = signalsEqual && derivativeAllPassed && nativeOraclePassed && causalityPassed // Whether the control is passed in full.
            },
            control, // The harness control.
            cost = new
            {
                wall_ms_total = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_ms_total = cpuMs, // The processor time of the run.
                peak_working_set_bytes = peakBytes, // The working set peak of the process.
                wall_ms_arm_a_training = armResults["A"].TrainingWallMs, // The training time of arm A.
                wall_ms_arm_b_training = armResults["B"].TrainingWallMs, // The training time of arm B.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The assigned time limit of the run.
                runtime_within_deadline = Watch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds, // Whether the run fitted into the limit.
                note = "время и память — наблюдения одного прогона на занятой машине; причинность по ним не устанавливается" // An honest reservation.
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
                "опыт измерил чтение обучающего вектора ровно на одном нативном пути DPO (StepVector -> VectorSignal -> AdamW); другие читатели вектора не проверялись", // The boundary of the coverage.
                "одно обновление на плечо — предельно короткое обучение; устойчивость и поведение на большем числе обновлений не установлены", // The boundary of the dose.
                "проверены два вектора длины 2 с плотностью 2 из 2; другие длины, другие плотности и другие величины ячеек не проверялись", // The boundary of the set of vectors.
                "совпадение плеч говорит о нечувствительности к знакам, но не доказывает, что сигнал вектора вообще бесполезен или что оптимизатор сломан", // The boundary of the conclusion.
                "обобщение на другие предметные области, другие модели и другие длины ответов не проверялось", // The boundary of the domain.
                "плечи проходят узкую копию шага, а не продуктовый DpoTrainer; формулы сверены с продуктовой публичной оценкой, но это не прогон самого продуктового обучателя" // The boundary of the method.
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The machine metrics as a separate file.

        Say($"A: верных {beforeA.Count(r => r.Correct)} -> {armResults["A"].After.Count(r => r.Correct)}; B: верных {beforeB.Count(r => r.Correct)} -> {armResults["B"].After.Count(r => r.Correct)}");
        Say($"бюджет: обновлений {_stepCalls}/{PlannedOptimizerCalls}, пар {_pairPresentations}/{PlannedPairPresentations}, прямых проходов обучения {_trainingForwards}/{PlannedTrainingForwards}, обратных {_trainingBackwards}/{PlannedTrainingBackwards}, порождений {_generations}/{PlannedGenerations}, проходов оценки {_scoringForwards}/{PlannedScoringForwards}, проходов контроля {_controlForwards}/{PlannedControlForwards}");

        if (!budgetMatches) throw new InvalidOperationException( // A divergence of plan and fact is a refusal directly by the passport.
            $"P0601_BUDGET_MISMATCH:steps{_stepCalls}/pairs{_pairPresentations}/fwd{_trainingForwards}/bwd{_trainingBackwards}/gen{_generations}/score{_scoringForwards}/ctrl{_controlForwards}");

        WriteStatus(bothLearned && optimizerAdvanced ? "TERMINAL_OK" : "TERMINAL_INVALID_NO_TRAINING", validity, hypothesis, null,
            bothLearned && optimizerAdvanced
                ? "оба плеча выполнили по одному настоящему обновлению предпочтения с продвижением счётчика оптимизатора; панель снята четыре раза; контроль оснастки пройден"
                : "хотя бы одно плечо не сдвинуло ни одного веса или не продвинуло счётчик оптимизатора: учебное сравнение негодно",
            metrics);
        Say($"готово за {Watch.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)} с; гипотеза: {hypothesis}");
        return bothLearned && optimizerAdvanced ? 0 : 5; // An unfit comparison does not hide behind a zero exit code.
    }

    /// <summary>The key of a panel row for comparing the arms: the answer and both scores.</summary>
    private static object PanelKey(PanelRow row) => new
    {
        row.Id, // The name of the panel row.
        produced = row.ProducedTrimmed, // What the model output.
        log_plus = row.LogProbabilityPlus, // The score of the answer "+".
        log_minus = row.LogProbabilityMinus // The score of the answer "-".
    };

    /// <summary>The equality of quantities within the passport's tolerance: absolute or relative.</summary>
    private static bool WithinTolerance(double left, double right)
    {
        var difference = Math.Abs(left - right); // The absolute difference.
        if (difference <= EqualityToleranceAbsolute) return true; // The absolute tolerance is sufficient.
        var scale = Math.Max(Math.Abs(left), Math.Abs(right)); // The quantity relative to which the share is computed.
        return scale >= ToleranceFloor && difference / scale <= EqualityToleranceRelative; // The relative tolerance.
    }

    /// <summary>The independent reference for prompts of the form "C# result sign: A-B =".</summary>
    private static string[] GoldFor(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this domain.
        const string tail = " ="; // The unchanging tail of the prompt of this domain.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P0601_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var difference = Difference(prompt[head.Length..^tail.Length]); // An ordinary integer difference.
        return difference > 0 ? ["+"] : difference < 0 ? ["-"] : ["0"]; // The donor recorded the sign as a single character.
    }

    /// <summary>An ordinary integer difference from the body of a prompt of the form "9-4".</summary>
    private static int Difference(string body)
    {
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0601_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        return left - right; // An ordinary integer difference.
    }

    /// <summary>The machine form of the shares of one panel capture.</summary>
    private static object SharesJson(Shares shares) => new
    {
        improvement_versus_reference_share = shares.ImprovementVersusReference, // The first quantity.
        chosen_over_rejected_share = shares.ChosenOverRejected, // The second quantity.
        correct_answer_share = shares.CorrectAnswerShare, // The third quantity.
        correct_answers = shares.CorrectCount, // How many right answers.
        panel_rows = shares.PanelRowCount, // Out of how many panel rows.
        exam_correct = shares.ExamCorrect, // How many right exam rows.
        retention_correct = shares.RetentionCorrect, // How many right retention rows.
        pairs = shares.Details // The per-row numbers.
    };

    /// <summary>The machine form of one arm for the arms file.</summary>
    private static object ArmJson(ArmOutcome arm) => new
    {
        teaching_vector = arm.TeachingVector, // The materialised values of this arm's training vector.
        design = arm.Design, // What exactly this arm does.
        objective_version = arm.ObjectiveVersion, // The name of the experimental objective.
        admission_namespace = arm.RequestNamespace, // The name of the product's admission door.
        admission_content_sha256 = arm.ContentSha256, // The fingerprint of the content to which the lease is bound.
        optimizer_restored_from_bundle = arm.OptimizerRestored, // Whether the moments of the set were restored.
        optimizer_step_before_restore = arm.OptimizerStepBeforeRestore, // The step counter before the restoration.
        optimizer_step_after_restore = arm.OptimizerStepAfterRestore, // The step counter after the restoration.
        optimizer_step_after_training = arm.OptimizerStepAfter, // The step counter after the training.
        optimizer_moment_entries_after = arm.OptimizerEntriesAfter, // How many arrays received moments.
        optimizer_state_sha256_after = arm.OptimizerBytesSha256After, // The fingerprint of the moments after the training.
        random_state_step_after = arm.RandomStateStep, // The step number of the generator after the training.
        random_state_entries_after = arm.RandomStateEntries, // How many adapters the snapshot describes.
        random_state_sha256_after = arm.RandomStateSha256, // The fingerprint of the generator snapshot.
        weights_sha256_after = arm.WeightsSha256After, // The fingerprint of the numbers after the training.
        max_absolute_weight_delta = arm.Delta.MaxAbsolute, // The largest absolute shift of a weight.
        max_relative_weight_delta = arm.Delta.MaxRelative, // The largest relative shift of a weight.
        changed_named_weights = arm.Delta.ChangedNames, // Which named weights shifted.
        named_weight_deltas = arm.Delta.PerName, // The shift for each named weight.
        reference_sha256_after = arm.ReferenceSha256After, // The reference after the training.
        training_wall_ms = arm.TrainingWallMs, // The training time of this arm.
        checkpoints = arm.Checkpoints, // The saved checkpoints of the weights and the optimizer.
        step_records = arm.StepRecords // The readings of the update with a binding to the state.
    };

    /// <summary>The machine form of the final state of one arm.</summary>
    private static object AfterJson(ArmOutcome arm, LlmModel policy) => new
    {
        stage = "ARM-" + arm.Arm + "-AFTER-TRAINING", // The designation of the final state.
        teaching_vector = arm.TeachingVector, // Which vector this arm received.
        weights_sha256 = arm.WeightsSha256After, // The fingerprint of the numbers after the training.
        named_weight_digests = CopyNamed(policy).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
        optimizer = new { step = arm.OptimizerStepAfter, moment_entries = arm.OptimizerEntriesAfter, state_sha256 = arm.OptimizerBytesSha256After }, // The optimizer state.
        random_state = new { random_state_step = arm.RandomStateStep, entries = arm.RandomStateEntries, sha256 = arm.RandomStateSha256 }, // The generator state.
        checkpoints = arm.Checkpoints, // The saved checkpoints.
        rows = arm.After // The final panel capture.
    };

    /// <summary>The summary of one arm: what was on the panel before and what it became after.</summary>
    private static object ArmSummary(ArmOutcome arm, List<PanelRow> before, Shares sharesBefore, Shares sharesAfter) => new
    {
        teaching_vector = arm.TeachingVector, // Which vector this arm received.
        design = arm.Design, // What this arm does.
        correct_before = before.Count(r => r.Correct), // Right rows before.
        correct_after = arm.After.Count(r => r.Correct), // Right rows after.
        exam_correct_before = sharesBefore.ExamCorrect, // Right exam rows before.
        exam_correct_after = sharesAfter.ExamCorrect, // Right exam rows after.
        retention_correct_before = sharesBefore.RetentionCorrect, // Right retention rows before.
        retention_correct_after = sharesAfter.RetentionCorrect, // Right retention rows after.
        chosen_over_rejected_share_before = sharesBefore.ChosenOverRejected, // The share "the preferred one is more probable" before.
        chosen_over_rejected_share_after = sharesAfter.ChosenOverRejected, // The same after.
        improvement_versus_reference_share_after = sharesAfter.ImprovementVersusReference, // The share of improvement relative to the reference.
        named_weight_shift_max_absolute = arm.Delta.MaxAbsolute, // The largest shift of the named weights.
        named_weight_shift_max_relative = arm.Delta.MaxRelative, // The largest relative shift.
        rows = arm.After.Select(row => new
        {
            row.Id, // The name of the panel row.
            row.Kind, // Training and retention, or exam.
            gold = row.Gold, // The permissible answers computed independently.
            produced_before = before.First(x => x.Id == row.Id).ProducedTrimmed, // What the model output before.
            produced_after = row.ProducedTrimmed, // What the model outputs after.
            correct_before = before.First(x => x.Id == row.Id).Correct, // Whether the answer was right before.
            correct_after = row.Correct, // Whether the answer is right after.
            log_p_plus_before = before.First(x => x.Id == row.Id).LogProbabilityPlus, // The score of "+" before.
            log_p_plus_after = row.LogProbabilityPlus, // The score of "+" after.
            log_p_minus_before = before.First(x => x.Id == row.Id).LogProbabilityMinus, // The score of "-" before.
            log_p_minus_after = row.LogProbabilityMinus, // The score of "-" after.
            gold_margin_before = before.First(x => x.Id == row.Id).LogProbabilityGold - before.First(x => x.Id == row.Id).LogProbabilityOther, // The margin of the right token before.
            gold_margin_after = row.LogProbabilityGold - row.LogProbabilityOther // The margin of the right token after.
        }).ToArray()
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P06-PRIMARY-01", // The name of the experiment.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            hypothesis_text = "нынешний путь обучения читает только ПЛОТНОСТЬ обучающего вектора и нечувствителен к перестановке его знаков", // What was checked.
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
                scoring_forwards = PlannedScoringForwards, // The plan for the conditional scoring passes.
                control_forwards_declared = PlannedControlForwards // The declared control passes.
            },
            budget_actual = new
            {
                step_calls = _stepCalls, // The fact for the updates.
                optimizer_applications = _optimizerApplications, // The fact for the optimizer applications.
                pair_presentations = _pairPresentations, // The fact for the pair presentations.
                training_forwards = _trainingForwards, // The fact for the training forward passes.
                training_backwards = _trainingBackwards, // The fact for the training backward passes.
                generations = _generations, // The fact for the generations.
                scoring_forwards = _scoringForwards, // The fact for the conditional scoring passes.
                control_forwards = _controlForwards, // The fact for the control passes.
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
            if (after[index].Key != name) throw new InvalidOperationException("P0601_NAMED_ORDER_DIFFERS:" + name); // The order of the names must match.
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

    /// <summary>The equality of two panel captures by the answers and both scores.</summary>
    private static bool PanelsEqual(List<PanelRow> left, List<PanelRow> right)
        => left.Count == right.Count && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.ProducedTrimmed == pair.Second.ProducedTrimmed &&
            pair.First.LogProbabilityPlus.Equals(pair.Second.LogProbabilityPlus) &&
            pair.First.LogProbabilityMinus.Equals(pair.Second.LogProbabilityMinus));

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

    /// <summary>One row of a panel capture: what was asked, what was received and how confidently.</summary>
    private sealed record PanelRow(string Id, string Prompt, string[] Gold, string Kind,
        string ProducedRaw, string ProducedTrimmed, bool Correct, string StopReason,
        int GeneratedTokenCount, float LogProbabilityPlus, float LogProbabilityMinus,
        float LogProbabilityGold, float LogProbabilityOther, bool GoldMoreLikely);

    /// <summary>The reading of the shift of the named weights between two snapshots.</summary>
    private sealed record NamedDeltaResult(double MaxAbsolute, double MaxRelative,
        IReadOnlyList<string> ChangedNames, IReadOnlyDictionary<string, object> PerName);

    /// <summary>Three different shares of one panel capture: they must not be mixed.</summary>
    private sealed record Shares(double ImprovementVersusReference, double ChosenOverRejected,
        double CorrectAnswerShare, int CorrectCount, int PanelRowCount, int ExamCorrect, int RetentionCorrect,
        IReadOnlyList<object> Details);

    /// <summary>The full outcome of one arm.</summary>
    private sealed record ArmOutcome(string Arm, string TeachingVector, string Design, string ObjectiveVersion,
        List<object> StepRecords, P0601StepMetrics LastStep,
        List<object> Checkpoints, NamedDeltaResult Delta, string WeightsSha256After,
        bool OptimizerRestored, int OptimizerStepBeforeRestore, int OptimizerStepAfterRestore,
        int OptimizerStepAfter, int OptimizerEntriesAfter, string OptimizerBytesSha256After,
        int RandomStateStep, int RandomStateEntries, string RandomStateSha256,
        string ReferenceSha256After, List<PanelRow> After, double TrainingWallMs,
        string RequestNamespace, string ContentSha256);
}
