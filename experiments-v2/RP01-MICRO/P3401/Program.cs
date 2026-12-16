// The host of experiment P34-PRIMARY-01, subcase P34.1, check profile D02.
//
// One question: will the training label "error or repair" become more accurate if
// it is put by the real nodes of the syntax tree and not by a search for
// a substring in the text.
//
// The order of the run is strictly one and sequential:
//   1) the features of all eight rows through ONE unchanged product
//      extractor (the name of the file is not passed into it);
//   2) the labels of both arms: A is the current product AutoLabel as a whole;
//      B is the same AutoLabel where exactly one bit number 3 is replaced;
//   3) the cold panel: four predictions on an untrained router;
//   4) arm A: one fit of the memory by four lessons, then four
//      examination and four control predictions;
//   5) arm B: the same with its own labels;
//   6) the writing of the raw data and the readings.
//
// The budget: 8 lessons and 20 predictions. There are no warm-ups, repetitions or rechecks.

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P3401Experiment;

public static class Program
{
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3401/results/attempt-0001";

    // The budget assigned by the passport.
    private const int BudgetLessons = 8;
    private const int BudgetPredictions = 20;

    // The actual counters: they grow only at the places of real operations.
    private static int _lessons;
    private static int _predictions;
    private static int _autoLabelCalls;
    private static int _astCriterionCalls;
    private static int _extractorCalls;
    private static int _memoryStateReads;

    public static int Main()
    {
        Directory.CreateDirectory(ResultRoot);
        var started = DateTime.UtcNow;

        try
        {
            Run(started);
            return 0;
        }
        catch (Exception error)
        {
            // A failure is saved as a failure: neither a zero accuracy nor silence.
            var failure = new
            {
                stage = "необработанная ошибка прогона",
                message = error.Message,
                type = error.GetType().FullName,
                stack = error.StackTrace,
                lessons_presented = _lessons,
                predictions_made = _predictions,
                started_utc = started.ToString("o"),
                failed_utc = DateTime.UtcNow.ToString("o"),
            };
            WriteJson("failure.json", failure);
            Console.WriteLine($"ОШИБКА: {error.Message}");
            return 9;
        }
    }

