// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
namespace P1501Experiment;

// The only factor: four new lessons or two new ones plus two old ones.
internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P1501";
    const string Result = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly Panel[] Panels = [new("T1", "TRAIN", "C# result sign: 9-4 =", "+"), new("T2", "TRAIN", "C# result sign: 4-9 =", "-"),
        new("E1", "EXAM", "C# result sign: 8-3 =", "+"), new("E2", "EXAM", "C# result sign: 3-8 =", "-")];
    static readonly List<ArmResult> Arms = [];
    static readonly List<object> Steps = [];
    static int GenerationCalls, GenerationForwards, ScoringForwards, EffectiveUpdates, Materializations;
    static long TrainingPolicyForwards, TrainingReferenceForwards, Backwards, OptimizerCalls;
    static string Stage = "preparation";
    static LlmModelRandomStateSnapshot Rng = null!;
    static byte[] SavedWeights = [], SavedOptimizer = [], SavedRng = [];

    static int Main()
    {
        // A duplicate DLL call refuses before any writer can overwrite prior evidence.
        if (File.Exists(Result + "/runtime.claim")) { Console.Error.WriteLine("P1501_ALREADY_ISSUED"); return 3; }
        using var claim = new FileStream(Result + "/runtime.claim", FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime; var allocated = GC.GetTotalAllocatedBytes(true);
        try
        {
            PrepareInputs();
            var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
            foreach (var text in Panels.Select(p => p.Prompt).Concat(["+", "-"]))
                Require(tokenizer.Encode(text).SequenceEqual(Encoding.UTF8.GetBytes(text).Select(b => (int)b)), "TOKENIZER_BYTES");
            var rich = PreparePairs();
            var preferences = rich.Select(p => new LogicalDpoPreferenceExample(p.Prompt, p.Chosen, p.Rejected)
            { ChosenAuthorKind = p.ChosenAuthorship!.AuthorKind, RejectedAuthorKind = p.RejectedAuthorship!.AuthorKind }).ToArray();
            Materializations++;
            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
            Require(prepared.IsSuccess && prepared.Value is not null && prepared.Value.Count == 2, "MATERIALIZATION:" + prepared.ErrorCode);
            var batches = prepared.Value!;
            var material = new List<object>();
            for (int i = 0; i < batches.Count; i++)
            {
                var exact = (DpoBatch)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoExactPairMaterial), "CaptureAndValidate", 5, true), null,
                    batches[i].Batch, 256, 64, tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version)!;
                Require(exact.Admission!.ChosenAuthor == rich[i].ChosenAuthorship!.AuthorKind && exact.Admission.RejectedAuthor == rich[i].RejectedAuthorship!.AuthorKind, "ACTUAL_AUTHORS");
                Require(exact.ChosenIds.Data.Select(x => (int)x).SequenceEqual(tokenizer.Encode(rich[i].Prompt + rich[i].Chosen))
                    && exact.RejectedIds.Data.Select(x => (int)x).SequenceEqual(tokenizer.Encode(rich[i].Prompt + rich[i].Rejected)), "MATERIAL_FRAMING");
                material.Add(new { id = Panels[i].Id, source = "bound rich pair; native materializer", rich = rich[i], exact.Admission, exact.ExactMaterial,
                    chosen_ids = exact.ChosenIds.Data, rejected_ids = exact.RejectedIds.Data,
                    chosen_response_mask = exact.ChosenResponseMask!.Data, rejected_response_mask = exact.RejectedResponseMask!.Data,
                    batches[i].TeachingVector, batches[i].Weight });
            }
            Write("material.json", material);
            Write("schedule.json", new { A = new[] { "T2", "T2", "T2", "T2" }, B = new[] { "T2", "T1", "T2", "T1" },
                updates_per_arm = 4, new_T2_exposure_A = 4, new_T2_exposure_B = 2, publication_ids = new[] { 401, 402, 403, 404 },
                factor = "equal-total-update; NOT equal-new-data" });
            RunArm("A", [1, 1, 1, 1], tokenizer, rich, batches);
            RunArm("B", [1, 0, 1, 0], tokenizer, rich, batches);
            Require(Arms.Count == 2 && EffectiveUpdates == 8 && OptimizerCalls == 8 && GenerationCalls == 16 && ScoringForwards == 16, "PROGRAMME_INCOMPLETE");
            CheckBudget();
            Require(Arms[0].Start == Arms[1].Start && Arms[0].OptimizerBeforeSha == Arms[1].OptimizerBeforeSha, "AB_START_MISMATCH");
            Require(Arms[0].Before.SequenceEqual(Arms[1].Before), "AB_BEFORE_DIFFERS");
            process.Refresh();
            Write("before.json", Arms.Select(x => new { x.Arm, x.Before }));
            Write("after.json", Arms.Select(x => new { x.Arm, x.After }));
            Write("metrics.json", new { counts = Counts(), elapsed_seconds = Clock.Elapsed.TotalSeconds,
                cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds, allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocated,
                peak_working_set_bytes = process.PeakWorkingSet64, arms = Arms, steps = Steps,
                controls = new { constant_plus_correct = 2, constant_minus_correct = 2, denominator = 4, zero_update = "saved separate S0 before readouts" },
                resource_scope = "fixed A then B; includes restore/admission/writer/panel; no causal speedup claim" });
            Write("status.json", new { execution_status = "COMPLETED", learning_validity = "VALID_FOR_T1_RETENTION", training_performed = true,
                hypothesis_status = "MEASURED_REPLAY_CONTRAST", learned_arithmetic_rule_claimed = false, counts = Counts(),
                elapsed_seconds = Clock.Elapsed.TotalSeconds, process_id = Environment.ProcessId });
            Console.WriteLine($"P15 terminal: updates={EffectiveUpdates}, totalF={TotalForwards}, backward={Backwards}; A/B сохранены.");
            return 0;
        }
        catch (Exception error)
        {
            Write("failure.json", new { stage = Stage, error = error.ToString(), counts = Counts(), elapsed_seconds = Clock.Elapsed.TotalSeconds });
            Write("status.json", new { execution_status = "PARTIAL", learning_validity = "NOT_EVALUATED", hypothesis_status = "OPEN", stage = Stage, error = error.Message, counts = Counts() });
            Console.Error.WriteLine(error); return 1;
        }
        finally { Write("native-members.json", NativeAccess.ReachedMembers); }
    }

    static void PrepareInputs()
    {
        SavedWeights = File.ReadAllBytes(Bundle + "/S0.weights.bin"); SavedOptimizer = File.ReadAllBytes(Bundle + "/S0.optimizer.bin"); SavedRng = File.ReadAllBytes(Bundle + "/S0.rng.json");
        Rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(SavedRng)!;
        Require(AdamWPortableState.FromBytes(SavedOptimizer).Step == 400 && Rng.RandomStateStep == 400, "S0_STEP400");
        Require(Sha(SavedWeights) == "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec", "PINNED_S0");
        var train = File.ReadAllLines(Bundle + "/data.source.jsonl").Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => JsonDocument.Parse(x).RootElement.Clone()).ToArray();
        Require(train.Length == 2, "TRAIN_COUNT");
        for (int i = 0; i < 2; i++) Require(train[i].GetProperty("id").GetString() == Panels[i].Id && train[i].GetProperty("prompt").GetString() == Panels[i].Prompt && train[i].GetProperty("answer").GetString() == Panels[i].Gold, "TRAIN_BYTES");
        Write("inputs.json", new { bundle = Bundle, weights_sha256 = Sha(SavedWeights), optimizer_sha256 = Sha(SavedOptimizer), rng = Rng,
            optimizer_import = "complete keyed moments and step400", gold = Panels, trainable_layers = 1, total_layers = 1,
            unit_flow = "native DpoTrainer→LlmModel→TextGenerator; no trained Unit/Flow graph", config = "H64/V256/C64/L1/Q4/KV2/FF176; q/v rank4 alpha8 dropout0",
            readout = "maxNewTokens1,temp0,topK0,topP1,seed20261028,EOSnull; separate conditional Forward per prompt" });
        var sources = new[] { "11.DPO/DpoTrainer.cs", "11.DPO/Models/DpoExactPairMaterial.cs", "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs",
            "18.CapabilityTraining/LlmIngredientLogicalUnits.cs", "14.ContinuousLearning/Core/DpoTrainingGovernance.cs", "14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs",
            "14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs", "09.Inference/TextGenerator.cs", "03.TransformerModel/LlmModel.cs",
            "04.TrainingLoop/Optimizers/AdamW.cs", "experiments-v2/RP01-MICRO/P1501/Program.cs", "experiments-v2/RP01-MICRO/P1501/src/NativeAccess.cs",
            "experiments-v2/RP01-MICRO/P1501/src/byte-identity-tokenizer.json", "experiments-v2/RP01-MICRO/P1501/Run-Experiment.ps1" };
        Write("source-manifest.json", new { design_commit = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c", actual_head = File.ReadAllText(Result + "/head.txt").Trim(),
            before_first_model_call = true, sources = sources.Select(path => new { path, sha256 = Sha(File.ReadAllBytes(Root + "/" + path)) }),
            patch = "schedule only: A [1,1,1,1], B [1,0,1,0]; same prepared pairs/trainer factory/restore" });
    }
    static ContinuousLearning.DpoPair[] PreparePairs()
    {
        var sourceSha = Sha(File.ReadAllBytes(Bundle + "/data.source.jsonl"));
        return Panels.Take(2).Select(row =>
        {
            var pair = new ContinuousLearning.DpoPair(row.Prompt, row.Gold, row.Gold == "+" ? "-" : "+", "code-documentation", DateTimeOffset.UtcNow)
            { ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator), RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
                GovernanceDecision = new(true, false, ["sha256:" + sourceSha]), TeacherProvenance = TrainingTeacherProvenance.Deterministic("P15-PRIMARY-01." + row.Id) };
            var bound = DpoPairTrainingContentAuthority.Bind(pair); Require(bound.IsSuccess && bound.Value is not null, "BIND:" + bound.ErrorCode); return bound.Value!;
        }).ToArray();
    }
    static LlmModel BuildModel()
    {
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;
        LlmModel model; using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(config);
        LoraApplicator.ApplySeeded(model, Lora, 62002UL, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(Bundle + "/S0.weights.bin"); model.RestoreRandomState(Rng, new(Rng.TopologySha256, Rng.LoraConfigurationSha256)); return model;
    }
    static void RunArm(string arm, int[] schedule, BpeTokenizer tokenizer, ContinuousLearning.DpoPair[] rich, IReadOnlyList<DpoVectorBatch> batches)
    {
        Stage = arm + ": restore and native admission"; Console.WriteLine("P15 " + Stage);
        var watch = Stopwatch.StartNew(); var alloc = GC.GetTotalAllocatedBytes(true);
        using var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
        var folder = Result + "/" + arm; Directory.CreateDirectory(folder);
        var policy = BuildModel(); var reference = BuildModel(); foreach (var p in reference.Parameters()) p.Value.RequiresGrad = false;
        var start = State(policy); var referenceBefore = ParameterHash(reference, false);
        var cl = typeof(LegalTrainingTeacherAdmissionAuthority).Assembly;
        NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(NativeAccess.Type(cl, "ContinuousLearning.TrainingDataGovernanceAdmission"), "Validate", 1, true), null, new object?[] { rich }), "governance");
        var content = (DpoTrainingContentBatch)NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(typeof(DpoPairTrainingContentAuthority), "Project", 1, true), null, new object?[] { rich }), "content");
        var recipientType = NativeAccess.Type(typeof(DpoTrainer).Assembly, "DPO.DpoProjectLoraRecipient");
        var adapters = Lora.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(0, target)!).ToArray();
        var recipient = NativeAccess.Invoke(NativeAccess.Method(recipientType, "Capture", 4, true), null, policy, reference, adapters, Lora)!;
        var bindings = (IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType, "Bindings").GetValue(recipient)!;
        var profile = (DpoExecutionProfile)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoExecutionProfile), "Capture", 2, true), null, batches[0].Batch, bindings)!;
        var optimizer = AdamWPortableState.FromBytes(SavedOptimizer);
        bool SourceMatches() => File.ReadAllBytes(Bundle + "/S0.weights.bin").SequenceEqual(SavedWeights)
            && File.ReadAllBytes(Bundle + "/S0.optimizer.bin").SequenceEqual(SavedOptimizer) && File.ReadAllBytes(Bundle + "/S0.rng.json").SequenceEqual(SavedRng)
            && optimizer.ToBytes().SequenceEqual(SavedOptimizer);
        var proof = (DpoContinuationProof)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoContinuationProof), "IssueVerified", 5, true), null,
            profile, optimizer, Rng, Path.GetFullPath(Bundle), (Func<bool>)SourceMatches)!;
        var created = LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, RandomNumberGenerator.GetBytes(32));
        Require(created.IsSuccess && created.Value is not null, "LEGAL:" + created.ErrorCode); var legal = created.Value!;
        var live = true;
        var issue = NativeAccess.Method(NativeAccess.Type(cl, "ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority"), "Issue", 8, true); var args = issue.GetParameters();
        var authority = (IServerOwnedDpoTrainingLeaseBroker)NativeAccess.Invoke(issue, null,
            NativeAccess.DelegateFor(args[0].ParameterType, legal, "ValidateBatch"), (Func<bool>)(() => live), null,
            NativeAccess.DelegateFor(args[3].ParameterType, legal, "SealLogicalCapabilityReplay"), NativeAccess.DelegateFor(args[4].ParameterType, legal, "VerifyLogicalCapabilityReplay"),
            NativeAccess.DelegateFor(args[5].ParameterType, legal, "SealLogicalCapabilityExecutableManifest"), NativeAccess.DelegateFor(args[6].ParameterType, legal, "VerifyLogicalCapabilityExecutableManifest"),
            NativeAccess.DelegateFor(args[7].ParameterType, legal, "ValidateBatch"))!;
        var leased = authority.AcquireCodeDocumentationTrainingLease(content, "P15-PRIMARY-01.arm-" + arm);
        Require(leased.IsSuccess && leased.Value is not null, "LEASE:" + leased.ErrorCode); using var lease = leased.Value!;
        try
        {
            var capability = lease.IssueDpoTrainerMutationAdmissionCapability(); Require(capability.IsSuccess, "CAPABILITY:" + capability.ErrorCode);
            var trainer = (DpoTrainer)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoTrainer), "CreateForProjectLora", 11, true), null,
                policy, reference, folder + "/checkpoints", capability.Value, recipient, profile, proof, null,
                (Func<int, LlmModelRandomStateSnapshot>)(step => policy.CaptureRandomState(Rng.TopologySha256, Rng.LoraConfigurationSha256, step)),
                (Action<LlmModelRandomStateSnapshot>)(state => policy.RestoreRandomState(state, new(Rng.TopologySha256, Rng.LoraConfigurationSha256))), 2)!;
            Require(trainer.TryRestoreContinuationState(Rng, optimizer), "CONTINUATION_RESTORE");
            var initialOptimizer = trainer.ExportOptimizerState();
            Require(initialOptimizer.Step == 400 && initialOptimizer.ToBytes().SequenceEqual(SavedOptimizer), "EXACT_OPTIMIZER_RESTORE");
            Require(State(policy) == start, "RESTORE_CHANGED_POLICY");
            var settings = trainer.OptimizerSettings;
            Require(settings.LearningRate == 1e-5f && settings.WeightDecay == .01f && settings.Beta1 == .9f && settings.Beta2 == .95f && settings.Epsilon == 1e-8f, "EFFECTIVE_CONFIG");
            Write(arm + "/effective.json", new { settings, beta = .1, clipping = "none", optimizer_step = initialOptimizer.Step, restore_exact = true, rng = Rng,
                trainable_parameters = bindings.Sum(b => b.Parameter.Value.Data.Length), total_parameters = policy.Parameters().Sum(p => p.Value.Data.Length),
                reference = "independent immutable S0", passport = "deterministic no external teacher, native bound content" });
            SavePaidState(arm + "/before", policy, initialOptimizer);
            Stage = arm + ": before"; var before = Panels.Select(p => Read(policy, tokenizer, p)).ToArray(); Write(arm + "/before.json", before);
            Require(before.Single(p => p.Id == "T1").Correct, "INVALID_UNQUALIFIED_T1_BEFORE");
            var priorValues = bindings.ToDictionary(x => x.Key, x => x.Parameter.Value.Data.ToArray()); var priorMoments = initialOptimizer.Entries.ToDictionary(x => x.Key);
            var trainingWatch = Stopwatch.StartNew(); var trainAlloc = GC.GetTotalAllocatedBytes(true); var trainCpu = process.TotalProcessorTime;
            var armPolicyF = TrainingPolicyForwards; var armRefF = TrainingReferenceForwards; var armBack = Backwards;
            for (int i = 0; i < 4; i++)
            {
                CheckBudget(); Stage = arm + ": update " + (401 + i);
                var timing = new DpoStepVectorTiming(); var stepClock = Stopwatch.StartNew();
                var stepBefore = trainer.ExportOptimizerState().Step; DpoMetrics? metrics = null;
                try { metrics = trainer.StepVector(new[] { batches[schedule[i]] }, 401 + i, timing); }
                finally
                {
                    var observed = trainer.ExportOptimizerState(); var calls = timing.Snapshot(); EffectiveUpdates += observed.Step - stepBefore;
                    TrainingPolicyForwards += calls.PolicyForward.CompletedCalls; TrainingReferenceForwards += calls.ReferenceForward.CompletedCalls;
                    Backwards += calls.Backward.CompletedCalls; OptimizerCalls += calls.ApplyOptimizer.CompletedCalls;
                    SavePaidState(arm + "/step-" + (401 + i), policy, observed);
                    var record = new { arm, pair = Panels[schedule[i]].Id, publication_step = 401 + i, optimizer_before = stepBefore, optimizer_after = observed.Step,
                        metrics, timing = calls, elapsed_seconds = stepClock.Elapsed.TotalSeconds, counts = Counts() };
                    Steps.Add(record); Write(arm + "/step-" + (401 + i) + ".json", record);
                }
                Require(trainer.ExportOptimizerState().Step == 401 + i, "UPDATE_STEP_MISMATCH");
            }
            trainingWatch.Stop(); var trainingAllocated = GC.GetTotalAllocatedBytes(true) - trainAlloc; var trainingCpu = (process.TotalProcessorTime - trainCpu).TotalSeconds;
            var finalOptimizer = trainer.ExportOptimizerState(); var end = State(policy);
            var delta = bindings.Select(b => new { b.Key, changed = b.Parameter.Value.Data.Zip(priorValues[b.Key]).Count(v => v.First != v.Second),
                max_abs = b.Parameter.Value.Data.Zip(priorValues[b.Key]).Max(v => Math.Abs((double)v.First - v.Second)),
                l2 = Math.Sqrt(b.Parameter.Value.Data.Zip(priorValues[b.Key]).Sum(v => Math.Pow((double)v.First - v.Second, 2))) }).ToArray();
            var momentDelta = finalOptimizer.Entries.Select(e => new { e.Key, e.Dimensions,
                first_changed = e.FirstMoment.Zip(priorMoments[e.Key].FirstMoment).Count(v => v.First != v.Second),
                second_changed = e.SecondMoment.Zip(priorMoments[e.Key].SecondMoment).Count(v => v.First != v.Second) }).ToArray();
            var frozen = start.Frozen == end.Frozen; var referenceSame = referenceBefore == ParameterHash(reference, false);
            Write(arm + "/state-delta.json", new { start, end, delta, momentDelta, frozen_unchanged = frozen, reference_unchanged = referenceSame,
                rng_unchanged_excluding_step = start.Rng == end.Rng, optimizer_before = initialOptimizer.Step, optimizer_after = finalOptimizer.Step });
            Require(frozen && referenceSame && delta.Sum(x => x.changed) > 0, "STATE_UPDATE_GUARD");
            Stage = arm + ": after"; var after = Panels.Select(p => Read(policy, tokenizer, p)).ToArray(); Write(arm + "/after.json", after);
            Require(before.Select(p => (p.Id, p.Kind, p.Gold)).Distinct().Count() == 4 && before.Select(p => (p.Id, p.Kind, p.Gold)).SequenceEqual(after.Select(p => (p.Id, p.Kind, p.Gold))), "PANEL_MEMBERSHIP");
            process.Refresh();
            var summary = new ArmResult(arm, start, end, Sha(initialOptimizer.ToBytes()), before, after, 400, finalOptimizer.Step, delta.Sum(x => x.changed),
                TrainingPolicyForwards - armPolicyF, TrainingReferenceForwards - armRefF, Backwards - armBack,
                schedule.Count(x => x == 1), schedule.Count(x => x == 0), trainingWatch.Elapsed.TotalSeconds, trainingCpu, trainingAllocated,
                watch.Elapsed.TotalSeconds, (process.TotalProcessorTime - cpu).TotalSeconds, GC.GetTotalAllocatedBytes(true) - alloc, process.PeakWorkingSet64);
            Arms.Add(summary); Write("arms.json", Arms);
            Console.WriteLine($"P15 {arm}: 400→{finalOptimizer.Step}; T1 {before[0].Text}→{after[0].Text}; T2 {before[1].Text}→{after[1].Text}");
        }
        finally { live = false; }
    }
    static Readout Read(LlmModel model, BpeTokenizer tokenizer, Panel p)
    {
        CheckBudget();
        var generated = new TextGenerator(model, tokenizer).GenerateWithFirstDecision(p.Prompt, 1, 0f, 0, 1f, 20261028, null, CancellationToken.None);
        GenerationCalls++; GenerationForwards += generated.PrefillForwardCalls + generated.DecodeForwardCalls;
        var ids = tokenizer.Encode(p.Prompt).ToArray();
        var logits = model.Forward(new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length)), training: false); ScoringForwards++;
        var offset = (logits.Shape.Dimensions[1] - 1) * 256; var last = logits.Data.Skip(offset).Take(256).ToArray();
        var max = last.Max(); var logZ = max + Math.Log(last.Sum(x => Math.Exp(x - max)));
        return new(p.Id, p.Kind, p.Gold, generated.Receipt.Text, generated.Receipt.Text == p.Gold, generated.Decision.SelectedTokenId,
            last[43] - logZ, last[45] - logZ, generated.Receipt.StopReason, generated.Receipt.GeneratedTokenCount, generated.PrefillForwardCalls + generated.DecodeForwardCalls);
    }
    static void SavePaidState(string prefix, LlmModel model, AdamWPortableState state)
    {
        var errors = new List<string>();
        try { model.SaveCheckpoint(Result + "/" + prefix + ".weights.bin"); } catch (Exception e) { errors.Add("weights:" + e); }
        try { File.WriteAllBytes(Result + "/" + prefix + ".optimizer.bin", state.ToBytes()); } catch (Exception e) { errors.Add("optimizer:" + e); }
        try { Write(prefix + ".rng.json", model.CaptureRandomState(Rng.TopologySha256, Rng.LoraConfigurationSha256, state.Step)); } catch (Exception e) { errors.Add("rng:" + e); }
        if (errors.Count > 0) { Write(prefix + ".save-errors.json", errors); throw new IOException("PAID_STATE_SAVE_PARTIAL:" + prefix); }
    }
    static StateSignature State(LlmModel m) => new(ParameterHash(m, true), ParameterHash(m, false), Sha(JsonSerializer.SerializeToUtf8Bytes(m.CaptureRandomState(Rng.TopologySha256, Rng.LoraConfigurationSha256, 0))));
    static string ParameterHash(LlmModel m, bool trainable)
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        foreach (var e in m.GetCheckpointParameterEntries().Where(e => e.Parameter.Value.RequiresGrad == trainable).OrderBy(e => e.Key, StringComparer.Ordinal))
        { writer.Write(e.Key); foreach (var d in e.Parameter.Value.Shape.Dimensions) writer.Write(d); foreach (var v in e.Parameter.Value.Data) writer.Write(v); }
        writer.Flush(); return Sha(stream.ToArray());
    }
    static long TotalForwards => GenerationForwards + ScoringForwards + TrainingPolicyForwards + TrainingReferenceForwards;
    static object Counts() => new { generation_calls = GenerationCalls, generation_forward = GenerationForwards, scoring_forward = ScoringForwards,
        training_policy_forward = TrainingPolicyForwards, training_reference_forward = TrainingReferenceForwards, total_forward = TotalForwards,
        backward = Backwards, optimizer_calls = OptimizerCalls, effective_updates = EffectiveUpdates, materializations = Materializations, bootstrap_updates = 0, store_calls = 0, external_teacher_calls = 0 };
    static void CheckBudget() { Require(TotalForwards <= 64 && Backwards <= 16 && EffectiveUpdates <= 8, "BUDGET_EXCEEDED"); Require(Clock.Elapsed.TotalSeconds <= 1200, "RUNTIME_DEADLINE"); }
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Write(string name, object value) => File.WriteAllText(Result + "/" + name, JsonSerializer.Serialize(value, Json) + "\n", new UTF8Encoding(false));
    sealed record Panel(string Id, string Kind, string Prompt, string Gold);
    sealed record StateSignature(string Trainable, string Frozen, string Rng);
    sealed record Readout(string Id, string Kind, string Gold, string Text, bool Correct, int TokenId, double LogPlus, double LogMinus, string StopReason, int GeneratedTokens, int ForwardCalls);
    sealed record ArmResult(string Arm, StateSignature Start, StateSignature End, string OptimizerBeforeSha, Readout[] Before, Readout[] After,
        int OptimizerBefore, int OptimizerAfter, int ChangedParameters, long PolicyForwards, long ReferenceForwards, long Backwards,
        int T2Exposures, int T1Exposures, double TrainingSeconds, double TrainingCpuSeconds, long TrainingAllocatedBytes,
        double ElapsedSeconds, double CpuSeconds, long AllocatedBytes, long ProcessPeakBytes);
}
