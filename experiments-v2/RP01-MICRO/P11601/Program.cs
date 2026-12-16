// Experiment one hundred and sixteen: "Artificial bigrams between files".
// The passport: docs/plans/replanning-possible-diffs/experimets/cards/
//          P116-e43-file-boundary.md, section P116-PRIMARY-01,
//          subcase P116.1, check profile D02 (the programming language C#).
//
// What is checked, in human words. A counting memory of transitions learns by
// the pairs "the current predicate → the next predicate". If before building the pairs
// the sequences of four different files are glued into one stream, at the seam between
// the files pairs will appear that are not in the code. Arm A glues and receives 15
// pairs, arm B builds the pairs inside every file and receives 12. The difference is exactly
// three transitions between files, the only factor.
//
// The training section. The trained unit is a counting memory of transitions (the class
// CountMemory). A lesson is recorded by the method Learn, the trained state is read
// by the ordinary reader Ask. There are zero steps over weights because the passport assigns
// a counting memory and not a neural model: "Native count/cache learner…
// BPE and the neural Student are not used".
//
// The budget of the passport: 27 original training pairs (15 in A plus 12 in B) and exactly
// 36 calls of the reader (4 cold ones plus 4 examination ones and 12 training
// controls for each arm). Both limits are checked by assertions.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P11601Experiment;

internal static class Program
{
    private const string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11601";
    private const string ResultDir = HostDir + "/results/attempt-0001";

    // The limits of the expense assigned by the passport.
    private const int BudgetUniqueTrainPairs = 27;
    private const int BudgetPredictCalls = 36;

    // The actual counter of the calls of the trained memory. Any exceeding
    // of the budget is a refusal of the experiment and not "an extra useful check".
    private static int _predictCalls;

    private static readonly List<string> Warnings = new();
    private static readonly List<string> MandatoryFailures = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string Json(object value) => JsonSerializer.Serialize(value, JsonOptions);

    // All text evidence is written ready for publication from the first
    // writing: the encoding without a byte order mark, a line feed by a single
    // character, without trailing spaces.
    private static void WriteEvidence(string relativePath, string text)
    {
        var path = Path.Combine(ResultDir, relativePath).Replace('\\', '/');
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n').Select(l => l.TrimEnd());
        var clean = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText(path, clean, new UTF8Encoding(false));
    }

    private static void WriteJson(string relativePath, object value)
        => WriteEvidence(relativePath, Json(value));

    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // An opaque key of the case. The name of the arm enters it, but it cannot be read from
    // the key: this is a fingerprint and not a signature. So the blind evaluator and the blind
    // checker receive a case without the name of the arm.
    private static string OpaqueKey(string armId, string stage, string rowId)
        => "k-" + Sha256OfText($"{armId}|{stage}|{rowId}")[..12];

    private static int Main()
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        string status = "FAILED";
        int exitCode = 1;
        string stage = "preflight";

        try
        {
            Directory.CreateDirectory(ResultDir);

            // An early protection from a repeated launch: the claim is created in the mode
            // "only if there is no file" BEFORE any call of the trained unit.
            stage = "claim";
            var claimPath = Path.Combine(ResultDir, "entry.claim");
            using (var claim = new FileStream(claimPath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(claim, new UTF8Encoding(false)))
            {
                writer.Write(
                    "P11601 attempt-0001 claim\n" +
                    $"pid={Environment.ProcessId}\n" +
                    $"started_utc={started:O}\n");
            }

            stage = "run";
            Run(started, watch);

            if (MandatoryFailures.Count == 0)
            {
                status = "COMPLETED";
                exitCode = 0;
            }
            else
            {
                status = "FAILED";
                exitCode = 2;
            }
        }
        catch (IOException io) when (io.Message.Contains("exist", StringComparison.OrdinalIgnoreCase))
        {
            // The claim already exists: this attempt is already paid for by another process.
            // It must not be repeated, and a success must not be declared.
            status = "CLAIM_TAKEN";
            exitCode = 3;
            MandatoryFailures.Add("заявка на попытку уже существует: " + io.Message);
            WriteEvidence("claim-conflict.log", io.ToString());
        }
        catch (Exception ex)
        {
            status = "FAILED";
            exitCode = 1;
            MandatoryFailures.Add("необработанная ошибка этапа " + stage + ": " + ex.Message);
            WriteEvidence("error.log", $"stage={stage}\n{ex}\n");
        }

        watch.Stop();
        var finished = DateTime.UtcNow;

        // The terminal receipt. The launcher must PARSE it and not
        // check its existence: the fields below are the subject of the parse.
        WriteJson("exit.json", new
        {
            schema = "P11601-exit-v1",
            terminal = true,
            status,
            exit_code = exitCode,
            stage_reached = stage,
            started_utc = started.ToString("O", CultureInfo.InvariantCulture),
            finished_utc = finished.ToString("O", CultureInfo.InvariantCulture),
            seconds = Math.Round(watch.Elapsed.TotalSeconds, 3),
            predict_calls = _predictCalls,
            predict_budget = BudgetPredictCalls,
            unique_train_pairs_budget = BudgetUniqueTrainPairs,
            weight_steps = 0,
            mandatory_failures = MandatoryFailures,
            warnings = Warnings
        });

        WriteJson("status.json", new
        {
            schema = "P11601-status-v1",
            status,
            exit_code = exitCode,
            mandatory_failures_count = MandatoryFailures.Count,
            warnings_count = Warnings.Count
        });

        Console.WriteLine($"P11601 status={status} exit={exitCode} predicts={_predictCalls} " +
                          $"failures={MandatoryFailures.Count} seconds={watch.Elapsed.TotalSeconds:F2}");
        foreach (var failure in MandatoryFailures)
        {
            Console.WriteLine("ОБЯЗАТЕЛЬНЫЙ КОНТРОЛЬ НЕ ПРОЙДЕН: " + failure);
        }

        return exitCode;
    }

    // One row of the exam or of a training control.
    private sealed record PanelRow(string RowId, string Kind, string ProjectId, int QueryToken, int GoldNext);

    // The full result of one arm.
    private sealed record ArmReadout(
        string ArmId,
        string ArmHumanName,
        int UniquePairs,
        int CrossFilePairs,
        int ReplayPresentations,
        int TotalPresentations,
        int MemoryUpdates,
        int DistinctTransitions,
        long TotalCount,
        string FingerprintBeforeTrain,
        string FingerprintAfterUniqueOnly,
        string FingerprintAfterReplay,
        int StateBytes,
        double TrainMilliseconds,
        long TrainAllocatedBytes,
        int ExamCorrect,
        int ExamTotal,
        int ControlCorrect,
        int ControlTotal,
        List<string> PerRow);

