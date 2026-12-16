using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

namespace P131;

public sealed record OperationWindow(string Operation, string Label, double WallMs, double CpuMs,
    long AllocatedBytes, long PeakWorkingSetBytes, string Outcome);
public sealed record TrainReceipt(string Arm, string BatchId, int Presentations, bool Success, string? ErrorCode,
    string? ErrorMessage, int? RowsTrained, string[] PromotedUnits, string Before, string After,
    JsonNode? NativeResult, int? SourceDerivedStageCopies, int? SourceDerivedUnitUpdates);
public sealed record RoleReceipt(string Role, int Pid, string StartUtc, string HostSha, string NativeSha,
    int TrainCalls, int Presentations, int FlowCalls, int SaveCalls, int LoadCalls, int ExportCalls,
    OperationWindow[] Operations, bool Completed, string? Error);
public sealed record WriterReceipt(bool Bootstrap, string S0Sha, string S0Identity, string BCheckpointSha,
    string BIdentity, bool S0Qualified, bool InitialIdentitiesEqual, bool AUnchanged, int Pid, TrainReceipt[] Training);
public sealed record ReaderReceipt(int WriterPid, int Pid, string CheckpointSha, string Identity, bool AnswersEqual,
    bool StateEqual, bool NoTraining, string[] StateDifferences);
public sealed record StartManifest(string CheckpointSha, string PositiveSha, string ClosureIdentity, string NativeSha,
    string Serializer, int Schema, int ExactKeySchema, string Model, string Origin, int Lessons, bool Qualified);

