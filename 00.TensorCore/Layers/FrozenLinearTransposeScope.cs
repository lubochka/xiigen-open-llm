// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;

namespace TensorCore.Layers;

// FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md, from experiment FTR01
// (Frozen Transpose Retrained 01, the repeat that qualified this candidate).
//
// A linear layer multiplies its input by the transpose of its own weight matrix.
// While the matrix cannot change, that transpose is the same numbers on every
// pass, so this scope materialises it once per matrix and the layer reads that
// one detached copy again on the passes that follow.
//
// The scope exists because "cannot change" is not a property the matrix carries.
// RequiresGrad=false only forbids a gradient for it; it does not forbid a
// checkpoint load, an adapter mutation, or a raw write through the public data
// array. Reuse is therefore granted only for the span of one explicit scope,
// opened by a caller that owns the model exclusively, and only for the matrices
// that were already frozen when the scope opened. Outside a scope, and for every
// trainable matrix, the layer transposes exactly as it did before this file.
internal sealed class FrozenLinearTransposeScope : IDisposable
{
    // One published transpose together with the exact facts the matrix had when
    // that copy was taken. The sizes are kept as separate numbers rather than as
    // the shape's own arrays, because those arrays are publicly reachable and
    // could be rewritten in place without the shape object itself changing.
    private sealed class FrozenTransposeEntry
    {
        internal FrozenTransposeEntry(
            Tensor transposed,
            Tensor sourceValue,
            float[] sourceData,
            int rows,
            int columns,
            int rowStride,
            int columnStride)
        {
            // The detached transpose that the layer reads instead of transposing.
            Transposed = transposed;
            // The weight tensor this copy was taken from, remembered by identity.
            SourceValue = sourceValue;
            // The storage array this copy was read from, remembered by identity.
            SourceData = sourceData;
            // First matrix size, held as our own number.
            Rows = rows;
            // Second matrix size, held as our own number.
            Columns = columns;
            // Distance between two rows in storage, held as our own number.
            RowStride = rowStride;
            // Distance between two columns in storage, held as our own number.
            ColumnStride = columnStride;
        }

        internal Tensor Transposed { get; }
        internal Tensor SourceValue { get; }
        internal float[] SourceData { get; }
        internal int Rows { get; }
        internal int Columns { get; }
        internal int RowStride { get; }
        internal int ColumnStride { get; }
    }

    // The matrices this scope may serve at all: exactly those that were frozen,
    // two-dimensional and plainly laid out at the moment the scope opened. Linear
    // does not override equality, so this set compares layers by object identity.
    private readonly HashSet<Linear> _allowed = [];

    // The published transposes, at most one per admitted layer, built on first use.
    private readonly Dictionary<Linear, FrozenTransposeEntry> _entries = [];

    // A closed scope serves nothing, and closing twice must stay harmless.
    private bool _disposed;

    // Only Open builds a scope, so no caller can hold an unattached one.
    private FrozenLinearTransposeScope()
    {
    }

    // Opens a scope over the layers the caller names. Admission is decided here,
    // once, so a matrix that is trainable now can never start being reused later
    // inside this same scope.
    internal static FrozenLinearTransposeScope Open(IEnumerable<Linear> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var scope = new FrozenLinearTransposeScope();
        foreach (var candidate in candidates)
        {
            // A missing entry in the caller's list is not a layer to admit.
            if (candidate is null)
                continue;
            // Only a frozen, plainly laid out matrix may ever be reused.
            if (!IsCacheableFrozenMatrix(candidate.Weight.Value))
                continue;
            // The same layer can be reached by more than one path; admit it once.
            if (!scope._allowed.Add(candidate))
                continue;
            // From here on this layer asks the scope before transposing again.
            candidate.AttachFrozenTransposeScope(scope);
        }

        return scope;
    }

