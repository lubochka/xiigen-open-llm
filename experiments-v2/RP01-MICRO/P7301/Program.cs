// Experiment P73-PRIMARY-01, subcase P73.1, check profile D08, the set SEQ-CODE.
//
// In human words. The original mechanism is the minimal neural network
// 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs: it predicts the next
// predicate of a C# method by the number of the current predicate. It does not know from which
// project the method came. In the set SEQ-CODE this is essential: one and the same
// current predicate NULL_CHECK in project A lawfully leads to RETURN, and in project
// B to SAVE. Without a feature of the project the network has no way to tell these two
// lawful continuations apart, and it must choose one of them for both projects.
//
// The one factor being checked: whether the feature of the project gets into the input of the trained network.
//   Arm A: the three coordinates of the project are always zero (the definition of A in the card).
//   Arm B: in these three coordinates there is one hot bit of the project.
// Everything else is the same: the shape 9 inputs / 32 hidden / 6 outputs, the seed 42,
// the learning rate 0.05, the order of the 12 training pairs, 200 passes = 2400 updates
// per arm, the expression of choosing the answer (the largest output).
//
// The input adapter. The original input "token number" cannot express a feature of the project,
// so the card directly permits one new input adapter in
// the host. The input became a vector of nine coordinates: 0..5 are one hot bit
// of the current predicate, 6/7/8 are project A, project B, an unknown project. The table
// of embeddings became a matrix 9 x 32, the embedding is computed as a weighted sum
// emb[j] = sum over k of x[k] * E[k,j]. With one hot bit in the first six
// coordinates and zeros in the last three this formula gives exactly E[current],
// the same number as the original lookup of a row by the token number. The derivative over
// the table is dE[k,j] = x[k] * dEmb[j], so the rows with a zero input coordinate
// receive an exactly zero gradient by themselves.
//
// The contract of the backward pass of the original is kept verbatim: the forward pass and ALL
// derivatives are computed relative to one state of the weights, the one that was
// before the step; the updates are applied after, in the order second layer, first layer,
// the table of embeddings last.
//
// What this experiment does NOT prove. This is not a generalization to an unseen input:
// the examination files do not intersect, but the typed inputs are identical
// to the training ones. The mechanism has no named refusal: an untrained network always answers
// something, so zero right answers before training is the level of chance and not
// a refusal. The absolute numbers of arm A are not the numbers of the product: the stream
// of random numbers of a 9 x 32 matrix is different from that of the 6 x 32 matrix in the product.
// The measurement is the difference of arm B against arm A.
//
// The product code, the product tests and the past results do not change.
// The commands of the version control system are not executed in this host.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P7301
{
    // The common contract of the two copies of the mechanism. It is needed only by the orchestration of the experiment
    // so that one and the same sequence of actions is performed over both
    // arms without rewriting the code of the run. It does not affect the arithmetic of the network.
    public interface IProbeArm
    {
        // The number of coordinates of the input of the adapter.
        int InputSize { get; }
        // The number of hidden neurons.
        int HiddenSize { get; }
        // The number of output classes, that is, the size of the vocabulary of predicates.
        int OutputSize { get; }
        // How many weight updates this arm actually performed.
        int UpdateCount { get; }
        // How many prediction calls this arm actually performed.
        int PredictCount { get; }
        // One training step on the pair "current predicate in a project -> next".
        float TrainStep(int currentToken, int projectSlot, int nextToken);
        // A prediction: the chosen class and the values of the outputs over all classes.
        (int Best, float[] Logits) PredictWithLogits(int currentToken, int projectSlot);
        // One row of the table of embeddings, to check the untrained coordinates.
        float[] EmbedRow(int row);
        // All weights in a deterministic text form for the fingerprint of the state.
        string SerializeState();
        // The table of embeddings as a whole for recording the state in the readings.
        float[][] EmbedAll();
        // The weights of the first layer as a whole.
        float[][] W1All();
        // The biases of the first layer as a whole.
        float[] B1All();
        // The weights of the second layer as a whole.
        float[][] W2All();
        // The biases of the second layer as a whole.
        float[] B2All();
    }
}

namespace P7301.ArmA
{
    // >>> `НАЧАЛО КОПИИ МЕХАНИЗМА: ПЛЕЧО A` (the beginning of the copy of the mechanism: arm A)
    public sealed class ProbeNeuralNetworkP7301 : P7301.IProbeArm
    {
        // The number of the first input coordinate given to the feature of the project.
        public const int ProjectBase = 6;

        private readonly int _inputSize;
        private readonly int _hiddenSize;
        private readonly int _outputSize;
        private readonly float _lr;
        private readonly Random _rng;

        private float[,] _embed;
        private float[,] _w1;
        private float[]  _b1;
        private float[,] _w2;
        private float[]  _b2;

        private int _updateCount;
        private int _predictCount;

        public int InputSize => _inputSize;
        public int HiddenSize => _hiddenSize;
        public int OutputSize => _outputSize;
        public int UpdateCount => _updateCount;
        public int PredictCount => _predictCount;

