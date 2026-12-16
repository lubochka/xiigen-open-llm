// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The completion check R28-S1 for experiment P08-PRIMARY-01, subcase P08.3: CLOSING
// THE MISSED SECTION. This is NOT a new experiment and NOT a new training.
//
// The statement in human terms. Experiment eight distinguishes three sections: the real
// preparation by training; the choice of a token by the numbers obtained; the choice through two
// real text generators. The first two were performed, the third was not:
// the generator with the chosen sampler was only CREATED, while the answers of the arms
// were obtained by a direct call of the sampler. A created object and an accessible
// constructor are not equal to a called consumer.
//
// What this work does. It restores exactly that state after the training
// which the original experiment saved (the weights, the optimizer moments with the counter 404 and
// the state of the random number generator), and runs the four original rows
// through TWO real product text generators:
//   Arm A is the product sampler 09.Inference/Sampler.cs::Sample as it is;
//   Arm B is the successive cut-offs: first by the number of candidates, then by
//             the probability sum over those already selected, with the same corrected
//             strict boundary that now stands in the product.
// There is no training, no new updates and no change of the product here at all.
//
// What proves precisely the CALL of the generator and not the creation of an object:
//   1) the choice function is wrapped in a counter: exactly one call for each generation;
//   2) inside the wrapper a snapshot of the chain of calling frames is taken, and it must contain
//      the product's Inference.TextGenerator;
//   3) the generator reports the number of prefill forward passes and
//      the decoding of the output token, and its decision matches the token
//      that the choice function returned;
//   4) the logits received by the choice function are compared bit for bit with the saved
//      logits of the original attempt;
//   5) the random number generator belongs to the text generator: after the output its
//      next value equals the SECOND value of the seed's sequence, that
//      is, exactly one was spent.
//
// The traps closed explicitly here:
//   1) the expected tokens are READ from the saved arms.json and are not typed into the code;
//   2) the reference of the right answer is read from a separate gold-oracle.json and
//      is not passed into the generation;
//   3) the optimizer step counter must stay 404 after the whole work as well;
//   4) the historical copy of arm B is not changed and is not declared
//      a product candidate; its former non-strict boundary is named separately;
//   5) the resources are NOT measured here: that is a separate work order, the status is "not measured".
//
// The product code, the product tests, the original host of experiment P0801 and the former
// results are not changed. There are no write commands of the version control system here.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time and for the snapshot of the chain of calling frames.
using System.Globalization; // Needed for numbers and time in an invariant machine form.
using System.Security.Cryptography; // Needed for the real fingerprints of the inputs and the state.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the saved evidence and to write the receipt.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using P0801ConsumerBridge; // The bridge to the closed product entries of the token output.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using Tokenizer; // The product's vocabulary loader lives here.
using TrainingLoop.Optimizers; // AdamW and its portable state live here.
using TransformerModel; // The model and the snapshot of its generator state live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P0801ConsumerCompletion;

/// <summary>The host of the completion check R28-S1: the restoration of the state and eight outputs through the real generator.</summary>
internal static class Program
{
    // ── The paths ───────────────────────────────────────────────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string ParentHost = Root + "/experiments-v2/RP01-MICRO/P0801"; // The host of the original experiment.
    private const string ParentAttempt = ParentHost + "/results/attempt-0001"; // The parent attempt.
    private const string HostRoot = ParentHost + "/consumer-completion"; // The root of the completion check's host.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common trained start.
    private const string TokenizerAdapter = ParentHost + "/src/byte-identity-tokenizer.json"; // The byte-level vocabulary shim.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings of the set's producer.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The settings of the comparison of the arms: the same as in the original attempt ──
    private const int SamplingSeed = 20261027; // One random seed for each output of both arms.
    private const float ArmTemperature = 1.0f; // The output temperature in both arms.
    private const int ArmTopK = 2; // How many of the most probable candidates the first rule keeps.
    private const float ArmTopP = 0.6f; // What total probability the second rule gathers.
    private const int MaxNewTokens = 1; // Exactly one new answer token.
    private const int ExpectedOptimizerStep = 404; // The optimizer step counter must stay at this.

    // ── The finite budget of the completion check ───────────────────────────────────
    private const int PlannedGenerations = 8; // Four rows for each of the two arms.
    private const int PlannedPrefillForwards = 8; // One prefill forward pass per output.
    private const int PlannedSamplerCalls = 8; // One call of the choice function per output.
    private const int PlannedUpdates = 0; // There is not a single optimizer update.
    private const double RuntimeDeadlineSeconds = 120d; // The time limit of the completion check's run.

    // ── The counters of the actual work ─────────────────────────────────────────────
    private static int _generations; // How many generations were performed in reality.
    private static int _prefillForwards; // How many prefill forward passes were performed.
    private static int _decodeForwards; // How many continuation forward passes were performed.
    private static int _samplerCalls; // How many times the token choice function was called.
    private static int _updates; // How many optimizer updates were applied: it must stay zero.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the completion check's run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common writing settings.
    private static readonly List<string> Log = []; // The log of the completion check: it is written by its own writer in UTF-8.
    private static string _receiptRoot = ParentAttempt + "/consumer-completion-0001"; // The receipt's directory.

    /// <summary>The entry point of the completion check's executable file.</summary>
    private static int Main(string[] args)
    {
        try // Any refusal must get into the acceptance document and into a nonzero exit code.
        {
            _receiptRoot = ResolveReceiptRoot(args); // A name already taken is not deleted: the next free one is used.
            Directory.CreateDirectory(_receiptRoot); // The receipt's directory must exist before the first write.
            var code = Execute(); // The whole completion check is performed in one sequential pass.
            FlushLog(); // The log of the completion check is saved by its own writer.
            return code; // The exit code of the completion check's host.
        }
        catch (BlockedStateException blocked) // An unavailable or mismatching state is a separate outcome.
        {
            Say("BLOCKED_STATE: " + blocked.Message); // The human line of the blocking in the log.
            SafeStatus("BLOCKED_STATE", "BLOCKED_STATE", blocked.Message); // The acceptance document records the blocking.
            FlushLog(); // The log is saved in case of a blocking as well.
            Console.Error.WriteLine(blocked.Message); // A short explanation goes into the error stream.
            return 5; // A separate exit code of the blocking by the state.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into a successful receipt.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the log.
            SafeStatus("FAILED", "FAILED", error.Message); // The acceptance document records the refusal.
            FlushLog(); // The log is saved in case of a refusal as well.
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the completion check did not take place.
        }
    }

