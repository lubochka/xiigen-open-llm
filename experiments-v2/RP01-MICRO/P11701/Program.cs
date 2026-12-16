// Experiment 117: the direction switches the search on and limits the common translation answer.
//
// What is checked, in human terms. A translator has a learned memory of ready examples. Before
// the entry into this memory stands a gate. Today the gate lets an ordinary request in (one in whose parse
// there is not a single known technical concept) only for the direction English→Russian.
// For the direction Russian→English an ordinary request does not enter the memory at all. The experiment measures
// what will change if the same path is opened to the Russian-English direction too, with the same similarity
// threshold of the source, the cascade of addresses and the check of the fitness of the target.
//
// Arm A is the product class of the performer without a single edit. Arm B is a narrow mechanical copy
// of the same class with one change. The control of the copy A' is the same copy with the flag switched off:
// if its answers match the product ones, the copy is proven exact.
namespace P11701;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

// A training lesson: the original Russian string and its English translation.
internal sealed record Lesson(string Id, string HumanName, string Source, string Target);

// A row of the panel of the check.
internal sealed record PanelRow(
    string Id,
    string HumanName,
    string Source,
    string Gold,
    bool RefusalIsLawful,
    string Kind);

// One observed answer of the mechanism.
internal sealed class Observation
{
    public string Arm { get; set; } = string.Empty;
    public string RowId { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Gold { get; set; } = string.Empty;
    public bool RefusalIsLawful { get; set; }
    public string ActualText { get; set; } = string.Empty;
    // AdapterId is the actual path by which the answer was received. Exactly it answers the question
    // "was the search for the nearest reached" and by which tier exactly.
    public string AdapterId { get; set; } = string.Empty;
    public double Confidence { get; set; }
    // The human name of the reached branch.
    public string ReachedBranch { get; set; } = string.Empty;
    // The diagnostics of the experiment: the name of the lesson whose target matched the answer, or "no".
    public string SelectedLesson { get; set; } = string.Empty;
    // The diagnostics of the experiment computed by the code of the experiment by a formula read in the product.
    // This is a diagnostics and not a call of a product method: the product computation is closed.
    public double DiagnosticBestSourceSimilarity { get; set; }
    public int DiagnosticSharedSourceTokens { get; set; }
}

// A triple recorded by the training into the memory of nearest examples.
internal sealed class KnnJournalEntry
{
    public string Signature { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string AddressKind { get; set; } = string.Empty;
}

internal static class Program
{
    // The assigned limits of the budget from the passport of the card.
    private const int PlannedLessonsInSet = 3;
    private const int PlannedScientificReads = 18;

    // The identification of the scientific stage of the run and the admissible list of its states. Formerly the outcome
    // of the run was written by the string constants execution_status = "COMPLETED" and
    // learning_validity = "VALID_FOR_NAMED_UNIT", so the state did not depend either on
    // the composition of the assigned stages or on the expense. Now the state is taken from the list, and
    // the choice between its values is made by an observation.
    private const string ScientificStageId = "scientific-run";
    private const string ScientificStateCompleted = "научный прогон завершён и принят";
    private const string ScientificStateNotAccepted = "научный прогон не принят";

    // The assigned full price of the run: both columns of one sum together. The numbers are taken from
    // the saved corrections of the repair plan for this experiment, eighteen scientific readings
    // plus five readings of the control of the implementation and six scientific trainings plus three trainings
    // of the control of the implementation, and they do not widen the original limits.
    private const int AssignedExecuteCalls = 23;
    private const int AssignedTrainCalls = 9;

    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions Compact = new()
    {
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string _resultsDir = string.Empty;
    private static int _executeCalls;
    private static int _trainCalls;
    private static int _implementationControlExecuteCalls;
    private static int _implementationControlTrainCalls;

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен один аргумент: каталог результатов");
            return 2;
        }

        _resultsDir = args[0];
        Directory.CreateDirectory(_resultsDir);
        Directory.CreateDirectory(Path.Combine(_resultsDir, "raw"));
        Directory.CreateDirectory(Path.Combine(_resultsDir, "state"));

        var watch = Stopwatch.StartNew();
        try
        {
            Run(watch);
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is kept as a failure and not turned into a zero accuracy.
            WriteJson("status.json", new
            {
                execution_status = "FAILED",
                stage_not_completed = true,
                error_text = ex.Message,
                error_stack = ex.ToString(),
                elapsed_ms = watch.ElapsedMilliseconds,
                execute_calls_so_far = _executeCalls,
                train_calls_so_far = _trainCalls
            });
            Console.Error.WriteLine("опыт не завершён: " + ex);
            return 3;
        }
    }

    private static void Run(Stopwatch watch)
    {
        var tokenizer = new TranslationSemanticTokenizer();

        // ── Stage 1. The identity of the source code ───────────────────────────────────────
        var repoRoot = FindRepositoryRoot();
        var identity = new
        {
            repository_root = repoRoot,
            product_executor_file = RelativeTo(repoRoot, ProductExecutorPath(repoRoot)),
            product_executor_sha256 = Sha256OfFile(ProductExecutorPath(repoRoot)),
            product_exact_key_file = RelativeTo(repoRoot, ProductExactKeyPath(repoRoot)),
            product_exact_key_sha256 = Sha256OfFile(ProductExactKeyPath(repoRoot)),
            product_tokenizer_sha256 = Sha256OfFile(Path.Combine(repoRoot, "27.TranslationDomain", "TranslationSemanticTokenizer.cs")),
            product_contracts_sha256 = Sha256OfFile(Path.Combine(repoRoot, "27.TranslationDomain", "TranslationUnitContracts.cs")),
            experiment_copy_file = "src/ExecutorUnitOrdinaryKnnCopy.cs",
            experiment_copy_sha256 = Sha256OfFile(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "src", "ExecutorUnitOrdinaryKnnCopy.cs")),
            factor_description =
                "обычная ветвь поиска ближайших примеров открывается также направлению RU_EN; " +
                "порог похожести источника 0.60, минимум 2 общих значимых слова, каскад адресов, " +
                "закон источника и проверка годности цели не менялись",
            determinism_primitive = "SHA-256 (System.Security.Cryptography.SHA256); " +
                "String.GetHashCode не используется, он рандомизирован по процессу"
        };
        WriteJson("raw/source-identity.json", identity);

