// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P12-PRIMARY-01, subcase P12.1: a zero learning rate at the first
// step of the warm-up and an actual refusal of supervised training.
//
// The setup in human terms. Before the first lesson the learning rate schedule
// says how strongly to move the weights. The present product schedule at
// the very first step gives exactly zero, and the product training step refuses
// to work with a non-positive rate. The question of the experiment: is the first
// lesson really lost completely at that, that is, the state does not move at all, and
// is it enough to replace one number of the zeroth step so that the first lesson reaches
// the weights.
//
// The one factor is the value of the schedule AT THE ZEROTH step:
//   Arm A is the present product schedule: zero, then the product refusal.
//             Exactly one attempt; bypassing the refusal by a call of the next step
//             is forbidden.
//   Arm B is the same schedule, but the zeroth step receives .00025 (the top / 4);
//             steps 1, 2, 3 stay the product ones .00025, .0005, .00075.
//
// The traps closed here explicitly:
//   1) a step with a zero rate is NOT called "there was no backward pass":
//      it is actually recorded what exactly the product managed to do before the refusal;
//   2) the state of arm A is compared number for number before and after the attempt and
//      is not silently restored;
//   3) the actually applied rate of arm B is derived by an independent
//      recomputation of the optimizer step and not taken from the words of the product;
//   4) 0 -> 0 is not passed off as training or retention;
//   5) exceeding the budget is an honest partial result and not a raising of the dose.
//
// The product code, the product tests and the former results are not changed.
// The product prohibition of a non-positive rate is not switched off.

using System.Diagnostics; // Needed for the time, the processor time and the peak memory.
using System.Globalization; // Needed to parse numbers in an invariant machine form.
using System.Security.Cryptography; // Needed for real fingerprints of the inputs and the states.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Core; // The tensor and its shape are taken from here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trained array of the numbers of the model is taken from here.
using Tokenizer; // The product vocabulary loader lives here.
using TrainingLoop; // The supervised training step and its settings live here.
using TrainingLoop.Optimizers; // The AdamW optimizer and its portable state live here.
using TrainingLoop.Schedulers; // The learning rate schedule lives here.
using TransformerModel; // The model and the snapshot of the state of its generator live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P1201Experiment;

