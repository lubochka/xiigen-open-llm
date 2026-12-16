// Experiment TTQ02: where the errors are after real SFT updates, in the last
// token of the answer or in other positions.
//
// The passport of the card declared a frozen reader of the saved state
// (0 new updates). Luba's standing rule of 27.10.2026, "no experiment
// is permitted without training; if there is no training, it has to be repeated the way it is
// done in the original", has priority over this field of the card. Therefore the host
// REPEATS the real native training of the original: the same 60 SFT updates,
// the same learning rate 3e-3, the same optimizer and the same text as in
// N63CollisionProbe. The card does not change; only the way of getting the state
// changes: training instead of loading ready weights.
//
// Three states are measured on one and the same panel of three rows in two
// input formattings:
//   W0: the published base checkpoint before training;
//   Wtrained: the state received by training here and now;
//   Wauth: the state saved by the original (the comparison of reproducibility).
//
// There is no training of the product, no publication of a state and no free generation here.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelServer;
using TensorCore.Core;
using Tokenizer;
using TrainableRouter.Training;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;

const string Root = "C:/Projects/llm_mvp_core";
const string Host = Root + "/experiments-v2/RP01-MICRO/TTQ02";
const string ResultRoot = Host + "/results/attempt-0001";

// The identities of the inputs declared by the passport. A mismatch is a terminal refusal.
const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
const string TokenizerSha256 = "e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066";
const string W0Sha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
const string WauthSha256 = "59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f";
const string ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
const string FixtureSha256 = "fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992";

const string WauthPath = Root + "/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/authority-acquired.bin";
const string ConfigPath = Root + "/config/code-documentation/generation-v1.json";
const string TokenizerPath = Root + "/config/code-documentation/tokenizer.json";
const string FixturePath =
    "C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/"
    + "2026-10-20-learning-ingress-and-retention-review/ingress/fixtures/correction-collision.json";
const string W0Path = Root
    + "/training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1"
    + "/checkpoints/000001/weights.bin";

// The training recipe of the original carried over verbatim from N63CollisionProbe.
const float AcquireLearningRate = 3e-3f;
const int MaxAcquireUpdates = 60;
const int AcquireCheckEvery = 10;

var totalWatch = Stopwatch.StartNew();
Directory.CreateDirectory(ResultRoot);
var json = new JsonSerializerOptions { WriteIndented = true };
var forwards = 0;
var updates = 0;

void Say(string line) =>
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");

static string Sha(byte[] bytes) =>
    Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

static string ShaFile(string path) =>
    Sha(File.ReadAllBytes(path));

void WriteStatus(string state, string? errorCode, string? detail)
{
    File.WriteAllText(Path.Combine(ResultRoot, "status.json"), JsonSerializer.Serialize(new
    {
        experiment = "DPO-TERMINAL-TARGET-QUALIFIED-02",
        host = Host,
        execution_status = state,
        error_code = errorCode,
        detail,
        forwards,
        updates,
        elapsed_ms = totalWatch.Elapsed.TotalMilliseconds,
        finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
    }, json));
}