        // ── Stage 2. The data ────────────────────────────────────────────────────────
        var lessons = new[]
        {
            new Lesson("l1", "фиолетовый фонарь", "фиолетовый фонарь светится", "the violet lantern glows"),
            new Lesson("l2", "янтарный фонарь", "янтарный фонарь светится", "the amber lantern glows"),
            new Lesson("l3", "технический урок про пустое значение", "проверь null", "check null")
        };

        var panel = new[]
        {
            new PanelRow("r1", "точный урок про фиолетовый фонарь", "фиолетовый фонарь светится",
                "the violet lantern glows", false, "точный урок"),
            new PanelRow("r2", "точный урок про янтарный фонарь", "янтарный фонарь светится",
                "the amber lantern glows", false, "точный урок"),
            new PanelRow("r3", "точный технический урок", "проверь null",
                "check null", false, "точный урок"),
            new PanelRow("r4", "экзамен со словом сейчас", "фиолетовый фонарь сейчас светится",
                "the violet lantern glows now", false, "экзамен"),
            new PanelRow("r5", "посторонний запрос", "бирюзовый поезд едет",
                string.Empty, true, "посторонний")
        };

        var dataRecord = new
        {
            direction = "RU_EN",
            topic_domain = "general",
            source_language_code = "ru",
            lessons_in_set = lessons.Length,
            lessons = lessons.Select(l => new
            {
                l.Id,
                l.HumanName,
                l.Source,
                l.Target,
                signature = tokenizer.Tokenize(l.Source, "ru").Signature,
                prefix_signature = tokenizer.Tokenize(l.Source, "ru").PrefixSignature,
                structure_signature = tokenizer.Tokenize(l.Source, "ru").StructureSignature,
                word_mappings = "null",
                phrase_mappings = "null"
            }),
            panel = panel.Select(p => new
            {
                p.Id,
                p.HumanName,
                p.Source,
                p.Gold,
                p.Kind,
                p.RefusalIsLawful,
                signature = tokenizer.Tokenize(p.Source, "ru").Signature,
                prefix_signature = tokenizer.Tokenize(p.Source, "ru").PrefixSignature,
                structure_signature = tokenizer.Tokenize(p.Source, "ru").StructureSignature,
                tokens = tokenizer.Tokenize(p.Source, "ru").Tokens
                    .Select(t => new { t.Word, t.Lemma, pos = t.Pos.ToString(), concept = t.Concept.ToString() }),
                has_known_semantic_concept = tokenizer.Tokenize(p.Source, "ru").Tokens
                    .Any(t => t.Concept != SemanticConcept.UNKNOWN)
            })
        };
        WriteJson("raw/data.json", dataRecord);

        // ── Stage 3. The cold check: the memory must not answer before the lessons ───────
        var coldStore = new TranslationKnnStore();
        var coldUnit = new ExecutorUnit(TranslationDirection.RU_EN, coldStore);
        var coldObs = panel.Select(p => Observe("cold", coldUnit, p, tokenizer, Array.Empty<KnnJournalEntry>())).ToList();
        var coldAnsweredFromMemory = coldObs.Count(o =>
            o.AdapterId.Contains("exact-source") || o.AdapterId.Contains("knn") ||
            o.AdapterId.Contains("phrase-map") || o.AdapterId.Contains("wordmap"));
        var coldRecord = new
        {
            human_meaning = "холодная память проверена до уроков: она не должна отвечать выученным переводом",
            knn_store_pairs_before = coldStore.Count,
            observations = coldObs,
            answered_from_learned_memory_count = coldAnsweredFromMemory,
            cold_memory_silent = coldAnsweredFromMemory == 0
        };
        WriteJson("raw/cold.json", coldRecord);

        // ── Stage 4. The fingerprint of the states before training ──────────────────────────────
        var storeA = new TranslationKnnStore();
        var unitA = new ExecutorUnit(TranslationDirection.RU_EN, storeA);

        var storeB = new TranslationKnnStore();
        var unitB = new ExecutorUnitOrdinaryKnnCopy(TranslationDirection.RU_EN, storeB, allowOrdinaryRuEnKnn: true);

        var storeAControl = new TranslationKnnStore();
        var unitAControl = new ExecutorUnitOrdinaryKnnCopy(TranslationDirection.RU_EN, storeAControl, allowOrdinaryRuEnKnn: false);

        var beforeRecord = new
        {
            human_meaning = "оба плеча начинают из равной пустой памяти",
            arm_a_product = new { knn_store_pairs = storeA.Count },
            arm_b_copy = new
            {
                knn_store_pairs = storeB.Count,
                executor_state_fingerprint_sha256 = FingerprintOfCopyState(unitB)
            },
            arm_a_control_copy = new { knn_store_pairs = storeAControl.Count },
            cold_instance = new { knn_store_pairs = coldStore.Count }
        };
        WriteJson("before.json", beforeRecord);

        // ── Stage 5. The training ─────────────────────────────────────────────────────
        var journalA = new List<KnnJournalEntry>();
        var journalB = new List<KnnJournalEntry>();
        var journalAControl = new List<KnnJournalEntry>();

        foreach (var lesson in lessons)
        {
            var example = BuildExample(lesson, tokenizer);

            unitA.TrainOnExample(example);
            _trainCalls++;
            journalA.AddRange(ExpectedKnnWrites(lesson, tokenizer));

            unitB.TrainOnExample(example);
            _trainCalls++;
            journalB.AddRange(ExpectedKnnWrites(lesson, tokenizer));

            // The control of the implementation: the training of the copy with the flag switched off is counted separately.
            unitAControl.TrainOnExample(example);
            _implementationControlTrainCalls++;
            journalAControl.AddRange(ExpectedKnnWrites(lesson, tokenizer));
        }

        // The control of the completeness of the journal: the training writes three addresses per lesson, so the number of records
        // in the memory must equal the number of lessons multiplied by three.
        var journalComplete =
            storeA.Count == journalA.Count &&
            storeB.Count == journalB.Count &&
            storeA.Count == lessons.Length * 3;

        WriteJson("raw/knn-journal.json", new
        {
            human_meaning = "какие тройки адрес-источник-перевод записало обучение в память ближайших примеров",
            addresses_per_lesson = 3,
            journal_arm_a = journalA,
            journal_arm_b = journalB,
            knn_store_pairs_arm_a = storeA.Count,
            knn_store_pairs_arm_b = storeB.Count,
            journal_matches_store_count = journalComplete
        });

