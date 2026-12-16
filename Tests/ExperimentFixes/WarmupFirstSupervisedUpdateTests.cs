// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TrainingLoop.Schedulers;
using TransformerModel;
using TransformerModel.Config;

// The transfer of the repair of the first fine-tuning lesson (the work item "the first step with warm-up",
// number 29-W1 in plan 88 of the same folder).
//
// What is checked, in human terms. Before the very first lesson the learning rate schedule
// with warm-up gives exactly zero. The product training step rightly
// refuses to move the weights at a non-positive rate, so the first lesson
// was formerly performed whole and thrown away: there were a forward and a backward pass, but
// there was no change of the weights. The repair changes exactly one number, the rate of the ZEROTH
// step of the fine-tuning, and touches nothing else in the schedule.
//
// How this is proven here. The same trained start on which the experiment worked
// is restored, and two equal-dose arms receive one and the same four
// lessons in the order "first, second, first, second":
//   arm A is the product training path with warm-up 4 and the corrected zeroth step;
//   arm B is an independent reference: for each lesson its own constant rate is taken,
//             equal to the policy measured by the experiment, and the warm-up is switched off in it, so
//             the correction of the zeroth step does not take part in arm B at all.
// The match of the arms number for number is precisely the proof that the product path
// applied exactly the measured policy and not some other trajectory.
public sealed class WarmupFirstSupervisedUpdateTests
{
    // ── The passport identifiers of the common trained start ─────────────────────────
    private const string StartWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec"; // The fingerprint of the start's weights.
    private const int DonorOptimizerStep = 400; // The step counter of the donor optimizer: a provenance and not a dose.
    private const int ExpectedOptimizerStepAfter = 404; // Four lessons raise the counter to 404.
    private const int TrainableCoordinateCount = 896; // How many numbers of the adapters are permitted to change.
    private const ulong BaseSeed = 62001UL; // The seed of the set's frozen base.
    private const ulong AdapterSeed = 62002UL; // The seed of the set's adapters.
    private const string AdapterStream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const string TopologyLiteral =
        "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The text of the set's topology.
    private const string LoraLiteral =
        "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings.

    // ── The rate schedule assigned to this experiment ─────────────────────────────
    private const int ScheduleWarmupSteps = 4; // The warm-up: four steps.
    private const int ScheduleTotalSteps = 8; // The total steps of the schedule: eight.
    private const float ScheduleMaxLr = 0.001f; // The upper learning rate.
    private const float ScheduleMinLr = 0.0001f; // The lower learning rate.

    // ── The panel reading settings assigned to this experiment ─────────────────────────
    private const int ReadoutSeed = 20261028; // The seed of the output; at zero temperature it does not affect the choice.
    private const int ReadoutMaxNewTokens = 1; // Exactly one token of the answer.
    private const float ReadoutTemperature = 0f; // Greedy output: randomness does not take part.
    private const int ReadoutTopK = 0; // The cut-off by the number of candidates is switched off.
    private const float ReadoutTopP = 1f; // The cut-off by the cumulative probability is switched off.

    // ── The training dose assigned by the repair plan ─────────────────────────────────
    private const int LessonsPerArm = 4; // Four lessons in each arm.
    private const int PlannedGenerations = 12; // Twelve greedy outputs: 4 before and 8 after.
    private const int PlannedScoringForwards = 12; // The same number of scoring forward passes.
    private const int PlannedTrainForwards = 8; // Eight training forward passes: four per arm.
    private const int PlannedTrainBackwards = 8; // Eight training backward passes.
    private const int PlannedUpdates = 8; // Eight optimizer updates.

    // The counters of the actual work: their values are compared with the assigned dose.
    private int _generations; // The actual greedy outputs.
    private int _scoringForwards; // The actual scoring forward passes.
    private int _trainSteps; // The actual training steps; each has one forward and one backward pass.

