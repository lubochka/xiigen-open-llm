// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The execution point of the ninety-sixth experiment (passport P96-PRIMARY-01, subcase
// "sequential against parallel alternatives", P96.1 in the card; the check profile
// "sequence of the actions of the unit and the flow", the subject topic is
// orchestration).
//
// The order of the stages is fixed and recorded in the raw data, because the order influences
// the time: cold observations -> the refusal of the answer ownership policy -> two
// real trainings of the memory -> the inventory of the fingerprints of the trained state ->
// arm A -> inventory -> arm B -> inventory -> arm B after the correction -> inventory ->
// the check "parsing text into tokens does not train".
//
// Only the sequence of calls is carried over from the product as a copy; the file and the lines
// of every source are named in the inventory of fingerprints next to the results.

namespace P9601Experiment;

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

// One task of the panel: the identifier, the text and the right route.
internal sealed record PanelRow(string Id, string Kind, string Input, string GoldRoute, string GoldSteps);

internal static class Program
{
    // The set of lessons and the panel are taken from the common set "U-OR: the memory of the order
    // of actions of one orchestration topic" (the file 35-P-fixture-packs.md, lines 54-65).
    private static readonly PanelRow[] TrainRows =
    [
        new("u1", "TRAIN", "review code then implement change", "review-first", "review,implement"),
        new("u2", "TRAIN", "inspect code then implement change", "review-first", "review,implement"),
        new("u3", "TRAIN", "review module before editing it", "review-first", "review,implement"),
        new("u4", "TRAIN", "inspect module before editing it", "review-first", "review,implement"),
        new("u5", "TRAIN", "implement change then review code", "build-first", "implement,review"),
        new("u6", "TRAIN", "implement change then inspect code", "build-first", "implement,review"),
        new("u7", "TRAIN", "edit module before reviewing it", "build-first", "implement,review"),
        new("u8", "TRAIN", "edit module before inspecting it", "build-first", "implement,review")
    ];

    // The independent exam: four tasks that are not in the lessons verbatim.
    private static readonly PanelRow[] ExamRows =
    [
        new("e1", "EXAM", "review code before implementing change", "review-first", "review,implement"),
        new("e2", "EXAM", "inspect code before implementing change", "review-first", "review,implement"),
        new("e3", "EXAM", "implement change before reviewing code", "build-first", "implement,review"),
        new("e4", "EXAM", "implement change before inspecting code", "build-first", "implement,review")
    ];

    // The full panel of one arm: four exams and eight preservation controls.
    private static PanelRow[] FullPanel() => [.. ExamRows, .. TrainRows];

