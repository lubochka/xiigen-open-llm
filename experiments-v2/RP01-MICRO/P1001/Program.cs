// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P10-PRIMARY-01, subcase P10.1: the composite derivative of real
// preference training against an independent central finite difference.
//
// The statement in human terms. The model is taught to prefer the right answer
// to the wrong one: it is shown a pair "good answer / bad answer", and a single
// step moves the weights towards the good one. For such a step to make any sense at all,
// the direction and the size of the shift that the training code derives analytically
// must match the same value computed by brute force: we change one weight
// by a tiny amount up and down, recompute the loss twice and
// divide the difference in half. This experiment checks exactly this match on
// the real product path of preference training and then lets the checked
// derivative really perform an optimizer step.
//
// One factor, the way in which one and the same derivative is obtained:
//   Arm A is the analytic derivative of the exact loss function, taken from
//             the only real step of preference training on row T1.
//   Arm B is an independent central finite difference of the same loss
//             value on separate copies of the common start; it does not call
//             the optimizer and does not touch the executed graph of the real step.
//
// The coordinates are pinned in advance and are not selected by the result: index zero
// of matrix B of the low-rank adapter of the query projection (q_proj) of the first
// layer and index zero of matrix B of the low-rank adapter of the value projection
// (v_proj) of the first layer.
//
// The traps closed explicitly here:
//   1) the reference of the right answer is computed independently and written to disk
//      BEFORE its consumer appears; it is not passed into the generation;
//   2) 0 -> 0 is not passed off as training or retention;
//   3) the match of the derivatives and the quality of the answers are two different axes;
//   4) that the state is unchanged during the reading of the panel is proven by the fingerprints;
//   5) the reference model and the frozen base are checked by the fingerprints before and after;
//   6) a zero external upstream gradient must not change a single number
//      of the gradient on the already built graph;
//   7) exceeding the finite budget is an honest partial result and not
//      a raise of the dose.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Reflection; // The narrow native shim to the product's internal members needs it.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The preparation of the exact preference pair is taken from here.
using ContinuousLearning; // The data admission, the legal admission and the training lease are taken from here.
using DPO; // The preference trainer, the execution profile and the mandate live here.
using DPO.Models; // The pair batch and the exact pair material live here.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop.Optimizers; // The bindings and the portable state of AdamW live here.
using TransformerModel; // The model and the snapshot of its generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P1001Experiment;

