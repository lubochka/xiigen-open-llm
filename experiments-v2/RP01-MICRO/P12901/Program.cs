// Q129: a common base, A then B, a separate reader of the savings without training.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using AgentInfrastructure.Logical;
using TranslationDomain;
namespace P12901Experiment;

internal sealed record Answer(string Stage, string RowId, string Source, string Gold, string Actual,
    string Adapter, string Verdict, double Confidence, long StateVersion, bool Correct, Cost Cost);
internal sealed record Admission(string Stage, AdmissionOutcome Outcome, int CompletedTrainingIterations,
    int OuterRows, int NativeRows, Cost Cost);
internal sealed record Counters(int Admissions, int NativeBatches, int NativeSuccesses, int NativeFailures,
    int CompletedTrainingIterations, int PublishedRowsReported, int OuterRows, int NativeRows,
    int OrdinaryFlow, int InternalExecuteSourceDerived, int Saves, int Loads, int ExplicitExports);

internal static class Program
{
    static string node = "", mode = "";
    static readonly List<Answer> answers = [];
    static readonly List<Admission> admissions = [];
    static readonly List<object> io = [];
    static readonly List<string> problems = [];
    static readonly Dictionary<string, TranslationLearningExample> examples = [];
    static readonly Dictionary<string, string> gold = [];
    static int flows, saves, loads, exports, internalExecuteSourceDerived;
    const string Unit = "executor-en_ru", Source = "hoa01-v1";

    public static int Main(string[] args)
    {
        if (args.Length != 3) return 9;
        mode = args[0]; Evidence.Root = Path.GetFullPath(args[1]); node = Path.GetFullPath(args[2]);
        var meter = new Meter(); var code = 9;
        try
        {
            if (mode == "verify") return SavedEvidence.Run();
            if (mode == "rigcheck") return SavedEvidence.RigCheck();
            Evidence.Require(mode is "producer" or "child", "UNKNOWN_MODE");
            Evidence.Require(!File.Exists(Path.Combine(Evidence.Root, $"terminal-{mode}.json")), "PROCESS_ALREADY_TERMINAL");
            Evidence.Write($"identity-{mode}.json", Identity());
            LoadFrozenInputs();
            Evidence.Event("process-start", new { mode, counters = Count() });
            if (mode == "producer") Producer(); else Child();
            code = problems.Count == 0 ? 0 : 9;
        }
        catch (Exception error)
        {
            problems.Add(error.ToString());
            Evidence.Write($"crash-{mode}.json", new { error = error.ToString(), counters = Count() });
            Console.Error.WriteLine(error);
        }
        finally
        {
            if (mode is not "verify" and not "rigcheck")
            {
                Evidence.Write($"answers-{mode}.json", answers);
                Evidence.Write($"admissions-{mode}.json", admissions);
                Evidence.Write($"io-{mode}.json", io);
                Evidence.Write($"counters-{mode}.json", Count());
                Evidence.Write($"terminal-{mode}.json", new { mode, pid = Environment.ProcessId, exit_code = code,
                    completed = code == 0, utc = DateTimeOffset.UtcNow, counters = Count(), cost = meter.Stop(), problems });
            }
        }
        return code;
    }
    static object Identity() => new {
        mode, pid = Environment.ProcessId, start_utc = Process.GetCurrentProcess().StartTime.ToUniversalTime(),
        cwd = Environment.CurrentDirectory, runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        configuration = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
        host = Evidence.FileFact(Assembly.GetExecutingAssembly().Location), domain = Evidence.FileFact(typeof(TranslationMachine).Assembly.Location),
        operation_result_assembly = typeof(AgentInfrastructure.OperationResult<>).Assembly.FullName,
        operation_result_file = Evidence.FileFact(typeof(AgentInfrastructure.OperationResult<>).Assembly.Location),
        requested_model = "gpt-6-astra", requested_reasoning_effort = "xhigh", subagent_id = "/root/experiment_129",
        model_identity_source = "parent work order; runtime model identity unavailable" };

