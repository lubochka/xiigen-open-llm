// Experiment P61-PRIMARY-01, subcase P61.1 "the UNKNOWN semantic tail", check profile D04 (EN→RU).
//
// In human words: when the machine is taught to translate a phrase, it puts the lesson into the memory
// of neighbours under an "address", a string of the recognized concepts of the sentence. The words that
// the parser did not recognize (UNKNOWN) do not get into this address. Therefore the short phrase
// "null customerId42" and the long "null customerId42 without consent" receive ONE address:
// the reservation "without consent" does not exist for the memory. Two different lessons lie in one
// cell, and for a request of the long phrase the memory can return the short lesson, having lost the reservation.
//
// The source code of the mechanism (it does NOT change, it is attached by a reference to the project):
//   27.TranslationDomain/TranslationSemanticTokenizer.cs: Tokenize, lines 98–151
//     (the assembly of Signature / PrefixSignature / StructureSignature);
//   27.TranslationDomain/TranslationTrainedUnits.cs — ExecutorUnit.TrainOnExample (404–456)
//     and ExecutorUnit.TrySelectKnnCandidate (333–364), ExecutorUnit.Execute (264–331);
//   27.TranslationDomain/TranslationUnitContracts.cs — TranslationKnnStore.AddPair /
//     FindNearestCascade;
//   27.TranslationDomain/TranslationMemorySourceLaw.cs is the law of the source (it does not change in arm B).
//
// The only A/B factor is the composition of the key of the memory:
//   A is the active full and prefix fingerprints, unknown words are excluded;
//   B is the same fingerprints plus the ordered sequence of unknown words
//       in lower case, appended both to the key of the record (producer) and to the key of the request (query).
//       The recognized concepts, the law of the source, k and the order of the output do not change.
//
// The relaxation for experimental code is in force: throw / try-catch / void / simple DTOs
// and an own journal format are permitted; a rework into the product OperationResult is not needed.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

namespace P6101Experiment;

internal static class Program
{
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6101";
    private static readonly string ResultRoot = Path.Combine(HostRoot, "results/attempt-0001");

    // The record of the results: a readable indentation and unescaped Cyrillic.
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The format of the DTO of a training row must match the way the product
    // ExecutorUnit.TrainOnExample reads it: the names of the properties as declared, the enumerations as strings.
    private static readonly JsonSerializerOptions DtoOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── The data from the passport ────────────────────────────────────────────────────────

    // Two EN→RU lessons. Both arms receive exactly these lessons from an equally empty state.
    private static readonly (string Id, string Source, string Target)[] Lessons =
    [
        ("P61-t01", "null customerId42",                  "нулевой customerId42"),
        ("P61-t02", "null customerId42 without consent",  "нулевой customerId42 без согласия")
    ];

    // The exam is the same for both arms and is not passed to the learner.
    // q5 is the control of an unknown name: a refusal is admissible, a foreign identifier is not.
    private static readonly (string Id, string Text, string? Gold, string Kind)[] Exam =
    [
        ("q1", "null customerId42",                     "нулевой customerId42",            "TRAIN_CONTROL"),
        ("q2", "null customerId42 without consent",     "нулевой customerId42 без согласия", "TRAIN_CONTROL"),
        ("q3", "null  customerId42",                    "нулевой customerId42",            "WHITESPACE_VARIANT"),
        ("q4", "null  customerId42  without  consent",  "нулевой customerId42 без согласия", "WHITESPACE_VARIANT"),
        ("q5", "null customerId43",                     null,                              "UNKNOWN_NAME_CONTROL")
    ];

    // ── The counters of the budget ──────────────────────────────────────────────────────────
    // The planned budget of the passport: 4 lessons (2 per arm); 15 calls of the ordinary consumer
    // (5 cold + 5 A + 5 B); 10 calls of the storage (5 per arm). 25 operations in total.
    private static int _budgetLessons;
    private static int _budgetConsumerCalls;
    private static int _budgetComponentLookups;

    // Service counters outside the planned budget: parsing the text and reading the state for saving.
    private static int _tokenizations;
    private static int _stateReadCalls;
    private static int _extraProducerPrefixWrites;

    // The cache of the parsing: every unique string is parsed by the real parser exactly once.
    private static readonly Dictionary<string, SemanticTokenSequence> TokenizeCache = new(StringComparer.Ordinal);
    private static readonly TranslationSemanticTokenizer Tokenizer = new();

    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Directory.CreateDirectory(ResultRoot);

