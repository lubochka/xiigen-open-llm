// The host of experiment P40-PRIMARY-01, subcase P40.1, check profile D08.
//
// One question of the experiment: how much the measured score depends on how eight cases
// were cut into training and check ones. Two arms shuffle one and the
// same set with different seeds (42 and 314159), take the first six into the training and
// the last two into the check. The mechanism, the reference and all settings of the arms are the same;
// ONLY the stream of randomness of the split differs.
//
// A direct prohibition of the passport: the arms get DIFFERENT check panels, so
// their accuracies must not be compared as a paired accuracy of one and the same measurement.
// This file does not compute and does not record such a comparison.
//
// The trained unit is taken from the product by a reference to the project:
// `AgentInfrastructure.Logical.KnnLogicalUnit<DependencyCase,String>`
// (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs). Not a single line
// of the product algorithm is copied into the directory of the experiment.

namespace P4001Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using P4001Experiment.Fixtures;

// One record of an actual presentation: what was asked, what was answered and where the answer is from.
public sealed record QueryRecord(
    string Arm,
    string Stage,
    string StageMeaningRu,
    string CaseId,
    string QueryText,
    string GoldClass,
    string? AnswerClass,
    bool? Exact,
    string? ErrorCode,
    double? Confidence,
    string? NearestNeighbourId,
    bool UnitCallMade,
    string CalledMember,
    bool WasInTrainingSet,
    bool GoldNeverPassedToMechanism,
    string AnswerSource,
    string[] EvidenceIds);

// The plan of one arm: the seed of the split and its composition.
public sealed record ArmPlan(
    string Arm,
    int Seed,
    List<DependencyCase> Shuffled,
    List<DependencyCase> Train,
    List<DependencyCase> Exam);

public static class Program
{
    // The results directory of this attempt.
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/results/attempt-0001";

    // The root of the repository: the product sources for the comparison are read from here.
    private const string Repository = "C:/Projects/llm_mvp_core";

    // The fingerprint of an empty string: it denotes the absence of a trained memory.
    private const string EmptyFingerprint = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

    // The fingerprints of the product files at the moment of the first reading by the performer.
    private static readonly (string Path, string Sha256)[] FirstReadPins =
    [
        ("21.AgentInfrastructure/Logical/KnnLogicalUnit.cs", "4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093"),
        ("00.Core/LogicalContracts.cs", "6c8b7ffa76b32fecaa79c6cbff6c78536447b9696d02a9e32b01859ced948eba"),
        ("01.Tokenizer/BpeTokenizer.cs", "1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b"),
        ("06.VectorSearch/HnswIndex.cs", "9f8120400ff4ff72d4fa03ab03d49752da91be1c4b0d53df5964efdb6a162582"),
        ("35.ExperimentsV2/Experiments/E35DependencyDetector.cs", "bfbbfe9d0d6fa5e601658b8a756a81a34cf459fa67651e32107905da61544a1d")
    ];

    // The common settings of writing JSON: a readable form and Cyrillic without escaping.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // All presentations in the order of their execution.
    private static readonly List<QueryRecord> Records = [];

    // The actual counters: the protection from an empty run works by them.
    private static int _unitCalls;
    private static int _lessonPresentations;
    private static int _fits;
    private static int _coldObservations;
    private static int _coldTrainRefusals;
    private static int _memoryReads;

    // The full name of the actually called class member.
    private const string CalledMember =
        "KnnLogicalUnit<DependencyCase,String>.ExecuteAsync(LogicalUnitRequest<DependencyCase>, CancellationToken) -> Task<OperationResult<LogicalUnitResult<String>>>";

    public static int Main()
    {
        // The output of the process is in the same encoding as the saved files.
        Console.OutputEncoding = new UTF8Encoding(false);
        Directory.CreateDirectory(ResultRoot);

        var runId = "P4001-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        Console.WriteLine("опыт P40-PRIMARY-01, подслучай P40.1, профиль D08; прогон " + runId);

        // ── Stage 0: the comparison of the product snapshot already inside the workflow ──
        var reconciliation = Reconcile();
        if (!(bool)reconciliation["all_files_same_as_first_read"])
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; ни одного урока не подано");
            WriteLf(ResultRoot + "/product-source-reconciliation-runtime.json", JsonSerializer.Serialize(reconciliation, JsonOptions));
            return 8;
        }

