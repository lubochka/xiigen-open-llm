// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;

namespace TensorCore.Layers;

// Trainable neural network parameter — a tensor whose gradient is always computed.
// Analogous to torch.nn.Parameter.
public sealed class Parameter
{
    // Numeric parameter values (neural network weights)
    public Tensor Value { get; }

    // Always set RequiresGrad = true — a parameter is trainable by definition
    public Parameter(Tensor initialValue)
    {
        Value = initialValue;
        Value.RequiresGrad = true;
    }

    // Parameter gradient — populated during backward()
    public Tensor? Grad => Value.Grad;

    // Clear the gradient before a new iteration
    public void ZeroGrad() => Value.ZeroGrad();
}
