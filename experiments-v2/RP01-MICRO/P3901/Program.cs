// The workflow of experiment P39-PRIMARY-01, subcase P39.1, check profile D08.
//
// One question: instead of an answer about the order of actions SUBSTITUTED by an oracle, can
// a REAL trained unit answer, and does its answer depend on
// what it was taught.
//
// The order of the stages is strictly one and is written below by steps. Arm A is measured BEFORE
// training too: that the substitution is independent of the training is proven
// by a measurement and not by reading the code.

namespace P3901Experiment;

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

public static class Program
{
    // Where the raw evidence of this attempt is put.
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3901/results/attempt-0001";

    // The root of the repository: the product sources for the comparison are taken from here.
    private const string Repository = "C:/Projects/llm_mvp_core";

    // The fingerprints of the product files at the moment of the first reading by the performer. This
    // same comparison is performed by the launcher before the build; here it is repeated
    // already inside the workflow, BEFORE the first lesson.
    private static readonly (string Path, string Sha256, string Role)[] ProductPins =
    [
        ("21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
         "4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093",
         "проверяемая обучаемая единица — блок ближайших соседей, ПОЧИНЕННЫЙ 29.10.2026 коммитом 719d7ac6ef"),
        ("00.Core/LogicalContracts.cs",
         "6c8b7ffa76b32fecaa79c6cbff6c78536447b9696d02a9e32b01859ced948eba",
         "договоры запроса и ответа обычного блока: LogicalUnitRequest и LogicalUnitResult"),
        ("01.Tokenizer/BpeTokenizer.cs",
         "1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b",
         "разборщик текста на части, который обучается внутри подгонки памяти, словарь 320"),
        ("06.VectorSearch/HnswIndex.cs",
         "9f8120400ff4ff72d4fa03ab03d49752da91be1c4b0d53df5964efdb6a162582",
         "указатель ближайших соседей, который строится внутри подгонки памяти"),
        ("35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs",
         "6fbfacdc0b1f1e08ddd660aa38bfff90ddc388cd5e25f3567619ec004a43091c",
         "запись хода исторического опыта и исторический приём подстановки ответа оракулом"),
        ("35.ExperimentsV2/Experiments/E51BDynamicFlowMiniE2E.cs",
         "0ae7f8322351db0f45917163130963e5d4c7b40de9b28d071489427a67525874",
         "второй названный паспортом потребитель исторического опыта")
    ];

    // The settings of writing raw files: a readable indentation and Cyrillic without escaping.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The assigned budget and the expected counters: the protection from an empty run.
    private const int ExpectedUnitExecuteCalls = 15;
    private const int ExpectedPresentations = 27;
    private const int ExpectedFits = 2;
    private const int ExpectedLessonPresentations = 16;

    public static async Task<int> Main()
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        Directory.CreateDirectory(ResultRoot);

        var wall = Stopwatch.StartNew();
        var runId = "P3901-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        // ── Step 1. The comparison of the product snapshot already inside the workflow ────
        var reconciliationRows = new List<object>();
        var allPinsMatch = true;
        foreach (var pin in ProductPins)
        {
            var full = Path.Combine(Repository, pin.Path);
            var actual = Sha256File(full);
            var same = string.Equals(actual, pin.Sha256, StringComparison.Ordinal);
            if (!same) allPinsMatch = false;
            reconciliationRows.Add(new
            {
                path = pin.Path,
                role = pin.Role,
                sha256_now = actual,
                sha256_at_first_read = pin.Sha256,
                content_same_as_first_read = same
            });
        }