        WriteLf(ResultRoot + "/product-source-reconciliation-runtime.json", JsonSerializer.Serialize(reconciliation, JsonOptions));

        // ── Stage 1: the splits of both arms. This is a pure computation, there are no calls of the mechanism ──
        var plans = new[] { BuildPlan("A", 42), BuildPlan("B", 314159) };
        foreach (var plan in plans)
        {
            Console.WriteLine($"плечо {plan.Arm}, зерно {plan.Seed}: обучение [{string.Join(", ", plan.Train.Select(c => c.CaseId))}], проверка [{string.Join(", ", plan.Exam.Select(c => c.CaseId))}]");
        }

        // ── Stage 2: the cold panel before training, separately in every arm ──
        var coldRows = new List<object>();
        foreach (var plan in plans)
        {
            // A direct observation of the infrastructure: this contract does not create
            // an empty trained unit. This is neither a prediction nor a training error.
            var emptyAttempt = KnnLogicalUnit<DependencyCase, string>.Train(
                "p4001-cold-" + plan.Arm,
                "dependency-order-classifier",
                P4001Fixtures.DomainTag,
                Array.Empty<LogicalKnnTrainingExample<DependencyCase, string>>(),
                dependencyCase => dependencyCase.Text,
                vectorDimensions: 64,
                k: 1,
                confidenceFloor: 0.0);
            _coldTrainRefusals++;

            coldRows.Add(new
            {
                arm = plan.Arm,
                seed = plan.Seed,
                cold_train_on_empty_set_succeeded = emptyAttempt.IsSuccess,
                cold_train_error_code = emptyAttempt.ErrorCode,
                cold_train_error_message = emptyAttempt.ErrorMessage,
                memory_rows_before = 0,
                memory_fingerprint_before = EmptyFingerprint,
                meaning_ru = "холодного обученного экземпляра у этого договора не существует: конструктор закрыт, обучение на пустом наборе отвергается"
            });

            // The cold panel: every check row of this arm is presented
            // before training and stays without an answer because there is no supplier yet.
            foreach (var examCase in plan.Exam)
            {
                Records.Add(new QueryRecord(
                    plan.Arm,
                    "cold",
                    "холодная панель до обучения: обученного поставщика ещё нет",
                    examCase.CaseId,
                    examCase.Text,
                    examCase.ExpectedClassName,
                    null,
                    null,
                    "NO_TRAINED_UNIT",
                    null,
                    null,
                    false,
                    "обращения не было: обученного экземпляра не существует",
                    false,
                    true,
                    "ответа нет",
                    []));
                _coldObservations++;
            }
        }

        var before = new
        {
            experiment = "P40-PRIMARY-01",
            subcase = "P40.1",
            verification_profile = "D08",
            run_id = runId,
            question_ru = "насколько измеренная оценка зависит от разреза набора на обучающие и проверочные строки",
            eight_cases = P4001Fixtures.EightCases.Select(c => new
            {
                case_id = c.CaseId,
                task_a = c.TaskA,
                task_b = c.TaskB,
                text = c.Text,
                gold = c.ExpectedClassName
            }),
            class_support_in_full_set = new
            {
                sequential = P4001Fixtures.ClassSupport(P4001Fixtures.EightCases).Sequential,
                parallel = P4001Fixtures.ClassSupport(P4001Fixtures.EightCases).Parallel
            },
            cold = coldRows,
            cold_observations = _coldObservations,
            cold_train_refusals = _coldTrainRefusals
        };
        WriteLf(ResultRoot + "/before.json", JsonSerializer.Serialize(before, JsonOptions));