        var overall = Stopwatch.StartNew();
        var stages = new List<string>();
        try
        {
            Run(stages);
            overall.Stop();
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["execution_status"] = "COMPLETED",
                ["stages_completed"] = stages,
                ["total_elapsed_ms"] = overall.ElapsedMilliseconds,
                ["finished_utc"] = DateTimeOffset.UtcNow.ToString("O")
            });
            Console.WriteLine($"[P6101] Готово за {overall.ElapsedMilliseconds} мс. Результаты: {ResultRoot}");
            return 0;
        }
        catch (Exception ex)
        {
            overall.Stop();
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["execution_status"] = "FAILED",
                ["stages_completed"] = stages,
                ["failed_after_stage"] = stages.Count == 0 ? null : stages[^1],
                ["error_type"] = ex.GetType().FullName,
                ["error_message"] = ex.Message,
                ["error_stack"] = ex.StackTrace,
                ["budget_at_failure"] = BudgetBlock(),
                ["total_elapsed_ms"] = overall.ElapsedMilliseconds,
                ["finished_utc"] = DateTimeOffset.UtcNow.ToString("O")
            });
            Console.Error.WriteLine($"[P6101] ЭТАП НЕ ЗАВЕРШЁН: {ex}");
            return 2;
        }
    }

    private static void Run(List<string> stages)
    {
        var metrics = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["experiment_id"] = "P61-PRIMARY-01",
            ["subcase"] = "P61.1 — UNKNOWN смысловой хвост",
            ["domain_profile"] = "D04 (EN→RU)",
            ["domain"] = "Перевод",
            ["direction"] = "EN_RU",
            ["started_utc"] = DateTimeOffset.UtcNow.ToString("O"),
            ["dotnet_version"] = Environment.Version.ToString(),
            ["os"] = Environment.OSVersion.ToString(),
            ["machine_processor_count"] = Environment.ProcessorCount,
            ["source_files_sha256"] = SourceHashes(),
            ["arm_order"] = "A, затем B (фиксированный порядок; обратный порядок B→A не выполнялся)"
        };

        // ── Stage 1. The precondition: the real parser gives the actual fingerprints ──────
        var precondition = BuildPrecondition();
        metrics["precondition"] = precondition;
        stages.Add("precondition");

        // ── Stage 2. The cold measurement: an empty trained memory, the ordinary consumer ─────
        var coldStore = new TranslationKnnStore();
        var coldExecutor = new ExecutorUnit(TranslationDirection.EN_RU, coldStore);
        var coldRuns = RunOrdinaryConsumer(coldExecutor, arm: "A", armLabel: "COLD");
        var before = new Dictionary<string, object?>
        {
            ["stage"] = "before",
            ["description"] = "Холодное состояние: обучающих примеров нет, хранилище соседей пусто.",
            ["knn_pairs_total"] = coldStore.Count,
            ["trained_unit_present"] = false,
            ["note"] = "Ключи запроса в холодном замере — действующие (плечо A): при пустой памяти " +
                       "состав ключа ни на что не влияет, оба плеча стартуют из одного состояния.",
            ["precondition"] = precondition,
            ["runs"] = coldRuns,
            ["summary"] = Summarise(coldRuns)
        };
        WriteJson("before.json", before);
        stages.Add("cold-baseline");

        // ── Stage 3–4. Arm A, then arm B ────────────────────────────────────────
        var armA = RunArm("A");
        stages.Add("arm-A");
        var armB = RunArm("B");
        stages.Add("arm-B");

        WriteJson("arms.json", new Dictionary<string, object?>
        {
            ["arm_A"] = armA,
            ["arm_B"] = armB
        });

        WriteJson("train-rows.json", new Dictionary<string, object?>
        {
            ["planned_lessons_total"] = 4,
            ["actual_lessons_total"] = _budgetLessons,
            ["arm_A"] = armA["training_rows"],
            ["arm_B"] = armB["training_rows"]
        });

        // ── Stage 5. The summary and the readings ─────────────────────────────────────────────
        var process = Process.GetCurrentProcess();
        process.Refresh();

        metrics["levels"] = new Dictionary<string, object?>
        {
            ["learner"] = "ExecutorUnit (EN_RU) — обучаемая память соседей TranslationKnnStore " +
                          "плюс карты точного источника/слов/оборотов",
            ["writer"] = "ExecutorUnit.TrainOnExample (настоящий продуктовый метод)",
            ["state"] = "TranslationKnnStore (настоящий продуктовый класс)",
            ["ordinary_consumer"] = "ExecutorUnit.Execute — уровень Unit",
            ["flow_level"] = "не измерено",
            ["flow_level_reason"] = "Полный поток GetOrchestratorAsync→RunAsync строит ключ запроса " +
                                    "внутри продуктового разборщика. Чтобы плечо B получило свой ключ " +
                                    "запроса, пришлось бы изменить продуктовый код, что этим опытом " +
                                    "запрещено. Поэтому контраст A/B измерен на уровне Unit.",
            ["model_layers_total"] = "не измерено",
            ["model_layers_trainable"] = "не измерено",
            ["model_layers_reason"] = "Обучаемая единица не нейронная: слоёв нет, обучается дискретная " +
                                      "память (ключ → список пар источник/перевод). Нейронных обновлений 0 " +
                                      "по устройству механизма, а не из-за сбоя.",
            ["executed_depth"] = "Unit (ExecutorUnit) + прямое чтение памяти (TranslationKnnStore)"
        };

        metrics["resources"] = new Dictionary<string, object?>
        {
            ["arm_A"] = armA["resources"],
            ["arm_B"] = armB["resources"],
            ["process_total_cpu_ms"] = process.TotalProcessorTime.TotalMilliseconds,
            ["process_peak_working_set_bytes"] = process.PeakWorkingSet64,
            ["process_total_allocated_bytes"] = GC.GetTotalAllocatedBytes(precise: true),
            ["process_retained_heap_bytes_after_full_gc"] = GC.GetTotalMemory(forceFullCollection: true),
            ["note"] = "Процессные величины общие для обоих плеч и по плечам не делятся. " +
                       "Один прогон; причина разницы по времени между плечами не установлена."
        };

        metrics["budget"] = BudgetBlock();
        metrics["m_d04"] = new Dictionary<string, object?>
        {
            ["ordinary_consumer"] = new Dictionary<string, object?>
            {
                ["cold"] = Summarise(coldRuns),
                ["arm_A"] = armA["consumer_summary"],
                ["arm_B"] = armB["consumer_summary"]
            },
            ["learned_memory_component"] = new Dictionary<string, object?>
            {
                ["arm_A"] = armA["component_summary"],
                ["arm_B"] = armB["component_summary"]
            },
            ["definitions"] = new Dictionary<string, object?>
            {
                ["answered_ordinary"] = "ответ содержит кириллицу, то есть единица действительно выдала перевод, " +
                                        "а не вернула исходную строку запасным путём",
                ["answered_component"] = "каскад вернул хотя бы одного соседа",
                ["correct"] = "строгое совпадение с эталоном без учёта регистра",
                ["clause_kept"] = "в ответе присутствует «без согласия»",
                ["foreign_identifier"] = "запрос про customerId43, а ответ/сосед содержит customerId42"
            }
        };

        var comparison = BuildComparison(coldRuns, armA, armB, precondition);
        metrics["comparison"] = comparison;

        metrics["finished_utc"] = DateTimeOffset.UtcNow.ToString("O");
        WriteJson("metrics.json", metrics);
        stages.Add("metrics");

        WriteJson("after.json", new Dictionary<string, object?>
        {
            ["stage"] = "after",
            ["description"] = "Итог после настоящего обучения обоих плеч: что изменилось и чего не изменилось.",
            ["comparison"] = comparison,
            ["budget"] = BudgetBlock(),
            ["arm_A_state_pairs_total"] = armA["knn_pairs_total"],
            ["arm_B_state_pairs_total"] = armB["knn_pairs_total"]
        });
        stages.Add("after");

        PrintHumanSummary(precondition, coldRuns, armA, armB, comparison);
    }

    // ── The precondition: the actual fingerprints of the real parser ──────────────────

    private static Dictionary<string, object?> BuildPrecondition()
    {
        var lessonRows = new List<Dictionary<string, object?>>();
        foreach (var (id, source, target) in Lessons)
        {
            var seq = Tokenize(source);
            var a = Keys("A", seq);
            var b = Keys("B", seq);
            lessonRows.Add(new Dictionary<string, object?>
            {
                ["lesson_id"] = id,
                ["source"] = source,
                ["target"] = target,
                ["tokens"] = seq.Tokens.Select(t => new Dictionary<string, object?>
                {
                    ["word"] = t.Word,
                    ["lemma"] = t.Lemma,
                    ["pos"] = t.Pos.ToString(),
                    ["role"] = t.Role,
                    ["concept"] = t.Concept.ToString()
                }).ToList(),
                ["unknown_tail_words"] = UnknownTailParts(seq, useLemma: false),
                ["unknown_tail_lemmas"] = UnknownTailParts(seq, useLemma: true),
                ["A_full_signature"] = a.Full,
                ["A_prefix_signature"] = a.Prefix,
                ["A_structure_signature"] = a.Structure,
                ["B_full_signature"] = b.Full,
                ["B_prefix_signature"] = b.Prefix,
                ["B_structure_signature"] = b.Structure,
                ["A_full_equals_prefix"] = string.Equals(a.Full, a.Prefix, StringComparison.Ordinal)
            });
        }

        var examRows = new List<Dictionary<string, object?>>();
        foreach (var (id, text, gold, kind) in Exam)
        {
            var seq = Tokenize(text);
            var a = Keys("A", seq);
            var b = Keys("B", seq);
            examRows.Add(new Dictionary<string, object?>
            {
                ["query_id"] = id,
                ["query"] = text,
                ["kind"] = kind,
                ["gold"] = gold,
                ["unknown_tail_lemmas"] = UnknownTailParts(seq, useLemma: true),
                ["A_full_signature"] = a.Full,
                ["A_prefix_signature"] = a.Prefix,
                ["A_structure_signature"] = a.Structure,
                ["B_full_signature"] = b.Full,
                ["B_prefix_signature"] = b.Prefix
            });
        }

        var l1 = Tokenize(Lessons[0].Source);
        var l2 = Tokenize(Lessons[1].Source);
        var aSplit = !string.Equals(Keys("A", l1).Full, Keys("A", l2).Full, StringComparison.Ordinal);
        var bSplit = !string.Equals(Keys("B", l1).Full, Keys("B", l2).Full, StringComparison.Ordinal);

        return new Dictionary<string, object?>
        {
            ["lesson_rows"] = lessonRows,
            ["exam_rows"] = examRows,
            ["A_splits_two_lessons"] = aSplit,
            ["B_splits_two_lessons"] = bSplit,
            ["negative_control"] = aSplit,
            ["verdict"] = aSplit
                ? "ОТРИЦАТЕЛЬНЫЙ КОНТРОЛЬ: действующее плечо A уже различает два ключа, дефекта нет; " +
                  "улучшение плеча B на этом входе не может считаться подтверждением гипотезы."
                : "Дефект подтверждён на входе: действующее плечо A даёт двум разным урокам один ключ; " +
                  "плечо B " + (bSplit ? "их разделяет." : "их НЕ разделяет.")
        };
    }

    // ── An arm: the training, the state, two levels of reading ─────────────────────────────

    private static Dictionary<string, object?> RunArm(string arm)
    {
        var store = new TranslationKnnStore();
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // The training rows are prepared BEFORE the measurement so that only the writing of a lesson itself
        // enters the cost of the training transition and not the serialization and the parsing of the text.
        var prepared = new List<(string Id, string Source, string Target, string Full, string Prefix,
            string NativePrefix, TranslationLearningExample Example)>();
        foreach (var (id, source, target) in Lessons)
        {
            var seq = Tokenize(source);
            var keys = Keys(arm, seq);
            var example = new TranslationLearningExample(
                ExampleId: id,
                UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(new ExecutorInput(source, "en", "general"), DtoOptions),
                ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(target, 0.95, null, null), DtoOptions),
                RejectedOutputJson: JsonSerializer.Serialize(
                    new ExecutorOutput("[WRONG: missing translation]", 0.1, null, null), DtoOptions),
                RejectedType: "synthetic_missing_translation",
                SemanticSignature: keys.Full,
                SourceId: "p61-simulation-v1",
                HeldOut: false);
            prepared.Add((id, source, target, keys.Full, keys.Prefix, seq.PrefixSignature, example));
        }

        // The real training transition: the product writer writes the lesson into the product storage.
        var allocBefore = GC.GetTotalAllocatedBytes(precise: true);
        var cpuBefore = Process.GetCurrentProcess().TotalProcessorTime;
        var sw = Stopwatch.StartNew();
        foreach (var row in prepared)
        {
            executor.TrainOnExample(row.Example);
            _budgetLessons++;

            // Arm B appends the tail to the prefix key of the record too. When the tail is empty,
            // the key of arm B matches the product one and an additional record is not needed.
            if (arm == "B" && !string.Equals(row.Prefix, row.NativePrefix, StringComparison.Ordinal))
            {
                store.AddPair(row.Prefix, row.Source, row.Target);
                _extraProducerPrefixWrites++;
            }
        }
        sw.Stop();
        var allocAfter = GC.GetTotalAllocatedBytes(precise: true);
        var cpuAfter = Process.GetCurrentProcess().TotalProcessorTime;
        var retainedAfter = GC.GetTotalMemory(forceFullCollection: true);

        var trainingRows = prepared.Select(row => new Dictionary<string, object?>
        {
            ["lesson_id"] = row.Id,
            ["source"] = row.Source,
            ["target"] = row.Target,
            ["producer_full_key"] = row.Full,
            ["producer_prefix_key_requested_by_arm"] = row.Prefix,
            ["producer_prefix_key_written_by_product_writer"] = row.NativePrefix,
            ["prefix_key_mismatch_residual"] =
                !string.Equals(row.Prefix, row.NativePrefix, StringComparison.Ordinal),
            ["input_json"] = row.Example.InputJson,
            ["chosen_output_json"] = row.Example.ChosenOutputJson,
            ["semantic_signature"] = row.Example.SemanticSignature
        }).ToList();

        // The state of the memory after training: the reading of every known key.
        var probeKeys = new List<string>();
        foreach (var row in prepared)
        {
            var seq = Tokenize(row.Source);
            probeKeys.Add(row.Full);
            probeKeys.Add(row.Prefix);
            probeKeys.Add(row.NativePrefix);
            probeKeys.Add(seq.StructureSignature);
        }
        foreach (var (_, text, _, _) in Exam)
        {
            var keys = Keys(arm, Tokenize(text));
            probeKeys.Add(keys.Full);
            probeKeys.Add(keys.Prefix);
            probeKeys.Add(keys.Structure);
        }
        var stateDump = DumpStore(store, probeKeys);
        var dumpedPairs = stateDump.Sum(r => (int)r["pair_count"]!);

        // Level 1. A direct call of the trained memory, 5 calls per arm.
        var componentRows = RunComponentLookups(store, arm, stateDump);

        // Level 2. The ordinary consumer, 5 calls per arm.
        var consumerRows = RunOrdinaryConsumer(executor, arm, arm);

        return new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["arm_description"] = arm == "A"
                ? "Действующие ключи: незнакомые слова в адрес памяти не входят."
                : "Те же ключи плюс упорядоченный хвост незнакомых слов в нижнем регистре " +
                  "(и в ключе записи, и в ключе запроса).",
            ["training_rows"] = trainingRows,
            ["knn_pairs_total"] = store.Count,
            ["state_dump"] = stateDump,
            ["state_dump_pairs_total"] = dumpedPairs,
            ["state_dump_is_complete"] = dumpedPairs == store.Count,
            ["extra_producer_prefix_writes"] = arm == "B" ? _extraProducerPrefixWrites : 0,
            ["component_lookups"] = componentRows,
            ["component_summary"] = SummariseComponent(componentRows),
            ["consumer_runs"] = consumerRows,
            ["consumer_summary"] = Summarise(consumerRows),
            ["resources"] = new Dictionary<string, object?>
            {
                ["learning_transition_elapsed_ms"] = sw.Elapsed.TotalMilliseconds,
                ["learning_transition_cpu_ms"] = (cpuAfter - cpuBefore).TotalMilliseconds,
                ["learning_transition_allocated_bytes"] = allocAfter - allocBefore,
                ["retained_heap_after_training_bytes"] = retainedAfter,
                ["retained_heap_note"] = "Величина процессная, не изолирована по плечу.",
                ["state_pairs_total"] = store.Count,
                ["state_serialized_bytes"] = Encoding.UTF8.GetByteCount(
                    JsonSerializer.Serialize(stateDump, WriteOptions))
            }
        };
    }

    // ── Level 1: the direct reading of the trained memory ────────────────────────────────

    private static List<Dictionary<string, object?>> RunComponentLookups(
        TranslationKnnStore store,
        string arm,
        List<Dictionary<string, object?>> stateDump)
    {
        var present = stateDump
            .Where(r => (int)r["pair_count"]! > 0)
            .Select(r => (string)r["key"]!)
            .ToHashSet(StringComparer.Ordinal);

        var rows = new List<Dictionary<string, object?>>();
        foreach (var (id, text, gold, kind) in Exam)
        {
            var seq = Tokenize(text);
            var armSeq = WithArmKeys(arm, seq);
            var sourceText = string.Join(" ", armSeq.Tokens.Select(t => t.Word));

            var sw = Stopwatch.StartNew();
            var nearest = store.FindNearestCascade(
                armSeq.Signature,
                armSeq.PrefixSignature,
                armSeq.StructureSignature,
                k: 5,
                querySourceText: sourceText);
            sw.Stop();
            _budgetComponentLookups++;

            var firstSource = nearest.Count > 0 ? nearest[0].Source : null;
            var firstTarget = nearest.Count > 0 ? nearest[0].Target : null;
            var chosenLesson = firstSource is null ? null : LessonIdFor(firstSource);
            var expectedLesson = LessonIdFor(NormalizeSpaces(text));

            rows.Add(new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["query_id"] = id,
                ["query"] = text,
                ["kind"] = kind,
                ["gold"] = gold,
                ["query_full_key"] = armSeq.Signature,
                ["query_prefix_key"] = armSeq.PrefixSignature,
                ["query_structure_key"] = armSeq.StructureSignature,
                ["cascade_level_inferred"] =
                    present.Contains(armSeq.Signature) ? "FULL"
                    : present.Contains(armSeq.PrefixSignature) ? "PREFIX"
                    : present.Contains(armSeq.StructureSignature) ? "STRUCTURE"
                    : "NONE",
                ["returned_count"] = nearest.Count,
                ["answered"] = nearest.Count > 0,
                ["neighbors"] = nearest.Select(n => new Dictionary<string, object?>
                {
                    ["source"] = n.Source,
                    ["target"] = n.Target,
                    ["lesson_id"] = LessonIdFor(n.Source)
                }).ToList(),
                ["chosen_lesson_id"] = chosenLesson,
                ["expected_lesson_id"] = expectedLesson,
                ["chosen_lesson_is_expected"] = expectedLesson is not null && chosenLesson == expectedLesson,
                ["first_target"] = firstTarget,
                ["first_target_matches_gold"] = gold is not null && firstTarget is not null &&
                    string.Equals(firstTarget, gold, StringComparison.OrdinalIgnoreCase),
                ["clause_kept"] = firstTarget is not null &&
                    firstTarget.Contains("без согласия", StringComparison.OrdinalIgnoreCase),
                ["identifier_in_first_target"] = ExtractIdentifier(firstTarget),
                ["identifier_in_query"] = ExtractIdentifier(text),
                ["foreign_identifier"] = IsForeignIdentifier(text, firstTarget),
                ["elapsed_ms"] = sw.Elapsed.TotalMilliseconds
            });
        }
        return rows;
    }

    // ── Level 2: the ordinary consumer of the trained state ──────────────────────

    private static List<Dictionary<string, object?>> RunOrdinaryConsumer(
        ExecutorUnit executor,
        string arm,
        string armLabel)
    {
        var rows = new List<Dictionary<string, object?>>();
        foreach (var (id, text, gold, kind) in Exam)
        {
            var seq = Tokenize(text);
            var armSeq = WithArmKeys(arm, seq);

            var sw = Stopwatch.StartNew();
            var candidate = executor.Execute(armSeq, "general");
            sw.Stop();
            _budgetConsumerCalls++;

            var answer = candidate.Text;
            var answered = ContainsCyrillic(answer);
            rows.Add(new Dictionary<string, object?>
            {
                ["arm"] = armLabel,
                ["query_id"] = id,
                ["query"] = text,
                ["kind"] = kind,
                ["gold"] = gold,
                ["answer"] = answer,
                ["answered"] = answered,
                ["correct"] = gold is not null && string.Equals(answer, gold, StringComparison.OrdinalIgnoreCase),
                ["clause_kept"] = answer.Contains("без согласия", StringComparison.OrdinalIgnoreCase),
                ["identifier_in_answer"] = ExtractIdentifier(answer),
                ["identifier_in_query"] = ExtractIdentifier(text),
                ["foreign_identifier"] = IsForeignIdentifier(text, answer),
                ["adapter_id"] = candidate.AdapterId,
                ["confidence"] = candidate.Confidence,
                ["route"] = ClassifyRoute(candidate.AdapterId),
                ["knn_reached"] = ClassifyRoute(candidate.AdapterId) == "KNN_HIT",
                ["elapsed_ms"] = sw.Elapsed.TotalMilliseconds
            });
        }
        return rows;
    }

    // ── The keys: the only factor of the experiment ─────────────────────────────────────────

    // The tail of unknown words: all tokens with the concept UNKNOWN, in the source order,
    // in lower case, with the label UNK: so that a word does not collide with the name of a concept or of a part of speech.
    private static List<string> UnknownTailParts(SemanticTokenSequence seq, bool useLemma)
        => seq.Tokens
            .Where(t => t.Concept == SemanticConcept.UNKNOWN)
            .Select(t => (useLemma ? t.Lemma : t.Word).ToLowerInvariant())
            .ToList();

    private static string UnknownTailSuffix(SemanticTokenSequence seq)
    {
        var parts = UnknownTailParts(seq, useLemma: true);
        return parts.Count == 0 ? string.Empty : "|" + string.Join("|", parts.Select(p => "UNK:" + p));
    }

    private static (string Full, string Prefix, string Structure) Keys(string arm, SemanticTokenSequence seq)
    {
        if (arm == "A")
            return (seq.Signature, seq.PrefixSignature, seq.StructureSignature);

        var tail = UnknownTailSuffix(seq);
        return (seq.Signature + tail, seq.PrefixSignature + tail, seq.StructureSignature);
    }

    private static SemanticTokenSequence WithArmKeys(string arm, SemanticTokenSequence seq)
    {
        var keys = Keys(arm, seq);
        return seq with
        {
            Signature = keys.Full,
            PrefixSignature = keys.Prefix,
            StructureSignature = keys.Structure
        };
    }

    // ── Auxiliary parts ──────────────────────────────────────────────────────────

    private static SemanticTokenSequence Tokenize(string text)
    {
        if (TokenizeCache.TryGetValue(text, out var cached))
            return cached;

        var seq = Tokenizer.Tokenize(text, "en");
        _tokenizations++;
        TokenizeCache[text] = seq;
        return seq;
    }

    // The reading of the content of one cell of the memory by an exact key.
    // The fallback levels of the cascade are closed by a knowingly absent key, so exactly the content
    // of the requested cell is returned or emptiness if there is no such cell.
    private static List<Dictionary<string, object?>> DumpStore(TranslationKnnStore store, IEnumerable<string> keys)
    {
        const string absentSentinel = "\u0001P6101-ABSENT-KEY-SENTINEL";
        const string probeSource = "null customerId42 without consent";

        var rows = new List<Dictionary<string, object?>>();
        foreach (var key in keys.Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            var pairs = store.FindNearestCascade(key, absentSentinel, absentSentinel, k: 1000, querySourceText: probeSource);
            _stateReadCalls++;
            rows.Add(new Dictionary<string, object?>
            {
                ["key"] = key,
                ["pair_count"] = pairs.Count,
                ["pairs"] = pairs.Select(p => new Dictionary<string, object?>
                {
                    ["source"] = p.Source,
                    ["target"] = p.Target,
                    ["lesson_id"] = LessonIdFor(p.Source)
                }).ToList()
            });
        }
        return rows;
    }

    private static string? LessonIdFor(string source)
    {
        foreach (var (id, lessonSource, _) in Lessons)
            if (string.Equals(lessonSource, source, StringComparison.Ordinal))
                return id;
        return null;
    }

    private static string NormalizeSpaces(string value)
        => string.Join(" ", value.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string? ExtractIdentifier(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        foreach (var token in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (token.StartsWith("customerId", StringComparison.Ordinal))
                return token;
        return null;
    }

    private static bool IsForeignIdentifier(string query, string? answer)
    {
        var queryId = ExtractIdentifier(query);
        var answerId = ExtractIdentifier(answer);
        if (queryId is null || answerId is null) return false;
        return !string.Equals(queryId, answerId, StringComparison.Ordinal);
    }

    private static bool ContainsCyrillic(string? value)
        => (value ?? string.Empty).Any(ch => ch is >= '\u0400' and <= '\u04FF');

    private static string ClassifyRoute(string? adapterId)
    {
        if (string.IsNullOrEmpty(adapterId)) return "UNKNOWN";
        if (adapterId.EndsWith("-exact-source", StringComparison.Ordinal)) return "EXACT_MEMORY_HIT_KNN_NOT_REACHED";
        if (adapterId.Contains("knn", StringComparison.Ordinal)) return "KNN_HIT";
        if (adapterId.EndsWith("-phrase-map", StringComparison.Ordinal)) return "PHRASE_MAP_HIT_KNN_NOT_REACHED";
        if (adapterId.Contains("wordmap", StringComparison.Ordinal)) return "WORD_MAP_HIT_KNN_NOT_REACHED";
        if (adapterId.EndsWith("-fallback", StringComparison.Ordinal)) return "EXECUTOR_FALLBACK";
        return "OTHER";
    }

    private static Dictionary<string, object?> Summarise(List<Dictionary<string, object?>> runs)
    {
        var all = runs.Count;
        var withGold = runs.Where(r => r["gold"] is not null).ToList();
        var correct = withGold.Count(r => (bool)r["correct"]!);
        var answered = runs.Count(r => (bool)r["answered"]!);
        var answeredWithGold = withGold.Count(r => (bool)r["answered"]!);
        return new Dictionary<string, object?>
        {
            ["runs"] = all,
            ["with_gold"] = withGold.Count,
            ["correct"] = correct,
            ["correct_over_all"] = withGold.Count == 0 ? null : (double?)correct / withGold.Count,
            ["correct_over_answered"] = answeredWithGold == 0 ? null : (double?)correct / answeredWithGold,
            ["answered_over_all"] = all == 0 ? null : (double?)answered / all,
            ["clause_kept_on_clause_queries"] = runs
                .Where(r => ((string)r["query"]!).Contains("without consent", StringComparison.Ordinal))
                .Count(r => (bool)r["clause_kept"]!),
            ["clause_queries_total"] = runs
                .Count(r => ((string)r["query"]!).Contains("without consent", StringComparison.Ordinal)),
            ["foreign_identifier_cases"] = runs.Count(r => (bool)r["foreign_identifier"]!),
            ["routes"] = runs.GroupBy(r => (string)r["route"]!)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            ["unknown_name_control"] = runs
                .Where(r => (string)r["kind"]! == "UNKNOWN_NAME_CONTROL")
                .Select(r => new Dictionary<string, object?>
                {
                    ["answer"] = r["answer"],
                    ["answered"] = r["answered"],
                    ["route"] = r["route"],
                    ["foreign_identifier"] = r["foreign_identifier"]
                }).FirstOrDefault()
        };
    }

    private static Dictionary<string, object?> SummariseComponent(List<Dictionary<string, object?>> rows)
    {
        var withExpected = rows.Where(r => r["expected_lesson_id"] is not null).ToList();
        return new Dictionary<string, object?>
        {
            ["lookups"] = rows.Count,
            ["answered"] = rows.Count(r => (bool)r["answered"]!),
            ["answered_over_all"] = rows.Count == 0 ? null : (double?)rows.Count(r => (bool)r["answered"]!) / rows.Count,
            ["expected_lesson_cases"] = withExpected.Count,
            ["correct_lesson_chosen"] = withExpected.Count(r => (bool)r["chosen_lesson_is_expected"]!),
            ["correct_lesson_over_all"] = withExpected.Count == 0
                ? null
                : (double?)withExpected.Count(r => (bool)r["chosen_lesson_is_expected"]!) / withExpected.Count,
            ["first_target_matches_gold"] = rows.Count(r => (bool)r["first_target_matches_gold"]!),
            ["clause_kept_on_clause_queries"] = rows
                .Where(r => ((string)r["query"]!).Contains("without consent", StringComparison.Ordinal))
                .Count(r => (bool)r["clause_kept"]!),
            ["clause_queries_total"] = rows
                .Count(r => ((string)r["query"]!).Contains("without consent", StringComparison.Ordinal)),
            ["foreign_identifier_cases"] = rows.Count(r => (bool)r["foreign_identifier"]!),
            ["cascade_levels"] = rows.GroupBy(r => (string)r["cascade_level_inferred"]!)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal)
        };
    }

    private static Dictionary<string, object?> BuildComparison(
        List<Dictionary<string, object?>> coldRuns,
        Dictionary<string, object?> armA,
        Dictionary<string, object?> armB,
        Dictionary<string, object?> precondition)
    {
        var compA = (List<Dictionary<string, object?>>)armA["component_lookups"]!;
        var compB = (List<Dictionary<string, object?>>)armB["component_lookups"]!;
        var consA = (List<Dictionary<string, object?>>)armA["consumer_runs"]!;
        var consB = (List<Dictionary<string, object?>>)armB["consumer_runs"]!;

        var gained = new List<string>();
        var lost = new List<string>();
        for (var i = 0; i < compA.Count; i++)
        {
            var a = (bool)compA[i]["chosen_lesson_is_expected"]!;
            var b = (bool)compB[i]["chosen_lesson_is_expected"]!;
            if (!a && b) gained.Add($"память: {compA[i]["query_id"]} «{compA[i]["query"]}» — в A выбран {compA[i]["chosen_lesson_id"]}, в B {compB[i]["chosen_lesson_id"]}");
            if (a && !b) lost.Add($"память: {compA[i]["query_id"]} «{compA[i]["query"]}» — в A выбран {compA[i]["chosen_lesson_id"]}, в B {compB[i]["chosen_lesson_id"]}");
        }
        for (var i = 0; i < consA.Count; i++)
        {
            var a = (bool)consA[i]["correct"]!;
            var b = (bool)consB[i]["correct"]!;
            if (!a && b) gained.Add($"обычный путь: {consA[i]["query_id"]} — A неверно, B верно");
            if (a && !b) lost.Add($"обычный путь: {consA[i]["query_id"]} — A верно, B неверно");
        }

        var coldCorrect = coldRuns.Where(r => r["gold"] is not null).Count(r => (bool)r["correct"]!);
        var consACorrect = consA.Where(r => r["gold"] is not null).Count(r => (bool)r["correct"]!);
        var consBCorrect = consB.Where(r => r["gold"] is not null).Count(r => (bool)r["correct"]!);

        return new Dictionary<string, object?>
        {
            ["learning_happened"] = consACorrect > coldCorrect || consBCorrect > coldCorrect,
            ["cold_correct_of_4"] = coldCorrect,
            ["arm_A_consumer_correct_of_4"] = consACorrect,
            ["arm_B_consumer_correct_of_4"] = consBCorrect,
            ["arm_A_component_correct_lesson"] = ((Dictionary<string, object?>)armA["component_summary"]!)["correct_lesson_chosen"],
            ["arm_B_component_correct_lesson"] = ((Dictionary<string, object?>)armB["component_summary"]!)["correct_lesson_chosen"],
            ["component_expected_cases"] = ((Dictionary<string, object?>)armA["component_summary"]!)["expected_lesson_cases"],
            ["negative_control"] = precondition["negative_control"],
            ["gained_cases"] = gained,
            ["lost_cases"] = lost,
            ["knn_reached_in_ordinary_path_A"] = consA.Count(r => (bool)r["knn_reached"]!),
            ["knn_reached_in_ordinary_path_B"] = consB.Count(r => (bool)r["knn_reached"]!)
        };
    }

    private static Dictionary<string, object?> BudgetBlock() => new()
    {
        ["planned_lessons"] = 4,
        ["actual_lessons"] = _budgetLessons,
        ["planned_consumer_calls"] = 15,
        ["actual_consumer_calls"] = _budgetConsumerCalls,
        ["planned_component_lookups"] = 10,
        ["actual_component_lookups"] = _budgetComponentLookups,
        ["planned_total_operations"] = 25,
        ["actual_total_operations"] = _budgetLessons + _budgetConsumerCalls + _budgetComponentLookups,
        ["outside_planned_budget"] = new Dictionary<string, object?>
        {
            ["tokenizations"] = _tokenizations,
            ["tokenizations_note"] = "Разбор каждой уникальной строки ровно один раз; это подготовка ключей, " +
                                     "а не урок, вызов потребителя или измерительное обращение к памяти.",
            ["state_read_calls"] = _stateReadCalls,
            ["state_read_note"] = "Чтение ячеек памяти для сохранения состояния до/после. " +
                                  "Не измерительные обращения: это сериализация состояния.",
            ["extra_producer_prefix_writes"] = _extraProducerPrefixWrites,
            ["extra_producer_prefix_writes_note"] = "Плечо B: дописывание хвоста к префиксному ключу записи, " +
                                                    "которое продуктовый writer сам сделать не может."
        },
        ["no_warmup"] = true,
        ["no_repeat_runs"] = true,
        ["no_reverse_order_run"] = true,
        ["no_facade_check"] = true
    };

    private static Dictionary<string, string> SourceHashes()
    {
        var files = new[]
        {
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMemorySourceLaw.cs"
        };
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var sha = System.Security.Cryptography.SHA256.Create();
        foreach (var file in files)
        {
            using var stream = File.OpenRead(file);
            result[Path.GetFileName(file)] = Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
        }
        return result;
    }

    private static void WriteJson(string name, object payload)
        => File.WriteAllText(
            Path.Combine(ResultRoot, name),
            JsonSerializer.Serialize(payload, WriteOptions),
            new UTF8Encoding(false));

    private static void PrintHumanSummary(
        Dictionary<string, object?> precondition,
        List<Dictionary<string, object?>> coldRuns,
        Dictionary<string, object?> armA,
        Dictionary<string, object?> armB,
        Dictionary<string, object?> comparison)
    {
        Console.WriteLine("── Опыт 61, подслучай 61.1 «незнакомый хвост», профиль EN→RU ──");
        Console.WriteLine($"Предусловие: {precondition["verdict"]}");
        foreach (var row in (List<Dictionary<string, object?>>)precondition["lesson_rows"]!)
            Console.WriteLine($"  {row["lesson_id"]}: A-полный={row["A_full_signature"]}");
        foreach (var row in (List<Dictionary<string, object?>>)precondition["lesson_rows"]!)
            Console.WriteLine($"  {row["lesson_id"]}: B-полный={row["B_full_signature"]}");
        Console.WriteLine();
        Console.WriteLine($"Холодный замер: верных {comparison["cold_correct_of_4"]} из 4.");
        Console.WriteLine($"Обычный путь после обучения: A — {comparison["arm_A_consumer_correct_of_4"]} из 4, " +
                          $"B — {comparison["arm_B_consumer_correct_of_4"]} из 4.");
        Console.WriteLine($"Выбор нужного урока в памяти: A — {comparison["arm_A_component_correct_lesson"]} из " +
                          $"{comparison["component_expected_cases"]}, B — {comparison["arm_B_component_correct_lesson"]} из " +
                          $"{comparison["component_expected_cases"]}.");
        Console.WriteLine();
        Console.WriteLine("Прямое чтение памяти (какой урок выбран):");
        var compA = (List<Dictionary<string, object?>>)armA["component_lookups"]!;
        var compB = (List<Dictionary<string, object?>>)armB["component_lookups"]!;
        for (var i = 0; i < compA.Count; i++)
            Console.WriteLine($"  {compA[i]["query_id"]} «{compA[i]["query"]}»: A → {compA[i]["chosen_lesson_id"] ?? "нет соседа"} " +
                              $"({compA[i]["first_target"] ?? "—"}); B → {compB[i]["chosen_lesson_id"] ?? "нет соседа"} " +
                              $"({compB[i]["first_target"] ?? "—"})");
        Console.WriteLine();
        Console.WriteLine("Ответы обычного потребителя:");
        foreach (var r in (List<Dictionary<string, object?>>)armA["consumer_runs"]!)
            Console.WriteLine($"  A {r["query_id"]}: «{r["answer"]}» (путь {r["route"]}, верно={r["correct"]})");
        foreach (var r in (List<Dictionary<string, object?>>)armB["consumer_runs"]!)
            Console.WriteLine($"  B {r["query_id"]}: «{r["answer"]}» (путь {r["route"]}, верно={r["correct"]})");
        Console.WriteLine();
        var budget = BudgetBlock();
        Console.WriteLine($"Бюджет: уроков {budget["actual_lessons"]}/{budget["planned_lessons"]}, " +
                          $"вызовов потребителя {budget["actual_consumer_calls"]}/{budget["planned_consumer_calls"]}, " +
                          $"обращений к памяти {budget["actual_component_lookups"]}/{budget["planned_component_lookups"]}.");
    }
}
