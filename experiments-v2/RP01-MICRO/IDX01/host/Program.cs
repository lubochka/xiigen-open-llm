// The single point of execution of the three modes of experiment IDENTITY-TRAIN-INDEX-01.
// Mode W warms up the translator's memory on the first four lessons and saves
// one checkpoint. Modes A and B restore exactly it, measure
// the ordinary flow of answers before the training, perform one real training batch of
// four new lessons and measure the flow again. The only difference between
// the arms lies in the copied sources, not here.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The parsing of numbers and field names matches the one with which the frozen inputs are written.
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // The canonical form of the checkpoint is needed to compare the states before and after.
    private static readonly JsonSerializerOptions Canonical = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static async Task<int> Main(string[] args)
    {
        // Only the two assigned arguments are read; arbitrary paths are not accepted.
        var mode = Argument(args, "--mode");
        var outDirectory = Argument(args, "--out");
        if (mode is not ("W" or "A" or "B") || outDirectory is null)
        {
            Console.Error.WriteLine("Usage: Runner --mode W|A|B --out <absolute result directory>");
            return 64;
        }

        // The working root and the results root are derived from the assigned output path.
        var resultDirectory = Path.GetFullPath(outDirectory);
        var resultsRoot = Path.GetFullPath(Path.Combine(resultDirectory, ".."));
        var work = Path.GetFullPath(Path.Combine(resultsRoot, ".."));
        var hostRoot = Path.GetFullPath(Path.Combine(work, ".."));
        var inputs = Path.Combine(work, "inputs");

        // The owner's nonce is compared before any access to the product code.
        var ownerCheck = VerifyOwner(hostRoot);
        if (ownerCheck is not null)
        {
            Console.Error.WriteLine(ownerCheck);
            return 5;
        }

        // The claim of a phase is created by an exclusive creation of a file before the first
        // constructor, load or training of the product code.
        Directory.CreateDirectory(resultDirectory);
        var claimPath = Path.Combine(resultDirectory, "phase.claim");
        try
        {
            using var claim = new FileStream(claimPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var payload = Encoding.UTF8.GetBytes(Line(new
            {
                experiment = "IDENTITY-TRAIN-INDEX-01",
                phase = mode,
                pid = Environment.ProcessId,
                startedUtc = DateTimeOffset.UtcNow
            }));
            claim.Write(payload, 0, payload.Length);
        }
        catch (IOException)
        {
            // An existing claim means a former attempt of this phase: we exit without calls.
            Console.Error.WriteLine($"PHASE_CLAIM_EXISTS: {claimPath}");
            return 4;
        }

        using var process = Process.GetCurrentProcess();
        var started = Stopwatch.GetTimestamp();
        try
        {
            // The frozen training batch is read directly and is not rebuilt by the code.
            var frozen = JsonSerializer.Deserialize<TranslationLearningBatch>(
                File.ReadAllText(Path.Combine(inputs, "training-batch-B.json"), Encoding.UTF8), Web)!;
            if (frozen.Examples.Count != 8)
                throw new InvalidOperationException($"Frozen batch must hold eight rows, found {frozen.Examples.Count}.");

            var receipt = mode == "W"
                ? await RunWarm(frozen, resultDirectory, process)
                : await RunArm(mode, frozen, inputs, resultsRoot, resultDirectory, process);

            // The general facts about the process are written next to the particular readings of the phase.
            process.Refresh();
            Save(resultDirectory, "receipt.json", new
            {
                experiment = "IDENTITY-TRAIN-INDEX-01",
                phase = mode,
                status = "COMPLETED",
                startedUtc = DateTimeOffset.UtcNow - Stopwatch.GetElapsedTime(started),
                finishedUtc = DateTimeOffset.UtcNow,
                phaseWallMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                phaseProcessCpuMs = process.TotalProcessorTime.TotalMilliseconds,
                peakWorkingSetBytes = process.PeakWorkingSet64,
                peakNote = "Пик рабочего набора принадлежит процессу целиком; пики фаз не складываются.",
                processAllocatedBytesTotal = GC.GetTotalAllocatedBytes(precise: true),
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                pid = Environment.ProcessId,
                detail = receipt
            });

            Console.WriteLine($"IDX01 phase {mode} completed.");
            return 0;
        }
        catch (Exception ex)
        {
            // Partial data is kept; the spending is not reset to zero by a late error.
            Save(resultDirectory, "failure.json", new
            {
                phase = mode,
                utc = DateTimeOffset.UtcNow,
                error = ex.ToString()
            });
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // RunWarm performs 128 real training batches on the first four lessons.
    private static async Task<object> RunWarm(
        TranslationLearningBatch frozen,
        string resultDirectory,
        Process process)
    {
        // The first four rows are the only content of the warm-up.
        var lessons = frozen.Examples.Take(4).ToArray();
        if (lessons.Any(example => example.HeldOut))
            throw new InvalidOperationException("Warm lessons must not be held out.");

        // The machine is created anew: the warm-up starts from an empty memory.
        var machine = new TranslationMachine();
        var before = Mark(process);

        var batches = new List<object>();
        var rowsTrained = 0;
        for (var g = 0; g < 128; g++)
        {
            // Each presentation receives its own row identifier.
            var examples = lessons
                .Select((example, j) => example with { ExampleId = $"IDX01-W{4 * g + j:D4}::{example.ExampleId}" })
                .ToArray();
            var batch = new TranslationLearningBatch(
                $"IDENTITY-TRAIN-INDEX-01-warm-{g:D3}",
                frozen.DomainTag,
                examples,
                frozen.SourceIds);

            var result = await machine.TrainStructuredBatchAsync(batch);
            if (!result.IsSuccess)
                throw new InvalidOperationException($"Warm batch {g} failed: {result.ErrorMessage}");
            rowsTrained += result.Value!.RowsTrained;
            batches.Add(new
            {
                batchId = batch.BatchId,
                rowsTrained = result.Value.RowsTrained,
                promotedUnitIds = result.Value.PromotedUnitIds
            });
        }

        var after = Mark(process);

        // The state is read back by exactly the same export that goes into the file.
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException(exported.ErrorMessage);

        // The only saving of a checkpoint in the whole experiment.
        var checkpointPath = Path.Combine(resultDirectory, "warm.checkpoint.json");
        var saved = await machine.SaveCheckpointAsync(checkpointPath);
        if (!saved.IsSuccess)
            throw new InvalidOperationException(saved.ErrorMessage);

        var counts = Counts(exported.Value!);
        return new
        {
            warmBatches = batches.Count,
            warmRowUpdates = rowsTrained,
            trainCalls = batches.Count,
            flowCalls = 0,
            checkpointSaves = 1,
            cost = Delta(before, after),
            stateAfterWarm = counts,
            expected = new
            {
                trainingHistory = 128,
                structuredIdentities = 512,
                exactEntries = 4,
                phraseEntries = 8,
                knnEntries = 1536
            },
            matchesExpected =
                counts.TrainingHistory == 128 &&
                counts.StructuredIdentities == 512 &&
                counts.ExactEntries == 4 &&
                counts.PhraseEntries == 8 &&
                counts.KnnEntries == 1536,
            checkpoint = new
            {
                path = Path.GetFileName(checkpointPath),
                bytes = new FileInfo(checkpointPath).Length,
                sha256 = Sha256(File.ReadAllBytes(checkpointPath))
            },
            batches
        };
    }

    // RunArm restores the warmed-up state and measures the answers before and after one training batch.
    private static async Task<object> RunArm(
        string arm,
        TranslationLearningBatch frozen,
        string inputs,
        string resultsRoot,
        string resultDirectory,
        Process process)
    {
        // The question panel does not change the trainable state and is read before the restoration.
        var panel = JsonSerializer.Deserialize<Panel>(
            File.ReadAllText(Path.Combine(inputs, "eval-inputs.json"), Encoding.UTF8), Web)!;
        if (panel.Cases.Count != 24)
            throw new InvalidOperationException($"Panel must hold 24 cases, found {panel.Cases.Count}.");

        // The restoration reads the only checkpoint of the warm-up.
        var checkpointPath = Path.Combine(resultsRoot, "W", "warm.checkpoint.json");
        var beforeRestore = Mark(process);
        var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
        var afterRestore = Mark(process);
        if (!loaded.IsSuccess)
            throw new InvalidOperationException($"Restore failed: {loaded.ErrorMessage}");
        var machine = loaded.Value!.Machine;

        var states = new List<object>();
        var restored = Snapshot(machine, "restored", states);

        // Twenty-four ordinary answers before the new training.
        var raw = new List<object>();
        await Evaluate(machine, arm, "before", panel, raw);
        var afterBeforeEval = Snapshot(machine, "after_before_eval", states);

        // One real training batch of four new lessons with their original identifiers.
        var lessons = frozen.Examples.Skip(4).Take(4).ToArray();
        if (lessons.Length != 4 || lessons.Any(example => example.HeldOut))
            throw new InvalidOperationException("New lessons must be four non-held-out rows.");
        var newBatch = new TranslationLearningBatch(
            "IDENTITY-TRAIN-INDEX-01-new04",
            frozen.DomainTag,
            lessons,
            frozen.SourceIds);

        var beforeTrain = Mark(process);
        var trained = await machine.TrainStructuredBatchAsync(newBatch);
        var afterTrain = Mark(process);
        if (!trained.IsSuccess)
            throw new InvalidOperationException($"New-lesson training failed: {trained.ErrorMessage}");
        var afterTrainState = Snapshot(machine, "after_train", states);

        // Twenty-four ordinary answers after the training.
        await Evaluate(machine, arm, "after", panel, raw);
        var afterAfterEval = Snapshot(machine, "after_after_eval", states);

        // The raw answers of the arm are saved separately and are collected by the comparison later.
        Save(resultDirectory, $"raw-{arm}.json", raw);

        var owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        return new
        {
            arm,
            restoreCost = Delta(beforeRestore, afterRestore),
            trainCost = Delta(beforeTrain, afterTrain),
            trainCalls = 1,
            rowUpdates = trained.Value!.RowsTrained,
            flowCalls = raw.Count,
            restores = 1,
            checkpointSaves = 0,
            promotedUnitIds = trained.Value.PromotedUnitIds,
            promotedExactlyExecutorEnRu = trained.Value.PromotedUnitIds.Count == 1 &&
                                          string.Equals(trained.Value.PromotedUnitIds[0], owner, StringComparison.Ordinal),
            rowsTrainedNote = "RowsTrained считает поданные строки; изменение памяти доказывается полями состояния ниже.",
            states,
            memoryChangedByTraining = !string.Equals(
                afterBeforeEval.MemorySha256, afterTrainState.MemorySha256, StringComparison.Ordinal),
            memoryUnchangedByBeforeEval = string.Equals(
                restored.MemorySha256, afterBeforeEval.MemorySha256, StringComparison.Ordinal),
            memoryUnchangedByAfterEval = string.Equals(
                afterTrainState.MemorySha256, afterAfterEval.MemorySha256, StringComparison.Ordinal),
            frozenOthersUnchanged =
                string.Equals(restored.FrozenOtherSha256, afterAfterEval.FrozenOtherSha256, StringComparison.Ordinal),
            expectedAfterTraining = new
            {
                trainingHistory = 129,
                structuredIdentities = 516,
                exactEntries = 8,
                phraseEntries = 16,
                knnEntries = 1548
            },
            matchesExpectedAfterTraining =
                afterTrainState.Counts.TrainingHistory == 129 &&
                afterTrainState.Counts.StructuredIdentities == 516 &&
                afterTrainState.Counts.ExactEntries == 8 &&
                afterTrainState.Counts.PhraseEntries == 16 &&
                afterTrainState.Counts.KnnEntries == 1548
        };
    }

    // Evaluate runs the panel through the same ordinary orchestrator as the donor experiment.
    private static async Task Evaluate(
        TranslationMachine machine,
        string arm,
        string phase,
        Panel panel,
        List<object> raw)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException(orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        foreach (var item in panel.Cases)
        {
            // The request fields are taken from the frozen panel without adding hints.
            var request = new LogicalOrchestratorRequest(
                $"IDX01-{arm}-{phase}-{item.Id}",
                TranslationRoutingFlow.ScenarioId,
                item.Source,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>
                {
                    { "source_language", panel.SourceLanguage },
                    { "target_language", panel.TargetLanguage },
                    { "topic_domain", panel.TopicDomain }
                });

            var timer = Stopwatch.StartNew();
            var result = await orchestrator.RunAsync(request);
            timer.Stop();
            var flow = result.Value?.FlowResult;
            raw.Add(new
            {
                arm,
                phase,
                id = item.Id,
                bucket = item.Bucket,
                source = item.Source,
                success = result.IsSuccess,
                error = result.ErrorMessage,
                errorCode = result.ErrorCode,
                actual = result.Value?.FinalHumanResult,
                verdict = result.Value?.OverallVerdict,
                selectedFlow = result.Value?.SelectedFlowId,
                adapterId = flow?.Metrics.GetValueOrDefault("adapter_id"),
                metrics = flow?.Metrics,
                warnings = flow?.Warnings,
                elapsedMs = timer.Elapsed.TotalMilliseconds
            });
        }
    }

    // Snapshot takes the canonical fingerprint of the state without writing a checkpoint to disk.
    private static StateReceipt Snapshot(TranslationMachine machine, string label, List<object> states)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException(exported.ErrorMessage);
        var state = exported.Value!;

        // Only the export time and the cost measurements are excluded from the canonical fingerprint.
        var canonical = state with
        {
            ExportedAtUtc = DateTimeOffset.UnixEpoch,
            TrainingHistory = state.TrainingHistory
                .Select(entry => entry with { CpuMs = 0, PeakRamMb = 0, ElapsedMs = 0 })
                .ToList()
        };
        var executor = state.Executors.Single(x => x.Direction == TranslationDirection.EN_RU);
        var frozenOther = new
        {
            state.SemanticTokenizer,
            state.QualityVerifier,
            otherExecutors = state.Executors.Where(x => x.Direction != TranslationDirection.EN_RU).ToArray()
        };

        var receipt = new StateReceipt(
            label,
            Sha256(JsonSerializer.SerializeToUtf8Bytes(canonical, Canonical)),
            Sha256(JsonSerializer.SerializeToUtf8Bytes(new { executor, state.KnnStore }, Canonical)),
            Sha256(JsonSerializer.SerializeToUtf8Bytes(frozenOther, Canonical)),
            Counts(state));
        states.Add(receipt);
        return receipt;
    }

    // Counts collects the observable counters of the trainable state.
    private static StateCounts Counts(TranslationMachineCheckpoint state)
    {
        var executor = state.Executors.Single(x => x.Direction == TranslationDirection.EN_RU);
        return new StateCounts(
            state.TrainingHistory.Count,
            state.StructuredTrainingIdentities?.Count ?? 0,
            executor.ExactSourceMap.Count,
            executor.PhraseMap.Count,
            executor.WordMap.Count,
            executor.SurfaceWordMap.Count,
            state.KnnStore.Entries.Count,
            state.HasStructuredTraining,
            state.Version);
    }

    // VerifyOwner compares the nonce of the root claim with the value passed by the parent.
    private static string? VerifyOwner(string hostRoot)
    {
        var expected = Environment.GetEnvironmentVariable("IDX01_OWNER_NONCE");
        if (string.IsNullOrWhiteSpace(expected))
            return "OWNER_NONCE_MISSING: IDX01_OWNER_NONCE is not set.";
        var claimPath = Path.Combine(hostRoot, "execution.claim");
        if (!File.Exists(claimPath))
            return $"ROOT_CLAIM_MISSING: {claimPath}";
        using var document = JsonDocument.Parse(File.ReadAllText(claimPath, Encoding.UTF8));
        var actual = document.RootElement.GetProperty("ownerNonce").GetString();
        return string.Equals(actual, expected, StringComparison.Ordinal)
            ? null
            : "OWNER_NONCE_MISMATCH: root claim belongs to another attempt.";
    }

    // Mark takes instantaneous cost readings for the later difference.
    private static CostMark Mark(Process process)
    {
        process.Refresh();
        return new CostMark(
            Stopwatch.GetTimestamp(),
            process.TotalProcessorTime.TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread(),
            Environment.CurrentManagedThreadId,
            GC.CollectionCount(0),
            GC.CollectionCount(1),
            GC.CollectionCount(2),
            GC.GetTotalAllocatedBytes(precise: false));
    }

    // Delta gives the difference of the readings; the allocations of the thread are reported only for the same thread.
    private static object Delta(CostMark a, CostMark b) => new
    {
        wallMs = Stopwatch.GetElapsedTime(a.Wall, b.Wall).TotalMilliseconds,
        processCpuMs = b.ProcessCpuMs - a.ProcessCpuMs,
        sameManagedThread = a.ThreadId == b.ThreadId,
        managedThreadIdBefore = a.ThreadId,
        managedThreadIdAfter = b.ThreadId,
        threadAllocatedBytes = a.ThreadId == b.ThreadId ? b.ThreadAllocated - a.ThreadAllocated : (long?)null,
        processAllocatedBytes = b.ProcessAllocated - a.ProcessAllocated,
        gen0Collections = b.Gen0 - a.Gen0,
        gen1Collections = b.Gen1 - a.Gen1,
        gen2Collections = b.Gen2 - a.Gen2
    };

    // Argument reads one named command-line argument.
    private static string? Argument(string[] args, string name)
    {
        for (var i = 0; i + 1 < args.Length; i++)
            if (string.Equals(args[i], name, StringComparison.Ordinal))
                return args[i + 1];
        return null;
    }

    // Save writes json with Unix line breaks, without a BOM and without trailing spaces.
    private static void Save(string directory, string name, object value)
        => File.WriteAllBytes(Path.Combine(directory, name), Encoding.UTF8.GetBytes(Line(value)));

    // Line serialises the value and brings the line breaks to one form.
    private static string Line(object value)
        => JsonSerializer.Serialize(value, Web).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";

    // Sha256 gives the fingerprint of the bytes in lower case.
    private static string Sha256(byte[] data)
        => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    // CostMark holds the instantaneous cost readings of one moment.
    private readonly record struct CostMark(
        long Wall,
        double ProcessCpuMs,
        long ThreadAllocated,
        int ThreadId,
        int Gen0,
        int Gen1,
        int Gen2,
        long ProcessAllocated);

    // StateCounts lists the observable quantities of the trainable state.
    private sealed record StateCounts(
        int TrainingHistory,
        int StructuredIdentities,
        int ExactEntries,
        int PhraseEntries,
        int WordEntries,
        int SurfaceWordEntries,
        int KnnEntries,
        bool HasStructuredTraining,
        string Version);

    // StateReceipt links the label of a state with its fingerprints and counters.
    private sealed record StateReceipt(
        string Label,
        string CanonicalSha256,
        string MemorySha256,
        string FrozenOtherSha256,
        StateCounts Counts);

    // Panel describes the frozen question panel.
    private sealed record Panel(
        string SourceLanguage,
        string TargetLanguage,
        string TopicDomain,
        IReadOnlyList<PanelCase> Cases);

    // PanelCase is one row of the panel.
    private sealed record PanelCase(string Id, string Bucket, string Source);
}
