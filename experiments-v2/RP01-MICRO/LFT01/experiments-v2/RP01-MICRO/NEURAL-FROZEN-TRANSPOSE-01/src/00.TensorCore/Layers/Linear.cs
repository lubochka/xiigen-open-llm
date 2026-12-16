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
    // EXPERIMENT ONLY. Lifetime: one immutable base after initial load; no restore.
    public static bool ExperimentReuseFrozenTranspose { get; set; }
    public static long ExperimentCacheHits { get; private set; }
    public static long ExperimentCacheMisses { get; private set; }
    public static long ExperimentCachedFloats { get; private set; }
    private Tensor? _experimentFrozenTranspose;

    private Tensor GetExperimentFrozenTranspose(CancellationToken cancellationToken)
    {
        if (_experimentFrozenTranspose is not null)
        {
            ExperimentCacheHits++;
            return _experimentFrozenTranspose;
        }
        var value = TensorOps.Transpose(Weight.Value, 0, 1, cancellationToken);
        _experimentFrozenTranspose = value;
        ExperimentCacheMisses++;
        ExperimentCachedFloats += value.Data.LongLength;
        return value;
    }

    // Weight matrix [outFeatures, inFeatures]; transposed during multiplication
    public Parameter Weight { get; }

    // Bias vector [outFeatures]; null if useBias=false
    public Parameter? Bias { get; }

    public int InFeatures  { get; }
    public int OutFeatures { get; }

    public Linear(int inFeatures, int outFeatures, bool useBias = true)
    {
        InFeatures  = inFeatures;
        OutFeatures = outFeatures;

        // Kaiming Uniform — the standard initialization for ReLU networks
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
        // input @ weight^T: the weight is transposed from [out, in] → [in, out]
        var weightT = ExperimentReuseFrozenTranspose && !Weight.Value.RequiresGrad
            ? GetExperimentFrozenTranspose(cancellationToken)
            : TensorOps.Transpose(Weight.Value, 0, 1, cancellationToken);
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

    // Repeat the vector [outFeatures] across all batch/seq positions
    private static Tensor ExpandBias(
        Tensor bias,
        TensorShape outputShape,
        CancellationToken cancellationToken)
    {
        var data    = new float[outputShape.TotalElements];
        int outSize = outputShape.Dimensions[^1];

        // Number of repeats = all dimensions except the last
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