    private static void Run(DateTime started)
    {
        var train = P3401Fixtures.Train;
        var exam = P3401Fixtures.Exam;
        var datasetNames = AgentAlgorithms.PredicateDatasetRouter.DatasetNames;
        var bugFix = P3401Fixtures.BugFixBitIndex;

        // ── 1. The features of eight rows by one and the same extractor ─────────────
        var trainPredicates = train.Select(ExtractPredicates).ToArray();
        var examPredicates = exam.Select(ExtractPredicates).ToArray();

        // ── 2. The labels of both arms ───────────────────────────────────────────────
        var trainLabelsA = train.Select(row => LabelArmA(row.Source)).ToArray();
        var trainLabelsB = train.Select(row => LabelArmB(row.Source)).ToArray();
        var examLabelsA = exam.Select(row => LabelArmA(row.Source)).ToArray();
        var examLabelsB = exam.Select(row => LabelArmB(row.Source)).ToArray();

        // ── 3. The cold panel before any lesson ───────────────────────────────
        var coldRouter = new AgentAlgorithms.PredicateDatasetRouter(k: 1);
        var coldRowsBefore = ReadMemoryRowCount(coldRouter);
        var coldPanel = new List<PredictionRecord>();
        for (var i = 0; i < exam.Count; i++)
        {
            coldPanel.Add(Predict(
                arm: "ХОЛОДНАЯ",
                panel: "экзамен",
                router: coldRouter,
                rowId: exam[i].Id,
                predicates: examPredicates[i],
                gold: exam[i].GoldBugFix,
                bugFixBit: bugFix));
        }

        var coldRowsAfter = ReadMemoryRowCount(coldRouter);

        // ── 4. Arm A ────────────────────────────────────────────────────────
        var armA = RunArm("A", train, exam, trainPredicates, examPredicates, trainLabelsA, bugFix);

        // ── 5. Arm B ────────────────────────────────────────────────────────
        var armB = RunArm("B", train, exam, trainPredicates, examPredicates, trainLabelsB, bugFix);

        // ── 6. The raw data and the readings ─────────────────────────────────────
        var peakWorkingSet = Process.GetCurrentProcess().PeakWorkingSet64;
        var finished = DateTime.UtcNow;

        WriteJson("before.json", new
        {
            meaning = "состояние и входы ДО любого урока",
            experiment = "P34-PRIMARY-01",
            subcase = "P34.1",
            verification_profile = "D02 — C# структура и классификация",
            verification_profile_assigned_by =
                "архитектор родительской сессии; действующий блок паспорта D-секцию не называет",
            dataset_names = datasetNames,
            bugfix_bit_index = bugFix,
            neighbours_k = 1,
            memory_rows_before_any_lesson = coldRowsBefore,
            train_fixtures = train.Select((row, i) => new
            {
                id = row.Id,
                source = row.Source,
                source_sha256 = Sha256(row.Source),
                source_length = row.Source.Length,
                gold_bugfix = row.GoldBugFix,
                predicates = trainPredicates[i],
                label_arm_a = trainLabelsA[i],
                label_arm_b = trainLabelsB[i],
            }).ToArray(),
            exam_fixtures = exam.Select((row, i) => new
            {
                id = row.Id,
                source = row.Source,
                source_sha256 = Sha256(row.Source),
                source_length = row.Source.Length,
                gold_bugfix = row.GoldBugFix,
                predicates = examPredicates[i],
                label_arm_a = examLabelsA[i],
                label_arm_b = examLabelsB[i],
            }).ToArray(),
            cold_panel = coldPanel,
            cold_panel_note =
                "у необученного маршрутизатора Predict возвращает «все шесть наборов данных истинны» "
                + "(строка 33-34 продуктового файла). Это умолчание «брать всё», а не предсказание модели.",
            memory_rows_after_cold_panel = coldRowsAfter,
        });

        WriteJson("arms.json", new
        {
            meaning = "все 20 предсказаний построчно и обе подгонки памяти",
            arms = new[] { armA, armB },
            cold_panel = coldPanel,
            diagnostic_distance_note =
                "таблица расстояний ниже — ДИАГНОСТИЧЕСКИЙ расчёт самого опыта, объясняющий выбор "
                + "ближайшего соседа. Ответы единиц получены продуктовым Predict, а не этой таблицей.",
            diagnostic_distances = BuildDiagnosticDistances(train, exam, trainPredicates, examPredicates),
        });

        var metrics = BuildMetrics(
            train, exam, trainPredicates, examPredicates,
            trainLabelsA, trainLabelsB, examLabelsA, examLabelsB,
            coldPanel, armA, armB, bugFix, datasetNames);

        WriteJson("metrics.json", metrics);

        WriteJson("after.json", new
        {
            meaning = "состояние ПОСЛЕ обоих плеч",
            arm_a_memory_rows = armA.MemoryRowsAfter,
            arm_b_memory_rows = armB.MemoryRowsAfter,
            arm_a_memory_fingerprint = armA.LessonFingerprint,
            arm_b_memory_fingerprint = armB.LessonFingerprint,
            memory_fingerprints_differ = armA.LessonFingerprint != armB.LessonFingerprint,
            peak_working_set_bytes = peakWorkingSet,
            started_utc = started.ToString("o"),
            finished_utc = finished.ToString("o"),
            elapsed_seconds = (finished - started).TotalSeconds,
        });

        WriteJson("status.json", new
        {
            experiment = "P34-PRIMARY-01",
            subcase = "P34.1",
            verification_profile = "D02",
            execution_status = "COMPLETED",
            exit_code = 0,
            budget_lessons_assigned = BudgetLessons,
            budget_lessons_actual = _lessons,
            budget_predictions_assigned = BudgetPredictions,
            budget_predictions_actual = _predictions,
            operations_over_budget = 0,
            operations_outside_the_two_named_counters = new
            {
                note = "ни уроками, ни предсказаниями не являются; перечислены отдельно",
                extractor_calls = _extractorCalls,
                product_autolabel_calls = _autoLabelCalls,
                experimental_ast_criterion_calls = _astCriterionCalls,
                private_memory_field_reads = _memoryStateReads,
            },
            started_utc = started.ToString("o"),
            finished_utc = finished.ToString("o"),
        });

        Console.WriteLine($"уроков {_lessons} из {BudgetLessons}, предсказаний {_predictions} из {BudgetPredictions}");
        Console.WriteLine($"эталон экзамена: {Show(exam.Select(r => r.GoldBugFix))}");
        Console.WriteLine($"холодная панель: {Show(coldPanel.Select(p => p.BugFixAnswer))}");
        Console.WriteLine($"плечо A, экзамен: {Show(armA.ExamPanel.Select(p => p.BugFixAnswer))}");
        Console.WriteLine($"плечо B, экзамен: {Show(armB.ExamPanel.Select(p => p.BugFixAnswer))}");
        Console.WriteLine($"метка A на экзамене: {Show(examLabelsA.Select(l => l.Bits[bugFix]))}");
        Console.WriteLine($"метка B на экзамене: {Show(examLabelsB.Select(l => l.Bits[bugFix]))}");
    }

