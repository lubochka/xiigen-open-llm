// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P04-PRIMARY-01: does the plausibility of the rejected answer matter.
//
// One factor: what the REJECTED answer in the preference pair will be.
//   Arm A is the rejected "x": an extraneous character, an obviously irrelevant mistake.
//   Arm B is the rejected opposite sign: a close, plausible mistake.
// The same are: the prompts, the preferred answers, the starting weights, the moments and the counter
// of the optimizer, the random number generator, the reference model, the number of updates,
// the order of the pairs, the training vector and the whole readout panel.
//
// The native path is reproduced in full and without a substitution:
//   18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs -> the exact pairs,
//   11.DPO/DpoTrainer.cs::StepVector -> the real weight updates.
//
// Two traps of audit 76 of 27.10.2026 that are closed explicitly here:
//   1) the reward margin and the "accuracy" in StepMetrics are computed BEFORE the optimizer
//      is applied (11.DPO/DpoTrainer.cs, lines ~971-993 against ~1000-1021),
//      so each number is bound to an explicitly named state, and the final
//      readings are taken separately on the published weights;
//   2) the field Accuracy is the share of pairs with a positive margin RELATIVE TO
//      THE REFERENCE model and not the share of right answers and not "the good one is more probable
//      than the bad one"; here three different quantities are kept apart under different names.
//
// The product code, the product tests and the former results are not changed.

using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // Needed for the UTF-8 encoding without a byte order mark.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The materialiser of exact preference pairs is taken from here.
using ContinuousLearning; // The bridge to the product door of the training permit is taken from here.
using DPO; // The real preference trainer and the observation of its phases are taken from here.
using DPO.Models; // The author kind of a pair's side and the ready batch of a pair are taken from here.
using Inference; // The product's own text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape for the scoring pass are taken from here.
using TensorCore.Init; // The deterministic seed of the base's initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop.Optimizers; // The portable state of the AdamW optimizer lives here.
using TransformerModel; // The model and the snapshot of its random number generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0401Experiment;