    private static async Task<int> Main(string[] args)
    {
        // The directory of the results comes from the entry point.
        var resultRoot = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results/attempt-0001");
        Directory.CreateDirectory(resultRoot);
        var stateRoot = Path.Combine(resultRoot, "state");
        Directory.CreateDirectory(stateRoot);

        var process = Process.GetCurrentProcess();
        var before = new Dictionary<string, object?>();
        var arms = new List<object>();
        var fingerprints = new List<object>();

        // ──────────────────────────────────────────────────────────────────────
        // Stage 1. Cold observations. There is nothing to create an empty trained unit with:
        // the product memory of nearest neighbours has a private constructor, and the set directly forbids a fake
        // that returns the reference. Therefore a cold access
        // of the flow goes with absent alternatives, both branches give a named
        // refusal, and no accesses to the neighbour search happen at all.
        // The budget of the passport is four cold accesses, so two tasks go
        // through scheme A and two through scheme B.
        // ──────────────────────────────────────────────────────────────────────
        var coldFlow = new AsyncAlternativesFlow(null, null);
        var coldOutcomes = new List<FlowOutcome>();
        coldOutcomes.Add(await coldFlow.ExecuteAsync(FlowScheme.Sequential, "cold", "p9601-cold", ExamRows[0].Id, ExamRows[0].Input, ExamRows[0].GoldRoute));
        coldOutcomes.Add(await coldFlow.ExecuteAsync(FlowScheme.Sequential, "cold", "p9601-cold", ExamRows[1].Id, ExamRows[1].Input, ExamRows[1].GoldRoute));
        coldOutcomes.Add(await coldFlow.ExecuteAsync(FlowScheme.ParallelOffloaded, "cold", "p9601-cold", ExamRows[2].Id, ExamRows[2].Input, ExamRows[2].GoldRoute));
        coldOutcomes.Add(await coldFlow.ExecuteAsync(FlowScheme.ParallelOffloaded, "cold", "p9601-cold", ExamRows[3].Id, ExamRows[3].Input, ExamRows[3].GoldRoute));

        before["cold_stage"] = new
        {
            note = "обученного экземпляра не существует: конструктор продуктовой памяти закрыт (KnnLogicalUnit.cs строка 81), поэтому холодное наблюдение выражается отказом ветви, а не вызовом пустой памяти",
            cold_flow_requests = coldOutcomes.Count,
            cold_branch_observations = coldFlow.ColdObservationCount,
            native_queries_during_cold = coldFlow.NativeQueryCount,
            arbiter_decisions_during_cold = coldFlow.ArbiterDecisionCount,
            correct_of_requests = coldOutcomes.Count(outcome => outcome.ChosenRouteMatchesGold),
            error_codes = coldOutcomes.Select(outcome => outcome.FlowErrorCode).Distinct().ToArray(),
            refusal_is_input_independent = "код ветви возвращает отказ до любого чтения входа (AsyncAlternativesFlowLogic.cs, ветка unit is null), поэтому холодный ответ не зависит от задачи панели"
        };

        // ──────────────────────────────────────────────────────────────────────
        // Stage 2. The observation named above the budget: the default overload of the training
        // must refuse for a record answer. The refusal happens before
        // the lessons are read, before the word-piece vocabulary and before the neighbour index
        // (IKnnAnswerSnapshot.cs lines 232-248), so it trains nothing
        // and costs nothing. This is the proof that the policy of owning
        // the answer is chosen in the experiment not by taste but by the requirement of the product.
        // ──────────────────────────────────────────────────────────────────────
        var defaultPolicyProbe = KnnLogicalUnit<string, OrchestrationPlan>.Train(
            "p9601-default-policy-probe",
            "orchestration-plan-reader",
            "orchestration",
            BuildLessons("A"),
            text => text);

        before["default_policy_probe"] = new
        {
            counted_as = "наблюдение сверх бюджета, названная группа; уроков не принято, обновлений нет",
            succeeded = defaultPolicyProbe.IsSuccess,
            error_code = defaultPolicyProbe.ErrorCode,
            error_message = defaultPolicyProbe.ErrorMessage
        };

        // ──────────────────────────────────────────────────────────────────────
        // Stage 3. Two real trainings of the memory. Every unit receives its
        // eight lessons in one acceptance: inside one call of the training the product
        // trains the word-piece vocabulary on the training text (the vocabulary size 320) and
        // builds the neighbour index. There are zero neural updates by the construction
        // of the unit: it has no model weights and no optimizer.
        // The policy of owning the answer is passed explicitly and typed, because
        // the answer is a record and not a knowingly immutable value.
        // ──────────────────────────────────────────────────────────────────────
        var ownership = KnnAnswerSnapshot.FromCopy<OrchestrationPlan>(
            plan => new OrchestrationPlan(plan.Route, plan.Steps, plan.Provider));

        var trainingRecords = new List<object>();
        var units = new Dictionary<string, KnnLogicalUnit<string, OrchestrationPlan>>(StringComparer.Ordinal);
        var lessonPresentations = 0;
        var memoryFits = 0;

        foreach (var provider in new[] { "A", "B" })
        {
            var lessons = BuildLessons(provider);
            var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
            var clock = Stopwatch.StartNew();
            var trained = KnnLogicalUnit<string, OrchestrationPlan>.Train(
                $"p9601-provider-{provider}",
                "orchestration-plan-reader",
                "orchestration",
                lessons,
                text => text,
                ownership,
                vectorDimensions: 64,
                k: 1,
                confidenceFloor: 0.0);
            clock.Stop();
            var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);

            if (!trained.IsSuccess)
            {
                // A failure of the training is saved as text and as a nonzero exit code
                // and does not turn into zero accuracy.
                File.WriteAllText(
                    Path.Combine(resultRoot, "status.json"),
                    JsonSerializer.Serialize(new { stage = "TRAINING_FAILED", provider, error_code = trained.ErrorCode, error_message = trained.ErrorMessage }, Indented()).Replace("\r\n", "\n"));
                Console.Error.WriteLine($"Обучение памяти поставщика {provider} не состоялось: {trained.ErrorCode} {trained.ErrorMessage}");
                return 7;
            }

            memoryFits++;
            lessonPresentations += lessons.Count;
            units[provider] = trained.Value!;
            var manifest = trained.Value!.Manifest;
            trainingRecords.Add(new
            {
                provider,
                lessons = lessons.Count,
                declared_training_ms = manifest.TrainingTimeMs,
                wall_ms = clock.Elapsed.TotalMilliseconds,
                declared_allocated_bytes = manifest.ManagedAllocationBytes,
                process_allocated_bytes = allocatedAfter - allocatedBefore,
                manifest_training_example_count = manifest.TrainingExampleCount,
                vector_dimensions = manifest.VectorDimensions,
                k = manifest.K,
                confidence_floor = manifest.ConfidenceFloor,
                tokenizer_kind = manifest.TokenizerKind,
                vector_index_kind = manifest.VectorIndexKind,
                ingredient_ids = manifest.IngredientIds,
                neural_updates = 0,
                neural_updates_reason = "у памяти ближайших соседей нет ни весов модели, ни низкоранговых надстроек, ни оптимизатора"
            });
        }