    // The main training regression of the transfer: the product path with warm-up brings
    // the first lesson to the weights and matches the independent reference of the measured policy.
    [Fact]
    public void RestoredWarmupStart_FirstSupervisedLessonReachesWeights_AndEqualsMeasuredRatePolicy()
    {
        // ── 1. The common trained start is identified by its fingerprint and not by the file name ──
        var bundle = SharedLearnedStartDirectory(); // The folder of the common trained start.
        var weightsPath = Path.Combine(bundle, "S0.weights.bin"); // The file of the start's saved weights.
        Assert.Equal(
            StartWeightsSha256,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(weightsPath))).ToLowerInvariant());

        // ── 2. The numerical settings of the model are read from the description of the set's generation ──
        using var generationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(bundle, "generation.json"))); // The description of the set's generation.
        var modelBlock = generationDocument.RootElement.GetProperty("model"); // The section of the model settings.
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(), // Vocabulary size.
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(), // Attention window length.
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(), // Hidden layer width.
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(), // Number of layers.
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(), // Number of query heads.
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(), // Number of key and value heads.
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(), // Width of the fully connected layer.
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(), // Base of the rotary positions.
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle() // Normalization smoothing.
        };

        // ── 3. The optimizer settings are taken from the set itself and not invented ──
        var optimizerBlock = generationDocument.RootElement.GetProperty("optimizer"); // The optimizer section.
        var beta1 = optimizerBlock.GetProperty("beta1").GetSingle(); // The first moment coefficient.
        var beta2 = optimizerBlock.GetProperty("beta2").GetSingle(); // The second moment coefficient.
        var optimizerDecay = optimizerBlock.GetProperty("weightDecay").GetSingle(); // The weight decay.
        var optimizerEps = optimizerBlock.GetProperty("eps").GetSingle(); // The smoothing of the denominator.
        var trainingBlock = generationDocument.RootElement.GetProperty("training"); // The training section of the set.

        // ── 4. The vocabulary: the very byte-level adapter by which the experiment read ───────
        var tokenizer = BpeTokenizer.Load(Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "P1201", "src", "byte-identity-tokenizer.json"));
        Assert.Equal(config.VocabSize, tokenizer.VocabSize); // The width of the vocabulary must match the model.
        var plusTokenId = tokenizer.Encode("+").Single(); // The id of the plus token.
        var minusTokenId = tokenizer.Encode("-").Single(); // The id of the minus token.

        // ── 5. The lessons and the exam are donor bytes of the set and not rewritten text ──
        var donorRows = File.ReadAllLines(Path.Combine(bundle, "data.source.jsonl"))
            .Where(line => line.Trim().Length > 0)
            .Select(line =>
            {
                using var row = JsonDocument.Parse(line); // Each donor row is parsed separately.
                return (
                    Id: row.RootElement.GetProperty("id").GetString()!,
                    Prompt: row.RootElement.GetProperty("prompt").GetString()!,
                    Answer: row.RootElement.GetProperty("answer").GetString()!);
            })
            .ToArray(); // The donor bytes of the two training rows.
        Assert.Equal(2, donorRows.Length); // The set must contain exactly two training rows.
        Assert.Equal("T1", donorRows[0].Id); // The first training row.
        Assert.Equal("C# result sign: 9-4 =", donorRows[0].Prompt); // Its prompt.
        Assert.Equal("+", donorRows[0].Answer); // Its right answer.
        Assert.Equal("T2", donorRows[1].Id); // The second training row.
        Assert.Equal("C# result sign: 4-9 =", donorRows[1].Prompt); // Its prompt.
        Assert.Equal("-", donorRows[1].Answer); // Its right answer.

        // The reading panel: two training rows and two exam rows, the reference is computed from the prompt by counting.
        var panel = new[]
        {
            (Id: "T1", Prompt: donorRows[0].Prompt, Gold: "+"), // The lesson that must be retained.
            (Id: "T2", Prompt: donorRows[1].Prompt, Gold: "-"), // The second lesson of the panel.
            (Id: "E1", Prompt: "C# result sign: 8-3 =", Gold: "+"), // The first exam.
            (Id: "E2", Prompt: "C# result sign: 3-8 =", Gold: "-") // The second exam.
        };

        // A whole lesson: the prompt and the answer in a row, without an invented line break.
        var lessonTokens = new[]
        {
            tokenizer.Encode(donorRows[0].Prompt + donorRows[0].Answer).ToArray(), // The first lesson in token ids.
            tokenizer.Encode(donorRows[1].Prompt + donorRows[1].Answer).ToArray() // The second lesson in token ids.
        };
        var lessonOrder = new[] { 0, 1, 0, 1 }; // The order of the lessons: first, second, first, second.
        Assert.Equal(LessonsPerArm, lessonOrder.Length); // The dose of both arms: exactly four lessons.

        // ── 6. The training settings: from the set but with the schedule of precisely this experiment ─
        var trainingConfig = new TrainingConfig
        {
            BatchSize = trainingBlock.GetProperty("batchSize").GetInt32(), // The donor's batch size.
            SeqLen = trainingBlock.GetProperty("seqLen").GetInt32(), // The donor's sequence length.
            MaxLr = ScheduleMaxLr, // The upper rate: assigned to this experiment.
            MinLr = ScheduleMinLr, // The lower rate: assigned to this experiment.
            WarmupSteps = ScheduleWarmupSteps, // The warm-up: assigned to this experiment.
            TotalSteps = ScheduleTotalSteps, // The length of the schedule: assigned to this experiment.
            GradAccumSteps = trainingBlock.GetProperty("gradAccumSteps").GetInt32(), // The donor's gradient accumulation.
            GradClipNorm = trainingBlock.GetProperty("gradClipNorm").GetSingle(), // The donor's gradient norm clipping.
            WeightDecay = trainingBlock.GetProperty("weightDecay").GetSingle(), // The donor's schedule decay.
            CheckpointDir = Path.GetTempPath(), // The supervised training step does not use this folder.
            CheckpointEvery = int.MaxValue, // Checkpoints are not saved here.
            LogEvery = int.MaxValue // The log of the product loop is not used here.
        };

        // ── 7. The measured rate policy: the only change is the zeroth step ─
        var productSchedule = new CosineWithWarmup(
            ScheduleWarmupSteps, ScheduleTotalSteps, ScheduleMaxLr, ScheduleMinLr); // The product schedule.
        Assert.Equal(0f, productSchedule.GetLr(0)); // Before the repair the zeroth step gave exactly zero.
        var measuredRates = new[]
        {
            productSchedule.GetLr(1), // The zeroth step takes the rate of the first step: the upper one divided by the warm-up.
            productSchedule.GetLr(1), // The first step stays the product one.
            productSchedule.GetLr(2), // The second step stays the product one.
            productSchedule.GetLr(3) // The third step stays the product one.
        };
        // The numbers of the measured policy are pinned by the plan: .00025, .00025, .0005, .00075.
        Assert.Equal(ScheduleMaxLr / 4f, measuredRates[0]);
        Assert.Equal(ScheduleMaxLr / 4f, measuredRates[1]);
        Assert.Equal(ScheduleMaxLr / 2f, measuredRates[2]);
        Assert.Equal(ScheduleMaxLr * 3f / 4f, measuredRates[3]);

        // ── 8. Two equal-dose arms from one and the same restored start ─
        var randomIdentity = new LlmModelRandomStateIdentity(
            Sha256Text(TopologyLiteral), Sha256Text(LoraLiteral)); // The pair of identifiers of the generator snapshot.
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(bundle, "S0.rng.json")))
            ?? throw new InvalidOperationException("WARMUP_FIRST_UPDATE_RANDOM_STATE_UNREADABLE");

        LlmModel BuildRestoredModel()
        {
            LlmModel built; // The model is declared outside the seed block so as to live on.
            using (Initializers.UseDeterministicSeed(BaseSeed)) built = new LlmModel(config); // The base with the same seed.
            LoraApplicator.ApplySeeded(
                built,
                new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
                AdapterSeed,
                AdapterStream); // The query and value adapters with the same seed and stream.
            built.LoadCheckpoint(weightsPath); // The saved weights of the start are laid over the initial values.
            built.RestoreRandomState(randomSnapshot, randomIdentity); // The generator is restored with a check of the identifiers.
            return built; // A ready copy of the common start.
        }

        var armA = BuildRestoredModel(); // The model of arm A: the product path with warm-up.
        var armB = BuildRestoredModel(); // The model of arm B: the independent reference of the measured policy.

        var bindingsA = AdapterBindings(armA); // The named trainable arrays of arm A.
        var bindingsB = AdapterBindings(armB); // The named trainable arrays of arm B.
        Assert.Equal(
            bindingsA.Select(binding => binding.Key).ToArray(),
            bindingsB.Select(binding => binding.Key).ToArray()); // The recipients of the lesson must match.
        Assert.Equal(TrainableCoordinateCount, bindingsA.Sum(binding => binding.Parameter.Value.Data.Length));

        var donorOptimizer = AdamWPortableState.FromBytes(
            File.ReadAllBytes(Path.Combine(bundle, "S0.optimizer.bin")))
            ?? throw new InvalidOperationException("WARMUP_FIRST_UPDATE_DONOR_OPTIMIZER_UNREADABLE");
        Assert.Equal(DonorOptimizerStep, donorOptimizer.Step); // The passport named the donor step counter 400.

        var optimizerA = new AdamW(beta1, beta2, optimizerDecay, optimizerEps); // The optimizer of arm A.
        var optimizerB = new AdamW(beta1, beta2, optimizerDecay, optimizerEps); // The optimizer of arm B.
        Assert.True(optimizerA.TryImportPortableState(bindingsA, donorOptimizer)); // The donor moments into arm A.
        Assert.True(optimizerB.TryImportPortableState(bindingsB, donorOptimizer)); // The same moments into arm B.

        // The "before" snapshots: the numbers are copied, so that the comparison does not look into the same memory.
        var weightsBeforeA = NamedCopy(bindingsA); // The trainable numbers of arm A before the lessons.
        var frozenBeforeA = FrozenHash(armA); // The fingerprint of arm A's frozen base before the lessons.
        var frozenBeforeB = FrozenHash(armB); // The fingerprint of arm B's frozen base before the lessons.
        Assert.Equal(frozenBeforeA, frozenBeforeB); // The arms start from one and the same frozen base.
        Assert.Equal(
            NamedHash(weightsBeforeA),
            NamedHash(NamedCopy(bindingsB))); // And with one and the same trainable numbers.

        // ── 9. The common panel BEFORE the training: four rows, one greedy output each ────
        var panelBefore = panel
            .Select(row => ReadRow(armA, tokenizer, row.Id, row.Prompt, row.Gold, plusTokenId, minusTokenId))
            .ToArray(); // The panel before the training is read once: the states of the arms match.
        Assert.Equal(2, panelBefore.Count(row => row.Correct)); // Before the lessons exactly two answers out of four are right.

        // ── 10. Arm A: the product training path, four lessons in a row ──────────
        var trainerA = new Trainer(trainingConfig); // Arm A has its own step counter of the schedule.
        var lossesA = new float[lessonOrder.Length]; // The losses of each lesson of arm A.
        for (var index = 0; index < lessonOrder.Length; index++)
        {
            lossesA[index] = trainerA.TrainSupervisedNextTokenStep(
                armA, optimizerA, lessonTokens[lessonOrder[index]], 1f); // A real product step.
            _trainSteps++; // One training forward and one backward pass.
        }

        // ── 11. Arm B: the same lesson, but the rate of each step is set explicitly ───────
        var lossesB = new float[lessonOrder.Length]; // The losses of each lesson of arm B.
        for (var index = 0; index < lessonOrder.Length; index++)
        {
            var rate = measuredRates[index]; // The rate of this step by the measured policy.
            // The warm-up is switched off, the upper and the lower rates are equal: the schedule gives exactly this rate
            // at its zeroth step, and the correction of the warm-up's zeroth step does not take part.
            var constantRateTrainer = new Trainer(trainingConfig with
            {
                WarmupSteps = 0,
                MaxLr = rate,
                MinLr = rate
            });
            lossesB[index] = constantRateTrainer.TrainSupervisedNextTokenStep(
                armB, optimizerB, lessonTokens[lessonOrder[index]], 1f); // The same lesson at the same rate.
            _trainSteps++; // One more training forward and backward pass.
        }

        // The losses of each lesson matched in both arms: this is the same training trajectory.
        Assert.Equal(lossesA, lossesB);
        // The number of permitted updates is exactly four for each arm and no more.
        Assert.Equal(LessonsPerArm * 2, _trainSteps);

        // ── 12. The first lesson reached the weights: the state moved and did not stay ──
        var weightsAfterA = NamedCopy(bindingsA); // The trainable numbers of arm A after the lessons.
        var weightsAfterB = NamedCopy(bindingsB); // The trainable numbers of arm B after the lessons.
        var changedCoordinates = weightsBeforeA
            .Sum(entry => entry.Value
                .Where((value, index) => value != weightsAfterA[entry.Key][index])
                .Count()); // How many of the permitted numbers really changed.
        Assert.Equal(TrainableCoordinateCount, changedCoordinates); // All 896 permitted numbers have moved.

        // ── 13. The product path matched the reference of the measured policy number for number ─
        Assert.Equal(NamedHash(weightsAfterA), NamedHash(weightsAfterB)); // The weights of both arms matched.
        Assert.Equal(
            MomentsHash(optimizerA.ExportPortableState(bindingsA)),
            MomentsHash(optimizerB.ExportPortableState(bindingsB))); // And the optimizer moments matched.
        Assert.Equal(ExpectedOptimizerStepAfter, optimizerA.ExportPortableState(bindingsA).Step); // 400 → 404.
        Assert.Equal(ExpectedOptimizerStepAfter, optimizerB.ExportPortableState(bindingsB).Step); // And in arm B.

        // ── 14. The lessons changed only the permitted numbers: the base is intact in both arms ─
        Assert.Equal(frozenBeforeA, FrozenHash(armA)); // The frozen base of arm A has not changed.
        Assert.Equal(frozenBeforeB, FrozenHash(armB)); // The frozen base of arm B has not changed.

        // ── 15. The panels AFTER: four rows for each arm ───────────────────
        var panelAfterA = panel
            .Select(row => ReadRow(armA, tokenizer, row.Id, row.Prompt, row.Gold, plusTokenId, minusTokenId))
            .ToArray(); // The panel of arm A after the lessons.
        var panelAfterB = panel
            .Select(row => ReadRow(armB, tokenizer, row.Id, row.Prompt, row.Gold, plusTokenId, minusTokenId))
            .ToArray(); // The panel of arm B after the lessons.

        for (var index = 0; index < panel.Length; index++)
        {
            Assert.Equal(panelAfterA[index].Answer, panelAfterB[index].Answer); // The answers of the arms matched.
            Assert.Equal(panelAfterA[index].LogGold, panelAfterB[index].LogGold); // And the confidence numbers too.
            Assert.Equal(panelAfterA[index].LogOther, panelAfterB[index].LogOther);
        }

        // The measured result of the experiment is keeping two right answers out of four and not
        // a gain in accuracy. This is recorded as it is and is not improved after the fact.
        Assert.Equal(2, panelAfterA.Count(row => row.Correct));
        Assert.Equal("+", panelAfterA[0].Answer); // The first lesson is retained: the answer is "plus".
        Assert.True(panelAfterA[0].Correct); // And it is right, as before the training.
        Assert.Equal(panelBefore.Select(row => row.Answer), panelAfterA.Select(row => row.Answer));

        // The measured worsening of the first exam row is kept in the panel:
        // the confidence in the right token fell, and the margin between the right and the wrong one narrowed.
        Assert.True(panelAfterA[2].LogGold < panelBefore[2].LogGold);
        Assert.True(
            panelAfterA[2].LogGold - panelAfterA[2].LogOther
            < panelBefore[2].LogGold - panelBefore[2].LogOther);

        // ── 16. The assigned dose is kept exactly, without hidden extra calls ─────
        Assert.Equal(PlannedGenerations, _generations); // Twelve greedy outputs.
        Assert.Equal(PlannedScoringForwards, _scoringForwards); // Twelve scoring passes.
        Assert.Equal(PlannedTrainForwards, _trainSteps); // Eight training forward passes.
        Assert.Equal(PlannedTrainBackwards, _trainSteps); // The same number of backward passes.
        Assert.Equal(PlannedUpdates, _trainSteps); // And the same number of optimizer updates.

        // ── 17. The state obtained is saved once at the assigned path ───
        SaveTrainedStateOnce(
            armA,
            optimizerA,
            bindingsA,
            lessonOrder.Length,
            measuredRates,
            panelAfterA);
    }

    // Saving the state obtained once at the path assigned by the repair
    // plan. A repeated run does not rewrite the bytes: it recomputes them and
    // compares the fingerprints, so the saving stays the only one.
    private static void SaveTrainedStateOnce(
        LlmModel model,
        AdamW optimizer,
        IReadOnlyList<AdamWParameterBinding> bindings,
        int supervisedStepsPerformed,
        IReadOnlyList<float> appliedRates,
        IReadOnlyList<PanelReadout> panelAfter)
    {
        var target = Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "p12-warmup4-r29", "v1");
        var scratch = Path.Combine(Path.GetTempPath(), $"p12-warmup4-r29-{Guid.NewGuid():N}");
        Directory.CreateDirectory(scratch); // A draft folder: the bytes are first computed and then compared.
        try
        {
            // The weights of the obtained state in the product checkpoint format.
            var weightsPath = Path.Combine(scratch, "S1.weights.bin");
            model.SaveCheckpoint(weightsPath);
            // The optimizer moments and its step counter in a portable form.
            var optimizerState = optimizer.ExportPortableState(bindings);
            File.WriteAllBytes(Path.Combine(scratch, "S1.optimizer.bin"), optimizerState.ToBytes());
            // A snapshot of the random number generator with the same bundle identifiers.
            var randomState = model.CaptureRandomState(
                Sha256Text(TopologyLiteral), Sha256Text(LoraLiteral), 0);
            WriteText(
                Path.Combine(scratch, "S1.rng.json"),
                JsonSerializer.Serialize(randomState, new JsonSerializerOptions { WriteIndented = true }));

            // The passport of the state: where the start is taken from, what exactly was done and what this does not prove.
            var manifest = new
            {
                origin_bundle = "experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1",
                origin_weights_sha256 = StartWeightsSha256,
                load_compatible_tokenizer =
                    "experiments-v2/RP01-MICRO/P1201/src/byte-identity-tokenizer.json",
                lesson_order = new[] { "T1", "T2", "T1", "T2" },
                applied_learning_rates = appliedRates,
                schedule = new
                {
                    warmup_steps = ScheduleWarmupSteps,
                    total_steps = ScheduleTotalSteps,
                    max_lr = ScheduleMaxLr,
                    min_lr = ScheduleMinLr
                },
                optimizer_step_before = DonorOptimizerStep,
                optimizer_step_after = optimizerState.Step,
                trainable_coordinates = TrainableCoordinateCount,
                supervised_steps_performed = supervisedStepsPerformed,
                supervised_counter_note =
                    "число выполненных шагов дообучения записано как метаданные; "
                    + "продуктового способа восстановить приватный счётчик расписания нет",
                panel_after = panelAfter.Select(row => new
                {
                    id = row.Id,
                    answer = row.Answer,
                    correct = row.Correct
                }).ToArray(),
                evidence_note =
                    "состояние получено проверкой WarmupFirstSupervisedUpdateTests; "
                    + "два верных ответа из четырёх — сохранение, а не прирост точности",
                files = new[] { "S1.weights.bin", "S1.optimizer.bin", "S1.rng.json" }
                    .Select(name => new
                    {
                        name,
                        sha256 = Convert
                            .ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(scratch, name))))
                            .ToLowerInvariant()
                    }).ToArray()
            };
            WriteText(
                Path.Combine(scratch, "manifest.json"),
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

            var names = new[] { "S1.weights.bin", "S1.optimizer.bin", "S1.rng.json", "manifest.json" };

            // The verdict on whether the trained start is published is taken from the repository.
            //
            // Why the former check "the directory does not exist yet" is not enough. It protects only
            // while the directory lies on disk. A directory tracked by the repository can be deleted
            // locally, and then the condition becomes true again, and the run writes other bytes into
            // the PUBLISHED path. A published trained start is never
            // overwritten and never recreated: its absence on disk is
            // a reason to fail honestly with a clear message and not a reason to write one's own.
            var published = ExperimentFixes.ExperimentEvidenceSink.IsPublishedEvidenceDirectory(
                FindRepositoryRoot(), target, out var publishedVerdict);

            // The first and only save: only when the directory does not exist AND is not published.
            if (!Directory.Exists(target) && !published)
            {
                Directory.CreateDirectory(target); // The first and only saving.
                foreach (var name in names)
                    File.Copy(Path.Combine(scratch, name), Path.Combine(target, name));
            }

            // Regardless of whether anything was written now, the saved bytes must match.
            foreach (var name in names)
            {
                var savedPath = Path.Combine(target, name);
                Assert.True(File.Exists(savedPath),
                    $"WARMUP_FIRST_UPDATE_SAVED_STATE_MISSING:{name}; каталог обученного старта {target};"
                    + $" вердикт хранилища: {publishedVerdict}");
                Assert.Equal(
                    Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(scratch, name))))
                        .ToLowerInvariant(),
                    Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(savedPath))).ToLowerInvariant());
            }
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true); // No draft remains.
        }
    }

    // Writing a text by the rules of the repository: UTF-8 without a mark, the line break LF,
    // without trailing spaces.
    private static void WriteText(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n'); // Line breaks are converted to LF.
        var lines = normalized.Split('\n').Select(line => line.TrimEnd(' ', '\t')); // Trailing spaces are cut off.
        var payload = string.Join("\n", lines).TrimEnd('\n') + "\n"; // Exactly one line break at the end.
        File.WriteAllText(path, payload, new UTF8Encoding(false)); // A byte order mark is not written.
    }

    // One reading of the panel: a greedy output by the product generator plus a separate
    // scoring forward pass from which the confidence numbers are taken.
    private PanelReadout ReadRow(
        LlmModel model,
        BpeTokenizer tokenizer,
        string id,
        string prompt,
        string gold,
        int plusTokenId,
        int minusTokenId)
    {
        var generator = new TextGenerator(model, tokenizer); // The product generator on the current state.
        var receipt = generator.GenerateDetailed(
            prompt, ReadoutMaxNewTokens, ReadoutTemperature, ReadoutTopK, ReadoutTopP,
            ReadoutSeed, null, CancellationToken.None); // Reading exactly one token of the answer.
        _generations++; // One greedy output.

        var promptIds = tokenizer.Encode(prompt).ToArray(); // The token ids of the prompt.
        var scored = model.Forward(
            new Tensor(promptIds.Select(value => (float)value).ToArray(), new TensorShape(1, promptIds.Length)),
            training: false); // A scoring forward pass on the same prompt.
        _scoringForwards++; // One scoring pass.

        var vocabulary = scored.Shape.Dimensions[2]; // The width of the vocabulary in the output numbers.
        var lastPosition = promptIds.Length - 1; // The last position of the prompt decides the next token.
        var lastLogits = new float[vocabulary]; // The numbers of the last position.
        Array.Copy(scored.Data, lastPosition * vocabulary, lastLogits, 0, vocabulary); // A copy of these numbers.
        var logSoftmax = LogSoftmax(lastLogits); // The log probabilities of all the tokens.
        var goldIsPlus = gold == "+"; // Which token is considered right for this row.
        return new PanelReadout(
            id,
            receipt.Text,
            string.Equals(receipt.Text, gold, StringComparison.Ordinal),
            goldIsPlus ? logSoftmax[plusTokenId] : logSoftmax[minusTokenId],
            goldIsPlus ? logSoftmax[minusTokenId] : logSoftmax[plusTokenId]);
    }

    // One row of the panel: the answer, the correctness and two log probabilities.
    private sealed record PanelReadout(
        string Id, string Answer, bool Correct, double LogGold, double LogOther);

    // The log probabilities over all the candidates, computed in double precision.
    private static double[] LogSoftmax(IReadOnlyList<float> logits)
    {
        var maximum = double.NegativeInfinity; // The greatest number: it is subtracted for the sake of stability.
        foreach (var value in logits) maximum = Math.Max(maximum, value);
        var exponentialSum = 0d; // The sum of the exponentials of the shifted numbers.
        foreach (var value in logits) exponentialSum += Math.Exp(value - maximum);
        var logSum = Math.Log(exponentialSum) + maximum; // The logarithm of the sum without a loss of accuracy.
        var result = new double[logits.Count]; // The ready log probabilities.
        for (var index = 0; index < logits.Count; index++) result[index] = logits[index] - logSum;
        return result;
    }

    // The named trainable arrays of the query and value adapters in a fixed order.
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => new[] { "q_proj", "v_proj" }
                .Select(target => model.GetAttachedProjectionAdapter(block, target)!))
            .Cast<LoraLinear>()
            .ToArray(); // All the attached adapters of all the blocks.
        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance); // Their parameters by reference identity.
        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray(); // The named bindings in a fixed order.
        Assert.NotEmpty(bindings); // An empty set of the lesson's recipients is not permissible.
        return bindings;
    }

    // Full copies of the numbers of the trainable arrays: the "before and after" comparison does not look into one memory.
    private static Dictionary<string, float[]> NamedCopy(IReadOnlyList<AdamWParameterBinding> bindings)
        => bindings.ToDictionary(
            binding => binding.Key,
            binding => (float[])binding.Parameter.Value.Data.Clone(),
            StringComparer.Ordinal);

    // The fingerprint of the named numbers: the names and all the numbers in a fixed order.
    private static string NamedHash(Dictionary<string, float[]> named)
    {
        using var stream = new MemoryStream(); // The buffer for the names and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // The binary writer.
        foreach (var (key, values) in named.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            writer.Write(key); // The name of the array.
            foreach (var value in values) writer.Write(value); // All its numbers.
        }

        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of the optimizer moments together with its step counter.
    private static string MomentsHash(AdamWPortableState state)
    {
        using var stream = new MemoryStream(); // The buffer for the moments and the counter.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // The binary writer.
        writer.Write(state.Step); // The step counter of the optimizer.
        foreach (var entry in state.Entries.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            writer.Write(entry.Key); // The name of the array.
            foreach (var value in entry.FirstMoment) writer.Write(value); // The first moment.
            foreach (var value in entry.SecondMoment) writer.Write(value); // The second moment.
        }

        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of the frozen base: everything that the lessons are forbidden to change.
    private static string FrozenHash(LlmModel model)
    {
        using var stream = new MemoryStream(); // The buffer for the numbers of the base.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // The binary writer.
        foreach (var parameter in model.Parameters().Where(parameter => !parameter.Value.RequiresGrad))
            foreach (var value in parameter.Value.Data) writer.Write(value); // All the numbers of a frozen array.

        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of a string: the snapshot of the set's random number generator is signed with it.
    private static string Sha256Text(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The path to the common saved trained start from which the experiment began.
    private static string SharedLearnedStartDirectory() => Path.Combine(
        FindRepositoryRoot(),
        "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "h64-rms-row", "v1");

    // The climb from the build folder to the repository root: the paths do not depend on the launch location.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory); // The folder of the built tests.
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName; // The root is found by the solution file.

            current = current.Parent; // Otherwise we climb one more level up.
        }

        throw new DirectoryNotFoundException("WARMUP_FIRST_UPDATE_REPOSITORY_ROOT_NOT_FOUND");
    }
}
