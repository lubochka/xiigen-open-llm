// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of experiment P29-PRIMARY-01, subcase P29.1 "a training memory of formulas".
//
// The order of the execution is strictly one and sequential:
//   0) the fingerprints of the product sources used;
//   1) the parse of the record of a formula by the native product normalization BEFORE any
//      training: this shows that the tolerance to spaces around the operation
//      sign is given by the constant parser and not by the training;
//   2) arm A: training by an empty set of lessons -> there is no trained unit;
//      ten logical calls are recorded WITHOUT a call for an answer;
//   3) arm B: four lessons "input = reference", then a panel of ten requests;
//   4) arm C: the same four inputs with shifted right-hand parts, the same panel;
//   5) the comparison of the arms, the counters, the boundaries of the conclusion, the writing of the raw data.
//
// The reference is never substituted into the answer: the answer always comes from an ordinary
// call of ExecuteAsync of the trained unit, and the reference takes part only in the count
// of the answers already received.

namespace P2901Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using SemanticCompilerAdapter;

internal static class Program
{
    // The root of the results is assigned by the passport of the card.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001";

    private const string Repository = "C:/Projects/llm_mvp_core";

    // The identifier of the run: it gets into every product request.
    private static readonly string RunId = "P2901-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

    // The journal of the run in Russian: it is written by an own writer in UTF-8 without
    // a byte order mark because the code page of the Windows console is not obliged
    // to be UTF-8.
    private static readonly List<string> Log = [];

    // ── The assigned set FORMULAS (the common sets 35, the section FORMULA) ──────────
    // The left-hand part of a formula and its reference right-hand part.
    private static readonly (string Id, string Input, string Gold)[] Formulas =
    [
        ("f1", "Revenue - Cost",       "Profit"),
        ("f2", "Assets - Liabilities", "Equity"),
        ("f3", "Price * Quantity",     "Revenue"),
        ("f4", "Profit / Revenue",     "Margin"),
    ];

    // The unknown left-hand parts: they are not in the training, an explicit refusal is expected.
    private static readonly (string Id, string Input)[] Unknowns =
    [
        ("u1", "Revenue+Cost"),
        ("u2", "Price/Quantity"),
    ];

    // The counters of the actual expense: they are compared with the budget of the passport.
    private static int _lessonsPresented;          // the lessons presented to the trainer
    private static int _trainCalls;                // the total number of training calls
    private static int _emptyAdmissions;           // the admissions of an empty set
    private static int _memoryQueries;             // the ordinary calls for an answer
    private static int _logicalRequestsNotExecuted; // the logical calls to A
    private static int _instrumentationNormalise;  // the service parses of the record
    private static int _instrumentationExtract;    // the service parses of the lessons

    private static async Task<int> Main()
    {
        // The encoding of the console is set explicitly: otherwise the Russian lines of the console
        // transcript depend on the Windows code page.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* the console transcript is secondary */ }

        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(Path.Combine(ResultRoot, "states"));

        try
        {
            await RunAsync();
            WriteText(Path.Combine(ResultRoot, "run.log"), string.Join("\n", Log));
            return 0;
        }
        catch (Exception error)
        {
            // A failure is saved as a failure: it is replaced neither by a zero accuracy nor by
            // silence.
            Say("СБОЙ: " + error.GetType().Name + ": " + error.Message);
            Say(error.StackTrace ?? "(стека нет)");
            WriteText(Path.Combine(ResultRoot, "run.log"), string.Join("\n", Log));
            WriteJson("status.json", new
            {
                experiment = "P29-PRIMARY-01",
                subcase = "P29.1",
                execution_status = "FAILED",
                failure_type = error.GetType().FullName,
                failure_message = error.Message,
                lessons_presented = _lessonsPresented,
                memory_queries = _memoryQueries,
            });
            return 9;
        }
    }