    private static void Run(DateTime started, Stopwatch watch)
    {
        // ── Stage 1. The origin of the sources ────────────────────────────────
        // We fix the fingerprints of what was really read and copied.
        var sourcePath = "C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs";
        var cardPath = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/" +
                       "experimets/cards/P116-e43-file-boundary.md";
        var fixturePath = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/" +
                          "experimets/35-P-fixture-packs.md";

        WriteJson("raw/source-identity.json", new
        {
            schema = "P11601-source-identity-v1",
            measured_original = new
            {
                path = sourcePath,
                sha256 = Sha256OfFile(sourcePath),
                copied_methods = new[]
                {
                    "ExtractPairs (строки 78-87) — склейка предикатов всех файлов и построение пар",
                    "BuildBigram (строки 89-99) — запись счётчиков переходов в память",
                    "Evaluate (строки 101-110) — чтение самого частого следующего предиката",
                    "ReplayRatio = 0.3f (строка 14) и Random(42) (строка 23) — доля и зерно повторного предъявления"
                },
                why_copy_not_reference =
                    "измеряемые методы объявлены закрытыми (private static); договор исполнения " +
                    "запрещает открывать продуктовый API, а фактор требует двух вариантов " +
                    "извлечения пар, которых ссылка на проект не даёт",
                product_assembly_called = false,
                logic_extractor_called = false,
                logic_extractor_reason =
                    "набор данных задаёт последовательности предикатов напрямую как локальный " +
                    "кодек набора и прямо предупреждает, что эти числа не равны продуктовым " +
                    "номерам перечисления; метки одинаковы в обоих плечах и в фактор не входят"
            },
            card = new { path = cardPath, sha256 = Sha256OfFile(cardPath) },
            fixture_pack = new { path = fixturePath, sha256 = Sha256OfFile(fixturePath) },
            copy_files = new[] { "src/E43PairExtractionCopy.cs", "src/BoundaryChecker.cs", "src/BlindAnswerEvaluator.cs" }
                .Select(p => new { path = p, sha256 = Sha256OfFile(Path.Combine(HostDir, p)) }).ToArray()
        });

        // ── Stage 2. The materialization of the assigned data set ───────────────
        // The data set, section "SEQ-CODE", lines 126-135:
        // f1/A:[0,1,0,1]; f2/A:[2,3,2,3]; f3/B:[0,3,0,3]; f4/B:[4,5,4,5].
        // The vocabulary: 0=NULL_CHECK, 1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT.
        // The order of the files is fixed: f1, f2, f3, f4.
        var files = new List<FixtureFile>
        {
            MakeFile("A", "f1", new[] { 0, 1, 0, 1 }),
            MakeFile("A", "f2", new[] { 2, 3, 2, 3 }),
            MakeFile("B", "f3", new[] { 0, 3, 0, 3 }),
            MakeFile("B", "f4", new[] { 4, 5, 4, 5 })
        };

        var vocabulary = new Dictionary<int, string>
        {
            [0] = "NULL_CHECK (проверка на пустую ссылку)",
            [1] = "RETURN (выход из метода)",
            [2] = "LOAD (чтение данных)",
            [3] = "SAVE (запись данных)",
            [4] = "CALL (вызов)",
            [5] = "AWAIT (ожидание)"
        };

        WriteJson("raw/data.json", new
        {
            schema = "P11601-data-v1",
            vocabulary_is_local_codec_not_product_enum = true,
            vocabulary,
            fixed_file_order = new[] { "f1", "f2", "f3", "f4" },
            files = files.Select(f => new
            {
                project = f.ProjectId,
                file = f.FileId,
                tokens = f.Tokens,
                content_sha256 = f.ContentSha256,
                file_local_pairs = f.Tokens.Length - 1
            }).ToArray(),
            exam_source_disjoint_files = new[]
            {
                "t1/A:[0,1]", "t2/A:[2,3]", "t3/B:[0,3]", "t4/B:[4,5]"
            },
            exam_gold_queries = new[] { "(A,0)→1", "(A,2)→3", "(B,0)→3", "(B,4)→5" },
            conditioning_note =
                "обучаемая единица — счётная память по ОДНОМУ текущему предикату, без условия " +
                "на проект; поэтому предикат 0 имеет два законных учебных ответа (1 в проекте A " +
                "и 3 в проекте B) и оба экзаменационных вопроса по предикату 0 одновременно " +
                "выполнены быть не могут — это намеренный конфликт набора данных"
        });

        // ── Stage 3. The panel of the exam and of the training controls ─────────────────────
        // The panel is one and the same for both arms: the equality of the sets of the names of the rows,
        // of their kind and of the reference is checked by the assertion below.
        var examPanel = new List<PanelRow>
        {
            new("exam-1", "exam", "A", 0, 1),
            new("exam-2", "exam", "A", 2, 3),
            new("exam-3", "exam", "B", 0, 3),
            new("exam-4", "exam", "B", 4, 5)
        };

        // The legitimate training controls are the 12 transitions of the set inside files.
        // They are received by an extraction inside files and not written out by hand.
        var lawfulPairs = E43PairExtractionCopy.ExtractPairsFileLocal(files);
        var controlPanel = lawfulPairs
            .Select((row, index) => new PanelRow(
                $"control-{index + 1:D2}", "train_control",
                row.CurrentProjectId, row.CurrentToken, row.NextToken))
            .ToList();

        if (controlPanel.Count != 12)
        {
            MandatoryFailures.Add(
                $"законных учебных контролей должно быть 12, получено {controlPanel.Count}");
        }

        // The ceiling of the panel without a condition on the project: for every question
        // only one of the conflicting references can be guessed.
        int controlCeiling = controlPanel
            .GroupBy(r => r.QueryToken)
            .Sum(g => g.GroupBy(r => r.GoldNext).Max(x => x.Count()));
        int examCeiling = examPanel
            .GroupBy(r => r.QueryToken)
            .Sum(g => g.GroupBy(r => r.GoldNext).Max(x => x.Count()));

        WriteJson("raw/panel.json", new
        {
            schema = "P11601-panel-v1",
            exam = examPanel,
            train_controls = controlPanel,
            panel_is_identical_for_both_arms = true,
            exam_ceiling_without_project_conditioning = examCeiling,
            train_control_ceiling_without_project_conditioning = controlCeiling,
            ceiling_explanation =
                "по предикату 0 панель требует и ответа 1, и ответа 3; счётная память без " +
                "условия на проект может вернуть только одно значение, поэтому часть строк " +
                "недостижима для ЛЮБОГО плеча — это ограничение набора данных, не плеча"
        });

        // ── Stage 4. The cold state and the cold calls ─────────────────
        // An empty memory before training. This is an observation of the infrastructure
        // "there is no trained instance" and not a prediction of a model.
        var coldMemory = new CountMemory();
        var coldFingerprint = Fingerprint(coldMemory);
        var coldAnswers = new List<BlindAnswerRecord>();
        var coldRubric = new List<RubricRow>();
        var coldHuman = new List<string>();

        foreach (var row in examPanel)
        {
            var key = OpaqueKey("cold", "exam", row.RowId);
            var answer = AskWithBudget(coldMemory, row.QueryToken);
            coldAnswers.Add(new BlindAnswerRecord(key, row.QueryToken, answer.PredictedNext, answer.Hit));
            coldRubric.Add(new RubricRow(key, row.GoldNext));
            coldHuman.Add(
                $"{row.RowId}: проект {row.ProjectId}, вопрос {row.QueryToken} " +
                $"({vocabulary[row.QueryToken]}), эталон {row.GoldNext}, " +
                $"ответ пустой памяти {(answer.Hit ? answer.PredictedNext.ToString() : "нет ответа")}, " +
                $"маршрут {answer.Route}");
        }

        var coldScore = BlindAnswerEvaluator.Score(coldAnswers, coldRubric);

        WriteJson("raw/cold.json", new
        {
            schema = "P11601-cold-v1",
            trained_instance_present = false,
            observation = "NO_TRAINED_UNIT: память пуста, обученных переходов ноль",
            fingerprint = coldFingerprint,
            distinct_transitions = coldMemory.DistinctTransitions,
            memory_updates = coldMemory.MemoryUpdates,
            exam_correct = coldScore.Correct,
            exam_total = coldScore.Total,
            no_answer = coldScore.NoAnswer,
            human = coldHuman,
            blind_per_case = coldScore.PerCase
        });

        WriteJson("before.json", new
        {
            schema = "P11601-before-v1",
            stage = "cold_before_any_training",
            fingerprint = coldFingerprint,
            exam_correct_of_total = $"{coldScore.Correct}/{coldScore.Total}",
            memory_updates = 0,
            weight_steps = 0,
            note = "это состояние до обучения обоих плеч; оно общее и одинаковое"
        });

        if (coldScore.Correct != 0 || coldScore.NoAnswer != examPanel.Count)
        {
            MandatoryFailures.Add(
                "пустая память обязана не дать ни одного ответа; получено " +
                $"верных {coldScore.Correct}, без ответа {coldScore.NoAnswer}");
        }

        // ── Stage 5. Two arms ───────────────────────────────────────────────
        var armConcat = RunArm(
            "arm-concat",
            "склеивает четыре последовательности в один поток и только потом строит пары",
            E43PairExtractionCopy.ExtractPairsConcatenated(files),
            examPanel, controlPanel, vocabulary);

        var armFileLocal = RunArm(
            "arm-filelocal",
            "строит пары внутри каждого файла и поток между файлами не склеивает",
            lawfulPairs,
            examPanel, controlPanel, vocabulary);

        // The budget of training pairs: 15 in the gluing arm plus 12 in the arm inside files.
        int uniqueTotal = armConcat.UniquePairs + armFileLocal.UniquePairs;
        if (uniqueTotal != BudgetUniqueTrainPairs)
        {
            MandatoryFailures.Add(
                $"исходных учебных пар должно быть {BudgetUniqueTrainPairs}, получено {uniqueTotal}");
        }

        if (armConcat.UniquePairs != 15 || armFileLocal.UniquePairs != 12)
        {
            MandatoryFailures.Add(
                $"назначенные числа пар не совпали: склеивающее плечо {armConcat.UniquePairs} " +
                $"(ожидалось 15), внутрифайловое {armFileLocal.UniquePairs} (ожидалось 12)");
        }

        if (armConcat.CrossFilePairs != 3)
        {
            MandatoryFailures.Add(
                $"склеивающее плечо обязано дать ровно 3 межфайловых перехода, " +
                $"получено {armConcat.CrossFilePairs}");
        }

        if (armFileLocal.CrossFilePairs != 0)
        {
            MandatoryFailures.Add(
                $"внутрифайловое плечо обязано не дать ни одного межфайлового перехода, " +
                $"получено {armFileLocal.CrossFilePairs}");
        }

        if (armConcat.MemoryUpdates == 0 || armFileLocal.MemoryUpdates == 0)
        {
            MandatoryFailures.Add("обученное состояние не изменилось: опыт недействителен");
        }

        if (armConcat.FingerprintBeforeTrain == armConcat.FingerprintAfterReplay ||
            armFileLocal.FingerprintBeforeTrain == armFileLocal.FingerprintAfterReplay)
        {
            MandatoryFailures.Add("отпечаток обученного состояния до и после обучения совпал");
        }

        WriteJson("arms.json", new
        {
            schema = "P11601-arms-v1",
            factor = "место построения пар: склеенный поток против внутрифайлового",
            arms = new object[] { armConcat, armFileLocal },
            unique_train_pairs_total = uniqueTotal,
            unique_train_pairs_budget = BudgetUniqueTrainPairs,
            replay_presentations_total = armConcat.ReplayPresentations + armFileLocal.ReplayPresentations,
            replay_presentations_are_counted_separately_from_unique_pairs = true,
            weight_steps = 0,
            weight_steps_reason =
                "паспорт назначает счётную память переходов; нейронных параметров у неё нет, " +
                "поэтому назначенным обучением является запись уроков в память единицы"
        });

        // ── Stage 6. The origin of the pairs and the blind checker ──────────────────
        var boundary = RunBoundaryControls(files, armConcat, armFileLocal);

        // ── Stage 7. The control of a permutation of the files (without new training) ──────
        var permutation = RunPermutationControl(files);

        // ── Stage 8. The edge controls (without new training) ──────────────────
        var edges = RunEdgeControls(files);

        // ── Stage 9. The measurements ───────────────────────────────────────────────
        var process = Process.GetCurrentProcess();
        process.Refresh();

        WriteJson("after.json", new
        {
            schema = "P11601-after-v1",
            arm_concat = new
            {
                fingerprint = armConcat.FingerprintAfterReplay,
                exam = $"{armConcat.ExamCorrect}/{armConcat.ExamTotal}",
                train_controls = $"{armConcat.ControlCorrect}/{armConcat.ControlTotal}",
                distinct_transitions = armConcat.DistinctTransitions,
                state_bytes = armConcat.StateBytes
            },
            arm_filelocal = new
            {
                fingerprint = armFileLocal.FingerprintAfterReplay,
                exam = $"{armFileLocal.ExamCorrect}/{armFileLocal.ExamTotal}",
                train_controls = $"{armFileLocal.ControlCorrect}/{armFileLocal.ControlTotal}",
                distinct_transitions = armFileLocal.DistinctTransitions,
                state_bytes = armFileLocal.StateBytes
            }
        });

        WriteJson("metrics.json", new
        {
            schema = "P11601-metrics-v1",
            experiment = "P116-PRIMARY-01, подслучай P116.1, профиль D02",
            domain = "язык программирования C#: распознавание структуры и ролей",
            mechanism = "счётная память переходов предикатов (E43 ExtractPairs/BuildBigram/Evaluate)",
            learning_speed = new
            {
                arm_concat_train_ms = Math.Round(armConcat.TrainMilliseconds, 4),
                arm_filelocal_train_ms = Math.Round(armFileLocal.TrainMilliseconds, 4),
                arm_concat_updates = armConcat.MemoryUpdates,
                arm_filelocal_updates = armFileLocal.MemoryUpdates,
                arm_concat_ms_per_update = armConcat.MemoryUpdates == 0
                    ? (double?)null : Math.Round(armConcat.TrainMilliseconds / armConcat.MemoryUpdates, 6),
                arm_filelocal_ms_per_update = armFileLocal.MemoryUpdates == 0
                    ? (double?)null : Math.Round(armFileLocal.TrainMilliseconds / armFileLocal.MemoryUpdates, 6),
                weight_steps = 0,
                weight_steps_reason = "счётная память, нейронных параметров нет",
                measurement_resolution_note =
                    "обучение занимает доли миллисекунды; это измерение на пределе разрешения " +
                    "таймера, и причина разницы времени не установлена — отдельного контроля " +
                    "на разогрев и компиляцию на лету не проводилось"
            },
            accuracy = new
            {
                cold_exam = $"{coldScore.Correct}/{coldScore.Total}",
                arm_concat_exam = $"{armConcat.ExamCorrect}/{armConcat.ExamTotal}",
                arm_filelocal_exam = $"{armFileLocal.ExamCorrect}/{armFileLocal.ExamTotal}",
                arm_concat_train_controls = $"{armConcat.ControlCorrect}/{armConcat.ControlTotal}",
                arm_filelocal_train_controls = $"{armFileLocal.ControlCorrect}/{armFileLocal.ControlTotal}",
                exam_ceiling = examCeiling,
                train_control_ceiling = controlCeiling
            },
            memory = new
            {
                process_peak_working_set_mib = Math.Round(process.PeakWorkingSet64 / 1048576.0, 2),
                process_working_set_mib = Math.Round(process.WorkingSet64 / 1048576.0, 2),
                total_allocated_bytes = GC.GetTotalAllocatedBytes(precise: true),
                arm_concat_train_allocated_bytes = armConcat.TrainAllocatedBytes,
                arm_filelocal_train_allocated_bytes = armFileLocal.TrainAllocatedBytes,
                arm_concat_state_bytes = armConcat.StateBytes,
                arm_filelocal_state_bytes = armFileLocal.StateBytes,
                vram_mib = "неприменимо: графический ускоритель опытом не используется",
                total_parameters = "неприменимо: счётная память, обучаемых параметров модели нет",
                trainable_parameters = "неприменимо по той же причине",
                process_group_note =
                    "измерен один процесс хозяина опыта; сборка выполнялась отдельным процессом " +
                    "и в эти числа не входит"
            },
            layers_and_levels = new
            {
                model_layers_total = "неприменимо: механизм не нейронный",
                model_layers_trainable = "неприменимо по той же причине",
                unit_flow_levels = "неприменимо: скопированный механизм — обычный статический " +
                                   "класс, а не единица уровня ILogicalUnit или ILogicalFlow",
                unit_flow_levels_before_after = "до = после (архитектура не менялась)",
                executed_depth = 1
            },
            budget = new
            {
                predict_calls_actual = _predictCalls,
                predict_calls_assigned = BudgetPredictCalls,
                predict_overrun = Math.Max(0, _predictCalls - BudgetPredictCalls),
                unique_train_pairs_actual = uniqueTotal,
                unique_train_pairs_assigned = BudgetUniqueTrainPairs,
                replay_presentations_actual = armConcat.ReplayPresentations + armFileLocal.ReplayPresentations,
                replay_presentations_assigned = "паспортом не ограничены числом; считаются отдельно",
                total_presentations_written_to_memory =
                    armConcat.TotalPresentations + armFileLocal.TotalPresentations,
                controls_with_zero_training = new[]
                {
                    "проверка происхождения пар", "перестановка файлов",
                    "порча копии журнала пар", "краевые случаи пустого и одиночного файла"
                },
                elapsed_seconds = Math.Round(watch.Elapsed.TotalSeconds, 3)
            },
            boundary_controls = boundary,
            permutation_control = permutation,
            edge_controls = edges,
            mandatory_failures = MandatoryFailures,
            warnings = Warnings
        });

        // ── Stage 10. The report ─────────────────────────────────────────────────
        WriteEvidence("report.md", BuildReport(
            started, watch, files, vocabulary, coldScore, coldHuman,
            armConcat, armFileLocal, boundary, permutation, edges,
            examCeiling, controlCeiling, uniqueTotal, process));
    }

