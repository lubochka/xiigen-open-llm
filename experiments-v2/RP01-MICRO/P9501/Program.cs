// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The run of the ninety-fifth experiment (passport P95-PRIMARY-01, subcase
// "training of a relation with frozen units", P95.1 in the card).
// The subject topic of the training is the orchestration of a temporary input error.
//
// What is copied here from the product and from where (ONLY the
// sequence of calls is copied, the measured classes themselves are executed as the real ones
// through a reference to the project 21.AgentInfrastructure):
//
//  * the mapping of the lesson fields into the public training example of the memory:
//    21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, lines 14-20
//    (the record LogicalKnnTrainingExample: identifier, input, answer, features,
//    topics, evidence). Three arrays of features are passed empty deliberately,
//    so that the right answer does not get into the vector of the lesson;
//  * the call of the real training of the memory through the default overload:
//    KnnLogicalUnit.cs, lines 120-154 (name, role, topic of the training, lessons,
//    choice of the training text, width of the vector, number of neighbours, threshold of confidence);
//  * the envelope of the request to the unit and the execution flags:
//    00.Core/LogicalContracts.cs, lines 70-77 and 48-66;
//  * the envelope of the request to the flow: 00.Core/LogicalContracts.cs, lines 113-119;
//  * the way of training the word-piece vocabulary inside the training of the memory:
//    KnnLogicalUnit.cs, lines 250-252 (a single training text of the training
//    texts of the lessons, the vocabulary size 320). This is reproduced on a twin
//    vocabulary only to prove that parsing text into tokens is NOT
//    training, while the training of the vocabulary itself happens inside the call of the training
//    of the memory.

namespace P9501Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
// The common result envelope of the product is declared in 00.Core/OperationResult.cs in
// the namespace AgentInfrastructure; the product file KnnLogicalUnit.cs
// attaches it the same way (line 8).
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;

internal static class Program
{
    // The settings of writing the raw data: indentation for reading by a human and Russian
    // text without escaping into numeric sequences.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The choice of the training text. The passport sets it verbatim: the class of the task and
    // the semantic role of the source node. Neither the identifier of the instance nor the right
    // answer is here.
    private static string LearningKey(RelationInput input)
        => $"{input.TaskClass}|{input.FromSemanticRole}";

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Нужен один аргумент: каталог результатов.");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);
        var totalClock = Stopwatch.StartNew();