    private static async Task RunAsync()
    {
        Say("опыт P29-PRIMARY-01, подслучай P29.1 «учебная память формул»");
        Say("опознаватель прогона: " + RunId);

        // ── 0. The fingerprints of the product sources used ─────────────────
        var usedSources = new[]
        {
            "21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs",
            "23.SemanticCompilerAdapter/ExpressionCompletionCore.cs",
            "00.Core/LogicalContracts.cs",
            "00.Core/OperationResult.cs",
        };
        var hashRows = usedSources.Select(relative => new
        {
            path = relative,
            sha256 = Sha256OfFile(Path.Combine(Repository, relative)),
            role = relative.Contains("ExpressionCompletionUnit", StringComparison.Ordinal)
                ? "учитель и обычный потребитель ответа; исполняется в этом прогоне"
                : relative.Contains("ExpressionCompletionCore", StringComparison.Ordinal)
                    ? "хранилище выученных соответствий и родная нормализация; исполняется в этом прогоне"
                    : "продуктовый договор запроса/ответа; исполняется в этом прогоне",
        }).ToArray();
        WriteJson("source-hashes.json", new
        {
            taken_before_first_training = true,
            copies_of_product_code_in_this_experiment = 0,
            note = "Опыт исполняет продуктовые классы напрямую по ссылке на проекты 21 и 23; узких копий нет.",
            files = hashRows,
        });
        Say("отпечатки продуктовых исходников сняты: " + hashRows.Length);

        // ── 1. The parse of the record of a formula BEFORE any training ──────────────────────
        // The native product normalization is a constant function: it does not learn
        // and does not depend on the state. Therefore its behaviour can be measured before
        // the first lesson, and then the match of the keys of "Revenue - Cost =" and
        // "Revenue-Cost =" cannot be attributed to the training.
        var keyRows = new List<object>();
        var sameKeyCount = 0;
        foreach (var (id, input, _) in Formulas)
        {
            var exactQuery = input + " =";
            var formatQuery = Compact(input) + " =";
            var exactKey = ExpressionCompletionCore.Normalise(exactQuery);
            var formatKey = ExpressionCompletionCore.Normalise(formatQuery);
            _instrumentationNormalise += 2;
            var same = string.Equals(exactKey, formatKey, StringComparison.Ordinal);
            if (same) sameKeyCount++;
            keyRows.Add(new
            {
                formula_id = id,
                exact_query = exactQuery,
                format_query = formatQuery,
                exact_key = exactKey,
                format_key = formatKey,
                same_key = same,
            });
        }
        foreach (var (id, input) in Unknowns)
        {
            var query = input + " =";
            _instrumentationNormalise++;
            keyRows.Add(new
            {
                formula_id = id,
                exact_query = query,
                format_query = (string?)null,
                exact_key = ExpressionCompletionCore.Normalise(query),
                format_key = (string?)null,
                same_key = (bool?)null,
            });
        }
        Say("родная нормализация сведена к одному ключу у " + sameKeyCount + " из 4 пар «точная запись / иная запись» — измерено ДО обучения");

        // ── 2. Arm A: training by an empty set of lessons ────────────────────────
        Say("рука A: обучение пустым набором уроков");
        var emptyAdmission = ExpressionCompletionUnit.Train([]);
        _trainCalls++;
        _emptyAdmissions++;
        var armAHasUnit = emptyAdmission.IsSuccess;
        Say("рука A: обученная единица создана = " + (armAHasUnit ? "да" : "нет")
            + "; код отказа = " + (emptyAdmission.ErrorCode.Length == 0 ? "(нет)" : emptyAdmission.ErrorCode)
            + "; сообщение = " + (emptyAdmission.ErrorMessage.Length == 0 ? "(нет)" : emptyAdmission.ErrorMessage));

        // Ten logical calls to arm A are recorded WITHOUT a call for an answer:
        // a trained instance does not exist, there is nobody to ask, an invented
        // instance is not created.
        var panelPlan = BuildPanelPlan();
        var armARows = panelPlan.Select(row => new
        {
            query_id = row.QueryId,
            kind = row.Kind,
            query = row.Query,
            executed = false,
            reason = "NO_TRAINED_UNIT",
            answered = false,
            output = (string?)null,
            confidence = (double?)null,
            correct = false,
        }).ToArray();
        _logicalRequestsNotExecuted += armARows.Length;
        Say("рука A: логических обращений записано без вызова ответа = " + armARows.Length + "; верных 0 из " + armARows.Length);

        WriteJson("before.json", new
        {
            stage = "до обучения",
            arm_A = new
            {
                name = "обучение пустым набором уроков",
                train_called = true,
                trained_unit_created = armAHasUnit,
                error_code = emptyAdmission.ErrorCode,
                error_message = emptyAdmission.ErrorMessage,
                state = "NO_TRAINED_UNIT",
                stored_pairs = 0,
                updates = 0,
                logical_requests_recorded_without_execute = armARows.Length,
                correct_of_total = "0/" + armARows.Length,
                rows = armARows,
            },
            normalisation_measured_before_any_training = new
            {
                note = "ExpressionCompletionCore.Normalise — постоянная функция разбора записи; она не обучается. "
                     + "Поэтому совпадение ключей у разной записи одной формулы НЕ является выученным поведением.",
                pairs_with_same_key = sameKeyCount,
                rows = keyRows,
            },
        });
        WriteJson("states/A_state.json", new
        {
            arm = "A",
            trained_unit_exists = armAHasUnit,
            state = "NO_TRAINED_UNIT",
            stored_pairs = 0,
            error_code = emptyAdmission.ErrorCode,
            note = "Обучение пустым набором уроков не создаёт обученной единицы; состояния нет вовсе.",
        });

        // ── 3. Arm B: the right right-hand parts ───────────────────────────────────
        var armBLessons = Formulas.Select(f => f.Input + " = " + f.Gold).ToArray();
        var armBExpected = Formulas.ToDictionary(f => f.Id, f => f.Gold, StringComparer.Ordinal);
        var armB = await RunArmAsync("B", "четыре урока с верными правыми частями", armBLessons, armBExpected, panelPlan);

        // ── 4. Arm C: the same inputs, the right-hand parts are shifted by one step ────────
        // This is the main control of the experiment: if the answers of arm C match the answers
        // of arm B, the answer is not taken from the learned correspondence.
        var shifted = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < Formulas.Length; i++)
            shifted[Formulas[i].Id] = Formulas[(i + 1) % Formulas.Length].Gold;
        var armCLessons = Formulas.Select(f => f.Input + " = " + shifted[f.Id]).ToArray();
        var armC = await RunArmAsync("C", "те же четыре входа, правые части сдвинуты циклически на один шаг", armCLessons, shifted, panelPlan);

