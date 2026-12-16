// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
using System.Text;
using System.Text.Json;
using ContinuousLearning;
using LoRA;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P0201Experiment;

internal static partial class Program
{
    private const string RecoveryRoot = ResultRoot + "/identity-preserving-readback";
    private const string PriorTopology = "9d2cf5531adf663ba3c2ae80d74cac7572d61000467036eb7e4a06de49aef22e";
    private const string PriorLora = "5e0a655afb2974c2e46d12c3b2487d98b9c64ae396a74357db200529dc4f64bc";

    private sealed record RecoveryInput(string Name, int Step, string Weights, string Optimizer,
        string Random, bool NativeRandom, string PaidParameterHash);
    private sealed record PreparedRecovery(RecoveryInput Input, string Directory,
        AdamWPortableState Optimizer, LlmModelRandomStateSnapshot Random);

    private static int RunIdentityRecovery()
    {
        // Direct DLL recovery refuses before any status/receipt writer too.
        if (File.Exists(RecoveryRoot + "/runtime.claim") || File.Exists(RecoveryRoot + "/status.json"))
        {
            Console.Error.WriteLine("P0201_RECOVERY_ALREADY_CLAIMED");
            return 3;
        }
        Directory.CreateDirectory(RecoveryRoot);
        try
        {
            using var claim = new FileStream(RecoveryRoot + "/runtime.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(claim, new UTF8Encoding(false));
            writer.WriteLine($"pid={Environment.ProcessId}; started={DateTimeOffset.UtcNow:O}; mode=restore-only");
        }
        catch (IOException error) { Console.Error.WriteLine(error); return 3; }

        var completed = new List<object>();
        try
        {
            VerifyRecoverySources();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
            var donor = P0201DpoAdmissionBridge.LoadVerifiedDonorRandomState();
            RequireHash(Bundle + "/S0.weights.bin", WeightsSha256);
            RequireHash(Bundle + "/S0.optimizer.bin", OptimizerSha256);
            RequireHash(Bundle + "/data.source.jsonl", DataSourceSha256);
            RequireHash(Bundle + "/tokenizer.json", TokenizerSha256);
            using var recipe = JsonDocument.Parse(File.ReadAllBytes(Bundle + "/generation.json"));
            var config = JsonSerializer.Deserialize<ModelConfig>(recipe.RootElement.GetProperty("model").GetRawText())
                ?? throw new InvalidOperationException("P0201_RECOVERY_MODEL_RECIPE");
            var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
            var seeds = new LoraPairRandomSeedAuthority(SeedLora, Stream, Stream);
            var tokenizer = BpeTokenizer.Load(HostRoot + "/src/byte-identity-tokenizer.json");
            if (tokenizer.VocabSize != 256) throw new InvalidOperationException("P0201_RECOVERY_TOKENIZER");
            var pairs = File.ReadAllLines(Bundle + "/data.source.jsonl").Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(line =>
                {
                    using var row = JsonDocument.Parse(line);
                    var prompt = row.RootElement.GetProperty("prompt").GetString()!;
                    var chosen = row.RootElement.GetProperty("answer").GetString()!;
                    var rejected = chosen == "+" ? "-" : "+";
                    if (!tokenizer.Encode(prompt).SequenceEqual(Encoding.UTF8.GetBytes(prompt).Select(x => (int)x)))
                        throw new InvalidOperationException("P0201_RECOVERY_TOKENIZER_IDENTITY");
                    return new P0201PreferencePairMaterial("P0201-" + row.RootElement.GetProperty("id").GetString(),
                        prompt, chosen, rejected, "csharp-result-sign", Sha(Encoding.UTF8.GetBytes(prompt + "\u001e" + chosen + "\u001e" + rejected)));
                }).ToArray();
            if (pairs.Length != 2) throw new InvalidOperationException("P0201_RECOVERY_PAIR_COUNT");

            using var finalPanels = JsonDocument.Parse(File.ReadAllBytes(ResultRoot + "/after.json"));
            string StateHash(string name)
            {
                using var metadata = JsonDocument.Parse(File.ReadAllBytes(ResultRoot + "/" + name + "/state.json"));
                return metadata.RootElement.GetProperty("model_parameter_hash").GetString()!;
            }
            var inputs = new[]
            {
                new RecoveryInput("A400",400,ResultRoot+"/state-A400/weights.bin",ResultRoot+"/state-A400/optimizer.bin",ResultRoot+"/state-A400/rng.json",false,StateHash("state-A400")),
                new RecoveryInput("B404",404,ResultRoot+"/state-B404/weights.bin",ResultRoot+"/state-B404/optimizer.bin",ResultRoot+"/state-B404/rng.json",false,StateHash("state-B404")),
                new RecoveryInput("A404-final",404,ResultRoot+"/dpo-arm-A/dpo_policy_step_000404.bin",ResultRoot+"/dpo-arm-A/dpo_optimizer_step_000404.bin",ResultRoot+"/dpo-arm-A/dpo_random_state_step_000404.bin",true,finalPanels.RootElement.GetProperty("arm_a").GetProperty("weights_sha256").GetString()!),
                new RecoveryInput("B408-final",408,ResultRoot+"/dpo-arm-B/dpo_policy_step_000408.bin",ResultRoot+"/dpo-arm-B/dpo_optimizer_step_000408.bin",ResultRoot+"/dpo-arm-B/dpo_random_state_step_000408.bin",true,finalPanels.RootElement.GetProperty("arm_b").GetProperty("weights_sha256").GetString()!)
            };
            // Freeze all source bytes and transformed typed containers before constructing a model.
            var prepared = inputs.Select(input => PrepareRecovery(input, donor)).ToArray();
            WriteRecovery("recipe.json", new
            {
                mode = "identity-preserving native restore only", source_result = ResultRoot,
                donor_bundle = Bundle, donor.TopologySha256, donor.LoraConfigurationSha256,
                inputs, reference = "independent original S0 for each restore",
                call_chain = "RunIdentityRecovery -> RestoreArmStateOnly -> WithRestoredTrainer -> native proof/factory/TryRestoreContinuationState -> full readback -> ReadbackOnly",
                excluded_calls = new[] { "Trainer.TrainStep", "RunUpdates", "DpoTrainer.StepVector", "Forward", "Backward", "GenerateDetailed", "scoring", "optimizer update" },
                zero_call_evidence_kind = "source call-chain exclusion, not measured per-operation telemetry",
                command = "pwsh -NoProfile -File " + HostRoot + "/Run-Experiment.ps1 -RecoverIdentity"
            });
            foreach (var state in prepared)
            {
                deadline.Token.ThrowIfCancellationRequested();
                LlmModel NewModel(string checkpoint)
                {
                    LlmModel model;
                    using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config);
                    LoraApplicator.ApplySeeded(model, lora, SeedLora, Stream);
                    model.LoadCheckpoint(checkpoint);
                    return model;
                }
                var policy = NewModel(state.Directory + "/weights.bin");
                if (ParametersHash(policy.Parameters()) != state.Input.PaidParameterHash)
                    throw new InvalidOperationException("P0201_PAID_STATE_NUMBERS_DIFFER:" + state.Input.Name);
                var reference = NewModel(Bundle + "/S0.weights.bin");
                reference.RestoreRandomState(donor, new(donor.TopologySha256, donor.LoraConfigurationSha256));
                foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
                using var referenceBefore = new MemoryStream();
                reference.SaveCheckpointToStream(referenceBefore);
                var referenceHash = ParametersHash(reference.Parameters());
                var outcome = P0201DpoAdmissionBridge.RestoreArmStateOnly(policy, reference, tokenizer, lora, seeds, pairs,
                    "P0201:identity-preserving-readback:" + state.Input.Name, state.Directory + "/native-readback",
                    state.Directory, state.Optimizer, state.Random, deadline.Token);
                if (!outcome.IsSuccess || outcome.Value is null)
                    throw new InvalidOperationException("P0201_RECOVERY_REFUSED:" + state.Input.Name + ":" + outcome.ErrorCode + ":" + outcome.ErrorMessage);
                var value = outcome.Value;
                using var weightsAfter = new MemoryStream();
                policy.SaveCheckpointToStream(weightsAfter);
                using var referenceAfter = new MemoryStream();
                reference.SaveCheckpointToStream(referenceAfter);
                var randomAfter = policy.CaptureRandomState(donor.TopologySha256, donor.LoraConfigurationSha256, value.OptimizerStepAfter);
                if (!weightsAfter.ToArray().SequenceEqual(File.ReadAllBytes(state.Input.Weights)) ||
                    ParametersHash(policy.Parameters()) != state.Input.PaidParameterHash ||
                    JsonSerializer.Serialize(randomAfter) != JsonSerializer.Serialize(state.Random) ||
                    !referenceBefore.ToArray().SequenceEqual(referenceAfter.ToArray()) ||
                    referenceHash != ParametersHash(reference.Parameters()) ||
                    value.OptimizerStepBefore != state.Input.Step || value.OptimizerStepAfter != state.Input.Step ||
                    value.StepMetrics.Count != 0 || value.PairPresentations != 0)
                    throw new InvalidOperationException("P0201_RECOVERY_READBACK_DIFFER:" + state.Input.Name);
                var receipt = new
                {
                    state = state.Input.Name, paid_optimizer_step = state.Input.Step,
                    value.OptimizerStepBefore, value.OptimizerStepAfter,
                    optimizer_step_delta_observed = value.OptimizerStepAfter - value.OptimizerStepBefore,
                    value.MutationAdmissionIssued, value.TrainerCreated, value.AllowedParameterCount,
                    numerical_weights_match_paid_state = true, entire_optimizer_bytes_match = true,
                    random_snapshot_match = true, reference_S0_unchanged = true,
                    model_parameter_hash = ParametersHash(policy.Parameters()), reference_parameter_hash = referenceHash,
                    native_readback = state.Directory + "/native-readback/continuation.json",
                    step_receipts_returned = value.StepMetrics.Count, pair_presentations_returned = value.PairPresentations,
                    no_compute_evidence = "distinct ReadbackOnly callback; no training/inference/scoring call in recovery call chain",
                    numeric_results_origin = "paid training before identity repair; no new quality measurement",
                    finished_utc = DateTimeOffset.UtcNow
                };
                WriteRecovery(state.Input.Name + "-readback.json", receipt);
                completed.Add(receipt);
                WriteRecovery("status.json", new { execution_status = "RUNNING", completed });
                Say("Восстановлено состояние " + state.Input.Name + ": веса, моменты AdamW, шаг и RNG совпали; эталон S0 неизменен; обучение не выполнялось.");
            }
            WriteRecovery("status.json", new { execution_status = "TERMINAL_OK", completed, elapsed_ms = Watch.Elapsed.TotalMilliseconds });
            Say("Успешно восстановлены четыре состояния без дополнительного обучения и без порождения ответов.");
            return 0;
        }
        catch (Exception error)
        {
            WriteRecovery("status.json", new { execution_status = "TERMINAL_FAILED", error = error.ToString(), completed });
            Console.Error.WriteLine(error);
            return 2;
        }
    }