    private static FixtureFile MakeFile(string projectId, string fileId, int[] tokens)
        => new(projectId, fileId, tokens, BoundaryChecker.Sha256OfTokens(tokens));

    // The only point of calling the trained memory. The budget is counted
    // through it: not a single answer can be received bypassing the counter.
    private static ConsumerAnswer AskWithBudget(CountMemory memory, int currentToken)
    {
        _predictCalls++;
        if (_predictCalls > BudgetPredictCalls)
        {
            MandatoryFailures.Add(
                $"превышен бюджет обращений к памяти: {_predictCalls} при пределе {BudgetPredictCalls}");
        }
        return E43PairExtractionCopy.Ask(memory, currentToken);
    }

    // The fingerprint of the trained state: the canonical order of the keys, then SHA-256.
    private static string Fingerprint(CountMemory memory)
        => Sha256OfText(SerializeState(memory));

    // A native serialization of the counters and the keys: a canonical text by which
    // the state can be read by eye and the fingerprint compared.
    private static string SerializeState(CountMemory memory)
    {
        var builder = new StringBuilder();
        foreach (var current in memory.Counts.Keys.OrderBy(k => k))
        {
            var inner = memory.Counts[current];
            var parts = inner.Keys.OrderBy(k => k).Select(k => $"{k}:{inner[k]}");
            builder.Append(current).Append('{').Append(string.Join(',', parts)).Append("}\n");
        }
        return builder.ToString();
    }

