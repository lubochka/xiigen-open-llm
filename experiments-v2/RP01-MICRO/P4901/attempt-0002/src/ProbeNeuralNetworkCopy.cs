// AN EXPERIMENTAL COPY OF THE PRODUCT LOGIC. The product files are not changed.
//
// ===================== THE SECOND ATTEMPT, 9 November 2026 =========================
// This file is a copy of the file of the first attempt
// experiments-v2/RP01-MICRO/P4901/src/ProbeNeuralNetworkCopy.cs
// (SHA256 of the first attempt: 6ff6f7f1cebcd158744201e7f61562007c34461449d0fc54d09a37afc0f4eebf).
// The file of the first attempt is not changed by a byte; only this copy is edited.
//
// THE ONLY MEANINGFUL DIFFERENCE FROM IT: the order of the backward pass became
// switchable so that "before" and "after" are computed by one program on the same data:
//   * the mode "former" (inplace) is exactly the arithmetic published by the first
//     attempt: the weight of a layer is updated, and the derivative of the lower layer reads the already
//     UPDATED weight;
//   * the mode "right" (prestep): all derivatives are computed from the state BEFORE
//     the step, and only then the updates are applied. This is the order of the already corrected
//     native class 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
//     (the live SHA256 on 9 November 2026:
//      0c00ea617bcfa6a66981d547cad8c8bf62ebe836b29698a4115283bb599b0e02),
//     lines 106–167; a verbatim comparison with it was made before the edit.
// There are two places of the defect and not one: the second layer (the derivative over the hidden state)
// and the first layer (the derivative over the embedding of the input token).
// =============================================================================
//
// The source (the whole class is copied line by line):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
//   SHA256 at the moment of the copying by the first attempt:
//   5370ca84ff70463479e05e56ad84394697115f4a843fc7f9a0ec67ea8f263521
//
// The second source (the idea of the warm start and the shape of the network 22->32->22 are taken from it,
// the code is not copied from there):
//   C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs
//   SHA256 at the moment of copying:
//   7ac204a73c69fd44b7274d20d9f98705a98b5b374819fb4f2261e5331ce8e3c6
//
// The date of copying: 30 October 2026.
//
// THE MAIN THING ABOUT THIS EXPERIMENT. The factor under study of experiment P49.1 is THE INITIAL
// STATE OF THE WEIGHTS and not the code. Both arms execute one and the same byte-for-byte
// training algorithm below: the order of the backward pass is chosen once for the whole
// run, so inside one run it is the same in A and B and cannot explain
// the difference between the arms.
//
// WHAT CHANGED IN COMPARISON WITH THE ASSERTION OF THE FIRST ATTEMPT. The first attempt
// wrote here that "the order is the same in A and B, so it does not explain the difference", and
// drew from this the conclusion that it can be computed in any way. The first half is right,
// the second is not: on a wrong derivative the step does not go where the loss function
// points, so BOTH arms learn the wrong thing, and the verdict "the hypothesis is confirmed"
// was received on a wrong derivative. Therefore the order here is switchable, and
// the second attempt measures one and the same experiment in both orders.
//
// WHAT EXACTLY DIFFERS FROM THE SOURCE, the full list, five items, and all five
// are pure additions or a change of visibility, none changes
// the computations of the training:
//
//   (1) Predict became public from private. The body did not change
//       by a character. It is needed to record every actual answer of the panel.
//
//   (2) Readout(currentToken, goldToken) is added, only a forward pass.
//       It returns the answer of the network, the same cross entropy that
//       TrainStep computes and two probabilities. It writes NOTHING into the weights. The answer of the network
//       (argmax over the logits) is computed independently of goldToken: the right
//       answer is not substituted into the answer of the model, it is needed only for the loss.
//
//   (3) SnapshotWeights() is added, a read-only copy of all weights for
//       the fingerprint of the state and the state file. A pure addition.
//
//   (4) LoadWeights() is added, the reverse of SnapshotWeights, a writing of numbers into the same
//       arrays in the same order. Not a single update, not a single call of
//       the training. It is needed so that arm B starts exactly from the warm state.
//
//   (5) The counters UpdateCount and ReadoutCount are added, a proof that
//       the budget of updates and the budget of presentations of the panel are kept exactly.
//
// THE COMPLETENESS OF CONTINUING THE TRAINING FROM A SAVED STATE. This is an assertion by
// reading the code and not a measurement. The class has exactly five changeable state fields
// (_embed, _w1, _b1, _w2, _b2); SnapshotWeights and LoadWeights cover all
// five. The other fields are immutable: _vocabSize, _hiddenSize, _lr and _rng.
// The random number generator _rng is read ONLY in the constructor at the initial
// arrangement of the weights; TrainStep does not call it. There are no optimizer moments,
// no learning-rate schedule, no dropout and no shuffling of examples in this
// training mechanism, the order of the examples is set rigidly. Therefore for THIS
// concrete mechanism the weights alone are enough for an exact continuation
// of the training. For mechanisms with an optimizer such a conclusion is wrong.
//
// The method Evaluate of the source is kept verbatim although the experiment does not call it: the panel
// is measured row by row by name and not by averaging over a chain of tokens.

