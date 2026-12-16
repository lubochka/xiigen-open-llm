// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P09-PRIMARY-01, subcase P09.1: the full forward pass against
// the prefill of an empty key-value cache.
//
// The statement in human terms. The trained model can answer with one token "+"
// or "-" to a prompt of the form "C# result sign: 9-4 =". Its answer can be read
// by two paths of the product: to run the whole prompt in one ordinary pass or
// to run the same prompt through the cache path, starting from a completely empty cache.
// The experiment checks whether the second path gives exactly the same numbers at each position
// and the same final token, and what each path costs in time and memory.
//
// One factor:
//   Arm A is LlmModel.Forward(ids, training: false).
//   Arm B is LlmModel.ForwardWithCache(ids, a new empty KvCache).
// Both sides are real product methods of one file; there is no copy of the algorithm
// at all. The same are: the state after the training, the token numbers, the q/v
// adapters, the training switched off. Each panel row has its own separate cache.
//
// The training part is mandatory and is performed ONCE before the split into arms:
// the restoration of the common trained start (the weights, the optimizer moments with the
// counter 400 and the generator state), then exactly four real training
// steps in the order T1, T2, T1, T2 up to the counter 404. Preference training is not
// performed here. Both arms read the resulting state.
//
// The traps closed explicitly here:
//   1) the reference of the right answer is computed independently and written to disk
//      BEFORE its consumer appears; it is not passed into the generation;
//   2) 0 -> 0 is not passed off as training or retention;
//   3) the match of the numbers and the match of the final token are two different axes;
//   4) that the trained state is unchanged during the reading is proven
//      by the fingerprints of the weights, the moments and the generator before and after all the readings;
//   5) the mandatory guard of the cache: the length at the beginning is 0, the length at the end equals the length
//      of the input; a divergence is a refusal of the experiment.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the memory peak.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using Inference; // The product text generator and the key/value cache are taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop; // The product teacher and its settings live here.
using TrainingLoop.Optimizers; // AdamW and its portable state live here.
using TransformerModel; // The model and the snapshot of its generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0901Experiment;