    /// <summary>The whole completion check: the identities of the inputs, the restoration of S1, eight outputs, the comparison, the receipt.</summary>
    private static int Execute()
    {
        Say($"каталог квитанции допроверки: {_receiptRoot}"); // Where all the evidence will go.

        // ── 1. The saved evidence of the parent attempt ────────────────────────────
        using var metricsDocument = JsonDocument.Parse(File.ReadAllBytes(ParentAttempt + "/metrics.json")); // The readings of the original experiment.
        var learning = metricsDocument.RootElement.GetProperty("learning"); // The part about the training section.
        var savedState = learning.GetProperty("saved_state"); // The fingerprints of the state AFTER the training.
        var declaredWeightsSha = savedState.GetProperty("weights_sha256").GetString()!; // The declared fingerprint of the S1 weights.
        var declaredOptimizerSha = savedState.GetProperty("optimizer_sha256").GetString()!; // The declared fingerprint of the S1 moments.
        var declaredRandomSha = savedState.GetProperty("random_sha256").GetString()!; // The declared fingerprint of the S1 generator snapshot.
        var parentStepBefore = learning.GetProperty("optimizer_step_before").GetInt32(); // The step counter before the parent's training.
        var parentStepAfter = learning.GetProperty("optimizer_step_after").GetInt32(); // The step counter after the parent's training.
        var parentUpdates = learning.GetProperty("updates_applied").GetInt32(); // The updates of the parent attempt.
        var parentBudget = metricsDocument.RootElement.GetProperty("budget").GetProperty("actual"); // The actual dose of the parent.
        var parentForwards = parentBudget.GetProperty("model_forwards").GetInt32(); // The forward passes of the parent.
        var parentBackwards = parentBudget.GetProperty("backwards").GetInt32(); // The backward passes of the parent.
        var parentSamples = parentBudget.GetProperty("samples").GetInt32(); // The counted samplings of the parent.
        var parentGreedy = parentBudget.GetProperty("greedy_outputs_before").GetInt32()
            + parentBudget.GetProperty("greedy_outputs_after").GetInt32(); // The greedy outputs of the parent.
        Say($"родительская попытка: счётчик шага {parentStepBefore} -> {parentStepAfter}, обновлений {parentUpdates}, прямых проходов {parentForwards}");

        // ── 2. The fingerprints of state S1 BEFORE the reading: not one byte is taken on trust ──
        var statePaths = new (string Role, string File, string Declared)[]
        {
            ("weights", ParentAttempt + "/S1.weights.bin", declaredWeightsSha), // The weights after the training.
            ("optimizer", ParentAttempt + "/S1.optimizer.bin", declaredOptimizerSha), // The moments and the step counter.
            ("random", ParentAttempt + "/S1.rng.json", declaredRandomSha) // The snapshot of the random number generator.
        };
        var stateBefore = new List<object>(statePaths.Length); // The inventory of the state before the reading.
        foreach (var entry in statePaths) // Each state file is checked separately.
        {
            if (!File.Exists(entry.File)) // A missing state file is a blocking and not a repeat of the training.
                throw new BlockedStateException("отсутствует файл состояния после обучения: " + entry.File);
            var actual = Sha(File.ReadAllBytes(entry.File)); // The real fingerprint of the bytes read.
            stateBefore.Add(new { role = entry.Role, path = entry.File, declared_sha256 = entry.Declared, actual_sha256 = actual, matches = actual == entry.Declared });
            if (actual != entry.Declared) // A mismatching fingerprint is a blocking and not a search for another file.
                throw new BlockedStateException($"отпечаток {entry.Role} не совпал с записанным в metrics.json: ожидали {entry.Declared}, прочитали {actual}");
            Say($"состояние {entry.Role}: отпечаток {actual[..16]}… совпал с записанным в metrics.json");
        }

        // ── 3. The fingerprints of the sources: the product's, its own and the historical ones ──
        using var parentSourcesDocument = JsonDocument.Parse(File.ReadAllBytes(ParentAttempt + "/source-hashes.json")); // The inventory of the parent's sources.
        var parentSources = parentSourcesDocument.RootElement.GetProperty("sources").EnumerateArray()
            .ToDictionary(x => x.GetProperty("role").GetString()!, x => x.GetProperty("sha256").GetString()!); // The role -> the parent's fingerprint.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_sampler", Root + "/09.Inference/Sampler.cs"), // The product token sampler.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The product text generator.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The model itself and its checkpoint.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("experiment_arm_b", ParentHost + "/src/B/P0801SequentialTopKTopPSampler.cs"), // The historical copy of arm B.
            ("experiment_program", ParentHost + "/Program.cs"), // The original host of the experiment.
            ("experiment_bridge", ParentHost + "/src/P0801SamplerBridge.cs"), // The original bridge of the experiment.
            ("experiment_diagnostics", ParentHost + "/src/P0801FilterDiagnostics.cs"), // The original restoration of the distribution.
            ("completion_program", HostRoot + "/Program.cs"), // The completion check's host itself.
            ("completion_bridge", HostRoot + "/src/ConsumerCompletionBridge.cs"), // The bridge of the completion check.
            ("completion_arm_b", HostRoot + "/src/SequentialTopKTopPSamplerStrict.cs"), // Arm B of the completion check with the strict boundary.
            ("completion_diagnostics", HostRoot + "/src/FilterDiagnostics.cs") // The restoration of the distribution of the completion check.
        };
        var sourceIdentity = sourceFiles.Select(entry =>
        {
            var exists = File.Exists(entry.Path); // Whether the file is on disk.
            var sha = exists ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ"; // The actual fingerprint of the bytes.
            var known = parentSources.TryGetValue(entry.Role, out var parentSha) ? parentSha : null; // What the parent recorded.
            return new
            {
                role = entry.Role, // The role of the file in the completion check.
                path = entry.Path, // Where the file lies.
                sha256 = sha, // The actual fingerprint of the bytes.
                parent_attempt_sha256 = known, // The fingerprint from the inventory of the parent attempt.
                unchanged_since_parent_attempt = known is null ? (bool?)null : known == sha // Whether it matches the parent's record.
            };
        }).ToArray();
        var historicalArmB = sourceIdentity.Single(x => x.role == "experiment_arm_b"); // The historical copy of arm B.
        if (historicalArmB.unchanged_since_parent_attempt != true) // Its bytes must stay the same.
            throw new InvalidOperationException("R28S1_HISTORICAL_ARM_B_CHANGED:" + historicalArmB.sha256);
        var productSampler = sourceIdentity.Single(x => x.role == "product_sampler"); // The product token sampler.
        var productSamplerChangedSinceParent = productSampler.unchanged_since_parent_attempt != true; // It was changed after the original attempt.
        Say(productSamplerChangedSinceParent
            ? "продуктовый выбиральщик изменился после исходной попытки: это отдельное исправление границы накопленной вероятности на строгую"
            : "продуктовый выбиральщик побайтово тот же, что в исходной попытке");
        Say("историческая копия плеча B побайтово совпадает с записью исходной попытки и не менялась");

        // ── 4. The panel rows, the reference and the expected tokens: everything is read from disk ──
        using var afterDocument = JsonDocument.Parse(File.ReadAllBytes(ParentAttempt + "/after.json")); // The readings after the training.
        var savedRows = afterDocument.RootElement.GetProperty("rows").EnumerateArray().Select(row => new SavedRow(
            row.GetProperty("id").GetString()!, // The identifier of the panel row.
            row.GetProperty("prompt").GetString()!, // The prompt itself.
            row.GetProperty("kind").GetString()!, // A training row or an exam row.
            row.GetProperty("greedy_text").GetString()!, // The greedy answer of the original attempt.
            row.GetProperty("logits").EnumerateArray().Select(v => v.GetSingle()).ToArray() // The saved S1 logits.
        )).ToArray();
        if (savedRows.Length != 4) throw new InvalidOperationException("R28S1_PANEL_SIZE:" + savedRows.Length); // The panel has exactly four rows.

        var goldByPrompt = JsonDocument.Parse(File.ReadAllBytes(ParentAttempt + "/gold-oracle.json")) // The independent reference of the original attempt.
            .RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(x => x.GetProperty("prompt").GetString()!, x => x.GetProperty("gold").GetString()!); // The prompt -> the right token.

        using var armsDocument = JsonDocument.Parse(File.ReadAllBytes(ParentAttempt + "/arms.json")); // The saved outputs of the arms.
        var savedDraw = armsDocument.RootElement.GetProperty("shared_draw").GetDouble(); // The very random value of the original attempt.
        var expected = armsDocument.RootElement.GetProperty("model_samples").EnumerateArray()
            .ToDictionary(
                x => x.GetProperty("arm").GetString()! + "/" + x.GetProperty("row_id").GetString()!, // The key "arm/row".
                x => new ExpectedSample(
                    x.GetProperty("selected_token_id").GetInt32(), // The expected token number.
                    x.GetProperty("decoded_answer").GetString()!, // Its decoding.
                    x.GetProperty("support_token_ids").EnumerateArray().Select(v => v.GetInt32()).ToArray(), // The expected composition of the candidates.
                    x.GetProperty("support_probabilities").EnumerateArray().Select(v => v.GetDouble()).ToArray())); // Their probabilities.
        if (expected.Count != 8) throw new InvalidOperationException("R28S1_EXPECTED_COUNT:" + expected.Count); // The eight expected outputs.
        Say($"ожидаемые знаки прочитаны из arms.json: {expected.Count} записей; случайная величина исходной попытки {savedDraw.ToString("R", CultureInfo.InvariantCulture)}");

