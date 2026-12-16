// The host of experiment P38-PRIMARY-01, subcase P38.1, check profile D07
// "The choice of the intent and the route".
//
// One question of this run: can the topic of a piece of text be assigned by the TRAINED
// route classifier of project 29, and does its answer come from the trained
// memory and not from the number of the piece.
//
// The order of actions is strictly one and sequential:
//   0) a repeated comparison of the executed product files already inside the workflow,
//      before the first lesson and before the first call of the mechanism;
//   1) a diagnostic compilation of the full text: what the product compiler
//      would do itself if the boundaries of the pieces were not assigned;
//   2) arm A on an untrained world (above the budget, group 2);
//   3) the cold panel of the trained overload (within the budget);
//   4) one fit of the memory of six lessons;
//   5) arm A after training (within the budget);
//   6) arm B after training (within the budget);
//   7) six controls on the training rows (within the budget);
//   8) the permutation of the features of the pieces (above the budget, group 1);
//   9) the writing of the raw data, the readings and the acceptance document.
//
// The protection from an empty run: if the actual number of calls of the mechanism did not
// match the expected one, the process returns code 9 and not zero.

namespace P3801Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SemanticCompiler29;
using SemanticCompilerAdapter;

// One record of a call of the mechanism: the input, the actually called class
// member, the received answer and everything needed so that the record can be
// rechecked without a repeated run.
internal sealed class CallRecord
{
    public int call_index { get; set; }
    public string group { get; set; } = "";
    public string arm { get; set; } = "";
    public string arm_meaning { get; set; } = "";
    public string row { get; set; } = "";
    public int span_first_line { get; set; }
    public int span_last_line { get; set; }
    public string span_text { get; set; } = "";
    public string input_kind { get; set; } = "";
    public int[]? input_features { get; set; }
    public string? input_segment_id { get; set; }
    public string[]? input_predicate_ids { get; set; }
    public string? input_existing_domain { get; set; }
    public string called_method { get; set; } = "";
    public string called_method_return_shape { get; set; } = "";
    public int? route_invocation_index { get; set; }
    public bool returned_failure { get; set; }
    public string error_code { get; set; } = "";
    public string answer { get; set; } = "";
    public string gold { get; set; } = "";
    public bool correct { get; set; }
    public int memory_rows_at_call { get; set; }
    public string domain_source { get; set; } = "";
    public double? domain_confidence { get; set; }
}

// One record of a preparatory call of the product compiler.
// It is not a call of an arm and does not enter the budget of the mechanism.
internal sealed class CompileRecord
{
    public int compile_index { get; set; }
    public string purpose { get; set; } = "";
    public string row { get; set; } = "";
    public string input_text { get; set; } = "";
    public string called_method { get; set; } = "";
    public bool succeeded { get; set; }
    public string error_code { get; set; } = "";
    public string? compiled_text { get; set; }
    public string? compiled_domain { get; set; }
    public string[]? development_predicate_ids { get; set; }
    public string[]? pipeline_predicates { get; set; }
    public int sub_segment_count { get; set; }
    public string[]? sub_segment_texts { get; set; }
    public string[]? sub_segment_domains { get; set; }
}

internal static class Program
{
    private const string Repository = "C:/Projects/llm_mvp_core";
    private const string ResultRoot = Repository + "/experiments-v2/RP01-MICRO/P3801/results/attempt-0001";

    // The fingerprints of the product files taken by the performer at the FIRST reading,
    // before this host of the experiment was written. The state right
    // before the first lesson is compared with them.
    private static readonly (string Path, string Sha256)[] FirstReadPins =
    [
        ("29.SemanticCompiler/Routing/RouteClassifier.cs", "c89562f8ed2fb4c4fdc7230d8962ffab5e53edcfa86da0fffebc2acf763ebc15"),
        ("23.SemanticCompilerAdapter/AttributedSegmentRouter.cs", "34e731ff2ed6607ed65bcacf4c1a5d3c227bf908a45cb1738d93f846e1492a0f"),
        ("23.SemanticCompilerAdapter/DomainClassifierUnit.cs", "278c243f8fc3337f6d40a55e5744ec7f57a1a93d1c19d8f41ea9ae2d60e78208"),
        ("29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs", "3fd8cfb45c9e66d2f2e7e9a16fe8dcf7c50d5e162a444becb73493be4e71fab4"),
        ("35.ExperimentsV2/Experiments/E24AttributedRouter.cs", "b9a2a434fc073c64a73f3963818fd716844273ed25306c3cc36f0b407e6820c3"),
        ("12.SemanticCompiler/Routing/RouteClassifier.cs", "efa76e88adf32c51f896f5128ace7910a1f910a282d103e33689da22495e0e7e")
    ];

    // The assigned budget of calls of the mechanism.
    private const int BudgetCallsAssigned = 12;

    // Calls that the budget line of the passport did not provide for but
    // that the obligatory controls require.
    private const int OverBudgetCallsExpected = 4;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly List<CallRecord> Calls = [];
    private static readonly List<CompileRecord> Compiles = [];

