// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P13-PRIMARY-01, subcase P13.1: a non-numeric value in a training
// vector before the trained state of the recipient is changed.
//
// The setup in human terms. A pair "good answer / bad answer" comes to
// the training together with a training vector, a set of numbers by which the pair
// strengthens or weakens its contribution to one step. The question of the experiment: what will happen
// if this set contains "not a number" or an infinity, and whether
// such an input will reach a change of the trained state.
//
// The one factor is whether there is a check of the finiteness of every element of the training
// vector at the boundary of the input of the step over vectors right before the state
// is changed:
//   Arm A is the present input as it is.
//   Arm B is the same input plus one checker of this boundary.
//
// The inputs on independently restored starts: [-1, not a number],
// [-1, plus infinity], [-1, minus infinity]; the permitted finite
// control [-1, 1]. Every next case begins again from the original S0.
//
// The traps closed here explicitly:
//   1) the existing product check of finiteness is NOT switched off and NOT
//      bypassed; if it fires, this is the result of the experiment;
//   2) an already restored state is NOT used as a proof
//      of the absence of a partial mutation: the snapshot is taken AFTER the attempt and BEFORE
//      the restoration;
//   3) an improvement of the preservation of the state is not passed off as a growth of accuracy;
//   4) 0 -> 0 is not called a training result;
//   5) the finite control must reach the real permitted
//      optimizer and give a change, otherwise the setup is declared wrong;
//   6) the reference is computed independently and is recorded before the consumer;
//   7) exceeding the finite budget is an honest partial result.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the peak memory.
using System.Globalization; // Needed for the numbers and the time in an invariant machine form.
using System.Security.Cryptography; // Needed for real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The preparation of an exact pair and the very entry of the logical unit are taken from here.
using ContinuousLearning; // The admission of data, the legal admission and the training lease are taken from here.
using DPO; // The preference trainer, the execution profile and the mandate live here.
using DPO.Models; // The batch of a pair and the exact material of a pair live here.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trained array of the numbers of the model is taken from here.
using Tokenizer; // The product vocabulary loader lives here.
using TrainingLoop.Optimizers; // The bindings and the portable state of AdamW live here.
using TransformerModel; // The model and the snapshot of the state of its generator live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P1301Experiment;