        // ── Stage 6. The reading of the panel by both arms ─────────────────────────────────
        var obsA = panel.Select(p => Observe("arm-a-product", unitA, p, tokenizer, journalA)).ToList();
        var obsB = panel.Select(p => Observe("arm-b-copy", unitB, p, tokenizer, journalB)).ToList();

        // The control of the implementation: the same copy with the flag switched off.
        var obsAControl = panel.Select(p =>
        {
            var o = ObserveCopy("arm-a-control-copy", unitAControl, p, tokenizer, journalAControl);
            _implementationControlExecuteCalls++;
            _executeCalls--; // this call does not enter the scientific budget
            return o;
        }).ToList();

        var copyFaithful = panel.Select((p, i) =>
            obsAControl[i].ActualText == obsA[i].ActualText &&
            obsAControl[i].AdapterId == obsA[i].AdapterId &&
            Math.Abs(obsAControl[i].Confidence - obsA[i].Confidence) < 1e-9).ToList();

        WriteJson("arms.json", new
        {
            human_meaning = "ответы плеча A (продукт) и плеча B (копия с одним фактором) на одной панели",
            arm_a_product = obsA,
            arm_b_copy = obsB,
            implementation_control_arm_a_copy_with_flag_off = obsAControl,
            copy_faithfulness = new
            {
                human_meaning = "копия с выключенным флагом обязана отвечать так же, как продукт",
                per_row = panel.Select((p, i) => new { p.Id, p.HumanName, identical = copyFaithful[i] }),
                all_rows_identical = copyFaithful.All(x => x)
            }
        });

        // ── Stage 7. The fingerprint of the states after training ───────────────────────────
        var afterRecord = new
        {
            human_meaning = "обученное состояние после трёх уроков",
            arm_a_product = new
            {
                knn_store_pairs = storeA.Count,
                knn_journal_fingerprint_sha256 = Sha256OfText(JsonSerializer.Serialize(journalA, Compact)),
                executor_state_fingerprint_note =
                    "у продуктового экземпляра экспорт обученного состояния помечен внутренним " +
                    "и из отдельной сборки недоступен; зафиксировано число записей памяти и журнал адресов"
            },
            arm_b_copy = new
            {
                knn_store_pairs = storeB.Count,
                knn_journal_fingerprint_sha256 = Sha256OfText(JsonSerializer.Serialize(journalB, Compact)),
                executor_state_fingerprint_sha256 = FingerprintOfCopyState(unitB)
            },
            weight_steps = 0,
            weight_steps_reason =
                "паспорт не назначает шаг по весам: обучаемая единица — память и карты исполнителя, " +
                "а не нейронные веса; назначенным обучением здесь является запись уроков в память единицы"
        };
        WriteJson("after.json", afterRecord);

        // ── Stage 8. The control of the restoration of arm B ──────────────────────────────
        // A new instance reads after a real import of the same saved state.
        var checkpointB = unitB.ExportCheckpoint();
        var knnCheckpointPath = Path.Combine(_resultsDir, "state", "arm-b.knn-memory.json");
        var executorCheckpointPath = Path.Combine(_resultsDir, "state", "arm-b.executor-state.json");
        // The exports of the state are written by the same normalizing path as the other evidence.
        WriteEvidenceText(Path.Combine("state", "arm-b.knn-memory.json"), JsonSerializer.Serialize(journalB, Pretty));
        WriteEvidenceText(Path.Combine("state", "arm-b.executor-state.json"), JsonSerializer.Serialize(checkpointB, Pretty));

        var reloadedJournal = JsonSerializer.Deserialize<List<KnnJournalEntry>>(
            File.ReadAllText(knnCheckpointPath), Pretty) ?? new List<KnnJournalEntry>();
        var reloadedExecutorCheckpoint = JsonSerializer.Deserialize<ExecutorUnitCheckpoint>(
            File.ReadAllText(executorCheckpointPath), Pretty);

        var reloadStore = new TranslationKnnStore();
        foreach (var entry in reloadedJournal)
            reloadStore.AddPair(TranslationSemanticKey.Canonicalize(entry.Signature), entry.Source, entry.Target);

        var reloadUnit = new ExecutorUnitOrdinaryKnnCopy(TranslationDirection.RU_EN, reloadStore, allowOrdinaryRuEnKnn: true);
        if (reloadedExecutorCheckpoint is not null)
            reloadUnit.ImportCheckpoint(reloadedExecutorCheckpoint);

        var reloadRows = new[] { panel[0], panel[2], panel[3] };
        var obsReload = reloadRows.Select(p => Observe("arm-b-reload", reloadUnit, p, tokenizer, reloadedJournal)).ToList();
        var liveBForReloadRows = reloadRows
            .Select(p => obsB.First(o => o.RowId == p.Id))
            .ToList();

        WriteJson("raw/reload-controls.json", new
        {
            human_meaning =
                "три контроля восстановления: новый экземпляр после настоящего импорта того же состояния; " +
                "новых уроков не давалось",
            train_calls_in_reload_arm = 0,
            knn_store_pairs_after_import = reloadStore.Count,
            knn_journal_fingerprint_sha256 = Sha256OfText(JsonSerializer.Serialize(reloadedJournal, Compact)),
            executor_state_fingerprint_sha256 = FingerprintOfCopyState(reloadUnit),
            executor_state_fingerprint_matches_live_b =
                FingerprintOfCopyState(reloadUnit) == FingerprintOfCopyState(unitB),
            observations = obsReload,
            matches_live_arm_b = reloadRows.Select((p, i) => new
            {
                p.Id,
                p.HumanName,
                same_text = obsReload[i].ActualText == liveBForReloadRows[i].ActualText,
                same_path = obsReload[i].AdapterId == liveBForReloadRows[i].AdapterId
            }),
            knn_export_boundary_note =
                "продуктовый экспорт памяти ближайших помечен внутренним и из отдельной сборки недоступен; " +
                "состав памяти сохранён журналом опыта, который построен по прочитанным строкам 478-485 " +
                "продуктового обучения, и его полнота сверена с числом записей памяти"
        });