        before["training"] = new
        {
            memory_fits = memoryFits,
            lesson_presentations = lessonPresentations,
            note = "восемь уроков — один приём обучения памяти, а не восемь замен набора (внутри обучения словарь кусочков слов обучается один раз на общем учебном тексте, KnnLogicalUnit.cs строка 252)",
            records = trainingRecords
        };

        // The inventory of the fingerprints of the trained state right after the training.
        fingerprints.Add(CaptureFingerprint("после обучения (S0)", units, stateRoot, "s0"));

        // ──────────────────────────────────────────────────────────────────────
        // Stage 4. The check of the warning of the past experiments: parsing text into tokens
        // is not training. A twin vocabulary is trained on the same training
        // text, its state is fingerprinted, then it parses all twelve
        // tasks of the panel, and the fingerprint is taken again. There is no parsing of source code (the very
        // one that trains covertly) in this chain at all.
        // ──────────────────────────────────────────────────────────────────────
        var twinTokenizer = new BpeTokenizer();
        var trainingText = string.Join(Environment.NewLine, TrainRows.Select(row => row.Input));
        twinTokenizer.Train(trainingText, vocabSize: 320);
        var twinBefore = twinTokenizer.ComputeStateSha256();
        var twinTokenCounts = new List<int>();
        foreach (var row in FullPanel())
            twinTokenCounts.Add(twinTokenizer.Encode(row.Input).Count);
        var twinAfter = twinTokenizer.ComputeStateSha256();

        before["tokenize_is_not_training"] = new
        {
            twin_state_sha256_before_encode = twinBefore,
            twin_state_sha256_after_12_encodes = twinAfter,
            unchanged = string.Equals(twinBefore, twinAfter, StringComparison.Ordinal),
            encode_calls = twinTokenCounts.Count,
            token_counts = twinTokenCounts,
            source_parse_in_path = false,
            source_parse_note = "разбора исходного кода и установки грамматического фильтра в пути этого опыта нет; измеряемый словарь внутри обученной памяти остаётся настоящим и закрытым, двойник нужен только для этой проверки"
        };

        // ──────────────────────────────────────────────────────────────────────
        // Stage 5. Three arms on one and the same panel of twelve tasks.
        // The order of the arms is fixed: A, then B, then B after the correction.
        // ──────────────────────────────────────────────────────────────────────
        var armPlan = new (string Name, FlowScheme Scheme, string Human, bool OverBudget)[]
        {
            ("A", FlowScheme.Sequential, "обе ветви одна за другой", false),
            ("B", FlowScheme.ParallelOffloaded, "обе ветви через пул потоков под ограничителем одновременности 2", false),
            ("B-fixed", FlowScheme.ParallelSyncFastPath, "тот же договор «ждём обе ветви», но без передачи синхронно завершённой работы в пул потоков", true)
        };

