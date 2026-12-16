// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Layers;

namespace TrainingLoop.Optimizers;

// Opaque in-memory snapshot for a single AdamW instance. It is deliberately
// bound to the optimizer that created it, so it cannot become a hidden import
// from disk or transfer of accumulated gradient estimates to another optimizer
// with different settings.
public sealed class AdamWStateSnapshot
{
    internal AdamWStateSnapshot(
        AdamW owner,
        int step,
        IReadOnlyList<AdamWParameterStateSnapshot> entries)
    {
        Owner = owner;
        Step = step;
        Entries = entries.ToArray();
    }

    internal AdamW Owner { get; }

    internal int Step { get; }

    internal IReadOnlyList<AdamWParameterStateSnapshot> Entries { get; }
}

internal sealed record AdamWParameterStateSnapshot(
    Parameter Parameter,
    float[] FirstMoment,
    float[] SecondMoment);

// Prepared restoration state already contains separate copies of the arrays
// of accumulated gradient estimates and a replacement dictionary. Applying it is a one-time
// operation on the same optimizer.
public sealed class AdamWPreparedState
{
    private bool _consumed;

    internal AdamWPreparedState(
        AdamW owner,
        int step,
        Dictionary<Parameter, (float[] m, float[] v)> state)
    {
        Owner = owner;
        Step = step;
        State = state;
    }

    private AdamW Owner { get; }

    private int Step { get; }

    private Dictionary<Parameter, (float[] m, float[] v)> State { get; }

    internal (int Step, Dictionary<Parameter, (float[] m, float[] v)> State)
        Consume(AdamW owner)
    {
        if (!ReferenceEquals(Owner, owner))
            throw new InvalidOperationException("ADAMW_PREPARED_STATE_OWNER_MISMATCH");
        if (_consumed)
            throw new InvalidOperationException("ADAMW_PREPARED_STATE_ALREADY_APPLIED");

        _consumed = true;
        return (Step, State);
    }
}
