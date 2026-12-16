// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of experiment P28-PRIMARY-01, subcase P28.1, the second contrast:
// "a feature of belonging to a family instead of one number of the family size".
//
// The order of the run is strictly one:
//   0) record the fingerprints of the inputs;
//   1) the cold panel: there is no trained unit yet;
//   2) arm A: four lessons -> state -> six requests + two unknown ones;
//   3) arm B: the same with the only changed factor;
//   4) the comparison, the counters, the boundaries of the conclusion.
//
// The reference is NEVER substituted into the answer: the answer always comes from
// ExecuteAsync of the trained memory. The reference takes part only in the count of right
// answers after an answer is already received.

namespace P2801Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;

public static class Program
{
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2801";
    private const string ResultRoot = HostRoot + "/results/attempt-0001";
    private const string RunId = "P2801-attempt-0001";

    // The settings of the learner assigned by the card, the same in both arms.
    private const int NeighbourCount = 1;
    private const double ConfidenceFloor = 0.0;

    private static readonly List<string> Log = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The counters of the budget. They are counted by fact and not by the plan.
    private static int _lessonsPresented;
    private static int _memoryFits;
    private static int _coldObservations;
    private static int _realMemoryQueries;
    private static int _unknownFormQueries;
    private static int _infrastructureObservations;

    public static int Main()
    {
        var totalStopwatch = Stopwatch.StartNew();

        try
        {
            Directory.CreateDirectory(ResultRoot);
            Directory.CreateDirectory(ResultRoot + "/states");

            Say("опыт P28-PRIMARY-01, подслучай P28.1: признак принадлежности к семье против одного числа размера семьи");
            WriteSourceHashes();

            var before = RunColdStage();
            var armA = RunArm("A");
            var armB = RunArm("B");

            WriteJson("before.json", before);
            WriteJson("arms.json", new { arm_A = armA.TrainingRecord, arm_B = armB.TrainingRecord });
            WriteJson("after.json", new { arm_A = armA.PanelRecord, arm_B = armB.PanelRecord });

            var comparison = BuildComparison(before, armA, armB);
            WriteJson("comparison.json", comparison);

            totalStopwatch.Stop();
            var metrics = BuildMetrics(armA, armB, totalStopwatch.Elapsed.TotalMilliseconds);
            WriteJson("metrics.json", metrics);

            WriteJson("interpretation.json", BuildInterpretation(armA, armB));

            WriteJson("status.json", new
            {
                experiment = "P28-PRIMARY-01",
                subcase = "P28.1 — второй контраст: признак принадлежности к семье вместо одного числа размера семьи",
                execution_status = "COMPLETED",
                completed_utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                exit_code = 0,
                repeats = 0
            });

            Flush();
            Say("готово");
            Flush();
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is saved as a failure: a nonzero exit code, the text of the error and
            // the actual counters. It is not replaced by a zero accuracy.
            Say("СБОЙ: " + ex);
            try
            {
                WriteJson("status.json", new
                {
                    experiment = "P28-PRIMARY-01",
                    execution_status = "FAILED",
                    stage_error = ex.Message,
                    stack = ex.StackTrace,
                    lessons_presented = _lessonsPresented,
                    memory_fits = _memoryFits,
                    cold_observations = _coldObservations,
                    real_memory_queries = _realMemoryQueries,
                    unknown_form_queries = _unknownFormQueries
                });
                Flush();
            }
            catch
            {
                // There is nowhere to write any more; this does not cancel the original error.
            }

            return 9;
        }
    }

    // ── 1. The cold panel ───────────────────────────────────────────────────
    // Before training a trained instance does not exist. This is an observation
    // of the device and not a forecast of the model: the copied learner refuses with
    // the same code as the product one.
    private static object RunColdStage()
    {
        Say("холодный этап: обученной единицы ещё нет");

        var emptyTrain = ExperimentalKnnMemoryUnit.Train(
            "p2801-morph-family",
            "morphology-family-classifier",
            "natural-language-morphology",
            [],
            new MorphologyVectorAdapter("A"),
            NeighbourCount,
            ConfidenceFloor);
        _infrastructureObservations++;

        Say($"обучение на пустом наборе уроков: успех={emptyTrain.IsSuccess}, код отказа={emptyTrain.ErrorCode}");