namespace P4901Experiment;

public sealed class ProbeNeuralNetworkCopy
{
    private readonly int _vocabSize;
    private readonly int _hiddenSize;
    private readonly float _lr;
    private readonly Random _rng;

    // ADDED by the second attempt: the order of the backward pass of this instance.
    // true: all derivatives are computed from the state before the step (the right order);
    // false: the former order of the first attempt, where the derivative reads an already
    // updated weight. The field is read-only: inside one training the order
    // does not change, so arms A and B are always compared with one order.
    private readonly bool _preStepDerivatives;

    private float[,] _embed;
    private float[,] _w1;
    private float[]  _b1;
    private float[,] _w2;
    private float[]  _b2;

    // The counter of the actually performed updates of the weights: a proof of the budget.
    public long UpdateCount { get; private set; }

    // The counter of presentations of the panel: a proof of exactly 64 prediction calls.
    public long ReadoutCount { get; private set; }

    // ADDED by the second attempt: the order of the backward pass of this instance
    // outside only for the record in the report, so that the mode cannot be confused.
    public bool PreStepDerivatives => _preStepDerivatives;

    // ADDED by the second attempt: the learning rate outside only for reading;
    // the independent oracle needs it to restore the derivative from the step
    // made, and it has no own access to the private field.
    public float LearningRateValue => _lr;