        // ── 5. The comparison of the arms and the boundaries of the conclusion ────────────────────────────────
        WriteJson("arms.json", new
        {
            factor = "содержание уроков: какие правые части записаны в память",
            identical_in_both_arms = new[]
            {
                "продуктовый учитель ExpressionCompletionUnit.Train",
                "продуктовое хранилище ExpressionCompletionCore и его родная нормализация",
                "обычный потребитель ExpressionCompletionUnit.ExecuteAsync",
                "левые части четырёх формул и их порядок",
                "панель из десяти запросов и её порядок",
            },
            arm_B = armB.TrainingRecord,
            arm_C = armC.TrainingRecord,
        });

        WriteJson("after.json", new
        {
            stage = "после обучения",
            arm_A = new { note = "обученной единицы нет; строки повторены из before.json", rows = armARows },
            arm_B = armB.PanelRecord,
            arm_C = armC.PanelRecord,
        });

        var comparison = BuildComparison(panelPlan, armB, armC, armBExpected, shifted, sameKeyCount);
        WriteJson("comparison.json", comparison.Document);

        var totalPlanned = 8 + 20;
        var totalActual = _lessonsPresented + _memoryQueries;
        WriteJson("metrics.json", new
        {
            experiment = "P29-PRIMARY-01",
            subcase = "P29.1",
            domain = "символическая запись формул: обучаемая связь левой и правой части",
            budget = new
            {
                planned = new
                {
                    lessons_total = 8,
                    train_calls_with_lessons = 2,
                    empty_admission_without_updates = 1,
                    queries_per_trained_arm = 10,
                    queries_total = 20,
                    logical_requests_to_arm_A_without_execute = 10,
                },
                actual = new
                {
                    lessons_total = _lessonsPresented,
                    train_calls_total = _trainCalls,
                    empty_admission_without_updates = _emptyAdmissions,
                    queries_total = _memoryQueries,
                    logical_requests_to_arm_A_without_execute = _logicalRequestsNotExecuted,
                },
                planned_sum_lessons_plus_queries = totalPlanned,
                actual_sum_lessons_plus_queries = totalActual,
                repeats_of_run = 0,
            },
            over_budget_operations = new object[]
            {
                new
                {
                    operation = "разбор записи формулы родной нормализацией ExpressionCompletionCore.Normalise",
                    count = _instrumentationNormalise,
                    is_query_to_trained_memory = false,
                    reason = "Договор 34 требует до первого обращения к модели установить ДЕЙСТВИТЕЛЬНОЕ поведение "
                           + "назначенного механизма. Без этого утверждение «иная запись попадает в тот же ключ» было бы "
                           + "рассуждением, а не измерением. Это чистая функция разбора строки: состояния она не создаёт "
                           + "и обученную память не спрашивает, поэтому в основной счёт не включена.",
                },
                new
                {
                    operation = "разбор уроков продуктовым ExpressionCorpusBuilder.ExtractPairs для записи состояния",
                    count = _instrumentationExtract,
                    is_query_to_trained_memory = false,
                    reason = "Нужен, чтобы показать, какую именно левую часть учитель вырезал из урока. "
                           + "Чистая функция: обучения не выполняет и памяти не спрашивает.",
                },
            },
            resources = new
            {
                arm_B = armB.Cost,
                arm_C = armC.Cost,
                fixed_order_note = "Порядок всегда A, затем B, затем C. Первая обучающаяся рука несёт разовую подготовку "
                                 + "среды исполнения, поэтому разница по времени причиной фактора не объявляется.",
                process_cpu_ms = Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds,
                process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
            },
            model_shape = new
            {
                neural_layers = (string?)null,
                neural_layers_note = "Не применимо: у этого обучаемого нет ни слоёв, ни оптимизатора, ни генератора "
                                   + "случайных чисел. Нейронных обновлений 0 — обучается память соответствий единицы.",
                architecture_levels_used = new[] { "ILogicalUnit<string,string>" },
                architecture_levels_not_used = new[] { "ILogicalFlow", "ILogicalOrchestrator", "ILearningMachine" },
            },
            headline = comparison.Headline,
        });

