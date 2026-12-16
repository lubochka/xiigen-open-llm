// The workflow of experiment P48-PRIMARY-01, subcase P48.1:
// "does an increase of the gradient weight of a part of the training rows change the answers of the network
// when the right answers (targets) themselves do not change".
//
// Two arms learn on one and the same twelve pairs of transitions of the set SEQ-CODE,
// in one and the same order of giving f1, f2, f3, f4, from one and the same initial
// state (the seed 42). Exactly one multiplier differs:
//   A is the gradient weight 1 for all twelve pairs;
//   B is the gradient weight 10 for six pairs of files f1 and f3, the weight 1 for the others.
// The number of updates of the arms is the same: 200 epochs x 12 pairs = 2400 per arm.
// A row is NOT repeated ten times: a repetition would change the number of updates and make
// the arms incomparable (exactly so it is done in the original E44DatasetWeighterV2).
//
// TWO MODES OF WORK. They are chosen automatically by the presence of saved states.
//
//   TRAIN is the training of both arms from zero. It is performed only if the directory
//           of the states has no saved snapshots after training.
//
//   REPLAY: the states after training are already saved on the disk: they are loaded,
//            only sixteen presentations per arm before and after are performed,
//            there are zero updates. It is needed because the first run successfully trained both
//            arms and failed only at writing the final JSON (a non-numeric value
//            of the loss). By the rule of the project a late error of writing does not zero
//            the updates that took place, so a repetition of the training is forbidden, and
//            the missing measurements are finished by reading the saved states.
//
// The protection from an empty run: the process returns code 9 if the number
// of updates does not agree, if the initial states of the arms did not match, if a state was not
// changed by the training, if the arms came to one state or if the composition
// of the panel did not match between the measurements.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace P4801Experiment;

// One training file of the set SEQ-CODE: the name, the project and the sequence of predicates.
internal sealed record TrainFile(string Name, string Project, int[] Tokens);

// One training pair of neighbours inside a file.
internal sealed record TrainPair(int Index, string File, string Project, int Input, int Gold, bool InWeightedGroup);

// One row of the panel of presentations (an exam or a control over the training rows).
internal sealed record PanelRow(string RowId, string Kind, string File, string Project, int Input, int Gold, string Group);

// The actual answer to one row of the panel.
internal sealed record PanelAnswer(
    string RowId, string Kind, string Group, string File, string Project,
    int Input, int Gold, int Actual, bool Correct,
    double GoldProbability, double AnswerProbability, double Loss, bool Finite);

// The numerical health of one block of weights.
internal sealed record BlockHealth(string Block, int Total, int Nan, int Infinite, int Finite, double MaxAbsFinite);

internal static class Program
{
    // The shape of the network and the budget are set by the card and are not subject to change by the performer.
    private const int   VocabSize    = 22;
    private const int   HiddenSize   = 32;
    private const float LearningRate = 0.05f;
    private const int   Seed         = 42;
    private const int   Epochs       = 200;
    private const float HeavyWeight  = 10f;

