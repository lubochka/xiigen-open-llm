// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P02-PRIMARY-01: four additional ordinary lessons before the common
// preference training.
//
// One factor: whether the arm has a preliminary ordinary training. Both arms start
// from ONE saved trained point S0 and receive the same four steps of preference
// training. Arm A goes into preference training at once. Arm B before that
// receives four ordinary lessons by the schedule T1, T2, T1, T2.
//
// The reference of the preference training in BOTH arms is a separate unchanged copy of the original
// S0. Arm B's own state after the ordinary lessons does NOT become the reference:
// this is prescribed by the passport and is checked by the fingerprint of the reference before and after the arm.

using System.Diagnostics; // Needed to measure the time, the processor time and the memory peak of the process.
using System.Globalization; // Needed to write the time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs, the weights and the pair material.
using System.Text; // Needed for the UTF-8 encoding without a byte order mark.
using System.Text.Json; // Needed to read the descriptions of the set and to write the machine readings.
using ContinuousLearning; // The admission bridge compiled into the copy of continuous learning is taken from here.
using Inference; // The product's own text generator is taken from here.
using LoRA; // The q/v adapters, their application and settings live here.
using TensorCore.Core; // The tensor and its shape for the scoring pass are taken from here.
using TensorCore.Init; // The deterministic seed of the base's initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model for computing the fingerprints is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop; // The ordinary next-token teacher lives here.
using TrainingLoop.Optimizers; // The AdamW optimizer and its portable state live here.
using TransformerModel; // The model itself and the snapshot of its random number generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0201Experiment;