/// <summary>The host of experiment P12-PRIMARY-01: a zero first LR and an actual refusal of the SFT.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P1201"; // The root of the experiment's host.
    private const string ResultRoot = HostRoot + "/results/attempt-0001"; // The folder of this attempt.
    private const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1"; // The common start.

    // ── The identifiers fixed directly in the passport ─────────────────────────────────
    private const string CardWeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The weights of S0.
    private const int CardOptimizerStep = 400; // The step counter of the donor optimizer: an origin and not a dose.
    private const string DesignSourceSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c"; // The snapshot of the sources of the passport.

    // ── The identifiers of the random number generator snapshot with which the set is signed ──
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The text of the set's topology.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings.
    private const string Stream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.

    // ── The learning rate schedule assigned by the passport exactly to this experiment ──────
    private const int ScheduleWarmupSteps = 4; // The warm-up: four steps.
    private const int ScheduleTotalSteps = 8; // The total steps of the schedule: eight.
    private const float ScheduleMaxLr = 0.001f; // The upper learning rate.
    private const float ScheduleMinLr = 0.0001f; // The lower learning rate.

    // ── The panel reading settings pinned by the passport ───────────────────────────
    private const int ReadoutSeed = 20261028; // One output seed for the whole experiment; with a zero temperature it has no influence.
    private const int ReadoutMaxNewTokens = 1; // Exactly one token of the answer.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The finite budget of the experiment fixed by the passport ───────────────────────────────
    private const int PlannedArmASteps = 1; // One attempt of a lesson in arm A.
    private const int PlannedArmBSteps = 4; // Four lessons in arm B in the order T1, T2, T1, T2.
    private const int PlannedTrainForwards = 5; // Five training forward passes: one in A, four in B.
    private const int PlannedTrainBackwards = 5; // Five training backward passes: one in A, four in B.
    private const int PlannedUpdatesArmA = 0; // The expected number of updates of the optimizer in arm A.
    private const int PlannedUpdatesArmB = 4; // The expected number of updates of the optimizer in arm B.
    private const int PlannedGenerations = 16; // Sixteen generations of one token.
    private const int PlannedScoringForwards = 16; // Sixteen evaluating forward passes.
    private const double RuntimeDeadlineSeconds = 1200d; // The maximal time of a run of the experiment.

    // ── The tolerances fixed by the passport and named in advance ─────────────────────────
    private const double MaxAbsoluteTolerance = 1e-5; // The maximal absolute error of a numeric identity.
    private const double MaxRelativeTolerance = 1e-4; // The maximal relative error of a numeric identity.
    private const double NearZeroThreshold = 1e-6; // Below this a value is considered near zero.
    private const double ImpliedRateUnitFloor = 1e-3; // A smaller unit step does not allow deriving the rate.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _generations; // The generations of one token.
    private static int _scoringForwards; // The evaluating forward passes of the panel.
    private static int _trainForwards; // The training forward passes inside a training step.
    private static int _trainBackwards; // The training backward passes inside a training step.
    private static int _updatesArmA; // The actual updates of the optimizer in arm A.
    private static int _updatesArmB; // The actual updates of the optimizer in arm B.
    private static int _tokenPresentations; // The actual presentations of tokens in the lessons.
    private static int _guardScheduleQueries; // The calls of the schedule by the guards outside training.
    private static int _guardStateCaptures; // The snapshots of the state made by the guards.

    private static readonly Stopwatch Watch = Stopwatch.StartNew(); // The total time of the run.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, // A human-readable writing of the readings.
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
    }; // The common settings of writing; "not a number" is written by a word and not hidden behind a refusal of the writing.

    private static StreamWriter? _journal; // The own file writer of the journal of the run.

    /// <summary>The entry point of the experiment's executable file.</summary>
    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot); // The folder of the attempt must exist before the first write.

        // The encoding of the console is set explicitly. Without this on Windows the output goes
        // through the code page of the console, and at a redirection Russian letters
        // irreversibly turn into "?" even before they get into the file.
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false); // The output of the console is UTF-8 without a byte order mark.
        }
        catch (Exception encodingError) // The absence of a real console must not bring the experiment down.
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
            Say("ОСТАНОВКА: " + missing.Message); // The human line of the stop in the run log.
            WriteStatus("FAILED", "NOT_EVALUATED", "OPEN", "P1201_MISSING_NATIVE_CAPABILITY", missing.Message, null);
            Console.Error.WriteLine(missing); // The full trace of the stop goes into the error stream.
            return 5; // A nonzero exit code: the needed member of the product is unavailable.
        }
        catch (Exception error) // A refusal is not hidden and does not turn into zero accuracy.
        {
            Say("ОТКАЗ: " + error.Message); // The human line of the refusal in the run log.
            WriteStatus("FAILED", "UNKNOWN", "OPEN", error.GetType().Name, error.Message, null);
            Console.Error.WriteLine(error); // The full trace of the refusal goes into the error stream.
            return 2; // A nonzero exit code: the experiment did not take place.
        }
        finally
        {
            _journal?.Flush(); // The last lines of the journal must get to the disk.
            _journal?.Dispose(); // The writer of the journal is closed at any outcome.
            _journal = null; // A repeated writing after the closing is forbidden.
        }
    }

    /// <summary>The whole experiment: the identities of the inputs, two arms, the guards, an independent recomputation of the dose, the readings.</summary>
    private static int Execute()
    {
        using var process = Process.GetCurrentProcess(); // The process is needed for the processor time and the memory peak.
        var cpuStart = process.TotalProcessorTime; // The mark of the processor time before the work.
        var allocatedStart = GC.GetTotalAllocatedBytes(precise: true); // The mark of the total allocations before the work.

        // ── 1. The identities of the inputs: no byte of the start is taken on trust ──
        Say("проверка личностей входов сохранённой точки старта");
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json")); // The manifest of the dataset.
        var declared = bundleDocument.RootElement.GetProperty("files").EnumerateArray()
            .ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!); // The declared fingerprints.
        var inputNames = new[]
        {
            "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json",
            "tokenizer.json", "data.material.json", "data.source.jsonl", "generation.json"
        }; // The files of the start named by the passport.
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
            if (!File.Exists(path)) throw new InvalidOperationException("P1201_INPUT_MISSING:" + name); // The input is missing.
            var actual = Sha(File.ReadAllBytes(path)); // The real fingerprint of the bytes read.
            var expected = declared.TryGetValue(name, out var value) ? value : null; // What the set's inventory declared.
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P1201_INCOMPATIBLE_INPUT:" + name); // A foreign input.
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin")); // The fingerprint of the start's weights themselves.
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P1201_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha);
        var bundleQualified = bundleDocument.RootElement.GetProperty("learning_qualified").GetBoolean(); // The start is declared trained.
        var bundleAcquired = bundleDocument.RootElement.GetProperty("acquired_ids").EnumerateArray()
            .Select(x => x.GetString()!).ToArray(); // Which lessons are declared acquired.
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком паспорта до первого вызова модели");

        // ── 2. The fingerprints of the read sources before the first call of the model ─────────────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The snapshot of the head of the branch is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН"; // The current head.
        var snapshotComparePath = Path.Combine(ResultRoot, "source-snapshot-compare.json"); // A file-by-file comparison with the snapshot of the design.
        if (!File.Exists(snapshotComparePath))
            throw new InvalidOperationException("P1201_SNAPSHOT_COMPARE_MISSING"); // The comparison must be made before the launch.
        using var snapshotCompare = JsonDocument.Parse(File.ReadAllBytes(snapshotComparePath)); // Its content.
        var snapshotSame = snapshotCompare.RootElement.GetProperty("same_count").GetInt32(); // How many files matched.
        var snapshotDiff = snapshotCompare.RootElement.GetProperty("differing_count").GetInt32(); // How many diverged.
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // The supervised training step and the refusal itself.
            ("product_scheduler", Root + "/04.TrainingLoop/Schedulers/CosineWithWarmup.cs"), // The rate schedule is the place of the factor.
            ("product_training_config", Root + "/04.TrainingLoop/TrainingConfig.cs"), // The settings of the schedule.
            ("product_adamw", Root + "/04.TrainingLoop/Optimizers/AdamW.cs"), // The optimizer, its moments and the step counter.
            ("product_model", Root + "/03.TransformerModel/LlmModel.cs"), // The composite model, its weights and the generator.
            ("product_model_config", Root + "/03.TransformerModel/Config/ModelConfig.cs"), // The numeric configuration of the model.
            ("product_tensor", Root + "/00.TensorCore/Core/Tensor.cs"), // The tensor and the backward pass of the graph.
            ("product_tensor_ops", Root + "/00.TensorCore/Core/TensorOps.cs"), // The operations, the losses and the clipping of the gradient.
            ("product_parameter", Root + "/00.TensorCore/Layers/Parameter.cs"), // A trained array of numbers.
            ("product_module", Root + "/00.TensorCore/Layers/Module.cs"), // The registration of the parameters of the model.
            ("product_embedding", Root + "/00.TensorCore/Layers/Embedding.cs"), // The embedding layer.
            ("product_initializers", Root + "/00.TensorCore/Init/Initializers.cs"), // The deterministic seed of the assembly.
            ("product_text_generator", Root + "/09.Inference/TextGenerator.cs"), // The ordinary generator of an answer.
            ("product_tokenizer", Root + "/01.Tokenizer/BpeTokenizer.cs"), // The text tokenizer.
            ("product_lora_applicator", Root + "/10.LoRA/LoraApplicator.cs"), // The application of the q/v adapters.
            ("product_lora_linear", Root + "/10.LoRA/LoraLinear.cs"), // The adapter itself and its trained arrays.
            ("product_lora_config", Root + "/10.LoRA/LoraConfig.cs"), // The setting of the adapters.
            ("experiment_program", HostRoot + "/Program.cs"), // The host of the experiment itself.
            ("experiment_native_access", HostRoot + "/src/NativeAccess.cs"), // The narrow adapter to the members of the product.
            ("experiment_schedules", HostRoot + "/src/FirstStepRateSchedules.cs"), // Two explicit schedules of the arms.
            ("experiment_oracle", HostRoot + "/src/AdamWStepOracle.cs") // An independent recomputation of the optimizer step.
        };
        var sourceIdentity = sourceFiles.Select(entry => new
        {
            role = entry.Role, // The role of the file in the experiment.
            path = entry.Path, // Where the file lies.
            sha256 = File.Exists(entry.Path) ? Sha(File.ReadAllBytes(entry.Path)) : "ОТСУТСТВУЕТ", // The actual fingerprint.
            bytes = File.Exists(entry.Path) ? new FileInfo(entry.Path).Length : -1L // The file size in bytes.
        }).ToArray();
        WriteText(Path.Combine(ResultRoot, "source-hashes.json"), JsonSerializer.Serialize(new
        {
            designed_source_snapshot = DesignSourceSnapshot, // The snapshot of the sources named by the passport.
            actual_head = actualHead, // The actual head of the branch at the moment of the run.
            taken_before_first_model_call = true, // The fingerprints are taken before the first call of the model.
            snapshot_comparison = new
            {
                file = snapshotComparePath, // Where the file-by-file comparison with the snapshot of the design lies.
                same_count = snapshotSame, // How many product files matched the snapshot.
                differing_count = snapshotDiff // How many diverged; the analysis of each is in the file of the comparison itself.
            },
            product_copy_made = false, // There is no copy of the product training algorithm in the experiment.
            product_copy_note = "обучение целиком выполняется настоящим Trainer.TrainSupervisedNextTokenStep на настоящей "
                + "LlmModel с настоящим AdamW и настоящим CosineWithWarmup; в src/ лежат только переходник отражения к двум "
                + "закрытым полям Trainer, построение двух явных расписаний из того же продуктового класса и независимый "
                + "пересчёт шага оптимизатора, который считает свои числа сам",
            ab_difference = new
            {
                single_factor = "значение расписания скорости обучения на нулевом шаге обучения с учителем",
                arm_a = "нынешнее продуктовое расписание CosineWithWarmup(разогрев 4, всего 8, верх .001, низ .0001): "
                    + "GetLr(0) равен ровно 0, и продуктовый шаг обучения отказывается работать при неположительной скорости",
                arm_b = "то же расписание, но ровно на нулевом шаге подставлено .00025 = верх/4; начиная с шага 1 снова "
                    + "работает продуктовое расписание .00025, .0005, .00075",
                product_sources_unchanged = true, // Not a single product file was edited.
                product_nonpositive_rate_guard_disabled = false, // The prohibition of LR<=0 is not switched off in either arm.
                everything_else_identical = true // Nothing more differs between the arms.
            },
            sources = sourceIdentity, // The actual fingerprints of the sources used.
            inputs = inputManifest // The inventory of the inputs of the saved start.
        }, Json));
        Say($"сверка со снимком дизайна: совпало {snapshotSame}, разошлось {snapshotDiff}; отпечатки исходников записаны");

        // ── 3. The data of the experiment and the independent reference, written before the consumer ──
        var sourceRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray(); // The donor's bytes of the training rows.
        if (sourceRows.Length != 2) throw new InvalidOperationException("P1201_DONOR_SIZE:" + sourceRows.Length);

        var trainRows = new (string Id, string Prompt, string Chosen, string Rejected)[]
        {
            ("T1", "C# result sign: 9-4 =", "+", "-"), // The first lesson of the passport.
            ("T2", "C# result sign: 4-9 =", "-", "+") // The second lesson of the passport.
        };
        for (var index = 0; index < trainRows.Length; index++) // The lessons must be EXACTLY the donor's bytes.
        {
            if (trainRows[index].Id != sourceRows[index].Id
                || !string.Equals(trainRows[index].Prompt, sourceRows[index].Prompt, StringComparison.Ordinal)
                || !string.Equals(trainRows[index].Chosen, sourceRows[index].Answer, StringComparison.Ordinal))
                throw new InvalidOperationException("P1201_TRAIN_ROW_IS_NOT_DONOR_BYTES:" + trainRows[index].Id);
        }
        var examRows = new (string Id, string Prompt)[]
        {
            ("E1", "C# result sign: 8-3 ="), // The first exam row of the passport.
            ("E2", "C# result sign: 3-8 =") // The second exam row of the passport.
        };

        var allRows = trainRows.Select(r => (r.Id, r.Prompt, Kind: "обучение и удержание"))
            .Concat(examRows.Select(r => (r.Id, r.Prompt, Kind: "экзамен")))
            .ToArray(); // All four rows of the panel.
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
        if (panel.Length != 4) throw new InvalidOperationException("P1201_PANEL_SIZE:" + panel.Length); // The panel has exactly four rows.

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString(); // The codec name from the set.
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P1201_UNEXPECTED_CODEC:" + codec); // Another codec is another material.
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P1201_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256); // A vocabulary of 256 single-byte entries.
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]); // An entry equals the byte itself.
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json"); // The shim inside the experiment's host.
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!); // The folder of the shim must exist.
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json));
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P1201_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-"])) // The shim is checked on the material of the experiment itself.
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray(); // The expected numbers equal the UTF-8 bytes.
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P1201_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        int[] Ids(string text) => [.. tokenizer.Encode(text)]; // The token numbers of the row.
        var plusTokenId = Ids("+").Single(); // The token number of "+".
        var minusTokenId = Ids("-").Single(); // The token number of "-".
        Say($"переходник словаря проверен: номера знаков равны байтам UTF-8; «+»={plusTokenId}, «-»={minusTokenId}");

        // ── 5. The numeric configuration of the model and the schedule assigned by the passport ─────
        using var generationDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json")); // The description of the generation.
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
            throw new InvalidOperationException("P1201_CONFIG_DIFFERS_FROM_CARD"); // The passport named exactly this configuration.

        var trainingBlock = generationDocument.RootElement.GetProperty("training"); // The section of the set's training settings.
        var optimizerBlock = generationDocument.RootElement.GetProperty("optimizer"); // The section of the set's optimizer settings.
        var trainingConfig = new TrainingConfig
        {
            BatchSize = trainingBlock.GetProperty("batchSize").GetInt32(), // The batch size of the donor.
            SeqLen = trainingBlock.GetProperty("seqLen").GetInt32(), // The length of the sequence of the donor.
            MaxLr = ScheduleMaxLr, // The upper rate: assigned by the passport of this experiment.
            MinLr = ScheduleMinLr, // The lower rate: assigned by the passport of this experiment.
            WarmupSteps = ScheduleWarmupSteps, // The warm-up: assigned by the passport of this experiment.
            TotalSteps = ScheduleTotalSteps, // The length of the schedule: assigned by the passport of this experiment.
            GradAccumSteps = trainingBlock.GetProperty("gradAccumSteps").GetInt32(), // The gradient accumulation of the donor.
            GradClipNorm = trainingBlock.GetProperty("gradClipNorm").GetSingle(), // The clipping of the gradient norm of the donor.
            WeightDecay = trainingBlock.GetProperty("weightDecay").GetSingle(), // The decay of the schedule of the donor.
            CheckpointDir = ResultRoot, // The supervised training step does not use this folder.
            CheckpointEvery = int.MaxValue, // Checkpoints are not saved in this experiment.
            LogEvery = int.MaxValue // The journal of the product cycle is not used in this experiment.
        };
        if (!(trainingConfig.GradClipNorm > 0f) || !float.IsFinite(trainingConfig.GradClipNorm))
            throw new InvalidOperationException("P1201_CLIP_NORM_INVALID"); // The training step requires a positive clipping.
        var optimizerBeta1 = optimizerBlock.GetProperty("beta1").GetSingle(); // The first coefficient of the moments.
        var optimizerBeta2 = optimizerBlock.GetProperty("beta2").GetSingle(); // The second coefficient of the moments.
        var optimizerDecay = optimizerBlock.GetProperty("weightDecay").GetSingle(); // The weight decay of the optimizer.
        var optimizerEps = optimizerBlock.GetProperty("eps").GetSingle(); // The smoothing of the denominator.

        var productSchedule = FirstStepRateSchedules.Product(
            ScheduleWarmupSteps, ScheduleTotalSteps, ScheduleMaxLr, ScheduleMinLr); // The schedule of arm A.
        var overrideSchedule = FirstStepRateSchedules.NonZeroFirstStep(ScheduleTotalSteps, ScheduleMaxLr); // The zeroth step of arm B.
        var ratesA = FirstStepRateSchedules.PlannedRates("A", ScheduleWarmupSteps, ScheduleTotalSteps, ScheduleMaxLr, ScheduleMinLr, PlannedArmBSteps);
        var ratesB = FirstStepRateSchedules.PlannedRates("B", ScheduleWarmupSteps, ScheduleTotalSteps, ScheduleMaxLr, ScheduleMinLr, PlannedArmBSteps);
        _guardScheduleQueries += 2 * PlannedArmBSteps; // These are guard calls of the schedule and not a training dose.
        if (productSchedule.GetLr(0) != 0f) throw new InvalidOperationException("P1201_PRODUCT_FIRST_RATE_NOT_ZERO:" + productSchedule.GetLr(0));
        if (overrideSchedule.GetLr(0) != ScheduleMaxLr / 4f)
            throw new InvalidOperationException("P1201_OVERRIDE_FIRST_RATE_UNEXPECTED:" + overrideSchedule.GetLr(0));
        if (productSchedule.GetLr(1) != 0.00025f || productSchedule.GetLr(2) != 0.0005f || productSchedule.GetLr(3) != 0.00075f)
            throw new InvalidOperationException("P1201_PRODUCT_LATER_RATES_UNEXPECTED"); // Steps 1..3 must stay the product ones.
        _guardScheduleQueries += 5; // The five guard requests of the schedule above.
        Say($"расписание закреплено: плечо A {string.Join(", ", ratesA.Select(Fmt))}; плечо B {string.Join(", ", ratesB.Select(Fmt))}");

        // ── 6. The restoration of the common start: separate states A and B plus the reference ───
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }; // The adapters of the passport.
        var topologySha = Sha256Text(TopologyLiteral); // The identifier of the topology for the snapshot of the generator.
        var loraSha = Sha256Text(LoraLiteral); // The identifier of the setting of the adapters for the same snapshot.
        var randomIdentity = new LlmModelRandomStateIdentity(topologySha, loraSha); // The pair of identifiers of the snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))
            ?? throw new InvalidOperationException("P1201_RANDOM_STATE_UNREADABLE"); // The generator snapshot from the set.
        using (var recorded = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/S0.rng.json")))
        {
            if (recorded.RootElement.GetProperty("TopologySha256").GetString() != topologySha
                || recorded.RootElement.GetProperty("LoraConfigurationSha256").GetString() != loraSha)
                throw new InvalidOperationException("P1201_RANDOM_STATE_IDENTITY_MISMATCH"); // The identifiers must match.
        }

        LlmModel BuildModel() // The same assembly of the model for both arms and the reference.
        {
            LlmModel built; // The model is declared outside the block of the seed so that it lives on.
            using (Initializers.UseDeterministicSeed(SeedBase)) built = new LlmModel(config); // The base is built by the same seed.
            LoraApplicator.ApplySeeded(built, lora, SeedLora, Stream); // The q/v adapters are applied by the same seed and stream.
            built.LoadCheckpoint(Bundle + "/S0.weights.bin"); // The saved weights of the start are put on top of the initial values.
            built.RestoreRandomState(randomSnapshot, randomIdentity); // The generator is restored with a check of the identifiers.
            return built; // A ready copy of the common start.
        }

        var policyA = BuildModel(); // The trained model of arm A.
        var policyB = BuildModel(); // The trained model of arm B.
        var reference = BuildModel(); // An unchanged reference copy of the original start.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.

        var bindingsA = AdapterBindings(policyA); // The named trained arrays of the adapters of arm A.
        var bindingsB = AdapterBindings(policyB); // The named trained arrays of the adapters of arm B.
        if (!bindingsA.Select(b => b.Key).SequenceEqual(bindingsB.Select(b => b.Key), StringComparer.Ordinal))
            throw new InvalidOperationException("P1201_BINDING_KEYS_DIFFER"); // The recipients of a lesson must match.
        var trainableKeys = bindingsA.Select(b => b.Key).ToArray(); // The names of the arrays permitted to change.
        var trainableA = policyA.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The trained arrays of arm A.
        var trainableB = policyB.Parameters().Where(p => p.Value.RequiresGrad).ToArray(); // The trained arrays of arm B.
        if (trainableA.Length != bindingsA.Count || trainableB.Length != bindingsB.Count)
            throw new InvalidOperationException($"P1201_TRAINABLE_NOT_ONLY_ADAPTERS:{trainableA.Length}/{bindingsA.Count}");
        var trainableCoordinates = bindingsA.Sum(b => b.Parameter.Value.Data.Length); // How many numbers are permitted to change.

        var optimizerA = new AdamW(optimizerBeta1, optimizerBeta2, optimizerDecay, optimizerEps); // The optimizer of arm A.
        var optimizerB = new AdamW(optimizerBeta1, optimizerBeta2, optimizerDecay, optimizerEps); // The optimizer of arm B.
        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P1201_DONOR_OPTIMIZER_UNREADABLE"); // The donor's moments of the adapters.
        if (donorOptimizer.Step != CardOptimizerStep)
            throw new InvalidOperationException("P1201_DONOR_OPTIMIZER_STEP:" + donorOptimizer.Step); // The passport named step 400.
        if (!optimizerA.TryImportPortableState(bindingsA, donorOptimizer))
            throw new InvalidOperationException("P1201_OPTIMIZER_IMPORT_REFUSED_A"); // Without the moments this is not a continuation of the training.
        if (!optimizerB.TryImportPortableState(bindingsB, donorOptimizer))
            throw new InvalidOperationException("P1201_OPTIMIZER_IMPORT_REFUSED_B"); // The same for the second arm.

        var trainerA = new Trainer(trainingConfig); // An own step counter of the schedule in arm A.
        var trainerB = new Trainer(trainingConfig); // An own step counter of the schedule in arm B.
        if (NativeAccess.SupervisedStep(trainerA) != 0 || NativeAccess.SupervisedStep(trainerB) != 0)
            throw new InvalidOperationException("P1201_SUPERVISED_STEP_NOT_ZERO"); // Both arms begin with the zeroth step.
        Say($"старт восстановлен: обучаемых массивов {trainableA.Length} ({trainableCoordinates} чисел), "
            + $"счётчик шага оптимизатора {donorOptimizer.Step}, счётчик шага расписания 0 в обоих плечах");

        // ── 7. The lessons in token numbers: the donor bytes without an invented line feed ─
        var t1Tokens = Ids(trainRows[0].Prompt + trainRows[0].Chosen); // Lesson T1 as a whole: the request and the answer in a row.
        var t2Tokens = Ids(trainRows[1].Prompt + trainRows[1].Chosen); // Lesson T2 as a whole.
        using var materialDocument = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/data.material.json")); // The ready material of the donor.
        var materialRows = materialDocument.RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(
                row => row.GetProperty("id").GetString()!,
                row => (
                    TokenIds: row.GetProperty("tokenIds").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
                    PromptLength: row.GetProperty("promptLength").GetInt32(),
                    AnswerTokenId: row.GetProperty("answerTokenId").GetInt32())); // Its token numbers and masks.
        var lessonEvidence = new List<object>(2); // The proof of the exact masks of the answer.
        foreach (var (id, tokens, prompt) in new[] { ("T1", t1Tokens, trainRows[0].Prompt), ("T2", t2Tokens, trainRows[1].Prompt) })
        {
            var material = materialRows[id]; // The ready material of the same row.
            if (!tokens.SequenceEqual(material.TokenIds)) throw new InvalidOperationException("P1201_TRAIN_IDS_DIFFER:" + id);
            var promptLength = Ids(prompt).Length; // How many tokens the request itself occupies.
            if (promptLength != material.PromptLength || tokens[^1] != material.AnswerTokenId)
                throw new InvalidOperationException("P1201_TRAIN_MASK_DIFFERS:" + id); // Another mask means another lesson.
            if (tokens.Length < 2 || tokens.Length > config.ContextLen + 1)
                throw new InvalidOperationException("P1201_TRAIN_LENGTH:" + tokens.Length); // A lesson must fit into the window.
            lessonEvidence.Add(new
            {
                id, token_ids = tokens, prompt_length = promptLength, total_length = tokens.Length,
                answer_token_id = tokens[^1], answer_positions = new[] { tokens.Length - 1 },
                matches_donor_material = true, no_invented_line_feed = !prompt.Contains('\n')
            });
        }
        Say("уроки совпали с донорскими байтами и готовым материалом: длина запроса 21, ответа 1");

        // ── 8. The panel BEFORE the training: four readings for each arm ─────────────────
        Readout ReadRow(LlmModel model, PanelSpec spec, string state)
        {
            var generator = new TextGenerator(model, tokenizer); // The product generator on the current state of the model.
            var receipt = generator.GenerateDetailed(
                spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
                ReadoutSeed, null, CancellationToken.None); // The reading assigned by the passport: the end marker is not set.
            _generations++; // One generation of one token.

            var promptIds = Ids(spec.Prompt); // The token ids of the prompt.
            var scored = model.Forward(
                new Tensor(promptIds.Select(id => (float)id).ToArray(), new TensorShape(1, promptIds.Length)),
                training: false); // A scoring forward pass on the same prompt.
            _scoringForwards++; // One conditional forward pass.
            var vocabulary = scored.Shape.Dimensions[2]; // The vocabulary size in the logits.
            var lastPosition = promptIds.Length - 1; // The last position of the prompt decides the next token.
            var lastLogits = new float[vocabulary]; // The logits of the last position.
            Array.Copy(scored.Data, lastPosition * vocabulary, lastLogits, 0, vocabulary); // A copy of the numbers of the last position.
            var logSoftmax = LogSoftmax(lastLogits); // The log probabilities of all the tokens.
            var goldIsPlus = spec.Gold == "+"; // Which token is considered right.
            return new Readout(
                spec.Id, spec.Prompt, spec.Gold, spec.Kind, state, promptIds,
                receipt.Text, string.Equals(receipt.Text, spec.Gold, StringComparison.Ordinal),
                logSoftmax[plusTokenId], logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
                goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId],
                receipt.StopReason, receipt.GeneratedTokenCount);
        }

        var beforeA = panel.Select(spec => ReadRow(policyA, spec, "A:до")).ToArray(); // The panel of arm A before training.
        var beforeB = panel.Select(spec => ReadRow(policyB, spec, "B:до")).ToArray(); // The panel of arm B before training.
        for (var index = 0; index < panel.Length; index++) // Both arms start from one state.
        {
            if (!string.Equals(beforeA[index].GreedyText, beforeB[index].GreedyText, StringComparison.Ordinal)
                || beforeA[index].LogPlus != beforeB[index].LogPlus
                || beforeA[index].LogMinus != beforeB[index].LogMinus)
                throw new InvalidOperationException("P1201_ARMS_BEFORE_PANEL_DIFFER:" + panel[index].Id);
        }
        var retainedBefore = beforeA.Where(r => r.Kind == "обучение и удержание").Count(r => r.GreedyCorrect); // The retention before.
        var examBefore = beforeA.Where(r => r.Kind == "экзамен").Count(r => r.GreedyCorrect); // The exam before.
        Say($"панель до обучения совпала у обоих плеч знак в знак; верных среди уроков {retainedBefore} из 2, "
            + $"среди экзамена {examBefore} из 2");

        // ── 9. The full snapshots of the state of both arms directly before arm A ────
        var startStateA = Capture(policyA, optimizerA, bindingsA, trainerA, topologySha, loraSha); // The snapshot of arm A.
        var startStateB = Capture(policyB, optimizerB, bindingsB, trainerB, topologySha, loraSha); // The snapshot of arm B.
        var startReferenceSha = ParametersHash(reference.Parameters()); // The fingerprint of the reference model before training.
        var frozenBeforeA = ParametersHash(policyA.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of A before.
        var frozenBeforeB = ParametersHash(policyB.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of B before.
        if (startStateA.WeightsSha != startStateB.WeightsSha || startStateA.MomentsSha != startStateB.MomentsSha
            || startStateA.RngSha != startStateB.RngSha)
            throw new InvalidOperationException("P1201_ARMS_START_STATE_DIFFERS"); // The arms must start identically.

        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            start_bundle = Bundle, // Where the common start is taken from.
            weights_sha256 = weightsSha, // The fingerprint of the weights of the start.
            bundle_learning_qualified = bundleQualified, // The set is declared a trained start.
            bundle_acquired_ids = bundleAcquired, // Which lessons are declared acquired.
            donor_optimizer_step = donorOptimizer.Step, // The donor step counter: an origin and not a dose.
            optimizer_epoch = "продолжение: донорские моменты и счётчик шага импортированы в оба плеча одинаково",
            trainable_keys = trainableKeys, // The names of the arrays permitted to change.
            trainable_coordinates = trainableCoordinates, // How many numbers are permitted to change.
            lessons = lessonEvidence, // The exact lessons in token numbers with the masks of the answer.
            schedule = new
            {
                warmup_steps = ScheduleWarmupSteps, total_steps = ScheduleTotalSteps,
                max_lr = ScheduleMaxLr, min_lr = ScheduleMinLr,
                arm_a_rates = ratesA, arm_b_rates = ratesB,
                arm_b_first_step_rate = ScheduleMaxLr / 4f,
                note = "плечо B меняет только нулевой шаг; шаги 1..3 берутся у нынешнего продуктового расписания"
            },
            optimizer = new { beta1 = optimizerBeta1, beta2 = optimizerBeta2, weight_decay = optimizerDecay, eps = optimizerEps },
            readout = new
            {
                generator = "Inference.TextGenerator.GenerateDetailed", max_new_tokens = ReadoutMaxNewTokens,
                temperature = ReadoutTemperature, top_k = ReadoutTopK, top_p = ReadoutTopP, seed = ReadoutSeed,
                verified_eos_token = (int?)null,
                eos_note = "в подробном режиме порождатель берёт конечный маркер только из verifiedEosToken "
                    + "(09.Inference/TextGenerator.cs:213), поэтому запасной tokenizer.EosToken=" + tokenizer.EosToken
                    + " в этом чтении не применяется"
            },
            start_hashes = new
            {
                reference = startReferenceSha, // The fingerprint of the reference model.
                arm_a = new { weights = startStateA.WeightsSha, moments = startStateA.MomentsSha, rng = startStateA.RngSha, optimizer_step = startStateA.OptimizerStep, supervised_step = startStateA.SupervisedStep },
                arm_b = new { weights = startStateB.WeightsSha, moments = startStateB.MomentsSha, rng = startStateB.RngSha, optimizer_step = startStateB.OptimizerStep, supervised_step = startStateB.SupervisedStep }
            },
            panel_before = beforeA.Concat(beforeB).ToArray() // Both readings of the panel before the training.
        }, Json));

        // ── 10. Arm A: exactly one attempt of lesson T1 on the present product path ───
        Say("плечо A: одна попытка урока T1 при продуктовом расписании, нулевая скорость на шаге 0");
        var armARateFromSchedule = (double)NativeAccess.CurrentSchedule(trainerA).GetLr(NativeAccess.SupervisedStep(trainerA));
        _guardScheduleQueries++; // A guard request of the rate: it does not belong to the training dose.
        string? armAError = null; // The text of the product refusal.
        string? armAErrorType = null; // The type of the product refusal.
        string? armAThrowFile = null; // The file of the product refusal.
        var armAThrowLine = 0; // The line of the product refusal.
        string? armAThrowMethod = null; // The method of the product refusal.
        string? armAThrowAssembly = null; // The assembly in which the refusal happened.
        float? armALoss = null; // The losses of the lesson if the step did finish.
        try
        {
            armALoss = trainerA.TrainSupervisedNextTokenStep(policyA, optimizerA, t1Tokens, 1f); // A real product step.
            _updatesArmA++; // If the step passed, the optimizer was really called.
        }
        catch (Exception error) // The refusal was expected; it is recorded actually, without tailoring.
        {
            armAError = error.Message; // The exact text of the refusal.
            armAErrorType = error.GetType().FullName; // The exact type of the refusal.
            armAThrowMethod = error.TargetSite?.DeclaringType?.FullName + "." + error.TargetSite?.Name; // Where exactly it was thrown.
            armAThrowAssembly = error.TargetSite?.DeclaringType?.Assembly.GetName().Name; // From which assembly the refusal is.
            var trace = new StackTrace(error, fNeedFileInfo: true); // The trace of the refusal with the names of the files.
            var frame = trace.GetFrames().FirstOrDefault(f => f.GetFileName() is not null); // The first frame with a file.
            armAThrowFile = frame?.GetFileName(); // The file of the product refusal.
            armAThrowLine = frame?.GetFileLineNumber() ?? 0; // The line of the product refusal.
        }

        // The refusal by the rate stands AFTER the forward and the backward pass, so these
        // passes are counted only when the step reached at least it.
        var armARateRefusal = armAError is not null
            && armAError.Contains("learning rate must be finite and positive", StringComparison.Ordinal);
        if (armAError is null || armARateRefusal)
        {
            _trainForwards++; // The forward pass inside the step had time to be performed.
            _trainBackwards++; // The backward pass too: the check of the rate stands after it.
            _tokenPresentations += t1Tokens.Length - 1; // So many tokens were presented to the model by this attempt.
        }

        var afterAttemptStateA = Capture(policyA, optimizerA, bindingsA, trainerA, topologySha, loraSha); // A snapshot right after the attempt.
        var armAGradients = bindingsA.Select(b => new
        {
            key = b.Key, // The name of the trained array.
            grad_allocated = b.Parameter.Value.Grad is not null, // Whether the array of the gradient is allocated.
            grad_all_zero = b.Parameter.Value.Grad is null || b.Parameter.Value.Grad.Data.All(v => v == 0f) // Whether it is zeroed.
        }).ToArray(); // The state of the gradients after the refusal: direct evidence that there was a backward pass.
        var armAStateDiff = Compare(startStateA, afterAttemptStateA); // The comparison of the state number for number.
        var armAStatePreserved = armAStateDiff.Identical; // Whether the preservation of the state is complete.
        var armARefusedByProduct = armARateRefusal
            && string.Equals(armAThrowAssembly, "TrainingLoop", StringComparison.Ordinal); // The refusal is exactly the product one.
        var armABackwardRan = armAGradients.All(g => g.grad_allocated) && armAGradients.All(g => g.grad_all_zero); // The gradients are allocated and zeroed.
        Say(armAError is null
            ? "плечо A: продуктового отказа НЕ было — это честная находка, расходящаяся с паспортом"
            : $"плечо A: продуктовый отказ «{armAError}» из {armAThrowFile}:{armAThrowLine}; "
                + $"состояние сохранено полностью: {armAStatePreserved}");

        // ── 11. Arm B: four lessons, the zeroth step with a nonzero rate ────────────
        Say("плечо B: четыре урока T1, T2, T1, T2; только нулевой шаг получает .00025");
        var lessonOrder = new[] { (Id: "T1", Tokens: t1Tokens), (Id: "T2", Tokens: t2Tokens), (Id: "T1", Tokens: t1Tokens), (Id: "T2", Tokens: t2Tokens) };
        var steps = new List<StepRecord>(PlannedArmBSteps); // The records of all four lessons.
        var oracleResults = new List<object>(PlannedArmBSteps); // The outcomes of the independent recomputation by steps.
        var candidateChecks = new List<object>(); // The comparison of the observed shift with the candidates of the rate.
        var trainerBOwnSchedule = NativeAccess.CurrentSchedule(trainerB); // The own product schedule of arm B.
        _guardScheduleQueries++; // A guard call of the schedule.
        var zeroStepWeightMismatches = -1; // How many numbers of the zeroth step were not explained by the named rate.
        var zeroStepMomentMismatches = -1; // How many moments of the zeroth step did not agree at the comparison.
        var zeroStepImpliedMin = double.NaN; // The smallest derived rate of the zeroth step.
        var zeroStepImpliedMax = double.NaN; // The largest derived rate of the zeroth step.

        for (var index = 0; index < lessonOrder.Length; index++)
        {
            var supervisedBefore = NativeAccess.SupervisedStep(trainerB); // The step counter of the schedule before the lesson.
            if (supervisedBefore != index) throw new InvalidOperationException("P1201_SUPERVISED_STEP_UNEXPECTED:" + supervisedBefore);
            var weightsBefore = NamedCopy(policyB, bindingsB); // Full copies of the numbers of the trained arrays before the lesson.
            var portableBefore = optimizerB.ExportPortableState(bindingsB); // The portable state of the optimizer before the lesson.
            var momentsBefore = MomentMap(portableBefore); // The moments before the lesson laid out by names.
            var optimizerStepBefore = portableBefore.Step; // The step counter of the optimizer before the lesson.
            _guardStateCaptures++; // A snapshot of the state: a guard and not a training dose.

            CosineWithWarmup? savedSchedule = null; // A reminder for returning the product schedule.
            if (index == 0)
                savedSchedule = FirstStepRateSchedules.InstallForOneStep(trainerB, overrideSchedule); // The only factor of arm B.
            var installedRate = (double)NativeAccess.CurrentSchedule(trainerB).GetLr(supervisedBefore); // Which rate stands now.
            _guardScheduleQueries++; // A guard request of the rate.

            var loss = trainerB.TrainSupervisedNextTokenStep(policyB, optimizerB, lessonOrder[index].Tokens, 1f); // The product step.
            _trainForwards++; // One training forward pass.
            _trainBackwards++; // One training backward pass.
            _updatesArmB++; // One call of the optimizer.
            _tokenPresentations += lessonOrder[index].Tokens.Length - 1; // So many tokens are presented by this lesson.

            if (index == 0)
                FirstStepRateSchedules.Restore(trainerB, savedSchedule!); // The product schedule is returned right after the step.
            var scheduleRestored = ReferenceEquals(NativeAccess.CurrentSchedule(trainerB), trainerBOwnSchedule); // The product one stands again.
            _guardScheduleQueries++; // A guard request of the schedule.
            if (!scheduleRestored) throw new InvalidOperationException("P1201_SCHEDULE_NOT_RESTORED:" + index); // The replacement must live one step.

            var weightsAfter = NamedCopy(policyB, bindingsB); // Full copies of the numbers of the trained arrays after the lesson.
            var portableAfter = optimizerB.ExportPortableState(bindingsB); // The moments after the lesson.
            var momentsAfter = MomentMap(portableAfter); // The moments after the lesson laid out by names.
            _guardStateCaptures++; // A snapshot of the state: a guard and not a training dose.

            var delta = SummarizeNamedDelta(weightsBefore, weightsAfter); // How much the trained arrays shifted.
            steps.Add(new StepRecord("B", index, lessonOrder[index].Id, lessonOrder[index].Tokens.Length,
                lessonOrder[index].Tokens.Length - 1, loss, installedRate, ratesB[index],
                optimizerStepBefore, portableAfter.Step, delta.ChangedCoordinates, delta.TotalCoordinates,
                delta.DeltaL2, delta.MaxAbsoluteDelta, scheduleRestored));

            var perKey = new List<AdamWOracleKeyResult>(bindingsB.Count); // The outcomes of the recomputation over every array.
            foreach (var binding in bindingsB)
            {
                if (!momentsBefore.TryGetValue(binding.Key, out var before) || !momentsAfter.TryGetValue(binding.Key, out var after))
                    throw new InvalidOperationException("P1201_MOMENTS_MISSING:" + binding.Key); // Without the moments a recomputation is impossible.
                perKey.Add(AdamWStepOracle.CheckKey(
                    binding.Key, weightsBefore[binding.Key], weightsAfter[binding.Key],
                    before.M, before.V, after.M, after.V, optimizerStepBefore,
                    optimizerBeta1, optimizerBeta2, optimizerEps, optimizerDecay,
                    installedRate, MaxAbsoluteTolerance, MaxRelativeTolerance, NearZeroThreshold, ImpliedRateUnitFloor));
            }

            oracleResults.Add(new
            {
                step = index, // The number of the step.
                claimed_rate = installedRate, // The rate that the experiment considers applied.
                keys = perKey, // The recomputation over every trained array.
                weight_mismatches = perKey.Sum(k => k.WeightMismatches), // How many numbers did not agree.
                moment_mismatches = perKey.Sum(k => k.MomentConsistencyMismatches), // How many moments did not agree.
                implied_rate_min = perKey.Min(k => k.ImpliedRateMin), // The smallest derived rate.
                implied_rate_max = perKey.Max(k => k.ImpliedRateMax), // The largest derived rate.
                max_deviation_from_claim = perKey.Max(k => k.MaxImpliedRateDeviationFromClaim) // The worst deviation.
            });

            if (index == 0) // For the zeroth step the candidates of the rate are checked separately.
            {
                zeroStepWeightMismatches = perKey.Sum(k => k.WeightMismatches); // How many numbers were not explained.
                zeroStepMomentMismatches = perKey.Sum(k => k.MomentConsistencyMismatches); // How many moments did not agree.
                zeroStepImpliedMin = perKey.Min(k => k.ImpliedRateMin); // The smallest derived rate.
                zeroStepImpliedMax = perKey.Max(k => k.ImpliedRateMax); // The largest derived rate.
                foreach (var candidate in new[] { 0d, 0.00025d, 0.0005d, 0.001d })
                {
                    var mismatches = bindingsB.Sum(binding => AdamWStepOracle.CheckKey(
                        binding.Key, weightsBefore[binding.Key], weightsAfter[binding.Key],
                        momentsBefore[binding.Key].M, momentsBefore[binding.Key].V,
                        momentsAfter[binding.Key].M, momentsAfter[binding.Key].V, optimizerStepBefore,
                        optimizerBeta1, optimizerBeta2, optimizerEps, optimizerDecay,
                        candidate, MaxAbsoluteTolerance, MaxRelativeTolerance, NearZeroThreshold,
                        ImpliedRateUnitFloor).WeightMismatches); // How many numbers are not explained by this candidate.
                    candidateChecks.Add(new { candidate_rate = candidate, weight_mismatches = mismatches, fits = mismatches == 0 });
                }
            }

            Say($"плечо B, шаг {index}: урок {lessonOrder[index].Id}, скорость {Fmt(installedRate)}, потери "
                + $"{loss.ToString("G6", CultureInfo.InvariantCulture)}, изменилось {delta.ChangedCoordinates} чисел из {delta.TotalCoordinates}");
        }

        var finalStateB = Capture(policyB, optimizerB, bindingsB, trainerB, topologySha, loraSha); // The final snapshot of arm B.
        var armBDelta = SummarizeNamedDelta(startStateB.Weights, finalStateB.Weights); // The final change of the trained arrays.
        var frozenStartB = ParametersHash(policyB.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of B after.
        var frozenStartA = ParametersHash(policyA.Parameters().Where(p => !p.Value.RequiresGrad)); // The frozen base of A after.

        // ── 12. The panel AFTER: the final states of both arms ─────────────────────────
        var afterA = panel.Select(spec => ReadRow(policyA, spec, "A:после")).ToArray(); // The panel of arm A after the attempt.
        var afterB = panel.Select(spec => ReadRow(policyB, spec, "B:после")).ToArray(); // The panel of arm B after training.
        Say("панель после прочитана обоими плечами");

        // ── 13. The guards ─────────────────────────────────────────────────────────────
        var finalReferenceSha = ParametersHash(reference.Parameters()); // The fingerprint of the reference model after everything.
        var guardArmARefused = armARefusedByProduct; // The refusal came from the product code.
        var guardArmAZeroUpdates = _updatesArmA == 0 && afterAttemptStateA.OptimizerStep == startStateA.OptimizerStep; // Zero updates.
        var guardArmAStateIntact = armAStatePreserved; // A full preservation of the state of arm A.
        var guardArmABackwardRan = armABackwardRan; // The backward pass was actually performed before the refusal.
        var guardArmBMoved = armBDelta.ChangedCoordinates > 0; // Arm B really moved the permitted weights.
        var guardArmBOnlyAllowed = frozenBeforeB == frozenStartB // The frozen base of B did not change by a single number.
            && frozenBeforeA == frozenStartA // The frozen base of A is intact too.
            && armBDelta.ChangedKeys.All(key => trainableKeys.Contains(key)); // Only the permitted arrays moved.
        var guardReferenceIntact = startReferenceSha == finalReferenceSha; // The reference is untouched.
        var guardArmAPanelUnchanged = beforeA.Zip(afterA).All(pair =>
            string.Equals(pair.First.GreedyText, pair.Second.GreedyText, StringComparison.Ordinal)
            && pair.First.LogPlus == pair.Second.LogPlus && pair.First.LogMinus == pair.Second.LogMinus); // A did not change.
        var guardDoseVerified = zeroStepWeightMismatches == 0 && zeroStepMomentMismatches == 0; // The dose of the zeroth step agreed.
        var budgetHeld = _trainForwards == PlannedTrainForwards && _trainBackwards == PlannedTrainBackwards
            && _updatesArmA == PlannedUpdatesArmA && _updatesArmB == PlannedUpdatesArmB
            && _generations == PlannedGenerations && _scoringForwards == PlannedScoringForwards; // The budget is kept exactly.
        var elapsedSeconds = Watch.Elapsed.TotalSeconds; // How many seconds the run took.
        var deadlineHeld = elapsedSeconds <= RuntimeDeadlineSeconds; // Whether we fitted into the time limit.

        var guards = new
        {
            arm_a_refused_by_product_code = guardArmARefused, // Guard 1 of the passport: the refusal is exactly the product one.
            arm_a_backward_actually_ran_before_refusal = guardArmABackwardRan, // One must not say "there was no backward pass".
            arm_a_zero_optimizer_updates = guardArmAZeroUpdates, // Zero updates of the optimizer.
            arm_a_state_fully_preserved = guardArmAStateIntact, // Guard 2 of the passport: a full preservation of the state.
            arm_a_panel_unchanged = guardArmAPanelUnchanged, // An unchanged state does not change the answers.
            arm_b_allowed_weights_changed = guardArmBMoved, // Guard 3 of the passport: the permitted weights changed.
            arm_b_changed_only_allowed_keys = guardArmBOnlyAllowed, // Nothing above the permitted keys.
            arm_b_applied_rate_independently_verified = guardDoseVerified, // Guard 4 of the passport: the dose is confirmed.
            reference_intact = guardReferenceIntact, // The reference copy did not change.
            budget_held_exactly = budgetHeld, // The budget is kept exactly.
            deadline_held = deadlineHeld // The time limit is kept.
        };

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            single_factor = "значение расписания скорости обучения на нулевом шаге обучения с учителем",
            native_members_reached = NativeAccess.ReachedMembers, // Which closed members of the product are opened by reflection.
            arm_a = new
            {
                attempt_count = PlannedArmASteps, // Exactly one attempt.
                lesson = "T1", // Which lesson was presented.
                rate_from_schedule_before_call = armARateFromSchedule, // What the schedule gave at the zeroth step.
                refusal = new
                {
                    happened = armAError is not null, // Whether there was a refusal.
                    message = armAError, // The exact text of the refusal.
                    type = armAErrorType, // The exact type of the refusal.
                    method = armAThrowMethod, // The method in which it was thrown.
                    assembly = armAThrowAssembly, // The assembly from which the refusal came.
                    file = armAThrowFile, // The file of the product refusal.
                    line = armAThrowLine, // The line of the product refusal.
                    from_product_code = armARefusedByProduct, // The refusal is exactly the product one and not one invented by the experiment.
                    loss_if_completed = armALoss // The losses if the step did finish.
                },
                what_happened_before_refusal = new
                {
                    note = "продуктовый порядок в Trainer.TrainSupervisedNextTokenStep: проверка входов, сбор обучаемых "
                        + "массивов, прямой проход модели, расчёт потерь, обратный проход, обрезка нормы градиента, и лишь "
                        + "затем запрос скорости и отказ; поэтому называть это «обратного прохода не было» нельзя",
                    training_forward_executed = true, // The forward pass was performed.
                    training_backward_executed = guardArmABackwardRan, // The backward pass was performed.
                    gradients_after_refusal = armAGradients, // The gradients are allocated by the backward pass and zeroed by the refusal.
                    optimizer_step_called = _updatesArmA > 0 // The optimizer was not called.
                },
                state_before = new { weights = startStateA.WeightsSha, moments = startStateA.MomentsSha, rng = startStateA.RngSha, optimizer_step = startStateA.OptimizerStep, supervised_step = startStateA.SupervisedStep },
                state_after = new { weights = afterAttemptStateA.WeightsSha, moments = afterAttemptStateA.MomentsSha, rng = afterAttemptStateA.RngSha, optimizer_step = afterAttemptStateA.OptimizerStep, supervised_step = afterAttemptStateA.SupervisedStep },
                state_comparison = armAStateDiff, // A comparison number for number, without a silent restoration.
                silently_restored_before_comparison = false // Nothing was restored before the comparison.
            },
            arm_b = new
            {
                steps, // All four lessons with their numbers.
                total_change = armBDelta, // The final change of the permitted weights.
                planned_rates = ratesB, // The planned rates by steps.
                first_step_override = new
                {
                    installed_only_for_step_zero = true, // The replacement lived only inside the zeroth step.
                    product_schedule_restored_after_step_zero = steps[0].ScheduleRestored, // The product schedule returned.
                    product_nonpositive_rate_guard_disabled = false // The prohibition of LR<=0 was not switched off.
                }
            },
            dose_oracle = new
            {
                method = "правило AdamW закреплено заранее; градиент восстановлен из экспортированных моментов "
                    + "g=(m'-b1*m)/(1-b1), второй момент служит независимой сверкой, затем ожидаемый вес и обратная "
                    + "задача по скорости считаются собственной арифметикой оракула",
                no_extra_model_calls = true, // The recomputation did not cost a single extra pass over the model.
                tolerance = new { absolute = MaxAbsoluteTolerance, relative = MaxRelativeTolerance, near_zero = NearZeroThreshold, unit_floor = ImpliedRateUnitFloor },
                zero_step_summary = new
                {
                    weight_mismatches = zeroStepWeightMismatches, // How many numbers were not explained by the named rate.
                    moment_mismatches = zeroStepMomentMismatches, // How many moments did not agree at the independent comparison.
                    implied_rate_min = zeroStepImpliedMin, // The smallest derived rate.
                    implied_rate_max = zeroStepImpliedMax, // The largest derived rate.
                    claimed_rate = ScheduleMaxLr / 4f // What the experiment considers the applied rate.
                },
                per_step = oracleResults, // The outcomes over every step of arm B.
                zero_step_candidate_rates = candidateChecks // Which rate explains the observed shift of the zeroth step.
            },
            guards // All the guards in one block.
        }, Json));

        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            panel_after = afterA.Concat(afterB).ToArray(), // Both readings of the panel after.
            final_hashes = new
            {
                reference = finalReferenceSha, // The fingerprint of the reference model.
                arm_a = new { weights = afterAttemptStateA.WeightsSha, moments = afterAttemptStateA.MomentsSha, rng = afterAttemptStateA.RngSha, frozen = frozenStartA },
                arm_b = new { weights = finalStateB.WeightsSha, moments = finalStateB.MomentsSha, rng = finalStateB.RngSha, frozen = frozenStartB }
            },
            weight_change = new { arm_a = armAStateDiff.ChangedCoordinates, arm_b = armBDelta.ChangedCoordinates }
        }, Json));

        var cpuMilliseconds = (process.TotalProcessorTime - cpuStart).TotalMilliseconds; // The processor time of the work.
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedStart; // How many bytes were allocated during the work.
        process.Refresh(); // The refresh of the process counters before the peak is read.
        var peakWorkingSet = process.PeakWorkingSet64; // The working set peak of the process.

        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(new
        {
            budget = new
            {
                planned = new
                {
                    arm_a_steps = PlannedArmASteps, arm_b_steps = PlannedArmBSteps,
                    train_forwards = PlannedTrainForwards, train_backwards = PlannedTrainBackwards,
                    updates_arm_a = PlannedUpdatesArmA, updates_arm_b = PlannedUpdatesArmB,
                    generations = PlannedGenerations, scoring_forwards = PlannedScoringForwards,
                    warmup_runs = 0, repeat_runs = 0
                },
                actual = new
                {
                    train_forwards = _trainForwards, train_backwards = _trainBackwards,
                    updates_arm_a = _updatesArmA, updates_arm_b = _updatesArmB,
                    generations = _generations, scoring_forwards = _scoringForwards,
                    token_presentations = _tokenPresentations, warmup_runs = 0, repeat_runs = 0
                },
                guard_calls_outside_training_and_panel = new
                {
                    note = "обязательные сторожа паспорта: запросы расписания, снимки состояния и независимый пересчёт "
                        + "шага оптимизатора; к учебной дозе они не относятся и в основной бюджет не включены",
                    schedule_queries = _guardScheduleQueries, state_captures = _guardStateCaptures,
                    model_forwards = 0, model_backwards = 0
                },
                held_exactly = budgetHeld // The budget is kept exactly.
            },
            training_losses = steps.Select(step => new { arm = step.Arm, step = step.Index, lesson = step.RowId, loss = step.Loss, learning_rate = step.AppliedRate }).ToArray(),
            arm_a_loss = armALoss, // The losses of arm A: the step did not finish, so there are none.
            weight_change = new
            {
                arm_a = new { changed_coordinates = armAStateDiff.ChangedCoordinates, total_coordinates = trainableCoordinates },
                arm_b = armBDelta
            },
            panel = new
            {
                before = beforeA.Concat(beforeB).ToArray(), // The panel before.
                after = afterA.Concat(afterB).ToArray(), // The panel after.
                correct_before = new { arm_a = beforeA.Count(r => r.GreedyCorrect), arm_b = beforeB.Count(r => r.GreedyCorrect) },
                correct_after = new { arm_a = afterA.Count(r => r.GreedyCorrect), arm_b = afterB.Count(r => r.GreedyCorrect) },
                retention_before = retainedBefore, exam_before = examBefore,
                retention_after_arm_b = afterB.Where(r => r.Kind == "обучение и удержание").Count(r => r.GreedyCorrect),
                exam_after_arm_b = afterB.Where(r => r.Kind == "экзамен").Count(r => r.GreedyCorrect),
                total_rows = panel.Length // How many rows are in the panel.
            },
            cost = new
            {
                wall_milliseconds = Watch.Elapsed.TotalMilliseconds, // The total time of the run.
                cpu_milliseconds = cpuMilliseconds, // The processor time of the run.
                peak_working_set_bytes = peakWorkingSet, // The working set peak of the process.
                allocated_bytes = allocated, // The total allocations of the run.
                managed_heap_bytes_at_end = GC.GetTotalMemory(false) // The managed heap at the end.
            },
            model_shape = new
            {
                layers_total = config.NumLayers, // How many layers are in the model.
                trainable_arrays = trainableKeys.Length, // How many trained arrays.
                trainable_coordinates = trainableCoordinates, // How many numbers are permitted to change.
                unit_flow_levels = "не применяется: опыт работает прямо на продуктовом шаге обучения, без уровней Unit/Flow"
            },
            guards // The same guards next to the metrics.
        }, Json));

        // ── 14. The acceptance document of the attempt ───────────────────────────────────────────
        var hypothesisHolds = guardArmARefused && guardArmAZeroUpdates && guardArmAStateIntact
            && guardArmBMoved && guardArmBOnlyAllowed && guardDoseVerified && guardReferenceIntact; // The hypothesis is confirmed.
        var executionStatus = budgetHeld && deadlineHeld ? "COMPLETED" : "PARTIAL"; // The execution of the experiment.
        var learningValidity = guardArmBMoved && bundleQualified && guardReferenceIntact
            ? "VALID_FOR_NAMED_UNIT"
            : guardArmBMoved ? "UNKNOWN" : "INVALID_NO_TRAINING"; // The training qualification of the assigned recipient.
        var hypothesisStatus = hypothesisHolds ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON"; // The outcome of the hypothesis.
        WriteStatus(executionStatus, learningValidity, hypothesisStatus, null, null, new
        {
            guards, // All guards.
            arm_a_changed_coordinates = armAStateDiff.ChangedCoordinates, // Numbers changed in A.
            arm_b_changed_coordinates = armBDelta.ChangedCoordinates, // Numbers changed in B.
            zero_step_implied_rate = new { min = zeroStepImpliedMin, max = zeroStepImpliedMax, claimed = ScheduleMaxLr / 4f },
            trainable_coordinates = trainableCoordinates, // The total of numbers under training.
            arm_b_delta_l2 = armBDelta.DeltaL2, // The length of the vector of the change of arm B.
            arm_b_max_absolute_delta = armBDelta.MaxAbsoluteDelta, // The largest change of arm B.
            panel_correct_before = beforeA.Count(r => r.GreedyCorrect), // Right answers before.
            panel_correct_after = new { arm_a = afterA.Count(r => r.GreedyCorrect), arm_b = afterB.Count(r => r.GreedyCorrect) },
            wall_milliseconds = Watch.Elapsed.TotalMilliseconds // The time of the run.
        });

        Say($"итог: плечо A — обновлений {_updatesArmA}, состояние сохранено {guardArmAStateIntact}; плечо B — обновлений "
            + $"{_updatesArmB}, изменилось {armBDelta.ChangedCoordinates} чисел из {trainableCoordinates}; исполнение "
            + $"{executionStatus}, учебная квалификация {learningValidity}, гипотеза {hypothesisStatus}");
        return hypothesisHolds && executionStatus == "COMPLETED" ? 0 : 6; // A zero exit code only with a full success.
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
        if (bindings.Length == 0) throw new InvalidOperationException("P1201_ADAPTER_BINDINGS_EMPTY"); // An empty set is not allowed.
        return bindings;
    }

    /// <summary>Full copies of the numbers of the trained arrays: a comparison "before and after" does not look into one memory.</summary>
    private static Dictionary<string, float[]> NamedCopy(LlmModel model, IReadOnlyList<AdamWParameterBinding> bindings)
    {
        _ = model; // The model is needed only as a reminder whose arrays these are.
        return bindings.ToDictionary(b => b.Key, b => (float[])b.Parameter.Value.Data.Clone(), StringComparer.Ordinal);
    }

    /// <summary>The moments of the optimizer laid out by the names of the trained arrays.</summary>
    private static Dictionary<string, (float[] M, float[] V)> MomentMap(AdamWPortableState state)
        => state.Entries.ToDictionary(
            entry => entry.Key,
            entry => (entry.FirstMoment.ToArray(), entry.SecondMoment.ToArray()),
            StringComparer.Ordinal);

    /// <summary>A full snapshot of the state of one arm: the weights, the moments, the counters and the generator.</summary>
    private static ArmState Capture(
        LlmModel model, AdamW optimizer, IReadOnlyList<AdamWParameterBinding> bindings,
        Trainer trainer, string topologySha, string loraSha)
    {
        var weights = NamedCopy(model, bindings); // Full copies of the numbers of the trained arrays.
        var portable = optimizer.ExportPortableState(bindings); // The portable state of the optimizer.
        var moments = MomentMap(portable); // The moments by names.
        var rng = JsonSerializer.Serialize(model.CaptureRandomState(topologySha, loraSha, 0), Json); // A snapshot of the generator.
        _guardStateCaptures++; // A snapshot of the state: a guard and not a training dose.
        return new ArmState(
            weights, portable.Step, moments, rng, NativeAccess.SupervisedStep(trainer),
            Sha(NamedBytes(weights)), Sha(MomentBytes(moments, portable.Step)), Sha256Text(rng));
    }

    /// <summary>A comparison of two snapshots of the state number for number, without a silent restoration.</summary>
    private static StateComparison Compare(ArmState before, ArmState after)
    {
        var changedWeights = 0; // How many numbers of the weights changed.
        var maxWeightDelta = 0d; // The largest change of a weight.
        foreach (var (key, values) in before.Weights)
        {
            var other = after.Weights[key]; // The same numbers after.
            for (var index = 0; index < values.Length; index++)
            {
                var delta = (double)other[index] - values[index]; // The change of one number.
                if (delta != 0d) changedWeights++; // The number changed.
                maxWeightDelta = Math.Max(maxWeightDelta, Math.Abs(delta)); // The worst change.
            }
        }

        var changedMoments = 0; // How many numbers of the moments changed.
        foreach (var (key, values) in before.Moments)
        {
            var other = after.Moments[key]; // The same moments after.
            for (var index = 0; index < values.M.Length; index++)
            {
                if (other.M[index] != values.M[index]) changedMoments++; // The first moment changed.
                if (other.V[index] != values.V[index]) changedMoments++; // The second moment changed.
            }
        }

        return new StateComparison(
            changedWeights, maxWeightDelta, changedMoments,
            before.OptimizerStep == after.OptimizerStep,
            before.SupervisedStep == after.SupervisedStep,
            string.Equals(before.RngSha, after.RngSha, StringComparison.Ordinal),
            changedWeights == 0 && changedMoments == 0
                && before.OptimizerStep == after.OptimizerStep
                && before.SupervisedStep == after.SupervisedStep
                && string.Equals(before.RngSha, after.RngSha, StringComparison.Ordinal));
    }

    /// <summary>The outcome of the change of the named trained arrays.</summary>
    private static DeltaSummary SummarizeNamedDelta(
        IReadOnlyDictionary<string, float[]> before, IReadOnlyDictionary<string, float[]> after)
    {
        var total = 0; // The total of numbers.
        var changed = 0; // How many numbers changed.
        var sumOfSquares = 0d; // The sum of the squares of the changes.
        var maxAbsolute = 0d; // The largest change by magnitude.
        var changedKeys = new SortedSet<string>(StringComparer.Ordinal); // Which arrays changed.
        foreach (var (key, values) in before.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var other = after[key]; // The same numbers after.
            for (var index = 0; index < values.Length; index++)
            {
                total++; // One more checked number.
                var delta = (double)other[index] - values[index]; // The change of one number.
                if (delta != 0d)
                {
                    changed++; // The number changed.
                    changedKeys.Add(key); // The array changed.
                }

                sumOfSquares += delta * delta; // Accumulating the length of the change vector.
                maxAbsolute = Math.Max(maxAbsolute, Math.Abs(delta)); // The worst change.
            }
        }

        return new DeltaSummary(total, changed, changedKeys.Count, Math.Sqrt(sumOfSquares), maxAbsolute, changedKeys.ToArray());
    }

    /// <summary>The bytes of the named numbers for the fingerprint of the state of the weights.</summary>
    private static byte[] NamedBytes(IReadOnlyDictionary<string, float[]> named)
    {
        using var stream = new MemoryStream(); // A buffer for the names and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // A binary writing without conversions.
        foreach (var (key, values) in named.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            writer.Write(key); // The name of the array.
            writer.Write(values.Length); // How many numbers are in it.
            foreach (var value in values) writer.Write(value); // All numbers of the array.
        }

        writer.Flush(); // The buffer is written to the end.
        return stream.ToArray(); // The ready bytes.
    }

    /// <summary>The bytes of the moments and of the step counter for the fingerprint of the state of the optimizer.</summary>
    private static byte[] MomentBytes(IReadOnlyDictionary<string, (float[] M, float[] V)> moments, int step)
    {
        using var stream = new MemoryStream(); // A buffer for the moments.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // A binary writing without conversions.
        writer.Write(step); // The step counter of the optimizer.
        foreach (var (key, value) in moments.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            writer.Write(key); // The name of the array.
            foreach (var number in value.M) writer.Write(number); // The first moment.
            foreach (var number in value.V) writer.Write(number); // The second moment.
        }

        writer.Flush(); // The buffer is written to the end.
        return stream.ToArray(); // The ready bytes.
    }

    /// <summary>The acceptance document of the attempt: the separate execution, training qualification and hypothesis.</summary>
    private static void WriteStatus(
        string executionStatus, string learningValidity, string hypothesisStatus,
        string? errorCode, string? errorMessage, object? evidence)
    {
        WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P12-PRIMARY-01", // The identifier of the experiment.
            subcase = "P12.1", // The assigned subcase.
            domain_profile = "C# — знак результата целочисленной разности", // The check profile.
            queue_position = "Q013", // The thirteenth row of the continuation queue.
            host = HostRoot, // The host of the experiment.
            results = ResultRoot, // The folder of the attempt.
            execution_status = executionStatus, // The execution.
            learning_validity = learningValidity, // The training qualification.
            hypothesis_status = hypothesisStatus, // The outcome of the hypothesis.
            error_code = errorCode, // The code of the refusal, if there was one.
            error_message = errorMessage, // The text of the refusal, if there was one.
            wall_milliseconds = Watch.Elapsed.TotalMilliseconds, // The time by the moment of the writing.
            counters = new
            {
                train_forwards = _trainForwards, train_backwards = _trainBackwards,
                updates_arm_a = _updatesArmA, updates_arm_b = _updatesArmB,
                generations = _generations, scoring_forwards = _scoringForwards,
                token_presentations = _tokenPresentations,
                guard_schedule_queries = _guardScheduleQueries, guard_state_captures = _guardStateCaptures
            },
            independent_reviewer = "не выполнялась", // An independent check by another worker was not carried out.
            evidence // Compressed evidence for a quick reading.
        }, Json));
    }

    /// <summary>
    /// A human line of the journal of the run. It goes both to the console and to
    /// the own file of the journal: the file is written by an own writer in UTF-8 without a byte
    /// order mark with an LF line feed, so the Russian text does not depend on
    /// the code page of the console and on the way of redirecting the output.
    /// </summary>
    private static void Say(string line)
    {
        var stamped = $"[{DateTime.Now:HH:mm:ss}] {line}"; // One line of the journal with a timestamp.
        Console.WriteLine(stamped); // A person sees the course of the run on the screen.
        _journal?.WriteLine(stamped); // The same line is saved in the file of the journal without a loss of letters.
    }

    /// <summary>A number in an invariant machine form for the journal.</summary>
    private static string Fmt(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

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
            throw new InvalidOperationException("P1201_PROMPT_SHAPE:" + prompt); // A foreign prompt shape is a refusal.
        var body = prompt[head.Length..^tail.Length]; // The body of the prompt, of the form "9-4".
        var separator = body.IndexOf('-'); // The subtraction sign separates the minuend from the subtrahend.
        if (separator <= 0) throw new InvalidOperationException("P1201_PROMPT_NO_MINUS:" + body); // Without a subtraction there is no reference.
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

    /// <summary>Writing text: UTF-8 without a mark, LF line breaks, without trailing spaces.</summary>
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
    private sealed record Readout(
        string Id, string Prompt, string Gold, string Kind, string State,
        int[] PromptTokenIds, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount);

    /// <summary>One lesson of arm B: what was taught, with which rate and how much the weights shifted.</summary>
    private sealed record StepRecord(
        string Arm, int Index, string RowId, int TokenCount, int InputCount, float Loss,
        double AppliedRate, double PlannedRate, int OptimizerStepBefore, int OptimizerStepAfter,
        int ChangedCoordinates, int TotalCoordinates, double DeltaL2, double MaxAbsoluteDelta,
        bool ScheduleRestored);

    /// <summary>The final change of the named trained arrays.</summary>
    private sealed record DeltaSummary(
        int TotalCoordinates, int ChangedCoordinates, int ChangedKeyCount,
        double DeltaL2, double MaxAbsoluteDelta, string[] ChangedKeys);

    /// <summary>A full snapshot of the state of one arm.</summary>
    private sealed record ArmState(
        Dictionary<string, float[]> Weights, int OptimizerStep,
        Dictionary<string, (float[] M, float[] V)> Moments, string RngJson, int SupervisedStep,
        string WeightsSha, string MomentsSha, string RngSha);

    /// <summary>A comparison of two snapshots of the state.</summary>
    private sealed record StateComparison(
        int ChangedCoordinates, double MaxWeightDelta, int ChangedMomentNumbers,
        bool OptimizerStepUnchanged, bool SupervisedStepUnchanged, bool RandomStateUnchanged, bool Identical);
}
