// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The host of experiment P33-PRIMARY-01, subcase P33.1, check profile D07.
//
// One question: does the ordinary overload of the route classifier
// `RouteClassifier.Classify(string[])` read the trained memory that
// `RouteClassifier.Train(...)` writes and `RouteClassifier.Classify(int[])` reads.
//
// The order is strictly one and sequential, the budget is closed in advance:
//   step 1  : create instance 1 (the memory is empty);
//   step 2  : the arm COLD: 6 calls of `Classify(string[])` BEFORE training;
//   step 3  : train instance 1 by six lessons of the set R-NATIVE (6 lessons);
//   step 4  : arm A: the same 6 texts through `Classify(string[])`;
//   step 5  : arm B: the same 6 rows through `Classify(int[])`;
//   step 6  : create instance 2 and train it by the same features with shifted
//            labels (6 more lessons);
//   step 7  : arm C: the same 6 rows through `Classify(int[])`.
// In total exactly 12 lessons and exactly 24 calls. There are no warm-ups, repetitions, order
// B→A or rechecks.
//
// Every call is executed THROUGH the found description of the method (MethodInfo),
// so the raw output keeps not an assumption but the actually
// called class member with its real signature and return type.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SemanticCompiler29;

namespace P3301Experiment;

internal static class Program
{
    // The directory of the results of this attempt is assigned by the passport and is not chosen.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3301/results/attempt-0001";

    // The number of neighbours is assigned by the passport: k=1. The product constructor
    // has the default value 5, so 1 is passed explicitly.
    private const int NeighbourCount = 1;

    // The counter of lessons: how many labelled rows are actually presented to the writer.
    private static int _lessonCount;

    // The counter of calls: how many times any overload of the classification
    // was actually executed. Lessons do NOT enter this counter and must not be added.
    private static int _callCount;

    // The descriptions of the two overloads found once. The search for the description of a method is
    // a reading of the metadata of the assembly and not a call of the mechanism.
    private static readonly MethodInfo StringOverload =
        typeof(RouteClassifier).GetMethod(nameof(RouteClassifier.Classify), [typeof(string[])])
        ?? throw new InvalidOperationException("перегрузка Classify(string[]) не найдена");

    private static readonly MethodInfo IntOverload =
        typeof(RouteClassifier).GetMethod(nameof(RouteClassifier.Classify), [typeof(int[])])
        ?? throw new InvalidOperationException("перегрузка Classify(int[]) не найдена");