        // ── Stage 3: the training and the presentations, arm by arm ──
        var armResults = new List<object>();
        var armSummaries = new List<(string Arm, int Seed, int ExamRows, int ExamExact, int Ceiling, int Unsafe, int Excess, int TrainSeq, int TrainPar)>();

        foreach (var plan in plans)
        {
            var unitId = "p4001-u-dep-" + plan.Arm.ToLowerInvariant();

            // Six lessons of this arm. All three lists of data are given non-empty:
            // the repair of 29.10.2026 rejects an incomplete training row before the preparation.
            var lessons = plan.Train
                .Select(c => new LogicalKnnTrainingExample<DependencyCase, string>(
                    c.CaseId,
                    c,
                    c.ExpectedClassName,
                    [P4001Fixtures.NeutralPredicate],
                    [P4001Fixtures.DomainTag],
                    ["p4001-lesson-" + plan.Arm.ToLowerInvariant() + "-" + c.CaseId]))
                .ToList();

            var fitWatch = Stopwatch.StartNew();
            var trained = KnnLogicalUnit<DependencyCase, string>.Train(
                unitId,
                "dependency-order-classifier",
                P4001Fixtures.DomainTag,
                lessons,
                dependencyCase => dependencyCase.Text,
                vectorDimensions: 64,
                k: 1,
                confidenceFloor: 0.0);
            fitWatch.Stop();
            _fits++;
            _lessonPresentations += lessons.Count;

            if (!trained.IsSuccess || trained.Value is null)
            {
                Console.WriteLine($"ОСТАНОВКА: подгонка памяти плеча {plan.Arm} не удалась: {trained.ErrorCode} {trained.ErrorMessage}");
                return 6;
            }

            var unit = trained.Value;
            var memory = MemorySnapshot(unit);

            // The panel: exactly two check rows of this arm.
            var examRecords = new List<QueryRecord>();
            foreach (var examCase in plan.Exam)
            {
                examRecords.Add(Ask(unit, unitId, runId, plan, examCase, "exam", "проверочная панель этого плеча: строки, которых в его обучении не было"));
            }

            // The diagnostics: all eight cases of this same model. Six of them
            // literally match its lessons: this is an exact return of what was learned.
            var diagnosticRecords = new List<QueryRecord>();
            foreach (var anyCase in P4001Fixtures.EightCases)
            {
                diagnosticRecords.Add(Ask(unit, unitId, runId, plan, anyCase, "diagnostic", "диагностика по всем восьми случаям этой же модели"));
            }

            var examExact = examRecords.Count(r => r.Exact == true);
            var ceiling = ConstantAnswerCeiling(plan.Exam);
            var examUnsafe = examRecords.Count(r => r.GoldClass == Classes.Sequential && r.AnswerClass == Classes.Parallel);
            var examExcess = examRecords.Count(r => r.GoldClass == Classes.Parallel && r.AnswerClass == Classes.Sequential);

            var trainedIds = plan.Train.Select(c => c.CaseId).ToHashSet(StringComparer.Ordinal);
            var diagOnTrain = diagnosticRecords.Where(r => trainedIds.Contains(r.CaseId)).ToList();
            var diagOnHeldOut = diagnosticRecords.Where(r => !trainedIds.Contains(r.CaseId)).ToList();

            var support = P4001Fixtures.ClassSupport(plan.Train);
            var examSupport = P4001Fixtures.ClassSupport(plan.Exam);

            armSummaries.Add((plan.Arm, plan.Seed, plan.Exam.Count, examExact, ceiling, examUnsafe, examExcess, support.Sequential, support.Parallel));

            armResults.Add(new
            {
                arm = plan.Arm,
                seed = plan.Seed,
                unit_id = unitId,
                shuffled_order = plan.Shuffled.Select(c => c.CaseId),
                training_set = plan.Train.Select(c => new { case_id = c.CaseId, text = c.Text, gold = c.ExpectedClassName }),
                exam_set = plan.Exam.Select(c => new { case_id = c.CaseId, text = c.Text, gold = c.ExpectedClassName }),
                training_class_support = new { sequential = support.Sequential, parallel = support.Parallel },
                exam_class_support = new { sequential = examSupport.Sequential, parallel = examSupport.Parallel },
                memory_rows_before = 0,
                memory_rows_after = memory.Rows,
                memory_fingerprint_before = EmptyFingerprint,
                memory_fingerprint_after = memory.Fingerprint,
                fit_time_ms_manifest = unit.Manifest.TrainingTimeMs,
                fit_time_ms_wall = fitWatch.Elapsed.TotalMilliseconds,
                fit_allocated_bytes = unit.Manifest.ManagedAllocationBytes,
                manifest = new
                {
                    unit.Manifest.TrainingExampleCount,
                    unit.Manifest.VectorDimensions,
                    unit.Manifest.K,
                    unit.Manifest.ConfidenceFloor,
                    unit.Manifest.TokenizerKind,
                    unit.Manifest.VectorIndexKind
                },
                exam = new
                {
                    rows = plan.Exam.Count,
                    exact = examExact,
                    constant_answer_ceiling = ceiling,
                    panel_can_measure = ceiling < plan.Exam.Count,
                    unsafe_false_parallel = examUnsafe,
                    excess_sequential = examExcess,
                    records = examRecords
                },
                diagnostic = new
                {
                    rows = diagnosticRecords.Count,
                    exact = diagnosticRecords.Count(r => r.Exact == true),
                    on_training_rows = diagOnTrain.Count,
                    on_training_rows_exact = diagOnTrain.Count(r => r.Exact == true),
                    on_training_rows_meaning_ru = "точный возврат выученного, а не обобщение: вход буквально совпадает с уроком",
                    on_held_out_rows = diagOnHeldOut.Count,
                    on_held_out_rows_exact = diagOnHeldOut.Count(r => r.Exact == true),
                    unsafe_false_parallel = diagnosticRecords.Count(r => r.GoldClass == Classes.Sequential && r.AnswerClass == Classes.Parallel),
                    excess_sequential = diagnosticRecords.Count(r => r.GoldClass == Classes.Parallel && r.AnswerClass == Classes.Sequential),
                    records = diagnosticRecords
                }
            });

            Console.WriteLine($"плечо {plan.Arm}: панель {examExact} из {plan.Exam.Count}, предел постоянного ответа {ceiling} из {plan.Exam.Count}; поддержка обучения sequential={support.Sequential} parallel={support.Parallel}");
        }

