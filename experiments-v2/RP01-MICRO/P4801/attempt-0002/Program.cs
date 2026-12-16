// The workflow of THE SECOND attempt of experiment P48-PRIMARY-01, subcase P48.1:
// "does an increase of the gradient weight of a part of the training rows change the answers of the network
// when the right answers (targets) themselves do not change".
//
// WHY A REPETITION. The first attempt trained both arms fully (2400 updates each),
// but its saved state after training is non-numeric: 1971 and 1974 weights of
// 2486 equal "not a number". There was nothing left to distinguish with, the training aim stayed open.
// This attempt does four things in one run:
//   1) it finds the step at which the state first ceased to be a number, and
//      proves that this is the very same run (a bitwise comparison with the saved
//      state of the first attempt, over the matching and the non-numeric positions);
//   2) it checks the backward pass by an independent oracle of the central difference
//      (the check P48-ONE-PRESTEP-GRADIENT of the card) in the former and the corrected
//      order;
//   3) it performs the assigned comparison A/B in the corrected order;
//   4) it computes all fields of the verdict from the measured values and does not write them in.
//
// FOUR ARMS instead of two: the former order A and B ("before the correction") plus
// the corrected order A and B ("after the correction"). Inside every pair
// the comparison A/B stays the one assigned by the card: one and the same twelve pairs,
// one and the same order of giving, the same number of updates 200 x 12 = 2400,
// exactly one multiplier of the gradient differs. The doubling of the budget is caused by a direct
// order of the owner to measure the readings BEFORE and AFTER the correction; it
// is recorded as a separate line of the accounting and is not hidden in the main result.
//
// The protection from an empty run: a nonzero exit code at any divergence
// of the actual counters from the expected ones.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace P4801Experiment;

internal sealed record TrainFile(string Name, string Project, int[] Tokens);

internal sealed record TrainPair(int Index, string File, string Project, int Input, int Gold, bool InWeightedGroup);

internal sealed record PanelRow(string RowId, string Kind, string File, string Project, int Input, int Gold, string Group);

internal sealed record PanelAnswer(
    string RowId, string Kind, string Group, string File, string Project,
    int Input, int Gold, int Actual, string ActualName, bool Correct,
    double GoldProbability, double AnswerProbability, double Loss, bool Finite);

internal sealed record BlockHealth(string Block, int Total, int Nan, int Infinite, int Finite, double MaxAbsFinite);

internal sealed record EpochTrace(int Epoch, double SumLossUnweighted, double MeanLossUnweighted, double MaxAbsWeightAtEpochEnd, int NanAtEpochEnd);

// One checked coordinate of the weights in the independent oracle of the backward pass.
// The derivative implied by the step equals minus (the shift of the weight) / (the learning
// rate), because a training step subtracts lr * the derivative.
internal sealed record OracleRow(
    string Block, int Index,
    double ImpliedGradientFromStep,
    double AnalyticGradient, double RelativeErrorVsAnalytic, bool MatchesAnalytic,
    double NumericGradientCentralDifference, double RelativeErrorVsNumeric,
    bool ReluKinkCrossed, bool MatchesNumericOrKink,
    double DeltaWeight1, double DeltaWeight10, double TenTimesDeltaWeight1,
    double RelativeErrorOfLinearity, bool LinearInWeight);

internal sealed record StepTrace(
    int Step, int Epoch, int PairIndex, string File, int Input, int Gold, double Weight,
    double Loss, bool LossFinite, double MaxAbsWeight, int NanCount, int InfCount);

internal static class Program
{
    // The shape of the network and the budget are set by the card and are not subject to change by the performer.
    private const int   VocabSize    = 22;
    private const int   HiddenSize   = 32;
    private const float LearningRate = 0.05f;
    private const int   Seed         = 42;
    private const int   Epochs       = 200;
    private const float HeavyWeight  = 10f;

    // The threshold "the state began to diverge": it is named in advance and not picked by the result.
    private const double BlowUpThreshold = 10.0;

    // The step of the disturbance and the tolerances of the independent oracles of the gradient: named in advance.
    // The analytical oracle is a separately written backward pass in double
    // precision, so its tolerance is narrow. The central difference runs into
    // the precision of single-precision numbers and into the kink of the cut of negative values,
    // so its tolerance is wider, and the kinked coordinates are marked separately.
    private const float  OracleEpsilon            = 0.001f;
    private const double OracleAnalyticTolerance  = 0.001;
    private const double OracleNumericTolerance   = 0.02;

    private static readonly string[] PredicateNames =
        { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

    private static readonly TrainFile[] TrainFiles =
    {
        new("f1", "A", new[] { 0, 1, 0, 1 }),
        new("f2", "A", new[] { 2, 3, 2, 3 }),
        new("f3", "B", new[] { 0, 3, 0, 3 }),
        new("f4", "B", new[] { 4, 5, 4, 5 }),
    };

    private static readonly string[] WeightedFiles = { "f1", "f3" };

    // The product sources and ALL their editions known to this experiment.
    //
    // Why the network has two editions. The first attempt of 30.10.2026 copied the network from
    // the edition with the fingerprint d58b8541…. After that the product was repaired by a separate
    // work (commit d3df5e2572375f0293b3a3f0ba12c386c775e0cc, 02.11.2026,
    // "work C04 of the address plan of corrections number 105"), and the file got
    // the fingerprint d4bbab18…. The repair is exactly the same: all derivatives are computed by
    // the state of the weights BEFORE the step. Therefore the divergence of the fingerprint here is not a defect but
    // a known event of the repair of the product; the experiment records it and continues.
    // Any THIRD, unknown edition still stops the run.
    private static readonly (string Relative, (string Label, string Sha256)[] Known)[] SourcePins =
    {
        ("35.ExperimentsV2/Core/ProbeNeuralNetwork.cs", new[]
        {
            ("редакция ДО ремонта продукта, с неё снята копия первой попытки 30.10.2026",
             "5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521"),
            ("редакция ПОСЛЕ ремонта продукта, коммит d3df5e2572375f0293b3a3f0ba12c386c775e0cc от 02.11.2026",
             "0c00ea617bcfa6a66981d547cad8c8bf62ebe836b29698a4115283bb599b0e02"),
        }),
        ("35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs", new[]
        {
            ("редакция, закреплённая первой попыткой; не менялась",
             "34022a17c8519ed455673aaeee92268d1d7031f3bfde7d6833283f038fb84365"),
        }),
    };

    // The fingerprints published by the first attempt. They are needed as an independent target
    // of the reproduction: the former order must come exactly to them.
    private const string Attempt1S0Hash      = "9d356f4e165b89d6387af3fe42e018bcec289f40a0f5fff4c849823aae1b0e6a";
    private const string Attempt1ArmAAfter   = "a66d6c124f72608414ab0173dc861ca17d62c027aa8cda0006be10572dff1c52";
    private const string Attempt1ArmBAfter   = "942ed013b7ef31fa6626226ab3f5464ee996cffb9f0fef00f4235a3ace25e8f6";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    // The counters of all calls of the mechanism during the run: the accounting of the budget.
    private static long _totalUpdates;
    private static long _totalReadouts;
    private static long _totalWeightLoads;

    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("нужны два аргумента: каталог результатов и корень репозитория");
            return 2;
        }

        var resultRoot = args[0];
        var repoRoot   = args[1];
        Directory.CreateDirectory(resultRoot);
        var stateDir = Path.Combine(resultRoot, "state");
        Directory.CreateDirectory(stateDir);

        var totalWatch = Stopwatch.StartNew();
        var problems = new List<string>();