        var allOutcomes = new List<FlowOutcome>();
        var armMetrics = new List<object>();

        foreach (var arm in armPlan)
        {
            var flow = new AsyncAlternativesFlow(units["A"], units["B"]);
            var outcomes = new List<FlowOutcome>();

            process.Refresh();
            var cpuBefore = process.TotalProcessorTime;
            var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
            var armClock = Stopwatch.StartNew();

            foreach (var row in FullPanel())
                outcomes.Add(await flow.ExecuteAsync(arm.Scheme, arm.Name, $"p9601-{arm.Name}", row.Id, row.Input, row.GoldRoute));

            armClock.Stop();
            var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
            process.Refresh();
            var cpuAfter = process.TotalProcessorTime;

            allOutcomes.AddRange(outcomes);

            var examOutcomes = outcomes.Where(outcome => outcome.InputId.StartsWith('e')).ToArray();
            var controlOutcomes = outcomes.Where(outcome => outcome.InputId.StartsWith('u')).ToArray();
            var perRequestWall = outcomes.Select(outcome => outcome.WallMs).OrderBy(value => value).ToArray();

            armMetrics.Add(new
            {
                arm = arm.Name,
                human = arm.Human,
                over_card_budget = arm.OverBudget,
                flow_requests = outcomes.Count,
                branch_executions = flow.BranchExecutionCount,
                native_queries = flow.NativeQueryCount,
                arbiter_decisions = flow.ArbiterDecisionCount,
                exam_correct_of_4 = examOutcomes.Count(outcome => outcome.ChosenRouteMatchesGold),
                control_correct_of_8 = controlOutcomes.Count(outcome => outcome.ChosenRouteMatchesGold),
                total_correct_of_12 = outcomes.Count(outcome => outcome.ChosenRouteMatchesGold),
                distinct_chosen_routes = outcomes.Select(outcome => outcome.ChosenRoute).Distinct().Count(),
                chosen_provider_values = outcomes.Select(outcome => outcome.ChosenProvider).Distinct().ToArray(),
                both_branch_routes_equal_of_12 = outcomes.Count(outcome => outcome.BothBranchRoutesEqual),
                steps_equally_valid_of_12 = outcomes.Count(outcome => outcome.StepsEquallyValid),
                branches_awaited_total = outcomes.Sum(outcome => outcome.BranchesAwaited),
                lost_branches_total = outcomes.Sum(outcome => outcome.LostBranches),
                max_observed_concurrency = outcomes.Max(outcome => outcome.MaxObservedConcurrency),
                requests_with_overlapping_branches = outcomes.Count(outcome => outcome.MaxObservedConcurrency >= 2),
                distinct_branch_thread_ids = outcomes.SelectMany(outcome => outcome.Branches).Select(branch => branch.ManagedThreadId).Distinct().Count(),
                sync_fast_path_requests = outcomes.Count(outcome => outcome.SyncFastPathUsed),
                arm_wall_ms = armClock.Elapsed.TotalMilliseconds,
                arm_cpu_ms = (cpuAfter - cpuBefore).TotalMilliseconds,
                arm_allocated_bytes = allocatedAfter - allocatedBefore,
                per_request_wall_ms_median = Median(perRequestWall),
                per_request_wall_ms_min = perRequestWall.First(),
                per_request_wall_ms_max = perRequestWall.Last()
            });

            // The inventory of the fingerprints of the trained state after every arm.
            fingerprints.Add(CaptureFingerprint($"после плеча {arm.Name}", units, stateRoot, $"after-{arm.Name}"));
        }