        var rows = new List<object>();
        foreach (var row in MorphologySets.Panel())
        {
            _coldObservations++;
            rows.Add(new
            {
                row_id = row.RowId,
                kind = row.Kind,
                form = row.Form,
                gold = row.Gold,
                observation = "NO_TRAINED_UNIT",
                answer = (string?)null,
                correct = false,
                note = "обученного экземпляра не существует, запрос к памяти невозможен"
            });
        }

        Say($"холодных наблюдений: {_coldObservations}; верных ответов 0 из {rows.Count}");

        return new
        {
            stage = "cold_before_any_training",
            empty_training_refusal = new
            {
                is_success = emptyTrain.IsSuccess,
                error_code = emptyTrain.ErrorCode,
                error_message = emptyTrain.ErrorMessage,
                counted_as = "наблюдение устройства, в бюджет из 22 запросов не входит"
            },
            correct_of_total = $"0 из {rows.Count}",
            rows
        };
    }

    // ── 2-3. One arm: the training and the panel ───────────────────────────────────
    private static ArmOutcome RunArm(string arm)
    {
        Say($"плечо {arm}: обучение четырьмя уроками");

        var adapter = new MorphologyVectorAdapter(arm);

        // How exactly all eight forms are encoded is recorded before training
        // so that the factor is visible in numbers and not in a description.
        var encodingTable = MorphologySets.SurfaceVocabulary.Select(form =>
        {
            var encoded = adapter.Encode(form);
            return new
            {
                form,
                known = encoded.Known,
                vector = encoded.Vector?.Select(value => Math.Round(value, 6)).ToArray(),
                extra_channel = encoded.Vector?.Skip(MorphologyVectorAdapter.SurfaceWidth).Select(value => Math.Round(value, 6)).ToArray()
            };
        }).ToArray();

        var lessons = MorphologySets.Train
            .Select(row => new MemoryTrainingExample(row.RowId, row.Form, row.Gold!, [row.RowId]))
            .ToList();

        var trainAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainStopwatch = Stopwatch.StartNew();
        var trained = ExperimentalKnnMemoryUnit.Train(
            "p2801-morph-family",
            "morphology-family-classifier",
            "natural-language-morphology",
            lessons,
            adapter,
            NeighbourCount,
            ConfidenceFloor);
        trainStopwatch.Stop();
        var trainAllocationAfter = GC.GetAllocatedBytesForCurrentThread();

        if (!trained.IsSuccess || trained.Value is null)
            throw new InvalidOperationException($"плечо {arm}: обучение не состоялось, код {trained.ErrorCode}: {trained.ErrorMessage}");

        _memoryFits++;
        _lessonsPresented += lessons.Count;
        var unit = trained.Value;

        Say($"плечо {arm}: обучено, векторов в памяти {unit.Manifest.TrainingExampleCount}, " +
            $"размер вектора {unit.Manifest.VectorDimensions}, соседей {unit.Manifest.K}, порог {unit.Manifest.ConfidenceFloor}");

        File.WriteAllText(
            $"{ResultRoot}/states/{arm}_state.json",
            JsonSerializer.Serialize(unit.ExportState(), JsonOptions).Replace("\r\n", "\n"),
            new UTF8Encoding(false));

        var trainingRecord = new
        {
            arm,
            extra_channel = adapter.ExtraChannelDescription,
            distinct_extra_channel_values_over_eight_forms = adapter.DistinctExtraChannelValues(),
            lessons_presented = lessons.Count,
            vectors_in_memory_before = 0,
            vectors_in_memory_after = unit.Manifest.TrainingExampleCount,
            neural_updates = 0,
            neural_updates_note = "у этого обучаемого нет ни слоёв, ни оптимизатора: обучается память единицы",
            training_time_ms_inside_unit = unit.Manifest.TrainingTimeMs,
            training_time_ms_measured_outside = trainStopwatch.Elapsed.TotalMilliseconds,
            training_allocated_bytes_inside_unit = unit.Manifest.ManagedAllocationBytes,
            training_allocated_bytes_measured_outside = Math.Max(0, trainAllocationAfter - trainAllocationBefore),
            manifest = unit.Manifest,
            encoding_table = encodingTable
        };

        // The panel: six assigned requests.
        Say($"плечо {arm}: панель из {MorphologySets.Panel().Length} запросов");
        var panelAllocationBefore = GC.GetAllocatedBytesForCurrentThread();
        var panelStopwatch = Stopwatch.StartNew();

        var answers = new List<AnswerRow>();
        foreach (var row in MorphologySets.Panel())
        {
            answers.Add(Ask(unit, row, countsAsRealQuery: true));
        }

        panelStopwatch.Stop();
        var panelAllocationAfter = GC.GetAllocatedBytesForCurrentThread();

        // Two unknown requests: an explicit refusal by the table is expected.
        var unknownAnswers = new List<AnswerRow>();
        foreach (var row in MorphologySets.Unknown)
        {
            unknownAnswers.Add(Ask(unit, row, countsAsRealQuery: false));
        }

        var exam = answers.Where(a => a.Kind == "EXAM").ToList();
        var controls = answers.Where(a => a.Kind == "TRAIN_CONTROL").ToList();

        Say($"плечо {arm}: экзамен {exam.Count(a => a.Correct)} из {exam.Count}, " +
            $"контроли обучения {controls.Count(a => a.Correct)} из {controls.Count}, " +
            $"явных отказов на неизвестных формах {unknownAnswers.Count(a => a.Refused)} из {unknownAnswers.Count}");

        var panelRecord = new
        {
            arm,
            exam_correct = exam.Count(a => a.Correct),
            exam_total = exam.Count,
            train_controls_correct = controls.Count(a => a.Correct),
            train_controls_total = controls.Count,
            exact_memory_hits = answers.Count(a => a.ExactMemoryHit),
            genuine_generalisation_correct = exam.Count(a => a.Correct && !a.ExactMemoryHit),
            distinct_answers_on_exam = exam.Where(a => a.Answer is not null).Select(a => a.Answer!).Distinct(StringComparer.Ordinal).Count(),
            constant_label_ceiling_on_exam = MorphologySets.ConstantLabelCeilingOnExam(),
            exam_indistinguishable_from_constant_answer =
                exam.Count(a => a.Correct) <= MorphologySets.ConstantLabelCeilingOnExam()
                && exam.Where(a => a.Answer is not null).Select(a => a.Answer!).Distinct(StringComparer.Ordinal).Count() == 1,
            unknown_refusals = unknownAnswers.Count(a => a.Refused),
            unknown_total = unknownAnswers.Count,
            panel_time_ms = panelStopwatch.Elapsed.TotalMilliseconds,
            panel_allocated_bytes = Math.Max(0, panelAllocationAfter - panelAllocationBefore),
            rows = answers,
            unknown_rows = unknownAnswers
        };

        return new ArmOutcome(arm, trainingRecord, panelRecord, answers, unknownAnswers, adapter, unit);
    }

