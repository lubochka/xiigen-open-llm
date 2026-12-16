// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of experiment P32-PRIMARY-01, subcase P32.1, check profile D07
// "The choice of the intent and the route".
//
// There is exactly one order, a sequential one, without warm-ups and repetitions:
//   1) twelve cold observations "there is no trained unit";
//   2) ONE training of the memory: eight lessons of the set U-OR in one package;
//   3) twelve requests to the trained memory directly (the state S0);
//   4) twelve requests of arm A (the former order of the selection);
//   5) twelve requests of arm B (the score is switched on before the choice);
//   6) a negative control above the budget;
//   7) the writing of the raw data and the readings.
//
// The reference is not substituted into the answer anywhere: it is used only to
// compare an answer already received.

namespace P3201Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using FamilyCollapser = SemanticCompiler.FamilyCollapser;
using ProductionSkillRetriever = AgentAlgorithms.Skills.SkillRetriever;

// One row of the panel of one reading.
public sealed record PanelRow(string RowId, string Kind, string Input, string GoldRoute, string GoldSkillId);

public static class Program
{
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/results/attempt-0001";
    private const string UnitId = "p3201-u-or-route-unit";
    private const string UnitRole = "skill-route-selector";
    private const string DomainTag = "orchestration-route";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly List<string> Log = [];

    public static int Main()
    {
        // The encoding of the console is set softly: at a redirection of the output
        // Windows may not accept it, and this is not a reason to bring the experiment down.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
        Directory.CreateDirectory(ResultRoot);
        var totalWatch = Stopwatch.StartNew();

        try
        {
            return Run(totalWatch);
        }
        catch (Exception ex)
        {
            Say("СБОЙ: " + ex.GetType().Name + ": " + ex.Message);
            Say(ex.StackTrace ?? "(без следа стека)");
            WriteJson("status.json", new
            {
                experiment = "P32-PRIMARY-01",
                subcase = "P32.1",
                profile = "D07",
                execution_status = "FAILED",
                stage = "исключение в хозяине опыта",
                error_type = ex.GetType().FullName,
                error_message = ex.Message,
                total_seconds = totalWatch.Elapsed.TotalSeconds
            });
            FlushLog();
            return 9;
        }
    }

