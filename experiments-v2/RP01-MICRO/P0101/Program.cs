// Experiment P01-PRIMARY-01, where learning is allowed: a parameter recipient of rank 4
// against a recipient of rank 8 with the same initial function.
//
// One factor: the rank of the recipient. Arm A is rank 4, the scale is 8/4 = 2.
// Arm B is rank 8, the scale is 16/8 = 2. The frozen base is one and the same in both,
// the B matrices are zero, so at the start both arms compute ONE AND THE SAME function;
// this is checked by a measurement and not merely declared.
//
// The training is real: each arm is assigned 400 SFT updates of its own
// by the schedule (T1, T2) x 200. Only after both arms have proven
// the learning are 4 DPO updates per arm allowed.
//
// A divergence of the recipe from the source, found before the first access to the model and
// recorded here honestly: the passport says "the first 4 rows of the A matrices are common by
// seed 62002". In the source `Initializers.KaimingUniform` the random number stream
// is derived from the pair (rows, columns), so the draw of rank 4 and the draw
// of rank 8 go by DIFFERENT streams, and common rows cannot be obtained
// by the seed alone. The common initial function is reached by a direct copy: arm B
// receives rank 8 by seed 62003, after which its first 4 rows are replaced
// by the rows of arm A. The meaning of the passport is kept, the way is named explicitly.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

const string Root = "C:/Projects/llm_mvp_core";
const string HostRoot = Root + "/experiments-v2/RP01-MICRO/P0101";
const string ResultRoot = HostRoot + "/results/attempt-0001";
const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";

const string WeightsSha256 = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
const string TokenizerSha256 = "65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a";
const string DataSourceSha256 = "5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514";

const string DropoutStream = "rms-row-reduce-probe-v1";
const ulong SeedShared = 62002;   // the common first rows
const ulong SeedExtra = 62003;    // the additional rows of arm B
const int SftUpdatesPerArm = 400;
const float SftLearningRate = 0.001f;
const int DpoUpdatesPerArm = 4;
const float DpoLearningRate = 1e-5f;

var totalWatch = Stopwatch.StartNew();
Directory.CreateDirectory(ResultRoot);
var json = new JsonSerializerOptions { WriteIndented = true };

var sftUpdates = 0;
var dpoUpdates = 0;
var scoringForwards = 0;
var generations = 0;
string? dpoBlockedReason = null;

void Say(string line) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");
static string Sha(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();

void WriteStatus(string state, string? code, string? detail)
{
    File.WriteAllText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
    {
        experiment = "P01-PRIMARY-01",
        host = HostRoot,
        execution_status = state,
        error_code = code,
        detail,
        sft_updates = sftUpdates,
        dpo_updates = dpoUpdates,
        scoring_forwards = scoringForwards,
        generations,
        elapsed_ms = totalWatch.Elapsed.TotalMilliseconds,
        finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
    }, json));
}