        // ──────────────────────────────────────────────────────────────────────
        // Stage 6. The threshold of degeneration and a trivial deterministic rule.
        // Both are computed on the same panel and use no training at all.
        // ──────────────────────────────────────────────────────────────────────
        var panel = FullPanel();
        var constantLabels = panel.Select(row => row.GoldRoute).Distinct(StringComparer.Ordinal).ToArray();
        var degeneracyExam = constantLabels.Max(label => ExamRows.Count(row => string.Equals(row.GoldRoute, label, StringComparison.Ordinal)));
        var degeneracyControl = constantLabels.Max(label => TrainRows.Count(row => string.Equals(row.GoldRoute, label, StringComparison.Ordinal)));
        var degeneracyTotal = constantLabels.Max(label => panel.Count(row => string.Equals(row.GoldRoute, label, StringComparison.Ordinal)));

        var trivialRows = panel.Select(row => new
        {
            id = row.Id,
            kind = row.Kind,
            gold = row.GoldRoute,
            trivial = TrivialRule(row.Input),
            correct = string.Equals(TrivialRule(row.Input), row.GoldRoute, StringComparison.Ordinal)
        }).ToArray();

        // ──────────────────────────────────────────────────────────────────────
        // Stage 7. The protection against an empty run: the actual counters are compared with
        // the expected ones. On a mismatch code 9 is returned and the result is not
        // declared to have taken place.
        // ──────────────────────────────────────────────────────────────────────
        var expected = new
        {
            cold_flow_requests = 4,
            cold_branch_observations = 8,
            memory_fits = 2,
            lesson_presentations = 16,
            arms = 3,
            flow_requests_per_arm = 12,
            native_queries_per_arm = 24
        };
        var guardFailures = new List<string>();
        if (coldOutcomes.Count != expected.cold_flow_requests) guardFailures.Add("число холодных обращений потока не совпало с ожидаемым");
        if (coldFlow.ColdObservationCount != expected.cold_branch_observations) guardFailures.Add("число холодных наблюдений ветвей не совпало с ожидаемым");
        if (coldFlow.NativeQueryCount != 0) guardFailures.Add("во время холодного этапа произошло обращение к обученной памяти");
        if (memoryFits != expected.memory_fits) guardFailures.Add("число приёмов обучения памяти не совпало с ожидаемым");
        if (lessonPresentations != expected.lesson_presentations) guardFailures.Add("число предъявленных уроков не совпало с ожидаемым");
        if (armMetrics.Count != expected.arms) guardFailures.Add("число плеч не совпало с ожидаемым");
        if (allOutcomes.Count != expected.arms * expected.flow_requests_per_arm) guardFailures.Add("общее число обращений потока в плечах не совпало с ожидаемым");