    // The reference is read separately from the fixtures; the answers of the model do not become a reference.
    static void LoadFrozenInputs()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(node, "fixtures.json")));
        var f = fixture.RootElement;
        foreach (var p in new Dictionary<string, string> { ["получатель_обучения"] = Unit, ["язык_источника"] = "en",
            ["язык_цели"] = "ru", ["тема"] = "general", ["опознание_источника"] = Source,
            ["партия_базы"] = "hoa-base-batch", ["партия_кандидата"] = "hoa-candidate-batch" })
            Evidence.Require(f.GetProperty(p.Key).GetString() == p.Value, "FROZEN_FIXTURE:" + p.Key);
        var rows = f.GetProperty("строки").EnumerateArray().ToArray();
        Evidence.Require(rows.Select(r => r.GetProperty("опознание").GetString()).SequenceEqual(new[] { "hoa-base", "hoa-new", "hoa-eval" }), "FIXTURE_KEYSET");
        foreach (var row in rows)
        {
            var id = row.GetProperty("опознание").GetString()!;
            var held = row.GetProperty("отложенная").GetBoolean();
            var text = row.GetProperty("источник_текст").GetString()!;
            var target = row.GetProperty(held ? "правильный_ответ_исправленный" : "правильный_ответ").GetString()!;
            Evidence.Require(text == (id == "hoa-base" ? "keep" : "open file") && target == (id == "hoa-base" ? "сохрани" : "открой файл") && held == (id == "hoa-eval"), "FROZEN_ROW:" + id);
            if (held) Evidence.Require(row.GetProperty("правильный_ответ_негодный").GetString() == "{", "MALFORMED_BYTES");
            examples.Add(id, new(id, Unit, TranslationRoutingFlow.FlowId,
                JsonSerializer.Serialize(new ExecutorInput(text, "en", "general")),
                JsonSerializer.Serialize(new ExecutorOutput(target, .95, null, null)),
                JsonSerializer.Serialize(new ExecutorOutput(f.GetProperty("отвергнутый_ответ").GetString()!, .1, null)),
                f.GetProperty("род_отвергнутого").GetString()!, new TranslationSemanticTokenizer().Tokenize(text, "en").Signature, Source, held));
        }
        Evidence.Require(f.GetProperty("порядок_строк_партии_кандидата").EnumerateArray().Select(x => x.GetString()).SequenceEqual(new[] { "hoa-new", "hoa-eval" }), "FIXTURE_ORDER");
        using var oracle = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(node, "oracle.json")));
        var panel = oracle.RootElement.GetProperty("панель").EnumerateArray().ToArray();
        Evidence.Require(panel.Select(x => x.GetProperty("опознание").GetString()).SequenceEqual(new[] { "P-keep", "P-open" }), "ORACLE_KEYSET");
        foreach (var row in panel) gold.Add(row.GetProperty("источник").GetString()!, row.GetProperty("эталон").GetString()!);
        Evidence.Require(gold.Count == 2 && gold["keep"] == "сохрани" && gold["open file"] == "открой файл", "ORACLE_CONTENT");
        Evidence.Write($"inputs-{mode}.json", new { fixture = Evidence.FileFact(Path.Combine(node, "fixtures.json")), oracle = Evidence.FileFact(Path.Combine(node, "oracle.json")), examples });
    }

    static void Producer()
    {
        var machine = new TranslationMachine();
        Panel(machine, "cold"); // The cold point without an extra Export.
        var baseline = Admit(machine, "base", false, true, false);
        Evidence.Require(baseline.Outcome.NativeResultSuccess, "BASE_TRAIN_FAILED");
        var s0 = Snapshot(machine, "S0");
        Panel(machine, "S0");
        Save(machine, "S0.checkpoint.json", s0);
        Evidence.Require(!At("cold", "keep").Correct && !At("cold", "open file").Correct &&
            At("S0", "keep").Correct && !At("S0", "open file").Correct, "INVALID_START");
        SavedEvidence.CheckState(s0, false);
        Arm("A", false, s0); Arm("B", true, s0);
        Evidence.Write("bundle.json", new { s0 = Evidence.FileFact(Path.Combine(Evidence.Root, "S0.checkpoint.json")),
            a = Evidence.FileFact(Path.Combine(Evidence.Root, "A.checkpoint.json")), b = Evidence.FileFact(Path.Combine(Evidence.Root, "B.checkpoint.json")),
            ready = true, producer_pid = Environment.ProcessId, final_states = new[] { "A-final.state.json", "B-final.state.json" } });
        var count = Count();
        Evidence.Require(count == new Counters(5, 4, 3, 1, 4, 3, 9, 7, 16, 2, 3, 2, 7), "PRODUCER_DOSE:" + JsonSerializer.Serialize(count));
    }
    static void Arm(string arm, bool preflight, TranslationMachineCheckpoint s0)
    {
        var machine = Load("S0.checkpoint.json");
        Panel(machine, arm + "-pre");
        var before = Snapshot(machine, arm + "-pre");
        Evidence.Require(Evidence.StateHash(before) == Evidence.StateHash(s0), arm + "_PRESTATE_MISMATCH");
        var holder = LiveIdentity.Holder(machine); var version = machine.CurrentStateVersion;
        var failure = Admit(machine, arm + "-malformed", preflight, false, true);
        // There is no restoration: a snapshot of the live machine directly after the refusal.
        var after = Snapshot(machine, arm + "-failure");
        var sameHolder = ReferenceEquals(holder, LiveIdentity.Holder(machine));
        var sameState = Evidence.StateHash(before) == Evidence.StateHash(after);
        Panel(machine, arm + "-failure");
        Evidence.Write(arm + "-atomicity.json", new { same_holder = sameHolder, same_state = sameState,
            same_publication = machine.CurrentStateVersion == version, no_restore_before_snapshot = true,
            before_hash = Evidence.StateHash(before), failure_hash = Evidence.StateHash(after),
            retained_keep = At(arm + "-failure", "keep").Correct, new_answer_still_absent = !At(arm + "-failure", "open file").Correct });
        SavedEvidence.CheckState(after, false);
        Evidence.Require(sameHolder && sameState && machine.CurrentStateVersion == version, arm + "_ATOMICITY_FAILED");
        Evidence.Require(At(arm + "-failure", "keep").Correct && !At(arm + "-failure", "open file").Correct, arm + "_FAILURE_PANEL");
        if (!preflight) Evidence.Require(failure.Outcome.NativeCalled && failure.Outcome.NativeThrew &&
            failure.Outcome.NativeExceptionOrigin!.Contains("ExecutorUnit.MeasureAccuracy") && failure.Outcome.NativeExceptionType!.Contains("Json") && !failure.Outcome.GateRejected, "A_EXPECTED_NATIVE_JSON_FAILURE");
        else Evidence.Require(!failure.Outcome.NativeCalled && failure.Outcome.GateRejected &&
            failure.Outcome.GateErrorCode == "HELDOUT_ROW_UNREADABLE" && failure.Outcome.GateOffendingRowId == "hoa-eval", "B_EXPECTED_PREFLIGHT_FAILURE");
        var corrected = Admit(machine, arm + "-corrected", preflight, false, false);
        Evidence.Require(corrected.Outcome.NativeResultSuccess, arm + "_CORRECTED_FAILED");
        var final = Snapshot(machine, arm + "-final");
        Panel(machine, arm + "-final"); Save(machine, arm + ".checkpoint.json", final);
        SavedEvidence.CheckState(final, true);
        Evidence.Require(At(arm + "-final", "keep").Correct && At(arm + "-final", "open file").Correct, arm + "_FINAL_PANEL");
    }
    static Admission Admit(TranslationMachine machine, string stage, bool preflight, bool baseline, bool malformed)
    {
        var rows = baseline ? new[] { examples["hoa-base"] } : new[] { examples["hoa-new"], malformed ? examples["hoa-eval"] with { ChosenOutputJson = "{" } : examples["hoa-eval"] };
        var observed = new ObservedRows(stage, rows);
        var batch = new TranslationLearningBatch(baseline ? "hoa-base-batch" : "hoa-candidate-batch", TranslationMachine.DomainTag, observed, [Source]);
        Evidence.Write(stage + ".batch.json", new { batch.BatchId, batch.DomainTag, examples = rows, batch.SourceIds });
        Evidence.Event("UPDATE_ISSUED", new { stage, preflight, live = LiveIdentity.Capture(machine) });
        var meter = new Meter();
        var outcome = ExperimentalHeldOutAdmission.Admit(machine, batch, stage, preflight, Unit);
        var cost = meter.Stop();
        Evidence.Write(stage + ".iterations.json", observed.Events);
        var admission = new Admission(stage, outcome, observed.Completed, rows.Length, outcome.NativeCalled ? rows.Length : 0, cost);
        admissions.Add(admission); Evidence.Write(stage + ".admission.json", admission); Evidence.Event("UPDATE_RETURNED", admission);
        if (outcome.NativeResultSuccess && !baseline) internalExecuteSourceDerived++;
        // No +1 instead of a measurement. A mismatch is kept for an analysis;
        // the readiness is closed below by the dose, without a repeated Train.
        if (observed.Completed != (outcome.NativeCalled ? 1 : 0)) problems.Add("ITERATION_WITNESS_UNRESOLVED:" + stage);
        if (outcome.NativeResultSuccess && outcome.NativeRowsTrained != observed.Completed) problems.Add("NATIVE_ROWS_WITNESS_MISMATCH:" + stage);
        return admission;
    }
    static void Panel(TranslationMachine machine, string stage)
    {
        var orchestrator = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Evidence.Require(orchestrator.IsSuccess, "ORCHESTRATOR_UNAVAILABLE");
        foreach (var source in new[] { "keep", "open file" })
        {
            var meter = new Meter(); flows++;
            var result = orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest("P12901-" + stage + "-" + flows,
                TranslationRoutingFlow.ScenarioId, source, new LogicalExecutionFlags(), new Dictionary<string, object> {
                    ["source_language"] = "en", ["target_language"] = "ru", ["topic_domain"] = "general" })).GetAwaiter().GetResult();
            var cost = meter.Stop(); Evidence.Require(result.IsSuccess, "FLOW_FAILED:" + result.ErrorMessage);
            var value = result.Value!; var metrics = value.FlowResult.Metrics;
            var answer = new Answer(stage, source == "keep" ? "P-keep" : "P-open", source, gold[source], value.FinalHumanResult,
                metrics["adapter_id"], value.OverallVerdict, double.Parse(metrics["confidence"], CultureInfo.InvariantCulture),
                long.Parse(metrics[TranslationMachine.StateVersionMetricKey], CultureInfo.InvariantCulture),
                value.FinalHumanResult == gold[source] && value.OverallVerdict == "TRANSLATED", cost);
            answers.Add(answer); Evidence.Event("ordinary-flow", answer); Evidence.Write($"answers-{mode}.json", answers);
        }
    }
    static Answer At(string stage, string source) => answers.Single(x => x.Stage == stage && x.Source == source);
    static TranslationMachineCheckpoint Snapshot(TranslationMachine machine, string stage)
    {
        exports++; var result = machine.ExportCheckpoint(); Evidence.Require(result.IsSuccess, "EXPORT_FAILED:" + stage);
        var state = result.Value!; Evidence.Write(stage + ".state.json", state); Evidence.Write(stage + ".live.json", LiveIdentity.Capture(machine));
        Evidence.Event("explicit-export", new { stage, sha256 = Evidence.StateHash(state), count = exports }); return state;
    }
    static void Save(TranslationMachine machine, string name, TranslationMachineCheckpoint snapshot)
    {
        var meter = new Meter(); saves++;
        var result = machine.SaveCheckpointAsync(Path.Combine(Evidence.Root, name)).GetAwaiter().GetResult(); var cost = meter.Stop();
        Evidence.Require(result.IsSuccess, "SAVE_FAILED:" + result.ErrorMessage);
        Evidence.Require(Evidence.StateHash(snapshot) == Evidence.StateHash(Evidence.ReadCheckpoint(name)), "SAVED_STATE_MISMATCH:" + name);
        var record = new { operation = "save", name, cost, locator = result.Value!.CheckpointRef,
            file = Evidence.FileFact(Path.Combine(Evidence.Root, name)), internal_exports_source_derived = 1 };
        io.Add(record); Evidence.Write($"io-{mode}.json", io); Evidence.Event("save", record);
    }
    static TranslationMachine Load(string name)
    {
        var meter = new Meter(); loads++;
        var result = TranslationMachine.LoadCheckpointAsync(Path.Combine(Evidence.Root, name)).GetAwaiter().GetResult(); var cost = meter.Stop();
        Evidence.Require(result.IsSuccess, "LOAD_FAILED:" + result.ErrorMessage);
        var record = new { operation = "load", name, cost, file = Evidence.FileFact(Path.Combine(Evidence.Root, name)), live = LiveIdentity.Capture(result.Value!.Machine) };
        io.Add(record); Evidence.Write($"io-{mode}.json", io); Evidence.Event("load", record); return result.Value.Machine;
    }
    static void Child()
    {
        var bundle = Evidence.Read("bundle.json"); Evidence.Require(bundle["ready"]!.GetValue<bool>(), "BUNDLE_NOT_READY");
        Evidence.Require(bundle["producer_pid"]!.GetValue<int>() != Environment.ProcessId, "NOT_SEPARATE_PROCESS");
        foreach (var arm in new[] { "A", "B" })
        {
            var name = arm + ".checkpoint.json"; var bytes = File.ReadAllBytes(Path.Combine(Evidence.Root, name)); var fact = bundle[arm.ToLowerInvariant()]!;
            Evidence.Require(fact["path"]!.GetValue<string>() == Path.GetFullPath(Path.Combine(Evidence.Root, name)) &&
                fact["bytes"]!.GetValue<int>() == bytes.Length && fact["sha256"]!.GetValue<string>() == Evidence.Hash(bytes), "CHILD_BYTES_MISMATCH:" + arm);
            SavedEvidence.CheckState(Evidence.ReadCheckpoint(name), true);
            var machine = Load(name); Panel(machine, arm + "-child");
            Evidence.Require(At(arm + "-child", "keep").Correct && At(arm + "-child", "open file").Correct, "CHILD_PANEL:" + arm);
        }
        Evidence.Require(Count() == new Counters(0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 2, 0), "CHILD_DOSE");
    }
    static Counters Count() => new(admissions.Count, admissions.Count(a => a.Outcome.NativeCalled), admissions.Count(a => a.Outcome.NativeResultSuccess),
        admissions.Count(a => a.Outcome.NativeCalled && !a.Outcome.NativeResultSuccess), admissions.Sum(a => a.CompletedTrainingIterations),
        admissions.Sum(a => a.Outcome.NativeRowsTrained ?? 0), admissions.Sum(a => a.OuterRows), admissions.Sum(a => a.NativeRows),
        flows, internalExecuteSourceDerived, saves, loads, exports);
}