        // ── Step 1. The comparison of the product sources before the first call of the mechanism.
        var sourceHashes = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, known) in SourcePins)
        {
            var full = Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            var actual = File.Exists(full) ? HashFile(full) : "ФАЙЛА НЕТ";
            var hit = known.FirstOrDefault(k => string.Equals(k.Sha256, actual, StringComparison.OrdinalIgnoreCase));
            var match = hit.Sha256 != null;
            if (!match) allPinsMatch = false;
            sourceHashes.Add(new
            {
                file = relative,
                actual,
                matched = match,
                matched_label = match ? hit.Label : "НИ ОДНА ИЗВЕСТНАЯ РЕДАКЦИЯ НЕ СОВПАЛА",
                known_revisions = known.Select(k => new { label = k.Label, sha256 = k.Sha256 }),
            });
            Console.WriteLine($"продуктовый исходник {relative}: {(match ? "известная редакция — " + hit.Label : "НЕИЗВЕСТНАЯ РЕДАКЦИЯ")} ({actual})");
        }

        // The fingerprints of the experimental copies themselves: the unchanged one of the first attempt
        // and the corrected one of the second. Their difference is "what I corrected".
        var unitFiles = new List<object>();
        foreach (var rel in new[]
                 {
                     "experiments-v2/RP01-MICRO/P4801/src/WeightedProbeNetworkCopy.cs",
                     "experiments-v2/RP01-MICRO/P4801/attempt-0002/PreStepProbeNetwork.cs",
                     "experiments-v2/RP01-MICRO/P4801/attempt-0002/Program.cs",
                     "experiments-v2/RP01-MICRO/P4801/attempt-0002/Experiment.csproj",
                 })
        {
            var full = Path.Combine(repoRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            unitFiles.Add(new { file = rel, exists = File.Exists(full), sha256 = File.Exists(full) ? HashFile(full) : null });
        }

        WriteJson(Path.Combine(resultRoot, "source-hashes.json"), new
        {
            checked_before_first_model_call = true,
            product_pins = sourceHashes,
            all_product_pins_match_a_known_revision = allPinsMatch,
            product_repair_found = new
            {
                statement = "продуктовая сеть 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs была починена ОТДЕЛЬНОЙ работой уже после первой попытки этого опыта",
                commit = "d3df5e2572375f0293b3a3f0ba12c386c775e0cc",
                commit_date = "2026-11-02",
                named_in_product_comment_as = "изменение поведения от 30.10.2026, работа C04 адресного плана исправлений номер 105 в папке docs/plans/replanning-possible-diffs/fixes-based-on-experiments",
                what_the_product_repair_says = "прямой проход и ВСЕ производные считаются относительно одного состояния весов — того, что было до шага; ни одно обновление не применяется, пока не посчитана последняя производная",
                product_comment_also_says = "любой результат, снятый этой сетью до 30.10.2026 (опыты E11, E28, E29, E31, E44, E45, E48 и их копии в experiments-v2), получен на неверном обратном проходе и не сравним с результатами после правки напрямую; повторный научный прогон — отдельная работа",
                consequence_for_this_experiment = "копия первой попытки снята с редакции ДО ремонта и унесла дефект с собой. Исправление этой попытки совпадает с продуктовым по существу: производная по скрытому состоянию берётся из веса второго слоя до шага, производная по эмбеддингу — из веса первого слоя до шага. Порядок накопления по индексам (i внешний, j внутренний) у обоих одинаков, поэтому значения совпадают побитово; продуктовый файл этим опытом не компилируется и не изменяется",
            },
            experiment_files = unitFiles,
            note = "продуктовые файлы этим опытом не изменяются; копия первой попытки src/WeightedProbeNetworkCopy.cs не изменена и компилируется рядом как эталон",
        });

        if (!allPinsMatch)
        {
            Console.Error.WriteLine("ОСТАНОВКА: продуктовый исходник в неизвестной этому опыту редакции");
            return 5;
        }

        // ── Step 2. The data. The same as in the first attempt: twelve pairs, the panel of 16.
        var pairs = BuildPairs();
        if (pairs.Count != 12)
        {
            Console.Error.WriteLine($"ОСТАНОВКА: ожидалось 12 обучающих пар, построено {pairs.Count}");
            return 8;
        }
        var panel = BuildPanel(pairs);
        if (panel.Count != 16)
        {
            Console.Error.WriteLine($"ОСТАНОВКА: ожидалось 16 строк панели, построено {panel.Count}");
            return 8;
        }
        var ceilings = ComputeCeilings(panel);
        Console.WriteLine($"обучающих пар {pairs.Count}, из них взвешиваемых {pairs.Count(p => p.InWeightedGroup)}; строк панели {panel.Count}");
        Console.WriteLine($"предел постоянного ответа: панель {ceilings.PanelConstantCorrect}/16 (ответ «{PredicateNames[ceilings.PanelConstantLabel]}»), " +
                          $"экзамен {ceilings.ExamConstantCorrect}/4; достижимый максимум панели {ceilings.PanelMaxCorrect}/16, экзамена {ceilings.ExamMaxCorrect}/4");

        var weightsA = pairs.Select(_ => 1f).ToArray();
        var weightsB = pairs.Select(p => p.InWeightedGroup ? HeavyWeight : 1f).ToArray();

        // ── Step 3. The independent oracle of the backward pass.
        var oracle = RunGradientOracle();
        WriteJson(Path.Combine(resultRoot, "gradient-oracle.json"), oracle.Payload);
        Console.WriteLine();
        Console.WriteLine($"оракул градиента, аналитический: исправленный порядок совпал = {oracle.FixedMatchesAnalytic}; прежний совпал = {oracle.OldMatchesAnalytic}");
        Console.WriteLine($"оракул градиента, центральная разность (без изломов среза): исправленный совпал = {oracle.FixedMatchesNumeric}; прежний совпал = {oracle.OldMatchesNumeric}");
        Console.WriteLine($"множитель 10 масштабирует шаг линейно: исправленный = {oracle.FixedScalesLinearly}; прежний = {oracle.OldScalesLinearly}");

        // The acceptance of the check P48-ONE-PRESTEP-GRADIENT: the positive one: the corrected
        // order matched the independent oracle; the negative one: the former order
        // is detected. If any of them is not fulfilled, the run is invalid.
        if (!oracle.FixedMatchesAnalytic)
            problems.Add("положительная приёмка не выполнена: исправленный порядок не совпал с независимым аналитическим оракулом градиента");
        if (oracle.OldMatchesAnalytic)
            problems.Add("отрицательная приёмка не выполнена: прежний порядок НЕ обнаружен оракулом, значит проверка нечувствительна");
        if (!oracle.FixedScalesLinearly)
            problems.Add("положительная приёмка не выполнена: в исправленном порядке множитель 10 не масштабирует шаг линейно");
        if (oracle.OldScalesLinearly)
            problems.Add("отрицательная приёмка не выполнена: в прежнем порядке множитель 10 масштабирует шаг линейно, значит лишние квадратичные члены не обнаружены");

        // ── Step 4. The proof of the identity of the code: twelve steps of the former
        //            order by the new class and by the unchanged class of the first attempt.
        var identity = ProveOldOrderIdentity(pairs, weightsB);
        Console.WriteLine($"тождество кода на 12 шагах прежнего порядка: отпечатки совпали = {identity.Identical} " +
                          $"({identity.HashNew} против {identity.HashLegacy})");
        if (!identity.Identical)
            problems.Add("прежний порядок нового класса не совпал побайтово с неизменным классом первой попытки");

        // ── Step 5. Four arms.
        var oldA = RunArm("old-arm-A", "A", preStep: false, weightsA, pairs, panel, stateDir);
        var oldB = RunArm("old-arm-B", "B", preStep: false, weightsB, pairs, panel, stateDir);
        var newA = RunArm("new-arm-A", "A", preStep: true,  weightsA, pairs, panel, stateDir);
        var newB = RunArm("new-arm-B", "B", preStep: true,  weightsB, pairs, panel, stateDir);
        var arms = new[] { oldA, oldB, newA, newB };

        // ── Step 6. A bitwise comparison of the former order with the saved state
        //            of the first attempt: this is the proof that the found
        //            step of the divergence belongs to the published run.
        var attempt1StateDir = Path.GetFullPath(Path.Combine(resultRoot, "..", "attempt-0001", "state"));
        var repro = new List<object>();
        foreach (var (arm, file, publishedHash) in new[]
                 {
                     (oldA, "arm-A-after.bin", Attempt1ArmAAfter),
                     (oldB, "arm-B-after.bin", Attempt1ArmBAfter),
                 })
        {
            var path = Path.Combine(attempt1StateDir, file);
            if (!File.Exists(path))
            {
                repro.Add(new { arm = arm.Name, attempt_0001_file = path, present = false });
                problems.Add($"не найдено состояние первой попытки {path}");
                continue;
            }
            var published = ReadWeights(path);
            var cmp = ComparePositionwise(published, arm.FinalWeights);
            repro.Add(new
            {
                arm = arm.Name,
                attempt_0001_file = file,
                present = true,
                published_sha256 = publishedHash,
                recomputed_sha256 = arm.HashAfter,
                sha256_equal = string.Equals(publishedHash, arm.HashAfter, StringComparison.OrdinalIgnoreCase),
                positions = cmp.Total,
                nan_mask_identical = cmp.NanMaskIdentical,
                infinite_mask_identical = cmp.InfMaskIdentical,
                finite_positions_bitwise_equal = cmp.FiniteBitwiseEqual,
                finite_positions_compared = cmp.FiniteCompared,
                first_difference_index = cmp.FirstDifferenceIndex,
                reproduced = cmp.NanMaskIdentical && cmp.InfMaskIdentical && cmp.FiniteBitwiseEqual,
            });
            if (!(cmp.NanMaskIdentical && cmp.InfMaskIdentical && cmp.FiniteBitwiseEqual))
                problems.Add($"плечо {arm.Name} не воспроизвело состояние первой попытки побитово");
        }

        totalWatch.Stop();

        // ── Step 7. The protection from an empty run: the actual counters against the expected ones.
        var expectedUpdatesPerArm = (long)Epochs * pairs.Count;
        foreach (var arm in arms)
        {
            if (arm.Updates != expectedUpdatesPerArm)
                problems.Add($"плечо {arm.Name}: обновлений {arm.Updates}, ожидалось {expectedUpdatesPerArm}");
            if (arm.Before.Count != 16 || arm.After.Count != 16)
                problems.Add($"плечо {arm.Name}: предъявлений до {arm.Before.Count}, после {arm.After.Count}, ожидалось по 16");
            if (arm.HashBefore != Attempt1S0Hash)
                problems.Add($"плечо {arm.Name}: начальное состояние не совпало с опубликованным S0 первой попытки");
            if (arm.HashBefore == arm.HashAfter)
                problems.Add($"плечо {arm.Name}: отпечаток состояния не изменился — обучение не состоялось");
            if (!SamePanelShape(arm.Before, arm.After))
                problems.Add($"плечо {arm.Name}: состав панели не совпал между измерениями до и после");
        }
        if (!SamePanelShape(oldA.Before, newB.Before))
            problems.Add("состав панели не совпал между плечами");
        if (oldA.HashAfter == oldB.HashAfter)
            problems.Add("прежний порядок: плечи пришли к одинаковому состоянию, множитель не подействовал");
        if (newA.HashAfter == newB.HashAfter)
            problems.Add("исправленный порядок: плечи пришли к одинаковому состоянию, множитель не подействовал");

        var expectedTotalUpdates = expectedUpdatesPerArm * 4 + identity.UpdatesSpent + oracle.UpdatesSpent;
        if (_totalUpdates != expectedTotalUpdates)
            problems.Add($"всего обновлений {_totalUpdates}, ожидалось {expectedTotalUpdates}");

        // ── Step 8. The verdicts. All fields ARE COMPUTED from the measured values.
        var verdict = ComputeVerdict(problems, oldA, oldB, newA, newB, ceilings, panel);

        // ── Step 9. The raw data.
        WriteJson(Path.Combine(resultRoot, "raw-before.json"), new
        {
            note = "фактические ответы на все 16 предъявлений ДО обучения, по каждому из четырёх плеч; каждая строка — отдельный вызов механизма",
            panel_rows = panel,
            arms = arms.Select(a => new { arm = a.Name, order = a.OrderName, state_sha256 = a.HashBefore, answers = a.Before }),
        });

        WriteJson(Path.Combine(resultRoot, "raw-after.json"), new
        {
            note = "фактические ответы на все 16 предъявлений ПОСЛЕ обучения, по каждому из четырёх плеч",
            arms = arms.Select(a => new { arm = a.Name, order = a.OrderName, state_sha256 = a.HashAfter, answers = a.After }),
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            configuration = new
            {
                network = $"ProbeNeuralNetwork {VocabSize} -> {HiddenSize} -> {VocabSize}",
                seed = Seed,
                learning_rate = LearningRate,
                epochs = Epochs,
                pairs_per_epoch = pairs.Count,
                updates_per_arm = expectedUpdatesPerArm,
                arms_executed = arms.Length,
                heavy_weight = HeavyWeight,
                weighted_files = WeightedFiles,
                weight_multiplies_gradient_once = true,
                row_repeated_n_times = false,
                predicate_dictionary = PredicateNames,
                blow_up_threshold_abs_weight = BlowUpThreshold,
            },
            train_pairs = pairs.Select((p, i) => new
            {
                order = i,
                p.File,
                p.Project,
                p.Input,
                input_name = PredicateNames[p.Input],
                p.Gold,
                gold_name = PredicateNames[p.Gold],
                weight_arm_A = weightsA[i],
                weight_arm_B = weightsB[i],
                p.InWeightedGroup,
            }),
            arms = arms.Select(a => new
            {
                arm = a.Name,
                order = a.OrderName,
                factor_arm = a.FactorArm,
                updates = a.Updates,
                a.HashBefore,
                a.HashAfter,
                divergence = new
                {
                    first_non_finite_loss_step = a.FirstNonFiniteLossStep,
                    first_non_finite_loss_epoch = a.FirstNonFiniteLossEpoch,
                    first_non_finite_weight_step = a.FirstNonFiniteWeightStep,
                    first_non_finite_weight_epoch = a.FirstNonFiniteWeightEpoch,
                    first_non_finite_weight_blocks = a.FirstNonFiniteBlocks,
                    first_blow_up_step = a.FirstBlowUpStep,
                    first_blow_up_epoch = a.FirstBlowUpEpoch,
                    max_abs_weight_ever = a.MaxAbsWeightEver,
                },
                epoch_trace = a.EpochTraces,
                step_trace_selected = a.SelectedSteps,
            }),
        });

        WriteJson(Path.Combine(stateDir, "hashes.json"), new
        {
            note = "отпечаток SHA256 всех весов (_embed,_w1,_b1,_w2,_b2) в неизменном порядке, float32 little-endian",
            weight_count = oldA.FinalWeights.Length,
            s0_identical_for_all_arms = arms.All(a => a.HashBefore == oldA.HashBefore),
            s0_matches_attempt_0001 = arms.All(a => a.HashBefore == Attempt1S0Hash),
            arms = arms.Select(a => new { arm = a.Name, before = a.HashBefore, after = a.HashAfter, state_changed = a.HashBefore != a.HashAfter, state_finite_after = a.StateIsFinite }),
            reproduction_of_attempt_0001 = repro,
            old_order_code_identity_12_steps = new { identity.Identical, identity.HashNew, identity.HashLegacy, updates_spent = identity.UpdatesSpent },
        });

        WriteJson(Path.Combine(resultRoot, "metrics.json"), BuildMetrics(
            arms, ceilings, panel, oracle, identity, verdict, totalWatch.Elapsed.TotalMilliseconds, expectedUpdatesPerArm));

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = "P48-PRIMARY-01",
            subcase = "P48.1",
            attempt = "attempt-0002",
            domain = "D02 — структура и классификация кода C#: предсказание следующего предиката",
            mode_of_this_process = "TRAIN_BEFORE_AND_AFTER_FIX",
            purpose = "повтор опыта так, чтобы обучение состоялось: найти шаг расхождения состояния, исправить причину в обратном проходе и измерить назначенное сравнение до и после исправления",
            execution_status = verdict.ExecutionStatus,
            execution_status_expression = "problems.Count == 0 ? COMPLETED : FAILED",
            learning_validity = verdict.LearningValidity,
            learning_validity_expression = verdict.LearningValidityExpression,
            learning_validity_reason = verdict.LearningValidityReason,
            not_zero_to_zero = verdict.NotZeroToZero,
            not_zero_to_zero_expression = verdict.NotZeroToZeroExpression,
            hypothesis = "увеличение градиентного веса у строк f1/f3 при неизменных targets меняет ответы",
            hypothesis_status = verdict.HypothesisStatus,
            hypothesis_status_expression = verdict.HypothesisStatusExpression,
            hypothesis_status_reason = verdict.HypothesisStatusReason,
            learning_unit = "PreStepProbeNetwork — построчная копия ExperimentsV2.ProbeNeuralNetwork (22->32->22) с одним исправлением порядка в обратном проходе",
            hierarchy_level_declared = "ни один из пяти разрешённых уровней: обучаемая единица опыта — голая сеть в экспериментальной копии, она не обёрнута ни в ILogicalUnit, ни в ILogicalFlow, ни в ILogicalOrchestrator, ни в ILearningMachine, ни в ILearningMachinePair",
            exact_recall_or_generalization = verdict.RecallVerdict,
            problems,
            budget_honesty = new
            {
                assigned_by_card = new { updates_per_arm = expectedUpdatesPerArm, arms = 2, updates_total = expectedUpdatesPerArm * 2, readouts = 64 },
                actually_spent = new
                {
                    updates_per_arm = expectedUpdatesPerArm,
                    arms = arms.Length,
                    updates_in_arms = expectedUpdatesPerArm * arms.Length,
                    updates_in_gradient_oracle = oracle.UpdatesSpent,
                    updates_in_code_identity_proof = identity.UpdatesSpent,
                    updates_total = _totalUpdates,
                    readouts_total = _totalReadouts,
                    weight_loads_total = _totalWeightLoads,
                },
                why_more_than_assigned = "владелец прямо поручил повторить опыт так, чтобы обучение состоялось, и измерить показатели ДО и ПОСЛЕ исправления. Поэтому назначенная пара плеч исполнена дважды: в прежнем порядке и в исправленном. Внутри каждой пары сравнение A/B не изменено ни в данных, ни в порядке подачи, ни в числе обновлений. Дополнительные обновления оракула и доказательства тождества кода перечислены отдельно и в основной результат не включены.",
                process = new
                {
                    pid = Environment.ProcessId,
                    started_utc = Process.GetCurrentProcess().StartTime.ToUniversalTime().ToString("O"),
                    wall_ms = Math.Round(totalWatch.Elapsed.TotalMilliseconds, 1),
                },
            },
            attempt_0001_untouched = new
            {
                statement = "эта попытка только ЧИТАЛА файлы первой попытки и не записала в её каталог ни одного байта",
                files_read = new[] { "../attempt-0001/state/arm-A-after.bin", "../attempt-0001/state/arm-B-after.bin" },
                files_written_by_this_process_root = Path.GetFullPath(resultRoot),
            },
        });

        // ── Step 10. A human summary into the output stream.
        Console.WriteLine();
        Console.WriteLine("────────── итог ──────────");
        foreach (var a in arms)
        {
            Console.WriteLine($"{a.Name} ({a.OrderName}): состояние конечно = {a.StateIsFinite}; " +
                              $"NaN {a.NanWeights}/{a.FinalWeights.Length}; " +
                              $"экзамен {a.ExamCorrectBefore}->{a.ExamCorrectAfter} из 4; " +
                              $"контроль обучающих {a.TrainCorrectBefore}->{a.TrainCorrectAfter} из 12; " +
                              $"панель {a.PanelCorrectBefore}->{a.PanelCorrectAfter} из 16; " +
                              $"различных ответов после {a.DistinctAnswersAfter}; " +
                              $"первый нечисловой вес на шаге {(a.FirstNonFiniteWeightStep.HasValue ? a.FirstNonFiniteWeightStep.Value.ToString() : "не случилось")}");
        }
        Console.WriteLine($"execution_status={verdict.ExecutionStatus}; learning_validity={verdict.LearningValidity}; hypothesis_status={verdict.HypothesisStatus}");
        Console.WriteLine($"предел постоянного ответа по панели {ceilings.PanelConstantCorrect}/16; превышен плечами: {string.Join(", ", arms.Where(x => x.PanelCorrectAfter > ceilings.PanelConstantCorrect).Select(x => x.Name).DefaultIfEmpty("ни одним"))}");
        Console.WriteLine($"всего обновлений {_totalUpdates}, предъявлений {_totalReadouts}, время {totalWatch.Elapsed.TotalMilliseconds:F1} мс");

        if (problems.Count != 0)
        {
            Console.Error.WriteLine("ОСТАНОВКА: защита от пустого прогона нашла расхождения:");
            foreach (var p in problems) Console.Error.WriteLine("  - " + p);
            return 9;
        }
        return 0;
    }

    // ───────────────────────────── the data ─────────────────────────────

    private static List<TrainPair> BuildPairs()
    {
        var pairs = new List<TrainPair>();
        var index = 0;
        foreach (var file in TrainFiles)
        {
            var weighted = WeightedFiles.Contains(file.Name);
            for (int i = 0; i < file.Tokens.Length - 1; i++)
                pairs.Add(new TrainPair(index++, file.Name, file.Project, file.Tokens[i], file.Tokens[i + 1], weighted));
        }
        return pairs;
    }

    private static List<PanelRow> BuildPanel(List<TrainPair> pairs)
    {
        var rows = new List<PanelRow>
        {
            new("exam-t1", "EXAM", "t1", "A", 0, 1, "weighted"),
            new("exam-t2", "EXAM", "t2", "A", 2, 3, "rest"),
            new("exam-t3", "EXAM", "t3", "B", 0, 3, "weighted"),
            new("exam-t4", "EXAM", "t4", "B", 4, 5, "rest"),
        };
        foreach (var p in pairs)
            rows.Add(new PanelRow(
                $"train-{p.File}-{p.Index:D2}", "TRAIN_CONTROL", p.File, p.Project,
                p.Input, p.Gold, p.InWeightedGroup ? "weighted" : "rest"));
        return rows;
    }

    private sealed record Ceilings(
        int ExamMaxCorrect, int ExamWeightedMaxCorrect, int ExamRestMaxCorrect,
        int ExamConstantCorrect, int ExamConstantLabel,
        int TrainMaxCorrect, int TrainConstantCorrect, int TrainConstantLabel,
        int PanelMaxCorrect, int PanelConstantCorrect, int PanelConstantLabel,
        List<object> ConstantSweep, List<object> TokenVotes);

    // The limit of a constant answer is counted BY AN ENUMERATION of all possible constant
    // answers over the actual composition of the references and not by one guess.
    private static Ceilings ComputeCeilings(List<PanelRow> panel)
    {
        static int MaxCorrect(IEnumerable<PanelRow> rows) =>
            rows.GroupBy(r => r.Input).Sum(g => g.GroupBy(r => r.Gold).Max(x => x.Count()));

        static (int Best, int Label, List<object> Sweep) ConstantSweep(List<PanelRow> rows)
        {
            var sweep = new List<object>();
            int best = -1, label = -1;
            for (int candidate = 0; candidate < VocabSize; candidate++)
            {
                var hits = rows.Count(r => r.Gold == candidate);
                if (candidate < PredicateNames.Length || hits > 0)
                    sweep.Add(new { answer = candidate, answer_name = candidate < PredicateNames.Length ? PredicateNames[candidate] : $"вне словаря({candidate})", correct = hits, of = rows.Count });
                if (hits > best) { best = hits; label = candidate; }
            }
            return (best, label, sweep);
        }

        var exam  = panel.Where(r => r.Kind == "EXAM").ToList();
        var train = panel.Where(r => r.Kind == "TRAIN_CONTROL").ToList();

        var examConst  = ConstantSweep(exam);
        var trainConst = ConstantSweep(train);
        var panelConst = ConstantSweep(panel);

        var votes = train
            .GroupBy(r => r.Input)
            .OrderBy(g => g.Key)
            .Select(g => (object)new
            {
                input = g.Key,
                input_name = PredicateNames[g.Key],
                golds = g.GroupBy(r => r.Gold).OrderBy(x => x.Key).Select(x => new
                {
                    gold = x.Key,
                    gold_name = PredicateNames[x.Key],
                    occurrences = x.Count(),
                    weight_sum_arm_A = x.Count() * 1.0,
                    weight_sum_arm_B = x.Sum(r => r.Group == "weighted" ? 10.0 : 1.0),
                }),
                conflicting = g.Select(r => r.Gold).Distinct().Count() > 1,
            })
            .ToList();

        return new Ceilings(
            MaxCorrect(exam),
            MaxCorrect(exam.Where(r => r.Group == "weighted")),
            MaxCorrect(exam.Where(r => r.Group == "rest")),
            examConst.Best, examConst.Label,
            MaxCorrect(train), trainConst.Best, trainConst.Label,
            MaxCorrect(panel), panelConst.Best, panelConst.Label,
            panelConst.Sweep, votes);
    }

    // ──────────────────────── the result of an arm ────────────────────────

    private sealed class ArmResult
    {
        public string Name = "";
        public string FactorArm = "";
        public bool PreStep;
        public string OrderName => PreStep ? "исправленный: все производные из состояния ДО шага" : "прежний: производная читает уже обновлённый вес";
        public long Updates;
        public string HashBefore = "";
        public string HashAfter = "";
        public float[] FinalWeights = Array.Empty<float>();
        public List<PanelAnswer> Before = new();
        public List<PanelAnswer> After = new();
        public List<EpochTrace> EpochTraces = new();
        public List<StepTrace> SelectedSteps = new();
        public List<BlockHealth> BlockHealthAfter = new();

        public int? FirstNonFiniteLossStep;
        public int? FirstNonFiniteLossEpoch;
        public int? FirstNonFiniteWeightStep;
        public int? FirstNonFiniteWeightEpoch;
        public List<string> FirstNonFiniteBlocks = new();
        public int? FirstBlowUpStep;
        public int? FirstBlowUpEpoch;
        public double MaxAbsWeightEver;

        public int NanWeights;
        public int InfiniteWeights;
        public int FiniteWeights;
        public double MaxAbsFiniteWeight;
        public bool StateIsFinite => NanWeights == 0 && InfiniteWeights == 0;

        public double TrainWallMs;
        public double ArmWallMs;
        public double CpuMs;
        public long AllocatedBytes;
        public long PeakWorkingSetBytes;

        public int ExamCorrectBefore => Before.Count(a => a.Kind == "EXAM" && a.Correct);
        public int ExamCorrectAfter  => After.Count(a => a.Kind == "EXAM" && a.Correct);
        public int ExamWeightedCorrectAfter => After.Count(a => a.Kind == "EXAM" && a.Group == "weighted" && a.Correct);
        public int ExamRestCorrectAfter     => After.Count(a => a.Kind == "EXAM" && a.Group == "rest" && a.Correct);
        public int TrainCorrectBefore => Before.Count(a => a.Kind == "TRAIN_CONTROL" && a.Correct);
        public int TrainCorrectAfter  => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Correct);
        public int TrainWeightedCorrectAfter => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Group == "weighted" && a.Correct);
        public int TrainRestCorrectAfter     => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Group == "rest" && a.Correct);
        public int PanelCorrectBefore => Before.Count(a => a.Correct);
        public int PanelCorrectAfter  => After.Count(a => a.Correct);
        public int DistinctAnswersBefore => Before.Select(a => a.Actual).Distinct().Count();
        public int DistinctAnswersAfter  => After.Select(a => a.Actual).Distinct().Count();
    }

    private static ArmResult RunArm(
        string name, string factorArm, bool preStep, float[] weights,
        List<TrainPair> pairs, List<PanelRow> panel, string stateDir)
    {
        Console.WriteLine();
        Console.WriteLine($"── плечо {name} ({(preStep ? "исправленный порядок" : "прежний порядок")}) ──");

        var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var allocStart = GC.GetTotalAllocatedBytes(precise: true);
        var armWatch = Stopwatch.StartNew();

        var result = new ArmResult { Name = name, FactorArm = factorArm, PreStep = preStep };
        var net = new PreStepProbeNetwork(VocabSize, HiddenSize, LearningRate, Seed, preStep);
        var blocks = net.WeightBlocks();

        var before = net.SnapshotWeights();
        WriteWeights(Path.Combine(stateDir, $"{name}-before.bin"), before);
        result.HashBefore = HashWeights(before);
        Console.WriteLine($"состояние до обучения: {result.HashBefore} ({before.Length} весов)");

        result.Before = Readout(net, panel);
        Console.WriteLine($"до обучения: экзамен {result.ExamCorrectBefore}/4, контроль обучающих {result.TrainCorrectBefore}/12, различных ответов {result.DistinctAnswersBefore}");

        // The training with a step-by-step observation of the numerical health: exactly it gives
        // the answer to the question "at which step the state first ceased to be a number".
        var trainWatch = Stopwatch.StartNew();
        var allSteps = new List<StepTrace>(Epochs * pairs.Count);
        for (int epoch = 0; epoch < Epochs; epoch++)
        {
            double sumUnweighted = 0;
            for (int i = 0; i < pairs.Count; i++)
            {
                var p = pairs[i];
                var step = epoch * pairs.Count + i;
                var loss = net.TrainStep(p.Input, p.Gold, weights[i]);
                _totalUpdates++;
                sumUnweighted += loss;

                var snap = net.SnapshotWeights();
                int nan = 0, inf = 0;
                double maxAbs = 0;
                for (int k = 0; k < snap.Length; k++)
                {
                    var w = snap[k];
                    if (float.IsNaN(w)) nan++;
                    else if (float.IsInfinity(w)) inf++;
                    else { var a = Math.Abs((double)w); if (a > maxAbs) maxAbs = a; }
                }
                if (maxAbs > result.MaxAbsWeightEver) result.MaxAbsWeightEver = maxAbs;

                var lossFinite = float.IsFinite(loss);
                if (!lossFinite && result.FirstNonFiniteLossStep is null)
                {
                    result.FirstNonFiniteLossStep = step;
                    result.FirstNonFiniteLossEpoch = epoch;
                }
                if ((nan > 0 || inf > 0) && result.FirstNonFiniteWeightStep is null)
                {
                    result.FirstNonFiniteWeightStep = step;
                    result.FirstNonFiniteWeightEpoch = epoch;
                    foreach (var (bn, s, l) in blocks)
                    {
                        var bad = 0;
                        for (int k = s; k < s + l; k++) if (!float.IsFinite(snap[k])) bad++;
                        if (bad > 0) result.FirstNonFiniteBlocks.Add($"{bn}: {bad} из {l}");
                    }
                }
                if (maxAbs > BlowUpThreshold && result.FirstBlowUpStep is null)
                {
                    result.FirstBlowUpStep = step;
                    result.FirstBlowUpEpoch = epoch;
                }

                allSteps.Add(new StepTrace(step, epoch, i, p.File, p.Input, p.Gold, weights[i],
                    Round(loss), lossFinite, Round(maxAbs), nan, inf));
            }

            var endSnap = net.SnapshotWeights();
            int endNan = endSnap.Count(w => !float.IsFinite(w));
            double endMax = endSnap.Where(float.IsFinite).Select(w => Math.Abs((double)w)).DefaultIfEmpty(0).Max();
            result.EpochTraces.Add(new EpochTrace(epoch, Round(sumUnweighted), Round(sumUnweighted / pairs.Count), Round(endMax), endNan));
        }
        trainWatch.Stop();
        result.TrainWallMs = trainWatch.Elapsed.TotalMilliseconds;
        result.Updates = net.UpdateCount;

        // The first 24 steps and a window around the first divergence get into the journal
        // so that the chronology is visible and the file stays readable.
        var keep = new SortedSet<int>();
        for (int s = 0; s < Math.Min(24, allSteps.Count); s++) keep.Add(s);
        var anchor = result.FirstNonFiniteWeightStep ?? result.FirstBlowUpStep;
        if (anchor.HasValue)
            for (int s = Math.Max(0, anchor.Value - 10); s <= Math.Min(allSteps.Count - 1, anchor.Value + 3); s++) keep.Add(s);
        for (int s = allSteps.Count - 3; s < allSteps.Count; s++) if (s >= 0) keep.Add(s);
        result.SelectedSteps = keep.Select(s => allSteps[s]).ToList();

        var after = net.SnapshotWeights();
        WriteWeights(Path.Combine(stateDir, $"{name}-after.bin"), after);
        result.FinalWeights = after;
        result.HashAfter = HashWeights(after);
        MeasureNumericHealth(result, after, blocks);

        Console.WriteLine($"обучение: обновлений {result.Updates}; состояние после {result.HashAfter}");
        Console.WriteLine($"числовое здоровье: конечных {result.FiniteWeights} из {after.Length}, NaN {result.NanWeights}, бесконечностей {result.InfiniteWeights}, макс |вес| {result.MaxAbsFiniteWeight:F6}");
        Console.WriteLine($"первый нечисловой вес: шаг {(result.FirstNonFiniteWeightStep?.ToString() ?? "не случилось")}; " +
                          $"первая нечисловая потеря: шаг {(result.FirstNonFiniteLossStep?.ToString() ?? "не случилось")}; " +
                          $"первый выход |вес| за {BlowUpThreshold}: шаг {(result.FirstBlowUpStep?.ToString() ?? "не случилось")}; " +
                          $"макс |вес| за прогон {result.MaxAbsWeightEver:G6}");

        result.After = Readout(net, panel);
        Console.WriteLine($"после обучения: экзамен {result.ExamCorrectAfter}/4, контроль обучающих {result.TrainCorrectAfter}/12, различных ответов {result.DistinctAnswersAfter}");

        armWatch.Stop();
        process.Refresh();
        result.ArmWallMs = armWatch.Elapsed.TotalMilliseconds;
        result.CpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        result.AllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocStart;
        result.PeakWorkingSetBytes = process.PeakWorkingSet64;
        return result;
    }

    private static void MeasureNumericHealth(ArmResult arm, float[] weights, (string Name, int Start, int Length)[] blocks)
    {
        foreach (var w in weights)
        {
            if (float.IsNaN(w)) arm.NanWeights++;
            else if (float.IsInfinity(w)) arm.InfiniteWeights++;
            else
            {
                arm.FiniteWeights++;
                var a = Math.Abs((double)w);
                if (a > arm.MaxAbsFiniteWeight) arm.MaxAbsFiniteWeight = a;
            }
        }
        foreach (var (blockName, start, length) in blocks)
        {
            int nan = 0, inf = 0, fin = 0;
            double maxAbs = 0;
            for (int i = start; i < start + length; i++)
            {
                var w = weights[i];
                if (float.IsNaN(w)) nan++;
                else if (float.IsInfinity(w)) inf++;
                else { fin++; var a = Math.Abs((double)w); if (a > maxAbs) maxAbs = a; }
            }
            arm.BlockHealthAfter.Add(new BlockHealth(blockName, length, nan, inf, fin, Round(maxAbs)));
        }
    }

    private static List<PanelAnswer> Readout(PreStepProbeNetwork net, List<PanelRow> panel)
    {
        var answers = new List<PanelAnswer>(panel.Count);
        foreach (var row in panel)
        {
            var (actual, loss, goldProb, answerProb) = net.Readout(row.Input, row.Gold);
            _totalReadouts++;
            answers.Add(new PanelAnswer(
                row.RowId, row.Kind, row.Group, row.File, row.Project,
                row.Input, row.Gold, actual,
                actual < PredicateNames.Length ? PredicateNames[actual] : $"вне словаря({actual})",
                actual == row.Gold,
                Round(goldProb), Round(answerProb), Round(loss),
                float.IsFinite(goldProb) && float.IsFinite(loss)));
        }
        return answers;
    }

    private static bool SamePanelShape(List<PanelAnswer> left, List<PanelAnswer> right)
    {
        if (left.Count != right.Count) return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i].RowId != right[i].RowId) return false;
            if (left[i].Kind != right[i].Kind) return false;
            if (left[i].Gold != right[i].Gold) return false;
            if (left[i].Input != right[i].Input) return false;
        }
        return left.Select(a => a.RowId).Distinct().Count() == left.Count;
    }

    // ─────────────── the independent oracle of the backward pass ───────────────

    private sealed class OracleResult
    {
        public bool FixedMatchesAnalytic;
        public bool OldMatchesAnalytic;
        public bool FixedMatchesNumeric;
        public bool OldMatchesNumeric;
        public bool FixedScalesLinearly;
        public bool OldScalesLinearly;
        public long UpdatesSpent;
        public object Payload = new();
    }

    // The check P48-ONE-PRESTEP-GRADIENT. The independent oracle is the central
    // difference over the loss function itself: a training step must move every weight
    // by exactly -learning_rate * (the derivative of the loss over this weight) computed
    // in the state BEFORE the step. The negative acceptance: the former order must be
    // detected, and the multiplier 10 must scale the step linearly and not
    // add extra quadratic terms.
    private static OracleResult RunGradientOracle()
    {
        var pair = (Input: 0, Gold: 1);
        var result = new OracleResult();
        var perOrder = new List<object>();

        // The set of the checked coordinates is chosen by the corrected order and
        // is used for both orders so that the comparison is honest.
        var reference = StepDelta(preStep: true, pair, 1f, out _, out var uRef);
        result.UpdatesSpent += uRef;
        var shapeProbe = new PreStepProbeNetwork(VocabSize, HiddenSize, LearningRate, Seed, true);
        var blocks = shapeProbe.WeightBlocks();
        var sampled = new List<(string Block, int Index)>();
        foreach (var (bn, s, l) in blocks)
        {
            // For the table of embeddings only the row of the trained token has a meaning.
            var from = bn == "embed" ? s + pair.Input * HiddenSize : s;
            var len  = bn == "embed" ? HiddenSize : l;
            var top = Enumerable.Range(from, len)
                .OrderByDescending(k => Math.Abs(reference[k]))
                .Take(5)
                .ToList();
            foreach (var k in top) sampled.Add((bn, k));
        }

        foreach (var preStep in new[] { true, false })
        {
            var delta1  = StepDelta(preStep, pair, 1f,  out var s0, out var u1);
            var delta10 = StepDelta(preStep, pair, 10f, out _,      out var u10);
            result.UpdatesSpent += u1 + u10;

            var analytic = AnalyticGradients(s0, pair.Input, pair.Gold, 1.0);

            var rows = new List<OracleRow>();
            var maxRelAnalytic = 0.0;
            var maxRelNumeric = 0.0;
            var maxRelScale = 0.0;
            foreach (var (bn, k) in sampled)
            {
                // A training step subtracts lr * the derivative, so the derivative
                // implied by the step equals minus the shift divided by lr.
                var implied = -delta1[k] / LearningRate;

                var an = analytic[k];
                var relAn = Math.Abs(implied - an) / Math.Max(Math.Abs(an), 1e-5);
                var okAn = Math.Abs(implied - an) <= Math.Max(OracleAnalyticTolerance * Math.Abs(an), 1e-6);
                if (relAn > maxRelAnalytic) maxRelAnalytic = relAn;

                var numeric = NumericGradient(s0, pair, k, out var reads, out var kink);
                _totalReadouts += reads;
                var relNum = Math.Abs(implied - numeric) / Math.Max(Math.Abs(numeric), 1e-5);
                var okNum = relNum <= OracleNumericTolerance;
                if (!kink && relNum > maxRelNumeric) maxRelNumeric = relNum;

                // The linearity over the multiplier: a step with the weight 10 must be exactly
                // ten times greater than a step with the weight 1.
                var scaleDenom = Math.Max(Math.Abs(10.0 * delta1[k]), 1e-6);
                var relScale = Math.Abs(delta10[k] - 10.0 * delta1[k]) / scaleDenom;
                if (relScale > maxRelScale) maxRelScale = relScale;

                rows.Add(new OracleRow(
                    bn, k,
                    Round(implied),
                    Round(an), Round(relAn), okAn,
                    Round(numeric), Round(relNum), kink, okNum || kink,
                    Round(delta1[k]), Round(delta10[k]), Round(10.0 * delta1[k]),
                    Round(relScale), relScale <= OracleNumericTolerance));
            }

            var perBlock = sampled.Select(x => x.Block).Distinct().Select(bn =>
            {
                var sub = rows.Where(r => r.Block == bn).ToList();
                var clean = sub.Where(r => !r.ReluKinkCrossed).ToList();
                return (object)new
                {
                    block = bn,
                    coordinates_checked = sub.Count,
                    all_match_analytic_oracle = sub.All(r => r.MatchesAnalytic),
                    worst_relative_error_vs_analytic = Round(sub.Max(r => r.RelativeErrorVsAnalytic)),
                    coordinates_with_relu_kink_excluded_from_numeric_verdict = sub.Count - clean.Count,
                    all_match_central_difference_without_kink = clean.All(r => r.MatchesNumericOrKink),
                    worst_relative_error_vs_central_difference_without_kink = clean.Count == 0 ? (object)"не измерено: все координаты блока попали на излом" : Round(clean.Max(r => r.RelativeErrorVsNumeric)),
                };
            }).ToList();

            var okAnalytic = rows.All(r => r.MatchesAnalytic);
            var okNumeric = rows.Where(r => !r.ReluKinkCrossed).All(r => r.MatchesNumericOrKink);
            var linearOk = rows.All(r => r.LinearInWeight);
            if (preStep)
            {
                result.FixedMatchesAnalytic = okAnalytic;
                result.FixedMatchesNumeric = okNumeric;
                result.FixedScalesLinearly = linearOk;
            }
            else
            {
                result.OldMatchesAnalytic = okAnalytic;
                result.OldMatchesNumeric = okNumeric;
                result.OldScalesLinearly = linearOk;
            }

            perOrder.Add(new
            {
                order = preStep ? "исправленный (все производные из состояния до шага)" : "прежний (производная читает уже обновлённый вес)",
                pre_step_gradients = preStep,
                matches_analytic_oracle = okAnalytic,
                worst_relative_error_vs_analytic = Round(maxRelAnalytic),
                matches_central_difference_excluding_relu_kinks = okNumeric,
                worst_relative_error_vs_central_difference = Round(maxRelNumeric),
                coordinates_with_relu_kink = rows.Count(r => r.ReluKinkCrossed),
                linear_in_sample_weight = linearOk,
                worst_relative_error_of_linearity = Round(maxRelScale),
                per_block = perBlock,
                coordinates = rows,
            });
        }

        result.Payload = new
        {
            check = "P48-ONE-PRESTEP-GRADIENT",
            question = "сдвигает ли один шаг обучения каждый вес ровно на минус learning_rate умножить на производную потерь по этому весу, посчитанную в состоянии ДО шага",
            oracle_1_analytic = "отдельно написанный обратный проход в двойной точности прямо по снимку весов до шага; он не вызывает обучаемый класс и не меняет ни одного веса",
            oracle_2_central_difference = "центральная разность по самой функции потерь: (L(w+eps) - L(w-eps)) / (2*eps), только прямой проход, ни одного обновления",
            why_two_oracles = "центральная разность непригодна там, где возмущение переводит хотя бы один скрытый нейрон через нуль среза отрицательных значений: производная там разрывна. Такие координаты помечены и исключены из вердикта второго оракула, но проверены первым, который излома не боится",
            pair_used = new { input = pair.Input, input_name = PredicateNames[pair.Input], gold = pair.Gold, gold_name = PredicateNames[pair.Gold] },
            epsilon = OracleEpsilon,
            analytic_relative_tolerance = OracleAnalyticTolerance,
            numeric_relative_tolerance = OracleNumericTolerance,
            coordinates_per_block = 5,
            positive_acceptance = "исправленный порядок совпадает с оракулом по всем трём семействам весов (эмбеддинг, первый слой, второй слой) и по обоим смещениям",
            negative_acceptance = "прежний порядок обнаружен как расходящийся с оракулом; множитель 10 масштабирует шаг линейно только в исправленном порядке, а в прежнем добавляет лишние квадратичные члены",
            orders = perOrder,
        };
        return result;
    }

    // The shift of all weights by one training step from the initial state.
    private static double[] StepDelta(bool preStep, (int Input, int Gold) pair, float weight, out float[] s0, out long updates)
    {
        var net = new PreStepProbeNetwork(VocabSize, HiddenSize, LearningRate, Seed, preStep);
        s0 = net.SnapshotWeights();
        net.TrainStep(pair.Input, pair.Gold, weight);
        _totalUpdates++;
        updates = 1;
        var s1 = net.SnapshotWeights();
        var delta = new double[s0.Length];
        for (int k = 0; k < s0.Length; k++) delta[k] = (double)s1[k] - s0[k];
        return delta;
    }

    // The numerical derivative of the loss over one coordinate of the weights. Reading only.
    // It additionally reports whether the disturbance carried at least one hidden neuron
    // through the zero of the cut of negative values: there the derivative is discontinuous and
    // the central difference is inapplicable in essence and not because of the precision.
    private static double NumericGradient(float[] s0, (int Input, int Gold) pair, int index, out int reads, out bool reluKinkCrossed)
    {
        var net = new PreStepProbeNetwork(VocabSize, HiddenSize, LearningRate, Seed, true);
        var probe = (float[])s0.Clone();

        probe[index] = s0[index] + OracleEpsilon;
        net.LoadWeights(probe); _totalWeightLoads++;
        var plus = net.Readout(pair.Input, pair.Gold).Loss;
        var hPrePlus = net.HiddenPreActivation(pair.Input);

        probe[index] = s0[index] - OracleEpsilon;
        net.LoadWeights(probe); _totalWeightLoads++;
        var minus = net.Readout(pair.Input, pair.Gold).Loss;
        var hPreMinus = net.HiddenPreActivation(pair.Input);

        reluKinkCrossed = false;
        for (int i = 0; i < hPrePlus.Length; i++)
            if ((hPrePlus[i] > 0) != (hPreMinus[i] > 0)) { reluKinkCrossed = true; break; }

        reads = 2;
        return ((double)plus - minus) / (2.0 * OracleEpsilon);
    }

    // A SEPARATELY WRITTEN analytical oracle of the backward pass. It reads
    // only the snapshot of the weights "before the step", computes in double precision and does not call
    // the trained class: this is an independent check and not a repetition of its code.
    // The layout of the snapshot: embed(V x H), w1(H x H), b1(H), w2(V x H), b2(V).
    private static double[] AnalyticGradients(float[] flat, int input, int gold, double weight)
    {
        int V = VocabSize, H = HiddenSize;
        int oEmbed = 0, oW1 = V * H, oB1 = V * H + H * H, oW2 = V * H + H * H + H, oB2 = V * H + H * H + H + V * H;

        // The forward pass in double precision.
        var emb = new double[H];
        for (int j = 0; j < H; j++) emb[j] = flat[oEmbed + input * H + j];

        var hPre = new double[H];
        var h = new double[H];
        for (int i = 0; i < H; i++)
        {
            double s = flat[oB1 + i];
            for (int j = 0; j < H; j++) s += (double)flat[oW1 + i * H + j] * emb[j];
            hPre[i] = s;
            h[i] = s > 0 ? s : 0.0;
        }

        var logits = new double[V];
        for (int i = 0; i < V; i++)
        {
            double s = flat[oB2 + i];
            for (int j = 0; j < H; j++) s += (double)flat[oW2 + i * H + j] * h[j];
            logits[i] = s;
        }

        double maxLogit = logits.Max();
        var exp = logits.Select(x => Math.Exp(x - maxLogit)).ToArray();
        double sumExp = exp.Sum();
        var probs = exp.Select(x => x / sumExp).ToArray();

        // The backward pass: EVERY derivative is taken from this one state.
        var dLogits = new double[V];
        for (int i = 0; i < V; i++) dLogits[i] = (probs[i] - (i == gold ? 1.0 : 0.0)) * weight;

        var dH = new double[H];
        for (int i = 0; i < V; i++)
            for (int j = 0; j < H; j++)
                dH[j] += (double)flat[oW2 + i * H + j] * dLogits[i];

        var dHPre = new double[H];
        for (int i = 0; i < H; i++) dHPre[i] = hPre[i] > 0 ? dH[i] : 0.0;

        var dEmb = new double[H];
        for (int i = 0; i < H; i++)
            for (int j = 0; j < H; j++)
                dEmb[j] += (double)flat[oW1 + i * H + j] * dHPre[i];

        var g = new double[flat.Length];
        for (int j = 0; j < H; j++) g[oEmbed + input * H + j] = dEmb[j];
        for (int i = 0; i < H; i++)
        {
            g[oB1 + i] = dHPre[i];
            for (int j = 0; j < H; j++) g[oW1 + i * H + j] = dHPre[i] * emb[j];
        }
        for (int i = 0; i < V; i++)
        {
            g[oB2 + i] = dLogits[i];
            for (int j = 0; j < H; j++) g[oW2 + i * H + j] = dLogits[i] * h[j];
        }
        return g;
    }

    // ───────── the proof of the identity of the code of the former order ─────────

    private sealed class IdentityResult
    {
        public bool Identical;
        public string HashNew = "";
        public string HashLegacy = "";
        public long UpdatesSpent;
    }

    // Twelve steps of the former order are performed twice: by the new class with
    // the correction switched off and by the UNCHANGED class of the first attempt. The match
    // of the fingerprints proves that "the former order" is literally that code.
    private static IdentityResult ProveOldOrderIdentity(List<TrainPair> pairs, float[] weights)
    {
        var fresh  = new PreStepProbeNetwork(VocabSize, HiddenSize, LearningRate, Seed, preStepGradients: false);
        var legacy = new WeightedProbeNetworkCopy(VocabSize, HiddenSize, LearningRate, Seed);
        for (int i = 0; i < pairs.Count; i++)
        {
            fresh.TrainStep(pairs[i].Input, pairs[i].Gold, weights[i]);
            legacy.TrainStep(pairs[i].Input, pairs[i].Gold, weights[i]);
            _totalUpdates += 2;
        }
        var a = HashWeights(fresh.SnapshotWeights());
        var b = HashWeights(legacy.SnapshotWeights());
        return new IdentityResult { Identical = a == b, HashNew = a, HashLegacy = b, UpdatesSpent = pairs.Count * 2 };
    }

    // ─────────────────────── the positional comparison ───────────────────────

    private sealed record PositionCompare(
        int Total, bool NanMaskIdentical, bool InfMaskIdentical, bool FiniteBitwiseEqual,
        int FiniteCompared, int? FirstDifferenceIndex);

    // A bitwise comparison of two states that is honest to non-numeric values: NaN does not
    // equal NaN by arithmetic, so the masks of the non-numeric positions and
    // the bits of the finite positions are compared.
    private static PositionCompare ComparePositionwise(float[] left, float[] right)
    {
        if (left.Length != right.Length)
            return new PositionCompare(Math.Min(left.Length, right.Length), false, false, false, 0, 0);

        bool nanOk = true, infOk = true, finOk = true;
        int finCompared = 0;
        int? firstDiff = null;
        for (int i = 0; i < left.Length; i++)
        {
            var ln = float.IsNaN(left[i]);  var rn = float.IsNaN(right[i]);
            var li = float.IsInfinity(left[i]); var ri = float.IsInfinity(right[i]);
            if (ln != rn) { nanOk = false; firstDiff ??= i; }
            if (li != ri) { infOk = false; firstDiff ??= i; }
            if (!ln && !rn && !li && !ri)
            {
                finCompared++;
                if (BitConverter.SingleToInt32Bits(left[i]) != BitConverter.SingleToInt32Bits(right[i]))
                { finOk = false; firstDiff ??= i; }
            }
        }
        return new PositionCompare(left.Length, nanOk, infOk, finOk, finCompared, firstDiff);
    }

    // ───────────────────────────── the verdict ─────────────────────────────

    private sealed class Verdict
    {
        public string ExecutionStatus = "";
        public string LearningValidity = "";
        public string LearningValidityExpression = "";
        public string LearningValidityReason = "";
        public bool NotZeroToZero;
        public string NotZeroToZeroExpression = "";
        public string HypothesisStatus = "";
        public string HypothesisStatusExpression = "";
        public string HypothesisStatusReason = "";
        public string RecallVerdict = "";
        public object Detail = new();
    }

    // All three fields of the verdict ARE COMPUTED. None is written as a constant.
    private static Verdict ComputeVerdict(
        List<string> problems, ArmResult oldA, ArmResult oldB, ArmResult newA, ArmResult newB,
        Ceilings c, List<PanelRow> panel)
    {
        var v = new Verdict();

        // The assigned comparison of the card is the corrected pair of arms.
        var a = newA; var b = newB;

        var aAcquired = a.DistinctAnswersAfter > 1;
        var bAcquired = b.DistinctAnswersAfter > 1;
        var aFinite = a.StateIsFinite;
        var bFinite = b.StateIsFinite;
        var aBeatsConstant = a.PanelCorrectAfter > c.PanelConstantCorrect;
        var bBeatsConstant = b.PanelCorrectAfter > c.PanelConstantCorrect;
        var aImproved = a.PanelCorrectAfter > a.PanelCorrectBefore;
        var bImproved = b.PanelCorrectAfter > b.PanelCorrectBefore;
        var beforeQualified = a.Before.Count == 16 && b.Before.Count == 16
                              && a.Before.All(x => x.Finite) && b.Before.All(x => x.Finite);

        v.ExecutionStatus = problems.Count == 0 ? "COMPLETED" : "FAILED";

        v.LearningValidityExpression =
            "problems>0 -> INVALID_INCOMPLETE_COMPARISON; " +
            "иначе !beforeQualified -> INVALID_UNQUALIFIED_BEFORE; " +
            "иначе !(stateFinite(A) && stateFinite(B)) -> INVALID_NO_TRAINING; " +
            "иначе !(acquired(A) || acquired(B)) -> INVALID_ZERO_TO_ZERO; " +
            "иначе VALID_FOR_NAMED_UNIT";
        if (problems.Count != 0)
        {
            v.LearningValidity = "INVALID_INCOMPLETE_COMPARISON";
            v.LearningValidityReason = "сработала защита от пустого прогона: сравнение неполное";
        }
        else if (!beforeQualified)
        {
            v.LearningValidity = "INVALID_UNQUALIFIED_BEFORE";
            v.LearningValidityReason = "ответы до обучения не получены полным числом фактических вызовов либо нечисловы";
        }
        else if (!(aFinite && bFinite))
        {
            v.LearningValidity = "INVALID_NO_TRAINING";
            v.LearningValidityReason = $"состояние после обучения не конечно: плечо A NaN {a.NanWeights}, плечо B NaN {b.NanWeights} из {a.FinalWeights.Length}. Различать нечем";
        }
        else if (!(aAcquired || bAcquired))
        {
            v.LearningValidity = "INVALID_ZERO_TO_ZERO";
            v.LearningValidityReason = "оба плеча после обучения выдают на всю панель один и тот же ответ: различение не приобретено";
        }
        else
        {
            v.LearningValidity = "VALID_FOR_NAMED_UNIT";
            v.LearningValidityReason = $"состояние конечно в обоих плечах; различных ответов после обучения: A={a.DistinctAnswersAfter}, B={b.DistinctAnswersAfter}; " +
                                       $"правильных по панели A {a.PanelCorrectBefore}->{a.PanelCorrectAfter}, B {b.PanelCorrectBefore}->{b.PanelCorrectAfter} при пределе постоянного ответа {c.PanelConstantCorrect}";
        }

        v.NotZeroToZeroExpression = "(acquired(A) || acquired(B)) && (panelAfter(A) > panelBefore(A) || panelAfter(B) > panelBefore(B))";
        v.NotZeroToZero = (aAcquired || bAcquired) && (aImproved || bImproved);

        // The contrast assigned by the card: the answers of the arms after training.
        var changedRows = Enumerable.Range(0, a.After.Count).Where(i => a.After[i].Actual != b.After[i].Actual).ToList();
        var armsDifferOnPanel = changedRows.Count > 0;
        var examDiff = b.ExamCorrectAfter - a.ExamCorrectAfter;
        var trainWeightedDiff = b.TrainWeightedCorrectAfter - a.TrainWeightedCorrectAfter;
        var trainRestDiff = b.TrainRestCorrectAfter - a.TrainRestCorrectAfter;

        v.HypothesisStatusExpression =
            "learning_validity != VALID_FOR_NAMED_UNIT -> OPEN; " +
            "иначе (ответы плеч после обучения различаются хотя бы на одной строке панели) -> SUPPORTED_FOR_NAMED_METRIC; " +
            "иначе NOT_SUPPORTED_IN_VALID_COMPARISON";
        if (v.LearningValidity != "VALID_FOR_NAMED_UNIT")
        {
            v.HypothesisStatus = "OPEN";
            v.HypothesisStatusReason = "влияние множителя градиента нельзя сравнивать, если сравнение невалидно";
        }
        else if (armsDifferOnPanel)
        {
            v.HypothesisStatus = "SUPPORTED_FOR_NAMED_METRIC";
            v.HypothesisStatusReason = $"при неизменных эталонах и одинаковом числе обновлений ответы плеч различаются на {changedRows.Count} строках панели из {a.After.Count}: " +
                                       string.Join("; ", changedRows.Select(i => $"{a.After[i].RowId}: A отвечает {a.After[i].ActualName}, B отвечает {b.After[i].ActualName}, эталон {PredicateNames[a.After[i].Gold]}")) +
                                       $". Разница по экзамену {examDiff:+0;-0;0}, по взвешенной группе обучающих строк {trainWeightedDiff:+0;-0;0}, по остальным {trainRestDiff:+0;-0;0}";
        }
        else
        {
            v.HypothesisStatus = "NOT_SUPPORTED_IN_VALID_COMPARISON";
            v.HypothesisStatusReason = $"сравнение валидно, но ни на одной из {a.After.Count} строк панели ответы плеч не разошлись: " +
                                       $"оба плеча пришли к одному и тому же набору ответов и к одинаковому счёту {a.PanelCorrectAfter}/{a.After.Count} " +
                                       $"при достижимом максимуме {c.PanelMaxCorrect}/{a.After.Count}. Множитель изменил сами веса (отпечатки различны, " +
                                       $"макс |вес| {Round(a.MaxAbsFiniteWeight)} против {Round(b.MaxAbsFiniteWeight)}) и уверенность в ответе, но не выбор ответа";
        }

        // A separate axis of the measurement: the confidence in the right answer. The answers can
        // match and the probability of the reference can diverge; this is a measured value,
        // and it is shown next to the verdict by the answers and not instead of it.
        var probRows = Enumerable.Range(0, a.After.Count).Select(i => new
        {
            row = a.After[i].RowId,
            kind = a.After[i].Kind,
            group = a.After[i].Group,
            input_name = PredicateNames[a.After[i].Input],
            gold_name = PredicateNames[a.After[i].Gold],
            answer_both_arms = a.After[i].Actual == b.After[i].Actual ? a.After[i].ActualName : $"A:{a.After[i].ActualName} / B:{b.After[i].ActualName}",
            gold_probability_arm_A = a.After[i].GoldProbability,
            gold_probability_arm_B = b.After[i].GoldProbability,
            difference_B_minus_A = Round(b.After[i].GoldProbability - a.After[i].GoldProbability),
        }).ToList();

        static double MeanGold(List<PanelAnswer> rows, string group) =>
            rows.Where(r => r.Group == group).Select(r => r.GoldProbability).DefaultIfEmpty(double.NaN).Average();

        // An exact return against a generalization: whether the check inputs match the training ones.
        var exam = panel.Where(r => r.Kind == "EXAM").ToList();
        var train = panel.Where(r => r.Kind == "TRAIN_CONTROL").ToList();
        var examInputsInTrain = exam.Count(r => train.Any(t => t.Input == r.Input));
        var examPairsInTrain = exam.Count(r => train.Any(t => t.Input == r.Input && t.Gold == r.Gold));
        v.RecallVerdict = examPairsInTrain == exam.Count
            ? $"ТОЧНЫЙ ВОЗВРАТ, не обобщение: все {exam.Count} экзаменационные строки имеют тот же вход И тот же эталон, что и строка обучающего набора (входов, встречающихся в обучении: {examInputsInTrain} из {exam.Count}). Файлы t1..t4 отличаются от обучающих, но вход сети — только предикат, поэтому правильный ответ здесь есть воспроизведение выученного соответствия, а не перенос на новое"
            : $"смешанный случай: совпадающих с обучением пар вход+эталон {examPairsInTrain} из {exam.Count}, совпадающих входов {examInputsInTrain} из {exam.Count}";

        v.Detail = new
        {
            assigned_comparison_arms = new[] { newA.Name, newB.Name },
            acquired = new { arm_A = aAcquired, arm_B = bAcquired },
            state_finite = new { arm_A = aFinite, arm_B = bFinite },
            panel_beats_constant_ceiling = new { arm_A = aBeatsConstant, arm_B = bBeatsConstant, ceiling = c.PanelConstantCorrect },
            improved_over_before = new { arm_A = aImproved, arm_B = bImproved },
            before_qualified = beforeQualified,
            panel_rows_where_arms_differ = changedRows.Select(i => new
            {
                row = a.After[i].RowId,
                kind = a.After[i].Kind,
                group = a.After[i].Group,
                input_name = PredicateNames[a.After[i].Input],
                gold_name = PredicateNames[a.After[i].Gold],
                arm_A_answer = a.After[i].ActualName,
                arm_B_answer = b.After[i].ActualName,
                arm_A_correct = a.After[i].Correct,
                arm_B_correct = b.After[i].Correct,
            }),
            confidence_axis = new
            {
                note = "вторая измеренная ось: вероятность эталонного ответа после обучения. Ответ может совпасть, а уверенность разойтись",
                mean_gold_probability_weighted_group = new
                {
                    arm_A = Round(MeanGold(a.After, "weighted")),
                    arm_B = Round(MeanGold(b.After, "weighted")),
                    difference_B_minus_A = Round(MeanGold(b.After, "weighted") - MeanGold(a.After, "weighted")),
                },
                mean_gold_probability_rest_group = new
                {
                    arm_A = Round(MeanGold(a.After, "rest")),
                    arm_B = Round(MeanGold(b.After, "rest")),
                    difference_B_minus_A = Round(MeanGold(b.After, "rest") - MeanGold(a.After, "rest")),
                },
                per_row = probRows,
            },
        };
        return v;
    }

    // ───────────────────────────── the metrics ─────────────────────────────

    private static object BuildMetrics(
        ArmResult[] arms, Ceilings c, List<PanelRow> panel, OracleResult oracle,
        IdentityResult identity, Verdict verdict, double totalMs, long updatesPerArm)
    {
        static object MeanLoss(IEnumerable<PanelAnswer> rows)
        {
            var list = rows.ToList();
            var finite = list.Where(r => r.Finite).ToList();
            return new
            {
                rows = list.Count,
                finite_rows = finite.Count,
                non_finite_rows = list.Count - finite.Count,
                mean_over_finite_rows = finite.Count == 0 ? (object)"не измерено: все строки нечисловые" : Round(finite.Average(r => r.Loss)),
            };
        }

        return new
        {
            experiment = "P48-PRIMARY-01 / P48.1 / attempt-0002",
            question = "меняет ли ответы сети увеличение градиентного веса у строк f1/f3, если эталоны, порядок подачи и число обновлений не меняются",
            verdicts = new
            {
                execution_status = verdict.ExecutionStatus,
                learning_validity = verdict.LearningValidity,
                learning_validity_expression = verdict.LearningValidityExpression,
                not_zero_to_zero = verdict.NotZeroToZero,
                not_zero_to_zero_expression = verdict.NotZeroToZeroExpression,
                hypothesis_status = verdict.HypothesisStatus,
                hypothesis_status_expression = verdict.HypothesisStatusExpression,
                exact_recall_or_generalization = verdict.RecallVerdict,
                detail = verdict.Detail,
            },
            ceilings = new
            {
                note = "пределы вытекают из состава набора: вход сети не несёт условия на проект, поэтому один входной предикат может дать только один ответ",
                exam_max_correct = c.ExamMaxCorrect,
                exam_weighted_max_correct = c.ExamWeightedMaxCorrect,
                exam_rest_max_correct = c.ExamRestMaxCorrect,
                exam_constant_answer_ceiling = new { correct = c.ExamConstantCorrect, of = 4, label = c.ExamConstantLabel, label_name = PredicateNames[c.ExamConstantLabel] },
                train_max_correct = c.TrainMaxCorrect,
                train_constant_answer_ceiling = new { correct = c.TrainConstantCorrect, of = 12, label = c.TrainConstantLabel, label_name = PredicateNames[c.TrainConstantLabel] },
                panel_max_correct = c.PanelMaxCorrect,
                panel_constant_answer_ceiling = new { correct = c.PanelConstantCorrect, of = 16, label = c.PanelConstantLabel, label_name = PredicateNames[c.PanelConstantLabel] },
                constant_answer_sweep_over_whole_panel = c.ConstantSweep,
                token_votes_in_train = c.TokenVotes,
            },
            gradient_oracle_summary = new
            {
                fixed_order_matches_analytic_oracle = oracle.FixedMatchesAnalytic,
                old_order_matches_analytic_oracle = oracle.OldMatchesAnalytic,
                fixed_order_matches_central_difference = oracle.FixedMatchesNumeric,
                old_order_matches_central_difference = oracle.OldMatchesNumeric,
                fixed_order_linear_in_sample_weight = oracle.FixedScalesLinearly,
                old_order_linear_in_sample_weight = oracle.OldScalesLinearly,
                detail_file = "gradient-oracle.json",
            },
            old_order_code_identity = new { identity.Identical, hash_new_class_old_order = identity.HashNew, hash_legacy_class = identity.HashLegacy },
            arms = arms.Select(a => new
            {
                arm = a.Name,
                order = a.OrderName,
                factor_arm = a.FactorArm,
                updates = a.Updates,
                state = new
                {
                    before_sha256 = a.HashBefore,
                    after_sha256 = a.HashAfter,
                    changed = a.HashBefore != a.HashAfter,
                    finite_after = a.StateIsFinite,
                    weights_total = a.FinalWeights.Length,
                    nan = a.NanWeights,
                    infinite = a.InfiniteWeights,
                    finite = a.FiniteWeights,
                    max_abs_finite = Round(a.MaxAbsFiniteWeight),
                    max_abs_weight_ever_during_training = Round(a.MaxAbsWeightEver),
                    blocks = a.BlockHealthAfter,
                },
                divergence_chronology = new
                {
                    first_blow_up_step = a.FirstBlowUpStep,
                    first_blow_up_epoch = a.FirstBlowUpEpoch,
                    first_non_finite_loss_step = a.FirstNonFiniteLossStep,
                    first_non_finite_loss_epoch = a.FirstNonFiniteLossEpoch,
                    first_non_finite_weight_step = a.FirstNonFiniteWeightStep,
                    first_non_finite_weight_epoch = a.FirstNonFiniteWeightEpoch,
                    first_non_finite_weight_blocks = a.FirstNonFiniteBlocks,
                },
                answers = new
                {
                    exam_correct_before = a.ExamCorrectBefore,
                    exam_correct_after = a.ExamCorrectAfter,
                    exam_weighted_correct_after = a.ExamWeightedCorrectAfter,
                    exam_rest_correct_after = a.ExamRestCorrectAfter,
                    train_control_correct_before = a.TrainCorrectBefore,
                    train_control_correct_after = a.TrainCorrectAfter,
                    train_weighted_correct_after = a.TrainWeightedCorrectAfter,
                    train_rest_correct_after = a.TrainRestCorrectAfter,
                    panel_correct_before = a.PanelCorrectBefore,
                    panel_correct_after = a.PanelCorrectAfter,
                    distinct_answers_before = a.DistinctAnswersBefore,
                    distinct_answers_after = a.DistinctAnswersAfter,
                    answer_is_constant_after = a.DistinctAnswersAfter == 1,
                    beats_constant_answer_ceiling = a.PanelCorrectAfter > c.PanelConstantCorrect,
                },
                loss = new
                {
                    panel_before = MeanLoss(a.Before),
                    panel_after = MeanLoss(a.After),
                    epoch_000_mean_unweighted = a.EpochTraces.First().MeanLossUnweighted,
                    epoch_last_mean_unweighted = a.EpochTraces.Last().MeanLossUnweighted,
                },
                cost = new
                {
                    arm_wall_ms = Round(a.ArmWallMs),
                    train_wall_ms = Round(a.TrainWallMs),
                    cpu_ms = Round(a.CpuMs),
                    allocated_bytes = a.AllocatedBytes,
                    process_peak_working_set_bytes = a.PeakWorkingSetBytes,
                    note = "выделения включают ежешаговый снимок весов, добавленный именно этой попыткой для поиска шага расхождения; они не сопоставимы с первой попыткой",
                },
            }),
            before_and_after_fix = arms.Where(x => !x.PreStep).Select(oldArm =>
            {
                var newArm = arms.First(x => x.PreStep && x.FactorArm == oldArm.FactorArm);
                return (object)new
                {
                    factor_arm = oldArm.FactorArm,
                    before_fix = new
                    {
                        arm = oldArm.Name,
                        state_finite = oldArm.StateIsFinite,
                        nan = oldArm.NanWeights,
                        panel_correct_after = oldArm.PanelCorrectAfter,
                        exam_correct_after = oldArm.ExamCorrectAfter,
                        distinct_answers_after = oldArm.DistinctAnswersAfter,
                        first_non_finite_weight_step = oldArm.FirstNonFiniteWeightStep,
                    },
                    after_fix = new
                    {
                        arm = newArm.Name,
                        state_finite = newArm.StateIsFinite,
                        nan = newArm.NanWeights,
                        panel_correct_after = newArm.PanelCorrectAfter,
                        exam_correct_after = newArm.ExamCorrectAfter,
                        distinct_answers_after = newArm.DistinctAnswersAfter,
                        first_non_finite_weight_step = newArm.FirstNonFiniteWeightStep,
                    },
                    change = new
                    {
                        panel_correct = newArm.PanelCorrectAfter - oldArm.PanelCorrectAfter,
                        exam_correct = newArm.ExamCorrectAfter - oldArm.ExamCorrectAfter,
                        nan_weights = newArm.NanWeights - oldArm.NanWeights,
                        distinct_answers = newArm.DistinctAnswersAfter - oldArm.DistinctAnswersAfter,
                    },
                };
            }),
            model_shape = new
            {
                layers_total = 3,
                layers_trainable = 3,
                trainable_parameter_count = arms[0].FinalWeights.Length,
                unit_flow_levels = "не применимо: обучаемая единица опыта не обёрнута ни в один из пяти разрешённых уровней; executed depth = 1 (прямой вызов класса из хозяина опыта)",
            },
            budget = new
            {
                updates_per_arm = updatesPerArm,
                arms = arms.Length,
                updates_total = _totalUpdates,
                readouts_total = _totalReadouts,
                weight_loads_total = _totalWeightLoads,
                total_wall_ms = Round(totalMs),
            },
        };
    }

    // ───────────────────────────── the utilities ─────────────────────────────

    private static double Round(double v) => double.IsFinite(v) ? Math.Round(v, 9) : v;

    private static string HashFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static string HashWeights(float[] weights)
    {
        var bytes = new byte[weights.Length * sizeof(float)];
        Buffer.BlockCopy(weights, 0, bytes, 0, bytes.Length);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static void WriteWeights(string path, float[] weights)
    {
        var bytes = new byte[weights.Length * sizeof(float)];
        Buffer.BlockCopy(weights, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(path, bytes);
    }

    private static float[] ReadWeights(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var weights = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, weights, 0, bytes.Length);
        return weights;
    }

    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions).Replace("\r\n", "\n");
        File.WriteAllText(path, json + "\n", new System.Text.UTF8Encoding(false));
    }
}