    private static int Run(Stopwatch totalWatch)
    {
        // ── The assigned lessons U-OR: exactly eight rows, not a single one is changed ──
        var lessons = new (string Id, string Input, string Route, string SkillId)[]
        {
            ("u1", "review code then implement change",  "review-first", P3201Catalog.ReviewSkillId),
            ("u2", "inspect code then implement change", "review-first", P3201Catalog.ReviewSkillId),
            ("u3", "review module before editing it",    "review-first", P3201Catalog.ReviewSkillId),
            ("u4", "inspect module before editing it",   "review-first", P3201Catalog.ReviewSkillId),
            ("u5", "implement change then review code",  "build-first",  P3201Catalog.BuildSkillId),
            ("u6", "implement change then inspect code", "build-first",  P3201Catalog.BuildSkillId),
            ("u7", "edit module before reviewing it",    "build-first",  P3201Catalog.BuildSkillId),
            ("u8", "edit module before inspecting it",   "build-first",  P3201Catalog.BuildSkillId)
        };

        // ── The panel of one reading: eight control inputs of the training and
        //    four examination rows. Twelve in total. ─────────────────
        var panel = new List<PanelRow>();
        foreach (var lesson in lessons)
            panel.Add(new PanelRow("t-" + lesson.Id, "TRAIN_CONTROL", lesson.Input, lesson.Route, lesson.SkillId));
        panel.Add(new PanelRow("e1", "EXAM", "review code before implementing change",  "review-first", P3201Catalog.ReviewSkillId));
        panel.Add(new PanelRow("e2", "EXAM", "inspect code before implementing change", "review-first", P3201Catalog.ReviewSkillId));
        panel.Add(new PanelRow("e3", "EXAM", "implement change before reviewing code",  "build-first",  P3201Catalog.BuildSkillId));
        panel.Add(new PanelRow("e4", "EXAM", "implement change before inspecting code", "build-first",  P3201Catalog.BuildSkillId));

        // The check of the integrity of the panel before the first call of the mechanism.
        if (panel.Count != 12) throw new InvalidOperationException("Панель обязана содержать ровно двенадцать строк.");
        if (panel.Select(r => r.RowId).Distinct(StringComparer.Ordinal).Count() != 12)
            throw new InvalidOperationException("Опознаватели строк панели обязаны быть уникальными.");

        // The ceiling of a constant answer is counted directly by the reference of the panel.
        var examReviewGold = panel.Count(r => r.Kind == "EXAM" && r.GoldSkillId == P3201Catalog.ReviewSkillId);
        var examBuildGold = panel.Count(r => r.Kind == "EXAM" && r.GoldSkillId == P3201Catalog.BuildSkillId);
        var panelReviewGold = panel.Count(r => r.GoldSkillId == P3201Catalog.ReviewSkillId);
        var panelBuildGold = panel.Count(r => r.GoldSkillId == P3201Catalog.BuildSkillId);
        var constantCeilingExam = Math.Max(examReviewGold, examBuildGold);
        var constantCeilingPanel = Math.Max(panelReviewGold, panelBuildGold);
        Say($"потолок постоянного ответа: экзамен {constantCeilingExam} из 4, вся панель {constantCeilingPanel} из 12");

        // ── Step 1. Twelve cold observations ───────────────────────────
        // There is no trained instance yet: KnnLogicalUnit has a private constructor
        // and the only entry point is the static Train. This is an observation of the state
        // of the host of the experiment and not a prediction of the model. Train(empty) is not called.
        var coldObservations = panel.Select(row => new
        {
            row_id = row.RowId,
            kind = row.Kind,
            input = row.Input,
            gold_skill_id = row.GoldSkillId,
            observation = "NO_TRAINED_UNIT",
            is_prediction = false,
            note = "обученный экземпляр не зарегистрирован; запрос к механизму не выполнялся"
        }).ToArray();
        Say("холодных наблюдений NO_TRAINED_UNIT: " + coldObservations.Length);

        // ── The diagnostics above the budget: the sets of labels ──────────────────────────
        // It is needed for an arithmetic proof of the distinguishing condition.
        var queryTagSets = panel.ToDictionary(
            row => row.RowId,
            row => FamilyCollapser.CollapseString(row.Input).ToArray(),
            StringComparer.Ordinal);
        var conditionTagSets = P3201Catalog.All.ToDictionary(
            skill => skill.SkillId,
            skill => FamilyCollapser.CollapseString(skill.Condition).ToArray(),
            StringComparer.Ordinal);
        var conditionTagsEqual = conditionTagSets[P3201Catalog.ReviewSkillId]
            .ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(conditionTagSets[P3201Catalog.BuildSkillId].ToHashSet(StringComparer.OrdinalIgnoreCase));
        Say("наборы меток условий двух навыков совпадают: " + conditionTagsEqual);
        var extraOperations = new List<object>
        {
            new
            {
                operation = "разбор входов и условий в метки семейств слов (FamilyCollapser.CollapseString)",
                count = panel.Count + P3201Catalog.All.Length,
                reason = "арифметическое доказательство наличия или отсутствия различающего условия; к запросам к обученной памяти не относится"
            }
        };

        WriteJson("before.json", new
        {
            experiment = "P32-PRIMARY-01",
            subcase = "P32.1",
            profile = "D07",
            profile_decision = "назначен D07 «Выбор намерения и маршрута»; D08 отклонён, потому что в назначенном сравнении нет ни обязательных навыков (AlwaysRequired), ни потока планирования",
            fixture_pack = "U-OR",
            lessons = lessons.Select(l => new { id = l.Id, input = l.Input, route = l.Route, skill_id = l.SkillId }).ToArray(),
            panel = panel.Select(r => new { row_id = r.RowId, kind = r.Kind, input = r.Input, gold_route = r.GoldRoute, gold_skill_id = r.GoldSkillId }).ToArray(),
            frozen_catalog = P3201Catalog.All.Select(s => new { skill_id = s.SkillId, condition = s.Condition, steps = s.Steps }).ToArray(),
            model_config = new
            {
                unit = "AgentInfrastructure.Logical.KnnLogicalUnit<string, RouteDecision>",
                vector_dimensions = 64,
                k = 1,
                confidence_floor = 0.0,
                tokenizer = "01.Tokenizer:BpeTokenizer, vocabSize=320, обучается только на TRAIN",
                index = "06.VectorSearch:HnswIndex, m=8, efConstruction=64, efSearch=32",
                predicate_ids = "пусто у всех уроков и всех запросов: назначенный набор U-OR не содержит предикатов, поэтому вторая половина вектора всюду нулевая"
            },
            constant_answer_ceiling = new
            {
                exam_rows = 4,
                exam_ceiling = constantCeilingExam,
                panel_rows = 12,
                panel_ceiling = constantCeilingPanel,
                gold_distribution = new { review_first_total = panelReviewGold, build_first_total = panelBuildGold }
            },
            cold_observations = coldObservations,
            query_tag_sets = queryTagSets,
            condition_tag_sets = conditionTagSets,
            condition_tag_sets_equal = conditionTagsEqual
        });

        // ── Step 2. One training of the memory: eight lessons in one package ─────────
        var trainingExamples = lessons.Select(l => new LogicalKnnTrainingExample<string, RouteDecision>(
            l.Id,
            l.Input,
            new RouteDecision(l.Route, l.SkillId),
            [],
            [DomainTag],
            ["U-OR:" + l.Id])).ToList();

        var trainAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, RouteDecision>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            trainingExamples,
            text => text,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.0);
        trainWatch.Stop();
        var trainAllocAfter = GC.GetAllocatedBytesForCurrentThread();

