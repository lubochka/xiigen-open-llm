// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TensorCore.Core;

// Multidimensional float array with automatic differentiation support.
// Analogous to torch.Tensor. Stores data, shape, gradient, and the computation graph.
public sealed class Tensor
{
    public TensorStorage Storage { get; }
    public TensorShape   Shape   { get; }

    // Convenient access to the flat data array
    public float[] Data => Storage.Data;

    // true for trainable parameters — backward computes Grad
    public bool RequiresGrad { get; set; }

    // Accumulated gradient (same shape as the tensor); null before the first backward
    public Tensor? Grad { get; set; }

    // Backward function; null for leaf tensors
    internal Action? BackwardFunc { get; set; }

    // Input tensors in the computation graph (needed for topological sorting)
    internal List<Tensor> Children { get; } = new();

    // Zero tensor of the specified shape
    public Tensor(TensorShape shape, bool requiresGrad = false)
    {
        Shape        = shape;
        Storage      = new TensorStorage(shape.TotalElements);
        RequiresGrad = requiresGrad;
    }

    // Tensor from an existing array — the data is copied internally
    public Tensor(float[] data, TensorShape shape, bool requiresGrad = false)
    {
        if (data.Length != shape.TotalElements)
            throw new ArgumentException(
                $"Размер данных {data.Length} не совпадает с формой {shape}");
        Shape        = shape;
        Storage      = new TensorStorage(data);
        RequiresGrad = requiresGrad;
    }

    // Access by multidimensional indices: tensor[2, 3]
    public float this[params int[] indices]
    {
        get => Data[Shape.FlatIndex(indices)];
        set => Data[Shape.FlatIndex(indices)] = value;
    }

    // Clear the accumulated gradient before a new training iteration
    public void ZeroGrad()
    {
        if (Grad != null)
            Array.Clear(Grad.Data, 0, Grad.Data.Length);
    }

    // Start gradient backpropagation from this node
    public void Backward()
    {
        // Initial gradient of the output tensor = 1 (dLoss/dLoss = 1)
        Grad = TensorOps.OnesLike(this);

        // Traverse the graph from the output to the inputs
        foreach (var node in TopologicalSort())
            node.BackwardFunc?.Invoke();
    }

    // DFS topological sort — consumers first, then producers
    private List<Tensor> TopologicalSort()
    {
        var sorted  = new List<Tensor>();
        var visited = new HashSet<Tensor>(ReferenceEqualityComparer.Instance);

        void Visit(Tensor node)
        {
            if (visited.Contains(node)) return;
            visited.Add(node);
            foreach (var child in node.Children)
                Visit(child);
            sorted.Add(node);
        }

        Visit(this);
        sorted.Reverse();
        return sorted;
    }

    public void Backward(Tensor initialGradient)
    {
        if (!initialGradient.Shape.Dimensions.SequenceEqual(Shape.Dimensions))
            throw new ArgumentException("Initial gradient shape must match tensor shape.", nameof(initialGradient));

        // FIX-IGC transfer, plan 61-initial-gradient-owned-copy.md, from experiment LFG01.
        // The seed gradient is now handed to the tensor constructor as it arrived, without an
        // outer copy of its numbers. That outer copy had no reader of its own:
        // TensorStorage(float[]) copies the array it is given, so the stored seed already owns
        // separate memory. Two consecutive copies of the same numbers were therefore made on
        // every seeded backward start, and only one is kept.
        // Ownership is unchanged by this line: the right-hand side is fully built before the
        // assignment, so even the production shape logits.Backward(logits.Grad) copies the old
        // numbers out before Grad is replaced, and a later write through the array the caller
        // still holds cannot reach the new gradient.
        Grad = new Tensor(initialGradient.Data, initialGradient.Shape);

        foreach (var node in TopologicalSort())
            node.BackwardFunc?.Invoke();
    }

    public override string ToString() => $"Tensor{Shape}, RequiresGrad={RequiresGrad}";
}
