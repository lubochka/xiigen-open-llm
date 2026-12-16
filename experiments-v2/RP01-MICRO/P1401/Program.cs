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
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P1401Experiment;

// One attempt: 4 common readings, then Store→Prepare→StepVector→4 readings in A and B.
internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P1401";
    const string InitialResult = Host + "/results/attempt-0001";
    static readonly bool Continuing = Environment.GetCommandLineArgs().Contains("--continue-after-prerequisite-repair");
    static readonly string Result = Continuing ? InitialResult + "/continuation-01" : InitialResult;
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    static readonly string TopologySha = ShaText("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj");
    static readonly string LoraSha = ShaText("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1");
    static readonly LoraConfig Lora = new() { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32); // A new authority only of this H; the salt is not published.
    static readonly List<object> Arms = [];
    static readonly List<object> After = [];
    static int Forward, Backward, Updates, Adds, Gets, Materializations, Generations;
    static readonly Panel[] Panels = [new("T1", "C# result sign: 9-4 =", "+"), new("T2", "C# result sign: 4-9 =", "-"),
        new("E1", "C# result sign: 8-3 =", "+"), new("E2", "C# result sign: 3-8 =", "-")];

    static int Main()
    {
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var allocation = GC.GetTotalAllocatedBytes(true);
        try
        {
            // A second start of the executable is forbidden even when the PowerShell entry is bypassed.
            using var runtimeClaim = new FileStream(Result + "/runtime.claim", FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            if (Continuing)
            {
                using var prior = JsonDocument.Parse(File.ReadAllBytes(InitialResult + "/status.json"));
                var counts = prior.RootElement.GetProperty("counts");
                Require(prior.RootElement.GetProperty("execution").GetString() == "INCOMPLETE"
                    && counts.GetProperty("forward").GetInt32() == 4 && counts.GetProperty("updates").GetInt32() == 0
                    && counts.GetProperty("store_add").GetInt32() == 1 && counts.GetProperty("store_get_all").GetInt32() == 0,
                    "CONTINUATION_PRIOR_STATE_MISMATCH");
                Forward = 4; Generations = 4; Adds = 1;
                Write("continuation-link.json", new { prior = InitialResult, prior_exit = 1,
                    prior_counts = counts.Clone(), reuse = "before.json, acquisition.json, S0-state.json; no repeated Generate",
                    repair = "canonical Deterministic(no external teacher) passport + native Bind; preserved through carrier",
                    authorization = "2026-10-28 sequential programme: repair local prerequisites; parent bounded continuation order",
                    extra_store_add = "one failed prerequisite Add retained separately from two planned A/B calls" });
            }
            Write("status.json", new { execution = "RUNNING", learning = "OPEN", process_id = Environment.ProcessId,
                process_start_utc = process.StartTime.ToUniversalTime(), budgets = new { updates = 2, backward = 4, forward = 20 } });
            PrepareInputs();
            var tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
            foreach (var text in Panels.Select(x => x.Prompt).Concat(["+", "-"]))
                Require(tokenizer.Encode(text).SequenceEqual(Encoding.UTF8.GetBytes(text).Select(x => (int)x)), "TOKENIZER_MISMATCH");
            var baseline = BuildModel();
            var initial = State(baseline);
            Write("S0-state.json", initial);
            Write("model.json", new { baseline.Config, lora = Lora, total_layers = 1, trainable_layers = 1,
                trainable_parameters = baseline.Parameters().Where(p => p.Value.RequiresGrad).Sum(p => p.Value.Data.Length),
                total_parameters = baseline.Parameters().Sum(p => p.Value.Data.Length), unit = "LogicalDpoTrainingUnit", flow = "Store → Prepare → StepVector → GenerateDetailed",
                optimizer = new { origin = "fresh DPO; donor SFT400 lineage only", step = 0, lr = 1e-5, beta = .1, beta1 = .9, beta2 = .95, epsilon = 1e-8, weight_decay = .01,
                    clipping = "native StepVector performs no clipping; no experimental clipping added" } });
            Write("gold.json", new { rows = Panels, chosen_author = DpoPairSideAuthorKind.DeterministicGenerator,
                rejected_author = DpoPairSideAuthorKind.LocalModel, derived_before_consumer = true, constant_plus_control_correct = 2 });
            var before = Continuing
                ? JsonSerializer.Deserialize<Readout[]>(File.ReadAllBytes(InitialResult + "/before.json"), Json)!
                : Panels.Select(p => Read(baseline, tokenizer, p)).ToArray();
            if (Continuing)
            {
                var original = JsonSerializer.Deserialize<StateSignature>(File.ReadAllBytes(InitialResult + "/S0-state.json"), Json)!;
                Require(original == initial, "CONTINUATION_S0_DIFFERS");
            }
            Write("before.json", before);
            var t2 = before.Single(x => x.Id == "T2");
            Require(t2.Text != "-", "FIXTURE_MISMATCH_T2_ALREADY_CORRECT");
            Require(before.Single(x => x.Id == "T1").Correct, "BEFORE_LEARNED_T1_NOT_PRESENT");
            var captureTime = DateTimeOffset.UtcNow;
            if (Continuing)
            {
                using var acquisition = JsonDocument.Parse(File.ReadAllBytes(InitialResult + "/acquisition.json"));
                var savedPair = acquisition.RootElement.GetProperty("pair");
                Require(savedPair.GetProperty("Rejected").GetString() == t2.Text && savedPair.GetProperty("rejected_sha256").GetString() == ShaText(t2.Text), "CONTINUATION_ACQUISITION_MISMATCH");
                captureTime = savedPair.GetProperty("CapturedAt").GetDateTimeOffset();
            }
            var pair = new ContinuousLearning.DpoPair(t2.Prompt, "-", t2.Text, "code-documentation", captureTime)
            {
                ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
                RejectedAuthorship = new(DpoPairSideAuthorKind.LocalModel),
                GovernanceDecision = new(true, false, ["sha256:" + ShaText(t2.Prompt + "\n-\n" + t2.Text)]),
                TeacherProvenance = TrainingTeacherProvenance.Deterministic("P14-PRIMARY-01.local-acquisition")
            };
            var binding = DpoPairTrainingContentAuthority.Bind(pair);
            Require(binding.IsSuccess && binding.Value is not null, "PAIR_CONTENT_BIND_REFUSED:" + binding.ErrorCode);
            pair = binding.Value!;
            // The receipt is fixed before the first Add; the reference of the authorship is not used by the restorer.
            Write("acquisition.json", new { source = "actual S0 T2 GenerateDetailed via GenerateWithFirstDecision", receipt = t2,
                pair = PairJson(pair), input_model = initial, external_teacher_calls = 0 });
            var negative = pair with { RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator) };
            var negativeA = PairCarrier.Roundtrip(negative, true);
            var negativeB = PairCarrier.Roundtrip(negative, false);
            var negativeEqual = JsonSerializer.Serialize(negativeA, Json) == JsonSerializer.Serialize(negativeB, Json);
            Write("negative-control.json", new { kind = "pure serialization; no Store/model/training", A = negativeA, B = negativeB, equal = negativeEqual });
            Require(negativeEqual, "NEGATIVE_CONTROL_DIFFERS");
            RunArm("A", pair, tokenizer, before, initial);
            RunArm("B", pair, tokenizer, before, initial);
            Require(Updates >= 1 && Updates <= 2 && Forward <= 20 && Backward <= 4, "BUDGET_OR_LEARNING_INCOMPLETE");
            process.Refresh();
            Write("metrics.json", new { elapsed_seconds = Clock.Elapsed.TotalSeconds, cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds,
                allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocation, peak_working_set_bytes = process.PeakWorkingSet64,
                counts = Counts(), raw_arithmetic_accuracy_before = before.Count(x => x.Correct), panel_size = 4,
                constant_plus_control_correct = 2, qualification = "T1 recall retained; conditional arithmetic rule/generalization unproven", arms = Arms });
            Write("status.json", new { execution = "COMPLETE", learning = "VALID_LOCAL_UPDATE_AND_T1_RETENTION",
                hypothesis = "PROVENANCE_PRESERVED_B; INTENTIONAL_LOSS_A", accuracy_gain_claimed = false, counts = Counts(), elapsed_seconds = Clock.Elapsed.TotalSeconds });
            Console.WriteLine($"P14 terminal: updates={Updates}; Forward={Forward}; Backward={Backward}; A/B сохранены.");
            return 0;
        }
        catch (Exception error)
        {
            Write("failure.json", new { exception = error.ToString(), elapsed_seconds = Clock.Elapsed.TotalSeconds, counts = Counts(), arms = Arms });
            Write("status.json", new { execution = "INCOMPLETE", learning = "OPEN", error = error.Message, counts = Counts() });
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { Write("native-members.json", NativeAccess.ReachedMembers); }
    }

    static void PrepareInputs()
    {
        using var bundle = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/bundle.json"));
        var declared = bundle.RootElement.GetProperty("files").EnumerateArray().ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("sha256").GetString()!);
        var inputs = new List<object>();
        foreach (var name in new[] { "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "generation.json", "tokenizer.json", "data.source.jsonl", "data.material.json" })
        {
            var actual = Sha(File.ReadAllBytes(Bundle + "/" + name));
            inputs.Add(new { name, sha256 = actual, declared = declared[name] });
            Require(actual == declared[name], "DONOR_IDENTITY:" + name);
        }
        Require(declared["S0.weights.bin"] == "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec", "CARD_WEIGHTS");
        var donor = AdamWPortableState.FromBytes(File.ReadAllBytes(Bundle + "/S0.optimizer.bin"));
        Require(donor.Step == 400, "DONOR_SFT_STEP");
        Write("inputs.json", new { inputs, donor_sft_step = donor.Step, sft_moments_imported = false });
        var sources = new[] { "09.Inference/TextGenerator.cs", "14.ContinuousLearning/Core/Core.cs", "14.ContinuousLearning/Feedback/FileDpoPairStore.cs",
            "18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs", "18.CapabilityTraining/LlmIngredientLogicalUnits.cs", "11.DPO/DpoTrainer.cs",
            "11.DPO/Models/DpoBatch.cs", "11.DPO/Models/DpoExactPairMaterial.cs", "11.DPO/Models/DpoTrainerPairAdmission.cs",
            "14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs", "14.ContinuousLearning/Core/DpoTrainingGovernance.cs",
            "14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs", "04.TrainingLoop/Optimizers/AdamW.cs",
            "03.TransformerModel/LlmModel.cs", "01.Tokenizer/BpeTokenizer.cs", "10.LoRA/LoraApplicator.cs",
            "experiments-v2/RP01-MICRO/P1401/Program.cs", "experiments-v2/RP01-MICRO/P1401/src/PairCarrier.cs", "experiments-v2/RP01-MICRO/P1401/src/NativeAccess.cs",
            "experiments-v2/RP01-MICRO/P1401/src/byte-identity-tokenizer.json", "experiments-v2/RP01-MICRO/P1401/Run-Experiment.ps1" };
        Write("source-manifest.json", new { design_commit = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c", actual_head = File.ReadAllText(Result + "/head.txt").Trim(),
            before_first_model_call = true, source = sources.Select(path => new { path, sha256 = Sha(File.ReadAllBytes(Root + "/" + path)) }),
            patch = "PairCarrier.Encode: A rejected kind := chosen kind; B rejected kind := rejected kind; all other calls shared" });
    }

    static LlmModel BuildModel()
    {
        using var generation = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
        var config = JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())!;
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(config);
        LoraApplicator.ApplySeeded(model, Lora, 62002UL, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(Bundle + "/S0.weights.bin");
        model.RestoreRandomState(JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Bundle + "/S0.rng.json"))!, new(TopologySha, LoraSha));
        return model;
    }

    static void RunArm(string arm, ContinuousLearning.DpoPair acquired, BpeTokenizer tokenizer, Readout[] before, StateSignature initial)
    {
        Console.WriteLine($"P14 {arm}: Store -> Prepare -> native StepVector");
        var watch = Stopwatch.StartNew();
        var allocation = GC.GetTotalAllocatedBytes(true);
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var folder = Result + "/" + arm;
        Directory.CreateDirectory(folder);
        var policy = BuildModel();
        var reference = BuildModel();
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        Require(State(policy) == initial, "INDEPENDENT_S0_RESTORE:" + arm);
        var refBefore = HashParameters(reference.Parameters());
        var carrier = PairCarrier.Roundtrip(acquired, arm == "A");
        Write(arm + "/carrier.json", carrier);
        var cl = typeof(LegalTrainingTeacherAdmissionAuthority).Assembly;
        var storeType = NativeAccess.Type(cl, "ContinuousLearning.FileDpoPairStore");
        var constructor = storeType.GetConstructors().Single(c => c.GetParameters().Length == 10);
        var args = constructor.GetParameters().Select(p => p.DefaultValue).ToArray();
        args[0] = folder + "/store";
        var store = constructor.Invoke(args);
        Adds++;
        var addResult = NativeAccess.Invoke(NativeAccess.Method(storeType, "Add", 1, false), store, carrier.Decode())!;
        var storeAdmitted = (bool)addResult.GetType().GetProperty("IsSuccess")!.GetValue(addResult)!;
        Write(arm + "/store-add.json", new { success = storeAdmitted,
            error_code = addResult.GetType().GetProperty("ErrorCode")!.GetValue(addResult),
            error_message = addResult.GetType().GetProperty("ErrorMessage")!.GetValue(addResult) });
        if (!storeAdmitted && arm == "A")
        {
            Arms.Add(new { arm, admitted = false, stage = "Store.Add", error = addResult.GetType().GetProperty("ErrorCode")!.GetValue(addResult), updates = 0, state_unchanged = State(policy) == initial });
            Write("arms.json", Arms);
            return;
        }
        var pairId = (string)NativeAccess.RequireOk(addResult, "Store.Add");
        Gets++;
        var stored = (IReadOnlyList<ContinuousLearning.DpoPair>)NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(storeType, "GetAll", 0, false), store), "Store.GetAll");
        Require(stored.Count == 1, "STORE_COUNT");
        var pair = stored[0]; // The only source of the consumer is the Store row really read.
        Write(arm + "/stored.json", new { pair_id = pairId, pair = PairJson(pair) });
        var preferences = stored.Select(p => new LogicalDpoPreferenceExample(p.Prompt, p.Chosen, p.Rejected)
        {
            ChosenAuthorKind = p.ChosenAuthorship?.AuthorKind, RejectedAuthorKind = p.RejectedAuthorship?.AuthorKind
        }).ToArray();
        Materializations++;
        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer);
        Write(arm + "/materialization-admission.json", new { prepared.IsSuccess, prepared.ErrorCode, prepared.ErrorMessage,
            preference_authors = preferences.Select(p => new { p.ChosenAuthorKind, p.RejectedAuthorKind }),
            training_content_provenance = "null, as native CodeDocumentation DpoTrainingExecution mapping; no oracle attestation fabricated" });
        if (!prepared.IsSuccess || prepared.Value is null)
        {
            if (arm == "B") throw new InvalidOperationException("B_MATERIALIZATION_REFUSED:" + prepared.ErrorCode);
            Arms.Add(new { arm, admitted = false, error = prepared.ErrorCode, updates = 0,
                author_sides_preserved = (pair.ChosenAuthorship!.AuthorKind == acquired.ChosenAuthorship!.AuthorKind ? 1 : 0)
                    + (pair.RejectedAuthorship!.AuthorKind == acquired.RejectedAuthorship!.AuthorKind ? 1 : 0),
                state_unchanged = State(policy) == initial, after = "not applicable: legitimate A refusal" });
            Write("arms.json", Arms);
            return;
        }
        var batches = prepared.Value!;
        Require(batches.Count == 1, "BATCH_COUNT");
        var exactType = typeof(DpoExactPairMaterial);
        var exact = (DpoBatch)NativeAccess.Invoke(NativeAccess.Method(exactType, "CaptureAndValidate", 5, true), null,
            batches[0].Batch, policy.Config.VocabSize, policy.Config.ContextLen, tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version)!;
        Require(exact.Admission!.ChosenAuthor == pair.ChosenAuthorship!.AuthorKind && exact.Admission.RejectedAuthor == pair.RejectedAuthorship!.AuthorKind, "MATERIAL_AUTHORS_NOT_STORE");
        Write(arm + "/consumed-material.json", new { pair_id = pairId, source = "Store.GetAll[0]", raw = PairJson(pair), exact.MaterialVersion,
            exact.Admission, exact.ExactMaterial, chosen_ids = exact.ChosenIds.Data, rejected_ids = exact.RejectedIds.Data,
            chosen_mask = exact.ChosenMask.Data, rejected_mask = exact.RejectedMask.Data,
            chosen_response_mask = exact.ChosenResponseMask!.Data, rejected_response_mask = exact.RejectedResponseMask!.Data,
            teaching_vector = batches[0].TeachingVector });
        var textsPreserved = pair.Prompt == acquired.Prompt && pair.Chosen == acquired.Chosen && pair.Rejected == acquired.Rejected;
        var authorSidesPreserved = (pair.ChosenAuthorship.AuthorKind == acquired.ChosenAuthorship!.AuthorKind ? 1 : 0)
            + (pair.RejectedAuthorship.AuthorKind == acquired.RejectedAuthorship!.AuthorKind ? 1 : 0);
        Require(textsPreserved, "TEXT_IDENTITY_LOSS");
        var governance = NativeAccess.Type(cl, "ContinuousLearning.TrainingDataGovernanceAdmission");
        _ = NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(governance, "Validate", 1, true), null, new object?[] { stored.ToArray() }), "governance");
        var contentType = NativeAccess.Type(cl, "ContinuousLearning.DpoPairTrainingContentAuthority");
        var content = (DpoTrainingContentBatch)NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(contentType, "Project", 1, true), null, new object?[] { stored.ToArray() }), "content");
        var dpo = typeof(DpoTrainer).Assembly;
        var adapters = Enumerable.Range(0, policy.Blocks.Count).SelectMany(block => Lora.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!)).ToArray();
        var recipientType = NativeAccess.Type(dpo, "DPO.DpoProjectLoraRecipient");
        var recipient = NativeAccess.Invoke(NativeAccess.Method(recipientType, "Capture", 4, true), null, policy, reference, adapters, Lora)!;
        var bindings = (IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType, "Bindings").GetValue(recipient)!;
        var profileType = NativeAccess.Type(dpo, "DPO.DpoExecutionProfile");
        var profile = (DpoExecutionProfile)NativeAccess.Invoke(NativeAccess.Method(profileType, "Capture", 2, true), null, batches[0].Batch, bindings)!;
        var legal = LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(), 0, Salt).Value!;
        var live = true;
        var serverType = NativeAccess.Type(cl, "ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority");
        var issue = NativeAccess.Method(serverType, "Issue", 8, true);
        var parameters = issue.GetParameters();
        var authority = (IServerOwnedDpoTrainingLeaseBroker)NativeAccess.Invoke(issue, null, new object?[] {
            NativeAccess.DelegateFor(parameters[0].ParameterType, legal, "ValidateBatch"), (Func<bool>)(() => live), null,
            NativeAccess.DelegateFor(parameters[3].ParameterType, legal, "SealLogicalCapabilityReplay"),
            NativeAccess.DelegateFor(parameters[4].ParameterType, legal, "VerifyLogicalCapabilityReplay"),
            NativeAccess.DelegateFor(parameters[5].ParameterType, legal, "SealLogicalCapabilityExecutableManifest"),
            NativeAccess.DelegateFor(parameters[6].ParameterType, legal, "VerifyLogicalCapabilityExecutableManifest"),
            NativeAccess.DelegateFor(parameters[7].ParameterType, legal, "ValidateBatch") })!;
        using var lease = authority.AcquireCodeDocumentationTrainingLease(content, "P14-PRIMARY-01.arm-" + arm).Value
            ?? throw new InvalidOperationException("LEASE_REFUSED");
        var capability = lease.IssueDpoTrainerMutationAdmissionCapability();
        Require(capability.IsSuccess, "CAPABILITY_REFUSED:" + capability.ErrorCode);
        var trainer = (DpoTrainer)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoTrainer), "CreateForProjectLora", 11, true), null,
            policy, reference, folder + "/checkpoints", capability.Value, recipient, profile, null, null,
            (Func<int, LlmModelRandomStateSnapshot>)(step => policy.CaptureRandomState(TopologySha, LoraSha, step)),
            (Action<LlmModelRandomStateSnapshot>)(state => policy.RestoreRandomState(state, new(TopologySha, LoraSha))), 2)!;
        var optimizerBefore = trainer.ExportOptimizerState();
        Require(optimizerBefore.Step == 0, "FRESH_DPO_STEP_NOT_ZERO");
        Write(arm + "/optimizer-before.json", OptimizerJson(optimizerBefore));
        File.WriteAllBytes(folder + "/optimizer-before.bin", optimizerBefore.ToBytes());
        var start = State(policy);
        var valuesBefore = bindings.Select(x => (x.Key, Values: x.Parameter.Value.Data.ToArray())).ToArray();
        var timing = new DpoStepVectorTiming();
        DpoMetrics training;
        try { training = trainer.StepVector(batches, 1, timing); } // The only real training call of the arm.
        finally
        {
            var observed = trainer.ExportOptimizerState();
            Updates += observed.Step - optimizerBefore.Step;
            var observedCalls = timing.Snapshot();
            Forward += (int)(observedCalls.ReferenceForward.CompletedCalls + observedCalls.PolicyForward.CompletedCalls);
            Backward += (int)observedCalls.Backward.CompletedCalls;
            File.WriteAllBytes(folder + "/optimizer-at-step-return.bin", observed.ToBytes());
            policy.SaveCheckpoint(folder + "/policy-at-step-return.weights.bin");
            Write(arm + "/step-return.json", new { observed.Step, completed_calls = observedCalls, counts = Counts(),
                note = "saved even on exception; incomplete calls, if any, are not claimed completed" });
        }
        var counts = timing.Snapshot();
        var trainingForwards = (int)(counts.ReferenceForward.CompletedCalls + counts.PolicyForward.CompletedCalls);
        var trainingBackwards = (int)counts.Backward.CompletedCalls;
        var optimizerAfter = trainer.ExportOptimizerState();
        // First we save the paid update, then perform the after panel.
        policy.SaveCheckpoint(folder + "/policy-after.weights.bin");
        File.WriteAllBytes(folder + "/optimizer-after.bin", optimizerAfter.ToBytes());
        Write(arm + "/optimizer-after.json", OptimizerJson(optimizerAfter));
        Write(arm + "/rng-after.json", policy.CaptureRandomState(TopologySha, LoraSha, optimizerAfter.Step));
        var afterState = State(policy);
        var delta = bindings.Select((binding, i) => new { binding.Key,
            changed_values = binding.Parameter.Value.Data.Zip(valuesBefore[i].Values).Count(x => x.First != x.Second),
            l2_delta = Math.Sqrt(binding.Parameter.Value.Data.Zip(valuesBefore[i].Values).Sum(x => Math.Pow(x.First - x.Second, 2))) }).ToArray();
        Write(arm + "/update.json", new { optimizer_before = optimizerBefore.Step, optimizer_after = optimizerAfter.Step,
            training, timing = counts, start, afterState, adapter_delta = delta,
            reference_unchanged = refBefore == HashParameters(reference.Parameters()), frozen_unchanged = start.Frozen == afterState.Frozen });
        Require(optimizerAfter.Step == 1 && delta.Sum(x => x.changed_values) > 0, "NO_ACTUAL_UPDATE");
        Require(start.Frozen == afterState.Frozen && refBefore == HashParameters(reference.Parameters()), "FROZEN_OR_REFERENCE_CHANGED");
        var after = Panels.Select(p => Read(policy, tokenizer, p)).ToArray();
        Write(arm + "/after.json", after);
        After.Add(new { arm, rows = after });
        Write("after.json", After);
        var retained = before.Single(x => x.Id == "T1").Correct && after.Single(x => x.Id == "T1").Correct;
        Require(retained, "LEARNED_T1_RETENTION_FAILED");
        var summary = new { arm, author_sides_preserved = authorSidesPreserved, author_sides_total = 2, pair_provenance_preserved = authorSidesPreserved == 2,
            texts_preserved = textsPreserved, admitted = true, updates = 1, training_forwards = trainingForwards, backwards = trainingBackwards,
            readout_forwards = after.Sum(x => x.ForwardCalls), correct_before = before.Count(x => x.Correct), correct_after = after.Count(x => x.Correct),
            retained_T1 = retained, T2_acquired = after.Single(x => x.Id == "T2").Correct,
            learned_rule_claimed = false, exact_texts = 3, elapsed_seconds = watch.Elapsed.TotalSeconds,
            cpu_seconds = (process.TotalProcessorTime - cpu).TotalSeconds, allocated_bytes = GC.GetTotalAllocatedBytes(true) - allocation,
            adapter_delta = delta, fresh_optimizer = new { before = optimizerBefore.Step, after = optimizerAfter.Step } };
        Arms.Add(summary);
        Write("arms.json", Arms);
        live = false;
        Require(Forward <= 20 && Backward <= 4 && Updates <= 2, "BUDGET_EXCEEDED");
    }

    static Readout Read(LlmModel model, BpeTokenizer tokenizer, Panel panel)
    {
        var generated = new TextGenerator(model, tokenizer).GenerateWithFirstDecision(panel.Prompt, 1, 0f, 0, 1f, 20261028, null, CancellationToken.None);
        var calls = generated.PrefillForwardCalls + generated.DecodeForwardCalls;
        Forward += calls;
        Generations++;
        var logits = generated.Decision.Logits.ToArray();
        var max = logits.Max();
        var normalizer = max + Math.Log(logits.Sum(x => Math.Exp(x - max)));
        return new(panel.Id, panel.Prompt, panel.Gold, generated.Receipt.Text, generated.Receipt.Text == panel.Gold,
            generated.Decision.SelectedTokenId, logits[43] - normalizer, logits[45] - normalizer,
            generated.Receipt.StopReason, generated.Receipt.GeneratedTokenCount, calls, generated.Decision.PromptTokenIds.ToArray());
    }

    static object PairJson(ContinuousLearning.DpoPair p) => new { p.Prompt, p.Chosen, p.Rejected, p.Domain, p.CapturedAt,
        chosen_author = p.ChosenAuthorship?.AuthorKind, rejected_author = p.RejectedAuthorship?.AuthorKind,
        prompt_sha256 = ShaText(p.Prompt), chosen_sha256 = ShaText(p.Chosen), rejected_sha256 = ShaText(p.Rejected),
        prompt_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Prompt)), chosen_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Chosen)), rejected_utf8 = Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Rejected)), p.TeacherProvenance };
    static object OptimizerJson(AdamWPortableState s) => new { s.Step, sha256 = Sha(s.ToBytes()), entries = s.Entries.Select(x => new { x.Key, x.Dimensions,
        first_nonzero = x.FirstMoment.Count(v => v != 0), second_nonzero = x.SecondMoment.Count(v => v != 0),
        first_l2 = Math.Sqrt(x.FirstMoment.Sum(v => (double)v * v)), second_l2 = Math.Sqrt(x.SecondMoment.Sum(v => (double)v * v)) }) };
    static StateSignature State(LlmModel model) => new(HashParameters(model.Parameters().Where(x => x.Value.RequiresGrad)),
        HashParameters(model.Parameters().Where(x => !x.Value.RequiresGrad)), ShaText(JsonSerializer.Serialize(model.CaptureRandomState(TopologySha, LoraSha, 0))));
    static string HashParameters(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        foreach (var p in parameters) { foreach (var d in p.Value.Shape.Dimensions) writer.Write(d); foreach (var v in p.Value.Data) writer.Write(v); }
        writer.Flush();
        return Sha(stream.ToArray());
    }
    static object Counts() => new { forward = Forward, backward = Backward, updates = Updates, store_add = Adds,
        failed_prerequisite_add = Continuing ? 1 : 0, planned_arm_add = Continuing ? Adds - 1 : Adds,
        store_get_all = Gets, materializations = Materializations, generations = Generations, bootstrap_updates = 0, extra_scoring_forwards = 0, external_teacher_calls = 0 };
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static string Sha(byte[] value) => Convert.ToHexString(SHA256.HashData(value)).ToLowerInvariant();
    static string ShaText(string value) => Sha(Encoding.UTF8.GetBytes(value));
    static void Write(string name, object value) => File.WriteAllText(Result + "/" + name, JsonSerializer.Serialize(value, Json) + "\n", new UTF8Encoding(false));
    sealed record Panel(string Id, string Prompt, string Gold);
    sealed record StateSignature(string Trainable, string Frozen, string Rng);
    sealed record Readout(string Id, string Prompt, string Gold, string Text, bool Correct, int TokenId, double LogPlus,
        double LogMinus, string StopReason, int GeneratedTokens, int ForwardCalls, int[] PromptTokenIds);
}