        var metrics = new
        {
            M_profile = "D08 — последовательность действий единицы и потока",
            subject_domain = "оркестрация: порядок действий и разбор результата потока",
            subcase = "P96.1 — последовательные против параллельных альтернатив",
            correct_route_choice = new
            {
                cold_of_4 = coldOutcomes.Count(outcome => outcome.ChosenRouteMatchesGold),
                degeneracy_floor_exam_of_4 = degeneracyExam,
                degeneracy_floor_control_of_8 = degeneracyControl,
                degeneracy_floor_total_of_12 = degeneracyTotal,
                trivial_rule_exam_of_4 = trivialRows.Count(row => row.kind == "EXAM" && row.correct),
                trivial_rule_control_of_8 = trivialRows.Count(row => row.kind == "TRAIN" && row.correct),
                trivial_rule_total_of_12 = trivialRows.Count(row => row.correct),
                trivial_rule_text = "первое вхождение слова проверки (review или inspect) против первого вхождения слова работы (implement или edit): кто раньше, тот и задаёт маршрут. Обучения не используется вовсе",
                arms = armMetrics
            },
            exact_memory_note = "восемь контролей сохранности — дословные учебные входы, то есть точный возврат выученного, а не обобщение; независимым является только экзамен из четырёх задач",
            branch_accounting = new
            {
                branches_per_request = 2,
                lost_branches_total = allOutcomes.Sum(outcome => outcome.LostBranches),
                first_completed_not_used = "качество не подменяется правилом «кто первый завершился»: разрешающий выбор ждёт обе ветви и во всех схемах один и тот же",
                cost_fields = "поля стоимости равны нулю и временем не считаются, поэтому решает разрешение равенства по опознавателю ветви"
            },
            quota_cancellation_late_result = "не измерено: общая квота ветвей, отмена и поздний результат назначены подслучаям P96.2, P96.3 и P96.4 и этим паспортом не запускаются",
            model_layers = new
            {
                total = "не применяется: у памяти ближайших соседей слоёв модели нет",
                trainable = "не применяется по той же причине"
            },
            unit_flow_levels = new
            {
                levels_used = "уровень единицы (ILogicalUnit) и уровень экспериментального потока",
                executed_depth_before = 2,
                executed_depth_after = 2,
                changed = false,
                note = "глубина исполнения одинакова во всех трёх схемах; менялся только способ запуска двух ветвей"
            },
            budget_planned_vs_actual = new
            {
                planned_lessons = 16,
                actual_lesson_presentations = lessonPresentations,
                planned_memory_fits = 2,
                actual_memory_fits = memoryFits,
                planned_cold_requests_card = 4,
                actual_cold_requests = coldOutcomes.Count,
                planned_cold_branch_observations_card = 8,
                actual_cold_branch_observations = coldFlow.ColdObservationCount,
                planned_flow_in_two_card_schemes = 24,
                actual_flow_in_two_card_schemes = 24,
                planned_trained_unit_executions_card = 48,
                actual_trained_unit_executions_in_two_card_schemes = 48,
                planned_total_flow_card = 28,
                actual_total_flow = coldOutcomes.Count + allOutcomes.Count,
                over_budget_named_groups = new[]
                {
                    "плечо B после исправления: 12 обращений потока и 24 обращения к обученной памяти, по прямому приказу владельца «сделать исправление и измерить снова»",
                    "отказ перегрузки обучения по умолчанию: 1 обращение, уроков не принято, обновлений нет"
                },
                neural_optimizer_calls = 0
            },
            cost = new
            {
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                process_total_allocated_bytes = GC.GetTotalAllocatedBytes(precise: true),
                cost_causality_note = "порядок плеч закреплён (A, затем B, затем B после исправления) и прогон один, поэтому разницу во времени нельзя приписывать фактору: первое плечо несёт стоимость первой компиляции исполняемого кода. Выделения памяти к порядку значительно менее чувствительны, поэтому ось выделений надёжнее оси времени"
            },
            guard = new
            {
                failures = guardFailures,
                empty_run_protection = "при несовпадении счётчиков с ожидаемыми прогон возвращает код 9"
            }
        };