    // One request to the trained memory through the product contract.
    private static AnswerRow Ask(ExperimentalKnnMemoryUnit unit, PanelRow row, bool countsAsRealQuery)
    {
        var request = new LogicalUnitRequest<string>(
            RunId,
            "p2801-morph-family",
            "morphology-family-classifier",
            "natural-language-morphology",
            row.Form,
            new LogicalExecutionFlags { UseConfidenceFloor = true },
            new Dictionary<string, object>());

        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();

        if (countsAsRealQuery) _realMemoryQueries++; else _unknownFormQueries++;

        if (!result.IsSuccess || result.Value is null)
        {
            return new AnswerRow(
                row.RowId, row.Kind, row.Form, row.Gold,
                Answer: null, Correct: false, Confidence: null,
                NearestExampleId: null, NearestForm: null,
                ExactMemoryHit: false, TiedTopCount: 0, TopScore: null,
                Refused: true, RefusalCode: result.ErrorCode, RefusalMessage: result.ErrorMessage,
                Ranked: unit.LastRanked.ToArray());
        }

        var ranked = unit.LastRanked.ToArray();
        var topScore = ranked.Length == 0 ? 0.0 : ranked[0].Score;
        var tied = ranked.Count(hit => Math.Abs(hit.Score - topScore) < 1e-9);

        // An exact hit of the memory is a cosine of exactly 1: the very form is requested
        // that lies in the memory as a lesson.
        var exactHit = Math.Abs(topScore - 1.0) < 1e-9;

        return new AnswerRow(
            row.RowId, row.Kind, row.Form, row.Gold,
            Answer: result.Value.Output,
            Correct: row.Gold is not null && string.Equals(result.Value.Output, row.Gold, StringComparison.Ordinal),
            Confidence: result.Value.Confidence,
            NearestExampleId: ranked.Length == 0 ? null : ranked[0].ExampleId,
            NearestForm: ranked.Length == 0 ? null : ranked[0].Form,
            ExactMemoryHit: exactHit,
            TiedTopCount: tied,
            TopScore: topScore,
            Refused: false, RefusalCode: null, RefusalMessage: null,
            Ranked: ranked);
    }

