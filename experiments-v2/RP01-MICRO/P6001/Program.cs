// Experiment P60-PRIMARY-01, subcase P60.1, check profile D04 (EN→RU).
// In human words: when the machine is taught one phrase, the training method puts it
// into the memory of neighbours three times, under the full fingerprint of the sentence, under the prefix one and under
// the structural one. If the full and the prefix fingerprints matched, one lesson takes two places.
// When the five nearest neighbours are given out, four lessons can then give "A, A, B, B, C"
// instead of "A, B, C, D", and the late fourth lesson is displaced by a duplicate of the first.
//
// The source code of the mechanism (it does not change, it is attached by a reference to the project):
//   27.TranslationDomain/TranslationTrainedUnits.cs: ExecutorUnit.TrainOnExample, lines 404–456;
//   27.TranslationDomain/TranslationUnitContracts.cs — TranslationKnnStore.AddPair / FindNearest /
//   FindNearestCascade.
//
// The only A/B factor is the training method:
//   A is the product sequence of three records without a comparison of the keys;
//   B is the same list of keys plus Distinct ONLY inside one training call
//       on one example (different lessons do not collapse with each other).
//
// The relaxation for experimental code is in force: throw / try-catch / void / simple DTOs
// and an own journal format are permitted; a rework into the product OperationResult is not needed.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

namespace P6001Experiment;

internal static class Program
{
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001";
    private static readonly string ResultRoot = Path.Combine(HostRoot, "results", "attempt-0001");

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The same serialization settings that the product TrainOnExample uses when reading.
    private static readonly JsonSerializerOptions DtoOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The training data, the direction EN→RU. Set by the card of the experiment, not changed by the performer.
    private static readonly (string Id, string Source, string Target)[] Train =
    [
        ("P60-t01", "check red file",    "проверь красный файл"),
        ("P60-t02", "check blue file",   "проверь синий файл"),
        ("P60-t03", "check green file",  "проверь зелёный файл"),
        ("P60-t04", "check yellow file", "проверь жёлтый файл")
    ];

    // The set of requests: four exact ones plus a fifth that does not match any lesson verbatim.
    // The card assigns no reference for the fifth request: it is measured structurally,
    // whether the late fourth lesson («жёлтый», "yellow") reaches the output of five neighbours.
    private static readonly (string Id, string Query, string? Gold, string Kind)[] Queries =
    [
        ("q1", "check red file",           "проверь красный файл", "TRAIN_CONTROL"),
        ("q2", "check blue file",          "проверь синий файл",   "TRAIN_CONTROL"),
        ("q3", "check green file",         "проверь зелёный файл", "TRAIN_CONTROL"),
        ("q4", "check yellow file",        "проверь жёлтый файл",  "TRAIN_CONTROL"),
        ("q5", "please check yellow file", null,                   "NEW_COMPOSITION")
    ];