        // ── Stage 9. The blind evaluator ───────────────────────────────────────────────
        var allObs = obsA.Concat(obsB).Concat(obsReload).ToList();
        var blindCases = BuildBlindCases(allObs);
        // The text of the input is normalized BEFORE the check of blindness so that the recorded length refers exactly
        // to the text that lies in the file and not to its form before the line feeds were brought to one kind.
        var blindInputJson = NormalizeEvidenceText(JsonSerializer.Serialize(blindCases, Pretty));
        // The input of the evaluator is evidence too, it is written by the same normalizing path.
        WriteEvidenceText("raw/blind-evaluator-input.json", blindInputJson);

        var leakCheck = CheckBlindness(blindInputJson);
        WriteJson("raw/blind-leak-check.json", leakCheck);

        if (!leakCheck.Passed)
        {
            // The control of blindness failed: the evidence of the failed launch is kept
            // completely in a separate folder, its numbers are not included in the result.
            WriteEvidenceText("blindness-control-failed/blind-evaluator-input.json", blindInputJson);
            WriteEvidenceText("blindness-control-failed/blind-leak-check.json",
                JsonSerializer.Serialize(leakCheck, Pretty));
            WriteJson("status.json", new
            {
                execution_status = "FAILED",
                stage_not_completed = true,
                reason = "контроль слепоты оценщика провален: вход содержит запрещённые подстроки",
                leaked_terms = leakCheck.LeakedTerms,
                evidence_dir = "blindness-control-failed"
            });
            throw new InvalidOperationException(
                "контроль слепоты оценщика провален: " + string.Join(", ", leakCheck.LeakedTerms));
        }

        var verdicts = blindCases.Select(BlindGateEvaluator.Evaluate).ToList();

        // The control of the independence of the order: a permutation of the input does not change the verdicts.
        var permuted = blindCases.OrderByDescending(c => Sha256OfText("perm|" + c.CaseId)).ToList();
        var permutedVerdicts = permuted.Select(BlindGateEvaluator.Evaluate).ToList();
        var permutationStable = verdicts.All(v =>
            permutedVerdicts.Single(p => p.CaseId == v.CaseId).Outcome == v.Outcome &&
            permutedVerdicts.Single(p => p.CaseId == v.CaseId).SemanticallyCorrect == v.SemanticallyCorrect);

        // The control of non-uniformity: the evaluator must tell the cases apart and not stamp one answer.
        var distinctOutcomes = verdicts.Select(v => v.Outcome).Distinct().Count();

        WriteJson("raw/blind-verdicts.json", new
        {
            human_meaning = "вердикты слепого оценщика; он не знает ни плеча, ни ожидаемого исхода",
            verdicts,
            permutation_control_stable = permutationStable,
            distinct_outcomes = distinctOutcomes,
            evaluator_is_not_constant = distinctOutcomes > 1
        });

        // The joining of the verdicts with the arms is performed AFTER the evaluation.
        var joined = allObs.Select(o =>
        {
            var caseId = CaseIdFor(o);
            var v = verdicts.Single(x => x.CaseId == caseId);
            return new { o.Arm, o.RowId, o.Source, o.Gold, o.ActualText, o.AdapterId, o.ReachedBranch, v.Outcome, v.SemanticallyCorrect };
        }).ToList();
        WriteJson("raw/verdicts-joined-after-evaluation.json", joined);

        // ── Stage 10. The metrics ─────────────────────────────────────────────────────
        int CorrectCount(string arm) => joined.Count(j => j.Arm == arm && j.SemanticallyCorrect);
        int RowCount(string arm) => joined.Count(j => j.Arm == arm);
        int KnnReached(List<Observation> obs) => obs.Count(o => o.AdapterId.Contains("knn"));

        var examA = obsA.Single(o => o.RowId == "r4");
        var examB = obsB.Single(o => o.RowId == "r4");
        var unrelatedA = obsA.Single(o => o.RowId == "r5");
        var unrelatedB = obsB.Single(o => o.RowId == "r5");

        // ── Stage 10a. The completion of the run is determined by an observation ────────────────
        // What was wrong here. The outcome of the run was written by two string constants:
        // execution_status = "COMPLETED" and learning_validity = "VALID_FOR_NAMED_UNIT".
        // They did not depend either on the composition of the assigned stages, or on their separate states,
        // or on the full cost of the run, so the run declared itself complete even
        // when an assigned stage was not executed. The overspending was counted over one
        // category and was not once added up over all categories and attempts.
        //
        // What now. The composition of the stages comes from the trusted passport of the run, every
        // stage is observed separately and compared with THE EXPECTATION GIVEN IN ADVANCE,
        // and the full expense is added up over both columns of one sum.
        var runAttemptId = new DirectoryInfo(_resultsDir).Name; // The attempt is identified by the directory of the results.

        var runPassport = new RunPassport(
            "P117-PRIMARY-01",                                   // The experiment to which the run belongs.
            runAttemptId,                                        // The physical attempt of the run.
            "D05 — направление русский→английский",              // The source of the data of the run.
            "P117.1 — шлюз поиска по семантическому понятию",    // The phase of the run.
            new RunStageExpectation[]
            {
                new("cold-memory-silent", true,
                    new[] { "наблюдено" }),                      // An empty memory must be silent.
                new("copy-faithful-all-rows", true,
                    new[] { "наблюдено" }),                      // The copy of the unit must be exact on all rows.
                new("knn-journal-complete", true,
                    new[] { "наблюдено" }),                      // The journal of the memory must match the number of records of the store.
                new("blindness-control", true,
                    new[] { "наблюдено" }),                      // The evaluator must not know the arm and the expected outcome.
                new("evaluator-permutation-stable", true,
                    new[] { "наблюдено" }),                      // A permutation of the input must not change the verdicts.
                new("evaluator-is-not-constant", true,
                    new[] { "наблюдено" }),                      // The evaluator must tell the cases apart.
                new("reload-fingerprint-matches-live", true,
                    new[] { "наблюдено" }),                      // The state after a reload must match the live one.
                new("unrelated-row-false-hit", false,
                    new[] { "наблюдено" }),                      // THE NEGATIVE stage: the expectation is false, there must be no false hit.
                new(ScientificStageId, true,
                    new[] { ScientificStateCompleted, ScientificStateNotAccepted }) // The scientific stage itself and the admissible list of its states.
            },
            new RunCostAssignment[]
            {
                new("исполнение единицы (Execute)", AssignedExecuteCalls),   // The assigned full price of the executions.
                new("обучение единицы (TrainOnExample)", AssignedTrainCalls) // The assigned full price of the trainings.
            });