try
{
    // ── 1. The identities of the inputs ─────────────────────────────────────
    Say("проверка личностей входов");
    var inputs = new (string Name, string Path, string Expected)[]
    {
        ("S0.weights.bin", Bundle + "/S0.weights.bin", WeightsSha256),
        ("tokenizer.json", Bundle + "/tokenizer.json", TokenizerSha256),
        ("data.source.jsonl", Bundle + "/data.source.jsonl", DataSourceSha256),
    };
    var manifest = new List<object>();
    foreach (var (name, path, expected) in inputs)
    {
        if (!File.Exists(path)) throw new InvalidOperationException($"P0101_INPUT_MISSING:{name}");
        var actual = Sha(File.ReadAllBytes(path));
        manifest.Add(new { name, path, expected_sha256 = expected, actual_sha256 = actual, matches = actual == expected });
        if (actual != expected) throw new InvalidOperationException($"P0101_INCOMPATIBLE_INPUT:{name}");
    }
    Say("все три входа совпали с объявленными отпечатками");

    // ── 2. The data: TRAIN from the donor bytes, EXAM by the passport ───────
    var trainRows = File.ReadAllLines(Bundle + "/data.source.jsonl")
        .Where(l => !string.IsNullOrWhiteSpace(l))
        .Select(l => JsonDocument.Parse(l).RootElement)
        .Select(e => (
            Id: e.GetProperty("id").GetString()!,
            Prompt: e.GetProperty("prompt").GetString()!,
            Answer: e.GetProperty("answer").GetString()!))
        .ToArray();
    if (trainRows.Length != 2) throw new InvalidOperationException($"P0101_TRAIN_SIZE:{trainRows.Length}");

    var rejectedFor = new Dictionary<string, string> { ["T1"] = "-", ["T2"] = "+" };
    var exam = new (string Id, string Prompt, string Answer)[]
    {
        ("E1", "C# result sign: 8-3 =", "+"),
        ("E2", "C# result sign: 3-8 =", "-"),
    };
    var panel = trainRows.Select(r => (r.Id, r.Prompt, r.Answer, Retention: true))
        .Concat(exam.Select(e => (e.Id, e.Prompt, e.Answer, Retention: false)))
        .ToArray();

    // ── 3. The tokenizer and the model configuration ────────────────────────
    // The set declares the codec "byte-identity-256": the token identifier equals
    // the value of the UTF-8 byte, the vocabulary is not trained, the start and end markers
    // are not added, there is no separator. This is NOT a trained BPE, so the strict
    // canonical loader rejects it, which is checked by a run.
    // A narrow experimental shim: the same codec is expressed through the regular
    // loader as a vocabulary of 256 single-byte entries and an empty list
    // of merges. The bytes of the set are not changed; the shim is created in the folder of the experiment.
    using (var declaration = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/tokenizer.json")))
    {
        var codec = declaration.RootElement.GetProperty("codec").GetString();
        if (codec is not ("byte-identity-256" or "utf8-byte-identity-256"))
            throw new InvalidOperationException($"P0101_UNEXPECTED_CODEC:{codec}");
    }

    var byteVocabulary = new Dictionary<int, string>(256);
    for (var b = 0; b < 256; b++)
        byteVocabulary[b] = Convert.ToBase64String([(byte)b]);
    var adapterPath = Path.Combine(HostRoot, "src", "byte-identity-tokenizer.json");
    Directory.CreateDirectory(Path.GetDirectoryName(adapterPath)!);
    File.WriteAllText(adapterPath, JsonSerializer.Serialize(new
    {
        Merges = Array.Empty<object>(),
        Vocab = byteVocabulary
    }, json));

    var tokenizer = BpeTokenizer.Load(adapterPath);
    if (tokenizer.VocabSize != 256)
        throw new InvalidOperationException($"P0101_TOKENIZER_VOCAB:{tokenizer.VocabSize}");
    // The check of the shim on the material itself: the encoding must match
    // the UTF-8 bytes, otherwise it is a different codec and not the one declared by the set.
    foreach (var probe in new[] { "C# result sign: 9-4 =", "+", "-" })
    {
        var expected = System.Text.Encoding.UTF8.GetBytes(probe).Select(x => (int)x).ToArray();
        if (!tokenizer.Encode(probe).SequenceEqual(expected))
            throw new InvalidOperationException($"P0101_TOKENIZER_NOT_BYTE_IDENTITY:{probe}");
    }
    Say("переходник токенизатора проверен: идентификаторы равны байтам UTF-8");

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
    Say($"конфигурация V{config.VocabSize}/C{config.ContextLen}/H{config.HiddenDim}/L{config.NumLayers}");

    static LoraConfig Lora(int rank, float alpha) => new()
    {
        Rank = rank,
        Alpha = alpha,
        Dropout = 0f,
        TargetModules = ["q_proj", "v_proj"]
    };

    // ── 4. The frozen base from the saved set ───────────────────────────────
    // The donor adapters of rank 4 are needed only to read the file correctly;
    // they are not taken as the new state: the arms receive fresh adapters.
    Say("чтение замороженной основы из сохранённого набора");
    var donor = new LlmModel(config);
    LoraApplicator.ApplySeeded(donor, Lora(4, 8f), SeedShared, DropoutStream);
    donor.LoadCheckpoint(Bundle + "/S0.weights.bin");
    var baseValues = donor.BaseParameters.Select(p => (float[])p.Value.Data.Clone()).ToArray();
    Say($"основа прочитана: {baseValues.Length} тензоров");

    LlmModel BuildArm(int rank, float alpha, ulong seed, out IReadOnlyList<LoraLinear> adapters)
    {
        var model = new LlmModel(config);
        var slots = model.BaseParameters;
        if (slots.Count != baseValues.Length)
            throw new InvalidOperationException("P0101_BASE_SHAPE_MISMATCH");
        for (var i = 0; i < slots.Count; i++)
            Array.Copy(baseValues[i], slots[i].Value.Data, baseValues[i].Length);
        adapters = LoraApplicator.ApplySeeded(model, Lora(rank, alpha), seed, DropoutStream);
        return model;
    }

    Say("плечо A: ранг 4, масштаб 2");
    var armA = BuildArm(4, 8f, SeedShared, out var adaptersA);
    Say("плечо B: ранг 8, масштаб 2; первые 4 строки переносятся из плеча A");
    var armB = BuildArm(8, 16f, SeedExtra, out var adaptersB);

    if (adaptersA.Count != adaptersB.Count)
        throw new InvalidOperationException("P0101_ADAPTER_COUNT_MISMATCH");
    for (var i = 0; i < adaptersA.Count; i++)
    {
        var a = adaptersA[i].AdapterParameters.First(p => p.Suffix == "lora_a").Parameter.Value;
        var b = adaptersB[i].AdapterParameters.First(p => p.Suffix == "lora_a").Parameter.Value;
        var cols = a.Shape.Dimensions[^1];
        if (cols != b.Shape.Dimensions[^1])
            throw new InvalidOperationException("P0101_ADAPTER_WIDTH_MISMATCH");
        // The first 4 rows of arm B are made literally the same numbers as in A.
        Array.Copy(a.Data, 0, b.Data, 0, 4 * cols);
    }
    Say("начальные строки выровнены");

    // ── 5. Reading the model: the scoring and its own generator ─────────────
    int[] Ids(string text) => [.. tokenizer.Encode(text)];

    (float LogPlus, float LogMinus) Scores(LlmModel model, string prompt)
    {
        var ids = Ids(prompt);
        var input = new Tensor(ids.Select(i => (float)i).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(input, training: false);
        scoringForwards++;
        var width = logits.Shape.Dimensions[2];
        var row = logits.Shape.Dimensions[1] - 1;
        var plusId = Ids("+")[0];
        var minusId = Ids("-")[0];
        var max = float.NegativeInfinity;
        for (var v = 0; v < width; v++) max = MathF.Max(max, logits.Data[row * width + v]);
        var sum = 0f;
        for (var v = 0; v < width; v++) sum += MathF.Exp(logits.Data[row * width + v] - max);
        var logSumExp = max + MathF.Log(sum);
        return (logits.Data[row * width + plusId] - logSumExp,
                logits.Data[row * width + minusId] - logSumExp);
    }

    object Readout(LlmModel model, string stage, string arm)
    {
        var generator = new TextGenerator(model, tokenizer);
        var rows = new List<object>();
        foreach (var (id, prompt, answer, retention) in panel)
        {
            var receipt = generator.GenerateDetailed(prompt, 1, 0f, 0, 1f, 62001, null, CancellationToken.None);
            generations++;
            var produced = receipt.Text.Length > prompt.Length ? receipt.Text[prompt.Length..] : receipt.Text;
            var (logPlus, logMinus) = Scores(model, prompt);
            rows.Add(new
            {
                id,
                prompt,
                gold = answer,
                retention_row = retention,
                produced,
                correct = produced == answer,
                log_p_plus = logPlus,
                log_p_minus = logMinus,
                stop_reason = receipt.StopReason
            });
        }
        return new { stage, arm, rows };
    }

    // ── 6. The control of the same initial function ─────────────────────────
    Say("контроль: обе начальные функции обязаны совпасть");
    var parity = new List<object>();
    var parityWorst = 0f;
    foreach (var (id, prompt, _, _) in panel)
    {
        var a = Scores(armA, prompt);
        var b = Scores(armB, prompt);
        var gapPlus = MathF.Abs(a.LogPlus - b.LogPlus);
        var gapMinus = MathF.Abs(a.LogMinus - b.LogMinus);
        parityWorst = MathF.Max(parityWorst, MathF.Max(gapPlus, gapMinus));
        parity.Add(new { id, prompt, arm_a_log_plus = a.LogPlus, arm_b_log_plus = b.LogPlus, gap_plus = gapPlus, gap_minus = gapMinus });
    }
    Say($"наибольшее расхождение начальных функций: {parityWorst:E3}");
    if (parityWorst > 1e-4f)
        throw new InvalidOperationException($"P0101_EQUAL_FUNCTION_VIOLATED:{parityWorst}");

    var beforeA = Readout(armA, "W0", "A");
    var beforeB = Readout(armB, "W0", "B");
    File.WriteAllText(Path.Combine(ResultRoot, "before.json"),
        JsonSerializer.Serialize(new { parity, worst_gap = parityWorst, arm_a = beforeA, arm_b = beforeB }, json));

    // ── 7. The real training of each arm ────────────────────────────────────
    (List<float> Losses, AdamW Optimizer) TrainArm(LlmModel model, string arm)
    {
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = config.ContextLen,
            WarmupSteps = 0,
            TotalSteps = SftUpdatesPerArm,
            MaxLr = SftLearningRate,
            MinLr = SftLearningRate,
            GradAccumSteps = 1,
            GradClipNorm = 1f,
            WeightDecay = 0f
        });
        var optimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
        var losses = new List<float>(SftUpdatesPerArm);
        for (var step = 0; step < SftUpdatesPerArm; step++)
        {
            // The schedule (T1, T2) x 200: the alternation of two training rows.
            var row = trainRows[step % trainRows.Length];
            var ids = Ids(row.Prompt + row.Answer);
            losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, ids, 1f));
            sftUpdates++;
            if ((step + 1) % 100 == 0)
                Say($"плечо {arm}: обновление {step + 1}, потеря {losses[^1]:F6}");
        }
        return (losses, optimizer);
    }

    Say($"обучение плеча A: {SftUpdatesPerArm} настоящих обновлений");
    var trainedA = TrainArm(armA, "A");
    Say($"обучение плеча B: {SftUpdatesPerArm} настоящих обновлений");
    var trainedB = TrainArm(armB, "B");

    var afterSftA = Readout(armA, "S400", "A");
    var afterSftB = Readout(armB, "S400", "B");

    // ── 8. The qualification of the start ───────────────────────────────────
    static bool RowCorrect(object readout, string id)
    {
        dynamic r = readout;
        foreach (var row in r.rows)
        {
            dynamic x = row;
            if ((string)x.id == id) return (bool)x.correct;
        }
        return false;
    }

    var t1BeforeA = RowCorrect(beforeA, "T1");
    var t1BeforeB = RowCorrect(beforeB, "T1");
    var t1AfterA = RowCorrect(afterSftA, "T1");
    var t1AfterB = RowCorrect(afterSftB, "T1");
    var qualified = !t1BeforeA && !t1BeforeB && t1AfterA && t1AfterB;
    Say($"квалификация: T1 до A={t1BeforeA} B={t1BeforeB}; после A={t1AfterA} B={t1AfterB}; годно={qualified}");

    File.WriteAllText(Path.Combine(ResultRoot, "arms.json"), JsonSerializer.Serialize(new
    {
        arm_a = new { sft_updates = SftUpdatesPerArm, loss_first = trainedA.Losses[0], loss_last = trainedA.Losses[^1], readout = afterSftA },
        arm_b = new { sft_updates = SftUpdatesPerArm, loss_first = trainedB.Losses[0], loss_last = trainedB.Losses[^1], readout = afterSftB },
        qualification = new
        {
            t1_before_arm_a = t1BeforeA,
            t1_before_arm_b = t1BeforeB,
            t1_after_arm_a = t1AfterA,
            t1_after_arm_b = t1AfterB,
            qualified
        }
    }, json));

    // Saving each arm's own S400.
    foreach (var (model, name) in new[] { (armA, "A"), (armB, "B") })
    {
        var directory = Path.Combine(ResultRoot, $"state-S400-arm-{name}");
        Directory.CreateDirectory(directory);
        model.SaveCheckpoint(Path.Combine(directory, "weights.bin"));
    }
    Say("состояния S400 обоих плеч сохранены");

    object? afterDpoA = null;
    object? afterDpoB = null;
    var dpoRan = false;

    if (!qualified)
    {
        Say("DPO не запускается: старт не квалифицирован (так предписано карточкой)");
    }
    else
    {
        Say($"DPO: по {DpoUpdatesPerArm} обновления на плечо");
        dpoRan = true;
        // A deliberately simple form: preference training on top of the arm's own S400.
        // The reference is a separate frozen copy of the same arm's own S400.
        foreach (var (model, name) in new[] { (armA, "A"), (armB, "B") })
        {
            var referenceDirectory = Path.Combine(ResultRoot, $"state-S400-arm-{name}");
            var reference = new LlmModel(config);
            LoraApplicator.ApplySeeded(reference, Lora(name == "A" ? 4 : 8, name == "A" ? 8f : 16f),
                name == "A" ? SeedShared : SeedExtra, DropoutStream);
            reference.LoadCheckpoint(Path.Combine(referenceDirectory, "weights.bin"));
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;

            // Real preference training by the assigned product path:
            // 11.DPO/DpoTrainer.cs::StepVector. The pairs are built by the regular
            // materialiser from the same two training rows with their rejected
            // answers. This must not be replaced by four updates of the supervised
            // step: that would be a different algorithm under a foreign name.
            var preferences = trainRows.Select(r => new LogicalDpoPreferenceExample(
                r.Prompt, r.Answer, rejectedFor[r.Id])
            {
                ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
                RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
            }).ToArray();
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
            if (!prepared.IsSuccess || prepared.Value is null)
                throw new InvalidOperationException($"P0101_DPO_PREPARE_REFUSED:{prepared.ErrorCode}");

            var checkpointDirectory = Path.Combine(ResultRoot, $"dpo-arm-{name}");
            Directory.CreateDirectory(checkpointDirectory);
            var dpoTrainer = new DpoTrainer(model, reference, checkpointDirectory, DpoLearningRate);
            try
            {
                for (var step = 0; step < DpoUpdatesPerArm; step++)
                {
                    var metricsRow = dpoTrainer.StepVector(prepared.Value, step);
                    dpoUpdates++;
                    Say($"плечо {name}: DPO-обновление {step + 1}, потеря {metricsRow.Loss:F6}");
                }
            }
            catch (DpoMutationAdmissionException guard)
            {
                // The product protection: the real preference trainer requires
                // a permit issued by the server and does not create it itself. The reason
                // for the refusal here is not the domain: the rule for the run identifier is purely
                // syntactic. The trainer constructor that accepts the permit is
                // internal to the preference training assembly and is visible only
                // to the assemblies ContinuousLearning, CapabilityTraining and the tests.
                // The lawful path is the experiment's own experimental bridge (as
                // in N63C); it is not built yet. Removing the protection or replacing
                // preference training by ordinary steps is forbidden.
                dpoBlockedReason = guard.Message;
                Say($"плечо {name}: ось DPO не измерена — продуктовая защита: {guard.Message}");
                break;
            }
        }
        afterDpoA = Readout(armA, "DPO4", "A");
        afterDpoB = Readout(armB, "DPO4", "B");
    }

    File.WriteAllText(Path.Combine(ResultRoot, "after.json"),
        JsonSerializer.Serialize(new { dpo_ran = dpoRan, arm_a = afterDpoA, arm_b = afterDpoB }, json));

    // ── 9. The final metrics ────────────────────────────────────────────────
    static int CorrectCount(object readout)
    {
        dynamic r = readout;
        var n = 0;
        foreach (var row in r.rows) if ((bool)((dynamic)row).correct) n++;
        return n;
    }

    var metrics = new
    {
        experiment = "P01-PRIMARY-01",
        factor = "ранг получателя параметров: 4 против 8 при одинаковом масштабе 2",
        recipe_deviation = "Паспорт назначает общие первые 4 строки по seed 62002. В исходнике "
            + "Initializers.KaimingUniform поток выводится из пары (строки, столбцы), поэтому розыгрыши "
            + "ранга 4 и ранга 8 идут разными потоками и общие строки одним seed недостижимы. "
            + "Общая начальная функция получена прямым переносом строк плеча A в плечо B.",
        equal_function_worst_gap = parityWorst,
        equal_function_tolerance = 1e-4,
        sft_updates_total = sftUpdates,
        dpo_updates_total = dpoUpdates,
        scoring_forwards = scoringForwards,
        generations,
        budget_sft_limit = 2 * SftUpdatesPerArm,
        budget_dpo_limit = 2 * DpoUpdatesPerArm,
        arm_a = new
        {
            rank = 4,
            alpha = 8,
            loss_first = trainedA.Losses[0],
            loss_last = trainedA.Losses[^1],
            correct_before = CorrectCount(beforeA),
            correct_after_sft = CorrectCount(afterSftA),
            correct_after_dpo = afterDpoA is null ? (int?)null : CorrectCount(afterDpoA)
        },
        arm_b = new
        {
            rank = 8,
            alpha = 16,
            loss_first = trainedB.Losses[0],
            loss_last = trainedB.Losses[^1],
            correct_before = CorrectCount(beforeB),
            correct_after_sft = CorrectCount(afterSftB),
            correct_after_dpo = afterDpoB is null ? (int?)null : CorrectCount(afterDpoB)
        },
        qualified_start = qualified,
        dpo_axis_measured = dpoBlockedReason is null && dpoUpdates > 0,
        dpo_blocked_reason = dpoBlockedReason,
        panel_size = panel.Length
    };
    File.WriteAllText(Path.Combine(ResultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, json));
    File.WriteAllText(Path.Combine(ResultRoot, "input-manifest.json"),
        JsonSerializer.Serialize(new { inputs = manifest, bundle = Bundle }, json));

    Say($"A: верных {CorrectCount(beforeA)} -> {CorrectCount(afterSftA)}; B: верных {CorrectCount(beforeB)} -> {CorrectCount(afterSftB)}");
    WriteStatus("TERMINAL_OK", null, dpoBlockedReason is null
        ? (qualified ? "qualified_start" : "invalid_start_no_dpo")
        : "qualified_start_dpo_axis_blocked_by_production_admission_guard");
    Say($"готово за {totalWatch.Elapsed.TotalSeconds:F1} с");
    return 0;
}
catch (Exception error)
{
    Say($"ОТКАЗ: {error.Message}");
    WriteStatus("TERMINAL_FAILED", error.GetType().Name, error.Message);
    Console.Error.WriteLine(error);
    return 2;
}