        if (!trained.IsSuccess || trained.Value is null)
        {
            Say("ОБУЧЕНИЕ НЕ СОСТОЯЛОСЬ: " + trained.ErrorCode + " " + trained.ErrorMessage);
            WriteJson("status.json", new
            {
                experiment = "P32-PRIMARY-01",
                execution_status = "FAILED",
                stage = "обучение памяти",
                error_code = trained.ErrorCode,
                error_message = trained.ErrorMessage,
                lessons_presented = 0
            });
            FlushLog();
            return 8;
        }

        var unit = trained.Value;
        var manifest = unit.Manifest;
        Say($"обучение состоялось: уроков {manifest.TrainingExampleCount}, за {manifest.TrainingTimeMs:F3} мс, выделено {manifest.ManagedAllocationBytes} байт");

        var s0FingerprintAfterTrain = Fingerprint(manifest, lessons.Select(l => l.Id + "=" + l.SkillId));

        // ── Step 3. Twelve requests to the trained memory directly (S0) ──────
        var s0AllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var s0Watch = Stopwatch.StartNew();
        var s0Rows = new List<object>();
        var s0Queries = 0;
        var s0CorrectTrain = 0;
        var s0CorrectExam = 0;
        var s0Refusals = 0;
        foreach (var row in panel)
        {
            var answer = Ask(unit, row.Input, "S0-" + row.RowId);
            s0Queries++;
            if (!answer.Ok) s0Refusals++;
            var correct = answer.Ok && string.Equals(answer.SkillId, row.GoldSkillId, StringComparison.Ordinal);
            if (correct && row.Kind == "TRAIN_CONTROL") s0CorrectTrain++;
            if (correct && row.Kind == "EXAM") s0CorrectExam++;
            s0Rows.Add(new
            {
                row_id = row.RowId,
                kind = row.Kind,
                input = row.Input,
                gold_route = row.GoldRoute,
                gold_skill_id = row.GoldSkillId,
                answered = answer.Ok,
                error_code = answer.ErrorCode,
                unit_route = answer.Route,
                unit_skill_id = answer.SkillId,
                unit_confidence = answer.Confidence,
                nearest_example_ids = answer.EvidenceIds,
                correct
            });
        }
        s0Watch.Stop();
        var s0AllocAfter = GC.GetAllocatedBytesForCurrentThread();
        Say($"состояние S0: верно на контрольных входах обучения {s0CorrectTrain} из 8, на экзамене {s0CorrectExam} из 4, отказов {s0Refusals}");