    // The question the layer asks on every pass: "is there a transpose of this
    // exact frozen matrix that I may read again?" A null answer means "transpose
    // it yourself", which is precisely the behaviour the layer had before.
    internal Tensor? TryGetFrozenTranspose(Linear linear, CancellationToken cancellationToken)
    {
        // Cancellation is answered before any work, as the ordinary path does.
        cancellationToken.ThrowIfCancellationRequested();

        // A closed scope answers nothing; the layer then transposes freshly.
        if (_disposed)
            return null;

        // Only the layers admitted at opening time may be served from memory.
        if (!_allowed.Contains(linear))
            return null;

        var weight = linear.Weight.Value;

        // A matrix that was made trainable again is about to have its numbers
        // moved by an optimizer, so the remembered copy is dropped right here and
        // this layer goes back to transposing on every pass.
        if (weight.RequiresGrad)
        {
            _entries.Remove(linear);
            return null;
        }

        if (_entries.TryGetValue(linear, out var entry))
        {
            // A remembered copy is served only while the matrix it was taken from
            // is still the very same tensor, still the very same storage array and
            // still the very same sizes. Equal total length would not prove equal
            // shape, so the two sizes and the two strides are compared one by one.
            if (ReferenceEquals(entry.SourceValue, weight)
                && ReferenceEquals(entry.SourceData, weight.Data)
                && MatchesStamp(entry, weight.Shape))
            {
                return entry.Transposed;
            }

            // Anything else is a different matrix than the one remembered, so the
            // stale copy is forgotten and a fresh transpose is built below.
            _entries.Remove(linear);
        }

        // A matrix that stopped being a plain frozen matrix keeps the old path
        // rather than having its storage reinterpreted here.
        if (!IsCacheableFrozenMatrix(weight))
            return null;

        // The copy is made by the ordinary operation, so a malformed shape still
        // raises exactly the error it raised before, and a cancellation in the
        // middle of the work leaves this scope with no entry for this layer.
        var transposed = TensorOps.Transpose(weight, 0, 1, cancellationToken);

        // Publication happens only after the copy is fully built, together with
        // the facts it was read from, copied out as plain numbers.
        _entries[linear] = new FrozenTransposeEntry(
            transposed,
            weight,
            weight.Data,
            weight.Shape.Dimensions[0],
            weight.Shape.Dimensions[1],
            weight.Shape.Strides[0],
            weight.Shape.Strides[1]);

        return transposed;
    }

    // True only for a matrix this scope is allowed to remember at all.
    private static bool IsCacheableFrozenMatrix(Tensor weight)
    {
        // A trainable matrix is going to change, so it is never remembered.
        if (weight.RequiresGrad)
            return false;

        var shape = weight.Shape;

        // Only a plain matrix is covered; that is the case the experiment measured.
        if (shape.Rank != 2)
            return false;

        // The transpose reads the storage as plain row-major, so any other layout
        // stays on the old path instead of being reinterpreted by this scope.
        if (shape.Strides[1] != 1)
            return false;
        if (shape.Strides[0] != shape.Dimensions[1])
            return false;

        // The storage must hold exactly the matrix, with nothing before or after
        // it. The product is widened first so large sizes cannot wrap around.
        if (weight.Data.Length != (long)shape.Dimensions[0] * shape.Dimensions[1])
            return false;

        return true;
    }

    // Compares the sizes the copy was taken under with the sizes the matrix shows
    // now, which catches a shape rewritten in place behind the scope's back.
    private static bool MatchesStamp(FrozenTransposeEntry entry, TensorShape shape)
        => shape.Rank == 2
           && shape.Dimensions[0] == entry.Rows
           && shape.Dimensions[1] == entry.Columns
           && shape.Strides[0] == entry.RowStride
           && shape.Strides[1] == entry.ColumnStride;

    // Closes the scope: every admitted layer goes back to transposing on every
    // pass, and the next scope starts with nothing remembered.
    public void Dispose()
    {
        // Closing an already closed scope changes nothing.
        if (_disposed)
            return;
        _disposed = true;

        // Each layer stops asking this scope. The release is conditional inside
        // the layer, so this scope can never detach a different one.
        foreach (var linear in _allowed)
            linear.DetachFrozenTransposeScope(this);
        _allowed.Clear();

        // Only our own references are dropped here. A transpose already handed to
        // a graph that has not run its backward pass yet keeps its numbers: the
        // storage is never cleared, reused as scratch, or returned to any pool.
        _entries.Clear();
    }
}