public static class Program
{
    private static readonly JsonSerializerOptions UnitJson = new() { Converters = { new JsonStringEnumConverter() } };
    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 5) { Console.Error.WriteLine("role root host-root repo deadline-utc [output-root]"); return 64; }
        string role = args[0], root = Path.GetFullPath(args[1]), host = Path.GetFullPath(args[2]), repo = Path.GetFullPath(args[3]);
        var deadline = DateTimeOffset.Parse(args[4], CultureInfo.InvariantCulture);
        try
        {
            Contract.Require(DateTimeOffset.UtcNow < deadline, "DEADLINE_BEFORE_ROLE");
            return role switch
            {
                "writer" => await Writer(root, host, repo, deadline),
                "reader" => await Reader(root, repo, deadline),
                "verify" => Verify(root, args[5], repo, deadline),
                "corrupt-copy" => Corrupt(root, args[5]),
                _ => throw new InvalidDataException("UNKNOWN_ROLE")
            };
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 9; }
    }

    private static async Task<int> Writer(string root, string host, string repo, DateTimeOffset deadline)
    {
        Contract.Require(!Directory.Exists(root), "WRITER_OUTPUT_EXISTS");
        Directory.CreateDirectory(root);
        var dataRoot = Path.Combine(root, "data");
        Directory.CreateDirectory(dataRoot);
        foreach (string file in Contract.DataPins.Keys) File.Copy(Path.Combine(host, "data", file), Path.Combine(dataRoot, file), false);
        var data = new DataSet(dataRoot);
        var proof = Provenance.Freeze(host, repo, Path.GetDirectoryName(root)!);
        Contract.Write(Path.Combine(root, "source-proof.json"), proof);
        Contract.Write(Path.Combine(root, "configuration.json"), new
        {
            experiment = Contract.Experiment, sourceHead = Contract.Head, direction = "EN_RU", topic = Contract.Topic,
            owner = Contract.Owner, dataPins = Contract.DataPins, panelIds = Contract.PanelIds,
            expectedExcluded = StateComparer.ExpectedExcluded, restoreExcluded = StateComparer.RestoreExcluded,
            requiredGates = Contract.RequiredGates, requiredChecks = Contract.RequiredChecks,
            totalMinutes = 35, buildAndChecksMinutes = 20, postBuildMinutes = 15,
            bootstrapBudget = new { train = 3, presentations = 16, flow = 128, save = 2, load = 4 },
            reuseBudget = new { train = 2, presentations = 8, flow = 120, save = 1, load = 4 },
            traceBoundary = "actual adapter_id only; exact membership separate; selected KNN neighbor/tier NOT_EXPOSED",
            expectedSignatures = "source-derived ASCII NOUN/UNKNOWN: SVO, SVO, SVO|NOUN...; checked against native tokenizer before Train",
            historyBounds = "batch order and all identity fields/multiplicity observable; identities are exported sorted by ExampleId/UnitId, insertion order not durable",
            nativeResources = "cpu_ms is TickCount wall; peak_ram_mb is managed heap; independent Process CPU/peak recorded separately"
        });
        var session = new Session(root, "writer", proof, deadline);
        try
        {
            // All three complete batches are frozen before the first Train call.
            var batches = new Dictionary<string, TranslationLearningBatch>
            {
                ["S0"] = Batch(data.Positive, "S0"), ["B"] = Batch(data.B, "B"), ["C"] = Batch(data.C, "C")
            };
            foreach (var b in batches) Contract.Write(Path.Combine(root, "batches", b.Key + ".json"), b.Value);
            string start = Path.Combine(host, "starts", "enru-positive-v1");
            string checkpoint = Path.Combine(start, "checkpoint.json"), manifest = Path.Combine(start, "manifest.json");
            bool bootstrap = !Directory.Exists(start);
            var training = new List<TrainReceipt>();
            var expectedS0 = StateComparer.Apply(StateComparer.Cold(), data.Positive, "S0");
            if (bootstrap)
            {
                Directory.CreateDirectory(start);
                var coldMachine = new TranslationMachine();
                var cold = session.Snapshot(coldMachine, "cold");
                Contract.Require(StateComparer.Compare(StateComparer.Cold(), cold, cold).Length == 0, "COLD_STATE_INVALID");
                await session.Evaluate(coldMachine, "cold", data.Panel.Take(8).ToArray(), cold.Identity);
                training.Add(await session.Train(coldMachine, batches["S0"], "S0", cold));
                Contract.Require(training[^1].Success, "BOOTSTRAP_TRAIN_FAILED");
                await session.Save(coldMachine, checkpoint, "S0");
            }
            else
            {
                Contract.Require(File.Exists(checkpoint) && File.Exists(manifest), "INCOMPLETE_EXISTING_S0_RETAINED_NO_RETRY");
                var m = Contract.Read<StartManifest>(manifest);
                Contract.Require(m.CheckpointSha == Contract.FileHash(checkpoint) && m.PositiveSha == Contract.DataPins["positive.json"]
                    && m.ClosureIdentity == proof.ClosureIdentity && m.NativeSha == proof.NativeAssemblySha256
                    && m.Serializer == proof.Serializer && m.Schema == 1 && m.ExactKeySchema == 2 && m.Lessons == 8
                    && m.Qualified && m.Model == proof.Model, "INCOMPATIBLE_S0_RETAINED_NO_RETRAIN");
            }
            string s0Sha = Contract.FileHash(checkpoint);
            File.Copy(checkpoint, Path.Combine(root, "S0-source.json"), false);
            var s0 = Contract.ReadNode(Path.Combine(root, "S0-source.json"));
            Contract.Require(StateComparer.Compare(expectedS0, StateComparer.Envelope(s0), StateComparer.Envelope(s0)).Length == 0, "S0_SOURCE_EXPECTATION");
            // Independent B expectation uses saved S0 plus the assigned lessons, never B.actual.
            var expectedB = StateComparer.Apply(s0, data.B, "B");
            Contract.Write(Path.Combine(root, "expected-B.json"), expectedB);
            Contract.Write(Path.Combine(root, "expected-S0.json"), expectedS0);
            var machines = new Dictionary<string, TranslationMachine>();
            var initial = new Dictionary<string, StateEnvelope>();
            foreach (string arm in new[] { "A", "B", "C" })
            {
                Contract.Require(Contract.FileHash(checkpoint) == s0Sha, "S0_BYTES_CHANGED");
                var machine = await session.Load(checkpoint, arm);
                machines.Add(arm, machine);
                var state = session.Snapshot(machine, arm + "-initial");
                initial.Add(arm, state);
                Contract.Require(StateComparer.Compare(expectedS0, StateComparer.Envelope(s0), state).Length == 0, "S0_LOAD_STATE/" + arm);
                var rows = await session.Evaluate(machine, arm + ".before", data.Panel, state.Identity);
                Contract.Require(rows.Where(x => x.Group == "P").All(x => Scoring.Correct(x, data.Gold.Single(g => g.Id == x.Id))), "S0_NOT_QUALIFIED/" + arm);
                var after = session.Snapshot(machine, arm + "-before-finished");
                Contract.Require(after.Identity == state.Identity, "BEFORE_FLOW_MUTATED_STATE/" + arm);
            }
            bool initialEqual = initial.Values.All(x => x.Identity == initial["A"].Identity);
            Contract.Require(initialEqual, "INITIAL_IDENTITIES");
            if (bootstrap)
                Contract.Write(manifest, new StartManifest(s0Sha, Contract.DataPins["positive.json"], proof.ClosureIdentity,
                    proof.NativeAssemblySha256, proof.Serializer, 1, 2, proof.Model, Contract.Experiment + "/" + Path.GetFileName(Path.GetDirectoryName(root)), 8, true));
            File.Copy(manifest, Path.Combine(root, "S0-manifest.json"), false);

            training.Add(await session.Train(machines["B"], batches["B"], "B", initial["B"]));
            Contract.Require(training[^1].Success, "B_TRAIN_FAILED");
            var bLive = session.Snapshot(machines["B"], "B-live");
            Contract.Require(StateComparer.Compare(expectedB, bLive, bLive).Length == 0, "B_INDEPENDENT_EXPECTATION");
            await session.Evaluate(machines["B"], "B.after", data.Panel, bLive.Identity);
            Contract.Require(session.Snapshot(machines["B"], "B-after-finished").Identity == bLive.Identity, "B_FLOW_MUTATED_STATE");

            training.Add(await session.Train(machines["C"], batches["C"], "C", initial["C"]));
            var cAfter = session.Snapshot(machines["C"], "C-live");
            var expectedC = training[^1].Success ? StateComparer.Apply(s0, data.C, "C") : s0;
            Contract.Require(StateComparer.Compare(expectedC, cAfter, cAfter).Length == 0, "C_STATE_INCONSISTENT_WITH_RECEIPT");
            await session.Evaluate(machines["C"], "C.after", data.Panel, cAfter.Identity);
            Contract.Require(session.Snapshot(machines["C"], "C-after-finished").Identity == cAfter.Identity, "C_FLOW_MUTATED_STATE");
            bool aUnchanged = session.Snapshot(machines["A"], "A-final").Identity == initial["A"].Identity;
            Contract.Require(aUnchanged, "A_MUTATED");
            string bPath = Path.Combine(Path.GetDirectoryName(root)!, "states", "B", "checkpoint.json");
            await session.Save(machines["B"], bPath, "B");
            Contract.Require(StateComparer.Identity(Contract.ReadNode(bPath)) == bLive.Identity, "SAVED_B_IDENTITY");
            Directory.CreateDirectory(Path.Combine(root, "states", "B"));
            File.Copy(bPath, Path.Combine(root, "states", "B", "checkpoint.json"), false);
            Provenance.Verify(proof, repo);
            Contract.Write(Path.Combine(root, "training-receipts.json"), training);
            Contract.Write(Path.Combine(root, "raw-writer.json"), session.Rows);
            Contract.Write(Path.Combine(root, "writer.json"), new WriterReceipt(bootstrap, s0Sha, initial["A"].Identity,
                Contract.FileHash(bPath), bLive.Identity, true, initialEqual, aUnchanged, Environment.ProcessId, training.ToArray()));
            session.Finish(true, null);
            return 0;
        }
        catch (Exception e) { session.Finish(false, e.ToString()); throw; }
    }

    private static async Task<int> Reader(string root, string repo, DateTimeOffset deadline)
    {
        var proof = Contract.Read<SourceProof>(Path.Combine(root, "source-proof.json"));
        Provenance.Verify(proof, repo);
        var writer = Contract.Read<WriterReceipt>(Path.Combine(root, "writer.json"));
        var data = new DataSet(Path.Combine(root, "data"));
        Contract.Require(writer.Pid != Environment.ProcessId, "READER_NOT_FRESH_PROCESS");
        var session = new Session(root, "reader", proof, deadline);
        try
        {
            string checkpoint = Path.Combine(Path.GetDirectoryName(root)!, "states", "B", "checkpoint.json");
            Contract.Require(Contract.FileHash(checkpoint) == writer.BCheckpointSha, "READER_CHECKPOINT_BYTES");
            var machine = await session.Load(checkpoint, "B.reader");
            var state = session.Snapshot(machine, "B-reader");
            var live = Contract.Read<StateEnvelope>(Path.Combine(root, "states", "B-live.json"));
            var expected = StateComparer.Apply(Contract.ReadNode(Path.Combine(root, "S0-source.json")), data.B, "B");
            string[] differences = StateComparer.Compare(expected, live, state);
            Contract.Require(differences.Length == 0, "RESTORED_STATE: " + string.Join(';', differences));
            var restored = await session.Evaluate(machine, "B.restored", data.Panel, state.Identity);
            var bAfter = Contract.Read<RawRow[]>(Path.Combine(root, "raw-writer.json")).Where(x => x.Arm == "B.after").ToArray();
            bool answersEqual = Scoring.RestoredAnswersEqual(bAfter, restored);
            bool unchanged = session.Snapshot(machine, "B-reader-finished").Identity == state.Identity;
            Contract.Require(answersEqual && unchanged, "RESTORE_PARITY");
            Provenance.Verify(proof, repo);
            Contract.Write(Path.Combine(root, "raw-reader.json"), restored);
            Contract.Write(Path.Combine(root, "reader.json"), new ReaderReceipt(writer.Pid, Environment.ProcessId,
                Contract.FileHash(checkpoint), state.Identity, answersEqual, differences.Length == 0, session.TrainCalls == 0, differences));
            session.Finish(true, null);
            return 0;
        }
        catch (Exception e) { session.Finish(false, e.ToString()); throw; }
    }

    private static TranslationLearningBatch Batch(Lesson[] lessons, string arm)
    {
        var tokenizer = new TranslationSemanticTokenizer();
        var examples = lessons.Select((l, i) =>
        {
            var tokens = tokenizer.Tokenize(l.Source, "en");
            Contract.Require(new[] { tokens.Signature, tokens.PrefixSignature, tokens.StructureSignature }.SequenceEqual(StateComparer.Signatures(l.Source)), "NATIVE_SIGNATURE_DIFFERS_FROM_EXPECTATION");
            return new TranslationLearningExample(StateComparer.ExampleId(arm, i), Contract.Owner, TranslationRoutingFlow.FlowId,
                JsonSerializer.Serialize(new ExecutorInput(l.Source, "en", Contract.Topic), UnitJson),
                JsonSerializer.Serialize(new ExecutorOutput(l.Chosen, .95, null, l.PhraseMappings.Select(m => new ExecutorPhraseMapping(m.SourcePhrase, m.TargetPhrase)).ToArray()), UnitJson),
                JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing action and object - not a translation]", .1, null), UnitJson),
                "synthetic_missing_translation", tokens.Signature, "simulation", false);
        }).ToArray();
        return new TranslationLearningBatch($"P131-{arm}-v1", TranslationMachine.DomainTag, examples, ["simulation"]);
    }

    private sealed class Session
    {
        private readonly string root, role;
        private readonly SourceProof proof;
        private readonly DateTimeOffset deadline;
        private readonly CancellationTokenSource cancellation;
        private readonly List<OperationWindow> operations = [];
        private readonly string start = DateTimeOffset.UtcNow.ToString("O");
        public readonly List<RawRow> Rows = [];
        public int TrainCalls, Presentations, FlowCalls, SaveCalls, LoadCalls, ExportCalls;
        public Session(string root, string role, SourceProof proof, DateTimeOffset deadline)
        {
            this.root = root; this.role = role; this.proof = proof; this.deadline = deadline;
            cancellation = new CancellationTokenSource(deadline - DateTimeOffset.UtcNow);
        }
        private void Budget() => Contract.Require(DateTimeOffset.UtcNow < deadline, "RUNTIME_DEADLINE");
        private async Task<T> Measure<T>(string operation, string label, Func<Task<T>> action)
        {
            Budget();
            // The started receipt survives termination during the native call.
            int index = operations.Count;
            Contract.Write(Path.Combine(root, "calls", $"{role}-{index:D4}-started.json"), new { operation, label, pid = Environment.ProcessId, utc = DateTimeOffset.UtcNow, deadline });
            using var process = Process.GetCurrentProcess();
            var cpu = process.TotalProcessorTime;
            long allocated = GC.GetTotalAllocatedBytes(true);
            var watch = Stopwatch.StartNew();
            string outcome = "THREW";
            Exception? originalError = null;
            try { var value = await action(); outcome = "RETURNED"; return value; }
            catch (Exception error) { originalError = error; throw; }
            finally
            {
                try
                {
                    process.Refresh();
                    var window = new OperationWindow(operation, label, watch.Elapsed.TotalMilliseconds,
                        (process.TotalProcessorTime - cpu).TotalMilliseconds, GC.GetTotalAllocatedBytes(true) - allocated,
                        process.PeakWorkingSet64, outcome);
                    operations.Add(window);
                    Contract.Write(Path.Combine(root, "calls", $"{role}-{index:D4}-finished.json"), window);
                }
                catch (Exception cleanup) when (originalError is not null) { Console.Error.WriteLine("Receipt failure after original native error: " + cleanup); }
            }
        }
        public StateEnvelope Snapshot(TranslationMachine machine, string label)
        {
            var value = Measure("ExportCheckpoint", label, () =>
            {
                ExportCalls++;
                var exported = machine.ExportCheckpoint();
                Contract.Require(exported.IsSuccess && exported.Value is not null, "EXPORT_FAILED: " + exported.ErrorMessage);
                return Task.FromResult(StateComparer.Envelope(JsonSerializer.SerializeToNode(exported.Value, TranslationCheckpointJsonOptions.Standard)!));
            }).GetAwaiter().GetResult();
            Contract.Write(Path.Combine(root, "states", label + ".json"), value);
            return value;
        }
        public async Task<TranslationMachine> Load(string path, string label)
        {
            var loaded = await Measure("LoadCheckpointAsync", label, async () =>
            {
                LoadCalls++;
                return await TranslationMachine.LoadCheckpointAsync(path, cancellation.Token);
            });
            Contract.Require(loaded.IsSuccess, "LOAD_FAILED: " + loaded.ErrorCode + ": " + loaded.ErrorMessage);
            return loaded.Value!.Machine;
        }
        public async Task Save(TranslationMachine machine, string path, string label)
        {
            Contract.Require(!File.Exists(path), "SAVE_WOULD_OVERWRITE");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var saved = await Measure("SaveCheckpointAsync", label, async () =>
            {
                SaveCalls++;
                return await machine.SaveCheckpointAsync(path, ct: cancellation.Token);
            });
            Contract.Require(saved.IsSuccess, "SAVE_FAILED: " + saved.ErrorMessage);
        }
        public async Task<TrainReceipt> Train(TranslationMachine machine, TranslationLearningBatch batch, string arm, StateEnvelope before)
        {
            Contract.Require(role == "writer" && arm is "S0" or "B" or "C", "TRAIN_AUTHORITY");
            Contract.Require(!operations.Any(x => x.Operation == "TrainStructuredBatchAsync" && x.Label == arm), "REPEAT_TRAIN_FORBIDDEN");
            var result = await Measure("TrainStructuredBatchAsync", arm, async () =>
            {
                TrainCalls++; Presentations += batch.Examples.Count;
                return await machine.TrainStructuredBatchAsync(batch, cancellation.Token, machine.CurrentStateVersion);
            });
            var after = Snapshot(machine, arm + "-train-returned");
            bool preflightRefusal = result.ErrorCode is "BATCH_REQUIRED" or "BATCH_EMPTY" or "BATCH_ROW_UNREADABLE"
                or "BATCH_ROW_CHOSEN_OUTPUT_NOT_OBJECT" or "TRANSLATION_SEMANTIC_KEY_COLLISION" or "BATCH_ROW_KEY_SCHEMA_VERSION_MISMATCH";
            var receipt = new TrainReceipt(arm, batch.BatchId, batch.Examples.Count, result.IsSuccess,
                result.ErrorCode, result.ErrorMessage, result.Value?.RowsTrained, result.Value?.PromotedUnitIds.ToArray() ?? [],
                before.Identity, after.Identity, result.Value is null ? null : JsonSerializer.SerializeToNode(result.Value, Contract.Json),
                result.IsSuccess ? 1 : preflightRefusal ? 0 : null,
                result.IsSuccess ? batch.Examples.Count : preflightRefusal ? 0 : null);
            Contract.Write(Path.Combine(root, "training", arm + ".json"), receipt);
            if (result.IsSuccess)
                Contract.Require(result.Value!.RowsTrained == batch.Examples.Count
                    && result.Value.PromotedUnitIds.SequenceEqual(new[] { Contract.Owner }), "TRAIN_NATIVE_RECEIPT");
            else Contract.Require(!string.IsNullOrWhiteSpace(result.ErrorCode) && before.Identity == after.Identity, "REFUSAL_NOT_ATOMIC");
            return receipt;
        }
        public async Task<RawRow[]> Evaluate(TranslationMachine machine, string arm, PanelCase[] panel, string stateIdentity)
        {
            Budget();
            var orchestrator = await machine.GetOrchestratorAsync(cancellation.Token);
            Contract.Require(orchestrator.IsSuccess, "ORCHESTRATOR_FAILED");
            // Read the already-recorded snapshot for membership. This is observation, not an extra inference call.
            var state = Directory.GetFiles(Path.Combine(root, "states"), "*.json")
                .Select(Contract.Read<StateEnvelope>).First(x => x.Identity == stateIdentity);
            var exact = StateComparer.EnRu(state.Payload)["topic_source_map"]!.AsArray();
            var output = new List<RawRow>();
            foreach (var item in panel)
            {
                var request = new LogicalOrchestratorRequest($"P131-{arm}-{item.Id}", TranslationRoutingFlow.ScenarioId,
                    item.Source, new LogicalExecutionFlags(), new Dictionary<string, object>
                    { ["source_language"] = "en", ["target_language"] = "ru", ["topic_domain"] = Contract.Topic });
                var result = await Measure("Flow", arm + "/" + item.Id, async () => { FlowCalls++; return await orchestrator.Value!.RunAsync(request, cancellation.Token); });
                Contract.Write(Path.Combine(root, "native-flow", arm + "-" + item.Id + ".json"), result);
                Contract.Require(result.IsSuccess && result.Value?.FlowResult is not null && result.Value.FinalHumanResult is not null, "FLOW_INCOMPLETE/" + item.Id);
                var flow = result.Value!.FlowResult!;
                string adapter = flow.Metrics["adapter_id"];
                double confidence = Scoring.ParseNativeConfidence(flow.Metrics.GetValueOrDefault("confidence"));
                bool refusal = adapter.StartsWith("bootstrap-", StringComparison.Ordinal) || result.Value.OverallVerdict != "TRANSLATED";
                var row = new RawRow(arm, item.Id, item.Group, item.Source, result.Value.FinalHumanResult, refusal,
                    confidence, result.Value.OverallVerdict, result.Value.SelectedFlowId, adapter, stateIdentity,
                    long.Parse(flow.Metrics[TranslationMachine.StateVersionMetricKey], CultureInfo.InvariantCulture),
                    exact.Any(x => Contract.String(x!, "source") == item.Source && Contract.String(x!, "topic_domain") == Contract.Topic),
                    "adapter_id:" + adapter + "; neighbor/tier NOT_EXPOSED", new(flow.Metrics, StringComparer.Ordinal), flow.Warnings.ToArray(), operations[^1].WallMs);
                output.Add(row); Rows.Add(row);
                Contract.Write(Path.Combine(root, "rows", arm + "-" + item.Id + ".json"), row);
            }
            Scoring.Validate(output.ToArray(), arm, panel);
            return output.ToArray();
        }
        public void Finish(bool completed, string? error)
        {
            try
            {
                Contract.Write(Path.Combine(root, role + "-ledger.json"), new RoleReceipt(role, Environment.ProcessId, start,
                    proof.HostAssemblySha256, proof.NativeAssemblySha256, TrainCalls, Presentations, FlowCalls, SaveCalls, LoadCalls, ExportCalls,
                    operations.ToArray(), completed, error));
            }
            catch (Exception cleanup) when (error is not null) { Console.Error.WriteLine("Ledger failure after original error: " + cleanup); }
            cancellation.Dispose();
        }
    }

    // The saved-only verifier is implemented separately; neither branch creates a TranslationMachine.
    private static int Verify(string root, string output, string repo, DateTimeOffset deadline) => SavedEvidence.Verify(root, output, repo, deadline);
    private static int Corrupt(string root, string output) => SavedEvidence.CorruptCopy(root, output);
}
