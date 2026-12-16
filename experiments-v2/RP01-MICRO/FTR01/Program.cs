// A repeat of experiment 02 on a trained start. One arm is one process, as in the original
// experiment: this way the counters of allocations and garbage collections and the memory peak are not polluted by the neighbour.
//
// The order inside the process:
//   1) build the model with the same seeds as in the original experiment;
//   2) the acquisition: train without the cache until both training rows become right,
//      with a hard ceiling; this section is common to both arms and is not measured;
//   3) the measured window: exactly four native updates, as in the card of experiment 02,
//      with the cache or without it; this is the only factor;
//   4) record the readings and the fingerprints of the state.
//
// The acquisition is the same in both arms, so their trained start must
// match byte for byte. This is checked by the fingerprint and compared by the comparing step.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal static class Program
{
    // The historical fingerprint of the core from which the copy of the sources of experiment 02 was taken.
    private const string CoreCommit = "62bcc8f2368840e22d2ea98ef16d9bd526ad9a39";

    // The same two training and two exam rows as in the card of experiment 02.
    private static readonly (string Prompt, string Answer)[] Train =
        [("C# result sign: 9-4 =", "+"), ("C# result sign: 4-9 =", "-")];
    private static readonly (string Prompt, string Answer)[] Exam =
        [("C# result sign: 8-3 =", "+"), ("C# result sign: 3-8 =", "-")];

    // The ceiling of the acquisition. The stop comes earlier, as soon as both training rows are right.
    private const int AcquisitionCeiling = 3000;

    // How often to look whether it is time to stop. Each look costs two forward passes.
    private const int AcquisitionCheckEvery = 25;

    // The measured window is exactly as many updates as in the card of experiment 02.
    private const int MeasuredUpdates = 4;

    public static int Main(string[] args)
    {
        if (args.Length != 2 || (args[0] != "A" && args[0] != "B"))
            throw new ArgumentException("Usage: FTR01 <A|B> <new-result.json>");
        var arm = args[0];
        var outputPath = Path.GetFullPath(args[1]);

        // The same architecture as in the card of experiment 02: nothing is chosen anew.
        var cfg = new ModelConfig
        {
            VocabSize = 256, ContextLen = 64, HiddenDim = 64,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
            RopeTheta = 10000f, RmsNormEps = 1e-5f
        };

        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, "frozen-transpose-probe-v1");

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("Missing actual trainable/frozen state.");

        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();

        // ── The state before any training: the cold reference point ──────────────
        Linear.ExperimentReuseFrozenTranspose = false;
        var coldTrain = Observe(model, Train);
        var coldExam = Observe(model, Exam);
        var coldTrainableHash = ParametersHash(trainable);
        var frozenBefore = ParametersHash(frozen);

        // ── The acquisition: the common section, the cache is off in both arms ──
        // One optimizer for the whole run: the measured window continues its moments,
        // as further training from a trained start should.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var acquireTrainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, SeqLen = 64, WarmupSteps = 0, TotalSteps = AcquisitionCeiling,
            MaxLr = 1e-3f, MinLr = 1e-3f, GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f
        });

        var acquireWatch = Stopwatch.StartNew();
        var acquireLosses = new List<float>(AcquisitionCeiling);
        var acquireTrace = new List<object>();
        var qualifiedAt = -1;
        var acquireUpdates = 0;
        for (var step = 0; step < AcquisitionCeiling; step++)
        {
            acquireLosses.Add(acquireTrainer.TrainSupervisedNextTokenStep(
                model, optimizer, sequences[step % 2], weight: 1f));
            acquireUpdates = step + 1;

            if (acquireUpdates % AcquisitionCheckEvery != 0) continue;

            var panel = Observe(model, Train);
            var correct = panel.Count(x => x.Exact);
            acquireTrace.Add(new
            {
                update = acquireUpdates,
                loss = acquireLosses[^1],
                train_exact = correct,
                train_denominator = Train.Length,
                train_mean_nll = panel.Average(x => x.TargetNll),
                train_mean_gold_rank = panel.Average(x => (double)x.GoldRank)
            });
            if (correct == Train.Length) { qualifiedAt = acquireUpdates; break; }
        }
        acquireWatch.Stop();

        // The panel of the trained start: this is the input of the measured window.
        var startTrain = Observe(model, Train);
        var startExam = Observe(model, Exam);
        var startTrainableHash = ParametersHash(trainable);
        var startOptimizer = optimizer.CaptureState();
        var startOptimizerHash = OptimizerHash(startOptimizer);

        // ── The measured window: four native updates, the only factor ────────────
        var measuredTrainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, SeqLen = 64, WarmupSteps = 0, TotalSteps = MeasuredUpdates,
            MaxLr = 1e-3f, MinLr = 1e-3f, GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f
        });

        Linear.ExperimentReuseFrozenTranspose = arm == "B";
        using var process = Process.GetCurrentProcess();
        var cpu0 = process.TotalProcessorTime;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        var losses = new float[MeasuredUpdates];
        for (var step = 0; step < MeasuredUpdates; step++)
            losses[step] = measuredTrainer.TrainSupervisedNextTokenStep(
                model, optimizer, sequences[step % 2], weight: 1f);
        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - alloc0;
        process.Refresh();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
        var gcCounts = new[]
        {
            GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2
        };
        var cacheHits = Linear.ExperimentCacheHits;
        var cacheMisses = Linear.ExperimentCacheMisses;
        var cachedFloats = Linear.ExperimentCachedFloats;
        var peakWorkingSet = process.PeakWorkingSet64;

        // The observation after the window goes without the cache in both arms, so that the cost of the reading matches.
        Linear.ExperimentReuseFrozenTranspose = false;
        var afterTrain = Observe(model, Train);
        var afterExam = Observe(model, Exam);
        var afterTrainableHash = ParametersHash(trainable);
        var frozenAfter = ParametersHash(frozen);
        var afterOptimizer = optimizer.CaptureState();
        var afterOptimizerHash = OptimizerHash(afterOptimizer);

        var readout = new
        {
            id = "NEURAL-FROZEN-TRANSPOSE-RETRAINED-01",
            retry_of = "NEURAL-FROZEN-TRANSPOSE-01",
            core_commit = CoreCommit,
            arm,
            arm_meaning = arm == "A"
                ? "каждый раз переставлять замороженную матрицу заново"
                : "переставить замороженную матрицу один раз и дальше брать готовую",
            actual_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            actual_update_rule = "native SFT next-token CE -> native backward -> native AdamW",
            dpo_steps = 0,
            external_teacher_calls = 0,
            generate_calls = 0,
            model_config = cfg,
            base_seed = 62001UL,
            lora_seed = 62002UL,
            lora = new { rank = 4, alpha = 8f, dropout = 0f, targets = new[] { "q_proj", "v_proj" }, stream = "frozen-transpose-probe-v1" },
            byte_tokenizer = "UTF-8 IDs 0..255; exactly native BPE with zero merges; no EOS added",
            train = Train.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            exam = Exam.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            train_order = "T1,T2,T1,T2 — повторяется и в приобретении, и в измеряемом окне",
            full_sequence_sft = true,
            trainable_parameter_arrays = trainable.Length,
            frozen_parameter_arrays = frozen.Length,

            acquisition = new
            {
                purpose = "общий для обоих плеч обученный старт; кэш выключен, участок не измеряется",
                ceiling = AcquisitionCeiling,
                check_every = AcquisitionCheckEvery,
                updates_used = acquireUpdates,
                qualified_at_update = qualifiedAt,
                qualified = qualifiedAt > 0,
                learning_rate = 1e-3f,
                first_loss = acquireLosses.Count > 0 ? acquireLosses[0] : float.NaN,
                last_loss = acquireLosses.Count > 0 ? acquireLosses[^1] : float.NaN,
                loss_sequence_sha256 = FloatSequenceHash(acquireLosses),
                wall_ms = acquireWatch.Elapsed.TotalMilliseconds,
                trace = acquireTrace
            },

            cold_before_acquisition = new { train = coldTrain, exam = coldExam, trainable_sha256 = coldTrainableHash },
            trained_start = new
            {
                train = startTrain, exam = startExam,
                trainable_sha256 = startTrainableHash,
                optimizer_sha256 = startOptimizerHash,
                optimizer_step = startOptimizer.Step
            },
            after_measured_window = new
            {
                train = afterTrain, exam = afterExam,
                trainable_sha256 = afterTrainableHash,
                optimizer_sha256 = afterOptimizerHash,
                optimizer_step = afterOptimizer.Step
            },

            frozen_before_sha256 = frozenBefore,
            frozen_after_sha256 = frozenAfter,
            frozen_state_unchanged = frozenBefore == frozenAfter,
            actual_parameter_write = startTrainableHash != afterTrainableHash,

            measured_window = new
            {
                updates = MeasuredUpdates,
                losses,
                train_cost = new
                {
                    allocated_bytes = allocated,
                    elapsed_ms = watch.Elapsed.TotalMilliseconds,
                    process_cpu_ms = cpuMs,
                    gc_collections = gcCounts
                },
                mechanism = new
                {
                    train_cache_hits = cacheHits,
                    train_cache_misses = cacheMisses,
                    retained_cache_float_payload_bytes = cachedFloats * sizeof(float)
                }
            },
            process_peak_working_set_bytes = peakWorkingSet,

            limitations = new[]
            {
                "Опыт обучения с учителем и адаптерами низкого ранга; это не заявление о выигрыше в обучении предпочтений",
                "Одно исполнение на плечо; время и загрузка процессора шумные по природе",
                "Нет восстановления состояния, изменения замороженной базы, параллельного обучения и переноса кэша между моделями",
                "Все цели учебных строк намеренно не менялись относительно карточки опыта 02",
                "Приобретение добавлено этим повтором; в карточке опыта 02 его не было"
            }
        };

        using var stream = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, readout, new JsonSerializerOptions { WriteIndented = true });
        return 0;
    }

    private static int[] Bytes(string text) => Encoding.UTF8.GetBytes(text).Select(x => (int)x).ToArray();

    // One reading of one row: the argmax of the last logit, the correctness, the surprisal and the rank.
    private sealed record Reading(
        string Prompt, int GoldTokenId, int PredictedTokenId, bool Exact,
        double TargetNll, int GoldRank, float[] LastLogits);

    private static Reading[] Observe(LlmModel model, (string Prompt, string Answer)[] panel)
    {
        return panel.Select(row =>
        {
            var ids = Bytes(row.Prompt);
            var tensor = new Tensor(ids.Select(i => (float)i).ToArray(), new TensorShape(1, ids.Length));
            var logits = model.Forward(tensor, training: false);
            var offset = (ids.Length - 1) * model.Config.VocabSize;
            var max = double.NegativeInfinity;
            var best = 0;
            for (var i = 0; i < model.Config.VocabSize; i++)
                if (logits.Data[offset + i] > max) { max = logits.Data[offset + i]; best = i; }
            double sum = 0;
            for (var i = 0; i < model.Config.VocabSize; i++) sum += Math.Exp(logits.Data[offset + i] - max);
            var target = Bytes(row.Answer)[0];
            var nll = max + Math.Log(sum) - logits.Data[offset + target];
            var rank = 1;
            for (var i = 0; i < model.Config.VocabSize; i++)
                if (logits.Data[offset + i] > logits.Data[offset + target]) rank++;
            var values = logits.Data.AsSpan(offset, model.Config.VocabSize).ToArray();
            return new Reading(row.Prompt, target, best, best == target, nll, rank, values);
        }).ToArray();
    }

    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var d in parameter.Value.Shape.Dimensions) writer.Write(d);
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    private static string OptimizerHash(AdamWStateSnapshot snapshot)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(snapshot.Step);
        foreach (var entry in snapshot.Entries)
        {
            writer.Write(entry.FirstMoment.Length);
            foreach (var value in entry.FirstMoment) writer.Write(value);
            foreach (var value in entry.SecondMoment) writer.Write(value);
        }
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of the whole sequence of the acquisition losses: this way the comparison of the arms does not
    // depend on the volume of the recorded numbers.
    private static string FloatSequenceHash(IEnumerable<float> values)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var value in values) writer.Write(value);
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }
}