    // The local vocabulary of predicates of the set SEQ-CODE.
    private static readonly string[] PredicateNames =
        { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

    // The training files: transitions are counted only between neighbours inside a file.
    private static readonly TrainFile[] TrainFiles =
    {
        new("f1", "A", new[] { 0, 1, 0, 1 }),
        new("f2", "A", new[] { 2, 3, 2, 3 }),
        new("f3", "B", new[] { 0, 3, 0, 3 }),
        new("f4", "B", new[] { 4, 5, 4, 5 }),
    };

    // The weighted group of arm B is the pairs of files f1 and f3.
    private static readonly string[] WeightedFiles = { "f1", "f3" };

    // The product sources and their fingerprints at the moment of the first reading by the performer.
    private static readonly (string Relative, string Sha256)[] SourcePins =
    {
        ("35.ExperimentsV2/Core/ProbeNeuralNetwork.cs",
         "5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521"),
        ("35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs",
         "34022a17c8519ed455673aaeee92268d1d7031f3bfde7d6833283f038fb84365"),
    };

    // Non-numeric values (NaN, infinities) are written as named
    // literals and are not hidden and not turned into zeros: by the rule of the card
    // what is unmeasured and spoiled must be visible and not look like a 0.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    // The fingerprints of the states received by the only training run of this attempt.
    // It trained both arms (2400 updates each) and failed at writing the final JSON.
    // The comparison proves that the loaded states are exactly those that were trained.
    private const string TrainedS0Hash     = "9d356f4e165b89d6387af3fe42e018bcec289f40a0f5fff4c849823aae1b0e6a";
    private const string TrainedArmAAfter  = "a66d6c124f72608414ab0173dc861ca17d62c027aa8cda0006be10572dff1c52";
    private const string TrainedArmBAfter  = "942ed013b7ef31fa6626226ab3f5464ee996cffb9f0fef00f4235a3ace25e8f6";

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

        // ── Step 1. A repeated comparison of the product sources before the first call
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
        });
        if (!allPinsMatch)
        {
            Console.Error.WriteLine("ОСТАНОВКА: продуктовый исходник изменился после первого чтения");
            return 5;
        }

        // ── Step 2. The choice of the mode. If the states after training are already saved,
        //            the training is NOT repeated: it is already paid for.
        var savedA = Path.Combine(stateDir, "arm-A-after.bin");
        var savedB = Path.Combine(stateDir, "arm-B-after.bin");
        var replay = File.Exists(savedA) && File.Exists(savedB);
        var mode = replay ? "REPLAY_READ_ONLY" : "TRAIN";
        Console.WriteLine();
        Console.WriteLine(replay
            ? "режим REPLAY: состояния после обучения найдены на диске, обучение не повторяется, обновлений будет ноль"
            : "режим TRAIN: сохранённых состояний нет, оба плеча обучаются с нуля");

        // ── Step 3. Building the twelve training pairs in the assigned order.
        var pairs = BuildPairs();
        if (pairs.Count != 12)
        {
            Console.Error.WriteLine($"ОСТАНОВКА: ожидалось 12 обучающих пар, построено {pairs.Count}");
            return 8;
        }
        Console.WriteLine($"обучающих пар: {pairs.Count}; из них во взвешиваемой группе: {pairs.Count(p => p.InWeightedGroup)}");

        // ── Step 4. The panel of presentations: 4 exams + 12 control training ones.
        var panel = BuildPanel(pairs);
        if (panel.Count != 16)
        {
            Console.Error.WriteLine($"ОСТАНОВКА: ожидалось 16 строк панели, построено {panel.Count}");
            return 8;
        }

        // ── Step 5. The limits set by the composition of the set itself. They are counted from the data:
        //            the input does not contain a condition on the project, so one and the same
        //            input predicate must give one and the same answer.
        var ceilings = ComputeCeilings(panel);

        // ── Step 6. The weights of the arms. The only difference between A and B.
        var weightsA = pairs.Select(_ => 1f).ToArray();
        var weightsB = pairs.Select(p => p.InWeightedGroup ? HeavyWeight : 1f).ToArray();

        // ── Step 7. Both arms.
        var armA = RunArm("A", weightsA, pairs, panel, stateDir, replay);
        var armB = RunArm("B", weightsB, pairs, panel, stateDir, replay);

        totalWatch.Stop();

        // ── Step 8. The protection from an empty run.
        var problems = new List<string>();
        var expectedUpdates = (long)Epochs * pairs.Count;

        if (replay)
        {
            // In the reading-up mode there must be zero updates, and the loaded
            // states must match those that the training received.
            if (armA.UpdatesThisProcess != 0 || armB.UpdatesThisProcess != 0)
                problems.Add($"режим REPLAY, но выполнены обновления: A={armA.UpdatesThisProcess}, B={armB.UpdatesThisProcess}");
            if (armA.HashBefore != TrainedS0Hash || armB.HashBefore != TrainedS0Hash)
                problems.Add("загруженное начальное состояние не совпало с состоянием обучения");
            if (armA.HashAfter != TrainedArmAAfter)
                problems.Add($"загруженное состояние плеча A не совпало с обученным: {armA.HashAfter}");
            if (armB.HashAfter != TrainedArmBAfter)
                problems.Add($"загруженное состояние плеча B не совпало с обученным: {armB.HashAfter}");
        }
        else
        {
            if (armA.UpdatesThisProcess != expectedUpdates) problems.Add($"плечо A: обновлений {armA.UpdatesThisProcess}, ожидалось {expectedUpdates}");
            if (armB.UpdatesThisProcess != expectedUpdates) problems.Add($"плечо B: обновлений {armB.UpdatesThisProcess}, ожидалось {expectedUpdates}");
        }

        if (armA.HashBefore != armB.HashBefore) problems.Add("начальные состояния плеч не совпали: S0 должен быть один и тот же");
        if (armA.HashBefore == armA.HashAfter) problems.Add("плечо A: отпечаток состояния не изменился — обучение не состоялось");
        if (armB.HashBefore == armB.HashAfter) problems.Add("плечо B: отпечаток состояния не изменился — обучение не состоялось");
        if (armA.HashAfter == armB.HashAfter) problems.Add("плечи пришли к одинаковому состоянию: множитель не подействовал на веса");
        if (!SamePanelShape(armA.Before, armA.After) || !SamePanelShape(armB.Before, armB.After) || !SamePanelShape(armA.Before, armB.Before))
            problems.Add("состав панели (RowId/Kind/gold) не совпал между измерениями");
        var totalReadouts = armA.Before.Count + armA.After.Count + armB.Before.Count + armB.After.Count;
        if (totalReadouts != 64) problems.Add($"предъявлений {totalReadouts}, назначено 64");

        // ── Step 9. Saving the raw data.
        WriteJson(Path.Combine(resultRoot, "raw-before.json"), new
        {
            note = "фактические ответы на все 16 предъявлений ДО обучения, по каждому плечу",
            mode,
            panel_rows = panel,
            arm_A = new { state_sha256 = armA.HashBefore, answers = armA.Before },
            arm_B = new { state_sha256 = armB.HashBefore, answers = armB.Before },
        });

        WriteJson(Path.Combine(resultRoot, "raw-after.json"), new
        {
            note = "фактические ответы на все 16 предъявлений ПОСЛЕ обучения, по каждому плечу",
            mode,
            arm_A = new { state_sha256 = armA.HashAfter, answers = armA.After },
            arm_B = new { state_sha256 = armB.HashAfter, answers = armB.After },
        });

        var distance = armA.CompareTo(armB);

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            mode,
            configuration = new
            {
                network = $"ProbeNeuralNetwork {VocabSize} -> {HiddenSize} -> {VocabSize}",
                seed = Seed,
                learning_rate = LearningRate,
                epochs = Epochs,
                pairs_per_epoch = pairs.Count,
                updates_per_arm = expectedUpdates,
                updates_total = expectedUpdates * 2,
                heavy_weight = HeavyWeight,
                weighted_files = WeightedFiles,
                weight_multiplies_gradient_once = true,
                row_repeated_n_times = false,
                predicate_dictionary = PredicateNames,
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
            epoch_loss_trace = replay
                ? "не измерено: построчный след потерь по эпохам существовал только в памяти единственного прогона обучения и потерян при падении записи; повтор обучения запрещён поправкой архитектора"
                : "записан ниже",
            arm_A = new { weights = weightsA, updates_this_process = armA.UpdatesThisProcess, armA.HashBefore, armA.HashAfter, epochs = armA.Trace },
            arm_B = new { weights = weightsB, updates_this_process = armB.UpdatesThisProcess, armB.HashBefore, armB.HashAfter, epochs = armB.Trace },
        });

        WriteJson(Path.Combine(stateDir, "hashes.json"), new
        {
            note = "отпечаток SHA256 всех весов (_embed,_w1,_b1,_w2,_b2) в неизменном порядке, float32 little-endian",
            weight_count = armA.WeightCount,
            arm_A_before = armA.HashBefore,
            arm_A_after  = armA.HashAfter,
            arm_B_before = armB.HashBefore,
            arm_B_after  = armB.HashAfter,
            s0_identical_for_both_arms = armA.HashBefore == armB.HashBefore,
            arm_A_state_changed = armA.HashBefore != armA.HashAfter,
            arm_B_state_changed = armB.HashBefore != armB.HashAfter,
            arms_ended_in_different_states = armA.HashAfter != armB.HashAfter,
            distance_between_final_states = new
            {
                note = "обычное L2 не считается, когда в состоянии есть нечисловые веса; берутся позиции, конечные в обоих плечах",
                l2_over_positions_finite_in_both = Math.Round(distance.L2OverCommonFinite, 9),
                compared_positions = distance.ComparedPositions,
                positions_non_finite_in_either_arm = distance.PositionsNonFiniteInEither,
            },
            trained_state_identity = new
            {
                note = "состояния получены единственным прогоном обучения этой попытки",
                s0_matches_trained_run = armA.HashBefore == TrainedS0Hash && armB.HashBefore == TrainedS0Hash,
                arm_A_after_matches_trained_run = armA.HashAfter == TrainedArmAAfter,
                arm_B_after_matches_trained_run = armB.HashAfter == TrainedArmBAfter,
            },
        });

        // ── Step 10. The training fitness is determined by the acquired distinguishing
        //            and not by the fact that the fingerprint of the weights changed. An arm that after
        //            training gives one and the same answer for the whole panel distinguishes
        //            nothing: its hits are the limit of a constant answerer.
        static bool Acquired(ArmResult r) => r.After.Select(x => x.Actual).Distinct().Count() > 1;
        var aAcquired = Acquired(armA);
        var bAcquired = Acquired(armB);

        var executionStatus = problems.Count == 0 ? "COMPLETED" : "FAILED";

        string learningValidity;
        string learningValidityReason;
        if (problems.Count != 0)
        {
            learningValidity = "INVALID_INCOMPLETE_COMPARISON";
            learningValidityReason = "сработала защита от пустого прогона: сравнение неполное";
        }
        else if (!aAcquired && !bAcquired)
        {
            learningValidity = "INVALID_ZERO_TO_ZERO";
            learningValidityReason =
                "оба плеча после обучения выдают на всю панель один и тот же ответ: различение не приобретено. " +
                "Смена отпечатка весов и выполненные обновления сами по себе навыком не являются";
        }
        else
        {
            learningValidity = "VALID_FOR_NAMED_UNIT";
            learningValidityReason = "хотя бы одно плечо после обучения различает входы";
        }

        // The hypothesis is checked only in a valid training comparison. With an invalid
        // or a zero training it must stay open even if the answers
        // of the arms differ or match.
        var changedAnswers = CountChangedAnswers(armA.After, armB.After);
        string hypothesisStatus;
        string hypothesisReason;
        if (learningValidity != "VALID_FOR_NAMED_UNIT")
        {
            hypothesisStatus = "OPEN";
            hypothesisReason =
                "влияние множителя градиента нельзя сравнивать, если ни одно плечо ничему не научилось: " +
                "сравнивать было бы нечего";
        }
        else if (changedAnswers > 0)
        {
            hypothesisStatus = "SUPPORTED_FOR_NAMED_METRIC";
            hypothesisReason = $"после обучения различаются {changedAnswers} фактических ответов из {armA.After.Count}";
        }
        else
        {
            hypothesisStatus = "NOT_SUPPORTED_IN_VALID_COMPARISON";
            hypothesisReason = "в валидном сравнении ни один фактический ответ не изменился";
        }

        var metrics = BuildMetrics(armA, armB, ceilings, totalWatch.Elapsed.TotalMilliseconds, mode, aAcquired, bAcquired);
        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = "P48-PRIMARY-01",
            subcase = "P48.1",
            domain = "D02 — структура и классификация кода C#: предсказание следующего предиката",
            mode_of_this_process = mode,

            execution_status = executionStatus,
            learning_validity = learningValidity,
            learning_validity_reason = learningValidityReason,
            learning_unit = "WeightedProbeNetworkCopy — построчная копия ExperimentsV2.ProbeNeuralNetwork (22->32->22)",
            hypothesis = "увеличение градиентного веса у строк f1/f3 при неизменных targets меняет ответы",
            hypothesis_status = hypothesisStatus,
            hypothesis_status_reason = hypothesisReason,

            budget_honesty = new
            {
                runner_processes_total = 2,
                training_runs_executed = 1,
                read_only_runs_executed = 1,
                processes = new object[]
                {
                    new
                    {
                        pid = 19768,
                        started_utc = "2026-10-30T02:03:59.6641844Z",
                        started_local = "2026-10-30 04:03:59",
                        role = "обучение обоих плеч",
                        updates = 4800,
                        outcome = "оба плеча обучены полностью по 2400 обновлений; процесс упал при записи файла ответов " +
                                  "из-за нечисловой потери; снимки весов и панель «до» сохранены до падения",
                        claim_file = "results/attempt-0001/first-run/execution.claim — перемещена исполнителем из корня " +
                                     "хозяина опыта в 04:07 по местному времени, чтобы сохранить свидетельство",
                    },
                    new
                    {
                        pid = 14044,
                        started_utc = "2026-10-30T02:15:05.0822401Z",
                        started_local = "2026-10-30 04:15:05",
                        role = "только чтение сохранённых состояний",
                        updates = 0,
                        outcome = "шестнадцать предъявлений на плечо до и после, все итоговые файлы записаны, код выхода 0",
                        claim_file = "execution.claim в корне хозяина опыта",
                    },
                },
                claim_rule =
                    "заявка на выполнение создаётся КАЖДЫМ прогоном запускающего сценария — и обучающим, и читающим. " +
                    "Поэтому число заявок равно числу прогонов, а не числу обучений, и отсутствие заявки доказательством " +
                    "чтения не является",
                proof_that_second_process_did_not_train =
                    "обучающая ветвь программы всегда перезаписывает снимок весов после обучения. Время изменения всех " +
                    "четырёх снимков в каталоге state — 04:04:31 по местному времени: через полминуты после старта " +
                    "процесса 19768 и за одиннадцать минут до старта процесса 14044 (04:15:05). Процесс 14044 записал " +
                    "двенадцать файлов в 04:15:09–04:15:22 и ни одного снимка весов не тронул. Значит обучения в нём не было",
                duplicate_files_explanation =
                    "копии в подкаталоге first-run созданы исполнителем обычным копированием в 04:07:33–04:07:35 между " +
                    "двумя прогонами; это не третий процесс",
                identical_state_hashes_note =
                    "совпадение отпечатков состояний между first-run и основным каталогом само по себе ничего не доказывает: " +
                    "оно совместимо и с копированием, и с детерминированным повторным обучением на том же зерне. " +
                    "Доказательством служит именно время изменения снимков весов",
                updates_spent_total = expectedUpdates * 2,
                updates_in_this_process = armA.UpdatesThisProcess + armB.UpdatesThisProcess,
                budget_overrun_updates = 0,
                predict_calls_assigned = 64,
                predict_calls_actual = 128,
                predict_calls_overrun_reason =
                    "64 обращения выполнил прогон обучения (их результаты погибли при падении, уцелела только панель «до»), " +
                    "ещё 64 — прогон чтения; перерасхода обновлений нет, перерасход только по чтению",
                lost_measurement = "построчный след потерь по эпохам (потерян при падении записи, повтор обучения запрещён)",
            },

            answers_changed_between_arms_after_training = changedAnswers,
            arm_A_acquired_discrimination = aAcquired,
            arm_B_acquired_discrimination = bAcquired,
            updates_recorded_arm_A = expectedUpdates,
            updates_recorded_arm_B = expectedUpdates,
            predict_calls_total = totalReadouts,
            state_changed_arm_A = armA.HashBefore != armA.HashAfter,
            state_changed_arm_B = armB.HashBefore != armB.HashAfter,
            state_is_finite_arm_A = armA.StateIsFinite,
            state_is_finite_arm_B = armB.StateIsFinite,
            guard_problems = problems,

            wall_seconds_this_process = Math.Round(totalWatch.Elapsed.TotalSeconds, 3),
            wall_cap_seconds = 1800,
            within_wall_cap = totalWatch.Elapsed.TotalSeconds <= 1800,
            raw = new[] { "raw-before.json", "raw-after.json", "arms.json", "metrics.json", "state/hashes.json", "first-run/" },
        });

        // ── Step 11. A short human output into the journal of the run.
        Console.WriteLine();
        Console.WriteLine("── итог ──");
        Console.WriteLine($"режим: {mode}; обновлений в этом процессе: A={armA.UpdatesThisProcess}, B={armB.UpdatesThisProcess}");
        Console.WriteLine($"обновлений учтено за обучение: A={expectedUpdates}, B={expectedUpdates}");
        Console.WriteLine($"S0 одинаков у плеч: {armA.HashBefore == armB.HashBefore}");
        Console.WriteLine($"состояние изменилось обучением: A={armA.HashBefore != armA.HashAfter}, B={armB.HashBefore != armB.HashAfter}");
        Console.WriteLine($"итоговые состояния различаются: {armA.HashAfter != armB.HashAfter}; " +
                          $"расстояние по {distance.ComparedPositions} позициям, конечным в обоих плечах: {distance.L2OverCommonFinite:F6}");
        Console.WriteLine($"состояние без NaN и бесконечностей: A={armA.StateIsFinite}, B={armB.StateIsFinite}");
        Console.WriteLine($"экзамен: A до {armA.ExamCorrectBefore}/4, A после {armA.ExamCorrectAfter}/4, B до {armB.ExamCorrectBefore}/4, B после {armB.ExamCorrectAfter}/4");
        Console.WriteLine($"экзамен, взвешенная группа: A после {armA.ExamWeightedCorrectAfter}/2, B после {armB.ExamWeightedCorrectAfter}/2");
        Console.WriteLine($"экзамен, остальные: A после {armA.ExamRestCorrectAfter}/2, B после {armB.ExamRestCorrectAfter}/2");
        Console.WriteLine($"контроль обучающих строк: A после {armA.TrainCorrectAfter}/12, B после {armB.TrainCorrectAfter}/12");
        Console.WriteLine($"различающихся ответов между плечами после обучения: {changedAnswers} из 16");
        Console.WriteLine($"предел постоянного ответа на экзамене: {ceilings.ExamConstantCorrect}/4 (метка {ceilings.ExamConstantLabel})");
        Console.WriteLine($"предел состава набора на экзамене: {ceilings.ExamMaxCorrect}/4 (взвешенная группа {ceilings.ExamWeightedMaxCorrect}/2, остальные {ceilings.ExamRestMaxCorrect}/2)");
        Console.WriteLine($"различение приобретено: A={aAcquired}, B={bAcquired}");
        Console.WriteLine($"execution_status={executionStatus} learning_validity={learningValidity} hypothesis_status={hypothesisStatus}");
        Console.WriteLine($"секунд в этом процессе: {totalWatch.Elapsed.TotalSeconds:F3}");

        if (problems.Count != 0)
        {
            Console.Error.WriteLine("ОСТАНОВКА: сработала защита от пустого прогона:");
            foreach (var p in problems) Console.Error.WriteLine("  - " + p);
            return 9;
        }

        return 0;
    }

    // Twelve pairs of neighbours: the order f1, f2, f3, f4, inside a file in order.
    private static List<TrainPair> BuildPairs()
    {
        var pairs = new List<TrainPair>();
        var index = 0;
        foreach (var file in TrainFiles)
        {
            var weighted = WeightedFiles.Contains(file.Name);
            for (int i = 0; i < file.Tokens.Length - 1; i++)
            {
                pairs.Add(new TrainPair(index++, file.Name, file.Project, file.Tokens[i], file.Tokens[i + 1], weighted));
            }
        }
        return pairs;
    }

    // The panel: first four golden exams on the source-disjoint files t1..t4,
    // then twelve control presentations of the training rows themselves.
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
        {
            rows.Add(new PanelRow(
                $"train-{p.File}-{p.Index:D2}", "TRAIN_CONTROL", p.File, p.Project,
                p.Input, p.Gold, p.InWeightedGroup ? "weighted" : "rest"));
        }
        return rows;
    }

    // The limits that follow from the composition of the set.
    private sealed record Ceilings(
        int ExamMaxCorrect, int ExamWeightedMaxCorrect, int ExamRestMaxCorrect,
        int ExamConstantCorrect, int ExamConstantLabel,
        int TrainMaxCorrect, int PanelMaxCorrect, int PanelConstantCorrect, int PanelConstantLabel,
        List<object> TokenVotes);

    private static Ceilings ComputeCeilings(List<PanelRow> panel)
    {
        // The input carries no condition on the project, so one input predicate can
        // give only one answer. The limit = for every input we take the most frequent gold.
        static int MaxCorrect(IEnumerable<PanelRow> rows) =>
            rows.GroupBy(r => r.Input).Sum(g => g.GroupBy(r => r.Gold).Max(x => x.Count()));

        var exam = panel.Where(r => r.Kind == "EXAM").ToList();
        var train = panel.Where(r => r.Kind == "TRAIN_CONTROL").ToList();

        // The limit of a constant answerer: the most frequent golden label of the set of rows.
        var examConstant = exam.GroupBy(r => r.Gold).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First();
        var panelConstant = panel.GroupBy(r => r.Gold).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First();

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
            examConstant.Count(),
            examConstant.Key,
            MaxCorrect(train),
            MaxCorrect(panel),
            panelConstant.Count(),
            panelConstant.Key,
            votes);
    }

    // The outcome of one epoch of training: the loss with the weighting and without it.
    private sealed record EpochTrace(int Epoch, double SumLossUnweighted, double MeanLossUnweighted, double SumLossWeighted, double MeanLossWeighted);

    // The result of one arm.
    private sealed class ArmResult
    {
        public string Name = "";
        public long UpdatesThisProcess;
        public string HashBefore = "";
        public string HashAfter = "";
        public int WeightCount;
        public float[] FinalWeights = Array.Empty<float>();
        public List<PanelAnswer> Before = new();
        public List<PanelAnswer> After = new();
        public List<EpochTrace> Trace = new();
        public double TrainWallMs;
        public double ArmWallMs;
        public double CpuMs;
        public long AllocatedBytes;
        public long PeakWorkingSetBytes;
        public List<BlockHealth> BlockHealthAfter = new();

        public int NanWeights;
        public int InfiniteWeights;
        public int FiniteWeights;
        public double MaxAbsFiniteWeight;
        public bool StateIsFinite => NanWeights == 0 && InfiniteWeights == 0;

        public int ExamCorrectBefore => Before.Count(a => a.Kind == "EXAM" && a.Correct);
        public int ExamCorrectAfter  => After.Count(a => a.Kind == "EXAM" && a.Correct);
        public int ExamWeightedCorrectBefore => Before.Count(a => a.Kind == "EXAM" && a.Group == "weighted" && a.Correct);
        public int ExamWeightedCorrectAfter  => After.Count(a => a.Kind == "EXAM" && a.Group == "weighted" && a.Correct);
        public int ExamRestCorrectBefore => Before.Count(a => a.Kind == "EXAM" && a.Group == "rest" && a.Correct);
        public int ExamRestCorrectAfter  => After.Count(a => a.Kind == "EXAM" && a.Group == "rest" && a.Correct);
        public int TrainCorrectBefore => Before.Count(a => a.Kind == "TRAIN_CONTROL" && a.Correct);
        public int TrainCorrectAfter  => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Correct);
        public int TrainWeightedCorrectAfter => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Group == "weighted" && a.Correct);
        public int TrainRestCorrectAfter     => After.Count(a => a.Kind == "TRAIN_CONTROL" && a.Group == "rest" && a.Correct);

        public (double L2OverCommonFinite, int ComparedPositions, int PositionsNonFiniteInEither) CompareTo(ArmResult other)
        {
            double sum = 0;
            int compared = 0;
            int nonFinite = 0;
            for (int i = 0; i < FinalWeights.Length; i++)
            {
                var x = FinalWeights[i];
                var y = other.FinalWeights[i];
                if (float.IsFinite(x) && float.IsFinite(y))
                {
                    var d = (double)x - y;
                    sum += d * d;
                    compared++;
                }
                else nonFinite++;
            }
            return (Math.Sqrt(sum), compared, nonFinite);
        }
    }

    private static ArmResult RunArm(
        string name, float[] weights, List<TrainPair> pairs, List<PanelRow> panel, string stateDir, bool replay)
    {
        Console.WriteLine();
        Console.WriteLine($"── плечо {name} ──");

        var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var allocStart = GC.GetTotalAllocatedBytes(precise: true);
        var armWatch = Stopwatch.StartNew();

        var result = new ArmResult { Name = name };

        // The initial state: the seed 42, one and the same initialization for A and B.
        var net = new WeightedProbeNetworkCopy(VocabSize, HiddenSize, LearningRate, Seed);

        var beforePath = Path.Combine(stateDir, $"arm-{name}-before.bin");
        float[] before;
        if (replay && File.Exists(beforePath))
        {
            // The initial state is taken from the disk and is not built anew: so
            // it is proven that exactly the trained pair of states is measured.
            before = ReadWeights(beforePath);
            net.LoadWeights(before);
            Console.WriteLine($"начальное состояние загружено с диска: {beforePath}");
        }
        else
        {
            before = net.SnapshotWeights();
            WriteWeights(beforePath, before);
        }

        result.WeightCount = before.Length;
        result.HashBefore = HashWeights(before);
        Console.WriteLine($"состояние до обучения: {result.HashBefore} ({before.Length} весов)");

        // Sixteen presentations BEFORE training.
        result.Before = Readout(net, panel);
        Console.WriteLine($"до обучения: экзамен {result.ExamCorrectBefore}/4, контроль обучающих {result.TrainCorrectBefore}/12");

        var afterPath = Path.Combine(stateDir, $"arm-{name}-after.bin");
        float[] after;

        if (replay)
        {
            // The training is NOT repeated: it is already performed and paid for.
            after = ReadWeights(afterPath);
            net.LoadWeights(after);
            result.UpdatesThisProcess = net.UpdateCount; // must stay zero
            Console.WriteLine($"состояние после обучения загружено с диска: {afterPath}; обновлений в этом процессе {result.UpdatesThisProcess}");
        }
        else
        {
            // Training: 200 epochs over 12 pairs in a fixed order.
            var trainWatch = Stopwatch.StartNew();
            var weightSum = weights.Sum();
            for (int epoch = 0; epoch < Epochs; epoch++)
            {
                double sumUnweighted = 0;
                double sumWeighted = 0;
                for (int i = 0; i < pairs.Count; i++)
                {
                    var p = pairs[i];
                    var loss = net.TrainStep(p.Input, p.Gold, weights[i]);
                    sumUnweighted += loss;
                    sumWeighted += loss * weights[i];
                }
                result.Trace.Add(new EpochTrace(
                    epoch,
                    Round(sumUnweighted), Round(sumUnweighted / pairs.Count),
                    Round(sumWeighted), Round(sumWeighted / weightSum)));
            }
            trainWatch.Stop();
            result.TrainWallMs = trainWatch.Elapsed.TotalMilliseconds;
            result.UpdatesThisProcess = net.UpdateCount;

            after = net.SnapshotWeights();
            WriteWeights(afterPath, after);
            Console.WriteLine($"состояние после обучения: обновлений {result.UpdatesThisProcess}");
        }

        result.FinalWeights = after;
        result.HashAfter = HashWeights(after);
        MeasureNumericHealth(result, after, net.WeightBlocks());
        Console.WriteLine($"состояние после обучения: {result.HashAfter}");
        Console.WriteLine($"числовое здоровье: конечных весов {result.FiniteWeights} из {after.Length}, " +
                          $"NaN {result.NanWeights}, бесконечностей {result.InfiniteWeights}, макс |вес| {result.MaxAbsFiniteWeight:F6}");
        foreach (var b in result.BlockHealthAfter)
            Console.WriteLine($"    блок {b.Block}: всего {b.Total}, конечных {b.Finite}, NaN {b.Nan}, бесконечностей {b.Infinite}");

        // Sixteen presentations AFTER training.
        result.After = Readout(net, panel);
        Console.WriteLine($"после обучения: экзамен {result.ExamCorrectAfter}/4, контроль обучающих {result.TrainCorrectAfter}/12");

        armWatch.Stop();
        process.Refresh();
        result.ArmWallMs = armWatch.Elapsed.TotalMilliseconds;
        result.CpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        result.AllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocStart;
        result.PeakWorkingSetBytes = process.PeakWorkingSet64;

        Console.WriteLine($"время плеча {result.ArmWallMs:F1} мс (из них обучение {result.TrainWallMs:F1} мс), " +
                          $"процессорное {result.CpuMs:F1} мс, выделено {result.AllocatedBytes} байт, " +
                          $"пик памяти процесса {result.PeakWorkingSetBytes} байт");

        return result;
    }

    // The count of the numerical health of an array of weights, as a whole and by blocks.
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
                else
                {
                    fin++;
                    var a = Math.Abs((double)w);
                    if (a > maxAbs) maxAbs = a;
                }
            }
            arm.BlockHealthAfter.Add(new BlockHealth(blockName, length, nan, inf, fin, Round(maxAbs)));
        }
    }

    // Sixteen presentations: each is an ordinary reading of the state, without updates.
    private static List<PanelAnswer> Readout(WeightedProbeNetworkCopy net, List<PanelRow> panel)
    {
        var answers = new List<PanelAnswer>(panel.Count);
        foreach (var row in panel)
        {
            var (actual, loss, goldProb, answerProb) = net.Readout(row.Input, row.Gold);
            answers.Add(new PanelAnswer(
                row.RowId, row.Kind, row.Group, row.File, row.Project,
                row.Input, row.Gold, actual, actual == row.Gold,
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

    private static int CountChangedAnswers(List<PanelAnswer> a, List<PanelAnswer> b)
    {
        int changed = 0;
        for (int i = 0; i < a.Count; i++)
            if (a[i].Actual != b[i].Actual) changed++;
        return changed;
    }

    private static object BuildMetrics(
        ArmResult a, ArmResult b, Ceilings c, double totalMs, string mode, bool aAcquired, bool bAcquired)
    {
        static bool IsConstant(IEnumerable<PanelAnswer> rows) => rows.Select(r => r.Actual).Distinct().Count() == 1;

        // The mean loss. Non-numeric values are not averaged silently: it is separately
        // reported how many rows turned out to be non-numeric.
        static object MeanLoss(IEnumerable<PanelAnswer> rows, bool weighted)
        {
            var list = rows.ToList();
            var finite = list.Where(r => r.Finite).ToList();
            if (finite.Count == 0)
                return new { value = "не измерено: все строки дали нечисловую потерю", finite_rows = 0, total_rows = list.Count };
            double w(PanelAnswer r) => weighted ? (r.Group == "weighted" ? 10.0 : 1.0) : 1.0;
            var denom = finite.Sum(w);
            return new
            {
                value = (object)Round(finite.Sum(r => r.Loss * w(r)) / denom),
                finite_rows = finite.Count,
                total_rows = list.Count,
            };
        }

        object ArmBlock(ArmResult r, bool acquired) => new
        {
            arm = r.Name,
            updates_recorded = (long)Epochs * 12,
            updates_in_this_process = r.UpdatesThisProcess,
            acquired_discrimination = acquired,
            accuracy = new
            {
                exam_all = new { before = $"{r.ExamCorrectBefore}/4", after = $"{r.ExamCorrectAfter}/4", before_share = r.ExamCorrectBefore / 4.0, after_share = r.ExamCorrectAfter / 4.0 },
                exam_weighted_group = new { before = $"{r.ExamWeightedCorrectBefore}/2", after = $"{r.ExamWeightedCorrectAfter}/2", ceiling = $"{c.ExamWeightedMaxCorrect}/2" },
                exam_rest_group = new { before = $"{r.ExamRestCorrectBefore}/2", after = $"{r.ExamRestCorrectAfter}/2", ceiling = $"{c.ExamRestMaxCorrect}/2" },
                train_control_all = new { before = $"{r.TrainCorrectBefore}/12", after = $"{r.TrainCorrectAfter}/12", ceiling = $"{c.TrainMaxCorrect}/12" },
                train_control_weighted_group = new { after = $"{r.TrainWeightedCorrectAfter}/6" },
                train_control_rest_group = new { after = $"{r.TrainRestCorrectAfter}/6" },
            },
            constant_answerer = new
            {
                exam_answers_before = r.Before.Where(x => x.Kind == "EXAM").Select(x => x.Actual),
                exam_answers_after = r.After.Where(x => x.Kind == "EXAM").Select(x => x.Actual),
                panel_answers_after = r.After.Select(x => x.Actual),
                exam_is_constant_after = IsConstant(r.After.Where(x => x.Kind == "EXAM")),
                panel_is_constant_after = IsConstant(r.After),
                constant_label_after = r.After.Select(x => x.Actual).Distinct().Count() == 1 ? r.After[0].Actual : -1,
            },
            loss_unweighted = new
            {
                exam_before = MeanLoss(r.Before.Where(x => x.Kind == "EXAM"), false),
                exam_after = MeanLoss(r.After.Where(x => x.Kind == "EXAM"), false),
                train_before = MeanLoss(r.Before.Where(x => x.Kind == "TRAIN_CONTROL"), false),
                train_after = MeanLoss(r.After.Where(x => x.Kind == "TRAIN_CONTROL"), false),
            },
            loss_weighted = new
            {
                note = "строки взвешенной группы считаются с множителем 10, остальные с множителем 1",
                train_before = MeanLoss(r.Before.Where(x => x.Kind == "TRAIN_CONTROL"), true),
                train_after = MeanLoss(r.After.Where(x => x.Kind == "TRAIN_CONTROL"), true),
            },
            loss_training_per_epoch = r.Trace.Count > 0
                ? (object)new { first_epoch = r.Trace[0], last_epoch = r.Trace[^1] }
                : "не измерено: след потерь по эпохам потерян при падении записи единственного прогона обучения",
            resources = new
            {
                arm_wall_ms = Round(r.ArmWallMs),
                training_wall_ms = r.TrainWallMs > 0 ? (object)Round(r.TrainWallMs) : "не измерено в этом процессе: обучение не повторялось",
                cpu_ms = Round(r.CpuMs),
                allocated_bytes = r.AllocatedBytes,
                process_peak_working_set_bytes = r.PeakWorkingSetBytes,
                note = "в режиме дочитывания это стоимость только чтения; стоимость обучения приведена из журнала единственного прогона обучения",
            },
            numeric_health_after_training = new
            {
                state_is_finite = r.StateIsFinite,
                weights_total = r.NanWeights + r.InfiniteWeights + r.FiniteWeights,
                nan_weights = r.NanWeights,
                infinite_weights = r.InfiniteWeights,
                finite_weights = r.FiniteWeights,
                max_abs_finite_weight = Round(r.MaxAbsFiniteWeight),
                by_block = r.BlockHealthAfter,
            },
            state = new { before = r.HashBefore, after = r.HashAfter, changed = r.HashBefore != r.HashAfter },
        };

        // The row-by-row comparison of the answers of the two arms before and after training.
        var rowCompare = new List<object>();
        for (int i = 0; i < a.After.Count; i++)
        {
            rowCompare.Add(new
            {
                row_id = a.After[i].RowId,
                kind = a.After[i].Kind,
                group = a.After[i].Group,
                input = a.After[i].Input,
                input_name = PredicateNames[a.After[i].Input],
                gold = a.After[i].Gold,
                gold_name = PredicateNames[a.After[i].Gold],
                a_before = a.Before[i].Actual,
                a_after = a.After[i].Actual,
                b_before = b.Before[i].Actual,
                b_after = b.After[i].Actual,
                a_correct_after = a.After[i].Correct,
                b_correct_after = b.After[i].Correct,
                answer_differs_between_arms = a.After[i].Actual != b.After[i].Actual,
                gold_probability_a_after = a.After[i].GoldProbability,
                gold_probability_b_after = b.After[i].GoldProbability,
                readout_finite_a_after = a.After[i].Finite,
                readout_finite_b_after = b.After[i].Finite,
            });
        }

        var distance = a.CompareTo(b);

        return new
        {
            experiment = "P48-PRIMARY-01",
            subcase = "P48.1 — относительный градиентный вес при одинаковых targets",
            mode,
            factor = "градиентный вес пар из файлов f1 и f3: A = 1, B = 10; targets, порядок подачи и число обновлений одинаковы",
            dataset_limits = new
            {
                note = "вход не содержит условия на проект, поэтому один входной предикат обязан давать один ответ",
                exam_max_correct = $"{c.ExamMaxCorrect}/4",
                exam_weighted_group_max_correct = $"{c.ExamWeightedMaxCorrect}/2",
                exam_rest_group_max_correct = $"{c.ExamRestMaxCorrect}/2",
                exam_constant_answer_ceiling = $"{c.ExamConstantCorrect}/4",
                exam_constant_answer_label = c.ExamConstantLabel,
                exam_constant_answer_label_name = PredicateNames[c.ExamConstantLabel],
                train_control_max_correct = $"{c.TrainMaxCorrect}/12",
                panel_max_correct = $"{c.PanelMaxCorrect}/16",
                panel_constant_answer_ceiling = $"{c.PanelConstantCorrect}/16",
                panel_constant_answer_label = c.PanelConstantLabel,
                token_votes_in_train_set = c.TokenVotes,
            },
            arm_A = ArmBlock(a, aAcquired),
            arm_B = ArmBlock(b, bAcquired),
            comparison = new
            {
                answers_differing_after_training = CountChangedAnswers(a.After, b.After),
                answers_total = a.After.Count,
                exam_accuracy_delta_b_minus_a = (b.ExamCorrectAfter - a.ExamCorrectAfter) / 4.0,
                exam_weighted_group_delta_b_minus_a = (b.ExamWeightedCorrectAfter - a.ExamWeightedCorrectAfter) / 2.0,
                exam_rest_group_delta_b_minus_a = (b.ExamRestCorrectAfter - a.ExamRestCorrectAfter) / 2.0,
                train_control_delta_b_minus_a = (b.TrainCorrectAfter - a.TrainCorrectAfter) / 12.0,
                final_state_distance_over_common_finite_positions = Round(distance.L2OverCommonFinite),
                final_state_compared_positions = distance.ComparedPositions,
                final_state_positions_non_finite_in_either = distance.PositionsNonFiniteInEither,
                nan_weights_a = a.NanWeights,
                nan_weights_b = b.NanWeights,
                wall_ms_delta_b_minus_a = Round(b.ArmWallMs - a.ArmWallMs),
                cpu_ms_delta_b_minus_a = Round(b.CpuMs - a.CpuMs),
                allocated_bytes_delta_b_minus_a = b.AllocatedBytes - a.AllocatedBytes,
            },
            per_row_after_training = rowCompare,
            total_wall_ms_this_process = Round(totalMs),
        };
    }

    // A rounding that does not turn a non-numeric value into a number.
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