    // ── 4. The comparison of the arms ─────────────────────────────────────────────────────
    private static object BuildComparison(object before, ArmOutcome a, ArmOutcome b)
    {
        var examA = a.Answers.Where(x => x.Kind == "EXAM").ToList();
        var examB = b.Answers.Where(x => x.Kind == "EXAM").ToList();
        var ctrlA = a.Answers.Where(x => x.Kind == "TRAIN_CONTROL").ToList();
        var ctrlB = b.Answers.Where(x => x.Kind == "TRAIN_CONTROL").ToList();

        var gained = examB.Where(rb => rb.Correct && !examA.First(ra => ra.RowId == rb.RowId).Correct).Select(r => r.RowId).ToArray();
        var lost = examB.Where(rb => !rb.Correct && examA.First(ra => ra.RowId == rb.RowId).Correct).Select(r => r.RowId).ToArray();

        return new
        {
            single_factor = "какие две последние координаты вектора добавляются к общей записи поверхностной формы",
            shared_conditions = new[]
            {
                "один и тот же словарь из восьми поверхностных форм",
                "одна и та же предоставленная таблица семей (не выученный выделитель основы)",
                "одни и те же четыре урока в одном и том же порядке",
                "один и тот же независимый экзамен из четырёх форм",
                "одна и та же обучаемая память: соседей 1, порог уверенности 0, точный перебор по косинусу",
                "одно и то же правило разрешения ничьих — порядок записи уроков",
                "одинаковый общий размер вектора: десять координат"
            },
            extra_channel_information = new
            {
                arm_A = new
                {
                    description = a.Adapter.ExtraChannelDescription,
                    distinct_values_over_eight_forms = a.Adapter.DistinctExtraChannelValues(),
                    verdict = a.Adapter.DistinctExtraChannelValues() == 1
                        ? "канал постоянен на всех восьми формах и о принадлежности к семье не сообщает ничего"
                        : "канал различает формы"
                },
                arm_B = new
                {
                    description = b.Adapter.ExtraChannelDescription,
                    distinct_values_over_eight_forms = b.Adapter.DistinctExtraChannelValues(),
                    verdict = b.Adapter.DistinctExtraChannelValues() == MorphologySets.Families.Length
                        ? "канал принимает ровно по одному значению на семью"
                        : "канал различает формы иначе, чем по семьям"
                },
                control_both_families_same_size = MorphologySets.FamilyTable
                    .GroupBy(r => r.Family, StringComparer.Ordinal)
                    .Select(g => new { family = g.Key, size = g.Count() })
                    .ToArray()
            },
            exam = new
            {
                arm_A_correct = examA.Count(x => x.Correct),
                arm_B_correct = examB.Count(x => x.Correct),
                total = examA.Count,
                constant_label_ceiling = MorphologySets.ConstantLabelCeilingOnExam(),
                gained_rows = gained,
                lost_rows = lost,
                rows_where_arms_agree = examA.Count(ra => string.Equals(ra.Answer, examB.First(rb => rb.RowId == ra.RowId).Answer, StringComparison.Ordinal))
            },
            train_controls = new
            {
                arm_A_correct = ctrlA.Count(x => x.Correct),
                arm_B_correct = ctrlB.Count(x => x.Correct),
                total = ctrlA.Count
            },
            unknown_forms = new
            {
                arm_A_refusals = a.UnknownAnswers.Count(x => x.Refused),
                arm_B_refusals = b.UnknownAnswers.Count(x => x.Refused),
                total_per_arm = a.UnknownAnswers.Count,
                refusal_codes = a.UnknownAnswers.Concat(b.UnknownAnswers).Select(x => x.RefusalCode).Distinct().ToArray(),
                note = "отказ приходит из общей таблицы семей до обращения к памяти, поэтому руки здесь не различаются: это контроль, а не фактор"
            },
            exact_memory_versus_generalisation = new
            {
                arm_A_exact_hits = a.Answers.Count(x => x.ExactMemoryHit),
                arm_B_exact_hits = b.Answers.Count(x => x.ExactMemoryHit),
                arm_A_correct_without_exact_hit = examA.Count(x => x.Correct && !x.ExactMemoryHit),
                arm_B_correct_without_exact_hit = examB.Count(x => x.Correct && !x.ExactMemoryHit),
                note = "экзамен в обучение не входит, поэтому верный ответ на экзамене без точного попадания — настоящее обобщение"
            },
            cold_stage = before
        };
    }