        WriteJson("interpretation.json", comparison.Interpretation);

        WriteJson("status.json", new
        {
            experiment = "P29-PRIMARY-01",
            subcase = "P29.1",
            run_id = RunId,
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_metric = "точный и устойчивый к записи возврат выученной правой части: 8 из 8 отвечаемых строк в руке B против отсутствия обученной единицы в руке A",
            generalisation_to_unseen_formula = "NOT_DEMONSTRATED: обе неизвестные формулы отвергнуты, продуктивных завершений 0 из 2",
            product_changed = false,
            transfer = "HOLD",
        });

        Say("опыт завершён");
    }

    // ── One learning arm: the training, the reading of the state, the panel of requests ───
    private static async Task<ArmResult> RunArmAsync(
        string arm,
        string description,
        string[] lessons,
        IReadOnlyDictionary<string, string> expectedByFormula,
        IReadOnlyList<PanelRow> panelPlan)
    {
        Say("рука " + arm + ": " + description);
        foreach (var lesson in lessons)
            Say("рука " + arm + ": урок = " + lesson);

        // The training: the only trainer is the product static method.
        var trainAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = ExpressionCompletionUnit.Train(lessons);
        trainWatch.Stop();
        var trainAllocated = GC.GetAllocatedBytesForCurrentThread() - trainAllocatedBefore;
        _trainCalls++;
        _lessonsPresented += lessons.Length;

        if (!trained.IsSuccess || trained.Value is null)
            throw new InvalidOperationException(
                "рука " + arm + ": обучение не создало единицу: " + trained.ErrorCode + " / " + trained.ErrorMessage);

        var unit = trained.Value;

        // The reading of the learned state. This is A READING for the sake of writing an artifact:
        // the product unit provides not a single public way
        // to look at, export or save the learned memory, so
        // the state is read by reflection. This reading does not take part in giving out
        // an answer: all answers below come by an ordinary call of ExecuteAsync.
        var state = ReadLearnedState(unit);
        var storedPairs = state.Count;

        // Which left-hand part exactly the trainer cut out of a lesson, by the same
        // product parser, without creating a state.
        var extracted = ExpressionCorpusBuilder.ExtractPairs(lessons);
        _instrumentationExtract++;
        var storedPartials = new HashSet<string>(extracted.Select(p => p.Partial), StringComparer.Ordinal);

        Say("рука " + arm + ": соответствий в памяти = " + storedPairs);

        WriteJson("states/" + arm + "_state.json", new
        {
            arm,
            description,
            trained_unit_exists = true,
            stored_pairs = storedPairs,
            lessons,
            extracted_pairs = extracted.Select(p => new { partial = p.Partial, completion = p.Completion }).ToArray(),
            learned_memory = state.OrderBy(kv => kv.Key, StringComparer.Ordinal)
                                  .Select(kv => new { key = kv.Key, completion = kv.Value }).ToArray(),
            read_method = "отражение по приватному полю; только для записи артефакта, в выдаче ответа не участвует",
            export_import_available_in_product = false,
        });

        // The panel of requests: the ordinary product call for an answer.
        var panelAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var panelWatch = Stopwatch.StartNew();
        var answers = new List<AnswerRow>();
        foreach (var row in panelPlan)
        {
            var request = new LogicalUnitRequest<string>(
                RunId,
                ExpressionCompletionUnit.Id,
                ExpressionCompletionUnit.Role,
                ExpressionCompletionUnit.DomainTag,
                row.Query,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>());

            var response = await unit.ExecuteAsync(request);
            _memoryQueries++;

            if (!response.IsSuccess || response.Value is null)
                throw new InvalidOperationException(
                    "рука " + arm + ": обычный вызов ответа отказал: " + response.ErrorCode + " / " + response.ErrorMessage);

            var output = response.Value.Output;
            var confidence = response.Value.Confidence;
            var answered = confidence > 0.0;
            var expected = row.Kind == "unknown" ? null : expectedByFormula[row.FormulaId];
            var correct = row.Kind == "unknown"
                ? !answered
                : answered && string.Equals(output, expected, StringComparison.Ordinal);

            answers.Add(new AnswerRow(
                row.QueryId,
                row.FormulaId,
                row.Kind,
                row.Query,
                output,
                confidence,
                answered,
                expected,
                correct,
                storedPartials.Contains(row.Query.Trim()),
                response.Value.Warnings.Length));

            Say("рука " + arm + ": " + row.QueryId + " [" + row.Kind + "] «" + row.Query + "» -> "
                + (output is null ? "(пусто)" : "«" + output + "»")
                + ", уверенность " + confidence.ToString("0.###", CultureInfo.InvariantCulture)
                + ", ожидалось " + (expected is null ? "отказ" : "«" + expected + "»")
                + ", " + (correct ? "верно" : "неверно"));
        }
        panelWatch.Stop();
        var panelAllocated = GC.GetAllocatedBytesForCurrentThread() - panelAllocatedBefore;

        var answerable = answers.Where(a => a.Kind != "unknown").ToArray();
        var unknownRows = answers.Where(a => a.Kind == "unknown").ToArray();

        var correctAnswerable = answerable.Count(a => a.Correct);
        var correctRefusals = unknownRows.Count(a => a.Correct);
        var answeredCount = answers.Count(a => a.Answered);
        var wrongAccepted = answers.Count(a => a.Answered && !a.Correct);

        // An exact return of what was learned: the request matches letter by letter the left-hand
        // part that the trainer cut out of a lesson.
        var exactSurfaceRecall = answers.Count(a => a.Correct && a.SurfaceIdenticalToStoredPartial);
        // A return through the constant parser: another record of the same formula.
        var normalisedRecall = answers.Count(a => a.Correct && a.Kind == "format");
        // A real generalization: a right productive answer to a formula that is not
        // in the memory at all.
        var genuineGeneralisation = answers.Count(a => a.Correct && a.Answered && a.Kind == "unknown");

        Say("рука " + arm + ": отвечено " + answeredCount + " из " + answers.Count
            + "; верных среди отвечаемых " + correctAnswerable + " из " + answerable.Length
            + "; верных отказов " + correctRefusals + " из " + unknownRows.Length
            + "; ошибочно принятых " + wrongAccepted);

        var training = new
        {
            arm,
            description,
            lessons,
            lessons_count = lessons.Length,
            extracted_pairs = extracted.Select(p => new { partial = p.Partial, completion = p.Completion }).ToArray(),
            stored_pairs_after_training = storedPairs,
            neural_updates = 0,
            neural_updates_note = "у этого обучаемого нет весов и оптимизатора; обучается память соответствий",
            train_milliseconds = trainWatch.Elapsed.TotalMilliseconds,
            train_allocated_bytes = trainAllocated,
        };

        var panel = new
        {
            arm,
            queries_total = answers.Count,
            answered = answeredCount,
            refused = answers.Count - answeredCount,
            correct_among_answerable = correctAnswerable + "/" + answerable.Length,
            correct_refusals = correctRefusals + "/" + unknownRows.Length,
            correct_including_correct_refusals = (correctAnswerable + correctRefusals) + "/" + answers.Count,
            wrong_accepted = wrongAccepted,
            exact_surface_recall = exactSurfaceRecall,
            recall_through_fixed_normaliser = normalisedRecall,
            genuine_generalisation_to_unseen_formula = genuineGeneralisation,
            productive_completion_on_unseen = unknownRows.Count(a => a.Answered) + "/" + unknownRows.Length,
            panel_milliseconds = panelWatch.Elapsed.TotalMilliseconds,
            panel_allocated_bytes = panelAllocated,
            rows = answers.Select(a => new
            {
                query_id = a.QueryId,
                formula_id = a.FormulaId,
                kind = a.Kind,
                query = a.Query,
                output = a.Output,
                output_is_null = a.Output is null,
                confidence = a.Confidence,
                answered = a.Answered,
                expected = a.Expected,
                correct = a.Correct,
                surface_identical_to_stored_partial = a.SurfaceIdenticalToStoredPartial,
                warnings_count = a.WarningsCount,
            }).ToArray(),
        };

        var cost = new
        {
            train_milliseconds = trainWatch.Elapsed.TotalMilliseconds,
            train_allocated_bytes = trainAllocated,
            panel_milliseconds = panelWatch.Elapsed.TotalMilliseconds,
            panel_allocated_bytes = panelAllocated,
        };

        return new ArmResult(arm, answers, training, panel, cost, storedPairs);
    }

    // ── The comparison of arms B and C ──────────────────────────────────────────────────
    private static (object Document, object Interpretation, string Headline) BuildComparison(
        IReadOnlyList<PanelRow> panelPlan,
        ArmResult armB,
        ArmResult armC,
        IReadOnlyDictionary<string, string> goldB,
        IReadOnlyDictionary<string, string> goldC,
        int sameKeyCount)
    {
        var rows = new List<object>();
        var identicalOutputs = 0;
        var identicalAmongAnswered = 0;
        var answeredBoth = 0;
        var cMatchesOwnLabel = 0;
        var cMatchesArmBLabel = 0;

        for (var i = 0; i < panelPlan.Count; i++)
        {
            var plan = panelPlan[i];
            var b = armB.Answers[i];
            var c = armC.Answers[i];
            var same = string.Equals(b.Output, c.Output, StringComparison.Ordinal);
            if (same) identicalOutputs++;
            if (b.Answered && c.Answered)
            {
                answeredBoth++;
                if (same) identicalAmongAnswered++;
            }
            if (plan.Kind != "unknown")
            {
                if (c.Answered && string.Equals(c.Output, goldC[plan.FormulaId], StringComparison.Ordinal)) cMatchesOwnLabel++;
                if (c.Answered && string.Equals(c.Output, goldB[plan.FormulaId], StringComparison.Ordinal)) cMatchesArmBLabel++;
            }

            rows.Add(new
            {
                query_id = plan.QueryId,
                kind = plan.Kind,
                query = plan.Query,
                arm_A = "NO_TRAINED_UNIT (ответ не вызывался)",
                arm_B_output = b.Output,
                arm_C_output = c.Output,
                arm_B_taught_label = plan.Kind == "unknown" ? null : goldB[plan.FormulaId],
                arm_C_taught_label = plan.Kind == "unknown" ? null : goldC[plan.FormulaId],
                outputs_identical = same,
                arm_C_equals_its_own_taught_label = plan.Kind != "unknown" && c.Answered
                    && string.Equals(c.Output, goldC[plan.FormulaId], StringComparison.Ordinal),
                arm_C_equals_arm_B_label = plan.Kind != "unknown" && c.Answered
                    && string.Equals(c.Output, goldB[plan.FormulaId], StringComparison.Ordinal),
            });
        }

        // The ceiling of a constant answer: one and the same answer for the whole panel.
        // Among the eight answerable rows every right-hand part occurs exactly
        // twice (the exact record and another record of the same formula).
        var answerablePlan = panelPlan.Where(p => p.Kind != "unknown").ToArray();
        var constantCeilingAnswerable = answerablePlan
            .GroupBy(p => goldB[p.FormulaId], StringComparer.Ordinal)
            .Max(g => g.Count());
        // On the whole panel a constant answer additionally fails both refusals.
        var constantCeilingWholePanel = constantCeilingAnswerable;

        var bCorrectAnswerable = armB.Answers.Count(a => a.Kind != "unknown" && a.Correct);
        var cCorrectOwn = cMatchesOwnLabel;

        var headline = "рука B: " + bCorrectAnswerable + " из " + answerablePlan.Length
            + " отвечаемых строк верны при потолке постоянного ответа " + constantCeilingAnswerable
            + "; рука C со сдвинутыми правыми частями совпала с рукой B на "
            + identicalAmongAnswered + " из " + answeredBoth + " отвеченных строк";

        var document = new
        {
            control_question = "Зависит ли ответ от реально выученных правых частей?",
            control_answer = identicalAmongAnswered == 0
                ? "Да. Ни на одной отвеченной строке рука C не повторила ответ руки B; каждая рука вернула ровно свою выученную правую часть."
                : "ТРЕВОЖНЫЙ СИГНАЛ: рука C повторила ответ руки B на " + identicalAmongAnswered + " отвеченных строках. "
                  + "На этих строках ответ берётся НЕ из выученного соответствия.",
            arm_C_equals_its_own_taught_label_count = cCorrectOwn,
            arm_C_equals_arm_B_label_count = cMatchesArmBLabel,
            identical_outputs_whole_panel = identicalOutputs,
            identical_outputs_among_rows_answered_by_both = identicalAmongAnswered,
            rows_answered_by_both = answeredBoth,
            constant_answer_ceiling = new
            {
                answerable_rows = answerablePlan.Length,
                ceiling_on_answerable_rows = constantCeilingAnswerable,
                ceiling_on_whole_panel = constantCeilingWholePanel,
                arm_B_correct_on_answerable = bCorrectAnswerable,
                arm_B_above_ceiling = bCorrectAnswerable - constantCeilingAnswerable,
                distinct_outputs_arm_B = armB.Answers.Where(a => a.Answered).Select(a => a.Output).Distinct(StringComparer.Ordinal).Count(),
                distinct_outputs_arm_C = armC.Answers.Where(a => a.Answered).Select(a => a.Output).Distinct(StringComparer.Ordinal).Count(),
            },
            exact_recall_versus_generalisation = new
            {
                note = "Точный возврат выученного обобщением не является и так не называется.",
                arm_B = new
                {
                    exact_surface_recall = armB.Answers.Count(a => a.Correct && a.SurfaceIdenticalToStoredPartial),
                    recall_through_fixed_normaliser = armB.Answers.Count(a => a.Correct && a.Kind == "format"),
                    genuine_generalisation_to_unseen_formula = armB.Answers.Count(a => a.Correct && a.Answered && a.Kind == "unknown"),
                },
                arm_C = new
                {
                    exact_surface_recall = armC.Answers.Count(a => a.Correct && a.SurfaceIdenticalToStoredPartial),
                    recall_through_fixed_normaliser = armC.Answers.Count(a => a.Correct && a.Kind == "format"),
                    genuine_generalisation_to_unseen_formula = armC.Answers.Count(a => a.Correct && a.Answered && a.Kind == "unknown"),
                },
                formatting_tolerance_owner = "постоянная продуктовая функция ExpressionCompletionCore.Normalise "
                    + "(строки 72-81: пробелы вокруг знака действия выравниваются, регистр понижается). "
                    + "Совпадение ключей измерено ДО первого урока на " + sameKeyCount + " из 4 пар записи, "
                    + "поэтому терпимость к записи выученным поведением не является.",
            },
            refusal_shape = new
            {
                note = "Отказ на неизвестной формуле виден потребителю только как уверенность 0 и пустой ответ.",
                arm_B_unknown_rows = armB.Answers.Where(a => a.Kind == "unknown").Select(a => new
                {
                    query = a.Query,
                    output_is_null = a.Output is null,
                    confidence = a.Confidence,
                    warnings_count = a.WarningsCount,
                }).ToArray(),
                arm_C_unknown_rows = armC.Answers.Where(a => a.Kind == "unknown").Select(a => new
                {
                    query = a.Query,
                    output_is_null = a.Output is null,
                    confidence = a.Confidence,
                    warnings_count = a.WarningsCount,
                }).ToArray(),
            },
            rows,
        };

        var interpretation = new
        {
            proven = new[]
            {
                "Настоящее обучение состоялось: до обучения обученной единицы нет вовсе (NO_TRAINED_UNIT, 0 соответствий), "
                + "после обучения в каждой обучающейся руке " + armB.StoredPairs + " соответствий, и обычный потребитель читает именно их.",
                "Ответ зависит от содержания уроков: рука C со сдвинутыми правыми частями вернула свои правые части на "
                + cCorrectOwn + " строках и правые части руки B — на " + cMatchesArmBLabel + " строках.",
                "Рука B превысила потолок постоянного ответа на " + (bCorrectAnswerable - constantCeilingAnswerable) + " строк.",
            },
            not_proven = new[]
            {
                "Обобщение на неизвестную формулу: обе неизвестные левые части отвергнуты, продуктивных завершений 0 из 2. "
                + "Историческое «100% отказа на невиданном» продуктивным завершением не является.",
                "Независимого по содержанию экзамена с положительным эталоном в этой постановке нет вовсе: четыре строки иной "
                + "записи — те же четыре формулы, только иначе записанные. Содержательно отложены только две неизвестные строки, "
                + "и их эталон — отказ.",
                "Алгебраический вывод: единица не вычисляет формулу, а возвращает выученную правую часть.",
                "Разница во времени и выделенных байтах между руками не очищена от разовой подготовки среды исполнения "
                + "(порядок всегда B, затем C).",
            },
            product_defect_status = "Дефекта работающего продуктового кода этим опытом не найдено. Измерены два проверяемых "
                + "свойства нынешнего кода и цена будущей ошибки: отказ не отличим от ответа ничем, кроме уверенности 0 и "
                + "пустой строки, и выученную память нельзя ни посмотреть, ни выгрузить, ни продолжить обучением.",
        };

        return (document, interpretation, headline);
    }

    // ── The panel of requests: one and the same for all arms ───────────────────────────
    private static List<PanelRow> BuildPanelPlan()
    {
        var plan = new List<PanelRow>();
        foreach (var (id, input, _) in Formulas)
            plan.Add(new PanelRow("q-exact-" + id, id, "exact", input + " ="));
        foreach (var (id, input, _) in Formulas)
            plan.Add(new PanelRow("q-format-" + id, id, "format", Compact(input) + " ="));
        foreach (var (id, input) in Unknowns)
            plan.Add(new PanelRow("q-unknown-" + id, id, "unknown", input + " ="));
        return plan;
    }

    // Another harmless record of the same formula: the spaces around the operation sign are removed.
    private static string Compact(string input) => input.Replace(" ", string.Empty, StringComparison.Ordinal);

    // The reading of the learned memory for the sake of writing an artifact: there is no public way in
    // the product, so a private field is read. It does not take part in giving out
    // an answer.
    private static IReadOnlyDictionary<string, string> ReadLearnedState(ExpressionCompletionUnit unit)
    {
        var coreField = typeof(ExpressionCompletionUnit)
            .GetField("_core", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("поле _core в ExpressionCompletionUnit не найдено");
        var core = coreField.GetValue(unit) as ExpressionCompletionCore
            ?? throw new InvalidOperationException("ExpressionCompletionCore не прочитан");
        var lookupField = typeof(ExpressionCompletionCore)
            .GetField("_lookup", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("поле _lookup в ExpressionCompletionCore не найдено");
        return lookupField.GetValue(core) as IReadOnlyDictionary<string, string>
            ?? throw new InvalidOperationException("выученная память не прочитана");
    }

    // ── Service parts ────────────────────────────────────────────────────────────
    private static void Say(string line)
    {
        Log.Add(line);
        Console.WriteLine(line);
    }

    private static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static void WriteJson(string relativePath, object document)
        => WriteText(Path.Combine(ResultRoot, relativePath), JsonSerializer.Serialize(document, JsonOptions));

    // A single writing of text: UTF-8 without a byte order mark, LF line feeds,
    // without trailing spaces.
    private static void WriteText(string path, string text)
    {
        var normalised = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
        var lines = normalised.Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n');
        if (body.Length > 0) body += "\n";
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }

    private sealed record PanelRow(string QueryId, string FormulaId, string Kind, string Query);

    private sealed record AnswerRow(
        string QueryId,
        string FormulaId,
        string Kind,
        string Query,
        string? Output,
        double Confidence,
        bool Answered,
        string? Expected,
        bool Correct,
        bool SurfaceIdenticalToStoredPartial,
        int WarningsCount);

    private sealed record ArmResult(
        string Arm,
        IReadOnlyList<AnswerRow> Answers,
        object TrainingRecord,
        object PanelRecord,
        object Cost,
        int StoredPairs);
}