/// <summary>The host of experiment P02-PRIMARY-01: two arms, one readout panel, one factor.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0201"; // The root of the isolated host of the experiment.
    private const string ResultRoot = HostRoot + "/results/optimizer-handoff-repair-2026-10-28";
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The saved common starting point.

    // ── The fingerprints of the inputs pinned by the passport ────────────────────────
    private const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The fingerprint of the S0 weights.
    private const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0"; // The fingerprint of the S0 optimizer state.
    private const string RandomSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc"; // The fingerprint of the S0 generator state.
    private const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a"; // The fingerprint of the vocabulary declaration.
    private const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514"; // The fingerprint of the bytes of the training rows.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters with which the set is assembled.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.
    private const int SharedOptimizerStep = 400; // The optimizer step number at the saved starting point.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const int SftSequencesB = 4; // Arm B receives exactly four ordinary training sequences.
    private const float SftLearningRate = 0.001f; // The constant rate of the ordinary training.
    private const int DpoUpdatesPerArm = 4; // Each arm receives exactly four steps of preference training.
    private const int PlannedOptimizerUpdates = 12; // Optimizer updates in all: 4 for A and 8 for B.
    private const int PlannedPairPresentations = 16; // Presentations of preference training pairs in all.
    private const int PlannedGenerations = 16; // Single-token generations on the readout panel in all.
    private const int PlannedScoringForwards = 16; // Scoring passes on the readout panel in all.
    private const int PlannedTrainingForwardLimit = 68; // The upper limit of the training forward passes.
    private const int PlannedTrainingBackwardLimit = 36; // The upper limit of the training backward passes.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _sftUpdates; // How many ordinary optimizer updates were actually performed.
    private static int _dpoUpdates; // How many steps of preference training were actually performed.
    private static int _pairPresentations; // How many pair presentations the trainers actually received.
    private static int _generations; // How many generations were actually performed on the panel.
    private static int _scoringForwards; // How many scoring passes were actually performed on the panel.
    private static int _sftStarted;
    private static long _dpoPolicyForwards, _dpoReferenceForwards, _dpoBackwards, _dpoOptimizerCalls;
    private static string _stage = "preparation";
    private static readonly List<object> DpoObservations = [];
    private static readonly List<object> SftObservations = [];
    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings for writing the readings.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main()
    {
        // Refusal precedes the failure writer, including when called directly as a DLL.
        if (File.Exists(ResultRoot + "/status.json") || File.Exists(ResultRoot + "/runtime.claim"))
        {
            Console.Error.WriteLine("P0201_EXISTING_RESULT_REQUIRES_EXPLICIT_STAGE_CONTINUATION");
            return 3;
        }
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        try
        {
            using var claim = new FileStream(ResultRoot + "/runtime.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(claim);
            writer.WriteLine($"pid={Environment.ProcessId}; started={DateTimeOffset.UtcNow:O}");
        }
        catch (IOException error)
        {
            Console.Error.WriteLine("P0201_RUNTIME_CLAIM_REFUSED:" + error.Message);
            return 3;
        }
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("TERMINAL_FAILED", error.GetType().Name, error.Message, null); // The acceptance document records the refusal.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the check of the inputs, the restoration of the start, two arms, the readings.</summary>
    private static int Execute()
    {
        FreezeRecipe(); // Actual host/bridge/config provenance exists before the first model call.
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        var inputs = new (string Name, string Path, string Expected)[] // The five inputs whose fingerprints the passport assigned.
        {
            ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256), // The weights of the trained starting point.
            ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256), // The moments and the step counter of the optimizer.
            ("S0.rng.json", Bundle + "/S0.rng.json", RandomSha256), // The snapshot of the random number generator state.
            ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256), // The declaration of the byte vocabulary.
            ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256) // The bytes of the training rows.
        };
        var manifest = new List<object>(inputs.Length); // The inventory of the inputs for the machine file of readings.
        foreach (var (name, path, expected) in inputs) // Each input is read and compared separately.
        {
            if (!File.Exists(path)) throw new InvalidOperationException("P0201_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            manifest.Add(new { name, path, expected_sha256 = expected, actual_sha256 = actual, matches = actual == expected }); // The inventory row.
            if (actual != expected) throw new InvalidOperationException("P0201_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        Say("все пять входов совпали с объявленными отпечатками");

        // ── 2. The training and exam rows ───────────────────────────────────────────
        var trainRows = File.ReadAllLines(Bundle + "/data.source.jsonl") // The training rows are taken exactly from the bytes of the set.
            .Where(line => !string.IsNullOrWhiteSpace(line)) // Empty lines of the file are skipped.
            .Select(line => JsonDocument.Parse(line).RootElement) // Each line is a separate record.
            .Select(row => (
                Id: row.GetProperty("id").GetString()!, // The identifying name of the row.
                Prompt: row.GetProperty("prompt").GetString()!, // The prompt of the row.
                Answer: row.GetProperty("answer").GetString()!)) // The right answer of the row.
            .ToArray();
        if (trainRows.Length != 2) throw new InvalidOperationException("P0201_TRAIN_SIZE:" + trainRows.Length); // There are exactly two training rows.

        var rejectedFor = new Dictionary<string, string> { ["T1"] = "-", ["T2"] = "+" }; // The rejected side of each training pair.
        var exam = new (string Id, string Prompt, string Answer)[] // The held-out exam rows from the passport.
        {
            ("E1", "C# result sign: 8-3 =", "+"), // A positive difference.
            ("E2", "C# result sign: 3-8 =", "-") // A negative difference.
        };
        var panel = trainRows.Select(row => (row.Id, row.Prompt, row.Answer, Retention: true)) // The training rows are checked for retention.
            .Concat(exam.Select(row => (row.Id, row.Prompt, row.Answer, Retention: false))) // The exam rows are new.
            .ToArray(); // The readout panel of four rows, one and the same in all the captures.

        // ── 3. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json"))) // The codec declaration is read as it is.
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256")) // A different codec would mean different material.
                throw new InvalidOperationException("P0201_UNEXPECTED_CODEC:" + codec);
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the host of the experiment.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        if (!File.Exists(adapterPath)) throw new InvalidOperationException("P0201_TOKENIZER_ADAPTER_MISSING");
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0201_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in new[] { "C# result sign: 9-4 =", "+", "-" }) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected)) // A divergence would mean a different codec.
                throw new InvalidOperationException("P0201_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        Say("переходник словаря проверен: номера токенов равны байтам UTF-8");

        // ── 4. The numeric configuration of the model from the description of the set ──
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
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json")) // The generator snapshot from the set.
            ?? throw new InvalidOperationException("P0201_RANDOM_STATE_UNREADABLE");
        var portableOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin")) // The portable optimizer state from the set.
            ?? throw new InvalidOperationException("P0201_OPTIMIZER_STATE_UNREADABLE");
        if (portableOptimizer.Step != SharedOptimizerStep) // The step number must be exactly the one declared by the set.
            throw new InvalidOperationException("P0201_OPTIMIZER_STEP_UNEXPECTED:" + portableOptimizer.Step);
        var nativeSeeds = new LoraPairRandomSeedAuthority(SeedLora, Stream, "rms-row-reduce-probe-ref-v1");
        var nativeTopology = LoraRandomStateIdentity.ComputeTopologySha256(config, lora, nativeSeeds);
        var nativeLora = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, nativeSeeds);

        // ── 5. Restoring an independent copy of the saved start ─────────────────────
        // Each call gives a SEPARATE model: its own weights, its own optimizer with moments
        // and the step counter 400, its own restored generator state.
        LlmModel RestoreStart(out AdamW optimizer)
        {
            LlmModel model; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
            LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and the same stream.
            model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
            optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // An optimizer with exactly the same settings as in the set.
            if (!optimizer.TryImportPortableState(AdapterBindings(model), portableOptimizer)) // The moments and the step counter are carried over by the parameter names.
                throw new InvalidOperationException("P0201_OPTIMIZER_IMPORT_REFUSED");
            model.RestoreRandomState(randomSnapshot, new LlmModelRandomStateIdentity(topologySha, loraSha)); // The generator state is restored with a check of the identifiers.
            return model; // The ready independent copy of the saved start.
        }

        Say("восстановление четырёх независимых копий сохранённого старта (политика A, политика B, эталон A, эталон B)");
        var policyA = RestoreStart(out var optimizerA); // The trainable model of arm A.
        var policyB = RestoreStart(out var optimizerB); // The trainable model of arm B.
        var referenceA = RestoreStart(out _); // The unchanged reference of arm A: this is the original S0.
        var referenceB = RestoreStart(out _); // The unchanged reference of arm B: this is the same original S0.
        foreach (var model in new[] { referenceA, referenceB }) // Both references are frozen before any training.
            foreach (var parameter in model.Parameters()) parameter.Value.RequiresGrad = false;

        var startHash = ParametersHash(policyA.Parameters()); // The fingerprint of all the numbers of the restored start.
        if (ParametersHash(policyB.Parameters()) != startHash) throw new InvalidOperationException("P0201_ARM_START_DIFFERS"); // The arms must start from one state.
        if (ParametersHash(referenceA.Parameters()) != startHash) throw new InvalidOperationException("P0201_REFERENCE_A_DIFFERS"); // Reference A must be the same S0.
        if (ParametersHash(referenceB.Parameters()) != startHash) throw new InvalidOperationException("P0201_REFERENCE_B_DIFFERS"); // Reference B must be the same S0.
        var optimizerStartHash = OptimizerHash(optimizerA.ExportPortableState(AdapterBindings(policyA))); // The fingerprint of the restored optimizer moments.
        if (OptimizerHash(optimizerB.ExportPortableState(AdapterBindings(policyB))) != optimizerStartHash) throw new InvalidOperationException("P0201_ARM_OPTIMIZER_DIFFERS"); // The moments must match.
        var trainableCount = policyA.Parameters().Count(p => p.Value.RequiresGrad); // How many arrays may be changed.
        var frozenCount = policyA.Parameters().Count(p => !p.Value.RequiresGrad); // How many arrays are frozen.
        if (trainableCount == 0 || frozenCount == 0) throw new InvalidOperationException("P0201_NO_TRAINABLE_SPLIT"); // Without both sets training is impossible.
        Say($"старт восстановлен: отпечаток весов {startHash[..16]}…, шаг оптимизатора {portableOptimizer.Step}, обучаемых массивов {trainableCount}, замороженных {frozenCount}");
        if (trainableCount != 4) throw new InvalidOperationException("P0201_TRAINABLE_KEYS");
        if (panel.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != 4 ||
            trainRows[0] != ("T1", "C# result sign: 9-4 =", "+") ||
            trainRows[1] != ("T2", "C# result sign: 4-9 =", "-"))
            throw new InvalidOperationException("P0201_PANEL_OR_TRAIN_CONTENT");
        // Capture the same RNG values under the current experiment's native identity.
        var stateA = SaveAndReadState("state-A400", policyA, optimizerA, nativeTopology, nativeLora);
        var stateB = SaveAndReadState("state-B400", policyB, optimizerB, nativeTopology, nativeLora);
        _stage = "before-panels";
        WriteStatus("RUNNING", null, "полный S400 сохранён и прочитан обратно", null);

        // ── 6. The readout panel: one and the same for all four captures ────────────
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusId = Ids("+")[0]; // The token number of the preferred sign.
        var minusId = Ids("-")[0]; // The token number of the rejected sign.

        (float LogPlus, float LogMinus) Scores(LlmModel model, string prompt) // One conditional scoring pass per prompt.
        {
            CheckTime();
            var ids = Ids(prompt); // The prompt in token numbers.
            var input = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length)); // The input as one sequence.
            _scoringForwards++; // The counter of scoring passes grows by one.
            var logits = model.Forward(input, training: false); // A forward pass without training.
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
            foreach (var (id, prompt, answer, retention) in panel) // The order of the panel rows is always one and the same.
            {
                CheckTime();
                _generations++; // The counter of generations grows by one.
                var receipt = generator.GenerateDetailed(prompt, 1, 0f, 0, 1f, 62001, null, CancellationToken.None); // One token, without a random choice, the end marker is not set.
                var produced = receipt.Text.Length > prompt.Length ? receipt.Text[prompt.Length..] : receipt.Text; // Only the appended part is taken from the full text.
                var (logPlus, logMinus) = Scores(model, prompt); // The log-probabilities on the same prompt.
                rows.Add(new PanelRow(id, prompt, answer, retention, produced, produced == answer, logPlus, logMinus, receipt.StopReason)); // The row of the reading.
            }
            return rows; // The ready capture of the panel.
        }

        Say("снятие панели на сохранённом старте для обоих плеч");
        var beforeA = Readout(policyA); // Capture A before the intervention: this is the state of the saved start.
        WriteText(ResultRoot + "/before-A.json", JsonSerializer.Serialize(beforeA, Json));
        var beforeB = Readout(policyB); // Capture B before the intervention: the very same state, measured separately.
        WriteText(ResultRoot + "/before-B.json", JsonSerializer.Serialize(beforeB, Json));
        var startPanelsEqual = PanelsEqual(beforeA, beforeB); // The equality of the captures confirms an equal start without extra passes.
        if (!startPanelsEqual) throw new InvalidOperationException("P0201_START_PANEL_DIFFERS"); // Different readings with the same weights would be a measurement error.
        if (!beforeA.Single(x => x.Id == "T1").Correct || !beforeB.Single(x => x.Id == "T1").Correct)
            throw new InvalidOperationException("P0201_UNQUALIFIED_T1_START");
        Say($"старт обоих плеч одинаков: верных строк {beforeA.Count(r => r.Correct)} из {beforeA.Count}");

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "S0", // The designation of the state: the saved start.
            weights_sha256 = startHash, // The fingerprint of the model's numbers at the start.
            optimizer_state_sha256 = optimizerStartHash, // The fingerprint of the optimizer moments at the start.
            optimizer_step = portableOptimizer.Step, // The optimizer step number at the start.
            start_panels_identical = startPanelsEqual, // The confirmation that the starting readings are equal.
            arm_a = beforeA, // The full capture of arm A.
            arm_b = beforeB // The full capture of arm B.
        }, Json));

        // ── 7. The material of the preference training pairs: one and the same for both arms ──
        var pairs = trainRows.Select(row => new P0201PreferencePairMaterial( // The pair is built from the same training row.
            "P0201-" + row.Id, // The identifying name of the lesson.
            row.Prompt, // The prompt of the lesson.
            row.Answer, // The preferred side is the right sign.
            rejectedFor[row.Id], // The rejected side is the opposite sign.
            "csharp-result-sign", // The domain of the pair.
            Sha(Encoding.UTF8.GetBytes(row.Prompt + "\u001e" + row.Answer + "\u001e" + rejectedFor[row.Id])))) // The real fingerprint of the bytes of this pair.
            .ToList();

        // ── 8. Arm A: preference training straight from the saved start ─────────────
        Say($"плечо A: {DpoUpdatesPerArm} шага обучения предпочтению прямо из сохранённого старта");
        var referenceHashBeforeA = ParametersHash(referenceA.Parameters()); // The fingerprint of reference A before the arm.
        _stage = "DPO-A";
        var armA = RunArm(policyA, referenceA, tokenizer, lora, pairs, "A", stateA);
        var referenceHashAfterA = ParametersHash(referenceA.Parameters()); // The fingerprint of reference A after the arm.
        if (referenceHashAfterA != referenceHashBeforeA) throw new InvalidOperationException("P0201_REFERENCE_A_MUTATED"); // The reference must stay unchanged.
        var hashAfterA = ParametersHash(policyA.Parameters()); // The fingerprint of policy A after the arm.
        var afterA = Readout(policyA); // The final panel capture of arm A.
        ValidatePanel(beforeA, afterA);
        WriteText(ResultRoot + "/after-A.json", JsonSerializer.Serialize(afterA, Json));
        _stage = "SFT-B";
        WriteStatus("RUNNING", null, "A400→404 и панель A сохранены", null);

        // ── 9. Arm B: first four ordinary lessons, then the same preference steps ───
        Say($"плечо B: {SftSequencesB} обычных урока по расписанию T1, T2, T1, T2");
        var sftTrainer = new Trainer(new TrainingConfig // The ordinary next-token teacher with a constant rate.
        {
            BatchSize = 1, // One sequence per step.
            SeqLen = config.ContextLen, // The window length matches the model.
            WarmupSteps = 0, // There is no warm-up of the rate.
            TotalSteps = SharedOptimizerStep + SftSequencesB, // The continuation of the set's schedule: steps 401..404.
            MaxLr = SftLearningRate, // The constant learning rate.
            MinLr = SftLearningRate, // The same value from below: the schedule is constant.
            GradAccumSteps = 1, // There is no gradient accumulation.
            GradClipNorm = 1f, // The clipping of the gradient length.
            WeightDecay = 0f // There is no weight decay.
        });
        var sftSchedule = new[] { trainRows[0], trainRows[1], trainRows[0], trainRows[1] }; // The schedule T1, T2, T1, T2.
        var sftLosses = new List<float>(SftSequencesB); // The losses of each ordinary lesson.
        var sftStepBefore = optimizerB.ExportPortableState(AdapterBindings(policyB)).Step; // The optimizer step number of arm B before the ordinary lessons.
        var sftWatch = Stopwatch.StartNew();
        var sftCpu = process.TotalProcessorTime;
        var sftAllocated = GC.GetTotalAllocatedBytes(false);
        foreach (var row in sftSchedule) // Each lesson is one sequence of the prompt plus the answer.
        {
            CheckTime();
            var ids = Ids(row.Prompt + row.Answer); // The sequence in token numbers.
            _sftStarted++;
            sftLosses.Add(sftTrainer.TrainSupervisedNextTokenStep(policyB, optimizerB, ids, 1f)); // One real step of ordinary training with weight 1.
            _sftUpdates++; // The counter of ordinary updates grows by one.
            stateB = SaveAndReadState("state-B" + (400 + _sftUpdates), policyB, optimizerB, nativeTopology, nativeLora);
            SftObservations.Add(new { row.Id, input_optimizer_step = 399 + _sftUpdates,
                output_optimizer_step = stateB.Optimizer.Step, loss = sftLosses[^1],
                sequence_tokens = ids.Length, target_tokens = ids.Length - 1, stateB.Directory });
            WriteText(ResultRoot + "/sft-steps.json", JsonSerializer.Serialize(SftObservations, Json));
            WriteStatus("RUNNING", null, "сохранён полный B" + stateB.Optimizer.Step, null);
            Say($"плечо B: обычный урок {_sftUpdates} из {SftSequencesB} на строке {row.Id}, потеря {sftLosses[^1]:F6}");
        }
        var sftStepAfter = optimizerB.ExportPortableState(AdapterBindings(policyB)).Step; // The optimizer step number of arm B after the ordinary lessons.
        var hashAfterSftB = ParametersHash(policyB.Parameters()); // The fingerprint of policy B after the ordinary lessons.
        sftWatch.Stop();
        var sftCost = new { wall_ms = sftWatch.Elapsed.TotalMilliseconds,
            cpu_ms = (process.TotalProcessorTime - sftCpu).TotalMilliseconds,
            allocated_bytes = GC.GetTotalAllocatedBytes(false) - sftAllocated,
            scope = "four SFT calls plus per-step state persistence/readback; not the training kernel alone" };
        WriteText(ResultRoot + "/sft-cost.json", JsonSerializer.Serialize(sftCost, Json));
        if (hashAfterSftB == startHash) throw new InvalidOperationException("P0201_SFT_CHANGED_NOTHING"); // The training must change the numbers.
        Say($"плечо B: обычные уроки закончены, шаг оптимизатора {sftStepBefore} -> {sftStepAfter}, отпечаток весов {hashAfterSftB[..16]}…");

        Say($"плечо B: {DpoUpdatesPerArm} шага обучения предпочтению, эталон остаётся исходным сохранённым стартом");
        var referenceHashBeforeB = ParametersHash(referenceB.Parameters()); // The fingerprint of reference B before the preference steps.
        _stage = "DPO-B";
        var armB = RunArm(policyB, referenceB, tokenizer, lora, pairs, "B", stateB);
        var referenceHashAfterB = ParametersHash(referenceB.Parameters()); // The fingerprint of reference B after the preference steps.
        if (referenceHashAfterB != referenceHashBeforeB) throw new InvalidOperationException("P0201_REFERENCE_B_MUTATED"); // The reference must stay unchanged.
        if (referenceHashAfterB != startHash) throw new InvalidOperationException("P0201_REFERENCE_B_NOT_S0"); // The reference must be exactly the original start.
        var hashAfterB = ParametersHash(policyB.Parameters()); // The fingerprint of policy B after the whole arm.
        var afterB = Readout(policyB); // The final panel capture of arm B.
        ValidatePanel(beforeB, afterB);
        WriteText(ResultRoot + "/after-B.json", JsonSerializer.Serialize(afterB, Json));
        if (_sftUpdates != 4 || _dpoUpdates != 8 || _pairPresentations != 16 || _generations != 16 || _scoringForwards != 16 ||
            _sftStarted + _dpoPolicyForwards + _dpoReferenceForwards > 68 || _sftStarted + _dpoBackwards > 36 ||
            armA.Outcome.OptimizerStepBefore != 400 || armA.Outcome.OptimizerStepAfter != 404 ||
            armB.Outcome.OptimizerStepBefore != 404 || armB.Outcome.OptimizerStepAfter != 408)
            throw new InvalidOperationException("P0201_BUDGET_OR_CONTINUATION");
        _stage = "reporting";

        // ── 10. The summary of the readings ─────────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the whole run.
        process.Refresh(); // The process values are refreshed before the memory peak is read.
        var peakBytes = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            arm_a = new
            {
                design = "обучение предпочтению сразу из сохранённого старта", // What arm A does.
                sft_sequences = 0, // Arm A has no ordinary lessons.
                dpo_updates = armA.Outcome.StepMetrics.Count, // How many preference steps were performed.
                pair_presentations = armA.Outcome.PairPresentations, // How many pair presentations the trainer received.
                dpo_optimizer_step_before = armA.Outcome.OptimizerStepBefore, // The preference step counter before the arm.
                dpo_optimizer_step_after = armA.Outcome.OptimizerStepAfter, // The preference step counter after the arm.
                mutation_admission_issued = armA.Outcome.MutationAdmissionIssued, // The permit for changes is issued.
                trainer_created = armA.Outcome.TrainerCreated, // The real trainer is created.
                allowed_parameter_count = armA.Outcome.AllowedParameterCount, // How many parameters may be changed.
                pair_digests = armA.Outcome.PairDigests, // The fingerprints of the checked pair material.
                checkpoint_directory = armA.Outcome.CheckpointDirectory, // Where the checkpoints are put.
                step_metrics = armA.Steps, // The metrics of each preference step.
                weights_sha256_after = hashAfterA, // The fingerprint of the weights after the arm.
                reference_sha256_before = referenceHashBeforeA, // The fingerprint of the reference before the arm.
                reference_sha256_after = referenceHashAfterA, // The fingerprint of the reference after the arm.
                wall_ms = armA.WallMs // The time of the arm without the panel captures.
            },
            arm_b = new
            {
                design = "четыре обычных урока T1,T2,T1,T2, затем те же шаги обучения предпочтению", // What arm B does.
                sft_sequences = _sftUpdates, // How many ordinary lessons were performed.
                sft_schedule = sftSchedule.Select(row => row.Id).ToArray(), // The order of the ordinary lessons.
                sft_learning_rate = SftLearningRate, // The constant rate of the ordinary training.
                sft_losses = sftLosses, // The loss of each ordinary lesson.
                sft_optimizer_step_before = sftStepBefore, // The ordinary optimizer step counter before the lessons.
                sft_optimizer_step_after = sftStepAfter, // The ordinary optimizer step counter after the lessons.
                weights_sha256_after_sft = hashAfterSftB, // The fingerprint of the weights after the ordinary lessons.
                dpo_updates = armB.Outcome.StepMetrics.Count, // How many preference steps were performed.
                pair_presentations = armB.Outcome.PairPresentations, // How many pair presentations the trainer received.
                dpo_optimizer_step_before = armB.Outcome.OptimizerStepBefore, // The preference step counter before the arm.
                dpo_optimizer_step_after = armB.Outcome.OptimizerStepAfter, // The preference step counter after the arm.
                mutation_admission_issued = armB.Outcome.MutationAdmissionIssued, // The permit for changes is issued.
                trainer_created = armB.Outcome.TrainerCreated, // The real trainer is created.
                allowed_parameter_count = armB.Outcome.AllowedParameterCount, // How many parameters may be changed.
                pair_digests = armB.Outcome.PairDigests, // The fingerprints of the checked pair material.
                checkpoint_directory = armB.Outcome.CheckpointDirectory, // Where the checkpoints are put.
                step_metrics = armB.Steps, // The metrics of each preference step.
                weights_sha256_after = hashAfterB, // The fingerprint of the weights after the whole arm.
                reference_sha256_before = referenceHashBeforeB, // The fingerprint of the reference before the preference steps.
                reference_sha256_after = referenceHashAfterB, // The fingerprint of the reference after the preference steps.
                wall_ms = armB.WallMs // The time of arm B's preference steps.
            }
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            arm_a = new { stage = "A-DPO4", weights_sha256 = hashAfterA, rows = afterA }, // The final capture of arm A.
            arm_b = new { stage = "B-SFT4-DPO4", weights_sha256 = hashAfterB, rows = afterB } // The final capture of arm B.
        }, Json));

        var metrics = new
        {
            experiment = "P02-PRIMARY-01", // The name of the experiment.
            factor = "предварительное обычное обучение перед одинаковым обучением предпочтению", // The only distinguishing factor.
            domain = "знак результата целочисленной разности в C#", // The domain topic of the training.
            start = new
            {
                bundle = Bundle, // Where the saved start is taken from.
                weights_sha256 = WeightsSha256, // The declared fingerprint of the start's weights.
                optimizer_step = portableOptimizer.Step, // The optimizer step number of the start.
                random_state_step = randomSnapshot.RandomStateStep, // The step number of the generator snapshot.
                restored_weights_sha256 = startHash, // The actual fingerprint of the restored numbers.
                arms_start_identical = true // Both arms started from one state.
            },
            budget_planned = new
            {
                optimizer_updates = PlannedOptimizerUpdates, // The assigned total number of optimizer updates.
                dpo_pair_presentations = PlannedPairPresentations, // The assigned number of pair presentations.
                sft_sequences = SftSequencesB, // The assigned number of ordinary sequences.
                generations = PlannedGenerations, // The assigned number of generations.
                scoring_forwards = PlannedScoringForwards, // The assigned number of scoring passes.
                training_forward_limit = PlannedTrainingForwardLimit, // The limit of the training forward passes.
                training_backward_limit = PlannedTrainingBackwardLimit // The limit of the training backward passes.
            },
            budget_actual = new
            {
                optimizer_updates = _sftUpdates + _dpoUpdates, // The actual total number of optimizer updates.
                sft_updates = _sftUpdates, // The actual number of ordinary updates.
                dpo_updates = _dpoUpdates, // The actual number of preference steps.
                dpo_pair_presentations = _pairPresentations, // The actual number of pair presentations.
                generations = _generations, // The actual number of generations.
                scoring_forwards = _scoringForwards,
                sft_calls_started = _sftStarted,
                sft_forward_backward_calls_structural = _sftUpdates,
                generation_forward_calls_structural = _generations,
                dpo_policy_forwards_measured = _dpoPolicyForwards,
                dpo_reference_forwards_measured = _dpoReferenceForwards,
                dpo_backwards_measured = _dpoBackwards,
                dpo_optimizer_calls_measured = _dpoOptimizerCalls,
                all_forward_mixed_evidence = _sftUpdates + _dpoPolicyForwards + _dpoReferenceForwards + _generations + _scoringForwards,
                all_backward_mixed_evidence = _sftUpdates + _dpoBackwards
            },
            historical_cost_not_repeated = new { original_attempt_sft_updates = 4, original_attempt_dpo_updates = 8, common_bootstrap_new_updates = 0 },
            sft_cost = sftCost,
            dpo_observations = DpoObservations,
            state_semantics = "DPO metrics are evaluated on INPUT states A400..403/B404..407; publication is OUTPUT A401..404/B405..408",
            panel = new
            {
                rows = panel.Select(row => new { row.Id, row.Prompt, gold = row.Answer, retention_row = row.Retention }).ToArray(), // The composition of the panel.
                generation = new { max_new_tokens = 1, temperature = 0f, top_k = 0, top_p = 1f, verified_eos = (int?)null, seed = 62001 } // The generation settings.
            },
            // The common definitions of the metrics: the reader must not have to guess what
            // each number means and must not take one quantity for another.
            // The record is assembled by one common method that is called both by this host of the experiment
            // and by the check: otherwise not one check of the inner builder catches an error
            // of the outer writer. Each quantity here has a full passport:
            // the unit of observation, the numerator, the denominator, the weights, the aggregator, the phase and the sources.
            metric_definitions = PreferenceSeparationReport.BuildMetricDefinitions(),
            arm_a = ArmSummary(beforeA, afterA, armA, rejectedFor), // The summary of arm A.
            arm_b = ArmSummary(beforeB, afterB, armB, rejectedFor), // The summary of arm B.
            difference = new
            {
                correct_after_arm_a = afterA.Count(r => r.Correct), // Right rows of arm A after.
                correct_after_arm_b = afterB.Count(r => r.Correct), // Right rows of arm B after.
                correct_delta_b_minus_a = afterB.Count(r => r.Correct) - afterA.Count(r => r.Correct), // The difference in the number of right rows.
                first_dpo_loss_arm_a = armA.Steps[0].Loss, // The first preference loss of arm A.
                first_dpo_loss_arm_b = armB.Steps[0].Loss, // The first preference loss of arm B.
                last_dpo_loss_arm_a = armA.Steps[^1].Loss, // The last preference loss of arm A.
                last_dpo_loss_arm_b = armB.Steps[^1].Loss, // The last preference loss of arm B.
                last_reward_margin_arm_a = armA.Steps[^1].RewardMargin, // The last reward margin of arm A.
                last_reward_margin_arm_b = armB.Steps[^1].RewardMargin, // The last reward margin of arm B.
                // The gain of the reward margin over the observed intervals of the preference
                // training itself: the last margin minus the first. This is the part that
                // belongs to the preference steps themselves and not to the preliminary ordinary lessons.
                dpo_interval_gain_arm_a = armA.Steps[^1].RewardMargin - armA.Steps[0].RewardMargin, // The gain of arm A.
                dpo_interval_gain_arm_b = armB.Steps[^1].RewardMargin - armB.Steps[0].RewardMargin, // The gain of arm B.
                // The comparison of these gains is a small local useful effect of the observed
                // section of preference training. It is saved as it is and does not turn
                // automatically into a general conclusion about the benefit of the preliminary lessons.
                dpo_interval_gain_b_over_a = PreferenceSeparationReport.DescribeRelativeGain(
                    armA.Steps[^1].RewardMargin - armA.Steps[0].RewardMargin, // The base of the comparison: the gain of arm A.
                    armB.Steps[^1].RewardMargin - armB.Steps[0].RewardMargin, // The compared value: the gain of arm B.
                    "прирост запаса вознаграждения за наблюдаемые интервалы обучения предпочтению"),
                // The ratio of the first margins is not converted into a percentage: in arm A the first
                // margin equals zero by construction, because there the policy and the reference still
                // match bit for bit. The protection of the base returns an honest refusal instead of a number.
                first_reward_margin_b_over_a = PreferenceSeparationReport.DescribeRelativeGain(
                    armA.Steps[0].RewardMargin, // The base of the comparison: the first margin of arm A.
                    armB.Steps[0].RewardMargin, // The compared value: the first margin of arm B.
                    "первый запас вознаграждения плеча"),
                // The ratio of the last margins also contains the effect of the preliminary ordinary
                // lessons, so it is not a speed-up of the preference training itself.
                last_reward_margin_b_over_a = PreferenceSeparationReport.DescribeRelativeGain(
                    armA.Steps[^1].RewardMargin, // The base of the comparison: the last margin of arm A.
                    armB.Steps[^1].RewardMargin, // The compared value: the last margin of arm B.
                    "последний запас вознаграждения плеча; содержит эффект предварительных обычных уроков"),
                extra_cost_of_arm_b = new
                {
                    extra_optimizer_updates = _sftUpdates, // The additional optimizer updates of arm B.
                    extra_training_sequences = _sftUpdates, // The additional training sequences.
                    note = "полная вычислительная цена плеч не равна: сравнение идёт при равном числе шагов предпочтения" // A direct warning of the passport.
                }
            },
            cost = new
            {
                wall_ms_total = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_ms_total = cpuMs, // The processor time of the run.
                peak_working_set_bytes = peakBytes, // The working set peak of the process.
                wall_ms_arm_a_training = armA.WallMs, // The training time of arm A.
                wall_ms_arm_b_sft = armB.SftWallMs, // The time of arm B's ordinary lessons; empty when it was not measured, because zero would be untrue here.
                wall_ms_arm_b_sft_measured = armB.SftWallMs is not null, // A direct mark: whether this time was measured or not.
                wall_ms_arm_b_sft_unknown_reason = armB.SftWallMsUnknownReason, // The human-readable reason why it is unknown; empty when the time is measured.
                wall_ms_arm_b_dpo = armB.WallMs // The time of arm B's preference steps.
            },
            model_layers = new
            {
                total_parameter_arrays = policyA.Parameters().Count(), // Number arrays in the model in all.
                trainable_parameter_arrays = trainableCount, // How many arrays may be changed.
                frozen_parameter_arrays = frozenCount, // How many arrays are frozen.
                transformer_blocks = policyA.Blocks.Count, // How many blocks the model has.
                unit_flow_levels = "не применяется: опыт работает прямым вызовом тренеров, уровни Unit/Flow не задействованы" // An honest mark.
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The machine metrics as a separate file.
        WriteText(Path.Combine(ResultRoot, "input-manifest.json"), JsonSerializer.Serialize(new { bundle = Bundle, inputs = manifest }, Json)); // The inventory of the inputs.

        Say($"A: верных {beforeA.Count(r => r.Correct)} -> {afterA.Count(r => r.Correct)}; B: верных {beforeB.Count(r => r.Correct)} -> {afterB.Count(r => r.Correct)}");
        Say($"обновлений оптимизатора всего {_sftUpdates + _dpoUpdates} из назначенных {PlannedOptimizerUpdates}; предъявлений пар {_pairPresentations} из {PlannedPairPresentations}");
        WriteStatus("TERMINAL_OK", null, "оба плеча выполнены полностью; панель снята четыре раза", metrics); // The acceptance document records the success.
        Say($"готово за {Watch.Elapsed.TotalSeconds:F1} с");
        return 0; // A zero exit code: the experiment took place.
    }

    /// <summary>One real training transition of an arm through the product's admission bridge.</summary>
    private static ArmResult RunArm(LlmModel policy, LlmModel reference, BpeTokenizer tokenizer, LoraConfig lora,
        IReadOnlyList<P0201PreferencePairMaterial> pairs, string arm, SavedState state)
    {
        var seeds = new LoraPairRandomSeedAuthority(SeedLora, Stream, "rms-row-reduce-probe-ref-v1"); // The seed authority: the stream of the policy and a separate stream of the reference.
        var checkpointDirectory = Path.Combine(ResultRoot, "dpo-arm-" + arm); // The checkpoint folder of this arm.
        var watch = Stopwatch.StartNew(); // The time of this training transition only.
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(1, 1200 - Watch.Elapsed.TotalSeconds)));
        var outcome = P0201DpoAdmissionBridge.RunArmPreferenceUpdates( // The lawful entry point to the real preference trainer.
            policy, reference, tokenizer, lora, seeds, pairs, DpoUpdatesPerArm,
            P0201DpoAdmissionBridge.ExperimentId + ":optimizer-handoff-repair-2026-10-28:arm-" + arm,
            checkpointDirectory, state.Directory, state.Optimizer, state.Random,
            observation =>
            {
                _dpoPolicyForwards += observation.Timing.PolicyForward.CompletedCalls;
                _dpoReferenceForwards += observation.Timing.ReferenceForward.CompletedCalls;
                _dpoBackwards += observation.Timing.Backward.CompletedCalls;
                _dpoOptimizerCalls += observation.Timing.ApplyOptimizer.CompletedCalls;
                if (observation.Metrics is not null) { _dpoUpdates++; _pairPresentations += pairs.Count; }
                var record = new { arm, observation, metrics_state = "input_optimizer_step", checkpoint_state = "output_optimizer_step" };
                DpoObservations.Add(record);
                WriteText(ResultRoot + $"/dpo-{arm}-{observation.Update}.json", JsonSerializer.Serialize(record, Json));
                WriteStatus("RUNNING", null, $"{arm}: DPO {observation.InputOptimizerStep}→{observation.OutputOptimizerStep}", null);
            }, deadline.Token);
        watch.Stop(); // The measurement is finished before any processing of the outcome.
        if (!outcome.IsSuccess || outcome.Value is null) // A refusal of the admission chain is not hidden and does not turn into zero.
            throw new InvalidOperationException("P0201_ARM_REFUSED:" + arm + ":" + outcome.ErrorCode + ":" + outcome.ErrorMessage);
        var value = outcome.Value; // The outcome of the arm: the counters, the fingerprints and the metrics of each step.
        if (value.OptimizerStepAfter - value.OptimizerStepBefore != DpoUpdatesPerArm) // The trainer's counter must grow by exactly the number of steps.
            throw new InvalidOperationException($"P0201_DPO_STEP_COUNTER:{arm}:{value.OptimizerStepBefore}->{value.OptimizerStepAfter}");
        var steps = value.StepMetrics.Select((row, index) => new StepRow(index + 1, row.Loss, row.ChosenReward, // The metrics of a step in a human-readable form.
            row.RejectedReward, row.RewardMargin, row.Accuracy, // The historical field name is carried over without changing the value.
            row.ReferenceRelativeImprovementRate, // The same number under an explicit name: the share of the PAIRS of this step that improved relative to the reference.
            row.ObjectiveVersion ?? "не сообщено тренером")).ToList();
        foreach (var row in steps) // Each step is named in the log on a separate line.
            Say($"плечо {arm}: шаг предпочтения {row.Step} из {DpoUpdatesPerArm}, потеря {row.Loss:F6}, запас вознаграждения {row.RewardMargin:F6}");
        // The time of the ordinary lessons is unknown here, and this is written as an empty
        // value with a reason: zero would be a claim of instantaneous training.
        return new ArmResult(value, steps, watch.Elapsed.TotalMilliseconds, null,
            "не измерено: обычные уроки плеча B выполняются вне этого учебного перехода, и отдельный секундомер вокруг них в этом прогоне не включался; ноль здесь означал бы измеренное нулевое время, поэтому записано пустое значение");
    }

    /// <summary>The conversion of a panel capture into observations for the builder of the separated readings.</summary>
    private static IReadOnlyList<PanelObservation> Observations(List<PanelRow> readout)
        => readout.Select(row => new PanelObservation
        {
            RowId = row.Id, // The name of the panel row.
            Gold = row.Gold, // The right answer of the row.
            Produced = row.Produced, // What the model actually output.
            TrainingRow = row.RetentionRow, // The training rows of the panel are marked as retention.
            LogProbabilityOfPlus = row.LogPlus, // The log-probability of the sign "+".
            LogProbabilityOfMinus = row.LogMinus // The log-probability of the sign "-".
        }).ToArray();

    /// <summary>The summary of one arm: what was on the panel before and what it became after.</summary>
    private static object ArmSummary(List<PanelRow> before, List<PanelRow> after, ArmResult arm,
        IReadOnlyDictionary<string, string> rejectedFor) => new
    {
        correct_before = before.Count(r => r.Correct), // Right rows before.
        correct_after = after.Count(r => r.Correct), // Right rows after.
        retention_correct_before = before.Count(r => r.RetentionRow && r.Correct), // Right training rows before.
        retention_correct_after = after.Count(r => r.RetentionRow && r.Correct), // Right training rows after.
        exam_correct_before = before.Count(r => !r.RetentionRow && r.Correct), // Right held-out rows before.
        exam_correct_after = after.Count(r => !r.RetentionRow && r.Correct), // Right held-out rows after.
        rows = after.Select(row => new
        {
            row.Id, // The name of the panel row.
            gold = row.Gold, // The right answer.
            produced_before = before.First(x => x.Id == row.Id).Produced, // What the model output before.
            produced_after = row.Produced, // What the model outputs after.
            log_p_plus_before = before.First(x => x.Id == row.Id).LogPlus, // The log-probability of the plus before.
            log_p_plus_after = row.LogPlus, // The same quantity after.
            log_p_minus_before = before.First(x => x.Id == row.Id).LogMinus, // The log-probability of the minus before.
            log_p_minus_after = row.LogMinus // The same quantity after.
        }).ToArray(),
        dpo_step_metrics = arm.Steps, // The metrics of all the preference steps of this arm.
        // The quantities that were formerly called by the one word "accuracy" and then by the one
        // name "the share of improvement relative to the reference" are separated explicitly here: the share
        // of STEPS with a positive mean margin, the mean of the shares of PAIRS over the receipts
        // of the steps, the share of pairs of the final panel, the choice of the side and the actual right answers.
        // The capture "before" is at the same time the capture of the reference: the reference of both arms is
        // the original saved starting point, and its unchanged state is confirmed separately
        // by the fingerprint before and after each arm.
        preference_separation = PreferenceSeparationReport.Build(
            Observations(before), // The observations of the reference: the original saved starting point.
            Observations(after), // The observations of the trained policy at the end of the arm.
            rejectedFor, // The description of the rejected sides of the training pairs.
            arm.Steps.Select(step => (double)step.RewardMargin).ToArray(), // The mean weighted reward margins of all the steps.
            arm.Steps.Select(step => (double)step.ReferenceRelativeImprovementRate).ToArray()) // The shares of PAIRS of each step from its own receipt.
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P02-PRIMARY-01", // The name of the experiment.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = state == "TERMINAL_OK" ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN", // The fitness of the training comparison.
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            sft_updates = _sftUpdates, // How many ordinary updates were performed.
            dpo_updates = _dpoUpdates, // How many preference steps were performed.
            optimizer_updates_total = _sftUpdates + _dpoUpdates, // The total number of optimizer updates.
            dpo_pair_presentations = _pairPresentations, // How many pair presentations the trainers received.
            generations = _generations, // How many generations were performed.
            scoring_forwards = _scoringForwards, // How many scoring passes were performed.
            sft_started = _sftStarted, stage = _stage,
            dpo_policy_forwards_measured = _dpoPolicyForwards, dpo_reference_forwards_measured = _dpoReferenceForwards,
            dpo_backwards_measured = _dpoBackwards, dpo_optimizer_calls_measured = _dpoOptimizerCalls,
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

    /// <summary>
    /// The fingerprint of the optimizer moments and the step counter. The portable state is taken,
    /// because it is the one open to the outside: the internal snapshot is visible only to the training
    /// assembly itself, and the host of the experiment is not its friend.
    /// </summary>
    private static string OptimizerHash(AdamWPortableState state) => Sha(state.ToBytes());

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
        string Produced, bool Correct, float LogPlus, float LogMinus, string StopReason)
    {
        public string Kind => RetentionRow ? "TRAIN_RETENTION" : "EXAM";
        public float LogGold => Gold == "+" ? LogPlus : LogMinus;
        public float GoldMargin => Gold == "+" ? LogPlus - LogMinus : LogMinus - LogPlus;
    }

    private sealed record SavedState(string Directory, AdamWPortableState Optimizer, LlmModelRandomStateSnapshot Random);

    private static SavedState SaveAndReadState(string name, LlmModel model, AdamW optimizer, string topology, string loraIdentity)
    {
        var directory = Path.Combine(ResultRoot, name);
        if (Directory.Exists(directory)) throw new InvalidOperationException("P0201_STATE_ALREADY_EXISTS:" + name);
        Directory.CreateDirectory(directory);
        var state = optimizer.ExportPortableState(AdapterBindings(model));
        var rng = model.CaptureRandomState(topology, loraIdentity, state.Step);
        var parameterHash = ParametersHash(model.Parameters());
        model.SaveCheckpoint(directory + "/weights.bin");
        File.WriteAllBytes(directory + "/optimizer.bin", state.ToBytes());
        WriteText(directory + "/rng.json", JsonSerializer.Serialize(rng, Json));
        model.LoadCheckpoint(directory + "/weights.bin");
        var restoredOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(directory + "/optimizer.bin"))
            ?? throw new InvalidOperationException("P0201_OPTIMIZER_READBACK");
        var restoredRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(directory + "/rng.json"))
            ?? throw new InvalidOperationException("P0201_RNG_READBACK");
        if (!optimizer.TryImportPortableState(AdapterBindings(model), restoredOptimizer) ||
            !optimizer.ExportPortableState(AdapterBindings(model)).ToBytes().SequenceEqual(state.ToBytes()) ||
            parameterHash != ParametersHash(model.Parameters()))
            throw new InvalidOperationException("P0201_STATE_READBACK_DIFFERS");
        model.RestoreRandomState(restoredRandom, new(topology, loraIdentity));
        if (JsonSerializer.Serialize(model.CaptureRandomState(topology, loraIdentity, state.Step)) != JsonSerializer.Serialize(rng))
            throw new InvalidOperationException("P0201_RNG_READBACK_DIFFERS");
        WriteText(directory + "/state.json", JsonSerializer.Serialize(new { complete = true, optimizer_step = state.Step,
            random_step = restoredRandom.RandomStateStep, model_parameter_hash = parameterHash,
            weights_sha256 = Sha(File.ReadAllBytes(directory + "/weights.bin")),
            optimizer_sha256 = Sha(restoredOptimizer.ToBytes()), rng_sha256 = Sha(File.ReadAllBytes(directory + "/rng.json")),
            source_bundle = Bundle, topology, loraIdentity, parameter_keys = AdapterBindings(model).Select(x => x.Key) }, Json));
        return new(directory, restoredOptimizer, restoredRandom);
    }

    private static void ValidatePanel(List<PanelRow> before, List<PanelRow> after)
    {
        if (before.Count != 4 || after.Count != 4 || before.Select(x => x.Id).Distinct().Count() != 4 ||
            after.Select(x => x.Id).Distinct().Count() != 4 ||
            !before.OrderBy(x => x.Id).Select(x => (x.Id, x.Kind, x.Gold, x.Prompt))
                .SequenceEqual(after.OrderBy(x => x.Id).Select(x => (x.Id, x.Kind, x.Gold, x.Prompt))))
            throw new InvalidOperationException("P0201_PANEL_INTEGRITY");
    }

    private static void CheckTime()
    {
        if (Watch.Elapsed.TotalSeconds > 1200) throw new TimeoutException("P0201_RUNTIME_DEADLINE");
    }

    private static void FreezeRecipe()
    {
        var manifestPath = ResultRoot + "/source-manifest.json";
        if (!File.Exists(manifestPath)) throw new InvalidOperationException("P0201_USE_OFFICIAL_RUNNER");
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        foreach (var row in manifest.RootElement.GetProperty("files").EnumerateArray())
            if (Sha(File.ReadAllBytes(row.GetProperty("path").GetString()!)) != row.GetProperty("sha256").GetString())
                throw new InvalidOperationException("P0201_SOURCE_CHANGED_AFTER_BUILD");
        WriteText(ResultRoot + "/recipe.json", JsonSerializer.Serialize(new {
            experiment = "P02-PRIMARY-01", repair = "optimizer and RNG handoff", bundle = Bundle,
            start = "A/B400; B SFT400→404; A DPO400→404; B DPO404→408; reference A/B = S0",
            sft = new { lr = .001, decay = 0, clip = 1, schedule = new[] { "T1", "T2", "T1", "T2" }, loss = "full next-token sequence" },
            dpo = new { lr = .00001, beta = .1, beta1 = .9, beta2 = .95, epsilon = 1e-8, decay = .01, clipping = "none", objective = "response sum" },
            budget = new { sft = 4, dpo = 8, pairs = 16, generation = 16, scoring = 16, train_forward_limit = 68, train_backward_limit = 36 },
            reader = new { max_new_tokens = 1, temperature = 0, top_k = 0, top_p = 1, eos = (int?)null },
            command = "pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0201/Run-Experiment.ps1 -RunHost",
            source_manifest = manifestPath, utc = DateTimeOffset.UtcNow }, Json));
    }

    /// <summary>
    /// The metrics of one step of preference training. The historical name Accuracy
    /// is kept for compatibility with the readings already written, and next to it stands the very same
    /// number under an explicit name. The unit of observation of this number is a PAIR: the receipt
    /// holds the share of the pairs of THIS step that improved relative to the unchanged reference, and in
    /// the vector path this share is weighted by the pair weights with the lower cut-off 0.01. This is not the share
    /// of the STEPS of the arm, not the share of right answers and not the choice of the right side of a pair.
    /// </summary>
    private sealed record StepRow(int Step, float Loss, float ChosenReward, float RejectedReward,
        float RewardMargin, float Accuracy, float ReferenceRelativeImprovementRate, string ObjectiveVersion);

    /// <summary>
    /// The outcome of one arm together with its time. The time of the ordinary lessons allows
    /// the absence of a value: unmeasured time is written as an empty value together with
    /// a human-readable reason and not as zero, because zero would mean a measurement.
    /// </summary>
    private sealed record ArmResult(P0201ArmPreferenceOutcome Outcome, List<StepRow> Steps, double WallMs,
        double? SftWallMs, string? SftWallMsUnknownReason);
}
