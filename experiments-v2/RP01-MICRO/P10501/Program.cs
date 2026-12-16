// Experiment P105-PRIMARY-01, subcase P105.1: whether the reference model stays
// truly independent after one update of the trainable model.
//
// The training topic (domain): the C# programming language. The task: the sign of an integer
// difference. The mechanism: preference training (DPO) on top of the low-rank
// q/v adapters. The recipient of the training: the trainable model (policy) of the arm.
//
// ONE FACTOR, who creates the reference model:
//   Arm A: the native life cycle in force of loading a checkpoint
//            (14.ContinuousLearning/Training/SimulationEnRuContinuation.cs::ImportFullCheckpoint),
//            called for the reference model in the same way as the product calls it
//            for the trainable one: the same file, a separate model object.
//   Arm B: a deep immutable copy of the same original bytes, created
//            by the experiment's host copy by copy, buffer by buffer.
// Everything else is the same between the arms: the initial state, the adapters,
// the optimizer memory, the random states, the training pairs, the panel, the evaluator.
//
// IF ARM A IS ALREADY INDEPENDENT, the equality of A and B is an expected confirmation
// of the boundary of the mechanism in force, neither a new finding nor a gain. This is
// exactly how it is recorded.
//
// WHAT EXACTLY IS MEASURED SEPARATELY (a requirement of the dated acceptance blocks):
//   1) the bound input bytes (the path + the fingerprint of the file);
//   2) the actually loaded immutable arrays (the identity of the array of each
//      named parameter and not the immobility of the wrapper object);
//   3) the identity of the reference model that the product itself considers the key
//      (DpoProjectLoraRecipient.ReferenceIdentity);
//   4) the buffers of the trainable model.
// The fingerprint and the identity of the reference model are checked SEPARATELY from the value of the loss.
//
// WHAT THE EXPERIMENT DOES NOT CLAIM: a change of a parameter's coordinate does not prove a nonzero
// gradient of the data: AdamW with a decay of 0.01 moves the coordinate by itself. The two target
// answers of preference training do not exclude a gradient of the other outcomes through
// softmax, so the hypothesis "absolute anchor" is not passed off
// as an established cause.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using P10501Host;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

const string Root = "C:/Projects/llm_mvp_core";
const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P10501";
const string ResultRoot = HostRoot + "/results/attempt-0001";
const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

// The identities of the inputs declared by the card. The experiment checks them and does not trust them.
const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
const string OptimizerSha256 = "539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0";
const string RngSha256 = "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc";
const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a";
const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514";

const string DropoutStream = "rms-row-reduce-probe-v1";
const ulong LoraSeed = 62002;
const int BaseOptimizerStep = 400;      // the step of the optimizer memory in the saved start
const int UpdateStep = 401;             // the step that the only update of the arm produces
const float DpoLearningRate = 1e-5f;

// The finite budget of the card. Exceeding it is a refusal and not a quiet continuation.
const int BudgetUpdatesTotal = 2;
const int BudgetGenerationsTotal = 16;
const int BudgetScoringForwardsTotal = 16;
const int BudgetTrainingForwardTotal = 16;
const int BudgetBackwardTotal = 8;
const int BudgetAdmissionRefusalAttempts = 1;

var totalWatch = Stopwatch.StartNew();
var process = Process.GetCurrentProcess();
Directory.CreateDirectory(ResultRoot);

var json = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

// ── The counters of the actual actions ───────────────────────────────────────
var generations = 0;
var scoringForwards = 0;
var updatesIssued = 0;
var updatesCompleted = 0;
var admissionRefusalAttempts = 0;
var referenceForwardTotal = 0L;   // actual forward passes of the reference model inside the updates
var policyForwardTotal = 0L;      // actual forward passes of the trainable model inside the updates
var backwardTotal = 0L;           // actual backward passes inside the updates
var extraObservations = new List<object>();
var stages = new List<object>();
string stageCurrent = "PRE_MODEL";

void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
static string ShaFile(string path) => Sha(File.ReadAllBytes(path));

void Stage(string name, string note)
{
    stageCurrent = name;
    stages.Add(new
    {
        stage = name,
        note,
        utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
        pid = Environment.ProcessId,
        updates_issued = updatesIssued,
        updates_completed = updatesCompleted,
        generations,
        scoring_forwards = scoringForwards
    });
    File.WriteAllText(Path.Combine(ResultRoot, "stages.json"), JsonSerializer.Serialize(stages, json));
    Say($"стадия: {name} — {note}");
}

