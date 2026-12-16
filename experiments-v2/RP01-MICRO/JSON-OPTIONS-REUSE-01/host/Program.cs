using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// Isolated source-copy executable. No gold, external model, product writer or cold load.
internal static class Program
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    static string Root = "", Arm = "", Out = "";
    static readonly List<object> Raw = new();
    static readonly List<object> States = new();

    static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || (args[1] != "A" && args[1] != "B")) return 64;
        Root = Path.GetFullPath(args[0]); Arm = args[1];
        Out = Path.Combine(Root, "result", Arm);
        // Existing result directory is preserved, even after failed preflight.
        if (Directory.Exists(Out)) { Console.Error.WriteLine("BLOCKED_EXISTING_OUTPUT"); return 73; }
        Directory.CreateDirectory(Out);
        using var armClaim = new FileStream(Path.Combine(Out, "arm.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var processClock = Stopwatch.StartNew();
        try
        {
            var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "manifest.json")))!;
            Save("provenance.json", CheckProvenance(manifest));
            var batch = JsonSerializer.Deserialize<TranslationLearningBatch>(
                File.ReadAllText(Path.Combine(Root, "data", "training-batch-B.json")), Json)!;
            var panel = JsonSerializer.Deserialize<Panel>(
                File.ReadAllText(Path.Combine(Root, "data", "eval-inputs.json")), Json)!;
            if (batch.Examples.Count != 8 || batch.Examples.Any(e => e.HeldOut || e.UnitId != "executor-en_ru") ||
                panel.Cases.Count != 24)
                throw new InvalidOperationException("Frozen data contract mismatch");
            Save("environment.json", new {
                Arm, runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                pid = Environment.ProcessId, executorModel = "session default; no override",
                runtimeModelAttestation = "NOT_AVAILABLE", externalModelCalls = 0,
                sourceCommit = manifest["sourceCommit"]!.GetValue<string>()
            });
            var machine = new TranslationMachine();
            await Snapshot(machine, "initial");
            await Evaluate(machine, "before", panel);
            await Snapshot(machine, "before");

            using var process = Process.GetCurrentProcess();
            process.Refresh();
            var cpu0 = process.TotalProcessorTime;
            int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
            int thread0 = Environment.CurrentManagedThreadId;
            long threadBytes0 = GC.GetAllocatedBytesForCurrentThread();
            long processBytes0 = GC.GetTotalAllocatedBytes(true);
            long started = Stopwatch.GetTimestamp();
            var pending = machine.TrainStructuredBatchAsync(batch);
            if (!pending.IsCompleted)
                throw new InvalidOperationException("Pinned synchronous training contract changed");
            var result = pending.GetAwaiter().GetResult();
            long ended = Stopwatch.GetTimestamp();
            long threadBytes1 = GC.GetAllocatedBytesForCurrentThread();
            long processBytes1 = GC.GetTotalAllocatedBytes(true);
            int thread1 = Environment.CurrentManagedThreadId;
            process.Refresh();
            var cpu1 = process.TotalProcessorTime;
            Save("training.json", new {
                arm = Arm, result, memoryTrainingCalls = 1, rowsSubmitted = 8, neuralUpdates = 0,
                trainingThreadAllocatedBytes = threadBytes1 - threadBytes0,
                trainingProcessAllocatedBytes = processBytes1 - processBytes0,
                trainingWallMs = (ended - started) * 1000.0 / Stopwatch.Frequency,
                trainingCpuMs = (cpu1 - cpu0).TotalMilliseconds,
                gc0 = GC.CollectionCount(0) - gc0, gc1 = GC.CollectionCount(1) - gc1,
                gc2 = GC.CollectionCount(2) - gc2,
                sameManagedThread = thread0 == thread1, thread0, thread1,
                optionsFirstUse = "Included in this measured training call; nested B cctor is not warmed.",
                scope = "Exactly one actual TrainStructuredBatchAsync; data read, construction, outputs, snapshots outside."
            });
            if (!result.IsSuccess || result.Value!.RowsTrained != 8 ||
                !result.Value.PromotedUnitIds.SequenceEqual(new[] { "executor-en_ru" }) || thread0 != thread1)
                throw new InvalidOperationException("Training receipt invalid for the bounded comparison");

            Save("runtime-bindings-after-training.json", VerifyRuntimeBindings(manifest));

            await Snapshot(machine, "trained");
            await Evaluate(machine, "after", panel);
            await Snapshot(machine, "after");
            Save("runtime-bindings-after-evaluation.json", VerifyRuntimeBindings(manifest));
            process.Refresh();
            Save("completion.json", new {
                status = "EXECUTED_SOURCE_COPY_NATIVE_MEMORY_AND_ORDINARY_FLOW",
                arm = Arm, ordinaryFlowCalls = Raw.Count, memoryTrainingCalls = 1, lessons = 8,
                neuralUpdates = 0, coldLoads = 0, harnessWallMs = processClock.Elapsed.TotalMilliseconds,
                processLifetimeAllocatedBytes = GC.GetTotalAllocatedBytes(true),
                processPeakWorkingSetBytes = process.PeakWorkingSet64,
                costLimits = "Process counters only; no whole-computer RAM/GPU/AI tokens; no causal wall-time attribution."
            });
            return 0;
        }
        catch (Exception ex)
        {
            Save("failure.json", new {
                status = "BLOCKED_OR_FAILED_PARTIAL", error = ex.ToString(), savedOrdinaryOutputs = Raw.Count,
                trainingReceiptExists = File.Exists(Path.Combine(Out, "training.json")),
                retry = "None; preserve all artifacts and follow registry NEXT."
            });
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    static async Task Evaluate(TranslationMachine machine, string phase, Panel panel)
    {
        var or = await machine.GetOrchestratorAsync();
        if (!or.IsSuccess) throw new InvalidOperationException(or.ErrorMessage);
        foreach (var item in panel.Cases)
        {
            var request = new LogicalOrchestratorRequest(
                $"JSON-OPTIONS-REUSE-01-{Arm}-{phase}-{item.Id}", TranslationRoutingFlow.ScenarioId,
                item.Source, new LogicalExecutionFlags(), new Dictionary<string, object> {
                    ["source_language"] = panel.SourceLanguage, ["target_language"] = panel.TargetLanguage,
                    ["topic_domain"] = panel.TopicDomain
                });
            var t = Stopwatch.StartNew();
            var result = await or.Value!.RunAsync(request);
            t.Stop();
            var flow = result.Value?.FlowResult;
            Raw.Add(new {
                arm = Arm, phase, item.Id, item.Bucket, item.Source,
                success = result.IsSuccess, error = result.ErrorMessage, errorCode = result.ErrorCode,
                actual = result.Value?.FinalHumanResult, verdict = result.Value?.OverallVerdict,
                selectedFlow = result.Value?.SelectedFlowId, adapterId = flow?.Metrics.GetValueOrDefault("adapter_id"),
                metrics = flow?.Metrics, warnings = flow?.Warnings, elapsedMs = t.Elapsed.TotalMilliseconds,
                selectedTrainingIds = "NOT_EXPOSED_BY_ORDINARY_FLOW"
            });
        }
        Save("raw-outputs.json", Raw);
    }

    static async Task Snapshot(TranslationMachine machine, string label)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess) throw new InvalidOperationException(exported.ErrorMessage);
        var state = exported.Value!;
        var path = Path.Combine(Out, label + ".checkpoint.json");
        var saved = await machine.SaveCheckpointAsync(path);
        if (!saved.IsSuccess) throw new InvalidOperationException(saved.ErrorMessage);
        var canonical = state with {
            ExportedAtUtc = DateTimeOffset.UnixEpoch,
            TrainingHistory = state.TrainingHistory.Select(h => h with { CpuMs = 0, PeakRamMb = 0, ElapsedMs = 0 }).ToArray()
        };
        var executor = state.Executors.Single(e => e.Direction == TranslationDirection.EN_RU);
        var frozen = new {
            state.SemanticTokenizer, state.QualityVerifier,
            otherExecutors = state.Executors.Where(e => e.Direction != TranslationDirection.EN_RU).ToArray()
        };
        States.Add(new {
            label, canonicalSha256 = Hash(JsonSerializer.SerializeToUtf8Bytes(canonical, Json)),
            memorySha256 = Hash(JsonSerializer.SerializeToUtf8Bytes(new { executor, state.KnnStore }, Json)),
            frozenNonExecutorSha256 = Hash(JsonSerializer.SerializeToUtf8Bytes(frozen, Json)),
            state.Version, state.HasStructuredTraining, exact = executor.ExactSourceMap.Count,
            phrases = executor.PhraseMap.Count, words = executor.WordMap.Count, surfaceWords = executor.SurfaceWordMap.Count,
            knnTriples = state.KnnStore.Entries.Count, identities = state.StructuredTrainingIdentities?.Count ?? 0,
            history = state.TrainingHistory.Count, checkpointSha256 = Hash(File.ReadAllBytes(path)),
            checkpointBytes = new FileInfo(path).Length,
            canonicalExclusions = "ExportedAtUtc; TrainingHistory[].CpuMs/PeakRamMb/ElapsedMs only"
        });
        Save("state-receipts.json", States);
    }

    static object CheckProvenance(JsonNode manifest)
    {
        if (typeof(TranslationMachine).Assembly.GetName().Name != "JsonOptions" + Arm)
            throw new InvalidOperationException("Wrong executable/arm identity");
        foreach (var entry in manifest["hostFiles"]!.AsArray())
        {
            var p = Path.Combine(Root, entry!["path"]!.GetValue<string>());
            if (Hash(File.ReadAllBytes(p)) != entry["sha256"]!.GetValue<string>())
                throw new InvalidOperationException("Authored host file changed: " + p);
        }
        foreach (var entry in manifest["nativeFiles"]!.AsArray())
        {
            var p = Path.Combine(Root, "deps", entry!["name"]!.GetValue<string>());
            if (Hash(File.ReadAllBytes(p)) != entry["sha256"]!.GetValue<string>())
                throw new InvalidOperationException("BLOCKED_ENVIRONMENT: native dependency changed: " + p);
        }
        foreach (var entry in manifest["dataFiles"]!.AsArray())
        {
            var name = entry!["name"]!.GetValue<string>();
            // Gold/rubric and scorer are validated by compare.py after native outputs.
            if (name != "training-batch-B.json" && name != "eval-inputs.json") continue;
            var p = Path.Combine(Root, "data", name);
            if (Hash(File.ReadAllBytes(p)) != entry["sha256"]!.GetValue<string>())
                throw new InvalidOperationException("Frozen input changed: " + p);
        }
        var dll = Path.Combine(Root, "deps", "27.TranslationDomain.dll");
        var pdb = Path.Combine(Root, "deps", "27.TranslationDomain.pdb");
        using var pe = new PEReader(File.OpenRead(dll));
        var debug = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(debug);
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var reader = provider.GetMetadataReader();
        var id = new BlobContentId(reader.DebugMetadataHeader!.Id);
        if (cv.Guid != id.Guid || debug.Stamp != id.Stamp || cv.Age != 1)
            throw new InvalidOperationException("BLOCKED_ENVIRONMENT: existing native DLL/PDB identity mismatch");
        foreach (var entry in manifest["sourceFiles"]!.AsArray())
        {
            var relative = entry!["path"]!.GetValue<string>();
            var name = entry["name"]!.GetValue<string>();
            var bytes = File.ReadAllBytes(Path.Combine(Root, "A", "src", name));
            if (Hash(bytes) != entry["sha256"]!.GetValue<string>())
                throw new InvalidOperationException("Baseline source copy changed: " + name);
            var doc = reader.Documents.Select(h => reader.GetDocument(h)).Single(d =>
                reader.GetString(d.Name).Replace('\\', '/').EndsWith(relative, StringComparison.OrdinalIgnoreCase));
            var algorithm = reader.GetGuid(doc.HashAlgorithm);
            var actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes) :
                algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) :
                throw new InvalidOperationException("Unsupported PDB checksum");
            if (!actual.SequenceEqual(reader.GetBlobBytes(doc.Hash)))
                throw new InvalidOperationException("BLOCKED_ENVIRONMENT: no source-verified native DLL: " + relative);
            var ownBytes = File.ReadAllBytes(Path.Combine(Root, Arm, "src", name));
            var expected = Arm == "B" && name == "TranslationTrainedUnits.cs"
                ? manifest["candidateSourceSha256"]!.GetValue<string>() : entry["sha256"]!.GetValue<string>();
            if (Hash(ownBytes) != expected)
                throw new InvalidOperationException("Experimental source changed: " + name);
        }
        var experimentalDll = typeof(TranslationMachine).Assembly.Location;
        var experimentalPdb = Path.ChangeExtension(experimentalDll, ".pdb");
        using var ownPe = new PEReader(File.OpenRead(experimentalDll));
        var ownDebug = ownPe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var ownCv = ownPe.ReadCodeViewDebugDirectoryData(ownDebug);
        using var ownProvider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(experimentalPdb));
        var ownReader = ownProvider.GetMetadataReader();
        var ownId = new BlobContentId(ownReader.DebugMetadataHeader!.Id);
        if (ownCv.Guid != ownId.Guid || ownDebug.Stamp != ownId.Stamp || ownCv.Age != 1)
            throw new InvalidOperationException("Experimental DLL/PDB identity mismatch");
        var ownSources = manifest["sourceFiles"]!.AsArray().Select(e =>
            Path.Combine(Root, Arm, "src", e!["name"]!.GetValue<string>())).Append(Path.Combine(Root, "Program.cs"));
        foreach (var source in ownSources)
        {
            var normalized = Path.GetFullPath(source).Replace('\\', '/');
            var doc = ownReader.Documents.Select(h => ownReader.GetDocument(h)).Single(d =>
                ownReader.GetString(d.Name).Replace('\\', '/').Equals(normalized, StringComparison.OrdinalIgnoreCase));
            var algorithm = ownReader.GetGuid(doc.HashAlgorithm);
            var bytes = File.ReadAllBytes(source);
            var actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes) :
                algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) :
                throw new InvalidOperationException("Unsupported experimental PDB checksum");
            if (!actual.SequenceEqual(ownReader.GetBlobBytes(doc.Hash)))
                throw new InvalidOperationException("Experimental source/PDB mismatch: " + source);
        }
        return new {
            sourceCommit = manifest["sourceCommit"]!.GetValue<string>(),
            baselineDllSha256 = Hash(File.ReadAllBytes(dll)), baselinePdbSha256 = Hash(File.ReadAllBytes(pdb)),
            sourcePdbFilesVerified = 9, dependencySourceCoverage = "NOT_FULLY_VERIFIED; exact copied DLL hashes recorded",
            experimentalAssembly = experimentalDll,
            experimentalAssemblySha256 = Hash(File.ReadAllBytes(experimentalDll)),
            experimentalPdbSha256 = Hash(File.ReadAllBytes(experimentalPdb)),
            experimentalSourcePdbFilesVerified = 10,
            runtimeBindings = VerifyRuntimeBindings(manifest),
            loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0)
                .Select(a => new { a.FullName, a.Location, sha256 = Hash(File.ReadAllBytes(a.Location)) }).ToArray()
        };
    }
    static object VerifyRuntimeBindings(JsonNode manifest)
    {
        var expected = manifest["nativeFiles"]!.AsArray()
            .Where(e => e!["name"]!.GetValue<string>().EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(e => e!["name"]!.GetValue<string>(), e => e!["sha256"]!.GetValue<string>(), StringComparer.OrdinalIgnoreCase);
        var copies = new List<object>();
        foreach (var (name, digest) in expected)
        {
            if (name == "27.TranslationDomain.dll") continue;
            var path = Path.Combine(AppContext.BaseDirectory, name);
            if (!File.Exists(path) || Hash(File.ReadAllBytes(path)) != digest)
                throw new InvalidOperationException("Runtime bin dependency differs/missing: " + path);
            copies.Add(new { name, path, sha256 = digest });
        }
        var loaded = new List<object>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic))
        {
            var name = assembly.GetName().Name + ".dll";
            if (name == "27.TranslationDomain.dll")
                throw new InvalidOperationException("Excluded production Translation assembly was loaded");
            if (!expected.TryGetValue(name, out var digest)) continue;
            if (assembly.Location.Length == 0 || Hash(File.ReadAllBytes(assembly.Location)) != digest)
                throw new InvalidOperationException("Actual loaded dependency differs: " + name);
            loaded.Add(new { name, path = assembly.Location, sha256 = digest });
        }
        return new { copiedRuntimeFiles = copies, verifiedLoadedAssemblies = loaded,
            scope = "Before TRAIN and after TRAIN/evaluation; all checks outside measured training window" };
    }
    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Save(string name, object value) =>
        File.WriteAllText(Path.Combine(Out, name), JsonSerializer.Serialize(value, Json));
    sealed record Panel(string SourceLanguage, string TargetLanguage, string TopicDomain, IReadOnlyList<Case> Cases);
    sealed record Case(string Id, string Bucket, string Source);
}