/// <summary>The host of experiment P09-PRIMARY-01: one training, two reading paths, the guard of the cache.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0901"; // The root of the experiment's host.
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

    // ── The reading settings pinned by the passport ──────────────────────────────────
    private const int ReadoutSeed = 20261027; // One random seed of the output for the whole experiment.
    private const int ReadoutMaxNewTokens = 1; // Exactly one answer token, as the passport requires.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The tolerances of the numeric match of the arms pinned by the passport ───────
    private const double MaxAbsoluteTolerance = 1e-5; // The limit of the absolute difference of the logits.
    private const double MaxRelativeTolerance = 1e-4; // The limit of the relative difference of the logits.

    // ── The finite budget of the experiment pinned by the passport ───────────────────
    private const int PlannedModelForwards = 20; // 4 before + 4 training + 4 full + 4 cache + 4 ordinary.
    private const int PlannedBackwards = 4; // One backward pass per training step.
    private const int PlannedUpdates = 4; // Exactly four real training steps.
    private const int PlannedGenerations = 8; // Four outputs before the training and four after.
    private const int PlannedRerunCount = 0; // There are no repeated runs.
    private const double RuntimeDeadlineSeconds = 1200d; // The time limit of the experiment's run.

    // ── The training recipe H64-RD pinned by program 36 ──────────────────────────────
    private const float LearningRate = 1e-3f; // The constant learning rate.
    private const int TrainerTotalSteps = 404; // The total number of steps in the teacher's settings.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _modelForwards; // How many forward passes of the model in all.
    private static int _forwardsBefore; // The forward passes of the readings before the training.
    private static int _forwardsTraining; // The forward passes of the training steps.
    private static int _forwardsArmA; // The forward passes of arm A, the full pass.
    private static int _forwardsArmB; // The forward passes of arm B, the cache path.
    private static int _forwardsOrdinary; // The forward passes of the ordinary outputs after the training.
    private static int _backwards; // The backward passes of the training steps.
    private static int _updates; // The optimizer updates actually applied.
    private static int _generationsBefore; // The generator's outputs before the training.
    private static int _generationsAfter; // The generator's outputs after the training.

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

    /// <summary>The whole experiment: the identities of the inputs, the training, two reading paths, the guard of the cache, the readings.</summary>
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
            if (!File.Exists(path)) throw new InvalidOperationException("P0901_INPUT_MISSING:" + name); // A missing input is a refusal.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P0901_INCOMPATIBLE_INPUT:" + name); // A foreign input is a refusal.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P0901_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha); // The passport named a different fingerprint.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The fingerprints of the sources read, before the first model call ─────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current branch tip.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // Both entries under check live here.
            ("product_kv_cache", Root + "/09.Inference/KvCache.cs"), // The key-value cache of path B.
            ("product_kv_cache_contract", Root + "/03.TransformerModel/Caching/ITransformerKvCache.cs"), // The contract of the cache.
            ("product_transformer_block", Root + "/03.TransformerModel/TransformerBlock.cs"), // The layer that has two attention paths.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary answer generator.
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // The real training step.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("experiment_program", HostRoot + "/Program.cs") // The experiment's host itself: both call points are in it.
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
            product_copy_made = false, // There is no copy of the product algorithm in this experiment.
            product_copy_note = "оба плеча вызывают настоящие продуктовые методы одного файла LlmModel.cs; "
                + "единственное отличие — какая из двух открытых точек чтения вызвана",
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        }, Json));
        foreach (var entry in sourceIdentity) // Each fingerprint is named in the log on a separate line.
            Say($"исходник {entry.role}: {entry.sha256[..Math.Min(16, entry.sha256.Length)]}… ({entry.bytes} байт)");

        // ── 3. The exact text of the only factor: it is assembled from the real bytes ──
        var diffText = BuildOneFactorDiff(); // The blocks are read from the real files and are not invented.
        WriteText(Path.Combine(ResultRoot, "one-factor.diff"), diffText); // The text of the difference is saved before the training.
        Say("точный текст различия плеч записан в one-factor.diff и взят из настоящих файлов");

        // ── 4. The data of the experiment and the independent reference, written before the consumer ──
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
        if (sourceRows.Length != 2) throw new InvalidOperationException("P0901_DONOR_SIZE:" + sourceRows.Length); // There are exactly two donor rows.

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
        for (var index = 0; index < trainRows.Length; index++) // The training rows must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Answer, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P0901_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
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
        if (panel.Length != 4) throw new InvalidOperationException("P0901_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        // ── 5. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P0901_UNEXPECTED_CODEC:" + codec); // A different codec would mean different material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P0901_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim is created inside the experiment's host.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json)); // A shim without merges.
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0901_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P0901_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The number of the token "+": the answer must be one token.
        var minusTokenId = Ids("-").Single(); // The number of the token "-": the answer must be one token.
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // The training sequence must match the donor's ready material byte for byte.
        var sequences = trainRows.Select(row => Ids(row.Prompt + row.Answer)).ToArray(); // The bytes of the prompt and the answer together, without a line break.
        var maskEvidence = new List<object>(trainRows.Length); // The proof of the exact answer masks.
        for (var index = 0; index < trainRows.Length; index++)
        {
            var material = materialRows.Single(m => m.Id == trainRows[index].Id); // The ready material of the same row.
            if (!sequences[index].SequenceEqual(material.TokenIds))
                throw new InvalidOperationException("P0901_TRAIN_IDS_DIFFER_FROM_MATERIAL:" + trainRows[index].Id); // Other numbers mean other material.
            var promptLength = Ids(trainRows[index].Prompt).Length; // How many tokens the prompt itself takes.
            if (promptLength != material.PromptLength || sequences[index].Length != material.TotalLength)
                throw new InvalidOperationException("P0901_TRAIN_MASK_DIFFERS:" + trainRows[index].Id); // Another mask means another lesson.
            if (sequences[index][^1] != material.AnswerTokenId)
                throw new InvalidOperationException("P0901_TRAIN_ANSWER_TOKEN_DIFFERS:" + trainRows[index].Id); // Another answer means another lesson.
            maskEvidence.Add(new
            {
                id = trainRows[index].Id, // Which training row.
                token_ids = sequences[index], // The token numbers of the prompt and the answer in a row.
                prompt_length = promptLength, // How many of the first tokens belong to the prompt.
                total_length = sequences[index].Length, // The total length of the lesson.
                answer_token_id = sequences[index][^1], // The number of the answer's only token.
                answer_positions = new[] { sequences[index].Length - 1 }, // Which positions count as the answer.
                matches_donor_material = true, // The match with the donor's ready material is checked above.
                no_invented_line_feed = !trainRows[index].Prompt.Contains('\n') && !trainRows[index].Answer.Contains('\n')
            });
        }
        Say("учебные уроки совпали с донорскими байтами и готовым материалом: длины запроса 21, ответа 1");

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
            ?? throw new InvalidOperationException("P0901_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.

        LlmModel model; // The model is declared outside the seed block so as to live on.
        using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
        LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
        model.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are laid on top of the initial values.
        model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.

        var bindings = AdapterBindings(model); // The bindings of the moments are built by the adapters actually attached.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // The optimizer with the settings of the passport.
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P0901_OPTIMIZER_STATE_UNREADABLE"); // The saved moments and step counter.
        if (!optimizer.TryImportPortableState(bindings, portable))
            throw new InvalidOperationException("P0901_OPTIMIZER_IMPORT_REFUSED"); // Without the moments this is not a continuation of the training.
        if (portable.Step != CardOptimizerStep)
            throw new InvalidOperationException("P0901_OPTIMIZER_STEP_DIFFERS:" + portable.Step); // The passport named step 400.

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The arrays that may be changed.
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray(); // The frozen arrays of the base.
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("P0901_NO_TRAINABLE_SPLIT"); // Without both sets the experiment is meaningless.
        var trainableBeforeSha = ParametersHash(trainable); // The fingerprint of the trainable arrays before the training.
        var frozenBeforeSha = ParametersHash(frozen); // The fingerprint of the frozen arrays before the training.
        var namedBefore = CopyNamed(model); // Full copies of the named trainable numbers before the training.
        var momentsBefore = optimizer.ExportPortableState(bindings); // The moments before the training with the counter 400.
        Say($"старт восстановлен: обучаемых массивов {trainable.Length}, замороженных {frozen.Length}, счётчик шага оптимизатора {portable.Step}");

        // ── 8. Four readings BEFORE the training: one forward pass per row ──────────
        Readout ReadRow(PanelSpec spec)
        {
            var generator = new TextGenerator(model, tokenizer); // The product's own generator on the current state.
            var produced = generator.GenerateWithFirstDecision(
                spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The same GenerateCore as in GenerateDetailed, plus the capture of the logits.
            var forwards = produced.PrefillForwardCalls + produced.DecodeForwardCalls; // How many forward passes the reading cost.
            _modelForwards += forwards; // The overall counter of forward passes.
            _forwardsBefore += forwards; // These passes belong to the readings before the training.
            _generationsBefore++; // One more output of the generator is performed.

            var logits = produced.Decision.Logits.ToArray(); // The very logits of the last position of the prompt.
            var promptIds = produced.Decision.PromptTokenIds.ToArray(); // The token numbers of the prompt.
            var greedyText = produced.Receipt.Text; // The decoding by the real text tokenizer.
            var logSoftmax = LogSoftmax(logits); // The log-probabilities of all 256 tokens.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new Readout(spec.Id, spec.Prompt, spec.Gold, spec.Kind, promptIds, logits,
                produced.Decision.SelectedTokenId, greedyText, greedyText == spec.Gold,
                logSoftmax[plusTokenId], logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
                produced.Receipt.StopReason, produced.Receipt.GeneratedTokenCount, forwards);
        }

        Say("четыре чтения до обучения: жадный ответ и логиты снимаются одним и тем же проходом предзаполнения");
        var before = panel.Select(ReadRow).ToArray(); // The panel before the training.
        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "BEFORE-TRAINING", // The designation of the stage.
            optimizer_step = portable.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableBeforeSha, // The fingerprint of the trainable numbers at this stage.
            readout_settings = new
            {
                api = "Inference/TextGenerator.GenerateWithFirstDecision", // The open point of the same GenerateCore.
                same_core_as_generate_detailed = true, // The generation path is the same as in GenerateDetailed.
                why = "логарифмические вероятности берутся из того же единственного прохода предзаполнения, "
                    + "чтобы не тратить отдельный прямой проход сверх бюджета",
                max_new_tokens = ReadoutMaxNewTokens, temperature = ReadoutTemperature, top_k = ReadoutTopK,
                top_p = ReadoutTopP, verified_eos_token = (int?)null, seed = ReadoutSeed
            },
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
            throw new InvalidOperationException("P0901_OPTIMIZER_STEP_AFTER_UNEXPECTED:" + momentsAfter.Step); // The counter must reach 404.
        var actualParameterWrite = trainableBeforeSha != trainableAfterSha; // A real write into the trainable arrays.
        var frozenUnchanged = frozenBeforeSha == frozenAfterSha; // The frozen arrays must stay the same.
        if (!frozenUnchanged) throw new InvalidOperationException("P0901_FROZEN_STATE_CHANGED"); // A change of the base is a refusal.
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
        var randomAfterTraining = model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step); // The generator state after the training.
        WriteText(Path.Combine(ResultRoot, "S1.rng.json"), JsonSerializer.Serialize(randomAfterTraining, Json)); // The generator snapshot to disk.
        var s1WeightsSha = Sha(File.ReadAllBytes(s1WeightsPath)); // The fingerprint of the saved S1 weights.
        var s1OptimizerSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.optimizer.bin"))); // The fingerprint of the saved S1 moments.
        var s1RngSha = Sha(File.ReadAllBytes(Path.Combine(ResultRoot, "S1.rng.json"))); // The fingerprint of the saved generator snapshot.
        Say($"состояние S1 сохранено: веса {s1WeightsSha[..16]}…, моменты {s1OptimizerSha[..16]}…, генератор {s1RngSha[..16]}…");

        // The fingerprints right before the readings: they prove that S1 is unchanged during the reading.
        var readStartTrainableSha = ParametersHash(trainable); // The trainable arrays before the readings.
        var readStartFrozenSha = ParametersHash(frozen); // The frozen arrays before the readings.
        var readStartOptimizerSha = Sha(optimizer.ExportPortableState(bindings).ToBytes()); // The moments before the readings.
        var readStartRngSha = Sha256Text(JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step), Json)); // The generator before the readings.
        var readStartAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The q/v adapters themselves before the readings.

        // ── 11. Arm A: four full forward passes without a cache ────────────────────
        Say("плечо A: полный прямой проход всего запроса за один вызов, кэш не участвует");
        var armA = new List<ArmRun>(panel.Length); // The readings of arm A.
        var armAAllocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before arm A.
        var armACpuBefore = process.TotalProcessorTime; // The processor time before arm A.
        var armAWatch = Stopwatch.StartNew(); // The time of the whole arm A.
        foreach (var spec in panel)
        {
            var ids = Ids(spec.Prompt); // The token numbers of the prompt.
            var input = IdsToTensor(ids); // A tensor of the shape [1, prompt length].
            var callWatch = Stopwatch.StartNew(); // The time of one call.
            // `МАРКЕР-ФАКТОР-A-НАЧАЛО` (the mark "beginning of the factor, arm A": this host looks for exactly this string)
            var output = model.Forward(input, training: false); // Arm A: the whole prompt in one ordinary pass.
            // `МАРКЕР-ФАКТОР-A-КОНЕЦ` (the mark "end of the factor, arm A": this host looks for exactly this string)
            callWatch.Stop();
            _modelForwards++; _forwardsArmA++; // Counting the actual forward pass.
            armA.Add(BuildArmRun("A", spec, ids, output, config.VocabSize, callWatch.Elapsed.TotalMilliseconds,
                cacheLengthBefore: null, cacheLengthAfter: null, tokenizer));
        }
        armAWatch.Stop();
        process.Refresh(); // The process readings after arm A.
        var armACpuMs = (process.TotalProcessorTime - armACpuBefore).TotalMilliseconds; // The processor time of arm A.
        var armAAllocated = GC.GetAllocatedBytesForCurrentThread() - armAAllocationsBefore; // The memory allocations of arm A.
        var armAPeakWorkingSet = process.PeakWorkingSet64; // The memory peak of the process after arm A.

        // ── 12. Arm B: four prefills of an empty cache, one cache per row ──────────
        Say("плечо B: тот же запрос одним вызовом через путь кэша, у каждой строки свой пустой кэш");
        var armB = new List<ArmRun>(panel.Length); // The readings of arm B.
        var armBAllocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before arm B.
        var armBCpuBefore = process.TotalProcessorTime; // The processor time before arm B.
        var armBWatch = Stopwatch.StartNew(); // The time of the whole arm B.
        foreach (var spec in panel)
        {
            var ids = Ids(spec.Prompt); // The same token numbers of the prompt.
            var input = IdsToTensor(ids); // An input tensor with the same values.
            using var cache = new KvCache(config.NumLayers); // A separate cache for each panel row.
            var lengthBefore = cache.GetUniformSequenceLength(); // The guard: the initial length must be zero.
            if (lengthBefore != 0) throw new InvalidOperationException("P0901_CACHE_NOT_EMPTY_AT_START:" + lengthBefore);
            var callWatch = Stopwatch.StartNew(); // The time of one call.
            // `МАРКЕР-ФАКТОР-B-НАЧАЛО` (the mark "beginning of the factor, arm B": this host looks for exactly this string)
            var output = model.ForwardWithCache(input, cache); // Arm B: the same prompt through the cache path from zero.
            // `МАРКЕР-ФАКТОР-B-КОНЕЦ` (the mark "end of the factor, arm B": this host looks for exactly this string)
            callWatch.Stop();
            _modelForwards++; _forwardsArmB++; // Counting the actual forward pass.
            var lengthAfter = cache.GetUniformSequenceLength(); // The guard: the final length must equal the length of the input.
            if (lengthAfter != ids.Length) throw new InvalidOperationException("P0901_CACHE_LENGTH_MISMATCH:" + lengthAfter + ":" + ids.Length);
            armB.Add(BuildArmRun("B", spec, ids, output, config.VocabSize, callWatch.Elapsed.TotalMilliseconds,
                lengthBefore, lengthAfter, tokenizer));
        }
        armBWatch.Stop();
        process.Refresh(); // The process readings after arm B.
        var armBCpuMs = (process.TotalProcessorTime - armBCpuBefore).TotalMilliseconds; // The processor time of arm B.
        var armBAllocated = GC.GetAllocatedBytesForCurrentThread() - armBAllocationsBefore; // The memory allocations of arm B.
        var armBPeakWorkingSet = process.PeakWorkingSet64; // The memory peak of the process after arm B.

        // ── 13. The comparison of the arms at each corresponding position ──────────
        var rowComparisons = panel.Select(spec =>
        {
            var a = armA.Single(r => r.RowId == spec.Id); // The readings of arm A for this row.
            var b = armB.Single(r => r.RowId == spec.Id); // The readings of arm B for this row.
            if (a.PositionLogits.Length != b.PositionLogits.Length)
                throw new InvalidOperationException("P0901_POSITION_COUNT_MISMATCH:" + spec.Id); // A different number of positions is a refusal.

            var positions = new List<object>(a.PositionLogits.Length); // The line-by-line comparison by positions.
            var rowMaxAbsolute = 0d; // The largest absolute difference over the whole row.
            var rowMaxRelative = 0d; // The largest relative difference over the whole row.
            var argmaxEqualCount = 0; // How many positions gave one and the same top candidate.
            for (var position = 0; position < a.PositionLogits.Length; position++)
            {
                var left = a.PositionLogits[position]; // The numbers of arm A at this position.
                var right = b.PositionLogits[position]; // The numbers of arm B at this position.
                var maxAbsolute = 0d; // The largest absolute difference at this position.
                var maxRelative = 0d; // The largest relative difference at this position.
                for (var index = 0; index < left.Length; index++)
                {
                    var absolute = Math.Abs((double)left[index] - right[index]); // The absolute difference of one number.
                    var scale = Math.Max(Math.Abs((double)left[index]), Math.Abs((double)right[index])); // The scale for the relative difference.
                    var relative = scale > 0d ? absolute / scale : 0d; // The relative difference; with two zeros it is zero.
                    if (absolute > maxAbsolute) maxAbsolute = absolute;
                    if (relative > maxRelative) maxRelative = relative;
                }
                if (maxAbsolute > rowMaxAbsolute) rowMaxAbsolute = maxAbsolute;
                if (maxRelative > rowMaxRelative) rowMaxRelative = maxRelative;
                var argmaxEqual = a.PositionArgmax[position] == b.PositionArgmax[position]; // Whether the top candidate matched.
                if (argmaxEqual) argmaxEqualCount++;
                positions.Add(new
                {
                    position, // The number of the position in the input.
                    token_id = a.PromptTokenIds[position], // The number of the input token at this position.
                    arm_a_argmax = a.PositionArgmax[position], // The top candidate of arm A.
                    arm_b_argmax = b.PositionArgmax[position], // The top candidate of arm B.
                    argmax_equal = argmaxEqual, // Whether the top candidates matched.
                    max_absolute_difference = maxAbsolute, // The largest absolute difference at the position.
                    max_relative_difference = maxRelative // The largest relative difference at the position.
                });
            }

            var repeated = a.PromptTokenIds.GroupBy(x => x).Where(g => g.Count() > 1) // Repeated token numbers are a natural boundary case.
                .Select(g => new { token_id = g.Key, count = g.Count() }).OrderBy(x => x.token_id).ToArray();

            return new
            {
                id = spec.Id, // Which panel row.
                prompt = spec.Prompt, // The prompt itself.
                gold = spec.Gold, // The independent reference.
                kind = spec.Kind, // The purpose of the row: training or exam.
                input_length = a.PromptTokenIds.Length, // The length of the input in tokens.
                prompt_token_ids = a.PromptTokenIds, // The token numbers of the input themselves.
                repeated_token_ids = repeated, // The repeated numbers: they were deliberately not removed.
                repeated_token_count = repeated.Sum(x => x.count), // How many input tokens are repeated.
                cache_oracle = new
                {
                    initial_length = b.CacheLengthBefore, // The cache length before the call: it must be 0.
                    final_length = b.CacheLengthAfter, // The cache length after the call.
                    equals_input_length = b.CacheLengthAfter == a.PromptTokenIds.Length, // Whether it matched the length of the input.
                    checked_inside_panel = true // The guard is performed inside the main panel, as the passport requires.
                },
                position_details = positions, // The difference and the top candidate at each corresponding position.
                max_absolute_difference = rowMaxAbsolute, // The largest absolute difference over the row.
                max_relative_difference = rowMaxRelative, // The largest relative difference over the row.
                within_absolute_tolerance = rowMaxAbsolute <= MaxAbsoluteTolerance, // Whether they fitted into the tolerance of the passport.
                within_relative_tolerance = rowMaxRelative <= MaxRelativeTolerance, // Whether they fitted into the relative tolerance.
                positions_total = a.PositionLogits.Length, // How many positions were compared.
                positions_with_equal_argmax = argmaxEqualCount, // At how many of them the top candidate matched.
                all_argmax_equal = argmaxEqualCount == a.PositionLogits.Length, // Whether the top candidates matched everywhere.
                last_position_argmax_a = a.LastArgmax, // The top candidate of the last position in arm A.
                last_position_argmax_b = b.LastArgmax, // The same in arm B.
                last_position_decoded_a = a.LastDecoded, // The decoded token of arm A.
                last_position_decoded_b = b.LastDecoded, // The decoded token of arm B.
                complete_one_token_answer_equal = a.LastDecoded == b.LastDecoded, // Whether the one answer token matched as a whole.
                arm_a_correct_versus_gold = a.LastDecoded == spec.Gold, // Whether the answer of arm A matched the reference.
                arm_b_correct_versus_gold = b.LastDecoded == spec.Gold, // Whether the answer of arm B matched the reference.
                arm_a_call_wall_ms = a.CallWallMs, // The time of one call of arm A.
                arm_b_call_wall_ms = b.CallWallMs // The time of one call of arm B.
            };
        }).ToArray();

        var maxAbsoluteOverall = rowComparisons.Max(r => r.max_absolute_difference); // The largest absolute difference over the whole panel.
        var maxRelativeOverall = rowComparisons.Max(r => r.max_relative_difference); // The largest relative difference over the whole panel.
        var allArgmaxEqual = rowComparisons.All(r => r.all_argmax_equal); // Whether the top candidate matched everywhere.
        var allAnswersEqual = rowComparisons.All(r => r.complete_one_token_answer_equal); // Whether the whole answer token matched everywhere.
        var numericalParity = maxAbsoluteOverall <= MaxAbsoluteTolerance && maxRelativeOverall <= MaxRelativeTolerance
            && allArgmaxEqual && allAnswersEqual; // The full numeric match by the conditions of the passport.
        foreach (var row in rowComparisons) // Each row of the comparison is named in the log separately.
            Say($"сравнение {row.id}: позиций {row.positions_total}, главный кандидат совпал на {row.positions_with_equal_argmax}, "
                + $"наибольшая абсолютная разница {row.max_absolute_difference.ToString("E3", CultureInfo.InvariantCulture)}, "
                + $"относительная {row.max_relative_difference.ToString("E3", CultureInfo.InvariantCulture)}, "
                + $"знак A «{row.last_position_decoded_a}», знак B «{row.last_position_decoded_b}», эталон «{row.gold}»");

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            factor = new
            {
                what_differs = "только то, каким из двух открытых продуктовых входов прочитано одно и то же обученное состояние",
                arm_a = "03.TransformerModel/LlmModel.cs::Forward(tokenIds, training: false) — весь запрос одним проходом без кэша",
                arm_b = "03.TransformerModel/LlmModel.cs::ForwardWithCache(tokenIds, новый пустой 09.Inference/KvCache) — тот же запрос через путь кэша с нуля",
                product_copy_made = false, // There is no copy of the product algorithm: both arms are the real product.
                diff_file = "one-factor.diff", // Where the exact text of the difference is recorded.
                identical_in_both = new[]
                {
                    "обученное состояние S1", "номера знаков входа", "адаптеры q/v", "обучение выключено",
                    "форма входа [1, длина запроса]", "один вызов на строку", "порядок строк панели"
                },
                separate_cache_per_row = true // Each panel row has its own separate cache.
            },
            tolerances = new { max_absolute = MaxAbsoluteTolerance, max_relative = MaxRelativeTolerance, dtype = "float32" },
            relative_difference_rule = "|a-b| / max(|a|,|b|); при обоих нулях относительная разница считается нулевой",
            rows = rowComparisons, // The row-by-row comparison of the arms with the guard of the cache.
            summary = new
            {
                max_absolute_difference = maxAbsoluteOverall, // The largest absolute difference over the panel.
                max_relative_difference = maxRelativeOverall, // The largest relative difference over the panel.
                all_positions_argmax_equal = allArgmaxEqual, // Whether the top candidate matched everywhere.
                all_complete_answers_equal = allAnswersEqual, // Whether the whole answer token matched everywhere.
                numerical_parity_within_card_tolerances = numericalParity // The outcome by the conditions of the passport.
            },
            full_logits_file = "arms-logits.json", // The full numbers of all the positions lie in a separate file.
            zero_adapter_control = new
            {
                executed = false, // The control with zero adapters was not performed in this attempt.
                classification = "контроль, не обучение", // The passport requires marking it exactly so.
                reason = "конечный бюджет паспорта — не более 20 прямых проходов модели — полностью израсходован "
                    + "назначенной программой (4 до обучения + 4 учебных + 4 полных + 4 кэш + 4 обычных); "
                    + "дозу повышать запрещено, поэтому плечо записано как не измеренное, а не как ноль",
                free_substitute_check = "вместо него выполнена бесплатная проверка тождества адаптеров: оба плеча читают "
                    + "один и тот же набор чисел адаптеров q/v, отпечаток совпадает до и после всех чтений"
            }
        }, Json));
        WriteText(Path.Combine(ResultRoot, "arms-logits.json"), JsonSerializer.Serialize(new
        {
            note = "полные логиты всех позиций обоих плеч; порядок позиций совпадает с порядком знаков входа",
            vocabulary_size = config.VocabSize, // How many numbers fall on one position.
            arm_a = armA.Select(ArmLogitsJson).ToArray(), // The full numbers of arm A.
            arm_b = armB.Select(ArmLogitsJson).ToArray() // The full numbers of arm B.
        }, Json));

        // ── 14. Four ordinary outputs after the training by the same generator ─────
        Say("четыре обычных выдачи после обучения: обычный TextGenerator.GenerateDetailed, один знак ответа");
        var ordinaryAllocationsBefore = GC.GetAllocatedBytesForCurrentThread(); // The memory allocations before the ordinary outputs.
        var ordinaryWatch = Stopwatch.StartNew(); // The time of the ordinary outputs.
        var ordinary = panel.Select(spec =>
        {
            var generator = new TextGenerator(model, tokenizer); // The same product generator on the same S1.
            var receipt = generator.GenerateDetailed(spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature,
                ReadoutTopK, ReadoutTopP, ReadoutSeed, null, CancellationToken.None); // Exactly the assigned reading settings.
            _modelForwards++; _forwardsOrdinary++; _generationsAfter++; // One prefill pass per output.
            var armBRow = armB.Single(r => r.RowId == spec.Id); // The cache path is exactly the generator's prefill path.
            var armARow = armA.Single(r => r.RowId == spec.Id); // The full pass of the same state.
            var logSoftmax = LogSoftmax(armARow.PositionLogits[^1]); // The log-probabilities from the numbers of arm A already obtained.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new
            {
                id = spec.Id, prompt = spec.Prompt, gold = spec.Gold, kind = spec.Kind, // The identification of the row.
                answer = receipt.Text, // What the ordinary generator actually output.
                correct = receipt.Text == spec.Gold, // Whether the answer matched the independent reference.
                stop_reason = receipt.StopReason, // Why the generation stopped.
                generated_token_count = receipt.GeneratedTokenCount, // How many tokens were output.
                prompt_token_count = receipt.PromptTokenCount, // How many tokens there were in the prompt.
                log_probability_plus = logSoftmax[plusTokenId], // The log-probability of the answer "+".
                log_probability_minus = logSoftmax[minusTokenId], // The log-probability of the answer "-".
                log_probability_gold = goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId], // For the right answer.
                log_probability_other = goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId], // For the wrong answer.
                log_probability_source = "последняя позиция плеча A; отдельный прямой проход на это не тратился",
                matches_arm_b_last_argmax = receipt.Text == armBRow.LastDecoded, // The comparison with the cache path, the very one that the generator takes.
                matches_arm_a_last_argmax = receipt.Text == armARow.LastDecoded // The comparison with the full pass.
            };
        }).ToArray();
        ordinaryWatch.Stop();
        var ordinaryAllocated = GC.GetAllocatedBytesForCurrentThread() - ordinaryAllocationsBefore; // The memory allocations of the ordinary outputs.
        foreach (var row in ordinary) // Each output is named on a separate line of the log.
            Say($"после обучения {row.id}: обычный ответ «{row.answer}», эталон «{row.gold}», совпало {(row.correct ? "да" : "нет")}");

        var ordinaryAgreesWithCachePath = ordinary.All(r => r.matches_arm_b_last_argmax); // The ordinary output must match the cache path.
        var ordinaryAgreesWithFullPath = ordinary.All(r => r.matches_arm_a_last_argmax); // And the full pass as well, if the arms match.

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            stage = "AFTER-TRAINING", // The designation of the stage.
            optimizer_step = momentsAfter.Step, // The optimizer step counter at this stage.
            weights_sha256 = trainableAfterSha, // The fingerprint of the trainable numbers at this stage.
            state_files = new { weights = "S1.weights.bin", optimizer = "S1.optimizer.bin", random = "S1.rng.json" },
            readout_settings = new
            {
                api = "Inference/TextGenerator.GenerateDetailed", // The ordinary open output of the product.
                max_new_tokens = ReadoutMaxNewTokens, temperature = ReadoutTemperature, top_k = ReadoutTopK,
                top_p = ReadoutTopP, verified_eos_token = (int?)null, seed = ReadoutSeed
            },
            rows = ordinary, // Four ordinary outputs with the log-probabilities next to them.
            consistency = new
            {
                ordinary_matches_cache_path = ordinaryAgreesWithCachePath, // The ordinary output goes along the cache path.
                ordinary_matches_full_path = ordinaryAgreesWithFullPath // And matches the full pass.
            }
        }, Json));

        // ── 15. The proof that S1 is unchanged during all the readings ─────────────
        var readEndTrainableSha = ParametersHash(trainable); // The trainable arrays after all the readings.
        var readEndFrozenSha = ParametersHash(frozen); // The frozen arrays after all the readings.
        var readEndOptimizerSha = Sha(optimizer.ExportPortableState(bindings).ToBytes()); // The moments after all the readings.
        var readEndRngSha = Sha256Text(JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step), Json)); // The generator after the readings.
        var readEndAdapterSha = ParametersHash(bindings.Select(b => b.Parameter)); // The q/v adapters after the readings.
        var stateUnchangedDuringReading = readStartTrainableSha == readEndTrainableSha
            && readStartFrozenSha == readEndFrozenSha
            && readStartOptimizerSha == readEndOptimizerSha
            && readStartRngSha == readEndRngSha
            && readStartAdapterSha == readEndAdapterSha; // All five fingerprints must match.
        if (!stateUnchangedDuringReading) throw new InvalidOperationException("P0901_STATE_CHANGED_DURING_READING"); // Otherwise the arms read different things.
        Say("неизменность состояния во время чтения доказана: веса, основа, моменты, генератор и адаптеры совпали до и после");

        // ── 16. The budget: the actual counters against the limit of the passport ──
        if (_modelForwards > PlannedModelForwards) throw new InvalidOperationException("P0901_FORWARD_BUDGET_EXCEEDED:" + _modelForwards);
        if (_backwards != PlannedBackwards) throw new InvalidOperationException("P0901_BACKWARD_COUNT:" + _backwards);
        if (_updates != PlannedUpdates) throw new InvalidOperationException("P0901_UPDATE_COUNT:" + _updates);
        if (_generationsBefore + _generationsAfter > PlannedGenerations) throw new InvalidOperationException("P0901_GENERATION_BUDGET_EXCEEDED");

        // ── 17. The fitness of the training comparison and the outcome of the hypothesis ──
        var t1Before = before.Single(r => r.Id == "T1").GreedyCorrect; // Whether the T1 skill was acquired before this programme.
        var t1After = ordinary.Single(r => r.id == "T1").correct; // Whether it was retained after four steps.
        var zeroToZero = before.Where(b => !b.GreedyCorrect && !ordinary.Single(o => o.id == b.Id).correct).Select(b => b.Id).ToArray();
        var validity = !actualParameterWrite || _updates != PlannedUpdates
            ? "INVALID_NO_TRAINING" // Without a real transition of the state the comparison is unfit.
            : !t1Before
                ? "INVALID_UNQUALIFIED_BEFORE" // Without a non-empty skill before the intervention the comparison is unfit.
                : "VALID_FOR_NAMED_UNIT"; // The transition took place and there is a non-empty skill before and after.
        var hypothesis = validity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN" // An unfit training comparison always leaves the hypothesis open.
            : numericalParity
                ? "SUPPORTED_FOR_NAMED_METRIC" // The reading paths matched within the tolerances of the passport.
                : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // The reading paths diverged beyond the tolerances.

        process.Refresh(); // The last refresh of the process readings.
        var metrics = new
        {
            experiment = "P09-PRIMARY-01", // The name of the experiment.
            subcase = "P09.1 — полный прямой проход против предзаполнения пустого кэша", // The assigned subcase.
            profile = "D01 — документация, знак результата C#", // The assigned check profile.
            domain = "документация: объяснение поведения C#-выражения через знак результата", // The domain topic of the training.
            learning = new
            {
                programme = "H64-RD", // The assigned training programme.
                order = new[] { "T1", "T2", "T1", "T2" }, // The order of the training rows.
                losses, // The losses of the four steps, computed before each one's own update.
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
                training_masks = maskEvidence, // The exact answer masks of the training rows.
                saved_state = new
                {
                    weights_file = "S1.weights.bin", weights_sha256 = s1WeightsSha, // The saved S1 weights.
                    optimizer_file = "S1.optimizer.bin", optimizer_sha256 = s1OptimizerSha, // The saved S1 moments.
                    random_file = "S1.rng.json", random_sha256 = s1RngSha // The saved S1 generator snapshot.
                },
                acquired_t1_before = t1Before, // Whether there was the T1 skill before this programme.
                acquired_t1_after = t1After, // Whether it was retained after.
                zero_to_zero_rows = zeroToZero, // The rows that are wrong both before and after.
                zero_to_zero_note = "эти строки не объявляются ни приобретением, ни удержанием"
            },
            state_immutability_during_reading = new
            {
                proven = stateUnchangedDuringReading, // The state did not change during the readings.
                trainable_sha256_before = readStartTrainableSha, trainable_sha256_after = readEndTrainableSha,
                frozen_sha256_before = readStartFrozenSha, frozen_sha256_after = readEndFrozenSha,
                optimizer_sha256_before = readStartOptimizerSha, optimizer_sha256_after = readEndOptimizerSha,
                random_state_sha256_before = readStartRngSha, random_state_sha256_after = readEndRngSha,
                adapters_sha256_before = readStartAdapterSha, adapters_sha256_after = readEndAdapterSha
            },
            comparison = new
            {
                rows = rowComparisons, // The row-by-row comparison of the arms.
                max_absolute_difference = maxAbsoluteOverall, // The largest absolute difference over the panel.
                max_relative_difference = maxRelativeOverall, // The largest relative difference over the panel.
                absolute_tolerance = MaxAbsoluteTolerance, relative_tolerance = MaxRelativeTolerance,
                all_positions_argmax_equal = allArgmaxEqual, // Whether the top candidate matched everywhere.
                all_complete_answers_equal = allAnswersEqual, // Whether the whole answer token matched everywhere.
                numerical_parity_within_card_tolerances = numericalParity, // The outcome by the conditions of the passport.
                ordinary_generation_matches_cache_path = ordinaryAgreesWithCachePath, // The ordinary output goes along the cache path.
                ordinary_generation_matches_full_path = ordinaryAgreesWithFullPath // And matches the full pass.
            },
            cost = new
            {
                arm_a_full_forward = new
                {
                    calls = _forwardsArmA, // How many full passes were performed.
                    wall_ms_total = armAWatch.Elapsed.TotalMilliseconds, // The total time of arm A.
                    wall_ms_per_call = armA.Select(r => new { row = r.RowId, ms = r.CallWallMs }).ToArray(), // The time of each call.
                    cpu_ms_total = armACpuMs, // The processor time of arm A.
                    allocated_bytes_total = armAAllocated, // The memory allocations of arm A.
                    process_peak_working_set_bytes_after_arm = armAPeakWorkingSet // The memory peak of the process after arm A.
                },
                arm_b_cache_prefill = new
                {
                    calls = _forwardsArmB, // How many prefills were performed.
                    wall_ms_total = armBWatch.Elapsed.TotalMilliseconds, // The total time of arm B.
                    wall_ms_per_call = armB.Select(r => new { row = r.RowId, ms = r.CallWallMs }).ToArray(), // The time of each call.
                    cpu_ms_total = armBCpuMs, // The processor time of arm B.
                    allocated_bytes_total = armBAllocated, // The memory allocations of arm B.
                    process_peak_working_set_bytes_after_arm = armBPeakWorkingSet // The memory peak of the process after arm B.
                },
                difference_b_minus_a = new
                {
                    wall_ms = armBWatch.Elapsed.TotalMilliseconds - armAWatch.Elapsed.TotalMilliseconds,
                    cpu_ms = armBCpuMs - armACpuMs,
                    allocated_bytes = armBAllocated - armAAllocated
                },
                measurement_boundary = "пик рабочего набора процесса не убывает, поэтому его нельзя отнести к одному плечу; "
                    + "раздельно сравнимы только время, процессорное время и выделения памяти, снятые вокруг каждого плеча",
                training_wall_ms = trainWatch.Elapsed.TotalMilliseconds, // The time of the training section.
                training_cpu_ms = trainCpuMs, // The processor time of the training section.
                training_allocated_bytes = trainAllocated, // The memory allocations over the training section.
                ordinary_generation_wall_ms = ordinaryWatch.Elapsed.TotalMilliseconds, // The time of the four ordinary outputs.
                ordinary_generation_allocated_bytes = ordinaryAllocated, // The memory allocations of the four ordinary outputs.
                run_wall_ms = Watch.Elapsed.TotalMilliseconds, // The time of the whole run.
                run_cpu_ms = (process.TotalProcessorTime - cpuStart).TotalMilliseconds, // The processor time of the whole run.
                process_peak_working_set_bytes = process.PeakWorkingSet64, // The memory peak of the process over the whole run.
                runtime_deadline_seconds = RuntimeDeadlineSeconds, // The time limit of the run from the passport.
                build_seconds = "записан запускателем в build.log" // The build time is measured by the launcher.
            },
            budget = new
            {
                planned = new
                {
                    model_forwards = PlannedModelForwards, backwards = PlannedBackwards, updates = PlannedUpdates,
                    generations = PlannedGenerations, reruns = PlannedRerunCount
                },
                actual = new
                {
                    model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                    forwards_arm_a_full = _forwardsArmA, forwards_arm_b_cache = _forwardsArmB,
                    forwards_ordinary_generation = _forwardsOrdinary, backwards = _backwards, updates = _updates,
                    generations = _generationsBefore + _generationsAfter, generations_before = _generationsBefore,
                    generations_after = _generationsAfter, reruns = 0
                },
                note = "логарифмические вероятности после обучения взяты из уже полученных чисел плеча A; "
                    + "отдельных прямых проходов на них не потрачено"
            },
            model = new
            {
                config, transformer_layers = config.NumLayers, trainable_parameter_arrays = trainable.Length,
                frozen_parameter_arrays = frozen.Length,
                lora = new { rank = 4, alpha = 8, dropout = 0, targets = new[] { "q_proj", "v_proj" } },
                logical_unit_flow_levels = "не применяется: опыт работает на уровне модели и её выдачи, уровни Unit/Flow не задействованы"
            },
            controls = new
            {
                cache_length_oracle = "выполнен внутри основной панели для каждой строки: начальная длина 0, конечная равна длине входа",
                repeated_token_ids_kept = "повторяющиеся номера знаков во входе оставлены как натуральный край и посчитаны",
                zero_adapter_control_executed = false,
                zero_adapter_control_classification = "контроль, не обучение",
                zero_adapter_control_reason = "бюджет 20 прямых проходов израсходован назначенной программой; "
                    + "повышать дозу запрещено, плечо записано как не измеренное",
                positional_full_vs_chunks_not_run = "подслучай P09.2 прямо исключён паспортом и не запускался"
            },
            limitations = new[]
            {
                "Проверен один подслучай на четырёх однознаковых строках одного профиля; это не закон о чтении вообще",
                "Сравнение сделано на одном обученном состоянии, одном зерне случайности и одном прогоне; разброс не оценивался",
                "Совпадение чисел и совпадение итогового знака — разные оси, они показаны раздельно",
                "Время, процессорное время и выделения памяти сняты в одном прогоне и шумны; причинность по ним не устанавливается",
                "Контроль с нулевыми адаптерами не выполнялся: для него нет прямых проходов в конечном бюджете",
                "Независимая проверка другим работником не выполнялась"
            }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json)); // The full metrics to disk.

        var overdue = Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds; // Whether the run did not go beyond the limit of the passport.
        WriteStatus(overdue ? "PARTIAL" : "COMPLETED", validity, hypothesis, null,
            overdue
                ? "прогон вышел за предел времени из паспорта; результат конечный частичный, доза не повышалась"
                : "опыт выполнен полностью: одно обучение, четыре чтения до, четыре полных прохода, четыре предзаполнения кэша и четыре обычных выдачи",
            metrics);
        Say($"исход: выполнение {(overdue ? "PARTIAL" : "COMPLETED")}, годность учебного сравнения {validity}, гипотеза {hypothesis}");
        Say($"наибольшая абсолютная разница по панели {maxAbsoluteOverall.ToString("E3", CultureInfo.InvariantCulture)} при допуске {MaxAbsoluteTolerance.ToString("E3", CultureInfo.InvariantCulture)}");
        Say($"прямых проходов {_modelForwards} из {PlannedModelForwards}; обратных {_backwards}; обновлений {_updates}; выдач {_generationsBefore + _generationsAfter}");
        return 0;
    }

    // ── Collecting the readings of one call of one arm ───────────────────────────────

    /// <summary>Breaks the model's output [1, length, vocabulary] down into the numbers by position and the top candidate.</summary>
    private static ArmRun BuildArmRun(string arm, PanelSpec spec, int[] ids, Tensor output, int vocabSize,
        double callWallMs, int? cacheLengthBefore, int? cacheLengthAfter, BpeTokenizer tokenizer)
    {
        if (output.Shape.Rank != 3) throw new InvalidOperationException("P0901_OUTPUT_RANK:" + output.Shape.Rank); // Three axes are expected.
        var dimensions = output.Shape.Dimensions; // The sizes of the output's axes.
        if (dimensions[0] != 1) throw new InvalidOperationException("P0901_OUTPUT_BATCH:" + dimensions[0]); // The batch is exactly one.
        if (dimensions[1] != ids.Length) throw new InvalidOperationException("P0901_OUTPUT_LENGTH:" + dimensions[1]); // There are as many positions as tokens.
        if (dimensions[2] != vocabSize) throw new InvalidOperationException("P0901_OUTPUT_VOCAB:" + dimensions[2]); // The width of the vocabulary must match.

        var positions = new float[ids.Length][]; // The numbers of each position separately.
        var argmax = new int[ids.Length]; // The top candidate of each position.
        for (var position = 0; position < ids.Length; position++)
        {
            var slice = new float[vocabSize]; // The numbers of one position.
            Array.Copy(output.Data, position * vocabSize, slice, 0, vocabSize); // The slice by the offset of the position.
            positions[position] = slice; // The numbers are saved as they are.
            var best = 0; // The number of the most probable token.
            for (var index = 1; index < slice.Length; index++) if (slice[index] > slice[best]) best = index;
            argmax[position] = best; // The top candidate of this position.
        }
        var lastArgmax = argmax[^1]; // The top candidate of the last position: this is exactly the answer.
        return new ArmRun(arm, spec.Id, ids, positions, argmax, lastArgmax,
            tokenizer.Decode([lastArgmax]), callWallMs, cacheLengthBefore, cacheLengthAfter);
    }

    /// <summary>The machine form of the full numbers of one arm on one row.</summary>
    private static object ArmLogitsJson(ArmRun run) => new
    {
        arm = run.Arm, row_id = run.RowId, // The identification of the arm and the row.
        prompt_token_ids = run.PromptTokenIds, // The token numbers of the input.
        position_argmax = run.PositionArgmax, // The top candidate of each position.
        last_position_argmax = run.LastArgmax, // The top candidate of the last position.
        last_position_decoded = run.LastDecoded, // The decoded token of the answer.
        cache_length_before = run.CacheLengthBefore, // The cache length before the call, if the cache took part.
        cache_length_after = run.CacheLengthAfter, // The cache length after the call, if the cache took part.
        logits_by_position = run.PositionLogits // The full numbers of all the positions.
    };

    // ── The exact text of the only factor ───────────────────────────────────────────

    /// <summary>Assembles the text of the difference between the two reading paths from the real bytes of the files.</summary>
    private static string BuildOneFactorDiff()
    {
        var modelPath = Root + "/03.TransformerModel/LlmModel.cs"; // Both product entries live here.
        var programPath = HostRoot + "/Program.cs"; // The two call points live here.
        var modelLines = File.ReadAllLines(modelPath); // All the lines of the product file of the model.
        var programLines = File.ReadAllLines(programPath); // All the lines of the experiment's host.

        var armABody = ExtractMethodBlock(modelLines, "internal Tensor Forward(", modelPath); // The body of the full pass.
        var armBBody = ExtractMethodBlock(modelLines, "public Tensor ForwardWithCache(", modelPath); // The body of the pass through the cache.
        var armACall = ExtractMarkedBlock(programLines, "МАРКЕР-ФАКТОР-A-НАЧАЛО", "МАРКЕР-ФАКТОР-A-КОНЕЦ", programPath); // The call of arm A.
        var armBCall = ExtractMarkedBlock(programLines, "МАРКЕР-ФАКТОР-B-НАЧАЛО", "МАРКЕР-ФАКТОР-B-КОНЕЦ", programPath); // The call of arm B.

        var text = new StringBuilder();
        text.AppendLine("# Единственный фактор опыта P09-PRIMARY-01, подслучай P09.1.");
        text.AppendLine("# Копии продуктового алгоритма в этом опыте НЕТ.");
        text.AppendLine("# Оба плеча — настоящие продуктовые методы одного файла LlmModel.cs.");
        text.AppendLine("# Различается только то, какой из двух открытых входов вызван на одном и том же состоянии.");
        text.AppendLine("# Обе стороны прочитаны из настоящих файлов во время прогона.");
        text.AppendLine("#");
        text.AppendLine($"# файл модели: {modelPath} sha256 {Sha(File.ReadAllBytes(modelPath))}");
        text.AppendLine($"# файл хозяина: {programPath} sha256 {Sha(File.ReadAllBytes(programPath))}");
        text.AppendLine();
        text.AppendLine("--- A: точка вызова плеча A в хозяине опыта");
        foreach (var line in armACall) text.AppendLine("-" + line);
        text.AppendLine("+++ B: точка вызова плеча B в хозяине опыта");
        foreach (var line in armBCall) text.AppendLine("+" + line);
        text.AppendLine();
        text.AppendLine("--- A: продуктовое тело полного прохода (LlmModel.Forward)");
        foreach (var line in armABody) text.AppendLine("-" + line);
        text.AppendLine("+++ B: продуктовое тело прохода через кэш (LlmModel.ForwardWithCache)");
        foreach (var line in armBBody) text.AppendLine("+" + line);
        return text.ToString();
    }

    /// <summary>The body of a method by its signature: from the signature to the matching closing brace.</summary>
    private static string[] ExtractMethodBlock(string[] lines, string needle, string path)
    {
        for (var start = 0; start < lines.Length; start++)
        {
            if (!lines[start].Contains(needle, StringComparison.Ordinal)) continue; // Not this line.
            var open = -1; // The number of the line with the opening brace of the body.
            for (var i = start; i < Math.Min(lines.Length, start + 12); i++)
            {
                var trimmed = lines[i].Trim(); // The line without indents.
                if (trimmed.StartsWith("{", StringComparison.Ordinal)) { open = i; break; } // This is a real body.
                if (trimmed.EndsWith(";", StringComparison.Ordinal)) break; // This is a short forwarding overload.
            }
            if (open < 0) continue; // We look for the next suitable signature.
            var depth = 0; // The nesting depth of the curly braces.
            for (var i = open; i < lines.Length; i++)
            {
                foreach (var character in lines[i])
                {
                    if (character == '{') depth++;
                    else if (character == '}') depth--;
                }
                if (depth == 0) return lines[start..(i + 1)]; // The body has ended.
            }
        }
        throw new InvalidOperationException("P0901_FACTOR_BLOCK_MISSING:" + needle + ":" + path);
    }

    /// <summary>The piece of the file marked by the marks, without the marks themselves.</summary>
    private static string[] ExtractMarkedBlock(string[] lines, string startMarker, string endMarker, string path)
    {
        var start = Array.FindIndex(lines, line => line.Contains(startMarker, StringComparison.Ordinal)); // The starting mark.
        var end = Array.FindIndex(lines, line => line.Contains(endMarker, StringComparison.Ordinal)); // The ending mark.
        if (start < 0 || end <= start) throw new InvalidOperationException("P0901_FACTOR_MARKERS_MISSING:" + startMarker + ":" + path);
        return lines[(start + 1)..end]; // The piece itself without the lines with the marks.
    }

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>The token numbers are turned into a tensor of the shape [1, length], as the product does it.</summary>
    private static Tensor IdsToTensor(int[] ids)
    {
        var values = ids.Select(id => (float)id).ToArray(); // The token numbers as floating-point numbers.
        return new Tensor(values, new TensorShape(1, values.Length)); // The same shape as in the product generator.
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
        forward_calls = row.ForwardCalls, // How many forward passes this reading cost.
        logits = row.Logits // The numbers of the last position of the prompt.
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P09-PRIMARY-01", // The name of the experiment.
            subcase = "P09.1", // The assigned subcase.
            profile = "D01", // The assigned check profile.
            host = HostRoot, // The root of the experiment's host.
            execution_status = state, // The outcome of the execution.
            learning_validity = validity, // The fitness of the training comparison.
            hypothesis_status = hypothesis, // What became of the tested hypothesis.
            hypothesis_text = "предзаполнение пустого хранилища ключей и значений даёт на каждой соответствующей позиции "
                + "те же числа, тот же главный кандидат и тот же целый односимвольный ответ, что и полный прямой проход "
                + "того же обученного состояния, в пределах допусков паспорта",
            real_training_performed = _updates > 0 && _backwards > 0, // Whether there was real training in the run.
            real_training_note = "четыре настоящих шага 04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep "
                + "с обратными проходами и применением AdamW; обучение предпочтению не выполнялось",
            error_code = code, // The refusal code, if there was one.
            detail, // The human explanation of the outcome.
            actual_counts = new
            {
                model_forwards = _modelForwards, forwards_before = _forwardsBefore, forwards_training = _forwardsTraining,
                forwards_arm_a_full = _forwardsArmA, forwards_arm_b_cache = _forwardsArmB,
                forwards_ordinary_generation = _forwardsOrdinary, backwards = _backwards, updates = _updates,
                generations_before = _generationsBefore, generations_after = _generationsAfter, reruns = 0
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
            throw new InvalidOperationException("P0901_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P0901_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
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
        if (bindings.Length == 0) throw new InvalidOperationException("P0901_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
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

    /// <summary>One call of one arm: the numbers of all the positions, the answer and the price of the call.</summary>
    private sealed record ArmRun(string Arm, string RowId, int[] PromptTokenIds, float[][] PositionLogits,
        int[] PositionArgmax, int LastArgmax, string LastDecoded, double CallWallMs,
        int? CacheLengthBefore, int? CacheLengthAfter);
}
