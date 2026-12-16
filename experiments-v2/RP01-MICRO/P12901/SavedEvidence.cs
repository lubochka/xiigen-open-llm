// A consumer of the saved facts. There is no Train, no Load of a machine and no Flow here.
// The honest kit and the address corruptions pass ONE and the same predicate.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using TranslationDomain;
namespace P12901Experiment;

internal static class SavedEvidence
{
    internal static int RigCheck()
    {
        var a = new TranslationLearningExample("a", "executor-en_ru", "f", "{}", "{}", "{}", "r", "s", "src", false);
        var b = a with { ExampleId = "b", HeldOut = true };
        var rows = new ObservedRows("pure-rig-check", new[] { a, b });
        Evidence.Require(rows.Count == 2 && ReferenceEquals(rows[0], a) && ReferenceEquals(rows[1], b) &&
            rows.SequenceEqual(new[] { a, b }) && rows.Completed == 0, "TRANSPARENT_COLLECTION_FAILED");
        Evidence.Require(ExperimentalHeldOutAdmission.DescribeUnreadableJson("{") is not null &&
            ExperimentalHeldOutAdmission.DescribeUnreadableJson("{\"Text\":\"открой файл\"}") is null, "PREFLIGHT_PURE_CHECK_FAILED");
        Evidence.Write("rigcheck.json", new { passed = true, count_index_order_identity = true, uncalled_native_iterations = rows.Completed,
            malformed_rejected = true, corrected_accepted = true, train = 0, flow = 0, native_load = 0 });
        return 0;
    }
    static readonly string[] Stages = ["S0", "A-pre", "A-failure", "A-final", "B-pre", "B-failure", "B-final"];
    static readonly string[] Calls = ["base", "A-malformed", "A-corrected", "B-malformed", "B-corrected"];