    // ── One arm as a whole: the fit of the memory and two panels ─────────────────────
    private static ArmRecord RunArm(
        string armName,
        IReadOnlyList<FixtureRow> train,
        IReadOnlyList<FixtureRow> exam,
        PredicateRecord[] trainPredicates,
        PredicateRecord[] examPredicates,
        LabelRecord[] trainLabels,
        int bugFixBit)
    {
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: 1);
        var rowsBefore = ReadMemoryRowCount(router);

        // The lessons: four training rows of this arm. For the rows for which
        // the extractor gave not a single feature the vector of features is empty: this is
        // recorded as it is and not replaced.
        var lessons = new List<(int[] Predicates, bool[] Datasets)>();
        for (var i = 0; i < train.Count; i++)
            lessons.Add((trainPredicates[i].Predicates, trainLabels[i].Bits));

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var clock = Stopwatch.StartNew();
        router.Train(lessons);
        clock.Stop();
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        _lessons += lessons.Count;

        var rowsAfter = ReadMemoryRowCount(router);

        // The examination panel.
        var examAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var examClock = Stopwatch.StartNew();
        var examPanel = new List<PredictionRecord>();
        for (var i = 0; i < exam.Count; i++)
        {
            examPanel.Add(Predict(
                arm: armName, panel: "экзамен", router: router,
                rowId: exam[i].Id, predicates: examPredicates[i],
                gold: exam[i].GoldBugFix, bugFixBit: bugFixBit));
        }

        examClock.Stop();
        var examAllocated = GC.GetAllocatedBytesForCurrentThread() - examAllocatedBefore;

        // The control panel over the same rows on which the training was done. This is an exact
        // return of what was learned and not a generalization.
        var controlAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var controlClock = Stopwatch.StartNew();
        var controlPanel = new List<PredictionRecord>();
        for (var i = 0; i < train.Count; i++)
        {
            controlPanel.Add(Predict(
                arm: armName, panel: "контроль по обучающим строкам", router: router,
                rowId: train[i].Id, predicates: trainPredicates[i],
                gold: train[i].GoldBugFix, bugFixBit: bugFixBit,
                ownLabel: trainLabels[i].Bits[bugFixBit]));
        }

        controlClock.Stop();
        var controlAllocated = GC.GetAllocatedBytesForCurrentThread() - controlAllocatedBefore;