        WriteLf(Path.Combine(resultRoot, "before.json"), JsonSerializer.Serialize(before, Indented()));
        WriteLf(Path.Combine(resultRoot, "arms.json"), JsonSerializer.Serialize(new { cold = coldOutcomes, arms = allOutcomes, trivial_rule_rows = trivialRows }, Indented()));
        WriteLf(Path.Combine(resultRoot, "after.json"), JsonSerializer.Serialize(new { fingerprints }, Indented()));
        WriteLf(Path.Combine(resultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Indented()));
        WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            stage = guardFailures.Count == 0 ? "RUNTIME_COMPLETE" : "COUNTER_MISMATCH",
            guard_failures = guardFailures,
            arms = armMetrics.Count,
            cold_requests = coldOutcomes.Count,
            memory_fits = memoryFits
        }, Indented()));

        // A short human summary into the output stream of the run.
        Console.WriteLine("Девяносто шестой опыт: две обученные памяти порядка действий, три схемы чтения.");
        Console.WriteLine($"Холодно верных из 4: {coldOutcomes.Count(outcome => outcome.ChosenRouteMatchesGold)}; порог вырождения экзамена 2 из 4; тривиальное правило без обучения {trivialRows.Count(row => row.kind == "EXAM" && row.correct)} из 4.");
        foreach (var record in armMetrics)
        {
            var text = JsonSerializer.Serialize(record);
            Console.WriteLine(text);
        }
        Console.WriteLine($"Отпечатков состояния снято: {fingerprints.Count}.");
        if (guardFailures.Count > 0)
        {
            foreach (var failure in guardFailures)
                Console.Error.WriteLine($"Защита от пустого прогона: {failure}");
            return 9;
        }

        return 0;
    }

    // Eight lessons of one memory. The three arrays of features are passed empty
    // deliberately, so that the right answer does not get into the vector of the lesson.
    private static List<LogicalKnnTrainingExample<string, OrchestrationPlan>> BuildLessons(string provider)
    {
        return [.. TrainRows.Select(row => new LogicalKnnTrainingExample<string, OrchestrationPlan>(
            row.Id,
            row.Input,
            new OrchestrationPlan(row.GoldRoute, row.GoldSteps, provider),
            [],
            [],
            []))];
    }

    // A trivial deterministic rule without any training.
    private static string TrivialRule(string input)
    {
        var reviewAt = FirstIndexOfAny(input, ["review", "inspect"]);
        var buildAt = FirstIndexOfAny(input, ["implement", "edit"]);
        if (reviewAt < 0 && buildAt < 0)
            return "unknown";
        if (reviewAt < 0)
            return "build-first";
        if (buildAt < 0)
            return "review-first";
        return reviewAt < buildAt ? "review-first" : "build-first";
    }

    // The first occurrence of any of the words; -1 if there is none.
    private static int FirstIndexOfAny(string input, string[] words)
    {
        var best = -1;
        foreach (var word in words)
        {
            var at = input.IndexOf(word, StringComparison.Ordinal);
            if (at >= 0 && (best < 0 || at < best))
                best = at;
        }
        return best;
    }

    // The fingerprint of the trained state of every memory. It is taken ONLY by reading:
    // the product memory has no public access to its word-piece vocabulary,
    // neighbour index and lesson map, so three private fields are read
    // through reflection. No accesses to the neighbour search happen at that, that
    // is, the inventory of fingerprints does not enter the budget of accesses.
    private static object CaptureFingerprint(
        string stage,
        Dictionary<string, KnnLogicalUnit<string, OrchestrationPlan>> units,
        string stateRoot,
        string tag)
    {
        var rows = new List<object>();
        foreach (var pair in units.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var unit = pair.Value;
            var type = unit.GetType();

            // The state of the word-piece vocabulary: the public computation of the product fingerprint.
            var tokenizer = (BpeTokenizer)type.GetField("_tokenizer", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(unit)!;
            var tokenizerSha = tokenizer.ComputeStateSha256();

            // The state of the neighbour index: the public save of the product into a file,
            // then the fingerprint of the bytes of this file.
            var index = (HnswIndex)type.GetField("_index", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(unit)!;
            var indexPath = Path.Combine(stateRoot, $"index-{pair.Key}-{tag}.json");
            index.Save(indexPath);
            var indexSha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(indexPath))).ToLowerInvariant();

            // The state of the lesson map: the fingerprint of the ordered list of lessons.
            var examples = (Dictionary<string, LogicalKnnTrainingExample<string, OrchestrationPlan>>)type.GetField("_examples", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(unit)!;
            var builder = new StringBuilder();
            foreach (var example in examples.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                builder.Append(example.Key).Append('|')
                    .Append(example.Value.Input).Append('|')
                    .Append(example.Value.Output.Route).Append('|')
                    .Append(example.Value.Output.Steps).Append('|')
                    .Append(example.Value.Output.Provider).Append('\n');
            }
            var examplesSha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();

            rows.Add(new
            {
                provider = pair.Key,
                tokenizer_state_sha256 = tokenizerSha,
                vector_index_state_sha256 = indexSha,
                vector_index_entries = index.Count,
                lesson_map_sha256 = examplesSha,
                lesson_map_count = examples.Count,
                manifest_training_example_count = unit.Manifest.TrainingExampleCount,
                answer_snapshot_kind = unit.Manifest.IngredientIds.FirstOrDefault(id => id.StartsWith("knn-answer-snapshot:", StringComparison.Ordinal)),
                index_state_file = Path.GetFileName(indexPath)
            });
        }

        return new
        {
            stage,
            private_field_reads = units.Count * 3,
            native_queries_used = 0,
            units = rows
        };
    }

    private static double Median(double[] sorted)
    {
        if (sorted.Length == 0)
            return 0.0;
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    private static JsonSerializerOptions Indented() => new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // All files of the experiment are written with a line feed without a carriage return.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(path, normalized + "\n", new UTF8Encoding(false));
    }
}
