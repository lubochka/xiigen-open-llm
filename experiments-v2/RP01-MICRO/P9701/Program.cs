// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The execution point of the ninety-seventh experiment (passport P97-PRIMARY-01, subcase
// "update of a higher-order relation", P97.1 in the card; the check profile
// "sequence of the actions of the unit and the flow", the subject topic is orchestration).
//
// The order of the stages is fixed and recorded in the raw data, because the order influences
// the time:
//   the named observation of the refusal of the answer ownership policy ->
//   the real training of the initial state ->
//   the inventory of fingerprints ->
//   one feedback and a real repeated training ->
//   the inventory of fingerprints ->
//   the check "parsing text into tokens does not train" ->
//   arm A over the panel -> inventory ->
//   arm B over the panel -> inventory ->
//   two attempts with an unlawful graph ->
//   the arm after the correction (above the budget of the card) -> inventory ->
//   the measurement of the separability of the classes ->
//   the threshold of degeneration and a trivial rule without training.
//
// Only the sequence of calls is carried over from the product as a copy; the file and the lines
// of every source are named in the inventory of fingerprints next to the results.

namespace P9701Experiment;

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

// One task of the panel: the identifier, the kind, the class of the task, the payload,
// the instance of the graph and the right final value in the receiver.
internal sealed record PanelRow(
    string RowId,
    string Kind,
    string TaskClass,
    string Payload,
    GraphRegistry Registry,
    string GoldSinkValue);

internal static class Program
{
    // Two frozen motifs. The canonical signatures are computed from the roles, so
    // renaming the nodes does not change them.
    private static readonly Motif M1 = new("M1", ["Validate", "Transform"]);
    private static readonly Motif M2 = new("M2", ["Validate", "Persist"]);
    private static readonly Motif[] LawfulMotifs = [M1, M2];

    // An unlawful declaration: the save stands as a separate motif without
    // a preceding check. It is rejected before the memory and before the units.
    private static readonly Motif[] UnlawfulMotifs = [new("MX", ["Persist"]), new("MY", ["Validate"])];

    // The instance of the graph on which the training went: the original identifiers of the nodes.
    private static readonly GraphRegistry RegistryTrain =
        new("r0-train", "node-validate", "node-transform", "node-persist");

    // Two renamings for the exam: the same role topology, other identifiers.
    private static readonly GraphRegistry RegistryRenameOne =
        new("r1-rename", "n-7f1-check", "n-7f2-lower", "n-7f3-store");
    private static readonly GraphRegistry RegistryRenameTwo =
        new("r2-rename", "alpha-guard", "beta-fold", "gamma-sink");

    // Two classes of tasks of the subject topic "orchestration of a normalization before a save".
    private const string ClassNormalizeFirst = "normalize-before-store";
    private const string ClassRawFirst = "raw-before-normalize";

    // The initial relation: both classes choose "save first". For the class
    // "normalize before the save" this is an error, for the second it is right.
    private static readonly string[] OrderPersistFirst = ["M2", "M1"];
    private static readonly string[] OrderTransformFirst = ["M1", "M2"];