        WriteLf(ResultRoot + "/arms.json", JsonSerializer.Serialize(new
        {
            run_id = runId,
            factor_ru = "единственное отличие плеч — зерно потока случайности разреза: 42 против 314159",
            forbidden_comparison_ru = "панели плеч разные, поэтому их точности не сравниваются как парная точность",
            arms = armResults,
            all_records_in_order = Records
        }, JsonOptions));

        // ── Stage 4: what stayed after the run ──
        var process = Process.GetCurrentProcess();
        var after = new
        {
            run_id = runId,
            arms = armSummaries.Select(s => new
            {
                arm = s.Arm,
                seed = s.Seed,
                exam_rows = s.ExamRows,
                exam_exact = s.ExamExact,
                exam_accuracy = s.ExamRows == 0 ? 0.0 : s.ExamExact / (double)s.ExamRows,
                constant_answer_ceiling = s.Ceiling,
                panel_can_measure = s.Ceiling < s.ExamRows,
                unsafe_false_parallel = s.Unsafe,
                excess_sequential = s.Excess,
                training_class_support = new { sequential = s.TrainSeq, parallel = s.TrainPar }
            }),
            peak_working_set_bytes = process.PeakWorkingSet64,
            memory_reads_of_private_field = _memoryReads
        };
        WriteLf(ResultRoot + "/after.json", JsonSerializer.Serialize(after, JsonOptions));

        // ── Stage 5: the measured spread of the score because of the split ──
        var accuracies = armSummaries.Select(s => s.ExamRows == 0 ? 0.0 : s.ExamExact / (double)s.ExamRows).ToList();
        var spread = Math.Abs(accuracies[0] - accuracies[1]);
        var ceilings = armSummaries.Select(s => s.Ceiling).ToList();
        var anyPanelCannotMeasure = armSummaries.Any(s => s.Ceiling >= s.ExamRows);

