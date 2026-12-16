// AN EXPERIMENTAL COPY OF THE PRODUCT LOGIC. The product files are not changed.
//
// Source 1 (the whole class is copied line by line):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
//   SHA256 at the moment of copying:
//   5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521
//
// Source 2 (the idea of the weighting and the shape of the network 22->32->22 are taken from it):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs
//   SHA256 at the moment of copying:
//   34022a17c8519ed455673aaeee92268d1d7031f3bfde7d6833283f038fb84365
//
// The date of copying: 30 October 2026.
//
// WHAT EXACTLY DIFFERS FROM SOURCE 1, the full list, five items:
//
//   (1) The overload TrainStep(currentToken, nextToken, gradientWeight) is added.
//       The multiplier is applied EXACTLY ONCE, right after the error vector
//       dLogits is built and before any writing of it into the weights. Then the
//       verbatim code of the source goes. The former two-argument TrainStep is kept and
//       calls the overload with the multiplier 1, so arm A executes exactly
//       the arithmetic of the source.
//       This is the only factor of the experiment under study.
//
//   (2) An important difference from source 2. There the weight 10 is implemented by repeating the row
//       ten times (E44DatasetWeighterV2.cs, lines 66-68:
//       `for (int w = 0; w < SecurityWeight; w++) enh.TrainStep(...)`), because of
//       which the arms have a DIFFERENT number of updates and are not comparable. Here the row
//       is not repeated: the number of updates of both arms is the same (2400), only
//       the size of the gradient changes. This is a direct requirement of card P48.
//
//   (3) Predict became public from private. The body did not change
//       by a character. It is needed to record every actual answer of the panel.
//
//   (4) LossOf(currentToken, nextToken) is added, only a forward pass,
//       it returns the same cross entropy that TrainStep computes but writes NOTHING
//       into the weights. It is needed to measure the loss before and after training without
//       a side training. A pure addition, the original methods are not affected.
//
//   (5) SnapshotWeights() is added, a read-only copy of all weights for
//       the fingerprint of the state and the state file. A pure addition.
//
// The method Evaluate of the source is kept verbatim although the experiment does not call it: the panel
// is measured row by row by name and not by averaging over a chain of tokens.

namespace P4801Experiment;

public sealed class WeightedProbeNetworkCopy
{
    private readonly int _vocabSize;
    private readonly int _hiddenSize;
    private readonly float _lr;
    private readonly Random _rng;

    private float[,] _embed;
    private float[,] _w1;
    private float[]  _b1;
    private float[,] _w2;
    private float[]  _b2;

    // The counter of the actually performed updates: a proof that the arms are equal.
    public long UpdateCount { get; private set; }