    // The last parameter is ADDED by the second attempt and has the default value
    // false, that is, without an explicit indication the network behaves exactly as in the first
    // attempt, and not a single former call of the constructor changes its meaning.
    public ProbeNeuralNetworkCopy(int vocabSize, int hiddenSize = 64, float lr = 0.01f, int seed = 42,
                                  bool preStepDerivatives = false)
    {
        _vocabSize  = vocabSize;
        _hiddenSize = hiddenSize;
        _lr         = lr;
        _rng        = new Random(seed);
        // The order of the backward pass is remembered before the weights are arranged: the initial
        // arrangement does not depend on it, so S0 is the same in both modes.
        _preStepDerivatives = preStepDerivatives;

        _embed = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (vocabSize + hiddenSize)));
        _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
        _b1    = new float[hiddenSize];
        _w2    = InitMatrix(vocabSize,  hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + vocabSize)));
        _b2    = new float[vocabSize];
    }

    // One training step on the pair (currentToken → nextToken). It returns the loss.
    // VERBATIM FROM THE SOURCE. Only the line UpdateCount++ is added at the very end,
    // after all writes into the weights; it does not affect the arithmetic.
    public float TrainStep(int currentToken, int nextToken)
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

        // The accumulators of the derivatives are declared before the branching, because both orders
        // fill one and the same three arrays; only the moment when exactly
        // the updates of the weights are applied differs.
        var dH    = new float[_hiddenSize];
        var dHPre = new float[_hiddenSize];
        var dEmb  = new float[_hiddenSize];

        if (!_preStepDerivatives)
        {
            // ── THE FORMER ORDER (the mode inplace). Verbatim as in the first attempt:
            //    a weight is updated, and the very next line reads the already new weight.
            //    It is kept without changes so that "before" is measured by exactly the code
            //    by which the published result was received.
            for (int i = 0; i < _vocabSize; i++)
            {
                _b2[i] -= _lr * dLogits[i];
                for (int j = 0; j < _hiddenSize; j++)
                {
                    _w2[i, j] -= _lr * dLogits[i] * h[j];
                    dH[j]     += _w2[i, j] * dLogits[i];
                }
            }

            for (int i = 0; i < _hiddenSize; i++)
                dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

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
        }
        else
        {
            // ── THE RIGHT ORDER (the mode prestep). It repeats the already corrected
            //    native class 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs,
            //    lines 106–167: first ALL derivatives from the state before the step,
            //    and only then ALL updates. Otherwise a foreign term of the update
            //    already made is mixed into the derivative.

            // The derivative of the loss over the hidden state: every output token
            // of the vocabulary gives a contribution, the weight of the second layer is taken BEFORE the step.
            for (int i = 0; i < _vocabSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    dH[j] += _w2[i, j] * dLogits[i];

            // The derivative before the cut of negative values: the cut lets
            // the derivative through only where the input of the layer was positive before the step.
            for (int i = 0; i < _hiddenSize; i++)
                dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

            // The derivative of the loss over the embedding of the input token: the weight of the first layer
            // is taken BEFORE the step too, its update is applied below.
            for (int i = 0; i < _hiddenSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    dEmb[j] += _w1[i, j] * dHPre[i];

            // All derivatives are computed on one state; now the updates.
            // The second layer: the biases and the weights; h was taken in the forward pass, so "before the step".
            for (int i = 0; i < _vocabSize; i++)
            {
                _b2[i] -= _lr * dLogits[i];
                for (int j = 0; j < _hiddenSize; j++)
                    _w2[i, j] -= _lr * dLogits[i] * h[j];
            }

            // The first layer: the biases and the weights; emb is a copy of the embedding "before the step".
            for (int i = 0; i < _hiddenSize; i++)
            {
                _b1[i] -= _lr * dHPre[i];
                for (int j = 0; j < _hiddenSize; j++)
                    _w1[i, j] -= _lr * dHPre[i] * emb[j];
            }

            // The embedding of the input token is updated last: only the row of the
            // input token moves, the others did not take part in this step.
            for (int j = 0; j < _hiddenSize; j++)
                _embed[currentToken, j] -= _lr * dEmb[j];
        }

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

    // ADDED: only a forward pass, it writes nothing into the weights. It repeats
    // the forward part of TrainStep verbatim so that the loss before and after is computed by the same
    // formula. The right answer goldToken does NOT take part in choosing the answer of the network:
    // the answer is argmax over the logits, the gold is needed only for the loss and the probability.
    public (int Answer, float Loss, float GoldProbability, float AnswerProbability, bool LogitsFinite) Readout(int currentToken, int goldToken)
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

        // The mark of the soundness of the numbers: if the logits are non-numeric, the answer of the network below
        // will turn out to be the spare zero, and this must be visible in the raw protocol and not
        // be taken for a meaningful answer.
        bool logitsFinite = true;
        for (int i = 0; i < _vocabSize; i++)
            if (!float.IsFinite(logits[i])) { logitsFinite = false; break; }

        float maxLogit  = logits.Max();
        var expLogits   = logits.Select(x => MathF.Exp(x - maxLogit)).ToArray();
        float sumExp    = expLogits.Sum();
        var probs       = expLogits.Select(x => x / sumExp).ToArray();
        float loss      = -MathF.Log(MathF.Max(probs[goldToken], 1e-7f));

        // The same choice of the answer as in Predict: the largest logit, the spare one is 0.
        int best = 0; float bestVal = float.MinValue;
        for (int i = 0; i < _vocabSize; i++)
            if (logits[i] > bestVal) { bestVal = logits[i]; best = i; }

        ReadoutCount++;
        return (best, loss, probs[goldToken], probs[best], logitsFinite);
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
    // SnapshotWeights gives them. Only the writing of numbers into the arrays; not a single
    // update, not a single call of the training.
    public void LoadWeights(float[] flat)
    {
        var expected = WeightCount();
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

    // The total number of the trained numbers of the model.
    public int WeightCount()
        => _vocabSize * _hiddenSize
         + _hiddenSize * _hiddenSize
         + _hiddenSize
         + _vocabSize * _hiddenSize
         + _vocabSize;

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