    // The private field of the trained memory and the private field of the number of neighbours: they are read
    // only for a snapshot of the state before/after. The reading of a field is not a call.
    private static readonly FieldInfo MemoryField =
        typeof(RouteClassifier).GetField("_train", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("поле обученной памяти _train не найдено");

    private static readonly FieldInfo NeighbourField =
        typeof(RouteClassifier).GetField("_k", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("поле числа соседей _k не найдено");

    private static readonly JsonSerializerOptions JsonShape = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot);
        try
        {
            Run();
            return 0;
        }
        catch (Exception error)
        {
            // A failure is saved as text, as the stage and the actual counters;
            // it does not turn into a zero accuracy and is not swallowed.
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["experiment"] = "P33-PRIMARY-01",
                ["execution_status"] = "FAILED",
                ["learning_validity"] = "NOT_EVALUATED",
                ["hypothesis_status"] = "OPEN",
                ["error_type"] = error.GetType().FullName,
                ["error_message"] = error.Message,
                ["error_stack"] = error.StackTrace,
                ["lessons_presented"] = _lessonCount,
                ["classifier_calls"] = _callCount,
            });
            Console.WriteLine("ОШИБКА: " + error.Message);
            return 9;
        }
    }

    private static void Run()
    {
        var startedUtc = DateTime.UtcNow;
        var panel = P3301Fixtures.Panel;
        var armRecords = new List<Dictionary<string, object?>>();

        // ── Step 1. Instance 1 before any training ────────────────────────────
        var storageOne = new IsolatedCompilerStorage();
        var loggerOne = new IsolatedCompilerEventLogger();
        var trainedInstance = new RouteClassifier(storageOne, loggerOne, NeighbourCount);

        var memoryBefore = ReadMemory(trainedInstance);
        Console.WriteLine($"экземпляр 1 создан: строк в обученной памяти {memoryBefore.Count}, соседей k={ReadNeighbourCount(trainedInstance)}");

        // ── Step 2. The arm COLD: the ordinary overload BEFORE training ────────────────
        // This is the "before" for exactly the overload about which the hypothesis is set.
        var coldTimer = Stopwatch.StartNew();
        var coldAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var coldAnswers = new List<Domain>();
        foreach (var row in panel)
        {
            var observed = CallStringOverload(trainedInstance, row);
            observed["arm"] = "COLD";
            observed["arm_meaning"] = "обычная перегрузка по тексту до любого обучения";
            observed["memory_rows_at_call"] = 0;
            armRecords.Add(observed);
            coldAnswers.Add((Domain)observed["answer_enum"]!);
        }
        coldTimer.Stop();
        var coldAllocated = GC.GetAllocatedBytesForCurrentThread() - coldAllocatedStart;
        Console.WriteLine($"плечо COLD завершено: обращений {panel.Count}, верных {CountCorrect(panel, coldAnswers)} из {panel.Count}");

        // ── Step 3. Six lessons of the set R-NATIVE ──────────────────────────────
        // The writer of the memory replaces the whole corpus completely, so this is ONE
        // fit of the memory of six rows and not six replacing calls.
        var trainTimer = Stopwatch.StartNew();
        var trainAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        trainedInstance.Train(P3301Fixtures.Train
            .Select(row => (row.Features, row.Label))
            .ToList());
        trainTimer.Stop();
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - trainAllocatedStart;
        _lessonCount += P3301Fixtures.Train.Count;

        var memoryAfter = ReadMemory(trainedInstance);
        Console.WriteLine($"экземпляр 1 обучен: уроков предъявлено {P3301Fixtures.Train.Count}, строк в памяти {memoryAfter.Count}");

        // ── Step 4. Arm A: the same ordinary overload on the trained instance ──
        var armATimer = Stopwatch.StartNew();
        var armAAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var armAAnswers = new List<Domain>();
        foreach (var row in panel)
        {
            var observed = CallStringOverload(trainedInstance, row);
            observed["arm"] = "A";
            observed["arm_meaning"] = "обычная перегрузка по тексту на обученном экземпляре";
            observed["memory_rows_at_call"] = memoryAfter.Count;
            armRecords.Add(observed);
            armAAnswers.Add((Domain)observed["answer_enum"]!);
        }
        armATimer.Stop();
        var armAAllocated = GC.GetAllocatedBytesForCurrentThread() - armAAllocatedStart;
        Console.WriteLine($"плечо A завершено: верных {CountCorrect(panel, armAAnswers)} из {panel.Count}");

        // ── Step 5. Arm B: the trained overload by features ────────────────
        var armBTimer = Stopwatch.StartNew();
        var armBAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var armBAnswers = new List<Domain>();
        foreach (var row in panel)
        {
            var observed = CallIntOverload(trainedInstance, row);
            observed["arm"] = "B";
            observed["arm_meaning"] = "обученная перегрузка по признакам на том же экземпляре";
            observed["memory_rows_at_call"] = memoryAfter.Count;
            armRecords.Add(observed);
            armBAnswers.Add((Domain)observed["answer_enum"]!);
        }
        armBTimer.Stop();
        var armBAllocated = GC.GetAllocatedBytesForCurrentThread() - armBAllocatedStart;
        Console.WriteLine($"плечо B завершено: верных {CountCorrect(panel, armBAnswers)} из {panel.Count}");

        // ── Step 6. Instance 2 with shifted labels ─────────────────────────
        var storageTwo = new IsolatedCompilerStorage();
        var loggerTwo = new IsolatedCompilerEventLogger();
        var shiftedInstance = new RouteClassifier(storageTwo, loggerTwo, NeighbourCount);

        var shiftTimer = Stopwatch.StartNew();
        var shiftAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        shiftedInstance.Train(P3301Fixtures.TrainShifted
            .Select(row => (row.Features, row.Label))
            .ToList());
        shiftTimer.Stop();
        var shiftAllocated = GC.GetAllocatedBytesForCurrentThread() - shiftAllocatedStart;
        _lessonCount += P3301Fixtures.TrainShifted.Count;

        var shiftedMemory = ReadMemory(shiftedInstance);
        Console.WriteLine($"экземпляр 2 обучен сдвинутыми метками: строк в памяти {shiftedMemory.Count}");

        // ── Step 7. Arm C: the control of the dependence on the trained state ─────
        var armCTimer = Stopwatch.StartNew();
        var armCAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var armCAnswers = new List<Domain>();
        foreach (var row in panel)
        {
            var observed = CallIntOverload(shiftedInstance, row);
            observed["arm"] = "C";
            observed["arm_meaning"] = "обученная перегрузка на отдельном экземпляре со сдвинутыми метками";
            observed["memory_rows_at_call"] = shiftedMemory.Count;
            armRecords.Add(observed);
            armCAnswers.Add((Domain)observed["answer_enum"]!);
        }
        armCTimer.Stop();
        var armCAllocated = GC.GetAllocatedBytesForCurrentThread() - armCAllocatedStart;
        Console.WriteLine($"плечо C завершено: совпало с плечом B {CountEqual(armBAnswers, armCAnswers)} из {panel.Count}");

        // ── The controls of the passport, counted from the answers already received ───────────
        int ceiling = P3301Fixtures.ConstantAnswerCeiling();
        int coldCorrect = CountCorrect(panel, coldAnswers);
        int armACorrect = CountCorrect(panel, armAAnswers);
        int armBCorrect = CountCorrect(panel, armBAnswers);
        int armCCorrect = CountCorrect(panel, armCAnswers);
        int armAEqualsCold = CountEqual(coldAnswers, armAAnswers);
        int armCEqualsArmB = CountEqual(armBAnswers, armCAnswers);

        // An auxiliary static probe: whether the body of the ordinary
        // overload refers to the field of the trained memory. This is a parse of already assembled code
        // and not a call of the mechanism; it does not enter the budget of calls.
        var ordinaryReadsMemory = ScanForFieldUse(StringOverload, MemoryField);
        var trainedReadsMemory = ScanForFieldUse(IntOverload, MemoryField);

        // ── The raw evidence ──────────────────────────────────────────────
        WriteJson("before.json", new Dictionary<string, object?>
        {
            ["what_this_is"] = "состояние до любого обучения и ответы плеча COLD",
            ["instance_one_memory_rows_before_training"] = memoryBefore.Count,
            ["instance_one_neighbour_count_k"] = ReadNeighbourCount(trainedInstance),
            ["memory_fingerprint_before"] = Fingerprint(memoryBefore),
            ["cold_arm_overload"] = Describe(StringOverload),
            ["cold_answers"] = panel.Select((row, index) => new Dictionary<string, object?>
            {
                ["row"] = row.Id,
                ["text"] = row.Text,
                ["gold"] = row.Gold.ToString(),
                ["answer"] = coldAnswers[index].ToString(),
                ["correct"] = coldAnswers[index] == row.Gold,
            }).ToList(),
            ["cold_correct"] = coldCorrect,
            ["panel_size"] = panel.Count,
            ["note_not_measured"] = "холодное поведение обученной перегрузки Classify(int[]) этим опытом НЕ измерялось: бюджет 24 обращения занят четырьмя плечами. Её поведение на пустой памяти установлено только чтением исходного кода (возврат отказа NOT_TRAINED).",
        });

        WriteJson("arms.json", new Dictionary<string, object?>
        {
            ["what_this_is"] = "все 24 обращения построчно, с фактически вызванным методом",
            ["panel"] = panel.Select(row => new Dictionary<string, object?>
            {
                ["row"] = row.Id,
                ["features"] = row.Features,
                ["text"] = row.Text,
                ["gold"] = row.Gold.ToString(),
            }).ToList(),
            ["calls"] = armRecords,
        });

        WriteJson("after.json", new Dictionary<string, object?>
        {
            ["what_this_is"] = "состояние обученной памяти обоих экземпляров после уроков",
            ["instance_one"] = new Dictionary<string, object?>
            {
                ["meaning"] = "экземпляр, обученный исходными метками набора R-NATIVE",
                ["memory_rows"] = memoryAfter.Count,
                ["memory_fingerprint"] = Fingerprint(memoryAfter),
                ["memory"] = DescribeMemory(memoryAfter),
                ["storage_save_calls"] = storageOne.SaveCallCount,
                ["storage_load_calls"] = storageOne.LoadCallCount,
                ["event_log_calls"] = loggerOne.LogCallCount,
            },
            ["instance_two"] = new Dictionary<string, object?>
            {
                ["meaning"] = "экземпляр, обученный теми же признаками со сдвинутыми метками",
                ["memory_rows"] = shiftedMemory.Count,
                ["memory_fingerprint"] = Fingerprint(shiftedMemory),
                ["memory"] = DescribeMemory(shiftedMemory),
                ["storage_save_calls"] = storageTwo.SaveCallCount,
                ["storage_load_calls"] = storageTwo.LoadCallCount,
                ["event_log_calls"] = loggerTwo.LogCallCount,
            },
            ["label_shift_rule"] = "CODE_Q -> PLAN, PLAN -> BUG, BUG -> CODE_Q",
        });

        var metrics = new Dictionary<string, object?>
        {
            ["experiment"] = "P33-PRIMARY-01",
            ["subcase"] = "P33.1",
            ["verification_profile"] = "D07",
            ["verification_profile_assigned_by"] = "архитектор родительской сессии; действующий блок паспорта D-секцию не называл",
            ["fixture_pack"] = "R-NATIVE",
            ["unit_under_test"] = "SemanticCompiler29.RouteClassifier (29.SemanticCompiler/Routing/RouteClassifier.cs)",
            ["neighbour_count_k"] = ReadNeighbourCount(trainedInstance),

            ["budget"] = new Dictionary<string, object?>
            {
                ["planned_lessons"] = 12,
                ["actual_lessons"] = _lessonCount,
                ["lessons_match"] = _lessonCount == 12,
                ["planned_calls"] = 24,
                ["actual_calls"] = _callCount,
                ["calls_match"] = _callCount == 24,
                ["note"] = "уроки и обращения считаются раздельно и НЕ складываются",
                ["operations_beyond_budget"] = Array.Empty<string>(),
                ["non_call_operations"] = new[]
                {
                    "4 чтения закрытого поля обученной памяти для снимков состояния (чтение поля, не обращение к классификатору)",
                    "2 чтения закрытого поля числа соседей",
                    "2 статических разбора тела метода на обращение к полю памяти (разбор уже собранного кода, не обращение)",
                },
            },

            ["panel_size"] = panel.Count,
            ["distinct_gold_labels"] = panel.Select(row => row.Gold).Distinct().Count(),
            ["constant_answer_ceiling"] = ceiling,
            ["constant_answer_ceiling_meaning"] = $"агент, всегда отвечающий одной меткой, закрыл бы не более {ceiling} строк из {panel.Count}",

            ["arms"] = new Dictionary<string, object?>
            {
                ["COLD"] = ArmSummary("обычная перегрузка до обучения", Describe(StringOverload), coldAnswers, panel, ceiling, coldTimer, coldAllocated),
                ["A"] = ArmSummary("обычная перегрузка на обученном экземпляре", Describe(StringOverload), armAAnswers, panel, ceiling, armATimer, armAAllocated),
                ["B"] = ArmSummary("обученная перегрузка на том же экземпляре", Describe(IntOverload), armBAnswers, panel, ceiling, armBTimer, armBAllocated),
                ["C"] = ArmSummary("обученная перегрузка на экземпляре со сдвинутыми метками", Describe(IntOverload), armCAnswers, panel, ceiling, armCTimer, armCAllocated),
            },

            ["mandatory_controls"] = new Dictionary<string, object?>
            {
                ["control_1_constant_answer"] = new Dictionary<string, object?>
                {
                    ["ceiling"] = ceiling,
                    ["panel"] = panel.Count,
                    ["best_arm_correct"] = Math.Max(Math.Max(coldCorrect, armACorrect), Math.Max(armBCorrect, armCCorrect)),
                    ["any_arm_at_or_below_ceiling"] = new[] { coldCorrect, armACorrect, armBCorrect, armCCorrect }.Any(value => value <= ceiling),
                },
                ["control_2_label_shift_changes_trained_path"] = new Dictionary<string, object?>
                {
                    ["arm_b_equals_arm_c_rows"] = armCEqualsArmB,
                    ["rows_changed_by_label_shift"] = panel.Count - armCEqualsArmB,
                    ["trained_state_is_read_by_int_overload"] = armCEqualsArmB != panel.Count,
                    ["meaning"] = armCEqualsArmB == panel.Count
                        ? "ответы не изменились: обученное состояние этой перегрузкой не читается"
                        : "ответы изменились: обученное состояние этой перегрузкой читается",
                },
                ["control_3_keyword_success_is_not_learning"] = new Dictionary<string, object?>
                {
                    ["cold_correct"] = coldCorrect,
                    ["arm_a_correct"] = armACorrect,
                    ["arm_a_equals_cold_rows"] = armAEqualsCold,
                    ["arm_a_identical_to_cold"] = armAEqualsCold == panel.Count,
                    ["ordinary_overload_reads_trained_memory"] = armAEqualsCold != panel.Count,
                    ["meaning"] = armAEqualsCold == panel.Count
                        ? "обычная перегрузка дала тот же ответ до и после обучения: обученную память она не читает"
                        : "ответы обычной перегрузки изменились после обучения",
                },
                ["control_4_called_method_trace"] = new Dictionary<string, object?>
                {
                    ["cold_and_arm_a_method"] = Describe(StringOverload),
                    ["arm_b_and_arm_c_method"] = Describe(IntOverload),
                    ["trace_captured_per_call"] = true,
                    ["static_scan_ordinary_overload_touches_memory_field"] = ordinaryReadsMemory,
                    ["static_scan_trained_overload_touches_memory_field"] = trainedReadsMemory,
                    ["static_scan_note"] = "наивный разбор тела метода по меткам полей; вспомогательное свидетельство, основное — совпадение плеч A и COLD",
                },
                ["control_5_values_compared_not_only_counts"] = new Dictionary<string, object?>
                {
                    ["per_row_answers_recorded"] = true,
                    ["where"] = "arms.json, поле calls",
                },
                ["control_6_zero_to_zero_honesty"] = new Dictionary<string, object?>
                {
                    ["cold_to_trained_ordinary_overload"] = $"{coldCorrect} -> {armACorrect}",
                    ["is_zero_to_zero"] = coldCorrect == 0 && armACorrect == 0,
                    ["note"] = "у обычной перегрузки изменение числа верных ответов после обучения не является учебным результатом, если ответы совпали построчно",
                },
            },

            ["exact_memory_boundary"] = new Dictionary<string, object?>
            {
                ["exam_features_identical_to_train_features"] = panel.All(row =>
                    P3301Fixtures.Train.Any(trainRow => trainRow.Features.SequenceEqual(row.Features))),
                ["meaning"] = "наборы признаков экзамена совпадают с обучающими буквально, поэтому плечи B и C измеряют ТОЧНЫЙ возврат выученного, а не обобщение на новые признаки",
                ["generalization_measured"] = false,
            },

            ["cost"] = new Dictionary<string, object?>
            {
                ["training_instance_one_ms"] = trainTimer.Elapsed.TotalMilliseconds,
                ["training_instance_one_allocated_bytes"] = trainAllocated,
                ["training_instance_two_ms"] = shiftTimer.Elapsed.TotalMilliseconds,
                ["training_instance_two_allocated_bytes"] = shiftAllocated,
                ["process_peak_working_set_bytes"] = Process.GetCurrentProcess().PeakWorkingSet64,
                ["fixed_arm_order"] = "COLD -> A -> B -> C",
                ["causality_note"] = "порядок плеч фиксирован, поэтому разницу времени нельзя приписать перегрузке без отдельного контроля",
            },

            ["model_layers"] = new Dictionary<string, object?>
            {
                ["total"] = null,
                ["trainable"] = null,
                ["note"] = "нейронной модели нет; обучается память размеченных наборов признаков, слоёв у неё не существует",
                ["neural_updates"] = 0,
            },

            ["unit_flow_levels"] = new Dictionary<string, object?>
            {
                ["executed_level"] = "обычный класс проекта 29, не ILogicalUnit и не ILogicalFlow",
                ["note"] = "RouteClassifier наследует BaseService и реализует IRouteClassifier29; разрешённым уровнем иерархии обучения он не является",
            },

            ["started_utc"] = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
        };
        WriteJson("metrics.json", metrics);

        // The training validity and the outcome of the hypothesis are three separate fields.
        bool trainedPathReadsMemory = armCEqualsArmB != panel.Count;
        bool ordinaryPathReadsMemory = armAEqualsCold != panel.Count;

        string learningValidity = trainedPathReadsMemory
            ? "VALID_FOR_NAMED_UNIT"
            : "INVALID_ZERO_TO_ZERO";

        string hypothesisStatus = !trainedPathReadsMemory
            ? "OPEN"
            : ordinaryPathReadsMemory
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        WriteJson("status.json", new Dictionary<string, object?>
        {
            ["experiment"] = "P33-PRIMARY-01",
            ["subcase"] = "P33.1",
            ["verification_profile"] = "D07",
            ["execution_status"] = "COMPLETED",
            ["execution_evidence"] = $"все 4 плеча исполнены, уроков {_lessonCount} из 12, обращений {_callCount} из 24",
            ["learning_validity"] = learningValidity,
            ["learning_validity_unit"] = "обученная память размеченных наборов признаков RouteClassifier._train; писатель Train, читатель Classify(int[])",
            ["learning_validity_raw_before_after"] = $"строк в памяти {memoryBefore.Count} -> {memoryAfter.Count}; сдвиг меток изменил {panel.Count - armCEqualsArmB} ответов из {panel.Count}",
            ["hypothesis"] = "P33.1: обычная перегрузка читает обученное состояние",
            ["hypothesis_status"] = hypothesisStatus,
            ["hypothesis_evidence"] = $"плечо A совпало с плечом COLD построчно {armAEqualsCold} из {panel.Count}",
            ["budget_lessons_match"] = _lessonCount == 12,
            ["budget_calls_match"] = _callCount == 24,
            ["neural_updates"] = 0,
            ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
        });

        Console.WriteLine($"итог: уроков {_lessonCount} из 12, обращений {_callCount} из 24");
        Console.WriteLine($"потолок постоянного ответа {ceiling} из {panel.Count}");
        Console.WriteLine($"COLD {coldCorrect}, A {armACorrect}, B {armBCorrect}, C {armCCorrect} верных из {panel.Count}");
        Console.WriteLine($"учебная действительность: {learningValidity}; исход гипотезы: {hypothesisStatus}");
    }

    // One call of the ordinary overload by a text, with the trace kept.
    private static Dictionary<string, object?> CallStringOverload(RouteClassifier classifier, PanelRow row)
    {
        var tokens = P3301Fixtures.Tokenize(row.Text);
        _callCount++;
        var raw = StringOverload.Invoke(classifier, [tokens]);
        var answer = (Domain)raw!;
        return new Dictionary<string, object?>
        {
            ["call_index"] = _callCount,
            ["row"] = row.Id,
            ["input_kind"] = "текст, разбитый на токены",
            ["input_value"] = tokens,
            ["called_method"] = Describe(StringOverload),
            ["called_method_return_shape"] = "Domain напрямую, без обёртки результата операции",
            ["returned_failure"] = false,
            ["error_code"] = "",
            ["answer"] = answer.ToString(),
            ["answer_enum"] = answer,
            ["gold"] = row.Gold.ToString(),
            ["correct"] = answer == row.Gold,
        };
    }

    // One call of the trained overload by features, with the trace kept.
    private static Dictionary<string, object?> CallIntOverload(RouteClassifier classifier, PanelRow row)
    {
        _callCount++;
        var raw = IntOverload.Invoke(classifier, [row.Features]);
        var result = (OperationResult<Domain>)raw!;
        var answer = result.IsSuccess ? result.Value : Domain.UNKNOWN;
        return new Dictionary<string, object?>
        {
            ["call_index"] = _callCount,
            ["row"] = row.Id,
            ["input_kind"] = "набор признаков",
            ["input_value"] = row.Features,
            ["called_method"] = Describe(IntOverload),
            ["called_method_return_shape"] = "OperationResult<Domain>; отказ NOT_TRAINED возможен только при пустой памяти",
            ["returned_failure"] = !result.IsSuccess,
            ["error_code"] = result.ErrorCode,
            ["answer"] = answer.ToString(),
            ["answer_enum"] = answer,
            ["gold"] = row.Gold.ToString(),
            ["correct"] = answer == row.Gold,
        };
    }

    private static Dictionary<string, object?> ArmSummary(
        string meaning,
        string method,
        List<Domain> answers,
        IReadOnlyList<PanelRow> panel,
        int ceiling,
        Stopwatch timer,
        long allocatedBytes)
    {
        int correct = CountCorrect(panel, answers);
        return new Dictionary<string, object?>
        {
            ["meaning"] = meaning,
            ["called_method"] = method,
            ["calls"] = answers.Count,
            ["correct"] = correct,
            ["of"] = panel.Count,
            ["distinct_answers"] = answers.Distinct().Count(),
            ["answers"] = answers.Select(answer => answer.ToString()).ToList(),
            ["above_constant_ceiling"] = correct > ceiling,
            ["elapsed_ms"] = timer.Elapsed.TotalMilliseconds,
            ["allocated_bytes"] = allocatedBytes,
        };
    }

    private static int CountCorrect(IReadOnlyList<PanelRow> panel, List<Domain> answers)
        => panel.Where((row, index) => answers[index] == row.Gold).Count();

    private static int CountEqual(List<Domain> left, List<Domain> right)
        => left.Where((value, index) => value == right[index]).Count();

    private static List<(int[] Features, Domain Label)> ReadMemory(RouteClassifier classifier)
    {
        var rows = (List<(int[] Predicates, Domain Domain)>)MemoryField.GetValue(classifier)!;
        return rows.Select(row => (row.Predicates, row.Domain)).ToList();
    }

    private static int ReadNeighbourCount(RouteClassifier classifier)
        => (int)NeighbourField.GetValue(classifier)!;

    private static List<Dictionary<string, object?>> DescribeMemory(List<(int[] Features, Domain Label)> memory)
        => memory.Select(row => new Dictionary<string, object?>
        {
            ["features"] = row.Features,
            ["label"] = row.Label.ToString(),
        }).ToList();

    private static string Fingerprint(List<(int[] Features, Domain Label)> memory)
    {
        var text = string.Join(";", memory.Select(row => $"[{string.Join(",", row.Features)}]={row.Label}"));
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string Describe(MethodInfo method)
    {
        var parameters = string.Join(", ", method.GetParameters().Select(parameter => FriendlyName(parameter.ParameterType)));
        return $"{method.DeclaringType!.FullName}.{method.Name}({parameters}) -> {FriendlyName(method.ReturnType)}";
    }

    private static string FriendlyName(Type type)
    {
        if (!type.IsGenericType) return type.Name;
        var baseName = type.Name[..type.Name.IndexOf('`')];
        var arguments = string.Join(", ", type.GetGenericArguments().Select(FriendlyName));
        return $"{baseName}<{arguments}>";
    }

    // An auxiliary static probe: whether a reference to the given
    // field occurs in the body of the method. This is a parse of already assembled code; the mechanism is not called.
    private static Dictionary<string, object?> ScanForFieldUse(MethodInfo method, FieldInfo target)
    {
        try
        {
            var body = method.GetMethodBody();
            var code = body?.GetILAsByteArray();
            if (code is null)
            {
                return new Dictionary<string, object?> { ["checked"] = false, ["reason"] = "тело метода недоступно" };
            }

            for (int index = 0; index + 4 < code.Length; index++)
            {
                byte opcode = code[index];
                bool isFieldOpcode = opcode is 0x7B or 0x7C or 0x7D or 0x7E or 0x80;
                if (!isFieldOpcode) continue;

                int token = BitConverter.ToInt32(code, index + 1);
                try
                {
                    var resolved = method.Module.ResolveField(token);
                    if (resolved is not null
                        && resolved.MetadataToken == target.MetadataToken
                        && resolved.DeclaringType == target.DeclaringType)
                    {
                        return new Dictionary<string, object?> { ["checked"] = true, ["touches_field"] = true };
                    }
                }
                catch
                {
                    // The byte turned out to be not a label of a field; we continue the parse.
                }
            }

            return new Dictionary<string, object?> { ["checked"] = true, ["touches_field"] = false };
        }
        catch (Exception error)
        {
            return new Dictionary<string, object?> { ["checked"] = false, ["reason"] = error.Message };
        }
    }

    // Writing a text: UTF-8 without a byte order mark, LF line feeds.
    private static void WriteJson(string fileName, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonShape).Replace("\r\n", "\n");
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(Path.Combine(ResultRoot, fileName), json, new UTF8Encoding(false));
    }
}
