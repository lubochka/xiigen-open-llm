// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using LoRA;
using P05Q01Experiment.CopiedInference;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P05Q01Experiment;

// R28-P05-B: common native SFT qualification, then one sum/mean factor.
internal static class Program
{
    private const string Repo = "C:/Projects/llm_mvp_core";
    private const string Host = Repo + "/experiments-v2/RP01-MICRO/P05Q01";
    private const string Result = Host + "/results/attempt-0001";
    private const string Donor = Repo + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string Topology = "96829954a8fec676965d4d845aafdee407dd75172e5093344a08f1028232f699";
    private const string LoraIdentity = "5fd70f9b39b0e936eba429f9e922a1d1ca22e0470f0a3e0aa2d610d56bfc4ad1";
    private const string DonorSha = "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly Stopwatch Clock = new();
    private static readonly Budget Calls = new();
    private static StreamWriter? Events;
    private static BpeTokenizer Tokenizer = null!;
    private static LlmModel? WarmModel;
    private static AdamW? WarmOptimizer;
    private static int WarmUpdates;
    private static bool FinalSaved;
    private static readonly string[] Candidates = ["+\n", "-\n", "positive\n", "negative\n"];
    private sealed record Row(string Id, string Kind, string Prompt, string Target, string[] Gold, string? Rejected = null);
    private static readonly Row[] Rows =
    [
        new("T1", "train", "C# sign 9-4:", "+\n", ["+\n", "positive\n"], "negative\n"),
        new("T2", "train", "C# sign 4-9:", "negative\n", ["-\n", "negative\n"], "+\n"),
        new("T3", "train", "C# sign 8-2:", "positive\n", ["+\n", "positive\n"], "-\n"),
        new("T4", "train", "C# sign 2-8:", "-\n", ["-\n", "negative\n"], "positive\n"),
        new("E1", "exam", "C# sign 7-3:", "+\n", ["+\n", "positive\n"]),
        new("E2", "exam", "C# sign 3-7:", "-\n", ["-\n", "negative\n"]),
        new("R-T1", "donor", "C# result sign: 9-4 =", "+\n", ["+\n"]),
        new("R-T2", "donor", "C# result sign: 4-9 =", "-\n", ["-\n"])
    ];
    private static readonly Row[] WarmRows = Rows.Where(r => r.Kind != "exam").ToArray();
    private sealed record Score(string Candidate, int Length, float Sum, float Mean);
    private sealed record Reading(string RowId, string Kind, string[] Gold, int[] ProducedTokenIds,
        string ProducedRaw, string WithoutOneTrailingLf, string StopReason, int GeneratedTokenCount,
        bool Correct, bool ExactTeachingTarget, Score[] Scores);
    private sealed record Arm(string Name, string Objective, Reading[] Before, Reading[] After,
        object[] Steps, double MaxNamedWeightShift, int ChangedValues, int OptimizerStep,
        double TrainingWallMs, string StatePath);

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.SequenceEqual(new[] { "audit-correction-r29" }))
            return P0501Experiment.P0501AuditCorrectionR29.Run(Repo + "/experiments-v2/RP01-MICRO/P0501/results/attempt-0001");
        if (!args.SequenceEqual(new[] { "--execute" }))
        { Console.Error.WriteLine("P05Q01 requires the reviewed Run-Experiment.ps1 entry; no model calls made."); return 64; }
        // Claim happens before any result/status writer. Refuse every previous attempt, including partial ones.
        using var claim = new FileStream(Host + "/runtime.claim", FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        if (Directory.Exists(Result)) throw new IOException("P05Q01_RESULT_ALREADY_EXISTS_NO_AUTOMATIC_RETRAIN");
        Directory.CreateDirectory(Result);
        Events = new StreamWriter(new FileStream(Result + "/events.ndjson", FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
        Clock.Start();
        try { Execute(); return 0; }
        catch (Exception error)
        {
            // Retain the latest paid warm state even if a reader or serializer fails later.
            if (WarmModel is not null && WarmOptimizer is not null)
                try { SaveState("emergency-warm-" + WarmUpdates, WarmModel, Export(WarmModel, WarmOptimizer), 400 + WarmUpdates); }
                catch (Exception saveError) { Event("emergency_save_failed", saveError.ToString()); }
            if (!FinalSaved) Write("status.json", new { execution_status = "TERMINAL_FAILED", learning_goal = "OPEN", error = error.ToString(), calls = Calls, wall_ms = Clock.Elapsed.TotalMilliseconds, paid_states_must_not_be_retrained_for_reporting = true });
            Console.Error.WriteLine(error); return 2;
        }
        finally { Events.Dispose(); }
    }

    private static void Execute()
    {
        Write("preregistered-manifest.json", JsonDocument.Parse(File.ReadAllBytes(Host + "/pre-run-manifest.json")).RootElement);
        Write("data.json", new { rows = Rows, warm_order = WarmRows.Select(r => r.Id), candidates = Candidates });
        var donorBytes = File.ReadAllBytes(Donor + "/S0.weights.bin");
        if (Convert.ToHexString(SHA256.HashData(donorBytes)).ToLowerInvariant() != DonorSha) throw new InvalidDataException("DONOR_WEIGHTS_IDENTITY_MISMATCH");
        var rng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Donor + "/S0.rng.json"))!;
        if (rng.RandomStateStep != 400 || rng.TopologySha256 != Topology || rng.LoraConfigurationSha256 != LoraIdentity) throw new InvalidDataException("DONOR_RNG_IDENTITY_MISMATCH");
        Tokenizer = BpeTokenizer.Load(Host + "/src/byte-identity-tokenizer.json");
        if (Tokenizer.VocabSize != 256 || Rows.Any(r => !Ids(r.Prompt + r.Target).SequenceEqual(Encoding.UTF8.GetBytes(r.Prompt + r.Target).Select(b => (int)b)))) throw new InvalidDataException("BYTE_TOKENIZER_MISMATCH");
        WriteNewBytes(Result + "/tokenizer.json", File.ReadAllBytes(Host + "/src/byte-identity-tokenizer.json"));
        // Native exact-material admission occurs before the first paid model call.
        var preparedBatches = PreparePairs();
        WarmModel = Restore(Donor + "/S0.weights.bin", rng);
        WarmOptimizer = new AdamW(weightDecay: 0f);
        if (Export(WarmModel, WarmOptimizer).Step != 0) throw new InvalidOperationException("WARM_EPOCH_NOT_FRESH");
        var warmConfig = new TrainingConfig { BatchSize = 1, SeqLen = 64, GradAccumSteps = 1, MaxLr = .001f, MinLr = .001f, WarmupSteps = 0, TotalSteps = 400, GradClipNorm = 1f, WeightDecay = 0f };
        var trainer = new Trainer(warmConfig);
        RecordEffectiveOptimizer("SFT", WarmModel, Export(WarmModel, WarmOptimizer),
            (warmConfig.MaxLr, WarmOptimizer.Beta1, WarmOptimizer.Beta2, WarmOptimizer.WeightDecay, WarmOptimizer.Epsilon), warmConfig);
        SaveState("S0-fresh-sft", WarmModel, Export(WarmModel, WarmOptimizer), 400);
        var initial = Panel(WarmModel, WarmRows, "S0", false);
        Write("initial-panel.json", initial);
        Reading[]? qualified = null;
        for (var update = 1; update <= 400; update++)
        {
            CheckTime(); Calls.BeginSft();
            var before = Export(WarmModel, WarmOptimizer).Step;
            var row = WarmRows[(update - 1) % WarmRows.Length];
            var loss = trainer.TrainSupervisedNextTokenStep(WarmModel, WarmOptimizer, Ids(row.Prompt + row.Target), 1f);
            var after = Export(WarmModel, WarmOptimizer).Step;
            if (after != before + 1) throw new InvalidOperationException("NATIVE_SFT_STEP_DELTA");
            Calls.CompleteSft(); WarmUpdates = update;
            Event("sft_update", new { update, row.Id, loss, optimizer_before = before, optimizer_after = after });
            if (update % 20 != 0) continue;
            // Durable full state precedes qualification, so a reader error cannot erase paid training.
            SaveState($"warm-{update:D3}", WarmModel, Export(WarmModel, WarmOptimizer), 400 + update);
            var panel = Panel(WarmModel, WarmRows, "qualification-" + update, false);
            Write($"qualification-{update:D3}.json", panel);
            var correct = panel.Count(r => r.ExactTeachingTarget);
            Console.WriteLine($"SFT {update}/400: full EOS reader {correct}/6");
            if (correct == 6) { qualified = panel; break; }
        }
        if (qualified is null)
        {
            Write("report.md", $"# P05Q01: общий старт не квалифицирован\n\nВыполнено {WarmUpdates} настоящих обновлений native SFT. Начальная полная панель: {initial.Count(x => x.ExactTeachingTarget)}/6. За 400 updates ни одна квалификация не дала шесть точных полных ответов с LF/EOS. Плечи A/B не запускались; гипотеза суммы против среднего и учебная цель остаются открыты. Доза не увеличена. Полные состояния сохранены каждые 20 updates.\n\n{CostText()}\n");
            Finish("TERMINAL_UNQUALIFIED", "UNQUALIFIED_COMMON_START", "OPEN", "OPEN", null); return;
        }
        var s1 = SaveState("S1", WarmModel, Export(WarmModel, WarmOptimizer), 400 + WarmUpdates);
        var s1Rng = ReadRng(s1); var s1State = AdamWPortableState.FromBytes(File.ReadAllBytes(s1 + "/optimizer.bin"))!;
        var restored = Restore(s1 + "/weights.bin", s1Rng);
        var restoredOptimizer = new AdamW(weightDecay: 0f);
        if (!restoredOptimizer.TryImportPortableState(Bindings(restored), s1State) || !Export(restored, restoredOptimizer).ToBytes().SequenceEqual(s1State.ToBytes())) throw new InvalidOperationException("S1_TYPED_OPTIMIZER_READBACK_DIFFERS");
        RequireWeightsEqual(WarmModel, restored);
        var restoredPanel = Panel(restored, WarmRows, "S1-restored", false);
        Write("restored-S1-panel.json", restoredPanel);
        if (restoredPanel.Any(r => !r.ExactTeachingTarget)) throw new InvalidOperationException("S1_RESTORED_READER_NOT_QUALIFIED");
        var arms = new List<Arm>();
        foreach (var (name, reduction) in new[] { ("A", P05Q01Reduction.ResponseSum), ("B", P05Q01Reduction.ResponseWeightedMean) })
        {
            var policy = Restore(s1 + "/weights.bin", s1Rng);
            var reference = Restore(s1 + "/weights.bin", s1Rng);
            RequireWeightsEqual(restored, policy); RequireWeightsEqual(restored, reference);
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
            var referenceBefore = Weights(reference); var start = Weights(policy);
            var pairs = Rows.Where(r => r.Kind == "train").Select(r => (r.Prompt, Chosen: r.Target, Rejected: r.Rejected!)).ToArray();
            using var admission = P05Q01AdmissionBridge.Open(pairs, DonorSha, "P05Q01-" + name, SHA256.HashData(Encoding.UTF8.GetBytes("P05Q01-admission-" + name)));
            var step = new P05Q01PreferenceStep(policy, reference, admission.Capability, 1e-5f, reduction) { Observed = Calls.Observe };
            if (step.ExportOptimizerState().Step != 0) throw new InvalidOperationException("DPO_EPOCH_NOT_FRESH");
            RecordEffectiveOptimizer(name, policy, step.ExportOptimizerState(), step.OptimizerSettings, null);
            SaveState(name + "0", policy, step.ExportOptimizerState(), s1Rng.RandomStateStep);
            var beforePanel = Panel(policy, Rows, name + "0", true);
            Write(name + "-before.json", beforePanel);
            var steps = new List<object>(); var timer = Stopwatch.StartNew(); var finalState = "";
            for (var update = 1; update <= 4; update++)
            {
                CheckTime(); var metrics = step.Step(preparedBatches, update); steps.Add(metrics);
                var state = step.ExportOptimizerState();
                if (state.Step != update) throw new InvalidOperationException("DPO_STEP_DELTA");
                // Save before serialization of metrics or any final reader.
                finalState = SaveState(name + update, policy, state, s1Rng.RandomStateStep + update);
                Write($"{name}-step-{update}.json", metrics); Event("dpo_update", new { name, update, state.Step });
            }
            timer.Stop();
            if (!referenceBefore.SequenceEqual(Weights(reference))) throw new InvalidOperationException("IMMUTABLE_REFERENCE_CHANGED");
            var afterPanel = Panel(policy, Rows, name + "4", true); Write(name + "-after.json", afterPanel);
            var final = Weights(policy); var changed = start.Zip(final).Count(p => p.First != p.Second);
            var shift = start.Zip(final).Max(p => Math.Abs((double)p.Second - p.First));
            var arm = new Arm(name, step.ObjectiveVersion, beforePanel, afterPanel, steps.ToArray(), shift, changed, step.ExportOptimizerState().Step, timer.Elapsed.TotalMilliseconds, finalState);
            arms.Add(arm); Write(name + "-arm.json", arm);
        }
        if (Calls.OptimizerCompleted != 8 || Calls.DirectBackwardCompleted != 64 || Calls.FactorGenerations != 32 || Calls.ScoringCompleted != 128 || arms.Any(a => a.ChangedValues == 0)) throw new InvalidOperationException("FACTOR_RECEIPTS_INCOMPLETE");
        Write("arms.json", arms);
        var a = arms[0]; var b = arms[1];
        var sameBefore = a.Before.Zip(b.Before).All(p => p.First.ProducedTokenIds.SequenceEqual(p.Second.ProducedTokenIds));
        if (!sameBefore) throw new InvalidOperationException("ARM_START_READER_DIFFERS");
        var ac = a.After.Count(r => r.Correct); var bc = b.After.Count(r => r.Correct);
        var hypothesis = bc > ac ? "MEAN_HIGHER_ON_FIXED_PANEL" : bc < ac ? "MEAN_LOWER_ON_FIXED_PANEL" : "NO_FULL_READER_ACCURACY_GAIN";
        Write("report.md", $"# P05Q01: сумма и среднее после квалификации\n\nОбщий native SFT: {WarmUpdates} updates; полный строгий reader {initial.Count(r => r.ExactTeachingTarget)}/6 → 6/6. Сохранённый S1 восстановлен с полными weights, typed optimizer и RNG; повторная панель 6/6. Оба DPO-оптимизатора начали новый epoch0 и выполнили по четыре updates.\n\nA: {a.Before.Count(r => r.Correct)}/8 → {ac}/8; B: {b.Before.Count(r => r.Correct)}/8 → {bc}/8. Итог гипотезы на этой фиксированной панели: {hypothesis}. Числа loss разных целей напрямую не сравниваются. Сдвиг именованных весов A={a.MaxNamedWeightShift:G6}, B={b.MaxNamedWeightShift:G6}; эталоны S1 не менялись.\n\nЭто изолированная копия DPO шага с native admission/materializer и настоящими backward/AdamW. Равенство полного transactional native DpoTrainer не измерялось. Генератор скопирован только ради raw token IDs и счётчиков. Допуск общего переноса: HOLD; другие модели/семена/дозы не проверены.\n\n{CostText()}\n");
        Finish("TERMINAL_OK", "QUALIFIED_COMPARISON", ac > 0 && bc > 0 ? "CLOSED_FOR_FIXED_PANEL" : "OPEN", hypothesis, arms);
    }

    private static Reading[] Panel(LlmModel model, Row[] rows, string label, bool score)
    {
        var output = new List<Reading>();
        foreach (var row in rows)
        {
            CheckTime(); Calls.BeginGeneration(score);
            var generator = new P05Q01TextGenerator(model, Tokenizer) { Observed = Calls.Observe };
            var receipt = generator.GenerateDetailed(row.Prompt, 9, 0f, 0, 1f, 62001, 10, CancellationToken.None);
            Calls.GenerationsCompleted++;
            var ids = generator.LastGeneratedTokenIds;
            if (ids.Length != receipt.GeneratedTokenCount) throw new InvalidOperationException("TOKEN_RECEIPT_MISMATCH");
            var ended = receipt.StopReason == "EOS" && ids.Length > 0 && ids[^1] == 10;
            var raw = Tokenizer.Decode(ids.ToList()); var body = ended ? Tokenizer.Decode(ids[..^1].ToList()) : raw;
            var correct = ended && row.Gold.Any(g => Ids(g).SequenceEqual(ids));
            var exact = ended && Ids(row.Target).SequenceEqual(ids);
            var scores = score ? Candidates.Select(c => ScoreCandidate(model, row.Prompt, c)).ToArray() : [];
            output.Add(new(row.Id, row.Kind, row.Gold, ids, raw, body, receipt.StopReason, receipt.GeneratedTokenCount, correct, exact, scores));
            Event("reader", new { label, row.Id, ids, receipt.StopReason, correct, exact });
        }
        return output.ToArray();
    }

    private static IReadOnlyList<DpoVectorBatch> PreparePairs()
    {
        var rows = Rows.Where(r => r.Kind == "train").ToArray();
        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(rows.Select(r => new LogicalDpoPreferenceExample(r.Prompt, r.Target, r.Rejected!)
        { ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator, RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator }).ToArray(), Tokenizer);
        if (!prepared.IsSuccess || prepared.Value is null || prepared.Value.Count != 4) throw new InvalidOperationException("NATIVE_PREPARATION_REFUSED:" + prepared.ErrorCode);
        var proof = new List<object>();
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index]; var batch = prepared.Value[index].Batch;
            var material = batch.ExactMaterial ?? throw new InvalidOperationException("EXACT_MATERIAL_REQUIRED");
            if (material.Prompt != row.Prompt || material.Chosen != row.Target || material.Rejected != row.Rejected) throw new InvalidOperationException("EXACT_MATERIAL_TEXT_CHANGED");
            foreach (var (answer, ids, response, attention) in new[]
            {
                (row.Target, batch.ChosenIds, batch.ChosenResponseMask!, batch.ChosenMask),
                (row.Rejected!, batch.RejectedIds, batch.RejectedResponseMask!, batch.RejectedMask)
            })
            {
                var expected = Ids(row.Prompt + answer); var promptLength = Ids(row.Prompt).Length;
                if (response is null || expected[^1] != 10 || expected.Length - promptLength is not (2 or 9) || ids.Data.Length < expected.Length) throw new InvalidOperationException("LF_PREFLIGHT_LENGTH");
                for (var position = 0; position < ids.Data.Length; position++)
                {
                    var expectedId = position < expected.Length ? expected[position] : 0;
                    var expectedResponse = position >= promptLength && position < expected.Length ? 1f : 0f;
                    if (ids.Data[position] != expectedId || response.Data[position] != expectedResponse || attention.Data[position] != (position < expected.Length ? 1f : 0f)) throw new InvalidOperationException("LF_PREFLIGHT_TOKEN_OR_MASK");
                }
                proof.Add(new { row.Id, answer, material.DigestSha256, tokens = ids.Data, response_mask = response.Data, attention_mask = attention.Data, exact_last_token = 10, last_response_mask = response.Data[expected.Length - 1], response_length = expected.Length - promptLength });
            }
        }
        Write("exact-material-preflight.json", new { model_calls = 0, proof, identical_prepared_input_reused_by_both_arms = true });
        return prepared.Value;
    }

    private static Score ScoreCandidate(LlmModel model, string prompt, string candidate)
    {
        var full = Ids(prompt + candidate); var ids = TensorIds(full); var maskValues = new float[full.Length];
        for (var i = Ids(prompt).Length; i < full.Length; i++) maskValues[i] = 1;
        var mask = new Tensor(maskValues, new TensorShape(1, full.Length));
        Calls.BeginScore(); Calls.Observe("forward_started"); var logits = model.Forward(ids, training: false); Calls.Observe("forward_completed"); Calls.ScoringCompleted++;
        var sum = P05Q01ResponseReduction.Reduce(logits, ids, mask, P05Q01Reduction.ResponseSum);
        var mean = P05Q01ResponseReduction.Reduce(logits, ids, mask, P05Q01Reduction.ResponseWeightedMean);
        if (!Calls.FormulaControlsDone && candidate == "negative\n") FormulaControls(logits, ids, mask, Ids(prompt).Length);
        return new(candidate, Ids(candidate).Length, sum.Value, mean.Value);
    }

    private static void FormulaControls(Tensor logits, Tensor ids, Tensor mask, int promptLength)
    {
        Write("formula-cached-tensors.json", new { logits = logits.Data, ids = ids.Data, mask = mask.Data, sequence_length = ids.Data.Length, vocabulary = 256, prompt_length = promptLength });
        var data = logits.Data.Select(x => (double)x).ToArray(); var results = new List<object>(); var all = true;
        foreach (var reduction in new[] { P05Q01Reduction.ResponseSum, P05Q01Reduction.ResponseWeightedMean })
        {
            var analytic = P05Q01ResponseReduction.LogitGradient(logits, ids, mask, 1f, reduction);
            foreach (var position in new[] { promptLength - 1, ids.Data.Length - 2 })
            {
                var index = position * 256 + (int)ids.Data[position + 1]; const double epsilon = .001;
                var old = data[index]; data[index] = old + epsilon; var plus = P05Q01ResponseReduction.ReduceDouble(data, ids, mask, ids.Data.Length, 256, reduction);
                data[index] = old - epsilon; var minus = P05Q01ResponseReduction.ReduceDouble(data, ids, mask, ids.Data.Length, 256, reduction); data[index] = old;
                var numerical = (plus - minus) / (2 * epsilon); var error = Math.Abs(numerical - analytic[index]);
                var relative = error / Math.Max(1e-6, Math.Max(Math.Abs(numerical), Math.Abs(analytic[index])));
                var passed = error <= 1e-4 || relative <= .01; all &= passed;
                results.Add(new { reduction = reduction.ToString(), position, numerical, analytic = analytic[index], error, relative, passed });
            }
        }
        // Equal-length normalization changes magnitude by L. A one-position cached mask makes L=1 exactly.
        var oneMaskValues = new float[ids.Data.Length]; oneMaskValues[promptLength] = 1;
        var oneMask = new Tensor(oneMaskValues, mask.Shape);
        var sum = P05Q01ResponseReduction.Reduce(logits, ids, oneMask, P05Q01Reduction.ResponseSum).Value;
        var mean = P05Q01ResponseReduction.Reduce(logits, ids, oneMask, P05Q01Reduction.ResponseWeightedMean).Value;
        var equal = Math.Abs(sum - mean) <= 1e-6; all &= equal;
        Write("formula-controls.json", new { additional_model_calls = 0, source = "A0/T1/negative-LF cached scoring logits", derivative = results, one_position_equal_length = equal, native_full_step_parity = "NOT_MEASURED", passed = all });
        if (!all) throw new InvalidOperationException("FORMULA_CONTROL_FAILED"); Calls.FormulaControlsDone = true;
    }

    private static LlmModel Restore(string weights, LlmModelRandomStateSnapshot rng)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001)) model = new LlmModel(new ModelConfig { VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176, RopeTheta = 10000, RmsNormEps = 1e-5f });
        LoraApplicator.ApplySeeded(model, new LoraConfig { Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"] }, 62002, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(weights); model.RestoreRandomState(rng, new LlmModelRandomStateIdentity(Topology, LoraIdentity));
        if (model.Parameters().Count(p => p.Value.RequiresGrad) != 4) throw new InvalidOperationException("TRAINABLE_ARRAY_COUNT");
        return model;
    }
    private static void RecordEffectiveOptimizer(string epoch, LlmModel model, AdamWPortableState state,
        (float LearningRate, float Beta1, float Beta2, float WeightDecay, float Epsilon) actual,
        TrainingConfig? suppliedTrainingConfig)
    {
        var allowed = new[] { "lora.block_0000.q_proj.lora_a", "lora.block_0000.q_proj.lora_b", "lora.block_0000.v_proj.lora_a", "lora.block_0000.v_proj.lora_b" };
        var actualKeys = model.GetCheckpointParameterEntries().Where(e => e.Parameter.Value.RequiresGrad).Select(e => e.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var sft = suppliedTrainingConfig is not null;
        var expectedLr = sft ? .001f : 1e-5f; var expectedDecay = sft ? 0f : .01f;
        if (!actualKeys.SequenceEqual(allowed, StringComparer.Ordinal) || state.Step != 0 || state.Entries.Count != 0)
            throw new InvalidOperationException("EFFECTIVE_OPTIMIZER_NOT_FRESH_OR_KEYS_DIFFER:" + epoch);
        if (actual.LearningRate != expectedLr || actual.Beta1 != .9f || actual.Beta2 != .95f || actual.WeightDecay != expectedDecay || actual.Epsilon != 1e-8f)
            throw new InvalidOperationException("EFFECTIVE_OPTIMIZER_SETTINGS_DIFFER:" + epoch);
        if (suppliedTrainingConfig is { } config && (config.MinLr != .001f || config.MaxLr != .001f || config.WarmupSteps != 0 || config.TotalSteps != 400 || config.GradClipNorm != 1f || config.WeightDecay != 0f || config.BatchSize != 1 || config.GradAccumSteps != 1 || config.SeqLen != 64))
            throw new InvalidOperationException("ACTUAL_TRAINER_CONFIG_DIFFERS");
        Write("effective-" + epoch + "-settings.json", new
        {
            epoch, source = sft ? "live AdamW properties and the exact TrainingConfig passed to native Trainer" : "live P05Q01PreferenceStep.OptimizerSettings and ExportOptimizerState",
            learning_rate = actual.LearningRate, beta1 = actual.Beta1, beta2 = actual.Beta2, weight_decay = actual.WeightDecay, epsilon = actual.Epsilon,
            optimizer_step = state.Step, portable_moment_entries = state.Entries.Count, fresh_moments_not_yet_materialized = true,
            allowed_keys = allowed, actual_trainable_keys = actualKeys, supplied_training_config = suppliedTrainingConfig,
            clipping_contract = sft ? "native Trainer clips using the supplied GradClipNorm" : "copied DPO step has no clipping call; source-derived contract",
            matches_preregistered_settings = true, model_calls_for_this_readback = 0
        });
    }
    private static string SaveState(string name, LlmModel model, AdamWPortableState optimizer, int randomStep)
    {
        var folder = Result + "/states/" + name; if (Directory.Exists(folder)) throw new IOException("STATE_ALREADY_EXISTS:" + name); Directory.CreateDirectory(folder);
        using (var stream = new FileStream(folder + "/weights.bin", FileMode.CreateNew, FileAccess.Write, FileShare.Read)) model.SaveCheckpointToStream(stream);
        WriteNewBytes(folder + "/optimizer.bin", optimizer.ToBytes());
        WriteNewBytes(folder + "/rng.json", JsonSerializer.SerializeToUtf8Bytes(model.CaptureRandomState(Topology, LoraIdentity, randomStep), Json));
        WriteNewBytes(folder + "/state.json", JsonSerializer.SerializeToUtf8Bytes(new { name, optimizer_step = optimizer.Step, random_state_step = randomStep, topology = Topology, lora_identity = LoraIdentity, optimizer_epoch_is_separate_from_rng_provenance = true, tokenizer = "../../tokenizer.json", reader = "LF10 EOS exact tokens max9", data = "../../data.json" }, Json));
        Event("full_state_saved", new { name, optimizer.Step, randomStep }); return folder;
    }
    private static LlmModelRandomStateSnapshot ReadRng(string folder) => JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(folder + "/rng.json"))!;
    private static AdamWParameterBinding[] Bindings(LlmModel model) => model.GetCheckpointParameterEntries().Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();
    private static AdamWPortableState Export(LlmModel model, AdamW optimizer) => optimizer.ExportPortableState(Bindings(model));
    private static float[] Weights(LlmModel model) => model.GetCheckpointParameterEntries().SelectMany(e => e.Parameter.Value.Data).ToArray();
    private static void RequireWeightsEqual(LlmModel a, LlmModel b) { if (!Weights(a).SequenceEqual(Weights(b))) throw new InvalidOperationException("FULL_WEIGHTS_READBACK_DIFFERS"); }
    private static int[] Ids(string text) => Tokenizer.Encode(text).ToArray();
    private static Tensor TensorIds(int[] ids) => new(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
    private static void Write(string file, object value) => WriteNewBytes(Result + "/" + file, value is string s ? new UTF8Encoding(false).GetBytes(s) : JsonSerializer.SerializeToUtf8Bytes(value, Json));
    private static void WriteNewBytes(string path, byte[] bytes) { using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read); stream.Write(bytes); stream.Flush(true); }
    private static void Event(string kind, object value) => Events?.WriteLine(JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, wall_ms = Clock.Elapsed.TotalMilliseconds, kind, value }));
    private static void CheckTime() { if (Clock.Elapsed.TotalSeconds >= 1800) throw new TimeoutException("RUNTIME_1800_SECONDS"); }
    private static string CostText() => $"Наблюдаемые SFT calls: {Calls.NativeSftStarted}/{Calls.NativeSftCompleted} начато/завершено; внутренние 1F+1B на успешный SFT call выведены из native source, не инструментированы. Прямо наблюдаемые F: {Calls.DirectForwardStarted}/{Calls.DirectForwardCompleted}; B: {Calls.DirectBackwardStarted}/{Calls.DirectBackwardCompleted}; DPO optimizer: {Calls.OptimizerStarted}/{Calls.OptimizerCompleted}. Общий бюджет с source-derived SFT: F={Calls.BudgetForwards}/2400, B={Calls.BudgetBackwards}/464, updates={Calls.BudgetUpdates}/408. Generation: {Calls.GenerationsCompleted}; factor generation={Calls.FactorGenerations}/32; scoring={Calls.ScoringCompleted}/128. Время {Clock.Elapsed.TotalSeconds:F3} s; максимум памяти процесса {Process.GetCurrentProcess().PeakWorkingSet64} bytes. Это наблюдение одной реализации, не доказательство ускорения.";
    private static void Finish(string execution, string qualification, string goal, string hypothesis, object? arms)
    {
        Write("status.json", new { experiment_id = "P05Q01", execution_status = execution, real_training_performed = WarmUpdates > 0, warm_updates = WarmUpdates, learning_qualification = qualification, learning_goal = goal, hypothesis_status = hypothesis, transfer_status = "HOLD", calls = Calls, wall_ms = Clock.Elapsed.TotalMilliseconds, native_full_step_parity = "NOT_MEASURED", arms }); FinalSaved = true;
    }

    // Actual entry counters for the copied consumers; native SFT internals are explicitly source-derived.
    private sealed class Budget
    {
        public int NativeSftStarted { get; private set; } public int NativeSftCompleted { get; private set; }
        public int DirectForwardStarted { get; private set; } public int DirectForwardCompleted { get; private set; }
        public int DirectBackwardStarted { get; private set; } public int DirectBackwardCompleted { get; private set; }
        public int OptimizerStarted { get; private set; } public int OptimizerCompleted { get; private set; }
        public int GenerationsStarted { get; private set; } public int GenerationsCompleted { get; set; }
        public int FactorGenerations { get; private set; } public int ScoringStarted { get; private set; } public int ScoringCompleted { get; set; }
        public int SamplesStarted { get; private set; } public int SamplesCompleted { get; private set; }
        public bool FormulaControlsDone { get; set; }
        public int BudgetForwards => DirectForwardStarted + NativeSftStarted;
        public int BudgetBackwards => DirectBackwardStarted + NativeSftStarted;
        public int BudgetUpdates => OptimizerStarted + NativeSftStarted;
        public string SftInternalCountingMethod => "source-derived one Forward/Backward per successful native Trainer call; started calls reserve same budget; failure makes internal completion unknown";
        public void BeginSft() { CheckTime(); if (NativeSftStarted >= 400 || BudgetForwards >= 2400 || BudgetBackwards >= 464 || BudgetUpdates >= 408) throw new InvalidOperationException("SFT_BUDGET"); NativeSftStarted++; }
        public void CompleteSft() => NativeSftCompleted++;
        public void BeginGeneration(bool factor) { if (GenerationsStarted >= 164 || factor && FactorGenerations >= 32) throw new InvalidOperationException("GENERATION_BUDGET"); GenerationsStarted++; if (factor) FactorGenerations++; }
        public void BeginScore() { if (ScoringStarted >= 128) throw new InvalidOperationException("SCORING_BUDGET"); ScoringStarted++; }
        public void Observe(string kind)
        {
            // Completion must be recorded even when the clock expires inside an already started call.
            if (kind.EndsWith("_started", StringComparison.Ordinal)) CheckTime();
            switch (kind)
            {
                case "forward_started": if (BudgetForwards >= 2400) throw new InvalidOperationException("FORWARD_BUDGET"); DirectForwardStarted++; break;
                case "forward_completed": DirectForwardCompleted++; break;
                case "backward_started": if (BudgetBackwards >= 464) throw new InvalidOperationException("BACKWARD_BUDGET"); DirectBackwardStarted++; break;
                case "backward_completed": DirectBackwardCompleted++; break;
                case "optimizer_started": if (BudgetUpdates >= 408) throw new InvalidOperationException("UPDATE_BUDGET"); OptimizerStarted++; break;
                case "optimizer_completed": OptimizerCompleted++; break;
                case "sample_started": SamplesStarted++; break;
                case "sample_completed": SamplesCompleted++; break;
                default: throw new InvalidOperationException("UNKNOWN_OBSERVER:" + kind);
            }
        }
    }
}