    private static PreparedRecovery PrepareRecovery(RecoveryInput input, LlmModelRandomStateSnapshot donor)
    {
        var directory = RecoveryRoot + "/states/" + input.Name;
        if (Directory.Exists(directory)) throw new InvalidOperationException("P0201_RECOVERY_STATE_EXISTS:" + input.Name);
        var weights = File.ReadAllBytes(input.Weights);
        var optimizerBytes = File.ReadAllBytes(input.Optimizer);
        var randomBytes = File.ReadAllBytes(input.Random);
        var optimizer = AdamWPortableState.FromBytes(optimizerBytes)
            ?? throw new InvalidOperationException("P0201_RECOVERY_OPTIMIZER_FORMAT");
        LlmModelRandomStateSnapshot original;
        if (input.NativeRandom)
        {
            var opened = RepositoryOwnedDpoRandomStateFile.OpenAndValidate(Path.GetFullPath(input.Random),
                Sha(randomBytes), randomBytes.LongLength, input.Step, PriorTopology, PriorLora);
            if (!opened.IsSuccess || opened.Value is null)
                throw new InvalidOperationException("P0201_NATIVE_XRGN_READ_REFUSED:" + opened.ErrorCode);
            original = opened.Value;
        }
        else original = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(randomBytes)
            ?? throw new InvalidOperationException("P0201_RECOVERY_RNG_JSON");
        if (optimizer.Step != input.Step || original.RandomStateStep != input.Step ||
            original.TopologySha256 != PriorTopology || original.LoraConfigurationSha256 != PriorLora ||
            original.FormatVersion != donor.FormatVersion || original.Algorithm != donor.Algorithm ||
            !original.Entries.SequenceEqual(donor.Entries))
            throw new InvalidOperationException("P0201_RECOVERY_SOURCE_IDENTITY_OR_STREAM");
        var corrected = original with { TopologySha256 = donor.TopologySha256, LoraConfigurationSha256 = donor.LoraConfigurationSha256 };
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(directory + "/weights.bin", weights);
        File.WriteAllBytes(directory + "/optimizer.bin", optimizerBytes);
        WriteText(directory + "/rng.json", JsonSerializer.Serialize(corrected, Json));
        var readOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(directory + "/optimizer.bin"))!;
        var readRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(directory + "/rng.json"))!;
        if (!File.ReadAllBytes(directory + "/weights.bin").SequenceEqual(weights) ||
            !readOptimizer.ToBytes().SequenceEqual(optimizerBytes) ||
            JsonSerializer.Serialize(readRandom) != JsonSerializer.Serialize(corrected))
            throw new InvalidOperationException("P0201_RECOVERY_COPY_READBACK");
        WriteText(directory + "/provenance.json", JsonSerializer.Serialize(new
        {
            input, source_weights_sha256 = Sha(weights), source_optimizer_sha256 = Sha(optimizerBytes),
            source_random_sha256 = Sha(randomBytes), source_random_format = input.NativeRandom ? "native XRGN via RepositoryOwnedDpoRandomStateFile.OpenAndValidate" : "LlmModelRandomStateSnapshot JSON",
            output_random_format = "typed LlmModelRandomStateSnapshot JSON; not XRGN",
            changed_fields = new[] { "TopologySha256", "LoraConfigurationSha256" },
            previous = new { original.TopologySha256, original.LoraConfigurationSha256 },
            expected = new { donor.TopologySha256, donor.LoraConfigurationSha256 },
            original.FormatVersion, original.Algorithm, original.Entries, original.RandomStateStep,
            numeric_weights_optimizer_preserved = true, reason = "restore the verified donor recipe identity without repeating paid training",
            authority = Bundle + "/S0.rng.json plus pinned generation.json and original RD01 identity recipe"
        }, Json));
        return new(input, directory, readOptimizer, readRandom);
    }

    private static void RequireHash(string path, string expected)
    {
        if (Sha(File.ReadAllBytes(path)) != expected) throw new InvalidOperationException("P0201_RECOVERY_INPUT_HASH:" + path);
    }

    private static void VerifyRecoverySources()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(RecoveryRoot + "/source-manifest.json"));
        foreach (var row in manifest.RootElement.GetProperty("files").EnumerateArray())
            RequireHash(row.GetProperty("path").GetString()!, row.GetProperty("sha256").GetString()!);
    }

    private static void WriteRecovery(string name, object value)
        => WriteText(RecoveryRoot + "/" + name, JsonSerializer.Serialize(value, Json));
}