void WriteStatus(string state, string? code, string? detail)
{
    process.Refresh();
    File.WriteAllText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
    {
        experiment = "P105-PRIMARY-01",
        subcase = "P105.1",
        host = HostRoot,
        execution_status = state,
        stage_reached = stageCurrent,
        error_code = code,
        detail,
        updates_issued = updatesIssued,
        updates_completed = updatesCompleted,
        generations,
        scoring_forwards = scoringForwards,
        admission_refusal_attempts = admissionRefusalAttempts,
        wall_seconds = totalWatch.Elapsed.TotalSeconds,
        cpu_seconds = process.TotalProcessorTime.TotalSeconds,
        peak_working_set_bytes = process.PeakWorkingSet64,
        finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
    }, json));
}

try
{
    Stage("PRE_MODEL", "начало: ни одного вызова модели и оптимизатора ещё не было");

    // ── 1. The identities of the inputs: we check the actual bytes ───────────────
    var inputs = new (string Name, string Path, string? Expected)[]
    {
        ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256),
        ("S0.optimizer.bin", Bundle + "/S0.optimizer.bin", OptimizerSha256),
        ("S0.rng.json", Bundle + "/S0.rng.json", RngSha256),
        ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256),
        ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256),
        ("bundle.json", Bundle + "/bundle.json", null),
        ("generation.json", Bundle + "/generation.json", null),
        ("data.material.json", Bundle + "/data.material.json", null),
        ("authority.json", Bundle + "/authority.json", null)
    };
    var inputManifest = new List<object>();
    foreach (var (name, path, expected) in inputs)
    {
        if (!File.Exists(path)) throw new InvalidOperationException($"P10501_INPUT_MISSING:{name}");
        var actual = ShaFile(path);
        inputManifest.Add(new
        {
            name,
            path,
            expected_sha256 = expected,
            actual_sha256 = actual,
            bytes = new FileInfo(path).Length,
            matches = expected is null ? (bool?)null : actual == expected
        });
        if (expected is not null && actual != expected)
            throw new InvalidOperationException($"P10501_INCOMPATIBLE_INPUT:{name}");
    }
    Say("входы совпали с объявленными отпечатками");

    // ── 2. The training rows from the donor's bytes, the exam from the card ──────
    var trainRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
        .Where(line => !string.IsNullOrWhiteSpace(line))
        .Select(line => JsonDocument.Parse(line).RootElement)
        .Select(element => (
            Id: element.GetProperty("id").GetString()!,
            Prompt: element.GetProperty("prompt").GetString()!,
            Answer: element.GetProperty("answer").GetString()!))
        .ToArray();
    if (trainRows.Length != 2) throw new InvalidOperationException($"P10501_TRAIN_SIZE:{trainRows.Length}");

    // The rejected answers are assigned by the card: the opposite sign.
    var rejectedFor = new Dictionary<string, string>(StringComparer.Ordinal) { ["T1"] = "-", ["T2"] = "+" };

    // The exam: the literal sign of an ordinary integer difference, independently of the model.
    var exam = new (string Id, string Prompt, string Answer)[]
    {
        ("E1", "C# result sign: 8-3 =", "+"),
        ("E2", "C# result sign: 3-8 =", "-")
    };

    // The independent reference: the sign is computed by the arithmetic of the language and not by the model.
    static string GoldSignOf(string prompt)
    {
        var tail = prompt["C# result sign: ".Length..].Replace(" =", string.Empty);
        var parts = tail.Split('-', 2);
        var difference = int.Parse(parts[0], CultureInfo.InvariantCulture)
                       - int.Parse(parts[1], CultureInfo.InvariantCulture);
        return difference >= 0 ? "+" : "-";
    }
    foreach (var row in trainRows)
        if (GoldSignOf(row.Prompt) != row.Answer)
            throw new InvalidOperationException($"P10501_GOLD_DISAGREES_WITH_DONOR:{row.Id}");
    foreach (var row in exam)
        if (GoldSignOf(row.Prompt) != row.Answer)
            throw new InvalidOperationException($"P10501_GOLD_DISAGREES_WITH_CARD:{row.Id}");
    Say("независимый эталон знака согласован с учебными строками и экзаменом");

    // The panel: T1,T2 are the retention (not a held-out sample); E1,E2 are the exam.
    var panel = trainRows.Select(row => (row.Id, row.Prompt, Gold: row.Answer, Retention: true))
        .Concat(exam.Select(row => (row.Id, row.Prompt, Gold: row.Answer, Retention: false)))
        .ToArray();

    // ── 3. The vocabulary: the byte codec is expressed through the regular loader ─
    using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
    {
        var codec = declaration.RootElement.GetProperty("codec").GetString();
        if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
            throw new InvalidOperationException($"P10501_UNEXPECTED_CODEC:{codec}");
        // The end marker must be absent: we read this from the set and do not assume it.
        if (declaration.RootElement.GetProperty("eos").ValueKind != JsonValueKind.Null)
            throw new InvalidOperationException("P10501_EOS_NOT_NULL");
    }
    var byteVocabulary = new Dictionary<int, string>(256);
    for (var b = 0; b < 256; b++) byteVocabulary[b] = Convert.ToBase64String([(byte)b]);
    var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json");
    File.WriteAllText(adapterPath, JsonSerializer.Serialize(new
    {
        Merges = Array.Empty<object>(),
        Vocab = byteVocabulary
    }, json));
    var tokenizer = BpeTokenizer.Load(adapterPath);
    if (tokenizer.VocabSize != 256) throw new InvalidOperationException($"P10501_TOKENIZER_VOCAB:{tokenizer.VocabSize}");
    foreach (var probe in new[] { "C# result sign: 9-4 =", "+", "-" })
    {
        var expectedIds = System.Text.Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
        if (!tokenizer.Encode(probe).SequenceEqual(expectedIds))
            throw new InvalidOperationException($"P10501_TOKENIZER_NOT_BYTE_IDENTITY:{probe}");
    }
    Say("переходник словаря проверен на самом материале: идентификаторы равны байтам UTF-8");

    // ── 4. The configuration of the model and the adapters from the saved set ────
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
    var loraBlock = generationDocument.RootElement.GetProperty("lora");
    var lora = new LoraConfig
    {
        Rank = loraBlock.GetProperty("rank").GetInt32(),
        Alpha = loraBlock.GetProperty("alpha").GetSingle(),
        Dropout = loraBlock.GetProperty("dropout").GetSingle(),
        TargetModules = loraBlock.GetProperty("targets").EnumerateArray().Select(x => x.GetString()!).ToArray()
    };
    Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}, "
      + $"переходники ранг {lora.Rank} масштаб {lora.Alpha}/{lora.Rank}, цели {string.Join(",", lora.TargetModules)}");

    // ── 5. The preliminary check of the checkpoint format by the native verifier ─
    // This is a check of the artifact and not a call of the model: the model is not built here.
    object checkpointArtifactCheck;
    using (var stream = File.OpenRead(Bundle + "/S0.weights.bin"))
    {
        var verdict = LlmModel.ValidateFullCheckpointArtifact(
            stream, config, new FullCheckpointLoraTopology(lora.Rank, lora.TargetModules),
            stream.Length, CancellationToken.None);
        checkpointArtifactCheck = new
        {
            api = "03.TransformerModel/LlmModel.cs::ValidateFullCheckpointArtifact(declared topology)",
            is_success = verdict.IsSuccess,
            error_code = verdict.ErrorCode,
            error_message = verdict.ErrorMessage
        };
        if (!verdict.IsSuccess)
            throw new InvalidOperationException($"P10501_CHECKPOINT_ARTIFACT_REFUSED:{verdict.ErrorCode}");
    }
    Say("родной проверяющий артефакта принял сохранённые веса с объявленной топологией");

    // ── 6. The saved optimizer memory and the random state ───────────────────────
    var s0Optimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"))
        ?? throw new InvalidOperationException("P10501_OPTIMIZER_STATE_UNREADABLE");
    if (s0Optimizer.Step != BaseOptimizerStep)
        throw new InvalidOperationException($"P10501_OPTIMIZER_STEP:{s0Optimizer.Step}");
    var s0Rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
        File.ReadAllBytes(Bundle + "/S0.rng.json"),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new InvalidOperationException("P10501_RNG_STATE_UNREADABLE");
    Say($"память оптимизатора прочитана: шаг {s0Optimizer.Step}, записей {s0Optimizer.Entries.Count}; "
      + $"случайное состояние: записей {s0Rng.Entries.Count}, шаг {s0Rng.RandomStateStep}");

    // ── 7. The training pairs by the regular materialiser (there are no model calls) ──
    var preferences = trainRows.Select(row => new LogicalDpoPreferenceExample(
        row.Prompt, row.Answer, rejectedFor[row.Id])
    {
        ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
        RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
    }).ToArray();
    var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
    if (!prepared.IsSuccess || prepared.Value is null)
        throw new InvalidOperationException($"P10501_DPO_PREPARE_REFUSED:{prepared.ErrorCode}");
    var batches = prepared.Value;
    Say($"пары предпочтения подготовлены: партий {batches.Count} на одно обновление");

    // ── 8. The assembly of the arm ───────────────────────────────────────────────
    (LlmModel Model, IReadOnlyList<LoraLinear> Adapters) NewModel()
    {
        var model = new LlmModel(config);
        var adapters = LoraApplicator.ApplySeeded(model, lora, LoraSeed, DropoutStream);
        return (model, adapters);
    }

    SimulationDpoModelContext Context(LlmModel policy, LlmModel reference) => new(
        policy,
        reference,
        tokenizer,
        lora,
        new LoraPairRandomSeedAuthority(LoraSeed, DropoutStream, DropoutStream),
        Bundle + "/S0.weights.bin",
        WeightsSha256,
        _ => NewModel().Model);

    void NativeImport(SimulationDpoModelContext context, LlmModel model) => P10501Native.ImportFullCheckpoint(
        context, model, Bundle + "/S0.weights.bin", WeightsSha256, CancellationToken.None);

    void Freeze(LlmModel model)
    {
        foreach (var parameter in model.Parameters()) parameter.Value.RequiresGrad = false;
    }

    object RestoreRng(LlmModel model, string owner)
    {
        try
        {
            model.RestoreRandomState(s0Rng, new LlmModelRandomStateIdentity(
                s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256));
            return new { owner, restored = true, blocker = (string?)null };
        }
        catch (Exception failure)
        {
            // The deviation is recorded exactly; silently skipping the restoration is forbidden.
            return new { owner, restored = false, blocker = (string?)(failure.GetType().Name + ": " + failure.Message) };
        }
    }

    // ── 9. The sensitivity control: an unfit alias (one attempt) ─────────────────
    // The card requires: the trainable and the reference model share one mutable adapter
    // object, the protection must refuse BEFORE the parameters, the optimizer
    // memory, the step and the random state change; read before the restoration.
    Say("контроль псевдонима: одна попытка допуска негодного получателя");
    var (controlModel, controlAdapters) = NewModel();
    P10501Policy.Prepare(controlModel, controlAdapters, lora);
    var controlBefore = P10501Readout.Fingerprint(controlModel);
    var controlRngBefore = controlModel.CaptureRandomState(
        s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256, BaseOptimizerStep);

    // The maximal form of the named condition that CAN BE BUILT by the native path:
    // the trainable and the reference are one and the same model object, that is, all
    // their mutable adapter objects are shared.
    admissionRefusalAttempts++;
    var aliasOutcome = P10501Admission.TryCapture(controlModel, controlModel, controlAdapters, lora, out _);

    // We read the state BEFORE any restoration, so that a restoration does not hide a change.
    var controlAfter = P10501Readout.Fingerprint(controlModel);
    var controlRngAfter = controlModel.CaptureRandomState(
        s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256, BaseOptimizerStep);
    var controlChanged = P10501Readout.ChangedKeys(controlBefore, controlAfter);
    var controlSharedArrays = P10501Readout.SharedMutableArrays(controlModel, controlModel);

    var aliasControl = new
    {
        requested_condition = "обучаемая и справочная модели делят один изменяемый объект переходника",
        built_condition = "обучаемая и справочная — один и тот же объект модели: общие все переходники и все их буферы",
        guard = "11.DPO/DpoTrainer.cs::DpoProjectLoraRecipient.Capture -> RequireValid",
        admission_attempts = admissionRefusalAttempts,
        refused = !aliasOutcome.Accepted,
        error_code = aliasOutcome.ErrorCode,
        error_message = aliasOutcome.ErrorMessage,
        refusal_before_any_mutation = new
        {
            parameters_changed_count = controlChanged.Count,
            parameters_changed = controlChanged,
            shared_mutable_arrays_count = controlSharedArrays.Count,
            optimizer_moments = "не применяется: тренер и оптимизатор при отказе допуска не создавались",
            optimizer_step = "не применяется: тренер при отказе допуска не создавался",
            rng_unchanged = JsonSerializer.Serialize(controlRngBefore) == JsonSerializer.Serialize(controlRngAfter),
            rng_before = controlRngBefore,
            rng_after = controlRngAfter,
            read_before_restore = true
        },
        own_read_only_evaluation_of_violated_conditions = new[]
        {
            "ReferenceEquals(policy, reference) = true",
            $"именованных параметров, делящих один изменяемый массив: {controlSharedArrays.Count} из {controlBefore.Count}",
            $"параметров справочной стороны с требованием градиента: {controlAfter.Count(x => x.RequiresGrad)}"
        },
        note = "продукт отдаёт один код отказа на все условия защиты, поэтому конкретное "
             + "сработавшее условие назвать по исключению нельзя; перечислены условия, "
             + "нарушение которых опыт проверил сам, только чтением"
    };
    if (aliasOutcome.Accepted)
        throw new InvalidOperationException("P10501_ALIAS_CONTROL_NOT_REFUSED");
    if (controlChanged.Count != 0)
        throw new InvalidOperationException("P10501_ALIAS_CONTROL_MUTATED_STATE");
    Say($"защита отказала: {aliasOutcome.ErrorCode}; параметров изменено 0, памяти оптимизатора и шага не возникало");

    // Beyond the budget, without calls of the model and the optimizer: why the literal
    // condition of the card, "one adapter object for two DIFFERENT models", is not
    // built by the native path at all.
    try
    {
        var (secondModel, _) = NewModel();
        var firstAdapter = controlAdapters[0];
        secondModel.ExecuteAdapterMutation(lease =>
        {
            lease.PopulateAdapterPair(0, lora.TargetModules[0], firstAdapter);
            return 0;
        });
        extraObservations.Add(new
        {
            observation = "shared_adapter_across_two_models",
            result = "продукт ПРИНЯЛ один объект переходника в две разные модели",
            cost = "вызовов модели и оптимизатора: 0"
        });
    }
    catch (Exception refusal)
    {
        extraObservations.Add(new
        {
            observation = "shared_adapter_across_two_models",
            result = "продукт отказал: переходник привязан к своей базовой проекции",
            error = refusal.GetType().Name + ": " + refusal.Message,
            where = "03.TransformerModel/LlmModel.cs::PopulateAdapterPairPrevalidated",
            meaning = "буквальное условие карточки (один изменяемый объект переходника у двух РАЗНЫХ "
                    + "моделей) через родной путь установки переходников неустановимо",
            cost = "вызовов модели и оптимизатора: 0"
        });
    }

    // ── 10. The reading of the model: the evaluator is one and the same for all the snapshots ──
    int[] Ids(string text) => [.. tokenizer.Encode(text)];
    var plusId = Ids("+")[0];
    var minusId = Ids("-")[0];

    (float LogPlus, float LogMinus) Scores(LlmModel model, string prompt)
    {
        var ids = Ids(prompt);
        var input = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(input, training: false);
        scoringForwards++;
        var width = logits.Shape.Dimensions[2];
        var row = logits.Shape.Dimensions[1] - 1;
        var max = float.NegativeInfinity;
        for (var v = 0; v < width; v++) max = MathF.Max(max, logits.Data[row * width + v]);
        var sum = 0f;
        for (var v = 0; v < width; v++) sum += MathF.Exp(logits.Data[row * width + v] - max);
        var logSumExp = max + MathF.Log(sum);
        return (logits.Data[row * width + plusId] - logSumExp, logits.Data[row * width + minusId] - logSumExp);
    }

    // One and the same callable evaluator in the calibration and in the acceptance.
    static bool Correct(string produced, string gold) => string.Equals(produced, gold, StringComparison.Ordinal);

    // The calibration of the evaluator on examples declared in advance: a corruption of the input must
    // change the verdict, otherwise the check checks nothing.
    var scorerCalibration = new[]
    {
        new { input = "+", gold = "+", expected = true, actual = Correct("+", "+") },
        new { input = "-", gold = "+", expected = false, actual = Correct("-", "+") },
        new { input = "", gold = "+", expected = false, actual = Correct("", "+") },
        new { input = " +", gold = "+", expected = false, actual = Correct(" +", "+") }
    };
    if (scorerCalibration.Any(x => x.expected != x.actual))
        throw new InvalidOperationException("P10501_SCORER_CALIBRATION_FAILED");

    List<P10501PanelRow> ReadPanel(LlmModel model, string stage, string arm)
    {
        var generator = new TextGenerator(model, tokenizer);
        var rows = new List<P10501PanelRow>();
        foreach (var (id, prompt, gold, retention) in panel)
        {
            var receipt = generator.GenerateDetailed(prompt, 1, 0f, 0, 1f, 62001, null, CancellationToken.None);
            generations++;
            var produced = receipt.Text.Length > prompt.Length ? receipt.Text[prompt.Length..] : receipt.Text;
            var (logPlus, logMinus) = Scores(model, prompt);
            rows.Add(new P10501PanelRow(
                stage, arm, id, prompt, gold, retention, produced,
                Correct(produced, gold), logPlus, logMinus,
                receipt.StopReason?.ToString() ?? "не указано"));
        }
        return rows;
    }

    // ── 11. One arm: the restoration, one update, the saving, the reading ────────
    object RunArm(string arm, bool referenceByNativeImport)
    {
        Say($"плечо {arm}: восстановление отдельных обучаемой и справочной моделей");
        var (policy, adapters) = NewModel();
        var (reference, _) = NewModel();
        var context = Context(policy, reference);

        // The trainable model of both arms is restored in the same way, by the native import.
        NativeImport(context, policy);

        string referenceConstruction;
        if (referenceByNativeImport)
        {
            // Arm A: the life cycle in force of the reference model, the same native
            // import of the same file, exactly as the product does it in ImportSource.
            NativeImport(context, reference);
            referenceConstruction = "действующий родной импорт контрольной точки "
                + "(SimulationEnRuContinuation.ImportFullCheckpoint), тот же файл, отдельный объект модели";
        }
        else
        {
            // Arm B: a deep copy of the same original bytes, buffer by buffer,
            // made by the experiment's host, without a second access to the file.
            var policyEntries = policy.GetCheckpointParameterEntries().ToDictionary(x => x.Key, StringComparer.Ordinal);
            var copied = 0;
            foreach (var entry in reference.GetCheckpointParameterEntries())
            {
                if (!policyEntries.TryGetValue(entry.Key, out var source))
                    throw new InvalidOperationException($"P10501_DEEP_COPY_KEY_MISSING:{entry.Key}");
                if (source.Parameter.Value.Data.Length != entry.Parameter.Value.Data.Length)
                    throw new InvalidOperationException($"P10501_DEEP_COPY_SHAPE:{entry.Key}");
                if (ReferenceEquals(source.Parameter.Value.Data, entry.Parameter.Value.Data))
                    throw new InvalidOperationException($"P10501_DEEP_COPY_ALIASED:{entry.Key}");
                Array.Copy(source.Parameter.Value.Data, entry.Parameter.Value.Data, entry.Parameter.Value.Data.Length);
                copied++;
            }
            referenceConstruction = $"глубокая копия хозяина опыта: скопировано буферов {copied}, "
                + "каждый в собственный массив справочной модели, из тех же исходных байтов";
        }

        // The reference model is frozen: it does not need gradients, and the protection requires this.
        Freeze(reference);

        // The trainable model is prepared for the admission; the rightness of the preparation is checked by the product.
        P10501Policy.Prepare(policy, adapters, lora);

        var rngPolicy = RestoreRng(policy, "policy");
        var rngReference = RestoreRng(reference, "reference");

        // The admission of the training recipient by the product protection.
        var admissionOutcome = P10501Admission.TryCapture(policy, reference, adapters, lora, out var recipient);
        if (!admissionOutcome.Accepted || recipient is null)
            throw new InvalidOperationException($"P10501_ARM_ADMISSION_REFUSED:{arm}:{admissionOutcome.ErrorCode}");

        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);
        var proof = DpoContinuationProof.IssueVerified(
            profile, s0Optimizer, null, WeightsSha256,
            () => ShaFile(Bundle + "/S0.weights.bin") == WeightsSha256);
        var issuer = new P10501MutationIssuer();
        var admission = DpoMutationAdmissionCapability.Issue(issuer);
        var checkpointDirectory = Path.Combine(ResultRoot, $"dpo-arm-{arm}");
        var trainer = DpoTrainer.CreateForProjectLora(
            policy, reference, checkpointDirectory, admission, recipient, profile, proof,
            null, null, null, referenceScoreCacheCapacity: 0);
        if (!trainer.TryRestoreOptimizerState(s0Optimizer))
            throw new InvalidOperationException($"P10501_OPTIMIZER_RESTORE_REFUSED:{arm}");
        var optimizerStepBefore = trainer.ExportOptimizerState().Step;
        if (optimizerStepBefore != BaseOptimizerStep)
            throw new InvalidOperationException($"P10501_OPTIMIZER_STEP_AFTER_RESTORE:{optimizerStepBefore}");

        // ── The state BEFORE the update ─────────────────────────────────────
        var policyBefore = P10501Readout.Fingerprint(policy);
        var referenceBefore = P10501Readout.Fingerprint(reference);
        var sharedBefore = P10501Readout.SharedMutableArrays(policy, reference);
        var referenceIdentityBefore = recipient.ReferenceIdentity;
        var optimizerBefore = trainer.ExportOptimizerState();
        var rngBefore = policy.CaptureRandomState(s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256, optimizerStepBefore);

        var readBefore = ReadPanel(policy, "S0", arm);

        // ── One real update ─────────────────────────────────────────────────
        updatesIssued++;
        Stage("UPDATE_ISSUED", $"плечо {arm}: выдано обновление номер {updatesIssued} из {BudgetUpdatesTotal}");
        var timing = new DpoStepVectorTiming();
        var metrics = trainer.StepVector(batches, UpdateStep, timing);
        updatesCompleted++;
        var timingSnapshot = timing.Snapshot();
        referenceForwardTotal += timingSnapshot.ReferenceForward.StartedCalls;
        policyForwardTotal += timingSnapshot.PolicyForward.StartedCalls;
        backwardTotal += timingSnapshot.Backward.StartedCalls;
        Say($"плечо {arm}: обновление выполнено, потеря {metrics.Loss:F6}; "
          + $"прямых проходов справочной {timingSnapshot.ReferenceForward.StartedCalls}, "
          + $"обучаемой {timingSnapshot.PolicyForward.StartedCalls}, "
          + $"обратных {timingSnapshot.Backward.StartedCalls}");

        // ── The state AFTER the update ──────────────────────────────────────
        var policyAfter = P10501Readout.Fingerprint(policy);
        var referenceAfter = P10501Readout.Fingerprint(reference);
        var sharedAfter = P10501Readout.SharedMutableArrays(policy, reference);
        var referenceIdentityAfter = recipient.ReferenceIdentity;
        var optimizerAfter = trainer.ExportOptimizerState();
        var rngAfter = policy.CaptureRandomState(s0Rng.TopologySha256, s0Rng.LoraConfigurationSha256, optimizerAfter.Step);
        var policyChanged = P10501Readout.ChangedKeys(policyBefore, policyAfter);
        var referenceChanged = P10501Readout.ChangedKeys(referenceBefore, referenceAfter);
        var allowedKeys = recipient.Bindings.Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        // After the step the protection must still accept the recipient: if
        // the reference model had changed, it would refuse here.
        string guardAfterStep;
        try { recipient.RequireValid(); guardAfterStep = "принял"; }
        catch (DpoMutationAdmissionException refusal) { guardAfterStep = "отказал: " + refusal.ErrorCode; }

        // ── Saving S1 BEFORE the readings: a restoration without a new training ──
        var stateDirectory = Path.Combine(ResultRoot, $"state-S1-arm-{arm}");
        Directory.CreateDirectory(stateDirectory);
        policy.SaveCheckpoint(Path.Combine(stateDirectory, "policy.weights.bin"));
        File.WriteAllBytes(Path.Combine(stateDirectory, "policy.optimizer.bin"), optimizerAfter.ToBytes());
        File.WriteAllText(Path.Combine(stateDirectory, "policy.rng.json"), JsonSerializer.Serialize(rngAfter, json));
        File.WriteAllText(Path.Combine(stateDirectory, "reference.fingerprint.json"), JsonSerializer.Serialize(referenceAfter, json));
        Stage("STATE_SAVED", $"плечо {arm}: состояние после обновления сохранено в {stateDirectory}");

        var readAfter = ReadPanel(policy, "S1", arm);

        return new
        {
            arm,
            factor = referenceConstruction,
            reference_by_native_import = referenceByNativeImport,
            admission = new { accepted = admissionOutcome.Accepted, reference_identity = admissionOutcome.ReferenceIdentity },
            allowed_parameter_keys = allowedKeys,
            bound_input = new { path = Bundle + "/S0.weights.bin", sha256 = WeightsSha256 },
            loaded_arrays = new
            {
                policy_parameter_count = policyBefore.Count,
                reference_parameter_count = referenceBefore.Count,
                shared_mutable_arrays_before = sharedBefore,
                shared_mutable_arrays_after = sharedAfter,
                reference_value_digest_before = P10501Readout.Digest(referenceBefore),
                reference_value_digest_after = P10501Readout.Digest(referenceAfter),
                policy_value_digest_before = P10501Readout.Digest(policyBefore),
                policy_value_digest_after = P10501Readout.Digest(policyAfter)
            },
            reference_cache_identity = new
            {
                before = referenceIdentityBefore,
                after = referenceIdentityAfter,
                unchanged = string.Equals(referenceIdentityBefore, referenceIdentityAfter, StringComparison.Ordinal),
                source = "11.DPO/DpoTrainer.cs::DpoProjectLoraRecipient.ReferenceIdentity"
            },
            guard_after_step = guardAfterStep,
            policy_changed_keys = policyChanged,
            reference_changed_keys = referenceChanged,
            policy_changed_only_allowed_keys = policyChanged.All(key => allowedKeys.Contains(key, StringComparer.Ordinal)),
            optimizer = new
            {
                step_before = optimizerBefore.Step,
                step_after = optimizerAfter.Step,
                entries_before = optimizerBefore.Entries.Count,
                entries_after = optimizerAfter.Entries.Count,
                first_moment_digest_before = Digest(optimizerBefore),
                first_moment_digest_after = Digest(optimizerAfter),
                moments_read_after_step = true
            },
            rng = new
            {
                policy_restore = rngPolicy,
                reference_restore = rngReference,
                snapshot_before = rngBefore,
                snapshot_after = rngAfter,
                unchanged = JsonSerializer.Serialize(rngBefore) == JsonSerializer.Serialize(rngAfter)
            },
            permits_granted = issuer.GrantedPermits,
            metrics = metrics,
            timing = timingSnapshot,
            parameter_fingerprints = new
            {
                policy_before = policyBefore,
                policy_after = policyAfter,
                reference_before = referenceBefore,
                reference_after = referenceAfter
            },
            readout_before = readBefore,
            readout_after = readAfter,
            correct_before = readBefore.Count(row => row.Correct),
            correct_after = readAfter.Count(row => row.Correct),
            retention_correct_before = readBefore.Count(row => row.RetentionRow && row.Correct),
            retention_correct_after = readAfter.Count(row => row.RetentionRow && row.Correct),
            exam_correct_before = readBefore.Count(row => !row.RetentionRow && row.Correct),
            exam_correct_after = readAfter.Count(row => !row.RetentionRow && row.Correct)
        };
    }

    static string Digest(AdamWPortableState state)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in state.Entries.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(entry.Key));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(entry.FirstMoment.ToArray()));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(entry.SecondMoment.ToArray()));
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    Stage("MODEL_STARTED", "первое обращение к модели: чтение панели плеча A на сохранённом старте");
    var armA = RunArm("A", referenceByNativeImport: true);
    var armB = RunArm("B", referenceByNativeImport: false);
    Stage("READOUT", "оба плеча выполнены, показания сняты");

    // ── 12. The summary and the budget ───────────────────────────────────────────
    process.Refresh();
    var budget = new
    {
        updates_planned = BudgetUpdatesTotal,
        updates_issued = updatesIssued,
        updates_completed = updatesCompleted,
        generations_planned = BudgetGenerationsTotal,
        generations_actual = generations,
        scoring_forwards_planned = BudgetScoringForwardsTotal,
        scoring_forwards_actual = scoringForwards,
        training_forward_planned = BudgetTrainingForwardTotal,
        training_forward_actual = referenceForwardTotal + policyForwardTotal,
        training_forward_reference_actual = referenceForwardTotal,
        training_forward_policy_actual = policyForwardTotal,
        backward_planned = BudgetBackwardTotal,
        backward_actual = backwardTotal,
        admission_refusal_attempts_planned = BudgetAdmissionRefusalAttempts,
        admission_refusal_attempts_actual = admissionRefusalAttempts,
        within_budget = updatesIssued <= BudgetUpdatesTotal
            && generations <= BudgetGenerationsTotal
            && scoringForwards <= BudgetScoringForwardsTotal
            && admissionRefusalAttempts <= BudgetAdmissionRefusalAttempts
            && referenceForwardTotal + policyForwardTotal <= BudgetTrainingForwardTotal
            && backwardTotal <= BudgetBackwardTotal
    };

    File.WriteAllText(Path.Combine(ResultRoot, "input-manifest.json"), JsonSerializer.Serialize(new
    {
        bundle = Bundle,
        inputs = inputManifest,
        checkpoint_artifact_check = checkpointArtifactCheck,
        scorer_calibration = scorerCalibration,
        model_config = config,
        lora_config = lora
    }, json));
    File.WriteAllText(Path.Combine(ResultRoot, "control-alias.json"), JsonSerializer.Serialize(aliasControl, json));
    File.WriteAllText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new { arm_a = armA, arm_b = armB }, json));
    File.WriteAllText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(new
    {
        experiment = "P105-PRIMARY-01",
        subcase = "P105.1",
        domain = "язык программирования C#; задача — знак целочисленной разности",
        factor = "кто создаёт справочную модель: действующий родной импорт (A) против глубокой копии хозяина (B)",
        host_assembly_name = "LlmFromScratch.Tests",
        host_assembly_name_reason = "продуктовые объявления друга открывают внутренние члены именно этому имени; "
            + "защита получателя не ослаблена и не обойдена, она вызывается продуктом",
        host_owned_element_of_mutation_path = "выдача разрешения на изменение весов (P10501MutationIssuer)",
        budget,
        wall_seconds = totalWatch.Elapsed.TotalSeconds,
        cpu_seconds = process.TotalProcessorTime.TotalSeconds,
        peak_working_set_bytes = process.PeakWorkingSet64,
        total_allocated_bytes = GC.GetTotalAllocatedBytes(precise: true),
        extra_observations_beyond_budget = extraObservations
    }, json));

    WriteStatus("TERMINAL_OK", null, "оба плеча и контроль псевдонима выполнены");
    Stage("TERMINAL", $"готово за {totalWatch.Elapsed.TotalSeconds:F1} с");
    Say("готово");
    return 0;
}
catch (Exception error)
{
    Say($"ОТКАЗ на стадии {stageCurrent}: {error.Message}");
    WriteStatus("TERMINAL_FAILED", error.GetType().Name, error.ToString());
    Console.Error.WriteLine(error);
    return 2;
}