try
{
    // ── 1. The identities of the inputs ─────────────────────────────────────
    Say("проверка личностей входов");
    var identities = new (string Name, string Path, string Expected)[]
    {
        ("generation_config", ConfigPath, ConfigSha256),
        ("tokenizer", TokenizerPath, TokenizerSha256),
        ("W0_weights", W0Path, W0Sha256),
        ("Wauth_weights", WauthPath, WauthSha256),
        ("design_fixture", FixturePath, FixtureSha256),
    };

    var manifestRows = new List<object>();
    foreach (var (name, path, expected) in identities)
    {
        if (!File.Exists(path))
            throw new InvalidOperationException($"TTQ02_INPUT_MISSING:{name}:{path}");
        var actual = ShaFile(path);
        manifestRows.Add(new
        {
            name,
            path,
            bytes = new FileInfo(path).Length,
            expected_sha256 = expected,
            actual_sha256 = actual,
            matches = string.Equals(actual, expected, StringComparison.Ordinal)
        });
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            throw new InvalidOperationException($"TTQ02_INCOMPATIBLE_INPUT:{name}");
    }
    Say("все пять входов совпали с объявленными отпечатками");

    // ── 2. The panel of questions ───────────────────────────────────────────
    // T1 is the text being trained on. Q1 and Q2 are held out and do not enter the training.
    using var fixtureDocument = JsonDocument.Parse(File.ReadAllBytes(FixturePath));
    var fixtureRoot = fixtureDocument.RootElement;
    var trainPrompt = fixtureRoot.GetProperty("Prompt").GetString()!;
    var trainChosen = fixtureRoot.GetProperty("Chosen").GetString()!;
    var heldout = fixtureRoot.GetProperty("Heldout");

    var rows = new List<(string Id, string Prompt, string Chosen, bool InTraining)>
    {
        ("T1", trainPrompt, trainChosen, true)
    };
    foreach (var held in heldout.EnumerateArray())
    {
        rows.Add((
            held.GetProperty("Id").GetString()!,
            held.GetProperty("Prompt").GetString()!,
            held.GetProperty("Chosen").GetString()!,
            false));
    }
    if (rows.Count != 3)
        throw new InvalidOperationException($"TTQ02_PANEL_SIZE:{rows.Count}");

    // ── 3. The configuration and two instances of the model ─────────────────
    Say("чтение проверенной конфигурации генерации");
    var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
    {
        "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
        "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
        _ => null
    }, Root, CancellationToken.None);
    if (!verified.IsSuccess || verified.Value is null)
        throw new InvalidOperationException($"TTQ02_CONFIG_REFUSED:{verified.ErrorCode}");
    var options = verified.Value;
    var tokenizer = options.Tokenizer;

    LlmModel LoadFromPublishedRoot()
    {
        var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
            options.StartRequest, CancellationToken.None);
        if (!loaded.IsSuccess || loaded.Value is null)
            throw new InvalidOperationException($"TTQ02_START_REFUSED:{loaded.ErrorCode}");
        var parent = loaded.Value.ParentManifest;
        if (parent is null
            || parent.ManifestSha256 != ManifestSha256
            || parent.WeightsSha256 != W0Sha256
            || loaded.Value.Model.GetCheckpointParameterEntries().Count != 55
            || loaded.Value.Model.BaseParameters.Count != 39)
            throw new InvalidOperationException("TTQ02_SAVED_ROOT_IDENTITY_MISMATCH");
        return loaded.Value.Model;
    }

    Say("загрузка опубликованного базового состояния W0");
    var model = LoadFromPublishedRoot();
    Say("загрузка сохранённого оригиналом состояния Wauth (для сверки воспроизводимости)");
    var authModel = LoadFromPublishedRoot();
    authModel.LoadCheckpoint(WauthPath);

    // The fingerprint of all trained tensors: the proof of what exactly
    // changed and what did not.
    string StateDigest(LlmModel m)
    {
        using var memory = new MemoryStream();
        foreach (var parameter in m.GetCheckpointParameterEntries())
        {
            var data = parameter.Parameter.Value.Data;
            var bytes = new byte[data.Length * sizeof(float)];
            Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
            memory.Write(bytes, 0, bytes.Length);
        }
        return Sha(memory.ToArray());
    }

    var digestW0 = StateDigest(model);
    var digestAuth = StateDigest(authModel);
    Say($"отпечаток W0={digestW0[..16]} отпечаток Wauth={digestAuth[..16]}");

    // ── 4. Two input formattings ────────────────────────────────────────────
    // exact: as in the exact DPO material, Encode(prompt) and Encode(chosen) separately,
    //         joined without a separator, the answer mask by the chosen segment.
    // joint: as in the original probe, Encode(prompt + LF + chosen); the positions of
    //         the answer are determined by the exact byte boundaries of UTF-8.
    var utf8 = new UTF8Encoding(false);

    (List<int> Ids, int ResponseStart, List<bool> Crosses) BuildExact(string prompt, string chosen)
    {
        var promptIds = tokenizer.Encode(prompt);
        var chosenIds = tokenizer.Encode(chosen);
        var ids = new List<int>(promptIds.Count + chosenIds.Count);
        ids.AddRange(promptIds);
        ids.AddRange(chosenIds);
        // The boundaries are set by the joining itself, no token crosses them.
        return (ids, promptIds.Count, Enumerable.Repeat(false, ids.Count).ToList());
    }

    (List<int> Ids, int ResponseStart, List<bool> Crosses) BuildJoint(string prompt, string chosen)
    {
        var ids = tokenizer.Encode(prompt + "\n" + chosen);
        var boundary = utf8.GetByteCount(prompt + "\n");

        // The byte span of every token: the length of the decoded prefix before and after.
        var spans = new List<(int Start, int End)>(ids.Count);
        var previous = 0;
        for (var i = 0; i < ids.Count; i++)
        {
            var prefix = utf8.GetByteCount(tokenizer.Decode(ids.Take(i + 1).ToList()));
            spans.Add((previous, prefix));
            previous = prefix;
        }

        var start = -1;
        var crosses = new List<bool>(ids.Count);
        for (var i = 0; i < ids.Count; i++)
        {
            var (s, e) = spans[i];
            var crossesBoundary = s < boundary && e > boundary;
            crosses.Add(crossesBoundary);
            if (start < 0 && s >= boundary) start = i;
        }
        if (start < 0) start = ids.Count;
        return (ids, start, crosses);
    }

    // ── 5. Reading one row by one forward pass ──────────────────────────────
    object ReadRow(LlmModel m, string stateName, string viewName,
        string rowId, string prompt, string chosen, bool inTraining)
    {
        var built = viewName == "exact" ? BuildExact(prompt, chosen) : BuildJoint(prompt, chosen);
        var ids = built.Ids;
        if (built.ResponseStart <= 0 || built.ResponseStart >= ids.Count)
            throw new InvalidOperationException($"TTQ02_RESPONSE_SPAN_EMPTY:{rowId}:{viewName}");

        var input = new Tensor(
            ids.Select(id => (float)id).ToArray(),
            new TensorShape(1, ids.Count));
        var logits = m.Forward(input, training: false);
        forwards++;

        var width = logits.Shape.Dimensions[2];
        var positions = new List<object>();
        var correct = 0;
        var targets = 0;
        var terminalCorrect = false;

        for (var j = built.ResponseStart; j < ids.Count; j++)
        {
            // For a target at position j the predicting row is j-1. The row after the end
            // of the sequence does not become a new target.
            var predictingRow = j - 1;
            var gold = ids[j];
            var best = 0;
            var bestValue = float.NegativeInfinity;
            for (var v = 0; v < width; v++)
            {
                var value = logits.Data[predictingRow * width + v];
                // A tie is resolved in favour of the smallest token identifier.
                if (value > bestValue) { bestValue = value; best = v; }
            }

            var goldLogit = logits.Data[predictingRow * width + gold];
            var above = 0;
            var ties = 0;
            for (var v = 0; v < width; v++)
            {
                var value = logits.Data[predictingRow * width + v];
                if (value > goldLogit) above++;
                else if (value == goldLogit && v != gold) ties++;
            }

            var isTerminal = j == ids.Count - 1;
            var hit = best == gold;
            if (hit) correct++;
            targets++;
            if (isTerminal) terminalCorrect = hit;

            positions.Add(new
            {
                target_index = j,
                predicting_row = predictingRow,
                is_terminal = isTerminal,
                crosses_prompt_boundary = built.Crosses[j],
                gold_token_id = gold,
                gold_token_text = tokenizer.Decode(new List<int> { gold }),
                predicted_token_id = best,
                predicted_token_text = tokenizer.Decode(new List<int> { best }),
                correct = hit,
                gold_rank = above + 1,
                strict_rank_ties = ties
            });
        }

        return new
        {
            state = stateName,
            view = viewName,
            row = rowId,
            in_training = inTraining,
            prompt,
            chosen,
            sequence_length = ids.Count,
            response_start = built.ResponseStart,
            response_targets = targets,
            correct_tokens = correct,
            terminal_correct = terminalCorrect,
            boundary_crossing_tokens = built.Crosses.Count(c => c),
            positions
        };
    }

    List<object> Panel(LlmModel m, string stateName)
    {
        var result = new List<object>();
        foreach (var view in new[] { "exact", "joint" })
            foreach (var (id, prompt, chosen, inTraining) in rows)
                result.Add(ReadRow(m, stateName, view, id, prompt, chosen, inTraining));
        return result;
    }

    // ── 6. BEFORE training ──────────────────────────────────────────────────
    Say("панель ДО обучения на W0");
    var before = Panel(model, "W0");

    // ── 7. Real training repeated after the original ────────────────────────
    Say($"обучение: до {MaxAcquireUpdates} настоящих SFT-обновлений, скорость {AcquireLearningRate}");
    var trainer = new Trainer(new TrainingConfig
    {
        BatchSize = 1,
        SeqLen = 2048,
        WarmupSteps = 0,
        TotalSteps = MaxAcquireUpdates,
        MaxLr = AcquireLearningRate,
        MinLr = AcquireLearningRate,
        GradAccumSteps = 1,
        GradClipNorm = 1f,
        WeightDecay = 0.01f
    });
    var optimizer = new AdamW(0.9f, 0.95f, 0.01f, 1e-8f);
    var correctIds = tokenizer.Encode(trainPrompt + "\n" + trainChosen);

    var losses = new List<float>();
    var progress = new List<object>();
    var trainWatch = Stopwatch.StartNew();
    for (var i = 0; i < MaxAcquireUpdates; i++)
    {
        losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, correctIds, 1f));
        updates++;
        if ((i + 1) % AcquireCheckEvery != 0) continue;

        // A bounded stop by the declared criterion of mastery, as in the original.
        // The original trains on the joint text, but it reads the STOP CRITERION by the exact
        // DPO formatting (the answer mask from DpoVectorBatch). The first version of this host
        // wrongly read the criterion by the joint formatting and therefore stopped
        // at 10 updates instead of 60; the divergence was caught by the comparison with the saved
        // result of the original. Here the formatting of the original is restored.
        var probe = (dynamic)ReadRow(model, "Wtrained", "exact", "T1", trainPrompt, trainChosen, true);
        progress.Add(new
        {
            update = i + 1,
            loss = losses[^1],
            t1_correct_tokens = (int)probe.correct_tokens,
            t1_targets = (int)probe.response_targets,
            t1_terminal_correct = (bool)probe.terminal_correct
        });
        Say($"обновление {i + 1}: потеря={losses[^1]:F6} T1={(int)probe.correct_tokens}/{(int)probe.response_targets}");
        if ((int)probe.correct_tokens == (int)probe.response_targets) break;
    }
    trainWatch.Stop();
    var digestTrained = StateDigest(model);
    Say($"обучение завершено: {updates} обновлений, отпечаток состояния {digestTrained[..16]}");

    if (string.Equals(digestTrained, digestW0, StringComparison.Ordinal))
        throw new InvalidOperationException("TTQ02_TRAINING_DID_NOT_CHANGE_STATE");

    // ── 8. AFTER training and the comparison with the saved original ────────
    Say("панель ПОСЛЕ обучения");
    var after = Panel(model, "Wtrained");
    Say("панель сохранённого оригиналом состояния Wauth");
    var saved = Panel(authModel, "Wauth");

    // ── 9. An independent comparison of the oracle without a repeated model call ──
    // We check that the terminal position and the answer mask are given rightly: the length
    // of the answer matches the number of targets, the terminal target is the last one.
    var oracleProblems = new List<string>();
    foreach (var record in before.Concat(after).Concat(saved))
    {
        dynamic r = record;
        int length = r.sequence_length;
        int start = r.response_start;
        int targets = r.response_targets;
        if (targets != length - start)
            oracleProblems.Add($"{r.state}/{r.view}/{r.row}: целей {targets}, ожидалось {length - start}");
        var terminals = 0;
        foreach (var position in r.positions)
        {
            dynamic p = position;
            if ((bool)p.is_terminal)
            {
                terminals++;
                if ((int)p.target_index != length - 1)
                    oracleProblems.Add($"{r.state}/{r.view}/{r.row}: терминальная позиция не последняя");
            }
            if ((int)p.predicting_row != (int)p.target_index - 1)
                oracleProblems.Add($"{r.state}/{r.view}/{r.row}: строка предсказания не j-1");
        }
        if (terminals != 1)
            oracleProblems.Add($"{r.state}/{r.view}/{r.row}: терминальных позиций {terminals}");
    }

    // ── 10. The outcome of the qualification ────────────────────────────────
    Dictionary<string, dynamic> Index(List<object> panel, string view) =>
        panel.Where(x => (string)((dynamic)x).view == view)
             .ToDictionary(x => (string)((dynamic)x).row, x => (dynamic)x);

    var exactBefore = Index(before, "exact");
    var exactAfter = Index(after, "exact");
    var exactSaved = Index(saved, "exact");

    var terminalHits = 0;
    var qualificationRows = new List<object>();
    foreach (var (id, _, _, inTraining) in rows)
    {
        var b = exactBefore[id];
        var a = exactAfter[id];
        var s = exactSaved[id];
        bool terminal = a.terminal_correct;
        int correctBefore = b.correct_tokens;
        int correctAfter = a.correct_tokens;
        var notWorse = correctAfter >= correctBefore - 1;
        if (terminal && notWorse) terminalHits++;
        qualificationRows.Add(new
        {
            row = id,
            in_training = inTraining,
            w0_correct = correctBefore,
            trained_correct = correctAfter,
            saved_auth_correct = (int)s.correct_tokens,
            targets = (int)a.response_targets,
            w0_terminal_correct = (bool)b.terminal_correct,
            trained_terminal_correct = terminal,
            saved_auth_terminal_correct = (bool)s.terminal_correct,
            not_worse_than_w0_by_more_than_one = notWorse,
            zero_to_zero = correctBefore == 0 && correctAfter == 0
        });
    }

    var qualified = terminalHits >= 2;
    var reproduced = rows.All(r =>
        (int)exactAfter[r.Id].correct_tokens == (int)exactSaved[r.Id].correct_tokens);

    var metrics = new
    {
        experiment = "DPO-TERMINAL-TARGET-QUALIFIED-02",
        training_repeated_as_in_original = true,
        card_declared_frozen_reader = true,
        override_reason = "Стоячее правило Любы: ни один эксперимент не разрешается без обучения; "
            + "при его отсутствии обучение повторяется как в оригинале.",
        updates_performed = updates,
        learning_rate = AcquireLearningRate,
        max_updates = MaxAcquireUpdates,
        forwards_performed = forwards,
        training_ms = trainWatch.Elapsed.TotalMilliseconds,
        state_digest_w0 = digestW0,
        state_digest_trained = digestTrained,
        state_digest_saved_auth = digestAuth,
        trained_state_differs_from_w0 = true,
        trained_state_equals_saved_auth = string.Equals(digestTrained, digestAuth, StringComparison.Ordinal),
        exact_view_reproduces_saved_auth_counts = reproduced,
        terminal_qualification_rows = terminalHits,
        primary_qualification_passed = qualified,
        oracle_problems = oracleProblems,
        losses_first = losses.Count > 0 ? losses[0] : (float?)null,
        losses_last = losses.Count > 0 ? losses[^1] : (float?)null,
        rows = qualificationRows
    };

    File.WriteAllText(Path.Combine(ResultRoot, "input-manifest.json"),
        JsonSerializer.Serialize(new { inputs = manifestRows, host = Host, result_root = ResultRoot }, json));
    File.WriteAllText(Path.Combine(ResultRoot, "per-position.json"),
        JsonSerializer.Serialize(new { before, after, saved_auth = saved }, json));
    File.WriteAllText(Path.Combine(ResultRoot, "training-progress.json"),
        JsonSerializer.Serialize(new { losses, progress }, json));
    File.WriteAllText(Path.Combine(ResultRoot, "metrics.json"),
        JsonSerializer.Serialize(metrics, json));

    Say($"квалификация: терминальных строк {terminalHits}/3, пройдено={qualified}");
    Say($"воспроизводимость против сохранённого оригинала: {reproduced}");
    if (oracleProblems.Count > 0)
        Say($"ВНИМАНИЕ: расхождений оракула {oracleProblems.Count}");

    WriteStatus("TERMINAL_OK", null, qualified ? "qualified" : "not_qualified");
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