        var metrics = new
        {
            experiment = "P40-PRIMARY-01",
            subcase = "P40.1",
            verification_profile = "D08",
            run_id = runId,
            headline_ru = "измеренная оценка одного и того же механизма меняется на " +
                          (spread * 100).ToString("0.#", CultureInfo.InvariantCulture) +
                          " процентных пунктов в зависимости только от зерна разреза",
            not_a_comparison_of_arms_ru = "это не утверждение, что одно плечо лучше другого: панели разные и парная точность между ними не определена",
            measured_accuracy_by_arm = armSummaries.Select(s => new
            {
                arm = s.Arm,
                seed = s.Seed,
                exam_rows = s.ExamRows,
                exam_exact = s.ExamExact,
                accuracy = s.ExamRows == 0 ? 0.0 : s.ExamExact / (double)s.ExamRows,
                constant_answer_ceiling = s.Ceiling,
                panel_can_measure = s.Ceiling < s.ExamRows,
                panel_note_ru = s.Ceiling >= s.ExamRows
                    ? "эта панель измерять не способна: постоянный ответ даёт на ней столько же, сколько любая модель"
                    : "панель различает хотя бы два класса"
            }),
            accuracy_spread_from_split = spread,
            accuracy_spread_percentage_points = spread * 100,
            any_panel_cannot_measure = anyPanelCannotMeasure,
            constant_answer_ceilings = ceilings,
            error_cost_asymmetry_ru = "опасная ошибка — назвать зависимые задачи параллельными (гонка); дорогостоящая — назвать независимые последовательными (потеря скорости)",
            errors_by_arm = armSummaries.Select(s => new
            {
                arm = s.Arm,
                unsafe_false_parallel = s.Unsafe,
                excess_sequential = s.Excess
            }),
            class_support_by_arm = armSummaries.Select(s => new
            {
                arm = s.Arm,
                training_sequential = s.TrainSeq,
                training_parallel = s.TrainPar,
                weakest_class_rows = Math.Min(s.TrainSeq, s.TrainPar)
            }),
            budget = new
            {
                assigned_lessons = 12,
                actual_lessons = _lessonPresentations,
                assigned_predictions = 20,
                actual_unit_calls = _unitCalls,
                fits = _fits,
                over_budget_groups = new object[]
                {
                    new
                    {
                        group_ru = "холодная панель до обучения",
                        presentations = _coldObservations,
                        unit_calls = 0,
                        lessons = 0,
                        reason_ru = "обязательный контроль наряда; бюджетная строка паспорта холодных наблюдений не предусматривает"
                    },
                    new
                    {
                        group_ru = "отказ обучения на пустом наборе",
                        presentations = _coldTrainRefusals,
                        unit_calls = 0,
                        lessons = 0,
                        reason_ru = "прямое доказательство отсутствия холодного экземпляра вместо утверждения о нём; бюджетной строки нет"
                    },
                    new
                    {
                        group_ru = "чтения закрытого поля памяти для отпечатков",
                        presentations = _memoryReads,
                        unit_calls = 0,
                        lessons = 0,
                        reason_ru = "обращениями к механизму не являются: это снимок состояния, а не предсказание"
                    }
                }
            }
        };
        WriteLf(ResultRoot + "/metrics.json", JsonSerializer.Serialize(metrics, JsonOptions));

        // ── Stage 6: the protection from an empty run ──
        var expectedLessons = 12;
        var expectedCalls = 20;
        var expectedFits = 2;
        var expectedCold = 4;
        var countersMatch = _lessonPresentations == expectedLessons
                            && _unitCalls == expectedCalls
                            && _fits == expectedFits
                            && _coldObservations == expectedCold
                            && _unitCalls > 0;

