using System.Text.Json;
using System.Text.Json.Nodes;

namespace P131;

// Read-only evidence consumer. This file never constructs, loads or calls a model.
public static class SavedEvidence
{
    public static int Verify(string input, string output, string repo, DateTimeOffset deadline)
    {
        Contract.Separate(input, output);
        Contract.Require(!Directory.Exists(output), "VERIFICATION_OUTPUT_EXISTS");
        Directory.CreateDirectory(output);
        var inventory = Contract.Inventory(input);
        var checks = new JsonArray();
        string report = "Измерение не принято: пакет доказательств не удалось полностью прочитать.";
        string? failure = null;
        bool readerComplete = false;
        try
        {
            var data = new DataSet(Path.Combine(input, "data"));
            var proof = Contract.Read<SourceProof>(Path.Combine(input, "source-proof.json"));
            var writer = Contract.Read<WriterReceipt>(Path.Combine(input, "writer.json"));
            var reader = Contract.Read<ReaderReceipt>(Path.Combine(input, "reader.json"));
            var wl = Contract.Read<RoleReceipt>(Path.Combine(input, "writer-ledger.json"));
            var rl = Contract.Read<RoleReceipt>(Path.Combine(input, "reader-ledger.json"));
            var raw = Contract.Read<RawRow[]>(Path.Combine(input, "raw-writer.json"))
                .Concat(Contract.Read<RawRow[]>(Path.Combine(input, "raw-reader.json"))).ToArray();
            var s0 = Contract.ReadNode(Path.Combine(input, "S0-source.json"));
            var expectedS0 = StateComparer.Apply(StateComparer.Cold(), data.Positive, "S0");
            var expected = StateComparer.Apply(s0, data.B, "B");
            var live = Contract.Read<StateEnvelope>(Path.Combine(input, "states", "B-live.json"));
            var restored = Contract.Read<StateEnvelope>(Path.Combine(input, "states", "B-reader.json"));
            string[] stateDifferences = StateComparer.Compare(expected, live, restored);
            readerComplete = rl.Completed && rl.Role == "reader" && reader.NoTraining;

            void Check(string id, Action evaluate)
            {
                try { evaluate(); checks.Add(new JsonObject { ["id"] = id, ["passed"] = true, ["reason"] = "PASS" }); }
                catch (Exception error) { checks.Add(new JsonObject { ["id"] = id, ["passed"] = false, ["reason"] = error.Message }); }
            }
            Check("SOURCE_BINDING", () =>
            {
                Provenance.Verify(proof, repo);
                Contract.Require(Contract.BoundIdentity(live.Identity, wl.HostSha, writer.BIdentity, proof.HostAssemblySha256)
                    && Contract.BoundIdentity(restored.Identity, rl.HostSha, reader.Identity, proof.HostAssemblySha256)
                    && wl.NativeSha == proof.NativeAssemblySha256 && rl.NativeSha == proof.NativeAssemblySha256, "STATE_OR_ASSEMBLY_BINDING");
            });
            Check("DATA_BINDING", () =>
            {
                var config = Contract.ReadNode(Path.Combine(input, "configuration.json"));
                Contract.Require(config["expectedExcluded"]!.Deserialize<string[]>()!.SequenceEqual(StateComparer.ExpectedExcluded)
                    && config["restoreExcluded"]!.Deserialize<string[]>()!.SequenceEqual(StateComparer.RestoreExcluded)
                    && config["panelIds"]!.Deserialize<string[]>()!.SequenceEqual(Contract.PanelIds)
                    && config["requiredGates"]!.Deserialize<string[]>()!.SequenceEqual(Contract.RequiredGates)
                    && Contract.String(config, "sourceHead") == Contract.Head, "FROZEN_CONFIGURATION");
                Contract.Require(Contract.FileHash(Path.Combine(input, "S0-source.json")) == writer.S0Sha, "S0_SOURCE_HASH");
            });
            Check("DOSE", () =>
            {
                VerifyLedger(input, wl); VerifyLedger(input, rl);
                Contract.Require(wl.Completed && wl.TrainCalls == (writer.Bootstrap ? 3 : 2)
                    && wl.Presentations == (writer.Bootstrap ? 16 : 8) && wl.FlowCalls == (writer.Bootstrap ? 108 : 100)
                    && wl.LoadCalls == 3 && wl.SaveCalls == (writer.Bootstrap ? 2 : 1)
                    && rl.TrainCalls == 0 && rl.Presentations == 0 && rl.FlowCalls == 20 && rl.LoadCalls == 1 && rl.SaveCalls == 0
                    && raw.Length == (writer.Bootstrap ? 128 : 120), "DOSE_MISMATCH");
            });
            Check("S0_QUALIFIED", () =>
            {
                var m = Contract.Read<StartManifest>(Path.Combine(input, "S0-manifest.json"));
                Contract.Require(m.Qualified && m.Lessons == 8 && m.CheckpointSha == writer.S0Sha
                    && m.PositiveSha == Contract.DataPins["positive.json"] && m.ClosureIdentity == proof.ClosureIdentity
                    && m.NativeSha == proof.NativeAssemblySha256 && m.Serializer == proof.Serializer && m.Model == proof.Model
                    && m.Schema == 1 && m.ExactKeySchema == 2 && writer.S0Qualified, "S0_MANIFEST");
                Contract.Require(StateComparer.Compare(expectedS0, StateComparer.Envelope(s0), StateComparer.Envelope(s0)).Length == 0, "S0_EXPECTATION");
                foreach (var arm in new[] { "A.before", "B.before", "C.before" })
                {
                    var p = raw.Where(x => x.Arm == arm && x.Group == "P").ToArray();
                    Contract.Require(p.Length == 8 && p.All(x => Scoring.Correct(x, data.Gold.Single(g => g.Id == x.Id))), "S0_POSITIVE_QUALIFICATION");
                }
            });
            Check("INITIAL_IDENTITIES", () =>
            {
                Contract.Require(writer.InitialIdentitiesEqual && writer.AUnchanged, "INITIAL_OR_A_RECEIPT");
                foreach (string name in new[] { "A-initial", "B-initial", "C-initial", "A-before-finished", "B-before-finished", "C-before-finished", "A-final" })
                {
                    var actual = Contract.Read<StateEnvelope>(Path.Combine(input, "states", name + ".json"));
                    Contract.Require(actual.Identity == writer.S0Identity && StateComparer.Compare(expectedS0, StateComparer.Envelope(s0), actual).Length == 0, "INITIAL_STATE/" + name);
                }
                foreach (var p in data.Panel)
                {
                    var rows = raw.Where(x => x.Id == p.Id && x.Arm.EndsWith(".before", StringComparison.Ordinal)).ToArray();
                    Contract.Require(rows.Length == 3 && rows.All(x => x.Actual == rows[0].Actual && x.Adapter == rows[0].Adapter
                        && x.Verdict == rows[0].Verdict && x.Confidence == rows[0].Confidence && x.StateIdentity == writer.S0Identity), "BEFORE_ANSWER_IDENTITY/" + p.Id);
                }
            });
            Check("TRAINING", () =>
            {
                Contract.Require(Contract.ExactIds(writer.Training.Select(x => x.Arm), writer.Bootstrap ? new[] { "S0", "B", "C" } : new[] { "B", "C" }), "TRAIN_IDS");
                foreach (var t in writer.Training)
                {
                    int n = t.Arm == "S0" ? 8 : 4;
                    Contract.Require(t.BatchId == $"P131-{t.Arm}-v1" && t.Presentations == n, "TRAIN_BATCH_DOSE");
                    var lessons = t.Arm == "S0" ? data.Positive : t.Arm == "B" ? data.B : data.C;
                    var batch = Contract.ReadNode(Path.Combine(input, "batches", t.Arm + ".json"));
                    VerifyBatch(batch, lessons, t.Arm);
                    if (t.Success) Contract.Require(t.RowsTrained == n && t.PromotedUnits.SequenceEqual(new[] { Contract.Owner })
                        && t.SourceDerivedStageCopies == 1 && t.SourceDerivedUnitUpdates == n, "TRAIN_SUCCESS_RECEIPT");
                    else Contract.Require(t.Arm == "C" && !string.IsNullOrWhiteSpace(t.ErrorCode) && t.Before == t.After, "UNLAWFUL_TRAIN_FAILURE");
                }
                var c = writer.Training.Single(x => x.Arm == "C");
                var cState = Contract.Read<StateEnvelope>(Path.Combine(input, "states", "C-live.json"));
                Contract.Require(StateComparer.Compare(c.Success ? StateComparer.Apply(s0, data.C, "C") : s0, cState, cState).Length == 0, "C_EXPECTATION");
            });
            Check("STATE_EXPECTATION", () =>
            {
                Contract.Require(StateComparer.Canonical(Contract.ReadNode(Path.Combine(input, "expected-B.json"))) == StateComparer.Canonical(expected), "EXPECTED_DOCUMENT_BINDING");
                Contract.Require(stateDifferences.Length == 0, string.Join("; ", stateDifferences));
            });
            Check("RESTORE", () =>
            {
                Contract.Require(reader.Pid == rl.Pid && reader.WriterPid == writer.Pid && wl.Pid == writer.Pid && reader.Pid != writer.Pid
                    && reader.StateEqual && reader.AnswersEqual && reader.NoTraining && reader.StateDifferences.Length == 0, "READER_RECEIPT");
                Contract.Require(Contract.FileHash(Path.Combine(input, "states", "B", "checkpoint.json")) == writer.BCheckpointSha
                    && reader.CheckpointSha == writer.BCheckpointSha && reader.Identity == live.Identity && restored.Identity == live.Identity, "CHECKPOINT_RESTORE_BINDING");
                Contract.Require(Scoring.RestoredAnswersEqual(raw.Where(x => x.Arm == "B.after").ToArray(), raw.Where(x => x.Arm == "B.restored").ToArray()), "ANSWER_RESTORE");
                Contract.Require(StateComparer.Identity(Contract.ReadNode(Path.Combine(input, "states", "B", "checkpoint.json"))) == live.Identity, "CHECKPOINT_PAYLOAD");
                foreach (var name in new[] { "B-after-finished", "B-reader-finished" })
                    Contract.Require(Contract.Read<StateEnvelope>(Path.Combine(input, "states", name + ".json")).Identity == live.Identity, "POST_FLOW_STATE/" + name);
            });
            Check("RAW_ROWS", () =>
            {
                string[] arms = writer.Bootstrap ? ["cold", "A.before", "B.before", "C.before", "B.after", "C.after", "B.restored"]
                    : ["A.before", "B.before", "C.before", "B.after", "C.after", "B.restored"];
                Contract.Require(Contract.ExactIds(raw.Select(x => x.Arm).Distinct(), arms), "RAW_ARMS");
                foreach (var arm in arms) Scoring.Validate(raw.Where(x => x.Arm == arm).ToArray(), arm, arm == "cold" ? data.Panel.Take(8).ToArray() : data.Panel);
                foreach (var row in raw)
                {
                    var state = row.Arm switch
                    {
                        "cold" => Contract.Read<StateEnvelope>(Path.Combine(input, "states", "cold.json")),
                        "B.after" => live, "B.restored" => restored,
                        "C.after" => Contract.Read<StateEnvelope>(Path.Combine(input, "states", "C-live.json")),
                        _ => StateComparer.Envelope(s0)
                    };
                    Contract.Require(row.StateIdentity == state.Identity, "ROW_STATE_IDENTITY");
                    bool member = StateComparer.EnRu(state.Payload)["topic_source_map"]!.AsArray().Any(x => Contract.String(x!, "topic_domain") == Contract.Topic && Contract.String(x!, "source") == row.Source);
                    Contract.Require(row.ExactMemoryAvailable == member, "ROW_EXACT_MEMBERSHIP");
                }
            });
            var controls = StateComparer.Controls(expected, live, restored);
            Check("CONTROLS", () => Contract.Require(controls.Count == 5 && controls.Values.All(x => x), "STATE_COMPARER_CONTROL"));
            Contract.Write(Path.Combine(output, "state-receipts.json"), new { live.Identity, readerIdentity = restored.Identity, expectedExcluded = StateComparer.ExpectedExcluded,
                restoreExcluded = StateComparer.RestoreExcluded, stateDifferences, controls });
            Contract.Write(Path.Combine(output, "comparator-controls.json"), controls);
            Contract.Write(Path.Combine(output, "raw.json"), raw);
            Contract.Write(Path.Combine(output, "metrics.json"), Scoring.Metrics(data, raw));
            var resources = Ledger(input, writer, wl, rl);
            Contract.Write(Path.Combine(output, "ledger.json"), resources);
            string control = !writer.Training.Single(x => x.Arm == "C").Success ? "NOT_PROVEN: lawful C rejection"
                : raw.Where(x => x.Arm == "B.after" && x.Group == "N").Any(b => raw.Single(c => c.Arm == "C.after" && c.Id == b.Id).Actual != b.Actual)
                    ? "назначенные targets изменили ответы на N; подробные actual сохранены" : "NOT_PROVEN: ответы B/C не различились";
            report = Scoring.Report(data, raw, Contract.FinalExit(checks, Contract.RequiredGates, readerComplete, true) == 0, control, resources);
        }
        catch (Exception e) { failure = e.ToString(); }
        bool unchanged = Contract.SameInventory(inventory, Contract.Inventory(input));
        if (!unchanged || DateTimeOffset.UtcNow >= deadline) failure ??= !unchanged ? "INPUT_WAS_MODIFIED" : "VERIFIER_DEADLINE";
        int exit = failure is null ? Contract.FinalExit(checks, Contract.RequiredGates, readerComplete, true) : 9;
        string status = exit == 0 ? "VALID" : "INVALID_MEASUREMENT";
        if (exit != 0) report = "Целостность измерения: INVALID_MEASUREMENT. Научный вывод не принят.\n\n" + report.Replace("Целостность измерения: VALID.", "Целостность измерения: INVALID_MEASUREMENT.", StringComparison.Ordinal)
            + "\n\nТехнические причины:\n" + (failure ?? checks.ToJsonString(Contract.Json));
        // All outputs are new and outside input. Success is returned only after all receipts exist.
        return Terminal.Complete(output, checks, readerComplete, true, failure, report, new { status, exitCode = exit, checks, requiredIds = Contract.RequiredGates,
            inputUnchanged = unchanged, inputInventory = inventory, error = failure, trainCalls = 0, flowCalls = 0, loadCalls = 0,
            verifierAssemblySha = Contract.FileHash(typeof(Program).Assembly.Location), deadline });
    }

