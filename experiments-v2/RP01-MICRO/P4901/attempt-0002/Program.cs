// The workflow of experiment P49-PRIMARY-01, subcase P49.1, check profile D02.
//
// ===================== THE SECOND ATTEMPT, 9 November 2026 =========================
// A copy of the file of the first attempt experiments-v2/RP01-MICRO/P4901/Program.cs
// (SHA256 of the first attempt: 74074c5b1d3a97cb...). The file of the first attempt is not changed
// by a byte. This copy has exactly five edits, and all of them are listed here:
//
//   (1) The order of the backward pass is chosen by the fourth argument of the launch
//       (--backward=inplace | --backward=prestep) and is passed into the network. Without
//       the fourth argument the process refuses to work: the mode must be
//       named explicitly so that "before" and "after" cannot be confused.
//   (2) The reference to the native source 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
//       is updated to the live value: after the first attempt this file was
//       CORRECTED (the derivatives are moved to the state before the step), so the old
//       reference no longer matches and would stop the run with code 5. The former
//       value is kept next to it and is written into source-hashes.json.
//   (3) The chosen mode is written into source-hashes.json, metrics.json and status.json.
//   (4) Next to the fields of the verdict the expression from which they are received is written,
//       so that no field of the verdict can be read as a constant.
//   (5) The mode --oracle is added: an independent check of the derivative (see
//       src/DerivativeOracle.cs). The training is not performed in this mode.
//
// The measuring part (the panel, the ceilings, gained/lost, the guard, the budget) is not
// changed: "before" and "after" must be counted by one and the same measure.
// =============================================================================
//
// WHAT WE CHECK IN PLAIN WORDS. A small network learns to guess which step
// of a C# method goes after the current one (for example, after a check for an empty
// value a return goes). First it is taught on one group of files (project A,
// files f1 and f2): this is the "warm preparation". Then two identical networks are taken and
// both are given the same short training on a NEW group of files (project B,
// files f3 and f4). One network begins from a clean sheet (arm A), the other from
// the warm state (arm B). The question: does a warm beginning give an advantage on
// the new material, and how much the warm beginning itself really costs.
//
// THE ONLY DIFFERENCE OF THE ARMS is the initial weights. The code of the training, the data, the order
// of the examples, the learning rate, the number of updates and the panel of questions are the same.
//
// THE BUDGET SET BY THE CARD AND NOT EXCEEDED:
//   600 updates of the preparation (100 passes over 6 pairs of files f1/f2)
//  + 60 updates of arm A (10 passes over 6 pairs of files f3/f4)
//  + 60 updates of arm B (10 passes over 6 pairs of files f3/f4)
//  = exactly 720 updates.
//   The panel of 16 questions is taken at 4 points = exactly 64 prediction calls.
//
// THE LESSON OF THE PAST EXPERIMENT, TAKEN INTO ACCOUNT HERE FROM THE VERY BEGINNING. The previous experiment twice
// lost its result at writing the final JSON because the values of the loss became
// non-numeric. Here: (1) the weights of every state are written to the disk at once, as
// soon as they are received, and BEFORE any writing of the measurements; (2) the serialization is set to
// named literals, so a non-numeric value is written as "NaN",
// "Infinity", "-Infinity", and does not break the writing and does not turn into a zero;
// (3) the soundness of the numbers is measured and recorded by a separate mark;
// (4) if the states already lie on the disk, the training is not repeated.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace P4901Experiment;

// A file of the training set: what it is and which sequence of steps it has.
internal sealed record TrainFile(string FileId, string ProjectId, int[] Tokens);

// One training pair "current step → next step" inside one file.
internal sealed record TrainPair(string FileId, string ProjectId, int PositionInFile, int Current, int Next);

// One row of the panel of questions.
internal sealed record PanelRow(
    string RowId,     // the unique name of the row
    string Kind,      // TRAIN_CONTROL is a control from the training set; EXAM is an independent exam
    string Group,     // WARM_SET (f1/f2) | NEW_SET (f3/f4) | EXAM
    string Overlap,   // OLD_ONLY | NEW_ONLY | CONFLICT is the intersection of the inputs of the two sets
    string ProjectId,
    string SourceId,
    int Input,
    int Gold);

// The actual answer of the network to one row of the panel.
internal sealed record PanelAnswer(
    string RowId, string Kind, string Group, string Overlap,
    string ProjectId, string SourceId,
    int Input, string InputName, int Gold, string GoldName,
    int Actual, string ActualName, bool Correct,
    double Loss, double GoldProbability, double AnswerProbability, bool LogitsFinite);

// The ceilings set by the composition of the panel itself and not by the quality of the model.
internal sealed record Ceiling(
    string Scope, int Rows,
    int ConstantBestCorrect, int ConstantBestToken, string ConstantBestTokenName, double ConstantShare,
    int InputFunctionBestCorrect, double InputFunctionShare);

// The cost of one stage.
internal sealed record StageCost(double WallMs, double CpuMs, long AllocatedBytes, long Updates);

// The saved configuration of the warm state.
internal sealed class WarmConfig
{
    public string model { get; set; }
    public int vocab_size { get; set; }
    public int hidden_size { get; set; }
    public double learning_rate { get; set; }
    public int seed { get; set; }
    public int warm_epochs { get; set; }
    public int warm_pairs_per_epoch { get; set; }
    public int warm_updates_total { get; set; }
    public string[] warm_files { get; set; }
    public string[] warm_pair_sequence { get; set; }
    public string pair_order_rule { get; set; }
    public string project_conditioning { get; set; }
}

// The saved warm state as a whole.
internal sealed class WarmArtifact
{
    public string experiment { get; set; }
    public string subcase { get; set; }
    public string created_utc { get; set; }
    public string recipe_fingerprint { get; set; }
    public WarmConfig config { get; set; }
    public long setup_updates_performed { get; set; }
    public int weight_count { get; set; }
    public string weights_sha256 { get; set; }
    public string weights_base64 { get; set; }
    public bool weights_all_finite { get; set; }
    public double[] first_eight_weights_readable { get; set; }
    public string source_probe_file { get; set; }
    public string source_probe_sha256 { get; set; }
    public string note { get; set; }
}

internal static class Program
{
    // ── The configuration assigned by the card. The performer does not change it. ─────────
    private const int   VocabSize     = 22;   // the shape 22 → 32 → 22
    private const int   HiddenSize    = 32;
    private const float LearningRate  = 0.05f;
    private const int   Seed          = 42;
    private const int   WarmEpochs    = 100;  // the preparation: 100 × 6 = 600 updates
    private const int   NewEpochs     = 10;   // every arm: 10 × 6 = 60 updates
    private const int   ExpectedUpdates = 720;
    private const int   ExpectedReadouts = 64;