/// <summary>The host of experiment P10-PRIMARY-01: one real preference step and the check of its derivative.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P1001"; // The root of the experiment's host.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common trained start.

    // ── The identifiers pinned straight in the passport ─────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The S0 weights from the passport.
    private const int CardOptimizerStep = 400; // The step counter of the donor's supervised training optimizer.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The source snapshot named by the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The panel reading settings pinned by the passport ───────────────────────────
    private const int ReadoutSeed = 20261027; // One random seed of the output for the whole experiment.
    private const int ReadoutMaxNewTokens = 1; // Exactly one answer token, as the passport requires.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The finite budget of the experiment pinned by the passport ──────────────────
    private const int PlannedModelForwards = 36; // 8 panel + 4 native + 24 finite difference.
    private const int PlannedBackwards = 4; // 2 training ones inside the step + 2 control ones.
    private const int PlannedUpdates = 1; // Exactly one optimizer update.
    private const int PlannedGenerations = 8; // Four outputs before the step and four after.
    private const int PlannedFdEvaluations = 12; // 2 coordinates x 3 steps x 2 signs.
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // ── The tolerances of the derivatives' agreement pinned by the passport ─────────
    private const double MaxAbsoluteTolerance = 1e-4; // The limiting absolute error of the agreement.
    private const double MaxRelativeTolerance = 1e-2; // The limiting relative error of the agreement.
    private const double NearZeroThreshold = 1e-6; // Below this a finite difference is considered near-zero.

    // ── The grid of the finite difference steps pinned by the passport ──────────────
    private static readonly double[] Epsilons = [1e-3, 3e-3, 1e-2]; // Three values of the perturbation step.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _modelForwards; // How many forward passes of the model in all.
    private static int _forwardsPanelBefore; // The forward passes of the panel before the step.
    private static int _forwardsStepPolicy; // The forward passes of the trainable model inside the step.
    private static int _forwardsStepReference; // The forward passes of the reference model inside the step.
    private static int _forwardsPanelAfter; // The forward passes of the panel after the step.
    private static int _forwardsFiniteDifference; // The forward passes of the finite difference.
    private static int _backwardsTraining; // The training backward passes inside the step.
    private static int _backwardsControl; // The control backward passes with a zero upstream gradient.
    private static int _updates; // The optimizer updates actually applied.
    private static int _generationsBefore; // The generator's outputs before the step.
    private static int _generationsAfter; // The generator's outputs after the step.
    private static int _fdEvaluations; // The actual computations of the loss by the finite difference.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common writing settings.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main(string[] args)
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        // The separate mode of recomputing the derived accuracy figures: it does NOT launch the experiment
        // and does not access the model. It reads the already saved comparisons of the derivatives
        // and writes a supplement to the report into a new directory without touching the former files.
        if (args.Length == 1 && string.Equals(args[0], P1001AuditCorrectionR29.ModeName, StringComparison.Ordinal))
            return P1001AuditCorrectionR29.Run(ResultRoot); // The recomputation by the saved data of the attempt.
        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (MissingNativeCapabilityException missing) // The missing capability of the regular chain is named exactly.
        {
            Say("ОСТАНОВКА: " + missing.Message); // The human line of the stop in the run log.
            WriteStatus("FAILED", "NOT_EVALUATED", "OPEN", "P1001_MISSING_NATIVE_CAPABILITY", missing.Message, null,
                new { assembly = missing.AssemblyName, type = missing.TypeName, member = missing.MemberName, detail = missing.Detail });
            Console.Error.WriteLine(missing); // The full trace of the stop goes into the error stream.
            return 5; // A nonzero exit code: the regular chain is unavailable in the chosen sources.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null, null);
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the regular chain, one step, two arms, the guards, the readings.</summary>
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
            if (!File.Exists(path)) throw new InvalidOperationException("P1001_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P1001_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P1001_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The fingerprints of the sources read, before the first model call ─────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current branch tip.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_dpo_trainer", Root + "/11.DPO/DpoTrainer.cs"), // The real preference trainer and its formulas.
            ("product_dpo_exact_material", Root + "/11.DPO/Models/DpoExactPairMaterial.cs"), // The exact pair material.
            ("product_dpo_batch", Root + "/11.DPO/Models/DpoBatch.cs"), // The batch of the preference pair.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The composite model with the q/v adapters.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary answer generator.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_adamw_portable", Root + "/04.TrainingLoop/Optimizers/AdamWPortableState.cs"), // The portable moments.
            ("product_lora_applicator", Root + "/10.LoRA/LoraApplicator.cs"), // The application of the q/v adapters.
            ("product_governance", Root + "/14.ContinuousLearning/Core/DpoTrainingGovernance.cs"), // The admission of the training data.
            ("product_legal_boundary", Root + "/14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs"), // The legal admission of the teacher.
            ("product_server_owned_authority", Root + "/14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs"), // The lease and the mandate.
            ("product_prepared_batch_materializer", Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"), // The preparation of the exact batch.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("bridge_example", Root + "/experiments-v2/RP01-MICRO/AGC1/Common/ContinuousLearning/AgcExperimentBridge.cs"), // The sample of the regular chain.
            ("experiment_program", HostRoot + "/Program.cs"), // The experiment's host itself.
            ("experiment_native_access", HostRoot + "/src/NativeAccess.cs"), // The narrow native shim.
            ("experiment_diagnostic_seam", HostRoot + "/src/DiagnosticSeam.cs") // The mechanical diagnostic seam.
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
            product_copy_made = false, // There is no copy of the product training algorithm in this experiment.
            product_copy_note = "обучение предпочтению целиком выполняется настоящим DpoTrainer; в src/ перенесены "
                + "дословно только три продуктовые формулы (сумма логарифмических вероятностей ответа, точная функция "
                + "потерь и сила обучающего вектора), чтобы плечо B считало тот же скаляр",
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        }, Json));
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The data of the experiment and the independent reference, written before the consumer ──
        var sourceRows = File.ReadAllLines(Bundle + "/data.source.jsonl") // The donor's bytes of the training rows.
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray();
        if (sourceRows.Length != 2) throw new InvalidOperationException("P1001_DONOR_SIZE:" + sourceRows.Length); // There are exactly two donor rows.

        var trainRows = new (string Id, string Prompt, string Chosen, string Rejected)[]
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The training row of the only step.
            ("T2", "C# result sign: 4-9 =", "-", "+") // The second training row; in this experiment it is only retention.
        };
        for (var index = 0; index < trainRows.Length; index++) // The training rows must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Chosen, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P1001_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
        var examRows = new (string Id, string Prompt)[]
        {
            ("E1", "C# result sign: 8-3 ="), // The first exam row of the passport.
            ("E2", "C# result sign: 3-8 =") // The second exam row of the passport.
        };
        using var materialDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")); // The donor's ready material.
        var materialRows = materialDocument.RootElement.GetProperty("rows").EnumerateArray().Select(row => (
            Id: row.GetProperty("id").GetString()!,
            TokenIds: row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
            PromptLength: row.GetProperty("promptLength").GetInt32(),
            TotalLength: row.GetProperty("totalLength").GetInt32(),
            AnswerTokenId: row.GetProperty("answerTokenId").GetInt32())).ToArray();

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
        if (panel.Length != 4) throw new InvalidOperationException("P1001_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P1001_UNEXPECTED_CODEC:" + codec); // A different codec would mean different material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P1001_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the experiment's host.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P1001_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P1001_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The number of the token "+": the answer must be one token.
        var minusTokenId = Ids("-").Single(); // The number of the token "-": the answer must be one token.
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // ── 5. The numeric configuration of the model from the description of the set ──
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
        if (config.VocabSize != 256 || config.ContextLen != 64 || config.HiddenDim != 64 || config.NumLayers != 1
            || config.NumHeads != 4 || config.NumKvHeads != 2 || config.FfnHiddenDim != 176)
            throw new InvalidOperationException("P1001_CONFIG_DIFFERS_FROM_CARD"); // The passport named exactly this configuration.
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}");

        // ── 6. Restoring the common start: the trainable and the reference models ─────
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings from the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P1001_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.
        using (var recorded = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/S0.rng.json"))) // The snapshot itself names its identifiers.
        {
            var recordedTopology = recorded.RootElement.GetProperty("TopologySha256").GetString(); // The recorded topology identifier.
            var recordedLora = recorded.RootElement.GetProperty("LoraConfigurationSha256").GetString(); // The recorded adapter identifier.
            if (recordedTopology != topologySha || recordedLora != loraSha)
                throw new InvalidOperationException("P1001_RANDOM_STATE_IDENTITY_MISMATCH"); // The recomputed identifiers must match.
        }

        LlmModel BuildModel() // The same assembly of the model for the policy, the reference and all the copies.
        {
            LlmModel built; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(SeedBase)) built = new LlmModel(config); // The base is built with the same seed as in the set.
            LoraApplicator.ApplySeeded(built, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
            built.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
            built.RestoreRandomState(randomSnapshot, new LlmModelRandomStateIdentity(topologySha, loraSha)); // The generator state is restored.
            return built; // A ready copy of the common start.
        }

        var policy = BuildModel(); // The trainable model of this experiment.
        var reference = BuildModel(); // The immutable reference model with the same weights of the common start.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.

        var adapters = Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => lora.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray(); // All the attached q/v adapters of the trainable model.
        var bindings = AdapterBindings(policy, adapters); // The named bindings of the adapters in a fixed order.
        var trainableParameters = policy.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The trainable arrays.
        var frozenParameters = policy.Parameters().Where(p => !p.Value.RequiresGrad).ToArray(); // The frozen base.
        if (trainableParameters.Length == 0 || frozenParameters.Length == 0)
            throw new InvalidOperationException("P1001_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.

        // The donor's supervised training optimizer is kept as provenance and is NOT imported.
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P1001_DONOR_OPTIMIZER_UNREADABLE"); // The donor's supervised training moments.
        if (donorOptimizer.Step != CardOptimizerStep)
            throw new InvalidOperationException("P1001_DONOR_OPTIMIZER_STEP:" + donorOptimizer.Step); // The passport named step 400.
        Say($"старт восстановлен: обучаемых массивов {trainableParameters.Length}, замороженных {frozenParameters.Length}, "
            + $"донорский шаг обучения с учителем {donorOptimizer.Step} сохранён как происхождение и не импортирован");

        var startTrainableSha = ParametersHash(trainableParameters); // The fingerprint of the trainable arrays before the step.
        var startFrozenSha = ParametersHash(frozenParameters); // The fingerprint of the frozen base before the step.
        var startReferenceSha = ParametersHash(reference.Parameters()); // The fingerprint of the reference model before the step.
        var startAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The fingerprint of the q/v adapters before the step.
        var startRngSha = Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 0), Json)); // The generator before the step.

        // ── 7. The panel BEFORE the step: four readings, one forward pass per row ────
        Readout ReadRow(PanelSpec spec, bool isBefore)
        {
            var generator = new TextGenerator(policy, tokenizer); // The product's own generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The same GenerateCore as in GenerateDetailed, plus the capture of the logits.
            var forwards = produced.PrefillForwardCalls + produced.DecodeForwardCalls; // How many forward passes the reading cost.
            _modelForwards += forwards; // The overall counter of forward passes.
            if (isBefore) { _forwardsPanelBefore += forwards; _generationsBefore++; }
            else { _forwardsPanelAfter += forwards; _generationsAfter++; }

            var logits = produced.Decision.Logits.ToArray(); // The very logits of the last position of the prompt.
            var promptIds = produced.Decision.PromptTokenIds.ToArray(); // The token numbers of the prompt.
            var greedyText = produced.Receipt.Text; // The decoding by the real text tokenizer.
            var logSoftmax = LogSoftmax(logits); // The log-probabilities of all 256 tokens.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new Readout(spec.Id, spec.Prompt, spec.Gold, spec.Kind, promptIds,
                produced.Decision.SelectedTokenId, greedyText, greedyText == spec.Gold,
                logSoftmax[plusTokenId], logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
                produced.Receipt.StopReason, produced.Receipt.GeneratedTokenCount, forwards);
        }

        Say("панель до шага: четыре чтения, жадный ответ и логарифмические вероятности снимаются одним проходом предзаполнения");
        var before = panel.Select(spec => ReadRow(spec, isBefore: true)).ToArray(); // The panel before the step.
        var afterPanelBeforeTrainableSha = ParametersHash(trainableParameters); // The trainable arrays after the readings.
        var afterPanelBeforeFrozenSha = ParametersHash(frozenParameters); // The frozen base after the readings.
        var afterPanelBeforeAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The adapters after the readings.
        var afterPanelBeforeRngSha = Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 0), Json)); // The generator after the readings.
        var beforePanelStateStable = startTrainableSha == afterPanelBeforeTrainableSha
            && startFrozenSha == afterPanelBeforeFrozenSha
            && startAdapterSha == afterPanelBeforeAdapterSha
            && startRngSha == afterPanelBeforeRngSha; // The state did not change during the reading of the panel.
        if (!beforePanelStateStable) throw new InvalidOperationException("P1001_STATE_CHANGED_DURING_BEFORE_PANEL");
        foreach (var row in before) // Each reading is named in the log on a separate line.
            Say($"до шага {row.Id}: жадный ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
                + $"логарифмическая вероятность «+» {row.LogPlus.ToString("F6", CultureInfo.InvariantCulture)}, «-» {row.LogMinus.ToString("F6", CultureInfo.InvariantCulture)}");

        // The scores of the reference model for row T1 are taken from this same reading and are computed
        // once: the reference is frozen and received the same weights of the common start as the policy,
        // and the answer takes exactly one token, so the sum of the log-probabilities
        // of the answer equals the log-probability of this token on the same prompt.
        var t1Before = before.Single(r => r.Id == "T1"); // The reading of the training row before the step.
        var referenceChosenLogP = t1Before.LogPlus; // The reference score for the preferred answer.
        var referenceRejectedLogP = t1Before.LogMinus; // The reference score for the rejected answer.
        Say("оценки эталона для T1 сняты один раз из панели до шага и дальше переиспользуются обоими плечами одинаково");

        // ── 8. The regular admission chain to preference training ─────────────────────
        var chainLog = new List<object>(); // The human log of the steps of the chain.
        var dpoAssembly = typeof(DpoTrainer).Assembly; // The real product assembly of preference training.
        var clAssembly = typeof(LegalTrainingTeacherAdmissionAuthority).Assembly; // The real product assembly of continuous learning.

        // Step 1: the rich preference pair with the real fingerprint of the source and the authorship of the sides.
        var sourceSha = Sha(File.ReadAllBytes(Bundle + "/data.source.jsonl")); // The fingerprint of the donor's bytes.
        var capturedAt = DateTimeOffset.UtcNow; // The creation time of the pair.
        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha }); // The data governance decision.
        var richPairs = new[]
        {
            new ContinuousLearning.DpoPair(trainRows[0].Prompt, trainRows[0].Chosen, trainRows[0].Rejected, "code-documentation", capturedAt)
            {
                GovernanceDecision = governance, // The licence is accepted, there is no quarantine, the evidence is the donor's fingerprint.
                ChosenAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator), // The preferred side is a deterministic donor row.
                RejectedAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator) // The rejected side is also a deterministic donor row.
            }
        };
        var governanceType = NativeAccess.Type(clAssembly, "ContinuousLearning.TrainingDataGovernanceAdmission"); // The check of the admission of the training data.
        var validateMethod = NativeAccess.Method(governanceType, "Validate", 1, isStatic: true); // The only overload of the check.
        _ = NativeAccess.RequireOk(NativeAccess.Invoke(validateMethod, null, new object?[] { richPairs }), "проверка допуска данных обучения");
        chainLog.Add(new { step = 1, what = "богатая пара предпочтения прошла проверку допуска данных обучения", member = "ContinuousLearning.TrainingDataGovernanceAdmission.Validate" });
        Say("цепочка 1 из 7: богатая пара предпочтения создана и прошла проверку допуска данных обучения");

        // Step 2: the projection of the pair's content, the preparation of the materialised batch and the capture of the exact material.
        var contentAuthorityType = NativeAccess.Type(clAssembly, "ContinuousLearning.DpoPairTrainingContentAuthority"); // The owner of the content projection.
        var projectMethod = NativeAccess.Method(contentAuthorityType, "Project", 1, isStatic: true); // The projection of the pair into the bounded content.
        var content = (DpoTrainingContentBatch)NativeAccess.RequireOk(
            NativeAccess.Invoke(projectMethod, null, new object?[] { richPairs }), "проекция содержимого пары предпочтения");
        var preferences = richPairs.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
        {
            ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind, // The authorship of the preferred side is carried over as it is.
            RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind // The authorship of the rejected side is carried over as it is.
        }).ToArray();
        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The standard preparation of an exact batch.
        if (!prepared.IsSuccess || prepared.Value is null)
            throw new InvalidOperationException("P1001_PREPARE_REFUSED:" + prepared.ErrorCode + ":" + prepared.ErrorMessage);
        var vectorBatches = prepared.Value; // The ready batches of the training vector.
        if (vectorBatches.Count != 1) throw new InvalidOperationException("P1001_BATCH_COUNT:" + vectorBatches.Count); // There is exactly one pair.
        var vectorBatch = vectorBatches[0]; // The only batch of this step.
        var batch = vectorBatch.Batch; // The batch of the preference pair itself.
        var materialType = NativeAccess.Type(dpoAssembly, "DPO.Models.DpoExactPairMaterial"); // The exact pair material.
        var captureMaterial = NativeAccess.Method(materialType, "CaptureAndValidate", 5, isStatic: true); // The capture and the check of the material.
        _ = NativeAccess.Invoke(captureMaterial, null, batch, config.VocabSize, config.ContextLen,
            tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version); // The check of the exact pair material.
        if (batch.ExactMaterial is null || batch.MaterialVersion != DpoExactPairMaterial.Version)
            throw new InvalidOperationException("P1001_MATERIAL_NOT_EXACT:" + batch.MaterialVersion); // Exact material is needed, not legacy material.
        chainLog.Add(new { step = 2, what = "содержимое пары спроецировано, партия материализована, точный материал проверен", member = "AgentInfrastructure.Logical.LogicalDpoPreparedBatchMaterializer.Prepare + DPO.Models.DpoExactPairMaterial.CaptureAndValidate" });

        // The materialised pair must match the donor's material by bytes.
        var chosenIds = batch.ChosenIds.Data.Select(x => (int)x).ToArray(); // The token numbers of the preferred side.
        var rejectedIds = batch.RejectedIds.Data.Select(x => (int)x).ToArray(); // The token numbers of the rejected side.
        var donorT1 = materialRows.Single(m => m.Id == "T1"); // The donor's ready material of the same row.
        if (!chosenIds.SequenceEqual(donorT1.TokenIds))
            throw new InvalidOperationException("P1001_CHOSEN_IDS_DIFFER_FROM_DONOR"); // Other numbers mean another lesson.
        var expectedRejected = donorT1.TokenIds.Take(donorT1.PromptLength).Append(minusTokenId).ToArray(); // The same prompt and the rejected token.
        if (!rejectedIds.SequenceEqual(expectedRejected))
            throw new InvalidOperationException("P1001_REJECTED_IDS_UNEXPECTED"); // The rejected side is not assembled from the right bytes.
        var chosenResponseMask = batch.ChosenResponseMask ?? throw new InvalidOperationException("P1001_CHOSEN_RESPONSE_MASK_MISSING");
        var rejectedResponseMask = batch.RejectedResponseMask ?? throw new InvalidOperationException("P1001_REJECTED_RESPONSE_MASK_MISSING");
        var chosenAnswerPositions = Enumerable.Range(0, chosenResponseMask.Data.Length).Where(i => chosenResponseMask.Data[i] != 0f).ToArray();
        var rejectedAnswerPositions = Enumerable.Range(0, rejectedResponseMask.Data.Length).Where(i => rejectedResponseMask.Data[i] != 0f).ToArray();
        if (chosenAnswerPositions.Length != 1 || chosenAnswerPositions[0] != donorT1.PromptLength
            || rejectedAnswerPositions.Length != 1 || rejectedAnswerPositions[0] != donorT1.PromptLength)
            throw new InvalidOperationException("P1001_RESPONSE_MASK_UNEXPECTED"); // The answer mask must cover exactly one token.
        Say($"материал пары совпал с донорскими байтами: запрос {donorT1.PromptLength} знаков, ответ 1 знак, "
            + $"предпочтительный {chosenIds[^1]}, отклонённый {rejectedIds[^1]}");

        // Step 3: the capture of the low-rank adapter recipient and of the execution profile.
        var recipientType = NativeAccess.Type(dpoAssembly, "DPO.DpoProjectLoraRecipient"); // The real recipient of the changes.
        var recipientCapture = NativeAccess.Method(recipientType, "Capture", 4, isStatic: true); // The capture of the recipient.
        var recipient = NativeAccess.Invoke(recipientCapture, null, policy, reference, adapters, lora)
            ?? throw new InvalidOperationException("P1001_RECIPIENT_NULL"); // The recipient checked the base, the reference and the adapter keys.
        var recipientBindings = (IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType, "Bindings").GetValue(recipient)!;
        var profileType = NativeAccess.Type(dpoAssembly, "DPO.DpoExecutionProfile"); // The closed execution identity.
        var profileCapture = NativeAccess.Method(profileType, "Capture", 2, isStatic: true); // The capture of the execution profile.
        var profile = (DpoExecutionProfile)(NativeAccess.Invoke(profileCapture, null, batch, recipientBindings)
            ?? throw new InvalidOperationException("P1001_PROFILE_NULL"));
        chainLog.Add(new { step = 3, what = "получатель низкорангового адаптера и профиль исполнения захвачены", member = "DPO.DpoProjectLoraRecipient.Capture + DPO.DpoExecutionProfile.Capture" });
        Say($"цепочка 3 из 7: получатель захватил {recipientBindings.Count} именованных привязок адаптеров q/v");

        // Step 4: a new salt of 32 bytes and the issue of the legal admission of the training teacher.
        var salt = RandomNumberGenerator.GetBytes(32); // This experiment's own new salt; a foreign one is not copied.
        var saltPath = Path.Combine(ResultRoot, "authority-salt.bin"); // The salt is saved next to the evidence.
        using (var saltStream = new FileStream(saltPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            saltStream.Write(salt); // The bytes of the salt are written once.
            saltStream.Flush(flushToDisk: true); // The bytes reach the disk.
        }
        var legalCreate = LegalTrainingTeacherAdmissionAuthority.Create(
            Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, salt); // There are no external teachers, the call budget is zero.
        if (!legalCreate.IsSuccess || legalCreate.Value is null)
            throw new InvalidOperationException("P1001_LEGAL_AUTHORITY_REFUSED:" + legalCreate.ErrorCode);
        var legal = legalCreate.Value; // The legal admission of the training teacher.
        var live = true; // The live lifetime of the admission.
        var serverAuthorityType = NativeAccess.Type(clAssembly, "ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority");
        var issueMethod = NativeAccess.Method(serverAuthorityType, "Issue", 8, isStatic: true); // The issue of the server admission.
        var issueParameters = issueMethod.GetParameters(); // The exact kinds of callbacks that the product expects.
        var issueArguments = new object?[]
        {
            NativeAccess.DelegateFor(issueParameters[0].ParameterType, legal, "ValidateBatch"), // The check of the batch by provenance.
            (Func<bool>)(() => live), // The live lifetime of the admission.
            null, // The contention observer for tests is not used.
            NativeAccess.DelegateFor(issueParameters[3].ParameterType, legal, "SealLogicalCapabilityReplay"), // The replay seal.
            NativeAccess.DelegateFor(issueParameters[4].ParameterType, legal, "VerifyLogicalCapabilityReplay"), // The check of the replay.
            NativeAccess.DelegateFor(issueParameters[5].ParameterType, legal, "SealLogicalCapabilityExecutableManifest"), // The seal of the manifest.
            NativeAccess.DelegateFor(issueParameters[6].ParameterType, legal, "VerifyLogicalCapabilityExecutableManifest"), // The check of the manifest.
            NativeAccess.DelegateFor(issueParameters[7].ParameterType, legal, "ValidateBatch") // The check of the batch together with its content.
        };
        var authority = NativeAccess.Invoke(issueMethod, null, issueArguments)
            ?? throw new InvalidOperationException("P1001_SERVER_AUTHORITY_NULL"); // The server owner of the admission.
        chainLog.Add(new { step = 4, what = "новая соль 32 байта и правовой допуск учителя с проверками, печатями и живым временем жизни", member = "ContinuousLearning.LegalTrainingTeacherAdmissionAuthority.Create + ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue" });
        Say("цепочка 4 из 7: создана новая соль 32 байта и выдан правовой допуск учителя обучения");

        // Step 5: the training lease with a new experiment identifier and the mandate to change the trainer.
        var experimentId = "P10-PRIMARY-01:A"; // The name of this experiment's arm as the identifier of the lease.
        var leaseResult = ((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content, experimentId); // The lease for precisely this content.
        if (!leaseResult.IsSuccess || leaseResult.Value is null)
            throw new InvalidOperationException("P1001_LEASE_REFUSED:" + leaseResult.ErrorCode + ":" + leaseResult.ErrorMessage);
        using var lease = leaseResult.Value; // The lease lives exactly until the end of the step.
        var mutationResult = lease.IssueDpoTrainerMutationAdmissionCapability(); // The mandate to change the trainer.
        if (!mutationResult.IsSuccess || mutationResult.Value is null)
            throw new InvalidOperationException("P1001_MUTATION_CAPABILITY_REFUSED:" + mutationResult.ErrorCode);
        var mutation = mutationResult.Value; // The mandate issued by the server.
        chainLog.Add(new { step = 5, what = "получена аренда обучения и выдан мандат на изменение обучателя", member = "IServerOwnedDpoTrainingLeaseBroker.AcquireCodeDocumentationTrainingLease + ServerOwnedLegalTrainingTeacherAdmissionLease.IssueDpoTrainerMutationAdmissionCapability" });
        Say($"цепочка 5 из 7: получена аренда обучения «{experimentId}» и выдан мандат на изменение обучателя");

        // Step 6: the creation of the preference trainer for the project's low-rank adapter.
        var checkpointRoot = Path.Combine(ResultRoot, "checkpoints").Replace('\\', '/'); // The root of this experiment's checkpoints.
        DpoTrainingPublicationBundle? publishedBundle = null; // The observer will put the published state of the step here.
        var observer = new DpoTrainerPublicationObserver
        {
            BeforePolicyFinalMove = bundleState => publishedBundle = bundleState // The checkpoint observer of the experiment.
        };
        var trainerType = typeof(DpoTrainer); // The real product preference trainer.
        var createForProjectLora = NativeAccess.Method(trainerType, "CreateForProjectLora", 11, isStatic: true); // The factory of the project recipient.
        var trainer = (DpoTrainer)(NativeAccess.Invoke(createForProjectLora, null,
            policy, reference, checkpointRoot, mutation, recipient, profile, null, observer,
            (Func<int, LlmModelRandomStateSnapshot>)(step => policy.CaptureRandomState(topologySha, loraSha, step)),
            (Action<LlmModelRandomStateSnapshot>)(state => policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(topologySha, loraSha))),
            2) ?? throw new InvalidOperationException("P1001_TRAINER_NULL"));
        var optimizerSettings = trainer.OptimizerSettings; // The actual settings of the preference optimizer.
        var optimizerBeforeStep = trainer.ExportOptimizerState(); // The moments before the step: a new epoch starts from zero.
        if (optimizerBeforeStep.Step != 0)
            throw new InvalidOperationException("P1001_DPO_OPTIMIZER_NOT_FRESH:" + optimizerBeforeStep.Step); // The supervised training moments are not imported.
        if (Math.Abs(optimizerSettings.LearningRate - 1e-5f) > 1e-12f
            || Math.Abs(optimizerSettings.WeightDecay - 0.01f) > 1e-9f
            || Math.Abs(optimizerSettings.Beta1 - 0.9f) > 1e-9f
            || Math.Abs(optimizerSettings.Beta2 - 0.95f) > 1e-9f)
            throw new InvalidOperationException("P1001_DPO_OPTIMIZER_SETTINGS_DIFFER_FROM_CARD"); // The passport named exactly these settings.
        chainLog.Add(new { step = 6, what = "создан обучатель предпочтений проекта со свежим оптимизатором шага 0", member = "DPO.DpoTrainer.CreateForProjectLora" });
        Say($"цепочка 6 из 7: обучатель создан; скорость обучения {optimizerSettings.LearningRate}, затухание {optimizerSettings.WeightDecay}, "
            + $"счётчик шага оптимизатора {optimizerBeforeStep.Step}");

        // ── 9. Step 7 of the chain: the only real preference training step ────────────
        var teachingVector = vectorBatch.TeachingVector; // The training vector of this pair.
        var vectorSignal = DiagnosticSeam.VectorSignal(teachingVector); // The contribution strength of the training vector.
        var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / Math.Max(1e-6f, Math.Max(0.01f, vectorBatch.Weight)); // The normalised weight of the pair.
        var scaledWeight = vectorWeight * vectorSignal; // This is exactly the number by which the trainer multiplies the derivative.
        Say($"сила вклада обучающего вектора {vectorSignal.ToString("F6", CultureInfo.InvariantCulture)}, "
            + $"нормализованный вес пары {vectorWeight.ToString("F6", CultureInfo.InvariantCulture)}, "
            + $"общий множитель производной {scaledWeight.ToString("F6", CultureInfo.InvariantCulture)}");

        var timing = new DpoStepVectorTiming(); // Observation of the step phases: actual calls, not assumptions.
        var stepWatch = Stopwatch.StartNew(); // The time of the step itself.
        var stepCpuBefore = process.TotalProcessorTime; // The processor time before the step.
        var stepAllocatedBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the step.
        Say("цепочка 7 из 7: единственный настоящий шаг обучения предпочтению на строке T1");
        var metrics = trainer.StepVector(new[] { vectorBatch }, 1, timing); // The REAL step: two loss arms, two backward passes, one update.
        stepWatch.Stop();
        var stepCpuMs = (process.TotalProcessorTime - stepCpuBefore).TotalMilliseconds; // The processor time of the step.
        var stepAllocated = GC.GetAllocatedBytesForCurrentThread() - stepAllocatedBefore; // The memory allocations of the step.
        var timingSnapshot = timing.Snapshot(); // The actual counters of the step phases.
        _forwardsStepReference = (int)timingSnapshot.ReferenceForward.CompletedCalls; // The actual passes of the reference.
        _forwardsStepPolicy = (int)timingSnapshot.PolicyForward.CompletedCalls; // The actual passes of the policy.
        _backwardsTraining = (int)timingSnapshot.Backward.CompletedCalls; // The actual training backward passes.
        _modelForwards += _forwardsStepReference + _forwardsStepPolicy; // The overall counter of forward passes.
        _updates++; // The only optimizer update is applied.

        var optimizerAfterStep = trainer.ExportOptimizerState(); // The moments after the step.
        if (optimizerAfterStep.Step != 1)
            throw new InvalidOperationException("P1001_OPTIMIZER_STEP_AFTER:" + optimizerAfterStep.Step); // The transition 0 -> 1 is mandatory.
        // The checkpoint observer is confirming evidence and not a source
        // of the numbers: the moments themselves are taken by the trainer's public export. In this way a failed write
        // of a checkpoint does not cancel an update that has already taken place.
        var observerFired = publishedBundle is not null; // Whether the checkpoint observer fired.
        var observerStep = publishedBundle?.Step; // Which step it received.
        var observerMatchesExport = publishedBundle is not null
            && Sha(publishedBundle.OptimizerState.ToBytes()) == Sha(optimizerAfterStep.ToBytes()); // Whether the moments matched.
        Say($"шаг выполнен: потери {metrics.Loss.ToString("F6", CultureInfo.InvariantCulture)}, "
            + $"запас предпочтения {metrics.RewardMargin.ToString("E6", CultureInfo.InvariantCulture)}, "
            + $"счётчик шага оптимизатора {optimizerBeforeStep.Step} -> {optimizerAfterStep.Step}, "
            + $"проходов эталона {_forwardsStepReference}, проходов политики {_forwardsStepPolicy}, обратных проходов {_backwardsTraining}");

        // Closing the lifetime of the admission and of the lease is the end of the chain.
        live = false; // The lifetime of the legal admission is closed.
        chainLog.Add(new { step = 7, what = "выполнен единственный StepVector, затем закрыто время жизни допуска и аренда", member = "DPO.DpoTrainer.StepVector" });

        // ── 10. Arm A: the analytic derivative taken from the real step ───────────────
        // A fresh preference optimizer starts with zero moments, so after
        // exactly one update the first moment equals (1 - beta1) * gradient, and the second
        // equals (1 - beta2) * gradient squared. This gives an exact reconstruction of the very
        // raw derivative that the trainer computed by its backward pass, and
        // a second, independent reconstruction of its magnitude from the second moment.
        var oneMinusBeta1 = 1f - optimizerSettings.Beta1; // The share of the gradient in the first moment.
        var oneMinusBeta2 = 1f - optimizerSettings.Beta2; // The share of the squared gradient in the second moment.
        var publishedState = optimizerAfterStep; // The moments of the step itself from the trainer's public export.

        var coordinates = new[] { ("q_proj", "проекция запроса"), ("v_proj", "проекция значения") }
            .Select(target =>
            {
                var adapter = (LoraLinear)policy.GetAttachedProjectionAdapter(0, target.Item1)!; // The adapter of the first layer.
                var parameter = adapter.AdapterParameters.Single(x => x.Suffix == "lora_b").Parameter; // Matrix B of this adapter.
                var binding = recipientBindings.Single(b => ReferenceEquals(b.Parameter, parameter)); // The named binding of this matrix.
                var entry = publishedState.Entries.Single(e => e.Key == binding.Key); // The moments of this matrix after the step.
                var firstMoment = entry.FirstMoment[0]; // The first moment of coordinate zero.
                var secondMoment = entry.SecondMoment[0]; // The second moment of coordinate zero.
                var gradientFromFirst = firstMoment / oneMinusBeta1; // The raw derivative from the first moment.
                var gradientMagnitudeFromSecond = Math.Sqrt(Math.Max(0d, secondMoment / oneMinusBeta2)); // Its magnitude from the second moment.
                return new CoordinateSpec(target.Item1, target.Item2, binding.Key, parameter, 0,
                    gradientFromFirst, gradientMagnitudeFromSecond, firstMoment, secondMoment);
            })
            .ToArray();
        foreach (var coordinate in coordinates) // Each coordinate is named on a separate line of the log.
            Say($"плечо A, {coordinate.Human} ({coordinate.Target}), нулевой индекс матрицы B, привязка «{coordinate.Key}»: "
                + $"сырая производная шага {coordinate.GradientFromFirstMoment.ToString("E9", CultureInfo.InvariantCulture)}");

        // ── 11. The panel AFTER the step: four readings of the same kind ──────────────
        var readAfterStartTrainableSha = ParametersHash(trainableParameters); // The trainable arrays before the readings.
        var readAfterStartFrozenSha = ParametersHash(frozenParameters); // The frozen base before the readings.
        var readAfterStartAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The adapters before the readings.
        var readAfterStartOptimizerSha = Sha(trainer.ExportOptimizerState().ToBytes()); // The moments before the readings.
        var readAfterStartRngSha = Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 1), Json)); // The generator before the readings.
        Say("панель после шага: четыре чтения того же вида на изменённом состоянии");
        var after = panel.Select(spec => ReadRow(spec, isBefore: false)).ToArray(); // The panel after the step.
        var readAfterEndTrainableSha = ParametersHash(trainableParameters); // The trainable arrays after the readings.
        var readAfterEndFrozenSha = ParametersHash(frozenParameters); // The frozen base after the readings.
        var readAfterEndAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The adapters after the readings.
        var readAfterEndOptimizerSha = Sha(trainer.ExportOptimizerState().ToBytes()); // The moments after the readings.
        var readAfterEndRngSha = Sha256Text(JsonSerializer.Serialize(policy.CaptureRandomState(topologySha, loraSha, 1), Json)); // The generator after the readings.
        var afterPanelStateStable = readAfterStartTrainableSha == readAfterEndTrainableSha
            && readAfterStartFrozenSha == readAfterEndFrozenSha
            && readAfterStartAdapterSha == readAfterEndAdapterSha
            && readAfterStartOptimizerSha == readAfterEndOptimizerSha
            && readAfterStartRngSha == readAfterEndRngSha; // The state did not change during the reading of the panel.
        if (!afterPanelStateStable) throw new InvalidOperationException("P1001_STATE_CHANGED_DURING_AFTER_PANEL");
        foreach (var row in after) // Each reading is named in the log on a separate line.
            Say($"после шага {row.Id}: жадный ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}");

        // That the reference and the frozen base are unchanged is checked by fingerprints.
        var endReferenceSha = ParametersHash(reference.Parameters()); // The reference model after the whole experiment.
        var endFrozenSha = ParametersHash(frozenParameters); // The frozen base after the whole experiment.
        var referenceUnchanged = startReferenceSha == endReferenceSha; // The reference must stay byte for byte the same.
        var frozenUnchanged = startFrozenSha == endFrozenSha; // The base must stay byte for byte the same.
        if (!referenceUnchanged) throw new InvalidOperationException("P1001_REFERENCE_CHANGED");
        if (!frozenUnchanged) throw new InvalidOperationException("P1001_FROZEN_BASE_CHANGED");
        var adaptersChanged = startAdapterSha != readAfterEndAdapterSha; // The adapters must be changed by the real step.
        Say($"эталон неизменен: {referenceUnchanged}; замороженная основа неизменна: {frozenUnchanged}; адаптеры изменились: {adaptersChanged}");

        // ── 12. Arm B: an independent central finite difference on copies of the start ─
        Say("плечо B: независимая центральная конечная разность на отдельных копиях общего старта");
        var baseValues = coordinates.ToDictionary(c => c.Target, c => c.Parameter.Value.Data[c.Index]); // The values of the coordinates AFTER the step: they are not used for the comparison.
        var cloneForBase = BuildModel(); // A separate copy of the common start: the original values of the coordinates are taken from it.
        var startValues = coordinates.ToDictionary(
            c => c.Target,
            c => ((LoraLinear)cloneForBase.GetAttachedProjectionAdapter(0, c.Target)!)
                .AdapterParameters.Single(x => x.Suffix == "lora_b").Parameter.Value.Data[c.Index]); // The original values of the coordinates at the start.
        var cloneReferenceSha = ParametersHash(cloneForBase.Parameters()); // The fingerprint of an untouched copy of the common start.

        var fdRecords = new List<FdEvaluation>(PlannedFdEvaluations); // All the computations of the loss by the finite difference.
        var controlDone = false; // The zero upstream gradient control is performed once.
        object? controlEvidence = null; // The evidence of the control for the file of readings.
        var restoreExactCount = 0; // How many times the untouched coordinates matched exactly after the restoration.

        foreach (var coordinate in coordinates) // Both coordinates fixed in advance.
        {
            foreach (var epsilon in Epsilons) // Three values of the perturbation step.
            {
                foreach (var sign in new[] { +1, -1 }) // Plus and minus from the original value.
                {
                    var clone = BuildModel(); // An independent copy of the common start for each computation.
                    var cloneAdapter = (LoraLinear)clone.GetAttachedProjectionAdapter(0, coordinate.Target)!; // The same adapter in the copy.
                    var cloneParameter = cloneAdapter.AdapterParameters.Single(x => x.Suffix == "lora_b").Parameter; // The same matrix B.
                    var original = cloneParameter.Value.Data[coordinate.Index]; // The original value of the perturbed coordinate.
                    if (BitConverter.SingleToInt32Bits(original) != BitConverter.SingleToInt32Bits(startValues[coordinate.Target]))
                        throw new InvalidOperationException("P1001_CLONE_START_VALUE_DIFFERS:" + coordinate.Target); // The copy must be the same start.

                    cloneParameter.Value.Data[coordinate.Index] = (float)(original + sign * epsilon); // A perturbation of exactly one coordinate.

                    var chosenInput = new Tensor((float[])batch.ChosenIds.Data.Clone(), batch.ChosenIds.Shape); // A fresh input of the preferred side.
                    var chosenLogits = clone.Forward(chosenInput, training: true); // A forward pass of the policy on the perturbed copy.
                    _modelForwards++; _forwardsFiniteDifference++; // Counting the actual forward pass.
                    var chosenLogP = DiagnosticSeam.ComputeTargetLogProbs(chosenLogits, chosenInput, chosenResponseMask, sumTargets: true);

                    var rejectedInput = new Tensor((float[])batch.RejectedIds.Data.Clone(), batch.RejectedIds.Shape); // A fresh input of the rejected side.
                    var rejectedLogits = clone.Forward(rejectedInput, training: true); // A forward pass of the policy on the perturbed copy.
                    _modelForwards++; _forwardsFiniteDifference++; // Counting the actual forward pass.
                    var rejectedLogP = DiagnosticSeam.ComputeTargetLogProbs(rejectedLogits, rejectedInput, rejectedResponseMask, sumTargets: true);

                    var chosenReward = DiagnosticSeam.Beta * (chosenLogP - (float)referenceChosenLogP); // The same formula as in the trainer.
                    var rejectedReward = DiagnosticSeam.Beta * (rejectedLogP - (float)referenceRejectedLogP); // The same formula as in the trainer.
                    var margin = chosenReward - rejectedReward; // The preference margin at the perturbed weights.
                    var objective = DiagnosticSeam.ExactObjective(margin); // The same exact loss value.
                    _fdEvaluations++; // One more computation of the loss is performed.

                    // The control of the zero external upstream gradient is performed once on
                    // the already built graph of the first copy: the real gradient numbers are first
                    // marked with a recognisable pattern, then a backward pass with a zero upstream
                    // gradient must not change a single number, then the pattern is removed.
                    if (!controlDone)
                    {
                        controlEvidence = RunZeroUpstreamControl(clone, chosenLogits, rejectedLogits); // The guard on the already built graph.
                        controlDone = true; // The control is performed exactly once.
                    }

                    cloneParameter.Value.Data[coordinate.Index] = original; // Restoring the perturbed coordinate.
                    var restoredSha = ParametersHash(clone.Parameters()); // The fingerprint of the copy after the restoration.
                    var restoredExact = restoredSha == cloneReferenceSha; // The untouched coordinates must match exactly.
                    if (restoredExact) restoreExactCount++;
                    else throw new InvalidOperationException("P1001_RESTORE_NOT_EXACT:" + coordinate.Target);

                    fdRecords.Add(new FdEvaluation(coordinate.Target, epsilon, sign, original,
                        chosenLogP, rejectedLogP, margin, objective.Loss, objective.Derivative));
                    Say($"плечо B, {coordinate.Target}, шаг {epsilon.ToString("E1", CultureInfo.InvariantCulture)}, знак {(sign > 0 ? "+" : "-")}: "
                        + $"потери {objective.Loss.ToString("F9", CultureInfo.InvariantCulture)}, запас {margin.ToString("E6", CultureInfo.InvariantCulture)}");
                }
            }
        }

        // ── 13. The comparison of the arms for each coordinate and each step ──────────
        var comparisonRows = new List<object>(); // The table of the comparison of the derivatives.
        var comparisons = new List<P1001DerivativeComparison>(); // The same comparisons in typed form for the current builder.
        var coordinateVerdicts = new List<object>(); // The outcome for each coordinate.
        foreach (var coordinate in coordinates)
        {
            var analyticScaled = coordinate.GradientFromFirstMoment; // The derivative that the optimizer applied.
            var analyticRaw = analyticScaled / scaledWeight; // The derivative of the loss value itself, without the contribution multiplier.
            var perEpsilon = new List<object>(); // The result for each value of the step.
            var agreedEpsilons = new List<double>(); // The step values at which the agreement is reached.
            foreach (var epsilon in Epsilons)
            {
                var plus = fdRecords.Single(r => r.Target == coordinate.Target && r.Epsilon == epsilon && r.Sign > 0); // The loss at plus.
                var minus = fdRecords.Single(r => r.Target == coordinate.Target && r.Epsilon == epsilon && r.Sign < 0); // The loss at minus.
                var finiteDifference = (plus.Loss - minus.Loss) / (2d * epsilon); // The central finite difference.
                var absoluteError = Math.Abs(analyticRaw - finiteDifference); // The absolute error of the agreement.
                var scale = Math.Max(Math.Abs(analyticRaw), Math.Abs(finiteDifference)); // The scale for the relative error.
                var relativeError = scale > 0d ? absoluteError / scale : 0d; // The relative error of the agreement.
                var nearZero = Math.Abs(finiteDifference) < NearZeroThreshold; // A near-zero finite difference.
                var agreed = nearZero
                    ? absoluteError <= MaxAbsoluteTolerance // A near-zero value is compared only by the absolute error.
                    : absoluteError <= MaxAbsoluteTolerance || relativeError <= MaxRelativeTolerance; // Otherwise one of the two tolerances is enough.
                if (agreed) agreedEpsilons.Add(epsilon);
                var marginSymmetry = (plus.Margin + minus.Margin) / 2d; // The check that the scores of the reference are consistent.
                perEpsilon.Add(new
                {
                    epsilon, // The value of the perturbation step.
                    loss_plus = plus.Loss, // The loss with a perturbation to plus.
                    loss_minus = minus.Loss, // The loss with a perturbation to minus.
                    margin_plus = plus.Margin, // The preference margin at plus.
                    margin_minus = minus.Margin, // The preference margin at minus.
                    margin_symmetry_should_be_near_zero = marginSymmetry, // The half-sum of the margins: a measure of the rightness of the reference's scores.
                    analytic_derivative = analyticRaw, // The analytic derivative of the loss value.
                    analytic_derivative_as_applied_by_optimizer = analyticScaled, // The same derivative with the contribution multiplier.
                    finite_difference = finiteDifference, // The independent central finite difference.
                    absolute_error = absoluteError, // The absolute error of the agreement.
                    relative_error = relativeError, // The relative error of the agreement.
                    near_zero_finite_difference = nearZero, // Whether only the absolute error was taken into account.
                    verdict = agreed ? "СОГЛАСУЕТСЯ" : "РАСХОДИТСЯ" // The human verdict on this step.
                });
                comparisonRows.Add(new
                {
                    coordinate = coordinate.Target, // Which coordinate.
                    human = coordinate.Human, // The human name of the coordinate.
                    binding_key = coordinate.Key, // The binding name in the checkpoint.
                    index = coordinate.Index, // The number's index inside matrix B.
                    epsilon, analytic_derivative = analyticRaw, finite_difference = finiteDifference,
                    absolute_error = absoluteError, relative_error = relativeError,
                    near_zero_finite_difference = nearZero, verdict = agreed ? "СОГЛАСУЕТСЯ" : "РАСХОДИТСЯ"
                });
                comparisons.Add(new P1001DerivativeComparison
                {
                    Coordinate = coordinate.Target, // Which coordinate is compared.
                    BindingKey = coordinate.Key, // The binding name of this coordinate.
                    Index = coordinate.Index, // The number's index inside matrix B.
                    Epsilon = epsilon, // The value of the perturbation step.
                    AnalyticDerivative = analyticRaw, // The analytic derivative of the loss value.
                    FiniteDifference = finiteDifference, // The independent central finite difference.
                    AbsoluteError = absoluteError, // The absolute error of the agreement.
                    RelativeError = relativeError, // The relative error of the agreement.
                    NearZeroFiniteDifference = nearZero, // Whether the finite difference is near-zero.
                    MarginSymmetry = marginSymmetry // The half-sum of the margins under a symmetric perturbation.
                }); // The same row goes to the current builder of the derived accuracy figures.
            }

            var magnitudeFromSecond = coordinate.GradientMagnitudeFromSecondMoment / scaledWeight; // The magnitude from the second moment.
            var magnitudeAgreement = Math.Abs(Math.Abs(analyticRaw) - magnitudeFromSecond); // The agreement of the two reconstructions.
            coordinateVerdicts.Add(new
            {
                coordinate = coordinate.Target, // Which coordinate.
                human = coordinate.Human, // The human name of the coordinate.
                binding_key = coordinate.Key, // The binding name in the checkpoint.
                index = coordinate.Index, // The number's index inside matrix B.
                start_value = startValues[coordinate.Target], // The value of the coordinate at the common start.
                value_after_step = baseValues[coordinate.Target], // The value of the same coordinate after the step.
                first_moment_after_step = coordinate.FirstMoment, // The optimizer's first moment after the step.
                second_moment_after_step = coordinate.SecondMoment, // The optimizer's second moment after the step.
                analytic_derivative = analyticRaw, // The analytic derivative of the loss value.
                analytic_derivative_as_applied_by_optimizer = analyticScaled, // The same derivative with the contribution multiplier.
                magnitude_recovered_from_second_moment = magnitudeFromSecond, // The independent reconstruction of the magnitude.
                magnitude_recovery_absolute_difference = magnitudeAgreement, // The divergence of the two reconstructions.
                agreed_epsilons = agreedEpsilons.ToArray(), // At which step values the agreement is reached.
                agreed_on_any_epsilon = agreedEpsilons.Count > 0, // Whether the agreement is reached at least at one step.
                per_epsilon = perEpsilon // The full table for each step.
            });
        }
        var allCoordinatesAgreed = coordinateVerdicts.All(row => (bool)row.GetType().GetProperty("agreed_on_any_epsilon")!.GetValue(row)!);
        // The derived accuracy figures are computed by the common builder and not by a human when writing
        // the report. The verdict "each coordinate agreed at least at one step" is weaker
        // than "all the comparisons agreed": a coordinate could diverge at one step and
        // still get into the overall "yes". Both verdicts are published separately.
        var derivedAccuracy = P1001DerivativeAccuracySummary.Build(comparisons, MaxAbsoluteTolerance, MaxRelativeTolerance, NearZeroThreshold);
        Say($"производные числа точности: сравнений {derivedAccuracy.ComparisonCount}, согласовались "
            + $"{derivedAccuracy.AgreedComparisonCount}; наибольшая абсолютная погрешность "
            + $"{derivedAccuracy.MaxAbsoluteError.ToString("E6", CultureInfo.InvariantCulture)}; запас по абсолютному допуску "
            + $"{derivedAccuracy.AbsoluteToleranceMarginFactor.ToString("F4", CultureInfo.InvariantCulture)}");

        // The check that the seam computes the same loss value as the real step.
        var seamLossAtStart = DiagnosticSeam.ExactObjective(metrics.RewardMargin).Loss; // The loss value of the seam at the margin of the step itself.
        var stepLossUnscaled = metrics.Loss / scaledWeight; // The loss value of the step without the contribution multiplier.
        var seamMatchesStepLoss = Math.Abs(seamLossAtStart - stepLossUnscaled) <= 1e-6; // The seam and the product compute one and the same thing.
        var marginAtStartNearZero = Math.Abs(metrics.RewardMargin) <= 1e-6; // The policy and the reference start in the same way.
        Say($"сверка шва и шага: потери шага без множителя {stepLossUnscaled.ToString("F9", CultureInfo.InvariantCulture)}, "
            + $"потери шва {seamLossAtStart.ToString("F9", CultureInfo.InvariantCulture)}, совпали: {seamMatchesStepLoss}");

        WriteText(Path.Combine(ResultRoot, "derivative-comparison.json"), JsonSerializer.Serialize(new
        {
            what_is_compared = "аналитическая производная точной функции потерь обучения предпочтению, снятая с "
                + "единственного настоящего шага, против независимой центральной конечной разности той же величины",
            arm_a_source = "первый момент AdamW после единственного обновления со свежего нуля: первый момент равен "
                + "(1 - beta1) * градиент, поэтому сырая производная восстанавливается точно; второй момент даёт "
                + "независимое восстановление её величины",
            arm_b_source = "центральная конечная разность на независимых копиях общего старта; оптимизатор не "
                + "вызывается, исполняемый граф настоящего шага не затрагивается",
            native_clipping_applied = false, // There is no norm limit in this product path.
            native_clipping_note = "DpoTrainer.ApplyOptimizer вызывает AdamW.Step без ограничения длины градиента, "
                + "поэтому сырая производная и применённая совпадают; сравнение «до ограничения» выполняется тривиально",
            derivative_scaling = new
            {
                vector_signal = vectorSignal, // The contribution strength of the training vector.
                vector_weight = vectorWeight, // The normalised weight of the pair.
                scaled_weight = scaledWeight, // The overall multiplier of the derivative inside the step.
                note = "обучатель умножает производную величины потерь на этот множитель; для сравнения с конечной "
                    + "разностью множитель снят"
            },
            tolerances = new { max_absolute = MaxAbsoluteTolerance, max_relative = MaxRelativeTolerance, near_zero_threshold = NearZeroThreshold },
            rows = comparisonRows, // The flat table for each coordinate and each step.
            coordinates = coordinateVerdicts, // The outcome for each coordinate.
            all_coordinates_agreed_on_some_epsilon = allCoordinatesAgreed, // The former weaker verdict, kept as a historical field.
            all_comparisons_agreed = derivedAccuracy.AllComparisonsAgreed, // The agreement computed for each comparison separately.
            derived_accuracy = derivedAccuracy // The derived accuracy figures from the current builder.
        }, Json));

        // ── 14. The files of readings ─────────────────────────────────────────────────
        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "BEFORE-PREFERENCE-STEP", // The designation of the stage.
            optimizer_step = optimizerBeforeStep.Step, // The step counter of the preference optimizer.
            donor_supervised_optimizer_step = donorOptimizer.Step, // The donor's supervised training counter.
            donor_supervised_optimizer_imported = false, // The donor's moments are not imported into the new epoch.
            weights_sha256 = startTrainableSha, // The fingerprint of the trainable numbers before the step.
            readout_settings = new
            {
                api = "Inference/TextGenerator.GenerateWithFirstDecision", // The open point of the same GenerateCore.
                same_core_as_generate_detailed = true, // The generation path is the same as in GenerateDetailed.
                why = "логарифмические вероятности берутся из того же единственного прохода предзаполнения, "
                    + "чтобы не тратить отдельный прямой проход сверх конечного бюджета",
                max_new_tokens = ReadoutMaxNewTokens, temperature = ReadoutTemperature, top_k = ReadoutTopK,
                top_p = ReadoutTopP, verified_eos_token = (int?)null, seed = ReadoutSeed
            },
            reference_scores_for_t1 = new
            {
                chosen_log_probability = referenceChosenLogP, // The reference score for the preferred answer.
                rejected_log_probability = referenceRejectedLogP, // The reference score for the rejected answer.
                computed_once = true, // The scores are computed once and reused in the same way.
                why_valid = "эталон заморожен и получил те же веса общего старта, что и политика, а ответ занимает "
                    + "ровно один знак, поэтому сумма логарифмических вероятностей ответа равна логарифмической "
                    + "вероятности этого знака на том же запросе",
                independent_check = "полусумма запасов предпочтения при симметричном возмущении обязана быть около нуля"
            },
            rows = before.Select(ReadoutJson).ToArray() // The four rows of the reading.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            stage = "AFTER-PREFERENCE-STEP", // The designation of the stage.
            optimizer_step = optimizerAfterStep.Step, // The optimizer step counter after the step.
            weights_sha256 = readAfterEndTrainableSha, // The fingerprint of the trainable numbers after the step.
            adapters_changed = adaptersChanged, // A real write into the q/v adapters.
            reference_unchanged = referenceUnchanged, // The reference stayed byte for byte the same.
            frozen_base_unchanged = frozenUnchanged, // The frozen base stayed byte for byte the same.
            rows = after.Select(ReadoutJson).ToArray() // The four rows of the reading.
        }, Json));

        var panelComparison = panel.Select(spec =>
        {
            var b = before.Single(r => r.Id == spec.Id); // The reading before the step.
            var a = after.Single(r => r.Id == spec.Id); // The reading after the step.
            return new
            {
                id = spec.Id, prompt = spec.Prompt, gold = spec.Gold, kind = spec.Kind, // The identification of the row.
                answer_before = b.GreedyText, answer_after = a.GreedyText, // The actual answers.
                correct_before = b.GreedyCorrect, correct_after = a.GreedyCorrect, // The match with the reference.
                log_probability_plus_before = b.LogPlus, log_probability_plus_after = a.LogPlus, // The log-probabilities of "+".
                log_probability_minus_before = b.LogMinus, log_probability_minus_after = a.LogMinus, // The log-probabilities of "-".
                gold_preference_before = b.LogGold - b.LogOther, // The preference for the right answer before the step.
                gold_preference_after = a.LogGold - a.LogOther, // The preference for the right answer after the step.
                zero_to_zero = !b.GreedyCorrect && !a.GreedyCorrect // The row is wrong both before and after.
            };
        }).ToArray();

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            factor = new
            {
                what_differs = "только то, каким способом получена одна и та же производная точной функции потерь "
                    + "обучения предпочтению по двум заранее закреплённым координатам",
                arm_a = "аналитическая производная продуктового обратного прохода внутри единственного настоящего "
                    + "StepVector; снята точным восстановлением из первого момента свежего AdamW после перехода 0 -> 1",
                arm_b = "независимая центральная конечная разность той же величины потерь на отдельных копиях общего "
                    + "старта; конечная разность не вызывает оптимизатор и не трогает исполняемый граф шага",
                coordinates_fixed_in_advance = true, // The coordinates are pinned by the passport and not selected.
                identical_in_both = new[]
                {
                    "общий обученный старт S0", "точный материал пары предпочтения", "маски ответа",
                    "оценки замороженного эталона", "формула суммы логарифмических вероятностей ответа",
                    "формула точной функции потерь", "коэффициент beta 0.1"
                }
            },
            preference_step = new
            {
                loss = metrics.Loss, // The loss value of the step before its own update.
                loss_without_vector_scaling = stepLossUnscaled, // The same value without the contribution multiplier.
                reward_margin = metrics.RewardMargin, // The preference margin before the update.
                chosen_reward = metrics.ChosenReward, // The reward of the preferred side.
                rejected_reward = metrics.RejectedReward, // The reward of the rejected side.
                accuracy = metrics.Accuracy, // The share of pairs with a positive margin.
                objective_version = metrics.ObjectiveVersion, // The version of the exact training objective.
                margin_at_start_near_zero = marginAtStartNearZero, // The policy and the reference start in the same way.
                seam_matches_step_loss = seamMatchesStepLoss, // The diagnostic seam computes the same value.
                timing = timingSnapshot // The actual counters of the step phases.
            },
            panel = panelComparison, // The four panel rows before and after the step.
            derivative_comparison_file = "derivative-comparison.json" // The full comparison table lies separately.
        }, Json));

        // ── 15. The budget: the actual counters against the limit of the passport ─────
        var backwardsTotal = _backwardsTraining + _backwardsControl; // All the backward passes of the experiment.
        var generationsTotal = _generationsBefore + _generationsAfter; // All the generator's outputs.
        var forwardBudgetExceeded = _modelForwards > PlannedModelForwards; // Whether the limit of the forward passes is exceeded.
        var backwardBudgetMismatch = backwardsTotal != PlannedBackwards; // Whether the number of backward passes matched.
        var updateMismatch = _updates != PlannedUpdates; // Whether the number of updates matched.
        var generationBudgetExceeded = generationsTotal > PlannedGenerations; // Whether the limit of the outputs is exceeded.
        var fdMismatch = _fdEvaluations != PlannedFdEvaluations; // Whether the number of finite difference computations matched.
        Say($"бюджет: прямых проходов {_modelForwards} из {PlannedModelForwards}; обратных {backwardsTotal} из {PlannedBackwards}; "
            + $"обновлений {_updates} из {PlannedUpdates}; выдач {generationsTotal} из {PlannedGenerations}; "
            + $"вычислений конечной разности {_fdEvaluations} из {PlannedFdEvaluations}");

        // ── 16. The fitness of the training comparison and the outcome of the hypothesis ──
        var t1CorrectBefore = before.Single(r => r.Id == "T1").GreedyCorrect; // Whether there was the T1 skill before the step.
        var t1CorrectAfter = after.Single(r => r.Id == "T1").GreedyCorrect; // Whether it was retained after the step.
        var zeroToZero = panelComparison.Where(r => r.zero_to_zero).Select(r => r.id).ToArray(); // The rows that are wrong both before and after.
        var realTransition = adaptersChanged && _updates == PlannedUpdates && optimizerAfterStep.Step == 1; // A real transition of the state.
        var validity = !realTransition
            ? "INVALID_NO_TRAINING" // Without a real transition of the state the comparison is unfit.
            : !t1CorrectBefore
                ? "INVALID_UNQUALIFIED_BEFORE" // Without a non-empty skill before the intervention the comparison is unfit.
                : "VALID_FOR_NAMED_UNIT"; // The transition took place and the T1 skill was non-empty before it.
        var hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN" // An unfit training comparison always leaves the hypothesis open.
            : allCoordinatesAgreed && seamMatchesStepLoss
                ? "SUPPORTED_FOR_NAMED_METRIC" // The derivatives agreed within the tolerances of the passport.
                : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // The derivatives diverged beyond the tolerances.

        process.Refresh(); // The last refresh of the process readings.
        var fullMetrics = new
        {
            experiment = "P10-PRIMARY-01", // The name of the experiment.
            subcase = "P10.1 — точная производная предпочтения против центральной конечной разности", // The assigned subcase.
            profile = "D01 — документация, знак результата C#", // The assigned check profile.
            domain = "документация: объяснение поведения C#-выражения через знак результата", // The domain topic of the training.
            learning = new
            {
                programme = "DPO-NATIVE", // The assigned training programme.
                row = "T1", // The only training row of the step.
                updates_applied = _updates, // The updates actually applied.
                backward_calls_training = _backwardsTraining, // The training backward passes inside the step.
                optimizer_step_before = optimizerBeforeStep.Step, // The step counter before the preference training.
                optimizer_step_after = optimizerAfterStep.Step, // The step counter after the preference training.
                optimizer_settings = new
                {
                    learning_rate = optimizerSettings.LearningRate, beta1 = optimizerSettings.Beta1,
                    beta2 = optimizerSettings.Beta2, weight_decay = optimizerSettings.WeightDecay,
                    epsilon = optimizerSettings.Epsilon, beta_preference = DiagnosticSeam.Beta
                },
                donor_supervised_optimizer = new
                {
                    step = donorOptimizer.Step, imported = false,
                    role = "происхождение общего старта; моменты обучения с учителем в новую эпоху не переносятся"
                },
                trainable_before_sha256 = startTrainableSha, // The fingerprint of the trainable numbers before the step.
                trainable_after_sha256 = readAfterEndTrainableSha, // The fingerprint of the trainable numbers after the step.
                adapters_before_sha256 = startAdapterSha, // The fingerprint of the adapters before the step.
                adapters_after_sha256 = readAfterEndAdapterSha, // The fingerprint of the adapters after the step.
                adapters_changed = adaptersChanged, // A real write into the q/v adapters.
                reference_before_sha256 = startReferenceSha, reference_after_sha256 = endReferenceSha, // The reference before and after.
                frozen_before_sha256 = startFrozenSha, frozen_after_sha256 = endFrozenSha, // The base before and after.
                reference_unchanged = referenceUnchanged, frozen_base_unchanged = frozenUnchanged, // The conclusions on what stayed unchanged.
                exact_pair_digest = batch.ExactMaterial!.DigestSha256, // The fingerprint of the exact pair.
                acquired_t1_before = t1CorrectBefore, acquired_t1_after = t1CorrectAfter, // The T1 skill before and after.
                zero_to_zero_rows = zeroToZero, // The rows that are wrong both before and after.
                zero_to_zero_note = "эти строки не объявляются ни приобретением, ни удержанием"
            },
            admission_chain = new
            {
                steps = chainLog, // The human log of the seven steps of the chain.
                native_members_reached = NativeAccess.ReachedMembers, // The product members actually reached.
                product_guards_disabled = false, // Not a single product guard was switched off.
                experiment_id = experimentId, // The identifier of the training lease.
                checkpoint_root = checkpointRoot, // Where the step published the checkpoint.
                checkpoint_observer_fired = observerFired, // Whether the checkpoint observer fired.
                published_step = observerStep, // Which step was published by the observer.
                published_weights_sha256 = publishedBundle?.TrialWeightsSha256, // The fingerprint of the published weights.
                observer_optimizer_matches_export = observerMatchesExport, // The observer's moments matched the export.
                adapter_note = "внутренние продуктовые члены вызваны отражением как узким экспериментальным "
                    + "переходником; доступность продукта не менялась, ни одна продуктовая строка не правилась"
            },
            arms = new
            {
                arm_a_analytic = coordinateVerdicts, // The outcome of the analytic arm by coordinates.
                arm_b_finite_difference = fdRecords.Select(r => new
                {
                    coordinate = r.Target, epsilon = r.Epsilon, sign = r.Sign, base_value = r.BaseValue,
                    chosen_log_probability = r.ChosenLogP, rejected_log_probability = r.RejectedLogP,
                    margin = r.Margin, loss = r.Loss, objective_derivative = r.Derivative
                }).ToArray(),
                seam = new
                {
                    source = DiagnosticSeam.Source, // Where the formulas are carried over verbatim from.
                    formulas = new[] { "ComputeTargetLogProbs", "ExactObjective + LogOnePlusPositive", "VectorSignal" },
                    formulas_changed = false, // Not a single formula is changed.
                    shared_by_both_arms = true, // The seam also checks the loss value of the real step.
                    seam_matches_step_loss = seamMatchesStepLoss // The seam and the product gave one and the same value.
                }
            },
            controls = new
            {
                zero_upstream = controlEvidence, // The guard of the zero external upstream gradient.
                untouched_coordinates_exact_after_restore = restoreExactCount, // How many restorations matched exactly.
                untouched_coordinates_expected = PlannedFdEvaluations, // How many of them there had to be.
                state_stable_during_before_panel = beforePanelStateStable, // The state did not change during the reading before the step.
                state_stable_during_after_panel = afterPanelStateStable, // The state did not change during the reading after the step.
                margin_at_start_near_zero = marginAtStartNearZero, // The policy and the reference start in the same way.
                reference_scores_computed_once = true // The reference scores are computed once and reused.
            },
            budget = new
            {
                planned = new
                {
                    model_forwards = PlannedModelForwards, backwards = PlannedBackwards, updates = PlannedUpdates,
                    generations = PlannedGenerations, finite_difference_evaluations = PlannedFdEvaluations, bootstrap_runs = 0
                },
                actual = new
                {
                    model_forwards = _modelForwards, forwards_panel_before = _forwardsPanelBefore,
                    forwards_step_reference = _forwardsStepReference, forwards_step_policy = _forwardsStepPolicy,
                    forwards_finite_difference = _forwardsFiniteDifference, forwards_panel_after = _forwardsPanelAfter,
                    backwards = backwardsTotal, backwards_training = _backwardsTraining, backwards_control = _backwardsControl,
                    updates = _updates, generations = generationsTotal, generations_before = _generationsBefore,
                    generations_after = _generationsAfter, finite_difference_evaluations = _fdEvaluations, bootstrap_runs = 0
                },
                within_plan = !forwardBudgetExceeded && !backwardBudgetMismatch && !updateMismatch
                    && !generationBudgetExceeded && !fdMismatch, // Whether the finite budget was kept.
                notes = "счётчики прямых проходов и обратных проходов самого шага сняты продуктовым наблюдателем фаз "
                    + "DpoStepVectorTiming, а не предположены"
            },
            cost = new
            {
                step_wall_ms = stepWatch.Elapsed.TotalMilliseconds, // The time of the step itself.
                step_cpu_ms = stepCpuMs, // The processor time of the step.
                step_allocated_bytes = stepAllocated, // The memory allocations of the step.
                run_wall_ms = Watch.Elapsed.TotalMilliseconds, // The time of the whole run.
                run_cpu_ms = (process.TotalProcessorTime - cpuStart).TotalMilliseconds, // The processor time of the run.
                process_peak_working_set_bytes = process.PeakWorkingSet64, // The memory peak of the process.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The time limit of the run from the passport.
                build_seconds = "записан запускателем в build.log" // The build time is measured by the launcher.
            },
            model = new
            {
                config, transformer_layers = config.NumLayers,
                trainable_parameter_arrays = trainableParameters.Length, frozen_parameter_arrays = frozenParameters.Length,
                adapter_bindings = recipientBindings.Count,
                lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
                logical_unit_flow_levels = "не применяется: опыт работает на уровне модели, её обучателя предпочтений "
                    + "и её выдачи; уровни Unit/Flow не задействованы"
            },
            limitations = new[]
            {
                "Проверены две заранее закреплённые координаты на одной учебной строке одного профиля; это не закон о всех координатах",
                "Один общий старт, одно зерно случайности, один прогон; разброс не оценивался",
                "Согласие производных не обещает и не измеряет рост качества ответов",
                "Контроль нулевого верхнего градиента выполнен на уже построенном графе независимой копии старта, а не на графе самого шага: продуктовый StepVector не отдаёт свой граф наружу",
                "Аналитическая производная восстановлена из первого момента свежего оптимизатора после единственного перехода 0 -> 1; это точное восстановление, но не перехват значения между обратным проходом и оптимизатором",
                "Оценки замороженного эталона взяты из панели до шага, потому что ответ занимает ровно один знак; отдельных прямых проходов эталона в плече B не выполнялось",
                "Время, процессорное время и выделения памяти сняты в одном прогоне и шумны; причинность по ним не устанавливается",
                "Независимая проверка другим работником не выполнялась"
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(fullMetrics, Json)); // The full metrics to disk.

        var overdue = Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds; // Whether the run did not go beyond the limit of the passport.
        var budgetBroken = forwardBudgetExceeded || backwardBudgetMismatch || updateMismatch || generationBudgetExceeded || fdMismatch;
        var executionStatus = overdue || budgetBroken ? "PARTIAL" : "COMPLETED"; // Exceeding the budget is an honest partial result.
        var detail = overdue
            ? "прогон вышел за предел времени из паспорта; результат конечный частичный, доза не повышалась"
            : budgetBroken
                ? "фактические счётчики разошлись с конечным бюджетом паспорта; результат конечный частичный, доза не повышалась"
                : "опыт выполнен полностью: штатная цепочка допуска, один настоящий шаг обучения предпочтению, "
                    + "восстановление его производной, независимая конечная разность и все назначенные сторожа";
        WriteStatus(executionStatus, validity, hypothesis, null, detail, fullMetrics, null);
        Say($"исход: выполнение {executionStatus}, годность учебного сравнения {validity}, гипотеза {hypothesis}");
        return executionStatus == "COMPLETED" ? 0 : 1; // A partial result returns a nonzero exit code.
    }

    // ── The guard of the zero external upstream gradient ───────────────────────────

    /// <summary>A zero upstream gradient must not change a single number of the gradient.</summary>
    private static object RunZeroUpstreamControl(LlmModel model, Tensor chosenLogits, Tensor rejectedLogits)
    {
        var parameters = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The trainable arrays of the copy.
        // The real gradient numbers are marked with a recognisable pattern: this shows not only
        // that the zero added nothing, but also that the saving with the restoration works.
        var marked = new List<(Parameter Parameter, float[] Marker)>(parameters.Length); // The patterns for each array.
        foreach (var parameter in parameters)
        {
            var length = parameter.Value.Data.Length; // How many numbers there are in the array.
            var marker = new float[length]; // A recognisable pattern instead of the real gradient.
            for (var index = 0; index < length; index++) marker[index] = 0.25f + index * 0.03125f; // Exactly representable numbers.
            parameter.Value.Grad = new Tensor((float[])marker.Clone(), parameter.Value.Shape); // The pattern is put in place of the gradient.
            marked.Add((parameter, marker)); // The pattern is remembered for the comparison.
        }

        var saved = marked.Select(x => ((float[])x.Parameter.Value.Grad!.Data.Clone())).ToArray(); // Saving the real numbers before the control.

        // A backward pass with a zero external upstream gradient on the ALREADY built graph.
        var chosenZero = new Tensor(new float[chosenLogits.Data.Length], chosenLogits.Shape); // The zero upstream gradient.
        chosenLogits.Backward(chosenZero); // The first control backward pass.
        _backwardsControl++; // Counting the actual control backward pass.
        var rejectedZero = new Tensor(new float[rejectedLogits.Data.Length], rejectedLogits.Shape); // The zero upstream gradient.
        rejectedLogits.Backward(rejectedZero); // The second control backward pass.
        _backwardsControl++; // Counting the actual control backward pass.

        var changedArrays = 0; // How many arrays changed in spite of the zero.
        var maxAbsoluteChange = 0d; // The largest change of a single number.
        for (var index = 0; index < marked.Count; index++)
        {
            var current = marked[index].Parameter.Value.Grad!.Data; // The gradient numbers after the control.
            var expected = marked[index].Marker; // What must stay there.
            var changed = false; // Whether this array changed.
            for (var value = 0; value < expected.Length; value++)
            {
                var difference = Math.Abs((double)current[value] - expected[value]); // The change of one number.
                if (difference > maxAbsoluteChange) maxAbsoluteChange = difference;
                if (BitConverter.SingleToInt32Bits(current[value]) != BitConverter.SingleToInt32Bits(expected[value])) changed = true;
            }
            if (changed) changedArrays++;
        }

        for (var index = 0; index < marked.Count; index++) // Restoring the saved numbers.
            Array.Copy(saved[index], marked[index].Parameter.Value.Grad!.Data, saved[index].Length);
        var restoredExact = marked.Select((x, index) => x.Parameter.Value.Grad!.Data
            .Select(BitConverter.SingleToInt32Bits)
            .SequenceEqual(saved[index].Select(BitConverter.SingleToInt32Bits))).All(x => x); // The restoration is exact.
        foreach (var parameter in parameters) parameter.Value.Grad = null; // The copy is clean after the control.

        if (changedArrays != 0)
            throw new InvalidOperationException("P1001_ZERO_UPSTREAM_CHANGED_GRADIENT:" + changedArrays); // The zero must change nothing.
        if (!restoredExact)
            throw new InvalidOperationException("P1001_ZERO_UPSTREAM_RESTORE_NOT_EXACT"); // The restoration must be exact.

        return new
        {
            executed = true, // The control is performed.
            where = "на уже построенном графе независимой копии общего старта: продуктовый StepVector свой граф наружу не отдаёт",
            backward_calls = 2, // Two control backward passes.
            parameter_arrays_checked = parameters.Length, // How many trainable arrays are checked.
            marker_used = "настоящие числа градиента помечены точно представимыми значениями 0.25 + 0.03125 * индекс",
            changed_arrays = changedArrays, // How many arrays changed in spite of the zero.
            max_absolute_change = maxAbsoluteChange, // The largest change of a single number.
            exactly_zero_effect = changedArrays == 0 && maxAbsoluteChange == 0d, // The zero changed exactly nothing.
            saved_and_restored_exactly = restoredExact // The saving and the restoration are exact.
        };
    }

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>The optimizer state bindings only by the q/v adapters actually attached.</summary>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model, IReadOnlyList<LoraLinear> adapters)
    {
        var allowed = adapters.SelectMany(adapter => adapter.AdapterParameters).Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance); // The adapter parameters by reference identity.
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray(); // The named bindings in a fixed order.
        if (bindings.Length == 0) throw new InvalidOperationException("P1001_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
        return bindings;
    }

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
        forward_calls = row.ForwardCalls // How many forward passes this reading cost.
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail,
        object? metrics, object? missingCapability)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P10-PRIMARY-01", // The name of the experiment.
            subcase = "P10.1", // The assigned subcase.
            profile = "D01", // The assigned check profile.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            hypothesis_text = "аналитическая производная точной функции потерь обучения предпочтению, вычисленная "
                + "продуктовым обратным проходом внутри единственного настоящего шага, совпадает с независимой "
                + "центральной конечной разностью той же величины по двум заранее закреплённым координатам "
                + "в пределах допусков паспорта",
            real_training_performed = _updates > 0 && _backwardsTraining > 0, // Whether there was real training in the run.
            real_training_note = "один настоящий DPO.DpoTrainer.StepVector на строке T1 через штатную цепочку допуска: "
                + "допуск данных, проекция содержимого, материализация точной пары, получатель, профиль, правовой "
                + "допуск, аренда, мандат, свежий оптимизатор предпочтений 0 -> 1",
            missing_native_capability = missingCapability, // The exact missing capability, if there was one.
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            actual_counts = new
            {
                model_forwards = _modelForwards, forwards_panel_before = _forwardsPanelBefore,
                forwards_step_reference = _forwardsStepReference, forwards_step_policy = _forwardsStepPolicy,
                forwards_finite_difference = _forwardsFiniteDifference, forwards_panel_after = _forwardsPanelAfter,
                backwards_training = _backwardsTraining, backwards_control = _backwardsControl,
                updates = _updates, generations_before = _generationsBefore, generations_after = _generationsAfter,
                finite_difference_evaluations = _fdEvaluations, reruns = 0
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
            throw new InvalidOperationException("P1001_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P1001_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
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
        int[] PromptTokenIds, int GreedyTokenId, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount, int ForwardCalls);

    /// <summary>One coordinate pinned in advance and its analytic derivative.</summary>
    private sealed record CoordinateSpec(string Target, string Human, string Key, Parameter Parameter, int Index,
        double GradientFromFirstMoment, double GradientMagnitudeFromSecondMoment, float FirstMoment, float SecondMoment);

    /// <summary>One computation of the loss value on a perturbed copy of the common start.</summary>
    private sealed record FdEvaluation(string Target, double Epsilon, int Sign, float BaseValue,
        float ChosenLogP, float RejectedLogP, float Margin, float Loss, float Derivative);
}
