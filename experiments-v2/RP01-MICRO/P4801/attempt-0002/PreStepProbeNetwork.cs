// AN EXPERIMENTAL COPY OF THE PRODUCT LOGIC, THE SECOND ATTEMPT OF EXPERIMENT P48.1.
// The product files are not changed. The file of the first attempt
// ../src/WeightedProbeNetworkCopy.cs is not changed by a byte: it stays
// the published evidence of the former run and is compiled by this same
// project side by side to prove the byte-for-byte match of the "former order".
//
// Source 1 (the whole class is copied line by line):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
//   SHA256 at the moment of the copying by the first attempt:
//   5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521
// Source 2 (the idea of the weighting and the shape of the network 22->32->22):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs
//   SHA256: 34022a17c8519ed455673aaeee92268d1d7031f3bfde7d6833283f038fb84365
//
// THE ONLY DIFFERENCE OF THIS FILE FROM ../src/WeightedProbeNetworkCopy.cs is
// THE CORRECTION "ONE STATE BEFORE THE STEP" (the check P48-ONE-PRESTEP-GRADIENT
// of the card). In the backward pass two pairs of lines are swapped: first
// the dependent derivative is accumulated, and only then the update is written into the same
// weight. It was the other way round: the weight was updated first, and the derivative read the already
// updated number, that is, it mixed two different states of the network in one step.
// The switch preStepGradients leaves the former order available for
// a measurement, so "before the correction" and "after the correction" are computed by one and the same
// program on one and the same data. Nothing else in the class is changed:
// the formulas, the order of traversal, the types, the initialization, the number of updates are the same.

namespace P4801Experiment;

public sealed class PreStepProbeNetwork
{
    private readonly int _vocabSize;
    private readonly int _hiddenSize;
    private readonly float _lr;
    private readonly Random _rng;

    // true is the corrected order: all derivatives are taken from one state
    //         of the network, the one it was in BEFORE this training step.
    // false is the former order (under study) of the first attempt: the derivative reads
    //         an already updated weight. It is needed only to measure "before the correction".
    private readonly bool _preStepGradients;

    private float[,] _embed;
    private float[,] _w1;
    private float[]  _b1;
    private float[,] _w2;
    private float[]  _b2;

    // The counter of the actually performed updates: a proof that the arms are equal.
    public long UpdateCount { get; private set; }

    public bool PreStepGradients => _preStepGradients;

    public PreStepProbeNetwork(int vocabSize, int hiddenSize, float lr, int seed, bool preStepGradients)
    {
        _vocabSize        = vocabSize;
        _hiddenSize       = hiddenSize;
        _lr               = lr;
        _rng              = new Random(seed);
        _preStepGradients = preStepGradients;

        _embed = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (vocabSize + hiddenSize)));
        _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
        _b1    = new float[hiddenSize];
        _w2    = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + vocabSize)));
        _b2    = new float[vocabSize];
    }

    // The verbatim two-argument form of the source: the weight 1.
    public float TrainStep(int currentToken, int nextToken)
        => TrainStep(currentToken, nextToken, 1f);

    // A single training step on the pair (currentToken → nextToken). Returns loss.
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

        // The multiplier of the experiment under study: it is applied EXACTLY ONCE to the whole
        // error vector. The row is not repeated, the number of updates does not grow.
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
                if (_preStepGradients)
                {
                    // CORRECTED: the derivative over the hidden layer is taken from the weight
                    // BEFORE the update, and only then the weight is updated.
                    dH[j]     += _w2[i, j] * dLogits[i];
                    _w2[i, j] -= _lr * dLogits[i] * h[j];
                }
                else
                {
                    // THE FORMER ORDER of the first attempt: the weight is already updated, and
                    // the derivative reads the new number. It matches byte for byte
                    // ../src/WeightedProbeNetworkCopy.cs.
                    _w2[i, j] -= _lr * dLogits[i] * h[j];
                    dH[j]     += _w2[i, j] * dLogits[i];
                }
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
                if (_preStepGradients)
                {
                    // CORRECTED: the derivative over the input vector is taken from
                    // the weight BEFORE the update.
                    dEmb[j]   += _w1[i, j] * dHPre[i];
                    _w1[i, j] -= _lr * dHPre[i] * emb[j];
                }
                else
                {
                    _w1[i, j] -= _lr * dHPre[i] * emb[j];
                    dEmb[j]   += _w1[i, j] * dHPre[i];
                }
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

    // It was private in the source, it became public. The body did not change.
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

    // Only a forward pass, it writes nothing: the answer, the loss, the probabilities.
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

    // A copy of all weights in an unchanged order (_embed, _w1, _b1, _w2, _b2).
    public float[] SnapshotWeights()
    {
        var total = _vocabSize * _hiddenSize
                  + _hiddenSize * _hiddenSize
                  + _hiddenSize
                  + _vocabSize * _hiddenSize
                  + _vocabSize;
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

    // The restoration of the weights from a snapshot in the same order. Not a single update.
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

    // ADDED by the second attempt: the input of the hidden layer before the cut of negative
    // values. Only a reading, not a single update. The independent oracle
    // of the gradient needs it to see whether a probe disturbance carried some
    // neuron through the zero of the cut: at such a point the derivative is discontinuous and the numerical
    // check is inapplicable there in essence.
    public float[] HiddenPreActivation(int token)
    {
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++) emb[j] = _embed[token, j];

        var hPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++) sum += _w1[i, j] * emb[j];
            hPre[i] = sum;
        }
        return hPre;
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