    private static object BuildMetrics(ArmOutcome a, ArmOutcome b, double totalMs)
    {
        var process = Process.GetCurrentProcess();

        return new
        {
            experiment = "P28-PRIMARY-01",
            subcase = "P28.1 — второй контраст: признак принадлежности к семье вместо одного числа размера семьи",
            domain = "естественный язык: грамматика и морфология",
            budget = new
            {
                planned_memory_fits = 2,
                actual_memory_fits = _memoryFits,
                planned_lessons = 8,
                actual_lessons = _lessonsPresented,
                planned_cold_queries = 6,
                actual_cold_observations = _coldObservations,
                planned_arm_queries_each = 6,
                actual_real_memory_queries_both_arms = _realMemoryQueries,
                planned_unknown_queries_total = 4,
                actual_unknown_form_queries = _unknownFormQueries,
                planned_total_queries = 22,
                actual_total_queries = _coldObservations + _realMemoryQueries + _unknownFormQueries,
                over_budget_operations = new object[]
                {
                    new
                    {
                        name = "отказ обучения на пустом наборе уроков",
                        count = _infrastructureObservations,
                        reason = "договор исполнения 34 требует до первого обращения к модели установить действительное поведение скопированного обучаемого на пустом наборе; это наблюдение устройства, а не запрос к обученной памяти",
                        included_in_main_total = false
                    }
                },
                repeats = 0
            },
            learning = new
            {
                recipient = "обучаемая память ближайших соседей (узкая экспериментальная копия продуктового KnnLogicalUnit)",
                neural_updates = 0,
                neural_updates_note = "у обучаемого нет слоёв и оптимизатора; обучается память единицы, и это настоящее обучение этого обучаемого",
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                model_layers_note = "не применимо: вместо весов список векторов",
                unit_flow_levels_executed = "только уровень логической единицы (ILogicalUnit); уровни потока и оркестратора в этом пути не задействованы",
                vectors_in_memory_before_each_arm = 0,
                vectors_in_memory_after_arm_A = a.Unit.Manifest.TrainingExampleCount,
                vectors_in_memory_after_arm_B = b.Unit.Manifest.TrainingExampleCount
            },
            cost = new
            {
                arm_A_training_time_ms = a.Unit.Manifest.TrainingTimeMs,
                arm_B_training_time_ms = b.Unit.Manifest.TrainingTimeMs,
                arm_A_training_allocated_bytes = a.Unit.Manifest.ManagedAllocationBytes,
                arm_B_training_allocated_bytes = b.Unit.Manifest.ManagedAllocationBytes,
                order_note = "порядок всегда A, затем B; первая рука несёт разовую подготовку среды исполнения, поэтому разница во времени причиной фактора не объявляется",
                process_total_ms = totalMs,
                process_cpu_ms = process.TotalProcessorTime.TotalMilliseconds,
                process_peak_working_set_bytes = process.PeakWorkingSet64
            }
        };
    }

    private static object BuildInterpretation(ArmOutcome a, ArmOutcome b)
    {
        var examA = a.Answers.Where(x => x.Kind == "EXAM").ToList();
        var examB = b.Answers.Where(x => x.Kind == "EXAM").ToList();

