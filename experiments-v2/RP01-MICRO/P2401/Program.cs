// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Experiment P24-PRIMARY-01, subcase P24.1: the choice of lessons of the sign for a replay.
//
// The setup in human terms. When a model is trained further on a new pair "good
// answer / bad answer", several old lessons are added to it, a "replay".
// Which old lessons exactly will be taken and in which order is decided by the ranker.
// The ranker has a shortcut: if there are not more candidates than asked for,
// it does not compute their proximity to the request at all and gives them as they came.
// The question of the experiment: does this shortcut change anything on the way to
// a real step of preference training.
//
// One factor:
//   Arm A is the present product ranker as it is (the shortcut works).
//   Arm B is an exact copy of the same ranker without one condition of the
//             shortcut: the summary score is honestly computed for all three lessons.
// Everything else is the same: the same three lessons, the same order of the input, the same
// request, the same triple of weights of the score, the same replay mixer, the same
// materializer of pairs, the same trainer and the same start.
//
// The traps closed here explicitly:
//   1) a change of the first selected lesson is NOT passed off as a growth of quality until
//      the final answer of the model changed;
//   2) a match of the updates of both arms is a meaningful negative
//      result and not a reason to throw rows out;
//   3) 0 -> 0 is not called a training result;
//   4) the reference is computed independently and is written to the disk before the consumer;
//   5) a refusal of the product admission is recorded as it is, with the code and the numbers,
//      and does not turn into a zero accuracy;
//   6) exceeding the finite deadline is an honest partial result without
//      raising the dose.
//
// The product code, the product tests and the former results are not changed.

using System.Collections; // Needed to compare the parameters by reference identity.
using System.Diagnostics; // Needed for the time, the processor time and the peak memory.
using System.Globalization; // Needed for the numbers and the time in an invariant machine form.
using System.Security.Cryptography; // Needed for real fingerprints of the inputs and the weights.
using System.Text; // The UTF-8 encoding without a byte order mark is needed.
using System.Text.Json; // Needed to read the descriptions of the set and to write the readings.
using AgentInfrastructure.Logical; // The manifest of the unit, the ranker, the mixer and the materializer of pairs are taken from here.
using ContinuousLearning; // The admission of data, the legal admission and the training lease are taken from here.
using DPO; // The preference trainer, the execution profile and the mandate live here.
using DPO.Models; // The batch of a pair and the exact material of a pair live here.
using Inference; // The product text generator is taken from here.
using LoRA; // The q/v adapters and their application live here.
using TensorCore.Init; // The deterministic seed of the initial values is taken from here.
using TensorCore.Layers; // The trained array of the numbers of the model is taken from here.
using Tokenizer; // The product vocabulary loader lives here.
using TrainingLoop; // The supervised trainer and its settings live here.
using TrainingLoop.Optimizers; // The bindings and the portable state of AdamW live here.
using TransformerModel; // The model and the snapshot of the state of its generator live here.
using TransformerModel.Config; // The numeric configuration of the model lives here.

namespace P2401Experiment;

/// <summary>The host of experiment P24-PRIMARY-01: the selection of replay lessons before real preference training.</summary>
internal static class Program
{
    // ── The paths pinned by the passport of the experiment ───────────────────────────
    private const string Root = "C:/Projects/llm_mvp_core"; // The root of the product repository.
    private const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P2401"; // The root of the experiment's host.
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

    // ── The data of the experiment fixed by the passport ───────────────────────────────────────
    private const string QueryText = "C# result sign: 9-4 ="; // The compiled request of the selection of lessons.
    private const string LessonT0Prompt = "C# result sign: 5-5 ="; // The new lesson of the common preparation.
    private const string LessonT0Answer = "0"; // Its right answer.
    private const string CurrentPrompt = "C# result sign: 8-3 ="; // The current preference lesson.
    private const string CurrentChosen = "+"; // Its preferred answer.
    private const string CurrentRejected = "-"; // Its rejected answer.
    private const int TopK = 3; // How many lessons the ranker asks for.
    private const int MixerCurrentRepeatCount = 7; // The repetition of the current pair: with it the mixer lets all three lessons through.
    private const int ExpectedUniquePairs = 4; // The current pair plus three replay lessons.

    // ── The panel reading settings pinned by the passport ───────────────────────────
    private const int ReadoutSeed = 20261029; // One random seed of the output for the whole experiment.
    private const int ReadoutMaxNewTokens = 1; // Exactly one answer token, as the passport requires.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The settings of supervised training for the common preparation ─────────────────────────
    private const float SftLearningRate = 0.001f; // The constant learning rate from the passport.
    private const float SftWeight = 1f; // The weight of the lesson from the passport.
    private const int SftWarmupSteps = 0; // There is no warm-up: the rate is constant from the first step.
    private const int SftTotalSteps = 1; // One assigned step of supervised training.

    // ── The finite budget of the experiment fixed by the passport ───────────────────────────────
    private const int PlannedUpdatesUpperBound = 3; // 1 common supervised step and 1 preference step per arm.
    private const int PlannedPairPresentationsUpperBound = 8; // 4 pairs per each of the two arms.
    private const int PlannedGenerationsUpperBound = 16; // All one-token generations of the panels.
    private const int PlannedScoringUpperBound = 16; // The evaluating passes are taken from the same prefills.
    private const int PlannedTrainingForwardUpperBound = 33; // The training forward passes: 1 supervised and 32 in the preference.
    private const int PlannedTrainingBackwardUpperBound = 17; // The training backward passes: 1 supervised and 16 in the preference.
    private const double RuntimeDeadlineSeconds = 1200d; // The maximal time of a run of the experiment.

    // The counters of the actual work: their values go into the report as they are, without rounding.
    private static int _updatesShared; // The updates of the optimizer in the common preparation.
    private static int _updatesArmA; // The updates of the optimizer in arm A.
    private static int _updatesArmB; // The updates of the optimizer in arm B.
    private static int _pairPresentations; // How many pairs actually reached the training step.
    private static int _generations; // The one-token generations of the panel.
    private static int _scoringPasses; // The evaluating passes of the panel.
    private static int _trainingForwards; // The training forward passes inside the steps.
    private static int _trainingBackwards; // The training backward passes inside the steps.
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
            WriteStatus("FAILED", "NOT_EVALUATED", "OPEN", "P2401_MISSING_NATIVE_CAPABILITY", missing.Message, null);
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

    /// <summary>The whole experiment: the identities of the inputs, the common preparation, two arms, the comparison, the readings.</summary>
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
        var inputManifest = new List<object>(inputNames.Length + 1)
        {
            new
            {
                name = "bundle.json",
                path = Bundle + "/bundle.json",
                declared_sha256 = (string?)null,
                actual_sha256 = Sha(File.ReadAllBytes(Bundle + "/bundle.json")),
                matches = true // There is nothing to compare with: this is the very source of the declared fingerprints.
            }
        };
        foreach (var name in inputNames)
        {
            var path = Bundle + "/" + name;
            if (!File.Exists(path)) throw new InvalidOperationException("P2401_INPUT_MISSING:" + name);
            var actual = Sha(File.ReadAllBytes(path));
            var expected = declared.TryGetValue(name, out var value) ? value : null;
            inputManifest.Add(new { name, path, declared_sha256 = expected, actual_sha256 = actual, matches = expected is null || actual == expected });
            if (expected is not null && actual != expected) throw new InvalidOperationException("P2401_INCOMPATIBLE_INPUT:" + name);
        }
        var weightsSha = Sha(File.ReadAllBytes(Bundle + "/S0.weights.bin"));
        if (weightsSha != CardWeightsSha256) throw new InvalidOperationException("P2401_WEIGHTS_SHA_DIFFERS_FROM_CARD:" + weightsSha);
        Say("входы совпали с описью набора; веса S0 совпали с отпечатком из паспорта до первого вызова модели");