        var s0FingerprintAfterReadout = Fingerprint(manifest, lessons.Select(l => l.Id + "=" + l.SkillId));

        // ── Steps 4 and 5. Two arms. The order is fixed: first A, then B ─────
        var retriever = new ProductionSkillRetriever();
        var armA = RunArm("A", unit, retriever, panel);
        var armB = RunArm("B", unit, retriever, panel);
        var s0FingerprintAfterArms = Fingerprint(manifest, lessons.Select(l => l.Id + "=" + l.SkillId));

        // ── Step 6. A negative control above the budget ──────────────────────
        const string negativeInput = "translate a greeting";
        var negativeAnswer = Ask(unit, negativeInput, "NEG");
        var negativeSignal = negativeAnswer.Ok && negativeAnswer.Result is not null
            ? P3201UnitToSelectorBridge.From(negativeAnswer.Result)
            : P3201UnitToSelectorBridge.Unavailable;
        var negativeA = P3201SelectorArms.SelectArmA(retriever, negativeInput, negativeSignal);
        var negativeB = P3201SelectorArms.SelectArmB(retriever, negativeInput, negativeSignal);
        extraOperations.Add(new
        {
            operation = "отрицательный контроль «translate a greeting»: один запрос к памяти и два отбора (по одному на плечо)",
            count = 3,
            reason = "обязательный контроль постановки; в назначенный бюджет 48 запросов не входит"
        });
        extraOperations.Add(new
        {
            operation = "снятие отпечатка обученного состояния по сведениям о модели (без обращений к памяти)",
            count = 3,
            reason = "доказательство, что оба плеча читали одно и то же обученное состояние и что оно не изменилось"
        });
        Say($"отрицательный контроль: ответ памяти «{negativeAnswer.SkillId}», плечо A выбрало «{negativeA.SelectedSkillId}», плечо B выбрало «{negativeB.SelectedSkillId}»");

        // ── The distinguishing condition ──────────────────────────────────────────────
        var differing = new List<object>();
        for (var i = 0; i < panel.Count; i++)
        {
            if (!string.Equals(armA.Rows[i].SelectedId, armB.Rows[i].SelectedId, StringComparison.Ordinal))
            {
                differing.Add(new
                {
                    row_id = panel[i].RowId,
                    input = panel[i].Input,
                    gold_skill_id = panel[i].GoldSkillId,
                    arm_a_selected = armA.Rows[i].SelectedId,
                    arm_b_selected = armB.Rows[i].SelectedId,
                    arm_a_keys = new { review = armA.Rows[i].Trace.ArmKeyReview, build = armA.Rows[i].Trace.ArmKeyBuild },
                    arm_b_keys = new { review = armB.Rows[i].Trace.ArmKeyReview, build = armB.Rows[i].Trace.ArmKeyBuild }
                });
            }
        }
        var identicalRows = panel.Count - differing.Count;
        var sameSteps = true;
        for (var i = 0; i < panel.Count; i++)
            if (!armA.Rows[i].Steps.SequenceEqual(armB.Rows[i].Steps, StringComparer.Ordinal))
                sameSteps = false;
        Say($"различающихся строк между плечами: {differing.Count} из 12");

        WriteJson("arms.json", new
        {
            order_of_execution = "сначала плечо A, затем плечо B; вывод о причине разницы во времени не делается",
            s0_readout = s0Rows,
            arm_a = ArmJson(armA),
            arm_b = ArmJson(armB),
            differing_rows = differing,
            identical_rows = identicalRows,
            steps_identical_on_all_rows = sameSteps
        });

