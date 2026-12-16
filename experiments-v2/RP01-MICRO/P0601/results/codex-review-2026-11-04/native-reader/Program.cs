using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoRA;
using TensorCore.Init;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

// Q007: isolated native state reader. No training, inference, optimizer Step or old host.
internal static class Program
{
    static readonly string Root = "C:/Projects/llm_mvp_core";
    static readonly string Input = Root + "/experiments-v2/RP01-MICRO/P0601/results/attempt-0001";
    static readonly string Output = Root + "/experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04";
    static readonly string Donor = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly List<object> Calls = [];
    static readonly List<Case> Cases = [];
    static readonly string[] Required = ["positive-A", "positive-B", "weight-foreign-key", "weight-truncated", "optimizer-receipt", "optimizer-truncated", "optimizer-foreign-key", "optimizer-empty", "optimizer-nan"];
    static JsonDocument Oracle = null!;
    static int Count = 1; // Preserved attempt 001 consumed one successful native weight load.
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static void Demand(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static string Sha(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static byte[] Bytes(IEnumerable<float> v) { var a = v.ToArray(); var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }
    static T Call<T>(string method, string id, Func<T> body)
    {
        Demand(++Count <= 20, "NATIVE_CALL_CAP");
        Demand(Clock.Elapsed.TotalSeconds <= 180, "READER_DEADLINE");
        var sw = Stopwatch.StartNew();
        try { var result = body(); Calls.Add(new { ordinal = Count, id, method, outcome = "returned", elapsed_ms = sw.Elapsed.TotalMilliseconds }); return result; }
        catch (Exception e) { Calls.Add(new { ordinal = Count, id, method, outcome = "exception", error_type = e.GetType().FullName, e.Message, elapsed_ms = sw.Elapsed.TotalMilliseconds }); throw; }
    }
    static LlmModel NewModel()
    {
        using var doc = JsonDocument.Parse(File.ReadAllBytes(Donor + "/generation.json"));
        var cfg = JsonSerializer.Deserialize<ModelConfig>(doc.RootElement.GetProperty("model"))!;
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model, new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] }, 62002UL, "rms-row-reduce-probe-v1");
        return model;
    }
    static AdamWParameterBinding[] Bind(LlmModel m) => m.GetCheckpointParameterEntries().Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();
    static string ModelDigest(LlmModel m) => Sha(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(m.GetCheckpointParameterEntries().Select(e => new { e.Key, dimensions = e.Parameter.Value.Shape.Dimensions, sha256 = Sha(Bytes(e.Parameter.Value.Data)) }))));
    // Source binding: LlmModel constructor117-124 preserves NamedParameters order;
    // public GetCheckpointParameterEntries267-270 exposes v1 base ordinals.
    static readonly string[] BaseV2Keys = ["base.token_embedding.weight", "base.block_0.norm1.gamma", "base.block_0.attn.q_proj.weight", "base.block_0.attn.k_proj.weight", "base.block_0.attn.v_proj.weight", "base.block_0.attn.o_proj.weight", "base.block_0.norm2.gamma", "base.block_0.ffn.gate_proj.weight", "base.block_0.ffn.up_proj.weight", "base.block_0.ffn.down_proj.weight", "base.final_norm.gamma", "base.lm_head.weight"];
    static string SemanticKey(string key)
    {
        if (key.StartsWith("lora.", StringComparison.Ordinal)) return key;
        for (var i = 0; i < BaseV2Keys.Length; i++) if (key == $"base.{i:D6}") return BaseV2Keys[i];
        throw new InvalidOperationException("UNKNOWN_NATIVE_BASE_KEY:" + key);
    }
    static object WeightReadback(LlmModel m)
    {
        var expected = Oracle.RootElement.GetProperty("weights");
        var entries = m.GetCheckpointParameterEntries();
        Demand(entries.Count == 16 && expected.EnumerateObject().Count() == 16, "WEIGHT_KEYSET");
        foreach (var e in entries)
        {
            Demand(expected.TryGetProperty(SemanticKey(e.Key), out var wanted), "WEIGHT_FOREIGN_KEY");
            Demand(e.Parameter.Value.Shape.Dimensions.SequenceEqual(wanted.GetProperty("dimensions").EnumerateArray().Select(x => x.GetInt32())), "WEIGHT_SHAPE");
            Demand(Bytes(e.Parameter.Value.Data).SequenceEqual(Convert.FromBase64String(wanted.GetProperty("payload_base64").GetString()!)), "WEIGHT_VALUES");
            Demand(e.Parameter.Value.Data.All(float.IsFinite), "WEIGHT_FINITE");
        }
        return entries.Select(e => new { Key = SemanticKey(e.Key), native_public_key = e.Key, dimensions = e.Parameter.Value.Shape.Dimensions, values = e.Parameter.Value.Data.Length, sha256 = Sha(Bytes(e.Parameter.Value.Data)), requires_grad = e.Parameter.Value.RequiresGrad }).ToArray();
    }
    // Independent required keyset and exact moments come from the separately decoded original payload.
    static string? FullOptimizer(AdamWPortableState? state)
    {
        if (state is null) return "FORMAT";
        if (state.Step != 401) return "STEP";
        var expected = Oracle.RootElement.GetProperty("optimizer");
        if (state.Entries.Count != 4) return "MISSING_MOMENTS";
        foreach (var e in state.Entries)
        {
            if (!expected.TryGetProperty(e.Key, out var wanted)) return "FOREIGN_KEY";
            if (!e.Dimensions.SequenceEqual(wanted.GetProperty("dimensions").EnumerateArray().Select(x => x.GetInt32()))) return "SHAPE";
            if (!e.FirstMoment.All(float.IsFinite) || !e.SecondMoment.All(float.IsFinite)) return "NONFINITE";
            if (!Bytes(e.FirstMoment).SequenceEqual(Convert.FromBase64String(wanted.GetProperty("first_base64").GetString()!)) || !Bytes(e.SecondMoment).SequenceEqual(Convert.FromBase64String(wanted.GetProperty("second_base64").GetString()!))) return "MOMENT_VALUES";
        }
        return null;
    }
    static ImportDecision ValidateThenImport(string id, AdamW target, AdamWParameterBinding[] bindings, AdamWPortableState? state)
    {
        var gate = FullOptimizer(state);
        if (gate is not null) return new(gate, null, false);
        var native = Call("AdamW.TryImportPortableState", id, () => target.TryImportPortableState(bindings, state!));
        return new(null, native, native);
    }
    sealed record ImportDecision(string? Gate, bool? NativeAccepted, bool Accepted);
    static bool FinalizeCases(IReadOnlyList<Case> cases) => cases.Count == Required.Length && Required.All(id => cases.Count(c => c.Id == id) == 1) && cases.All(c => c.Passed);
    static int Main()
    {
        using var process = Process.GetCurrentProcess(); var cpu0 = process.TotalProcessorTime;
        string? fatal = null;
        var finalizerControls = false;
        object? positiveReadback = null;
        var guardedImports = new List<object>();
        try
        {
            Oracle = JsonDocument.Parse(File.ReadAllBytes(Output + "/independent-state-oracle.json"));
            var positives = new List<object>();
            LlmModel? protectedModel = null;
            AdamW? protectedOptimizer = null;
            AdamWParameterBinding[]? protectedBindings = null;
            LlmModel? diagnosticModel = null;
            AdamW? diagnosticOptimizer = null;
            AdamWParameterBinding[]? diagnosticBindings = null;
            AdamWPortableState? originalState = null;
            byte[] originalWeights = [];
            foreach (var arm in new[] { "A", "B" })
            {
                var id = "positive-" + arm;
                var weights = File.ReadAllBytes(Input + "/arm-" + arm + "/weights-after-update-01.bin");
                var opt = File.ReadAllBytes(Input + "/arm-" + arm + "/optimizer-after-update-01.bin");
                Demand(Sha(weights) == Oracle.RootElement.GetProperty("weights_oid").GetString(), "PINNED_WEIGHTS");
                Demand(Sha(opt) == Oracle.RootElement.GetProperty("optimizer_oid").GetString(), "PINNED_OPTIMIZER");
                var m = NewModel(); var a = new AdamW(weightDecay: .01f); var bindings = Bind(m);
                Call("LlmModel.LoadCheckpoint", id, () => { using var s = new MemoryStream(weights, false); m.LoadCheckpoint(s); return true; });
                var readback = WeightReadback(m);
                var state = Call("AdamWPortableState.FromBytes", id, () => AdamWPortableState.FromBytes(opt));
                var decision = ValidateThenImport(id, a, bindings, state);
                guardedImports.Add(new { id, decision });
                Demand(decision.Accepted, "POSITIVE_IMPORT");
                var exported = a.ExportPortableState(bindings);
                Demand(FullOptimizer(exported) is null && exported.ToBytes().SequenceEqual(opt), "MOMENT_READBACK");
                var rngText = File.ReadAllText(Input + "/arm-" + arm + "/rng-after-training.json");
                var rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(rngText)!;
                var identity = new LlmModelRandomStateIdentity(Sha(Encoding.UTF8.GetBytes("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj")), Sha(Encoding.UTF8.GetBytes("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1")));
                Demand(rng.RandomStateStep == 401 && rng.Entries.Count == 2, "RNG_CONTRACT");
                Call("LlmModel.RestoreRandomState", id, () => { m.RestoreRandomState(rng, identity); return true; });
                var captured = m.CaptureRandomState(identity.TopologySha256, identity.LoraConfigurationSha256, 401);
                Demand(JsonSerializer.Serialize(captured) == JsonSerializer.Serialize(rng), "RNG_READBACK");
                positives.Add(new { arm, weights = readback, optimizer_step = exported.Step, optimizer = exported.Entries.Select(e => new { e.Key, dimensions = e.Dimensions, first_sha256 = Sha(Bytes(e.FirstMoment)), second_sha256 = Sha(Bytes(e.SecondMoment)) }), rng = captured, rng_step_note = "Capture step is supplied metadata; adapter seeds/cursors are actual captured values" });
                Cases.Add(new(id, true, "exact-original-loaded", true, true, null, null));
                if (arm == "A") { diagnosticModel = m; diagnosticOptimizer = a; diagnosticBindings = bindings; originalState = state; originalWeights = weights; }
                else { protectedModel = m; protectedOptimizer = a; protectedBindings = bindings; }
            }
            positiveReadback = positives;
            var protectedBefore = ModelDigest(protectedModel!) + "/" + Sha(protectedOptimizer!.ExportPortableState(protectedBindings!).ToBytes());
            // Direct-native diagnostic mutations use disposable reader objects, never the protected target B.
            foreach (var label in new[] { "weight-foreign-key", "weight-truncated" })
            {
                var bytes = originalWeights.ToArray();
                var expectedReason = label == "weight-foreign-key" ? "LLM_CHECKPOINT_PARAMETER_KEY_MISMATCH" : "LLM_CHECKPOINT_MALFORMED";
                if (label == "weight-foreign-key") { var at = Encoding.UTF8.GetString(bytes.AsSpan(56, 26)); Demand(at.StartsWith("base."), "WEIGHT_MUTANT_OFFSET"); bytes[61] = (byte)'X'; }
                else bytes = bytes[..^1];
                File.WriteAllBytes(Output + "/native-reader/" + label + ".bin", bytes);
                var before = ModelDigest(diagnosticModel!); string? reason = null;
                try { Call("LlmModel.LoadCheckpoint", label, () => { using var s = new MemoryStream(bytes, false); diagnosticModel!.LoadCheckpoint(s); return true; }); }
                catch (Exception e) { reason = e.GetType().GetProperty("Code", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(e) as string ?? e.Message; }
                var after = ModelDigest(diagnosticModel!);
                bool? fullAccepted = reason is null ? null : false;
                Cases.Add(new(label, reason == expectedReason && before == after, reason ?? "ACCEPTED", reason is null, fullAccepted, before, after));
            }
            foreach (var label in new[] { "optimizer-receipt", "optimizer-truncated", "optimizer-foreign-key", "optimizer-empty", "optimizer-nan" })
            {
                byte[] bytes;
                if (label == "optimizer-receipt") bytes = Encoding.UTF8.GetBytes("{\"step\":401,\"moment_entries\":4}");
                else if (label == "optimizer-truncated") bytes = originalState!.ToBytes()[..^1];
                else if (label == "optimizer-empty") bytes = new AdamWPortableState(2, 401, []).ToBytes();
                else
                {
                    var rows = originalState!.Entries.Select((e, i) => {
                        var first = e.FirstMoment.ToArray();
                        if (label == "optimizer-nan" && i == 0) first[0] = float.NaN;
                        return new AdamWPortableParameterState(label == "optimizer-foreign-key" && i == 0 ? "foreign" : e.Key, e.Dimensions.ToArray(), first, e.SecondMoment.ToArray());
                    }).ToArray();
                    bytes = new AdamWPortableState(2, 401, rows).ToBytes();
                }
                File.WriteAllBytes(Output + "/native-reader/" + label + ".bin", bytes);
                var parsed = Call("AdamWPortableState.FromBytes", label, () => AdamWPortableState.FromBytes(bytes));
                var protectedBeforeCase = Sha(protectedOptimizer!.ExportPortableState(protectedBindings!).ToBytes());
                var decision = ValidateThenImport(label + "-protected", protectedOptimizer!, protectedBindings!, parsed);
                var protectedAfterCase = Sha(protectedOptimizer!.ExportPortableState(protectedBindings!).ToBytes());
                guardedImports.Add(new { id = label, decision, before = protectedBeforeCase, after = protectedAfterCase });
                var gate = decision.Gate;
                var native = (bool?)null;
                var target = label == "optimizer-foreign-key" ? diagnosticOptimizer! : new AdamW(weightDecay: .01f);
                var before = Sha(target.ExportPortableState(diagnosticBindings!).ToBytes());
                if (parsed is not null) native = Call("AdamW.TryImportPortableState", label, () => target.TryImportPortableState(diagnosticBindings!, parsed));
                var after = Sha(target.ExportPortableState(diagnosticBindings!).ToBytes());
                var expectedGate = label switch { "optimizer-empty" => "MISSING_MOMENTS", "optimizer-nan" => "NONFINITE", "optimizer-foreign-key" => "FOREIGN_KEY", _ => "FORMAT" };
                bool passed = gate == expectedGate && !decision.Accepted && decision.NativeAccepted is null && protectedBeforeCase == protectedAfterCase && (label is "optimizer-empty" or "optimizer-nan" ? native == true : parsed is null ? native is null : native == false && before == after);
                Cases.Add(new(label, passed, gate ?? "FULL_ACCEPTED", native, gate is null, before, after));
            }
            Demand(protectedBefore == ModelDigest(protectedModel!) + "/" + Sha(protectedOptimizer!.ExportPortableState(protectedBindings!).ToBytes()), "PROTECTED_TARGET_MUTATED");
            // Pure finalizer controls: fixed independent IDs; missing, failed, duplicate cannot become PASS.
            var honest = Required.Select(id => new Case(id, true, "synthetic-finalizer-only", null, null, null, null)).ToList();
            finalizerControls = FinalizeCases(honest) && !FinalizeCases(honest.Skip(1).ToArray()) && !FinalizeCases(honest.Concat([honest[0]]).ToArray()) && !FinalizeCases(honest.Select((x, i) => i == 0 ? x with { Passed = false } : x).ToArray());
            Demand(Count == 19, "ACTUAL_CALL_COUNT");
        }
        catch (Exception e) { fatal = e.ToString(); }
        var accepted = fatal is null && finalizerControls && FinalizeCases(Cases);
        process.Refresh();
        var receipt = new { schema = "q007-native-reader-v1", source = "project references to current native loader sources", process_id = Environment.ProcessId, required_case_ids = Required, cases = Cases, calls = Calls, native_load_attempts_including_format_parse = Count, attempts_this_process = Calls.Count, prior_attempt_calls = 1, train_calls = 0, optimizer_step_calls = 0, forward_calls = 0, generation_calls = 0, zero_call_evidence = "inspected isolated entry/setup; no hooks in product", positive_readback = positiveReadback, guarded_imports = guardedImports, finalizer_controls = finalizerControls, accepted, fatal, wall_ms = Clock.Elapsed.TotalMilliseconds, cpu_ms = (process.TotalProcessorTime - cpu0).TotalMilliseconds, peak_working_set_bytes = process.PeakWorkingSet64, loaded_assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFullPath(a.Location).StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).Select(a => new { path = a.Location, sha256 = Sha(File.ReadAllBytes(a.Location)) }).ToArray() };
        File.WriteAllText(Output + "/native-result-002.json", JsonSerializer.Serialize(receipt, Json).Replace("\r\n", "\n") + "\n", new UTF8Encoding(false));
        Console.WriteLine(JsonSerializer.Serialize(new { accepted, cases = Cases.Count, native_attempts = Count, fatal }));
        return accepted ? 0 : 2;
    }
    sealed record Case(string Id, bool Passed, string Reason, bool? NativeAccepted, bool? FullStateAccepted, string? BeforeDigest, string? AfterDigest);
}