    public WeightedProbeNetworkCopy(int vocabSize, int hiddenSize = 64, float lr = 0.01f, int seed = 42)
    {
        _vocabSize  = vocabSize;
        _hiddenSize = hiddenSize;
        _lr         = lr;
        _rng        = new Random(seed);

        _embed = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (vocabSize + hiddenSize)));
        _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
        _b1    = new float[hiddenSize];
        _w2    = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + vocabSize)));
        _b2    = new float[vocabSize];
    }

    // The verbatim two-argument form of the source: the weight 1, the arithmetic is not changed.
    public float TrainStep(int currentToken, int nextToken)
        => TrainStep(currentToken, nextToken, 1f);

    // One training step on the pair (currentToken → nextToken). It returns the loss.
    // A DIFFERENCE FROM THE SOURCE: gradientWeight is added, it multiplies the error vector
    // exactly once. The row is not repeated, the number of updates does not grow.
    public float TrainStep(int currentToken, int nextToken, float gradientWeight)
    {
        // Forward
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++)
            emb[j] = _embed[currentToken, j];

        var hPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w1[i, j] * emb[j];
            hPre[i] = sum;
        }

        var h = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
            h[i] = hPre[i] > 0 ? hPre[i] : 0f;

        var logits = new float[_vocabSize];
        for (int i = 0; i < _vocabSize; i++)
        {
            float sum = _b2[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w2[i, j] * h[j];
            logits[i] = sum;
        }

        float maxLogit  = logits.Max();
        var expLogits   = logits.Select(x => MathF.Exp(x - maxLogit)).ToArray();
        float sumExp    = expLogits.Sum();
        var probs       = expLogits.Select(x => x / sumExp).ToArray();
        float loss      = -MathF.Log(MathF.Max(probs[nextToken], 1e-7f));

        // Backward
        var dLogits = probs.ToArray();
        dLogits[nextToken] -= 1f;

        // THE ONLY INSERTION OF THE EXPERIMENT. The multiplier is applied once to the whole
        // error vector; the verbatim code of the source goes below, so the multiplier
        // gets into every update rule exactly once.
        if (gradientWeight != 1f)
        {
            for (int i = 0; i < _vocabSize; i++)
                dLogits[i] *= gradientWeight;
        }

        var dH = new float[_hiddenSize];
        for (int i = 0; i < _vocabSize; i++)
        {
            _b2[i] -= _lr * dLogits[i];
            for (int j = 0; j < _hiddenSize; j++)
            {
                _w2[i, j] -= _lr * dLogits[i] * h[j];
                dH[j]     += _w2[i, j] * dLogits[i];
            }
        }

        var dHPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
            dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

        var dEmb = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            _b1[i] -= _lr * dHPre[i];
            for (int j = 0; j < _hiddenSize; j++)
            {
                _w1[i, j] -= _lr * dHPre[i] * emb[j];
                dEmb[j]   += _w1[i, j] * dHPre[i];
            }
        }

        for (int j = 0; j < _hiddenSize; j++)
            _embed[currentToken, j] -= _lr * dEmb[j];

        UpdateCount++;
        return loss;
    }

    // Evaluate the accuracy on the validation set (without updating the weights).
    // Verbatim from the source; the experiment does not call it, the panel is counted by name.
    public double Evaluate(IReadOnlyList<int> tokens)
    {
        int correct = 0;
        for (int i = 0; i < tokens.Count - 1; i++)
        {
            int predicted = Predict(tokens[i]);
            if (predicted == tokens[i + 1]) correct++;
        }
        return tokens.Count > 1 ? correct / (double)(tokens.Count - 1) : 0;
    }

    // A DIFFERENCE FROM THE SOURCE: it was private, it became public. The body did not change.
    public int Predict(int token)
    {
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++) emb[j] = _embed[token, j];

        var h = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++) sum += _w1[i, j] * emb[j];
            h[i] = sum > 0 ? sum : 0f;
        }

        int best = 0; float bestVal = float.MinValue;
        for (int i = 0; i < _vocabSize; i++)
        {
            float sum = _b2[i];
            for (int j = 0; j < _hiddenSize; j++) sum += _w2[i, j] * h[j];
            if (sum > bestVal) { bestVal = sum; best = i; }
        }
        return best;
    }

    // ADDED: only a forward pass, it writes nothing. It repeats the forward
    // part of TrainStep verbatim so that the loss before and after is computed by the same formula.
    public (int Answer, float Loss, float GoldProbability, float AnswerProbability) Readout(int currentToken, int goldToken)
    {
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++)
            emb[j] = _embed[currentToken, j];

        var hPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w1[i, j] * emb[j];
            hPre[i] = sum;
        }

        var h = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
            h[i] = hPre[i] > 0 ? hPre[i] : 0f;

        var logits = new float[_vocabSize];
        for (int i = 0; i < _vocabSize; i++)
        {
            float sum = _b2[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w2[i, j] * h[j];
            logits[i] = sum;
        }

        float maxLogit = logits.Max();
        var expLogits  = logits.Select(x => MathF.Exp(x - maxLogit)).ToArray();
        float sumExp   = expLogits.Sum();
        var probs      = expLogits.Select(x => x / sumExp).ToArray();
        float loss     = -MathF.Log(MathF.Max(probs[goldToken], 1e-7f));

        int best = 0; float bestVal = float.MinValue;
        for (int i = 0; i < _vocabSize; i++)
        {
            if (logits[i] > bestVal) { bestVal = logits[i]; best = i; }
        }

        return (best, loss, probs[goldToken], probs[best]);
    }

    // ADDED: a copy of all weights into one array in an unchanged order
    // (_embed, _w1, _b1, _w2, _b2). It is needed for the fingerprint and the state file.
    public float[] SnapshotWeights()
    {
        var total = _vocabSize * _hiddenSize      // _embed
                  + _hiddenSize * _hiddenSize     // _w1
                  + _hiddenSize                   // _b1
                  + _vocabSize * _hiddenSize      // _w2
                  + _vocabSize;                   // _b2
        var flat = new float[total];
        int k = 0;
        for (int i = 0; i < _vocabSize; i++)
            for (int j = 0; j < _hiddenSize; j++) flat[k++] = _embed[i, j];
        for (int i = 0; i < _hiddenSize; i++)
            for (int j = 0; j < _hiddenSize; j++) flat[k++] = _w1[i, j];
        for (int i = 0; i < _hiddenSize; i++) flat[k++] = _b1[i];
        for (int i = 0; i < _vocabSize; i++)
            for (int j = 0; j < _hiddenSize; j++) flat[k++] = _w2[i, j];
        for (int i = 0; i < _vocabSize; i++) flat[k++] = _b2[i];
        return flat;
    }

    // ADDED: the restoration of the weights from a snapshot in the same order in which
    // SnapshotWeights gives them. Only the writing of numbers into the arrays; not a single update,
    // not a single call of the training. It is needed to finish the measurements on the already
    // saved states and not to repeat a paid training.
    public void LoadWeights(float[] flat)
    {
        var expected = _vocabSize * _hiddenSize
                     + _hiddenSize * _hiddenSize
                     + _hiddenSize
                     + _vocabSize * _hiddenSize
                     + _vocabSize;
        if (flat.Length != expected)
            throw new ArgumentException($"ожидалось {expected} весов, получено {flat.Length}");

        int k = 0;
        for (int i = 0; i < _vocabSize; i++)
            for (int j = 0; j < _hiddenSize; j++) _embed[i, j] = flat[k++];
        for (int i = 0; i < _hiddenSize; i++)
            for (int j = 0; j < _hiddenSize; j++) _w1[i, j] = flat[k++];
        for (int i = 0; i < _hiddenSize; i++) _b1[i] = flat[k++];
        for (int i = 0; i < _vocabSize; i++)
            for (int j = 0; j < _hiddenSize; j++) _w2[i, j] = flat[k++];
        for (int i = 0; i < _vocabSize; i++) _b2[i] = flat[k++];
    }

    // The boundaries of the blocks of weights in the snapshot: needed for the block-by-block diagnostics of the state.
    public (string Name, int Start, int Length)[] WeightBlocks() => new[]
    {
        ("embed", 0, _vocabSize * _hiddenSize),
        ("w1", _vocabSize * _hiddenSize, _hiddenSize * _hiddenSize),
        ("b1", _vocabSize * _hiddenSize + _hiddenSize * _hiddenSize, _hiddenSize),
        ("w2", _vocabSize * _hiddenSize + _hiddenSize * _hiddenSize + _hiddenSize, _vocabSize * _hiddenSize),
        ("b2", _vocabSize * _hiddenSize + _hiddenSize * _hiddenSize + _hiddenSize + _vocabSize * _hiddenSize, _vocabSize),
    };

    private float[,] InitMatrix(int rows, int cols, float scale)
    {
        var m = new float[rows, cols];
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                m[i, j] = (float)(_rng.NextDouble() * 2 - 1) * scale;
        return m;
    }
}
