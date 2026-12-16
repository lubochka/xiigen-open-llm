// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;
using TensorCore.Layers;

namespace TransformerModel.Layers;

// Rotary position embedding for tensors shaped [batch, heads, sequence, dimension].
public class RotaryEmbedding : Module
{
    private readonly int _dim;
    private readonly float _theta;

    // THE FACTOR OF EXPERIMENT ROPE-TRAIN-TABLE-01: the switch acts only in this
    // experimental build. Arm A leaves it off, arm B switches it on
    // right before the measured training.
    internal static bool ExperimentReuseTrainingTables;

    // The counters of the mechanism: how many times the tables were really built and how many times
    // they were reused in the training calls already performed.
    internal static int TrainingFrequencyBuilds;
    internal static int TrainingFrequencyReuses;
    internal static long TrainingFrequencyRetainedFloats;

    // One record per instance: the length of the sequence and the pair of tables for it.
    private int _cachedTrainingSeqLen;
    private Tensor? _cachedTrainingCos;
    private Tensor? _cachedTrainingSin;

    public RotaryEmbedding(int dim, float theta)
    {
        _dim = dim;
        _theta = theta;
    }

    public (Tensor cos, Tensor sin) GetFrequencies(int seqLen)
        => GetFrequencies(seqLen, CancellationToken.None);

    public (Tensor cos, Tensor sin) GetFrequencies(
        int seqLen,
        CancellationToken cancellationToken)
        => GetFrequencies(seqLen, positionOffset: 0, cancellationToken);

    // Generates RoPE frequencies for absolute positions [positionOffset, positionOffset + seqLen).
    public (Tensor cos, Tensor sin) GetFrequencies(
        int seqLen,
        int positionOffset,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (seqLen <= 0)
            throw new ArgumentOutOfRangeException(nameof(seqLen), "Sequence length must be positive.");
        if (positionOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(positionOffset), "Position offset must be non-negative.");
        if ((long)positionOffset + seqLen - 1 > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(positionOffset),
                "The final absolute position must fit in Int32.");
        }

        int half = _dim / 2;
        var frequencyData = new float[half];
        for (int index = 0; index < half; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            frequencyData[index] = 1f / MathF.Pow(_theta, 2f * index / _dim);
        }

        var frequencies = new Tensor(frequencyData, new TensorShape(half));
        var positionData = new float[seqLen];
        for (int index = 0; index < seqLen; index++)
        {
            if ((index & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            positionData[index] = checked(positionOffset + index);
        }
        var positions = new Tensor(positionData, new TensorShape(seqLen));

        var outer = TensorOps.OuterProduct(positions, frequencies, cancellationToken);
        return (
            TensorOps.Cos(outer, cancellationToken),
            TensorOps.Sin(outer, cancellationToken));
    }

    // THE FACTOR OF THE EXPERIMENT: the frequencies for the training pass. The narrow area is a positive length
    // not greater than 64 and a zero offset; everything else goes by the former public path with its
    // original check of the length. The tables are not changed in place: with another length
    // a new pair is created, so the current backward pass reads the ones captured earlier.
    internal (Tensor cos, Tensor sin) GetTrainingFrequencies(
        int seqLen,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ExperimentReuseTrainingTables || seqLen <= 0 || seqLen > 64)
        {
            var plain = GetFrequencies(seqLen, cancellationToken);
            TrainingFrequencyBuilds++;
            return plain;
        }

        if (_cachedTrainingCos is not null && _cachedTrainingSin is not null &&
            _cachedTrainingSeqLen == seqLen)
        {
            TrainingFrequencyReuses++;
            return (_cachedTrainingCos, _cachedTrainingSin);
        }

        var built = GetFrequencies(seqLen, cancellationToken);
        _cachedTrainingSeqLen = seqLen;
        _cachedTrainingCos = built.cos;
        _cachedTrainingSin = built.sin;
        TrainingFrequencyBuilds++;
        TrainingFrequencyRetainedFloats = built.cos.Data.Length + built.sin.Data.Length;
        return built;
    }

    public static Tensor Apply(Tensor x, Tensor cos, Tensor sin)
        => Apply(x, cos, sin, CancellationToken.None);

    public static Tensor Apply(
        Tensor x,
        Tensor cos,
        Tensor sin,
        CancellationToken cancellationToken)
        => TensorOps.ApplyRotaryEmbedding(x, cos, sin, cancellationToken);
}