        // ── 5. The vocabulary: the byte-level shim of the original experiment is read as it is ──
        if (!File.Exists(TokenizerAdapter)) // Without the vocabulary the restoration is impossible.
            throw new BlockedStateException("отсутствует побайтовый переходник словаря: " + TokenizerAdapter);
        var tokenizer = BpeTokenizer.Load(TokenizerAdapter); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("R28S1_TOKENIZER_VOCAB:" + tokenizer.VocabSize); // The vocabulary size must be 256.
        foreach (var probe in savedRows.Select(r => r.Prompt).Concat(["+", "-"])) // The shim is checked on the material itself.
        {
            var expectedIds = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expectedIds))
                throw new InvalidOperationException("R28S1_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        Say($"словарь: побайтовый переходник исходного опыта, «+»={tokenizer.Encode("+").Single()}, «-»={tokenizer.Encode("-").Single()}; общий tokenizer.json донора не загружается");

        // ── 6. The numeric configuration of the model from the description of the donor's generation ──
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

        // ── 7. Restoring EXACTLY state S1: the weights, the moments, the generator ──
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapter settings of the original experiment.
        var topologySha = Sha256Text(TopologyLiteral); // The topology identifier for the generator snapshot.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the adapter settings for the same snapshot.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of snapshot identifiers.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(ParentAttempt + "/S1.rng.json"))
            ?? throw new BlockedStateException("снимок генератора случайных чисел S1 не читается"); // The generator snapshot after the training.

        LlmModel model; // The model is declared outside the seed block so as to live on.
        using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The base is built with the same seed as in the set.
        LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream); // The q/v adapters are applied with the same seed and stream.
        model.LoadCheckpoint(ParentAttempt + "/S1.weights.bin"); // The weights AFTER the training are laid on top of the initial values.
        model.RestoreRandomState(randomSnapshot, randomIdentity); // The generator state is restored with a check of the identifiers.

        var bindings = AdapterBindings(model); // The bindings of the moments by the adapters actually attached.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f); // The optimizer with the settings of the original experiment.
        var portable = AdamWPortableState.FromBytes(File.ReadAllBytes(ParentAttempt + "/S1.optimizer.bin"))
            ?? throw new BlockedStateException("моменты оптимизатора S1 не читаются"); // The saved moments and step counter.
        if (portable.Step != ExpectedOptimizerStep) // The step counter must be exactly 404.
            throw new BlockedStateException($"счётчик шага оптимизатора не {ExpectedOptimizerStep}, а {portable.Step}");
        if (!optimizer.TryImportPortableState(bindings, portable)) // Without the moments this is not the same state.
            throw new BlockedStateException("оптимизатор отказался принять сохранённые моменты S1");

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The arrays that a training would change.
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray(); // The frozen arrays of the base.
        var trainableShaBefore = ParametersHash(trainable); // The fingerprint of the trainable arrays before the work.
        var frozenShaBefore = ParametersHash(frozen); // The fingerprint of the frozen arrays before the work.
        var checkpointShaBefore = CheckpointSha(model); // The fingerprint of the checkpoint bytes in memory before the work.
        Say($"состояние S1 восстановлено: обучаемых массивов {trainable.Length}, замороженных {frozen.Length}, счётчик шага {portable.Step}");
        Say($"байты контрольной точки в памяти {(checkpointShaBefore == declaredWeightsSha ? "совпали" : "НЕ совпали")} с сохранённым S1.weights.bin");

        // ── 8. Eight outputs through TWO real product text generators ───────────────
        var referenceRandom = new Random(SamplingSeed); // The reference sequence of the same seed.
        var referenceFirstDraw = referenceRandom.NextDouble(); // The first value: the choice function will see it.
        var referenceSecondDraw = referenceRandom.NextDouble(); // The second value: it must stay unused.
        if (referenceFirstDraw != savedDraw) // The random value must match the original attempt.
            throw new InvalidOperationException("R28S1_DRAW_DIFFERS:" + referenceFirstDraw.ToString("R", CultureInfo.InvariantCulture));
        Say($"случайная величина зерна {SamplingSeed}: {referenceFirstDraw.ToString("R", CultureInfo.InvariantCulture)} — та же, что в исходной попытке");

        var armA = new CountingSampler("A", ConsumerCompletionBridge.ProductSampler); // Arm A: the product sampler as it is.
        var armB = new CountingSampler("B", SequentialTopKTopPSamplerStrict.Sample); // Arm B: the successive cut-offs, the strict boundary.
        var generatorA = ConsumerCompletionBridge.CreateGeneratorWithSampler(model, tokenizer, armA.Invoke); // The real generator of arm A.
        var generatorB = ConsumerCompletionBridge.CreateGeneratorWithSampler(model, tokenizer, armB.Invoke); // The real generator of arm B.
        Say("построены два настоящих продуктовых порождателя текста; теперь через каждый выполняется фактическая выдача");

        var results = new List<ArmRun>(PlannedGenerations); // The actual outputs of the completion check.
        foreach (var row in savedRows) // The four panel rows in the saved order.
        {
            results.Add(RunThroughGenerator(generatorA, armA, row, goldByPrompt[row.Prompt], tokenizer, referenceFirstDraw, referenceSecondDraw)); // Arm A.
            results.Add(RunThroughGenerator(generatorB, armB, row, goldByPrompt[row.Prompt], tokenizer, referenceFirstDraw, referenceSecondDraw)); // Arm B.
        }

        // ── 9. Comparing the expected and the actual, the choice boundary, the reference ──
        var comparison = results.Select(run =>
        {
            var want = expected[run.Arm + "/" + run.RowId]; // What the original attempt recorded.
            return new
            {
                arm = run.Arm, // Which arm.
                row_id = run.RowId, // Which panel row.
                prompt = run.Prompt, // The prompt itself.
                kind = run.Kind, // A training row or an exam row.
                gold = run.Gold, // The independent reference of the right answer.
                parent_greedy_answer = run.ParentGreedyText, // The greedy answer of the original attempt on this row.
                expected_token_id = want.TokenId, // The expected token number from arms.json.
                actual_token_id = run.SelectedTokenId, // The actual token number from the generator.
                token_matches_expected = want.TokenId == run.SelectedTokenId, // Whether the token number matched.
                expected_decoded = want.Decoded, // The expected decoding.
                actual_decoded = run.DecodedToken, // The actual decoding of the token.
                generated_text = run.GeneratedText, // What the generator returned as the answer text.
                expected_support_token_ids = want.Support, // The expected composition of the candidates.
                actual_support_token_ids = run.Support, // The actually restored composition of the candidates.
                support_matches_expected = want.Support.SequenceEqual(run.Support), // Whether the composition matched.
                expected_support_probabilities = want.Probabilities, // The expected probabilities of the candidates.
                actual_support_probabilities = run.SupportProbabilities, // The actual probabilities of the candidates.
                probabilities_match_expected = want.Probabilities.Length == run.SupportProbabilities.Length
                    && want.Probabilities.Zip(run.SupportProbabilities).All(pair => pair.First == pair.Second), // Whether the probabilities matched.
                support_size = run.Support.Length, // How many candidates remained.
                gold_token_id = run.GoldTokenId, // The token number of the reference.
                gold_probability_after_filters = run.GoldProbability, // The probability of the reference after the cut-offs.
                gold_in_support = run.GoldInSupport, // Whether the reference remained among the candidates.
                random_draw = run.Draw, // The random value of this output.
                random_draw_source = "первая величина последовательности зерна; подтверждена остатком генератора после выдачи",
                answer_correct_versus_independent_gold = run.Correct, // Whether the answer matched the reference.
                strict_boundary_choice = run.StrictChoice, // The choice with the new strict boundary.
                legacy_boundary_choice = run.LegacyChoice, // The choice with the old non-strict boundary.
                boundary_changes_choice = run.StrictChoice != run.LegacyChoice, // Whether the boundaries diverge on these numbers.
                reconstruction_matches_actual = run.StrictChoice == run.SelectedTokenId, // The restoration agreed with the real output.
                logits_match_saved_attempt = run.LogitsMatchSaved, // The logits are bit for bit the same as in the original attempt.
                sampler_settings_seen = new { temperature = run.SeenTemperature, top_k = run.SeenTopK, top_p = run.SeenTopP }, // What the choice function received.
                sampler_calls_for_this_generation = run.SamplerCallsForThisGeneration, // Exactly one call of the choice function.
                prefill_forward_calls = run.PrefillForwardCalls, // The prefill forward passes.
                decode_forward_calls = run.DecodeForwardCalls, // The continuation forward passes.
                stop_reason = run.StopReason, // Why the generation stopped.
                generated_token_count = run.GeneratedTokenCount, // How many tokens were output.
                caller_chain = run.CallerChain, // The chain of calling frames inside the choice function.
                called_from_text_generator = run.CalledFromTextGenerator, // The call came from the product generator.
                rng_next_draw_after_generation = run.NextDrawAfterGeneration, // The next value of the same random generator.
                exactly_one_draw_consumed = run.ExactlyOneDrawConsumed // Exactly one random value was spent.
            };
        }).ToArray();

        var tokenMismatches = comparison.Count(c => !c.token_matches_expected); // How many tokens diverged from the expected ones.
        var reconstructionMismatches = comparison.Count(c => !c.reconstruction_matches_actual); // How many restorations diverged.
        var logitsMismatches = comparison.Count(c => !c.logits_match_saved_attempt); // How many rows diverged in the logits.
        var callerFailures = comparison.Count(c => !c.called_from_text_generator); // How many calls did not come from the generator.
        var drawFailures = comparison.Count(c => !c.exactly_one_draw_consumed); // How many outputs spent a number of values that is not one.
        var boundaryDivergences = comparison.Count(c => c.boundary_changes_choice); // On how many outputs the boundaries diverged.
        Say($"сверка: расхождений по знаку {tokenMismatches} из 8; по логитам {logitsMismatches} из 8; по восстановлению {reconstructionMismatches} из 8");
        Say(boundaryDivergences == 0
            ? "граница выбора: на этих числах старая нестрогая и новая строгая границы дают один и тот же знак во всех восьми выдачах"
            : $"граница выбора: выбор расходится на {boundaryDivergences} выдачах из 8");

        // ── 10. The state AFTER the work: not a single update, the counter stayed 404 ──
        var momentsAfter = optimizer.ExportPortableState(bindings); // The moments after the whole work.
        var optimizerShaAfter = Sha(momentsAfter.ToBytes()); // The fingerprint of the exported moments.
        var trainableShaAfter = ParametersHash(trainable); // The fingerprint of the trainable arrays after the work.
        var frozenShaAfter = ParametersHash(frozen); // The fingerprint of the frozen arrays after the work.
        var checkpointShaAfter = CheckpointSha(model); // The fingerprint of the checkpoint bytes in memory after the work.
        var randomAfter = model.CaptureRandomState(topologySha, loraSha, momentsAfter.Step); // The snapshot of the model's generator after the work.
        var randomAfterText = Normalize(JsonSerializer.Serialize(randomAfter, Json)); // Its text in the same form as on disk.
        var randomSavedText = Normalize(File.ReadAllText(ParentAttempt + "/S1.rng.json")); // The saved text of the generator snapshot.
        var stateAfter = statePaths.Select(entry =>
        {
            var sha = Sha(File.ReadAllBytes(entry.File)); // The fingerprint after the whole work.
            return new { role = entry.Role, path = entry.File, sha256_after_reading = sha, unchanged = sha == entry.Declared };
        }).ToArray();
        if (momentsAfter.Step != ExpectedOptimizerStep) // The step counter must stay 404.
            throw new InvalidOperationException("R28S1_OPTIMIZER_STEP_MOVED:" + momentsAfter.Step);
        if (_updates != PlannedUpdates) // There must be zero updates.
            throw new InvalidOperationException("R28S1_UPDATES_NOT_ZERO:" + _updates);
        Say($"после работы: счётчик шага оптимизатора {momentsAfter.Step}, обновлений {_updates}, обучаемые массивы {(trainableShaBefore == trainableShaAfter ? "не изменились" : "ИЗМЕНИЛИСЬ")}");

        // ── 11. The retention of the learned answer and the negative control ────────
        var retentionT1 = results.Where(r => r.RowId == "T1").All(r => r.Correct); // Whether the learned answer is retained by both arms.
        var negativeControlE1 = results.Where(r => r.RowId == "E1").All(r => !r.Correct && !r.GoldInSupport); // The reference is lost before the second rule.
        var correctByArm = new[] { "A", "B" }.Select(arm => new
        {
            arm, // Which arm.
            correct = results.Count(r => r.Arm == arm && r.Correct), // How many right answers.
            total = results.Count(r => r.Arm == arm) // How many rows in all.
        }).ToArray();
        Say($"удержание T1: {(retentionT1 ? "да, оба плеча выдали эталонный знак" : "нет")}; отрицательный контроль E1: {(negativeControlE1 ? "да, эталон отсутствует среди кандидатов у обоих плеч" : "нет")}");
        foreach (var arm in correctByArm) Say($"плечо {arm.arm}: верных ответов {arm.correct} из {arm.total}");

        // ── 12. The receipt of the completion check: append-only, overwriting nothing ──
        var outcome = tokenMismatches == 0 && logitsMismatches == 0 && reconstructionMismatches == 0
            && callerFailures == 0 && drawFailures == 0 && _generations == PlannedGenerations
            && _samplerCalls == PlannedSamplerCalls && _prefillForwards == PlannedPrefillForwards
            && _decodeForwards == 0 && _updates == 0
                ? "CONSUMER_ROUTE_EXECUTED_AND_MATCHED" // The consumer was really executed, the numbers agreed.
                : "CONSUMER_ROUTE_NEEDS_FIX"; // Something did not agree: this is honestly recorded and not smoothed over.

        var receipt = new
        {
            record = "R28-S1 допроверка пропущенного участка восьмого опыта", // What this record is.
            record_kind = "append-only continuation receipt", // Only an addition to an attempt already paid for.
            not_a_new_experiment = true, // This is not a new primary attempt.
            parent_attempt = ParentAttempt, // The parent attempt to which this belongs.
            parent_lineage = new
            {
                start_state = "S0 общего обученного старта h64-rms-row/v1", // Where the original attempt started from.
                supervised_updates_in_parent = parentUpdates, // How many updates were paid for by the parent.
                optimizer_step_before = parentStepBefore, // The step counter before the parent's training.
                optimizer_step_after = parentStepAfter, // The step counter after the parent's training.
                additional_updates_here = _updates, // How many updates the completion check added.
                optimizer_step_after_completion = momentsAfter.Step // The step counter after the completion check.
            },
            state_before_reading = stateBefore, // The fingerprints of the state before the reading.
            state_after_reading = stateAfter, // The fingerprints of the state after the whole work.
            state_in_memory = new
            {
                checkpoint_bytes_sha256_before = checkpointShaBefore, // The checkpoint bytes in memory before the work.
                checkpoint_bytes_sha256_after = checkpointShaAfter, // The same bytes after the work.
                checkpoint_bytes_match_saved_file = checkpointShaAfter == declaredWeightsSha, // Whether they matched the saved file.
                optimizer_bytes_sha256_after = optimizerShaAfter, // The bytes of the moments after the work.
                optimizer_bytes_match_saved_file = optimizerShaAfter == declaredOptimizerSha, // Whether they matched the saved file.
                trainable_sha256_before = trainableShaBefore, // The fingerprint of the trainable arrays before the work.
                trainable_sha256_after = trainableShaAfter, // The fingerprint of the trainable arrays after the work.
                trainable_unchanged = trainableShaBefore == trainableShaAfter, // The trainable arrays did not move.
                frozen_sha256_before = frozenShaBefore, // The fingerprint of the frozen arrays before the work.
                frozen_sha256_after = frozenShaAfter, // The fingerprint of the frozen arrays after the work.
                frozen_unchanged = frozenShaBefore == frozenShaAfter, // The frozen arrays did not move.
                model_random_state_text_unchanged = randomAfterText == randomSavedText // The snapshot of the model's generator is the same.
            },
            sources = sourceIdentity, // The fingerprints of the product, historical and own files.
            source_notes = new
            {
                historical_arm_b_untouched = true, // The historical copy of arm B was not changed.
                historical_arm_b_boundary = "в исторической копии осталась прежняя нестрогая граница «r <= acc» (строка 128)",
                completion_arm_b_boundary = "в плече B допроверки стоит исправленная строгая граница «r < acc», как в продукте (Sampler.cs, строка 100)",
                product_sampler_changed_since_parent_attempt = productSamplerChangedSinceParent, // The product sampler was changed after the original attempt.
                product_sampler_change_meaning = "изменение продуктового выбиральщика после исходной попытки — отдельное исправление границы "
                    + "накопленной вероятности на строгую; порядок отсечений «K, иначе p» в продукте не менялся",
                product_sampler_not_modified_here = true // In this work order the product sampler was not changed.
            },
            settings = new
            {
                temperature = ArmTemperature, top_k = ArmTopK, top_p = ArmTopP, // The parameters of both arms.
                seed = SamplingSeed, verified_eos_token = (int?)null, max_new_tokens = MaxNewTokens, // The seed, the end marker, the answer length.
                arm_a = "настоящая продуктовая функция 09.Inference/Sampler.cs::Sample как есть",
                arm_b = "последовательные отсечения: сначала по числу кандидатов, затем по сумме вероятностей на отобранных",
                both_arms_same_boundary = true, // The choice boundary is one and the same in both arms.
                consumer = "оба плеча вызваны ИЗ настоящего 09.Inference/TextGenerator через GenerateWithFirstDecision"
            },
            random_stream = new
            {
                reference_first_draw = referenceFirstDraw, // The first value of the reference sequence.
                reference_second_draw = referenceSecondDraw, // The second value of the reference sequence.
                saved_attempt_draw = savedDraw, // The random value recorded by the original attempt.
                first_draw_matches_saved_attempt = referenceFirstDraw == savedDraw, // Whether they matched.
                generations_with_exactly_one_draw_consumed = comparison.Count(c => c.exactly_one_draw_consumed), // How many outputs spent exactly one.
                remainder_meaning = "после каждой выдачи следующая величина генератора порождателя равна второй величине "
                    + "последовательности зерна: это и доказывает, что израсходована ровно одна"
            },
            calls = new
            {
                generations = _generations, // How many generations were performed.
                prefill_forward_calls = _prefillForwards, // The prefill forward passes.
                decode_forward_calls = _decodeForwards, // The continuation forward passes.
                sampler_invocations = _samplerCalls, // The calls of the token choice function.
                optimizer_updates = _updates, // The optimizer updates: it must be zero.
                backward_calls = 0, // There are no backward passes here at all.
                planned = new
                {
                    generations = PlannedGenerations, prefill_forward_calls = PlannedPrefillForwards,
                    sampler_invocations = PlannedSamplerCalls, optimizer_updates = PlannedUpdates
                }
            },
            cumulative_counts = new
            {
                parent_model_forwards = parentForwards, // The forward passes of the original attempt.
                completion_prefill_forwards = _prefillForwards, // The forward passes of the completion check.
                total_model_forwards = parentForwards + _prefillForwards, // The overall count of forward passes.
                parent_backwards = parentBackwards, // The backward passes of the original attempt are kept.
                parent_updates = parentUpdates, // The updates of the original attempt are kept.
                total_backwards = parentBackwards, // The overall count of backward passes did not change.
                total_updates = parentUpdates, // The overall count of updates did not change.
                parent_counted_samples = parentSamples, // The counted samplings of the original attempt.
                parent_counted_samples_breakdown = "8 случайных на логитах модели и 4 покомпонентных", // What they consist of.
                completion_stochastic_samples = _samplerCalls, // The random samplings of the completion check.
                total_stochastic_and_component_samples = parentSamples + _samplerCalls, // The overall count of the counted samplings.
                parent_greedy_sample_invocations = parentGreedy, // The greedy samplings of the original generations.
                parent_greedy_note = "жадные выборки исходных порождений считаются отдельно: они не входят в 12 засчитанных выборок",
                total_sample_invocations_all_runs = parentSamples + parentGreedy + _samplerCalls // All the calls of the choice function over the two runs.
            },
            comparison, // The row-by-row comparison of the expected and the actual.
            boundary_check = new
            {
                both_arms_use_strict_boundary = true, // There is one boundary in both arms.
                strict_boundary_text = "r < acc", // The new strict boundary.
                legacy_boundary_text = "r <= acc", // The old non-strict boundary.
                rows_where_choice_differs = boundaryDivergences, // How many outputs diverge.
                verdict = boundaryDivergences == 0
                    ? "на этих числах выбор не расходится ни на одной из восьми выдач"
                    : "выбор расходится; строки показаны в построчной сверке",
                note = "это проверка границы на уже полученных числах; отдельное исправление границы при нулевой случайной "
                    + "величине — другой ремонт, он здесь не измеряется и не приписывается порядку отсечений"
            },
            retention_and_control = new
            {
                t1_retained_by_both_arms = retentionT1, // The learned answer T1 is retained by both arms.
                t1_rows = results.Where(r => r.RowId == "T1")
                    .Select(r => new { arm = r.Arm, answer = r.DecodedToken, gold = r.Gold, gold_probability = r.GoldProbability, support_size = r.Support.Length }).ToArray(),
                e1_negative_control_holds = negativeControlE1, // The reference of E1 is absent among the candidates in both arms.
                e1_rows = results.Where(r => r.RowId == "E1")
                    .Select(r => new { arm = r.Arm, answer = r.DecodedToken, gold = r.Gold, gold_in_support = r.GoldInSupport, support_size = r.Support.Length }).ToArray(),
                correct_answers_by_arm = correctByArm, // The overall count of right answers by arm.
                note = "сужение состава кандидатов само по себе успехом не является: на T1 выросла именно вероятность эталона, "
                    + "а на E1 эталон потерян ещё до второго правила"
            },
            resources = new
            {
                status = "NOT_MEASURED", // The resources are not measured in this work order.
                reason = "измерение работы выбиральщика — отдельный наряд (третья часть); здесь нет ни прогрева, ни повторов, "
                    + "ни одинаковых измерительных окон, поэтому любое число отсюда было бы недостоверным"
            },
            outcome, // The outcome of the completion check.
            limitations = new[]
            {
                "Доказан фактический вызов потребителя на четырёх однознаковых строках одного профиля при одной случайной величине; это не закон о выдаче вообще",
                "Перенос последовательных отсечений в продукт этим НЕ выполнен и не разрешён: продуктовый выбиральщик не изменялся",
                "Расход и скорость работы выбиральщика не измерены; ресурсная ось остаётся «не измерено»",
                "Длинные ответы, конечный маркер, несколько случайных величин и равные значения на границе числа кандидатов не проверялись",
                "Состав оставленных кандидатов восстановлен повторением арифметики отсечений и сверен с настоящей выдачей; это не прямое наблюдение внутреннего тензора продукта"
            },
            elapsed_ms = Watch.Elapsed.TotalMilliseconds, // The time of the completion check's run.
            runtime_deadline_seconds = RuntimeDeadlineSeconds, // The time limit of the run.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) // The time of the end.
        };
        WriteText(Path.Combine(_receiptRoot, "receipt.json"), JsonSerializer.Serialize(receipt, Json)); // The machine receipt to disk.
        WriteText(Path.Combine(_receiptRoot, "report.md"), BuildReport(results, expected, retentionT1, negativeControlE1,
            boundaryDivergences, momentsAfter.Step, parentForwards, parentSamples, parentGreedy,
            productSamplerChangedSinceParent, outcome)); // The human report to disk.
        WriteStatus(outcome == "CONSUMER_ROUTE_EXECUTED_AND_MATCHED" ? "COMPLETED" : "NEEDS_FIX", outcome,
            outcome == "CONSUMER_ROUTE_EXECUTED_AND_MATCHED"
                ? "оба плеча исполнены через настоящий продуктовый порождатель текста; знаки, логиты и состав кандидатов сошлись с сохранёнными"
                : "что-то не сошлось: подробности в построчной сверке квитанции", receipt); // The acceptance document.
        Say($"итог допроверки: {outcome}");
        return outcome == "CONSUMER_ROUTE_EXECUTED_AND_MATCHED" ? 0 : 6; // A nonzero code if the comparison did not agree.
    }

    // ── The actual output through the real product text generator ───────────────────

    /// <summary>One output of one row by one arm: precisely the call of the generator and not the creation of an object.</summary>
    private static ArmRun RunThroughGenerator(TextGenerator generator, CountingSampler sampler, SavedRow row,
        string gold, BpeTokenizer tokenizer, double referenceFirstDraw, double referenceSecondDraw)
    {
        var callsBefore = sampler.Calls; // How many calls of the choice function there were before this output.
        var produced = generator.GenerateWithFirstDecision(
            row.Prompt, MaxNewTokens, ArmTemperature, ArmTopK, ArmTopP, SamplingSeed, null, CancellationToken.None); // The real generation.
        var callsForThisGeneration = sampler.Calls - callsBefore; // How many calls fell on this output.
        _generations++; // One more generation is performed.
        _prefillForwards += produced.PrefillForwardCalls; // The count of the prefill forward passes.
        _decodeForwards += produced.DecodeForwardCalls; // The count of the continuation forward passes.
        _samplerCalls += callsForThisGeneration; // The count of the calls of the choice function.

        if (callsForThisGeneration != 1) // There must be exactly one callback for each output.
            throw new InvalidOperationException($"R28S1_SAMPLER_CALLS_PER_GENERATION:{sampler.Arm}:{row.Id}:{callsForThisGeneration}");
        if (produced.Decision.SelectedTokenId != sampler.LastToken) // The decision of the generator must match the answer of the choice function.
            throw new InvalidOperationException($"R28S1_DECISION_SAMPLER_MISMATCH:{sampler.Arm}:{row.Id}");

        var logits = produced.Decision.Logits.ToArray(); // The logits from which the choice is made.
        var logitsMatchSaved = SameBits(logits, row.Logits); // The bitwise comparison with the saved logits of the original attempt.
        if (sampler.LastLogits is not { } seenLogits || !SameBits(seenLogits, logits)) // The choice function must have received the same numbers.
            throw new InvalidOperationException($"R28S1_SAMPLER_LOGITS_MISMATCH:{sampler.Arm}:{row.Id}");

        var tensor = new Tensor((float[])logits.Clone(), new TensorShape(logits.Length)); // Its own copy of the same logits.
        var distribution = sampler.Arm == "A"
            ? FilterDiagnostics.DistributionArmA(tensor, ArmTemperature, ArmTopK, ArmTopP) // The restoration of arm A's composition.
            : FilterDiagnostics.DistributionArmB(tensor, ArmTemperature, ArmTopK, ArmTopP); // The restoration of arm B's composition.
        var support = FilterDiagnostics.Support(distribution); // Which candidates remained after the cut-offs.
        var strictChoice = FilterDiagnostics.SelectStrict(distribution, referenceFirstDraw); // The choice with the new strict boundary.
        var legacyChoice = FilterDiagnostics.SelectLegacy(distribution, referenceFirstDraw); // The choice with the old non-strict boundary.

        var goldTokenId = tokenizer.Encode(gold).Single(); // The token number of the reference: the reference was not passed into the generation.
        var nextDraw = sampler.LastRandom!.NextDouble(); // The next value of the same random generator: taken AFTER the end of the output.
        var exactlyOneDraw = nextDraw == referenceSecondDraw; // It must be the second in the seed's sequence.
        var decoded = tokenizer.Decode([produced.Decision.SelectedTokenId]); // The decoding by the real text tokenizer.

        var run = new ArmRun(sampler.Arm, row.Id, row.Prompt, row.Kind, gold, row.GreedyText,
            produced.Decision.SelectedTokenId, decoded, produced.Receipt.Text,
            support, support.Select(i => (double)distribution.Data[i]).ToArray(),
            goldTokenId, distribution.Data[goldTokenId], distribution.Data[goldTokenId] > 0f, referenceFirstDraw,
            decoded == gold, strictChoice, legacyChoice, logitsMatchSaved, callsForThisGeneration,
            produced.PrefillForwardCalls, produced.DecodeForwardCalls, produced.Receipt.StopReason,
            produced.Receipt.GeneratedTokenCount, sampler.LastCallerChain,
            sampler.LastCallerChain.Any(frame => frame.StartsWith("Inference.TextGenerator", StringComparison.Ordinal)),
            nextDraw, exactlyOneDraw, sampler.LastTemperature, sampler.LastTopK, sampler.LastTopP);

        Say($"плечо {run.Arm} на {run.RowId}: выдан знак «{run.DecodedToken}» (номер {run.SelectedTokenId}), эталон «{run.Gold}», "
            + $"кандидатов {support.Length}, прямых проходов предзаполнения {run.PrefillForwardCalls}, вызовов выбора {callsForThisGeneration}, "
            + $"вызов пришёл из порождателя: {(run.CalledFromTextGenerator ? "да" : "НЕТ")}");
        return run; // The record of one actual output.
    }

    /// <summary>The bitwise equality of two sets of numbers: a comparison of the values and not of closeness.</summary>
    private static bool SameBits(float[] left, float[] right)
        => left.Length == right.Length
            && left.Zip(right).All(pair => BitConverter.SingleToInt32Bits(pair.First) == BitConverter.SingleToInt32Bits(pair.Second));

    /// <summary>The wrapper of the choice function: it counts the calls and takes a snapshot of the chain of calling frames.</summary>
    private sealed class CountingSampler
    {
        private readonly Func<Tensor, Random, float, int, float, int> _inner; // The real choice function of the arm.

        internal CountingSampler(string arm, Func<Tensor, Random, float, int, float, int> inner)
        {
            Arm = arm; // Which arm this is.
            _inner = inner; // What is called in reality.
        }

        internal string Arm { get; } // The identifier of the arm.
        internal int Calls { get; private set; } // How many times the choice function was called.
        internal float[]? LastLogits { get; private set; } // Which numbers the choice function received the last time.
        internal int LastToken { get; private set; } // Which token it returned the last time.
        internal Random? LastRandom { get; private set; } // The very random number generator of the text generator.
        internal float LastTemperature { get; private set; } // What temperature reached the choice function.
        internal int LastTopK { get; private set; } // What number of candidates reached the choice function.
        internal float LastTopP { get; private set; } // What probability sum reached the choice function.
        internal string[] LastCallerChain { get; private set; } = []; // The chain of calling frames of the last call.

        /// <summary>
        /// The callback itself: it is what proves that the generation path was executed.
        /// The random number generator is passed on AS IT IS, the very one that
        /// the text generator created; nothing is substituted and nothing is spent in advance.
        /// </summary>
        internal int Invoke(Tensor logits, Random random, float temperature, int topK, float topP)
        {
            Calls++; // One more actual call of the choice function.
            LastLogits = (float[])logits.Data.Clone(); // A copy of the received numbers for the raw evidence.
            LastRandom = random; // The text generator's random number generator is remembered but is not spent here.
            LastTemperature = temperature; // Which settings reached the choice function.
            LastTopK = topK; // How many candidates may be kept.
            LastTopP = topP; // What probability sum is to be gathered.
            LastCallerChain = CallerChain(); // Who exactly called this function right now.
            LastToken = _inner(logits, random, temperature, topK, topP); // The real choice of the token by the real function.
            return LastToken; // The generator receives the same token number.
        }

        /// <summary>The chain of calling frames: it must contain the product text generator.</summary>
        private static string[] CallerChain()
            => new StackTrace(fNeedFileInfo: false).GetFrames()
                .Select(frame => frame.GetMethod())
                .Where(method => method is not null)
                .Select(method => (method!.DeclaringType?.FullName ?? "?") + "." + method.Name)
                .Take(8)
                .ToArray();
    }

    // ── The human report of the completion check ────────────────────────────────────

    /// <summary>The report in Russian: what was checked, what came out and what is NOT proven.</summary>
    private static string BuildReport(IReadOnlyList<ArmRun> results, IReadOnlyDictionary<string, ExpectedSample> expected,
        bool retentionT1, bool negativeControlE1, int boundaryDivergences, int optimizerStep,
        int parentForwards, int parentSamples, int parentGreedy, bool productSamplerChanged, string outcome)
    {
        var text = new StringBuilder(); // The accumulator of the report's text.
        text.AppendLine("# Допроверка R28-S1: выбор знака прошёл через настоящий генератор текста");
        text.AppendLine();
        text.AppendLine("28 октября 2026. Это **не новый опыт и не новое обучение**: запись добавляется к уже оплаченной");
        text.AppendLine($"попытке `{ParentAttempt}`. Закрывается первая, обязательная часть пункта R28-S1 — доказательство,");
        text.AppendLine("что выбор знака действительно проходит через настоящий генератор текста, а не через прямой вызов");
        text.AppendLine("выбиральщика.");
        text.AppendLine();
        text.AppendLine("## Что было не доказано раньше");
        text.AppendLine();
        text.AppendLine("В восьмом опыте генератор с выбранным выбиральщиком только **создавался**, а ответы плеч получались");
        text.AppendLine("прямым вызовом выбиральщика. Созданный объект и доступный конструктор не равны вызванному потребителю.");
        text.AppendLine();
        text.AppendLine("## Как доказан именно вызов");
        text.AppendLine();
        text.AppendLine("1. Функция выбора обёрнута счётчиком: на каждое порождение ровно один обратный вызов.");
        text.AppendLine("2. Внутри обёртки снята цепочка вызывающих кадров; в ней стоит продуктовый `Inference.TextGenerator`.");
        text.AppendLine("3. Генератор отчитался числом прямых проходов предзаполнения и расшифровкой выданного знака;");
        text.AppendLine("   его решение совпало с тем знаком, который вернула функция выбора.");
        text.AppendLine("4. Логиты, полученные функцией выбора, побитово совпали с сохранёнными логитами исходной попытки.");
        text.AppendLine("5. Генератор случайных чисел принадлежит порождателю: после выдачи его следующая величина равна");
        text.AppendLine("   второй величине последовательности зерна, то есть израсходована ровно одна.");
        text.AppendLine();
        text.AppendLine("## Состояние после обучения");
        text.AppendLine();
        text.AppendLine("Восстановлено ровно то состояние, которое сохранил исходный опыт: веса, моменты оптимизатора и снимок");
        text.AppendLine("генератора случайных чисел. Отпечатки сошлись с записанными в `metrics.json`. Счётчик шага оптимизатора");
        text.AppendLine($"остался **{optimizerStep}**: дополнительных обновлений ноль, обратных проходов ноль, обучения не было.");
        text.AppendLine();
        text.AppendLine("## Ожидаемое против фактического");
        text.AppendLine();
        text.AppendLine("Ожидаемые знаки прочитаны из `arms.json` по плечу и строке; эталон правильного ответа прочитан из");
        text.AppendLine("отдельного `gold-oracle.json` и в порождение не передавался.");
        text.AppendLine();
        text.AppendLine("| Плечо | Строка | Ожидался | Выдан | Совпало | Кандидатов | Вероятность эталона | Эталон среди кандидатов | Случайная величина |");
        text.AppendLine("|---|---|---|---|---|---:|---:|---|---|");
        foreach (var run in results)
        {
            var want = expected[run.Arm + "/" + run.RowId]; // The expected record of the original attempt.
            text.AppendLine($"| {run.Arm} | {run.RowId} | {want.TokenId} «{want.Decoded}» | "
                + $"{run.SelectedTokenId} «{run.DecodedToken}» | {(want.TokenId == run.SelectedTokenId ? "да" : "НЕТ")} | "
                + $"{run.Support.Length} | {run.GoldProbability.ToString("F8", CultureInfo.InvariantCulture)} | "
                + $"{(run.GoldInSupport ? "да" : "нет")} | {run.Draw.ToString("R", CultureInfo.InvariantCulture)} |");
        }
        text.AppendLine();
        text.AppendLine("## Граница выбора");
        text.AppendLine();
        text.AppendLine("В обоих плечах стоит одна и та же **исправленная строгая** граница накопленной вероятности «r < acc» —");
        text.AppendLine("та же, что сейчас в продукте. Историческая экспериментальная копия плеча B сохраняет прежнюю нестрогую");
        text.AppendLine("границу «r <= acc»; она не менялась и кандидатом продукта не объявляется.");
        text.AppendLine();
        text.AppendLine(boundaryDivergences == 0
            ? "На этих числах выбор при старой и новой границе **не расходится ни на одной из восьми выдач**."
            : $"Выбор расходится на {boundaryDivergences} выдачах из восьми; строки видны в построчной сверке квитанции.");
        text.AppendLine();
        text.AppendLine("## Удержание и отрицательный контроль");
        text.AppendLine();
        text.AppendLine(retentionT1
            ? "Учебная строка T1: выученный ответ удержан обоими плечами."
            : "Учебная строка T1: выученный ответ удержан НЕ обоими плечами.");
        text.AppendLine(negativeControlE1
            ? "Экзаменационная строка E1: отрицательный контроль держится — правильный знак отсутствует среди кандидатов у обоих плеч, второе правило его вернуть не может."
            : "Экзаменационная строка E1: отрицательный контроль НЕ подтвердился.");
        text.AppendLine();
        foreach (var arm in new[] { "A", "B" })
            text.AppendLine($"- Плечо {arm}: верных ответов {results.Count(r => r.Arm == arm && r.Correct)} из {results.Count(r => r.Arm == arm)}.");
        text.AppendLine();
        text.AppendLine("Сужение состава кандидатов само по себе успехом не является: на T1 выросла именно вероятность эталона,");
        text.AppendLine("а на E1 правильный знак потерян ещё до второго правила.");
        text.AppendLine();
        text.AppendLine("## Фактическая доза и общий счёт");
        text.AppendLine();
        text.AppendLine($"- Этой работой: порождений {_generations}, прямых проходов предзаполнения {_prefillForwards},");
        text.AppendLine($"  прямых проходов продолжения {_decodeForwards}, случайных выборов {_samplerCalls}, обновлений {_updates}.");
        text.AppendLine($"- Прямые проходы нарастающим итогом: исходные {parentForwards} плюс эти {_prefillForwards} = {parentForwards + _prefillForwards}.");
        text.AppendLine("- Четыре обратных прохода и четыре обновления исходной попытки сохраняются без изменений.");
        text.AppendLine($"- Исходные {parentSamples} выборов — это 8 случайных и 4 покомпонентных; плюс эти {_samplerCalls} случайных = {parentSamples + _samplerCalls}.");
        text.AppendLine($"- Ещё {parentGreedy} жадных выборов исходных порождений считаются отдельно; всего вызовов функции выбора по двум прогонам {parentSamples + parentGreedy + _samplerCalls}.");
        text.AppendLine();
        text.AppendLine("## Что НЕ доказано");
        text.AppendLine();
        text.AppendLine("- Перенос последовательных отсечений в продукт этим **не выполнен** и не разрешён: продуктовый");
        text.AppendLine("  выбиральщик `09.Inference/Sampler.cs` в этом наряде не изменялся.");
        text.AppendLine(productSamplerChanged
            ? "- Продуктовый выбиральщик отличается от того, что был на исходной попытке: это отдельное исправление границы"
                + " накопленной вероятности на строгую, а не изменение порядка отсечений."
            : "- Продуктовый выбиральщик побайтово тот же, что был на исходной попытке.");
        text.AppendLine("- Расход памяти и время работы выбиральщика **не измерены**: ресурсная ось остаётся «не измерено»,");
        text.AppendLine("  это третья часть и отдельный наряд.");
        text.AppendLine("- Длинные ответы, конечный маркер, несколько случайных величин и равные значения на границе числа");
        text.AppendLine("  кандидатов здесь не проверялись.");
        text.AppendLine("- Состав оставленных кандидатов восстановлен повторением арифметики отсечений и сверен с настоящей");
        text.AppendLine("  выдачей; это не прямое наблюдение внутреннего тензора продукта.");
        text.AppendLine();
        text.AppendLine($"Итог: `{outcome}`.");
        return text.ToString(); // The ready text of the report.
    }

    // ── Small auxiliary means ───────────────────────────────────────────────────────

    /// <summary>The next free name of the receipt's directory: a name already taken is not deleted.</summary>
    private static string ResolveReceiptRoot(string[] args)
    {
        if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])) // The launcher may name the directory itself.
            return args[0].Replace('\\', '/').TrimEnd('/');
        for (var number = 1; number <= 9999; number++) // The first free number is looked for.
        {
            var candidate = $"{ParentAttempt}/consumer-completion-{number:0000}"; // The name of the candidate.
            if (!Directory.Exists(candidate)) return candidate; // A free name is found.
        }
        throw new InvalidOperationException("R28S1_NO_FREE_RECEIPT_NAME"); // No free names are left.
    }

    /// <summary>Writing the acceptance document in case of a refusal: the refusal itself must not hide behind a failed write.</summary>
    private static void SafeStatus(string state, string outcome, string detail)
    {
        try // A failed write of the acceptance document must not replace the original reason.
        {
            Directory.CreateDirectory(_receiptRoot); // The receipt's directory must exist.
            WriteStatus(state, outcome, detail, null); // The acceptance document without a full receipt.
        }
        catch (Exception error) // If this did not succeed either, the reason is visible in the error stream.
        {
            Console.Error.WriteLine("приёмный документ не записан: " + error.Message);
        }
    }

    /// <summary>The acceptance document of the completion check: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string outcome, string detail, object? receipt)
        => WriteText(Path.Combine(_receiptRoot, "status.json"), JsonSerializer.Serialize(new
        {
            record = "R28-S1 допроверка пропущенного участка восьмого опыта", // What this record is.
            parent_attempt = ParentAttempt, // The parent attempt.
            host = HostRoot, // The root of the completion check's host.
            execution_status = state, // The outcome of the execution.
            outcome, // The outcome of the comparison.
            detail, // The human explanation of the outcome.
            new_training_performed = false, // There is no new training here.
            git_write_or_ref_commands_run = "NONE", // There are no write commands of the version control system.
            actual_counts = new
            {
                generations = _generations, prefill_forward_calls = _prefillForwards,
                decode_forward_calls = _decodeForwards, sampler_invocations = _samplerCalls,
                optimizer_updates = _updates, backward_calls = 0
            },
            elapsed_ms = Watch.Elapsed.TotalMilliseconds, // The time of the run.
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), // The time of the end.
            receipt // The full receipt, when there is one.
        }, Json));

    /// <summary>A log line with a time stamp: it is accumulated and written by its own writer.</summary>
    private static void Say(string line)
    {
        var entry = $"[{DateTime.Now:HH:mm:ss}] {line}"; // A log line with a time stamp.
        Log.Add(entry); // The log is accumulated in the memory of the completion check's host.
        Console.WriteLine(entry); // The same line is visible in the live output; the log does not depend on the console.
    }

    /// <summary>Saving the log of the completion check: UTF-8 without a byte order mark, LF line breaks.</summary>
    private static void FlushLog()
    {
        try // A failed write of the log must not hide the main outcome.
        {
            WriteText(Path.Combine(_receiptRoot, "host.log"), string.Join("\n", Log)); // The log by its own writer.
        }
        catch (Exception error) // If the log was not written, this is visible in the error stream.
        {
            Console.Error.WriteLine("журнал допроверки не записан: " + error.Message);
        }
    }

    /// <summary>The fingerprint of the bytes in lower-case hexadecimal characters.</summary>
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of the text in the UTF-8 encoding without a byte order mark.</summary>
    private static string Sha256Text(string literal) => Sha(new UTF8Encoding(false).GetBytes(literal));

    /// <summary>The fingerprint of the model's checkpoint bytes, taken in memory without writing to disk.</summary>
    private static string CheckpointSha(LlmModel model)
    {
        using var stream = new MemoryStream(); // A buffer in memory: the historical files are not touched.
        model.SaveCheckpointToStream(stream); // The product's regular saving of a checkpoint.
        return Sha(stream.ToArray()); // The fingerprint of the resulting bytes.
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
        if (bindings.Length == 0) throw new InvalidOperationException("R28S1_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
        return bindings;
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

    /// <summary>Bringing the text to the required form: LF line breaks, without trailing spaces.</summary>
    private static string Normalize(string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.TrimEnd())
            .ToArray(); // Any line breaks are converted to LF, trailing spaces are removed.
        var body = string.Join("\n", lines).TrimEnd('\n'); // Extra empty lines at the end are removed.
        return body.Length == 0 ? string.Empty : body + "\n"; // The file ends with exactly one line break.
    }

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
        => File.WriteAllText(path, Normalize(text), new UTF8Encoding(false));

    /// <summary>An unavailable or mismatching state after the training: a repeat of the training is forbidden.</summary>
    private sealed class BlockedStateException : Exception
    {
        internal BlockedStateException(string message) : base(message) { }
    }

    /// <summary>A saved panel row of the original attempt.</summary>
    private sealed record SavedRow(string Id, string Prompt, string Kind, string GreedyText, float[] Logits);

    /// <summary>The expected output of one arm on one row, read from arms.json.</summary>
    private sealed record ExpectedSample(int TokenId, string Decoded, int[] Support, double[] Probabilities);

    /// <summary>One actual output of one arm through the real text generator.</summary>
    private sealed record ArmRun(string Arm, string RowId, string Prompt, string Kind, string Gold,
        string ParentGreedyText, int SelectedTokenId, string DecodedToken, string GeneratedText,
        int[] Support, double[] SupportProbabilities, int GoldTokenId, double GoldProbability, bool GoldInSupport,
        double Draw, bool Correct, int StrictChoice, int LegacyChoice, bool LogitsMatchSaved,
        int SamplerCallsForThisGeneration, int PrefillForwardCalls, int DecodeForwardCalls,
        string StopReason, int GeneratedTokenCount, string[] CallerChain, bool CalledFromTextGenerator,
        double NextDrawAfterGeneration, bool ExactlyOneDrawConsumed,
        float SeenTemperature, int SeenTopK, float SeenTopP);
}