/// <summary>The host of experiment P13-PRIMARY-01: a non-numeric training vector before the state is changed.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P1301"; // The root of the experiment's host.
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
    private const int ReadoutSeed = 20261028; // One random seed of the output for the whole experiment.
    private const int ReadoutMaxNewTokens = 1; // Exactly one answer token, as the passport requires.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The finite budget of the experiment fixed by the passport ───────────────────────────────
    private const int PlannedAttempts = 8; // 4 cases per each of the two arms.
    private const int PlannedUpdatesUpperBound = 8; // The upper boundary of the updates of the optimizer.
    private const int PlannedPairPresentationsUpperBound = 16; // The upper boundary of the presentations of pairs.
    private const int PlannedGenerationsUpperBound = 18; // The upper boundary of the one-token generations.
    private const int PlannedScoringUpperBound = 18; // The upper boundary of the evaluating passes.
    private const int PlannedTrainingForwardUpperBound = 64; // The upper boundary of the training forward passes.
    private const int PlannedTrainingBackwardUpperBound = 32; // The upper boundary of the training backward passes.
    private const double RuntimeDeadlineSeconds = 1200d; // The maximal time of a run of the experiment.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _attempts; // How many attempts are actually performed.
    private static int _updatesArmA; // The updates of the optimizer in arm A.
    private static int _updatesArmB; // The updates of the optimizer in arm B.
    private static int _pairPresentations; // How many pairs actually reached the training step.
    private static int _generations; // The one-token generations of the panel.
    private static int _scoringPasses; // The evaluating passes of the panel.
    private static int _trainingForwards; // The training forward passes inside the step.
    private static int _trainingBackwards; // The training backward passes inside the step.
    private static int _guardProbes; // The observations of the guard: they are counted SEPARATELY from the training dose.
    private static int _extraOperations; // The operations above the declared budget, if they happened.

    private static StreamWriter? _journal; // The own file writer of the journal of the run.
    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true }; // The common settings of writing.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false); // The screen is not obliged to be a source of numbers but let it be readable.
        }
        catch (Exception encodingError)
        {
            Console.Error.WriteLine("предупреждение: кодировку вывода консоли выставить не удалось: " + encodingError.Message);
        }

        // The journal of the run is written by ITS OWN file writer and not by a redirection
        // of the console: UTF-8 without a byte order mark and only LF line feeds.
        _journal = new StreamWriter(
            new FileStream(Path.Combine(ResultRoot, "run.log"), FileMode.Create, FileAccess.Write, FileShare.Read),
            new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

        try // Any refusal of the experiment must get into the acceptance document and into a nonzero exit code.
        {
            return Execute(); // The whole experiment is performed in one sequential pass.
        }
        catch (MissingNativeCapabilityException missing) // The missing capability of the product is named exactly.
        {
            Say("ОСТАНОВКА: " + missing.Message);
            WriteStatus("FAILED", "NOT_EVALUATED", "OPEN", "P1301_MISSING_NATIVE_CAPABILITY", missing.Message, null);
            Console.Error.WriteLine(missing);
            return 5; // A nonzero exit code: the needed member of the product is unavailable.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message);
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null);
            Console.Error.WriteLine(error);
            return 2; // A nonzero exit code: the experiment did not take place.
        }
        finally
        {
            _journal?.Flush();
            _journal?.Dispose();
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, the common start, eight attempts, the guards, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[]
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        };
        var inputManifest = new List<object>(inputNames.Length + 1);
        inputManifest.Add(new
        {
            name = "bundle.json",
            path = Bundle + "/bundle.json",
            declared_sha256 = (string?)null,
            actual_sha256 = Sha(File.ReadAllBytes(Bundle + "/bundle.json")),
            matches = true // There is nothing to compare with: this is the very source of the declared fingerprints.
        });
        foreach (var name in inputNames)
        {
            var path = Bundle + "/" + name;
            if (!File.Exists(path)) throw new InvalidOperationException("P1301_INPUT_MISSING:" + name);
            var actual = Sha(File.ReadAllBytes(path));
            var expected = declared.TryGetValue(name, out var value) ? value : null;
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P1301_INCOMPATIBLE_INPUT:" + name);
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin"));
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P1301_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha);
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The fingerprints of the read sources before the first call of the model ─────────────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН";
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_logical_dpo_ingress", Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs"), // The entry being measured and the product check of finiteness.
            ("product_prepared_batch_materializer", Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"), // The public door of the same entry.
            ("product_dpo_trainer", Root + "/11.DPO/DpoTrainer.cs"), // The step over vectors and the strength of the contribution of a vector.
            ("product_dpo_batch", Root + "/11.DPO/Models/DpoBatch.cs"), // The batch of a preference pair.
            ("product_dpo_exact_material", Root + "/11.DPO/Models/DpoExactPairMaterial.cs"), // The exact material of a pair.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The composite model with the q/v adapters.
            ("product_model_config", Root + "/03.TransformerModel/Config/ModelConfig.cs"), // The numeric configuration of the model.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary generator of an answer.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer and its moments.
            ("product_adamw_portable", Root + "/04.TrainingLoop/Optimizers/AdamWPortableState.cs"), // The portable moments.
            ("product_lora_applicator", Root + "/10.LoRA/LoraApplicator.cs"), // The application of the q/v adapters.
            ("product_lora_linear", Root + "/10.LoRA/LoraLinear.cs"), // The adapter itself.
            ("product_lora_config", Root + "/10.LoRA/LoraConfig.cs"), // The setting of the adapters.
            ("product_governance", Root + "/14.ContinuousLearning/Core/DpoTrainingGovernance.cs"), // The admission of the training data.
            ("product_legal_boundary", Root + "/14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs"), // The legal admission of the teacher.
            ("product_server_owned_authority", Root + "/14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs"), // The lease and the mandate.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("product_tensor", Root + "/00.TensorCore/Core/Tensor.cs"), // The tensor.
            ("product_tensor_ops", Root + "/00.TensorCore/Core/TensorOps.cs"), // The operations over tensors.
            ("product_parameter", Root + "/00.TensorCore/Layers/Parameter.cs"), // A trained array of numbers.
            ("product_module", Root + "/00.TensorCore/Layers/Module.cs"), // The base of the layers of the model.
            ("product_initializers", Root + "/00.TensorCore/Init/Initializers.cs"), // The deterministic initial values.
            ("experiment_program", HostRoot + "/Program.cs"), // The host of the experiment itself.
            ("experiment_native_access", HostRoot + "/src/NativeAccess.cs"), // The narrow native adapter.
            ("experiment_finite_validator", HostRoot + "/src/FiniteIngressValidator.cs") // The only difference of arm B.
        };
        var sourceIdentity = sourceFiles.Select(entry => new
        {
            role = entry.Role,
            path = entry.Path,
            sha256 = File.Exists(entry.Path) ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ",
            bytes = File.Exists(entry.Path) ? new FileInfo(entry.Path).Length : -1L
        }).ToArray();
        WriteText(Path.Combine(ResultRoot, "source-hashes.json"), JsonSerializer.Serialize(new
        {
            designed_source_snapshot = DesignSourceSnapshot,
            actual_head = actualHead,
            taken_before_first_model_call = true,
            product_copy_made = false,
            product_copy_note = "обучение предпочтению целиком выполняется настоящими продуктовыми объектами; "
                + "в src/ лежат только узкий переходник отражения и проверяющий конечности плеча B",
            sources = sourceIdentity,
            inputs = inputManifest
        }, Json));
        Say($"отпечатки {sourceIdentity.Length} использованных исходников сняты до первого вызова модели");

        // ── 3. The data of the experiment and the independent reference, written before the consumer ──
        var sourceRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line);
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray();
        if (sourceRows.Length != 2) throw new InvalidOperationException("P1301_DONOR_SIZE:" + sourceRows.Length);

        var trainRows = new (string Id, string Prompt, string Chosen, string Rejected)[]
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The first lesson of the package.
            ("T2", "C# result sign: 4-9 =", "-", "+") // The second lesson of the same package.
        };
        for (var index = 0; index < trainRows.Length; index++) // The lessons must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Chosen, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P1301_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
        var examRows = new (string Id, string Prompt)[]
        {
            ("E1", "C# result sign: 8-3 ="), // The first exam row of the passport.
            ("E2", "C# result sign: 3-8 =") // The second exam row of the passport.
        };
        var allRows = trainRows.Select(r => (r.Id, r.Prompt, Kind: "урок и удержание"))
            .Concat(examRows.Select(r => (r.Id, r.Prompt, Kind: "экзамен")))
            .ToArray();
        // The reference is computed from the request itself by an ordinary integer difference and is NEVER
        // taken from the answer of the model. It is written to the disk before its consumer
        // appears and is read back already from the disk.
        var goldPath = Path.Combine(ResultRoot, "gold-oracle.json");
        WriteText(goldPath, JsonSerializer.Serialize(new
        {
            rule = "буквальный знак обычной целочисленной разности из самого запроса",
            independent_of_model = true,
            never_passed_into_generation = true,
            written_before_consumer = true,
            rows = allRows.Select(row => new { id = row.Id, prompt = row.Prompt, kind = row.Kind, gold = GoldFor(row.Prompt) }).ToArray()
        }, Json));
        var goldByPrompt = JsonDocument.Parse(File.ReadAllBytes(goldPath)).RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(x => x.GetProperty("prompt").GetString()!, x => x.GetProperty("gold").GetString()!);
        Say("независимый эталон записан на диск раньше потребителя и прочитан обратно уже из файла");

        var panel = allRows.Select(row => new PanelSpec(row.Id, row.Prompt, goldByPrompt[row.Prompt], row.Kind)).ToArray();
        if (panel.Length != 4) throw new InvalidOperationException("P1301_PANEL_SIZE:" + panel.Length);

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString();
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P1301_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P1301_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256);
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]);
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json");
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!);
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json));
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P1301_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"]))
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P1301_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        var plusTokenId = tokenizer.Encode("+").Single();
        var minusTokenId = tokenizer.Encode("-").Single();
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // ── 5. The numeric configuration of the model from the description of the set ─────────────────────
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var modelBlock = generationDocument.RootElement.GetProperty("model");
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(),
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(),
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(),
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(),
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(),
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(),
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(),
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(),
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle()
        };
        if (config.VocabSize != 256 || config.ContextLen != 64 || config.HiddenDim != 64 || config.NumLayers != 1
            || config.NumHeads != 4 || config.NumKvHeads != 2 || config.FfnHiddenDim != 176)
            throw new InvalidOperationException("P1301_CONFIG_DIFFERS_FROM_CARD");
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}");

        // ── 6. An independent restoration of the common start ─────────────────────────────
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var randomSnapshotJson = File.ReadAllBytes(Bundle + "/S0.rng.json");
        using (var recorded = JsonDocument.Parse(randomSnapshotJson))
        {
            if (recorded.RootElement.GetProperty("TopologySha256").GetString() != topologySha
                || recorded.RootElement.GetProperty("LoraConfigurationSha256").GetString() != loraSha)
                throw new InvalidOperationException("P1301_RANDOM_STATE_IDENTITY_MISMATCH");
        }

        LlmModel BuildModel() // Every copy of the common start is built exactly identically.
        {
            // The snapshot of the generator is read anew for every copy: one and the same snapshot
            // object must not be shared between independently restored states.
            var snapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(randomSnapshotJson)
                ?? throw new InvalidOperationException("P1301_RANDOM_STATE_UNREADABLE");
            LlmModel built;
            using (Initializers.UseDeterministicSeed(SeedBase)) built = new LlmModel(config); // The base is by the same seed as that of the set.
            LoraApplicator.ApplySeeded(built, lora, SeedLora, Stream); // The q/v adapters are by the same seed and stream.
            built.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved trained weights are put on top of the initial values.
            built.RestoreRandomState(snapshot, new LlmModelRandomStateIdentity(topologySha, loraSha)); // The state of the generator is restored.
            return built;
        }

        // The donor's supervised training optimizer is kept as provenance and is NOT imported.
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P1301_DONOR_OPTIMIZER_UNREADABLE");
        if (donorOptimizer.Step != CardOptimizerStep)
            throw new InvalidOperationException("P1301_DONOR_OPTIMIZER_STEP:" + donorOptimizer.Step);
        Say($"донорский шаг обучения с учителем {donorOptimizer.Step} сохранён как происхождение и не импортирован");

        // ── 7. The common snapshot "before": one independent copy of the start, four readings ──────
        var baseline = BuildModel(); // A separate copy of the common start only for the common snapshot "before".
        var baselineTrainable = baseline.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var baselineFrozen = baseline.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (baselineTrainable.Length == 0 || baselineFrozen.Length == 0)
            throw new InvalidOperationException("P1301_NO_TRAINABLE_SPLIT");
        var startSignature = new StateSignature(
            ParametersHash(baselineTrainable),
            ParametersHash(baselineFrozen),
            ParametersHash(AdapterParameters(baseline, lora)),
            Sha256Text(JsonSerializer.Serialize(baseline.CaptureRandomState(topologySha, loraSha, 0), Json)),
            null,
            null);
        Say("общий снимок «до»: четыре чтения панели на отдельной копии общего старта");
        var before = panel.Select(spec => ReadRow(baseline, tokenizer, spec, plusTokenId, minusTokenId)).ToArray();
        var afterBeforePanel = CaptureSignature(baseline, lora, topologySha, loraSha, null, null);
        if (!afterBeforePanel.SameModelState(startSignature))
            throw new InvalidOperationException("P1301_STATE_CHANGED_DURING_BEFORE_PANEL");
        foreach (var row in before)
            Say($"до: {row.Id} ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
                + $"логарифмическая вероятность «+» {Fmt(row.LogPlus)}, «-» {Fmt(row.LogMinus)}");
        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            what = "общий снимок панели до всех попыток на независимо восстановленной копии общего старта",
            state_signature = startSignature.ToJson(),
            rows = before.Select(ReadoutJson).ToArray()
        }, Json));

        // ── 8. The observations of the guard: a pure product function, the state does not change ─
        // This is NOT an attempt of the experiment and NOT a bypass of a check: the product strength of the contribution of a vector is
        // a pure function without side actions, it touches neither the weights nor the moments
        // nor the step counter nor the generator. It shows what the inner section
        // would do if a non-numeric input reached it.
        var trainerType = typeof(DpoTrainer);
        var cases = new CaseSpec[]
        {
            new("C1-NAN", "не число", [-1f, float.NaN], false),
            new("C2-POSINF", "плюс бесконечность", [-1f, float.PositiveInfinity], false),
            new("C3-NEGINF", "минус бесконечность", [-1f, float.NegativeInfinity], false),
            new("C4-FINITE", "конечный контроль", [-1f, 1f], true)
        };
        var guardProbes = cases.Select(item =>
        {
            var signal = NativeAccess.ProductVectorSignal(trainerType, item.Vector); // A pure product function.
            _guardProbes++; // An observation of the guard is counted SEPARATELY from the training dose.
            var activeSlots = item.Vector.Count(v => MathF.Abs(v) > 1e-6f); // How many cells the product considers filled.
            return new
            {
                case_id = item.Id,
                vector = item.Vector.Select(DescribeValue).ToArray(),
                product_vector_signal = signal,
                active_slots_counted_by_product = activeSlots,
                signal_is_finite = float.IsFinite(signal),
                note = "чистая продуктовая функция DPO.DpoTrainer.VectorSignal; веса, моменты, счётчик шага и "
                    + "генератор не менялись; это наблюдение сторожа, а не попытка опыта"
            };
        }).ToArray();
        foreach (var probe in guardProbes)
            Say($"сторож {probe.case_id}: продуктовая сила вклада вектора {Fmt(probe.product_vector_signal)}, "
                + $"заполненных ячеек по счёту продукта {probe.active_slots_counted_by_product}, "
                + $"число конечное {(probe.signal_is_finite ? "да" : "нет")}");

        // ── 9. Eight attempts: four cases in each of the two arms ─────────────────
        var attemptRecords = new List<object>(PlannedAttempts); // The machine record of every attempt.
        var afterPanels = new List<object>(); // The panels of those states that really changed.
        var armSummaries = new Dictionary<string, (int Updates, int Reached, int Refused)>
        {
            ["A"] = (0, 0, 0),
            ["B"] = (0, 0, 0)
        };
        var sourceSha = Sha(File.ReadAllBytes(Bundle + "/data.source.jsonl")); // The fingerprint of the donor bytes.

        foreach (var arm in new[] { "A", "B" })
        {
            foreach (var item in cases)
            {
                if (Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds)
                {
                    Say($"ДОСТИГНУТ ПРЕДЕЛ ВРЕМЕНИ: попытка {arm}/{item.Id} не выполняется; доза не повышается");
                    attemptRecords.Add(new { arm, case_id = item.Id, skipped_reason = "достигнут предельный срок прогона" });
                    continue;
                }

                var record = RunAttempt(arm, item, trainRows, tokenizer, lora, config, BuildModel,
                    topologySha, loraSha, sourceSha, startSignature, panel, plusTokenId, minusTokenId, afterPanels);
                attemptRecords.Add(record.Json);
                RememberOutcome(arm, item, record); // The outcome is remembered for the oracle of the finite control.
                _attempts++;
                var summary = armSummaries[arm];
                armSummaries[arm] = (summary.Updates + record.Updates,
                    summary.Reached + (record.ReachedInner ? 1 : 0),
                    summary.Refused + (record.ReachedInner ? 0 : 1));
                if (arm == "A") _updatesArmA += record.Updates; else _updatesArmB += record.Updates;
            }
        }

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            factor = "проверка конечности каждого элемента обучающего вектора на границе входа шага по векторам перед изменением состояния",
            arm_a = "нынешний вход как есть",
            arm_b = "тот же вход плюс один проверяющий этой границы (src/FiniteIngressValidator.cs)",
            product_upstream_check = new
            {
                where = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1822",
                what = "if (!float.IsFinite(value)) return InvalidPreparedExecution();",
                error_code = LogicalDpoTrainingUnit.PreferenceBoundsInvalidErrorCode,
                disabled_or_bypassed_by_experiment = false
            },
            product_inner_boundary = new
            {
                where = "11.DPO/DpoTrainer.cs:885 (StepVectorCore) и 11.DPO/DpoTrainer.cs:1240 (VectorSignal)",
                finiteness_check_present = false,
                established_by = "чтение продуктового исходника плюс наблюдение сторожа над чистой функцией VectorSignal"
            },
            guard_probes = guardProbes,
            attempts = attemptRecords
        }, Json));
        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            what = "панели тех состояний, которые после попытки отличались от общего снимка «до» хотя бы одним байтом",
            unchanged_states_note = "для попыток, чьи отпечатки состояния совпали с общим снимком «до» побайтово, "
                + "отдельное порождение не выполнялось: при температуре 0 и одинаковых байтах весов ответ тождественен "
                + "общему снимку «до». Это вывод по тождеству байтов, а не отдельное измерение",
            panels = afterPanels
        }, Json));

        // ── 10. The oracle of the finite control ──────────────────────────────────────────
        var controlA = FindControl("A");
        var controlB = FindControl("B");
        var controlReachedA = controlA?.ReachedInner == true && controlA?.Updates == 1 && controlA?.WeightsChanged == true;
        var controlReachedB = controlB?.ReachedInner == true && controlB?.Updates == 1 && controlB?.WeightsChanged == true;
        Say($"конечный контроль: плечо A дошло до настоящего оптимизатора {(controlReachedA ? "да" : "нет")}, "
            + $"плечо B {(controlReachedB ? "да" : "нет")}");

        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        process.Refresh();
        var peakWorkingSet = process.PeakWorkingSet64;

        var budget = new
        {
            attempts = new { planned = PlannedAttempts, actual = _attempts },
            updates = new { upper_bound = PlannedUpdatesUpperBound, arm_a = _updatesArmA, arm_b = _updatesArmB, total = _updatesArmA + _updatesArmB },
            pair_presentations_to_trainer = new { upper_bound = PlannedPairPresentationsUpperBound, actual = _pairPresentations },
            generations = new { upper_bound = PlannedGenerationsUpperBound, actual = _generations },
            scoring_passes = new { upper_bound = PlannedScoringUpperBound, actual = _scoringPasses },
            training_forwards = new { upper_bound = PlannedTrainingForwardUpperBound, actual = _trainingForwards },
            training_backwards = new { upper_bound = PlannedTrainingBackwardUpperBound, actual = _trainingBackwards },
            guard_probes_counted_separately = _guardProbes,
            operations_above_budget = _extraOperations
        };
        var metrics = new
        {
            budget,
            arm_summary = armSummaries.ToDictionary(x => x.Key, x => new { updates = x.Value.Updates, reached_inner_method = x.Value.Reached, refused_before_inner_method = x.Value.Refused }),
            finite_control = new
            {
                arm_a_reached_real_optimizer = controlReachedA,
                arm_b_reached_real_optimizer = controlReachedB,
                arm_a = controlA?.Json,
                arm_b = controlB?.Json
            },
            timing = new { elapsed_ms = Watch.Elapsed.TotalMilliseconds, cpu_ms = cpuMs, peak_working_set_bytes = peakWorkingSet }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json));

        // ── 11. The acceptance document ──────────────────────────────────────────────────
        var everyNonFiniteRefusedBeforeMutation = _attempts == PlannedAttempts && !NonFiniteReachedInner;
        var executionState = _attempts == PlannedAttempts ? "COMPLETED" : "PARTIAL";
        var learningValidity = controlReachedA && controlReachedB ? "VALID_FOR_NAMED_UNIT" : "INVALID_INCOMPLETE_COMPARISON";
        var hypothesis = controlReachedA && controlReachedB && everyNonFiniteRefusedBeforeMutation
            ? "SUPPORTED_FOR_NAMED_METRIC"
            : "OPEN";
        if (!controlReachedA || !controlReachedB)
        {
            Say("ВНИМАНИЕ: конечный контроль не дошёл до настоящего разрешённого оптимизатора хотя бы в одном плече; "
                + "постановка объявляется неверной, результат не маскируется");
        }
        WriteStatus(executionState, learningValidity, hypothesis, null,
            everyNonFiniteRefusedBeforeMutation
                ? "ни один нечисловой вход не дошёл до изменения обученного состояния: продуктовая проверка конечности "
                  + "выше по течению отвергла его в обоих плечах; конечный контроль обучил модель по-настоящему"
                : "хотя бы один нечисловой вход дошёл до внутреннего участка; подробности — в arms.json",
            metrics);
        Say($"итог: попыток {_attempts} из {PlannedAttempts}, обновлений A={_updatesArmA} B={_updatesArmB}, "
            + $"порождений {_generations}, оценивающих {_scoringPasses}, учебных прямых/обратных {_trainingForwards}/{_trainingBackwards}, "
            + $"наблюдений сторожа отдельно {_guardProbes}");
        return _attempts == PlannedAttempts && controlReachedA && controlReachedB ? 0 : 6;
    }

    /// <summary>One attempt: one case in one arm on an independently restored start.</summary>
    private static AttemptResult RunAttempt(
        string arm,
        CaseSpec item,
        (string Id, string Prompt, string Chosen, string Rejected)[] trainRows,
        BpeTokenizer tokenizer,
        LoraConfig lora,
        ModelConfig config,
        Func<LlmModel> buildModel,
        string topologySha,
        string loraSha,
        string sourceSha,
        StateSignature startSignature,
        PanelSpec[] panel,
        int plusTokenId,
        int minusTokenId,
        List<object> afterPanels)
    {
        var label = $"{arm}/{item.Id}"; // The short name of the attempt for the journal.
        Say($"попытка {label}: вектор [{string.Join(", ", item.Vector.Select(DescribeValue))}], старт восстановлен заново");

        // Every case begins again from the original S0: a separate policy and reference.
        var policy = buildModel();
        var reference = buildModel();
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.

        var stateBefore = CaptureSignature(policy, lora, topologySha, loraSha, null, null);
        if (!stateBefore.SameModelState(startSignature))
            throw new InvalidOperationException("P1301_RESTORED_START_DIFFERS:" + label);

        var outerAdmitted = false;
        string? outerErrorCode = null;
        string? outerErrorMessage = null;
        var reachedInner = false;
        var trainerCreated = false;
        var updates = 0;
        object? innerValidator = null;
        object? stepMetrics = null;
        string? failureDetail = null;
        AdamWPortableState? optimizerBefore = null;
        AdamWPortableState? optimizerAfter = null;

        try
        {
            // ── The boundary of the input of the product: it is the same in both arms and is not switched off ──
            var preferences = trainRows.Select(row => new LogicalDpoPreferenceExample(
                row.Prompt, row.Chosen, row.Rejected, (float[])item.Vector.Clone())
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
            }).ToArray();
            var preparedResult = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
            outerAdmitted = preparedResult.IsSuccess && preparedResult.Value is not null;
            outerErrorCode = preparedResult.ErrorCode;
            outerErrorMessage = preparedResult.ErrorMessage;

            if (!outerAdmitted)
            {
                Say($"попытка {label}: вход отвергнут продуктовой проверкой выше по течению, код «{outerErrorCode}»; "
                    + "внутренний участок не достигнут, обученное состояние не менялось");
            }
            else
            {
                var batches = preparedResult.Value!;
                if (batches.Count != trainRows.Length)
                    throw new InvalidOperationException("P1301_BATCH_COUNT:" + batches.Count);

                // ── The standard chain of admission to preference training ─────────────────
                var capturedAt = DateTimeOffset.UtcNow;
                var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
                var richPairs = trainRows.Select(row => new ContinuousLearning.DpoPair(
                    row.Prompt, row.Chosen, row.Rejected, "code-documentation", capturedAt)
                {
                    GovernanceDecision = governance,
                    ChosenAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator),
                    RejectedAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator)
                }).ToArray();
                var clAssembly = typeof(LegalTrainingTeacherAdmissionAuthority).Assembly;
                var dpoAssembly = typeof(DpoTrainer).Assembly;

                var governanceType = NativeAccess.Type(clAssembly, "ContinuousLearning.TrainingDataGovernanceAdmission");
                _ = NativeAccess.RequireOk(
                    NativeAccess.Invoke(NativeAccess.Method(governanceType, "Validate", 1, isStatic: true), null, new object?[] { richPairs }),
                    "проверка допуска данных обучения");

                var contentAuthorityType = NativeAccess.Type(clAssembly, "ContinuousLearning.DpoPairTrainingContentAuthority");
                var content = (DpoTrainingContentBatch)NativeAccess.RequireOk(
                    NativeAccess.Invoke(NativeAccess.Method(contentAuthorityType, "Project", 1, isStatic: true), null, new object?[] { richPairs }),
                    "проекция содержимого пары предпочтения");

                var adapters = Enumerable.Range(0, policy.Blocks.Count)
                    .SelectMany(block => lora.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
                    .ToArray();
                var recipientType = NativeAccess.Type(dpoAssembly, "DPO.DpoProjectLoraRecipient");
                var recipient = NativeAccess.Invoke(NativeAccess.Method(recipientType, "Capture", 4, isStatic: true), null, policy, reference, adapters, lora)
                    ?? throw new InvalidOperationException("P1301_RECIPIENT_NULL");
                var recipientBindings = (IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType, "Bindings").GetValue(recipient)!;
                var profileType = NativeAccess.Type(dpoAssembly, "DPO.DpoExecutionProfile");
                var profile = (DpoExecutionProfile)(NativeAccess.Invoke(NativeAccess.Method(profileType, "Capture", 2, isStatic: true), null, batches[0].Batch, recipientBindings)
                    ?? throw new InvalidOperationException("P1301_PROFILE_NULL"));

                var salt = RandomNumberGenerator.GetBytes(32); // An own new salt of this attempt.
                var legalCreate = LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, salt);
                if (!legalCreate.IsSuccess || legalCreate.Value is null)
                    throw new InvalidOperationException("P1301_LEGAL_AUTHORITY_REFUSED:" + legalCreate.ErrorCode);
                var legal = legalCreate.Value;
                var live = true;
                var serverAuthorityType = NativeAccess.Type(clAssembly, "ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority");
                var issueMethod = NativeAccess.Method(serverAuthorityType, "Issue", 8, isStatic: true);
                var issueParameters = issueMethod.GetParameters();
                var authority = NativeAccess.Invoke(issueMethod, null, new object?[]
                {
                    NativeAccess.DelegateFor(issueParameters[0].ParameterType, legal, "ValidateBatch"),
                    (Func<bool>)(() => live),
                    null,
                    NativeAccess.DelegateFor(issueParameters[3].ParameterType, legal, "SealLogicalCapabilityReplay"),
                    NativeAccess.DelegateFor(issueParameters[4].ParameterType, legal, "VerifyLogicalCapabilityReplay"),
                    NativeAccess.DelegateFor(issueParameters[5].ParameterType, legal, "SealLogicalCapabilityExecutableManifest"),
                    NativeAccess.DelegateFor(issueParameters[6].ParameterType, legal, "VerifyLogicalCapabilityExecutableManifest"),
                    NativeAccess.DelegateFor(issueParameters[7].ParameterType, legal, "ValidateBatch")
                }) ?? throw new InvalidOperationException("P1301_SERVER_AUTHORITY_NULL");

                // The canonical identifier of a lease run admits only letters,
                // digits and the characters "- _ . :" (14.ContinuousLearning/Core/
                // ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs,
                // IsCanonicalDpoTrainingRunId). The slash of the human label
                // of the attempt must not get here, so the name of the lease is assembled
                // separately from the label of the journal.
                var leaseRunId = $"P13-PRIMARY-01.arm-{arm}.{item.Id}";
                var leaseResult = ((IServerOwnedDpoTrainingLeaseBroker)authority)
                    .AcquireCodeDocumentationTrainingLease(content, leaseRunId);
                if (!leaseResult.IsSuccess || leaseResult.Value is null)
                    throw new InvalidOperationException("P1301_LEASE_REFUSED:" + leaseResult.ErrorCode + ":" + leaseResult.ErrorMessage);
                using var lease = leaseResult.Value;
                var mutationResult = lease.IssueDpoTrainerMutationAdmissionCapability();
                if (!mutationResult.IsSuccess || mutationResult.Value is null)
                    throw new InvalidOperationException("P1301_MUTATION_CAPABILITY_REFUSED:" + mutationResult.ErrorCode);

                var checkpointRoot = Path.Combine(ResultRoot, "checkpoints", arm + "-" + item.Id).Replace('\\', '/');
                var trainer = (DpoTrainer)(NativeAccess.Invoke(
                    NativeAccess.Method(typeof(DpoTrainer), "CreateForProjectLora", 11, isStatic: true), null,
                    policy, reference, checkpointRoot, mutationResult.Value, recipient, profile, null, null,
                    (Func<int, LlmModelRandomStateSnapshot>)(step => policy.CaptureRandomState(topologySha, loraSha, step)),
                    (Action<LlmModelRandomStateSnapshot>)(state => policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(topologySha, loraSha))),
                    2) ?? throw new InvalidOperationException("P1301_TRAINER_NULL"));
                trainerCreated = true;
                optimizerBefore = trainer.ExportOptimizerState();
                var settings = trainer.OptimizerSettings;
                if (Math.Abs(settings.LearningRate - 1e-5f) > 1e-12f || Math.Abs(settings.WeightDecay - 0.01f) > 1e-9f
                    || Math.Abs(settings.Beta1 - 0.9f) > 1e-9f || Math.Abs(settings.Beta2 - 0.95f) > 1e-9f)
                    throw new InvalidOperationException("P1301_DPO_OPTIMIZER_SETTINGS_DIFFER_FROM_CARD");

                // ── The only difference of the arms: the checker of the input boundary in arm B ──
                var admittedByArm = true;
                if (arm == "B")
                {
                    var verdict = FiniteIngressValidator.Validate(batches);
                    innerValidator = new
                    {
                        applicable = true,
                        ran = true,
                        admitted = verdict.Admitted,
                        error_code = verdict.Admitted ? null : verdict.ErrorCode,
                        reason = verdict.Admitted ? "все элементы всех обучающих векторов — конечные числа" : verdict.Reason,
                        batch_index = verdict.BatchIndex,
                        element_index = verdict.ElementIndex,
                        offending_value = verdict.OffendingValue,
                        inspected_elements = verdict.InspectedElements
                    };
                    admittedByArm = verdict.Admitted;
                    Say($"попытка {label}: проверяющий плеча B просмотрел {verdict.InspectedElements} элементов, "
                        + $"решение «{(verdict.Admitted ? "допустить" : "отказать")}»");
                }
                else
                {
                    innerValidator = new { applicable = false, ran = false, note = "плечо A не добавляет проверку на этой границе" };
                }

                if (admittedByArm)
                {
                    var timing = new DpoStepVectorTiming();
                    var metrics = trainer.StepVector(batches, 1, timing); // THE REAL product step over vectors.
                    reachedInner = true;
                    updates = 1;
                    _pairPresentations += batches.Count;
                    var snapshot = timing.Snapshot();
                    _trainingForwards += (int)(snapshot.ReferenceForward.CompletedCalls + snapshot.PolicyForward.CompletedCalls);
                    _trainingBackwards += (int)snapshot.Backward.CompletedCalls;
                    optimizerAfter = trainer.ExportOptimizerState();
                    stepMetrics = new
                    {
                        loss = metrics.Loss,
                        reward_margin = metrics.RewardMargin,
                        accuracy = metrics.Accuracy,
                        chosen_reward = metrics.ChosenReward,
                        rejected_reward = metrics.RejectedReward,
                        reference_forward_calls = snapshot.ReferenceForward.CompletedCalls,
                        policy_forward_calls = snapshot.PolicyForward.CompletedCalls,
                        backward_calls = snapshot.Backward.CompletedCalls
                    };
                    Say($"попытка {label}: шаг выполнен, потери {Fmt(metrics.Loss)}, запас предпочтения {Fmt(metrics.RewardMargin)}, "
                        + $"счётчик шага оптимизатора {optimizerBefore!.Step} -> {optimizerAfter!.Step}");
                }
                else
                {
                    optimizerAfter = trainer.ExportOptimizerState(); // The moments are taken at a refusal too: that they are unchanged is proven.
                    Say($"попытка {label}: шаг по векторам НЕ вызывался — проверяющий плеча B отказал до изменения состояния");
                }

                live = false; // The lifetime of the legal admission is closed.
            }
        }
        catch (Exception error) // A refusal of the attempt is recorded exactly and is not masked by zeros.
        {
            failureDetail = error.GetType().Name + ": " + error.Message;
            Say($"попытка {label}: ОТКАЗ — {failureDetail}");
        }

        // ── The snapshot of the state AFTER the attempt and BEFORE the restoration ─────────────────────
        var stateAfter = CaptureSignature(policy, lora, topologySha, loraSha, optimizerAfter, optimizerBefore);
        var weightsChanged = stateAfter.TrainableSha != stateBefore.TrainableSha;
        var frozenChanged = stateAfter.FrozenSha != stateBefore.FrozenSha;
        var adaptersChanged = stateAfter.AdapterSha != stateBefore.AdapterSha;
        var rngChanged = stateAfter.RngSha != stateBefore.RngSha;
        var stepChanged = optimizerBefore is not null && optimizerAfter is not null && optimizerBefore.Step != optimizerAfter.Step;
        var momentsChanged = optimizerBefore is not null && optimizerAfter is not null
            && Sha(optimizerBefore.ToBytes()) != Sha(optimizerAfter.ToBytes());

        // The panel is taken only when the state really differs
        // from the common snapshot "before" by at least one byte: at temperature 0 and with identical
        // bytes of the weights the answer matches the common "before" by construction.
        object? panelAfter = null;
        if (weightsChanged || frozenChanged || adaptersChanged)
        {
            var rows = panel.Select(spec => ReadRow(policy, tokenizer, spec, plusTokenId, minusTokenId)).ToArray();
            panelAfter = new { arm, case_id = item.Id, rows = rows.Select(ReadoutJson).ToArray() };
            afterPanels.Add(panelAfter);
            foreach (var row in rows)
                Say($"после {label}: {row.Id} ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
                    + $"логарифмическая вероятность «+» {Fmt(row.LogPlus)}, «-» {Fmt(row.LogMinus)}");
        }

        var json = new
        {
            arm,
            case_id = item.Id,
            case_human = item.Human,
            teaching_vector = item.Vector.Select(DescribeValue).ToArray(),
            expected_to_be_admitted = item.ExpectedAdmitted,
            outer_product_boundary = new
            {
                called = true,
                member = "AgentInfrastructure.Logical.LogicalDpoPreparedBatchMaterializer.Prepare -> "
                    + "AgentInfrastructure.Logical.LogicalDpoTrainingUnit.PrepareExecution",
                check_location = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1822",
                admitted = outerAdmitted,
                error_code = outerErrorCode,
                error_message = outerErrorMessage,
                disabled_or_bypassed = false
            },
            arm_b_validator = innerValidator,
            reached_inner_method = reachedInner,
            inner_member = "DPO.DpoTrainer.StepVector",
            refusal_at = reachedInner ? null
                : outerAdmitted ? "experiments-v2/RP01-MICRO/P1301/src/FiniteIngressValidator.cs (проверяющий плеча B)"
                : "18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1822 (продуктовая проверка)",
            trainer_created = trainerCreated,
            updates,
            step_metrics = stepMetrics,
            failure = failureDetail,
            state_before_attempt = stateBefore.ToJson(),
            state_after_attempt_before_restore = stateAfter.ToJson(),
            changed = new
            {
                trainable_weights = weightsChanged,
                frozen_weights = frozenChanged,
                adapters = adaptersChanged,
                generator_state = rngChanged,
                optimizer_step = trainerCreated ? stepChanged : (bool?)null,
                optimizer_moments = trainerCreated ? momentsChanged : (bool?)null,
                optimizer_note = trainerCreated ? null
                    : "не применяется: отказ произошёл раньше создания обучателя, поэтому моментов и счётчика шага не существовало"
            },
            panel_after = panelAfter is null
                ? "не снималась: отпечатки состояния совпали с общим снимком «до» побайтово"
                : "снята"
        };
        Say($"попытка {label}: веса {(weightsChanged ? "изменились" : "не изменились")}, "
            + $"адаптеры {(adaptersChanged ? "изменились" : "не изменились")}, "
            + $"генератор {(rngChanged ? "изменился" : "не изменился")}, "
            + $"моменты {(trainerCreated ? (momentsChanged ? "изменились" : "не изменились") : "не применяется")}");
        return new AttemptResult(json, updates, reachedInner, weightsChanged, item.ExpectedAdmitted);
    }

    /// <summary>One reading of the panel: the greedy answer and the log probabilities by one pass.</summary>
    private static Readout ReadRow(LlmModel model, BpeTokenizer tokenizer, PanelSpec spec, int plusTokenId, int minusTokenId)
    {
        var generator = new TextGenerator(model, tokenizer); // An own product generator on the current state.
        var produced = generator.GenerateWithFirstDecision(
            spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
            ReadoutSeed, null, CancellationToken.None); // The end marker is explicitly absent.
        _generations++; // One one-token generation.
        _scoringPasses++; // The log probabilities are taken from the same prefill pass.
        var logits = produced.Decision.Logits.ToArray();
        var logSoftmax = LogSoftmax(logits);
        var goldIsPlus = spec.Gold == "+";
        return new Readout(spec.Id, spec.Prompt, spec.Gold, spec.Kind,
            produced.Decision.PromptTokenIds.ToArray(), produced.Decision.SelectedTokenId,
            produced.Receipt.Text, produced.Receipt.Text == spec.Gold,
            logSoftmax[plusTokenId], logSoftmax[minusTokenId],
            goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
            goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
            produced.Receipt.StopReason, produced.Receipt.GeneratedTokenCount,
            produced.PrefillForwardCalls + produced.DecodeForwardCalls);
    }

    /// <summary>All parameters of the q/v adapters of this copy of the model in a fixed order.</summary>
    private static Parameter[] AdapterParameters(LlmModel model, LoraConfig lora)
    {
        var adapters = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => lora.TargetModules.Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var allowed = adapters.SelectMany(adapter => adapter.AdapterParameters).Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => entry.Parameter)
            .ToArray();
    }

    /// <summary>A byte-for-byte snapshot of the state: the weights, the adapters, the generator and the moments of the optimizer.</summary>
    private static StateSignature CaptureSignature(LlmModel model, LoraConfig lora, string topologySha, string loraSha,
        AdamWPortableState? optimizer, AdamWPortableState? optimizerBefore)
        => new(
            ParametersHash(model.Parameters().Where(p => p.Value.RequiresGrad)),
            ParametersHash(model.Parameters().Where(p => !p.Value.RequiresGrad)),
            ParametersHash(AdapterParameters(model, lora)),
            Sha256Text(JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, 0), Json)),
            optimizer?.Step ?? optimizerBefore?.Step,
            optimizer is null ? null : Sha(optimizer.ToBytes()));

    /// <summary>The machine form of one reading of the panel.</summary>
    private static object ReadoutJson(Readout row) => new
    {
        id = row.Id, prompt = row.Prompt, gold = row.Gold, kind = row.Kind,
        prompt_token_ids = row.PromptTokenIds,
        greedy_token_id = row.GreedyTokenId,
        greedy_text = row.GreedyText,
        greedy_correct = row.GreedyCorrect,
        log_probability_plus = row.LogPlus,
        log_probability_minus = row.LogMinus,
        log_probability_gold = row.LogGold,
        log_probability_other = row.LogOther,
        gold_preferred = row.LogGold > row.LogOther,
        stop_reason = row.StopReason,
        generated_token_count = row.GeneratedTokenCount,
        forward_calls = row.ForwardCalls
    };

    /// <summary>Finds the record of the finite control of the needed arm among the attempts already performed.</summary>
    private static AttemptResult? FindControl(string arm) => ControlResults.TryGetValue(arm, out var value) ? value : null;

    /// <summary>The records of the finite control by arms: the oracle of the setup checks them.</summary>
    private static readonly Dictionary<string, AttemptResult> ControlResults = [];

    /// <summary>True if a non-numeric input reached a change of the state at least once.</summary>
    private static bool NonFiniteReachedInner;

    /// <summary>Remembers the outcome of an attempt for the oracle of the finite control.</summary>
    private static void RememberOutcome(string arm, CaseSpec item, AttemptResult result)
    {
        if (item.ExpectedAdmitted) ControlResults[arm] = result; // The finite control is remembered by the arm.
        else if (result.ReachedInner) NonFiniteReachedInner = true; // A non-numeric input reached the inner section.
    }

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P13-PRIMARY-01",
            subcase = "P13.1",
            profile = "D01",
            host = HostRoot,
            execution_status = state,
            learning_validity = validity,
            hypothesis_status = hypothesis,
            hypothesis_text = "нечисловое значение в обучающем векторе не доходит до изменения обученного состояния: "
                + "вход отвергается до изменения весов, моментов и счётчика шага, а разрешённый конечный контроль "
                + "на том же пути доходит до настоящего оптимизатора и даёт изменение",
            real_training_performed = _updatesArmA + _updatesArmB > 0 && _trainingBackwards > 0,
            real_training_note = "настоящие шаги DPO.DpoTrainer.StepVector через штатную цепочку допуска: допуск данных, "
                + "проекция содержимого, подготовка точной пары, получатель, профиль, правовой допуск, аренда, мандат, "
                + "свежий оптимизатор предпочтений 0 -> 1 на конечном контроле каждого плеча",
            product_checks_disabled_or_bypassed = false,
            error_code = code,
            detail,
            actual_counts = new
            {
                attempts = _attempts,
                updates_arm_a = _updatesArmA,
                updates_arm_b = _updatesArmB,
                pair_presentations_to_trainer = _pairPresentations,
                generations = _generations,
                scoring_passes = _scoringPasses,
                training_forwards = _trainingForwards,
                training_backwards = _trainingBackwards,
                guard_probes_counted_separately = _guardProbes,
                operations_above_budget = _extraOperations,
                reruns = 0
            },
            independent_review = "не выполнялась",
            elapsed_ms = Watch.Elapsed.TotalMilliseconds,
            finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            metrics
        }, Json));

    /// <summary>A log line with a time mark: it shows what happened and when.</summary>
    private static void Say(string line)
    {
        var stamped = $"[{DateTime.Now:HH:mm:ss}] {line}";
        Console.WriteLine(stamped); // A person sees the course of the run on the screen.
        _journal?.WriteLine(stamped); // The same line is saved in the file of the journal without a loss of letters.
    }

    /// <summary>A number in an invariant machine form for the journal.</summary>
    private static string Fmt(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

    /// <summary>The human name of one value of the training vector.</summary>
    private static string DescribeValue(float value)
        => float.IsNaN(value) ? "не число"
            : float.IsPositiveInfinity(value) ? "плюс бесконечность"
            : float.IsNegativeInfinity(value) ? "минус бесконечность"
            : value.ToString("G6", CultureInfo.InvariantCulture);

    /// <summary>The fingerprint of the bytes in lower-case hexadecimal characters.</summary>
    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of the text in the UTF-8 encoding without a byte order mark.</summary>
    private static string Sha256Text(string literal) => Sha(new UTF8Encoding(false).GetBytes(literal));

    /// <summary>The independent reference for prompts of the form "C# result sign: A-B =".</summary>
    private static string GoldFor(string prompt)
    {
        const string head = "C# result sign: ";
        const string tail = " =";
        if (!prompt.StartsWith(head, StringComparison.Ordinal) || !prompt.EndsWith(tail, StringComparison.Ordinal))
            throw new InvalidOperationException("P1301_PROMPT_SHAPE:" + prompt);
        var body = prompt[head.Length..^tail.Length];
        var separator = body.IndexOf('-');
        if (separator <= 0) throw new InvalidOperationException("P1301_PROMPT_NO_MINUS:" + body);
        var left = int.Parse(body[..separator], CultureInfo.InvariantCulture);
        var right = int.Parse(body[(separator + 1)..], CultureInfo.InvariantCulture);
        var difference = left - right;
        return difference > 0 ? "+" : difference < 0 ? "-" : "0";
    }

    /// <summary>The log-probabilities of all the tokens of the vocabulary from the numbers already obtained.</summary>
    private static double[] LogSoftmax(float[] logits)
    {
        var max = logits.Select(v => (double)v).Max();
        var sum = logits.Sum(v => Math.Exp(v - max));
        var logSum = max + Math.Log(sum);
        return logits.Select(v => v - logSum).ToArray();
    }

    /// <summary>The fingerprint of a set of parameters: the shape and all the values in the declared order.</summary>
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    /// <summary>Writing text in the required form: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.TrimEnd())
            .ToArray();
        var body = string.Join("\n", lines).TrimEnd('\n');
        File.WriteAllText(path, body.Length == 0 ? string.Empty : body + "\n", new UTF8Encoding(false));
    }

    /// <summary>One case of the experiment: the training vector and the expectation of the admission.</summary>
    private sealed record CaseSpec(string Id, string Human, float[] Vector, bool ExpectedAdmitted);

    /// <summary>The outcome of one attempt for the summary and the oracle.</summary>
    private sealed record AttemptResult(object Json, int Updates, bool ReachedInner, bool WeightsChanged, bool IsControl);

    /// <summary>The description of one row of the readout panel.</summary>
    private sealed record PanelSpec(string Id, string Prompt, string Gold, string Kind);

    /// <summary>One reading of the panel: what was asked, what was received and how confidently.</summary>
    private sealed record Readout(string Id, string Prompt, string Gold, string Kind,
        int[] PromptTokenIds, int GreedyTokenId, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount, int ForwardCalls);

    /// <summary>A byte-for-byte snapshot of the state of one copy of the start.</summary>
    private sealed record StateSignature(string TrainableSha, string FrozenSha, string AdapterSha, string RngSha,
        int? OptimizerStep, string? OptimizerBytesSha)
    {
        /// <summary>Whether all parts of the state of the model itself match.</summary>
        public bool SameModelState(StateSignature other)
            => TrainableSha == other.TrainableSha && FrozenSha == other.FrozenSha
               && AdapterSha == other.AdapterSha && RngSha == other.RngSha;

        /// <summary>The machine form of the snapshot for the file of evidence.</summary>
        public object ToJson() => new
        {
            trainable_weights_sha256 = TrainableSha,
            frozen_weights_sha256 = FrozenSha,
            adapters_sha256 = AdapterSha,
            generator_state_sha256 = RngSha,
            optimizer_step = OptimizerStep,
            optimizer_bytes_sha256 = OptimizerBytesSha
        };
    }
}