        // ── 2. The fingerprints of the read sources before the first call of the model ─────────────
        var headPath = Path.Combine(ResultRoot, "head.txt"); // The actual snapshot of the repository is recorded by the launcher.
        var actualHead = File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : "НЕ ЗАПИСАН";
        var sourceFiles = new (string Role, string Path)[]
        {
            ("product_replay_fusion_ranker", Root + "/18.CapabilityTraining/ReplayFusionRanker.cs"), // The ranker of lessons being measured: arm A.
            ("product_replay_mixer", Root + "/18.CapabilityTraining/LogicalExperimentOptimizations.cs"), // The replay mixer and its order.
            ("product_capability_trainer", Root + "/18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs"), // The place where the ranker meets the mixer.
            ("product_logical_dpo_ingress", Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs"), // The entry of the preparation of preference pairs.
            ("product_prepared_batch_materializer", Root + "/18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"), // The public door of the same entry.
            ("product_replay_projector", Root + "/21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs"), // The projection of a replay lesson into a pair.
            ("product_admission_contracts", Root + "/21.AgentInfrastructure/Logical/LogicalCapabilityTrainingAdmissionContracts.cs"), // The receipt of the admission of a replay lesson.
            ("product_manifest_record", Root + "/18.CapabilityTraining/TeachingRegistrySnapshot.cs"), // The manifest of a trained unit.
            ("product_training_vector_builder", Root + "/23.SemanticCompilerAdapter/TrainingVectorBuilder.cs"), // The splitter of a text into stems and the training vector.
            ("product_dpo_trainer", Root + "/11.DPO/DpoTrainer.cs"), // The step over vectors and the execution profile.
            ("product_dpo_batch", Root + "/11.DPO/Models/DpoBatch.cs"), // The batch of a preference pair.
            ("product_dpo_exact_material", Root + "/11.DPO/Models/DpoExactPairMaterial.cs"), // The exact material of a pair and the length limit.
            ("product_trainer", Root + "/04.TrainingLoop/Trainer.cs"), // The supervised training step of the common preparation.
            ("product_training_config", Root + "/04.TrainingLoop/TrainingConfig.cs"), // The settings of the schedule.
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
            ("experiment_program", HostRoot + "/Program.cs"), // The host of the experiment itself.
            ("experiment_native_access", HostRoot + "/src/NativeAccess.cs"), // The narrow native adapter.
            ("experiment_ranker_arm_b", HostRoot + "/src/ReplayFusionRankerNoShortcut.cs") // The only difference of arm B.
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
            product_copy_made = true,
            product_copy_note = "скопирован ровно один продуктовый алгоритм — отборщик уроков повтора "
                + "(18.CapabilityTraining/ReplayFusionRanker.cs) — в src/ReplayFusionRankerNoShortcut.cs; "
                + "в копии убрано ТОЛЬКО условие короткого пути «manifests.Count <= topK», всё остальное "
                + "побайтово то же. Смеситель повторов, материализатор пар, допуск, обучатель предпочтений "
                + "и обучатель с учителем — настоящие продуктовые объекты",
            arm_a_uses = "AgentInfrastructure.Logical.ReplayFusionRanker.Rank (продуктовый метод без изменений)",
            arm_b_uses = "P2401Experiment.ReplayFusionRankerNoShortcut.Rank (копия без короткого пути)",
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
        if (sourceRows.Length != 2) throw new InvalidOperationException("P2401_DONOR_SIZE:" + sourceRows.Length);
        if (sourceRows[0].Id != "T1" || sourceRows[1].Id != "T2")
            throw new InvalidOperationException("P2401_DONOR_IDS_DIFFER");
        if (!string.Equals(sourceRows[0].Prompt, QueryText, StringComparison.Ordinal))
            throw new InvalidOperationException("P2401_QUERY_IS_NOT_DONOR_T1_PROMPT"); // The request of the passport equals the donor lesson T1.

        var sourceSha = Sha(File.ReadAllBytes(Bundle + "/data.source.jsonl")); // The fingerprint of the donor bytes.

        // The panel: the current lesson, two donor lessons and the new lesson of the common preparation.
        var allRows = new (string Id, string Prompt, string Kind)[]
        {
            ("E1", CurrentPrompt, "текущий урок предпочтения"),
            ("T1", sourceRows[0].Prompt, "донорский урок и удержание"),
            ("T2", sourceRows[1].Prompt, "донорский урок и удержание"),
            ("T0", LessonT0Prompt, "новый урок общей подготовки")
        };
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
        if (panel.Length != 4) throw new InvalidOperationException("P2401_PANEL_SIZE:" + panel.Length);
        if (string.Join(",", panel.Select(p => p.Gold)) != "+,+,-,0")
            throw new InvalidOperationException("P2401_PANEL_GOLD_DIFFERS_FROM_CARD:" + string.Join(",", panel.Select(p => p.Gold)));
        Say("панель паспорта: E1 «+», T1 «+», T2 «-», T0 «0» — эталоны посчитаны независимо");

        // ── 4. The vocabulary: the byte codec of the set is expressed through the regular loader ──
        using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
        {
            var codec = declaration.RootElement.GetProperty("codec").GetString();
            if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
                throw new InvalidOperationException("P2401_UNEXPECTED_CODEC:" + codec);
            if (declaration.RootElement.GetProperty("eos").ValueKind is not JsonValueKind.Null)
                throw new InvalidOperationException("P2401_EOS_NOT_NULL"); // The passport requires the absence of the end marker to be checked.
        }
        var byteVocabulary = new Dictionary<int, string>(256);
        for (var value = 0; value < 256; value++) byteVocabulary[value] = Convert.ToBase64String([(byte)value]);
        var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json");
        Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!);
        WriteText(adapterPath, JsonSerializer.Serialize(new { Merges = Array.Empty<object>(), Vocab = byteVocabulary }, Json));
        var tokenizer = BpeTokenizer.Load(adapterPath); // The product's regular vocabulary loader.
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P2401_TOKENIZER_VOCAB:" + tokenizer.VocabSize);
        foreach (var probe in panel.Select(p => p.Prompt).Concat(["+", "-", "0"]))
        {
            var expected = Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
            if (!tokenizer.Encode(probe).SequenceEqual(expected))
                throw new InvalidOperationException("P2401_TOKENIZER_NOT_BYTE_IDENTITY:" + probe);
        }
        var plusTokenId = tokenizer.Encode("+").Single();
        var minusTokenId = tokenizer.Encode("-").Single();
        var zeroTokenId = tokenizer.Encode("0").Single();
        Say($"переходник словаря проверен: «+»={plusTokenId}, «-»={minusTokenId}, «0»={zeroTokenId}");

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
            throw new InvalidOperationException("P2401_CONFIG_DIFFERS_FROM_CARD");
        var optimizerBlock = generationDocument.RootElement.GetProperty("optimizer");
        var trainingBlock = generationDocument.RootElement.GetProperty("training");
        Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}/Q{config.NumHeads}/KV{config.NumKvHeads}/FF{config.FfnHiddenDim}");

