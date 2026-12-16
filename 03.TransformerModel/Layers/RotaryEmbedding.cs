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

    // Narrow band for the training-pass tables: only windows of 1..64 positions
    // are eligible to reuse a stored pair, every other length is left alone.
    private const int MaxCachedTrainingSeqLen = 64;

    // One immutable entry: the window length a pair of tables was built for, plus
    // those tables. A different length produces a new record instead of editing
    // this one, so a graph that already took a pair keeps reading its own numbers.
    private sealed record TrainingFrequencyTable(int SeqLen, Tensor Cos, Tensor Sin);

    // Guards publication of the single entry, so a reader sees either a fully
    // written record or none at all, never one half-filled.
    private readonly object _trainingTableLock = new();

    // The current entry; null until the first training call inside the narrow band.
    private TrainingFrequencyTable? _trainingTable;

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

    // Frequencies for the training pass, reusing the tables when they already match.
    // What a table contains is decided by exactly four values: the window length, the
    // position offset, _theta and _dim. The offset is always zero here because this
    // method delegates to the offset-free overload, and _theta and _dim are readonly
    // for the life of the instance, so the window length is the only value left to
    // key the stored entry on. Internal on purpose: the stored tensors stay inside
    // this assembly and are never handed out through the public surface.
    internal (Tensor cos, Tensor sin) GetTrainingFrequencies(
        int seqLen,
        CancellationToken cancellationToken)
    {
        // Answer a cancellation before either reading or building a table.
        cancellationToken.ThrowIfCancellationRequested();

        // Lengths outside the narrow band keep the previous behaviour exactly, down to
        // the ArgumentOutOfRangeException a non-positive length raises, and they neither
        // read nor disturb the stored entry.
        if (seqLen <= 0 || seqLen > MaxCachedTrainingSeqLen)
            return GetFrequencies(seqLen, cancellationToken);

        // Look up and publish inside one lock, so the entry a caller reads is whole.
        lock (_trainingTableLock)
        {
            // Read the entry once; a local copy keeps the two checks below consistent.
            var cached = _trainingTable;

            // Reuse only when the stored pair was built for this very window length.
            if (cached is not null && cached.SeqLen == seqLen)
                return (cached.Cos, cached.Sin);

            // Any other length builds a fresh pair through the unchanged public path.
            var built = GetFrequencies(seqLen, cancellationToken);

            // Publish the new record whole; the previous one is dropped rather than
            // overwritten, so an in-flight backward still reads the tables it captured.
            _trainingTable = new TrainingFrequencyTable(seqLen, built.cos, built.sin);

            // Hand back the pair that was just stored, so the next equal-length call
            // finds it instead of building again.
            return built;
        }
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