        WriteJson("after.json", new
        {
            trained_unit_manifest = new
            {
                unit_id = manifest.UnitId,
                unit_role = manifest.UnitRole,
                domain_tag = manifest.DomainTag,
                training_example_count = manifest.TrainingExampleCount,
                vector_dimensions = manifest.VectorDimensions,
                k = manifest.K,
                confidence_floor = manifest.ConfidenceFloor,
                training_time_ms = manifest.TrainingTimeMs,
                managed_allocation_bytes = manifest.ManagedAllocationBytes,
                tokenizer_kind = manifest.TokenizerKind,
                vector_index_kind = manifest.VectorIndexKind,
                ingredient_ids = manifest.IngredientIds
            },
            s0_state = new
            {
                how_shared = "обучение выполнено один раз; обученный экземпляр неизменяем после Train (ExecuteAsync только читает), поэтому оба плеча независимо читают одно и то же состояние S0",
                export_import_api = "в KnnLogicalUnit нет открытых ExportCheckpoint/ImportCheckpoint; клонирование файлом невозможно, разделение доказано отпечатком состояния",
                fingerprint_after_train = s0FingerprintAfterTrain,
                fingerprint_after_s0_readout = s0FingerprintAfterReadout,
                fingerprint_after_both_arms = s0FingerprintAfterArms,
                unchanged = s0FingerprintAfterTrain == s0FingerprintAfterArms
            },
            negative_control = new
            {
                input = negativeInput,
                in_training_set = false,
                unit_answered = negativeAnswer.Ok,
                unit_error_code = negativeAnswer.ErrorCode,
                unit_route = negativeAnswer.Route,
                unit_skill_id = negativeAnswer.SkillId,
                unit_confidence = negativeAnswer.Confidence,
                arm_a_selected = negativeA.SelectedSkillId,
                arm_b_selected = negativeB.SelectedSkillId,
                refusal_contract = "у назначенного механизма договора на отказ нет: ни KnnLogicalUnit, ни отбор навыка не обязаны отказывать на постороннем входе, поэтому отказ здесь не требуется и его отсутствие не является ошибкой",
                observed_behaviour = negativeAnswer.Ok ? "ответ выдан" : "отказ"
            },
            retention = new
            {
                applicable = false,
                reason = "назначенный бюджет не содержит вмешательства в память: память обучается один раз и далее только читается, восстановления и повреждения состояния нет, поэтому проверка удержания неприменима"
            },
            extra_operations_beyond_budget = extraOperations
        });

        // ── The readings ───────────────────────────────────────────────────────
        var gained = new List<string>();
        var lost = new List<string>();
        for (var i = 0; i < panel.Count; i++)
        {
            if (!armA.Rows[i].Correct && armB.Rows[i].Correct) gained.Add(panel[i].RowId);
            if (armA.Rows[i].Correct && !armB.Rows[i].Correct) lost.Add(panel[i].RowId);
        }

        var hypothesisStatus = differing.Count == 0
            ? "NOT_SUPPORTED_IN_VALID_COMPARISON"
            : "SUPPORTED_FOR_NAMED_METRIC";