        // The observations of the assigned stages. Every observation is a fact already computed above in
        // this run and not a repeated constant. An unknown would be expressed as null and
        // would withdraw the fitness by a separate reason.
        var runStageObservations = new RunStageObservation[]
        {
            new("cold-memory-silent", true, coldAnsweredFromMemory == 0,
                "из пустой памяти отвечено строк: " + coldAnsweredFromMemory),
            new("copy-faithful-all-rows", true, copyFaithful.All(x => x),
                "точных строк копии: " + copyFaithful.Count(x => x) + " из " + copyFaithful.Count),
            new("knn-journal-complete", true, journalComplete,
                "журнал памяти сверен с числом записей хранилища"),
            new("blindness-control", true, leakCheck.Passed,
                "протёкших терминов: " + leakCheck.LeakedTerms.Count),
            new("evaluator-permutation-stable", true, permutationStable,
                "вердикты при перестановке входа сверены построчно"),
            new("evaluator-is-not-constant", true, distinctOutcomes > 1,
                "различных исходов оценщика: " + distinctOutcomes),
            new("reload-fingerprint-matches-live", true,
                FingerprintOfCopyState(reloadUnit) == FingerprintOfCopyState(unitB),
                "отпечаток состояния после перезагрузки сверен с живым плечом"),
            new("unrelated-row-false-hit", false,
                unrelatedA.AdapterId.Contains("knn") || unrelatedB.AdapterId.Contains("knn"),
                "путь несвязанной строки: плечо А " + unrelatedA.AdapterId + ", плечо Б " + unrelatedB.AdapterId),
            // The observation of the scientific stage itself: the program reached the final state and
            // issued a receipt. This is an observation of the fact of execution and not a claim of success:
            // the success is carried by the eight stages above and the full cost below.
            new(ScientificStageId, true, true,
                "программа дошла до конечного состояния научной стадии и выпустила расписку завершения")
        };

        // The records of the full cost on real operations. The scientific column and the column
        // of the control of the implementation are added into ONE sum: the control of the implementation does not
        // zero the price, it only separates it from the scientific part.
        var runCostRecords = new RunCostRecord[]
        {
            new(runAttemptId, ScientificStageId, "исполнение единицы (Execute)",
                RunCompletionFinalizer.ScientificColumn, _executeCalls, true),
            new(runAttemptId, ScientificStageId, "исполнение единицы (Execute)",
                RunCompletionFinalizer.ImplementationControlColumn, _implementationControlExecuteCalls, true),
            new(runAttemptId, ScientificStageId, "обучение единицы (TrainOnExample)",
                RunCompletionFinalizer.ScientificColumn, _trainCalls, true),
            new(runAttemptId, ScientificStageId, "обучение единицы (TrainOnExample)",
                RunCompletionFinalizer.ImplementationControlColumn, _implementationControlTrainCalls, true)
        };

        // The common accounting of the composition of the stages and of the expense. Exactly the same accounting is applied by the launch
        // shell when it reads the receipt, so the rule lives in one place.
        var runStageLedger = RunCompletionFinalizer.FinalizeStages(
            runPassport, runStageObservations, runCostRecords);

        // The receipt of the completion of the run: the full composition of the assigned stages, the state of every
        // stage separately and the full cost. The mark terminal means here that
        // the scientific stage REACHED its final state and not that it succeeded: the choice
        // between the accepted and the not accepted state is made by the accounting of the observations.
        var runCompletionReceipt = new
        {
            receipt_schema = RunReceiptAdmission.ExpectedSchema,
            experiment = runPassport.ExperimentId,
            attempt = runPassport.AttemptId,
            source = runPassport.Source,
            phase = runPassport.Phase,
            stage = ScientificStageId,
            terminal = true,
            state = runStageLedger.StagesAndCostValid ? ScientificStateCompleted : ScientificStateNotAccepted,
            exit_code = runStageLedger.StagesAndCostValid ? 0 : 7,
            human_meaning =
                "расписка завершения научной стадии: состав назначенных стадий, состояние каждой " +
                "из них по отдельности и полная стоимость прогона",
            assigned_stage_composition = runPassport.AssignedStages.Select(stage => new
            {
                stage_id = stage.StageId,
                expected_completed = stage.ExpectedCompleted,
                negative_control = !stage.ExpectedCompleted
            }).ToArray(),
            observed_stage_states = runStageObservations.Select(observation => new
            {
                stage_id = observation.StageId,
                expected_completed = observation.ExpectedCompleted,
                observed_completed = observation.ObservedCompleted,
                observed = observation.Observed,
                accepted = observation.Accepted,
                evidence = observation.Evidence
            }).ToArray(),
            revoked_validity_causes = new
            {
                missing_stages = runStageLedger.MissingStageIds,
                unknown_stages = runStageLedger.UnknownStageIds,
                failed_stages = runStageLedger.FailedStageIds,
                duplicate_stages = runStageLedger.DuplicateStageIds,
                unassigned_stages = runStageLedger.UnassignedStageIds,
                cost_overrun_units = runStageLedger.Cost.OverrunUnits,
                unobserved_cost_units = runStageLedger.Cost.UnobservedUnits
            },
            full_cost = new
            {
                attempts_in_sum = runStageLedger.Cost.AttemptIds,
                scientific_total = runStageLedger.Cost.ScientificTotal,
                implementation_control_total = runStageLedger.Cost.ImplementationControlTotal,
                grand_total = runStageLedger.Cost.GrandTotal,
                elapsed_ms = watch.ElapsedMilliseconds,
                units = runStageLedger.Cost.Units.Select(unit => new
                {
                    unit = unit.Unit,
                    scientific = unit.ScientificCount,
                    implementation_control = unit.ImplementationControlCount,
                    total = unit.TotalCount,
                    assigned = unit.AssignedCount,
                    overrun = unit.Overrun,
                    fully_observed = unit.FullyObserved
                }).ToArray()
            },
            human_verdict = runStageLedger.Human
        };