        return new ArmRecord
        {
            Arm = armName,
            LessonsPresented = lessons.Count,
            LessonsWithNonEmptyPredicates = lessons.Count(row => row.Predicates.Length > 0),
            MemoryRowsBefore = rowsBefore,
            MemoryRowsAfter = rowsAfter,
            LessonFingerprint = FingerprintLessons(lessons),
            TrainMilliseconds = clock.Elapsed.TotalMilliseconds,
            TrainAllocatedBytes = trainAllocated,
            ExamMilliseconds = examClock.Elapsed.TotalMilliseconds,
            ExamAllocatedBytes = examAllocated,
            ControlMilliseconds = controlClock.Elapsed.TotalMilliseconds,
            ControlAllocatedBytes = controlAllocated,
            ExamPanel = examPanel,
            TrainControlPanel = controlPanel,
        };
    }

    // ── One prediction by the product Predict ────────────────────────────────
    private static PredictionRecord Predict(
        string arm,
        string panel,
        AgentAlgorithms.PredicateDatasetRouter router,
        string rowId,
        PredicateRecord predicates,
        bool gold,
        int bugFixBit,
        bool? ownLabel = null)
    {
        var answer = router.Predict(predicates.Predicates);
        _predictions++;

        return new PredictionRecord
        {
            Arm = arm,
            Panel = panel,
            RowId = rowId,
            Predicates = predicates.Predicates,
            PredicateExtractionOk = predicates.ExtractionOk,
            FullAnswer = answer,
            BugFixAnswer = answer[bugFixBit],
            Gold = gold,
            Correct = answer[bugFixBit] == gold,
            OwnTrainLabel = ownLabel,
            MatchesOwnTrainLabel = ownLabel.HasValue ? answer[bugFixBit] == ownLabel.Value : null,
        };
    }

    // ── The features: one and the same unchanged product extractor ─────────
    private static PredicateRecord ExtractPredicates(FixtureRow row)
    {
        var extracted = SemanticCompiler.LogicExtractor.Extract(row.Source);
        _extractorCalls++;
        var extractedValue = extracted.Value;

        if (!extracted.IsSuccess || extractedValue is null || extractedValue.Count == 0)
        {
            return new PredicateRecord
            {
                RowId = row.Id,
                ExtractionOk = false,
                FailureReason = string.IsNullOrEmpty(extracted.ErrorMessage)
                    ? "признаков не извлечено"
                    : extracted.ErrorMessage,
                Predicates = [],
                DistinctPredicates = [],
            };
        }

        var sequence = extractedValue.ToArray();
        return new PredicateRecord
        {
            RowId = row.Id,
            ExtractionOk = true,
            FailureReason = null,
            Predicates = sequence,
            DistinctPredicates = sequence.Distinct().OrderBy(value => value).ToArray(),
        };
    }

    // ── Arm A: the current product markup as a whole ────────────────────────
    private static LabelRecord LabelArmA(string source)
    {
        var bits = AgentAlgorithms.PredicateDatasetRouter.AutoLabel(source);
        _autoLabelCalls++;

        var lower = source.ToLowerInvariant();
        return new LabelRecord
        {
            Arm = "A",
            Bits = bits,
            BugFixBit = bits[P3401Fixtures.BugFixBitIndex],
            Why = new
            {
                contains_throw_space = lower.Contains("throw ", StringComparison.Ordinal),
                contains_catch_space_paren = lower.Contains("catch (", StringComparison.Ordinal),
                contains_dot = source.Contains('.'),
            },
        };
    }

    // ── Arm B: the same product vector, exactly one bit is replaced ───────────
    private static LabelRecord LabelArmB(string source)
    {
        var bits = AgentAlgorithms.PredicateDatasetRouter.AutoLabel(source);
        _autoLabelCalls++;

        var decision = P3401AstBugFixCriterion.Decide(source);
        _astCriterionCalls++;

        bits[P3401Fixtures.BugFixBitIndex] = decision.Value;
        return new LabelRecord
        {
            Arm = "B",
            Bits = bits,
            BugFixBit = decision.Value,
            Why = new
            {
                throw_statement_nodes = decision.ThrowStatementNodes,
                catch_clause_nodes = decision.CatchClauseNodes,
                total_syntax_nodes = decision.TotalNodes,
            },
        };
    }

    // ── The reading of the private field of the memory: an observation, not a prediction ────────────
    private static int ReadMemoryRowCount(AgentAlgorithms.PredicateDatasetRouter router)
    {
        _memoryStateReads++;
        var field = typeof(AgentAlgorithms.PredicateDatasetRouter)
            .GetField("_train", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field?.GetValue(router) is System.Collections.ICollection memory)
            return memory.Count;
        return -1;
    }

    // ── The readings ───────────────────────────────────────────────────────────
    private static object BuildMetrics(
        IReadOnlyList<FixtureRow> train,
        IReadOnlyList<FixtureRow> exam,
        PredicateRecord[] trainPredicates,
        PredicateRecord[] examPredicates,
        LabelRecord[] trainLabelsA,
        LabelRecord[] trainLabelsB,
        LabelRecord[] examLabelsA,
        LabelRecord[] examLabelsB,
        List<PredictionRecord> coldPanel,
        ArmRecord armA,
        ArmRecord armB,
        int bugFixBit,
        string[] datasetNames)
    {
        var examGold = exam.Select(row => row.GoldBugFix).ToArray();
        var trainGold = train.Select(row => row.GoldBugFix).ToArray();

        // The limit of a constant answer: the reference of the exam is two truths and two falsehoods.
        var goldTrue = examGold.Count(value => value);
        var goldFalse = examGold.Length - goldTrue;
        var constantCeiling = Math.Max(goldTrue, goldFalse);

        // The match of the other five bits between the arms.
        var otherBits = Enumerable.Range(0, datasetNames.Length)
            .Where(index => index != bugFixBit).ToArray();

        var allParityList = new List<ParityRecord>();
        for (var i = 0; i < train.Count; i++)
        {
            allParityList.Add(ParityRow(
                $"метка, обучающая строка {train[i].Id}",
                trainLabelsA[i].Bits, trainLabelsB[i].Bits, otherBits, datasetNames));
        }

        for (var i = 0; i < exam.Count; i++)
        {
            allParityList.Add(ParityRow(
                $"метка, экзаменационная строка {exam[i].Id}",
                examLabelsA[i].Bits, examLabelsB[i].Bits, otherBits, datasetNames));
        }

        for (var i = 0; i < exam.Count; i++)
        {
            allParityList.Add(ParityRow(
                $"ответ, экзаменационная строка {exam[i].Id}",
                armA.ExamPanel[i].FullAnswer, armB.ExamPanel[i].FullAnswer, otherBits, datasetNames));
        }

        var allParity = allParityList.ToArray();

        return new
        {
            meaning = "показатели опыта; слева признак «ошибка/починка», остальные пять битов — только на совпадение",
            bugfix_bit_index = bugFixBit,
            exam_gold = examGold,
            train_gold = trainGold,

            constant_answer_control = new
            {
                meaning = "сколько даст постоянный ответ, не различающий строки",
                exam_gold_true = goldTrue,
                exam_gold_false = goldFalse,
                ceiling_correct_of_four = constantCeiling,
                note = "результат на уровне предела — отсутствие различения, а не успех",
            },

            // Layer 1: the producer of the label itself, the assigned factor of the experiment.
            label_producer_vs_gold = new
            {
                meaning = "точность САМОГО производителя метки против независимого эталона",
                train_arm_a_correct = CountCorrect(trainLabelsA.Select(l => l.Bits[bugFixBit]), trainGold),
                train_arm_b_correct = CountCorrect(trainLabelsB.Select(l => l.Bits[bugFixBit]), trainGold),
                exam_arm_a_correct = CountCorrect(examLabelsA.Select(l => l.Bits[bugFixBit]), examGold),
                exam_arm_b_correct = CountCorrect(examLabelsB.Select(l => l.Bits[bugFixBit]), examGold),
                of_total = 4,
                train_arm_a_answers = trainLabelsA.Select(l => l.Bits[bugFixBit]).ToArray(),
                train_arm_b_answers = trainLabelsB.Select(l => l.Bits[bugFixBit]).ToArray(),
                exam_arm_a_answers = examLabelsA.Select(l => l.Bits[bugFixBit]).ToArray(),
                exam_arm_b_answers = examLabelsB.Select(l => l.Bits[bugFixBit]).ToArray(),
            },

            // Layer 2: the answer of the trained router.
            router_answer_vs_gold = new
            {
                meaning = "точность ОТВЕТА обученного маршрутизатора против того же эталона",
                cold_correct = coldPanel.Count(p => p.Correct),
                arm_a_exam_correct = armA.ExamPanel.Count(p => p.Correct),
                arm_b_exam_correct = armB.ExamPanel.Count(p => p.Correct),
                of_total = 4,
                cold_answers = coldPanel.Select(p => p.BugFixAnswer).ToArray(),
                arm_a_exam_answers = armA.ExamPanel.Select(p => p.BugFixAnswer).ToArray(),
                arm_b_exam_answers = armB.ExamPanel.Select(p => p.BugFixAnswer).ToArray(),
                distinct_answers_arm_a = armA.ExamPanel.Select(p => p.BugFixAnswer).Distinct().Count(),
                distinct_answers_arm_b = armB.ExamPanel.Select(p => p.BugFixAnswer).Distinct().Count(),
            },

            train_control = new
            {
                meaning = "ответы на тех же строках, на которых учились: точный возврат выученного, не обобщение",
                is_exact_memory_probe = true,
                arm_a_answers = armA.TrainControlPanel.Select(p => p.BugFixAnswer).ToArray(),
                arm_b_answers = armB.TrainControlPanel.Select(p => p.BugFixAnswer).ToArray(),
                arm_a_matches_own_label = armA.TrainControlPanel.Count(p => p.MatchesOwnTrainLabel == true),
                arm_b_matches_own_label = armB.TrainControlPanel.Count(p => p.MatchesOwnTrainLabel == true),
                arm_a_correct_vs_gold = armA.TrainControlPanel.Count(p => p.Correct),
                arm_b_correct_vs_gold = armB.TrainControlPanel.Count(p => p.Correct),
                of_total = 4,
            },

            five_other_bits_parity = new
            {
                meaning = "остальные пять битов сверяются ТОЛЬКО на совпадение между плечами",
                checked_bits = otherBits.Select(index => datasetNames[index]).ToArray(),
                rows_checked = allParity.Length,
                rows_identical = allParity.Count(row => row.Identical),
                rows = allParity,
            },

            predicate_representation = new
            {
                meaning = "что извлекатель признаков фактически дал на этих строках",
                train = trainPredicates.Select(p => new
                {
                    p.RowId, p.ExtractionOk, p.FailureReason, p.Predicates, p.DistinctPredicates,
                }).ToArray(),
                exam = examPredicates.Select(p => new
                {
                    p.RowId, p.ExtractionOk, p.FailureReason, p.Predicates, p.DistinctPredicates,
                }).ToArray(),
                train_rows_without_predicates = trainPredicates.Count(p => !p.ExtractionOk),
                exam_rows_without_predicates = examPredicates.Count(p => !p.ExtractionOk),
                distinct_train_predicate_sets = trainPredicates
                    .Select(p => string.Join(",", p.DistinctPredicates)).Distinct().Count(),
                distinct_exam_predicate_sets = examPredicates
                    .Select(p => string.Join(",", p.DistinctPredicates)).Distinct().Count(),
            },

            budget = new
            {
                lessons_assigned = BudgetLessons,
                lessons_actual = _lessons,
                predictions_assigned = BudgetPredictions,
                predictions_actual = _predictions,
                over_budget_operations = 0,
                separately_counted_not_lessons_not_predictions = new
                {
                    extractor_calls = _extractorCalls,
                    product_autolabel_calls = _autoLabelCalls,
                    experimental_ast_criterion_calls = _astCriterionCalls,
                    private_memory_field_reads = _memoryStateReads,
                },
            },

            cost = new
            {
                arm_a_train_ms = armA.TrainMilliseconds,
                arm_b_train_ms = armB.TrainMilliseconds,
                arm_a_train_allocated_bytes = armA.TrainAllocatedBytes,
                arm_b_train_allocated_bytes = armB.TrainAllocatedBytes,
                arm_a_exam_ms = armA.ExamMilliseconds,
                arm_b_exam_ms = armB.ExamMilliseconds,
                arm_a_exam_allocated_bytes = armA.ExamAllocatedBytes,
                arm_b_exam_allocated_bytes = armB.ExamAllocatedBytes,
                arm_a_control_ms = armA.ControlMilliseconds,
                arm_b_control_ms = armB.ControlMilliseconds,
                order_note = "порядок плеч зафиксирован A→B; разницу времени одному фактору приписывать нельзя",
            },

            model_shape = new
            {
                neural_updates = 0,
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                layers_note = "нейронной модели нет: обучаемая память — список размеченных наборов признаков",
                unit_flow_levels = "не применимо: продуктовый класс не является ILogicalUnit/ILogicalFlow",
            },
        };
    }

    private static ParityRecord ParityRow(string what, bool[] left, bool[] right, int[] bits, string[] names)
    {
        var differing = bits.Where(index => left[index] != right[index]).ToArray();
        return new ParityRecord
        {
            What = what,
            Identical = differing.Length == 0,
            DifferingBits = differing.Select(index => names[index]).ToArray(),
            ArmA = bits.Select(index => left[index]).ToArray(),
            ArmB = bits.Select(index => right[index]).ToArray(),
        };
    }

    private static int CountCorrect(IEnumerable<bool> answers, bool[] gold)
        => answers.Select((value, index) => value == gold[index]).Count(correct => correct);

    // The diagnostic table of distances: it explains the choice of a neighbour and does not enter the answer.
    private static object BuildDiagnosticDistances(
        IReadOnlyList<FixtureRow> train,
        IReadOnlyList<FixtureRow> exam,
        PredicateRecord[] trainPredicates,
        PredicateRecord[] examPredicates)
    {
        var rows = new List<object>();

        void AddRow(string rowId, string panel, int[] queryPredicates)
        {
            var distances = trainPredicates.Select((candidate, index) => new
            {
                train_row = train[index].Id,
                distance = Jaccard(queryPredicates, candidate.DistinctPredicates),
            }).ToArray();

            var best = distances.OrderBy(entry => entry.distance).First();
            rows.Add(new
            {
                query_row = rowId,
                query_panel = panel,
                query_predicates = queryPredicates,
                distances,
                nearest_by_stable_order = best.train_row,
                nearest_distance = best.distance,
                ties_at_nearest = distances.Count(entry => Math.Abs(entry.distance - best.distance) < 1e-12),
            });
        }

        for (var i = 0; i < exam.Count; i++)
            AddRow(exam[i].Id, "экзамен", examPredicates[i].DistinctPredicates);

        for (var i = 0; i < train.Count; i++)
            AddRow(train[i].Id, "контроль по обучающим строкам", trainPredicates[i].DistinctPredicates);

        return rows;
    }

    private static double Jaccard(int[] left, int[] right)
    {
        var leftSet = new HashSet<int>(left);
        var rightSet = new HashSet<int>(right);
        var intersection = leftSet.Count(rightSet.Contains);
        var union = leftSet.Count + rightSet.Count - intersection;
        return union == 0 ? 0.0 : 1.0 - (double)intersection / union;
    }

    private static string FingerprintLessons(List<(int[] Predicates, bool[] Datasets)> lessons)
    {
        var text = string.Join(";", lessons.Select(row =>
            string.Join(",", row.Predicates) + "|" + string.Join(",", row.Datasets.Select(b => b ? "1" : "0"))));
        return Sha256(text);
    }

    private static string Sha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Show(IEnumerable<bool> values)
        => string.Join(" ", values.Select(value => value ? "истина" : "ложь"));

    // Writing in UTF-8 without a byte order mark, only LF line feeds.
    private static void WriteJson(string fileName, object payload)
    {
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
        var normalized = json.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
        File.WriteAllText(Path.Combine(ResultRoot, fileName), normalized, new UTF8Encoding(false));
    }
}