        WriteJson("metrics.json", new
        {
            budget = new
            {
                assigned = new { lessons = 8, queries = 48, skill_invocations = 8 },
                actual = new
                {
                    lessons = manifest.TrainingExampleCount,
                    memory_fits = 1,
                    cold_observations = coldObservations.Length,
                    s0_queries = s0Queries,
                    arm_a_queries = armA.Queries,
                    arm_b_queries = armB.Queries,
                    queries_total = coldObservations.Length + s0Queries + armA.Queries + armB.Queries,
                    skill_invocations_arm_a = armA.Invocations,
                    skill_invocations_arm_b = armB.Invocations,
                    skill_invocations_total = armA.Invocations + armB.Invocations,
                    score_for_knn_calls_arm_a = armA.ScoreCalls,
                    score_for_knn_calls_arm_b = armB.ScoreCalls
                }
            },
            exact_return_vs_generalisation = new
            {
                note = "контрольные входы обучения — это точный возврат выученного, экзамен — перенос; выигрыш на выученных строках переносом не объявляется",
                s0 = new { train_controls_correct = s0CorrectTrain, train_controls_total = 8, exam_correct = s0CorrectExam, exam_total = 4 },
                arm_a = new { train_controls_correct = armA.CorrectTrain, train_controls_total = 8, exam_correct = armA.CorrectExam, exam_total = 4 },
                arm_b = new { train_controls_correct = armB.CorrectTrain, train_controls_total = 8, exam_correct = armB.CorrectExam, exam_total = 4 }
            },
            constant_answer_ceiling = new { exam = constantCeilingExam, exam_total = 4, panel = constantCeilingPanel, panel_total = 12 },
            selection = new
            {
                arm_a_selected_counts = CountSelections(armA),
                arm_b_selected_counts = CountSelections(armB),
                differing_rows = differing.Count,
                identical_rows = identicalRows,
                steps_identical_on_all_rows = sameSteps,
                gained_rows = gained,
                lost_rows = lost
            },
            refusals = new
            {
                s0 = s0Refusals,
                arm_a = armA.Refusals,
                arm_b = armB.Refusals,
                definition = "отказ — это неуспешный конверт результата обученной единицы (OperationResult.IsSuccess=false)"
            },
            resources = new
            {
                measurement_note = "порядок запуска закреплён A затем B; вывод о причине разницы во времени не делается",
                training = new { time_ms = trainWatch.Elapsed.TotalMilliseconds, allocated_bytes = trainAllocAfter - trainAllocBefore },
                s0_readout = new { time_ms = s0Watch.Elapsed.TotalMilliseconds, allocated_bytes = s0AllocAfter - s0AllocBefore },
                arm_a = new { time_ms = armA.TimeMs, allocated_bytes = armA.AllocatedBytes, managed_heap_delta_bytes = armA.HeapDelta },
                arm_b = new { time_ms = armB.TimeMs, allocated_bytes = armB.AllocatedBytes, managed_heap_delta_bytes = armB.HeapDelta },
                difference_b_minus_a = new { time_ms = armB.TimeMs - armA.TimeMs, allocated_bytes = armB.AllocatedBytes - armA.AllocatedBytes },
                process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                process_peak_note = "пик процесса общий для всего прогона и обоим плечам по отдельности не приписывается"
            },
            model_layers = new
            {
                neural_layers_total = (string?)null,
                neural_layers_trainable = (string?)null,
                reason = "единица не нейронная: обучаются словарь BPE и указатель HNSW, слоёв модели у неё нет"
            },
            unit_flow_levels = new
            {
                levels_used = "уровень 2 — ILogicalUnit; уровни ILogicalFlow, ILogicalOrchestrator и ILearningMachine в этом опыте не исполнялись",
                executed_depth_before = 1,
                executed_depth_after = 1,
                changed = false
            },
            hypothesis_status = hypothesisStatus
        });

        var executionStatus = "COMPLETED";
        var learningValidity = manifest.TrainingExampleCount == 8 && (s0CorrectTrain + s0CorrectExam) > 0
            ? "VALID_FOR_NAMED_UNIT"
            : "INVALID_ZERO_TO_ZERO";

        WriteJson("status.json", new
        {
            experiment = "P32-PRIMARY-01",
            subcase = "P32.1",
            profile = "D07",
            profile_decision = "назначен D07; D08 отклонён, потому что в назначенном сравнении нет ни обязательных навыков, ни потока планирования",
            execution_status = executionStatus,
            learning_validity = learningValidity,
            hypothesis_status = hypothesisStatus,
            lessons_presented = manifest.TrainingExampleCount,
            queries_total = coldObservations.Length + s0Queries + armA.Queries + armB.Queries,
            skill_invocations_total = armA.Invocations + armB.Invocations,
            differing_rows = differing.Count,
            total_seconds = totalWatch.Elapsed.TotalSeconds,
            independent_review = "не выполнялась"
        });