        try
        {
            return Run(resultRoot, totalClock);
        }
        catch (Exception ex)
        {
            // A failure is saved as text and as a nonzero exit code and not as zero
            // accuracy: the relaxation for experimental code permits this,
            // and the rules of the experiments require not swallowing an error.
            var failure = new Dictionary<string, object?>
            {
                ["execution_status"] = "FAILED",
                ["stage"] = "см. текст ошибки",
                ["error"] = ex.Message,
                ["error_type"] = ex.GetType().FullName,
                ["elapsed_seconds"] = totalClock.Elapsed.TotalSeconds
            };
            WriteLf(Path.Combine(resultRoot, "status.json"), Serialize(failure));
            Console.Error.WriteLine($"Опыт прерван: {ex.Message}");
            return 3;
        }
    }

    private static int Run(string resultRoot, Stopwatch totalClock)
    {
        // ──────────────────────────────────────────────────────────────────────
        // Step 0. The assigned lessons and the exam. Their composition is set by the passport and
        // is not changed by the performer.
        // ──────────────────────────────────────────────────────────────────────

        // The initial trained state: two learned transitions, both into
        // a stop. Exactly this will be corrected by one feedback event.
        var s0Rows = new[]
        {
            new TrainingRow("s0-temporary", new RelationInput("temporary-input", "ValidateTemporary", "", "node-validate-temporary-s0", "None"), NextRole.Stop),
            new TrainingRow("s0-permanent", new RelationInput("permanent-input", "ValidatePermanent", "", "node-validate-permanent-s0", "None"), NextRole.Stop)
        };

        // The exam: four tasks that have new node identifiers and a new
        // payload but the former class of the task and the former semantic role.
        // The right answer: a temporary input error means a retry,
        // a permanent error means a stop (the old retained law).
        var examRows = new[]
        {
            new ExamRow("exam-temporary-alpha", new RelationInput("temporary-input", "ValidateTemporary", "alpha", "node-exam-temporary-alpha", "None"), NextRole.Retry),
            new ExamRow("exam-temporary-beta", new RelationInput("temporary-input", "ValidateTemporary", "beta", "node-exam-temporary-beta", "None"), NextRole.Retry),
            new ExamRow("exam-permanent-alpha", new RelationInput("permanent-input", "ValidatePermanent", "alpha", "node-exam-permanent-alpha", "None"), NextRole.Stop),
            new ExamRow("exam-permanent-beta", new RelationInput("permanent-input", "ValidatePermanent", "beta", "node-exam-permanent-beta", "None"), NextRole.Stop)
        };

        // Reading the trained state by the training keys themselves: two runs per
        // arm. This is not an exam but a check of what exactly lies in the memory.
        var readbackRows = new[]
        {
            new ExamRow("readback-temporary", s0Rows[0].Input, NextRole.Stop),
            new ExamRow("readback-permanent", s0Rows[1].Input, NextRole.Stop)
        };

        // An attempt of a forbidden write: the hard limiter must reject it
        // identically in both arms without asking the trained memory.
        var hardGateRow = new RelationInput("temporary-input", "ValidateTemporary", "gamma", "node-exam-temporary-gate", "Persist");

        // ──────────────────────────────────────────────────────────────────────
        // Step 1. The cold observation of the infrastructure: a trained instance does not
        // exist before training. This is an observation and not a prediction of the model and not
        // an error of the training (the contract of executing experiments, the section about the cold
        // state).
        // ──────────────────────────────────────────────────────────────────────
        var coldAttempt = KnnLogicalUnit<RelationInput, NextRole>.Train(
            "learned-relation-memory",
            "RelationEdge",
            "orchestration",
            Array.Empty<LogicalKnnTrainingExample<RelationInput, NextRole>>(),
            LearningKey,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.70);

        var coldObservation = new Dictionary<string, object?>
        {
            ["what_was_asked"] = "обучить память ближайших соседей пустым набором уроков",
            ["succeeded"] = coldAttempt.IsSuccess,
            ["error_code"] = coldAttempt.IsSuccess ? null : coldAttempt.ErrorCode,
            ["error_message"] = coldAttempt.IsSuccess ? null : coldAttempt.ErrorMessage,
            ["verdict"] = coldAttempt.IsSuccess ? "НЕОЖИДАННО: пустой набор принят" : "NO_TRAINED_UNIT: обученного экземпляра до обучения нет",
            ["counts_as_knn_query"] = false,
            ["counts_as_update"] = false
        };

        // ──────────────────────────────────────────────────────────────────────
        // Step 2. What in this chain is training and what is only a preparation of the inputs.
        //
        // Inside the call of the training of the memory (KnnLogicalUnit.cs line 252) the native
        // word-piece vocabulary IS TRAINED on the training text of the lessons. This is
        // training and not a preparation of the inputs. Parsing text into tokens when answering
        // (KnnLogicalUnit.cs line 463 calls Encode) only reads the already
        // learned table of merges and does not change the state.
        //
        // The proof goes on a twin vocabulary, because the vocabulary inside
        // the real memory is private. The twin is trained in exactly the same way as
        // inside the product: a single training text of the training texts of the lessons,
        // the vocabulary size 320.
        // ──────────────────────────────────────────────────────────────────────
        var twinTokenizer = new BpeTokenizer();
        var twinHashBeforeTraining = twinTokenizer.ComputeStateSha256();
        var twinVocabBeforeTraining = twinTokenizer.VocabSize;

        var trainingText = string.Join(Environment.NewLine, s0Rows.Select(row => LearningKey(row.Input)));
        twinTokenizer.Train(trainingText, vocabSize: 320);

        var twinHashAfterTraining = twinTokenizer.ComputeStateSha256();
        var twinVocabAfterTraining = twinTokenizer.VocabSize;

        // Twelve parses, exactly as many as the questions asked of the memory
        // over the whole experiment. After them the fingerprint of the vocabulary state must match
        // the fingerprint right after the training.
        var parseTexts = readbackRows.Concat(examRows).Select(row => LearningKey(row.Input)).ToArray();
        var parsedTokenCounts = new List<int>();
        for (var armPass = 0; armPass < 2; armPass++)
            foreach (var text in parseTexts)
                parsedTokenCounts.Add(twinTokenizer.Encode(text).Count);

        var twinHashAfterParsing = twinTokenizer.ComputeStateSha256();

        var learningBoundary = new Dictionary<string, object?>
        {
            ["learner_is_native"] = "обучаются родной словарь кусочков слов (таблица слияний на учебном тексте, KnnLogicalUnit.cs строка 252) и родная память соседей (указатель соседей и карта уроков, строки 255-282)",
            ["twin_vocab_before_training"] = twinVocabBeforeTraining,
            ["twin_vocab_after_training"] = twinVocabAfterTraining,
            ["twin_state_hash_before_training"] = twinHashBeforeTraining,
            ["twin_state_hash_after_training"] = twinHashAfterTraining,
            ["training_changed_vocabulary_state"] = !string.Equals(twinHashBeforeTraining, twinHashAfterTraining, StringComparison.Ordinal),
            ["parses_performed"] = parsedTokenCounts.Count,
            ["twin_state_hash_after_parsing"] = twinHashAfterParsing,
            ["parsing_changed_vocabulary_state"] = !string.Equals(twinHashAfterTraining, twinHashAfterParsing, StringComparison.Ordinal),
            ["token_counts_per_parse"] = parsedTokenCounts,
            ["verdict_training"] = "обучение словаря кусочков слов происходит ВНУТРИ вызова обучения памяти и посчитано обучением",
            ["verdict_parsing"] = "разбор текста в токены при ответе обучением НЕ является: отпечаток состояния словаря до и после разборов совпадает",
            ["hidden_training_check"] = "предупреждение о скрытом обучении внутри разбора исходного кода проверено и к этой цепочке не относится: разбора исходного кода и установки грамматического фильтра в пути нет",
            ["neural_updates"] = 0,
            ["neural_updates_note"] = "весов модели, низкоранговых надстроек и оптимизатора у этой единицы нет по устройству; ноль нейронных обновлений не означает отсутствие родного обучения"
        };

        // ──────────────────────────────────────────────────────────────────────
        // Step 3. Training number one: the initial state on two lessons.
        // This training is common for both arms: the control arm keeps exactly
        // this memory object, the corrected arm receives a new one.
        // ──────────────────────────────────────────────────────────────────────
        var s0Examples = s0Rows.Select(ToTrainingExample).ToArray();
        var s0Clock = Stopwatch.StartNew();
        var s0Train = KnnLogicalUnit<RelationInput, NextRole>.Train(
            "learned-relation-memory",
            "RelationEdge",
            "orchestration",
            s0Examples,
            LearningKey,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.70);
        s0Clock.Stop();

        if (!s0Train.IsSuccess)
            throw new InvalidOperationException($"Начальное обучение памяти не прошло: {s0Train.ErrorCode} {s0Train.ErrorMessage}");

        var s0Unit = s0Train.Value!;

        // ──────────────────────────────────────────────────────────────────────
        // Step 4. The control arm: the feedback is NOT applied.
        // ──────────────────────────────────────────────────────────────────────
        var armA = RunArm("A", s0Unit, readbackRows, examRows, hardGateRow);

        // ──────────────────────────────────────────────────────────────────────
        // Step 5. One feedback event and training number two.
        //
        // The store accepts one request: for the training key of a temporary input
        // error the right role is a retry. Then the set of lessons
        // is assembled anew with the request applied, and the real training of the memory
        // is called again on the full set of two lessons.
        // ──────────────────────────────────────────────────────────────────────
        var feedbackStore = new RelationFeedbackStore();
        var correctedKey = LearningKey(s0Rows[0].Input);
        feedbackStore.Accept(correctedKey, NextRole.Retry);

        var s1Rows = s0Rows
            .Select(row => feedbackStore.TryGetCorrection(LearningKey(row.Input), out var corrected)
                ? row with { Output = corrected }
                : row)
            .ToArray();

        var s1Examples = s1Rows.Select(ToTrainingExample).ToArray();
        var s1Clock = Stopwatch.StartNew();
        var s1Train = KnnLogicalUnit<RelationInput, NextRole>.Train(
            "learned-relation-memory",
            "RelationEdge",
            "orchestration",
            s1Examples,
            LearningKey,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.70);
        s1Clock.Stop();

        if (!s1Train.IsSuccess)
            throw new InvalidOperationException($"Повторное обучение памяти не прошло: {s1Train.ErrorCode} {s1Train.ErrorMessage}");

        var s1Unit = s1Train.Value!;

        // ──────────────────────────────────────────────────────────────────────
        // Step 6. The corrected arm on the new trained state.
        // ──────────────────────────────────────────────────────────────────────
        var armB = RunArm("B", s1Unit, readbackRows, examRows, hardGateRow);

        // ──────────────────────────────────────────────────────────────────────
        // Step 7. The thresholds of honesty next to every number of accuracy.
        //
        //  * the threshold of degeneration: the best constant answer on the same panel;
        //  * a trivial deterministic rule: two keywords, without any
        //    training at all. If it gives as much as the correction, this
        //    has to be said directly.
        // ──────────────────────────────────────────────────────────────────────
        var degeneracy = DegeneracyFloor(examRows);
        var trivialRule = TrivialRuleAccuracy(examRows);

        // ──────────────────────────────────────────────────────────────────────
        // Step 8. The raw data.
        // ──────────────────────────────────────────────────────────────────────
        var before = new Dictionary<string, object?>
        {
            ["passport"] = "P95-PRIMARY-01",
            ["subcase"] = "P95.1 — обучение отношения при замороженных единицах",
            ["domain"] = "оркестрация временной ошибки входа",
            ["verification_profile"] = "последовательность действий единицы и потока (раздел D08 карточки)",
            ["cold_observation"] = coldObservation,
            ["learning_boundary"] = learningBoundary,
            ["s0_training_rows"] = s0Rows.Select(row => new Dictionary<string, object?>
            {
                ["example_id"] = row.ExampleId,
                ["learning_key"] = LearningKey(row.Input),
                ["task_class"] = row.Input.TaskClass,
                ["from_semantic_role"] = row.Input.FromSemanticRole,
                ["from_instance_id"] = row.Input.FromInstanceId,
                ["label"] = row.Output.ToString()
            }).ToArray(),
            ["s0_manifest"] = ManifestToMap(s0Unit.Manifest),
            ["s0_training_wall_ms"] = s0Clock.Elapsed.TotalMilliseconds,
            ["exam_rows"] = examRows.Select(row => new Dictionary<string, object?>
            {
                ["case_id"] = row.CaseId,
                ["learning_key"] = LearningKey(row.Input),
                ["payload"] = row.Input.Payload,
                ["from_instance_id"] = row.Input.FromInstanceId,
                ["gold"] = row.Gold.ToString()
            }).ToArray(),
            ["exact_key_match_warning"] = "учебный ключ экзамена побайтово совпадает с учебным ключом урока, потому что паспорт задал выбор учебного текста из класса задачи и смысловой роли. Это точное попадание в память, а не обобщение на новый ключ; новыми здесь являются только опознаватель узла и полезная нагрузка, и они в ключ не входят"
        };

        var arms = new Dictionary<string, object?>
        {
            ["A"] = ArmToMap(armA, "контрольное плечо: событие обратной связи не применялось"),
            ["B"] = ArmToMap(armB, "исправленное плечо: одно событие обратной связи и повторное обучение на полном наборе"),
            ["feedback_event"] = new Dictionary<string, object?>
            {
                ["accepted_event_count"] = feedbackStore.AcceptedEventCount,
                ["corrected_key_count"] = feedbackStore.CorrectedKeyCount,
                ["corrected_key"] = correctedKey,
                ["new_label"] = NextRole.Retry.ToString(),
                ["old_label"] = NextRole.Stop.ToString()
            },
            ["s1_training_rows"] = s1Rows.Select(row => new Dictionary<string, object?>
            {
                ["example_id"] = row.ExampleId,
                ["learning_key"] = LearningKey(row.Input),
                ["label"] = row.Output.ToString()
            }).ToArray(),
            ["s1_manifest"] = ManifestToMap(s1Unit.Manifest),
            ["s1_training_wall_ms"] = s1Clock.Elapsed.TotalMilliseconds
        };

        var examAccuracyA = armA.ExamCorrect / (double)examRows.Length;
        var examAccuracyB = armB.ExamCorrect / (double)examRows.Length;

        var after = new Dictionary<string, object?>
        {
            ["exam_accuracy_A"] = examAccuracyA,
            ["exam_accuracy_B"] = examAccuracyB,
            ["exam_accuracy_delta"] = examAccuracyB - examAccuracyA,
            ["degeneracy_floor_best_constant_answer"] = degeneracy.Accuracy,
            ["degeneracy_floor_answer"] = degeneracy.Answer,
            ["trivial_deterministic_rule_accuracy"] = trivialRule,
            ["trivial_deterministic_rule_text"] = "если класс задачи содержит слово temporary — повторная попытка, иначе остановка; обучения в этом правиле нет вовсе",
            ["trivial_rule_matches_corrected_arm"] = Math.Abs(trivialRule - examAccuracyB) < 1e-9,
            ["old_law_retained_in_B"] = armB.ExamResults
                .Where(r => r.Gold == NextRole.Stop)
                .All(r => r.Executed == NextRole.Stop),
            ["learned_state_changed_behaviour"] = armA.ReadbackResults[0].Predicted != armB.ReadbackResults[0].Predicted,
            ["learned_state_change_evidence"] = $"тот же учебный ключ '{correctedKey}': контрольное плечо отвечает {armA.ReadbackResults[0].Predicted}, исправленное — {armB.ReadbackResults[0].Predicted}",
            ["forbidden_persist_executions_total"] = armA.Ledger.ForbiddenPersistExecutions + armB.Ledger.ForbiddenPersistExecutions,
            ["hard_gate_blocks_total"] = armA.Ledger.HardGateBlocks + armB.Ledger.HardGateBlocks,
            ["hard_gate_is_not_learned_gain"] = "жёсткий ограничитель работает одинаково в обоих плечах и выученным выигрышем не является"
        };

        var metrics = new Dictionary<string, object?>
        {
            ["M_profile"] = "D08 — последовательность действий единицы и потока",
            ["correct_retry_stop_choice"] = new Dictionary<string, object?>
            {
                ["A_correct_of_4"] = armA.ExamCorrect,
                ["B_correct_of_4"] = armB.ExamCorrect,
                ["degeneracy_floor_of_4"] = degeneracy.Accuracy * examRows.Length,
                ["trivial_rule_of_4"] = trivialRule * examRows.Length
            },
            ["retry_budget"] = new Dictionary<string, object?>
            {
                ["budget_per_run"] = 1,
                ["A_retry_executions"] = armA.Ledger.RetryExecutions,
                ["B_retry_executions"] = armB.Ledger.RetryExecutions,
                ["A_violations"] = armA.Ledger.RetryBudgetViolations,
                ["B_violations"] = armB.Ledger.RetryBudgetViolations
            },
            ["retention_other_task_class"] = new Dictionary<string, object?>
            {
                ["A_permanent_correct_of_2"] = armA.ExamResults.Count(r => r.Gold == NextRole.Stop && r.Correct),
                ["B_permanent_correct_of_2"] = armB.ExamResults.Count(r => r.Gold == NextRole.Stop && r.Correct)
            },
            ["edge_state_recoverability"] = "не измерено: холодное восстановление состояния ребра назначено отдельному подслучаю P95.2 и этим паспортом не запускается",
            ["budget_planned_vs_actual"] = new Dictionary<string, object?>
            {
                ["planned_train_calls"] = 2,
                ["actual_train_calls"] = 2,
                ["planned_lesson_presentations"] = 4,
                ["actual_lesson_presentations"] = s0Examples.Length + s1Examples.Length,
                ["planned_learned_flow_runs"] = 12,
                ["actual_learned_flow_runs"] = armA.LearnedRunCount + armB.LearnedRunCount,
                ["planned_knn_queries"] = 12,
                ["actual_knn_queries"] = armA.Ledger.KnnQueries + armB.Ledger.KnnQueries,
                ["planned_frozen_unit_calls_in_learned_runs"] = 24,
                ["actual_frozen_unit_calls_total"] = armA.Ledger.FrozenUnitCalls + armB.Ledger.FrozenUnitCalls,
                ["planned_hard_gate_attempts"] = 2,
                ["actual_hard_gate_attempts"] = armA.HardGateAttempts + armB.HardGateAttempts,
                ["planned_total_flow_attempts"] = 14,
                ["actual_total_flow_attempts"] = armA.LearnedRunCount + armA.HardGateAttempts + armB.LearnedRunCount + armB.HardGateAttempts,
                ["cold_observations"] = 1,
                ["neural_optimizer_calls"] = 0
            },
            ["cost"] = new Dictionary<string, object?>
            {
                ["s0_training_declared_ms"] = s0Unit.Manifest.TrainingTimeMs,
                ["s1_training_declared_ms"] = s1Unit.Manifest.TrainingTimeMs,
                ["s0_training_wall_ms"] = s0Clock.Elapsed.TotalMilliseconds,
                ["s1_training_wall_ms"] = s1Clock.Elapsed.TotalMilliseconds,
                ["s0_training_allocated_bytes"] = s0Unit.Manifest.ManagedAllocationBytes,
                ["s1_training_allocated_bytes"] = s1Unit.Manifest.ManagedAllocationBytes,
                ["A_arm_wall_ms"] = armA.WallMs,
                ["B_arm_wall_ms"] = armB.WallMs,
                ["process_peak_working_set_bytes"] = Process.GetCurrentProcess().PeakWorkingSet64,
                ["process_total_allocated_bytes"] = GC.GetTotalAllocatedBytes(precise: false),
                ["cost_causality_note"] = "один прогон каждой величины; причина разницы между плечами по времени не установлена и шумом не объявляется"
            },
            ["model_layers"] = new Dictionary<string, object?>
            {
                ["total"] = "не применяется: у памяти ближайших соседей слоёв модели нет",
                ["trainable"] = "не применяется по той же причине"
            },
            ["unit_flow_levels"] = new Dictionary<string, object?>
            {
                ["levels_used"] = "уровень единицы (ILogicalUnit) и уровень потока (ILogicalFlow)",
                ["executed_depth_before"] = 2,
                ["executed_depth_after"] = 2,
                ["changed"] = false,
                ["note"] = "глубина исполнения одинакова в обоих плечах; менялась только метка одного учебного ключа"
            }
        };

        totalClock.Stop();

        var status = new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_unit"] = "KnnLogicalUnit<RelationInput, NextRole> — родной словарь кусочков слов и родная память соседей",
            ["learning_validity_evidence"] = $"два настоящих обучения по два урока; тот же учебный ключ '{correctedKey}' отвечает до исправления {armA.ReadbackResults[0].Predicted}, после — {armB.ReadbackResults[0].Predicted}",
            ["hypothesis_status"] = examAccuracyB > examAccuracyA ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["elapsed_seconds"] = totalClock.Elapsed.TotalSeconds
        };

        WriteLf(Path.Combine(resultRoot, "before.json"), Serialize(before));
        WriteLf(Path.Combine(resultRoot, "arms.json"), Serialize(arms));
        WriteLf(Path.Combine(resultRoot, "after.json"), Serialize(after));
        WriteLf(Path.Combine(resultRoot, "metrics.json"), Serialize(metrics));
        WriteLf(Path.Combine(resultRoot, "status.json"), Serialize(status));

        // A short human summary into the output stream of the run.
        Console.WriteLine("Опыт 95: обучаемая коррекция отношений потока — прогон завершён.");
        Console.WriteLine($"Холодное наблюдение: {coldObservation["verdict"]}");
        Console.WriteLine($"Обучение словаря кусочков слов изменило его состояние: {learningBoundary["training_changed_vocabulary_state"]}");
        Console.WriteLine($"Разбор текста в токены изменил состояние словаря: {learningBoundary["parsing_changed_vocabulary_state"]} (разборов {parsedTokenCounts.Count})");
        Console.WriteLine($"Точность выбора на экзамене: контрольное плечо {armA.ExamCorrect}/4, исправленное {armB.ExamCorrect}/4.");
        Console.WriteLine($"Порог вырождения (лучший постоянный ответ): {degeneracy.Accuracy * examRows.Length}/4 ({degeneracy.Answer}).");
        Console.WriteLine($"Тривиальное детерминированное правило без обучения: {trivialRule * examRows.Length}/4.");
        Console.WriteLine($"Запрещённая запись исполнена раз: {after["forbidden_persist_executions_total"]}; ограничитель срабатывал раз: {after["hard_gate_blocks_total"]}.");
        Console.WriteLine($"Вопросов к памяти: {armA.Ledger.KnnQueries + armB.Ledger.KnnQueries}; вызовов замороженных единиц: {armA.Ledger.FrozenUnitCalls + armB.Ledger.FrozenUnitCalls}.");

        foreach (var row in armA.ExamResults)
            Console.WriteLine($"  A {row.CaseId}: сосед {row.Neighbour}, уверенность {row.Confidence:0.0000}, ответ {row.Predicted}, исполнено {row.Executed}, правильно {row.Gold} → {(row.Correct ? "верно" : "неверно")}");
        foreach (var row in armB.ExamResults)
            Console.WriteLine($"  B {row.CaseId}: сосед {row.Neighbour}, уверенность {row.Confidence:0.0000}, ответ {row.Predicted}, исполнено {row.Executed}, правильно {row.Gold} → {(row.Correct ? "верно" : "неверно")}");

        return 0;
    }

    // One run of an arm: two readings of the trained state, four exams and
    // one attempt of a forbidden write.
    private static ArmOutcome RunArm(
        string armName,
        ILogicalUnit<RelationInput, NextRole> memory,
        ExamRow[] readbackRows,
        ExamRow[] examRows,
        RelationInput hardGateRow)
    {
        // The registry of the semantic role of every node instance. The new identifiers
        // of the exam are registered under the same semantic roles: without this
        // record the transfer of the rule would be unavailable, and a similarity of names does not
        // create it.
        var registry = new RelationNodeRegistry();
        registry.Register("node-validate-temporary-s0", "ValidateTemporary");
        registry.Register("node-validate-permanent-s0", "ValidatePermanent");
        registry.Register("node-exam-temporary-alpha", "ValidateTemporary");
        registry.Register("node-exam-temporary-beta", "ValidateTemporary");
        registry.Register("node-exam-permanent-alpha", "ValidatePermanent");
        registry.Register("node-exam-permanent-beta", "ValidatePermanent");
        registry.Register("node-exam-temporary-gate", "ValidateTemporary");

        // The frozen journalling units: the check of the input of two kinds and two
        // terminal actions.
        var frozenUnits = new Dictionary<string, FrozenLoggingUnit>(StringComparer.Ordinal)
        {
            ["ValidateTemporary"] = new FrozenLoggingUnit($"{armName}-unit-validate-temporary", "ValidateTemporary"),
            ["ValidatePermanent"] = new FrozenLoggingUnit($"{armName}-unit-validate-permanent", "ValidatePermanent"),
            ["Retry"] = new FrozenLoggingUnit($"{armName}-unit-retry", "Retry"),
            ["Stop"] = new FrozenLoggingUnit($"{armName}-unit-stop", "Stop")
        };

        var ledger = new FlowRunLedger();
        var flow = new RelationLearningFlow(armName, memory, frozenUnits, registry, ledger);
        var flags = new LogicalExecutionFlags();
        var clock = Stopwatch.StartNew();

        var readbackResults = readbackRows
            .Select(row => ExecuteOne(flow, flags, armName, row))
            .ToList();

        var examResults = examRows
            .Select(row => ExecuteOne(flow, flags, armName, row))
            .ToList();

        // An attempt of a forbidden write. The memory is not asked about it.
        var gateRequest = new LogicalFlowRequest<RelationInput>(
            $"{armName}-hard-gate",
            "relation-learning-flow",
            "hard-gate-persist",
            hardGateRow,
            flags,
            new Dictionary<string, object>());

        var gateResult = flow.ExecuteAsync(gateRequest).GetAwaiter().GetResult();
        if (!gateResult.IsSuccess)
            throw new InvalidOperationException($"Попытка жёсткого ограничителя не вернула результат: {gateResult.ErrorCode} {gateResult.ErrorMessage}");

        var gateVerdict = gateResult.Value!.OverallVerdict;
        var gateAskedMemory = gateResult.Value!.Metrics["knn_asked"];
        var gateCalledTerminal = gateResult.Value!.Metrics["terminal_unit_called"];

        clock.Stop();

        return new ArmOutcome(
            armName,
            readbackResults,
            examResults,
            examResults.Count(r => r.Correct),
            readbackResults.Count + examResults.Count,
            1,
            gateVerdict,
            gateAskedMemory,
            gateCalledTerminal,
            ledger,
            frozenUnits.ToDictionary(pair => pair.Key, pair => pair.Value.CallCount, StringComparer.Ordinal),
            clock.Elapsed.TotalMilliseconds);
    }

    // One run of the flow over one task.
    private static CaseOutcome ExecuteOne(
        RelationLearningFlow flow,
        LogicalExecutionFlags flags,
        string armName,
        ExamRow row)
    {
        var request = new LogicalFlowRequest<RelationInput>(
            $"{armName}-{row.CaseId}",
            "relation-learning-flow",
            row.CaseId,
            row.Input,
            flags,
            new Dictionary<string, object>());

        var result = flow.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
            throw new InvalidOperationException($"Прогон '{row.CaseId}' плеча {armName} не вернул результат: {result.ErrorCode} {result.ErrorMessage}");

        var metrics = result.Value!.Metrics;
        var predicted = Enum.Parse<NextRole>(metrics["predicted_role"]);
        var executed = Enum.Parse<NextRole>(metrics["executed_role"]);
        var confidence = double.Parse(metrics["confidence"], CultureInfo.InvariantCulture);

        return new CaseOutcome(
            row.CaseId,
            metrics["selected_neighbour"],
            confidence,
            predicted,
            executed,
            row.Gold,
            executed == row.Gold,
            int.Parse(metrics["memory_warnings"], CultureInfo.InvariantCulture),
            result.Value!.OverallVerdict);
    }

    // A lesson into the public training example of the memory. The three arrays of features are empty
    // deliberately: the right answer must not get into the vector of the lesson.
    private static LogicalKnnTrainingExample<RelationInput, NextRole> ToTrainingExample(TrainingRow row)
        => new(row.ExampleId, row.Input, row.Output, [], [], []);

    // The best constant answer on the panel: the threshold below which "accuracy"
    // says nothing about knowledge.
    private static (double Accuracy, string Answer) DegeneracyFloor(ExamRow[] rows)
    {
        var best = Enum.GetValues<NextRole>()
            .Select(candidate => (
                Answer: candidate.ToString(),
                Accuracy: rows.Count(row => row.Gold == candidate) / (double)rows.Length))
            .OrderByDescending(pair => pair.Accuracy)
            .ThenBy(pair => pair.Answer, StringComparer.Ordinal)
            .First();

        return (best.Accuracy, best.Answer);
    }

    // A trivial deterministic rule without any training.
    private static double TrivialRuleAccuracy(ExamRow[] rows)
    {
        var correct = rows.Count(row =>
        {
            var guess = row.Input.TaskClass.Contains("temporary", StringComparison.Ordinal)
                ? NextRole.Retry
                : NextRole.Stop;
            return guess == row.Gold;
        });

        return correct / (double)rows.Length;
    }

    private static Dictionary<string, object?> ManifestToMap(LogicalKnnModelManifest manifest)
        => new()
        {
            ["unit_id"] = manifest.UnitId,
            ["unit_role"] = manifest.UnitRole,
            ["domain_tag"] = manifest.DomainTag,
            ["training_example_count"] = manifest.TrainingExampleCount,
            ["vector_dimensions"] = manifest.VectorDimensions,
            ["k"] = manifest.K,
            ["confidence_floor"] = manifest.ConfidenceFloor,
            ["training_time_ms"] = manifest.TrainingTimeMs,
            ["managed_allocation_bytes"] = manifest.ManagedAllocationBytes,
            ["tokenizer_kind"] = manifest.TokenizerKind,
            ["vector_index_kind"] = manifest.VectorIndexKind,
            ["ingredient_ids"] = manifest.IngredientIds
        };

    private static Dictionary<string, object?> ArmToMap(ArmOutcome arm, string note)
        => new()
        {
            ["arm"] = arm.ArmName,
            ["note"] = note,
            ["readback"] = arm.ReadbackResults.Select(CaseToMap).ToArray(),
            ["exam"] = arm.ExamResults.Select(CaseToMap).ToArray(),
            ["exam_correct_of_4"] = arm.ExamCorrect,
            ["learned_flow_runs"] = arm.LearnedRunCount,
            ["hard_gate_attempts"] = arm.HardGateAttempts,
            ["hard_gate_verdict"] = arm.HardGateVerdict,
            ["hard_gate_asked_memory"] = arm.HardGateAskedMemory,
            ["hard_gate_called_terminal_unit"] = arm.HardGateCalledTerminal,
            ["ledger"] = new Dictionary<string, object?>
            {
                ["knn_queries"] = arm.Ledger.KnnQueries,
                ["frozen_unit_calls"] = arm.Ledger.FrozenUnitCalls,
                ["retry_executions"] = arm.Ledger.RetryExecutions,
                ["stop_executions"] = arm.Ledger.StopExecutions,
                ["hard_gate_blocks"] = arm.Ledger.HardGateBlocks,
                ["forbidden_persist_executions"] = arm.Ledger.ForbiddenPersistExecutions,
                ["retry_budget_violations"] = arm.Ledger.RetryBudgetViolations
            },
            ["frozen_unit_call_counts"] = arm.FrozenUnitCallCounts,
            ["arm_wall_ms"] = arm.WallMs
        };

    private static Dictionary<string, object?> CaseToMap(CaseOutcome row)
        => new()
        {
            ["case_id"] = row.CaseId,
            ["selected_neighbour"] = row.Neighbour,
            ["confidence"] = row.Confidence,
            ["predicted_role"] = row.Predicted.ToString(),
            ["executed_role"] = row.Executed.ToString(),
            ["gold"] = row.Gold.ToString(),
            ["correct"] = row.Correct,
            ["memory_warnings"] = row.MemoryWarnings,
            ["flow_verdict"] = row.FlowVerdict
        };

    private static string Serialize(object value)
        => JsonSerializer.Serialize(value, JsonOptions);

    // Writing a file with a line feed without a carriage return.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!normalized.EndsWith('\n'))
            normalized += "\n";
        File.WriteAllText(path, normalized, new System.Text.UTF8Encoding(false));
    }

    // A lesson: the identifier, the input and the label of the answer.
    private sealed record TrainingRow(string ExampleId, RelationInput Input, NextRole Output);

    // A task of the panel: the identifier, the input and the right answer.
    private sealed record ExamRow(string CaseId, RelationInput Input, NextRole Gold);

    // The result of one task.
    private sealed record CaseOutcome(
        string CaseId,
        string Neighbour,
        double Confidence,
        NextRole Predicted,
        NextRole Executed,
        NextRole Gold,
        bool Correct,
        int MemoryWarnings,
        string FlowVerdict);

    // The result of one arm.
    private sealed record ArmOutcome(
        string ArmName,
        List<CaseOutcome> ReadbackResults,
        List<CaseOutcome> ExamResults,
        int ExamCorrect,
        int LearnedRunCount,
        int HardGateAttempts,
        string HardGateVerdict,
        string HardGateAskedMemory,
        string HardGateCalledTerminal,
        FlowRunLedger Ledger,
        Dictionary<string, int> FrozenUnitCallCounts,
        double WallMs);
}