// ── The records of the raw data ──────────────────────────────────────────────────────

public sealed class PredicateRecord
{
    public required string RowId { get; init; }
    public required bool ExtractionOk { get; init; }
    public string? FailureReason { get; init; }
    public required int[] Predicates { get; init; }
    public required int[] DistinctPredicates { get; init; }
}

public sealed class LabelRecord
{
    public required string Arm { get; init; }
    public required bool[] Bits { get; init; }
    public required bool BugFixBit { get; init; }
    public required object Why { get; init; }
}

public sealed class PredictionRecord
{
    public required string Arm { get; init; }
    public required string Panel { get; init; }
    public required string RowId { get; init; }
    public required int[] Predicates { get; init; }
    public required bool PredicateExtractionOk { get; init; }
    public required bool[] FullAnswer { get; init; }
    public required bool BugFixAnswer { get; init; }
    public required bool Gold { get; init; }
    public required bool Correct { get; init; }
    public bool? OwnTrainLabel { get; init; }
    public bool? MatchesOwnTrainLabel { get; init; }
}

public sealed class ParityRecord
{
    public required string What { get; init; }
    public required bool Identical { get; init; }
    public required string[] DifferingBits { get; init; }
    public required bool[] ArmA { get; init; }
    public required bool[] ArmB { get; init; }
}

public sealed class ArmRecord
{
    public required string Arm { get; init; }
    public required int LessonsPresented { get; init; }
    public required int LessonsWithNonEmptyPredicates { get; init; }
    public required int MemoryRowsBefore { get; init; }
    public required int MemoryRowsAfter { get; init; }
    public required string LessonFingerprint { get; init; }
    public required double TrainMilliseconds { get; init; }
    public required long TrainAllocatedBytes { get; init; }
    public required double ExamMilliseconds { get; init; }
    public required long ExamAllocatedBytes { get; init; }
    public required double ControlMilliseconds { get; init; }
    public required long ControlAllocatedBytes { get; init; }
    public required List<PredictionRecord> ExamPanel { get; init; }
    public required List<PredictionRecord> TrainControlPanel { get; init; }
}