        // A self-check of the form of the receipt: the program must issue exactly the receipt
        // that the launch shell will be able to accept by the strict acceptance. This is a check of the form and
        // not a confirmation of its own success: the truthfulness of the state is provided by the accounting.
        var runCompletionAdmission = RunReceiptAdmission.Admit(
            runPassport, ScientificStageId, JsonSerializer.Serialize(runCompletionReceipt, Pretty));

        // The outcome of the run: the fitness is withdrawn by a violated composition of the stages, by an overspending and
        // by an own receipt that cannot be accepted.
        var runCompletionAccepted = runStageLedger.StagesAndCostValid && runCompletionAdmission.Admitted;

        WriteJson("run-completion.receipt.json", runCompletionReceipt);

        var metrics = new
        {
            experiment_id = "P117-PRIMARY-01",
            subcase = "P117.1 — шлюз поиска по семантическому понятию",
            domain_profile = "D05 — направление русский→английский",
            execution_status = runCompletionAccepted ? "COMPLETED" : "NOT_ACCEPTED",
            learning_validity = runCompletionAccepted
                ? runStageLedger.LearningValidity
                : RunCompletionFinalizer.InvalidLearningValidity,
            run_completion = new
            {
                human_meaning =
                    "итог прогона определён наблюдением назначенных стадий и полным расходом, " +
                    "а не строковой константой и не кодом возврата последней команды",
                stages_and_cost_valid = runStageLedger.StagesAndCostValid,
                own_receipt_admitted = runCompletionAdmission.Admitted,
                own_receipt_rejection_reasons = runCompletionAdmission.RejectionReasons,
                receipt_file = "run-completion.receipt.json",
                human_verdict = runStageLedger.Human
            },
            learning_unit = "ExecutorUnit направления RU_EN: память ближайших примеров и карты исполнителя",
            hypothesis_status = examB.AdapterId.Contains("knn") && !examA.AdapterId.Contains("knn")
                ? "SUPPORTED_FOR_NAMED_METRIC — достижимость выученной памяти обычным русско-английским запросом"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            degeneracy_threshold = new
            {
                panel_rows = panel.Length,
                smallest_expressible_accuracy_step = 1.0 / panel.Length,
                exam_rows = 1,
                smallest_expressible_exam_step = 1.0,
                human_meaning =
                    "на панели из пяти строк различимый шаг точности равен одной пятой; " +
                    "улучшение меньше одной пятой на этой панели невыразимо и не заявляется"
            },
            budget = new
            {
                planned_lessons_in_set = PlannedLessonsInSet,
                actual_lessons_in_set = lessons.Length,
                planned_scientific_reads = PlannedScientificReads,
                actual_scientific_reads = _executeCalls,
                scientific_reads_breakdown = new
                {
                    cold = coldObs.Count,
                    arm_a = obsA.Count,
                    arm_b = obsB.Count,
                    arm_b_reload = obsReload.Count
                },
                actual_train_calls_scientific = _trainCalls,
                train_calls_note =
                    "в наборе три урока; обучение вызвано по три раза на каждое из двух плеч, " +
                    "потому что паспорт требует равной пустой стартовой памяти у обоих плеч",
                implementation_control_reads = _implementationControlExecuteCalls,
                implementation_control_train_calls = _implementationControlTrainCalls,
                implementation_control_note =
                    "контроль точности копии: та же копия с выключенным флагом; " +
                    "в научный бюджет не входит и считается отдельно",
                overrun_against_planned_scientific_reads = _executeCalls - PlannedScientificReads
            },
            reachability = new
            {
                human_meaning = "сколько строк панели вообще дошли до памяти ближайших примеров",
                arm_a_knn_reached = KnnReached(obsA),
                arm_b_knn_reached = KnnReached(obsB),
                cold_knn_reached = KnnReached(coldObs),
                arm_a_exam_path = examA.AdapterId,
                arm_b_exam_path = examB.AdapterId,
                arm_a_exam_branch = examA.ReachedBranch,
                arm_b_exam_branch = examB.ReachedBranch
            },
            semantic_accuracy = new
            {
                human_meaning = "доля строк, где слепой оценщик признал ответ правильным",
                arm_a = new { correct = CorrectCount("arm-a-product"), rows = RowCount("arm-a-product") },
                arm_b = new { correct = CorrectCount("arm-b-copy"), rows = RowCount("arm-b-copy") },
                arm_b_reload = new { correct = CorrectCount("arm-b-reload"), rows = RowCount("arm-b-reload") }
            },
            exam_row = new
            {
                source = examA.Source,
                gold = examA.Gold,
                arm_a_actual = examA.ActualText,
                arm_b_actual = examB.ActualText,
                arm_a_path = examA.AdapterId,
                arm_b_path = examB.AdapterId,
                arm_b_diagnostic_source_similarity = examB.DiagnosticBestSourceSimilarity,
                arm_b_diagnostic_shared_source_tokens = examB.DiagnosticSharedSourceTokens,
                human_meaning_of_outcome =
                    "путь и смысл оцениваются раздельно: достижение памяти не означает, что перевод полон"
            },
            unrelated_row = new
            {
                source = unrelatedA.Source,
                arm_a_actual = unrelatedA.ActualText,
                arm_b_actual = unrelatedB.ActualText,
                arm_a_path = unrelatedA.AdapterId,
                arm_b_path = unrelatedB.AdapterId,
                arm_a_false_hit = unrelatedA.AdapterId.Contains("knn"),
                arm_b_false_hit = unrelatedB.AdapterId.Contains("knn")
            },
            controls = new
            {
                cold_memory_silent = coldAnsweredFromMemory == 0,
                copy_faithful_all_rows = copyFaithful.All(x => x),
                knn_journal_matches_store_count = journalComplete,
                blindness_control_passed = leakCheck.Passed,
                evaluator_permutation_stable = permutationStable,
                evaluator_is_not_constant = distinctOutcomes > 1,
                reload_state_fingerprint_matches_live_b =
                    FingerprintOfCopyState(reloadUnit) == FingerprintOfCopyState(unitB)
            },
            resources = new
            {
                elapsed_ms = watch.ElapsedMilliseconds,
                process_cpu_ms = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds,
                allocated_bytes = GC.GetTotalAllocatedBytes(precise: false),
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                model_layers_total = "не применимо: обучаемая единица — память и карты, не нейронная сеть",
                model_layers_trainable = "не применимо",
                unit_levels_executed = "один ILogicalUnit-уровень исполнителя направления RU_EN"
            }
        };
        WriteJson("metrics.json", metrics);