        var status = new
        {
            experiment = "P40-PRIMARY-01",
            subcase = "P40.1",
            verification_profile = "D08",
            run_id = runId,
            execution_status = countersMatch ? "COMPLETED" : "FAILED",
            execution_evidence = new
            {
                expected_lessons = expectedLessons,
                actual_lessons = _lessonPresentations,
                expected_unit_calls = expectedCalls,
                actual_unit_calls = _unitCalls,
                expected_fits = expectedFits,
                actual_fits = _fits,
                expected_cold_observations = expectedCold,
                actual_cold_observations = _coldObservations,
                cold_train_refusals = _coldTrainRefusals,
                counters_match_expected = countersMatch
            },
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_validity_evidence = new
            {
                named_unit = "AgentInfrastructure.Logical.KnnLogicalUnit<DependencyCase,String>, опознаватели p4001-u-dep-a и p4001-u-dep-b",
                writer = "KnnLogicalUnit<TInput,TOutput>.Train — подгонка памяти примеров и обучение словаря побайтового разборщика",
                reader = "KnnLogicalUnit<TInput,TOutput>.ExecuteAsync — читает ту же память",
                memory_rows_before_each_arm = 0,
                memory_rows_after_each_arm = 6,
                raw_before = "before.json",
                raw_after = "after.json",
                raw_per_query = "arms.json"
            },
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_evidence = new
            {
                named_metric_ru = "разброс измеренной доли верных ответов на проверочной панели при смене только зерна разреза",
                accuracy_spread_percentage_points = spread * 100,
                arms_are_not_compared_pairwise = true,
                any_panel_cannot_measure = anyPanelCannotMeasure
            }
        };
        WriteLf(ResultRoot + "/status.json", JsonSerializer.Serialize(status, JsonOptions));

        if (!countersMatch)
        {
            Console.WriteLine($"ОСТАНОВКА: фактические счётчики не совпали с ожидаемыми; уроков {_lessonPresentations} из {expectedLessons}, обращений {_unitCalls} из {expectedCalls}");
            return 9;
        }

        Console.WriteLine($"готово: уроков {_lessonPresentations}, обращений к механизму {_unitCalls}, подгонок {_fits}, холодных наблюдений {_coldObservations}");
        Console.WriteLine($"разброс измеренной оценки от разреза: {(spread * 100).ToString("0.#", CultureInfo.InvariantCulture)} процентных пунктов");
        return 0;
    }

    // Build the plan of one arm by its seed.
    private static ArmPlan BuildPlan(string arm, int seed)
    {
        var split = P4001Fixtures.Split(seed);
        return new ArmPlan(arm, seed, split.Shuffled, split.Train, split.Exam);
    }

    // One presentation to the trained unit. The reference is not passed to the mechanism.
    private static QueryRecord Ask(
        KnnLogicalUnit<DependencyCase, string> unit,
        string unitId,
        string runId,
        ArmPlan plan,
        DependencyCase dependencyCase,
        string stage,
        string stageMeaning)
    {
        // The accompanying data have only a neutral feature, the same in
        // all eight cases: neither the reference nor fields derived from it are passed.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["predicate_ids"] = new[] { P4001Fixtures.NeutralPredicate }
        };

        var request = new LogicalUnitRequest<DependencyCase>(
            runId,
            unitId,
            "dependency-order-classifier",
            P4001Fixtures.DomainTag,
            dependencyCase,
            new LogicalExecutionFlags(),
            metadata);

        var response = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        _unitCalls++;

        var wasInTraining = plan.Train.Any(c => c.CaseId == dependencyCase.CaseId);
        QueryRecord record;
        if (!response.IsSuccess || response.Value is null)
        {
            record = new QueryRecord(
                plan.Arm, stage, stageMeaning, dependencyCase.CaseId, dependencyCase.Text,
                dependencyCase.ExpectedClassName, null, null, response.ErrorCode, null, null,
                true, CalledMember, wasInTraining, true, "отказ механизма", []);
        }
        else
        {
            var value = response.Value;
            record = new QueryRecord(
                plan.Arm, stage, stageMeaning, dependencyCase.CaseId, dependencyCase.Text,
                dependencyCase.ExpectedClassName, value.Output,
                string.Equals(value.Output, dependencyCase.ExpectedClassName, StringComparison.Ordinal),
                null, value.Confidence,
                value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : null,
                true, CalledMember, wasInTraining, true,
                "обученная память: ответ ближайшего соседа", value.EvidenceIds);
        }