    private static void VerifyLedger(string root, RoleReceipt ledger)
    {
        int Count(string op) => ledger.Operations.Count(x => x.Operation == op);
        Contract.Require(ledger.FlowCalls == Count("Flow") && ledger.TrainCalls == Count("TrainStructuredBatchAsync")
            && ledger.ExportCalls == Count("ExportCheckpoint") && ledger.SaveCalls == Count("SaveCheckpointAsync")
            && ledger.LoadCalls == Count("LoadCheckpointAsync"), "LEDGER_CALL_COUNTS");
        Contract.Require(Directory.GetFiles(Path.Combine(root, "calls"), ledger.Role + "-*-started.json").Length == ledger.Operations.Length, "UNFINISHED_NATIVE_CALL");
        for (int i = 0; i < ledger.Operations.Length; i++)
        {
            var observed = Contract.Read<OperationWindow>(Path.Combine(root, "calls", $"{ledger.Role}-{i:D4}-finished.json"));
            Contract.Require(observed == ledger.Operations[i] && observed.Outcome == "RETURNED"
                && double.IsFinite(observed.WallMs) && observed.WallMs >= 0 && double.IsFinite(observed.CpuMs) && observed.CpuMs >= 0
                && observed.AllocatedBytes >= 0 && observed.PeakWorkingSetBytes > 0, "CALL_WINDOW");
        }
    }
    private static void VerifyBatch(JsonNode batch, Lesson[] lessons, string arm)
    {
        Contract.Require(Contract.String(batch, "batchId") == $"P131-{arm}-v1" && Contract.String(batch, "domainTag") == "TranslationDomain", "BATCH_BINDING");
        var examples = batch["examples"]!.AsArray();
        Contract.Require(examples.Count == lessons.Length, "BATCH_SIZE");
        for (int i = 0; i < examples.Count; i++)
        {
            var e = examples[i]!; var l = lessons[i];
            var input = JsonNode.Parse(Contract.String(e, "inputJson"))!;
            var chosen = JsonNode.Parse(Contract.String(e, "chosenOutputJson"))!;
            var rejected = JsonNode.Parse(Contract.String(e, "rejectedOutputJson"))!;
            Contract.Require(Contract.String(e, "exampleId") == StateComparer.ExampleId(arm, i)
                && Contract.String(e, "unitId") == Contract.Owner && Contract.String(e, "sourceId") == "simulation"
                && Contract.String(e, "flowId") == "translation-routing-flow" && !e["heldOut"]!.GetValue<bool>()
                && Contract.String(e, "semanticSignature") == StateComparer.Signatures(l.Source)[0]
                && Contract.String(e, "rejectedType") == "synthetic_missing_translation"
                && Contract.String(input, "SourceText") == l.Source && Contract.String(input, "SourceLang") == "en"
                && Contract.String(input, "TopicDomain") == Contract.Topic && Contract.String(chosen, "Text") == l.Chosen
                && chosen["Confidence"]!.GetValue<double>() == .95 && chosen["WordMappings"] is null
                && Contract.String(rejected, "Text") == "[WRONG: missing action and object - not a translation]"
                && rejected["Confidence"]!.GetValue<double>() == .1, "BATCH_ROW_BINDING");
            var mappings = chosen["PhraseMappings"]!.AsArray();
            Contract.Require(mappings.Count == l.PhraseMappings.Length && mappings.Select((x, j) =>
                Contract.String(x!, "SourcePhrase") == l.PhraseMappings[j].SourcePhrase && Contract.String(x!, "TargetPhrase") == l.PhraseMappings[j].TargetPhrase).All(x => x), "BATCH_PHRASE_BINDING");
        }
    }
    private static object Ledger(string root, WriterReceipt w, RoleReceipt writer, RoleReceipt reader)
    {
        var all = writer.Operations.Concat(reader.Operations).ToArray();
        int? stages = w.Training.All(x => x.SourceDerivedStageCopies is not null) ? w.Training.Sum(x => x.SourceDerivedStageCopies!.Value) : null;
        int? updates = w.Training.All(x => x.SourceDerivedUnitUpdates is not null) ? w.Training.Sum(x => x.SourceDerivedUnitUpdates!.Value) : null;
        int explicitExports = writer.ExportCalls + reader.ExportCalls, saves = writer.SaveCalls + reader.SaveCalls, loads = writer.LoadCalls + reader.LoadCalls;
        return new
        {
            measured = new { train = writer.TrainCalls + reader.TrainCalls, presentations = writer.Presentations + reader.Presentations,
                flow = writer.FlowCalls + reader.FlowCalls, externalSave = saves, externalLoad = loads, explicitExportCheckpoint = explicitExports,
                operationWindows = all },
            sourceDerived = new
            {
                stageRuntimeCopies = stages, unitTrainOnExampleCalls = updates, internalMachineImportFromLoad = loads,
                internalMachineExportFromSave = saves, buildCheckpointCalls = stages + explicitExports + saves,
                nestedUnitExports = (stages + explicitExports + saves) * 9, nestedUnitImports = (stages + loads) * 9,
                knnAddPairTrainingCalls = updates * 3,
                exactKnnPhraseWritesFromSuccessfulLessons = w.Training.Where(x => x.Success).Sum(x => x.Arm == "S0" ? 48 : 20),
                modelForward = 0, modelBackward = 0,
                basis = "Machine StageRuntimeCopy683–701, BuildCheckpoint1197–1234, ApplyCheckpoint1328–1347: KNN+tokenizer+6executors+verifier=9; Executor Train458–518 exact1/KNN3/phrase2(S0)or1(B,C). Not instrumented internal counters."
            },
            checkpointBytes = new { s0 = new FileInfo(Path.Combine(root, "S0-source.json")).Length,
                b = new FileInfo(Path.Combine(root, "states", "B", "checkpoint.json")).Length },
            noWarmup = true, noAdditionalCalibration = true, bootstrap = w.Bootstrap,
            limits = "one total deadline; 20 minutes build/checks, 15 minutes post-build; no automatic retry"
        };
    }
    public static int CorruptCopy(string input, string output)
    {
        Contract.Separate(input, output);
        Contract.Require(!Directory.Exists(output), "CORRUPT_COPY_EXISTS");
        var before = Contract.Inventory(input);
        Directory.CreateDirectory(output);
        foreach (var file in Directory.EnumerateFiles(input, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(output, Path.GetRelativePath(input, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, false);
        }
        foreach (string name in new[] { "B-live", "B-reader" })
        {
            string path = Path.Combine(output, "states", name + ".json");
            var original = Contract.Read<StateEnvelope>(path);
            var changed = StateComparer.Envelope(StateComparer.Mutate(original.Payload, "knn"));
            // Only this newly created artificial copy may be changed; input is never written.
            File.WriteAllText(path, JsonSerializer.Serialize(changed, Contract.Json), new System.Text.UTF8Encoding(false));
        }
        Contract.Write(Path.Combine(output, "corruption.json"), new { mutation = "both actual KNN targets changed and canonical identities recomputed",
            expectedStage = "STATE_EXPECTATION", expectedReason = "EXPECTED_LIVE/knn_store", additionalTrain = 0, additionalFlow = 0, additionalLoad = 0 });
        Contract.Require(Contract.SameInventory(before, Contract.Inventory(input)), "CORRUPT_COPY_MODIFIED_INPUT");
        return 0;
    }
}