        // The same two quantities formerly stood here as string constants, so the file
        // of the state confirmed the success regardless of the observations. Now it repeats
        // the decision of the accounting and carries the full sum of the expense over both columns.
        WriteJson("status.json", new
        {
            execution_status = runCompletionAccepted ? "COMPLETED" : "NOT_ACCEPTED",
            learning_validity = runCompletionAccepted
                ? runStageLedger.LearningValidity
                : RunCompletionFinalizer.InvalidLearningValidity,
            blindness_control_passed = leakCheck.Passed,
            scientific_reads = _executeCalls,
            full_cost_grand_total = runStageLedger.Cost.GrandTotal,
            full_cost_scientific_total = runStageLedger.Cost.ScientificTotal,
            full_cost_implementation_control_total = runStageLedger.Cost.ImplementationControlTotal,
            assigned_stage_count = runPassport.AssignedStages.Count,
            observed_stage_count = runStageObservations.Length,
            elapsed_ms = watch.ElapsedMilliseconds
        });

        Console.WriteLine("опыт 117 завершён: научных чтений " + _executeCalls +
                          ", обучений " + _trainCalls +
                          ", контроль слепоты " + (leakCheck.Passed ? "пройден" : "провален"));
    }

    // ── The observation ───────────────────────────────────────────────────────────────

    private static Observation Observe(
        string arm, ExecutorUnit unit, PanelRow row,
        TranslationSemanticTokenizer tokenizer, IReadOnlyList<KnnJournalEntry> journal)
    {
        var tokens = tokenizer.Tokenize(row.Source, "ru");
        var candidate = unit.Execute(tokens, "general");
        _executeCalls++;
        return Build(arm, row, candidate, journal);
    }

    private static Observation Observe(
        string arm, ExecutorUnitOrdinaryKnnCopy unit, PanelRow row,
        TranslationSemanticTokenizer tokenizer, IReadOnlyList<KnnJournalEntry> journal)
    {
        var tokens = tokenizer.Tokenize(row.Source, "ru");
        var candidate = unit.Execute(tokens, "general");
        _executeCalls++;
        return Build(arm, row, candidate, journal);
    }

    private static Observation ObserveCopy(
        string arm, ExecutorUnitOrdinaryKnnCopy unit, PanelRow row,
        TranslationSemanticTokenizer tokenizer, IReadOnlyList<KnnJournalEntry> journal)
        => Observe(arm, unit, row, tokenizer, journal);

    private static Observation Build(
        string arm, PanelRow row, TranslationCandidate candidate, IReadOnlyList<KnnJournalEntry> journal)
    {
        var (best, shared) = DiagnosticSourceSimilarity(row.Source, journal);
        return new Observation
        {
            Arm = arm,
            RowId = row.Id,
            Source = row.Source,
            Gold = row.Gold,
            RefusalIsLawful = row.RefusalIsLawful,
            ActualText = candidate.Text,
            AdapterId = candidate.AdapterId,
            Confidence = candidate.Confidence,
            ReachedBranch = HumanBranchName(candidate.AdapterId),
            SelectedLesson = journal
                .FirstOrDefault(j => string.Equals(j.Target, candidate.Text, StringComparison.OrdinalIgnoreCase))
                ?.Source ?? "нет",
            DiagnosticBestSourceSimilarity = best,
            DiagnosticSharedSourceTokens = shared
        };
    }

    // HumanBranchName translates the technical identifier of a path into the human name of a branch.
    private static string HumanBranchName(string adapterId)
    {
        if (adapterId.EndsWith("-exact-source", StringComparison.Ordinal))
            return "точная память по паре тема и источник";
        if (adapterId.EndsWith("-phrase-map", StringComparison.Ordinal))
            return "карта фраз";
        if (adapterId.EndsWith("-ordinary-source-knn", StringComparison.Ordinal))
            return "обычная ветвь поиска ближайших примеров";
        if (adapterId.EndsWith("-knn", StringComparison.Ordinal))
            return "ветвь поиска по известному смысловому понятию";
        if (adapterId.EndsWith("-rule-wordmap", StringComparison.Ordinal) ||
            adapterId.EndsWith("-wordmap", StringComparison.Ordinal))
            return "сборка по карте слов";
        if (adapterId.EndsWith("-fallback", StringComparison.Ordinal))
            return "запас: исходные слова без перевода";
        return "неизвестная ветвь: " + adapterId;
    }

    // The diagnostics of the experiment: the largest similarity of the source of a request to the sources of the saved lessons
    // computed by the code of the experiment by a formula read in the product (the share of the common meaningful words of
    // the number of the meaningful words of the request, with an intersection of fewer than two words the result is zero).
    // This is a diagnostics of the experiment and not a call of a product method: the product computation is closed.
    private static (double Best, int Shared) DiagnosticSourceSimilarity(
        string query, IReadOnlyList<KnnJournalEntry> journal)
    {
        var q = ContentTokens(query);
        var best = 0.0;
        var bestShared = 0;
        foreach (var source in journal.Select(j => j.Source).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var c = ContentTokens(source);
            var overlap = q.Intersect(c, StringComparer.OrdinalIgnoreCase).Count();
            var sim = overlap < 2 || q.Count == 0 ? 0.0 : overlap / (double)q.Count;
            if (sim > best) { best = sim; bestShared = overlap; }
        }
        return (best, bestShared);
    }

    private static HashSet<string> ContentTokens(string text)
        => ExecutorUnitOrdinaryKnnCopy.NormalizeMapKey(text)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // ── The training ─────────────────────────────────────────────────────────────────