        return new
        {
            proven = new[]
            {
                $"на назначенном наборе признак принадлежности к семье даёт {examB.Count(x => x.Correct)} верных из {examB.Count} на независимом экзамене, одно число размера семьи — {examA.Count(x => x.Correct)} из {examA.Count}",
                "обе семьи одного размера, поэтому число размера постоянно на всех восьми формах: это измерено, а не предположено",
                "обучение состоялось в обеих руках: до обучения обученного экземпляра не существует, после — по четыре вектора в памяти",
                "экзамен в обучение не передаётся, поэтому верные ответы экзамена без точного попадания в память являются настоящим обобщением"
            },
            not_proven = new[]
            {
                "результат относится только к английской паре семей walk/sail и не переносится на русский и иврит",
                "вывод получен на двух семьях равного размера по четыре формы; поведение на семьях разного размера, на пересекающихся семьях и на омонимах не проверялось",
                "таблица семей дана заранее как языковое правило; выделитель основы слова здесь ничему не учился, и его качество не измерялось",
                "подсловный токенизатор BPE в этом сравнении не участвовал: что сделал бы продуктовый KnnLogicalUnit со своим собственным построением вектора, здесь не измерено",
                "время панелей рук сопоставимо только при фиксированном порядке A, затем B; причина разницы во времени не устанавливалась"
            },
            product_boundary = new
            {
                original_file = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
                verified_by = "чтение исходника и сверка отпечатка содержимого Git со снимком дизайна; продуктовая сборка в этом прогоне не исполнялась",
                findings = new[]
                {
                    "строки 41 и 126: нижняя граница размера вектора 16 поднимает любой меньший запрошенный размер, поэтому назначенные десять координат через открытый вход недостижимы",
                    "строки 266-300: построение вектора закрыто (private static) и жёстко вшивает BPE и хэш-раскладку признаков; точки подмены представления у этой обучаемой единицы нет",
                    "строка 142: индекс приблизительный (HNSW), поэтому воспроизводимое точное сравнение представлений через открытый вход также недоступно"
                }
            }
        };
    }

    // ── auxiliary ──────────────────────────────────────────────────────
    private static void WriteSourceHashes()
    {
        string[] inputs =
        [
            "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
            "C:/Projects/llm_mvp_core/00.Core/LogicalContracts.cs",
            "C:/Projects/llm_mvp_core/00.Core/OperationResult.cs",
            "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P28-morphology-family.md",
            HostRoot + "/Experiment.csproj",
            HostRoot + "/Program.cs",
            HostRoot + "/src/MorphologySets.cs",
            HostRoot + "/src/MorphologyVectorAdapter.cs",
            HostRoot + "/src/ExperimentalKnnMemoryUnit.cs"
        ];

        var rows = inputs.Select(path => new
        {
            path,
            exists = File.Exists(path),
            sha256 = File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant() : null,
            bytes = File.Exists(path) ? new FileInfo(path).Length : 0L,
            role = path.Contains("KnnLogicalUnit") ? "происхождение скопированного обучаемого; в этом прогоне не исполняется"
                 : path.Contains("00.Core") ? "настоящие продуктовые договоры, исполняются в этом прогоне"
                 : path.EndsWith(".md", StringComparison.Ordinal) ? "паспорт опыта"
                 : "файл хозяина опыта"
        }).ToArray();

        WriteJson("source-hashes.json", new { taken_before_first_training = true, files = rows });
        Say($"отпечатки входов записаны: {rows.Length} файлов");
    }

    private static void WriteJson(string name, object payload)
    {
        var text = JsonSerializer.Serialize(payload, JsonOptions).Replace("\r\n", "\n");
        File.WriteAllText($"{ResultRoot}/{name}", text + "\n", new UTF8Encoding(false));
    }

    private static void Say(string message)
    {
        var line = $"[{DateTime.UtcNow:HH:mm:ss.fff}] {message}";
        Log.Add(line);
        Console.WriteLine(line);
    }

    private static void Flush()
    {
        File.WriteAllText($"{ResultRoot}/run.log", string.Join("\n", Log) + "\n", new UTF8Encoding(false));
    }

    private sealed record ArmOutcome(
        string Arm,
        object TrainingRecord,
        object PanelRecord,
        List<AnswerRow> Answers,
        List<AnswerRow> UnknownAnswers,
        MorphologyVectorAdapter Adapter,
        ExperimentalKnnMemoryUnit Unit);

    private sealed record AnswerRow(
        string RowId,
        string Kind,
        string Form,
        string? Gold,
        string? Answer,
        bool Correct,
        double? Confidence,
        string? NearestExampleId,
        string? NearestForm,
        bool ExactMemoryHit,
        int TiedTopCount,
        double? TopScore,
        bool Refused,
        string? RefusalCode,
        string? RefusalMessage,
        NeighbourHit[] Ranked);
}
