// The composition of the native public calls of experiment N63-AR-CAP.
// There is no trainer, no backward pass and no optimizer of its own here:
// a real LoRA is trained through TrainingLoop.Trainer.TrainSupervisedNextTokenStep,
// the weights are saved and restored through LlmModel.SaveCheckpoint/LoadCheckpoint,
// the optimizer moments through AdamW.ExportPortableState/TryImportPortableState.
// AutonomousTrainer is NOT called here, so its threshold MinExamples=5 is not bypassed.
using System.Security.Cryptography;
using System.Text;
using LoRA;
using N63R.Contracts;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

internal sealed class NativeLearner
{
    // The limit of the full sequence: the model accepts ContextLen+1 tokens,
    // that is, 257 at ContextLen=256. Long rows are not truncated but give an error.
    private readonly ModelConfig _modelConfig;
    private readonly LoraConfig _loraConfig;
    private readonly TrainingConfig _trainingConfig;
    private readonly ulong _loraSeed;
    private readonly string _loraStreamDomain;
    private readonly float _beta1;
    private readonly float _beta2;
    private readonly float _eps;
    private readonly float _optimizerWeightDecay;

    public NativeLearner(
        ModelConfig modelConfig,
        LoraConfig loraConfig,
        TrainingConfig trainingConfig,
        ulong loraSeed,
        string loraStreamDomain,
        float beta1,
        float beta2,
        float eps,
        float optimizerWeightDecay)
    {
        _modelConfig = modelConfig;
        _loraConfig = loraConfig;
        _trainingConfig = trainingConfig;
        _loraSeed = loraSeed;
        _loraStreamDomain = loraStreamDomain;
        _beta1 = beta1;
        _beta2 = beta2;
        _eps = eps;
        _optimizerWeightDecay = optimizerWeightDecay;

        // One common byte-level tokenizer: an empty corpus and 256 vocabulary words
        // give exactly 256 single-byte tokens and not one merge.
        Tokenizer = new BpeTokenizer();
        Tokenizer.Train(string.Empty, 256);
    }

    public BpeTokenizer Tokenizer { get; }

    public int MaxFullTokenLength => _modelConfig.ContextLen + 1;

    // The text for the trained model: the query, a line break, the answer.
    public static string FullText(TrainingExample example) =>
        example.Prompt + "\n" + example.Response;

    public IReadOnlyList<int> EncodeFull(TrainingExample example)
    {
        var ids = Tokenizer.Encode(FullText(example));
        if (ids.Count < 2 || ids.Count > MaxFullTokenLength)
        {
            throw new InvalidOperationException(
                $"Example '{example.SourceId}' encodes to {ids.Count} tokens, outside 2..{MaxFullTokenLength}; truncation is forbidden.");
        }

        return ids;
    }

    // The start of the answer in the space of targets: the target with number t is the token t+1,
    // so the first token of the answer appears at t = Encode(prompt+LF).Count-1.
    public int ResponseStartTargetIndex(TrainingExample example) =>
        Tokenizer.Encode(example.Prompt + "\n").Count - 1;

    // ── Creating and restoring the states ─────────────────────────────────────