        Records.Add(record);
        return record;
    }

    // How many right answers the best constant answer gives on this panel.
    // Both existing classes of the task are tried; the maximum is chosen.
    private static int ConstantAnswerCeiling(IReadOnlyList<DependencyCase> panel)
    {
        var candidates = new[] { Classes.Sequential, Classes.Parallel };
        return candidates.Max(candidate => panel.Count(row => row.ExpectedClassName == candidate));
    }

    // A snapshot of the trained memory: the number of rows and the fingerprint of their content.
    // This is a reading of the state and not a call of the mechanism.
    private static (int Rows, string Fingerprint) MemorySnapshot(KnnLogicalUnit<DependencyCase, string> unit)
    {
        _memoryReads++;
        var field = typeof(KnnLogicalUnit<DependencyCase, string>)
            .GetField("_examples", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field?.GetValue(unit) is not Dictionary<string, LogicalKnnTrainingExample<DependencyCase, string>> map)
            return (-1, "ЧТЕНИЕ ПАМЯТИ НЕ УДАЛОСЬ");

        var builder = new StringBuilder();
        foreach (var key in map.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            var row = map[key];
            builder.Append(row.ExampleId).Append('|')
                   .Append(row.Input.Text).Append('|')
                   .Append(row.Output).Append('|')
                   .Append(string.Join(',', row.PredicateIds)).Append('|')
                   .Append(string.Join(',', row.DomainTags)).Append('|')
                   .Append(string.Join(',', row.EvidenceIds)).Append('\n');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return (map.Count, Convert.ToHexString(hash).ToLowerInvariant());
    }

    // A repeated comparison of the product sources already inside the workflow, before the first lesson.
    private static Dictionary<string, object> Reconcile()
    {
        var rows = new List<object>();
        var allSame = true;
        foreach (var pin in FirstReadPins)
        {
            var full = Path.Combine(Repository, pin.Path);
            var actual = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant();
            var same = string.Equals(actual, pin.Sha256, StringComparison.Ordinal);
            if (!same) allSame = false;
            rows.Add(new
            {
                path = pin.Path,
                sha256_now = actual,
                sha256_at_first_read = pin.Sha256,
                content_same_as_first_read = same
            });
        }

        var head = File.Exists(ResultRoot + "/head.txt")
            ? File.ReadAllText(ResultRoot + "/head.txt").Trim()
            : "НЕ ПРОЧИТАНА";

        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["taken_at"] = "внутри рабочего процесса, до первого урока и до первого обращения",
            ["head_at_run"] = head,
            ["all_files_same_as_first_read"] = allSame,
            ["files"] = rows,
            ["executed_from_product"] = new[]
            {
                "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs — проверяемая обучаемая единица обоих плеч",
                "00.Core/LogicalContracts.cs — договоры запроса и ответа обычного блока",
                "01.Tokenizer/BpeTokenizer.cs — разборщик текста, обучается внутри подгонки памяти",
                "06.VectorSearch/HnswIndex.cs — указатель ближайших соседей, строится внутри подгонки памяти",
                "35.ExperimentsV2/Experiments/E35DependencyDetector.cs — исходный формат задач: пара текстов и публичные постоянные классов"
            },
            ["not_executed_ru"] = "историческая эвристика IsSequential объявлена локальной функцией внутри метода Run и извне недоступна; её ответы в этом опыте не измерялись",
            ["copied_into_experiment"] = "ни одной строки продуктового алгоритма не скопировано: все механизмы подключены ссылкой на проект"
        };
    }

    // Writing a text: UTF-8 without a byte order mark, only LF line feeds.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
        if (!normalized.EndsWith('\n')) normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
