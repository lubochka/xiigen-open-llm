// The host of the experiment "is a new lesson visible after a reload of the memory" (experiment number 59, subcase 59.1).
//
// What this program does, in human language:
//   1. It takes the pinned snapshot of the trained translation memory (from experiment 125) for reading only.
//   2. It raises TWO independent machines from it: branch A and branch B.
//   3. Branch A does not receive a new lesson: this is the control.
//   4. Branch B receives exactly ONE new lesson and is checked right after it (the check of the preservation
//      of the old skill is performed before any saving and restoration), then its memory
//      is saved to the disk and raised anew from zero by a cold start.
//   5. Every state is run through the ORDINARY translation path (the orchestrator),
//      the answers are saved raw. This program does not read the reference and cannot substitute it.
//
// The reference (gold) is not opened here: the count of right answers is made by a separate step
// in Run-Experiment.ps1 already after the raw answers are written to the disk.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The root of the repository: the sources pinned for reading are taken from here.
    private const string Repo = "C:/Projects/llm_mvp_core";

    // The pinned snapshot of the trained memory from experiment 125 and its checksum from the receipt of the states.
    private const string PinnedStatePath =
        Repo + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/states/B_trained.json";
    private const string PinnedStateSha256 =
        "125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c";

    // A new lesson of the direction English -> Russian: one corrective example.
    private const string LessonSource = "check purple ledger";
    private const string LessonTarget = "проверь фиолетовую ведомость";

    // Two new examination requests: an exact one and one with a preserved polite word.
    private const string NewExamExact = "check purple ledger";
    private const string NewExamPlease = "please check purple ledger";

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    // Separate settings for the serialization of the training DTOs: exactly as in the reference assembly of experiment 125.
    private static readonly JsonSerializerOptions UnitJson =
        new() { Converters = { new JsonStringEnumConverter() } };

    private static string _out = "";
    private static readonly List<object> Raw = new();
    private static readonly List<object> StateReceipts = new();
    private static int _flowCalls;
    private static int _imports;
    private static int _lessons;

    private static async Task<int> Main(string[] args)
    {
        _out = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(Path.Combine(_out, "states"));
        var clock = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        try
        {
            // ── Step 1. The origin: what exactly we took and in which form ──────────────────────
            var pinnedBytes = File.ReadAllBytes(PinnedStatePath);
            var pinnedShaBefore = Hash(pinnedBytes);
            var pinnedCrCount = pinnedBytes.Count(b => b == (byte)'\r');
            var pinnedLfCount = pinnedBytes.Count(b => b == (byte)'\n');
            if (pinnedShaBefore != PinnedStateSha256)
                throw new InvalidOperationException(
                    $"Закреплённый снимок памяти не совпал с распиской: ожидалось {PinnedStateSha256}, получено {pinnedShaBefore}");

            var dll = typeof(TranslationMachine).Assembly.Location;
            Save("provenance.json", new
            {
                utc = DateTime.UtcNow,
                pid = Environment.ProcessId,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                pinnedState = new
                {
                    path = PinnedStatePath,
                    bytes = pinnedBytes.Length,
                    sha256 = pinnedShaBefore,
                    matchesReceipt = true,
                    carriageReturnBytes = pinnedCrCount,
                    lineFeedBytes = pinnedLfCount,
                    access = "READ_ONLY: файл только читается, не нормализуется и не пересохраняется"
                },
                productSources = new[] { "27.TranslationDomain/TranslationMachine.cs", "27.TranslationDomain/TranslationTrainedUnits.cs" }
                    .Select(rel => new { source = Repo + "/" + rel, sha256 = Hash(File.ReadAllBytes(Repo + "/" + rel)) }).ToArray(),
                loadedTranslationAssembly = new { path = dll, sha256 = Hash(File.ReadAllBytes(dll)) }
            });

            // ── Step 2. The panel of 24 cases and two new requests ───────────────────────────────
            var panel = JsonSerializer.Deserialize<Panel>(
                File.ReadAllText(Path.Combine(_out, "panel-inputs.json")), Json)!;
            if (panel.Cases.Count != 24)
                throw new InvalidOperationException($"Панель должна содержать 24 случая, прочитано {panel.Cases.Count}");

            var newCases = new List<EvalCase>
            {
                new("p01", "new_exact", NewExamExact),
                new("p02", "new_please", NewExamPlease)
            };
            var fullSet = panel.Cases.Concat(newCases).ToList();   // 26 presentations

            // ── Step 3. Two independent raises from one and the same pinned snapshot ───────
            var armA = await Import(PinnedStatePath, "A_imported", "начальный импорт ветки A");
            var armB = await Import(PinnedStatePath, "B_imported", "начальный импорт ветки B");

            // The check that both branches start from literally one state.
            var canonA = Canonical(armA);
            var canonB = Canonical(armB);
            // The check of the exactness of the import: the machine must reproduce exactly the same bytes of meaning
            // that lie in the pinned file (a comparison without the field "when exported").
            var pinnedParsed = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
                File.ReadAllText(PinnedStatePath, System.Text.Encoding.UTF8),
                TranslationCheckpointJsonOptions.Standard)!;
            var canonPinned = Hash(System.Text.Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(pinnedParsed with { ExportedAtUtc = DateTimeOffset.UnixEpoch },
                    TranslationCheckpointJsonOptions.Standard)));

            var importFidelity = new
            {
                armsStartFromIdenticalState = canonA == canonB,
                armACanonicalSha256 = canonA,
                armBCanonicalSha256 = canonB,
                pinnedFileCanonicalSha256 = canonPinned,
                machineReproducesPinnedStateExactly = canonA == canonPinned
            };
            if (!importFidelity.armsStartFromIdenticalState)
                throw new InvalidOperationException("Ветки A и B стартуют из разных состояний — технический отказ импорта");
            if (!importFidelity.machineReproducesPinnedStateExactly)
                throw new InvalidOperationException("Импорт не воспроизвёл закреплённый снимок байт в байт — технический отказ импорта");

            // ── Step 4. Branch A: the control without a new lesson, 24 old cases + 2 new requests ──
            await Evaluate(armA, "A", "контроль: тот же снимок, нового урока не было", fullSet);

            // ── Step 5. Branch B before the lesson: two new requests read from the common snapshot ───────
            await Evaluate(armB, "B_before_lesson", "ветка B до вмешательства: знает ли она новый запрос заранее", newCases);

            // ── Step 6. One new lesson for branch B ────────────────────────────────────────────────
            var trainingReceipt = await TeachOneLesson(armB);

            // ── Step 7. The check of preservation RIGHT AFTER the intervention, before any saving ────
            await Evaluate(armB, "B_after_lesson", "ветка B сразу после урока, до сохранения и перезагрузки", fullSet);
            var afterLessonState = await Snapshot(armB, "B_after_lesson", "состояние ветки B сразу после урока");

            // ── Step 8. Saving the memory of branch B and raising it anew from zero by a cold start ──────
            var coldPath = Path.Combine(_out, "states", "B_saved_for_cold_restore.json");
            if (File.Exists(coldPath))
                throw new InvalidOperationException("Отказ перезаписать уже существующую точку сохранения: " + coldPath);
            var saved = await armB.SaveCheckpointAsync(coldPath);
            if (!saved.IsSuccess)
                throw new InvalidOperationException("Сохранение памяти ветки B не удалось: " + saved.ErrorMessage);

            var armBCold = await Import(coldPath, "B_cold_imported", "холодный импорт ветки B с нуля");
            var canonAfterLesson = afterLessonState.CanonicalSha256;
            var canonCold = Canonical(armBCold);
            var coldFidelity = new
            {
                coldStateEqualsStateBeforeSave = canonAfterLesson == canonCold,
                beforeSaveCanonicalSha256 = canonAfterLesson,
                afterColdImportCanonicalSha256 = canonCold
            };
            if (!coldFidelity.coldStateEqualsStateBeforeSave)
                throw new InvalidOperationException("Холодный импорт вернул не то состояние, которое сохраняли — технический отказ импорта");

            // ── Step 9. Branch B after the cold import ────────────────────────────────────────
            await Evaluate(armBCold, "B_cold", "ветка B после сохранения и подъёма с нуля", fullSet);
            await Snapshot(armBCold, "B_cold", "состояние ветки B после холодного импорта");

            // ── Step 10. The pinned snapshot did not change during the whole run ───────────────────────
            var pinnedShaAfter = Hash(File.ReadAllBytes(PinnedStatePath));

            process.Refresh();
            Save("cost.json", new
            {
                elapsedHarnessMs = clock.Elapsed.TotalMilliseconds,
                cpuMs = process.TotalProcessorTime.TotalMilliseconds,
                workingSetBytes = process.WorkingSet64,
                peakWorkingSetBytes = process.PeakWorkingSet64,
                managedAllocatedBytes = GC.GetTotalAllocatedBytes(true),
                scope = "Время жизни процесса опыта: импорты, один урок, все обращения и сохранения состояний. Сборка и оформление сюда не входят.",
                checkpointImports = _imports,
                lessonsTaught = _lessons,
                ordinaryFlowCalls = _flowCalls,
                neuralUpdates = 0,
                neuralModelInstances = 0,
                externalModelCalls = 0,
                vram = "неприменимо: вычислений на видеокарте нет",
                modelLayers = "неприменимо: нейронной модели нет, обучается память единицы",
                unitFlowLevels = "ILearningMachine -> ILogicalOrchestrator -> ILogicalFlow -> ILogicalUnit (исполнительная единица en_ru); глубина не менялась опытом"
            });

            Save("arms.json", new
            {
                importFidelity,
                coldFidelity,
                training = trainingReceipt,
                stateReceipts = StateReceipts,
                budget = new
                {
                    plannedByCard = new { imports = 3, lessons = 1, flowCalls = 54 },
                    actual = new { imports = _imports, lessons = _lessons, flowCalls = _flowCalls },
                    overrunExplanation =
                        "Сверх плана карточки выполнены 26 обращений: полная панель из 24 случаев и два новых запроса " +
                        "на ветке B сразу после урока, до сохранения и холодного импорта. Это требует сама карточка " +
                        "(проверка сохранности выполняется сразу после вмешательства, до любого восстановления) " +
                        "и прямое требование Любы показать колонку «ветка B до перезагрузки». " +
                        "Дополнительных импортов, уроков или изменений данных не вводилось."
                }
            });

            Save("before.json", Raw.Where(r => Phase(r) is "A" or "B_before_lesson").ToArray());
            Save("after.json", Raw.Where(r => Phase(r) is "B_after_lesson" or "B_cold").ToArray());
            Save("raw-outputs.json", Raw);

            Save("completion.json", new
            {
                status = "EXECUTED_NATIVE_MEMORY_LESSON_AND_COLD_RESTORE",
                utc = DateTime.UtcNow,
                ordinaryFlowCalls = _flowCalls,
                checkpointImports = _imports,
                lessonsTaught = _lessons,
                pinnedStateSha256Before = pinnedShaBefore,
                pinnedStateSha256After = pinnedShaAfter,
                pinnedStateUnchanged = pinnedShaBefore == pinnedShaAfter,
                scoring = "Эталон этой программой не открывался; подсчёт выполняется отдельным шагом после записи сырых ответов"
            });

            Console.WriteLine($"Выполнено {_flowCalls} обращений обычным путём, {_imports} импорта памяти, {_lessons} новый урок.");
            return 0;
        }
        catch (Exception ex)
        {
            Save("failure.json", new
            {
                utc = DateTime.UtcNow,
                error = ex.ToString(),
                stage = "см. последний записанный этап",
                flowCallsSaved = _flowCalls,
                importsSaved = _imports,
                lessonsSaved = _lessons
            });
            if (Raw.Count > 0) Save("raw-outputs.json", Raw);
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // Import raises a machine from a checkpoint file: this is the "cold start":
    // LoadCheckpointAsync inside creates a new TranslationMachine and restores the state into it.
    private static async Task<TranslationMachine> Import(string path, string label, string purpose)
    {
        var loaded = await TranslationMachine.LoadCheckpointAsync(path);
        if (!loaded.IsSuccess)
            throw new InvalidOperationException($"Импорт памяти «{label}» не удался ({loaded.ErrorCode}): {loaded.ErrorMessage}");
        _imports++;
        var machine = loaded.Value!.Machine;
        await Snapshot(machine, label, purpose);
        return machine;
    }

    // TeachOneLesson gives branch B exactly one new lesson through the real training entry point of the machine.
    private static async Task<object> TeachOneLesson(TranslationMachine machine)
    {
        var owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var tokenizer = new TranslationSemanticTokenizer();

        // The input of the lesson: the same kind as the eight old lessons of the pinned snapshot (the topic "technical").
        var inputJson = JsonSerializer.Serialize(new ExecutorInput(LessonSource, "en", "technical"), UnitJson);
        var chosenJson = JsonSerializer.Serialize(new ExecutorOutput(
            LessonTarget,
            0.95,
            null,
            new[]
            {
                new ExecutorPhraseMapping("check", "проверь"),
                new ExecutorPhraseMapping("purple ledger", "фиолетовую ведомость")
            }), UnitJson);
        var rejectedJson = JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson);

        var example = new TranslationLearningExample(
            ExampleId: "P59-t01",
            UnitId: owner,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: inputJson,
            ChosenOutputJson: chosenJson,
            RejectedOutputJson: rejectedJson,
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokenizer.Tokenize(LessonSource, "en").Signature,
            SourceId: "p59-simulation-v1",
            HeldOut: false);

        var batch = new TranslationLearningBatch(
            "P59-correction-visibility-01-B",
            TranslationMachine.DomainTag,
            new[] { example },
            new[] { "p59-simulation-v1" });

        Save("training-batch-B.json", batch);

        var timer = Stopwatch.StartNew();
        var result = await machine.TrainStructuredBatchAsync(batch);
        timer.Stop();
        _lessons++;

        if (!result.IsSuccess)
            throw new InvalidOperationException("Новый урок не принят: " + result.ErrorMessage);
        if (result.Value!.RowsTrained != 1 || !result.Value.PromotedUnitIds.SequenceEqual(new[] { owner }))
            throw new InvalidOperationException("Урок ушёл не в ту единицу или не в том количестве");

        var receipt = new
        {
            arm = "B",
            owner,
            lessonId = example.ExampleId,
            source = LessonSource,
            target = LessonTarget,
            phraseMappings = new[] { "check -> проверь", "purple ledger -> фиолетовую ведомость" },
            semanticSignature = example.SemanticSignature,
            elapsedMs = timer.Elapsed.TotalMilliseconds,
            result = result.Value,
            scope = "Ровно один вызов TrainStructuredBatchAsync. Повторного обучения восьми старых уроков не было.",
            writesMadeByThisLesson =
                "ExecutorUnit.TrainOnExample пишет: точную память предложения (_exactSourceMap), " +
                "карту оборотов (_phraseMap) и три записи в общее хранилище ближайших соседей " +
                "(по смысловой подписи, по подписи начала и по подписи структуры)."
        };
        Save("training-receipt.json", receipt);
        return receipt;
    }

    // Evaluate runs a set of requests through the ORDINARY translation path and saves the raw answers.
    private static async Task Evaluate(TranslationMachine machine, string phase, string meaning, IReadOnlyList<EvalCase> cases)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException(orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        foreach (var item in cases)
        {
            var request = new LogicalOrchestratorRequest(
                $"P59-{phase}-{item.Id}",
                TranslationRoutingFlow.ScenarioId,
                item.Source,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>
                {
                    { "source_language", "en" },
                    { "target_language", "ru" },
                    { "topic_domain", "technical" }
                });

            var timer = Stopwatch.StartNew();
            var result = await orchestrator.RunAsync(request);
            timer.Stop();
            _flowCalls++;

            var flow = result.Value?.FlowResult;
            Raw.Add(new
            {
                phase,
                phaseMeaning = meaning,
                item.Id,
                item.Bucket,
                item.Source,
                success = result.IsSuccess,
                error = result.ErrorMessage,
                errorCode = result.ErrorCode,
                actual = result.Value?.FinalHumanResult,
                verdict = result.Value?.OverallVerdict,
                selectedFlow = result.Value?.SelectedFlowId,
                adapterId = flow?.Metrics.GetValueOrDefault("adapter_id"),
                metrics = flow?.Metrics,
                summary = flow?.Summary,
                warnings = flow?.Warnings,
                elapsedMs = timer.Elapsed.TotalMilliseconds
            });
        }

        Save("raw-outputs.json", Raw);
    }

    // Snapshot saves a state point of the machine to the disk and records its receipt.
    private static async Task<StateReceipt> Snapshot(TranslationMachine machine, string label, string purpose)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException(exported.ErrorMessage);
        var state = exported.Value!;

        var file = Path.Combine(_out, "states", label + ".json");
        if (File.Exists(file))
            throw new InvalidOperationException("Отказ перезаписать уже существующую точку состояния: " + file);
        var saved = await machine.SaveCheckpointAsync(file);
        if (!saved.IsSuccess)
            throw new InvalidOperationException(saved.ErrorMessage);

        var executor = state.Executors.Single(x => x.Direction == TranslationDirection.EN_RU);
        var receipt = new StateReceipt(
            label,
            purpose,
            Canonical(state),
            Hash(JsonSerializer.SerializeToUtf8Bytes(new { executor, state.KnnStore }, Json)),
            state.Version,
            state.HasStructuredTraining,
            executor.ExactSourceMap.Count,
            executor.PhraseMap.Count,
            executor.WordMap.Count,
            executor.SurfaceWordMap.Count,
            state.KnnStore.Entries.Count,
            state.StructuredTrainingIdentities?.Count ?? 0,
            state.TrainingHistory.Count,
            Path.GetRelativePath(_out, file),
            new FileInfo(file).Length,
            Hash(File.ReadAllBytes(file)));

        StateReceipts.Add(receipt);
        Save("state-receipts.json", StateReceipts);
        return receipt;
    }

    // Canonical gives a fingerprint of the state without the field "when exported", to compare the meaning and not the time.
    private static string Canonical(TranslationMachine machine)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess) throw new InvalidOperationException(exported.ErrorMessage);
        return Canonical(exported.Value!);
    }

    private static string Canonical(TranslationMachineCheckpoint state) =>
        Hash(System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            state with { ExportedAtUtc = DateTimeOffset.UnixEpoch },
            TranslationCheckpointJsonOptions.Standard)));

    private static string Phase(object row) =>
        (string)row.GetType().GetProperty("phase")!.GetValue(row)!;

    private static void Save(string name, object value) =>
        File.WriteAllText(Path.Combine(_out, name), JsonSerializer.Serialize(value, Json), System.Text.Encoding.UTF8);

    private static string Hash(byte[] data) =>
        Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    private sealed record Panel(string SourceLanguage, string TargetLanguage, string TopicDomain, IReadOnlyList<EvalCase> Cases);

    private sealed record EvalCase(string Id, string Bucket, string Source);

    private sealed record StateReceipt(
        string Label,
        string Purpose,
        string CanonicalSha256,
        string MemorySha256,
        string Version,
        bool HasStructuredTraining,
        int ExactCount,
        int PhraseCount,
        int WordCount,
        int SurfaceWordCount,
        int KnnTriples,
        int StructuredIdentities,
        int TrainingBatches,
        string CheckpointPath,
        long CheckpointBytes,
        string CheckpointSha256);
}