        // The initial weights are created by the same formula and in the same order of calls
        // as in the original: the table of embeddings, then the first layer, its biases,
        // the second layer, its biases, from one generator with one seed.
        public ProbeNeuralNetworkP7301(int inputSize = 9, int hiddenSize = 32, int outputSize = 6, float lr = 0.05f, int seed = 42)
        {
            _inputSize  = inputSize;
            _hiddenSize = hiddenSize;
            _outputSize = outputSize;
            _lr         = lr;
            _rng        = new Random(seed);

            _embed = InitMatrix(inputSize,  hiddenSize, scale: MathF.Sqrt(2f / (inputSize + hiddenSize)));
            _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
            _b1    = new float[hiddenSize];
            _w2    = InitMatrix(outputSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + outputSize)));
            _b2    = new float[outputSize];
        }

        // The input adapter: one hot bit of the current predicate and the feature
        // of the project in the given coordinates. This is the only place where the arms
        // differ from each other.
        private float[] BuildInput(int currentToken, int projectSlot)
        {
            // The input vector: zeros in all coordinates except the assigned ones.
            var x = new float[_inputSize];
            // The current predicate receives its hot bit in the first coordinates.
            x[currentToken] = 1f;
            // Arm A: the coordinates of the project are always zero, there is no assignment.
            _ = projectSlot;
            // The ready vector goes into the forward pass.
            return x;
        }

        // One training step on the pair (current predicate in a project -> next).
        // It returns the value of the loss function before the updates are applied.
        public float TrainStep(int currentToken, int projectSlot, int nextToken)
        {
            // The input is assembled by the adapter; then the forward pass goes.
            var x = BuildInput(currentToken, projectSlot);

            // The embedding is a weighted sum of the rows of the table over the coordinates of the input.
            var emb = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++)
            {
                float sum = 0f;
                for (int k = 0; k < _inputSize; k++)
                    sum += x[k] * _embed[k, j];
                emb[j] = sum;
            }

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

            var logits = new float[_outputSize];
            for (int i = 0; i < _outputSize; i++)
            {
                float sum = _b2[i];
                for (int j = 0; j < _hiddenSize; j++)
                    sum += _w2[i, j] * h[j];
                logits[i] = sum;
            }

            float maxLogit  = logits.Max();
            var expLogits   = logits.Select(v => MathF.Exp(v - maxLogit)).ToArray();
            float sumExp    = expLogits.Sum();
            var probs       = expLogits.Select(v => v / sumExp).ToArray();
            float loss      = -MathF.Log(MathF.Max(probs[nextToken], 1e-7f));

            // The backward pass.
            var dLogits = probs.ToArray();
            dLogits[nextToken] -= 1f;

            // All derivatives below are computed relative to ONE state of the weights,
            // the one that was before the step. Therefore not a single update is applied
            // until the last derivative is computed.

            // The derivative of the loss over the hidden state: an accumulator per neuron.
            var dH = new float[_hiddenSize];
            // Every output class of the vocabulary gives a contribution.
            for (int i = 0; i < _outputSize; i++)
                // Inside is each coordinate of the hidden state.
                for (int j = 0; j < _hiddenSize; j++)
                    // The weight of the second layer BEFORE the step is taken: the update is applied below.
                    dH[j] += _w2[i, j] * dLogits[i];

            // The derivative before the cut of negative values.
            var dHPre = new float[_hiddenSize];
            // The clipping lets the derivative through only where the input of the layer was positive.
            for (int i = 0; i < _hiddenSize; i++)
                // The positivity is taken from the same state "before the step".
                dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

            // The derivative of the loss over the embedding of the input: an accumulator per coordinate.
            var dEmb = new float[_hiddenSize];
            // Each neuron of the hidden layer makes a contribution.
            for (int i = 0; i < _hiddenSize; i++)
                // Inside is every coordinate of the embedding.
                for (int j = 0; j < _hiddenSize; j++)
                    // The weight of the first layer BEFORE the step is taken.
                    dEmb[j] += _w1[i, j] * dHPre[i];

            // All derivatives are computed on one state; now the updates.
            // The second layer: the biases and the weights.
            for (int i = 0; i < _outputSize; i++)
            {
                // The bias of an output class moves by its own derivative.
                _b2[i] -= _lr * dLogits[i];
                // The weights of this class move by the derivative multiplied by the hidden state.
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

            // The table of embeddings is updated last.
            for (int k = 0; k < _inputSize; k++)
                // The multiplier x[k] itself zeroes the gradient of the rows that were not in the input.
                for (int j = 0; j < _hiddenSize; j++)
                    // Only the rows with a nonzero input coordinate move.
                    _embed[k, j] -= _lr * x[k] * dEmb[j];

            // The counter of the actually performed updates.
            _updateCount++;
            return loss;
        }

        // A prediction without a weight update: the chosen class and all outputs.
        public (int Best, float[] Logits) PredictWithLogits(int currentToken, int projectSlot)
        {
            // The counter of the actually performed prediction calls.
            _predictCount++;

            // The input is assembled by the same adapter as at training.
            var x = BuildInput(currentToken, projectSlot);

            var emb = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++)
            {
                float sum = 0f;
                for (int k = 0; k < _inputSize; k++)
                    sum += x[k] * _embed[k, j];
                emb[j] = sum;
            }

            var h = new float[_hiddenSize];
            for (int i = 0; i < _hiddenSize; i++)
            {
                float sum = _b1[i];
                for (int j = 0; j < _hiddenSize; j++) sum += _w1[i, j] * emb[j];
                h[i] = sum > 0 ? sum : 0f;
            }

            // The expression of choosing the answer is verbatim as in the original: the largest output.
            var logits = new float[_outputSize];
            int best = 0; float bestVal = float.MinValue;
            for (int i = 0; i < _outputSize; i++)
            {
                float sum = _b2[i];
                for (int j = 0; j < _hiddenSize; j++) sum += _w2[i, j] * h[j];
                logits[i] = sum;
                if (sum > bestVal) { bestVal = sum; best = i; }
            }
            return (best, logits);
        }

        // One row of the table of embeddings.
        public float[] EmbedRow(int row)
        {
            var r = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++) r[j] = _embed[row, j];
            return r;
        }

        // A deterministic bitwise record of all weights, the basis of the fingerprint.
        public string SerializeState()
        {
            var sb = new StringBuilder();
            sb.Append("форма=").Append(_inputSize).Append('x').Append(_hiddenSize).Append('x').Append(_outputSize).Append('\n');
            sb.Append("шаг_обучения=").Append(Bits(_lr)).Append('\n');
            for (int k = 0; k < _inputSize; k++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("embed[").Append(k).Append(',').Append(j).Append("]=").Append(Bits(_embed[k, j])).Append('\n');
            for (int i = 0; i < _hiddenSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("w1[").Append(i).Append(',').Append(j).Append("]=").Append(Bits(_w1[i, j])).Append('\n');
            for (int i = 0; i < _hiddenSize; i++)
                sb.Append("b1[").Append(i).Append("]=").Append(Bits(_b1[i])).Append('\n');
            for (int i = 0; i < _outputSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("w2[").Append(i).Append(',').Append(j).Append("]=").Append(Bits(_w2[i, j])).Append('\n');
            for (int i = 0; i < _outputSize; i++)
                sb.Append("b2[").Append(i).Append("]=").Append(Bits(_b2[i])).Append('\n');
            return sb.ToString();
        }

        public float[][] EmbedAll() => ToJagged(_embed, _inputSize, _hiddenSize);
        public float[][] W1All() => ToJagged(_w1, _hiddenSize, _hiddenSize);
        public float[] B1All() => (float[])_b1.Clone();
        public float[][] W2All() => ToJagged(_w2, _outputSize, _hiddenSize);
        public float[] B2All() => (float[])_b2.Clone();

        private static float[][] ToJagged(float[,] m, int rows, int cols)
        {
            var r = new float[rows][];
            for (int i = 0; i < rows; i++)
            {
                r[i] = new float[cols];
                for (int j = 0; j < cols; j++) r[i][j] = m[i, j];
            }
            return r;
        }

        private static string Bits(float v)
            => BitConverter.SingleToUInt32Bits(v).ToString("x8", CultureInfo.InvariantCulture);

        private float[,] InitMatrix(int rows, int cols, float scale)
        {
            var m = new float[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    m[i, j] = (float)(_rng.NextDouble() * 2 - 1) * scale;
            return m;
        }
    }
    // <<< `КОНЕЦ КОПИИ МЕХАНИЗМА: ПЛЕЧО A` (the end of the copy of the mechanism: arm A)
}

namespace P7301.ArmB
{
    // >>> `НАЧАЛО КОПИИ МЕХАНИЗМА: ПЛЕЧО B` (the beginning of the copy of the mechanism: arm B)
    public sealed class ProbeNeuralNetworkP7301 : P7301.IProbeArm
    {
        // The number of the first input coordinate given to the feature of the project.
        public const int ProjectBase = 6;

        private readonly int _inputSize;
        private readonly int _hiddenSize;
        private readonly int _outputSize;
        private readonly float _lr;
        private readonly Random _rng;

        private float[,] _embed;
        private float[,] _w1;
        private float[]  _b1;
        private float[,] _w2;
        private float[]  _b2;

        private int _updateCount;
        private int _predictCount;

        public int InputSize => _inputSize;
        public int HiddenSize => _hiddenSize;
        public int OutputSize => _outputSize;
        public int UpdateCount => _updateCount;
        public int PredictCount => _predictCount;

        // The initial weights are created by the same formula and in the same order of calls
        // as in the original: the table of embeddings, then the first layer, its biases,
        // the second layer, its biases, from one generator with one seed.
        public ProbeNeuralNetworkP7301(int inputSize = 9, int hiddenSize = 32, int outputSize = 6, float lr = 0.05f, int seed = 42)
        {
            _inputSize  = inputSize;
            _hiddenSize = hiddenSize;
            _outputSize = outputSize;
            _lr         = lr;
            _rng        = new Random(seed);

            _embed = InitMatrix(inputSize,  hiddenSize, scale: MathF.Sqrt(2f / (inputSize + hiddenSize)));
            _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
            _b1    = new float[hiddenSize];
            _w2    = InitMatrix(outputSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + outputSize)));
            _b2    = new float[outputSize];
        }

        // The input adapter: one hot bit of the current predicate and the feature
        // of the project in the given coordinates. This is the only place where the arms
        // differ from each other.
        private float[] BuildInput(int currentToken, int projectSlot)
        {
            // The input vector: zeros in all coordinates except the assigned ones.
            var x = new float[_inputSize];
            // The current predicate receives its hot bit in the first coordinates.
            x[currentToken] = 1f;
            // Arm B: the coordinate of the assigned project receives a hot bit.
            x[ProjectBase + projectSlot] = 1f;
            // The ready vector goes into the forward pass.
            return x;
        }

        // One training step on the pair (current predicate in a project -> next).
        // It returns the value of the loss function before the updates are applied.
        public float TrainStep(int currentToken, int projectSlot, int nextToken)
        {
            // The input is assembled by the adapter; then the forward pass goes.
            var x = BuildInput(currentToken, projectSlot);

            // The embedding is a weighted sum of the rows of the table over the coordinates of the input.
            var emb = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++)
            {
                float sum = 0f;
                for (int k = 0; k < _inputSize; k++)
                    sum += x[k] * _embed[k, j];
                emb[j] = sum;
            }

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

            var logits = new float[_outputSize];
            for (int i = 0; i < _outputSize; i++)
            {
                float sum = _b2[i];
                for (int j = 0; j < _hiddenSize; j++)
                    sum += _w2[i, j] * h[j];
                logits[i] = sum;
            }

            float maxLogit  = logits.Max();
            var expLogits   = logits.Select(v => MathF.Exp(v - maxLogit)).ToArray();
            float sumExp    = expLogits.Sum();
            var probs       = expLogits.Select(v => v / sumExp).ToArray();
            float loss      = -MathF.Log(MathF.Max(probs[nextToken], 1e-7f));

            // The backward pass.
            var dLogits = probs.ToArray();
            dLogits[nextToken] -= 1f;

            // All derivatives below are computed relative to ONE state of the weights,
            // the one that was before the step. Therefore not a single update is applied
            // until the last derivative is computed.

            // The derivative of the loss over the hidden state: an accumulator per neuron.
            var dH = new float[_hiddenSize];
            // Every output class of the vocabulary gives a contribution.
            for (int i = 0; i < _outputSize; i++)
                // Inside is each coordinate of the hidden state.
                for (int j = 0; j < _hiddenSize; j++)
                    // The weight of the second layer BEFORE the step is taken: the update is applied below.
                    dH[j] += _w2[i, j] * dLogits[i];

            // The derivative before the cut of negative values.
            var dHPre = new float[_hiddenSize];
            // The clipping lets the derivative through only where the input of the layer was positive.
            for (int i = 0; i < _hiddenSize; i++)
                // The positivity is taken from the same state "before the step".
                dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

            // The derivative of the loss over the embedding of the input: an accumulator per coordinate.
            var dEmb = new float[_hiddenSize];
            // Each neuron of the hidden layer makes a contribution.
            for (int i = 0; i < _hiddenSize; i++)
                // Inside is every coordinate of the embedding.
                for (int j = 0; j < _hiddenSize; j++)
                    // The weight of the first layer BEFORE the step is taken.
                    dEmb[j] += _w1[i, j] * dHPre[i];

            // All derivatives are computed on one state; now the updates.
            // The second layer: the biases and the weights.
            for (int i = 0; i < _outputSize; i++)
            {
                // The bias of an output class moves by its own derivative.
                _b2[i] -= _lr * dLogits[i];
                // The weights of this class move by the derivative multiplied by the hidden state.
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

            // The table of embeddings is updated last.
            for (int k = 0; k < _inputSize; k++)
                // The multiplier x[k] itself zeroes the gradient of the rows that were not in the input.
                for (int j = 0; j < _hiddenSize; j++)
                    // Only the rows with a nonzero input coordinate move.
                    _embed[k, j] -= _lr * x[k] * dEmb[j];

            // The counter of the actually performed updates.
            _updateCount++;
            return loss;
        }

        // A prediction without a weight update: the chosen class and all outputs.
        public (int Best, float[] Logits) PredictWithLogits(int currentToken, int projectSlot)
        {
            // The counter of the actually performed prediction calls.
            _predictCount++;

            // The input is assembled by the same adapter as at training.
            var x = BuildInput(currentToken, projectSlot);

            var emb = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++)
            {
                float sum = 0f;
                for (int k = 0; k < _inputSize; k++)
                    sum += x[k] * _embed[k, j];
                emb[j] = sum;
            }

            var h = new float[_hiddenSize];
            for (int i = 0; i < _hiddenSize; i++)
            {
                float sum = _b1[i];
                for (int j = 0; j < _hiddenSize; j++) sum += _w1[i, j] * emb[j];
                h[i] = sum > 0 ? sum : 0f;
            }

            // The expression of choosing the answer is verbatim as in the original: the largest output.
            var logits = new float[_outputSize];
            int best = 0; float bestVal = float.MinValue;
            for (int i = 0; i < _outputSize; i++)
            {
                float sum = _b2[i];
                for (int j = 0; j < _hiddenSize; j++) sum += _w2[i, j] * h[j];
                logits[i] = sum;
                if (sum > bestVal) { bestVal = sum; best = i; }
            }
            return (best, logits);
        }

        // One row of the table of embeddings.
        public float[] EmbedRow(int row)
        {
            var r = new float[_hiddenSize];
            for (int j = 0; j < _hiddenSize; j++) r[j] = _embed[row, j];
            return r;
        }

        // A deterministic bitwise record of all weights, the basis of the fingerprint.
        public string SerializeState()
        {
            var sb = new StringBuilder();
            sb.Append("форма=").Append(_inputSize).Append('x').Append(_hiddenSize).Append('x').Append(_outputSize).Append('\n');
            sb.Append("шаг_обучения=").Append(Bits(_lr)).Append('\n');
            for (int k = 0; k < _inputSize; k++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("embed[").Append(k).Append(',').Append(j).Append("]=").Append(Bits(_embed[k, j])).Append('\n');
            for (int i = 0; i < _hiddenSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("w1[").Append(i).Append(',').Append(j).Append("]=").Append(Bits(_w1[i, j])).Append('\n');
            for (int i = 0; i < _hiddenSize; i++)
                sb.Append("b1[").Append(i).Append("]=").Append(Bits(_b1[i])).Append('\n');
            for (int i = 0; i < _outputSize; i++)
                for (int j = 0; j < _hiddenSize; j++)
                    sb.Append("w2[").Append(i).Append(',').Append(j).Append("]=").Append(Bits(_w2[i, j])).Append('\n');
            for (int i = 0; i < _outputSize; i++)
                sb.Append("b2[").Append(i).Append("]=").Append(Bits(_b2[i])).Append('\n');
            return sb.ToString();
        }

        public float[][] EmbedAll() => ToJagged(_embed, _inputSize, _hiddenSize);
        public float[][] W1All() => ToJagged(_w1, _hiddenSize, _hiddenSize);
        public float[] B1All() => (float[])_b1.Clone();
        public float[][] W2All() => ToJagged(_w2, _outputSize, _hiddenSize);
        public float[] B2All() => (float[])_b2.Clone();

        private static float[][] ToJagged(float[,] m, int rows, int cols)
        {
            var r = new float[rows][];
            for (int i = 0; i < rows; i++)
            {
                r[i] = new float[cols];
                for (int j = 0; j < cols; j++) r[i][j] = m[i, j];
            }
            return r;
        }

        private static string Bits(float v)
            => BitConverter.SingleToUInt32Bits(v).ToString("x8", CultureInfo.InvariantCulture);

        private float[,] InitMatrix(int rows, int cols, float scale)
        {
            var m = new float[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    m[i, j] = (float)(_rng.NextDouble() * 2 - 1) * scale;
            return m;
        }
    }
    // <<< `КОНЕЦ КОПИИ МЕХАНИЗМА: ПЛЕЧО B` (the end of the copy of the mechanism: arm B)
}

namespace P7301
{
    // One training pair of the set SEQ-CODE: from which file, which project,
    // which current predicate and which lawful next one.
    public sealed class Pair
    {
        public string File = "";
        public string Project = "";
        public int ProjectSlot;
        public int Current;
        public int Next;
    }

    // One check query: the stage, the project, the current predicate and the reference
    // if it is assigned by the set. An unknown project has no reference.
    public sealed class Query
    {
        public string Stage = "";
        public string Project = "";
        public int ProjectSlot;
        public int Current;
        public int? Gold;
        public string Source = "";
    }

    // One row of the row-by-row journal of prediction calls.
    public sealed class Row
    {
        public int Номер;
        public string Плечо = "";
        public string Этап = "";
        public string Проект = "";
        public int НомерТекущегоПредиката;
        public string ТекущийПредикат = "";
        public string Эталон = "";
        public int? НомерЭталона;
        public string ФактическийОтвет = "";
        public int НомерФактическогоОтвета;
        public string Совпадение = "";
        public Dictionary<string, double> ВыходыПоКлассам = new();
        public string Источник = "";
    }

    public static class Program
    {
        // The vocabulary of the set SEQ-CODE: the numbers are the local codec of the set.
        private static readonly string[] Vocab =
            { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

        // The numbers of the coordinates of the project: 0 is project A, 1 is project B, 2 is unknown.
        private const int SlotA = 0;
        private const int SlotB = 1;
        private const int SlotUnknown = 2;

        // The assigned budget: 200 passes over 12 pairs = 2400 updates per arm.
        private const int Epochs = 200;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch
            {
                // If the console does not accept the encoding, the experiment is performed all the same.
            }

            try
            {
                return Run(args);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("СБОЙ ОПЫТА: " + ex);
                return 70;
            }
        }

        private static int Run(string[] args)
        {
            if (args.Length < 5)
            {
                Console.Error.WriteLine("Нужны пять аргументов: каталог показаний, паспорт, исходный механизм, его потребитель, исходник хоста.");
                return 64;
            }

            string R = args[0];
            string cardPath = args[1];
            string originProbe = args[2];
            string originConsumer = args[3];
            string selfPath = args[4];
            Directory.CreateDirectory(R);

            Console.WriteLine("Опыт P73-PRIMARY-01, подслучай P73.1, профиль D08, набор SEQ-CODE.");
            Console.WriteLine("Один фактор: признак проекта во входе обучаемой сети.");

            // ── Step 1. The line-by-line comparison of the two copies of the mechanism ───────────────────
            var copyCheck = CompareArmCopies(selfPath);
            Console.WriteLine("Построчная сверка копий: отличий " + copyCheck.DiffCount
                + "; только координаты проекта: " + (copyCheck.OnlyProjectCoordinates ? "да" : "НЕТ"));

            // ── Step 2. The data of the set ───────────────────────────────────────────
            var pairs = BuildTrainPairs();
            var cold = new List<Query>
            {
                new() { Stage = "холодный", Project = "A", ProjectSlot = SlotA, Current = 0, Gold = 1, Source = "конфликтный запрос, эталон t1/A" },
                new() { Stage = "холодный", Project = "B", ProjectSlot = SlotB, Current = 0, Gold = 3, Source = "конфликтный запрос, эталон t3/B" },
            };
            var exam = new List<Query>
            {
                new() { Stage = "экзамен", Project = "A", ProjectSlot = SlotA, Current = 0, Gold = 1, Source = "t1/A" },
                new() { Stage = "экзамен", Project = "A", ProjectSlot = SlotA, Current = 2, Gold = 3, Source = "t2/A" },
                new() { Stage = "экзамен", Project = "B", ProjectSlot = SlotB, Current = 0, Gold = 3, Source = "t3/B" },
                new() { Stage = "экзамен", Project = "B", ProjectSlot = SlotB, Current = 4, Gold = 5, Source = "t4/B" },
            };
            var controls = pairs.Select(p => new Query
            {
                Stage = "контроль уроков",
                Project = p.Project,
                ProjectSlot = p.ProjectSlot,
                Current = p.Current,
                Gold = p.Next,
                Source = p.File
            }).ToList();
            var unknown = new List<Query>
            {
                new() { Stage = "неизвестный проект", Project = "неизвестный", ProjectSlot = SlotUnknown, Current = 0, Gold = null, Source = "конфликтный предикат 0, подсказки эталона нет" },
                new() { Stage = "неизвестный проект", Project = "неизвестный", ProjectSlot = SlotUnknown, Current = 3, Gold = null, Source = "конфликтный предикат 3, подсказки эталона нет" },
            };

            Console.WriteLine($"Учебных пар: {pairs.Count}; проходов: {Epochs}; обновлений на плечо: {pairs.Count * Epochs}.");

            // ── Step 3. The run of both arms, the order A then B ─────────────────────
            var journal = new List<Row>();
            var proc = Process.GetCurrentProcess();

            var armA = RunArm("A", () => new ArmA.ProbeNeuralNetworkP7301(), pairs, cold, exam, controls, unknown, journal, proc);
            var armB = RunArm("B", () => new ArmB.ProbeNeuralNetworkP7301(), pairs, cold, exam, controls, unknown, journal, proc);

            proc.Refresh();
            long peakWorkingSet = proc.PeakWorkingSet64;

            Console.WriteLine($"Вызовов предсказания всего: {journal.Count} (плечо A: {armA.PredictCount}, плечо B: {armB.PredictCount}).");

            // ── Step 4. The checks of identity ──────────────────────────────────────
            var checks = new Dictionary<string, object?>();

            // Check 7: the initial weights of the arms are identical.
            checks["7_начальные_веса_плеч_тождественны"] = new Dictionary<string, object?>
            {
                ["отпечаток_A_до"] = armA.StateHashBefore,
                ["отпечаток_B_до"] = armB.StateHashBefore,
                ["совпали"] = armA.StateHashBefore == armB.StateHashBefore,
                ["смысл"] = "одна формула, одно зерно 42 и один порядок вызовов генератора дают одинаковое начальное состояние"
            };

            // Check 6: the sum of the counters of updates is exactly by the budget.
            int plannedUpdates = pairs.Count * Epochs;
            checks["6_обновлений_по_плечам"] = new Dictionary<string, object?>
            {
                ["запланировано_на_плечо"] = plannedUpdates,
                ["фактически_плечо_A"] = armA.UpdateCount,
                ["фактически_плечо_B"] = armB.UpdateCount,
                ["совпало"] = armA.UpdateCount == plannedUpdates && armB.UpdateCount == plannedUpdates,
                ["экзаменационные_данные_в_обучение_не_попадали"] = armA.UpdateCount == plannedUpdates && armB.UpdateCount == plannedUpdates,
                ["смысл"] = "превышение означало бы, что экзаменационные строки попали в обучение"
            };

            // Check 8: the rows of the project coordinates that did not occur in the input were not trained.
            checks["8_необученные_строки_таблицы_вложений"] = new Dictionary<string, object?>
            {
                ["плечо_B_строка_8_неизвестный_проект_до"] = Hex(armB.EmbedRowBefore[SlotUnknownRow()]),
                ["плечо_B_строка_8_неизвестный_проект_после"] = Hex(armB.EmbedRowAfter[SlotUnknownRow()]),
                ["плечо_B_строка_8_не_изменилась"] = SameBits(armB.EmbedRowBefore[SlotUnknownRow()], armB.EmbedRowAfter[SlotUnknownRow()]),
                ["плечо_B_строка_6_проект_A_изменилась"] = !SameBits(armB.EmbedRowBefore[6], armB.EmbedRowAfter[6]),
                ["плечо_B_строка_7_проект_B_изменилась"] = !SameBits(armB.EmbedRowBefore[7], armB.EmbedRowAfter[7]),
                ["плечо_A_строки_6_7_8_не_изменились"] =
                    SameBits(armA.EmbedRowBefore[6], armA.EmbedRowAfter[6]) &&
                    SameBits(armA.EmbedRowBefore[7], armA.EmbedRowAfter[7]) &&
                    SameBits(armA.EmbedRowBefore[8], armA.EmbedRowAfter[8]),
                ["смысл"] = "координата входа всегда ноль, значит её градиент ровно нулевой и строка не обучается"
            };

            // Check 9: in arm A the answer for an unknown project is identical to the ordinary one.
            var a9 = new List<Dictionary<string, object?>>();
            foreach (int token in new[] { 0, 3 })
            {
                var unk = journal.First(r => r.Плечо == "A" && r.Этап == "неизвестный проект" && r.НомерТекущегоПредиката == token);
                var ordinary = journal.Where(r => r.Плечо == "A" && r.Этап != "неизвестный проект" && r.НомерТекущегоПредиката == token).ToList();
                a9.Add(new Dictionary<string, object?>
                {
                    ["текущий_предикат"] = Vocab[token],
                    ["ответ_на_неизвестный_проект"] = unk.ФактическийОтвет,
                    ["обычные_ответы_того_же_плеча"] = ordinary.Select(r => $"{r.Этап}/{r.Проект} -> {r.ФактическийОтвет}").ToList(),
                    ["все_ответы_совпали"] = ordinary.All(r => r.НомерФактическогоОтвета == unk.НомерФактическогоОтвета),
                    ["выходы_побитово_совпали"] = ordinary.All(r => SameLogits(r.ВыходыПоКлассам, unk.ВыходыПоКлассам))
                });
            }
            checks["9_плечо_A_неизвестный_проект_равен_обычному"] = new Dictionary<string, object?>
            {
                ["строки"] = a9,
                ["смысл"] = "в плече A координаты проекта всегда нули, значит вход побайтово тот же и выходы обязаны совпасть"
            };

            // ── Step 5. The readings ──────────────────────────────────────────────
            var metrics = BuildMetrics(armA, armB, journal, pairs, exam, controls, cold, unknown,
                plannedUpdates, peakWorkingSet, copyCheck, checks);

            // ── Step 6. Writing the readings ────────────────────────────────────────
            string shaCard = FileSha(cardPath);
            var origin = new Dictionary<string, object?>
            {
                ["паспорт"] = cardPath,
                ["паспорт_sha256"] = shaCard,
                ["исходный_механизм"] = originProbe,
                ["исходный_механизм_sha256_локальный"] = FileSha(originProbe),
                ["исходный_механизм_sha256_вершина_сервера"] = "18d1a7b26a4b43265b4e33c9df2ce266ec7b20d5982f7136f029bcd597d867b1",
                ["потребитель"] = originConsumer,
                ["потребитель_sha256_локальный"] = FileSha(originConsumer),
                ["потребитель_sha256_вершина_сервера"] = "93496cb466454a82695a84bdf9b27f47a4581c520c7476c83def1822b47b5e2e",
                ["исходник_хоста"] = selfPath,
                ["исходник_хоста_sha256"] = FileSha(selfPath),
                ["замечание"] = "копии механизма в этом хосте сняты с версии вершины сервера; локальная рабочая копия продукта отстаёт и не менялась"
            };

            WriteJson(Path.Combine(R, "before.json"), new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["этап"] = "состояние до обучения",
                ["происхождение"] = origin,
                ["форма"] = ShapeOf(armA),
                ["плечо_A"] = StateDump(armA.StateHashBefore, armA.StateSizeBefore, armA.ParamsBefore, armA.EmbedRowBefore),
                ["плечо_B"] = StateDump(armB.StateHashBefore, armB.StateSizeBefore, armB.ParamsBefore, armB.EmbedRowBefore),
                ["начальные_веса_плеч_тождественны"] = armA.StateHashBefore == armB.StateHashBefore
            });

            WriteJson(Path.Combine(R, "after.json"), new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["этап"] = "состояние после обучения",
                ["форма"] = ShapeOf(armA),
                ["плечо_A"] = StateDump(armA.StateHashAfter, armA.StateSizeAfter, armA.ParamsAfter, armA.EmbedRowAfter),
                ["плечо_B"] = StateDump(armB.StateHashAfter, armB.StateSizeAfter, armB.ParamsAfter, armB.EmbedRowAfter),
                ["состояния_плеч_после_обучения_различны"] = armA.StateHashAfter != armB.StateHashAfter,
                ["средние_потери_по_проходам_плечо_A"] = armA.EpochLoss,
                ["средние_потери_по_проходам_плечо_B"] = armB.EpochLoss
            });

            WriteJson(Path.Combine(R, "arms.json"), new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["один_фактор"] = "признак проекта во входе обучаемой сети",
                ["построчная_сверка_копий"] = new Dictionary<string, object?>
                {
                    ["строк_в_копии_плеча_A"] = copyCheck.LinesA,
                    ["строк_в_копии_плеча_B"] = copyCheck.LinesB,
                    ["одинаковое_число_строк"] = copyCheck.LinesA == copyCheck.LinesB,
                    ["отличий_всего"] = copyCheck.DiffCount,
                    ["отличия"] = copyCheck.Diffs,
                    ["все_отличия_только_в_присвоении_координат_проекта"] = copyCheck.OnlyProjectCoordinates,
                    ["дефект_иного_рода"] = copyCheck.OnlyProjectCoordinates ? "нет" : "ЕСТЬ: смотри список отличий",
                    ["отличия_вне_блоков_копий"] = "имя пространства имён (P7301.ArmA против P7301.ArmB) объявлено вне сравниваемых блоков; имя класса у копий одинаковое"
                },
                ["форма_и_гиперпараметры"] = ShapeOf(armA),
                ["проверки_тождества"] = checks
            });

            WriteJson(Path.Combine(R, "metrics.json"), metrics);

            WriteJson(Path.Combine(R, "predictions.json"), new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["всего_вызовов"] = journal.Count,
                ["пояснение_полей"] = "совпадение вычислено как равенство номера фактического ответа номеру эталона; у неизвестного проекта эталон не задан",
                ["строки"] = journal
            });

            bool identityOk =
                armA.StateHashBefore == armB.StateHashBefore &&
                armA.UpdateCount == plannedUpdates && armB.UpdateCount == plannedUpdates &&
                journal.Count == 40 &&
                SameBits(armB.EmbedRowBefore[SlotUnknownRow()], armB.EmbedRowAfter[SlotUnknownRow()]) &&
                copyCheck.OnlyProjectCoordinates;

            double examA = Accuracy(journal, "A", "экзамен");
            double examB = Accuracy(journal, "B", "экзамен");
            double ctrlA = Accuracy(journal, "A", "контроль уроков");
            double ctrlB = Accuracy(journal, "B", "контроль уроков");
            bool learned = examB > examA || ctrlB > ctrlA;

            string hypothesis = !identityOk
                ? "OPEN"
                : (learned ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON");

            WriteJson(Path.Combine(R, "status.json"), new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["execution_status"] = "COMPLETED",
                ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
                ["единица_обучения"] = "две копии ProbeNeuralNetwork с входным переходником из девяти координат; обучаемое состояние — таблица вложений, первый и второй слой",
                ["hypothesis_status"] = hypothesis,
                ["все_проверки_тождества_прошли"] = identityOk,
                ["точность_экзамена_плечо_A"] = examA,
                ["точность_экзамена_плечо_B"] = examB,
                ["точность_контроля_уроков_плечо_A"] = ctrlA,
                ["точность_контроля_уроков_плечо_B"] = ctrlB,
                ["вызовов_предсказания"] = journal.Count,
                ["обновлений_всего"] = armA.UpdateCount + armB.UpdateCount,
                ["git_команды"] = "нет",
                ["продуктовый_код_менялся"] = false
            });

            WriteReport(Path.Combine(R, "report.md"), armA, armB, journal, metrics, checks, copyCheck,
                origin, plannedUpdates, peakWorkingSet, hypothesis, identityOk);

            Console.WriteLine("Показания записаны в " + R);
            Console.WriteLine($"Экзамен: плечо A {examA:P0}, плечо B {examB:P0}. Контроль уроков: плечо A {ctrlA:P0}, плечо B {ctrlB:P0}.");
            Console.WriteLine("Итог гипотезы: " + hypothesis);
            return 0;
        }

        // The number of the row of the table of embeddings given to an unknown project.
        private static int SlotUnknownRow() => 6 + SlotUnknown;

        // The twelve training pairs of the set SEQ-CODE in a fixed order.
        private static List<Pair> BuildTrainPairs()
        {
            var files = new (string Name, string Project, int Slot, int[] Tokens)[]
            {
                ("f1", "A", SlotA, new[] { 0, 1, 0, 1 }),
                ("f2", "A", SlotA, new[] { 2, 3, 2, 3 }),
                ("f3", "B", SlotB, new[] { 0, 3, 0, 3 }),
                ("f4", "B", SlotB, new[] { 4, 5, 4, 5 }),
            };
            var list = new List<Pair>();
            foreach (var f in files)
                for (int i = 0; i < f.Tokens.Length - 1; i++)
                    list.Add(new Pair
                    {
                        File = f.Name, Project = f.Project, ProjectSlot = f.Slot,
                        Current = f.Tokens[i], Next = f.Tokens[i + 1]
                    });
            return list;
        }

        // The outcome of the run of one arm.
        private sealed class ArmResult
        {
            public string Name = "";
            public string StateHashBefore = "";
            public string StateHashAfter = "";
            public int StateSizeBefore;
            public int StateSizeAfter;
            public Dictionary<string, object?> ParamsBefore = new();
            public Dictionary<string, object?> ParamsAfter = new();
            public float[][] EmbedRowBefore = Array.Empty<float[]>();
            public float[][] EmbedRowAfter = Array.Empty<float[]>();
            public List<double> EpochLoss = new();
            public int UpdateCount;
            public int PredictCount;
            public double TrainMs;
            public double TrainCpuMs;
            public long AllocatedBytes;
            public long RetainedBytes;
            public int InputSize;
            public int HiddenSize;
            public int OutputSize;
        }

        // One pass of the assigned sequence over one arm:
        // the cold calls, the training, the exam, the control of the lessons, the unknown project.
        private static ArmResult RunArm(string name, Func<IProbeArm> factory, List<Pair> pairs,
            List<Query> cold, List<Query> exam, List<Query> controls, List<Query> unknown,
            List<Row> journal, Process proc)
        {
            Console.WriteLine($"— плечо {name}: начало");
            var net = factory();
            var res = new ArmResult
            {
                Name = name,
                InputSize = net.InputSize,
                HiddenSize = net.HiddenSize,
                OutputSize = net.OutputSize
            };

            string state0 = net.SerializeState();
            res.StateHashBefore = Sha(state0);
            res.StateSizeBefore = Encoding.UTF8.GetByteCount(state0);
            res.ParamsBefore = Dump(net);
            res.EmbedRowBefore = Enumerable.Range(0, net.InputSize).Select(net.EmbedRow).ToArray();

            // The cold calls before training: the level of chance, not a refusal.
            foreach (var q in cold) Ask(net, name, q, journal);

            // Training: the assigned 200 passes over 12 pairs in one order.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long alloc0 = GC.GetTotalAllocatedBytes(precise: true);
            proc.Refresh();
            TimeSpan cpu0 = proc.TotalProcessorTime;
            var sw = Stopwatch.StartNew();
            for (int e = 0; e < Epochs; e++)
            {
                double sum = 0;
                foreach (var p in pairs) sum += net.TrainStep(p.Current, p.ProjectSlot, p.Next);
                res.EpochLoss.Add(sum / pairs.Count);
            }
            sw.Stop();
            proc.Refresh();
            TimeSpan cpu1 = proc.TotalProcessorTime;
            long alloc1 = GC.GetTotalAllocatedBytes(precise: true);

            res.TrainMs = sw.Elapsed.TotalMilliseconds;
            res.TrainCpuMs = (cpu1 - cpu0).TotalMilliseconds;
            res.AllocatedBytes = alloc1 - alloc0;
            res.RetainedBytes = GC.GetTotalMemory(forceFullCollection: true);

            string state1 = net.SerializeState();
            res.StateHashAfter = Sha(state1);
            res.StateSizeAfter = Encoding.UTF8.GetByteCount(state1);
            res.ParamsAfter = Dump(net);
            res.EmbedRowAfter = Enumerable.Range(0, net.InputSize).Select(net.EmbedRow).ToArray();

            // An independent exam on files that do not intersect.
            foreach (var q in exam) Ask(net, name, q, journal);
            // The control of the lessons: the same twelve pairs that were taught.
            foreach (var q in controls) Ask(net, name, q, journal);
            // An unknown project: there is no hint of a reference.
            foreach (var q in unknown) Ask(net, name, q, journal);

            res.UpdateCount = net.UpdateCount;
            res.PredictCount = net.PredictCount;
            Console.WriteLine($"— плечо {name}: обновлений {res.UpdateCount}, вызовов предсказания {res.PredictCount}, "
                + $"потери первого прохода {res.EpochLoss.First():F4}, последнего {res.EpochLoss.Last():F4}");
            return res;
        }

        // One prediction call with a record of a row of the journal.
        private static Row Ask(IProbeArm net, string arm, Query q, List<Row> journal)
        {
            var (best, logits) = net.PredictWithLogits(q.Current, q.ProjectSlot);
            var outs = new Dictionary<string, double>();
            for (int i = 0; i < logits.Length; i++) outs[Vocab[i]] = logits[i];

            var row = new Row
            {
                Номер = journal.Count + 1,
                Плечо = arm,
                Этап = q.Stage,
                Проект = q.Project,
                НомерТекущегоПредиката = q.Current,
                ТекущийПредикат = Vocab[q.Current],
                НомерЭталона = q.Gold,
                Эталон = q.Gold.HasValue ? Vocab[q.Gold.Value] : "не задан",
                НомерФактическогоОтвета = best,
                ФактическийОтвет = Vocab[best],
                Совпадение = q.Gold.HasValue ? (best == q.Gold.Value ? "да" : "нет") : "не применимо",
                ВыходыПоКлассам = outs,
                Источник = q.Source
            };
            journal.Add(row);
            return row;
        }

        // The accuracy by stage and arm: the right ones of those rows where the reference is set.
        private static double Accuracy(List<Row> journal, string arm, string stage)
        {
            var rows = journal.Where(r => r.Плечо == arm && r.Этап == stage && r.НомерЭталона.HasValue).ToList();
            if (rows.Count == 0) return double.NaN;
            return rows.Count(r => r.Совпадение == "да") / (double)rows.Count;
        }

        // The ceiling of a constant answer: the most frequent reference and how many rows it takes.
        private static Dictionary<string, object?> ConstantCeiling(List<Query> queries)
        {
            var golds = queries.Where(q => q.Gold.HasValue).Select(q => q.Gold!.Value).ToList();
            if (golds.Count == 0)
                return new Dictionary<string, object?> { ["применимо"] = false, ["причина"] = "эталон не задан" };
            var grp = golds.GroupBy(g => g).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First();
            return new Dictionary<string, object?>
            {
                ["строк_всего"] = golds.Count,
                ["самый_частый_эталон"] = Vocab[grp.Key],
                ["строк_у_самого_частого"] = grp.Count(),
                ["потолок_доля"] = grp.Count() / (double)golds.Count,
                ["распределение"] = golds.GroupBy(g => g).OrderBy(g => g.Key)
                    .ToDictionary(g => Vocab[g.Key], g => g.Count())
            };
        }

        // The gathering of all readings of profile D08 and of the resources.
        private static Dictionary<string, object?> BuildMetrics(ArmResult a, ArmResult b, List<Row> journal,
            List<Pair> pairs, List<Query> exam, List<Query> controls, List<Query> cold, List<Query> unknown,
            int plannedUpdates, long peakWorkingSet, CopyCheck copyCheck, Dictionary<string, object?> checks)
        {
            // The accuracy by stages and arms.
            var acc = new Dictionary<string, object?>();
            foreach (string stage in new[] { "холодный", "экзамен", "контроль уроков" })
                acc[stage] = new Dictionary<string, object?>
                {
                    ["плечо_A"] = Accuracy(journal, "A", stage),
                    ["плечо_B"] = Accuracy(journal, "B", stage),
                    ["строк_на_плечо"] = journal.Count(r => r.Плечо == "A" && r.Этап == stage)
                };
            acc["неизвестный проект"] = new Dictionary<string, object?>
            {
                ["точность"] = "не применимо",
                ["причина"] = "эталон не задан: неизвестный проект не получает подсказку цели",
                ["строк_на_плечо"] = journal.Count(r => r.Плечо == "A" && r.Этап == "неизвестный проект")
            };

            // The errors separately by projects.
            var byProject = new Dictionary<string, object?>();
            foreach (string stage in new[] { "экзамен", "контроль уроков" })
            {
                var d = new Dictionary<string, object?>();
                foreach (string project in new[] { "A", "B" })
                    foreach (string arm in new[] { "A", "B" })
                    {
                        var rows = journal.Where(r => r.Плечо == arm && r.Этап == stage && r.Проект == project && r.НомерЭталона.HasValue).ToList();
                        d[$"плечо_{arm}_проект_{project}"] = new Dictionary<string, object?>
                        {
                            ["строк"] = rows.Count,
                            ["верных"] = rows.Count(r => r.Совпадение == "да"),
                            ["ошибок"] = rows.Count(r => r.Совпадение == "нет"),
                            ["ошибочные_строки"] = rows.Where(r => r.Совпадение == "нет")
                                .Select(r => $"{r.ТекущийПредикат} -> ответ {r.ФактическийОтвет}, эталон {r.Эталон} ({r.Источник})").ToList()
                        };
                    }
                byProject[stage] = d;
            }

            // The acquired and the lost rows of arm B against arm A.
            var gained = new List<string>();
            var lost = new List<string>();
            var same = new List<string>();
            foreach (var ra in journal.Where(r => r.Плечо == "A" && r.НомерЭталона.HasValue))
            {
                var rb = journal.First(r => r.Плечо == "B" && r.Этап == ra.Этап && r.Проект == ra.Проект
                                            && r.НомерТекущегоПредиката == ra.НомерТекущегоПредиката && r.Источник == ra.Источник);
                string label = $"{ra.Этап}: проект {ra.Проект}, {ra.ТекущийПредикат} -> эталон {ra.Эталон}; плечо A ответило {ra.ФактическийОтвет}, плечо B ответило {rb.ФактическийОтвет}";
                if (ra.Совпадение == "нет" && rb.Совпадение == "да") gained.Add(label);
                else if (ra.Совпадение == "да" && rb.Совпадение == "нет") lost.Add(label);
                else same.Add(label);
            }

            // The direction of a tie in arm A on the conflicting predicates.
            var tie = new List<Dictionary<string, object?>>();
            foreach (int token in new[] { 0, 3 })
                foreach (var r in journal.Where(x => x.Плечо == "A" && x.НомерТекущегоПредиката == token && x.Этап != "холодный"))
                    tie.Add(new Dictionary<string, object?>
                    {
                        ["этап"] = r.Этап,
                        ["проект_в_запросе"] = r.Проект,
                        ["текущий_предикат"] = r.ТекущийПредикат,
                        ["эталон"] = r.Эталон,
                        ["фактический_ответ"] = r.ФактическийОтвет,
                        ["совпадение"] = r.Совпадение,
                        ["выходы_по_классам"] = r.ВыходыПоКлассам
                    });

            return new Dictionary<string, object?>
            {
                ["опыт"] = "P73-PRIMARY-01 / P73.1 / D08 / SEQ-CODE",
                ["тема_обучения_домен"] = "Оркестрация: порядок действий и разбор результата потока Unit/Flow",
                ["один_фактор"] = "признак проекта входит во вход обучаемой сети (плечо B) против всегда нулевых координат проекта (плечо A)",
                ["бюджет"] = new Dictionary<string, object?>
                {
                    ["учебных_пар"] = pairs.Count,
                    ["проходов"] = Epochs,
                    ["запланировано_обновлений_на_плечо"] = plannedUpdates,
                    ["фактически_обновлений_плечо_A"] = a.UpdateCount,
                    ["фактически_обновлений_плечо_B"] = b.UpdateCount,
                    ["запланировано_вызовов_предсказания"] = 40,
                    ["фактически_вызовов_предсказания"] = journal.Count,
                    ["состав_вызовов"] = "4 холодных (2 на плечо) + 8 экзаменационных (4 на плечо) + 24 контроля уроков (12 на плечо) + 4 неизвестного проекта (2 на плечо)",
                    ["операций_сверх_бюджета"] = "нет"
                },
                ["точность_по_этапам"] = acc,
                ["ошибки_по_проектам"] = byProject,
                ["потолок_постоянного_ответа"] = new Dictionary<string, object?>
                {
                    ["экзамен"] = ConstantCeiling(exam),
                    ["контроль_уроков"] = ConstantCeiling(controls),
                    ["холодные"] = ConstantCeiling(cold),
                    ["смысл"] = "доля строк, которую берёт один постоянный ответ; результат выше этой доли нельзя объяснить постоянным ответом"
                },
                ["приобретено_плечом_B"] = new Dictionary<string, object?>
                {
                    ["строк"] = gained.Count,
                    ["список"] = gained
                },
                ["потеряно_плечом_B"] = new Dictionary<string, object?>
                {
                    ["строк"] = lost.Count,
                    ["список"] = lost
                },
                ["без_изменений"] = new Dictionary<string, object?>
                {
                    ["строк"] = same.Count,
                    ["список"] = same
                },
                ["направление_ничьей_в_плече_A"] = tie,
                ["потери_обучения"] = new Dictionary<string, object?>
                {
                    ["плечо_A_первый_проход"] = a.EpochLoss.First(),
                    ["плечо_A_последний_проход"] = a.EpochLoss.Last(),
                    ["плечо_B_первый_проход"] = b.EpochLoss.First(),
                    ["плечо_B_последний_проход"] = b.EpochLoss.Last()
                },
                ["ресурсы"] = new Dictionary<string, object?>
                {
                    ["время_обучения_мс_плечо_A"] = a.TrainMs,
                    ["время_обучения_мс_плечо_B"] = b.TrainMs,
                    ["процессорное_время_обучения_мс_плечо_A"] = a.TrainCpuMs,
                    ["процессорное_время_обучения_мс_плечо_B"] = b.TrainCpuMs,
                    ["выделено_байт_за_обучение_плечо_A"] = a.AllocatedBytes,
                    ["выделено_байт_за_обучение_плечо_B"] = b.AllocatedBytes,
                    ["удержанная_память_байт_после_обучения_плеча_A"] = a.RetainedBytes,
                    ["удержанная_память_байт_после_обучения_плеча_B"] = b.RetainedBytes,
                    ["пик_рабочего_набора_процесса_байт"] = peakWorkingSet,
                    ["размер_сериализованного_состояния_байт_плечо_A"] = a.StateSizeAfter,
                    ["размер_сериализованного_состояния_байт_плечо_B"] = b.StateSizeAfter,
                    ["оговорка"] = "разницу во времени фактору не приписываем: один порядок прогона A затем B, прогрев не контролируется; пик рабочего набора и удержанная память — показатели всего процесса, а не отдельного плеча"
                },
                ["слои_модели"] = new Dictionary<string, object?>
                {
                    ["всего_слоёв_параметров"] = 3,
                    ["обучаемых_слоёв"] = 3,
                    ["перечисление"] = "таблица вложений 9x32, первый слой 32x32 со сдвигами, второй слой 6x32 со сдвигами",
                    ["параметров_всего_на_плечо"] = a.InputSize * a.HiddenSize + a.HiddenSize * a.HiddenSize + a.HiddenSize + a.OutputSize * a.HiddenSize + a.OutputSize,
                    ["одинаково_у_плеч"] = true
                },
                ["уровни_Unit_Flow"] = new Dictionary<string, object?>
                {
                    ["значение"] = "не применимо",
                    ["причина"] = "опыт выполнен на изолированном хосте на копии ProbeNeuralNetwork; этот механизм не реализует ILogicalUnit, ILogicalFlow или ILogicalOrchestrator, продуктовая иерархия в прогоне не участвует. Профиль D08 задаёт предметную тему обучения (порядок действий потока), а не уровень иерархии."
                },
                ["построчная_сверка_копий"] = new Dictionary<string, object?>
                {
                    ["отличий"] = copyCheck.DiffCount,
                    ["только_координаты_проекта"] = copyCheck.OnlyProjectCoordinates
                },
                ["проверки_тождества"] = checks
            };
        }

        // The result of the line-by-line comparison of the two copies of the mechanism.
        private sealed class CopyCheck
        {
            public int LinesA;
            public int LinesB;
            public int DiffCount;
            public List<Dictionary<string, object?>> Diffs = new();
            public bool OnlyProjectCoordinates;
        }

        // The line-by-line comparison of the copies: the blocks are singled out by markers in the source of the host.
        private static CopyCheck CompareArmCopies(string selfPath)
        {
            var res = new CopyCheck();
            var lines = File.ReadAllLines(selfPath);
            var a = Block(lines, "НАЧАЛО КОПИИ МЕХАНИЗМА: ПЛЕЧО A", "КОНЕЦ КОПИИ МЕХАНИЗМА: ПЛЕЧО A");
            var b = Block(lines, "НАЧАЛО КОПИИ МЕХАНИЗМА: ПЛЕЧО B", "КОНЕЦ КОПИИ МЕХАНИЗМА: ПЛЕЧО B");
            res.LinesA = a.Count;
            res.LinesB = b.Count;

            int n = Math.Max(a.Count, b.Count);
            for (int i = 0; i < n; i++)
            {
                string la = i < a.Count ? a[i] : "<строки нет>";
                string lb = i < b.Count ? b[i] : "<строки нет>";
                if (la != lb)
                {
                    res.DiffCount++;
                    res.Diffs.Add(new Dictionary<string, object?>
                    {
                        ["номер_строки_в_блоке"] = i + 1,
                        ["плечо_A"] = la.Trim(),
                        ["плечо_B"] = lb.Trim()
                    });
                }
            }

            // The expected differences: exactly the lines about the coordinates of the project.
            var expected = new[]
            {
                ("// Плечо A: координаты проекта всегда нулевые, присвоения нет.",
                 "// Плечо B: координата назначенного проекта получает горячий бит."),
                ("_ = projectSlot;",
                 "x[ProjectBase + projectSlot] = 1f;")
            };
            res.OnlyProjectCoordinates = res.LinesA == res.LinesB
                && res.DiffCount == expected.Length
                && res.Diffs.Select((d, i) =>
                        (string?)d["плечо_A"] == expected[i].Item1 && (string?)d["плечо_B"] == expected[i].Item2)
                    .All(ok => ok);
            return res;
        }

        private static List<string> Block(string[] lines, string start, string end)
        {
            int s = Array.FindIndex(lines, l => l.Contains(start, StringComparison.Ordinal));
            int e = Array.FindIndex(lines, l => l.Contains(end, StringComparison.Ordinal));
            if (s < 0 || e < 0 || e <= s) throw new InvalidOperationException($"Маркеры блока не найдены: {start}");
            return lines.Skip(s + 1).Take(e - s - 1).ToList();
        }

        private static Dictionary<string, object?> ShapeOf(ArmResult a) => new()
        {
            ["входов"] = a.InputSize,
            ["скрытых"] = a.HiddenSize,
            ["выходов"] = a.OutputSize,
            ["зерно"] = 42,
            ["шаг_обучения"] = 0.05,
            ["координаты_входа"] = "0..5 — один горячий бит текущего предиката; 6 — проект A; 7 — проект B; 8 — неизвестный проект",
            ["формула_вложения"] = "emb[j] = сумма по k от x[k] * E[k,j]",
            ["производная_по_таблице"] = "dE[k,j] = x[k] * dEmb[j]",
            ["порядок_обновлений"] = "второй слой, первый слой, таблица вложений последней; все производные на состоянии до шага"
        };

        private static Dictionary<string, object?> StateDump(string hash, int size,
            Dictionary<string, object?> parameters, float[][] embedRows) => new()
        {
            ["отпечаток_состояния_sha256"] = hash,
            ["размер_сериализованного_состояния_байт"] = size,
            ["параметры"] = parameters,
            ["строки_таблицы_вложений_побитово"] = embedRows.Select(Hex).ToList()
        };

        private static Dictionary<string, object?> Dump(IProbeArm net) => new()
        {
            ["таблица_вложений"] = net.EmbedAll(),
            ["первый_слой_веса"] = net.W1All(),
            ["первый_слой_сдвиги"] = net.B1All(),
            ["второй_слой_веса"] = net.W2All(),
            ["второй_слой_сдвиги"] = net.B2All()
        };

        private static string Hex(float[] v)
            => string.Join(" ", v.Select(x => BitConverter.SingleToUInt32Bits(x).ToString("x8", CultureInfo.InvariantCulture)));

        private static bool SameBits(float[] x, float[] y)
        {
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++)
                if (BitConverter.SingleToUInt32Bits(x[i]) != BitConverter.SingleToUInt32Bits(y[i])) return false;
            return true;
        }

        private static bool SameLogits(Dictionary<string, double> x, Dictionary<string, double> y)
        {
            if (x.Count != y.Count) return false;
            foreach (var kv in x)
            {
                if (!y.TryGetValue(kv.Key, out double v)) return false;
                if (BitConverter.DoubleToInt64Bits(kv.Value) != BitConverter.DoubleToInt64Bits(v)) return false;
            }
            return true;
        }

        private static string Sha(string text)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

        private static string FileSha(string path)
        {
            if (!File.Exists(path)) return "ФАЙЛ ОТСУТСТВУЕТ";
            using var s = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
        }

        private static void WriteJson(string path, object value)
            => File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOpts), new UTF8Encoding(false));

        // The Russian report by the frame of the card. All numbers are substituted from the actual
        // readings of this run; the reference is not substituted instead of the actual answer.
        private static void WriteReport(string path, ArmResult a, ArmResult b, List<Row> journal,
            Dictionary<string, object?> metrics, Dictionary<string, object?> checks, CopyCheck copyCheck,
            Dictionary<string, object?> origin, int plannedUpdates, long peakWorkingSet,
            string hypothesis, bool identityOk)
        {
            var c = CultureInfo.InvariantCulture;
            string P(double v) => double.IsNaN(v) ? "не измерено" : (v * 100).ToString("0.#", c) + " %";
            string F(double v, int d = 4) => v.ToString("0." + new string('0', d), c);

            double examA = Accuracy(journal, "A", "экзамен");
            double examB = Accuracy(journal, "B", "экзамен");
            double ctrlA = Accuracy(journal, "A", "контроль уроков");
            double ctrlB = Accuracy(journal, "B", "контроль уроков");
            double coldA = Accuracy(journal, "A", "холодный");
            double coldB = Accuracy(journal, "B", "холодный");

            var gained = (List<string>)((Dictionary<string, object?>)metrics["приобретено_плечом_B"]!)["список"]!;
            var lost = (List<string>)((Dictionary<string, object?>)metrics["потеряно_плечом_B"]!)["список"]!;

            var sb = new StringBuilder();
            sb.AppendLine("# P73-PRIMARY-01: признак проекта во входе обучаемой сети возвращает выученный закон там, где входы двух проектов конфликтуют");
            sb.AppendLine();
            sb.AppendLine("Домен: оркестрация — порядок действий и разбор результата потока Unit/Flow (профиль проверки D08). Исполнитель: Opus 5, режим max (запрошено `requested_model=opus 5`, `requested_reasoning_effort=max`).");
            sb.AppendLine("Проверяющий: не выполнялась.");
            sb.AppendLine($"execution_status: COMPLETED.");
            sb.AppendLine($"learning_validity: VALID_FOR_NAMED_UNIT; единица — две копии `ProbeNeuralNetwork` с входным переходником из девяти координат, обучаемое состояние — таблица вложений 9x32, первый слой 32x32 и второй слой 6x32; raw before/after: `before.json`, `after.json` (отпечатки состояний: плечо A до `{a.StateHashBefore}`, после `{a.StateHashAfter}`; плечо B до `{b.StateHashBefore}`, после `{b.StateHashAfter}`).");
            sb.AppendLine($"hypothesis_status: {hypothesis}; все проверки тождества прошли: {(identityOk ? "да" : "НЕТ")}.");
            sb.AppendLine($"Источники: паспорт `P73-domain-conditioning.md` (отпечаток `{origin["паспорт_sha256"]}`), набор SEQ-CODE из `35-P-fixture-packs.md`, контракт `34-P-experiment-execution-contract.md`; исходный механизм `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` (вершина сервера, отпечаток `{origin["исходный_механизм_sha256_вершина_сервера"]}`), потребитель `35.ExperimentsV2/Experiments/E31ContinuousLoopV2.cs` (`{origin["потребитель_sha256_вершина_сервера"]}`); показания — `before.json`, `after.json`, `arms.json`, `metrics.json`, `predictions.json`, `status.json`, `build.log`, `run.log`, `journal.json`. Завершённых обновлений: плечо A {a.UpdateCount}, плечо B {b.UpdateCount}; ошибок сохранения нет; невыполненных плеч нет.");
            sb.AppendLine();

            sb.AppendLine("## Что меняли");
            sb.AppendLine();
            sb.AppendLine("Один фактор: попадает ли признак проекта **во вход обучаемой сети**. Исходный механизм — `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, метод `TrainStep(int currentToken, int nextToken)`; его потребитель `E31ContinuousLoopV2.Run` получает метку проекта от `DomainClassifier.AutoLabel(basename)` и **выбрасывает её** (`foreach (var (preds, _) in items)` в `TrainOnPairs`), то есть предсказатель обучается без всякого знания о проекте.");
            sb.AppendLine();
            sb.AppendLine("Урок записывается в веса сети шагом градиентного спуска, читает их тот же обычный потребитель — метод выбора ответа по наибольшему выходу. Продуктовые файлы не правились; обе копии механизма лежат внутри хоста опыта, как разрешает карточка.");
            sb.AppendLine();
            sb.AppendLine("- **Плечо A** — исходное поведение в переводе на новый вход: три координаты проекта всегда нулевые. Это карточное определение A для подслучая P73.1.");
            sb.AppendLine("- **Плечо B** — ровно одна правка: в этих трёх координатах стоит один горячий бит проекта.");
            sb.AppendLine();
            sb.AppendLine($"Входной переходник (карточка прямо разрешает «один новый input-adapter в H»): вход — вектор из девяти координат, 0..5 — один горячий бит текущего предиката, 6/7/8 — проект A, проект B, неизвестный проект. Таблица вложений стала матрицей 9x32, вложение считается как `emb[j] = сумма по k от x[k] * E[k,j]`, производная по таблице `dE[k,j] = x[k] * dEmb[j]`. Взвешенная сумма выбрана вместо склейки потому, что при одном горячем бите в первых шести координатах и нулях в последних трёх она даёт в точности `E[current]` — то же число, что исходный поиск строки по номеру токена; склейка потребовала бы другой формы модели и нарушила бы требование карточки об одинаковой форме. Порядок обновлений и дисциплина «все производные считаются на состоянии до шага» сохранены дословно, включая то, что таблица вложений обновляется последней.");
            sb.AppendLine();
            sb.AppendLine($"**Построчная сверка копий** (`arms.json`): в каждой копии {copyCheck.LinesA} строк, отличий {copyCheck.DiffCount}, и это ровно строки присвоения координат проекта:");
            sb.AppendLine();
            sb.AppendLine("| Строка в блоке | Плечо A | Плечо B |");
            sb.AppendLine("|---:|---|---|");
            foreach (var d in copyCheck.Diffs)
                sb.AppendLine($"| {d["номер_строки_в_блоке"]} | `{d["плечо_A"]}` | `{d["плечо_B"]}` |");
            sb.AppendLine();
            sb.AppendLine($"Отличий другого рода внутри блоков нет: {(copyCheck.OnlyProjectCoordinates ? "проверка пройдена" : "ПРОВЕРКА НЕ ПРОЙДЕНА, смотри `arms.json`")}. Вне сравниваемых блоков отличается только имя пространства имён (`P7301.ArmA` против `P7301.ArmB`) — это техническая необходимость двух копий в одной сборке; имя класса у копий одинаковое, форма, зёрна, порядок пар, число обновлений и выражение выбора ответа не переписаны.");
            sb.AppendLine();

            sb.AppendLine("## На чём проверяли");
            sb.AppendLine();
            sb.AppendLine("Словарь набора SEQ-CODE: 0=NULL_CHECK, 1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT.");
            sb.AppendLine();
            sb.AppendLine("Учебные файлы в зафиксированном порядке, переходы только между соседями внутри файла, всего 12 пар: f1 проект A `[0,1,0,1]`; f2 проект A `[2,3,2,3]`; f3 проект B `[0,3,0,3]`; f4 проект B `[4,5,4,5]`. Порядок предъявления пар одинаков в обоих плечах и не меняется между проходами.");
            sb.AppendLine();
            sb.AppendLine("Конфликт в наборе задан намеренно: текущий предикат NULL_CHECK (0) в проекте A законно ведёт к RETURN (1), а в проекте B — к SAVE (3); текущий SAVE (3) в проекте A ведёт к LOAD (2), а в проекте B — к NULL_CHECK (0). Без признака проекта у сети нет способа различить эти случаи.");
            sb.AppendLine();
            sb.AppendLine("Экзамен на непересекающихся файлах, эталон: (A,NULL_CHECK)→RETURN; (A,LOAD)→SAVE; (B,NULL_CHECK)→SAVE; (B,CALL)→AWAIT.");
            sb.AppendLine();
            sb.AppendLine($"Начальное состояние: веса созданы той же формулой и в том же порядке вызовов, что в исходнике (таблица вложений, затем первый слой, его сдвиги, второй слой, его сдвиги, из одного генератора с зерном 42). Форма одинакова у плеч: 9 входов, 32 скрытых, 6 выходов, шаг обучения 0,05.");
            sb.AppendLine();
            sb.AppendLine($"**Бюджет: запланировано и фактически.** Запланировано 200 проходов по 12 парам = {plannedUpdates} обновлений на плечо, {plannedUpdates * 2} всего; фактически плечо A {a.UpdateCount}, плечо B {b.UpdateCount}. Запланировано 40 вызовов предсказания (4 холодных, 8 экзаменационных, 24 контроля уроков, 4 на неизвестный проект); фактически {journal.Count}, по плечам {a.PredictCount} и {b.PredictCount}. Операций сверх бюджета нет: прогревов, повторов и обратного порядка плеч не выполнялось.");
            sb.AppendLine();

            sb.AppendLine("## Что получилось");
            sb.AppendLine();
            sb.AppendLine("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |");
            sb.AppendLine("|---|---:|---:|---:|---:|---|");
            sb.AppendLine($"| Точность на холодных конфликтных запросах, доля из 2 строк | {P(coldA)} | не измерено | {P(coldB)} | не измерено | холодные вызовы по бюджету сделаны только до обучения; это уровень случайности, не отказ |");
            sb.AppendLine($"| Точность экзамена, доля из 4 строк | не измерено | {P(examA)} | не измерено | {P(examB)} | {((examB - examA) >= 0 ? "+" : "")}{F((examB - examA) * 100, 1)} процентных пункта у плеча B |");
            sb.AppendLine($"| Точность контроля уроков, доля из 12 строк | не измерено | {P(ctrlA)} | не измерено | {P(ctrlB)} | {((ctrlB - ctrlA) >= 0 ? "+" : "")}{F((ctrlB - ctrlA) * 100, 1)} процентных пункта у плеча B |");
            sb.AppendLine($"| Ошибки экзамена по проекту A, строк | не измерено | {ErrCount(journal, "A", "экзамен", "A")} из 2 | не измерено | {ErrCount(journal, "B", "экзамен", "A")} из 2 | отдельный счёт по проектам |");
            sb.AppendLine($"| Ошибки экзамена по проекту B, строк | не измерено | {ErrCount(journal, "A", "экзамен", "B")} из 2 | не измерено | {ErrCount(journal, "B", "экзамен", "B")} из 2 | отдельный счёт по проектам |");
            sb.AppendLine($"| Ошибки контроля уроков по проекту A, строк | не измерено | {ErrCount(journal, "A", "контроль уроков", "A")} из 6 | не измерено | {ErrCount(journal, "B", "контроль уроков", "A")} из 6 | отдельный счёт по проектам |");
            sb.AppendLine($"| Ошибки контроля уроков по проекту B, строк | не измерено | {ErrCount(journal, "A", "контроль уроков", "B")} из 6 | не измерено | {ErrCount(journal, "B", "контроль уроков", "B")} из 6 | отдельный счёт по проектам |");
            sb.AppendLine($"| Средние потери обучения, последний проход | {F(a.EpochLoss.First())} | {F(a.EpochLoss.Last())} | {F(b.EpochLoss.First())} | {F(b.EpochLoss.Last())} | первый проход против последнего; потери сами по себе навыка не доказывают |");
            sb.AppendLine($"| Обновлений весов, штук на плечо | 0 | {a.UpdateCount} | 0 | {b.UpdateCount} | ровно по бюджету; превышение означало бы утечку экзамена в обучение |");
            sb.AppendLine($"| Время обучения, мс | не измерено | {F(a.TrainMs, 1)} | не измерено | {F(b.TrainMs, 1)} | разницу фактору не приписываем |");
            sb.AppendLine($"| Процессорное время обучения, мс | не измерено | {F(a.TrainCpuMs, 1)} | не измерено | {F(b.TrainCpuMs, 1)} | один порядок прогона, прогрев не контролируется |");
            sb.AppendLine($"| Выделено байт за обучение | не измерено | {a.AllocatedBytes} | не измерено | {b.AllocatedBytes} | разница {b.AllocatedBytes - a.AllocatedBytes} байт |");
            sb.AppendLine($"| Удержанная память процесса после обучения плеча, байт | не измерено | {a.RetainedBytes} | не измерено | {b.RetainedBytes} | показатель всего процесса, не отдельного плеча |");
            sb.AppendLine($"| Пик рабочего набора процесса, байт | не измерено | {peakWorkingSet} | не измерено | {peakWorkingSet} | один показатель на процесс, по плечам не делится |");
            sb.AppendLine($"| Размер сериализованного состояния, байт | {a.StateSizeBefore} | {a.StateSizeAfter} | {b.StateSizeBefore} | {b.StateSizeAfter} | форма одинакова, поэтому размер одинаков |");
            sb.AppendLine($"| Слои модели, всего / обучаемых | 3 / 3 | 3 / 3 | 3 / 3 | 3 / 3 | таблица вложений 9x32, первый слой 32x32 со сдвигами, второй слой 6x32 со сдвигами; параметров {a.InputSize * a.HiddenSize + a.HiddenSize * a.HiddenSize + a.HiddenSize + a.OutputSize * a.HiddenSize + a.OutputSize} на плечо |");
            sb.AppendLine($"| Уровни Unit/Flow и исполненная глубина | не применимо | не применимо | не применимо | не применимо | копия `ProbeNeuralNetwork` не реализует `ILogicalUnit`/`ILogicalFlow`/`ILogicalOrchestrator`; продуктовая иерархия в прогоне не участвует, D08 задаёт предметную тему, а не уровень иерархии |");
            sb.AppendLine();
            sb.AppendLine("**Потолок постоянного ответа.** Экзамен: 4 строки, самый частый эталон SAVE, он берёт 2 строки, то есть потолок 50 %. Контроль уроков: 12 строк, самый частый эталон SAVE, он берёт 4 строки, потолок 33,3 %. Результат выше этой доли нельзя объяснить одним постоянным ответом; результат на уровне потолка — можно.");
            sb.AppendLine();
            sb.AppendLine("**Стоимость реального учебного перехода.** Время обучения: A = " + F(a.TrainMs, 1) + " мс, B = " + F(b.TrainMs, 1) + " мс, B−A = " + F(b.TrainMs - a.TrainMs, 1) + " мс. Процессорное время: A = " + F(a.TrainCpuMs, 1) + " мс, B = " + F(b.TrainCpuMs, 1) + " мс, B−A = " + F(b.TrainCpuMs - a.TrainCpuMs, 1) + " мс. Выделения: A = " + a.AllocatedBytes + " байт, B = " + b.AllocatedBytes + " байт, B−A = " + (b.AllocatedBytes - a.AllocatedBytes) + " байт.");
            sb.AppendLine();

            sb.AppendLine("### Направление ничьей в плече A");
            sb.AppendLine();
            sb.AppendLine("Это ключевое наблюдение опыта. В плече A вход на конфликтный предикат тождествен для обоих проектов, поэтому ответ может быть только один, и сеть вынуждена выбрать одну из двух законных целей. Правило выбора — собственное правило сети (наибольший выход), словарное «при ничьей побеждает первый» ей не навязывалось.");
            sb.AppendLine();
            sb.AppendLine("| Этап | Проект в запросе | Текущий предикат | Эталон | Фактический ответ | Совпадение | Выходы по классам |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var r in journal.Where(x => x.Плечо == "A" && (x.НомерТекущегоПредиката == 0 || x.НомерТекущегоПредиката == 3) && x.Этап != "холодный"))
                sb.AppendLine($"| {r.Этап} | {r.Проект} | {r.ТекущийПредикат} | {r.Эталон} | {r.ФактическийОтвет} | {r.Совпадение} | {LogitsText(r)} |");
            sb.AppendLine();

            sb.AppendLine("### Построчный журнал всех вызовов предсказания");
            sb.AppendLine();
            sb.AppendLine($"Всего строк: {journal.Count}. Совпадение вычислено как равенство номера фактического ответа номеру эталона; у неизвестного проекта эталон не задан, поэтому совпадение «не применимо». Полные значения без округления — в `predictions.json`.");
            sb.AppendLine();
            sb.AppendLine("| № | Плечо | Этап | Проект | Текущий предикат | Эталон | Фактический ответ | Совпадение | Выходы по классам (NULL_CHECK, RETURN, LOAD, SAVE, CALL, AWAIT) |");
            sb.AppendLine("|---:|---|---|---|---|---|---|---|---|");
            foreach (var r in journal)
                sb.AppendLine($"| {r.Номер} | {r.Плечо} | {r.Этап} | {r.Проект} | {r.ТекущийПредикат} | {r.Эталон} | {r.ФактическийОтвет} | {r.Совпадение} | {LogitsText(r)} |");
            sb.AppendLine();

            sb.AppendLine("### Проверки тождества");
            sb.AppendLine();
            sb.AppendLine("| Проверка | Фактический результат |");
            sb.AppendLine("|---|---|");
            var ch7 = (Dictionary<string, object?>)checks["7_начальные_веса_плеч_тождественны"]!;
            sb.AppendLine($"| Отпечаток состояния до обучения у плеч A и B совпадает | {YesNo(ch7["совпали"])}: `{ch7["отпечаток_A_до"]}` и `{ch7["отпечаток_B_до"]}` |");
            var ch6 = (Dictionary<string, object?>)checks["6_обновлений_по_плечам"]!;
            sb.AppendLine($"| Сумма счётчиков обновлений равна {plannedUpdates} на плечо | {YesNo(ch6["совпало"])}: плечо A {ch6["фактически_плечо_A"]}, плечо B {ch6["фактически_плечо_B"]}. Превышения нет, значит экзаменационные данные в обучение не попадали |");
            var ch8 = (Dictionary<string, object?>)checks["8_необученные_строки_таблицы_вложений"]!;
            sb.AppendLine($"| Строка вложения неизвестного проекта в плече B после обучения равна начальной | {YesNo(ch8["плечо_B_строка_8_не_изменилась"])} (сверено побитово) |");
            sb.AppendLine($"| Строки проектов A и B в плече B обучались | проект A: {YesNo(ch8["плечо_B_строка_6_проект_A_изменилась"])}; проект B: {YesNo(ch8["плечо_B_строка_7_проект_B_изменилась"])} |");
            sb.AppendLine($"| Все три строки координат проекта в плече A не менялись | {YesNo(ch8["плечо_A_строки_6_7_8_не_изменились"])} — координата входа всегда ноль, градиент ровно нулевой |");
            var ch9 = (Dictionary<string, object?>)checks["9_плечо_A_неизвестный_проект_равен_обычному"]!;
            foreach (var row in (List<Dictionary<string, object?>>)ch9["строки"]!)
                sb.AppendLine($"| Ответ плеча A на неизвестный проект при текущем {row["текущий_предикат"]} совпадает с обычным ответом | {YesNo(row["все_ответы_совпали"])}, выходы побитово: {YesNo(row["выходы_побитово_совпали"])}; ответ `{row["ответ_на_неизвестный_проект"]}` |");
            sb.AppendLine($"| Построчная сверка копий: отличия только в присвоении координат проекта | {YesNo(copyCheck.OnlyProjectCoordinates)}, отличий {copyCheck.DiffCount} |");
            sb.AppendLine($"| Состояния плеч после обучения различны | {YesNo(a.StateHashAfter != b.StateHashAfter)} — обучение действительно шло по-разному |");
            sb.AppendLine();

            sb.AppendLine("## Выигрыши и ухудшения");
            sb.AppendLine();
            sb.AppendLine($"**Приобретено плечом B: {gained.Count} строк.**");
            if (gained.Count == 0) sb.AppendLine();
            else { sb.AppendLine(); foreach (var g in gained) sb.AppendLine("- " + g); sb.AppendLine(); }
            sb.AppendLine($"**Потеряно плечом B: {lost.Count} строк.**");
            if (lost.Count == 0) sb.AppendLine();
            else { sb.AppendLine(); foreach (var l in lost) sb.AppendLine("- " + l); sb.AppendLine(); }
            sb.AppendLine($"Ресурсы, измеренные рядом: выделения за обучение изменились на {b.AllocatedBytes - a.AllocatedBytes} байт, время — на {F(b.TrainMs - a.TrainMs, 1)} мс. Разницу во времени фактору не приписываем: один порядок прогона, прогрев не контролируется, повторных прогонов для усреднения бюджетом не предусмотрено. Размер состояния и число слоёв у плеч одинаковы, поэтому по этим осям ни выигрыша, ни ухудшения нет.");
            sb.AppendLine();

            sb.AppendLine("## Граница вывода и кандидат изменения");
            sb.AppendLine();
            sb.AppendLine("**Чего этот опыт НЕ доказывает.**");
            sb.AppendLine();
            sb.AppendLine("- Это **не обобщение на невиданный вход**. Экзаменационные файлы непересекающиеся, но типизированные входы тождественны учебным: тот же номер предиката и тот же номер проекта. Правильное название результата — возврат выученного закона при столкновении входов двух проектов.");
            sb.AppendLine("- **В механизме нет отказа.** Необученная сеть всегда что-то отвечает, именованного отказа у неё нет. Поэтому ноль верных до обучения — это уровень случайности, а не отказ, и ошибочное принятие чужой области этим опытом не измеряется: отказ не предписан ни одному плечу. Измеримо только то, что строка неизвестного проекта не обучалась, и что в плече A запрос с неизвестным проектом даёт побитово тот же ответ, что обычный запрос.");
            sb.AppendLine("- Плечо A вычисляет то же, что исходный механизм, но **поток случайных чисел при создании весов** у матрицы 9x32 иной, чем у матрицы 6x32 в продукте (288 обращений к генератору против 192 до начала первого слоя). Значит абсолютные числа плеча A — не числа продукта; измерением является разница плеча B против плеча A.");
            sb.AppendLine("- Уровни Unit/Flow не измерены по существу: механизм не включён в продуктовую иерархию. Домен D08 задаёт предметную тему обучения, а не уровень иерархии.");
            sb.AppendLine("- Одна точка запуска на плечо; шум времени и влияние разогрева не контролировались.");
            sb.AppendLine();
            sb.AppendLine("**Точный исходный метод и предлагаемый кандидат изменения** (решение за Любой; основной код автоматически не меняется).");
            sb.AppendLine();
            sb.AppendLine("- Исходный метод: `ProbeNeuralNetwork.TrainStep(int currentToken, int nextToken)` в `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`; место потери признака проекта — `E31ContinuousLoopV2.TrainOnPairs`, строка `foreach (var (preds, _) in items)`: метка проекта, уже посчитанная `DomainClassifier.AutoLabel`, отбрасывается подчёркиванием.");
            sb.AppendLine("- Предлагаемый diff: заменить вход «номер токена» на вектор признаков с явно зафиксированным числом координат и кодировкой (`vocabSize` горячих координат предиката плюс фиксированное число координат контекста, включая отдельную координату неизвестного контекста), считать вложение взвешенной суммой `emb[j] = сумма по k от x[k] * E[k,j]` и обновлять таблицу как `dE[k,j] = x[k] * dEmb[j]`; в потребителе передавать метку проекта в `TrainStep` вместо её отбрасывания. Сигнатура исходного метода при этом меняется, поэтому перенос требует согласования со всеми его вызывающими местами — это отдельная работа, а не часть опыта.");
            sb.AppendLine();
            sb.AppendLine("Новых запусков ради составления этого отчёта не делалось. Команды системы контроля версий не выполнялись: ни добавления, ни коммита, ни отправки, ни переключения ветки. Продуктовый код, продуктовые тесты, другие опыты и их результаты не менялись.");
            sb.AppendLine();

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string YesNo(object? v) => v is bool b ? (b ? "да" : "НЕТ") : "не измерено";

        private static int ErrCount(List<Row> journal, string arm, string stage, string project)
            => journal.Count(r => r.Плечо == arm && r.Этап == stage && r.Проект == project
                                  && r.НомерЭталона.HasValue && r.Совпадение == "нет");

        private static string LogitsText(Row r)
        {
            var c = CultureInfo.InvariantCulture;
            return string.Join(", ", Vocab.Select(v => r.ВыходыПоКлассам[v].ToString("0.0000", c)));
        }
    }
}