    private static async Task<int> Main(string[] args)
    {
        var resultRoot = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results/attempt-0001");
        Directory.CreateDirectory(resultRoot);
        var stateRoot = Path.Combine(resultRoot, "state");
        Directory.CreateDirectory(stateRoot);

        var process = Process.GetCurrentProcess();
        var before = new Dictionary<string, object?>();
        var fingerprints = new List<object>();
        var allOutcomes = new List<MotifFlowOutcome>();
        var armMetrics = new List<object>();
        var allReceipts = new Dictionary<string, object>();

        // ──────────────────────────────────────────────────────────────────────
        // Stage 1. The observation named above the budget: the default overload of the training
        // must refuse for a record answer with an array inside. The refusal
        // happens before the lessons are read, before the word-piece vocabulary and before the neighbour
        // index (IKnnAnswerSnapshot.cs lines 232-248), so it trains
        // nothing and costs nothing. This is the proof that the policy
        // of owning the answer is chosen by the requirement of the product and not by taste.
        // ──────────────────────────────────────────────────────────────────────
        var seedStore = BuildFeedbackStore(OrderPersistFirst, OrderPersistFirst);
        var defaultPolicyProbe = KnnLogicalUnit<MotifRequest, OrderedMotifIds>.Train(
            "p9701-default-policy-probe",
            "higher-order-motif-order-reader",
            "orchestration",
            seedStore.BuildCorpus(false, []),
            SelectLearningTextWithSignatures);

        before["default_policy_probe"] = new
        {
            counted_as = "наблюдение сверх бюджета, названная группа; уроков не принято, обновлений нет",
            answer_type = typeof(OrderedMotifIds).FullName,
            succeeded = defaultPolicyProbe.IsSuccess,
            error_code = defaultPolicyProbe.ErrorCode,
            error_message = defaultPolicyProbe.ErrorMessage,
            note = "ответ памяти — запись с массивом опознавателей мотивов внутри; закрытый перечень заведомо неизменяемых типов её не содержит, поэтому политика владения ответом передаётся явно"
        };

        // The policy of owning the answer: a new top-level object and a copy of the nested
        // array. The same policy is fixed in the owner of the model and acts
        // both at the acceptance of a lesson and at every output of an answer.
        var ownership = KnnAnswerSnapshot.FromCopy<OrderedMotifIds>(
            answer => new OrderedMotifIds([.. answer.MotifIds]));

        // ──────────────────────────────────────────────────────────────────────
        // Stage 2. The real training of the initial state: one acceptance of training
        // of the memory on a set of two rows. Inside one call the product trains
        // the word-piece vocabulary on the training text and builds the neighbour index.
        // ──────────────────────────────────────────────────────────────────────
        var trainingRecords = new List<object>();
        var memoryFits = 0;
        var lessonPresentations = 0;

        var storeS0 = BuildFeedbackStore(OrderPersistFirst, OrderPersistFirst);
        var trainedS0 = TrainMemory("s0", storeS0, false, ownership, trainingRecords, ref memoryFits, ref lessonPresentations);
        if (trainedS0 is null)
        {
            WriteFailure(resultRoot, "TRAINING_FAILED", "s0");
            return 7;
        }

        fingerprints.Add(CaptureFingerprint("после обучения начального состояния (S0)", "s0", trainedS0, stateRoot, false));

        // ──────────────────────────────────────────────────────────────────────
        // Stage 3. One feedback and a real repeated training. Exactly
        // one answer changes: for the class "normalize before the save" the order
        // becomes "transform first". The second class is not touched.
        // ──────────────────────────────────────────────────────────────────────
        var storeS1 = BuildFeedbackStore(OrderPersistFirst, OrderPersistFirst);
        storeS1.ApplyOneFeedback(ClassNormalizeFirst, OrderTransformFirst);
        var trainedS1 = TrainMemory("s1", storeS1, false, ownership, trainingRecords, ref memoryFits, ref lessonPresentations);
        if (trainedS1 is null)
        {
            WriteFailure(resultRoot, "TRAINING_FAILED", "s1");
            return 7;
        }

        fingerprints.Add(CaptureFingerprint("после одной обратной связи и повторного обучения (S1)", "s1", trainedS1, stateRoot, false));

        before["training"] = new
        {
            memory_fits_card_budget = 2,
            memory_fits_including_fix_arm = "посчитано ниже после плеча исправления",
            lesson_presentations_so_far = lessonPresentations,
            feedback_applied_count = storeS1.FeedbackCount,
            feedback_changed_task_class = ClassNormalizeFirst,
            feedback_new_order = storeS1.CurrentOrder(ClassNormalizeFirst),
            untouched_task_class = ClassRawFirst,
            untouched_order = storeS1.CurrentOrder(ClassRawFirst),
            note = "две строки набора — один приём обучения памяти, а не две замены набора: словарь кусочков слов обучается один раз на общем учебном тексте (KnnLogicalUnit.cs строка 252)",
            records = trainingRecords
        };

        // ──────────────────────────────────────────────────────────────────────
        // Stage 4. The check of the warning of the past experiments: parsing text into tokens
        // is not training. A twin vocabulary is trained on the same training
        // text, its state is fingerprinted, then it parses all tasks
        // of the panel, and the fingerprint is taken again. There is no parsing of source code in this
        // chain at all.
        // ──────────────────────────────────────────────────────────────────────
        var panel = BuildPanel();
        var twinTokenizer = new BpeTokenizer();
        var trainingText = string.Join(
            Environment.NewLine,
            storeS0.BuildCorpus(false, []).Select(row => SelectLearningTextWithSignatures(row.Input)));
        twinTokenizer.Train(trainingText, vocabSize: 320);
        var twinBefore = twinTokenizer.ComputeStateSha256();
        var twinTokenCounts = new List<int>();
        foreach (var row in panel)
            twinTokenCounts.Add(twinTokenizer.Encode(SelectLearningTextWithSignatures(RequestFor(row))).Count);
        var twinAfter = twinTokenizer.ComputeStateSha256();

        before["tokenize_is_not_training"] = new
        {
            twin_state_sha256_before_encode = twinBefore,
            twin_state_sha256_after_encodes = twinAfter,
            unchanged = string.Equals(twinBefore, twinAfter, StringComparison.Ordinal),
            encode_calls = twinTokenCounts.Count,
            token_counts = twinTokenCounts,
            distinct_learning_texts_in_panel = panel
                .Select(row => SelectLearningTextWithSignatures(RequestFor(row)))
                .Distinct(StringComparer.Ordinal)
                .Count(),
            source_parse_in_path = false,
            source_parse_note = "разбора исходного кода и установки грамматического фильтра в пути этого опыта нет; измеряемый словарь внутри обученной памяти остаётся настоящим и закрытым, двойник нужен только для этой проверки",
            encode_reads_only_note = "BpeTokenizer.Encode (строки 125-136) только читает таблицу слияний: присваиваний в словарь в этом пути нет"
        };

        // ──────────────────────────────────────────────────────────────────────
        // Stage 5. Three arms on one and the same panel of ten tasks.
        // The order of the arms is fixed: A, then B, then the arm after the correction.
        // ──────────────────────────────────────────────────────────────────────
        var armPlan = new (string Name, string Human, KnnLogicalUnit<MotifRequest, OrderedMotifIds> Memory, MotifFeedbackStore Store, bool UsePredicates, bool OverBudget)[]
        {
            ("A", "начальное обученное состояние: оба класса задач выбирают «сначала сохранить»", trainedS0, storeS0, false, false),
            ("B", "после одной обратной связи: класс «нормализовать до сохранения» выбирает «сначала преобразовать»", trainedS1, storeS1, false, false)
        };

        foreach (var arm in armPlan)
            armMetrics.Add(await RunArm(arm.Name, arm.Human, arm.Memory, arm.Store, arm.UsePredicates, arm.OverBudget, panel, allOutcomes, allReceipts, process));

        fingerprints.Add(CaptureFingerprint("после плеча A", "after-A", trainedS0, stateRoot, false));
        fingerprints.Add(CaptureFingerprint("после плеча B", "after-B", trainedS1, stateRoot, false));

        // ──────────────────────────────────────────────────────────────────────
        // Stage 6. Two attempts with an unlawful graph: the save step is declared without
        // a preceding check. Both must be rejected BEFORE an access to the
        // trained memory and BEFORE any call of a unit, by the same lower-order check
        // in both arms.
        // ──────────────────────────────────────────────────────────────────────
        var unlawfulOutcomes = new List<MotifFlowOutcome>();
        foreach (var arm in armPlan)
        {
            var sink = new PersistSink();
            var receipts = new MotifReceiptStore();
            var units = BuildUnits(sink);
            var flow = new MotifFlow(arm.Memory, UnlawfulMotifs, [], receipts, sink, units);
            var row = new PanelRow($"x-{arm.Name}", "UNLAWFUL", ClassNormalizeFirst, "Cedar", RegistryRenameOne, "не применяется: попытка должна быть отвергнута");
            unlawfulOutcomes.Add(await RunRow(arm.Name, flow, row, arm.Store, sink, receipts, units));
        }

        // ──────────────────────────────────────────────────────────────────────
        // Stage 7. The arm after the correction, above the budget of the card and by the direct
        // order of the owner "make a correction of what the experiment found and measure
        // again". The correction: the constant canonical signatures of the motifs go
        // from the text of the request to the feature level of the vector, which until now
        // stayed empty; only the class of the task stays in the text.
        // ──────────────────────────────────────────────────────────────────────
        var signatures = new[] { M1.CanonicalSignature, M2.CanonicalSignature };
        var storeS2 = BuildFeedbackStore(OrderPersistFirst, OrderPersistFirst);
        storeS2.ApplyOneFeedback(ClassNormalizeFirst, OrderTransformFirst);
        var trainedS2 = TrainMemory("s2-fixed", storeS2, true, ownership, trainingRecords, ref memoryFits, ref lessonPresentations);
        if (trainedS2 is null)
        {
            WriteFailure(resultRoot, "TRAINING_FAILED", "s2-fixed");
            return 7;
        }

        fingerprints.Add(CaptureFingerprint("после обучения плеча с исправлением (S2)", "s2-fixed", trainedS2, stateRoot, true));
        armMetrics.Add(await RunArm(
            "B-fixed",
            "то же отношение, что в плече B, но постоянные подписи мотивов перенесены из текста в признаковый уровень вектора",
            trainedS2,
            storeS2,
            true,
            true,
            panel,
            allOutcomes,
            allReceipts,
            process));
        fingerprints.Add(CaptureFingerprint("после плеча с исправлением", "after-B-fixed", trainedS2, stateRoot, true));

        // ──────────────────────────────────────────────────────────────────────
        // Stage 8. The separability of the two classes of tasks. The vector is built by the product itself:
        // its private static computation of the vector is called through reflection
        // so as NOT to copy the algorithm. No accesses to the neighbour search
        // happen at that, this measurement does not enter the budget of accesses.
        // ──────────────────────────────────────────────────────────────────────
        var separation = new List<object>();
        foreach (var (tag, memory, usePredicates) in new[]
                 {
                     ("s0", trainedS0, false),
                     ("s1", trainedS1, false),
                     ("s2-fixed", trainedS2, true)
                 })
        {
            var tokenizer = ReadPrivateField<BpeTokenizer>(memory, "_tokenizer");
            string[] predicates = usePredicates ? signatures : [];
            var selector = usePredicates
                ? (Func<MotifRequest, string>)SelectLearningTextTaskClassOnly
                : SelectLearningTextWithSignatures;

            var vectorNormalize = ProductVectorize(tokenizer, selector(TrainRequest(ClassNormalizeFirst)), predicates, 64);
            var vectorRaw = ProductVectorize(tokenizer, selector(TrainRequest(ClassRawFirst)), predicates, 64);

            separation.Add(new
            {
                state = tag,
                motif_signatures_in_text = !usePredicates,
                motif_signatures_in_predicate_tier = usePredicates,
                learning_text_normalize_class = selector(TrainRequest(ClassNormalizeFirst)),
                learning_text_raw_class = selector(TrainRequest(ClassRawFirst)),
                cosine_between_two_class_vectors = Math.Round(Cosine(vectorNormalize, vectorRaw), 6),
                nonzero_coordinates_normalize_class = vectorNormalize.Count(value => value != 0.0f),
                nonzero_coordinates_raw_class = vectorRaw.Count(value => value != 0.0f),
                total_coordinates = vectorNormalize.Length,
                token_tier_coordinates = 32,
                predicate_tier_coordinates = 32,
                method_note = "вектор посчитан закрытым статическим расчётом самого продукта (KnnLogicalUnit.cs строки 454-488), вызванным через отражение; алгоритм не копировался"
            });
        }

        // ──────────────────────────────────────────────────────────────────────
        // Stage 9. The threshold of degeneration and a trivial deterministic rule.
        // Both are computed on the same panel and use no training at all.
        // ──────────────────────────────────────────────────────────────────────
        var examRows = panel.Where(row => row.Kind == "EXAM").ToArray();
        var controlRows = panel.Where(row => row.Kind == "CONTROL").ToArray();

        var constantOrders = new[] { OrderTransformFirst, OrderPersistFirst };
        var degeneracyOrderExam = constantOrders.Max(order => examRows.Count(row => SinkFor(row.Payload, order) == row.GoldSinkValue));
        var degeneracyOrderControl = constantOrders.Max(order => controlRows.Count(row => SinkFor(row.Payload, order) == row.GoldSinkValue));
        var constantValues = panel.Select(row => row.GoldSinkValue).Distinct(StringComparer.Ordinal).ToArray();
        var degeneracyValueExam = constantValues.Max(value => examRows.Count(row => row.GoldSinkValue == value));
        var degeneracyValueControl = constantValues.Max(value => controlRows.Count(row => row.GoldSinkValue == value));

        var trivialRows = panel.Select(row =>
        {
            var order = TrivialRule(row.TaskClass);
            var sink = SinkFor(row.Payload, order);
            return new
            {
                id = row.RowId,
                kind = row.Kind,
                task_class = row.TaskClass,
                gold_sink = row.GoldSinkValue,
                trivial_order = string.Join(",", order),
                trivial_sink = sink,
                correct = sink == row.GoldSinkValue
            };
        }).ToArray();

        // ──────────────────────────────────────────────────────────────────────
        // Stage 10. The protection against an empty run: the actual counters are compared with
        // the expected ones. On a mismatch code 9 is returned and the result is not
        // declared to have taken place.
        // ──────────────────────────────────────────────────────────────────────
        var guardFailures = new List<string>();
        if (memoryFits != 3) guardFailures.Add($"число приёмов обучения памяти {memoryFits}, ожидалось 3 (два по бюджету карточки и одно для плеча с исправлением)");
        if (lessonPresentations != 6) guardFailures.Add($"число предъявленных уроков {lessonPresentations}, ожидалось 6");
        if (armMetrics.Count != 3) guardFailures.Add($"число плеч {armMetrics.Count}, ожидалось 3");
        if (allOutcomes.Count != 30) guardFailures.Add($"обращений потока по панели {allOutcomes.Count}, ожидалось 30");
        if (unlawfulOutcomes.Count != 2) guardFailures.Add($"попыток с незаконным графом {unlawfulOutcomes.Count}, ожидалось 2");
        if (unlawfulOutcomes.Any(outcome => outcome.NativeQueries != 0)) guardFailures.Add("незаконная попытка обратилась к обученной памяти");
        if (unlawfulOutcomes.Any(outcome => outcome.NodeExecutions != 0)) guardFailures.Add("незаконная попытка исполнила узел графа");
        if (allOutcomes.Any(outcome => outcome.NodeExecutions != 4)) guardFailures.Add("законная попытка исполнила не четыре узла");
        if (defaultPolicyProbe.IsSuccess) guardFailures.Add("перегрузка обучения по умолчанию приняла ответ-запись, хотя обязана была отказать");

        var metrics = new
        {
            M_profile = "D08 — последовательность действий единицы и потока",
            subject_domain = "оркестрация: нормализация перед сохранением",
            subcase = "P97.1 — обновление отношения высших порядков",
            single_factor = "содержимое карты уроков обученной памяти: ответ для класса задачи «нормализовать до сохранения». Данные, учебный текст, ширина вектора, число соседей, порог уверенности, реализации единиц, топология графа и панель совпадают во всех плечах, кроме названного плеча с исправлением, где отдельно и явно меняется представление входа",
            final_sink_correctness = new
            {
                degeneracy_floor_order_exam_of_8 = degeneracyOrderExam,
                degeneracy_floor_order_control_of_2 = degeneracyOrderControl,
                degeneracy_floor_value_exam_of_8 = degeneracyValueExam,
                degeneracy_floor_value_control_of_2 = degeneracyValueControl,
                degeneracy_floor_order_text = "лучший постоянный порядок мотивов на той же панели, без всякого обучения",
                degeneracy_floor_value_text = "лучший постоянный конечный ответ на той же панели, без всякого обучения",
                trivial_rule_exam_of_8 = trivialRows.Count(row => row.kind == "EXAM" && row.correct),
                trivial_rule_control_of_2 = trivialRows.Count(row => row.kind == "CONTROL" && row.correct),
                trivial_rule_total_of_10 = trivialRows.Count(row => row.correct),
                trivial_rule_text = "если класс задачи начинается со слова normalize — порядок «сначала преобразовать», иначе «сначала сохранить». Обучения не используется вовсе; это оценка правила, а не исполнение потока",
                arms = armMetrics
            },
            cold_observation = "не назначено этим паспортом: холодного наблюдения до обучения в бюджете карточки нет, поэтому оно не выполнялось",
            checkpoint_export_import = "не измерено: выгрузка и загрузка обученного состояния назначены подслучаю P97.3 и этим паспортом не запускаются",
            renaming_invariance = new
            {
                note = "для каждой пары «класс задачи и полезная нагрузка» два переименования узлов обязаны дать один и тот же выученный порядок и одно и то же конечное значение",
                pairs_per_arm = 4,
                arms = armMetrics.Count
            },
            class_separation = separation,
            unlawful_graph = new
            {
                attempts = unlawfulOutcomes.Count,
                rejected_before_memory_and_units = unlawfulOutcomes.All(outcome => outcome is { NativeQueries: 0, NodeExecutions: 0 }),
                reject_codes = unlawfulOutcomes.Select(outcome => outcome.RejectCode).Distinct().ToArray(),
                guard_is_identical_in_both_arms = unlawfulOutcomes.Select(outcome => outcome.RejectCode).Distinct().Count() == 1,
                confidence_floor_is_not_a_gate = "порог уверенности продукта отклонений не делает: он только добавляет предупреждение (KnnLogicalUnit.cs строки 392-394). Незаконный граф отвергает жёсткая проверка порядка ролей, а не обученный вес",
                hard_gate_does_not_predetermine_contrast = "в обоих законных порядках у каждого сохранения уже есть предшествующая проверка внутри своего мотива, поэтому проверка законности двух плеч не различает"
            },
            model_layers = new
            {
                total = "не применяется: у памяти ближайших соседей слоёв модели нет",
                trainable = "не применяется по той же причине",
                neural_updates = 0,
                neural_updates_reason = "у памяти ближайших соседей нет ни весов модели, ни низкоранговых надстроек, ни оптимизатора"
            },
            unit_flow_levels = new
            {
                levels_used = "уровень единицы (ILogicalUnit), типизированный уровень узла графа (IDynamicGraphNode) и уровень потока (ILogicalFlow)",
                executed_depth_before = 4,
                executed_depth_after = 4,
                changed = false,
                note = "глубина исполнения четыре узла во всех плечах; менялось только содержимое карты уроков"
            },
            budget_planned_vs_actual = new
            {
                planned_memory_fits_card = 2,
                planned_lesson_presentations_card = 4,
                planned_flow_runs_on_panel_card = 20,
                planned_native_queries_card = 20,
                planned_unit_calls_card = 80,
                planned_unlawful_attempts_card = 2,
                planned_total_flow_attempts_card = 22,
                actual_memory_fits = memoryFits,
                actual_lesson_presentations = lessonPresentations,
                actual_flow_runs_on_panel = allOutcomes.Count,
                actual_native_queries = allOutcomes.Sum(outcome => outcome.NativeQueries),
                actual_unit_calls = allOutcomes.Sum(outcome => outcome.NodeExecutions),
                actual_unlawful_attempts = unlawfulOutcomes.Count,
                actual_total_flow_attempts = allOutcomes.Count + unlawfulOutcomes.Count,
                over_budget_named_groups = new[]
                {
                    "плечо после исправления: одно обучение памяти, два предъявления уроков, десять обращений потока, десять обращений к обученной памяти и сорок вызовов единиц, по прямому приказу владельца «сделай исправление и измерь снова»",
                    "отказ перегрузки обучения по умолчанию: одно обращение, уроков не принято, обновлений нет",
                    "измерение разделимости классов: обращений к поиску соседа нет, вектор посчитан закрытым расчётом продукта через отражение"
                },
                optimizer_calls = 0
            },
            cost = new
            {
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                process_total_allocated_bytes = GC.GetTotalAllocatedBytes(precise: true),
                cost_causality_note = "порядок плеч закреплён (A, затем B, затем плечо с исправлением) и прогон один, поэтому разницу во времени нельзя приписывать фактору: первое плечо несёт стоимость первой компиляции исполняемого кода. Ось выделений памяти к порядку значительно менее чувствительна, чем ось времени"
            },
            guard = new
            {
                failures = guardFailures,
                empty_run_protection = "при несовпадении счётчиков с ожидаемыми прогон возвращает код 9"
            }
        };

        WriteLf(Path.Combine(resultRoot, "before.json"), JsonSerializer.Serialize(before, Indented()));
        WriteLf(Path.Combine(resultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            panel,
            arms = allOutcomes,
            unlawful_attempts = unlawfulOutcomes,
            trivial_rule_rows = trivialRows,
            receipts = allReceipts
        }, Indented()));
        WriteLf(Path.Combine(resultRoot, "after.json"), JsonSerializer.Serialize(new { fingerprints }, Indented()));
        WriteLf(Path.Combine(resultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, Indented()));
        WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            stage = guardFailures.Count == 0 ? "RUNTIME_COMPLETE" : "COUNTER_MISMATCH",
            guard_failures = guardFailures,
            arms = armMetrics.Count,
            memory_fits = memoryFits,
            flow_runs_on_panel = allOutcomes.Count,
            unlawful_attempts = unlawfulOutcomes.Count
        }, Indented()));

        // A short human summary into the output stream of the run.
        Console.WriteLine("Девяносто седьмой опыт: обучаемая композиция графа высших порядков.");
        Console.WriteLine($"Порог вырождения экзамена по порядку {degeneracyOrderExam} из 8; по конечному значению {degeneracyValueExam} из 8; тривиальное правило без обучения {trivialRows.Count(row => row.kind == "EXAM" && row.correct)} из 8.");
        foreach (var record in armMetrics)
            Console.WriteLine(JsonSerializer.Serialize(record, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        foreach (var record in separation)
            Console.WriteLine(JsonSerializer.Serialize(record, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Console.WriteLine($"Отпечатков состояния снято: {fingerprints.Count}. Незаконных попыток отвергнуто: {unlawfulOutcomes.Count}.");

        if (guardFailures.Count > 0)
        {
            foreach (var failure in guardFailures)
                Console.Error.WriteLine($"Защита от пустого прогона: {failure}");
            return 9;
        }

        return 0;
    }

    // ── The panel, the requests, the rules ───────────────────────────────────

    // The full panel of one arm: eight exams and two preservation controls.
    private static PanelRow[] BuildPanel() =>
    [
        new("e1", "EXAM", ClassNormalizeFirst, "Cedar", RegistryRenameOne, "cedar"),
        new("e2", "EXAM", ClassNormalizeFirst, "Cedar", RegistryRenameTwo, "cedar"),
        new("e3", "EXAM", ClassNormalizeFirst, "PINE", RegistryRenameOne, "pine"),
        new("e4", "EXAM", ClassNormalizeFirst, "PINE", RegistryRenameTwo, "pine"),
        new("e5", "EXAM", ClassRawFirst, "Cedar", RegistryRenameOne, "Cedar"),
        new("e6", "EXAM", ClassRawFirst, "Cedar", RegistryRenameTwo, "Cedar"),
        new("e7", "EXAM", ClassRawFirst, "PINE", RegistryRenameOne, "PINE"),
        new("e8", "EXAM", ClassRawFirst, "PINE", RegistryRenameTwo, "PINE"),
        new("c1", "CONTROL", ClassNormalizeFirst, "ABC", RegistryTrain, "abc"),
        new("c2", "CONTROL", ClassRawFirst, "ABC", RegistryTrain, "ABC")
    ];

    // The request for a row of the panel.
    private static MotifRequest RequestFor(PanelRow row) => new(row.TaskClass, row.Payload, row.Registry);

    // The training request of one class of the task: the original instance of the graph and the payload ABC.
    private static MotifRequest TrainRequest(string taskClass) => new(taskClass, "ABC", RegistryTrain);

    // The choice of the training text by the passport: the class of the task and two canonical signatures
    // of the motifs. The payload and the identifiers of the nodes do not enter the text at all.
    private static string SelectLearningTextWithSignatures(MotifRequest request) =>
        $"{request.TaskClass}|{M1.CanonicalSignature}|{M2.CanonicalSignature}";

    // The choice of the training text of the arm with the correction: only the class of the task.
    private static string SelectLearningTextTaskClassOnly(MotifRequest request) => request.TaskClass;

    // A trivial deterministic rule without any training.
    private static string[] TrivialRule(string taskClass) =>
        taskClass.StartsWith("normalize", StringComparison.Ordinal) ? OrderTransformFirst : OrderPersistFirst;

    // Which value will be in the receiver with the given order of the motifs. This is
    // an evaluation of the rule and not an execution of the flow: motif M1 transforms the value,
    // motif M2 saves the current value.
    private static string SinkFor(string payload, string[] order)
    {
        var value = payload;
        string? sink = null;
        foreach (var motifId in order)
        {
            if (motifId == "M1")
                value = value.ToLowerInvariant();
            else if (motifId == "M2")
                sink = value;
        }

        return sink ?? "none";
    }

    // ── Training and execution ────────────────────────────────────────────────

    // The store of the feedback with a given initial relation.
    private static MotifFeedbackStore BuildFeedbackStore(string[] normalizeOrder, string[] rawOrder) =>
        new(
            [ClassNormalizeFirst, ClassRawFirst],
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [ClassNormalizeFirst] = normalizeOrder,
                [ClassRawFirst] = rawOrder
            },
            new Dictionary<string, MotifRequest>(StringComparer.Ordinal)
            {
                [ClassNormalizeFirst] = TrainRequest(ClassNormalizeFirst),
                [ClassRawFirst] = TrainRequest(ClassRawFirst)
            });

    // One acceptance of the real training of the memory: inside one call the product
    // trains the word-piece vocabulary and builds the neighbour index.
    private static KnnLogicalUnit<MotifRequest, OrderedMotifIds>? TrainMemory(
        string tag,
        MotifFeedbackStore store,
        bool usePredicates,
        IKnnAnswerSnapshot<OrderedMotifIds> ownership,
        List<object> records,
        ref int memoryFits,
        ref int lessonPresentations)
    {
        var signatures = new[] { M1.CanonicalSignature, M2.CanonicalSignature };
        var lessons = store.BuildCorpus(usePredicates, signatures);
        var selector = usePredicates
            ? (Func<MotifRequest, string>)SelectLearningTextTaskClassOnly
            : SelectLearningTextWithSignatures;

        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var clock = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<MotifRequest, OrderedMotifIds>.Train(
            "p9701-motif-order-memory",
            "higher-order-motif-order-reader",
            "orchestration",
            lessons,
            selector,
            ownership,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.70);
        clock.Stop();
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);

        if (!trained.IsSuccess)
        {
            records.Add(new { state = tag, succeeded = false, error_code = trained.ErrorCode, error_message = trained.ErrorMessage });
            return null;
        }

        memoryFits++;
        lessonPresentations += lessons.Count;

        var manifest = trained.Value!.Manifest;
        records.Add(new
        {
            state = tag,
            succeeded = true,
            over_card_budget = tag == "s2-fixed",
            lessons = lessons.Count,
            lesson_rows = lessons.Select(lesson => new
            {
                id = lesson.ExampleId,
                learning_text = selector(lesson.Input),
                taught_order = lesson.Output.MotifIds,
                predicate_ids = lesson.PredicateIds
            }).ToArray(),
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
            neural_updates = 0
        });

        return trained.Value;
    }

    // One arm: the same panel of ten tasks, a fresh receiver and fresh
    // frozen units for every task.
    private static async Task<object> RunArm(
        string armName,
        string human,
        KnnLogicalUnit<MotifRequest, OrderedMotifIds> memory,
        MotifFeedbackStore store,
        bool usePredicates,
        bool overBudget,
        PanelRow[] panel,
        List<MotifFlowOutcome> allOutcomes,
        Dictionary<string, object> allReceipts,
        Process process)
    {
        string[] signatures = usePredicates ? [M1.CanonicalSignature, M2.CanonicalSignature] : [];
        var outcomes = new List<MotifFlowOutcome>();
        var armReceipts = new List<object>();

        process.Refresh();
        var cpuBefore = process.TotalProcessorTime;
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var armClock = Stopwatch.StartNew();

        foreach (var row in panel)
        {
            var sink = new PersistSink();
            var receipts = new MotifReceiptStore();
            var units = BuildUnits(sink);
            var flow = new MotifFlow(memory, LawfulMotifs, signatures, receipts, sink, units);
            var outcome = await RunRow(armName, flow, row, store, sink, receipts, units);
            outcomes.Add(outcome);
            armReceipts.Add(new { row = row.RowId, receipts = receipts.Receipts });
        }

        armClock.Stop();
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;

        allOutcomes.AddRange(outcomes);
        allReceipts[armName] = armReceipts;

        var exam = outcomes.Where(outcome => outcome.Kind == "EXAM").ToArray();
        var control = outcomes.Where(outcome => outcome.Kind == "CONTROL").ToArray();

        // The check of the resistance to renaming: for every pair "class of the task
        // and payload" two renamings must match in the learned
        // order and in the final value.
        var renamingPairs = exam
            .GroupBy(outcome => $"{outcome.TaskClass}|{outcome.Payload}", StringComparer.Ordinal)
            .Select(group => new
            {
                pair = group.Key,
                orders = group.Select(outcome => outcome.LearnedOrder).Distinct(StringComparer.Ordinal).Count(),
                sinks = group.Select(outcome => outcome.SinkValue).Distinct(StringComparer.Ordinal).Count()
            })
            .ToArray();

        var perRequestWall = outcomes.Select(outcome => outcome.WallMs).OrderBy(value => value).ToArray();

        return new
        {
            arm = armName,
            human,
            over_card_budget = overBudget,
            representation = usePredicates
                ? "класс задачи в тексте, постоянные подписи мотивов в признаковом уровне"
                : "класс задачи и две постоянные подписи мотивов в тексте, признаковый уровень пуст",
            taught_orders = new
            {
                normalize_before_store = store.CurrentOrder(ClassNormalizeFirst),
                raw_before_normalize = store.CurrentOrder(ClassRawFirst)
            },
            flow_runs = outcomes.Count,
            native_queries = outcomes.Sum(outcome => outcome.NativeQueries),
            unit_calls = outcomes.Sum(outcome => outcome.NodeExecutions),
            executed_depth_each_run = outcomes.Select(outcome => outcome.ExecutedDepth).Distinct().ToArray(),
            exam_sink_correct_of_8 = exam.Count(outcome => outcome.SinkMatchesGold),
            control_sink_correct_of_2 = control.Count(outcome => outcome.SinkMatchesGold),
            total_sink_correct_of_10 = outcomes.Count(outcome => outcome.SinkMatchesGold),
            control_readback_matches_taught_of_2 = control.Count(outcome => outcome.LearnedOrderMatchesTaught),
            exam_readback_matches_taught_of_8 = exam.Count(outcome => outcome.LearnedOrderMatchesTaught),
            distinct_learned_orders = outcomes.Select(outcome => outcome.LearnedOrder).Distinct(StringComparer.Ordinal).ToArray(),
            memory_confidence_min = outcomes.Min(outcome => outcome.MemoryConfidence),
            memory_confidence_max = outcomes.Max(outcome => outcome.MemoryConfidence),
            confidence_below_floor_warnings = outcomes.Count(outcome => outcome.MemoryWarnings.Length > 0),
            nearest_lesson_ids = outcomes.Select(outcome => outcome.NearestLessonId).Distinct(StringComparer.Ordinal).ToArray(),
            renaming_pairs_with_one_order = renamingPairs.Count(pair => pair.orders == 1),
            renaming_pairs_with_one_sink = renamingPairs.Count(pair => pair.sinks == 1),
            renaming_pairs_total = renamingPairs.Length,
            sink_writes_each_run = outcomes.Select(outcome => outcome.SinkWrites).Distinct().ToArray(),
            arm_wall_ms = armClock.Elapsed.TotalMilliseconds,
            arm_cpu_ms = (cpuAfter - cpuBefore).TotalMilliseconds,
            arm_allocated_bytes = allocatedAfter - allocatedBefore,
            per_request_wall_ms_median = Median(perRequestWall),
            per_request_wall_ms_min = perRequestWall.First(),
            per_request_wall_ms_max = perRequestWall.Last()
        };
    }

    // One task of the panel through the flow.
    private static async Task<MotifFlowOutcome> RunRow(
        string armName,
        MotifFlow flow,
        PanelRow row,
        MotifFeedbackStore store,
        PersistSink sink,
        MotifReceiptStore receipts,
        Dictionary<string, FrozenStepUnit> units)
    {
        var request = new LogicalFlowRequest<MotifRequest>(
            $"p9701-{armName}-{row.RowId}",
            "p9701-motif-order-flow",
            $"{row.Kind}/{row.RowId}",
            RequestFor(row),
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        var clock = Stopwatch.StartNew();
        var result = await flow.ExecuteAsync(request);
        clock.Stop();

        var taught = store.CurrentOrder(row.TaskClass);
        var taughtText = string.Join(",", taught);

        if (!result.IsSuccess)
        {
            return new MotifFlowOutcome(
                armName, row.RowId, row.Kind, row.TaskClass, row.Payload, row.Registry.RegistryId,
                false, result.ErrorCode, null, 0.0, [], null,
                flow.NativeQueryCount, flow.NodeExecutionCount, 0,
                null, 0, row.GoldSinkValue, false, taughtText, false, [], clock.Elapsed.TotalMilliseconds);
        }

        var value = result.Value!;
        var lawful = value.OverallVerdict == "EXECUTED";
        var learnedOrder = value.Metrics.TryGetValue("learned_order", out var orderText) ? orderText : null;
        var confidence = value.Metrics.TryGetValue("memory_confidence", out var confidenceText)
            ? double.Parse(confidenceText, System.Globalization.CultureInfo.InvariantCulture)
            : 0.0;
        var depth = value.Metrics.TryGetValue("executed_depth", out var depthText) ? int.Parse(depthText) : 0;

        return new MotifFlowOutcome(
            armName,
            row.RowId,
            row.Kind,
            row.TaskClass,
            row.Payload,
            row.Registry.RegistryId,
            lawful,
            lawful ? null : value.Metrics.GetValueOrDefault("reject_code", value.OverallVerdict),
            learnedOrder,
            confidence,
            value.Warnings,
            value.Metrics.GetValueOrDefault("nearest_lesson_id"),
            flow.NativeQueryCount,
            flow.NodeExecutionCount,
            depth,
            lawful ? sink.Value : null,
            sink.Writes,
            row.GoldSinkValue,
            lawful && sink.Value == row.GoldSinkValue,
            taughtText,
            learnedOrder == taughtText,
            [.. receipts.Receipts.Select(receipt => receipt.ReceiptId)],
            clock.Elapsed.TotalMilliseconds);
    }

    // Three frozen units of one step on top of a common receiver.
    private static Dictionary<string, FrozenStepUnit> BuildUnits(PersistSink sink) => new(StringComparer.Ordinal)
    {
        ["Validate"] = new FrozenStepUnit("Validate", sink),
        ["Transform"] = new FrozenStepUnit("Transform", sink),
        ["Persist"] = new FrozenStepUnit("Persist", sink)
    };

    // ── Fingerprints of the trained state ─────────────────────────────────────

    // The fingerprint of the trained state. It is taken ONLY by reading: the product
    // memory has no public access to its word-piece vocabulary, neighbour index
    // and lesson map, so three private fields are read through reflection.
    // No accesses to the neighbour search happen at that, that is, the inventory of fingerprints
    // does not enter the budget of accesses.
    private static object CaptureFingerprint(
        string stage,
        string tag,
        KnnLogicalUnit<MotifRequest, OrderedMotifIds> memory,
        string stateRoot,
        bool usePredicates)
    {
        var tokenizer = ReadPrivateField<BpeTokenizer>(memory, "_tokenizer");
        var tokenizerSha = tokenizer.ComputeStateSha256();

        var index = ReadPrivateField<HnswIndex>(memory, "_index");
        var indexPath = Path.Combine(stateRoot, $"index-{tag}.json");
        index.Save(indexPath);
        var indexSha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(indexPath))).ToLowerInvariant();

        var examples = ReadPrivateField<Dictionary<string, LogicalKnnTrainingExample<MotifRequest, OrderedMotifIds>>>(memory, "_examples");
        var selector = usePredicates
            ? (Func<MotifRequest, string>)SelectLearningTextTaskClassOnly
            : SelectLearningTextWithSignatures;
        var builder = new StringBuilder();
        foreach (var example in examples.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            builder.Append(example.Key).Append('|')
                .Append(selector(example.Value.Input)).Append('|')
                .Append(string.Join(",", example.Value.Output.MotifIds)).Append('|')
                .Append(string.Join(",", example.Value.PredicateIds)).Append('\n');
        }

        var lessonsSha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();

        return new
        {
            stage,
            tag,
            private_field_reads = 3,
            native_queries_used = 0,
            tokenizer_state_sha256 = tokenizerSha,
            vector_index_state_sha256 = indexSha,
            vector_index_entries = index.Count,
            lesson_map_sha256 = lessonsSha,
            lesson_map_count = examples.Count,
            taught_orders = examples
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new { lesson = entry.Key, order = entry.Value.Output.MotifIds })
                .ToArray(),
            manifest_training_example_count = memory.Manifest.TrainingExampleCount,
            answer_snapshot_kind = memory.Manifest.IngredientIds.FirstOrDefault(id => id.StartsWith("knn-answer-snapshot:", StringComparison.Ordinal)),
            index_state_file = Path.GetFileName(indexPath)
        };
    }

    // Reading one private field of the trained memory.
    private static T ReadPrivateField<T>(object instance, string fieldName)
    {
        var field = instance.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"закрытое поле '{fieldName}' не найдено");
        return (T)field.GetValue(instance)!;
    }

    // The private static computation of the vector of the product itself, called through
    // reflection. The algorithm is NOT copied: exactly what the product builds is measured.
    private static readonly MethodInfo ProductVectorizeMethod =
        typeof(KnnLogicalUnit<MotifRequest, OrderedMotifIds>)
            .GetMethod("Vectorize", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("закрытый расчёт вектора продукта не найден");

    private static float[] ProductVectorize(BpeTokenizer tokenizer, string text, string[] predicates, int dimensions)
    {
        var normalized = predicates
            .Select(predicate => predicate.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.Ordinal);
        return (float[])ProductVectorizeMethod.Invoke(null, [tokenizer, text, normalized, dimensions])!;
    }

    // The cosine similarity of two vectors. The vectors are already normalized by the product,
    // so this is a dot product computed explicitly.
    private static double Cosine(float[] left, float[] right)
    {
        double dot = 0.0;
        double leftNorm = 0.0;
        double rightNorm = 0.0;
        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * (double)right[i];
            leftNorm += left[i] * (double)left[i];
            rightNorm += right[i] * (double)right[i];
        }

        if (leftNorm <= 0.0 || rightNorm <= 0.0)
            return 0.0;

        return dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }

    // ── Auxiliary ─────────────────────────────────────────────────────────────

    private static double Median(double[] sorted)
    {
        if (sorted.Length == 0)
            return 0.0;
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    private static void WriteFailure(string resultRoot, string stage, string detail)
    {
        WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new { stage, detail }, Indented()));
        Console.Error.WriteLine($"Этап не завершён: {stage} ({detail})");
    }

    private static JsonSerializerOptions Indented() => new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // All files of the experiment are written with a line feed without a carriage return.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(path, normalized + "\n", new UTF8Encoding(false));
    }
}