        // ── 6. Restoring the common start ────────────────────────────────────────
        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        var topologySha = Sha256Text(TopologyLiteral);
        var loraSha = Sha256Text(LoraLiteral);
        var randomSnapshotJson = File.ReadAllBytes(Bundle + "/S0.rng.json");
        using (var recorded = JsonDocument.Parse(randomSnapshotJson))
        {
            if (recorded.RootElement.GetProperty("TopologySha256").GetString() != topologySha
                || recorded.RootElement.GetProperty("LoraConfigurationSha256").GetString() != loraSha)
                throw new InvalidOperationException("P2401_RANDOM_STATE_IDENTITY_MISMATCH");
        }

        // Every copy is built exactly identically; weightsPath sets whose weights are put on top.
        LlmModel BuildModel(string weightsPath, byte[] rngJson)
        {
            var snapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngJson)
                ?? throw new InvalidOperationException("P2401_RANDOM_STATE_UNREADABLE");
            LlmModel built;
            using (Initializers.UseDeterministicSeed(SeedBase)) built = new LlmModel(config); // The base is by the same seed as that of the set.
            LoraApplicator.ApplySeeded(built, lora, SeedLora, Stream); // The q/v adapters are by the same seed and stream.
            built.LoadCheckpoint(weightsPath); // The saved weights are put on top of the initial values.
            built.RestoreRandomState(snapshot, new LlmModelRandomStateIdentity(topologySha, loraSha)); // The state of the generator is restored.
            return built;
        }

        var donorOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
            ?? throw new InvalidOperationException("P2401_DONOR_OPTIMIZER_UNREADABLE");
        if (donorOptimizer.Step != CardOptimizerStep)
            throw new InvalidOperationException("P2401_DONOR_OPTIMIZER_STEP:" + donorOptimizer.Step);
        Say($"донорский шаг обучения с учителем {donorOptimizer.Step} прочитан и будет продолжен общей подготовкой");

        // ── 7. The panel "before any training" on a separate copy of S0 ───────────────────
        var baseline = BuildModel(Bundle + "/S0.weights.bin", randomSnapshotJson);
        var baselineSignature = CaptureSignature(baseline, lora, topologySha, loraSha, null, null);
        Say("панель на исходном общем старте S0: четыре чтения до любого обучения этого опыта");
        var beforeRows = panel.Select(spec => ReadRow(baseline, tokenizer, spec, plusTokenId, minusTokenId, zeroTokenId)).ToArray();
        foreach (var row in beforeRows) SayRow("S0", row);
        WriteText(Path.Combine(ResultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            what = "панель до любого обучения этого опыта, на независимо восстановленной копии общего старта S0",
            state_signature = baselineSignature.ToJson(),
            correct_count = beforeRows.Count(r => r.GreedyCorrect),
            rows = beforeRows.Select(ReadoutJson).ToArray()
        }, Json));

        // ── 8. The common preparation: one real lesson of supervised training ───────────
        var statesRoot = Path.Combine(ResultRoot, "states").Replace('\\', '/');
        Directory.CreateDirectory(statesRoot);
        var shared = BuildModel(Bundle + "/S0.weights.bin", randomSnapshotJson); // A separate copy of the start for the common preparation.
        var sharedBindings = AdapterBindings(shared); // The named trained arrays of the q/v adapters.
        var sharedTrainable = shared.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        if (sharedTrainable.Length != sharedBindings.Count)
            throw new InvalidOperationException($"P2401_TRAINABLE_NOT_ONLY_ADAPTERS:{sharedTrainable.Length}/{sharedBindings.Count}");
        var sharedOptimizer = new AdamW(
            optimizerBlock.GetProperty("beta1").GetSingle(),
            optimizerBlock.GetProperty("beta2").GetSingle(),
            optimizerBlock.GetProperty("weightDecay").GetSingle(),
            optimizerBlock.GetProperty("eps").GetSingle()); // The optimizer settings of the donor: decay 0.
        if (!sharedOptimizer.TryImportPortableState(sharedBindings, donorOptimizer))
            throw new InvalidOperationException("P2401_OPTIMIZER_IMPORT_REFUSED"); // Without the moments this is not a continuation of the training.
        var sftConfig = new TrainingConfig
        {
            BatchSize = trainingBlock.GetProperty("batchSize").GetInt32(),
            SeqLen = trainingBlock.GetProperty("seqLen").GetInt32(),
            MaxLr = SftLearningRate, // A constant rate: the top and the bottom of the schedule are equal.
            MinLr = SftLearningRate,
            WarmupSteps = SftWarmupSteps,
            TotalSteps = SftTotalSteps,
            GradAccumSteps = trainingBlock.GetProperty("gradAccumSteps").GetInt32(),
            GradClipNorm = trainingBlock.GetProperty("gradClipNorm").GetSingle(), // The clipping of the norm 1: an own setting of supervised training.
            WeightDecay = trainingBlock.GetProperty("weightDecay").GetSingle(),
            CheckpointDir = statesRoot
        };
        var sftTokens = tokenizer.Encode(LessonT0Prompt + LessonT0Answer).ToArray(); // The lesson as a whole: the request and the answer in a row.
        if (sftTokens.Length != LessonT0Prompt.Length + LessonT0Answer.Length)
            throw new InvalidOperationException("P2401_SFT_TOKENS:" + sftTokens.Length);
        var sharedBefore = CaptureSignature(shared, lora, topologySha, loraSha, sharedOptimizer.ExportPortableState(sharedBindings), null);
        var sftLoss = new Trainer(sftConfig).TrainSupervisedNextTokenStep(shared, sharedOptimizer, sftTokens, SftWeight);
        _updatesShared = 1; // One real optimizer step of the common preparation.
        _trainingForwards += 1; // One forward pass inside the step.
        _trainingBackwards += 1; // One backward pass inside the step.
        var sharedOptimizerAfter = sharedOptimizer.ExportPortableState(sharedBindings);
        var sharedAfter = CaptureSignature(shared, lora, topologySha, loraSha, sharedOptimizerAfter, null);
        var sharedWeightsChanged = sharedAfter.TrainableSha != sharedBefore.TrainableSha;
        var s1WeightsPath = Path.Combine(statesRoot, "S1.weights.bin").Replace('\\', '/');
        shared.SaveCheckpoint(s1WeightsPath); // The trained start S1 is saved to the disk.
        var s1RngJson = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(shared.CaptureRandomState(topologySha, loraSha, 0), Json));
        File.WriteAllBytes(Path.Combine(statesRoot, "S1.optimizer.bin"), sharedOptimizerAfter.ToBytes());
        Say($"общая подготовка выполнена: потери {Fmt(sftLoss)}, счётчик шага оптимизатора "
            + $"{donorOptimizer.Step} -> {sharedOptimizerAfter.Step}, веса {(sharedWeightsChanged ? "изменились" : "НЕ изменились")}");

        // The panel after the common preparation: this is the common "before" of both arms.
        var sharedRows = panel.Select(spec => ReadRow(shared, tokenizer, spec, plusTokenId, minusTokenId, zeroTokenId)).ToArray();
        foreach (var row in sharedRows) SayRow("S1", row);
        WriteText(Path.Combine(ResultRoot, "shared-preparation.json"), JsonSerializer.Serialize(new
        {
            what = "общая подготовка: один настоящий урок обучения с учителем на копии S0; её результат S1 — общий старт обоих плеч",
            native_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            lesson = new { id = "T0", prompt = LessonT0Prompt, answer = LessonT0Answer, token_ids = sftTokens },
            learning_rate = SftLearningRate,
            weight = SftWeight,
            grad_clip_norm = sftConfig.GradClipNorm,
            weight_decay = sftConfig.WeightDecay,
            loss = sftLoss,
            updates = _updatesShared,
            optimizer_step_before = donorOptimizer.Step,
            optimizer_step_after = sharedOptimizerAfter.Step,
            state_before = sharedBefore.ToJson(),
            state_after = sharedAfter.ToJson(),
            trainable_weights_changed = sharedWeightsChanged,
            s1_weights_sha256 = Sha(File.ReadAllBytes(s1WeightsPath)),
            panel_after_preparation = new
            {
                correct_count = sharedRows.Count(r => r.GreedyCorrect),
                rows = sharedRows.Select(ReadoutJson).ToArray()
            }
        }, Json));

        // ── 9. Three replay lessons with real receipts of the origin ─────────────
        // The order of the creation time is set by the passport: the candidates come to the ranker
        // already sorted by the descending creation time, and this gives the input
        // [T2, T0, T1]. The time of T0 lies between T2 and T1.
        var now = DateTimeOffset.UtcNow;
        var manifestSpecs = new (string Id, string Prompt, string Answer, DateTimeOffset CreatedAt, string Receipt)[]
        {
            ("T2", sourceRows[1].Prompt, sourceRows[1].Answer, now.AddMinutes(-1), "data.source.jsonl:" + sourceSha),
            ("T0", LessonT0Prompt, LessonT0Answer, now.AddMinutes(-2), "shared-sft-S1:" + Sha(File.ReadAllBytes(s1WeightsPath))),
            ("T1", sourceRows[0].Prompt, sourceRows[0].Answer, now.AddMinutes(-3), "data.source.jsonl:" + sourceSha)
        };
        var manifests = manifestSpecs.Select(spec => BuildManifest(spec.Id, spec.Prompt, spec.Answer, spec.CreatedAt, spec.Receipt)).ToArray();
        if (manifests.Select(m => m.CreatedAtUtc).OrderByDescending(x => x).SequenceEqual(manifests.Select(m => m.CreatedAtUtc)) is false)
            throw new InvalidOperationException("P2401_MANIFEST_TIME_ORDER"); // The input must be by the descending time.
        Say("три урока повтора построены; порядок входа по убыванию времени создания: "
            + string.Join(", ", manifests.Select(m => m.ExampleId)));

        // ── 10. The check of the recipe before the first preference step: whether the pair fits ───
        var currentPreference = new LogicalDpoPreferenceExample(CurrentPrompt, CurrentChosen, CurrentRejected)
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };
        var capacityRows = new List<object>();
        var capacityBreaches = 0;
        foreach (var manifest in manifests)
        {
            var rejectedText = $"Do not generate a capability for sub-phase {manifest.SubPhaseId}."; // The text that the product projection builds.
            var promptLength = tokenizer.Encode(manifest.TrainingText).Count;
            var chosenLength = tokenizer.Encode(manifest.OutputText).Count;
            var rejectedLength = tokenizer.Encode(rejectedText).Count;
            var sequenceLength = promptLength + Math.Max(chosenLength, rejectedLength);
            var fits = sequenceLength <= config.ContextLen;
            if (!fits) capacityBreaches++;
            capacityRows.Add(new
            {
                pair = manifest.ExampleId,
                kind = "урок повтора",
                prompt_tokens = promptLength,
                chosen_tokens = chosenLength,
                rejected_tokens = rejectedLength,
                rejected_text = rejectedText,
                sequence_length = sequenceLength,
                context_len = config.ContextLen,
                fits
            });
        }
        var currentSequence = tokenizer.Encode(CurrentPrompt).Count + Math.Max(tokenizer.Encode(CurrentChosen).Count, tokenizer.Encode(CurrentRejected).Count);
        capacityRows.Insert(0, new
        {
            pair = "E1",
            kind = "текущая пара",
            prompt_tokens = tokenizer.Encode(CurrentPrompt).Count,
            chosen_tokens = tokenizer.Encode(CurrentChosen).Count,
            rejected_tokens = tokenizer.Encode(CurrentRejected).Count,
            rejected_text = CurrentRejected,
            sequence_length = currentSequence,
            context_len = config.ContextLen,
            fits = currentSequence <= config.ContextLen
        });
        WriteText(Path.Combine(ResultRoot, "capacity-preflight.json"), JsonSerializer.Serialize(new
        {
            what = "проверка рецепта до первого шага предпочтения: вмещается ли каждая пара в окно модели",
            where = "11.DPO/Models/DpoExactPairMaterial.cs::Validate — отказ DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED при SequenceLength > ContextLen",
            rejected_text_template = "Do not generate a capability for sub-phase {SubPhaseId}. — строит "
                + "21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs::BuildRejected",
            context_len = config.ContextLen,
            breaches = capacityBreaches,
            rows = capacityRows
        }, Json));
        Say(capacityBreaches == 0
            ? "проверка вместимости: все четыре пары вмещаются в окно модели"
            : $"проверка вместимости: {capacityBreaches} из 3 уроков повтора НЕ вмещаются в окно {config.ContextLen}; "
              + "продуктовый допуск обязан отказать — это наблюдение, а не обход");

        // ── 11. Two arms on independently restored copies of S1 ──────────────────
        var armResults = new List<ArmResult>(2);
        foreach (var arm in new[] { "A", "B" })
        {
            if (Watch.Elapsed.TotalSeconds > RuntimeDeadlineSeconds)
            {
                Say($"ДОСТИГНУТ ПРЕДЕЛ ВРЕМЕНИ: плечо {arm} не выполняется; доза не повышается");
                break;
            }

            armResults.Add(RunArm(arm, manifests, currentPreference, tokenizer, lora, config, panel,
                plusTokenId, minusTokenId, zeroTokenId, sourceSha, topologySha, loraSha,
                () => BuildModel(s1WeightsPath, s1RngJson), sharedOptimizerAfter, statesRoot));
        }

        WriteText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            factor = "короткий путь отборщика уроков повтора «кандидатов не больше запрошенного числа — счёт не считать»",
            arm_a = "нынешний продуктовый отборщик AgentInfrastructure.Logical.ReplayFusionRanker.Rank",
            arm_b = "копия того же отборщика без условия manifests.Count <= topK (src/ReplayFusionRankerNoShortcut.cs)",
            query = QueryText,
            top_k = TopK,
            input_order = manifests.Select(m => m.ExampleId).ToArray(),
            mixer = new
            {
                member = "AgentInfrastructure.Logical.AutonomousLearningReplayMixer.BuildPreferences",
                current_repeat_count = MixerCurrentRepeatCount,
                replay_ratio = AutonomousLearningReplayMixer.ReplayRatio,
                note = "смеситель сам пересортировывает уроки повтора по времени создания по убыванию и затем "
                    + "перемешивает весь список постоянным зерном 42; оба действия не зависят от порядка, "
                    + "который дал отборщик"
            },
            arms = armResults.Select(x => x.Json).ToArray()
        }, Json));

        // ── 12. The comparison of the arms ─────────────────────────────────────────────────────
        var a = armResults.FirstOrDefault(x => x.Arm == "A");
        var b = armResults.FirstOrDefault(x => x.Arm == "B");
        var bothRan = a is not null && b is not null;
        var sameSelectedSet = bothRan && a!.SelectedIds.OrderBy(x => x, StringComparer.Ordinal)
            .SequenceEqual(b!.SelectedIds.OrderBy(x => x, StringComparer.Ordinal));
        var sameSelectedOrder = bothRan && a!.SelectedIds.SequenceEqual(b!.SelectedIds, StringComparer.Ordinal);
        var sameFirstId = bothRan && string.Equals(a!.SelectedIds.FirstOrDefault(), b!.SelectedIds.FirstOrDefault(), StringComparison.Ordinal);
        var samePairSequence = bothRan && string.Equals(a!.PairSequenceSha, b!.PairSequenceSha, StringComparison.Ordinal);
        var sameUpdates = bothRan && a!.Updates == b!.Updates;
        var sameWeights = bothRan && string.Equals(a!.StateAfter.TrainableSha, b!.StateAfter.TrainableSha, StringComparison.Ordinal);
        var sameAnswers = bothRan && string.Equals(a!.AnswerSignature, b!.AnswerSignature, StringComparison.Ordinal);
        WriteText(Path.Combine(ResultRoot, "comparison.json"), JsonSerializer.Serialize(new
        {
            both_arms_ran = bothRan,
            selected_ids_arm_a = a?.SelectedIds,
            selected_ids_arm_b = b?.SelectedIds,
            same_returned_set = sameSelectedSet,
            same_returned_order = sameSelectedOrder,
            same_first_id = sameFirstId,
            consumed_pair_ids_arm_a = a?.ConsumedPairIds,
            consumed_pair_ids_arm_b = b?.ConsumedPairIds,
            same_consumed_pair_sequence = samePairSequence,
            updates_arm_a = a?.Updates,
            updates_arm_b = b?.Updates,
            same_update_count = sameUpdates,
            trainable_weights_sha_arm_a = a?.StateAfter.TrainableSha,
            trainable_weights_sha_arm_b = b?.StateAfter.TrainableSha,
            same_trained_weights = sameWeights,
            final_answers_arm_a = a?.AnswerSignature,
            final_answers_arm_b = b?.AnswerSignature,
            same_final_answers = sameAnswers,
            fused_scores = b?.ScoreTraceJson,
            note = "смена первого отобранного урока сама по себе не является выигрышем качества: "
                + "выигрыш считается только при изменении конечного ответа модели"
        }, Json));

        var afterPanels = armResults.Select(x => new { arm = x.Arm, rows = x.AfterRowsJson }).ToArray();
        WriteText(Path.Combine(ResultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            what = "панели обоих плеч после попытки шага обучения предпочтению",
            shared_before_note = "общий «до» обоих плеч — панель после общей подготовки в shared-preparation.json; "
                + "оба плеча восстанавливают побайтово одинаковый старт S1, это доказано совпадением отпечатков состояния",
            panels = afterPanels
        }, Json));

        // ── 13. The readings and the acceptance document ──────────────────────────────────────
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        process.Refresh();
        var peakWorkingSet = process.PeakWorkingSet64;
        var budget = new
        {
            updates = new
            {
                upper_bound = PlannedUpdatesUpperBound,
                shared_supervised = _updatesShared,
                arm_a_preference = _updatesArmA,
                arm_b_preference = _updatesArmB,
                total = _updatesShared + _updatesArmA + _updatesArmB
            },
            pair_presentations_to_trainer = new { upper_bound = PlannedPairPresentationsUpperBound, actual = _pairPresentations },
            generations = new { upper_bound = PlannedGenerationsUpperBound, actual = _generations },
            scoring_passes = new { upper_bound = PlannedScoringUpperBound, actual = _scoringPasses },
            training_forwards = new { upper_bound = PlannedTrainingForwardUpperBound, actual = _trainingForwards },
            training_backwards = new { upper_bound = PlannedTrainingBackwardUpperBound, actual = _trainingBackwards },
            operations_above_budget = _extraOperations
        };
        var metrics = new
        {
            budget,
            baseline_panel_correct = beforeRows.Count(r => r.GreedyCorrect),
            shared_panel_correct = sharedRows.Count(r => r.GreedyCorrect),
            arm_panel_correct = armResults.ToDictionary(x => x.Arm, x => x.CorrectAfter),
            supervised_learning = new
            {
                updates = _updatesShared,
                loss = sftLoss,
                trainable_weights_changed = sharedWeightsChanged,
                acquired_rows = panel.Select((spec, index) => new
                {
                    id = spec.Id,
                    before = beforeRows[index].GreedyText,
                    after_preparation = sharedRows[index].GreedyText,
                    gold = spec.Gold,
                    before_correct = beforeRows[index].GreedyCorrect,
                    after_correct = sharedRows[index].GreedyCorrect
                }).ToArray()
            },
            capacity_breaches = capacityBreaches,
            comparison = new
            {
                same_returned_set = sameSelectedSet,
                same_returned_order = sameSelectedOrder,
                same_first_id = sameFirstId,
                same_consumed_pair_sequence = samePairSequence,
                same_update_count = sameUpdates,
                same_trained_weights = sameWeights,
                same_final_answers = sameAnswers
            },
            native_members_reached = NativeAccess.ReachedMembers,
            timing = new { elapsed_ms = Watch.Elapsed.TotalMilliseconds, cpu_ms = cpuMs, peak_working_set_bytes = peakWorkingSet }
        };
        WriteText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Json));

        // The training validity: a real training transition requires both an update and an observable
        // acquisition. A match of the arms at zero updates is not a training result.
        var acquiredSomething = panel.Where((_, index) => !beforeRows[index].GreedyCorrect && sharedRows[index].GreedyCorrect).ToArray();
        var realTrainingPerformed = _updatesShared > 0 && _trainingBackwards > 0;
        var preferenceUpdatesHappened = _updatesArmA > 0 && _updatesArmB > 0;
        var executionState = bothRan ? "COMPLETED" : "PARTIAL";
        var learningValidity = !realTrainingPerformed
            ? "INVALID_NO_TRAINING"
            : preferenceUpdatesHappened
                ? "VALID_FOR_NAMED_UNIT"
                : acquiredSomething.Length > 0
                    ? "INVALID_INCOMPLETE_COMPARISON"
                    : "INVALID_ZERO_TO_ZERO";
        var hypothesis = learningValidity == "VALID_FOR_NAMED_UNIT" && bothRan
            ? (samePairSequence && sameUpdates && sameWeights && sameAnswers
                ? "NOT_SUPPORTED_IN_VALID_COMPARISON"
                : "SUPPORTED_FOR_NAMED_METRIC")
            : "OPEN";
        WriteStatus(executionState, learningValidity, hypothesis, null,
            $"отбор уроков: наборы {(sameSelectedSet ? "совпали" : "РАЗОШЛИСЬ")}, порядок {(sameSelectedOrder ? "совпал" : "РАЗОШЁЛСЯ")}, "
            + $"первый урок {(sameFirstId ? "совпал" : "РАЗОШЁЛСЯ")}; последовательность пар у потребителя "
            + $"{(samePairSequence ? "совпала" : "РАЗОШЛАСЬ")}; обновлений предпочтения A={_updatesArmA} B={_updatesArmB}; "
            + $"нарушений вместимости окна {capacityBreaches} из 3",
            metrics);
        Say($"итог: обновлений с учителем {_updatesShared}, предпочтения A={_updatesArmA} B={_updatesArmB}, "
            + $"порождений {_generations}, оценивающих {_scoringPasses}, учебных прямых/обратных {_trainingForwards}/{_trainingBackwards}");
        return bothRan ? 0 : 6;
    }

    /// <summary>One arm: the restoration of S1, the selection of lessons, the mixing, the preparation of pairs and the preference step.</summary>
    private static ArmResult RunArm(
        string arm,
        GeneratedCapabilityCheckpointManifest[] manifests,
        LogicalDpoPreferenceExample currentPreference,
        BpeTokenizer tokenizer,
        LoraConfig lora,
        ModelConfig config,
        PanelSpec[] panel,
        int plusTokenId,
        int minusTokenId,
        int zeroTokenId,
        string sourceSha,
        string topologySha,
        string loraSha,
        Func<LlmModel> buildFromS1,
        AdamWPortableState sharedOptimizerState,
        string statesRoot)
    {
        Say($"плечо {arm}: старт восстанавливается из общего обученного S1");
        var policy = buildFromS1(); // The trained copy.
        var reference = buildFromS1(); // The reference copy.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is never trained.
        var stateBefore = CaptureSignature(policy, lora, topologySha, loraSha, null, null);

        // ── The only difference of the arms: which ranker of lessons is called ─────────────
        var selected = arm == "A"
            ? ReplayFusionRanker.Rank(manifests, QueryText, TopK) // The real product method with the shortcut.
            : ReplayFusionRankerNoShortcut.Rank(manifests, QueryText, TopK); // The copy without the shortcut.
        var selectedIds = selected.Select(m => m.ExampleId).ToArray();
        Say($"плечо {arm}: отборщик вернул {string.Join(", ", selectedIds)}");

        // The opened score is written once, in arm B: these are the very numbers by which
        // arm B sorts, and they also show whether the lessons are distinguishable at all.
        object? scoreTraceJson = null;
        if (arm == "B")
        {
            scoreTraceJson = manifests.Select(manifest =>
            {
                var trace = ReplayFusionRankerNoShortcut.Explain(manifests, QueryText, manifest);
                return new
                {
                    id = manifest.ExampleId,
                    training_text = manifest.TrainingText,
                    manifest_roots = trace.ManifestRoots,
                    query_roots = trace.QueryRoots,
                    lexical = trace.Lexical,
                    vector = trace.Vector,
                    pattern = trace.Pattern,
                    fused = trace.Fused,
                    created_at_utc = manifest.CreatedAtUtc
                };
            }).ToArray();
        }

        // ── The real product replay mixer ───────────────────────────────
        var mixed = AutonomousLearningReplayMixer.BuildPreferences(
            [currentPreference], selected, MixerCurrentRepeatCount);
        var mixedIds = mixed.Select(PairId).ToArray();
        Say($"плечо {arm}: смеситель отдал {mixed.Length} предъявлений в порядке {string.Join(", ", mixed.Select(ShortPairName))}");

        // ── The common bounded seam: the deduplication to exactly four unique pairs ────
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var unique = new List<LogicalDpoPreferenceExample>(ExpectedUniquePairs);
        foreach (var preference in mixed)
            if (seen.Add(PairId(preference))) unique.Add(preference);
        var consumedPairIds = unique.Select(ShortPairName).ToArray();
        var pairSequenceSha = Sha256Text(string.Join("\n", unique.Select(PairId)));
        Say($"плечо {arm}: после дедупликации осталось {unique.Count} уникальных пар: {string.Join(", ", consumedPairIds)}");
        if (unique.Count != ExpectedUniquePairs)
            Say($"ВНИМАНИЕ: ожидалось {ExpectedUniquePairs} уникальных пар, получено {unique.Count}");

        // ── The preparation of the exact material of a pair and an attempt of a real step ────────────
        var updates = 0;
        string? refusalCode = null;
        string? refusalMessage = null;
        string? refusalStage = null;
        object? stepMetrics = null;
        AdamWPortableState? optimizerBefore = null;
        AdamWPortableState? optimizerAfter = null;
        var reachedStep = false;

        try
        {
            var preparedResult = LogicalDpoPreparedBatchMaterializer.Prepare(unique.ToArray(), tokenizer);
            if (!preparedResult.IsSuccess || preparedResult.Value is null)
            {
                refusalStage = "подготовка точного материала пары (LogicalDpoPreparedBatchMaterializer.Prepare)";
                refusalCode = preparedResult.ErrorCode;
                refusalMessage = preparedResult.ErrorMessage;
                Say($"плечо {arm}: подготовка пар отвергнута, код «{refusalCode}»");
            }
            else
            {
                var batches = preparedResult.Value!;
                var capturedAt = DateTimeOffset.UtcNow;
                var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
                var richPairs = unique.Select(preference => new ContinuousLearning.DpoPair(
                    preference.Prompt, preference.Chosen, preference.Rejected, "code-documentation", capturedAt)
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
                    ?? throw new InvalidOperationException("P2401_RECIPIENT_NULL");
                var recipientBindings = (IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType, "Bindings").GetValue(recipient)!;
                var profileType = NativeAccess.Type(dpoAssembly, "DPO.DpoExecutionProfile");
                var profile = (DpoExecutionProfile)(NativeAccess.Invoke(NativeAccess.Method(profileType, "Capture", 2, isStatic: true), null, batches[0].Batch, recipientBindings)
                    ?? throw new InvalidOperationException("P2401_PROFILE_NULL"));

                var salt = RandomNumberGenerator.GetBytes(32); // An own new salt of this arm.
                var legalCreate = LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, salt);
                if (!legalCreate.IsSuccess || legalCreate.Value is null)
                    throw new InvalidOperationException("P2401_LEGAL_AUTHORITY_REFUSED:" + legalCreate.ErrorCode);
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
                }) ?? throw new InvalidOperationException("P2401_SERVER_AUTHORITY_NULL");

                var leaseResult = ((IServerOwnedDpoTrainingLeaseBroker)authority)
                    .AcquireCodeDocumentationTrainingLease(content, $"P24-PRIMARY-01.arm-{arm}");
                if (!leaseResult.IsSuccess || leaseResult.Value is null)
                    throw new InvalidOperationException("P2401_LEASE_REFUSED:" + leaseResult.ErrorCode + ":" + leaseResult.ErrorMessage);
                using var lease = leaseResult.Value;
                var mutationResult = lease.IssueDpoTrainerMutationAdmissionCapability();
                if (!mutationResult.IsSuccess || mutationResult.Value is null)
                    throw new InvalidOperationException("P2401_MUTATION_CAPABILITY_REFUSED:" + mutationResult.ErrorCode);

                var checkpointRoot = Path.Combine(statesRoot, "dpo-" + arm).Replace('\\', '/');
                var trainer = (DpoTrainer)(NativeAccess.Invoke(
                    NativeAccess.Method(typeof(DpoTrainer), "CreateForProjectLora", 11, isStatic: true), null,
                    policy, reference, checkpointRoot, mutationResult.Value, recipient, profile, null, null,
                    (Func<int, LlmModelRandomStateSnapshot>)(step => policy.CaptureRandomState(topologySha, loraSha, step)),
                    (Action<LlmModelRandomStateSnapshot>)(state => policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(topologySha, loraSha))),
                    2) ?? throw new InvalidOperationException("P2401_TRAINER_NULL"));
                optimizerBefore = trainer.ExportOptimizerState();
                var settings = trainer.OptimizerSettings;
                if (Math.Abs(settings.LearningRate - 1e-5f) > 1e-12f || Math.Abs(settings.WeightDecay - 0.01f) > 1e-9f
                    || Math.Abs(settings.Beta1 - 0.9f) > 1e-9f || Math.Abs(settings.Beta2 - 0.95f) > 1e-9f)
                    throw new InvalidOperationException("P2401_DPO_OPTIMIZER_SETTINGS_DIFFER_FROM_CARD");

                try
                {
                    var timing = new DpoStepVectorTiming();
                    var stepResult = trainer.StepVector(batches, 1, timing); // THE REAL product step over vectors.
                    reachedStep = true;
                    updates = 1;
                    _pairPresentations += batches.Count;
                    var snapshot = timing.Snapshot();
                    _trainingForwards += (int)(snapshot.ReferenceForward.CompletedCalls + snapshot.PolicyForward.CompletedCalls);
                    _trainingBackwards += (int)snapshot.Backward.CompletedCalls;
                    optimizerAfter = trainer.ExportOptimizerState();
                    stepMetrics = new
                    {
                        loss = stepResult.Loss,
                        reward_margin = stepResult.RewardMargin,
                        accuracy = stepResult.Accuracy,
                        chosen_reward = stepResult.ChosenReward,
                        rejected_reward = stepResult.RejectedReward,
                        reference_forward_calls = snapshot.ReferenceForward.CompletedCalls,
                        policy_forward_calls = snapshot.PolicyForward.CompletedCalls,
                        backward_calls = snapshot.Backward.CompletedCalls
                    };
                    Say($"плечо {arm}: шаг предпочтения выполнен, потери {Fmt(stepResult.Loss)}, запас {Fmt(stepResult.RewardMargin)}");
                }
                catch (DpoMutationAdmissionException admission) // A refusal of the product admission of a pair is recorded as it is.
                {
                    refusalStage = "допуск точного материала пары внутри DPO.DpoTrainer.StepVector";
                    refusalCode = admission.ErrorCode;
                    refusalMessage = admission.Message;
                    optimizerAfter = trainer.ExportOptimizerState(); // The moments are taken at a refusal too.
                    Say($"плечо {arm}: шаг предпочтения отвергнут продуктовым допуском, код «{refusalCode}»: {refusalMessage}");
                }

                live = false; // The lifetime of the legal admission is closed.
            }
        }
        catch (Exception error) // Any other refusal of the arm is recorded exactly and is not masked by zeros.
        {
            refusalStage ??= "цепочка допуска к обучению предпочтению";
            refusalCode ??= error.GetType().Name;
            refusalMessage ??= error.Message;
            Say($"плечо {arm}: ОТКАЗ — {error.GetType().Name}: {error.Message}");
        }

        var stateAfter = CaptureSignature(policy, lora, topologySha, loraSha, optimizerAfter, optimizerBefore);
        var weightsChanged = stateAfter.TrainableSha != stateBefore.TrainableSha;

        // The panel is always taken: even at a refusal its values are the actual answers
        // of the state with which the arm was left, and they go into the report as they are.
        var afterRows = panel.Select(spec => ReadRow(policy, tokenizer, spec, plusTokenId, minusTokenId, zeroTokenId)).ToArray();
        foreach (var row in afterRows) SayRow("после " + arm, row);

        if (arm == "A") _updatesArmA = updates; else _updatesArmB = updates;

        var json = new
        {
            arm,
            ranker = arm == "A"
                ? "AgentInfrastructure.Logical.ReplayFusionRanker.Rank (продуктовый, с коротким путём)"
                : "P2401Experiment.ReplayFusionRankerNoShortcut.Rank (копия, короткий путь убран)",
            shortcut_applies = manifests.Length <= TopK,
            selected_ids = selectedIds,
            fused_scores = scoreTraceJson,
            mixer_output_count = mixed.Length,
            mixer_output_pairs = mixed.Select(ShortPairName).ToArray(),
            unique_pair_count = unique.Count,
            consumed_pair_ids = consumedPairIds,
            consumed_pair_sequence_sha256 = pairSequenceSha,
            consumed_pairs = unique.Select(p => new { prompt = p.Prompt, chosen = p.Chosen, rejected = p.Rejected }).ToArray(),
            reached_optimizer_step = reachedStep,
            updates,
            step_metrics = stepMetrics,
            refusal = refusalCode is null ? null : new { stage = refusalStage, code = refusalCode, message = refusalMessage },
            state_before = stateBefore.ToJson(),
            state_after = stateAfter.ToJson(),
            trainable_weights_changed = weightsChanged,
            panel_after = afterRows.Select(ReadoutJson).ToArray()
        };
        return new ArmResult(arm, json, selectedIds, consumedPairIds, pairSequenceSha, updates, stateAfter,
            string.Join("|", afterRows.Select(r => r.GreedyText)), afterRows.Count(r => r.GreedyCorrect),
            afterRows.Select(ReadoutJson).ToArray(), scoreTraceJson);
    }

    /// <summary>Builds one replay lesson with a real receipt of the origin and a checked seal.</summary>
    private static GeneratedCapabilityCheckpointManifest BuildManifest(
        string exampleId, string trainingText, string outputText, DateTimeOffset createdAt, string receipt)
    {
        // A real binding of the source: the fingerprint of the file or the state from where the lesson came.
        var sourceBinding = Sha256Text(receipt);
        // A real seal of the replay group: the fingerprint of the pair "which lesson" and "where the lesson is from".
        var sealGroup = Sha256Text(exampleId + "|" + receipt);
        var manifest = new GeneratedCapabilityCheckpointManifest(
            "p2401-replay-" + exampleId.ToLowerInvariant(),
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            "CODE_Q",
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityVersion,
            LogicalUnitTrustState.Probationary.ToString(),
            $"{DefaultLogicalCapabilityTrainer.GeneratedCapabilityFlowIdPrefix}-24.1",
            $"{DefaultLogicalCapabilityTrainer.GeneratedCapabilityScenarioIdPrefix}-24.1",
            "24",
            "24.1",
            "code-documentation",
            trainingText,
            outputText,
            exampleId,
            ["IMPLEMENT"],
            ["software-development"],
            "S0.weights.bin",
            "tokenizer.json",
            256,
            64,
            64,
            1,
            4,
            2,
            176,
            4,
            8,
            0,
            ["q_proj", "v_proj"],
            createdAt,
            "p2401-replay-family");
        var payload = LogicalCapabilityTrainingPreferenceProjector.ProjectReplayPayload(
            [sourceBinding],
            sealGroup,
            manifest.DomainTag,
            manifest.SubPhaseId,
            manifest.ExampleId,
            manifest.TrainingText,
            manifest.OutputText,
            manifest.PredicateIds,
            manifest.DomainTags);
        if (!payload.IsSuccess || payload.Value is null)
            throw new InvalidOperationException("P2401_REPLAY_PROJECTION_REFUSED:" + exampleId + ":" + payload.ErrorCode);
        var descriptor = payload.Value.Descriptor;
        return manifest with
        {
            ReplayAttestation = new LogicalCapabilityTrainingReplayAttestation(
                descriptor.SchemaVersion,
                descriptor.OriginalSourceKind,
                descriptor.ReplaySealGroupSha256,
                descriptor.SourceBindings.Snapshot(),
                descriptor.ReplayPayloadSha256,
                descriptor.DpoPreferenceSha256,
                "sha256:" + Sha256Text("p2401-authority-key|" + exampleId),
                Sha256Text("p2401-mac|" + exampleId + "|" + descriptor.ReplayPayloadSha256))
        };
    }

    /// <summary>The immutable identifier of a pair: the deduplication is performed by it identically in both arms.</summary>
    private static string PairId(LogicalDpoPreferenceExample preference)
        => Sha256Text(preference.Prompt + "\u0000" + preference.Chosen + "\u0000" + preference.Rejected);

    /// <summary>The short human name of a pair for the journal and the report.</summary>
    private static string ShortPairName(LogicalDpoPreferenceExample preference)
        => preference.Prompt + " -> «" + preference.Chosen + "»";

    /// <summary>One reading of the panel: the greedy answer and the log probabilities by one pass.</summary>
    private static Readout ReadRow(LlmModel model, BpeTokenizer tokenizer, PanelSpec spec,
        int plusTokenId, int minusTokenId, int zeroTokenId)
    {
        var generator = new TextGenerator(model, tokenizer); // An own product generator on the current state.
        var produced = generator.GenerateWithFirstDecision(
            spec.Prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
            ReadoutSeed, null, CancellationToken.None); // The end marker is explicitly absent.
        _generations++; // One one-token generation.
        _scoringPasses++; // The log probabilities are taken from the same prefill pass.
        var logits = produced.Decision.Logits.ToArray();
        var logSoftmax = LogSoftmax(logits);
        var goldTokenId = spec.Gold == "+" ? plusTokenId : spec.Gold == "-" ? minusTokenId : zeroTokenId;
        var others = new[] { plusTokenId, minusTokenId, zeroTokenId }.Where(id => id != goldTokenId).ToArray();
        return new Readout(spec.Id, spec.Prompt, spec.Gold, spec.Kind,
            produced.Decision.PromptTokenIds.ToArray(), produced.Decision.SelectedTokenId,
            produced.Receipt.Text, produced.Receipt.Text == spec.Gold,
            logSoftmax[plusTokenId], logSoftmax[minusTokenId], logSoftmax[zeroTokenId],
            logSoftmax[goldTokenId], others.Max(id => logSoftmax[id]),
            produced.Receipt.StopReason, produced.Receipt.GeneratedTokenCount,
            produced.PrefillForwardCalls + produced.DecodeForwardCalls);
    }

    /// <summary>The optimizer state bindings only by the q/v adapters actually attached.</summary>
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var allowed = AdapterParameterSet(model);
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();
        if (bindings.Length == 0) throw new InvalidOperationException("P2401_ADAPTER_BINDINGS_EMPTY");
        return bindings;
    }

    /// <summary>All parameters of the q/v adapters of this copy of the model in a fixed order.</summary>
    private static Parameter[] AdapterParameters(LlmModel model)
    {
        var allowed = AdapterParameterSet(model);
        return model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => entry.Parameter)
            .ToArray();
    }

    /// <summary>The set of the parameters of the attached adapters by reference identity.</summary>
    private static HashSet<object> AdapterParameterSet(LlmModel model)
    {
        var adapters = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => (LoraLinear)model.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        return adapters.SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
    }

    /// <summary>A byte-for-byte snapshot of the state: the weights, the adapters, the generator and the moments of the optimizer.</summary>
    private static StateSignature CaptureSignature(LlmModel model, LoraConfig lora, string topologySha, string loraSha,
        AdamWPortableState? optimizer, AdamWPortableState? optimizerBefore)
        => new(
            ParametersHash(model.Parameters().Where(p => p.Value.RequiresGrad)),
            ParametersHash(model.Parameters().Where(p => !p.Value.RequiresGrad)),
            ParametersHash(AdapterParameters(model)),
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
        log_probability_zero = row.LogZero,
        log_probability_gold = row.LogGold,
        log_probability_best_other = row.LogOther,
        gold_preferred = row.LogGold > row.LogOther,
        stop_reason = row.StopReason,
        generated_token_count = row.GeneratedTokenCount,
        forward_calls = row.ForwardCalls
    };

    /// <summary>The acceptance document of the attempt: it always reflects the actual outcome.</summary>
    private static void WriteStatus(string state, string validity, string hypothesis, string? code, string? detail, object? metrics)
        => WriteText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P24-PRIMARY-01",
            subcase = "P24.1",
            profile = "D01",
            host = HostRoot,
            execution_status = state,
            learning_validity = validity,
            hypothesis_status = hypothesis,
            hypothesis_text = "короткий путь отборщика уроков повтора «кандидатов не больше запрошенного числа» "
                + "меняет то, какие уроки и в каком порядке доходят до настоящего шага обучения предпочтению",
            real_training_performed = _updatesShared + _updatesArmA + _updatesArmB > 0 && _trainingBackwards > 0,
            real_training_note = "общая подготовка — настоящий шаг 04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep "
                + "на копии общего старта S0 с импортированными моментами донора; плечи выполняют настоящую цепочку "
                + "допуска и настоящий DPO.DpoTrainer.StepVector",
            product_checks_disabled_or_bypassed = false,
            error_code = code,
            detail,
            actual_counts = new
            {
                updates_shared_supervised = _updatesShared,
                updates_arm_a_preference = _updatesArmA,
                updates_arm_b_preference = _updatesArmB,
                pair_presentations_to_trainer = _pairPresentations,
                generations = _generations,
                scoring_passes = _scoringPasses,
                training_forwards = _trainingForwards,
                training_backwards = _trainingBackwards,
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

    /// <summary>A line of the journal about one reading of the panel.</summary>
    private static void SayRow(string stage, Readout row)
        => Say($"{stage}: {row.Id} ответ «{row.GreedyText}», эталон «{row.Gold}», совпало {(row.GreedyCorrect ? "да" : "нет")}, "
            + $"логарифмическая вероятность эталона {Fmt(row.LogGold)}, лучшего соперника {Fmt(row.LogOther)}");

    /// <summary>A number in an invariant machine form for the journal.</summary>
    private static string Fmt(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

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
            throw new InvalidOperationException("P2401_PROMPT_SHAPE:" + prompt);
        var body = prompt[head.Length..^tail.Length];
        var separator = body.IndexOf('-');
        if (separator <= 0) throw new InvalidOperationException("P2401_PROMPT_NO_MINUS:" + body);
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

    /// <summary>The description of one row of the readout panel.</summary>
    private sealed record PanelSpec(string Id, string Prompt, string Gold, string Kind);

    /// <summary>One reading of the panel: what was asked, what was received and how confidently.</summary>
    private sealed record Readout(string Id, string Prompt, string Gold, string Kind,
        int[] PromptTokenIds, int GreedyTokenId, string GreedyText, bool GreedyCorrect,
        double LogPlus, double LogMinus, double LogZero, double LogGold, double LogOther,
        string StopReason, int GeneratedTokenCount, int ForwardCalls);

    /// <summary>The outcome of one arm for the comparison and the readings.</summary>
    private sealed record ArmResult(string Arm, object Json, string[] SelectedIds, string[] ConsumedPairIds,
        string PairSequenceSha, int Updates, StateSignature StateAfter, string AnswerSignature, int CorrectAfter,
        object[] AfterRowsJson, object? ScoreTraceJson);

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