    // The closed vocabulary of the set SEQ-CODE: six steps of a method. The other 16 places
    // of the vocabulary of the model are not used: these are the "zero coordinates".
    private static readonly string[] PredicateNames =
        { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

    // The preparation: only files f1 and f2 (project A).
    private static readonly TrainFile[] WarmFiles =
    {
        new("f1", "A", new[] { 0, 1, 0, 1 }),
        new("f2", "A", new[] { 2, 3, 2, 3 }),
    };

    // The new training: only files f3 and f4 (project B).
    private static readonly TrainFile[] NewFiles =
    {
        new("f3", "B", new[] { 0, 3, 0, 3 }),
        new("f4", "B", new[] { 4, 5, 4, 5 }),
    };

    // The independent exam: four rows from separate files t1..t4, which do not
    // take part in the training. The right answers are set by the card of the set.
    private static readonly (string RowId, string SourceId, string ProjectId, int Input, int Gold)[] ExamSpecs =
    {
        ("e-t1", "t1", "A", 0, 1),
        ("e-t2", "t2", "A", 2, 3),
        ("e-t3", "t3", "B", 0, 3),
        ("e-t4", "t4", "B", 4, 5),
    };

    // The product sources from which the copy originates. They are compared before the first
    // call of the mechanism.
    private static readonly (string Relative, string Sha256)[] SourcePins =
    {
        // EDIT (2) of the second attempt: the live value of the native source on 9 November
        // 2026. The former value of the reference of the first attempt
        // 5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521 —
        // no longer matches because this file was corrected after the first
        // attempt: the derivatives are moved to the state before the step.
        ("35.ExperimentsV2/Core/ProbeNeuralNetwork.cs",
         "0c00ea617bcfa6a66981d547cad8c8bf62ebe836b29698a4115283bb599b0e02"),
        // The second source did not change: the reference of the first attempt is in force as it is.
        ("35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs",
         "7ac204a73c69fd44b7274d20d9f98705a98b5b374819fb4f2261e5331ce8e3c6"),
    };

    // The former reference of the first attempt is kept so that the divergence of the references is
    // visible in the raw data and not only in the text of the report.
    private const string PreviousProbePin =
        "5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521";

    // EDIT (1) of the second attempt: the chosen order of the backward pass for the whole
    // run. It is filled in Main from the fourth argument before the first network is created.
    private static bool PreStepDerivatives;

    // The human name of the chosen mode for the record in the raw data and the report.
    private static string BackwardOrderName => PreStepDerivatives ? "prestep" : "inplace";

    // Non-numeric values (NaN, infinities) are written as named
    // literals and do not break the writing and do not turn into zeros: what is unmeasured and
    // spoiled must be visible.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    private static int Main(string[] args)
    {
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* not critical */ }

        // EDIT (5) of the second attempt: a separate mode of an independent check
        // of the derivative. There is no training and no writing of states in it, so it is handled
        // before the other arguments are checked.
        if (args.Length >= 1 && args[0] == "--oracle")
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("режиму --oracle нужен каталог для записи результата проверки");
                return 2;
            }
            return DerivativeOracle.Run(args[1]);
        }

        if (args.Length < 4)
        {
            Console.Error.WriteLine("нужны четыре аргумента: каталог результатов, корень репозитория, общий каталог состояний, --backward=inplace|prestep");
            return 2;
        }

        // EDIT (1) of the second attempt: the mode must be named explicitly by a word.
        // There is deliberately no silent default value here: otherwise "before" and
        // "after" can be confused and it will not be noticed in the raw data.
        switch (args[3])
        {
            case "--backward=inplace": PreStepDerivatives = false; break;
            case "--backward=prestep": PreStepDerivatives = true;  break;
            default:
                Console.Error.WriteLine($"неизвестный порядок обратного прохода: {args[3]}; допустимо --backward=inplace или --backward=prestep");
                return 2;
        }
        Console.WriteLine($"порядок обратного прохода: {BackwardOrderName}" +
                          (PreStepDerivatives
                              ? " — все производные считаются из состояния ДО шага (правильный порядок)"
                              : " — производная читает уже обновлённый вес (прежний порядок первой попытки)"));

        var resultRoot = args[0];
        var repoRoot   = args[1];
        var sharedRoot = args[2];
        Directory.CreateDirectory(resultRoot);
        Directory.CreateDirectory(sharedRoot);
        var stateDir = Path.Combine(resultRoot, "state");
        Directory.CreateDirectory(stateDir);

        var totalWatch = Stopwatch.StartNew();
        var startedUtc = DateTime.UtcNow.ToString("o");

        try
        {
            return Run(resultRoot, repoRoot, sharedRoot, stateDir, totalWatch, startedUtc);
        }
        catch (Exception ex)
        {
            // A late failure does not zero the updates already performed and the states already
            // saved: it is recorded as it is, with an exit code.
            Console.Error.WriteLine("СБОЙ: " + ex);
            TryWriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment = "P49-PRIMARY-01",
                subcase = "P49.1",
                execution_status = "FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                started_utc = startedUtc,
                failed_utc = DateTime.UtcNow.ToString("o"),
                error_stage = "см. error_text",
                error_text = ex.ToString(),
                note = "Состояния весов, если они были получены, лежат в каталоге state и не потеряны.",
            });
            return 11;
        }
    }

    private static int Run(string resultRoot, string repoRoot, string sharedRoot, string stateDir,
                           Stopwatch totalWatch, string startedUtc)
    {
        // ── Step 1. A repeated comparison of the product sources BEFORE the first call
        //            of the mechanism: the fingerprints must match the pinned ones.
        var sourceHashes = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in SourcePins)
        {
            var full = Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            var actual = HashFile(full);
            var match = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            if (!match) allPinsMatch = false;
            sourceHashes.Add(new { file = relative, expected, actual, match });
            Console.WriteLine($"исходник {relative}: {(match ? "совпал" : "НЕ СОВПАЛ")} ({actual})");
        }
        WriteJson(Path.Combine(resultRoot, "source-hashes.json"), new
        {
            checked_before_first_model_call = true,
            pins = sourceHashes,
            all_match = allPinsMatch,
            // EDIT (3) of the second attempt: the mode of the run and the former reference of the first
            // attempt are written into the raw data and not only into the text of the report.
            attempt = "attempt-0002",
            backward_order = BackwardOrderName,
            backward_prestep_derivatives = PreStepDerivatives,
            previous_attempt_probe_pin = PreviousProbePin,
            previous_pin_still_matches_live_file = string.Equals(
                PreviousProbePin,
                HashFile(Path.Combine(repoRoot, "35.ExperimentsV2", "Core", "ProbeNeuralNetwork.cs")),
                StringComparison.OrdinalIgnoreCase),
        });
        if (!allPinsMatch)
        {
            Console.Error.WriteLine("ОСТАНОВКА: продуктовый исходник изменился после первого чтения");
            return 5;
        }

        // ── Step 2. Building the training pairs and the panel of questions. ─────────────────
        var warmPairs = BuildPairs(WarmFiles);   // 6 pairs of f1/f2
        var newPairs  = BuildPairs(NewFiles);    // 6 pairs of f3/f4
        var panel     = BuildPanel(warmPairs, newPairs);  // 12 controls + 4 exams

        Console.WriteLine();
        Console.WriteLine($"пар подготовки (f1,f2): {warmPairs.Count}; пар нового обучения (f3,f4): {newPairs.Count}; строк панели: {panel.Count}");

        // ── Step 3. The ceilings set by the composition of the set itself and not by the model. ────
        var ceilings = new List<Ceiling>
        {
            ComputeCeiling("panel_all_16",       panel),
            ComputeCeiling("train_controls_12",  panel.Where(r => r.Kind == "TRAIN_CONTROL")),
            ComputeCeiling("exam_4",             panel.Where(r => r.Kind == "EXAM")),
            ComputeCeiling("old_skill_warm_set_6", panel.Where(r => r.Group == "WARM_SET")),
            ComputeCeiling("new_skill_new_set_6",  panel.Where(r => r.Group == "NEW_SET")),
            ComputeCeiling("old_only_inputs",      panel.Where(r => r.Overlap == "OLD_ONLY")),
            ComputeCeiling("new_only_inputs",      panel.Where(r => r.Overlap == "NEW_ONLY")),
            ComputeCeiling("conflicting_inputs",   panel.Where(r => r.Overlap == "CONFLICT")),
        };
        foreach (var c in ceilings)
            Console.WriteLine($"потолок {c.Scope}: постоянный ответ {c.ConstantBestCorrect}/{c.Rows} ({Pct(c.ConstantShare)}, токен {c.ConstantBestTokenName}); любой ответ по входу {c.InputFunctionBestCorrect}/{c.Rows} ({Pct(c.InputFunctionShare)})");

        // ── Step 4. The initial state. This same state is the start of arm A. ─────
        var initialNet     = NewNet();
        var initialWeights = initialNet.SnapshotWeights();
        var initialHash    = HashWeights(initialWeights);
        WriteWeights(Path.Combine(stateDir, "s0-initial.bin"), initialWeights);   // saved BEFORE the measurements
        var panelInitial   = ReadPanel(initialNet, panel);

        Console.WriteLine();
        Console.WriteLine($"начальное состояние S0: отпечаток {initialHash}, весов {initialWeights.Length}");

        // ── Step 5. The warm state. If a suitable one is already saved, we take it
        //            and do NOT repeat a paid training.
        var warmJsonPath   = Path.Combine(sharedRoot, "warm.json");
        var warmConfig     = BuildWarmConfig(warmPairs);
        var recipeFinger   = Fingerprint(warmConfig, initialHash);
        var probeCopyNote  = SourcePins[0].Sha256;

        float[] warmWeights;
        string  warmHash;
        bool    warmReused;
        StageCost setupCost;

        var existing = TryLoadWarm(warmJsonPath, recipeFinger, initialWeights.Length);
        if (existing != null)
        {
            warmWeights = ToFloats(Convert.FromBase64String(existing.weights_base64));
            warmHash    = HashWeights(warmWeights);
            warmReused  = string.Equals(warmHash, existing.weights_sha256, StringComparison.OrdinalIgnoreCase);
            if (!warmReused)
            {
                Console.WriteLine("сохранённое тёплое состояние не прошло сверку отпечатка — подготовка выполняется заново");
            }
        }
        else
        {
            warmReused  = false;
            warmWeights = null;
            warmHash    = null;
        }

        if (warmReused)
        {
            Console.WriteLine($"тёплое состояние взято из {warmJsonPath} без повторного обучения; отпечаток {warmHash}");
            setupCost = new StageCost(double.NaN, double.NaN, 0, 0);
        }
        else
        {
            var warmTrainer = NewNet();
            var warmStartHash = HashWeights(warmTrainer.SnapshotWeights());
            if (!string.Equals(warmStartHash, initialHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("подготовка должна стартовать из того же S0, что и плечо A");

            var lossesSetup = new List<double>(WarmEpochs);
            var timed = Timed(() =>
            {
                for (int epoch = 0; epoch < WarmEpochs; epoch++)
                {
                    double sum = 0;
                    foreach (var p in warmPairs) sum += warmTrainer.TrainStep(p.Current, p.Next);
                    lossesSetup.Add(sum / warmPairs.Count);
                }
            });
            setupCost   = new StageCost(timed.WallMs, timed.CpuMs, timed.Alloc, warmTrainer.UpdateCount);
            warmWeights = warmTrainer.SnapshotWeights();
            warmHash    = HashWeights(warmWeights);

            // The weights go to the disk AT ONCE, before any writing of the measurements.
            WriteWeights(Path.Combine(stateDir, "s1-warm.bin"), warmWeights);
            WriteWeights(Path.Combine(sharedRoot, "warm.bin"), warmWeights);
            WriteWarmArtifact(warmJsonPath, recipeFinger, warmConfig, warmWeights, warmHash,
                              warmTrainer.UpdateCount, probeCopyNote);
            WriteJson(Path.Combine(resultRoot, "setup-losses.json"), new
            {
                stage = "warm_setup",
                epochs = WarmEpochs,
                pairs_per_epoch = warmPairs.Count,
                updates = warmTrainer.UpdateCount,
                mean_loss_per_epoch = lossesSetup.Select(Round).ToArray(),
            });
            Console.WriteLine($"подготовка выполнена: {warmTrainer.UpdateCount} обновлений, отпечаток {warmHash}");
        }

        if (!File.Exists(Path.Combine(stateDir, "s1-warm.bin")))
            WriteWeights(Path.Combine(stateDir, "s1-warm.bin"), warmWeights);

        // The panel on the warm state is taken from a RELOADED instance:
        // this at the same time proves that the weights are carried there and back exactly.
        var warmNet = NewNet();
        warmNet.LoadWeights(warmWeights);
        var warmRoundTripHash = HashWeights(warmNet.SnapshotWeights());
        var warmRoundTripOk   = string.Equals(warmRoundTripHash, warmHash, StringComparison.OrdinalIgnoreCase);
        var panelWarm = ReadPanel(warmNet, panel);

        // ── Step 6. The fitness of the warm start: the old skill BEFORE the intervention. ─
        var warmHealth     = NumericHealth(warmWeights);
        var oldSkillRows   = panelWarm.Where(a => a.Group == "WARM_SET").ToList();
        var oldSkillOk     = oldSkillRows.Count(a => a.Correct);
        var oldCeiling     = ceilings.First(c => c.Scope == "old_skill_warm_set_6");
        var warmConstant   = oldSkillRows.Select(a => a.Actual).Distinct().Count() == 1;
        var warmFinite     = warmWeights.All(float.IsFinite);
        var warmNonZero    = oldSkillOk > 0;                              // the literal criterion of the card
        var warmAboveFloor = oldSkillOk > oldCeiling.ConstantBestCorrect; // the strict criterion
        var warmQualified  = warmFinite && warmAboveFloor && !warmConstant;
        var invalidStart   = !warmQualified;

        Console.WriteLine();
        Console.WriteLine($"старый навык тёплого состояния до вмешательства: {oldSkillOk} из {oldSkillRows.Count}" +
                          $" (потолок постоянного ответа {oldCeiling.ConstantBestCorrect}); числа исправны: {warmFinite};" +
                          $" ответ постоянный: {warmConstant}; пригодность: {(warmQualified ? "ПРИГОДНО" : "INVALID_START")}");

        // ── Step 7. Arm A, from the original untrained model. ──────────────────
        var armA = NewNet();
        var armAStartHash = HashWeights(armA.SnapshotWeights());
        var lossesA = new List<double>(NewEpochs);
        var timedA = Timed(() =>
        {
            for (int epoch = 0; epoch < NewEpochs; epoch++)
            {
                double sum = 0;
                foreach (var p in newPairs) sum += armA.TrainStep(p.Current, p.Next);
                lossesA.Add(sum / newPairs.Count);
            }
        });
        var armAWeights = armA.SnapshotWeights();
        var armAHash    = HashWeights(armAWeights);
        WriteWeights(Path.Combine(stateDir, "arm-A-after.bin"), armAWeights);   // at once to the disk
        var panelA = ReadPanel(armA, panel);
        var costA  = new StageCost(timedA.WallMs, timedA.CpuMs, timedA.Alloc, armA.UpdateCount);

        // ── Step 8. Arm B, from the warm state. ────────────────────────────
        var armB = NewNet();
        armB.LoadWeights(warmWeights);
        var armBStartHash = HashWeights(armB.SnapshotWeights());
        var lossesB = new List<double>(NewEpochs);
        var timedB = Timed(() =>
        {
            for (int epoch = 0; epoch < NewEpochs; epoch++)
            {
                double sum = 0;
                foreach (var p in newPairs) sum += armB.TrainStep(p.Current, p.Next);
                lossesB.Add(sum / newPairs.Count);
            }
        });
        var armBWeights = armB.SnapshotWeights();
        var armBHash    = HashWeights(armBWeights);
        WriteWeights(Path.Combine(stateDir, "arm-B-after.bin"), armBWeights);   // at once to the disk
        var panelB = ReadPanel(armB, panel);
        var costB  = new StageCost(timedB.WallMs, timedB.CpuMs, timedB.Alloc, armB.UpdateCount);

        WriteJson(Path.Combine(stateDir, "hashes.json"), new
        {
            s0_initial = initialHash,
            s1_warm = warmHash,
            warm_round_trip = warmRoundTripHash,
            warm_round_trip_matches = warmRoundTripOk,
            arm_A_start = armAStartHash,
            arm_A_after = armAHash,
            arm_B_start = armBStartHash,
            arm_B_after = armBHash,
            weight_count = armAWeights.Length,
        });

        // ── Step 9. The protection from an empty run. ─────────────────────────────────
        var totalUpdates   = (warmReused ? 0 : setupCost.Updates) + costA.Updates + costB.Updates;
        // The counter of presentations is taken from the networks themselves and not from the length of the lists:
        // this is a proof that the forward pass was called exactly 64 times.
        var totalReadouts  = initialNet.ReadoutCount + warmNet.ReadoutCount + armA.ReadoutCount + armB.ReadoutCount;
        var panelRowsRead  = (long)(panelInitial.Count + panelWarm.Count + panelA.Count + panelB.Count);
        var guard = new List<(string Check, bool Ok, string Detail)>
        {
            ("подготовка выполнила ровно 600 обновлений либо честно переиспользована",
             warmReused || setupCost.Updates == WarmEpochs * warmPairs.Count,
             warmReused ? "переиспользовано сохранённое состояние, 0 новых обновлений" : $"{setupCost.Updates}"),
            ("плечо A выполнило ровно 60 обновлений", costA.Updates == NewEpochs * newPairs.Count, $"{costA.Updates}"),
            ("плечо B выполнило ровно 60 обновлений", costB.Updates == NewEpochs * newPairs.Count, $"{costB.Updates}"),
            ("суммарный бюджет обновлений не превышен",
             totalUpdates <= ExpectedUpdates, $"{totalUpdates} из {ExpectedUpdates}"),
            ("панель предъявлена ровно 64 раза по счётчику самих сетей", totalReadouts == ExpectedReadouts, $"{totalReadouts}"),
            ("счётчик сетей совпал с числом записанных строк панели", totalReadouts == panelRowsRead, $"{totalReadouts} и {panelRowsRead}"),
            ("плечо A стартовало из исходного S0", string.Equals(armAStartHash, initialHash, StringComparison.OrdinalIgnoreCase), armAStartHash),
            ("плечо B стартовало из тёплого состояния", string.Equals(armBStartHash, warmHash, StringComparison.OrdinalIgnoreCase), armBStartHash),
            ("перенос тёплых весов туда и обратно точен", warmRoundTripOk, warmRoundTripHash),
            ("состояние плеча A изменилось обучением", !string.Equals(armAHash, initialHash, StringComparison.OrdinalIgnoreCase), armAHash),
            ("состояние плеча B изменилось обучением", !string.Equals(armBHash, warmHash, StringComparison.OrdinalIgnoreCase), armBHash),
            ("состав панели одинаков во всех четырёх точках",
             SamePanelShape(panelInitial, panelWarm) && SamePanelShape(panelInitial, panelA) && SamePanelShape(panelInitial, panelB),
             $"{panel.Count} строк"),
        };
        var guardOk = guard.All(g => g.Ok);
        foreach (var g in guard)
            Console.WriteLine($"{(g.Ok ? "ok " : "СБОЙ")} — {g.Check}: {g.Detail}");

        // ── Step 10. The raw data. The weights are already on the disk, now the measurements. ────────
        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            experiment = "P49-PRIMARY-01", subcase = "P49.1", domain_profile = "D02",
            started_utc = startedUtc,
            fixture = "SEQ-CODE, подготовка только f1/f2, новое обучение только f3/f4",
            vocabulary = PredicateNames.Select((n, i) => new { token = i, name = n }).ToArray(),
            unused_vocabulary_slots = Enumerable.Range(PredicateNames.Length, VocabSize - PredicateNames.Length).ToArray(),
            project_conditioning = "отсутствует: вход модели — только текущий шаг, метка проекта хранится как происхождение строки",
            warm_pairs = warmPairs.Select(p => Describe(p)).ToArray(),
            new_pairs  = newPairs.Select(p => Describe(p)).ToArray(),
            panel = panel.Select(r => new
            {
                r.RowId, r.Kind, r.Group, r.Overlap, r.ProjectId, r.SourceId,
                input = r.Input, input_name = TokenName(r.Input),
                gold = r.Gold, gold_name = TokenName(r.Gold),
            }).ToArray(),
            ceilings,
            s0_initial = new { hash = initialHash, numeric_health = NumericHealth(initialWeights) },
            panel_at_initial = panelInitial,
            s1_warm = new
            {
                hash = warmHash,
                reused_from_disk = warmReused,
                numeric_health = warmHealth,
                round_trip_ok = warmRoundTripOk,
            },
            panel_at_warm = panelWarm,
            warm_qualification = new
            {
                old_skill_rows = oldSkillRows.Count,
                old_skill_correct = oldSkillOk,
                constant_answer_ceiling = oldCeiling.ConstantBestCorrect,
                literal_card_criterion_nonzero_old_skill = warmNonZero,
                strict_criterion_above_constant_ceiling = warmAboveFloor,
                answers_are_a_single_constant = warmConstant,
                weights_all_finite = warmFinite,
                qualified = warmQualified,
                verdict = warmQualified ? "WARM_START_QUALIFIED" : "INVALID_START",
                budget_note = "При INVALID_START подготовка НЕ увеличивается с 600 до 6000: это прямой запрет карточки.",
            },
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            single_factor = "начальное состояние весов; код обучения, данные, порядок, скорость обучения и число обновлений одинаковы",
            arm_A = new
            {
                description = "старт из исходной необученной модели (S0, seed 42)",
                start_hash = armAStartHash, after_hash = armAHash,
                updates = costA.Updates,
                mean_loss_per_epoch = lossesA.Select(Round).ToArray(),
                numeric_health_after = NumericHealth(armAWeights),
                cost = Describe(costA),
            },
            arm_B = new
            {
                description = "старт из тёплого состояния после 600 обновлений на f1/f2",
                start_hash = armBStartHash, after_hash = armBHash,
                updates = costB.Updates,
                mean_loss_per_epoch = lossesB.Select(Round).ToArray(),
                numeric_health_after = NumericHealth(armBWeights),
                cost = Describe(costB),
            },
            setup_cost_counted_separately = Describe(setupCost),
            setup_reused_from_disk = warmReused,
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            panel_at_arm_A_after = panelA,
            panel_at_arm_B_after = panelB,
        });

        // ── Step 11. The measurements M(D02). ─────────────────────────────────────────
        var points = new[]
        {
            ("initial",  panelInitial),
            ("warm",     panelWarm),
            ("A_after",  panelA),
            ("B_after",  panelB),
        };
        var scopes = new (string Name, Func<PanelAnswer, bool> Sel)[]
        {
            ("panel_all_16",          _ => true),
            ("train_controls_12",     a => a.Kind == "TRAIN_CONTROL"),
            ("exam_4",                a => a.Kind == "EXAM"),
            ("old_skill_warm_set_6",  a => a.Group == "WARM_SET"),
            ("new_skill_new_set_6",   a => a.Group == "NEW_SET"),
            ("old_only_inputs",       a => a.Overlap == "OLD_ONLY"),
            ("new_only_inputs",       a => a.Overlap == "NEW_ONLY"),
            ("conflicting_inputs",    a => a.Overlap == "CONFLICT"),
        };

        var accuracy = scopes.Select(s => new
        {
            scope = s.Name,
            rows = panel.Count(r => s.Sel(ToAnswerKey(r))),
            at_initial = Count(panelInitial, s.Sel),
            at_warm    = Count(panelWarm,    s.Sel),
            at_A_after = Count(panelA,       s.Sel),
            at_B_after = Count(panelB,       s.Sel),
            constant_answer_ceiling = ceilings.First(c => c.Scope == s.Name).ConstantBestCorrect,
            input_function_ceiling  = ceilings.First(c => c.Scope == s.Name).InputFunctionBestCorrect,
        }).ToArray();

        var gainedLostA = GainedLost(panelInitial, panelA);
        var gainedLostB = GainedLost(panelWarm, panelB);

        var allNewRows   = panelA.Count(a => a.Group == "NEW_SET" || (a.Kind == "EXAM" && a.ProjectId == "B"));
        var newTaskA     = panelA.Count(a => (a.Group == "NEW_SET" || (a.Kind == "EXAM" && a.ProjectId == "B")) && a.Correct);
        var newTaskB     = panelB.Count(a => (a.Group == "NEW_SET" || (a.Kind == "EXAM" && a.ProjectId == "B")) && a.Correct);

        var acquiredA = panelA.Select(a => a.Actual).Distinct().Count() > 1 && gainedLostA.Gained > 0;
        var acquiredB = panelB.Select(a => a.Actual).Distinct().Count() > 1 && gainedLostB.Gained > 0;

        // The training fitness and the outcome of the hypothesis come separately.
        string learningValidity;
        if (!guardOk)                       learningValidity = "INVALID_INCOMPLETE_COMPARISON";
        else if (invalidStart)              learningValidity = "INVALID_UNQUALIFIED_BEFORE";
        else if (!acquiredA && !acquiredB)  learningValidity = "INVALID_ZERO_TO_ZERO";
        else                                learningValidity = "VALID_FOR_NAMED_UNIT";

        string hypothesisStatus =
            learningValidity != "VALID_FOR_NAMED_UNIT" ? "OPEN"
            : newTaskB > newTaskA ? "SUPPORTED_FOR_NAMED_METRIC"
            : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        // EDIT (4) of the second attempt: next to every field of the verdict an
        // expression with the measured numbers substituted is written. There are no constants in the fields
        // of the verdict: only the actual counters of this run are substituted.
        var learningValidityExpression =
            $"guardOk={guardOk} (иначе INVALID_INCOMPLETE_COMPARISON); " +
            $"invalidStart={invalidStart} (иначе INVALID_UNQUALIFIED_BEFORE); " +
            $"приобретение A={acquiredA} B={acquiredB} (оба false -> INVALID_ZERO_TO_ZERO); " +
            $"иначе VALID_FOR_NAMED_UNIT -> {learningValidity}";
        var hypothesisStatusExpression =
            $"учебная пригодность = {learningValidity}; правильных на новом материале: " +
            $"B={newTaskB} против A={newTaskA} из {allNewRows}; сравнение B>A = {newTaskB > newTaskA} -> {hypothesisStatus}";

        var proc = Process.GetCurrentProcess();
        var metrics = new
        {
            experiment = "P49-PRIMARY-01",
            subcase = "P49.1 — тёплый старт при малом бюджете, с учётом цены подготовки",
            domain_profile = "D02 — распознавание структуры C#: какой шаг метода идёт следующим",
            domain = "Язык программирования (структура метода на C#)",
            fixture = "SEQ-CODE",
            executor_model = "Claude Opus 5 (claude-opus-5), режим сессии по умолчанию",
            reviewer_model = "не выполнялась",
            started_utc = startedUtc,
            finished_utc = DateTime.UtcNow.ToString("o"),

            execution_status = guardOk ? "COMPLETED" : "PARTIAL",
            learning_validity = learningValidity,
            hypothesis_status = hypothesisStatus,
            invalid_start = invalidStart,

            // EDITS (3) and (4) of the second attempt: the mode of the backward pass and the expressions
            // of the verdict are written next to the values.
            attempt = "attempt-0002",
            backward_order = BackwardOrderName,
            backward_prestep_derivatives = PreStepDerivatives,
            learning_validity_expression = learningValidityExpression,
            hypothesis_status_expression = hypothesisStatusExpression,

            budget = new
            {
                planned_setup_updates = WarmEpochs * warmPairs.Count,
                planned_arm_updates_each = NewEpochs * newPairs.Count,
                planned_total_updates = ExpectedUpdates,
                actual_setup_updates = warmReused ? 0 : setupCost.Updates,
                actual_arm_A_updates = costA.Updates,
                actual_arm_B_updates = costB.Updates,
                actual_total_updates = totalUpdates,
                planned_predict_calls = ExpectedReadouts,
                actual_predict_calls = totalReadouts,
                extra_operations_beyond_budget = "нет",
                setup_reused_without_retraining = warmReused,
            },

            cost_separately = new
            {
                preparation_of_warm_start = Describe(setupCost),
                new_training_arm_A = Describe(costA),
                new_training_arm_B = Describe(costB),
                note = "Стоимость подготовки записана отдельно и НЕ включена в стоимость нового обучения; " +
                       "экономию новых примеров нельзя приписывать бесплатной базе.",
            },

            accuracy_by_scope = accuracy,
            ceilings,

            constant_answer_check = points.Select(p => new
            {
                point = p.Item1,
                distinct_answers = p.Item2.Select(a => a.Actual).Distinct().OrderBy(x => x).ToArray(),
                is_single_constant = p.Item2.Select(a => a.Actual).Distinct().Count() == 1,
                correct_all_16 = p.Item2.Count(a => a.Correct),
                all_logits_finite = p.Item2.All(a => a.LogitsFinite),
            }).ToArray(),

            gained_and_lost = new
            {
                arm_A_from_initial = new { gained = gainedLostA.Gained, lost = gainedLostA.Lost, gained_rows = gainedLostA.GainedRows, lost_rows = gainedLostA.LostRows },
                arm_B_from_warm    = new { gained = gainedLostB.Gained, lost = gainedLostB.Lost, gained_rows = gainedLostB.GainedRows, lost_rows = gainedLostB.LostRows },
            },

            retention_immediately_after_intervention = new
            {
                measured_before_any_restoration = true,
                arm_B_old_skill_at_warm = panelWarm.Count(a => a.Group == "WARM_SET" && a.Correct),
                arm_B_old_skill_after   = panelB.Count(a => a.Group == "WARM_SET" && a.Correct),
                arm_B_old_only_inputs_at_warm = panelWarm.Count(a => a.Overlap == "OLD_ONLY" && a.Correct),
                arm_B_old_only_inputs_after   = panelB.Count(a => a.Overlap == "OLD_ONLY" && a.Correct),
                arm_A_old_only_inputs_after   = panelA.Count(a => a.Overlap == "OLD_ONLY" && a.Correct),
                note = "OLD_ONLY — входы, которые встречаются только в подготовке (f1/f2) и не встречаются в новом обучении (f3/f4). " +
                       "Это честная проверка сохранности старого навыка: новое обучение этих входов не касается.",
            },

            new_task_quality = new
            {
                rows = allNewRows,
                arm_A_correct = newTaskA,
                arm_B_correct = newTaskB,
                difference_B_minus_A = newTaskB - newTaskA,
            },

            refusals = new
            {
                count = 0,
                note = "Контракт отказа этому механизму не назначен: сеть всегда возвращает наибольший логит. " +
                       "Отдельно записано, были ли логиты числовыми: нечисловые логиты дают запасной ответ 0, и это видно в сыром протоколе.",
                non_finite_logit_rows = points.Select(p => new { point = p.Item1, rows = p.Item2.Count(a => !a.LogitsFinite) }).ToArray(),
            },

            resources = new
            {
                wall_ms_total = Round(totalWatch.Elapsed.TotalMilliseconds),
                cpu_ms_total_process = Round(proc.TotalProcessorTime.TotalMilliseconds),
                managed_heap_bytes_after = GC.GetTotalMemory(false),
                managed_heap_bytes_after_collect = GC.GetTotalMemory(true),
                process_peak_working_set_bytes = proc.PeakWorkingSet64,
                process_working_set_bytes = proc.WorkingSet64,
                gc_collections = new { gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2) },
                vram_bytes = (string)null,
                vram_note = "не измерено: вычисления только на процессоре, видеопамять не используется",
            },

            model_structure = new
            {
                shape = "22 → 32 → 22",
                layers_total = 3,
                layers_trainable = 3,
                layer_names = new[] { "embedding(22×32)", "linear+ReLU(32×32)", "linear(32×22)" },
                parameters_total = armAWeights.Length,
                parameters_trainable = armAWeights.Length,
                checkpoint_bytes = armAWeights.Length * sizeof(float),
                unit_levels = (string)null,
                flow_levels = (string)null,
                executed_depth = (string)null,
                unit_flow_note = "n/a: изолированный хозяин опыта вызывает скопированную сеть напрямую; " +
                                 "уровни ILogicalUnit/ILogicalFlow здесь не создаются и не исполняются.",
            },

            per_update_rates = new
            {
                setup_ms_per_update = warmReused ? (object)null : Round(setupCost.WallMs / Math.Max(1, setupCost.Updates)),
                arm_A_ms_per_update = Round(costA.WallMs / Math.Max(1, costA.Updates)),
                arm_B_ms_per_update = Round(costB.WallMs / Math.Max(1, costB.Updates)),
                note = "Это крайне короткие измерения; разница в доли миллисекунды не отличима от шума запуска и не объясняется причинно.",
            },

            state_hashes = new
            {
                s0_initial = initialHash, s1_warm = warmHash,
                arm_A_after = armAHash, arm_B_after = armBHash,
                warm_round_trip_ok = warmRoundTripOk,
            },

            continuation_completeness = new
            {
                claim = "для этого механизма весов достаточно для точного продолжения обучения",
                evidence_kind = "чтение кода копии, не измерение",
                mutable_state_fields = new[] { "_embed", "_w1", "_b1", "_w2", "_b2" },
                covered_by_snapshot_and_load = true,
                optimizer_moments = "отсутствуют",
                training_time_rng = "отсутствует: Random читается только в конструкторе",
                example_order = "жёстко задан, не перемешивается",
            },

            guard = guard.Select(g => new { check = g.Check, ok = g.Ok, detail = g.Detail }).ToArray(),
            guard_all_ok = guardOk,
        };

        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = "P49-PRIMARY-01", subcase = "P49.1", domain_profile = "D02",
            // EDITS (3) and (4) of the second attempt, the same fields as in metrics.json.
            attempt = "attempt-0002",
            backward_order = BackwardOrderName,
            backward_prestep_derivatives = PreStepDerivatives,
            execution_status = guardOk ? "COMPLETED" : "PARTIAL",
            learning_validity = learningValidity,
            learning_validity_expression = learningValidityExpression,
            hypothesis_status = hypothesisStatus,
            hypothesis_status_expression = hypothesisStatusExpression,
            invalid_start = invalidStart,
            total_updates = totalUpdates,
            total_predict_calls = totalReadouts,
            guard_all_ok = guardOk,
            started_utc = startedUtc,
            finished_utc = DateTime.UtcNow.ToString("o"),
            wall_ms_total = Round(totalWatch.Elapsed.TotalMilliseconds),
            artifacts = new[] { "before.json", "arms.json", "after.json", "metrics.json", "report.md",
                                "setup-losses.json", "source-hashes.json", "state/" },
        });

        // ── Step 12. The Russian report by the frame of the card. ────────────────────────
        var report = BuildReport(panel, panelInitial, panelWarm, panelA, panelB, ceilings,
                                 setupCost, costA, costB, warmReused, warmQualified, warmNonZero,
                                 warmAboveFloor, warmConstant, warmFinite, oldSkillOk, oldSkillRows.Count,
                                 learningValidity, hypothesisStatus, guardOk, gainedLostA, gainedLostB,
                                 newTaskA, newTaskB, allNewRows,
                                 totalUpdates, totalReadouts, proc, armAWeights.Length);
        File.WriteAllText(Path.Combine(resultRoot, "report.md"), report, new UTF8Encoding(false));

        // ── A short human output into the journal of the run. ─────────────────────
        Console.WriteLine();
        Console.WriteLine("ИТОГ");
        Console.WriteLine($"  исполнение: {(guardOk ? "COMPLETED" : "PARTIAL")}; учебная пригодность: {learningValidity}; гипотеза: {hypothesisStatus}");
        Console.WriteLine($"  вся панель 16: начало {panelInitial.Count(a => a.Correct)}, тёплое {panelWarm.Count(a => a.Correct)}, " +
                          $"плечо A после {panelA.Count(a => a.Correct)}, плечо B после {panelB.Count(a => a.Correct)}; " +
                          $"потолок постоянного ответа {ceilings.First(c => c.Scope == "panel_all_16").ConstantBestCorrect}");
        Console.WriteLine($"  новый материал ({allNewRows} строк): плечо A {newTaskA}, плечо B {newTaskB}");
        Console.WriteLine($"  старый навык только-подготовки: тёплое {panelWarm.Count(a => a.Overlap == "OLD_ONLY" && a.Correct)}," +
                          $" плечо B после {panelB.Count(a => a.Overlap == "OLD_ONLY" && a.Correct)}," +
                          $" плечо A после {panelA.Count(a => a.Overlap == "OLD_ONLY" && a.Correct)}");
        Console.WriteLine($"  обновлений всего {totalUpdates} из {ExpectedUpdates}; предъявлений панели {totalReadouts} из {ExpectedReadouts}");

        return guardOk ? 0 : 9;
    }

    // ── Building the data ────────────────────────────────────────────────────

    private static List<TrainPair> BuildPairs(TrainFile[] files)
    {
        var pairs = new List<TrainPair>();
        foreach (var f in files)
            for (int i = 0; i < f.Tokens.Length - 1; i++)
                pairs.Add(new TrainPair(f.FileId, f.ProjectId, i, f.Tokens[i], f.Tokens[i + 1]));
        return pairs;
    }

    private static List<PanelRow> BuildPanel(List<TrainPair> warmPairs, List<TrainPair> newPairs)
    {
        // Which inputs occur in the preparation and which in the new training.
        var warmInputs = warmPairs.Select(p => p.Current).ToHashSet();
        var newInputs  = newPairs.Select(p => p.Current).ToHashSet();

        string Overlap(int input) =>
            warmInputs.Contains(input) && newInputs.Contains(input) ? "CONFLICT"
            : warmInputs.Contains(input) ? "OLD_ONLY"
            : newInputs.Contains(input)  ? "NEW_ONLY"
            : "UNSEEN";

        var rows = new List<PanelRow>();
        foreach (var (p, group) in warmPairs.Select(p => (p, "WARM_SET")).Concat(newPairs.Select(p => (p, "NEW_SET"))))
            rows.Add(new PanelRow(
                $"c-{p.FileId}-p{p.PositionInFile + 1}", "TRAIN_CONTROL", group, Overlap(p.Current),
                p.ProjectId, p.FileId, p.Current, p.Next));

        foreach (var e in ExamSpecs)
            rows.Add(new PanelRow(e.RowId, "EXAM", "EXAM", Overlap(e.Input), e.ProjectId, e.SourceId, e.Input, e.Gold));

        return rows;
    }

    private static Ceiling ComputeCeiling(string scope, IEnumerable<PanelRow> source)
    {
        var rows = source.ToList();
        // The ceiling of a constant answer: the best share of a model that always answers
        // with one and the same token regardless of the question.
        int bestConstant = 0, bestToken = -1;
        for (int t = 0; t < VocabSize; t++)
        {
            int c = rows.Count(r => r.Gold == t);
            if (c > bestConstant) { bestConstant = c; bestToken = t; }
        }
        // The ceiling of any answer that depends only on the input: if one and the same
        // input occurs with different right answers, part of the rows is unreachable.
        int bestInputFn = rows.GroupBy(r => r.Input)
                              .Sum(g => g.GroupBy(r => r.Gold).Max(x => x.Count()));
        int n = Math.Max(1, rows.Count);
        return new Ceiling(scope, rows.Count, bestConstant, bestToken,
                           bestToken < 0 ? "нет" : TokenName(bestToken),
                           bestConstant / (double)n, bestInputFn, bestInputFn / (double)n);
    }

    // ── The work with the network ───────────────────────────────────────────────────────

    // EDIT (1) of the second attempt: the chosen order of the backward pass is passed
    // to every created network. All four networks of the run receive one and the same
    // mode, so arms A and B still differ only by the initial weights.
    private static ProbeNeuralNetworkCopy NewNet() => new(VocabSize, HiddenSize, LearningRate, Seed, PreStepDerivatives);

    private static List<PanelAnswer> ReadPanel(ProbeNeuralNetworkCopy net, List<PanelRow> panel)
    {
        var answers = new List<PanelAnswer>(panel.Count);
        foreach (var r in panel)
        {
            var (answer, loss, goldP, ansP, finite) = net.Readout(r.Input, r.Gold);
            answers.Add(new PanelAnswer(
                r.RowId, r.Kind, r.Group, r.Overlap, r.ProjectId, r.SourceId,
                r.Input, TokenName(r.Input), r.Gold, TokenName(r.Gold),
                answer, TokenName(answer), answer == r.Gold,
                Round(loss), Round(goldP), Round(ansP), finite));
        }
        return answers;
    }

    private static bool SamePanelShape(List<PanelAnswer> a, List<PanelAnswer> b)
        => a.Count == b.Count
        && a.Select(x => x.RowId).SequenceEqual(b.Select(x => x.RowId))
        && a.Select(x => x.Gold).SequenceEqual(b.Select(x => x.Gold))
        && a.Select(x => x.Kind).SequenceEqual(b.Select(x => x.Kind))
        && a.Select(x => x.RowId).Distinct().Count() == a.Count;

    private static (int Gained, int Lost, string[] GainedRows, string[] LostRows) GainedLost(
        List<PanelAnswer> before, List<PanelAnswer> after)
    {
        var map = before.ToDictionary(x => x.RowId);
        var gained = after.Where(x => !map[x.RowId].Correct && x.Correct).Select(x => x.RowId).ToArray();
        var lost   = after.Where(x => map[x.RowId].Correct && !x.Correct).Select(x => x.RowId).ToArray();
        return (gained.Length, lost.Length, gained, lost);
    }

    private static object Count(List<PanelAnswer> rows, Func<PanelAnswer, bool> sel)
    {
        var sub = rows.Where(sel).ToList();
        return new { correct = sub.Count(a => a.Correct), of = sub.Count };
    }

    // An auxiliary key: it allows applying the same selection to a row of the panel.
    private static PanelAnswer ToAnswerKey(PanelRow r)
        => new(r.RowId, r.Kind, r.Group, r.Overlap, r.ProjectId, r.SourceId,
               r.Input, TokenName(r.Input), r.Gold, TokenName(r.Gold),
               -1, "n/a", false, 0, 0, 0, true);

    // ── The warm state on the disk ────────────────────────────────────────────

    private static WarmConfig BuildWarmConfig(List<TrainPair> warmPairs) => new()
    {
        model = "ProbeNeuralNetworkCopy (построчная копия 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs)",
        vocab_size = VocabSize,
        hidden_size = HiddenSize,
        learning_rate = LearningRate,
        seed = Seed,
        warm_epochs = WarmEpochs,
        warm_pairs_per_epoch = warmPairs.Count,
        warm_updates_total = WarmEpochs * warmPairs.Count,
        warm_files = WarmFiles.Select(f => $"{f.FileId}/{f.ProjectId}:[{string.Join(",", f.Tokens)}]").ToArray(),
        warm_pair_sequence = warmPairs.Select(p => $"{p.FileId}:{p.Current}->{p.Next}").ToArray(),
        pair_order_rule = "фиксированный порядок f1,f2; внутри файла — соседние пары по возрастанию позиции",
        project_conditioning = "нет: вход модели — только текущий шаг; метка проекта хранится как происхождение строки",
    };

    private static string Fingerprint(WarmConfig c, string s0Hash)
    {
        var text = string.Join("|",
            c.model, c.vocab_size, c.hidden_size, c.learning_rate.ToString("R"), c.seed,
            c.warm_epochs, c.warm_pairs_per_epoch, c.warm_updates_total,
            string.Join(";", c.warm_files), string.Join(";", c.warm_pair_sequence),
            c.pair_order_rule, c.project_conditioning, s0Hash);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    private static WarmArtifact TryLoadWarm(string path, string expectedFingerprint, int expectedWeightCount)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var a = JsonSerializer.Deserialize<WarmArtifact>(File.ReadAllText(path), JsonOptions);
            if (a == null || a.weights_base64 == null) return null;
            if (!string.Equals(a.recipe_fingerprint, expectedFingerprint, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("сохранённое тёплое состояние не подходит: рецепт подготовки другой");
                return null;
            }
            if (a.weight_count != expectedWeightCount)
            {
                Console.WriteLine("сохранённое тёплое состояние не подходит: другое число весов");
                return null;
            }
            return a;
        }
        catch (Exception ex)
        {
            Console.WriteLine("сохранённое тёплое состояние прочитать не удалось: " + ex.Message);
            return null;
        }
    }

    private static void WriteWarmArtifact(string path, string fingerprint, WarmConfig config,
                                          float[] weights, string hash, long updates, string probeSha)
    {
        var bytes = ToBytes(weights);
        WriteJson(path, new WarmArtifact
        {
            experiment = "P49-PRIMARY-01",
            subcase = "P49.1",
            created_utc = DateTime.UtcNow.ToString("o"),
            recipe_fingerprint = fingerprint,
            config = config,
            setup_updates_performed = updates,
            weight_count = weights.Length,
            weights_sha256 = hash,
            weights_base64 = Convert.ToBase64String(bytes),
            weights_all_finite = weights.All(float.IsFinite),
            first_eight_weights_readable = weights.Take(8).Select(x => (double)x).ToArray(),
            source_probe_file = "35.ExperimentsV2/Core/ProbeNeuralNetwork.cs",
            source_probe_sha256 = probeSha,
            note = "Тёплое состояние после 600 обновлений на файлах f1/f2. Весов достаточно для точного " +
                   "продолжения: у механизма нет моментов оптимизатора и нет обращения к генератору " +
                   "случайных чисел во время обучения. Двоичная копия тех же байтов — рядом, warm.bin.",
        });
    }

    // ── The measurements and the writing ───────────────────────────────────────────────────

    private static (double WallMs, double CpuMs, long Alloc) Timed(Action body)
    {
        var cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        body();
        sw.Stop();
        var alloc1 = GC.GetAllocatedBytesForCurrentThread();
        var cpu1 = Process.GetCurrentProcess().TotalProcessorTime;
        return (sw.Elapsed.TotalMilliseconds, (cpu1 - cpu0).TotalMilliseconds, alloc1 - alloc0);
    }

    private static object Describe(StageCost c) => new
    {
        wall_ms = Round(c.WallMs),
        cpu_ms = Round(c.CpuMs),
        allocated_bytes = c.AllocatedBytes,
        updates = c.Updates,
    };

    private static object Describe(TrainPair p) => new
    {
        file = p.FileId, project = p.ProjectId, position = p.PositionInFile,
        current = p.Current, current_name = TokenName(p.Current),
        next = p.Next, next_name = TokenName(p.Next),
    };

    private static object NumericHealth(float[] w)
    {
        int nan = 0, posInf = 0, negInf = 0;
        double maxAbs = 0, sumAbs = 0;
        foreach (var v in w)
        {
            if (float.IsNaN(v)) { nan++; continue; }
            if (float.IsPositiveInfinity(v)) { posInf++; continue; }
            if (float.IsNegativeInfinity(v)) { negInf++; continue; }
            var a = Math.Abs((double)v);
            if (a > maxAbs) maxAbs = a;
            sumAbs += a;
        }
        int finite = w.Length - nan - posInf - negInf;
        return new
        {
            count = w.Length,
            nan, positive_infinity = posInf, negative_infinity = negInf,
            all_finite = nan + posInf + negInf == 0,
            max_abs_finite = Round(maxAbs),
            mean_abs_finite = finite > 0 ? Round(sumAbs / finite) : (object)null,
        };
    }

    private static string TokenName(int t)
        => t >= 0 && t < PredicateNames.Length ? PredicateNames[t] : $"НЕИСПОЛЬЗУЕМЫЙ_{t}";

    // A rounding that does not turn a non-numeric value into a number.
    private static double Round(double v) => double.IsFinite(v) ? Math.Round(v, 9) : v;

    private static string HashFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static byte[] ToBytes(float[] weights)
    {
        var bytes = new byte[weights.Length * sizeof(float)];
        Buffer.BlockCopy(weights, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] ToFloats(byte[] bytes)
    {
        var weights = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, weights, 0, weights.Length * sizeof(float));
        return weights;
    }

    private static string HashWeights(float[] weights)
        => Convert.ToHexString(SHA256.HashData(ToBytes(weights))).ToLowerInvariant();

    private static void WriteWeights(string path, float[] weights)
        => File.WriteAllBytes(path, ToBytes(weights));

    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions).Replace("\r\n", "\n");
        File.WriteAllText(path, json + "\n", new UTF8Encoding(false));
    }

    private static void TryWriteJson(string path, object value)
    {
        try { WriteJson(path, value); }
        catch (Exception ex) { Console.Error.WriteLine("не удалось записать " + path + ": " + ex.Message); }
    }

    // ── The Russian report ────────────────────────────────────────────────────────

    private static string BuildReport(
        List<PanelRow> panel,
        List<PanelAnswer> pInit, List<PanelAnswer> pWarm, List<PanelAnswer> pA, List<PanelAnswer> pB,
        List<Ceiling> ceilings, StageCost setup, StageCost costA, StageCost costB,
        bool warmReused, bool warmQualified, bool warmNonZero, bool warmAboveFloor,
        bool warmConstant, bool warmFinite, int oldSkillOk, int oldSkillRows,
        string learningValidity, string hypothesisStatus, bool guardOk,
        (int Gained, int Lost, string[] GainedRows, string[] LostRows) glA,
        (int Gained, int Lost, string[] GainedRows, string[] LostRows) glB,
        int newTaskA, int newTaskB, int newTaskRows,
        long totalUpdates, long totalReadouts, Process proc, int weightCount)
    {
        var all   = ceilings.First(c => c.Scope == "panel_all_16");
        var ctrl  = ceilings.First(c => c.Scope == "train_controls_12");
        var exam  = ceilings.First(c => c.Scope == "exam_4");
        var oldC  = ceilings.First(c => c.Scope == "old_skill_warm_set_6");
        var onlyC = ceilings.First(c => c.Scope == "old_only_inputs");

        int C(List<PanelAnswer> p, Func<PanelAnswer, bool> f) => p.Count(a => f(a) && a.Correct);
        int N(Func<PanelAnswer, bool> f) => pInit.Count(f);

        // The title is built by the actual numbers of the run and is not chosen in advance.
        string headline =
            learningValidity != "VALID_FOR_NAMED_UNIT"
                ? $"сравнение признано невалидным ({learningValidity}), учебная цель остаётся открытой"
            : newTaskB > newTaskA
                ? $"тёплый старт дал на новом материале {newTaskB} верных ответов против {newTaskA}, но сама подготовка стоила отдельных {setup.Updates} обновлений"
            : newTaskB < newTaskA
                ? $"тёплый старт на новом материале оказался хуже холодного: {newTaskB} верных ответов против {newTaskA}"
                : $"тёплый старт не изменил результат на новом материале: по {newTaskA} верных ответов у обоих плеч";

        var sb = new StringBuilder();
        sb.Append($"# P49-PRIMARY-01: {headline}\n");
        sb.Append("Домен: язык программирования — структура метода на C#, какой шаг идёт следующим (профиль проверки D02). ");
        sb.Append("Исполнитель: Claude Opus 5 (`claude-opus-5`), режим сессии по умолчанию.\n");
        sb.Append("Проверяющий: не выполнялась.\n");
        sb.Append($"execution_status: {(guardOk ? "COMPLETED" : "PARTIAL")}.\n");
        sb.Append($"learning_validity: {learningValidity}; единица — скопированная пробная сеть `ProbeNeuralNetworkCopy` формы 22→32→22; ");
        sb.Append("сырые показания до и после: `before.json` (точки «начало» и «тёплое») и `after.json` (точки «плечо A после» и «плечо B после»).\n");
        sb.Append($"hypothesis_status: {hypothesisStatus}; при невалидном сравнении остаётся OPEN.\n");
        sb.Append("Источники: карточка опыта `docs/plans/replanning-possible-diffs/experimets/cards/P49-probe-warm-start.md` (блок P49-PRIMARY-01), ");
        sb.Append("набор строк `35-P-fixture-packs.md` (раздел SEQ-CODE), контракт запуска `34-P-experiment-execution-contract.md`; ");
        sb.Append("сырые файлы — `before.json`, `arms.json`, `after.json`, `metrics.json`, `setup-losses.json`, каталог `state/`, общее тёплое состояние `../../shared/warm.json`; ");
        sb.Append("команда — `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/Run-Experiment.ps1`.\n");
        sb.Append($"Выполненные обновления: {totalUpdates}; предъявлений панели: {totalReadouts}. Ошибки сохранения не было.\n");
        sb.Append('\n');

        sb.Append("## Что меняли\n");
        sb.Append("Один фактор — **начальное состояние весов**. Исходный файл и метод: `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, метод `TrainStep`, ");
        sb.Append("а замысел тёплого старта — из `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs`. ");
        sb.Append("Опыт работает на построчной экспериментальной копии `src/ProbeNeuralNetworkCopy.cs`; продуктовые файлы не менялись.\n\n");
        sb.Append("Урок записывает навык прямо в пять массивов весов сети (вложение шагов, скрытый слой со смещением, выходной слой со смещением). ");
        sb.Append("Читает этот навык обычный потребитель — прямой проход сети, который по текущему шагу метода выдаёт самый вероятный следующий шаг. ");
        sb.Append("Правильный ответ в ответ модели не подставляется: ответ выбирается только по логитам, а правильный ответ нужен лишь для подсчёта потерь.\n\n");
        sb.Append("**A** — исходная необученная модель (зерно случайности 42). **B** — то же самое, но веса взяты из тёплого состояния, ");
        sb.Append("полученного 600 обновлениями на файлах подготовки. Дальше обе сети получают одинаковое обучение на новых файлах: ");
        sb.Append("одинаковый код, одинаковые пары, одинаковый порядок, одинаковая скорость обучения 0.05, по 60 обновлений каждой. ");
        sb.Append("Порядок обратного прохода в скопированном коде не исправлялся — это предмет отдельного опыта (P49.2), и он одинаков у обоих плеч, ");
        sb.Append("поэтому разницу между плечами объяснить не может.\n\n");

        sb.Append("## На чём проверяли\n");
        sb.Append("Набор SEQ-CODE, закрытый словарь из шести шагов метода: 0 NULL_CHECK (проверка на пустое значение), 1 RETURN (возврат), ");
        sb.Append("2 LOAD (чтение), 3 SAVE (сохранение), 4 CALL (вызов), 5 AWAIT (ожидание). Модель рассчитана на 22 места словаря, ");
        sb.Append("16 из них не используются — это и есть «нулевые координаты».\n\n");
        sb.Append("Подготовка — только файлы f1 (проект A, последовательность 0,1,0,1) и f2 (проект A, 2,3,2,3): 6 пар, 100 проходов, 600 обновлений. ");
        sb.Append("Новое обучение — только файлы f3 (проект B, 0,3,0,3) и f4 (проект B, 4,5,4,5): 6 пар, 10 проходов, 60 обновлений на плечо.\n\n");
        sb.Append($"Панель — 16 вопросов: 12 контрольных из обучающих файлов и 4 независимых экзаменационных из отдельных файлов t1–t4, ");
        sb.Append("которые в обучении не участвуют. Панель снята в четырёх точках: начальное состояние, после тёплой подготовки, ");
        sb.Append($"плечо A после обучения, плечо B после обучения — {totalReadouts} вызова предсказания.\n\n");
        sb.Append($"**Запланированный бюджет: 600 + 60 + 60 = 720 обновлений. Фактический: {totalUpdates}. Лишних операций нет.**\n\n");
        sb.Append("**Важная граница, заданная самим набором.** У этой сети вход — только текущий шаг; метки проекта у неё на входе нет ");
        sb.Append("(карточка назначает обусловливание по проекту отдельно, здесь оно не назначено). Поэтому вопросы «(проект A, шаг 0)» и ");
        sb.Append("«(проект B, шаг 0)» для модели — один и тот же вопрос с разными правильными ответами. Это намеренный конфликт набора, и он ");
        sb.Append($"задаёт жёсткий потолок: любой ответ, зависящий только от входа, не может дать больше {all.InputFunctionBestCorrect} из {all.Rows} ");
        sb.Append($"({Pct(all.InputFunctionShare)}) по всей панели.\n\n");
        sb.Append("**Потолок постоянного ответа** — какую долю даст модель, всегда отвечающая одним и тем же:\n\n");
        sb.Append("| Часть панели | Строк | Постоянный ответ даст | Доля | Потолок любого ответа по входу |\n|---|---:|---:|---:|---:|\n");
        foreach (var c in ceilings)
            sb.Append($"| {c.Scope} | {c.Rows} | {c.ConstantBestCorrect} (`{c.ConstantBestTokenName}`) | {Pct(c.ConstantShare)} | {c.InputFunctionBestCorrect} ({Pct(c.InputFunctionShare)}) |\n");
        sb.Append("\nРезультат ниже потолка постоянного ответа навыком не является.\n\n");

        sb.Append("## Что получилось\n\n");
        sb.Append("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |\n|---|---:|---:|---:|---:|---|\n");
        void Row(string title, Func<PanelAnswer, bool> f, string meaning)
        {
            int n = N(f);
            sb.Append($"| {title} (верных из {n}) | {C(pInit, f)} | {C(pA, f)} | {C(pWarm, f)} | {C(pB, f)} | {meaning} |\n");
        }
        Row("Вся панель", _ => true, $"потолок постоянного ответа {all.ConstantBestCorrect}, потолок по входу {all.InputFunctionBestCorrect}");
        Row("Контроли из обучающих файлов", a => a.Kind == "TRAIN_CONTROL", $"потолок постоянного ответа {ctrl.ConstantBestCorrect}, по входу {ctrl.InputFunctionBestCorrect}");
        Row("Независимый экзамен", a => a.Kind == "EXAM", $"потолок постоянного ответа {exam.ConstantBestCorrect}, по входу {exam.InputFunctionBestCorrect}");
        Row("Старый навык, файлы подготовки", a => a.Group == "WARM_SET", "что умела сеть до нового обучения");
        Row("Новый навык, файлы нового обучения", a => a.Group == "NEW_SET", "ради чего шло новое обучение");
        Row("Шаги только из подготовки", a => a.Overlap == "OLD_ONLY", "честная проверка сохранности: новое обучение этих шагов не касается");
        Row("Шаги только из нового набора", a => a.Overlap == "NEW_ONLY", "чистое приобретение, конфликта нет");
        Row("Конфликтующие шаги", a => a.Overlap == "CONFLICT", "один и тот же вход с разными правильными ответами в двух наборах");
        sb.Append('\n');

        sb.Append("**Стоимость реального перехода обучения, записанная раздельно.**\n\n");
        sb.Append("| Этап | Обновлений | Время, мс | Процессорное время, мс | Выделено байт |\n|---|---:|---:|---:|---:|\n");
        sb.Append($"| Подготовка тёплого старта (оплачивается один раз) | {setup.Updates} | {Fmt(setup.WallMs)} | {Fmt(setup.CpuMs)} | {setup.AllocatedBytes} |\n");
        sb.Append($"| Новое обучение, плечо A | {costA.Updates} | {Fmt(costA.WallMs)} | {Fmt(costA.CpuMs)} | {costA.AllocatedBytes} |\n");
        sb.Append($"| Новое обучение, плечо B | {costB.Updates} | {Fmt(costB.WallMs)} | {Fmt(costB.CpuMs)} | {costB.AllocatedBytes} |\n");
        sb.Append($"\nA = {Fmt(costA.WallMs)} мс за 60 обновлений; B = {Fmt(costB.WallMs)} мс за 60 обновлений; B − A = {Fmt(costB.WallMs - costA.WallMs)} мс. ");
        sb.Append($"Полная цена плеча B с учётом подготовки = {Fmt(setup.WallMs + costB.WallMs)} мс и {setup.Updates + costB.Updates} обновлений ");
        sb.Append($"против {Fmt(costA.WallMs)} мс и {costA.Updates} обновлений у плеча A. ");
        sb.Append(warmReused
            ? "В этом прогоне подготовка была переиспользована с диска, её собственное время здесь не измерялось заново.\n"
            : "Экономию новых примеров нельзя приписывать бесплатной базе: база стоит отдельных 600 обновлений.\n");
        sb.Append('\n');
        sb.Append($"Память и прочие ресурсы: пик рабочего набора процесса {proc.PeakWorkingSet64} байт; управляемая куча после сборки мусора {GC.GetTotalMemory(true)} байт; ");
        sb.Append($"видеопамять — не измерено (вычисления только на процессоре). Слои модели: 3 из 3 обучаемых (вложение 22×32, скрытый 32×32 с ReLU, выход 32×22); ");
        sb.Append($"обучаемых чисел {weightCount}; размер сохранённого состояния {weightCount * sizeof(float)} байт. ");
        sb.Append("Уровни Unit/Flow — не применимо: изолированный хозяин вызывает скопированную сеть напрямую, уровни `ILogicalUnit`/`ILogicalFlow` здесь не создаются.\n\n");

        sb.Append("**Пригодность тёплого старта до вмешательства.** ");
        sb.Append($"Старый навык на файлах подготовки: {oldSkillOk} из {oldSkillRows} при потолке постоянного ответа {oldC.ConstantBestCorrect}. ");
        sb.Append($"Числа весов исправны: {(warmFinite ? "да" : "НЕТ")}. Ответ постоянный: {(warmConstant ? "да" : "нет")}. ");
        sb.Append($"Буквальный критерий карточки (ненулевой старый навык): {(warmNonZero ? "выполнен" : "НЕ выполнен")}. ");
        sb.Append($"Строгий критерий (выше потолка постоянного ответа): {(warmAboveFloor ? "выполнен" : "НЕ выполнен")}. ");
        sb.Append($"Итог: {(warmQualified ? "тёплый старт пригоден" : "INVALID_START")}. ");
        sb.Append("Подготовка при этом не увеличивалась с 600 до 6000 обновлений — это прямой запрет карточки.\n\n");

        sb.Append("**Каждый фактический ответ панели и правильный ответ.**\n\n");
        sb.Append("| Строка | Вид | Откуда | Вход | Правильный | Начало | Тёплое | A после | B после |\n|---|---|---|---|---|---|---|---|---|\n");
        for (int i = 0; i < panel.Count; i++)
        {
            var r = panel[i];
            string Cell(List<PanelAnswer> p) => $"{p[i].ActualName}{(p[i].Correct ? " ✓" : "")}";
            sb.Append($"| `{r.RowId}` | {(r.Kind == "EXAM" ? "экзамен" : "контроль")} | {r.SourceId}/{r.ProjectId}, {r.Overlap} | ");
            sb.Append($"{TokenName(r.Input)} | {TokenName(r.Gold)} | {Cell(pInit)} | {Cell(pWarm)} | {Cell(pA)} | {Cell(pB)} |\n");
        }
        sb.Append('\n');

        sb.Append("## Выигрыши и ухудшения\n");
        sb.Append($"**Плечо A (от начального состояния):** приобретено {glA.Gained} строк, потеряно {glA.Lost}. ");
        sb.Append(glA.Gained > 0 ? $"Приобретённые: {string.Join(", ", glA.GainedRows)}. " : "Приобретённых нет. ");
        sb.Append(glA.Lost > 0 ? $"Потерянные: {string.Join(", ", glA.LostRows)}.\n\n" : "Потерянных нет.\n\n");
        sb.Append($"**Плечо B (от тёплого состояния):** приобретено {glB.Gained} строк, потеряно {glB.Lost}. ");
        sb.Append(glB.Gained > 0 ? $"Приобретённые: {string.Join(", ", glB.GainedRows)}. " : "Приобретённых нет. ");
        sb.Append(glB.Lost > 0 ? $"Потерянные: {string.Join(", ", glB.LostRows)}.\n\n" : "Потерянных нет.\n\n");
        sb.Append($"**На новом материале ({newTaskRows} строк: 6 контролей новых файлов и 2 экзамена проекта B): плечо A — {newTaskA}, плечо B — {newTaskB}, разница {newTaskB - newTaskA}.** ");
        sb.Append("Это главный полезный показатель гипотезы: столько правильных ответов даёт каждое плечо за одинаковые 60 новых обновлений.\n\n");
        sb.Append($"**Сохранность старого навыка, измеренная сразу после вмешательства, до любого восстановления.** На шагах, встречающихся только в подготовке ");
        sb.Append($"({onlyC.Rows} строк), тёплое состояние давало {C(pWarm, a => a.Overlap == "OLD_ONLY")}, плечо B после нового обучения — ");
        sb.Append($"{C(pB, a => a.Overlap == "OLD_ONLY")}, плечо A — {C(pA, a => a.Overlap == "OLD_ONLY")}. ");
        sb.Append("Никакого восстановления после вмешательства не выполнялось.\n\n");

        sb.Append("## Граница вывода и кандидат изменения\n");
        sb.Append("**Что измерение доказывает.** Только одно: на этом наборе из шести шагов, при этой форме сети, этом зерне случайности, ");
        sb.Append("этой скорости обучения и ровно таком бюджете (600 подготовки и по 60 на плечо) тёплый старт даёт именно такие числа на панели из 16 вопросов. ");
        sb.Append("Оба плеча действительно учились: веса изменились, отпечатки состояний разные, число обновлений посчитано.\n\n");
        sb.Append("**Чего измерение не доказывает.** Оно не измеряло: кривую «качество против числа новых примеров» (снята одна точка бюджета, а не кривая); ");
        sb.Append("перенос на другие домены, другие словари и другие формы сети; выгоду от многократного переиспользования одной подготовки ");
        sb.Append("(для этого нужен отдельный сценарий второго и следующего старта — подслучай P49.4); влияние порядка обратного прохода (подслучай P49.2); ");
        sb.Append("пользу обусловливания по проекту, которое здесь не назначено и из-за отсутствия которого часть панели структурно недостижима. ");
        sb.Append("Различия во времени в доли миллисекунды не объясняются причинно: это слишком короткое измерение, и ни компиляция на лету, ни порядок запуска здесь не контролировались.\n\n");
        sb.Append("**Точный исходный метод и предлагаемый перенос.** Исходный метод — `ProbeNeuralNetwork.TrainStep` в `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, ");
        sb.Append("потребитель — `E48DomainBootstrapper.Run` в `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs`. ");
        sb.Append("Кандидат на решение Любы: в `E48DomainBootstrapper.Run` каждая точка тёплой кривой сегодня заново обучает источник (строки 70–72), ");
        sb.Append("из-за чего полная цена тёплой точки превышает цену холодной, а отчёт этого не показывает. ");
        sb.Append("Предлагаемое изменение — обучить источник один раз, сохранить его состояние и переиспользовать, а в результат добавить отдельное поле полной цены подготовки. ");
        sb.Append("Основной код автоматически не меняется. Новых запусков ради составления отчёта не делалось.\n");

        return sb.ToString().Replace("\r\n", "\n");
    }

    private static string Fmt(double v)
        => double.IsFinite(v) ? v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : "не измерено";

    // A share in percent without a dependence on the percent sign in the culture settings.
    private static string Pct(double share)
        => double.IsFinite(share)
            ? (share * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%"
            : "не измерено";
}