    private static ArmReadout RunArm(
        string armId,
        string armHumanName,
        List<PairRow> uniquePairs,
        List<PanelRow> examPanel,
        List<PanelRow> controlPanel,
        Dictionary<int, string> vocabulary)
    {
        // The repeated presentation: the share and the seed are the same in both arms.
        var (presented, replay) = E43PairExtractionCopy.MixWithReplay(uniquePairs);

        // The fingerprint before training is the empty memory of this arm.
        var beforeMemory = new CountMemory();
        var fingerprintBefore = Fingerprint(beforeMemory);

        // The fingerprint of the state only by unique pairs: needed for the requirement
        // of the passport "the multiplicity before and after the repeated presentation".
        var uniqueOnlyMemory = E43PairExtractionCopy.Train(uniquePairs);
        var fingerprintUniqueOnly = Fingerprint(uniqueOnlyMemory);

        // The actual training of the arm: all presentations, including the repeated ones.
        long allocBefore = GC.GetTotalAllocatedBytes(precise: true);
        var trainWatch = Stopwatch.StartNew();
        var memory = E43PairExtractionCopy.Train(presented);
        trainWatch.Stop();
        long allocAfter = GC.GetTotalAllocatedBytes(precise: true);

        var fingerprintAfter = Fingerprint(memory);
        var stateText = SerializeState(memory);

        // The calls of the trained memory: first the exam, then the training controls.
        var blindAnswers = new List<BlindAnswerRecord>();
        var rubric = new List<RubricRow>();
        var perRow = new List<string>();

        foreach (var row in examPanel.Concat(controlPanel))
        {
            var key = OpaqueKey(armId, row.Kind, row.RowId);
            var answer = AskWithBudget(memory, row.QueryToken);
            blindAnswers.Add(new BlindAnswerRecord(key, row.QueryToken, answer.PredictedNext, answer.Hit));
            rubric.Add(new RubricRow(key, row.GoldNext));
            perRow.Add(
                $"{row.RowId} ({row.Kind}): проект {row.ProjectId}, вопрос {row.QueryToken} " +
                $"({vocabulary[row.QueryToken]}), эталон {row.GoldNext}, ответ " +
                $"{(answer.Hit ? answer.PredictedNext.ToString() : "нет ответа")} " +
                $"(счётчик {answer.WinningCount}), " +
                $"{(answer.Hit && answer.PredictedNext == row.GoldNext ? "верно" : "неверно")}");
        }

        // The blind evaluation: separately over the exam and over the training controls.
        var examSlice = blindAnswers.Take(examPanel.Count).ToList();
        var examRubric = rubric.Take(examPanel.Count).ToList();
        var controlSlice = blindAnswers.Skip(examPanel.Count).ToList();
        var controlRubric = rubric.Skip(examPanel.Count).ToList();

        var examScore = BlindAnswerEvaluator.Score(examSlice, examRubric);
        var controlScore = BlindAnswerEvaluator.Score(controlSlice, controlRubric);

        // The check of blindness: the input record of the evaluator must have neither the name
        // of the arm, nor the name of the damage, nor the expected outcome.
        var blindPayload = Json(blindAnswers);
        AssertBlind("слепой оценщик ответов, плечо " + armId, blindPayload);

        WriteJson($"raw/{armId}-pairs.json", new
        {
            schema = "P11601-arm-pairs-v1",
            arm_human_name = armHumanName,
            unique_pairs_count = uniquePairs.Count,
            cross_file_count = uniquePairs.Count(p => !p.LooksFileLocal),
            unique_pairs = uniquePairs.Select(p => new
            {
                p.PairId,
                transition = $"{p.CurrentToken}→{p.NextToken}",
                from = $"{p.CurrentProjectId}/{p.CurrentFileId}#{p.CurrentPosition}",
                to = $"{p.NextProjectId}/{p.NextFileId}#{p.NextPosition}",
                file_local = p.LooksFileLocal
            }).ToArray(),
            cross_file_pairs = uniquePairs.Where(p => !p.LooksFileLocal).Select(p => new
            {
                p.PairId,
                transition = $"{p.CurrentToken}→{p.NextToken}",
                from = $"{p.CurrentFileId}#{p.CurrentPosition}",
                to = $"{p.NextFileId}#{p.NextPosition}"
            }).ToArray(),
            replay_presentations = replay.Count,
            replay_drawn_pair_ids = replay.Select(p => p.PairId).ToArray(),
            total_presentations = presented.Count,
            multiplicity_before_replay = uniqueOnlyMemory.Counts
                .OrderBy(kv => kv.Key)
                .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.OrderBy(x => x.Key)
                    .ToDictionary(x => x.Key.ToString(), x => x.Value)),
            multiplicity_after_replay = memory.Counts
                .OrderBy(kv => kv.Key)
                .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.OrderBy(x => x.Key)
                    .ToDictionary(x => x.Key.ToString(), x => x.Value)),
            insertion_order_for_tie_break = memory.InsertionOrder
                .OrderBy(kv => kv.Key)
                .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            tie_break_rule =
                "исходный код выбирает ПЕРВЫЙ максимум по порядку перечисления словаря, " +
                "то есть по порядку первой вставки ключа; порядок вставки записан выше"
        });

        WriteEvidence($"state/{armId}.state.txt", stateText);
        WriteJson($"raw/{armId}-answers.json", new
        {
            schema = "P11601-arm-answers-v1",
            human = perRow,
            exam = new { examScore.Correct, examScore.Total, examScore.NoAnswer, per_case = examScore.PerCase },
            train_controls = new { controlScore.Correct, controlScore.Total, controlScore.NoAnswer, per_case = controlScore.PerCase }
        });
        WriteEvidence($"raw/{armId}-blind-answer-input.json", blindPayload);

        return new ArmReadout(
            armId, armHumanName,
            uniquePairs.Count,
            uniquePairs.Count(p => !p.LooksFileLocal),
            replay.Count,
            presented.Count,
            memory.MemoryUpdates,
            memory.DistinctTransitions,
            memory.TotalCount,
            fingerprintBefore,
            fingerprintUniqueOnly,
            fingerprintAfter,
            Encoding.UTF8.GetByteCount(stateText),
            trainWatch.Elapsed.TotalMilliseconds,
            allocAfter - allocBefore,
            examScore.Correct, examScore.Total,
            controlScore.Correct, controlScore.Total,
            perRow);
    }

    // The forbidden hints in the input record of the blind check. It is checked
    // physically: a search over the serialized input.
    private static readonly string[] ForbiddenBlindLabels =
    {
        "arm-concat", "arm-filelocal", "плеч", "concat", "filelocal",
        "honest", "честн", "corrupt", "испорч", "mutation", "мутац",
        "expect", "ожида", "verdict", "вердикт", "gold", "эталон",
        "lawful", "unlawful"
    };

    private static void AssertBlind(string what, string payload)
    {
        var lower = payload.ToLowerInvariant();
        var found = ForbiddenBlindLabels.Where(label => lower.Contains(label)).ToList();
        if (found.Count > 0)
        {
            MandatoryFailures.Add(
                $"{what}: во входной записи найдены запрещённые подсказки: {string.Join(", ", found)}");
        }
    }

    // ── The controls of the origin of the pairs ──────────────────────────────────────────
    private static object RunBoundaryControls(
        List<FixtureFile> files, ArmReadout concat, ArmReadout fileLocal)
    {
        var streams = files
            .Select(f => new BlindStreamRecord(f.FileId, f.Tokens, f.ContentSha256))
            .ToList();

        var concatRows = E43PairExtractionCopy.ExtractPairsConcatenated(files);
        var lawfulRows = E43PairExtractionCopy.ExtractPairsFileLocal(files);

        var cases = new List<(string Name, string Human, BlindCheckInput Input, string Expected)>();

        // The positive control: an honest journal of the arm inside files must
        // be ACCEPTED. A checker that rejects everything is not an acceptance.
        cases.Add((
            "positive-filelocal",
            "честный журнал внутрифайлового плеча",
            new BlindCheckInput(OpaqueKey("case", "boundary", "positive-filelocal"),
                CloneRows(lawfulRows), streams, 12),
            "LAWFUL"));

        // A true detection: an honest journal of the gluing arm must be
        // REJECTED: it really has three transitions between files.
        cases.Add((
            "true-positive-concat",
            "честный журнал склеивающего плеча: в нём три настоящих межфайловых перехода",
            new BlindCheckInput(OpaqueKey("case", "boundary", "true-positive-concat"),
                CloneRows(concatRows), streams, 15),
            "UNLAWFUL"));

        // The first corruption: in A COPY of the journal of the arm inside files one legitimate
        // pair inside a file is replaced by the transition "the last token of f1 → the first
        // token of f2" with the total number 12 kept.
        var m1 = CloneRows(lawfulRows);
        int indexToReplace = m1.FindIndex(r => r.CurrentFileId == "f3" && r.CurrentPosition == 0);
        m1[indexToReplace] = new PairRow(
            m1[indexToReplace].PairId,
            files[0].Tokens[^1], files[1].Tokens[0],
            files[0].ProjectId, files[0].FileId, files[0].Tokens.Length - 1,
            files[1].ProjectId, files[1].FileId, 0);
        cases.Add((
            "corrupt-cross-file-injected",
            "копия журнала: одна законная пара заменена переходом между первым и вторым файлом, " +
            "общее число пар осталось 12",
            new BlindCheckInput(OpaqueKey("case", "boundary", "corrupt-cross-file-injected"),
                m1, streams, 12),
            "UNLAWFUL"));

        // The second corruption: the name of the file of one row is relabelled with the total
        // number of pairs kept.
        var m2 = CloneRows(lawfulRows);
        int indexToRelabel = m2.FindIndex(r => r.CurrentFileId == "f3" && r.CurrentPosition == 0);
        m2[indexToRelabel] = m2[indexToRelabel] with { CurrentFileId = "f1", NextFileId = "f1" };
        cases.Add((
            "corrupt-file-id-relabelled",
            "копия журнала: у одной строки переклеено имя файла, общее число пар не изменилось",
            new BlindCheckInput(OpaqueKey("case", "boundary", "corrupt-file-id-relabelled"),
                m2, streams, 12),
            "UNLAWFUL"));

        // The third corruption: the content of the fourth file is replaced, and the declared
        // fingerprint is left the old one.
        var mutatedStreams = streams
            .Select(s => s.FileId == "f4"
                ? new BlindStreamRecord("f4", new[] { 4, 5, 4, 4 }, s.DeclaredSha256)
                : s)
            .ToList();
        cases.Add((
            "corrupt-content-with-old-hash",
            "копия набора: содержимое четвёртого файла подменено, заявленный отпечаток оставлен старым",
            new BlindCheckInput(OpaqueKey("case", "boundary", "corrupt-content-with-old-hash"),
                CloneRows(lawfulRows), mutatedStreams, 12),
            "UNLAWFUL"));

        // The fourth corruption: the last token of the first file is moved to the beginning
        // of the second with the former total number of tokens and the former total number of pairs.
        var movedStreams = new List<BlindStreamRecord>
        {
            new("f1", new[] { 0, 1, 0 }, streams[0].DeclaredSha256),
            new("f2", new[] { 1, 2, 3, 2, 3 }, streams[1].DeclaredSha256),
            streams[2], streams[3]
        };
        cases.Add((
            "corrupt-token-moved-across-boundary",
            "копия набора: последний токен первого файла перенесён в начало второго; " +
            "общее число токенов 16 и общее число внутрифайловых пар 12 сохранены",
            new BlindCheckInput(OpaqueKey("case", "boundary", "corrupt-token-moved-across-boundary"),
                CloneRows(lawfulRows), movedStreams, 12),
            "UNLAWFUL"));

        var results = new List<object>();
        foreach (var (name, human, input, expected) in cases)
        {
            // The blindness of the input is checked physically before the call.
            var payload = Json(input);
            AssertBlind("слепой проверяющий происхождения, случай " + name, payload);
            WriteEvidence($"raw/blind-boundary-input-{name}.json", payload);

            var byProvenance = BoundaryChecker.CheckByProvenance(input);
            var byCountOnly = BoundaryChecker.CheckByCountOnly(input);
            var byValuesOnly = BoundaryChecker.CheckByValuesOnly(input);

            if (byProvenance.Verdict != expected)
            {
                MandatoryFailures.Add(
                    $"проверяющий происхождения: случай «{human}» дал {byProvenance.Verdict}, " +
                    $"а обязан был дать {expected}");
            }

            results.Add(new
            {
                case_name = name,
                human_description = human,
                expected_by_design = expected,
                provenance_checker = new
                {
                    byProvenance.Verdict,
                    byProvenance.CrossFileRows,
                    byProvenance.ValueMismatchRows,
                    byProvenance.HashMismatchFiles,
                    byProvenance.AdjacencyMismatchRows,
                    byProvenance.MultisetMismatchFiles,
                    byProvenance.Reasons
                },
                degenerate_count_only_checker = new { byCountOnly.Verdict, byCountOnly.Reasons },
                degenerate_values_only_checker = new { byValuesOnly.Verdict, byValuesOnly.Reasons },
                blind_input_file = $"raw/blind-boundary-input-{name}.json"
            });
        }

        // The threshold of degeneration: how many corruptions every degenerate
        // checker lets through. An improvement at this level must not be claimed.
        int countOnlyAcceptedCorruptions = cases
            .Where(c => c.Name.StartsWith("corrupt", StringComparison.Ordinal))
            .Count(c => BoundaryChecker.CheckByCountOnly(c.Input).Verdict == "LAWFUL");
        int valuesOnlyAcceptedCorruptions = cases
            .Where(c => c.Name.StartsWith("corrupt", StringComparison.Ordinal))
            .Count(c => BoundaryChecker.CheckByValuesOnly(c.Input).Verdict == "LAWFUL");
        bool valuesOnlyMissesConcat =
            BoundaryChecker.CheckByValuesOnly(cases
                .First(c => c.Name == "true-positive-concat").Input).Verdict == "LAWFUL";

        if (countOnlyAcceptedCorruptions == 0)
        {
            MandatoryFailures.Add(
                "порог вырождения не воспроизведён: проверяющий по одному общему числу пар " +
                "обязан был пропустить хотя бы одну порчу");
        }

        WriteJson("raw/boundary-controls.json", new
        {
            schema = "P11601-boundary-v1",
            cases = results,
            degeneracy_threshold = new
            {
                count_only_accepted_corruptions = countOnlyAcceptedCorruptions,
                values_only_accepted_corruptions = valuesOnlyAcceptedCorruptions,
                values_only_accepts_honest_concatenated_arm = valuesOnlyMissesConcat,
                human_explanation =
                    "первый уровень вырождения — проверка по одному общему числу пар: она " +
                    "принимает порчи, потому что число сохранено. Второй уровень — проверка " +
                    "только по значениям пар: на этом наборе переход 3→0 со шва между вторым " +
                    "и третьим файлом имеет то же ЗНАЧЕНИЕ, что законный переход внутри " +
                    "третьего файла, поэтому проверка по значениям его не видит. Улучшение " +
                    "приёмки на этих двух уровнях заявлять нельзя: оно получено только " +
                    "проверкой происхождения обоих концов."
            },
            arm_cross_file_counts = new
            {
                arm_concat = concat.CrossFilePairs,
                arm_filelocal = fileLocal.CrossFilePairs
            },
            training_in_this_control = 0,
            predict_calls_in_this_control = 0
        });

        return new
        {
            cases_total = results.Count,
            provenance_checker_correct = results.Count - MandatoryFailures.Count(f => f.Contains("проверяющий происхождения")),
            count_only_accepted_corruptions = countOnlyAcceptedCorruptions,
            values_only_accepted_corruptions = valuesOnlyAcceptedCorruptions,
            values_only_accepts_honest_concatenated_arm = valuesOnlyMissesConcat,
            detail_file = "raw/boundary-controls.json"
        };
    }

    private static List<PairRow> CloneRows(List<PairRow> rows) => rows.Select(r => r with { }).ToList();

    // ── The control of a permutation of the files ────────────────────────────────────────
    // Without new training: only the sets of pairs are compared.
    private static object RunPermutationControl(List<FixtureFile> files)
    {
        var permuted = new List<FixtureFile> { files[2], files[0], files[3], files[1] };

        var fileLocalBefore = Multiset(E43PairExtractionCopy.ExtractPairsFileLocal(files));
        var fileLocalAfter = Multiset(E43PairExtractionCopy.ExtractPairsFileLocal(permuted));
        var concatBefore = Multiset(E43PairExtractionCopy.ExtractPairsConcatenated(files));
        var concatAfter = Multiset(E43PairExtractionCopy.ExtractPairsConcatenated(permuted));

        bool fileLocalStable = SameMultiset(fileLocalBefore, fileLocalAfter);
        bool concatChanged = !SameMultiset(concatBefore, concatAfter);

        if (!fileLocalStable)
        {
            MandatoryFailures.Add(
                "перестановка файлов изменила набор пар внутрифайлового плеча, а он обязан был остаться прежним");
        }

        WriteJson("raw/permutation-control.json", new
        {
            schema = "P11601-permutation-v1",
            original_order = files.Select(f => f.FileId).ToArray(),
            permuted_order = permuted.Select(f => f.FileId).ToArray(),
            filelocal_multiset_unchanged = fileLocalStable,
            concatenated_multiset_changed = concatChanged,
            filelocal_before = fileLocalBefore,
            filelocal_after = fileLocalAfter,
            concatenated_before = concatBefore,
            concatenated_after = concatAfter,
            human_explanation =
                "внутрифайловое плечо не зависит от порядка файлов, потому что пары строятся " +
                "внутри файла. Склеивающее плечо зависит: при другом порядке файлов на швах " +
                "появляются другие искусственные переходы. Это чистая проверка производителя " +
                "пар: нового обучения и обращений к памяти здесь ноль.",
            training_in_this_control = 0,
            predict_calls_in_this_control = 0
        });

        return new
        {
            filelocal_multiset_unchanged = fileLocalStable,
            concatenated_multiset_changed = concatChanged,
            detail_file = "raw/permutation-control.json"
        };
    }

    private static Dictionary<string, int> Multiset(List<PairRow> rows)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var key = $"{row.CurrentToken}→{row.NextToken}";
            result[key] = result.GetValueOrDefault(key) + 1;
        }
        return result.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
    }

    private static bool SameMultiset(Dictionary<string, int> left, Dictionary<string, int> right)
        => left.Count == right.Count && left.All(kv => right.TryGetValue(kv.Key, out var v) && v == kv.Value);

    // ── The edge controls ────────────────────────────────────────────────────
    private static object RunEdgeControls(List<FixtureFile> files)
    {
        var singleFile = new List<FixtureFile> { files[0] };
        var emptyFile = new List<FixtureFile>
        {
            files[0], MakeFile("A", "f-empty", Array.Empty<int>()), files[1]
        };
        var singletonFile = new List<FixtureFile>
        {
            files[0], MakeFile("A", "f-one", new[] { 2 }), files[1]
        };

        var singleLocal = E43PairExtractionCopy.ExtractPairsFileLocal(singleFile);
        var emptyLocal = E43PairExtractionCopy.ExtractPairsFileLocal(emptyFile);
        var emptyConcat = E43PairExtractionCopy.ExtractPairsConcatenated(emptyFile);
        var singletonLocal = E43PairExtractionCopy.ExtractPairsFileLocal(singletonFile);
        var singletonConcat = E43PairExtractionCopy.ExtractPairsConcatenated(singletonFile);

        if (singleLocal.Count != 3)
        {
            MandatoryFailures.Add(
                $"контроль одного файла обязан дать 3 законных перехода, получено {singleLocal.Count}");
        }

        var emptyOwnPairs = emptyLocal.Count(r => r.CurrentFileId == "f-empty");
        var singletonOwnPairs = singletonLocal.Count(r => r.CurrentFileId == "f-one");
        var emptyMakesBridge = emptyConcat.Any(r => r.CurrentFileId == "f-empty" || r.NextFileId == "f-empty");
        var singletonMakesBridge = singletonConcat.Count(r => !r.LooksFileLocal);

        if (emptyOwnPairs != 0 || singletonOwnPairs != 0)
        {
            MandatoryFailures.Add(
                $"пустой и одиночный файл обязаны дать ноль своих пар, получено " +
                $"{emptyOwnPairs} и {singletonOwnPairs}");
        }

        WriteJson("raw/edge-controls.json", new
        {
            schema = "P11601-edge-v1",
            single_file_lawful_transitions = singleLocal.Count,
            empty_file_own_pairs = emptyOwnPairs,
            empty_file_creates_bridge_in_concatenated_arm = emptyMakesBridge,
            singleton_file_own_pairs = singletonOwnPairs,
            singleton_file_cross_file_pairs_in_concatenated_arm = singletonMakesBridge,
            human_explanation =
                "пустой файл не даёт ни одной своей пары. Во внутрифайловом плече он не " +
                "создаёт и перехода через себя. В склеивающем плече пустой файл просто " +
                "исчезает из потока, а одиночный становится мостом между соседями: он " +
                "добавляет искусственные переходы, не имея ни одного своего.",
            training_in_this_control = 0,
            predict_calls_in_this_control = 0
        });

        return new
        {
            single_file_lawful_transitions = singleLocal.Count,
            empty_file_own_pairs = emptyOwnPairs,
            singleton_file_own_pairs = singletonOwnPairs,
            singleton_file_cross_file_pairs_in_concatenated_arm = singletonMakesBridge,
            detail_file = "raw/edge-controls.json"
        };
    }

    private static string BuildReport(
        DateTime started, Stopwatch watch,
        List<FixtureFile> files, Dictionary<int, string> vocabulary,
        BlindScore coldScore, List<string> coldHuman,
        ArmReadout concat, ArmReadout fileLocal,
        object boundary, object permutation, object edges,
        int examCeiling, int controlCeiling, int uniqueTotal, Process process)
    {
        var builder = new StringBuilder();

        builder.AppendLine("# Опыт сто шестнадцать: склейка файлов создаёт переходы, которых в коде нет");
        builder.AppendLine();
        builder.AppendLine("Домен: язык программирования C# — распознавание структуры и ролей " +
                           "(профиль проверки D02). Исполнитель: модель текущей сессии по умолчанию.");
        builder.AppendLine("Проверяющий: не выполнялась отдельным работником; слепой оценщик ответов и " +
                           "слепой проверяющий происхождения пар выполнены внутри опыта как код.");
        builder.AppendLine();
        builder.AppendLine($"execution_status: {(MandatoryFailures.Count == 0 ? "COMPLETED" : "FAILED")}.");
        builder.AppendLine("learning_validity: VALID_FOR_NAMED_UNIT; единица — счётная память переходов " +
                           "предикатов (класс CountMemory, метод Learn пишет урок, метод Ask читает " +
                           $"обученное состояние). Сырое состояние до: пустая память, отпечаток " +
                           $"{concat.FingerprintBeforeTrain[..12]}…, обученных переходов 0, ответов на " +
                           $"экзамене {coldScore.Correct} из {coldScore.Total}. Сырое состояние после: " +
                           $"склеивающее плечо отпечаток {concat.FingerprintAfterReplay[..12]}…, " +
                           $"{concat.DistinctTransitions} различных переходов; внутрифайловое плечо " +
                           $"отпечаток {fileLocal.FingerprintAfterReplay[..12]}…, " +
                           $"{fileLocal.DistinctTransitions} различных переходов.");
        builder.AppendLine($"hypothesis_status: {HypothesisStatus(concat, fileLocal)}");
        builder.AppendLine();
        builder.AppendLine("Источники: паспорт карточки опыта сто шестнадцать, раздел действующего " +
                           "эксперимента; набор данных, раздел последовательностей кода; исходный " +
                           "механизм `35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`. Сырые " +
                           "доказательства — в каталоге `raw/`, обученные состояния — в `state/`, " +
                           "числа — в `metrics.json`.");
        builder.AppendLine();

        builder.AppendLine("## Что меняли");
        builder.AppendLine();
        builder.AppendLine("Один фактор: место построения пар.");
        builder.AppendLine();
        builder.AppendLine("- Плечо A (исходное поведение): предикаты всех четырёх файлов складываются в " +
                           "один общий список, и только потом строятся пары соседей. Исходник — " +
                           "`ExtractPairs`, строки 78-87: сначала `preds.AddRange` по всем файлам, " +
                           "затем `preds.Zip(preds.Skip(1))`.");
        builder.AppendLine("- Плечо B (проверяемое исправление, только в экспериментальной копии): пары " +
                           "строятся внутри каждого файла, поток между файлами не склеивается.");
        builder.AppendLine();
        builder.AppendLine("Урок записывается в счётную память переходов: метод `Learn` увеличивает " +
                           "счётчик пары «текущий предикат → следующий». Читает обученное состояние " +
                           "обычный читатель `Ask`: он возвращает самый частый следующий предикат. " +
                           "Шагов по весам ноль — паспорт назначает счётную память, а не нейронную " +
                           "модель, и своих параметров у неё нет.");
        builder.AppendLine();
        builder.AppendLine("Почему копия, а не вызов продукта: измеряемые методы закрыты " +
                           "(`private static`), договор исполнения запрещает открывать продуктовый " +
                           "API, а сам фактор требует двух вариантов извлечения пар. Продуктовая " +
                           "сборка не вызывалась; извлекатель предикатов из текста C# не вызывался, " +
                           "потому что набор данных задаёт последовательности напрямую как локальный " +
                           "кодек. Это контролируемый вход в реальную логику компонента, а не " +
                           "симуляция: состояние и ответы настоящие.");
        builder.AppendLine();

        builder.AppendLine("## На чём проверяли");
        builder.AppendLine();
        builder.AppendLine("Четыре учебных файла набора данных, порядок закреплён:");
        builder.AppendLine();
        builder.AppendLine("| Файл | Проект | Последовательность предикатов | Своих пар |");
        builder.AppendLine("|---|---|---|---:|");
        foreach (var file in files)
        {
            builder.AppendLine($"| {file.FileId} | {file.ProjectId} | " +
                               $"[{string.Join(", ", file.Tokens)}] | {file.Tokens.Length - 1} |");
        }
        builder.AppendLine();
        builder.AppendLine("Словарь предикатов — локальный кодек набора, он не равен продуктовым " +
                           "номерам перечисления: " +
                           string.Join("; ", vocabulary.Select(kv => $"{kv.Key} = {kv.Value}")) + ".");
        builder.AppendLine();
        builder.AppendLine("Начальное состояние обоих плеч одно: пустая память. Четыре холодных " +
                           "обращения к пустой памяти дали ноль ответов — это наблюдение " +
                           "«обученного экземпляра нет», а не ошибка обучения:");
        builder.AppendLine();
        foreach (var line in coldHuman)
        {
            builder.AppendLine("- " + line);
        }
        builder.AppendLine();
        builder.AppendLine($"Расход назначенный и фактический: исходных учебных пар назначено " +
                           $"{BudgetUniqueTrainPairs}, фактически {uniqueTotal} " +
                           $"({concat.UniquePairs} у склеивающего плеча плюс {fileLocal.UniquePairs} у " +
                           $"внутрифайлового). Обращений к обученной памяти назначено " +
                           $"{BudgetPredictCalls}, фактически {_predictCalls}. Перерасхода нет: " +
                           $"{(_predictCalls > BudgetPredictCalls ? "ПЕРЕРАСХОД " + (_predictCalls - BudgetPredictCalls) : "0")}.");
        builder.AppendLine();
        builder.AppendLine($"Повторные предъявления считаются ОТДЕЛЬНО от числа уникальных исходных " +
                           $"пар: склеивающее плечо {concat.ReplayPresentations}, внутрифайловое " +
                           $"{fileLocal.ReplayPresentations}; всего записей в память " +
                           $"{concat.TotalPresentations} и {fileLocal.TotalPresentations}. Доля " +
                           $"повторного предъявления и зерно одинаковы у обоих плеч, поэтому " +
                           $"повторное предъявление фактором не является.");
        builder.AppendLine();
        builder.AppendLine("Контроли происхождения, перестановки файлов и краевые случаи выполнены " +
                           "без нового обучения и без обращений к памяти: обучения в них ноль.");
        builder.AppendLine();

        builder.AppendLine("## Что получилось");
        builder.AppendLine();
        builder.AppendLine("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |");
        builder.AppendLine("|---|---:|---:|---:|---:|---|");
        builder.AppendLine($"| Экзамен, верных из 4 (отдельные файлы) | {coldScore.Correct} | " +
                           $"{concat.ExamCorrect} | {coldScore.Correct} | {fileLocal.ExamCorrect} | " +
                           $"потолок панели без условия на проект — {examCeiling} |");
        builder.AppendLine($"| Учебные контроли, верных из 12 | не измерено | {concat.ControlCorrect} | " +
                           $"не измерено | {fileLocal.ControlCorrect} | потолок — {controlCeiling} |");
        builder.AppendLine($"| Межфайловых переходов в учебном материале | 0 | {concat.CrossFilePairs} | " +
                           $"0 | {fileLocal.CrossFilePairs} | это и есть фактор: " +
                           $"{concat.CrossFilePairs - fileLocal.CrossFilePairs} искусственных переходов |");
        builder.AppendLine($"| Уникальных учебных пар | 0 | {concat.UniquePairs} | 0 | " +
                           $"{fileLocal.UniquePairs} | разница {concat.UniquePairs - fileLocal.UniquePairs} |");
        builder.AppendLine($"| Различных обученных переходов в памяти | 0 | {concat.DistinctTransitions} | " +
                           $"0 | {fileLocal.DistinctTransitions} | объём обученного состояния |");
        builder.AppendLine($"| Объём обученного состояния, байт | 0 | {concat.StateBytes} | 0 | " +
                           $"{fileLocal.StateBytes} | разница {concat.StateBytes - fileLocal.StateBytes} |");
        builder.AppendLine($"| Записей в память (включая повторные) | 0 | {concat.MemoryUpdates} | 0 | " +
                           $"{fileLocal.MemoryUpdates} | разница {concat.MemoryUpdates - fileLocal.MemoryUpdates} |");
        builder.AppendLine($"| Шагов по весам | 0 | 0 | 0 | 0 | счётная память, параметров модели нет |");
        builder.AppendLine();
        builder.AppendLine($"Стоимость реального перехода обучения: A = " +
                           $"{concat.TrainMilliseconds:F4} мс, B = {fileLocal.TrainMilliseconds:F4} мс, " +
                           $"B − A = {fileLocal.TrainMilliseconds - concat.TrainMilliseconds:F4} мс. " +
                           $"Это доли миллисекунды, то есть измерение на пределе разрешения таймера; " +
                           $"причина разницы не установлена, отдельного контроля на разогрев и " +
                           $"компиляцию на лету не проводилось.");
        builder.AppendLine();
        builder.AppendLine($"Выделено байт за обучение: A = {concat.TrainAllocatedBytes}, " +
                           $"B = {fileLocal.TrainAllocatedBytes}, " +
                           $"B − A = {fileLocal.TrainAllocatedBytes - concat.TrainAllocatedBytes}.");
        builder.AppendLine($"Память процесса: пик {process.PeakWorkingSet64 / 1048576.0:F2} МиБ, " +
                           $"текущая {process.WorkingSet64 / 1048576.0:F2} МиБ. Память " +
                           $"графического ускорителя: неприменимо, он не используется. Слоёв модели и " +
                           $"уровней единиц/потоков: неприменимо — механизм не нейронный, а " +
                           $"скопированная логика является обычным статическим классом; до = после.");
        builder.AppendLine();
        builder.AppendLine("Каждый фактический ответ и эталон — по строкам:");
        builder.AppendLine();
        builder.AppendLine("Склеивающее плечо:");
        foreach (var line in concat.PerRow)
        {
            builder.AppendLine("- " + line);
        }
        builder.AppendLine();
        builder.AppendLine("Внутрифайловое плечо:");
        foreach (var line in fileLocal.PerRow)
        {
            builder.AppendLine("- " + line);
        }
        builder.AppendLine();

        builder.AppendLine("## Проверка происхождения и порог вырождения");
        builder.AppendLine();
        builder.AppendLine("```json");
        builder.AppendLine(Json(boundary));
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("Контроль перестановки файлов:");
        builder.AppendLine();
        builder.AppendLine("```json");
        builder.AppendLine(Json(permutation));
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("Краевые случаи:");
        builder.AppendLine();
        builder.AppendLine("```json");
        builder.AppendLine(Json(edges));
        builder.AppendLine("```");
        builder.AppendLine();

        builder.AppendLine("## Выигрыши и ухудшения");
        builder.AppendLine();
        builder.AppendLine(GainsAndLosses(concat, fileLocal, examCeiling, controlCeiling));
        builder.AppendLine();

        builder.AppendLine("## Граница вывода и кандидат изменения");
        builder.AppendLine();
        builder.AppendLine("Что измерение доказывает: для этого конкретного счётного механизма и этого " +
                           "набора из четырёх файлов склейка последовательностей до построения пар " +
                           $"добавляет в учебный материал ровно {concat.CrossFilePairs} перехода, " +
                           "которых в коде нет, а построение пар внутри файла не добавляет ни одного; " +
                           "набор пар внутрифайлового плеча не зависит от порядка файлов, а набор " +
                           "склеивающего зависит; проверка по происхождению обоих концов отвергает " +
                           "все испорченные копии журнала, тогда как проверка по одному общему числу " +
                           "пар и проверка только по значениям пар их пропускают.");
        builder.AppendLine();
        builder.AppendLine("Чего измерение НЕ доказывает: роста точности на независимом экзамене " +
                           "(панель мала и содержит намеренный конфликт, потолок достигается обоими " +
                           "плечами); нейронного обучения — его здесь нет; переноса вывода на " +
                           "похожий по имени код другого владельца; защиты всех разборщиков проекта. " +
                           "Отдельного независимого проверяющего-работника не было: самопроверка так " +
                           "и называется, слепыми были только оценщик ответов и проверяющий " +
                           "происхождения внутри опыта.");
        builder.AppendLine();
        builder.AppendLine("Точный исходный метод: `35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`, " +
                           "`ExtractPairs`, строки 78-87. Предлагаемое изменение для решения Любы: " +
                           "строить пары внутри каждого файла, а не по склеенному списку, то есть " +
                           "перенести `Zip` внутрь цикла `foreach` по файлам и складывать результаты. " +
                           "Основной код этим опытом автоматически не меняется; перенос — отдельное " +
                           "решение Любы.");
        builder.AppendLine();
        if (MandatoryFailures.Count > 0)
        {
            builder.AppendLine("## Обязательные контроли, которые не прошли");
            builder.AppendLine();
            foreach (var failure in MandatoryFailures)
            {
                builder.AppendLine("- " + failure);
            }
            builder.AppendLine();
        }
        if (Warnings.Count > 0)
        {
            builder.AppendLine("## Предупреждения");
            builder.AppendLine();
            foreach (var warning in Warnings)
            {
                builder.AppendLine("- " + warning);
            }
            builder.AppendLine();
        }
        builder.AppendLine($"Начало по Гринвичу: {started:O}. Длительность: " +
                           $"{watch.Elapsed.TotalSeconds:F2} секунд.");

        return builder.ToString();
    }

    private static string HypothesisStatus(ArmReadout concat, ArmReadout fileLocal)
    {
        if (MandatoryFailures.Count > 0)
        {
            return "OPEN; обязательные контроли не прошли, вывод по гипотезе не делается";
        }

        if (concat.CrossFilePairs > 0 && fileLocal.CrossFilePairs == 0)
        {
            return $"SUPPORTED_FOR_NAMED_METRIC по показателю «число искусственных межфайловых " +
                   $"переходов в учебном материале»: {concat.CrossFilePairs} у склеивающего плеча " +
                   $"против {fileLocal.CrossFilePairs} у внутрифайлового. По показателям точности " +
                   $"на этой панели изменения нет, и это сказано отдельно.";
        }

        return "NOT_SUPPORTED_IN_VALID_COMPARISON";
    }

    private static string GainsAndLosses(
        ArmReadout concat, ArmReadout fileLocal, int examCeiling, int controlCeiling)
    {
        var builder = new StringBuilder();

        builder.AppendLine($"Выигрыш по чистоте учебного материала: внутрифайловое плечо не содержит " +
                           $"ни одного искусственного перехода, склеивающее содержит " +
                           $"{concat.CrossFilePairs}. Это успех по оси «достоверность учебного " +
                           $"материала» в домене языка программирования C#.");
        builder.AppendLine();
        builder.AppendLine($"Выигрыш по объёму обученного состояния: " +
                           $"{concat.StateBytes} байт против {fileLocal.StateBytes} байт, разница " +
                           $"{concat.StateBytes - fileLocal.StateBytes} байт; различных обученных " +
                           $"переходов {concat.DistinctTransitions} против " +
                           $"{fileLocal.DistinctTransitions}.");
        builder.AppendLine();
        builder.AppendLine($"Выигрыш по устойчивости: набор пар внутрифайлового плеча не меняется при " +
                           $"перестановке файлов, набор склеивающего — меняется. Значит у " +
                           $"склеивающего плеча результат обучения зависит от порядка чтения файлов, " +
                           $"который к коду отношения не имеет.");
        builder.AppendLine();
        builder.AppendLine($"Выигрыш по учебной дозе: внутрифайловое плечо обучается на " +
                           $"{fileLocal.UniquePairs} парах против {concat.UniquePairs} — на " +
                           $"{concat.UniquePairs - fileLocal.UniquePairs} меньше при " +
                           $"{(fileLocal.ControlCorrect >= concat.ControlCorrect ? "не худшем" : "худшем")} " +
                           $"результате на учебных контролях.");
        builder.AppendLine();

        if (concat.ExamCorrect == fileLocal.ExamCorrect && concat.ControlCorrect == fileLocal.ControlCorrect)
        {
            builder.AppendLine($"По точности разницы НЕТ: экзамен {concat.ExamCorrect} против " +
                               $"{fileLocal.ExamCorrect} из 4 при потолке {examCeiling}; учебные " +
                               $"контроли {concat.ControlCorrect} против {fileLocal.ControlCorrect} из " +
                               $"12 при потолке {controlCeiling}. Это честный нулевой результат по " +
                               $"оси точности, и он не отменяет выигрышей по осям выше. Нулевая " +
                               $"научная разница сохраняется как результат.");
        }
        else
        {
            builder.AppendLine($"По точности разница ЕСТЬ: экзамен {concat.ExamCorrect} против " +
                               $"{fileLocal.ExamCorrect} из 4; учебные контроли " +
                               $"{concat.ControlCorrect} против {fileLocal.ControlCorrect} из 12.");
        }

        builder.AppendLine();
        builder.AppendLine("Приобретения и потери по строкам, где плечи ответили по-разному:");
        var differences = new List<string>();
        for (int i = 0; i < Math.Min(concat.PerRow.Count, fileLocal.PerRow.Count); i++)
        {
            if (concat.PerRow[i] != fileLocal.PerRow[i])
            {
                differences.Add($"- склеивающее: {concat.PerRow[i]}");
                differences.Add($"- внутрифайловое: {fileLocal.PerRow[i]}");
            }
        }

        if (differences.Count == 0)
        {
            builder.AppendLine("- различий по строкам нет: оба плеча ответили одинаково на все " +
                               "шестнадцать вопросов каждое");
        }
        else
        {
            foreach (var line in differences)
            {
                builder.AppendLine(line);
            }
        }

        builder.AppendLine();
        builder.AppendLine("Ухудшений у внутрифайлового плеча на измеренных осях не обнаружено. " +
                           "Ожидание результатом не является; неизмеренное названо неизмеренным.");

        return builder.ToString();
    }
}