    // The counters of the budget. The planned budget: 8 lessons, 20 runs through the flow,
    // 10 component calls of the neighbour search. Everything above the plan is counted separately.
    private static int _budgetLessons;
    private static int _budgetFlowRuns;
    private static int _budgetComponentCalls;
    private static int _extraLessonsFidelity;
    private static int _extraTokenizations;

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
            Console.WriteLine($"[P6001] Готово за {overall.ElapsedMilliseconds} мс. Результаты: {ResultRoot}");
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
                ["total_elapsed_ms"] = overall.ElapsedMilliseconds,
                ["finished_utc"] = DateTimeOffset.UtcNow.ToString("O")
            });
            Console.Error.WriteLine($"[P6001] ЭТАП НЕ ЗАВЕРШЁН: {ex}");
            return 2;
        }
    }

    private static void Run(List<string> stages)
    {
        var metrics = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["experiment_id"] = "P60-PRIMARY-01",
            ["subcase"] = "P60.1",
            ["domain_profile"] = "D04 (EN→RU)",
            ["domain"] = "Перевод",
            ["started_utc"] = DateTimeOffset.UtcNow.ToString("O"),
            ["dotnet_version"] = Environment.Version.ToString(),
            ["os"] = Environment.OSVersion.ToString(),
            ["source_files_sha256"] = SourceHashes()
        };

        // ── Stage 1. The precondition: the real parser checks whether the full fingerprint equals
        //    the prefix one. If yes, this is the case of an alias; if no, the control "there is no alias".
        var tokenizer = new TranslationSemanticTokenizer();
        var signatureRows = new List<Dictionary<string, object?>>();
        var naturalAliasCount = 0;
        foreach (var (id, source, _) in Train)
        {
            var seq = tokenizer.Tokenize(source, "en");
            _extraTokenizations++;
            var natural = string.Equals(seq.Signature, seq.PrefixSignature, StringComparison.Ordinal);
            if (natural) naturalAliasCount++;
            signatureRows.Add(new Dictionary<string, object?>
            {
                ["lesson_id"] = id,
                ["source"] = source,
                ["full_signature"] = seq.Signature,
                ["prefix_signature"] = seq.PrefixSignature,
                ["structure_signature"] = seq.StructureSignature,
                ["rule_tags"] = seq.RuleTags,
                ["concepts"] = seq.Tokens.Select(t => $"{t.Word}:{t.Concept}").ToArray(),
                ["natural_full_equals_prefix"] = natural
            });
        }

        var querySignatureRows = new List<Dictionary<string, object?>>();
        foreach (var (id, query, _, _) in Queries)
        {
            var seq = tokenizer.Tokenize(query, "en");
            _extraTokenizations++;
            querySignatureRows.Add(new Dictionary<string, object?>
            {
                ["query_id"] = id,
                ["query"] = query,
                ["full_signature"] = seq.Signature,
                ["prefix_signature"] = seq.PrefixSignature,
                ["structure_signature"] = seq.StructureSignature,
                ["natural_full_equals_prefix"] =
                    string.Equals(seq.Signature, seq.PrefixSignature, StringComparison.Ordinal)
            });
        }

        metrics["precondition"] = new Dictionary<string, object?>
        {
            ["checked_by"] = "27.TranslationDomain/TranslationSemanticTokenizer.Tokenize (настоящий разборщик)",
            ["train_rows"] = signatureRows,
            ["query_rows"] = querySignatureRows,
            ["lessons_with_natural_full_equals_prefix"] = naturalAliasCount,
            ["lessons_total"] = Train.Length,
            ["verdict"] = naturalAliasCount == Train.Length
                ? "ALIAS_NATURAL: полный отпечаток и так равен префиксному у всех уроков"
                : naturalAliasCount == 0
                    ? "NO_ALIAS_NATURAL: естественного совпадения нет; совпадение создаётся назначенным управляемым входом"
                    : "ALIAS_PARTIAL: совпадение есть не у всех уроков"
        };
        stages.Add("precondition");

        // ── Stage 2. The training rows by the common input of set 35 (the section Translation DTO).
        //    The fingerprint of every lesson is assigned equal to its native prefix fingerprint:
        //    this is an explicit controlled input, so that the match of the full and the prefix one is
        //    observable. The other data (the source, the language, the topic) are real.
        var examples = new List<TranslationLearningExample>();
        foreach (var (id, source, target) in Train)
        {
            var seq = tokenizer.Tokenize(source, "en");
            _extraTokenizations++;
            var input = new ExecutorInput(source, "en", "general");
            var chosen = new ExecutorOutput(target, 0.95, null, null);
            var rejected = new ExecutorOutput("[WRONG: missing translation]", 0.1, null, null);
            examples.Add(new TranslationLearningExample(
                ExampleId: id,
                UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(input, DtoOptions),
                ChosenOutputJson: JsonSerializer.Serialize(chosen, DtoOptions),
                RejectedOutputJson: JsonSerializer.Serialize(rejected, DtoOptions),
                RejectedType: "synthetic_missing_translation",
                SemanticSignature: seq.PrefixSignature,   // the assigned controlled key
                SourceId: "p60-simulation-v1",
                HeldOut: false));
        }
        var batch = new TranslationLearningBatch(
            BatchId: "p60-1-d04-enru",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["p60-simulation-v1"]);
        WriteJson("train-rows.json", examples);
        stages.Add("train-rows");

        // ── Stage 3. The cold measurement before training: an empty native machine, the same five requests.
        var coldMachine = new TranslationMachine();
        var coldRuns = RunFlow(coldMachine, "COLD");
        WriteJson("before.json", new Dictionary<string, object?>
        {
            ["stage"] = "COLD_BEFORE_TRAINING",
            ["note"] = "Обученного экземпляра ещё нет: память соседей пуста, ответ даёт запасной путь.",
            ["runs"] = coldRuns
        });
        stages.Add("cold");

        // ── Stage 4. Arm A is the real product training (fit 1 of two, 4 lessons).
        var allocBeforeA = GC.GetTotalAllocatedBytes(precise: true);
        var swA = Stopwatch.StartNew();
        var trainA = coldMachineTrain(out var machineA);
        swA.Stop();
        var allocAfterA = GC.GetTotalAllocatedBytes(precise: true);
        _budgetLessons += Train.Length;

        var cpA = machineA.ExportCheckpoint();
        if (!cpA.IsSuccess || cpA.Value is null)
            throw new InvalidOperationException($"Снимок состояния плеча A не получен: {cpA.ErrorCode} {cpA.ErrorMessage}");
        var checkpointA = cpA.Value;
        var entriesA = checkpointA.KnnStore.Entries;
        stages.Add("arm-A-fit");

        // ── Stage 5. Arm A: five runs through the ordinary flow.
        var runsA = RunFlow(machineA, "A");
        stages.Add("arm-A-flow");

        // ── Stage 6. Arm A: the component level. The state is cloned from the snapshot
        //    in the same way as the standard restoration (AddPair in the order of the snapshot),
        //    this adds no new lessons.
        var storeA = CloneStore(entriesA);
        var componentA = RunComponent(storeA, tokenizer, "A");
        stages.Add("arm-A-component");

        // ── Stage 7. Arm B is fit 2 of two: the same training logic plus Distinct.
        var storeB = new TranslationKnnStore();
        var exactMapB = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var writeLogB = new List<(string Signature, string Source, string Target)>();
        var allocBeforeB = GC.GetTotalAllocatedBytes(precise: true);
        var swB = Stopwatch.StartNew();
        foreach (var example in examples)
        {
            TrainOnExampleCopy(example, storeB, exactMapB, writeLogB, distinctSignatures: true);
            _budgetLessons++;
        }
        swB.Stop();
        var allocAfterB = GC.GetTotalAllocatedBytes(precise: true);
        var entriesB = ToCheckpointOrder(writeLogB);
        stages.Add("arm-B-fit");

        // ── Stage 8. Above the budget and marked separately: copy A' of the same logic without Distinct.
        //    It is needed to prove that the copy reproduces the product method byte for byte
        //    by the state, and so arm B is "the product plus one change".
        var storeAprime = new TranslationKnnStore();
        var exactMapAprime = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var writeLogAprime = new List<(string Signature, string Source, string Target)>();
        foreach (var example in examples)
        {
            TrainOnExampleCopy(example, storeAprime, exactMapAprime, writeLogAprime, distinctSignatures: false);
            _extraLessonsFidelity++;
        }
        var entriesAprime = ToCheckpointOrder(writeLogAprime);
        var fidelityStateEqual = EntriesEqual(entriesAprime, entriesA);
        var fidelityExactMapEqual = exactMapAprime.Count == exactMapB.Count &&
            exactMapAprime.All(kv => exactMapB.TryGetValue(kv.Key, out var v) &&
                string.Equals(v, kv.Value, StringComparison.Ordinal));
        stages.Add("fidelity-check");

        // ── Stage 9. Arm B: the component level.
        var componentB = RunComponent(storeB, tokenizer, "B");
        stages.Add("arm-B-component");

        // ── Stage 10. Arm B: the flow. The snapshot of arm A in which exactly one part is replaced:
        //    the memory of neighbours is taken from the training by method B. All other trained maps
        //    (the exact memory of the source string, the word and phrase correspondences) of the arms
        //    match by construction, which is also checked at stage 8.
        var checkpointB = checkpointA with { KnnStore = new TranslationKnnStoreCheckpoint(entriesB) };
        var machineB = new TranslationMachine();
        var importB = machineB.ImportCheckpoint(checkpointB);
        if (!importB.IsSuccess)
            throw new InvalidOperationException($"Состояние плеча B не загружено: {importB.ErrorCode} {importB.ErrorMessage}");

        // The check of preservation goes right after the intervention, before any restoration.
        var runsB = RunFlow(machineB, "B");
        var retentionB = runsB
            .Where(r => (string)r["kind"]! == "TRAIN_CONTROL")
            .Count(r => (bool)r["correct"]!);
        stages.Add("arm-B-flow-and-retention");

        // ── Stage 11. The cold reload of the state of arm B and the repeated check.
        var cpB2 = machineB.ExportCheckpoint();
        if (!cpB2.IsSuccess || cpB2.Value is null)
            throw new InvalidOperationException($"Снимок плеча B не получен: {cpB2.ErrorCode} {cpB2.ErrorMessage}");
        var reloadJson = JsonSerializer.Serialize(cpB2.Value, WriteOptions);
        var machineB2 = new TranslationMachine();
        var roundTripped = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(reloadJson, WriteOptions)
            ?? throw new InvalidOperationException("Снимок плеча B не читается обратно.");
        var importB2 = machineB2.ImportCheckpoint(roundTripped);
        if (!importB2.IsSuccess)
            throw new InvalidOperationException($"Холодная перезагрузка не выполнена: {importB2.ErrorCode} {importB2.ErrorMessage}");
        var runsBReload = RunFlow(machineB2, "B_RELOAD");
        var entriesBReload = roundTripped.KnnStore.Entries;
        stages.Add("arm-B-cold-reload");

        // ── Stage 12. The summary of the readings.
        var stateA = DescribeState(entriesA, "A");
        var stateB = DescribeState(entriesB, "B");
        var stateBReload = DescribeState(entriesBReload, "B_RELOAD");

        metrics["training"] = new Dictionary<string, object?>
        {
            ["arm_A_route"] = "продуктовый TranslationMachine.TrainStructuredBatchAsync → ExecutorUnit.TrainOnExample",
            ["arm_A_rows_trained"] = trainA.RowsTrained,
            ["arm_A_promoted_units"] = trainA.PromotedUnitIds,
            ["arm_A_accuracy_before"] = trainA.AccuracyBefore,
            ["arm_A_accuracy_after"] = trainA.AccuracyAfter,
            ["arm_A_elapsed_ms"] = swA.ElapsedMilliseconds,
            ["arm_A_allocated_bytes"] = allocAfterA - allocBeforeA,
            ["arm_B_route"] = "копия того же обучающего метода в host, единственное изменение — Distinct по ключам внутри одного вызова",
            ["arm_B_rows_trained"] = examples.Count,
            ["arm_B_elapsed_ms"] = swB.ElapsedMilliseconds,
            ["arm_B_allocated_bytes"] = allocAfterB - allocBeforeB,
            ["fidelity_copy_A_state_equals_product_state"] = fidelityStateEqual,
            ["fidelity_exact_source_map_equal_between_arms"] = fidelityExactMapEqual,
            ["fidelity_note"] = fidelityStateEqual
                ? "Копия A' дала то же состояние памяти соседей, что продуктовое обучение: плечо B отличается от продукта ровно одним изменением."
                : "Копия A' разошлась с продуктовым состоянием: сравнение A/B недостоверно."
        };

        metrics["state"] = new Dictionary<string, object?>
        {
            ["A"] = stateA,
            ["B"] = stateB,
            ["B_RELOAD"] = stateBReload,
            ["duplicates_removed_B_vs_A"] =
                (int)stateA["duplicate_pairs"]! - (int)stateB["duplicate_pairs"]!,
            ["pairs_removed_B_vs_A"] =
                (int)stateA["pairs_total"]! - (int)stateB["pairs_total"]!,
            ["state_bytes_saved_B_vs_A"] =
                (int)stateA["state_bytes"]! - (int)stateB["state_bytes"]!,
            ["duplicates_survive_cold_reload"] =
                (int)stateBReload["duplicate_pairs"]! == (int)stateB["duplicate_pairs"]!
        };

        metrics["flow"] = new Dictionary<string, object?>
        {
            ["cold"] = Summarise(coldRuns),
            ["A"] = Summarise(runsA),
            ["B"] = Summarise(runsB),
            ["B_RELOAD"] = Summarise(runsBReload),
            ["retention_train_controls_correct_after_intervention_B"] = retentionB,
            ["retention_train_controls_total"] = Queries.Count(q => q.Kind == "TRAIN_CONTROL"),
            ["retention_checked_before_any_restore"] = true
        };

        metrics["component"] = new Dictionary<string, object?>
        {
            ["level"] = "настоящий TranslationKnnStore.FindNearestCascade, k=5, закон источника без изменений",
            ["A"] = componentA,
            ["B"] = componentB
        };

        metrics["budget"] = new Dictionary<string, object?>
        {
            ["planned_lessons"] = 8,
            ["actual_lessons"] = _budgetLessons,
            ["planned_flow_runs"] = 20,
            ["actual_flow_runs"] = _budgetFlowRuns,
            ["planned_component_calls"] = 10,
            ["actual_component_calls"] = _budgetComponentCalls,
            ["planned_total"] = 30,
            ["actual_total"] = _budgetLessons + _budgetFlowRuns + _budgetComponentCalls,
            ["extra_lessons_for_fidelity_check"] = _extraLessonsFidelity,
            ["extra_standalone_tokenizations"] = _extraTokenizations,
            ["extra_note"] = "Сверх плана: 4 предъявления урока копии A' ради доказательства точности копии и " +
                             "отдельные вызовы разборщика для предусловия и построения учебных строк. " +
                             "В основной результат эти операции не вливаются."
        };

        WriteJson("arms.json", new Dictionary<string, object?>
        {
            ["A_entries"] = entriesA,
            ["B_entries"] = entriesB,
            ["A_prime_entries_copy_of_product_method"] = entriesAprime,
            ["A_component_runs"] = componentA,
            ["B_component_runs"] = componentB,
            ["A_flow_runs"] = runsA,
            ["B_flow_runs"] = runsB
        });
        WriteJson("after.json", new Dictionary<string, object?>
        {
            ["stage"] = "AFTER_COLD_RELOAD_OF_ARM_B",
            ["entries"] = entriesBReload,
            ["runs"] = runsBReload
        });
        WriteJson("metrics.json", metrics);
        WriteText("state-B-checkpoint.json", reloadJson);
        stages.Add("metrics");

        PrintHumanSummary(metrics, stateA, stateB, componentA, componentB, runsA, runsB, runsBReload);
        return;

        // A local function: the product training of arm A.
        LearningBatchResult coldMachineTrain(out TranslationMachine machine)
        {
            machine = new TranslationMachine();
            var result = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            if (!result.IsSuccess || result.Value is null)
                throw new InvalidOperationException($"Обучение плеча A не выполнено: {result.ErrorCode} {result.ErrorMessage}");
            return result.Value;
        }
    }

    // ── A copy of the training method ───────────────────────────────────────────────────
    // The original: 27.TranslationDomain/TranslationTrainedUnits.cs, ExecutorUnit.TrainOnExample,
    // lines 404–456. The copy reproduces the same sequence of records into the memory of neighbours.
    // The only difference of arm B is Distinct over the list of keys inside one call.
    // The line of parsing the source is raised above the first record: the order and the content of the records
    // do not change because of this, which is confirmed by comparing copy A' with the product snapshot.
    private static void TrainOnExampleCopy(
        TranslationLearningExample example,
        TranslationKnnStore knnStore,
        Dictionary<string, string> exactSourceMap,
        List<(string Signature, string Source, string Target)> writeLog,
        bool distinctSignatures)
    {
        if (example.HeldOut) return;

        var input = JsonSerializer.Deserialize<ExecutorInput>(example.InputJson, DtoOptions);
        var chosen = JsonSerializer.Deserialize<ExecutorOutput>(example.ChosenOutputJson, DtoOptions);
        if (input is null || chosen is null) return;

        var exactSourceKey = NormalizeMapKeyCopy(input.SourceText);
        if (!string.IsNullOrWhiteSpace(exactSourceKey) && !string.IsNullOrWhiteSpace(chosen.Text))
            exactSourceMap[exactSourceKey] = chosen.Text;

        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);

        // Three keys of one lesson: the assigned fingerprint of the example, the prefix one, the structural one.
        var signatureKeys = new List<string>
        {
            example.SemanticSignature,
            sourceTokens.PrefixSignature,
            sourceTokens.StructureSignature
        };

        // THE ONLY A/B FACTOR.
        var keysToWrite = distinctSignatures
            ? signatureKeys.Distinct(StringComparer.Ordinal).ToList()
            : signatureKeys;

        foreach (var key in keysToWrite)
        {
            knnStore.AddPair(key, input.SourceText, chosen.Text);
            writeLog.Add((key, input.SourceText, chosen.Text));
        }

        // In the original the word and phrase correspondences follow further on. In this set
        // Word/Phrase mappings = null, so both branches are not executed in both arms.
        if (chosen.WordMappings is not null)
            throw new InvalidOperationException("Набор назначен без словарных соответствий; ветвь не должна выполняться.");
        if (chosen.PhraseMappings is not null)
            throw new InvalidOperationException("Набор назначен без оборотных соответствий; ветвь не должна выполняться.");
    }

    // A copy of the private ExecutorUnit.NormalizeMapKey. The branch of a damaged encoding
    // is unreachable for the source strings of this experiment (only Latin letters and spaces).
    private static string NormalizeMapKeyCopy(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    // ── The observation of the state ──────────────────────────────────────────────────────

    // The order in which the product ExportCheckpoint lays the records out:
    // the baskets by the ascending fingerprint, inside a basket the order of insertion.
    private static List<TranslationKnnStoreEntryCheckpoint> ToCheckpointOrder(
        List<(string Signature, string Source, string Target)> writeLog)
        => writeLog
            .Select((w, i) => (w, i))
            .GroupBy(x => x.w.Signature, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(g => g.OrderBy(x => x.i)
                .Select(x => new TranslationKnnStoreEntryCheckpoint(x.w.Signature, x.w.Source, x.w.Target)))
            .ToList();

    private static bool EntriesEqual(
        IReadOnlyList<TranslationKnnStoreEntryCheckpoint> left,
        IReadOnlyList<TranslationKnnStoreEntryCheckpoint> right)
        => left.Count == right.Count &&
           left.Zip(right).All(p =>
               string.Equals(p.First.Signature, p.Second.Signature, StringComparison.Ordinal) &&
               string.Equals(p.First.Source, p.Second.Source, StringComparison.Ordinal) &&
               string.Equals(p.First.Target, p.Second.Target, StringComparison.Ordinal));

    private static TranslationKnnStore CloneStore(IReadOnlyList<TranslationKnnStoreEntryCheckpoint> entries)
    {
        var store = new TranslationKnnStore();
        foreach (var e in entries)
            store.AddPair(e.Signature, e.Source, e.Target);
        return store;
    }

    private static Dictionary<string, object?> DescribeState(
        IReadOnlyList<TranslationKnnStoreEntryCheckpoint> entries,
        string arm)
    {
        var unique = entries
            .Select(e => (e.Signature, e.Source, e.Target))
            .Distinct()
            .Count();
        var buckets = entries
            .GroupBy(e => e.Signature, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new Dictionary<string, object?>
            {
                ["signature"] = g.Key,
                ["pairs"] = g.Count(),
                ["unique_sources"] = g.Select(e => e.Source).Distinct(StringComparer.Ordinal).Count(),
                ["duplicate_pairs"] = g.Count() - g.Select(e => (e.Source, e.Target)).Distinct().Count(),
                ["order"] = g.Select(e => e.Source).ToArray()
            })
            .ToList();
        var bytes = Encoding.UTF8.GetByteCount(
            JsonSerializer.Serialize(new TranslationKnnStoreCheckpoint(entries), WriteOptions));

        return new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["pairs_total"] = entries.Count,
            ["unique_triples"] = unique,
            ["duplicate_pairs"] = entries.Count - unique,
            ["signature_buckets"] = buckets.Count,
            ["state_bytes"] = bytes,
            ["buckets"] = buckets
        };
    }

    // ── The component level: the real neighbour search ─────────────────────────────
    private static List<Dictionary<string, object?>> RunComponent(
        TranslationKnnStore store,
        TranslationSemanticTokenizer tokenizer,
        string arm)
    {
        var rows = new List<Dictionary<string, object?>>();
        foreach (var (id, query, gold, kind) in Queries)
        {
            var seq = tokenizer.Tokenize(query, "en");
            var nearest = store.FindNearestCascade(
                seq.Signature, seq.PrefixSignature, seq.StructureSignature, k: 5, querySourceText: query);
            _budgetComponentCalls++;

            var sources = nearest.Select(n => n.Source).ToArray();
            var yellowIndex = Array.FindIndex(sources, s => s.Contains("yellow", StringComparison.Ordinal));
            rows.Add(new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["query_id"] = id,
                ["query"] = query,
                ["kind"] = kind,
                ["gold"] = gold,
                ["returned_count"] = nearest.Count,
                ["returned"] = nearest.Select(n => new Dictionary<string, object?>
                {
                    ["source"] = n.Source,
                    ["target"] = n.Target
                }).ToArray(),
                ["unique_lessons_in_top_k"] = sources.Distinct(StringComparer.Ordinal).Count(),
                ["duplicate_slots_in_top_k"] = sources.Length - sources.Distinct(StringComparer.Ordinal).Count(),
                ["late_fourth_lesson_present"] = yellowIndex >= 0,
                ["late_fourth_lesson_position"] = yellowIndex >= 0 ? yellowIndex + 1 : (int?)null,
                ["first_target"] = nearest.Count > 0 ? nearest[0].Target : null
            });
        }
        return rows;
    }

    // ── The level of the flow: the ordinary path GetOrchestratorAsync → RunAsync ──────────────
    private static List<Dictionary<string, object?>> RunFlow(TranslationMachine machine, string arm)
    {
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestratorResult.IsSuccess || orchestratorResult.Value is null)
            throw new InvalidOperationException(
                $"Оркестратор не получен ({arm}): {orchestratorResult.ErrorCode} {orchestratorResult.ErrorMessage}");
        var orchestrator = orchestratorResult.Value;

        var rows = new List<Dictionary<string, object?>>();
        foreach (var (id, query, gold, kind) in Queries)
        {
            var request = new LogicalOrchestratorRequest(
                RunId: $"p6001-{arm.ToLowerInvariant()}-{id}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: query,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = "en",
                    ["target_language"] = "ru",
                    ["topic_domain"] = "general"
                });

            var sw = Stopwatch.StartNew();
            var result = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            sw.Stop();
            _budgetFlowRuns++;

            if (!result.IsSuccess || result.Value is null)
            {
                rows.Add(new Dictionary<string, object?>
                {
                    ["arm"] = arm,
                    ["query_id"] = id,
                    ["query"] = query,
                    ["kind"] = kind,
                    ["gold"] = gold,
                    ["answer"] = null,
                    ["correct"] = false,
                    ["route"] = "FLOW_ERROR",
                    ["error_code"] = result.ErrorCode,
                    ["error_message"] = result.ErrorMessage,
                    ["elapsed_ms"] = sw.Elapsed.TotalMilliseconds
                });
                continue;
            }

            var value = result.Value;
            var metricsDict = value.FlowResult?.Metrics ?? new Dictionary<string, string>();
            metricsDict.TryGetValue("adapter_id", out var adapterId);
            metricsDict.TryGetValue("confidence", out var confidence);
            var answer = value.FinalHumanResult;

            rows.Add(new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["query_id"] = id,
                ["query"] = query,
                ["kind"] = kind,
                ["gold"] = gold,
                ["answer"] = answer,
                ["correct"] = gold is not null &&
                              string.Equals(answer, gold, StringComparison.OrdinalIgnoreCase),
                ["mentions_late_fourth_lesson_word"] = answer is not null &&
                              answer.Contains("жёлт", StringComparison.OrdinalIgnoreCase),
                ["verdict"] = value.OverallVerdict,
                ["adapter_id"] = adapterId,
                ["confidence"] = confidence,
                ["route"] = ClassifyRoute(adapterId),
                ["knn_reached"] = ClassifyRoute(adapterId) == "KNN_HIT",
                ["elapsed_ms"] = sw.Elapsed.TotalMilliseconds
            });
        }
        return rows;
    }

    // The split of the answer paths: the exact memory, the neighbours, the dictionary, the fallback path.
    private static string ClassifyRoute(string? adapterId)
    {
        if (string.IsNullOrEmpty(adapterId)) return "UNKNOWN";
        if (adapterId.StartsWith("bootstrap-", StringComparison.Ordinal)) return "BOOTSTRAP_FALLBACK";
        if (adapterId.EndsWith("-exact-source", StringComparison.Ordinal)) return "EXACT_MEMORY_HIT_KNN_NOT_REACHED";
        if (adapterId.Contains("knn", StringComparison.Ordinal)) return "KNN_HIT";
        if (adapterId.EndsWith("-phrase-map", StringComparison.Ordinal)) return "PHRASE_MAP_HIT";
        if (adapterId.Contains("wordmap", StringComparison.Ordinal)) return "WORD_MAP_HIT";
        if (adapterId.EndsWith("-fallback", StringComparison.Ordinal)) return "EXECUTOR_FALLBACK";
        return "OTHER";
    }

    private static Dictionary<string, object?> Summarise(List<Dictionary<string, object?>> runs)
        => new()
        {
            ["runs"] = runs.Count,
            ["train_controls_correct"] = runs.Count(r => (string)r["kind"]! == "TRAIN_CONTROL" && (bool)r["correct"]!),
            ["train_controls_total"] = runs.Count(r => (string)r["kind"]! == "TRAIN_CONTROL"),
            ["routes"] = runs.GroupBy(r => (string)r["route"]!)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            ["new_composition_answer"] = runs.FirstOrDefault(r => (string)r["kind"]! == "NEW_COMPOSITION")?["answer"],
            ["new_composition_route"] = runs.FirstOrDefault(r => (string)r["kind"]! == "NEW_COMPOSITION")?["route"],
            ["new_composition_mentions_late_fourth_lesson"] =
                runs.FirstOrDefault(r => (string)r["kind"]! == "NEW_COMPOSITION")?["mentions_late_fourth_lesson_word"]
        };

    // ── Auxiliary ───────────────────────────────────────────────────────────

    private static Dictionary<string, string> SourceHashes()
    {
        var files = new[]
        {
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMemorySourceLaw.cs",
            "C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs"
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
        => WriteText(name, JsonSerializer.Serialize(payload, WriteOptions));

    private static void WriteText(string name, string content)
        => File.WriteAllText(Path.Combine(ResultRoot, name), content, new UTF8Encoding(false));

    private static void PrintHumanSummary(
        Dictionary<string, object?> metrics,
        Dictionary<string, object?> stateA,
        Dictionary<string, object?> stateB,
        List<Dictionary<string, object?>> componentA,
        List<Dictionary<string, object?>> componentB,
        List<Dictionary<string, object?>> runsA,
        List<Dictionary<string, object?>> runsB,
        List<Dictionary<string, object?>> runsBReload)
    {
        var pre = (Dictionary<string, object?>)metrics["precondition"]!;
        Console.WriteLine("── Опыт 60, подслучай 60.1, профиль EN→RU ──");
        Console.WriteLine($"Предусловие: {pre["verdict"]}");
        foreach (var row in (List<Dictionary<string, object?>>)pre["train_rows"]!)
            Console.WriteLine($"  {row["lesson_id"]}: полный={row["full_signature"]} | префиксный={row["prefix_signature"]} | совпали={row["natural_full_equals_prefix"]}");
        Console.WriteLine();
        Console.WriteLine($"Память соседей: плечо A — {stateA["pairs_total"]} записей, из них дублей {stateA["duplicate_pairs"]}, объём {stateA["state_bytes"]} байт.");
        Console.WriteLine($"Память соседей: плечо B — {stateB["pairs_total"]} записей, из них дублей {stateB["duplicate_pairs"]}, объём {stateB["state_bytes"]} байт.");
        Console.WriteLine();
        Console.WriteLine("Выдача пяти ближайших соседей (компонентный уровень):");
        for (var i = 0; i < componentA.Count; i++)
            Console.WriteLine($"  {componentA[i]["query_id"]} «{componentA[i]["query"]}»: A — {componentA[i]["unique_lessons_in_top_k"]} разных уроков из {componentA[i]["returned_count"]}, поздний четвёртый на месте {componentA[i]["late_fourth_lesson_position"]?.ToString() ?? "нет"}; " +
                              $"B — {componentB[i]["unique_lessons_in_top_k"]} разных уроков из {componentB[i]["returned_count"]}, поздний четвёртый на месте {componentB[i]["late_fourth_lesson_position"]?.ToString() ?? "нет"}");
        Console.WriteLine();
        Console.WriteLine("Ответы потока:");
        foreach (var r in runsA)
            Console.WriteLine($"  A {r["query_id"]}: «{r["answer"]}» (путь {r["route"]}, верно={r["correct"]})");
        foreach (var r in runsB)
            Console.WriteLine($"  B {r["query_id"]}: «{r["answer"]}» (путь {r["route"]}, верно={r["correct"]})");
        foreach (var r in runsBReload)
            Console.WriteLine($"  B после перезагрузки {r["query_id"]}: «{r["answer"]}» (путь {r["route"]}, верно={r["correct"]})");
        Console.WriteLine();
        var budget = (Dictionary<string, object?>)metrics["budget"]!;
        Console.WriteLine($"Бюджет: уроков {budget["actual_lessons"]}/{budget["planned_lessons"]}, " +
                          $"прогонов потока {budget["actual_flow_runs"]}/{budget["planned_flow_runs"]}, " +
                          $"компонентных вызовов {budget["actual_component_calls"]}/{budget["planned_component_calls"]}; " +
                          $"сверх плана уроков для проверки копии: {budget["extra_lessons_for_fidelity_check"]}.");
    }
}