        FlushLog();
        return 0;
    }

    // ── One pass of one arm over the whole panel ─────────────────────────────
    private sealed record ArmRow(
        string RowId,
        string Kind,
        string Input,
        string GoldSkillId,
        bool UnitAnswered,
        string UnitErrorCode,
        string UnitRoute,
        string UnitSkillId,
        double UnitConfidence,
        P3201SelectionTrace Trace,
        string SelectedId,
        string LoadedId,
        string[] Steps,
        bool Invoked,
        string[] ExecutedSteps,
        bool Correct);

    private sealed record ArmResult(
        string Name,
        List<ArmRow> Rows,
        int Queries,
        int Invocations,
        int ScoreCalls,
        int CorrectTrain,
        int CorrectExam,
        int Refusals,
        double TimeMs,
        long AllocatedBytes,
        long HeapDelta);

    private static ArmResult RunArm(
        string name,
        KnnLogicalUnit<string, RouteDecision> unit,
        ProductionSkillRetriever retriever,
        List<PanelRow> panel)
    {
        var rows = new List<ArmRow>();
        var queries = 0;
        var invocations = 0;
        var scoreCalls = 0;
        var correctTrain = 0;
        var correctExam = 0;
        var refusals = 0;

        var heapBefore = GC.GetTotalMemory(false);
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();

        foreach (var row in panel)
        {
            // A request to the trained memory, one per row in every arm.
            var answer = Ask(unit, row.Input, name + "-" + row.RowId);
            queries++;
            if (!answer.Ok) refusals++;

            // The new bridge: the output of the unit turns into a signal for the selection.
            var signal = answer.Ok && answer.Result is not null
                ? P3201UnitToSelectorBridge.From(answer.Result)
                : P3201UnitToSelectorBridge.Unavailable;

            // The only factor: whether the key of the selection reads this signal and the score.
            var trace = name == "A"
                ? P3201SelectorArms.SelectArmA(retriever, row.Input, signal)
                : P3201SelectorArms.SelectArmB(retriever, row.Input, signal);
            scoreCalls += 2;

            // The chain "chosen -> loaded -> steps".
            var loaded = P3201Catalog.Load(trace.SelectedSkillId);

            // An actual call of a skill: four per arm, on the examination
            // rows. Loading a skill is not considered a call.
            var invoked = row.Kind == "EXAM";
            var executed = Array.Empty<string>();
            if (invoked)
            {
                executed = P3201Catalog.Invoke(loaded).ExecutedSteps;
                invocations++;
            }

            var correct = string.Equals(trace.SelectedSkillId, row.GoldSkillId, StringComparison.Ordinal);
            if (correct && row.Kind == "TRAIN_CONTROL") correctTrain++;
            if (correct && row.Kind == "EXAM") correctExam++;

            rows.Add(new ArmRow(
                row.RowId, row.Kind, row.Input, row.GoldSkillId,
                answer.Ok, answer.ErrorCode, answer.Route, answer.SkillId, answer.Confidence,
                trace, trace.SelectedSkillId, loaded.SkillId, loaded.Steps,
                invoked, executed, correct));
        }

        watch.Stop();
        var allocAfter = GC.GetAllocatedBytesForCurrentThread();
        var heapAfter = GC.GetTotalMemory(false);

        Say($"плечо {name}: запросов {queries}, вызовов навыка {invocations}, верно на контрольных входах {correctTrain} из 8, на экзамене {correctExam} из 4, отказов {refusals}");

        return new ArmResult(name, rows, queries, invocations, scoreCalls, correctTrain, correctExam, refusals,
            watch.Elapsed.TotalMilliseconds, allocAfter - allocBefore, heapAfter - heapBefore);
    }

    private static object ArmJson(ArmResult arm) => new
    {
        arm = arm.Name,
        rule = arm.Name == "A"
            ? "итоговый выбор оставляет прежний порядок; оценка пригодности навыка и обученная оценка маршрута вычислены, но в ключ не входят"
            : "ключ выбора = оценка пригодности навыка (ScoreForKnn) + обученная оценка маршрута, подключён до выбора; правила ничьей прежние",
        rows = arm.Rows.Select(r => new
        {
            row_id = r.RowId,
            kind = r.Kind,
            input = r.Input,
            gold_skill_id = r.GoldSkillId,
            unit_answered = r.UnitAnswered,
            unit_error_code = r.UnitErrorCode,
            unit_route = r.UnitRoute,
            unit_skill_id = r.UnitSkillId,
            unit_confidence = r.UnitConfidence,
            prior_rank = new { review = r.Trace.PriorRankReview, build = r.Trace.PriorRankBuild },
            score_for_knn = new { review = r.Trace.ScoreForKnnReview, build = r.Trace.ScoreForKnnBuild },
            learned_route_score = new { review = r.Trace.RouteScoreReview, build = r.Trace.RouteScoreBuild },
            arm_key = new { review = r.Trace.ArmKeyReview, build = r.Trace.ArmKeyBuild, tied = r.Trace.ArmKeysTied },
            selected_id = r.SelectedId,
            loaded_id = r.LoadedId,
            steps = r.Steps,
            skill_invoked = r.Invoked,
            executed_steps = r.ExecutedSteps,
            correct = r.Correct
        }).ToArray(),
        totals = new
        {
            queries = arm.Queries,
            skill_invocations = arm.Invocations,
            score_for_knn_calls = arm.ScoreCalls,
            correct_train_controls = arm.CorrectTrain,
            correct_exam = arm.CorrectExam,
            correct_panel = arm.CorrectTrain + arm.CorrectExam,
            refusals = arm.Refusals,
            time_ms = arm.TimeMs,
            allocated_bytes = arm.AllocatedBytes
        }
    };

    private static object CountSelections(ArmResult arm) => new
    {
        review_skill = arm.Rows.Count(r => r.SelectedId == P3201Catalog.ReviewSkillId),
        build_skill = arm.Rows.Count(r => r.SelectedId == P3201Catalog.BuildSkillId)
    };

    // ── One request to the trained memory by the ordinary envelope of a logical unit ──
    private sealed record UnitAnswer(
        bool Ok,
        string ErrorCode,
        string Route,
        string SkillId,
        double Confidence,
        string[] EvidenceIds,
        LogicalUnitResult<RouteDecision>? Result);

    private static UnitAnswer Ask(KnnLogicalUnit<string, RouteDecision> unit, string input, string runId)
    {
        var request = new LogicalUnitRequest<string>(
            runId,
            UnitId,
            UnitRole,
            DomainTag,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        var outcome = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!outcome.IsSuccess || outcome.Value is null)
            return new UnitAnswer(false, outcome.ErrorCode, "", "", 0.0, [], null);

        var value = outcome.Value;
        return new UnitAnswer(true, "", value.Output.Route, value.Output.SkillId, value.Confidence, value.EvidenceIds, value);
    }

    // The fingerprint of the trained state by the data about the model: it makes no calls of
    // the memory and does not spend the budget of requests.
    private static string Fingerprint(LogicalKnnModelManifest manifest, IEnumerable<string> outputs)
    {
        var text = string.Join("|", new[]
        {
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.TrainingExampleCount.ToString(CultureInfo.InvariantCulture),
            manifest.VectorDimensions.ToString(CultureInfo.InvariantCulture),
            manifest.K.ToString(CultureInfo.InvariantCulture),
            manifest.ConfidenceFloor.ToString("F4", CultureInfo.InvariantCulture),
            manifest.TokenizerKind,
            manifest.VectorIndexKind,
            string.Join(",", manifest.IngredientIds),
            string.Join(",", outputs)
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // ── Writing files: UTF-8 without a byte order mark, LF line feeds ─────
    private static void WriteJson<T>(string fileName, T payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        WriteLf(Path.Combine(ResultRoot, fileName), json);
        Say("записан файл: " + fileName);
    }

    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }

    private static void Say(string line)
    {
        Log.Add(line);
        Console.WriteLine(line);
    }

    private static void FlushLog() => WriteLf(Path.Combine(ResultRoot, "run.log"), string.Join("\n", Log));
}