/// <summary>The host of experiment P04-PRIMARY-01: two arms, one panel, one distinguishing token.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0401"; // The root of the isolated host of the experiment.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common saved starting point.

    // ── The fingerprints of the inputs pinned by the passport and the set's inventory ──
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The S0 weights straight from the passport.
    private const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0"; // The saved S0 moments and step counter.
    private const string RandomSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc"; // The S0 random number generator snapshot.
    private const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a"; // The vocabulary declaration.
    private const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514"; // The bytes of the donor's training rows.
    private const string DataMaterialSha256 = "0f20c602f16eb23e2ec3c5171068b04adf5178402ef951c5f34b8693f24d6f56"; // The description of the donor's material.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.
    private const int GenerationSeed = 62001; // The seed of the text generator on the readout panel.

    // ── The native sources that this experiment reproduces ───────────────────────────
    private const string NativeMaterializerPath = Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"; // The assigned pair materialiser.
    private const string NativePreparationPath = Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs"; // PrepareExecution and the assembling of the batch live there.
    private const string NativeTrainerPath = Root + "/11.DPO/DpoTrainer.cs"; // The assigned preference trainer.
    private const string NativeMaterialPath = Root + "/11.DPO/Models/DpoExactPairMaterial.cs"; // The check for matching sides after the encoding lives there.
    private const string BridgePath = HostRoot + "/src/P0401AdmissionBridge.cs"; // The only added file of the experiment.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const float DpoLearningRate = 1e-5f; // The preference training rate from the passport.
    private const float Beta = 0.1f; // The coefficient of the reward margin; the same value is hard-coded in the native trainer.
    private const int UpdatesPerArm = 4; // Four StepVector calls per arm.
    private const int PairsPerUpdate = 2; // Two pairs in each call.
    private const int PlannedOptimizerCalls = 2 * UpdatesPerArm; // Eight updates for both arms.
    private const int PlannedPairPresentations = 2 * UpdatesPerArm * PairsPerUpdate; // Sixteen pair presentations.
    private const int PlannedTrainingForwards = 64; // The limit of the training forward passes from the passport.
    private const int PlannedTrainingBackwards = 32; // The limit of the training backward passes from the passport.
    private const int PlannedGenerations = 16; // Four panel captures of four generations each.
    private const int PlannedScoringForwards = 16; // Four panel captures of four scoring passes each.

    // ── The tolerance of numeric equality from the passport ──────────────────────────
    private const double ToleranceAbsolute = 1e-5; // The limit of the absolute difference.
    private const double ToleranceRelative = 1e-4; // The limit of the relative difference.
    private const double ToleranceFloor = 1e-6; // Below this quantity only the absolute difference is compared.

    // ── The time limits from the passport ────────────────────────────────────────────
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _stepVectorCalls; // How many StepVector calls were actually performed.
    private static int _pairPresentations; // How many pairs were actually presented to the training.
    private static long _trainingForwards; // How many training forward passes the trainer itself counted.
    private static long _trainingBackwards; // How many training backward passes the trainer itself counted.
    private static long _optimizerApplications; // How many times the trainer actually applied the optimizer.
    private static int _generations; // How many generations were actually performed on the panel.
    private static int _scoringForwards; // How many scoring passes were actually performed on the panel.
    private static int _panelTokenPresentations; // How many tokens are presented on the readout panel.
    private static int _trainingTokenPresentations; // How many tokens are presented on the training passes.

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
        var inputs = new (string Name, string Path, string Expected)[] // The six inputs whose fingerprints the passport and the set's inventory assigned.
        {
            ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256), // The weights of the trained starting point.
            ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256), // The saved moments and step counter.
            ("S0.rng.json", Bundle + "/S0.rng.json", RandomSha256), // The snapshot of the random number generator state.
            ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256), // The declaration of the byte vocabulary.
            ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256), // The bytes of the donor's training rows.
            ("data.material.json", Bundle + "/data.material.json", DataMaterialSha256) // The description of the donor's material.
        };
        var inputManifest = new List<object>(inputs.Length); // The inventory of the inputs for the machine file of readings.
        foreach (var (name, path, expected) in inputs) // Each input is read and compared separately.
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P0401_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            inputManifest.Add(new { name, path, expected_sha256 = expected, actual_sha256 = actual, matches = actual == expected }); // The inventory row.
            if (actual != expected) throw new InvalidOperationException("P0401_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        Say("все шесть входов совпали с объявленными отпечатками; веса S0 подтверждены до первого вызова модели");

        // ── 2. The identities of the native sources before the first model call ──────
        var sourceIdentity = new[] // The passport requires the actual fingerprints of the reproduced path to be pinned.
        {
            ("native_materializer", NativeMaterializerPath), // The assigned materialiser of exact pairs.
            ("native_preparation", NativePreparationPath), // The preparation of the pairs and the assembling of the batch.
            ("native_dpo_trainer", NativeTrainerPath), // The assigned preference trainer.
            ("native_exact_material", NativeMaterialPath), // The check for matching sides after the encoding.
            ("experiment_admission_bridge", BridgePath) // The only added file of the experiment.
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
        if (donorRows.Length != 2) throw new InvalidOperationException("P0401_TRAIN_SIZE:" + donorRows.Length); // There are exactly two training rows.

        var examPrompts = new[] { ("E1", "C# result sign: 8-3 ="), ("E2", "C# result sign: 3-8 =") }; // The exam prompts from the passport.
        var panel = donorRows.Select(row => (row.Id, row.Prompt, Gold: GoldSign(row.Prompt), Retention: true)) // The training rows are checked for retention.
            .Concat(examPrompts.Select(row => (Id: row.Item1, Prompt: row.Item2, Gold: GoldSign(row.Item2), Retention: false))) // The exam rows are new.
            .ToArray(); // The readout panel of four rows, one and the same in all the captures.

        foreach (var row in donorRows) // The independent reference must match the donor's answer on the training rows.
            if (GoldSign(row.Prompt) != row.Answer)
                throw new InvalidOperationException($"P0401_GOLD_DISAGREES_WITH_DONOR:{row.Id}");
        if (GoldSign("C# result sign: 8-3 =") != "+" || GoldSign("C# result sign: 3-8 =") != "-") // And the passport on the exam ones.
            throw new InvalidOperationException("P0401_GOLD_DISAGREES_WITH_CARD");
        Say("эталон правильного ответа посчитан независимо от модели и совпал и с донором, и с паспортом");

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json"))) // The codec declaration is read as it is.
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256")) // A different codec would mean different material.
                throw new InvalidOperationException("P0401_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null) // The passport requires the absence of the end marker to be checked.
                throw new InvalidOperationException("P0401_EOS_NOT_NULL");
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0401_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in new[] { "C# result sign: 9-4 =", "+", "-", "x" }) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected)) // A divergence would mean a different codec.
                throw new InvalidOperationException("P0401_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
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
            ?? throw new InvalidOperationException("P0401_RANDOM_STATE_UNREADABLE");
        var savedOptimizerBytes = File.ReadAllBytes(Bundle + "/S0.optimizer.bin"); // The bytes of the saved optimizer state.
        var savedOptimizer = AdamWPortableState.FromBytes(savedOptimizerBytes) // The saved moments and step counter of the set.
            ?? throw new InvalidOperationException("P0401_OPTIMIZER_STATE_UNREADABLE");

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

        Say("восстановление четырёх независимых копий сохранённого старта: обучаемые A и B плюс по неизменному эталону на плечо");
        var policyA = RestoreStart(); // The trainable model of arm A.
        var policyB = RestoreStart(); // The trainable model of arm B.
        var referenceA = RestoreStart(); // The unchanged reference of arm A.
        var referenceB = RestoreStart(); // The unchanged reference of arm B.
        foreach (var parameter in referenceA.Parameters()) parameter.Value.RequiresGrad = false; // Reference A is frozen before any training.
        foreach (var parameter in referenceB.Parameters()) parameter.Value.RequiresGrad = false; // Reference B is frozen before any training.

        var startHash = ParametersHash(policyA.Parameters()); // The fingerprint of all the numbers of the restored start.
        if (ParametersHash(policyB.Parameters()) != startHash) throw new InvalidOperationException("P0401_ARM_START_DIFFERS"); // The arms must start from one state.
        var referenceHashBeforeA = ParametersHash(referenceA.Parameters()); // The fingerprint of arm A's reference before the training.
        var referenceHashBeforeB = ParametersHash(referenceB.Parameters()); // The fingerprint of arm B's reference before the training.
        if (referenceHashBeforeA != startHash || referenceHashBeforeB != startHash)
            throw new InvalidOperationException("P0401_REFERENCE_NOT_S0"); // The reference must be exactly the original S0.

        var trainableCount = policyA.Parameters().Count(p => p.Value.RequiresGrad); // How many arrays may be changed.
        var frozenCount = policyA.Parameters().Count(p => !p.Value.RequiresGrad); // How many arrays are frozen.
        if (trainableCount == 0 || frozenCount == 0) throw new InvalidOperationException("P0401_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        Say($"старт восстановлен: отпечаток весов {startHash[..16]}…, обучаемых массивов {trainableCount}, замороженных {frozenCount}; в наборе счётчик шага оптимизатора {savedOptimizer.Step}");

        // ── 7. The readout panel: one and the same in all four captures ─────────────
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusId = Ids("+")[0]; // The token number of the plus sign.
        var minusId = Ids("-")[0]; // The token number of the minus sign.
        var foreignId = Ids("x")[0]; // The token number of the extraneous character "x".

        (float LogPlus, float LogMinus, float LogForeign) Scores(LlmModel model, string prompt) // One scoring pass per prompt.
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
            return (logits.Data[row * width + plusId] - logSumExp, // The log-probability of the plus.
                logits.Data[row * width + minusId] - logSumExp, // The log-probability of the minus.
                logits.Data[row * width + foreignId] - logSumExp); // The log-probability of the extraneous character.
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
                var (logPlus, logMinus, logForeign) = Scores(model, prompt); // The three log-probabilities on the same prompt; the reference was not passed into the generation.
                var goldLog = gold == "+" ? logPlus : logMinus; // The log-probability of exactly the right token.
                rows.Add(new PanelRow(id, prompt, gold, retention, produced, produced == gold,
                    logPlus, logMinus, logForeign, -goldLog, receipt.StopReason)); // The row of the reading.
            }
            return rows; // The ready capture of the panel.
        }

        Say("снятие панели на сохранённом старте отдельно для каждого плеча");
        var beforeA = Readout(policyA); // Capture A before the intervention: this is the state of the saved start.
        var beforeB = Readout(policyB); // Capture B before the intervention: the very same state, measured separately.
        if (!PanelsEqual(beforeA, beforeB)) throw new InvalidOperationException("P0401_START_PANEL_DIFFERS"); // Different readings with the same weights would be a measurement error.
        Say($"старт обоих плеч одинаков: верных строк {beforeA.Count(r => r.Correct)} из {beforeA.Count}");

        // ── 8. Two arms of pairs: one distinguishing token ──────────────────────────
        var t1 = donorRows.Single(row => row.Id == "T1"); // The first training row.
        var t2 = donorRows.Single(row => row.Id == "T2"); // The second training row.
        var armRows = new Dictionary<string, (string Prompt, string Chosen, string Rejected)[]>
        {
            ["A"] = // Arm A: the irrelevant mistake "x" in both pairs.
            [
                (t1.Prompt, t1.Answer, "x"),
                (t2.Prompt, t2.Answer, "x")
            ],
            ["B"] = // Arm B: the close mistake, the opposite sign.
            [
                (t1.Prompt, t1.Answer, "-"),
                (t2.Prompt, t2.Answer, "+")
            ]
        };
        if (armRows["B"][0].Rejected == armRows["B"][0].Chosen || armRows["B"][1].Rejected == armRows["B"][1].Chosen)
            throw new InvalidOperationException("P0401_ARM_B_REJECTED_EQUALS_CHOSEN"); // The close mistake must differ from the right answer.

        IReadOnlyList<DpoVectorBatch> Materialize(string arm) // The pairs are built by the regular materialiser and not by hand.
        {
            var preferences = armRows[arm].Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, // The preferred side was written by the project's deterministic generator.
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator // The rejected side was written by the same one.
            }).ToArray();
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The materialiser assigned by the passport.
            if (!prepared.IsSuccess || prepared.Value is null)
                throw new InvalidOperationException($"P0401_PREPARE_REFUSED:{arm}:{prepared.ErrorCode}:{prepared.ErrorMessage}");
            return prepared.Value; // The ready batches of this arm's pairs.
        }

        var batchesA = Materialize("A"); // The batches of arm A.
        var batchesB = Materialize("B"); // The batches of arm B.
        if (batchesA.Count != PairsPerUpdate || batchesB.Count != PairsPerUpdate)
            throw new InvalidOperationException("P0401_BATCH_COUNT"); // There are exactly two pairs in each arm.

        // The proof of one factor: the bytes and the masks must differ only
        // in one token of the rejected answer, and the training vector must match.
        var factorProof = new List<object>(PairsPerUpdate); // The row-by-row proof for the machine file.
        for (var index = 0; index < PairsPerUpdate; index++)
        {
            var a = batchesA[index]; // The pair of arm A.
            var b = batchesB[index]; // The pair of arm B with the same number.
            var ma = a.Batch.ExactMaterial ?? throw new InvalidOperationException("P0401_NO_EXACT_MATERIAL_A"); // The exact material is mandatory.
            var mb = b.Batch.ExactMaterial ?? throw new InvalidOperationException("P0401_NO_EXACT_MATERIAL_B"); // And in the second arm too.
            if (ma.PromptLength != mb.PromptLength || ma.ChosenLength != mb.ChosenLength ||
                ma.RejectedLength != mb.RejectedLength || ma.SequenceLength != mb.SequenceLength)
                throw new InvalidOperationException("P0401_LENGTHS_DIFFER:" + index); // The lengths must match.
            if (ma.ChosenLength - ma.PromptLength != 1 || ma.RejectedLength - ma.PromptLength != 1)
                throw new InvalidOperationException("P0401_RESPONSE_NOT_SINGLE_TOKEN:" + index); // The answer must take exactly one token.
            if (!a.Batch.ChosenIds.Data.SequenceEqual(b.Batch.ChosenIds.Data))
                throw new InvalidOperationException("P0401_CHOSEN_IDS_DIFFER:" + index); // The preferred side must match byte for byte.
            foreach (var (left, right, name) in new (Tensor, Tensor, string)[]
            {
                (a.Batch.ChosenMask, b.Batch.ChosenMask, "chosen_mask"),
                (a.Batch.RejectedMask, b.Batch.RejectedMask, "rejected_mask"),
                (a.Batch.ChosenResponseMask!, b.Batch.ChosenResponseMask!, "chosen_response_mask"),
                (a.Batch.RejectedResponseMask!, b.Batch.RejectedResponseMask!, "rejected_response_mask")
            })
                if (!left.Data.SequenceEqual(right.Data))
                    throw new InvalidOperationException($"P0401_MASK_DIFFERS:{name}:{index}"); // The masks must match.
            var differing = Enumerable.Range(0, a.Batch.RejectedIds.Data.Length)
                .Where(position => a.Batch.RejectedIds.Data[position] != b.Batch.RejectedIds.Data[position])
                .ToArray(); // The positions where the rejected sides diverge.
            if (differing.Length != 1 || differing[0] != ma.PromptLength)
                throw new InvalidOperationException("P0401_FACTOR_NOT_SINGLE_TOKEN:" + index); // There must be exactly one divergence and exactly in the answer.
            if (!a.TeachingVector.SequenceEqual(b.TeachingVector))
                throw new InvalidOperationException("P0401_TEACHING_VECTOR_DIFFERS:" + index); // The training vector is built from the prompt and must match.
            if (Math.Abs(a.Weight - b.Weight) > float.Epsilon)
                throw new InvalidOperationException("P0401_WEIGHT_DIFFERS:" + index); // The weight of the pair must match.

            // The first distinguishing scored token must exist inside the answer.
            var firstScoredDifferenceA = FirstResponseDifference(a.Batch, ma.PromptLength); // For arm A.
            var firstScoredDifferenceB = FirstResponseDifference(b.Batch, mb.PromptLength); // For arm B.
            if (firstScoredDifferenceA is null || firstScoredDifferenceB is null)
                throw new InvalidOperationException("P0401_NO_FIRST_SCORED_DIFFERENCE:" + index); // Without it the pair teaches nothing.

            factorProof.Add(new
            {
                pair_index = index, // The number of the pair in the set.
                prompt = ma.Prompt, // One and the same prompt in both arms.
                chosen = ma.Chosen, // One and the same preferred answer.
                rejected_arm_a = ma.Rejected, // The rejected answer of arm A.
                rejected_arm_b = mb.Rejected, // The rejected answer of arm B.
                prompt_tokens = ma.PromptLength, // How many tokens are in the prompt.
                response_tokens = ma.ChosenLength - ma.PromptLength, // How many tokens are in the answer.
                sequence_tokens = ma.SequenceLength, // The full length of the sequence.
                only_differing_token_index = differing[0], // The only diverging position.
                rejected_token_arm_a = (int)a.Batch.RejectedIds.Data[differing[0]], // The token number of arm A's rejected answer.
                rejected_token_arm_b = (int)b.Batch.RejectedIds.Data[differing[0]], // The token number of arm B's rejected answer.
                chosen_token = (int)a.Batch.ChosenIds.Data[differing[0]], // The token number of the preferred answer.
                first_scored_difference_index_arm_a = firstScoredDifferenceA, // The first distinguishing scored token of arm A.
                first_scored_difference_index_arm_b = firstScoredDifferenceB, // The first distinguishing scored token of arm B.
                material_digest_arm_a = ma.DigestSha256, // The fingerprint of arm A's material.
                material_digest_arm_b = mb.DigestSha256, // The fingerprint of arm B's material.
                teaching_vector_identical = true, // The training vector matched.
                masks_identical = true // The masks matched.
            });
        }
        Say("один фактор доказан: байты и маски плеч отличаются ровно одним знаком отвергаемого ответа");

        // ── 9. The harness control: matching sides are caught before the optimizer ──
        Say("контроль «только материализация»: предпочитаемый и отвергаемый ответы одинаковы");
        var controlPreferences = new[]
        {
            new LogicalDpoPreferenceExample(t1.Prompt, t1.Answer, t1.Answer) // Both sides are the same on purpose.
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, // The same author.
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator // The same author.
            }
        };
        var controlResult = LogicalDpoPreparedBatchMaterializer.Prepare(controlPreferences, tokenizer); // The same materialiser.
        var controlDetected = !controlResult.IsSuccess || controlResult.Value is null; // The match must be detected.
        var control = new
        {
            rule = "совпадение предпочитаемого и отвергаемого ответов после кодирования обязано быть обнаружено до шага оптимизатора", // The rule of the control.
            detected_before_optimizer = controlDetected, // Whether it is detected before the optimizer.
            refusal_error_code = controlResult.ErrorCode, // The machine code of the refusal.
            refusal_message = controlResult.ErrorMessage, // The human explanation of the refusal.
            batch_produced = controlResult.Value is not null, // Whether the batch was created at all.
            batch_added_to_main_updates = false, // Such a batch was not added to the main updates.
            detection_sites = new[]
            {
                "11.DPO/Models/DpoExactPairMaterial.cs: строковое сравнение сторон до кодирования", // The first check.
                "11.DPO/Models/DpoExactPairMaterial.cs: сравнение номеров знаков после кодирования" // The second check, it is the one that the passport requires.
            },
            note = "обе проверки живут внутри материализатора и срабатывают раньше любого обращения к оптимизатору" // The honest boundary of the conclusion.
        };
        if (!controlDetected) throw new InvalidOperationException("P0401_CONTROL_NOT_DETECTED"); // A match that is not caught makes the harness worthless.
        Say($"контроль пройден: материализатор отказал кодом {controlResult.ErrorCode}, пакет к обучению не добавлен");

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "S0", // The designation of the state: the saved start.
            inputs = inputManifest, // The inventory of the inputs with the fingerprints.
            source_identity = sourceIdentity, // The fingerprints of the reproduced native path and of the experiment's bridge.
            weights_sha256 = startHash, // The fingerprint of the model's numbers at the start.
            named_weight_digests = CopyNamed(policyA).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
            optimizer = new
            {
                bundle_saved_step = savedOptimizer.Step, // The step counter recorded in the set.
                bundle_saved_entries = savedOptimizer.Entries.Count, // How many arrays the saved moments describe.
                bundle_saved_sha256 = OptimizerSha256, // The fingerprint of the bytes of the saved state.
                restore_attempted_per_arm = true // Each arm tries to restore exactly this state.
            },
            random_state = new
            {
                restored_from = Bundle + "/S0.rng.json", // Where the generator snapshot is taken from.
                snapshot_sha256 = RandomSha256, // The fingerprint of the snapshot's bytes.
                random_state_step = randomSnapshot.RandomStateStep, // The step number written in the snapshot.
                entries = randomSnapshot.Entries.Count // How many adapters the snapshot describes.
            },
            reference_sha256_arm_a = referenceHashBeforeA, // The fingerprint of arm A's reference.
            reference_sha256_arm_b = referenceHashBeforeB, // The fingerprint of arm B's reference.
            trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
            frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
            start_panels_identical = true, // The confirmation that the starting readings are equal.
            arm_a = beforeA, // The full capture of arm A.
            arm_b = beforeB // The full capture of arm B.
        }, Json));

        // ── 10. Preference training: both arms in turn ──────────────────────────────
        var armResults = new Dictionary<string, ArmOutcome>(2); // The outcomes by arm.
        foreach (var (arm, policy, reference, batches) in new (string, LlmModel, LlmModel, IReadOnlyList<DpoVectorBatch>)[]
        {
            ("A", policyA, referenceA, batchesA), // Arm A goes first.
            ("B", policyB, referenceB, batchesB) // Arm B goes second.
        })
        {
            Say($"плечо {arm}: открытие продуктовой двери разрешения на обучение");
            using var session = P0401AdmissionBridge.Open( // The same admission path as in a regular launch.
                armRows[arm], // The very rows that will go into the training.
                DataSourceSha256, // The evidence reference points to the fingerprint of the donor's bytes.
                "P0401-ARM-" + arm, // The name of this arm's run.
                RandomNumberGenerator.GetBytes(32)); // The salt of this arm's audit journal.

            var checkpointRoot = Path.Combine(ResultRoot, "dpo-arm-" + arm); // Each arm has its own directory of training results.
            Directory.CreateDirectory(checkpointRoot); // The directory must exist before the first publication.
            var trainer = new DpoTrainer( // The real product preference trainer.
                policy, // The trainable model of this arm.
                reference, // A separate frozen copy of the original S0.
                checkpointRoot, // Where the trainer publishes its weights and metrics.
                session.Capability, // The permit to change the weights, issued by the product door.
                DpoLearningRate, // The learning rate from the passport.
                null, // This experiment does not need a publication observer.
                step => policy.CaptureRandomState(topologySha, loraSha, step), // The capture of the generator state for the publication and the rollback.
                state => policy.RestoreRandomState(state, randomIdentity)); // The restoration of the generator state on a rollback.

            var optimizerStepBefore = trainer.ExportOptimizerState().Step; // The step counter before the restoration.
            var optimizerRestored = trainer.TryRestoreOptimizerState(AdamWPortableState.FromBytes(savedOptimizerBytes)); // The attempt to restore the moments and the counter of the set.
            var optimizerStateAfterRestore = trainer.ExportOptimizerState(); // What came out after the attempt.
            Say($"плечо {arm}: восстановление моментов оптимизатора {(optimizerRestored ? "удалось" : "НЕ удалось")}; счётчик шага {optimizerStepBefore} -> {optimizerStateAfterRestore.Step}");

            var valuesBefore = CopyNamed(policy); // A full copy of the named numbers before the training.
            var stepRecords = new List<object>(UpdatesPerArm); // The readings of each StepVector call.
            var armWatch = Stopwatch.StartNew(); // The time of this arm's training only.
            for (var update = 1; update <= UpdatesPerArm; update++) // Exactly four updates.
            {
                var timing = new DpoStepVectorTiming(); // The observation of the phases of one call: the trainer itself counts the counters.
                var stepMetrics = trainer.StepVector(batches, update, timing); // A real weight update by the product path.
                var snapshot = timing.Snapshot(); // The actual counters of forward and backward passes.
                _stepVectorCalls++; // The StepVector call took place.
                _pairPresentations += batches.Count; // So many pairs are presented by this call.
                _trainingForwards += snapshot.ReferenceForward.CompletedCalls + snapshot.PolicyForward.CompletedCalls; // The training forward passes.
                _trainingBackwards += snapshot.Backward.CompletedCalls; // The training backward passes.
                _optimizerApplications += snapshot.ApplyOptimizer.CompletedCalls; // The applications of the optimizer.
                foreach (var batch in batches) // The tokens presented to the training are counted over both sides of each pair.
                    _trainingTokenPresentations += batch.Batch.ChosenIds.Data.Length + batch.Batch.RejectedIds.Data.Length;

                stepRecords.Add(new
                {
                    update_number = update, // The number of the update in this arm.
                    // TRAP 1. The trainer computed these numbers on the weights as they were BEFORE
                    // the optimizer was applied in this same call: in 11.DPO/DpoTrainer.cs
                    // the margin is computed at about lines 971-993, and the optimizer
                    // is applied below, at about 1000-1021.
                    measured_at_state = $"до обновления {update} (после обновления {update - 1})",
                    describes_published_weights = false, // This is not a description of the published weights.
                    loss = stepMetrics.Loss, // The loss on the set before this update.
                    chosen_reward = stepMetrics.ChosenReward, // The reward of the preferred side.
                    rejected_reward = stepMetrics.RejectedReward, // The reward of the rejected side.
                    reward_margin = stepMetrics.RewardMargin, // The reward margin relative to the reference.
                    native_accuracy_field = stepMetrics.Accuracy, // The Accuracy field of the native trainer as it is.
                    native_accuracy_meaning = "доля пар с положительным запасом ОТНОСИТЕЛЬНО ЭТАЛОННОЙ модели; это не доля верных ответов", // Trap 2.
                    objective_version = stepMetrics.ObjectiveVersion, // The version of the training objective.
                    reference_forward_calls = snapshot.ReferenceForward.CompletedCalls, // The forward passes of the reference.
                    policy_forward_calls = snapshot.PolicyForward.CompletedCalls, // The forward passes of the trainable model.
                    backward_calls = snapshot.Backward.CompletedCalls, // The backward passes.
                    apply_optimizer_calls = snapshot.ApplyOptimizer.CompletedCalls, // The applications of the optimizer.
                    vector_batches_completed = snapshot.VectorBatchesCompleted, // How many pairs went through fully.
                    outcome = snapshot.Outcome, // The outcome of the call by the trainer's observation.
                    wall_ms = snapshot.ElapsedMilliseconds // The time of this call.
                });
                Say($"плечо {arm}: обновление {update}/{UpdatesPerArm}, потеря до него {stepMetrics.Loss.ToString("F6", CultureInfo.InvariantCulture)}, запас до него {stepMetrics.RewardMargin:E3}");
            }
            armWatch.Stop(); // The measurement is finished before any processing of the outcome.

            var hashAfter = ParametersHash(policy.Parameters()); // The fingerprint of the numbers after the training.
            var delta = NamedDelta(valuesBefore, CopyNamed(policy)); // The shift of each named weight.
            var optimizerStateAfter = trainer.ExportOptimizerState(); // The optimizer state after the training.
            var referenceHashAfter = ParametersHash(reference.Parameters()); // The reference must stay unchanged.
            if (referenceHashAfter != startHash) throw new InvalidOperationException("P0401_REFERENCE_MUTATED:" + arm); // A spoiled reference makes the arm worthless.

            Say($"плечо {arm}: конечное снятие панели на опубликованных весах");
            var after = Readout(policy); // THE FINAL readings: it is they that describe the outcome and not the trainer's last but one numbers.
            var randomAfter = policy.CaptureRandomState(topologySha, loraSha, optimizerStateAfter.Step); // The generator state after everything.

            armResults[arm] = new ArmOutcome(arm, armRows[arm], stepRecords, delta, hashAfter,
                optimizerRestored, optimizerStepBefore, optimizerStateAfterRestore.Step, optimizerStateAfter.Step,
                optimizerStateAfter.Entries.Count, randomAfter.RandomStateStep, randomAfter.Entries.Count,
                referenceHashAfter, after, armWatch.Elapsed.TotalMilliseconds,
                session.RequestNamespace, session.ContentSha256);
            Say($"плечо {arm}: наибольший сдвиг веса {delta.MaxAbsolute:E3}, сдвинувшихся массивов {delta.ChangedNames.Count} из {trainableCount}");
        }

        // ── 11. Three DIFFERENT shares that must not be mixed (trap 2) ──────────────
        // The reference of each arm is byte for byte the same copy of S0, and the forward pass
        // is deterministic, so the reference log-probabilities equal
        // the readings of the panel at the start. The answer takes exactly one token (checked
        // above), so the sum over the answer equals the log-probability of this
        // token at the last position of the prompt; later positions do not affect
        // it because of the causal mask. This is a consequence of the model's structure and not
        // a separate measurement, and it costs no additional passes.
        Shares ComputeShares(string arm, List<PanelRow> rows) // Computes three shares from one capture of the panel.
        {
            var improved = 0; // Pairs with a positive margin relative to the reference.
            var preferred = 0; // Pairs where the preferred side is really more probable than the rejected one.
            var details = new List<object>(PairsPerUpdate); // The per-row numbers for the machine file.
            for (var index = 0; index < PairsPerUpdate; index++)
            {
                var row = armRows[arm][index]; // The prompt, the preferred and the rejected answers of this pair.
                var now = rows.Single(x => x.Prompt == row.Prompt); // The current reading of the panel for this prompt.
                var start = beforeA.Single(x => x.Prompt == row.Prompt); // The reading at the start: it is also the reading of the reference.
                var policyChosen = LogOf(now, row.Chosen); // The log-probability of the preferred answer now.
                var policyRejected = LogOf(now, row.Rejected); // The same for the rejected answer.
                var referenceChosen = LogOf(start, row.Chosen); // The same in the reference.
                var referenceRejected = LogOf(start, row.Rejected); // The same in the reference.
                var margin = Beta * ((policyChosen - policyRejected) - (referenceChosen - referenceRejected)); // The same margin that the native trainer computes.
                if (margin > 0f) improved++; // The improvement relative to the reference.
                if (policyChosen > policyRejected) preferred++; // The absolute preference of the good answer over the bad one.
                details.Add(new
                {
                    prompt = row.Prompt, // The prompt of the pair.
                    chosen = row.Chosen, // The preferred answer.
                    rejected = row.Rejected, // The rejected answer.
                    log_p_chosen = policyChosen, // The log-probability of the preferred answer.
                    log_p_rejected = policyRejected, // The log-probability of the rejected answer.
                    reference_log_p_chosen = referenceChosen, // The same in the reference.
                    reference_log_p_rejected = referenceRejected, // The same in the reference.
                    reward_margin = margin, // The reward margin relative to the reference.
                    improved_versus_reference = margin > 0f, // Whether the pair entered the first share.
                    chosen_more_likely_than_rejected = policyChosen > policyRejected // Whether the pair entered the second share.
                });
            }
            var correct = rows.Count(x => x.Correct); // How many panel rows the model answers correctly.
            var examGoldAhead = rows.Count(x => !x.RetentionRow && LogOf(x, x.Gold) > LogOf(x, x.Gold == "+" ? "-" : "+")); // The exam: the right sign is ahead of the opposite one.
            return new Shares(
                improved / (double)PairsPerUpdate, // The share of improvement relative to the reference: this is what the field Accuracy computes.
                preferred / (double)PairsPerUpdate, // The share where the preferred side is really more probable.
                correct / (double)rows.Count, // The share of actually right answers by the arithmetic reference.
                correct, // How many right answers.
                rows.Count, // Out of how many panel rows.
                examGoldAhead, // How many exam rows where the right sign is more probable than the opposite one.
                details); // The per-row numbers.
        }

        var sharesBeforeA = ComputeShares("A", beforeA); // The three shares of arm A at the start.
        var sharesBeforeB = ComputeShares("B", beforeB); // The three shares of arm B at the start.
        var sharesAfterA = ComputeShares("A", armResults["A"].After); // The three shares of arm A at the end.
        var sharesAfterB = ComputeShares("B", armResults["B"].After); // The three shares of arm B at the end.

        // ── 12. The summary of the readings ─────────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the whole run.
        process.Refresh(); // The process values are refreshed before the memory peak is read.
        var peakBytes = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            shared = new
            {
                prompts = armRows["A"].Select(row => row.Prompt).ToArray(), // The same prompts of both arms.
                chosen = armRows["A"].Select(row => row.Chosen).ToArray(), // The same preferred answers.
                learning_rate = DpoLearningRate, // The learning rate.
                beta = Beta, // The coefficient of the reward margin.
                updates_per_arm = UpdatesPerArm, // The number of updates per arm.
                pairs_per_update = PairsPerUpdate, // The number of pairs in an update.
                native_entry_point = "11.DPO/DpoTrainer.cs::StepVector", // Where exactly the training goes.
                native_materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                one_factor_proof = factorProof // The proof of the only difference.
            },
            arm_a = ArmJson(armResults["A"], "отвергаемый «x»: посторонний знак, нерелевантная ошибка"), // Arm A.
            arm_b = ArmJson(armResults["B"], "отвергаемый — противоположный знак: близкая, правдоподобная ошибка"), // Arm B.
            control // The harness control.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            arm_a = new
            {
                stage = "A-REJECTED-IRRELEVANT", // The designation of arm A's final state.
                weights_sha256 = armResults["A"].WeightsSha256After, // The fingerprint of the numbers after the training.
                named_weight_digests = CopyNamed(policyA).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = armResults["A"].OptimizerStepAfter, moment_entries = armResults["A"].OptimizerEntriesAfter }, // The optimizer state.
                random_state = new { random_state_step = armResults["A"].RandomStateStep, entries = armResults["A"].RandomStateEntries }, // The generator state.
                rows = armResults["A"].After // The final panel capture.
            },
            arm_b = new
            {
                stage = "B-REJECTED-NEAR-MISS", // The designation of arm B's final state.
                weights_sha256 = armResults["B"].WeightsSha256After, // The fingerprint of the numbers after the training.
                named_weight_digests = CopyNamed(policyB).ToDictionary(e => e.Key, e => Sha(ToBytes(e.Value))), // The fingerprint of each named weight.
                optimizer = new { step = armResults["B"].OptimizerStepAfter, moment_entries = armResults["B"].OptimizerEntriesAfter }, // The optimizer state.
                random_state = new { random_state_step = armResults["B"].RandomStateStep, entries = armResults["B"].RandomStateEntries }, // The generator state.
                rows = armResults["B"].After // The final panel capture.
            },
            reference = new
            {
                stage = "S0-IMMUTABLE", // The unchanged copies of the original S0.
                weights_sha256_arm_a = armResults["A"].ReferenceSha256After, // The reference of arm A after everything.
                weights_sha256_arm_b = armResults["B"].ReferenceSha256After // The reference of arm B after everything.
            }
        }, Json));

        var budgetMatches = _stepVectorCalls == PlannedOptimizerCalls // The StepVector calls matched.
            && _pairPresentations == PlannedPairPresentations // The pair presentations matched.
            && _optimizerApplications == PlannedOptimizerCalls // The applications of the optimizer matched.
            && _trainingForwards <= PlannedTrainingForwards // The training forward passes are not exceeded.
            && _trainingBackwards <= PlannedTrainingBackwards // The training backward passes are not exceeded.
            && _generations == PlannedGenerations // The generations matched.
            && _scoringForwards == PlannedScoringForwards; // The scoring passes matched.

        var learnedA = armResults["A"].Delta.MaxAbsolute > 0d; // Whether the weights of arm A shifted.
        var learnedB = armResults["B"].Delta.MaxAbsolute > 0d; // Whether the weights of arm B shifted.
        var bothLearned = learnedA && learnedB; // Both arms must really learn.
        var validity = bothLearned ? "VALID_FOR_NAMED_UNIT" : "INVALID_NO_TRAINING"; // The fitness of the training comparison.

        var metrics = new
        {
            experiment = "P04-PRIMARY-01", // The name of the experiment.
            factor = "правдоподобность отвергаемого ответа в паре предпочтения: посторонний знак против противоположного знака", // The only distinguishing factor.
            domain = "знак результата целочисленной разности в C#", // The domain topic of the training.
            admission_namespace = armResults["A"].RequestNamespace, // The name of the product's admission door; this is not the domain topic.
            native_path = new
            {
                materializer = "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs::Prepare", // What builds the pairs.
                preparation = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs::LogicalDpoTrainingUnit.PrepareExecution", // Where the preparation lives.
                trainer = "11.DPO/DpoTrainer.cs::StepVector", // Where the training lives.
                optimizer = "11.DPO/DpoTrainer.cs::ApplyOptimizer -> TrainingLoop AdamW.Step", // Where the optimizer is applied.
                collision_check = "11.DPO/Models/DpoExactPairMaterial.cs::CreateBatch", // Where matching sides are caught.
                source_identity = sourceIdentity // The actual fingerprints of these files.
            },
            start = new
            {
                bundle = Bundle, // Where the saved start is taken from.
                weights_sha256 = WeightsSha256, // The declared fingerprint of the start's weights.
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
                note = "паспорт называет затухание весов 0 и обрезку нормы градиента 1; нативный тренер предпочтения жёстко задаёт затухание 0.01 и обрезки нормы не делает", // An honest divergence.
                weight_decay_actual = 0.01f, // The actual weight decay of the native trainer.
                weight_decay_card = 0f, // What the passport named.
                grad_clip_actual = "нет", // There is no gradient norm clipping in this path.
                grad_clip_card = 1f, // What the passport named.
                beta_actual = Beta, // The margin coefficient matched the passport.
                learning_rate_actual = DpoLearningRate, // The learning rate matched the passport.
                adamw_actual = "beta1 0.9, beta2 0.95, eps 1e-8", // The other values matched the passport.
                effect_on_comparison = "одинаково в обоих плечах, поэтому единственный фактор сохранён; продуктовый код не менялся" // Why this does not break the comparison.
            },
            budget_planned = new
            {
                step_vector_calls = PlannedOptimizerCalls, // The assigned number of StepVector calls.
                optimizer_applications = PlannedOptimizerCalls, // The assigned number of optimizer applications.
                pair_presentations = PlannedPairPresentations, // The assigned number of pair presentations.
                training_forwards_max = PlannedTrainingForwards, // The limit of the training forward passes.
                training_backwards_max = PlannedTrainingBackwards, // The limit of the training backward passes.
                generations = PlannedGenerations, // The assigned number of generations.
                scoring_forwards = PlannedScoringForwards // The assigned number of scoring passes.
            },
            budget_actual = new
            {
                step_vector_calls = _stepVectorCalls, // The actual number of StepVector calls.
                optimizer_applications = _optimizerApplications, // The actual number of optimizer applications.
                pair_presentations = _pairPresentations, // The actual number of pair presentations.
                training_forwards = _trainingForwards, // The actual number of training forward passes.
                training_backwards = _trainingBackwards, // The actual number of training backward passes.
                generations = _generations, // The actual number of generations.
                scoring_forwards = _scoringForwards, // The actual number of scoring passes.
                training_token_presentations = _trainingTokenPresentations, // How many tokens are presented to the training.
                panel_token_presentations = _panelTokenPresentations, // How many tokens are presented to the panel.
                counter_source = "прямые и обратные проходы обучения и применения оптимизатора взяты из наблюдения самого тренера (DpoStepVectorTiming), а не оценены по формуле", // Where the counters come from.
                matches_plan = budgetMatches // Whether the fact matched the plan.
            },
            panel = new
            {
                rows = panel.Select(row => new { row.Id, row.Prompt, gold = row.Gold, retention_row = row.Retention }).ToArray(), // The composition of the panel.
                gold_source = "буквальный знак обычной целочисленной разности, посчитанный независимо от модели", // Where the reference is taken from.
                generation = new { max_new_tokens = 1, temperature = 0f, top_k = 0, top_p = 1f, verified_eos = (int?)null, seed = GenerationSeed } // The generation settings.
            },
            three_distinct_shares = new
            {
                why = "поле Accuracy нативного тренера считает только первую из этих трёх величин; смешивать их нельзя", // Trap 2.
                definitions = new
                {
                    improvement_versus_reference_share = "доля учебных пар, где запас относительно ЭТАЛОННОЙ модели положителен; на старте он равен нулю по определению, потому что обучаемая модель и эталон совпадают", // The first quantity.
                    chosen_over_rejected_share = "доля учебных пар, где предпочитаемый ответ действительно вероятнее отвергаемого у самой модели, без всякого эталона", // The second quantity.
                    correct_answer_share = "доля строк панели, где выданный моделью знак совпал с арифметическим эталоном" // The third quantity.
                },
                arm_a = new { before = SharesJson(sharesBeforeA), after = SharesJson(sharesAfterA) }, // Arm A before and after.
                arm_b = new { before = SharesJson(sharesBeforeB), after = SharesJson(sharesAfterB) } // Arm B before and after.
            },
            metric_phase_warning = new
            {
                rule = "каждое число нативного тренера привязано к явно названному состоянию", // Trap 1.
                native_step_metrics_describe = "состояние ДО применения оптимизатора того же вызова", // What they describe.
                final_state_measured_separately = true, // The final readings are taken separately.
                final_state_source = "отдельное снятие панели на опубликованных весах каждого плеча: 4 порождения и 4 оценивающих прохода" // How exactly.
            },
            arm_a = ArmSummary(armResults["A"], beforeA, sharesBeforeA, sharesAfterA), // The summary of arm A.
            arm_b = ArmSummary(armResults["B"], beforeB, sharesBeforeB, sharesAfterB), // The summary of arm B.
            oracle = new
            {
                rule = "настоящий сдвиг именованных весов плюс измеренная разница между плечами, а не отметка PASS и не близость отвергаемого ответа сама по себе", // The oracle of usefulness.
                arm_a_named_weight_shift = armResults["A"].Delta.MaxAbsolute, // The weight shift of arm A.
                arm_b_named_weight_shift = armResults["B"].Delta.MaxAbsolute, // The weight shift of arm B.
                both_arms_actually_trained = bothLearned, // Whether both arms really learned.
                first_scored_difference_exists = true, // The first distinguishing scored token exists in both pairs of both arms.
                nearness_alone_is_not_improvement = "близость отвергаемого ответа засчитывается только измеренной разницей показаний", // A direct requirement of the passport.
                tolerance = new { absolute = ToleranceAbsolute, relative = ToleranceRelative, floor = ToleranceFloor } // The tolerance of numeric equality.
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
                runtime_within_deadline = Watch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds // Whether the run fitted into the limit.
            },
            model_layers = new
            {
                total_parameter_arrays = policyA.Parameters().Count(), // Number arrays in the model in all.
                trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
                frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
                transformer_blocks = policyA.Blocks.Count, // How many blocks the model has.
                unit_flow_levels = "не применяется: опыт вызывает нативный тренер предпочтения напрямую, уровни Unit/Flow не задействованы" // An honest mark.
            },
            not_proven = new[]
            {
                "обобщение на другие предметные области, другие модели и большее число обновлений не проверялось", // The boundaries of the domain.
                "независимый контроль конечными разностями не выполнялся: он потребовал бы проходов сверх точного бюджета паспорта", // What the experiment did not do.
                "одно сравнение двух плеч на четырёх обновлениях не устанавливает устойчивость эффекта: повторных прогонов с другими зёрнами не было", // The boundary of the statistics.
                "равенство суммы по ответу и логарифмической вероятности одного знака следует из однознакового ответа и причинной маски, оно не измерялось отдельным проходом" // The honest boundary of the method.
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The machine metrics as a separate file.

        Say($"A: верных {beforeA.Count(r => r.Correct)} -> {armResults["A"].After.Count(r => r.Correct)}; B: верных {beforeB.Count(r => r.Correct)} -> {armResults["B"].After.Count(r => r.Correct)}");
        Say($"бюджет: StepVector {_stepVectorCalls}/{PlannedOptimizerCalls}, пар {_pairPresentations}/{PlannedPairPresentations}, прямых проходов обучения {_trainingForwards}/{PlannedTrainingForwards}, обратных {_trainingBackwards}/{PlannedTrainingBackwards}, порождений {_generations}/{PlannedGenerations}, оценивающих проходов {_scoringForwards}/{PlannedScoringForwards}");

        if (!budgetMatches) throw new InvalidOperationException( // A divergence of plan and fact is a refusal directly by the passport.
            $"P0401_BUDGET_MISMATCH:sv{_stepVectorCalls}/pairs{_pairPresentations}/fwd{_trainingForwards}/bwd{_trainingBackwards}/gen{_generations}/score{_scoringForwards}");

        // The hypothesis of the passport: a close mistake (arm B) teaches better than an irrelevant one (arm A).
        // It is decided only by the measured difference, and only with a fit training comparison.
        var hypothesis = !bothLearned
            ? "OPEN" // Without real training the hypothesis stays open.
            : DecideHypothesis(sharesAfterA, sharesAfterB, armResults["A"], armResults["B"]); // Otherwise the measurement decides.

        WriteStatus(bothLearned ? "TERMINAL_OK" : "TERMINAL_INVALID_NO_TRAINING", validity, hypothesis, null,
            bothLearned
                ? "оба плеча выполнили по четыре настоящих обновления предпочтения; панель снята четыре раза; контроль оснастки пройден"
                : "хотя бы одно плечо не сдвинуло ни одного веса: учебное сравнение негодно",
            metrics);
        Say($"готово за {Watch.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)} с; гипотеза: {hypothesis}");
        return bothLearned ? 0 : 5; // An unfit comparison does not hide behind a zero exit code.
    }

    /// <summary>The decision on the hypothesis: only by the measured numbers, without fitting to the expectation.</summary>
    private static string DecideHypothesis(Shares afterA, Shares afterB, ArmOutcome armA, ArmOutcome armB)
    {
        // The assigned axes of the comparison: the share of right answers of the panel, the share "the good one
        // is more probable than the bad one" and the weight shift. The hypothesis is supported if arm B
        // is better on at least one domain axis and not worse on the others.
        var correctBetter = afterB.CorrectAnswerShare > afterA.CorrectAnswerShare; // More right answers.
        var correctWorse = afterB.CorrectAnswerShare < afterA.CorrectAnswerShare; // Fewer right answers.
        var preferredBetter = afterB.ChosenOverRejectedShare > afterA.ChosenOverRejectedShare; // The preference is expressed more strongly.
        var preferredWorse = afterB.ChosenOverRejectedShare < afterA.ChosenOverRejectedShare; // The preference is expressed more weakly.
        var examBetter = afterB.ExamGoldAheadCount > afterA.ExamGoldAheadCount; // On the exam the right sign is ahead more often.
        var examWorse = afterB.ExamGoldAheadCount < afterA.ExamGoldAheadCount; // Less often.
        _ = armA; _ = armB; // A weight shift by itself is not a domain improvement.
        if ((correctBetter || preferredBetter || examBetter) && !correctWorse && !preferredWorse && !examWorse)
            return "SUPPORTED_FOR_NAMED_METRIC"; // A measured improvement without worsenings next to it.
        if ((correctWorse || preferredWorse || examWorse) && !correctBetter && !preferredBetter && !examBetter)
            return "NOT_SUPPORTED_IN_VALID_COMPARISON"; // A measured worsening: the hypothesis was not confirmed.
        if (!correctBetter && !correctWorse && !preferredBetter && !preferredWorse && !examBetter && !examWorse)
            return "NOT_SUPPORTED_IN_VALID_COMPARISON"; // There is no difference on the assigned axes.
        return "MIXED_IMPROVEMENT_AND_REGRESSION"; // There is both a gain and a worsening: an honest mixed outcome.
    }

    /// <summary>The log-probability of a concrete single-character answer from a panel row.</summary>
    private static float LogOf(PanelRow row, string answer) => answer switch
    {
        "+" => row.LogPlus, // Plus.
        "-" => row.LogMinus, // Minus.
        "x" => row.LogForeign, // The extraneous character.
        _ => throw new InvalidOperationException("P0401_UNKNOWN_ANSWER:" + answer) // This experiment does not measure any other answer.
    };

    /// <summary>The first token of the answer in which the preferred and the rejected sides diverge.</summary>
    private static int? FirstResponseDifference(DpoBatch batch, int promptLength)
    {
        for (var position = promptLength; position < batch.ChosenIds.Data.Length; position++) // Only the tokens of the answer are scored.
            if (batch.ChosenIds.Data[position] != batch.RejectedIds.Data[position]) // The first divergence.
                return position; // Its position.
        return null; // There is no divergence: such a pair teaches nothing.
    }

    /// <summary>The machine form of the three different shares of one panel capture.</summary>
    private static object SharesJson(Shares shares) => new
    {
        improvement_versus_reference_share = shares.ImprovementVersusReferenceShare, // The first quantity: it is the one that the field Accuracy computes.
        chosen_over_rejected_share = shares.ChosenOverRejectedShare, // The second quantity.
        correct_answer_share = shares.CorrectAnswerShare, // The third quantity.
        correct_answers = shares.CorrectCount, // How many right answers.
        panel_rows = shares.PanelRows, // Out of how many panel rows.
        exam_rows_with_gold_ahead = shares.ExamGoldAheadCount, // On how many exam rows the right sign is more probable than the opposite one.
        pairs = shares.Details // The per-row numbers.
    };

    /// <summary>The machine form of one arm for the arms file.</summary>
    private static object ArmJson(ArmOutcome arm, string design) => new
    {
        design, // What exactly this arm does.
        rejected_answers = arm.Rows.Select(row => row.Rejected).ToArray(), // The rejected answers of this arm.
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
        step_records = arm.StepRecords // The readings of each StepVector call with a binding to the state.
    };

    /// <summary>The summary of one arm: what was on the panel before and what it became after.</summary>
    private static object ArmSummary(ArmOutcome arm, List<PanelRow> before, Shares sharesBefore, Shares sharesAfter) => new
    {
        rejected_answers = arm.Rows.Select(row => row.Rejected).ToArray(), // The rejected answers of this arm.
        correct_before = before.Count(r => r.Correct), // Right rows before.
        correct_after = arm.After.Count(r => r.Correct), // Right rows after.
        retention_correct_before = before.Count(r => r.RetentionRow && r.Correct), // Right training rows before.
        retention_correct_after = arm.After.Count(r => r.RetentionRow && r.Correct), // Right training rows after.
        exam_correct_before = before.Count(r => !r.RetentionRow && r.Correct), // Right exam rows before.
        exam_correct_after = arm.After.Count(r => !r.RetentionRow && r.Correct), // Right exam rows after.
        improvement_versus_reference_share_before = sharesBefore.ImprovementVersusReferenceShare, // The first share before.
        improvement_versus_reference_share_after = sharesAfter.ImprovementVersusReferenceShare, // The first share after.
        chosen_over_rejected_share_before = sharesBefore.ChosenOverRejectedShare, // The second share before.
        chosen_over_rejected_share_after = sharesAfter.ChosenOverRejectedShare, // The second share after.
        correct_answer_share_before = sharesBefore.CorrectAnswerShare, // The third share before.
        correct_answer_share_after = sharesAfter.CorrectAnswerShare, // The third share after.
        named_weight_shift_max_absolute = arm.Delta.MaxAbsolute, // The largest shift of the named weights.
        named_weight_shift_max_relative = arm.Delta.MaxRelative, // The largest relative shift.
        rows = arm.After.Select(row => new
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
            log_p_foreign_before = before.First(x => x.Id == row.Id).LogForeign, // The log-probability of the extraneous character before.
            log_p_foreign_after = row.LogForeign, // The same quantity after.
            answer_nll_before = before.First(x => x.Id == row.Id).GoldNll, // The loss on the right token before.
            answer_nll_after = row.GoldNll, // The same loss after.
            answer_nll_delta = row.GoldNll - before.First(x => x.Id == row.Id).GoldNll // How much the loss of the right token changed.
        }).ToArray()
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P04-PRIMARY-01", // The name of the experiment.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            real_training_performed = _optimizerApplications > 0 && _trainingBackwards > 0, // Whether there was real training in the run.
            real_training_note = "оба плеча прошли нативный путь 18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs -> 11.DPO/DpoTrainer.cs::StepVector с настоящими обратными проходами и применением оптимизатора", // An honest explanation.
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            budget_planned = new
            {
                step_vector_calls = PlannedOptimizerCalls, // The plan for the StepVector calls.
                optimizer_applications = PlannedOptimizerCalls, // The plan for the optimizer applications.
                pair_presentations = PlannedPairPresentations, // The plan for the pair presentations.
                training_forwards_max = PlannedTrainingForwards, // The limit of the training forward passes.
                training_backwards_max = PlannedTrainingBackwards, // The limit of the training backward passes.
                generations = PlannedGenerations, // The plan for the generations.
                scoring_forwards = PlannedScoringForwards // The plan for the scoring passes.
            },
            budget_actual = new
            {
                step_vector_calls = _stepVectorCalls, // The fact for the StepVector calls.
                optimizer_applications = _optimizerApplications, // The fact for the optimizer applications.
                pair_presentations = _pairPresentations, // The fact for the pair presentations.
                training_forwards = _trainingForwards, // The fact for the training forward passes.
                training_backwards = _trainingBackwards, // The fact for the training backward passes.
                generations = _generations, // The fact for the generations.
                scoring_forwards = _scoringForwards, // The fact for the scoring passes.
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

    /// <summary>
    /// The reference of the right answer. It is computed from the prompt itself by an ordinary integer
    /// difference and is NEVER taken from the answer of the model under check.
    /// </summary>
    private static string GoldSign(string prompt)
    {
        const string head = "C# result sign: "; // The unchanging head of the prompt of this domain.
        const string tail = " ="; // The unchanging tail of the prompt of this domain.
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P0401_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // Between the head and the tail stands the task itself.
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0401_PROMPT_NO_MINUS:" + prompt); // Without a subtraction there is no reference.
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture); // The minuend.
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture); // The subtrahend.
        var difference = left - right; // An ordinary integer difference.
        return difference > 0 ? "+" : difference < 0 ? "-" : "0"; // The literal sign of the result.
    }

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
            if (after[index].Key != name) throw new InvalidOperationException("P0401_NAMED_ORDER_DIFFERS:" + name); // The order of the names must match.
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

    /// <summary>The equality of two panel captures by the answers and all three log-probabilities.</summary>
    private static bool PanelsEqual(List<PanelRow> left, List<PanelRow> right)
        => left.Count == right.Count && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.Produced == pair.Second.Produced &&
            pair.First.LogPlus.Equals(pair.Second.LogPlus) && pair.First.LogMinus.Equals(pair.Second.LogMinus) &&
            pair.First.LogForeign.Equals(pair.Second.LogForeign));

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
        string Produced, bool Correct, float LogPlus, float LogMinus, float LogForeign,
        double GoldNll, string StopReason);

    /// <summary>The reading of the shift of the named weights between two snapshots.</summary>
    private sealed record NamedDeltaResult(double MaxAbsolute, double MaxRelative,
        IReadOnlyList<string> ChangedNames, IReadOnlyDictionary<string, object> PerName);

    /// <summary>Three DIFFERENT shares of one panel capture: they must not be mixed.</summary>
    private sealed record Shares(double ImprovementVersusReferenceShare, double ChosenOverRejectedShare,
        double CorrectAnswerShare, int CorrectCount, int PanelRows, int ExamGoldAheadCount,
        IReadOnlyList<object> Details);

    /// <summary>The full outcome of one arm.</summary>
    private sealed record ArmOutcome(string Arm, (string Prompt, string Chosen, string Rejected)[] Rows,
        List<object> StepRecords, NamedDeltaResult Delta, string WeightsSha256After,
        bool OptimizerRestored, int OptimizerStepBeforeRestore, int OptimizerStepAfterRestore,
        int OptimizerStepAfter, int OptimizerEntriesAfter, int RandomStateStep, int RandomStateEntries,
        string ReferenceSha256After, List<PanelRow> After, double TrainingWallMs,
        string RequestNamespace, string ContentSha256);
}