    internal static int Run()
    {
        var files = Directory.GetFiles(Evidence.Root).ToDictionary(Path.GetFileName, File.ReadAllBytes)!;
        var controls = new List<object>();
        var positive = Validate(files!);
        controls.Add(new { name = "honest-full-package", expected_accept = true, accepted = positive.Count == 0, problems = positive });
        void Mutant(string name, Action<Dictionary<string, byte[]>> change)
        {
            var copy = files.ToDictionary(x => x.Key!, x => x.Value.ToArray()); change(copy);
            var failures = Validate(copy);
            controls.Add(new { name, expected_accept = false, accepted = failures.Count == 0, problems = failures });
        }
        void Edit(Dictionary<string, byte[]> f, string name, Action<JsonNode> change)
        { var n = Parse(f[name]); change(n); f[name] = Evidence.Bytes(n); }
        Mutant("missing-immediate-poststate", f => f.Remove("A-failure.state.json"));
        Mutant("missing-final-checkpoint", f => f.Remove("A.checkpoint.json"));
        Mutant("same-count-wrong-target", f => Edit(f, "A-final.state.json", n =>
            n["executors"]!.AsArray().Single(x => x!["direction"]!.GetValue<string>() == "EN_RU")!["topic_source_map"]![0]!["target"] = "неверно"));
        Mutant("mandatory-atomicity-false", f => Edit(f, "A-atomicity.json", n => n["same_state"] = false));
        Mutant("producer-nonzero", f => Edit(f, "process-producer.json", n => n["exit_code"] = 9));
        Mutant("child-nonzero", f => Edit(f, "process-child.json", n => n["exit_code"] = 9));
        Mutant("missing-counter-key", f => Edit(f, "counters-producer.json", n => n.AsObject().Remove("completed_training_iterations")));
        Mutant("same-count-wrong-panel-id", f => Edit(f, "answers-child.json", n => n[0]!["row_id"] = "wrong"));
        Mutant("nonfinite-confidence", f => Edit(f, "answers-child.json", n => n[0]!["confidence"] = "NaN"));
        Mutant("bom-changes-checkpoint-bytes", f => f["A.checkpoint.json"] = new byte[] { 239, 187, 191 }.Concat(f["A.checkpoint.json"]).ToArray());
        var nodes = JsonSerializer.SerializeToNode(controls, Evidence.Json)!.AsArray();
        var passed = nodes.All(n => n!["accepted"]!.GetValue<bool>() == n["expected_accept"]!.GetValue<bool>());
        Evidence.Write("validation.json", new { accepted = positive.Count == 0 && passed, positive_problems = positive,
            controls_passed = passed, controls, additional_train = 0, additional_flow = 0, additional_native_load = 0,
            claim = "saved evidence reanalysis; not another scientific run" });
        Console.WriteLine($"Saved evidence accepted={positive.Count == 0}; addressed controls={passed}");
        return positive.Count == 0 && passed ? 0 : 9;
    }
    static JsonNode Parse(byte[] bytes) => JsonNode.Parse(bytes)!;
    static List<string> Validate(Dictionary<string, byte[]> files)
    {
        var problems = new List<string>();
        void Check(string area, Action action) { try { action(); } catch (Exception e) { problems.Add(area + ": " + e.Message); } }
        JsonNode Read(string name) => Parse(files[name]);
        TranslationMachineCheckpoint State(string name) => JsonSerializer.Deserialize<TranslationMachineCheckpoint>(files[name], TranslationCheckpointJsonOptions.Standard)!;
        void True(JsonNode n, string key) => Evidence.Require(n[key]!.GetValue<bool>(), key);
        foreach (var stage in Stages) Check(stage, () => {
            var c = State(stage + ".state.json"); CheckState(c, stage.EndsWith("final"));
            var live = Read(stage + ".live.json");
            Evidence.Require(live["publication"]!.GetValue<long>() == (stage.EndsWith("final") ? 3 : 2), "PUBLICATION");
            Evidence.Require(live["trainer_keys"]!.AsArray().Any(x => x!.GetValue<string>() == "executor-en_ru"), "TRAINER_NOT_KNOWN");
        });
        foreach (var arm in new[] { "A", "B" }) Check(arm + "-atomicity", () => {
            var atomicity = Read(arm + "-atomicity.json");
            foreach (var k in new[] { "same_holder", "same_state", "same_publication", "no_restore_before_snapshot", "retained_keep", "new_answer_still_absent" }) True(atomicity, k);
            var pre = Evidence.StateHash(State(arm + "-pre.state.json"));
            Evidence.Require(pre == Evidence.StateHash(State("S0.state.json")) && pre == Evidence.StateHash(State(arm + "-failure.state.json")), "ACTUAL_STATE_DIFFERS");
            Evidence.Require(atomicity["before_hash"]!.GetValue<string>() == pre && atomicity["failure_hash"]!.GetValue<string>() == pre, "HASH_CLAIM");
            Evidence.Require(JsonNode.DeepEquals(Read(arm + "-pre.live.json"), Read(arm + "-failure.live.json")), "LIVE_IDENTITY_CHANGED");
        });
        Check("checkpoint-bytes", () => {
            var b = Read("bundle.json"); True(b, "ready");
            foreach (var pair in new[] { ("s0", "S0", "S0"), ("a", "A", "A-final"), ("b", "B", "B-final") })
            {
                var name = pair.Item2 + ".checkpoint.json"; var bytes = files[name]; var fact = b[pair.Item1]!;
                Evidence.Require(fact["path"]!.GetValue<string>() == Path.GetFullPath(Path.Combine(Evidence.Root, name)) &&
                    fact["bytes"]!.GetValue<int>() == bytes.Length && fact["sha256"]!.GetValue<string>() == Evidence.Hash(bytes) &&
                    fact["utf8_bom"]!.GetValue<bool>() == bytes.AsSpan().StartsWith(new byte[] {239,187,191}), "EXACT_BYTES:" + name);
                CheckState(State(name), pair.Item1 != "s0");
                Evidence.Require(Evidence.StateHash(State(name)) == Evidence.StateHash(State(pair.Item3 + ".state.json")), "CHECKPOINT_VS_SNAPSHOT");
            }
        });
        foreach (var m in new[] { "producer", "child" }) Check(m + "-terminal", () => {
            var t = Read("terminal-" + m + ".json"); var p = Read("process-" + m + ".json");
            Evidence.Require(t["exit_code"]!.GetValue<int>() == 0 && p["exit_code"]!.GetValue<int>() == 0, "NONZERO_EXIT");
            True(t, "completed"); Evidence.Require(!p["timed_out"]!.GetValue<bool>(), "PROCESS_TIMEOUT");
            Evidence.Require(t["pid"]!.GetValue<int>() == p["pid"]!.GetValue<int>() && t["problems"]!.AsArray().Count == 0, "TERMINAL_PROBLEMS");
            Evidence.Require(Read("identity-" + m + ".json")["configuration"]!.GetValue<string>() == "Release", "NOT_RELEASE");
            Evidence.Require(files.ContainsKey("run-" + m + ".stdout.log") && files.ContainsKey("run-" + m + ".stderr.log"), "RAW_LOG_MISSING");
            var expected = m == "producer" ? new Counters(5,4,3,1,4,3,9,7,16,2,3,2,7) : new Counters(0,0,0,0,0,0,0,0,4,0,0,2,0);
            Evidence.Require(JsonNode.DeepEquals(Read("counters-" + m + ".json"), JsonSerializer.SerializeToNode(expected, Evidence.Json)), "EXACT_COUNTER_KEYSET_VALUES");
            Evidence.Require(JsonNode.DeepEquals(t["counters"], Read("counters-" + m + ".json")), "TERMINAL_COUNTERS");
            CheckCost(t["cost"]!);
        });
        Check("separate-process", () => Evidence.Require(Read("terminal-producer.json")["pid"]!.GetValue<int>() != Read("terminal-child.json")["pid"]!.GetValue<int>(), "SAME_PROCESS"));
        foreach (var m in new[] { "producer", "child" }) Check(m + "-answers", () => {
            var panel = Read("answers-" + m + ".json").AsArray();
            var stages = m == "producer" ? new[] { "cold", "S0", "A-pre", "A-failure", "A-final", "B-pre", "B-failure", "B-final" } : new[] { "A-child", "B-child" };
            Evidence.Require(panel.Count == stages.Length * 2, "PANEL_COUNT");
            foreach (var stage in stages) foreach (var source in new[] { "keep", "open file" })
            {
                var row = panel.Single(x => x!["stage"]!.GetValue<string>() == stage && x["source"]!.GetValue<string>() == source)!;
                Evidence.Require(row["row_id"]!.GetValue<string>() == (source == "keep" ? "P-keep" : "P-open"), "PANEL_KEYSET");
                var target = source == "keep" ? "сохрани" : "открой файл";
                var correct = row["actual"]!.GetValue<string>() == target && row["verdict"]!.GetValue<string>() == "TRANSLATED";
                var expected = stage != "cold" && (source == "keep" || stage.EndsWith("final") || stage.EndsWith("child"));
                Evidence.Require(row["gold"]!.GetValue<string>() == target && row["correct"]!.GetValue<bool>() == correct && correct == expected, "ANSWER_CONTENT");
                var confidence = row["confidence"]!.GetValue<double>();
                Evidence.Require(double.IsFinite(confidence) && confidence >= 0 && confidence <= 1, "CONFIDENCE_FINITE");
                if (correct) Evidence.Require(row["adapter"]!.GetValue<string>() == "executor-en_ru-exact-source", "NOT_LEARNED_EXACT_PATH");
                CheckCost(row["cost"]!);
            }
        });
        foreach (var call in Calls) Check(call + "-witness", () => {
            var a = Read(call + ".admission.json"); var outcome = a["outcome"]!;
            CheckCost(a["cost"]!);
            var raw = JsonSerializer.Deserialize<IterationEvent[]>(files[call + ".iterations.json"], Evidence.Json)!;
            var native = outcome["native_called"]!.GetValue<bool>();
            var completed = raw.Count(e => e.Event == "resumed" && e.HeldOut == false &&
                e.Callers.FirstOrDefault(c => c.Type == typeof(TranslationMachine).FullName) is { Method: "TrainStructuredBatchAsync", Line: 487 });
            Evidence.Require(completed == (native ? 1 : 0) && a["completed_training_iterations"]!.GetValue<int>() == completed, "RUNTIME_ITERATION_COUNT");
            var batch = Read(call + ".batch.json"); var rows = batch["examples"]!.AsArray();
            var ids = call == "base" ? new[] { "hoa-base" } : new[] { "hoa-new", "hoa-eval" };
            Evidence.Require(rows.Select(r => r!["example_id"]!.GetValue<string>()).SequenceEqual(ids) && rows.All(r => r!["unit_id"]!.GetValue<string>() == "executor-en_ru"), "BATCH_KEYSET");
            if (call == "A-malformed") Evidence.Require(native && outcome["native_threw"]!.GetValue<bool>() && outcome["native_exception_origin"]!.GetValue<string>().Contains("ExecutorUnit.MeasureAccuracy"), "A_ERROR_OWNER");
            else if (call == "B-malformed") Evidence.Require(!native && outcome["gate_error_code"]!.GetValue<string>() == "HELDOUT_ROW_UNREADABLE" && outcome["gate_offending_row_id"]!.GetValue<string>() == "hoa-eval", "B_PREFLIGHT");
            else Evidence.Require(outcome["native_result_success"]!.GetValue<bool>() && outcome["native_rows_trained"]!.GetValue<int>() == completed, "NATIVE_RESULT_ROWS");
        });
        Check("immediate-order", () => {
            var events = Encoding.UTF8.GetString(files["events.ndjson"]).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(x => JsonNode.Parse(x)!).ToArray();
            foreach (var arm in new[] { "A", "B" })
            {
                var index = Array.FindIndex(events, x => x["kind"]!.GetValue<string>() == "UPDATE_RETURNED" && x["value"]!["stage"]!.GetValue<string>() == arm + "-malformed");
                Evidence.Require(index >= 0 && events[index + 1]["kind"]!.GetValue<string>() == "explicit-export" &&
                    events[index + 1]["value"]!["stage"]!.GetValue<string>() == arm + "-failure", "RESTORE_BEFORE_POSTSTATE");
            }
        });
        return problems;
    }