    // One common base: it is created once and saved as a checkpoint, so
    // the initial state of the base and the adapters is the same in all the arms regardless of the RNG.
    public LlmModel CreateBaseWithAdapters(ulong baseSeed)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(baseSeed))
            model = new LlmModel(_modelConfig);
        LoraApplicator.ApplySeeded(model, _loraConfig, _loraSeed, _loraStreamDomain);
        return model;
    }

    // A new model object: fresh adapter cells are installed BEFORE the load, because
    // the saved checkpoint contains both the base and the adapters.
    public LlmModel RestoreFrom(string checkpointPath, ulong freshObjectSeed)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(freshObjectSeed))
            model = new LlmModel(_modelConfig);
        LoraApplicator.ApplySeeded(model, _loraConfig, _loraSeed, _loraStreamDomain);
        model.LoadCheckpoint(checkpointPath);
        return model;
    }

    public Trainer CreateTrainer() => new(_trainingConfig);

    public AdamW CreateOptimizer() =>
        new(_beta1, _beta2, _optimizerWeightDecay, _eps);

    public static AdamWParameterBinding[] Bindings(LlmModel model) =>
        model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();

    // The loss returned by the trainer is measured BEFORE its own update.
    public static float TrainOneStep(
        Trainer trainer, LlmModel model, AdamW optimizer, IReadOnlyList<int> tokenIds) =>
        trainer.TrainSupervisedNextTokenStep(model, optimizer, tokenIds, weight: 1f);

    // ── Reading the state ─────────────────────────────────────────────────────

    public static string StateHash(LlmModel model)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            foreach (var entry in model.GetCheckpointParameterEntries()
                .OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                writer.Write(entry.Key);
                writer.Write(entry.Parameter.Value.Data.Length);
                foreach (var value in entry.Parameter.Value.Data)
                    writer.Write(BitConverter.SingleToInt32Bits(value));
            }
        }

        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // ── Reading the quality: one forward pass of the policy without training ──

    public ScoreResult Score(LlmModel model, TrainingExample example)
    {
        var ids = EncodeFull(example);
        var responseStart = ResponseStartTargetIndex(example);
        var targets = ids.Count - 1;
        var vocab = model.Config.VocabSize;

        var inputs = new float[targets];
        for (var index = 0; index < targets; index++)
            inputs[index] = ids[index];
        var logits = model.Forward(new Tensor(inputs, new TensorShape(1, targets)), training: false).Data;

        double allNllSum = 0, responseNllSum = 0;
        long allRankSum = 0, responseRankSum = 0;
        int allCorrect = 0, responseCorrect = 0, responseCount = 0;
        var tokens = new List<TokenReadout>();

        for (var t = 0; t < targets; t++)
        {
            var offset = t * vocab;
            var gold = ids[t + 1];
            var best = 0;
            for (var j = 1; j < vocab; j++)
                if (logits[offset + j] > logits[offset + best])
                    best = j;

            double maximum = logits[offset + best], expSum = 0;
            for (var j = 0; j < vocab; j++)
                expSum += Math.Exp(logits[offset + j] - maximum);
            var nll = maximum + Math.Log(expSum) - logits[offset + gold];
            if (!double.IsFinite(nll))
                throw new InvalidOperationException("Nonfinite score; evidence preserved, no retry.");

            var goldLogit = logits[offset + gold];
            var above = 0;
            for (var j = 0; j < vocab; j++)
                if (logits[offset + j] > goldLogit)
                    above++;
            var rank = above + 1;

            allNllSum += nll;
            allRankSum += rank;
            if (best == gold) allCorrect++;

            if (t >= responseStart)
            {
                responseNllSum += nll;
                responseRankSum += rank;
                responseCount++;
                if (best == gold) responseCorrect++;
                tokens.Add(new TokenReadout(t, gold, best, nll, rank, best == gold));
            }
        }

        if (responseCount == 0)
            throw new InvalidOperationException("Example has no response tokens to score.");

        return new ScoreResult(
            ids.Count,
            targets,
            responseStart,
            responseCount,
            allNllSum / targets,
            responseNllSum,
            responseNllSum / responseCount,
            (double)allRankSum / targets,
            (double)responseRankSum / responseCount,
            allCorrect,
            responseCorrect,
            responseCorrect == responseCount,
            tokens.ToArray());
    }
}

// One read token of the answer when the correct prefix is forced.
internal sealed record TokenReadout(
    int TargetIndex, int GoldToken, int PredictedToken, double Nll, int GoldRank, bool Correct);

internal sealed record ScoreResult(
    int FullTokenLength,
    int TargetCount,
    int ResponseStartTargetIndex,
    int ResponseTargetCount,
    double AllNllMean,
    double ResponseNllSum,
    double ResponseNllMean,
    double AllGoldMeanRank,
    double ResponseGoldMeanRank,
    int AllTop1Correct,
    int ResponseTop1Correct,
    bool TeacherForcedResponseExact,
    TokenReadout[] ResponseTokens);
