// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;
using TensorCore.Init;

namespace TensorCore.Layers;

// Linear layer: output = input @ weight^T + bias.
// Analogous to torch.nn.Linear.
public class Linear : Module
{
    // Weight matrix [outFeatures, inFeatures]; transposed during multiplication
    public Parameter Weight { get; }

    // Bias vector [outFeatures]; null if useBias=false
    public Parameter? Bias { get; }

    public int InFeatures  { get; }
    public int OutFeatures { get; }

    // FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md, from experiment
    // FTR01. Holds the frozen-base scope that admitted this layer, and only while
    // that scope is open; at every other moment it is null, which is this layer's
    // original behaviour.
    private FrozenLinearTransposeScope? _frozenTransposeScope;

    // A scope admits this layer when it opens.
    internal void AttachFrozenTransposeScope(FrozenLinearTransposeScope scope)
        => _frozenTransposeScope = scope;

    // A scope releases this layer when it closes. The release is conditional so a
    // closing scope can never detach a scope that is not its own.
    internal void DetachFrozenTransposeScope(FrozenLinearTransposeScope scope)
    {
        if (ReferenceEquals(_frozenTransposeScope, scope))
            _frozenTransposeScope = null;
    }

    public Linear(int inFeatures, int outFeatures, bool useBias = true)
    {
        InFeatures  = inFeatures;
        OutFeatures = outFeatures;

        // Kaiming Uniform — standard initialization for networks with ReLU
        var weightData = Initializers.KaimingUniform(outFeatures, inFeatures);
        Weight = new Parameter(new Tensor(weightData, new TensorShape(outFeatures, inFeatures)));
        RegisterParameter("weight", Weight);

        if (useBias)
        {
            Bias = new Parameter(new Tensor(new float[outFeatures], new TensorShape(outFeatures)));
            RegisterParameter("bias", Bias);
        }
    }

    // Forward pass: [..., inFeatures] → [..., outFeatures]
    public Tensor Forward(Tensor input)
        => Forward(input, CancellationToken.None);

    public Tensor Forward(Tensor input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // input @ weight^T: the weight is transposed from [out, in] → [in, out].
        // Inside a frozen-base scope that admitted this layer, the transpose of an
        // unchanged matrix is materialised once and that one detached copy is read
        // again here. With no scope open, or for any matrix the scope refuses, the
        // matrix is transposed on this pass exactly as it was before.
        var weightT = _frozenTransposeScope?.TryGetFrozenTranspose(this, cancellationToken)
                      ?? TensorOps.Transpose(Weight.Value, 0, 1, cancellationToken);
        var output  = TensorOps.MatMul(input, weightT, cancellationToken);

        if (Bias != null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Expand bias for broadcast addition
            var biasExpanded = ExpandBias(Bias.Value, output.Shape, cancellationToken);
            output = TensorOps.Add(output, biasExpanded, cancellationToken);
        }

        return output;
    }

    // Repeat the [outFeatures] vector across all batch/seq positions
    private static Tensor ExpandBias(
        Tensor bias,
        TensorShape outputShape,
        CancellationToken cancellationToken)
    {
        var data    = new float[outputShape.TotalElements];
        int outSize = outputShape.Dimensions[^1];

        // Number of repetitions = all dimensions except the last
        int repeats = outputShape.TotalElements / outSize;

        for (int r = 0; r < repeats; r++)
        for (int o = 0; o < outSize; o++)
        {
            if ((o & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            data[r * outSize + o] = bias.Data[o];
        }

        var expanded = new Tensor(data, outputShape, bias.RequiresGrad);
        if (bias.RequiresGrad)
        {
            expanded.Children.Add(bias);
            expanded.BackwardFunc = () =>
            {
                if (!bias.RequiresGrad) return;

                var gradient = new float[bias.Data.Length];
                for (int r = 0; r < repeats; r++)
                for (int o = 0; o < outSize; o++)
                    gradient[o] += expanded.Grad!.Data[r * outSize + o];

                TensorOps.AccumulateGrad(bias, new Tensor(gradient, bias.Shape));
            };
        }

        return expanded;
    }
}