    private static int Main()
    {
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false);
        }
        catch (Exception error)
        {
            Console.WriteLine($"предупреждение: кодировку вывода выставить не удалось: {error.Message}");
        }

        Directory.CreateDirectory(ResultRoot);
        var startedUtc = DateTime.UtcNow;

        // ── 0. The repeated comparison of the executed product files ───────────────
        var reconciliationRows = new List<object>();
        bool allPinsMatch = true;
        foreach (var (relative, expected) in FirstReadPins)
        {
            var full = Path.Combine(Repository, relative);
            var actual = File.Exists(full) ? Sha256OfFile(full) : "ФАЙЛА НЕТ";
            var same = string.Equals(actual, expected, StringComparison.Ordinal);
            if (!same) allPinsMatch = false;
            reconciliationRows.Add(new
            {
                path = relative,
                sha256_at_first_read = expected,
                sha256_now = actual,
                same_as_first_read = same
            });
        }
        WriteLf($"{ResultRoot}/product-source-reconciliation-runtime.json", JsonSerializer.Serialize(new
        {
            what_this_is = "вторая сверка продуктовых файлов, выполненная уже внутри рабочего процесса, до первого урока и до первого обращения к механизму",
            all_match = allPinsMatch,
            files = reconciliationRows
        }, Json));
        Console.WriteLine($"сверка внутри процесса: все продуктовые файлы совпали с первым чтением — {allPinsMatch}");
        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился за время подготовки; ни одного урока и ни одного обращения не выполнено");
            return 8;
        }

        var panel = Fixtures.Panel();
        var lessons = Fixtures.Lessons();
        var trainControls = Fixtures.TrainControls();

        // ── The product objects ──────────────────────────────────────────────
        var storage = new CountingInMemoryCompilerStorage();
        var logger = new CountingCompilerEventLogger();

        // The number of neighbours is assigned by the passport equal to 1 and is passed explicitly:
        // the product constructor has the default value 5.
        var classifier = new SemanticCompiler29.RouteClassifier(storage, logger, k: 1);
        var compiler = new DevelopmentPromptCompiler();
        var attributedRouter = new AttributedSegmentRouter();

        // ── The descriptions of the actually called class members ────────────────────
        var classifierType = typeof(SemanticCompiler29.RouteClassifier);
        var trainedOverload = classifierType.GetMethod("Classify", [typeof(int[])])
            ?? throw new InvalidOperationException("перегрузка Classify(int[]) не найдена");
        var keywordOverload = classifierType.GetMethod("Classify", [typeof(string[])])
            ?? throw new InvalidOperationException("перегрузка Classify(string[]) не найдена");
        var trainMethod = classifierType.GetMethod("Train", [typeof(IReadOnlyList<(int[], Domain)>)])
            ?? throw new InvalidOperationException("метод Train не найден");
        var routeMethod = typeof(AttributedSegmentRouter).GetMethod(
                "Route",
                [typeof(IReadOnlyList<AttributedSegmentInput>), typeof(IReadOnlyDictionary<string, object>)])
            ?? throw new InvalidOperationException("метод Route не найден");
        var compileMethod = typeof(DevelopmentPromptCompiler).GetMethod("Compile", [typeof(string)])
            ?? throw new InvalidOperationException("метод Compile не найден");

        var trainedOverloadName = Describe(trainedOverload);
        var keywordOverloadName = Describe(keywordOverload);
        var routeName = Describe(routeMethod);
        var compileName = Describe(compileMethod);
        Console.WriteLine($"обученную память читает: {trainedOverloadName}");
        Console.WriteLine($"обученную память НЕ читает (в этом опыте не вызывалась ни разу): {keywordOverloadName}");

        var memoryField = classifierType.GetField("_train", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("закрытое поле памяти _train не найдено");
        var neighbourField = classifierType.GetField("_k", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("закрытое поле числа соседей _k не найдено");
        int privateFieldReads = 0;

        // ── The state before training ────────────────────────────────────────────
        var memoryBefore = ReadMemory(classifier, memoryField, ref privateFieldReads);
        int neighboursActual = (int)neighbourField.GetValue(classifier)!;
        privateFieldReads++;

        WriteLf($"{ResultRoot}/before.json", JsonSerializer.Serialize(new
        {
            what_this_is = "состояние обучаемой единицы до единственной подгонки памяти",
            unit = "SemanticCompiler29.RouteClassifier, закрытый список размеченных наборов признаков _train",
            memory_rows = memoryBefore.Rows.Count,
            memory_fingerprint_sha256 = memoryBefore.Fingerprint,
            memory_rows_dump = memoryBefore.Rows,
            neighbours_requested_by_card = 1,
            neighbours_actual_in_object = neighboursActual,
            neighbours_constructor_default = 5,
            storage_save_calls = storage.SaveCalls,
            storage_load_calls = storage.LoadCalls,
            logger_log_calls = logger.LogCalls
        }, Json));

        // ── 1. The diagnostic compilation of the full text ─────────────────────
        // The boundaries of the pieces ARE ASSIGNED by the passport. This call is needed only to
        // show honestly what the product compiler would do itself.
        CompileOnce(compiler, compileMethod, compileName, "диагностика: как продуктовый компилятор сегментирует полный текст сам; на панель не влияет", "ПОЛНЫЙ ТЕКСТ", Fixtures.FullText);

        // ── 2. Arm A on an untrained world (above the budget, group 2) ─────────
        var armAColdInputs = BuildArmAInputs(compiler, compileMethod, compileName, panel, "p3801-cold");
        RunArmA(
            attributedRouter, routeMethod, routeName, armAColdInputs, panel,
            group: "сверх бюджета, группа 2",
            arm: "A_ДО_ОБУЧЕНИЯ",
            armMeaning: "исходный путь разметки, выполненный ДО единственной подгонки памяти: проверка измерением, а не чтением кода, что ответ этого пути не зависит от обучения классификатора проекта 29",
            routeInvocationIndex: 1,
            memoryRows: memoryBefore.Rows.Count);

        // ── 3. The cold panel of the trained overload (within the budget) ──────────────
        foreach (var row in panel)
        {
            InvokeTrainedOverload(
                classifier, trainedOverload, trainedOverloadName, row.AssignedFeatures, row, row.Gold,
                group: "бюджет",
                arm: "ХОЛОДНО",
                armMeaning: "та же перегрузка по числовым признакам ДО любого обучения: настоящий ответ продуктового объекта с пустой памятью",
                memoryRows: 0,
                domainSource: "обученная память классификатора проекта 29 (на этот момент пустая)");
        }

        // ── 4. One fit of the memory of six lessons ──────────────────────────
        var allocationsBeforeTrain = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        trainMethod.Invoke(classifier, [lessons.Select(l => (l.Features, l.Label)).ToList()]);
        trainWatch.Stop();
        var trainAllocations = GC.GetAllocatedBytesForCurrentThread() - allocationsBeforeTrain;
        var memoryAfter = ReadMemory(classifier, memoryField, ref privateFieldReads);
        Console.WriteLine($"подгонка памяти выполнена: строк {memoryBefore.Rows.Count} -> {memoryAfter.Rows.Count}");

        // ── 5. Arm A after training (within the budget) ────────────────────────────
        var armAInputs = BuildArmAInputs(compiler, compileMethod, compileName, panel, "p3801");
        var armADocuments = RunArmA(
            attributedRouter, routeMethod, routeName, armAInputs, panel,
            group: "бюджет",
            arm: "A",
            armMeaning: "исходный путь разметки: продуктовый компилятор подсказок плюс продуктовый размечающий маршрутизатор; тот самый путь, которым пользуется E24AttributedRouter",
            routeInvocationIndex: 2,
            memoryRows: memoryAfter.Rows.Count);

        // ── 6. Arm B after training (within the budget) ────────────────────────────
        var armBDocuments = new List<AttributedSegmentDocument>();
        for (int i = 0; i < panel.Length; i++)
        {
            var row = panel[i];
            var answer = InvokeTrainedOverload(
                classifier, trainedOverload, trainedOverloadName, row.AssignedFeatures, row, row.Gold,
                group: "бюджет",
                arm: "B",
                armMeaning: "тот же выходной объект разметки, но тема взята у ОБУЧЕННОГО классификатора проекта 29 по числовым признакам куска",
                memoryRows: memoryAfter.Rows.Count,
                domainSource: "обученная память классификатора проекта 29",
                inputSegmentId: armAInputs[i].Input.SegmentId,
                inputPredicateIds: armAInputs[i].Input.PredicateIds);

            armBDocuments.Add(new AttributedSegmentDocument(
                armAInputs[i].Input.SegmentId,
                armAInputs[i].Input.Text,
                armAInputs[i].Input.PredicateIds,
                answer.Domain,
                // The trained overload does not produce a confidence at all:
                // it returns only the topic. Zero here means "not given out by the mechanism"
                // and not "the confidence is zero". Arm B did NOT MEASURE
                // the confidence.
                0.0,
                ["trained_route_classifier_29", "knn_k1", "experiment_assigned_feature_vector", "confidence_not_produced_by_mechanism"]));
        }

        // ── 7. Six controls on the training rows (within the budget) ──────────────
        foreach (var (rowId, features, gold) in trainControls)
        {
            var syntheticRow = new PanelRow(rowId, 0, 0, "— строка набора обучения, не кусок текста —", features, features, gold);
            InvokeTrainedOverload(
                classifier, trainedOverload, trainedOverloadName, features, syntheticRow, gold,
                group: "бюджет",
                arm: "КОНТРОЛЬ_НА_ОБУЧАЮЩЕЙ_СТРОКЕ",
                armMeaning: "точный возврат выученного: набор признаков буквально совпадает с одним из шести уроков, поэтому обобщения эта строка НЕ проверяет",
                memoryRows: memoryAfter.Rows.Count,
                domainSource: "обученная память классификатора проекта 29");
        }

        // ── 8. The permutation of the features of the pieces (above the budget, group 1) ───────
        for (int i = 0; i < panel.Length; i++)
        {
            var row = panel[i];
            // The reference for the permutation is the topic of THE OTHER piece: if the answer follows
            // the features, it must change places after them.
            var swappedGold = panel[(i + 1) % panel.Length].Gold;
            InvokeTrainedOverload(
                classifier, trainedOverload, trainedOverloadName, row.SwappedFeatures, row, swappedGold,
                group: "сверх бюджета, группа 1",
                arm: "B_ПЕРЕСТАВЛЕННЫЕ_ПРИЗНАКИ",
                armMeaning: "тот же состав плеча B, но первому куску даны признаки второго и наоборот: если тема идёт из обученной памяти, ответы обязаны поменяться местами; если тема идёт от номера куска, они останутся на месте",
                memoryRows: memoryAfter.Rows.Count,
                domainSource: "обученная память классификатора проекта 29",
                inputSegmentId: armAInputs[i].Input.SegmentId,
                inputPredicateIds: armAInputs[i].Input.PredicateIds);
        }

        // ── 9. The readings ────────────────────────────────────────────────────
        var finishedUtc = DateTime.UtcNow;

        var coldCalls = Calls.Where(c => c.arm == "ХОЛОДНО").ToList();
        var armACalls = Calls.Where(c => c.arm == "A").ToList();
        var armBCalls = Calls.Where(c => c.arm == "B").ToList();
        var armAColdCalls = Calls.Where(c => c.arm == "A_ДО_ОБУЧЕНИЯ").ToList();
        var controlCalls = Calls.Where(c => c.arm == "КОНТРОЛЬ_НА_ОБУЧАЮЩЕЙ_СТРОКЕ").ToList();
        var swapCalls = Calls.Where(c => c.arm == "B_ПЕРЕСТАВЛЕННЫЕ_ПРИЗНАКИ").ToList();

        // The limit of a constant answer: all possible constant
        // topics are enumerated, the best hit of the reference of the panel is counted.
        var allDomains = Enum.GetValues<Domain>();
        int constantCeiling = 0;
        var constantTable = new List<object>();
        foreach (var candidate in allDomains)
        {
            int hits = panel.Count(r => r.Gold == candidate);
            constantTable.Add(new { constant_answer = candidate.ToString(), hits_out_of = panel.Length, hits });
            if (hits > constantCeiling) constantCeiling = hits;
        }

        int armAAgreesWithArmACold = 0;
        for (int i = 0; i < armACalls.Count && i < armAColdCalls.Count; i++)
            if (armACalls[i].answer == armAColdCalls[i].answer) armAAgreesWithArmACold++;

        int armBAgreesWithCold = 0;
        for (int i = 0; i < armBCalls.Count && i < coldCalls.Count; i++)
            if (armBCalls[i].answer == coldCalls[i].answer) armBAgreesWithCold++;

        bool swapFollowedFeatures = swapCalls.Count == panel.Length && swapCalls.All(c => c.correct);
        int swapAnswersChanged = 0;
        for (int i = 0; i < swapCalls.Count && i < armBCalls.Count; i++)
            if (swapCalls[i].answer != armBCalls[i].answer) swapAnswersChanged++;

        int budgetCalls = Calls.Count(c => c.group == "бюджет");
        int overBudgetCalls = Calls.Count(c => c.group.StartsWith("сверх бюджета", StringComparison.Ordinal));

        var metrics = new
        {
            experiment = "P38-PRIMARY-01",
            subcase = "P38.1",
            verification_profile = "D07 — Выбор намерения и маршрута",
            verification_profile_assigned_by = "архитектор родительской сессии; действующий блок паспорта профиля не назначает",
            panel = panel.Select(r => new
            {
                row = r.RowId,
                lines = $"{r.FirstLine}-{r.LastLine}",
                text = r.Text,
                assigned_features = r.AssignedFeatures,
                swapped_features = r.SwappedFeatures,
                gold = r.Gold.ToString()
            }),
            per_row = panel.Select((r, i) => new
            {
                row = r.RowId,
                gold = r.Gold.ToString(),
                cold = coldCalls.ElementAtOrDefault(i)?.answer ?? "не измерено",
                cold_called_method = coldCalls.ElementAtOrDefault(i)?.called_method ?? "не измерено",
                arm_a_before_training = armAColdCalls.ElementAtOrDefault(i)?.answer ?? "не измерено",
                arm_a = armACalls.ElementAtOrDefault(i)?.answer ?? "не измерено",
                arm_a_called_method = armACalls.ElementAtOrDefault(i)?.called_method ?? "не измерено",
                arm_a_domain_source = armACalls.ElementAtOrDefault(i)?.domain_source ?? "не измерено",
                arm_b = armBCalls.ElementAtOrDefault(i)?.answer ?? "не измерено",
                arm_b_called_method = armBCalls.ElementAtOrDefault(i)?.called_method ?? "не измерено",
                swapped_features_answer = swapCalls.ElementAtOrDefault(i)?.answer ?? "не измерено"
            }),
            correct_of_two = new
            {
                cold = coldCalls.Count(c => c.correct),
                arm_a_before_training = armAColdCalls.Count(c => c.correct),
                arm_a = armACalls.Count(c => c.correct),
                arm_b = armBCalls.Count(c => c.correct),
                denominator = panel.Length
            },
            distinct_answers = new
            {
                cold = coldCalls.Select(c => c.answer).Distinct(StringComparer.Ordinal).Count(),
                arm_a = armACalls.Select(c => c.answer).Distinct(StringComparer.Ordinal).Count(),
                arm_b = armBCalls.Select(c => c.answer).Distinct(StringComparer.Ordinal).Count()
            },
            constant_answer_control = new
            {
                ceiling = constantCeiling,
                denominator = panel.Length,
                enumerated_candidates = constantTable,
                arm_a_above_ceiling = armACalls.Count(c => c.correct) > constantCeiling,
                arm_b_above_ceiling = armBCalls.Count(c => c.correct) > constantCeiling,
                honest_note = "предел считан перебором всех шести возможных постоянных тем; на панели из двух строк с двумя разными эталонами любой постоянный ответ попадает не более чем в один"
            },
            mandatory_controls = new
            {
                span_boundaries_input_and_actual_domain_saved = true,
                gold_never_written_into_output_object = true,
                gold_never_passed_to_any_mechanism = true,
                theme_follows_features_not_span_index = swapFollowedFeatures,
                swap_answers_changed_of_two = swapAnswersChanged,
                cold_panel_measured = coldCalls.Count,
                train_controls_are_exact_recall_not_generalisation = true,
                train_controls_correct = controlCalls.Count(c => c.correct),
                train_controls_denominator = controlCalls.Count,
                zero_to_zero = coldCalls.Count(c => c.correct) == 0 && armBCalls.Count(c => c.correct) == 0,
                arm_a_unchanged_by_training_rows = armAAgreesWithArmACold,
                arm_b_agrees_with_cold_rows = armBAgreesWithCold,
                arm_b_overload_check = "если бы плечо B совпало с холодной панелью построчно, это означало бы вызов не той перегрузки; фактическое совпадение записано в поле arm_b_agrees_with_cold_rows"
            },
            memory = new
            {
                rows_before = memoryBefore.Rows.Count,
                rows_after = memoryAfter.Rows.Count,
                fingerprint_before = memoryBefore.Fingerprint,
                fingerprint_after = memoryAfter.Fingerprint,
                fingerprint_changed = memoryBefore.Fingerprint != memoryAfter.Fingerprint,
                neural_weight_updates = 0,
                layers = "нейронной модели нет; обучается память размеченных примеров, слоёв у неё не существует"
            },
            budget = new
            {
                fits_assigned = 1,
                fits_actual = 1,
                lessons_assigned = 6,
                lessons_actual = lessons.Length,
                calls_assigned = BudgetCallsAssigned,
                calls_actual_in_budget = budgetCalls,
                calls_over_budget = overBudgetCalls,
                over_budget_groups = new object[]
                {
                    new
                    {
                        group = "сверх бюджета, группа 1",
                        calls = swapCalls.Count,
                        reason = "обязательный контроль «тема обязана исходить из обученной памяти, а не из номера куска». Паспорт требует этот контроль, но способа не даёт и обращений под него не выделяет; способ назначил архитектор родительской сессии — перестановка признаков кусков"
                    },
                    new
                    {
                        group = "сверх бюджета, группа 2",
                        calls = armAColdCalls.Count,
                        reason = "симметричная проверка к предупреждению тридцать третьего опыта: показать ИЗМЕРЕНИЕМ, а не чтением кода, что исходный путь разметки не зависит от обучения классификатора проекта 29. Бюджетная строка паспорта такой проверки не предусматривает"
                    }
                },
                card_defect = "бюджетная строка паспорта считает только уроки и предсказания плеч и не предусматривает обращений под обязательные контроли договоров 30 и 32. Это четвёртая карточка подряд с тем же дефектом: он отмечен тридцать шестым, тридцать седьмым и теперь тридцать восьмым опытом"
            },
            operations_outside_the_call_counter = new
            {
                preparation_compiler_calls = Compiles.Count,
                preparation_compiler_meaning = "обращения к продуктовому компилятору подсказок: одно диагностическое на полный текст и по одному на каждый назначенный кусок в каждом из двух прогонов плеча A. Обращениями сравниваемых плеч они не являются",
                private_field_reads = privateFieldReads,
                storage_save_calls = storage.SaveCalls,
                storage_load_calls = storage.LoadCalls,
                logger_log_calls = logger.LogCalls
            },
            cost = new
            {
                train_milliseconds = trainWatch.Elapsed.TotalMilliseconds,
                train_allocated_bytes = trainAllocations,
                process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                order_note = "порядок плеч закреплён: A_ДО_ОБУЧЕНИЯ -> ХОЛОДНО -> обучение -> A -> B -> контроли -> перестановка. Поэтому разницу во времени между плечами фактору приписывать нельзя: первое обращение каждого пути несёт разовые затраты первого исполнения"
            },
            boundary = new
            {
                feature_extraction_from_arbitrary_code_not_claimed = "извлечение этих числовых признаков из произвольного кода опытом НЕ заявлено: признаки кусков назначены паспортом как постоянные и одинаковы до и после обучения",
                generalisation_not_measured = "наборы признаков панели буквально совпадают с обучающими строками, поэтому верный ответ плеча B — точный возврат выученного, а не способность отвечать на новые признаки",
                segmentation_not_measured = "границы кусков назначены паспортом, а не найдены механизмом; качество сегментации этим опытом не измеряется",
                length_metric_not_measured = "метрика длины подсказки из названия карточки в этом подслучае не измерялась вовсе",
                confidence_of_arm_b_not_measured = "обученная перегрузка уверенности не производит; в выходном объекте плеча B это поле заполнено нулём как признаком отсутствия, а не измеренным значением",
                other_subcases_not_measured = "остальные подслучаи карточки P38 этим прогоном не затрагивались"
            },
            started_utc = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            finished_utc = finishedUtc.ToString("o", CultureInfo.InvariantCulture)
        };
        WriteLf($"{ResultRoot}/metrics.json", JsonSerializer.Serialize(metrics, Json));

        WriteLf($"{ResultRoot}/arms.json", JsonSerializer.Serialize(new
        {
            what_this_is = "все обращения к механизму построчно, с фактически вызванной перегрузкой в каждой записи",
            overload_warning_from_experiment_33 = "у классификатора маршрута две одноимённые перегрузки; обученную память читает только перегрузка по числовым признакам. В этом опыте перегрузка по строковым ключевым словам не вызывалась ни разу",
            trained_overload = trainedOverloadName,
            keyword_overload_not_called_here = keywordOverloadName,
            arm_a_method = routeName,
            preparation_method = compileName,
            route_invocations = new object[]
            {
                new { index = 1, arm = "A_ДО_ОБУЧЕНИЯ", segments_in_one_invocation = panel.Length },
                new { index = 2, arm = "A", segments_in_one_invocation = panel.Length }
            },
            route_invocation_note = "один вызов Route обслуживает оба куска сразу, как в исходном пути E24; поэтому на две записи наблюдений приходится один вызов метода, и номер вызова указан в каждой записи",
            preparation_compiler_calls = Compiles,
            calls = Calls,
            arm_a_documents = armADocuments.Select(DescribeDocument),
            arm_b_documents = armBDocuments.Select(DescribeDocument)
        }, Json));

        WriteLf($"{ResultRoot}/after.json", JsonSerializer.Serialize(new
        {
            what_this_is = "состояние обучаемой единицы после единственной подгонки памяти",
            memory_rows = memoryAfter.Rows.Count,
            memory_fingerprint_sha256 = memoryAfter.Fingerprint,
            memory_rows_dump = memoryAfter.Rows,
            neighbours_actual_in_object = neighboursActual,
            storage_save_calls = storage.SaveCalls,
            storage_load_calls = storage.LoadCalls,
            logger_log_calls = logger.LogCalls,
            storage_and_logger_note = "за весь прогон классификатор не обратился к изолированному хранилищу и журналу ни разу; они нужны только чтобы построить продуктовый объект"
        }, Json));

        // ── The protection from an empty run ────────────────────────────────────────
        bool budgetExact = budgetCalls == BudgetCallsAssigned;
        bool overBudgetExact = overBudgetCalls == OverBudgetCallsExpected;
        bool anyCalls = Calls.Count > 0;
        bool guardPassed = budgetExact && overBudgetExact && anyCalls;

        var executionStatus = guardPassed ? "COMPLETED" : "FAILED";
        var learningValidity = guardPassed
            ? (memoryBefore.Rows.Count == 0 && memoryAfter.Rows.Count == lessons.Length
               && coldCalls.Count(c => c.correct) < armBCalls.Count(c => c.correct)
                ? "VALID_FOR_NAMED_UNIT"
                : "UNKNOWN")
            : "NOT_EVALUATED";
        var hypothesisStatus = !guardPassed
            ? "OPEN"
            : (armBCalls.Count(c => c.correct) == panel.Length
               && armBCalls.Count(c => c.correct) > constantCeiling
               && swapFollowedFeatures
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON");

        WriteLf($"{ResultRoot}/status.json", JsonSerializer.Serialize(new
        {
            experiment = "P38-PRIMARY-01",
            subcase = "P38.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            execution_status = executionStatus,
            execution_evidence = $"подгонка памяти 1 из 1, уроков {lessons.Length} из 6, обращений в бюджете {budgetCalls} из {BudgetCallsAssigned}, обращений сверх бюджета {overBudgetCalls} в двух названных группах, подготовительных обращений к компилятору {Compiles.Count}",
            learning_validity = learningValidity,
            learning_validity_unit = "обучаемая память классификатора маршрута SemanticCompiler29.RouteClassifier (закрытое поле _train); писатель — продуктовый метод Train, читатель — продуктовая перегрузка Classify(int[])",
            learning_validity_raw_before_after = $"строк памяти {memoryBefore.Rows.Count} -> {memoryAfter.Rows.Count}; отпечаток памяти {Shorten(memoryBefore.Fingerprint)} -> {Shorten(memoryAfter.Fingerprint)}; холодная панель верных {coldCalls.Count(c => c.correct)} из {panel.Length}, плечо B верных {armBCalls.Count(c => c.correct)} из {panel.Length} при пределе постоянного ответа {constantCeiling}",
            hypothesis = "P38.1: обученный классификатор задаёт тему куска",
            hypothesis_status = hypothesisStatus,
            hypothesis_evidence = $"плечо B верных {armBCalls.Count(c => c.correct)} из {panel.Length}; перестановка признаков изменила ответов {swapAnswersChanged} из {panel.Length} и ответы пошли за признаками: {swapFollowedFeatures}; плечо B совпало с холодной панелью построчно {armBAgreesWithCold} из {panel.Length}",
            called_overload_in_arm_b = trainedOverloadName,
            keyword_overload_calls = 0,
            constant_answer_ceiling = constantCeiling,
            constant_answer_denominator = panel.Length,
            budget_fits_assigned = 1,
            budget_fits_actual = 1,
            budget_lessons_assigned = 6,
            budget_lessons_actual = lessons.Length,
            budget_calls_assigned = BudgetCallsAssigned,
            budget_calls_actual = budgetCalls,
            operations_over_budget = overBudgetCalls,
            empty_run_guard_passed = guardPassed,
            product_source_all_pins_matched_at_run = allPinsMatch,
            exit_code = guardPassed ? 0 : 9,
            started_utc = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            finished_utc = finishedUtc.ToString("o", CultureInfo.InvariantCulture)
        }, Json));

        Console.WriteLine($"обращений в бюджете {budgetCalls} из {BudgetCallsAssigned}; сверх бюджета {overBudgetCalls}");
        Console.WriteLine($"холодно верных {coldCalls.Count(c => c.correct)} из {panel.Length}; плечо A {armACalls.Count(c => c.correct)} из {panel.Length}; плечо B {armBCalls.Count(c => c.correct)} из {panel.Length}; предел постоянного ответа {constantCeiling}");
        Console.WriteLine($"перестановка признаков: ответы пошли за признаками — {swapFollowedFeatures}");
        Console.WriteLine($"execution_status={executionStatus} learning_validity={learningValidity} hypothesis_status={hypothesisStatus}");

        if (!guardPassed)
        {
            Console.WriteLine("ОСТАНОВКА: фактическое число обращений к механизму не совпало с ожидаемым; пустой прогон не выдаётся за успех");
            return 9;
        }

        return 0;
    }

    // ── Auxiliary actions ─────────────────────────────────────────────

    // One preparatory call of the product prompt compiler.
    private static DevelopmentPromptCompilation? CompileOnce(
        DevelopmentPromptCompiler compiler,
        MethodInfo compileMethod,
        string compileName,
        string purpose,
        string rowId,
        string text)
    {
        var raw = compileMethod.Invoke(compiler, [text]);
        var result = (SemanticCompiler29.OperationResult<DevelopmentPromptCompilation>)raw!;
        var record = new CompileRecord
        {
            compile_index = Compiles.Count + 1,
            purpose = purpose,
            row = rowId,
            input_text = text,
            called_method = compileName,
            succeeded = result.IsSuccess,
            error_code = result.ErrorCode
        };
        if (result.IsSuccess)
        {
            var value = result.Value!;
            record.compiled_text = value.Text;
            record.compiled_domain = value.Domain.ToString();
            record.development_predicate_ids = value.DevelopmentPredicateIds;
            record.pipeline_predicates = value.PipelinePredicates;
            record.sub_segment_count = value.Segments.Length;
            record.sub_segment_texts = value.Segments.Select(s => s.Text).ToArray();
            record.sub_segment_domains = value.Segments.Select(s => s.Domain.ToString()).ToArray();
        }
        Compiles.Add(record);
        return result.IsSuccess ? result.Value : null;
    }

    // Assemble the inputs of the attributing router for the two assigned pieces.
    private static (AttributedSegmentInput Input, PanelRow Row)[] BuildArmAInputs(
        DevelopmentPromptCompiler compiler,
        MethodInfo compileMethod,
        string compileName,
        PanelRow[] panel,
        string runId)
    {
        var inputs = new (AttributedSegmentInput, PanelRow)[panel.Length];
        for (int i = 0; i < panel.Length; i++)
        {
            var row = panel[i];
            var compiled = CompileOnce(
                compiler, compileMethod, compileName,
                $"подготовка плеча A ({runId}): компиляция назначенного куска строк {row.FirstLine}-{row.LastLine}",
                row.RowId, row.Text);
            inputs[i] = compiled is null
                ? (E24SegmentInputBridge.BuildWithoutCompilation(runId, i + 1, row.Text), row)
                : (E24SegmentInputBridge.Build(runId, i + 1, compiled), row);
        }
        return inputs;
    }

    // One run of arm A: one call of the product Route on both pieces at once.
    private static AttributedSegmentDocument[] RunArmA(
        AttributedSegmentRouter router,
        MethodInfo routeMethod,
        string routeName,
        (AttributedSegmentInput Input, PanelRow Row)[] inputs,
        PanelRow[] panel,
        string group,
        string arm,
        string armMeaning,
        int routeInvocationIndex,
        int memoryRows)
    {
        var segmentInputs = inputs.Select(p => p.Input).ToArray();
        var raw = routeMethod.Invoke(router, [segmentInputs, null]);
        var documents = (AttributedSegmentDocument[])raw!;

        for (int i = 0; i < panel.Length; i++)
        {
            var row = panel[i];
            var input = inputs[i].Input;
            var document = documents.ElementAtOrDefault(i);
            var existing = input.ExistingDomain;
            var source = existing is { } value && value != Domain.UNKNOWN
                ? $"заранее известная тема куска из продуктового компилятора ({value}); у продуктового маршрутизатора она имеет приоритет над его собственным классификатором"
                : "собственный классификатор продуктового размечающего маршрутизатора (DomainClassifierUnit, проект 23)";

            Calls.Add(new CallRecord
            {
                call_index = Calls.Count + 1,
                group = group,
                arm = arm,
                arm_meaning = armMeaning,
                row = row.RowId,
                span_first_line = row.FirstLine,
                span_last_line = row.LastLine,
                span_text = row.Text,
                input_kind = "вход размечающего маршрутизатора: имя куска, текст, строковые признаки и заранее известная тема",
                input_features = null,
                input_segment_id = input.SegmentId,
                input_predicate_ids = input.PredicateIds,
                input_existing_domain = existing?.ToString() ?? "нет",
                called_method = routeName,
                called_method_return_shape = "массив объектов разметки AttributedSegmentDocument, без обёртки результата операции",
                route_invocation_index = routeInvocationIndex,
                returned_failure = document is null,
                error_code = document is null ? "НЕТ ОБЪЕКТА ДЛЯ ЭТОГО КУСКА" : "",
                answer = document?.Domain.ToString() ?? "не измерено",
                gold = row.Gold.ToString(),
                correct = document is not null && document.Domain == row.Gold,
                memory_rows_at_call = memoryRows,
                domain_source = source,
                domain_confidence = document?.DomainConfidence
            });
        }
        return documents;
    }

    // One call of the trained overload by numeric features.
    private static (Domain Domain, bool Failed, string ErrorCode) InvokeTrainedOverload(
        SemanticCompiler29.RouteClassifier classifier,
        MethodInfo method,
        string methodName,
        int[] features,
        PanelRow row,
        Domain gold,
        string group,
        string arm,
        string armMeaning,
        int memoryRows,
        string domainSource,
        string? inputSegmentId = null,
        string[]? inputPredicateIds = null)
    {
        var raw = method.Invoke(classifier, [features]);
        var result = (SemanticCompiler29.OperationResult<Domain>)raw!;
        var answer = result.IsSuccess ? result.Value : Domain.UNKNOWN;

        Calls.Add(new CallRecord
        {
            call_index = Calls.Count + 1,
            group = group,
            arm = arm,
            arm_meaning = armMeaning,
            row = row.RowId,
            span_first_line = row.FirstLine,
            span_last_line = row.LastLine,
            span_text = row.Text,
            input_kind = "набор числовых признаков",
            input_features = features,
            input_segment_id = inputSegmentId,
            input_predicate_ids = inputPredicateIds,
            input_existing_domain = null,
            called_method = methodName,
            called_method_return_shape = "обёртка результата операции с темой внутри",
            route_invocation_index = null,
            returned_failure = !result.IsSuccess,
            error_code = result.ErrorCode,
            answer = result.IsSuccess ? answer.ToString() : $"ОТКАЗ:{result.ErrorCode}",
            gold = gold.ToString(),
            correct = result.IsSuccess && answer == gold,
            memory_rows_at_call = memoryRows,
            domain_source = domainSource,
            domain_confidence = null
        });

        return (answer, !result.IsSuccess, result.ErrorCode);
    }

    // A snapshot of the trained memory: the rows and their fingerprint.
    private static (List<string> Rows, string Fingerprint) ReadMemory(
        SemanticCompiler29.RouteClassifier classifier,
        FieldInfo memoryField,
        ref int reads)
    {
        reads++;
        var stored = (List<(int[] Predicates, Domain Domain)>)memoryField.GetValue(classifier)!;
        var rows = stored
            .Select(row => $"[{string.Join(",", row.Predicates)}]=>{row.Domain}")
            .ToList();
        var canonical = string.Join(";", rows);
        return (rows, Sha256OfText(canonical));
    }

    // A human description of the markup object for the raw data.
    private static object DescribeDocument(AttributedSegmentDocument document) => new
    {
        segment_id = document.SegmentId,
        text = document.Text,
        predicate_ids = document.PredicateIds,
        domain = document.Domain.ToString(),
        domain_confidence = document.DomainConfidence,
        evidence = document.Evidence
    };

    // The full name of the actually called class member with the types and the return.
    private static string Describe(MethodInfo method)
    {
        var parameters = string.Join(", ", method.GetParameters().Select(p => PrettyType(p.ParameterType)));
        return $"{method.DeclaringType!.FullName}.{method.Name}({parameters}) -> {PrettyType(method.ReturnType)}";
    }

    // The readable name of a type, including the generic ones.
    private static string PrettyType(Type type)
    {
        if (type.IsArray)
            return PrettyType(type.GetElementType()!) + "[]";
        if (!type.IsGenericType)
            return type.Name;
        var name = type.Name[..type.Name.IndexOf('`')];
        var arguments = string.Join(",", type.GetGenericArguments().Select(PrettyType));
        return $"{name}<{arguments}>";
    }

    private static string Shorten(string fingerprint)
        => fingerprint.Length <= 8 ? fingerprint : fingerprint[..8] + "…";

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // A single writing of text: UTF-8 without a byte order mark, only LF, without
    // trailing spaces, from the first writing and not after the fact.
    private static void WriteLf(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n');
        if (body.Length > 0) body += "\n";
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }
}
