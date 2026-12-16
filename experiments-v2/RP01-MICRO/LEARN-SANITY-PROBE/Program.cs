// A learnability probe of the native teacher. Not a row of the queue and not an experiment with a card.
// The task of the probe: to show positive signs of learning in the very same teacher
// that was measured in experiment NEURAL-FROZEN-TRANSPOSE-01, in order to tell
// "the edit is harmless" from "the training is broken". One factor, the number of steps.
// The model, the seeds, the adapters, the optimizer and the learning rate are taken from that experiment without changes.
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
    private const string CoreCommit = "62bcc8f2368840e22d2ea98ef16d9bd526ad9a39";

    // The training examples are exactly the same two opposed rows as in experiment No. 02.
    private static readonly (string Prompt, string Answer)[] Train =
        [("C# result sign: 9-4 =", "+"), ("C# result sign: 4-9 =", "-")];

    // The exam is the same two new close tasks.
    private static readonly (string Prompt, string Answer)[] Exam =
        [("C# result sign: 8-3 =", "+"), ("C# result sign: 3-8 =", "-")];

    // The checkpoints by the accumulated number of steps. 4 is the point of experiment No. 02.
    private static readonly int[] Checkpoints = [0, 4, 20, 100, 400];

    // One measurement over one row: what the model proposes after the question, how probable
    // the right answer is and what place it takes among all 256 options.
    private sealed record Answer(string Prompt, int GoldTokenId, int PredictedTokenId,
        bool Exact, double TargetNll, int GoldRank);

    // The slice at a checkpoint: the training examples and the exam side by side.
    private sealed record Point(int Steps, Answer[] TrainSet, Answer[] ExamSet,
        int TrainExactOf2, int ExamExactOf2, double TrainMeanNll, double ExamMeanNll,
        double TrainMeanGoldRank, double ExamMeanGoldRank);

    public static int Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Usage: <new-result.json>");
        var totalSteps = Checkpoints[^1];

        var cfg = new ModelConfig { VocabSize = 256, ContextLen = 64, HiddenDim = 64,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
            RopeTheta = 10000f, RmsNormEps = 1e-5f };
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001UL)) model = new LlmModel(cfg);
        LoraApplicator.ApplySeeded(model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            62002UL, "frozen-transpose-probe-v1");

        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("Missing actual trainable/frozen state.");

        // The cache of transposed matrices is off: the probe measures the original behaviour and not the factor of experiment No. 02.
        Linear.ExperimentReuseFrozenTranspose = false;

        // MaxLr == MinLr, so the learning rate is constant and does not depend on TotalSteps.
        var trainer = new Trainer(new TrainingConfig { BatchSize = 1, SeqLen = 64,
            WarmupSteps = 0, TotalSteps = totalSteps, MaxLr = 1e-3f, MinLr = 1e-3f,
            GradClipNorm = 1f, GradAccumSteps = 1, WeightDecay = 0f });
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var sequences = Train.Select(row => Bytes(row.Prompt + row.Answer)).ToArray();

        var losses = new float[totalSteps];
        var points = new List<Point>();
        var done = 0;
        foreach (var checkpoint in Checkpoints)
        {
            // We train on exactly up to this checkpoint, the order of the examples is 0,1,0,1,...
            for (; done < checkpoint; done++)
                losses[done] = trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[done % 2], weight: 1f);

            var onTrain = Observe(model, Train);
            var onExam = Observe(model, Exam);
            points.Add(new Point(checkpoint, onTrain, onExam,
                onTrain.Count(x => x.Exact), onExam.Count(x => x.Exact),
                onTrain.Average(x => x.TargetNll), onExam.Average(x => x.TargetNll),
                onTrain.Average(x => (double)x.GoldRank), onExam.Average(x => (double)x.GoldRank)));
        }

        var start = points[0];
        var end = points[^1];
        var readout = new
        {
            probe = "LEARN-SANITY-PROBE",
            purpose = "положительные признаки обучаемости нативного учителя; не строка очереди, карточки нет",
            core_commit = CoreCommit,
            measured_learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            update_rule = "native SFT next-token CE -> native backward -> native AdamW",
            single_factor = "число шагов обучения; всё остальное совпадает с NEURAL-FROZEN-TRANSPOSE-01",
            full_sequence_sft = true,
            loss_covers_whole_sequence_note = "ошибка считается по всей строке, ответ занимает одну позицию из всей длины",
            frozen_output_head_note = "lm_head заморожен; обучаемы только адаптеры q_proj и v_proj ранга 4",
            model_config = cfg,
            base_seed = 62001UL, lora_seed = 62002UL, learning_rate = 1e-3f,
            trainable_parameter_arrays = trainable.Length,
            frozen_parameter_arrays = frozen.Length,
            checkpoints = Checkpoints,
            train = Train.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            exam = Exam.Select(x => new { prompt = x.Prompt, answer = x.Answer }),
            readouts = points,
            training_losses = losses,
            loss_first = losses[0],
            loss_last = losses[^1],
            loss_min = losses.Min(),
            verdict = new
            {
                train_exact_start = start.TrainExactOf2,
                train_exact_end = end.TrainExactOf2,
                train_nll_start = start.TrainMeanNll,
                train_nll_end = end.TrainMeanNll,
                train_gold_rank_start = start.TrainMeanGoldRank,
                train_gold_rank_end = end.TrainMeanGoldRank,
                exam_exact_end = end.ExamExactOf2,
                exam_nll_start = start.ExamMeanNll,
                exam_nll_end = end.ExamMeanNll,
                learner_fits_own_training_examples = end.TrainExactOf2 == 2,
                any_positive_movement = end.TrainMeanNll < start.TrainMeanNll
            },
            limitations = new[]
            {
                "Диагностическая проба, не A/B опыт и не заявление об успехе продукта",
                "Один запуск; время и CPU здесь не измеряются и не сравниваются",
                "Экзаменационные строки те же, что в опыте №02; обобщение отдельно от посадки на учебные примеры"
            }
        };

        using var stream = new FileStream(args[0], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, readout, new JsonSerializerOptions { WriteIndented = true });
        return 0;
    }

    private static int[] Bytes(string text) => Encoding.UTF8.GetBytes(text).Select(x => (int)x).ToArray();

    private static Answer[] Observe(LlmModel model, (string Prompt, string Answer)[] rows)
    {
        return rows.Select(row =>
        {
            var ids = Bytes(row.Prompt);
            var tensor = new Tensor(ids.Select(i => (float)i).ToArray(), new TensorShape(1, ids.Length));
            var logits = model.Forward(tensor, training: false);
            var offset = (ids.Length - 1) * model.Config.VocabSize;

            var max = double.NegativeInfinity;
            var best = 0;
            for (int i = 0; i < model.Config.VocabSize; i++)
                if (logits.Data[offset + i] > max) { max = logits.Data[offset + i]; best = i; }

            double sum = 0;
            for (int i = 0; i < model.Config.VocabSize; i++) sum += Math.Exp(logits.Data[offset + i] - max);

            int target = Bytes(row.Answer)[0];
            double nll = max + Math.Log(sum) - logits.Data[offset + target];

            // The place of the right answer: how many options received a score strictly above it.
            var goldScore = logits.Data[offset + target];
            var above = 0;
            for (int i = 0; i < model.Config.VocabSize; i++)
                if (logits.Data[offset + i] > goldScore) above++;

            return new Answer(row.Prompt, target, best, best == target, nll, above + 1);
        }).ToArray();
    }
}