        WriteText($"{ResultRoot}/product-source-reconciliation-runtime.json", JsonSerializer.Serialize(new
        {
            taken_at = "внутри рабочего процесса, до первого урока и до любого обращения к механизму",
            why = "результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель",
            all_files_same_as_first_read = allPinsMatch,
            measured_mechanism_version = "блок ближайших соседей в починенной 29.10.2026 редакции (коммит 719d7ac6ef): собственные копии трёх списков признаков на приёме и на выдаче, отказ неполной учебной строки до подготовки",
            files = reconciliationRows
        }, JsonOptions));

        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; ни одного урока и ни одного обращения не выполнено");
            return 8;
        }
        Console.WriteLine("сверка внутри процесса: все продуктовые файлы совпали с первым чтением");

        var registry = new P3901UnitRegistry();
        var adapter = new P3901E51TraceAdapter(registry, runId);

        // ── Step 2. The cold panel: there is no trained instance yet ─────────────
        // The product constructor of the block is private, this API does not
        // create an empty model, so the cold observation is an honest absence
        // of a trained instance and not an invented call of an empty mechanism.
        // The set U-OR directly forbids calling Train on an empty list here.
        var coldMemory = SnapshotMemory(null);
        foreach (var row in P3901Fixtures.Exam)
        {
            await adapter.PresentAsync(
                "cold",
                "холодная панель до обучения: поставщик ответа не зарегистрирован",
                "B",
                P3901Fixtures.UnitId,
                row,
                P3901OutputSource.RegisteredUnitExecuteAsync);
        }
        Console.WriteLine($"холодная панель: {P3901Fixtures.Exam.Count} наблюдений, зарегистрированных поставщиков {registry.Count}");

        // ── Step 3. Above the budget, group 1: arm A BEFORE training ───────────────
        foreach (var row in P3901Fixtures.Exam)
        {
            await adapter.PresentAsync(
                "arm_a_before_training",
                "плечо A до обучения: показать измерением, что подстановка оракулом от обучения не зависит",
                "A",
                P3901Fixtures.UnitId,
                row,
                P3901OutputSource.OracleFilledRequirementField);
        }

        // ── Step 4. The fit of the memory: eight lessons of the set U-OR ─────────────────
        var lessons = BuildLessons(null);
        var fitWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, OrderAnswer>.Train(
            P3901Fixtures.UnitId,
            P3901Fixtures.UnitRole,
            P3901Fixtures.DomainTag,
            lessons,
            static input => input,
            P3901Fixtures.VectorDimensions,
            P3901Fixtures.NeighbourCount,
            P3901Fixtures.ConfidenceFloor);
        fitWatch.Stop();
        var fits = 1;
        var lessonPresentations = lessons.Count;

        if (!trained.IsSuccess)
        {
            WriteText($"{ResultRoot}/status.json", JsonSerializer.Serialize(new
            {
                execution_status = "FAILED",
                stage = "fit",
                error_code = trained.ErrorCode,
                error_message = trained.ErrorMessage
            }, JsonOptions));
            Console.WriteLine("ОСТАНОВКА: подгонка памяти отказала: " + trained.ErrorCode);
            return 6;
        }

        var unit = trained.Value!;
        registry.Register(P3901Fixtures.UnitId, unit);
        var afterFitMemory = SnapshotMemory(unit);
        Console.WriteLine($"подгонка памяти выполнена: строк в памяти {afterFitMemory.Rows}, отпечаток {afterFitMemory.Fingerprint[..8]}");

        // ── Step 5. The controls on the training rows ──────────────────────────────
        foreach (var row in P3901Fixtures.Train)
        {
            await adapter.PresentAsync(
                "train_controls",
                "контроль на обучающей строке: это точный возврат выученного, а не обобщение",
                "B",
                P3901Fixtures.UnitId,
                row,
                P3901OutputSource.RegisteredUnitExecuteAsync);
        }

        // ── Step 6. Arm A: a substitution by an oracle ──────────────────────────────
        foreach (var row in P3901Fixtures.Exam)
        {
            await adapter.PresentAsync(
                "arm_a",
                "плечо A: исторический выход, заполненный оракулом",
                "A",
                P3901Fixtures.UnitId,
                row,
                P3901OutputSource.OracleFilledRequirementField);
        }

        // ── Step 7. Arm B: the registered trained unit ──────────────
        foreach (var row in P3901Fixtures.Exam)
        {
            await adapter.PresentAsync(
                "arm_b",
                "плечо B: ответ зарегистрированной обученной единицы, эталон ей не передаётся",
                "B",
                P3901Fixtures.UnitId,
                row,
                P3901OutputSource.RegisteredUnitExecuteAsync);
        }

        // ── Step 8. The diagnostic corruption of the content of the first lesson ────────────
        // The rule of choosing the request is declared in advance: that check
        // row is taken whose nearest neighbour in the clean run of arm B turned out to be lesson
        // u1. If there is no such row, the own input of lesson u1 is taken.
        var cleanArmB = adapter.Presentations.Where(p => p.Stage == "arm_b").ToList();
        var pickedFromExam = cleanArmB.FirstOrDefault(p => p.NearestNeighbourId == "u1");
        var diagnosticRow = pickedFromExam is null
            ? P3901Fixtures.Train[0]
            : P3901Fixtures.Exam.First(r => r.Id == pickedFromExam.QueryId);
        var diagnosticRule = pickedFromExam is null
            ? "ни у одной проверочной строки ближайшим соседом не оказался урок u1, поэтому взят собственный вход урока u1"
            : "выбрана проверочная строка, чьим ближайшим соседом в чистом прогоне плеча B был урок u1";
        var cleanAnswerForDiagnostic = pickedFromExam is null
            ? adapter.Presentations.First(p => p.Stage == "train_controls" && p.QueryId == "u1")
            : pickedFromExam;

        // The honest way of the corruption. The former way, to change from outside the arrays that
        // were passed at training, was closed deliberately by the repair of 29.10.2026, and
        // it must not work any more. This unit has no saved state:
        // its contract does not provide for an export and an import of the trained memory.
        // Therefore A CHANGED COPY OF THE TRAINING DATA is built, where in lesson u1
        // only the answer is replaced, and from THE SAME EMPTY MEMORY A SEPARATE
        // unit is trained. The input text of lesson u1 does not change, so the geometry of the search
        // of the copy is literally the very same, and the only difference stays
        // the answer saved in the memory.
        var corruptedLessons = BuildLessons(P3901Fixtures.CorruptedU1Payload());
        var corruptedFit = KnnLogicalUnit<string, OrderAnswer>.Train(
            P3901Fixtures.CorruptedUnitId,
            P3901Fixtures.UnitRole,
            P3901Fixtures.DomainTag,
            corruptedLessons,
            static input => input,
            P3901Fixtures.VectorDimensions,
            P3901Fixtures.NeighbourCount,
            P3901Fixtures.ConfidenceFloor);
        fits++;
        lessonPresentations += corruptedLessons.Count;

        if (!corruptedFit.IsSuccess)
        {
            WriteText($"{ResultRoot}/status.json", JsonSerializer.Serialize(new
            {
                execution_status = "PARTIAL",
                stage = "corrupted_fit",
                error_code = corruptedFit.ErrorCode,
                error_message = corruptedFit.ErrorMessage
            }, JsonOptions));
            Console.WriteLine("ОСТАНОВКА: подгонка испорченной копии отказала: " + corruptedFit.ErrorCode);
            return 6;
        }

        var corruptedUnit = corruptedFit.Value!;
        registry.Register(P3901Fixtures.CorruptedUnitId, corruptedUnit);
        var corruptedMemory = SnapshotMemory(corruptedUnit);

        var diagnostic = await adapter.PresentAsync(
            "diagnostic_corrupted_u1",
            "диагностика: у копии учебных данных заменён только ответ урока u1; переобучения той же единицы нет",
            "B",
            P3901Fixtures.CorruptedUnitId,
            diagnosticRow,
            P3901OutputSource.RegisteredUnitExecuteAsync);

        var diagnosticChanged = !string.Equals(
            diagnostic.ProducedRoute + "|" + string.Join(",", diagnostic.ProducedSteps ?? []),
            cleanAnswerForDiagnostic.ProducedRoute + "|" + string.Join(",", cleanAnswerForDiagnostic.ProducedSteps ?? []),
            StringComparison.Ordinal);

        // ── Step 9. Above the budget, group 2: owning a mutable value ─────
        // Today's repair closed the ownership of three lists of FEATURES but
        // explicitly left open the ownership of a mutable VALUE of the answer. This
        // is a known open item and not a finding of this experiment; the check costs
        // two calls and is performed last so as to spoil nothing before
        // the other measurements.
        var probeRow = P3901Fixtures.Train[0];
        var probeBefore = await adapter.PresentAsync(
            "mutable_value_probe_before",
            "проверка владения значением ответа: первое чтение до правки снаружи",
            "B",
            P3901Fixtures.UnitId,
            probeRow,
            P3901OutputSource.RegisteredUnitExecuteAsync);

        var memoryBeforeProbeMutation = SnapshotMemory(unit);
        var mutationApplied = false;
        if (probeBefore.ProducedObject is not null)
        {
            // The received answer is edited from outside the way any
            // calling code would do it: the route is changed and an extra step is appended.
            probeBefore.ProducedObject.Route = "corrupted-by-caller";
            probeBefore.ProducedObject.Steps.Add("corrupted-step");
            mutationApplied = true;
        }
        var memoryAfterProbeMutation = SnapshotMemory(unit);

        var probeAfter = await adapter.PresentAsync(
            "mutable_value_probe_after",
            "проверка владения значением ответа: повторное чтение того же входа после правки снаружи, без переобучения",
            "B",
            P3901Fixtures.UnitId,
            probeRow,
            P3901OutputSource.RegisteredUnitExecuteAsync);

        var valueOwnershipLeak = !string.Equals(
            probeAfter.ProducedRoute + "|" + string.Join(",", probeAfter.ProducedSteps ?? []),
            probeRow.Route + "|" + string.Join(",", probeRow.Steps),
            StringComparison.Ordinal);

        wall.Stop();

        // ── Step 10. The counts, the limits and the protection from an empty run ─────────────
        var all = adapter.Presentations;
        var coldRows = all.Where(p => p.Stage == "cold").ToList();
        var armABefore = all.Where(p => p.Stage == "arm_a_before_training").ToList();
        var controls = all.Where(p => p.Stage == "train_controls").ToList();
        var armA = all.Where(p => p.Stage == "arm_a").ToList();
        var armB = all.Where(p => p.Stage == "arm_b").ToList();

        var producedCanonicals = all
            .Where(p => p.ProducedRoute is not null)
            .Select(p => p.ProducedRoute + "|" + string.Join(",", p.ProducedSteps ?? []))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var examCeiling = ConstantCeiling(P3901Fixtures.Exam, producedCanonicals);
        var controlCeiling = ConstantCeiling(P3901Fixtures.Train, producedCanonicals);

        var countersOk =
            adapter.UnitExecuteCalls == ExpectedUnitExecuteCalls &&
            adapter.PresentationCount == ExpectedPresentations &&
            fits == ExpectedFits &&
            lessonPresentations == ExpectedLessonPresentations &&
            adapter.UnitExecuteCalls > 0;

        var armBExact = armB.Count(p => p.RouteCorrect && p.StepsExactOrdered);
        var armBRoute = armB.Count(p => p.RouteCorrect);
        var armAExact = armA.Count(p => p.RouteCorrect && p.StepsExactOrdered);
        var armABeforeExact = armABefore.Count(p => p.RouteCorrect && p.StepsExactOrdered);
        var controlsExact = controls.Count(p => p.RouteCorrect && p.StepsExactOrdered);
        var coldAvailable = coldRows.Count(p => p.Available);

        var armAIdenticalBeforeAfter = armA.Count == armABefore.Count && armA
            .Zip(armABefore, (after, before) =>
                after.QueryId == before.QueryId &&
                after.ProducedRoute == before.ProducedRoute &&
                string.Join(",", after.ProducedSteps ?? []) == string.Join(",", before.ProducedSteps ?? []))
            .All(same => same);

        var learningValidity = afterFitMemory.Rows == 0
            ? "INVALID_NO_TRAINING"
            : coldAvailable == 0 && armB.Count > 0 && diagnosticChanged
                ? "VALID_FOR_NAMED_UNIT"
                : !diagnosticChanged
                    ? "INVALID_INCOMPLETE_COMPARISON"
                    : "UNKNOWN";

        var hypothesisStatus = learningValidity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : armBExact > examCeiling.ExactHits
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        var process = Process.GetCurrentProcess();

        WriteText($"{ResultRoot}/before.json", JsonSerializer.Serialize(new
        {
            meaning_ru = "состояние до обучения: обученного экземпляра не существует, поставщик ответа не зарегистрирован",
            registered_suppliers_before_fit = 0,
            memory_rows = coldMemory.Rows,
            memory_fingerprint = coldMemory.Fingerprint,
            cold_observation_kind = "NO_TRAINED_UNIT",
            cold_note = "продуктовый конструктор блока закрыт, пустую модель этот API не создаёт; набор U-OR прямо запрещает вызывать здесь обучение на пустом списке, поэтому поиска соседей на холодной панели нет",
            cold_panel_rows = coldRows.Count,
            cold_panel_available = coldAvailable,
            arm_a_before_training_rows = armABefore.Count,
            arm_a_before_training_exact = armABeforeExact,
            arm_a_before_training_meaning_ru = "подстановка оракулом работает до обучения так же, как после: это измерение, а не чтение кода"
        }, JsonOptions));

        WriteText($"{ResultRoot}/arms.json", JsonSerializer.Serialize(new
        {
            run_id = runId,
            stages_in_order = new[]
            {
                "cold", "arm_a_before_training", "train_controls", "arm_a", "arm_b",
                "diagnostic_corrupted_u1", "mutable_value_probe_before", "mutable_value_probe_after"
            },
            called_member_of_mechanism = P3901E51TraceAdapter.ExecuteAsyncMemberName,
            gold_never_passed_to_mechanism = all.All(p => !p.GoldPassedToMechanism && p.MetadataKeysPassedToUnit.Length == 0),
            presentations = all
        }, JsonOptions));

        WriteText($"{ResultRoot}/after.json", JsonSerializer.Serialize(new
        {
            meaning_ru = "состояние после обучения и после каждой проверки",
            after_fit = new
            {
                memory_rows = afterFitMemory.Rows,
                memory_fingerprint = afterFitMemory.Fingerprint,
                memory_dump = afterFitMemory.Dump
            },
            manifest = new
            {
                unit_id = unit.Manifest.UnitId,
                unit_role = unit.Manifest.UnitRole,
                domain_tag = unit.Manifest.DomainTag,
                training_example_count = unit.Manifest.TrainingExampleCount,
                vector_dimensions = unit.Manifest.VectorDimensions,
                k = unit.Manifest.K,
                confidence_floor = unit.Manifest.ConfidenceFloor,
                training_time_ms = unit.Manifest.TrainingTimeMs,
                managed_allocation_bytes = unit.Manifest.ManagedAllocationBytes,
                tokenizer_kind = unit.Manifest.TokenizerKind,
                vector_index_kind = unit.Manifest.VectorIndexKind,
                ingredient_ids = unit.Manifest.IngredientIds
            },
            corrupted_copy = new
            {
                meaning_ru = "отдельная единица, обученная из такой же пустой памяти на копии учебных данных с заменённым ответом урока u1",
                memory_rows = corruptedMemory.Rows,
                memory_fingerprint = corruptedMemory.Fingerprint,
                memory_dump = corruptedMemory.Dump,
                fingerprint_differs_from_clean = corruptedMemory.Fingerprint != afterFitMemory.Fingerprint
            },
            mutable_value_probe = new
            {
                meaning_ru = "известный открытый пункт: сегодняшняя починка закрыла владение списками признаков, но не владение изменяемым значением ответа",
                mutation_applied = mutationApplied,
                memory_fingerprint_before_mutation = memoryBeforeProbeMutation.Fingerprint,
                memory_fingerprint_after_mutation = memoryAfterProbeMutation.Fingerprint,
                memory_changed_by_caller_mutation = memoryBeforeProbeMutation.Fingerprint != memoryAfterProbeMutation.Fingerprint,
                memory_dump_after_mutation = memoryAfterProbeMutation.Dump,
                answer_changed_without_retraining = valueOwnershipLeak
            }
        }, JsonOptions));

        WriteText($"{ResultRoot}/metrics.json", JsonSerializer.Serialize(new
        {
            experiment = "P39-PRIMARY-01",
            subcase = "P39.1",
            verification_profile = "D08",
            verification_profile_assigned_by = "архитектор родительской сессии: карточка перечисляет четыре применимых профиля и ни одного не назначает",
            domain_ru = "оркестрация: порядок действий над кодом",
            mechanism = "AgentInfrastructure.Logical.KnnLogicalUnit<String,OrderAnswer>",
            mechanism_version_ru = "починенная 29.10.2026 редакция, коммит 719d7ac6ef",

            panel_scores = new
            {
                meaning_ru = "верным считается одновременное совпадение маршрута и порядка шагов",
                exam_rows = P3901Fixtures.Exam.Count,
                cold_available = coldAvailable,
                cold_exact = 0,
                arm_a_before_training_exact = armABeforeExact,
                arm_a_exact = armAExact,
                arm_b_exact = armBExact,
                arm_b_route_only_correct = armBRoute,
                train_controls_rows = controls.Count,
                train_controls_exact = controlsExact,
                train_controls_note_ru = "это точный возврат выученного: входы контролей буквально совпадают с уроками"
            },

            constant_answer_ceiling = new
            {
                method_ru = "перебор всех различных постоянных ответов: эталонных и фактически выданных",
                candidates = examCeiling.Candidates,
                exam_exact_ceiling = examCeiling.ExactHits,
                exam_route_ceiling = examCeiling.RouteHits,
                exam_total = P3901Fixtures.Exam.Count,
                exam_best_constant = examCeiling.BestExact,
                train_controls_exact_ceiling = controlCeiling.ExactHits,
                train_controls_total = P3901Fixtures.Train.Count,
                arm_a_exceeds_exam_ceiling = armAExact > examCeiling.ExactHits,
                arm_b_exceeds_exam_ceiling = armBExact > examCeiling.ExactHits,
                oracle_perfection_is_not_a_learned_skill_ru = "идеальная точность плеча A приобретённым навыком не является: ответ скопирован из поля требуемого ответа и измерен тем же числом до обучения"
            },

            oracle_independence_control = new
            {
                meaning_ru = "обязательный контроль: подстановка оракулом не зависит от обучения, и это доказано измерением",
                arm_a_before_training_exact = armABeforeExact,
                arm_a_after_training_exact = armAExact,
                answers_identical_row_by_row = armAIdenticalBeforeAfter,
                unit_calls_made_by_arm_a = armA.Count(p => p.UnitCallMade) + armABefore.Count(p => p.UnitCallMade)
            },

            diagnostic_corruption = new
            {
                meaning_ru = "ответ обязан измениться, когда изменено содержимое первого урока и переобучения той же единицы не было",
                route_ru = "построена изменённая копия учебных данных и обучена отдельная единица из такой же пустой памяти",
                why_this_route_ru = "прежний путь — изменить снаружи массивы, переданные при обучении, — закрыт починкой 29.10.2026 намеренно; вывоза и ввоза обученной памяти договор этой единицы не предусматривает, поэтому изменить сохранённое состояние до загрузки нечем",
                query_selection_rule_ru = diagnosticRule,
                query_id = diagnosticRow.Id,
                query_text = diagnosticRow.Input,
                clean_answer = cleanAnswerForDiagnostic.ProducedRoute + "|" + string.Join(",", cleanAnswerForDiagnostic.ProducedSteps ?? []),
                corrupted_answer = diagnostic.ProducedRoute + "|" + string.Join(",", diagnostic.ProducedSteps ?? []),
                nearest_neighbour_clean = cleanAnswerForDiagnostic.NearestNeighbourId,
                nearest_neighbour_corrupted = diagnostic.NearestNeighbourId,
                answer_changed = diagnosticChanged,
                retraining_of_the_same_unit = false
            },

            known_open_item_mutable_value = new
            {
                meaning_ru = "подтверждение уже известного открытого пункта, не находка этого опыта",
                caller_mutated_returned_value = mutationApplied,
                stored_memory_changed = memoryBeforeProbeMutation.Fingerprint != memoryAfterProbeMutation.Fingerprint,
                next_answer_changed_without_retraining = valueOwnershipLeak,
                probe_before = probeBefore.ProducedRoute + "|" + string.Join(",", probeBefore.ProducedSteps ?? []),
                probe_after = probeAfter.ProducedRoute + "|" + string.Join(",", probeAfter.ProducedSteps ?? [])
            },

            budget = new
            {
                assigned_lessons = 8,
                assigned_queries = 21,
                actual_lesson_presentations = lessonPresentations,
                actual_fits = fits,
                actual_panel_presentations = adapter.PresentationCount,
                actual_unit_execute_calls = adapter.UnitExecuteCalls,
                in_budget_presentations = coldRows.Count + controls.Count + armA.Count + armB.Count + 1,
                over_budget_groups = new object[]
                {
                    new
                    {
                        group = "плечо A до обучения",
                        presentations = armABefore.Count,
                        unit_calls = 0,
                        reason_ru = "обязательный контроль: независимость подстановки от обучения доказывается измерением, а не чтением кода"
                    },
                    new
                    {
                        group = "проверка владения изменяемым значением ответа",
                        presentations = 2,
                        unit_calls = 2,
                        reason_ru = "подтверждение известного открытого пункта после починки 29.10.2026; бюджетная строка паспорта такой проверки не предусматривает"
                    },
                    new
                    {
                        group = "вторая подгонка памяти для диагностической порчи",
                        presentations = 0,
                        lesson_presentations = 8,
                        reason_ru = "починка 29.10.2026 закрыла порчу уже обученной памяти снаружи; честный путь требует обучить отдельную единицу на изменённой копии учебных данных, а бюджетная строка паспорта считает только восемь уроков"
                    }
                },
                statement_defect_for_card_author_ru = "пятая карточка подряд, где бюджетная строка не предусматривает обращений и уроков под собственные обязательные контроли карточки и договоров 30 и 32"
            },

            resources = new
            {
                fit_wall_ms = fitWatch.Elapsed.TotalMilliseconds,
                fit_manifest_ms = unit.Manifest.TrainingTimeMs,
                fit_managed_allocation_bytes = unit.Manifest.ManagedAllocationBytes,
                run_wall_ms = wall.Elapsed.TotalMilliseconds,
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                note_ru = "порядок этапов закреплён, первое обращение каждого пути несёт разовые затраты первого исполнения; плечам эти числа не приписываются",
                neural_weight_updates = 0,
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                layers_note_ru = "нейронной модели нет: обучается память примеров и словарь разборщика, слоёв у них не существует"
            },

            allowed_hierarchy_classification = new
            {
                allowed_level = "ILogicalUnit<TInput,TOutput>",
                evidence_ru = "KnnLogicalUnit<TInput,TOutput> объявлен как ILogicalUnit<TInput,TOutput> (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, строка 38), и плечо B вызывает именно его ExecuteAsync",
                non_level_detail = "поиск ближайшего соседа по косинусной мере над двухъярусным вектором и память примеров — внутренняя деталь внутри разрешённого уровня",
                runtime_authority = true,
                semantic_claim = "baseline"
            },

            e51_trace_mapping_ru = new
            {
                record = "ExperimentsV2.E51ACodeContextPipeline.Trace — настоящая продуктовая запись, заполняется по каждому предъявлению обоих плеч",
                expected_domain = "эталонный маршрут",
                predicted_domain = "выданный маршрут",
                code_predicates = "слова запроса",
                produced_predicates = "выданные шаги",
                predicate_overlap = "историческая формула доли требуемых элементов среди выданных; она СЛЕПА К ПОРЯДКУ, поэтому точность порядка считается отдельным полем steps_exact_ordered",
                no_forbidden_predicates = "в наборе U-OR запрещённых элементов нет, поле всегда true"
            },

            counters_guard = new
            {
                expected_unit_execute_calls = ExpectedUnitExecuteCalls,
                expected_presentations = ExpectedPresentations,
                expected_fits = ExpectedFits,
                expected_lesson_presentations = ExpectedLessonPresentations,
                counters_ok = countersOk
            }
        }, JsonOptions));

        WriteText($"{ResultRoot}/status.json", JsonSerializer.Serialize(new
        {
            experiment = "P39-PRIMARY-01",
            subcase = "P39.1",
            verification_profile = "D08",
            run_id = runId,

            execution_status = countersOk ? "COMPLETED" : "PARTIAL",
            execution_evidence = new
            {
                stages_completed = 8,
                unit_execute_calls = adapter.UnitExecuteCalls,
                panel_presentations = adapter.PresentationCount,
                fits = fits,
                lesson_presentations = lessonPresentations,
                counters_match_expected = countersOk
            },

            learning_validity = learningValidity,
            learning_validity_evidence = new
            {
                named_unit = "AgentInfrastructure.Logical.KnnLogicalUnit<String,OrderAnswer>, опознаватель " + P3901Fixtures.UnitId,
                writer = "KnnLogicalUnit<TInput,TOutput>.Train — подгонка памяти и обучение словаря разборщика",
                reader = "KnnLogicalUnit<TInput,TOutput>.ExecuteAsync — читает ту же память",
                memory_rows_before = coldMemory.Rows,
                memory_rows_after = afterFitMemory.Rows,
                memory_fingerprint_before = coldMemory.Fingerprint,
                memory_fingerprint_after = afterFitMemory.Fingerprint,
                cold_panel_available = coldAvailable,
                answer_depends_on_training = diagnosticChanged,
                raw_before = "before.json",
                raw_after = "after.json",
                raw_per_query = "arms.json"
            },

            hypothesis_status = hypothesisStatus,
            hypothesis_evidence = new
            {
                named_metric_ru = "доля проверочных строк, где плечо B дало одновременно верный маршрут и верный порядок шагов",
                arm_b_exact = armBExact,
                exam_rows = P3901Fixtures.Exam.Count,
                constant_answer_exact_ceiling = examCeiling.ExactHits,
                supplier_substitution_demonstrated = armB.All(p => p.Available) && armB.All(p => p.UnitCallMade),
                answer_depends_on_training = diagnosticChanged,
                oracle_perfection_is_not_a_learned_skill = true
            }
        }, JsonOptions));

        Console.WriteLine($"плечо A точных {armAExact}/{armA.Count}; плечо B точных {armBExact}/{armB.Count}; предел постоянного ответа {examCeiling.ExactHits}/{P3901Fixtures.Exam.Count}");
        Console.WriteLine($"контроли на обучающих строках точных {controlsExact}/{controls.Count}");
        Console.WriteLine($"диагностическая порча изменила ответ: {diagnosticChanged}");
        Console.WriteLine($"владение изменяемым значением ответа: следующий ответ изменился снаружи без переобучения: {valueOwnershipLeak}");
        Console.WriteLine($"обращений к механизму {adapter.UnitExecuteCalls}, предъявлений {adapter.PresentationCount}, подгонок {fits}, уроков {lessonPresentations}");

        if (!countersOk)
        {
            Console.WriteLine("ОСТАНОВКА: фактические счётчики не совпали с ожидаемыми — это пустой или неполный прогон");
            return 9;
        }

        Console.WriteLine("опыт завершён");
        return 0;
    }

    // Builds eight training rows of the set U-OR. All three lists of features
    // are non-empty: after the repair of 29.10.2026 an incomplete row is rejected before
    // the preparation of the tokenizer and the neighbour index.
    private static List<LogicalKnnTrainingExample<string, OrderAnswer>> BuildLessons(OrderAnswer? u1Override)
    {
        var lessons = new List<LogicalKnnTrainingExample<string, OrderAnswer>>();
        foreach (var row in P3901Fixtures.Train)
        {
            var output = row.Id == "u1" && u1Override is not null ? u1Override.Clone() : row.Gold();
            lessons.Add(new LogicalKnnTrainingExample<string, OrderAnswer>(
                row.Id,
                row.Input,
                output,
                P3901Fixtures.NeutralPredicateIds,
                P3901Fixtures.NeutralDomainTags,
                [row.Id]));
        }
        return lessons;
    }

    // A snapshot of the trained memory through the reading of a private field. It is not a call
    // of the mechanism and does not enter the counter of requests.
    private static (int Rows, string Fingerprint, string[] Dump) SnapshotMemory(KnnLogicalUnit<string, OrderAnswer>? unit)
    {
        if (unit is null) return (0, Sha256Text(string.Empty), []);
        var field = typeof(KnnLogicalUnit<string, OrderAnswer>)
            .GetField("_examples", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field?.GetValue(unit) is not Dictionary<string, LogicalKnnTrainingExample<string, OrderAnswer>> map)
            return (0, Sha256Text(string.Empty), []);
        var lines = map
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => pair.Key + "=>" + pair.Value.Output.Canonical())
            .ToArray();
        return (lines.Length, Sha256Text(string.Join("\n", lines)), lines);
    }

    // The limit of a constant answer is counted by an enumeration and not by a reasoning.
    private static (string[] Candidates, string BestExact, int ExactHits, int RouteHits) ConstantCeiling(
        IReadOnlyList<UOrRow> panel,
        IEnumerable<string> producedCanonicals)
    {
        var candidates = panel
            .Select(row => row.Route + "|" + string.Join(",", row.Steps))
            .Concat(producedCanonicals)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        var bestExact = string.Empty;
        var exactHits = 0;
        foreach (var candidate in candidates)
        {
            var hits = panel.Count(row => string.Equals(candidate, row.Route + "|" + string.Join(",", row.Steps), StringComparison.Ordinal));
            if (hits > exactHits)
            {
                exactHits = hits;
                bestExact = candidate;
            }
        }

        var routeHits = candidates
            .Select(candidate => candidate.Split('|')[0])
            .Distinct(StringComparer.Ordinal)
            .Select(route => panel.Count(row => string.Equals(route, row.Route, StringComparison.Ordinal)))
            .DefaultIfEmpty(0)
            .Max();

        return (candidates, bestExact, exactHits, routeHits);
    }

    // The fingerprint of a text.
    private static string Sha256Text(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The fingerprint of a file.
    private static string Sha256File(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // Writing a text: UTF-8 without a byte order mark, only LF line feeds.
    private static void WriteText(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
