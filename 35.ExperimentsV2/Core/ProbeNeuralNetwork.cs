// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

// ProbeNeuralNetwork — a minimal neural network for measuring learning speed.
// Architecture: Embedding(vocabSize, 64) → Linear(64, 64) → ReLU → Linear(64, vocabSize)
// Loss: CrossEntropy on the next token.
// All operations are implemented by hand (no external libraries).
//
// The contract of the backward pass (a change of behaviour of 30.10.2026, work C04
// of the addressed correction plan number 105 in the folder docs/plans/
// replanning-possible-diffs/fixes-based-on-experiments). The forward pass and ALL
// the derivatives are computed relative to one state of the weights, the one that was there
// before the step. The order is strict: the derivative by the output, then the derivative by
// the hidden state, then the derivative before the clipping of negatives, then
// the derivative by the embedding, and only after this are the updates applied to
// the second layer, the first layer and the embedding.
//
// What was there before the change and why it matters. The update of the second layer was applied
// inside the same loop that accumulated the derivative by the hidden state, and
// the update of the first layer inside the loop that accumulated the derivative by
// the embedding. An extraneous term from an already applied update was mixed into both
// derivatives, so the training step did not go where the loss function
// points. The numbers of this divergence on a pinned network of three
// tokens and two hidden neurons: the embeddings 0.0203, the weights of the first layer
// 0.0113, the biases of the first layer 0.0283 with a right second layer at 1.6e-7. After
// the change all the families go down to the order of the numeric precision.
//
// The consequence for the former measurements. Any result taken with this network before
// 30.10.2026 (experiments E11, E28, E29, E31, E44, E45, E48 and their copies in
// experiments-v2) was obtained on a wrong backward pass and cannot be compared
// directly with the results after the change. A repeated scientific run is a separate
// work and is not a part of this repair.
//
// The permanent test of the contract: Tests/ExperimentFixes/
// ProbeNeuralNetworkGradientTests.cs, the finite differences by each parameter
// against the applied update divided by the learning rate.
//
// The optimizer and the learning rate were deliberately not changed by this change.
public sealed class ProbeNeuralNetwork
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

    public ProbeNeuralNetwork(int vocabSize, int hiddenSize = 64, float lr = 0.01f, int seed = 42)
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

    // A single training step on the pair (currentToken → nextToken). Returns loss.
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

        // All the derivatives below are computed relative to ONE state of the weights,
        // the one that was there before the step. Therefore not a single update is applied
        // until the last derivative is computed: otherwise an extraneous term
        // from an already made update is mixed into it, and the step does not go
        // where the loss function points.

        // The derivative of the loss by the hidden state: an accumulator for each neuron.
        var dH = new float[_hiddenSize];
        // Each output token of the vocabulary makes a contribution.
        for (int i = 0; i < _vocabSize; i++)
            // Inside is each coordinate of the hidden state.
            for (int j = 0; j < _hiddenSize; j++)
                // The weight of the second layer is taken BEFORE the step: its update is applied below.
                dH[j] += _w2[i, j] * dLogits[i];

        // The derivative before the clipping of negative values: an accumulator for each neuron.
        var dHPre = new float[_hiddenSize];
        // The clipping lets the derivative through only where the input of the layer was positive.
        for (int i = 0; i < _hiddenSize; i++)
            // The positivity is taken from the same "before the step" state as above.
            dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

        // The derivative of the loss by the embedding of the input token: an accumulator per coordinate.
        var dEmb = new float[_hiddenSize];
        // Each neuron of the hidden layer makes a contribution.
        for (int i = 0; i < _hiddenSize; i++)
            // Inside is each coordinate of the embedding.
            for (int j = 0; j < _hiddenSize; j++)
                // The weight of the first layer is taken BEFORE the step: its update is also applied below.
                dEmb[j] += _w1[i, j] * dHPre[i];

        // All the derivatives are computed on one "before the step" state, now the updates.
        // The second layer: the biases and the weights.
        for (int i = 0; i < _vocabSize; i++)
        {
            // The bias of an output token moves by its own derivative.
            _b2[i] -= _lr * dLogits[i];
            // The weights of this token move by the derivative multiplied by the hidden state.
            for (int j = 0; j < _hiddenSize; j++)
                // The hidden state h is taken in the forward pass, that is, also "before the step".
                _w2[i, j] -= _lr * dLogits[i] * h[j];
        }

        // The first layer: the biases and the weights.
        for (int i = 0; i < _hiddenSize; i++)
        {
            // The bias of a neuron moves by its own derivative.
            _b1[i] -= _lr * dHPre[i];
            // The weights of a neuron move by the derivative multiplied by the embedding.
            for (int j = 0; j < _hiddenSize; j++)
                // The array emb is a copy of the embedding taken in the forward pass "before the step".
                _w1[i, j] -= _lr * dHPre[i] * emb[j];
        }

        // The embedding of the input token is updated last.
        for (int j = 0; j < _hiddenSize; j++)
            // Only the row of the input token moves: the others did not take part in this step.
            _embed[currentToken, j] -= _lr * dEmb[j];

        return loss;
    }

    // Evaluate accuracy on the validation set (without updating weights).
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

    private int Predict(int token)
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

    private float[,] InitMatrix(int rows, int cols, float scale)
    {
        var m = new float[rows, cols];
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                m[i, j] = (float)(_rng.NextDouble() * 2 - 1) * scale;
        return m;
    }
}