    static void CheckCost(JsonNode n)
    {
        foreach (var key in new[] { "elapsed_ms", "process_cpu_ms", "allocated_bytes", "peak_working_set_bytes" })
        {
            var value = n[key]!.GetValue<double>();
            Evidence.Require(double.IsFinite(value) && value >= 0, "COST_FINITE_NONNEGATIVE:" + key);
        }
    }

    // The full content, including the empty maps and the identities. The counts alone
    // are not enough: a corruption of a target with unchanged counts must be rejected.
    internal static void CheckState(TranslationMachineCheckpoint c, bool final)
    {
        var expected = final ? new[] { "hoa-base", "hoa-new" } : new[] { "hoa-base" };
        Evidence.Require(c.SchemaVersion == 1 && c.MachineId == TranslationMachine.MachineId && c.DomainTag == TranslationMachine.DomainTag &&
            c.Version == (final ? "0.1.2" : "0.1.1") && c.HasStructuredTraining && double.IsFinite(c.AccuracyAfterLastBatch) && c.AccuracyAfterLastBatch == (final ? 1 : 0), "STATE_METADATA");
        Evidence.Require(c.Executors.Select(x => x.Direction).Order().SequenceEqual(Enum.GetValues<TranslationDirection>().Order()), "EXECUTOR_KEYSET");
        foreach (var e in c.Executors)
        {
            Evidence.Require(e.ExactSourceKeyVersion == 2 && e.ExactSourceMap.Count == 0 && e.PhraseMap.Count == 0 && e.WordMap.Count == 0 && e.SurfaceWordMap.Count == 0, "UNEXPECTED_MAP_CONTENT");
            var map = e.TopicSourceMap!; var ids = e.Direction == TranslationDirection.EN_RU ? expected : [];
            Evidence.Require(map.Count == ids.Length, "EXACT_COUNT");
            foreach (var id in ids)
            {
                var source = id == "hoa-base" ? "keep" : "open file"; var target = id == "hoa-base" ? "сохрани" : "открой файл";
                Evidence.Require(map.Count(x => x.TopicDomain == "general" && x.Source == source && x.Target == target) == 1, "EXACT_TARGET:" + source);
            }
        }
        var knn = expected.SelectMany(id => {
            var source = id == "hoa-base" ? "keep" : "open file"; var target = id == "hoa-base" ? "сохрани" : "открой файл";
            var t = new TranslationSemanticTokenizer().Tokenize(source, "en");
            return new[] { t.Signature, t.PrefixSignature, t.StructureSignature }.Select(s => s + "\t" + source + "\t" + target);
        }).Order().ToArray();
        Evidence.Require(c.KnnStore.Entries.Select(x => x.Signature + "\t" + x.Source + "\t" + x.Target).Order().SequenceEqual(knn), "KNN_CONTENT");
        Evidence.Require(c.SemanticTokenizer.PatternCorrections.Count == 0 && c.SemanticTokenizer.SignatureCorrections.Count == 0 &&
            c.QualityVerifier.ConceptRules.Count == 0 && c.QualityVerifier.RequiredTermsBySignature.Count == 0 && c.QualityVerifier.RequiredTermsBySourceMarker.Count == 0 && c.TatoebaLoop is null, "UNEXPECTED_OTHER_LEARNING");
        Evidence.Require(c.StructuredTrainingIdentities!.Count == expected.Length, "IDENTITY_COUNT");
        foreach (var id in expected) Evidence.Require(c.StructuredTrainingIdentities.Count(x => x.ExampleId == id && x.SourceId == "hoa01-v1" && x.UnitId == "executor-en_ru" && x.BatchId == (id == "hoa-base" ? "hoa-base-batch" : "hoa-candidate-batch")) == 1, "IDENTITY_CONTENT");
        Evidence.Require(c.TrainingHistory.Count == expected.Length, "HISTORY_COUNT");
        for (int i = 0; i < expected.Length; i++)
        {
            var h = c.TrainingHistory[i];
            Evidence.Require(h.BatchId == (i == 0 ? "hoa-base-batch" : "hoa-candidate-batch") && h.RowsTrained == 1 && h.AccuracyBefore == 0 &&
                h.AccuracyAfter == (i == 0 ? 0 : 1) && h.RewardMargin == 0 && h.PromotedUnitIds.SequenceEqual(new[] { "executor-en_ru" }) && h.CpuMs >= 0 && h.ElapsedMs >= 0 && h.PeakRamMb >= 0, "HISTORY_CONTENT");
        }
    }
}