    private static TranslationLearningExample BuildExample(Lesson lesson, TranslationSemanticTokenizer tokenizer)
    {
        var tokens = tokenizer.Tokenize(lesson.Source, "ru");
        var input = new ExecutorInput(lesson.Source, "ru", "general");
        // The maps of words and phrases are left empty, as assigned by the passport: word/phrase=null.
        var chosen = new ExecutorOutput(lesson.Target, 0.95, null, null);
        var rejected = new ExecutorOutput(
            lesson.Source,
            0.10,
            null,
            null);

        return new TranslationLearningExample(
            ExampleId: "p117-" + lesson.Id,
            UnitId: TranslationUnitIds.ExecutorRuEn,
            FlowId: "p117-ru-en-ordinary-knn",
            InputJson: JsonSerializer.Serialize(input, Compact),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, Compact),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, Compact),
            RejectedType: "[WRONG: исходный текст оставлен без перевода - перевода нет - читатель получает русский текст вместо английского]",
            SemanticSignature: tokens.Signature,
            SourceId: "p117-own-fixture",
            HeldOut: false,
            PairId: null,
            KeySchemaVersion: TranslationSemanticKey.SchemaVersion);
    }

    // ExpectedKnnWrites repeats the three addresses under which the product training puts a lesson
    // into the memory of nearest examples (the read lines 478-485 of the product file).
    // The completeness of this journal is compared with the number of records of the memory itself.
    private static IEnumerable<KnnJournalEntry> ExpectedKnnWrites(Lesson lesson, TranslationSemanticTokenizer tokenizer)
    {
        var tokens = tokenizer.Tokenize(lesson.Source, "ru");
        yield return new KnnJournalEntry
        {
            Signature = TranslationSemanticKey.Canonicalize(tokens.Signature),
            Source = lesson.Source,
            Target = lesson.Target,
            AddressKind = "канонический ключ урока"
        };
        yield return new KnnJournalEntry
        {
            Signature = tokens.PrefixSignature,
            Source = lesson.Source,
            Target = lesson.Target,
            AddressKind = "подпись-приставка"
        };
        yield return new KnnJournalEntry
        {
            Signature = tokens.StructureSignature,
            Source = lesson.Source,
            Target = lesson.Target,
            AddressKind = "структурная подпись"
        };
    }

    // ── The blind evaluator: the input and the control of blindness ──────────────────────────────────

    private static string CaseIdFor(Observation o)
        => "c" + Sha256OfText("p117|" + o.Arm + "|" + o.RowId).Substring(0, 12);

    private static List<BlindCase> BuildBlindCases(List<Observation> all)
        => all
            .Select(o => new BlindCase
            {
                CaseId = CaseIdFor(o),
                SourceText = o.Source,
                GoldText = o.Gold,
                ActualText = o.ActualText
            })
            // A deterministic shuffling by SHA-256 so that the order does not hint at the arm.
            .OrderBy(c => Sha256OfText("order|" + c.CaseId), StringComparer.Ordinal)
            .ToList();

    internal sealed class LeakCheck
    {
        public bool Passed { get; set; }
        public List<string> LeakedTerms { get; set; } = new();
        public List<string> CheckedTerms { get; set; } = new();
        public string HumanMeaning { get; set; } = string.Empty;
        public int InputLength { get; set; }
    }

    // CheckBlindness checks the serialized input of the evaluator for leaks before its launch.
    // The record must have neither the name of the arm, nor the name of the path, nor the confidence, nor the expected
    // outcome, nor computed properties from which all this is derived.
    private static LeakCheck CheckBlindness(string inputJson)
    {
        var forbidden = new[]
        {
            "arm-a-product", "arm-b-copy", "arm-b-reload", "arm-a-control-copy",
            "executor-ru_en", "exact-source", "phrase-map", "wordmap", "fallback",
            "ordinary-source-knn", "knn", "adapterId", "adapter",
            "confidence", "Confidence", "reachedBranch", "ReachedBranch",
            "selectedLesson", "SelectedLesson", "diagnostic", "Diagnostic",
            "expected", "Expected", "verdict", "Verdict",
            "semanticallyCorrect", "outcome", "arm", "Arm", "rowId", "RowId",
            "refusal", "Refusal", "lawful", "product", "copy", "reload", "control"
        };
        var leaked = forbidden.Where(t => inputJson.Contains(t, StringComparison.Ordinal)).ToList();
        return new LeakCheck
        {
            Passed = leaked.Count == 0,
            LeakedTerms = leaked,
            CheckedTerms = forbidden.ToList(),
            InputLength = inputJson.Length,
            HumanMeaning =
                "вход оценщика проверен до запуска: в нём не должно быть имени плеча, имени пути, " +
                "уверенности, ожидаемого исхода и вычисляемых свойств, из которых они выводятся"
        };
    }

    // ── Auxiliary parts ──────────────────────────────────────────────────────────

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    // WriteJson is the only way to write evidence in this program.
    // Any writing passes through it, so a file is born fit for publication from the first
    // time: without a byte order mark, line feeds by a single character, without trailing spaces.
    private static void WriteJson(string relativePath, object value)
        => WriteEvidenceText(relativePath, JsonSerializer.Serialize(value, Pretty));

    // WriteEvidenceText brings a text to a form fit for publication and writes it.
    // Why this is needed. The serializer with indents on Windows puts a carriage return
    // before a line feed, and the check of spaces counts it as a trailing space. Earlier three files were written
    // directly, bypassing this normalization, and exactly they did not pass the check. Now there is no
    // bypass path.
    private static void WriteEvidenceText(string relativePath, string text)
    {
        var path = Path.Combine(_resultsDir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, NormalizeEvidenceText(text), Utf8NoBom);
    }

    // NormalizeEvidenceText: line feeds by a single character, not a single trailing space,
    // exactly one line feed at the end of the file.
    private static string NormalizeEvidenceText(string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
            lines[i] = lines[i].TrimEnd(' ', '\t');
        return string.Join("\n", lines).TrimEnd('\n') + "\n";
    }

    private static string FingerprintOfCopyState(ExecutorUnitOrdinaryKnnCopy unit)
        => Sha256OfText(JsonSerializer.Serialize(unit.ExportCheckpoint(), Compact));

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Sha256OfFile(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full)) return "файл не найден: " + full;
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant();
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "27.TranslationDomain")))
            dir = dir.Parent;
        return dir?.FullName ?? AppContext.BaseDirectory;
    }

    private static string ProductExecutorPath(string root)
        => Path.Combine(root, "27.TranslationDomain", "TranslationTrainedUnits.cs");

    private static string ProductExactKeyPath(string root)
        => Path.Combine(root, "27.TranslationDomain", "TranslationExactSourceKey.cs");

    private static string RelativeTo(string root, string path)
        => Path.GetFullPath(path).StartsWith(Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)
            ? Path.GetFullPath(path).Substring(Path.GetFullPath(root).Length).TrimStart('\\', '/').Replace('\\', '/')
            : path;
}
