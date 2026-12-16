# Project 00 — TensorCore (a tensor library with automatic differentiation)
## Solution: LlmFromScratch.sln — A separate subproject plan v1.0

**Project:** llm-mvp-core — subproject 00 (it is done first, before all others)\
**Language:** C# / .NET 9\
**Constraint:** Zero external packages. No TorchSharp. No NumPy. Only pure C#.\
**Goal:** Replace TorchSharp with our own implementation of tensor operations and automatic differentiation.\
**This document concerns only the llm-mvp-core project and does not touch XIIGen.**

---

## Why TorchSharp has to be replaced

TorchSharp is a wrapper over LibTorch (a binary C++ file from PyTorch of ~300 MB). It is a closed binary. We can use its API but cannot read or change the internal code. This contradicts the goal of the project, understanding every algorithm from the inside.

Our replacement, TensorCore, implements the same operations from scratch in pure C#. The code can be read, changed and tested line by line.

---

## Open sources to study

```
micrograd — Andrej Karpathy, MIT, Python, ~150 lines
https://github.com/karpathy/micrograd

micrograd/engine.py
  - class Value       — a scalar value + its gradient
  - __add__, __mul__, __pow__ — operations that record the backward function
  - backward()        — walking the computation graph from the end to the beginning

This is a minimal implementation of automatic differentiation.
We extend the idea from scalars to multidimensional arrays (tensors).
```

```
tinygrad — George Hotz, MIT, Python
https://github.com/tinygrad/tinygrad

tinygrad/tensor.py    — a full tensor engine of ~1000 lines
  - class Tensor       — a multidimensional array + a graph of gradients
  - Function           — the base class of differentiable operations
  - matmul, sum, relu  — implementations of operations with forward and backward
```

```
nanoGPT — Andrej Karpathy, MIT, Python
https://github.com/karpathy/nanoGPT

model.py — shows which exact operations a transformer needs
  - torch.mm           — matrix multiplication
  - torch.nn.Linear    — a linear layer (matmul + bias)
  - F.softmax          — normalization of probabilities
  - .mean(), .pow()    — element-wise operations
  - .backward()        — back propagation of the gradient
```

---

## What TorchSharp does in our code now

Looking through projects 03–11 one sees that the following operations are used:

| TorchSharp operation | What it does | Needed for |
|---|---|---|
| `Tensor`, `ones`, `zeros`, `empty` | creating tensors | 03, 04, 09, 10, 11 |
| `x.pow(2)`, `x.mean()`, `x.rsqrt()` | element-wise mathematics | RmsNorm |
| `x.mm(y)`, `matmul(x, y)` | matrix multiplication | Attention, Linear, LoRA |
| `x.transpose(-2, -1)` | permuting dimensions | Attention |
| `softmax(x, dim=-1)` | normalization of probabilities | Attention, Sampler |
| `Parameter(...)` | a trainable weight with a gradient | all models |
| `Module<T>` | the base class of a neural network layer | all layers |
| `.backward()` | back propagation of the gradient | training |
| `init.kaiming_uniform_` | initialization of weights | LoRA |
| `Dropout` | random zeroing (regularization) | LoRA |

All of this can be implemented from scratch. Not a single operation requires a GPU or special hardware: everything works on the CPU.

---

## Structure of the subproject

```
00.TensorCore/
├── Core/
│   ├── Tensor.cs              — the main type: a multidimensional float array + a gradient
│   ├── TensorOps.cs           — all mathematical operations
│   ├── TensorShape.cs         — the shape of a tensor (its dimensions)
│   └── TensorStorage.cs       — storing the data in a flat float[] array
├── Autograd/
│   ├── ComputationGraph.cs    — the computation graph for the backward pass
│   ├── GradientAccumulator.cs — accumulating gradients during backward
│   └── BackwardFunctions/
│       ├── MatMulBackward.cs  — the gradient of matrix multiplication
│       ├── AddBackward.cs     — the gradient of addition
│       ├── MulBackward.cs     — the gradient of element-wise multiplication
│       ├── PowBackward.cs     — the gradient of raising to a power
│       ├── MeanBackward.cs    — the gradient of the mean value
│       └── SoftmaxBackward.cs — the gradient of softmax
├── Layers/
│   ├── Parameter.cs           — a trainable weight (a tensor with the requires_grad flag)
│   ├── Module.cs              — the base class of a neural network layer
│   ├── Linear.cs              — a linear layer (y = xW^T + b)
│   └── Dropout.cs             — a layer that randomly zeroes neurons
├── Init/
│   └── Initializers.cs        — initialization of weights (Kaiming, normal, zero)
└── Tests/
    ├── TensorOpsTests.cs
    ├── AutogradTests.cs
    └── LayerTests.cs
```

---

## Phase 1 — Data storage and the shape of a tensor (1 day)

A tensor is a multidimensional array of numbers. Inside, it is stored as an ordinary flat array `float[]`. The shape describes how to interpret this flat array as a multidimensional one.

For example, a tensor of shape [2, 3] (a matrix of 2 rows × 3 columns) is stored as an array of 6 numbers. The element `[i, j]` is at the index `i * 3 + j`; this is called a stride.

```csharp
// Core/TensorShape.cs
// The shape of a tensor: it describes the size of every dimension
// For example, [8, 512, 64] means: a batch of 8 examples,
// each of 512 positions, every position is a vector of 64 numbers
public sealed class TensorShape
{
    // The sizes by every dimension
    // For example, for a 3×4 matrix: Dimensions = [3, 4]
    public int[] Dimensions { get; }

    // The number of dimensions (the rank of the tensor)
    // Scalar: 0 dimensions, vector: 1, matrix: 2, ...
    public int Rank => Dimensions.Length;

    // The total number of elements in the whole tensor
    // The product of all dimensions: 3 × 4 = 12 for a 3×4 matrix
    public int TotalElements { get; }

    // Strides: how far one has to move in the flat array
    // to get to the next element along every dimension
    // For a 3×4 matrix: strides = [4, 1]
    // Element [i,j] = storage[i*4 + j*1]
    public int[] Strides { get; }

    public TensorShape(params int[] dimensions)
    {
        // We check that all dimensions are positive
        if (dimensions.Any(d => d <= 0))
            throw new ArgumentException(
                $"All dimensions must be positive. Received: [{string.Join(", ", dimensions)}]");

        Dimensions    = dimensions.ToArray();
        TotalElements = dimensions.Aggregate(1, (acc, d) => acc * d);

        // We compute the strides from right to left
        // The last dimension always has stride 1 (neighbouring elements are side by side)
        Strides = new int[dimensions.Length];
        Strides[^1] = 1;
        for (int i = dimensions.Length - 2; i >= 0; i--)
            Strides[i] = Strides[i + 1] * dimensions[i + 1];
    }

    // Compute the position in the flat array from multidimensional indexes
    // indices = [2, 1] for a 3×4 matrix → position 2*4 + 1*1 = 9
    public int FlatIndex(int[] indices)
    {
        if (indices.Length != Rank)
            throw new ArgumentException(
                $"The number of indexes {indices.Length} does not match the rank {Rank}");

        int flatIndex = 0;
        for (int i = 0; i < Rank; i++)
        {
            if (indices[i] < 0 || indices[i] >= Dimensions[i])
                throw new IndexOutOfRangeException(
                    $"The index {indices[i]} is outside the dimension {Dimensions[i]} on axis {i}");
            flatIndex += indices[i] * Strides[i];
        }
        return flatIndex;
    }

    // The string representation for debugging: "Shape[2, 3, 4]"
    public override string ToString() =>
        $"Shape[{string.Join(", ", Dimensions)}]";
}

// Core/TensorStorage.cs
// The storage of numbers: a flat float array
// It is separated from TensorShape so that different kinds of tensors can
// refer to the same data (view operations)
public sealed class TensorStorage
{
    // The flat array of all numbers of the tensor
    // All operations work with this array through indexes
    public float[] Data { get; }

    public TensorStorage(int totalElements)
    {
        Data = new float[totalElements];
    }

    // The constructor with initial data
    public TensorStorage(float[] data)
    {
        Data = data.ToArray();  // we copy so that there are no changes from outside
    }

    // The number of elements in the storage
    public int Length => Data.Length;
}
```

**Tests for phase 1:**
- `TensorShape([3, 4]).TotalElements == 12`
- `TensorShape([3, 4]).FlatIndex([2, 1]) == 9`
- `TensorShape([3, 4]).Strides == [4, 1]`

---

## Phase 2 — The main class Tensor and element-wise operations (2 days)

```csharp
// Core/Tensor.cs
// The main type: a multidimensional array of numbers with support for automatic differentiation
// The analogue of torch.Tensor in PyTorch
// Every tensor stores:
//   - the data (numbers)
//   - the shape (how to interpret the numbers)
//   - the gradient (if it takes part in training)
//   - the function for computing the gradient (if it was created by an operation)
public sealed class Tensor
{
    // The numeric data of the tensor
    public TensorStorage Storage { get; }

    // The shape of the tensor: the size of every dimension
    public TensorShape Shape { get; }

    // Convenient access to the data as a flat array
    public float[] Data => Storage.Data;

    // Whether a gradient has to be computed for this tensor in the backward pass
    // true for trainable parameters (the weights of the model)
    // false for input data and intermediate results
    public bool RequiresGrad { get; set; }

    // The accumulated gradient: it is filled when backward() is called
    // It has the same shape as the tensor itself
    // null if the gradient has not been computed yet
    public Tensor? Grad { get; internal set; }

    // The back propagation function: how to compute the gradient
    // null for "leaf" tensors (created by the user and not by an operation)
    internal Action? BackwardFunc { get; set; }

    // The tensors on which this tensor depends (its parents in the computation graph)
    // They are needed to build the order of the backward walk
    internal List<Tensor> Children { get; } = new();

    // Create a tensor of the given shape filled with zeros
    public Tensor(TensorShape shape, bool requiresGrad = false)
    {
        Shape       = shape;
        Storage     = new TensorStorage(shape.TotalElements);
        RequiresGrad = requiresGrad;
    }

    // Create a tensor from a ready data array
    public Tensor(float[] data, TensorShape shape, bool requiresGrad = false)
    {
        if (data.Length != shape.TotalElements)
            throw new ArgumentException(
                $"The size of the data {data.Length} does not match the shape {shape}");

        Shape        = shape;
        Storage      = new TensorStorage(data);
        RequiresGrad = requiresGrad;
    }

    // Get or set an element by multidimensional indexes
    // tensor[2, 3] for a matrix is the element of row 2, column 3
    public float this[params int[] indices]
    {
        get => Data[Shape.FlatIndex(indices)];
        set => Data[Shape.FlatIndex(indices)] = value;
    }

    // Zero the accumulated gradient before a new training step
    // It is called at the beginning of every training iteration
    public void ZeroGrad()
    {
        if (Grad != null)
            Array.Clear(Grad.Data, 0, Grad.Data.Length);
    }

    // Launch the back propagation of the gradient
    // Computes the gradients for all tensors with RequiresGrad=true
    // in the computation graph that led to this tensor
    public void Backward()
    {
        // The initial gradient of the output tensor = 1.0
        // (the derivative of Loss by Loss = 1)
        Grad = TensorOps.OnesLike(this);

        // The topological sort of the computation graph
        // (from the output to the inputs, so that every node is processed after all its consumers)
        var sortedNodes = TopologicalSort();

        // We walk the graph in the reverse order and call backward for every node
        foreach (var node in sortedNodes)
        {
            node.BackwardFunc?.Invoke();
        }
    }

    // The topological sort of the graph: a depth-first walk
    // Returns the nodes in the order "first the consumers, then the producers"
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
        sorted.Reverse();  // we reverse it to get the order from the output to the inputs
        return sorted;
    }

    // The string representation for debugging
    public override string ToString() =>
        $"Tensor{Shape}, RequiresGrad={RequiresGrad}";
}
```

```csharp
// Core/TensorOps.cs
// All mathematical operations over tensors
// Every operation implements forward (the forward pass, computing the result)
// and registers backward (the backward pass, how to compute the gradient)
//
// The rule for writing operations:
// 1. Compute the result (out = ...)
// 2. If any of the inputs requires a gradient, register the backward function
// 3. Return the result
public static class TensorOps
{
    // Create a tensor filled with zeros of the same shape as the sample
    public static Tensor ZerosLike(Tensor template) =>
        new(new float[template.Shape.TotalElements], template.Shape);

    // Create a tensor filled with ones of the same shape as the sample
    public static Tensor OnesLike(Tensor template)
    {
        var data = new float[template.Shape.TotalElements];
        Array.Fill(data, 1.0f);
        return new Tensor(data, template.Shape);
    }

    // Element-wise addition of two tensors of the same shape
    // The gradient of addition: d(a+b)/da = 1, d(a+b)/db = 1
    // Therefore the gradient is simply passed to both inputs without changes
    public static Tensor Add(Tensor a, Tensor b)
    {
        AssertSameShape(a, b, "Add");

        // Forward: we compute the result
        var resultData = new float[a.Shape.TotalElements];
        for (int i = 0; i < resultData.Length; i++)
            resultData[i] = a.Data[i] + b.Data[i];

        var result = new Tensor(resultData, a.Shape);

        // Backward: we register how to compute the gradients
        if (a.RequiresGrad || b.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(a);
            result.Children.Add(b);

            result.BackwardFunc = () =>
            {
                // The gradient of the sum for a: we simply pass gradOutput on
                if (a.RequiresGrad)
                    AccumulateGrad(a, result.Grad!);

                // The gradient of the sum for b: we simply pass gradOutput too
                if (b.RequiresGrad)
                    AccumulateGrad(b, result.Grad!);
            };
        }

        return result;
    }

    // Element-wise multiplication of two tensors
    // The gradient: d(a*b)/da = b, d(a*b)/db = a
    // That is, the gradient for a = gradOutput * b, for b = gradOutput * a
    public static Tensor Multiply(Tensor a, Tensor b)
    {
        AssertSameShape(a, b, "Multiply");

        var resultData = new float[a.Shape.TotalElements];
        for (int i = 0; i < resultData.Length; i++)
            resultData[i] = a.Data[i] * b.Data[i];

        var result = new Tensor(resultData, a.Shape);

        if (a.RequiresGrad || b.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(a);
            result.Children.Add(b);

            result.BackwardFunc = () =>
            {
                // The gradient for a = gradOutput multiplied element-wise by b
                if (a.RequiresGrad)
                {
                    var gradA = new float[a.Shape.TotalElements];
                    for (int i = 0; i < gradA.Length; i++)
                        gradA[i] = result.Grad!.Data[i] * b.Data[i];
                    AccumulateGrad(a, new Tensor(gradA, a.Shape));
                }

                // The gradient for b = gradOutput multiplied element-wise by a
                if (b.RequiresGrad)
                {
                    var gradB = new float[b.Shape.TotalElements];
                    for (int i = 0; i < gradB.Length; i++)
                        gradB[i] = result.Grad!.Data[i] * a.Data[i];
                    AccumulateGrad(b, new Tensor(gradB, b.Shape));
                }
            };
        }

        return result;
    }

    // Raising every element to a power
    // The gradient: d(x^n)/dx = n * x^(n-1)
    public static Tensor Pow(Tensor x, float exponent)
    {
        var resultData = new float[x.Shape.TotalElements];
        for (int i = 0; i < resultData.Length; i++)
            resultData[i] = MathF.Pow(x.Data[i], exponent);

        var result = new Tensor(resultData, x.Shape);

        if (x.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(x);

            result.BackwardFunc = () =>
            {
                // The gradient: exponent * x^(exponent-1) * gradOutput
                var gradData = new float[x.Shape.TotalElements];
                for (int i = 0; i < gradData.Length; i++)
                    gradData[i] = exponent
                        * MathF.Pow(x.Data[i], exponent - 1)
                        * result.Grad!.Data[i];

                AccumulateGrad(x, new Tensor(gradData, x.Shape));
            };
        }

        return result;
    }

    // The mean value along the given dimension
    // For example, the mean over axis -1 for a tensor [batch, seqLen, dim]
    // gives a tensor [batch, seqLen, 1]
    public static Tensor Mean(Tensor x, int axis, bool keepDims = true)
    {
        // We normalize a negative axis (Python-style: -1 = the last axis)
        int normalizedAxis = axis < 0 ? x.Shape.Rank + axis : axis;

        int axisSize = x.Shape.Dimensions[normalizedAxis];

        // We compute the shape of the result
        int[] resultDims = x.Shape.Dimensions.ToArray();
        if (keepDims)
            resultDims[normalizedAxis] = 1;
        else
            resultDims = resultDims.Where((_, i) => i != normalizedAxis).ToArray();

        var resultShape = new TensorShape(resultDims);
        var resultData  = new float[resultShape.TotalElements];

        // We sum along the given axis and divide by the size of the axis
        SumAlongAxis(x.Data, x.Shape, resultData, resultShape, normalizedAxis);
        for (int i = 0; i < resultData.Length; i++)
            resultData[i] /= axisSize;

        var result = new Tensor(resultData, resultShape);

        if (x.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(x);

            result.BackwardFunc = () =>
            {
                // The gradient of the mean = 1/n * gradOutput, distributed over the whole axis
                var gradData = new float[x.Shape.TotalElements];
                float scale  = 1.0f / axisSize;

                // We distribute the gradient over all elements along the axis
                BroadcastGradAlongAxis(result.Grad!.Data, result.Shape,
                    gradData, x.Shape, normalizedAxis, scale);

                AccumulateGrad(x, new Tensor(gradData, x.Shape));
            };
        }

        return result;
    }

    // Matrix multiplication of two two-dimensional tensors (matrices)
    // A has the shape [m, k], B has the shape [k, n], the result is [m, n]
    // The gradient: dL/dA = gradOutput @ B^T, dL/dB = A^T @ gradOutput
    // Source: nanoGPT model.py, torch.mm(); nanoGPT uses exactly this
    public static Tensor MatMul(Tensor a, Tensor b)
    {
        // We check that the dimensions are compatible for multiplication
        if (a.Shape.Rank < 2 || b.Shape.Rank < 2)
            throw new ArgumentException("MatMul requires tensors of no fewer than 2 dimensions");

        int aRows = a.Shape.Dimensions[^2];  // the rows of A (the last but one dimension)
        int aCols = a.Shape.Dimensions[^1];  // the columns of A (the last dimension)
        int bRows = b.Shape.Dimensions[^2];  // the rows of B
        int bCols = b.Shape.Dimensions[^1];  // the columns of B

        if (aCols != bRows)
            throw new ArgumentException(
                $"Incompatible sizes for MatMul: {a.Shape} × {b.Shape}. " +
                $"The last dimension of A ({aCols}) has to match the last but one of B ({bRows})");

        // The shape of the result: [...batches, aRows, bCols]
        var resultDims   = a.Shape.Dimensions[..^2]
            .Concat(new[] { aRows, bCols })
            .ToArray();
        var resultShape  = new TensorShape(resultDims);
        var resultData   = new float[resultShape.TotalElements];

        // We perform matrix multiplication over the batches
        int batchSize   = a.Shape.TotalElements / (aRows * aCols);

        for (int batch = 0; batch < batchSize; batch++)
        {
            int aOffset = batch * aRows * aCols;
            int bOffset = batch * bRows * bCols;
            int rOffset = batch * aRows * bCols;

            // The classic O(m*n*k) algorithm, a triple loop
            // For large matrices it can be replaced by BLAS, but this is enough for understanding
            for (int i = 0; i < aRows; i++)
            for (int j = 0; j < bCols; j++)
            {
                float sum = 0f;
                for (int k = 0; k < aCols; k++)
                    sum += a.Data[aOffset + i * aCols + k]
                         * b.Data[bOffset + k * bCols + j];

                resultData[rOffset + i * bCols + j] = sum;
            }
        }

        var result = new Tensor(resultData, resultShape);

        if (a.RequiresGrad || b.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(a);
            result.Children.Add(b);

            result.BackwardFunc = () =>
            {
                // dL/dA = gradOutput @ B^T  (a formula from matrix calculus)
                if (a.RequiresGrad)
                {
                    var bTransposed = Transpose(b, -2, -1);
                    var gradA = MatMul(result.Grad!, bTransposed);
                    AccumulateGrad(a, gradA);
                }

                // dL/dB = A^T @ gradOutput
                if (b.RequiresGrad)
                {
                    var aTransposed = Transpose(a, -2, -1);
                    var gradB = MatMul(aTransposed, result.Grad!);
                    AccumulateGrad(b, gradB);
                }
            };
        }

        return result;
    }

    // Swapping two dimensions of a tensor
    // Transpose(x, -2, -1) swaps the last but one and the last dimensions
    // For a matrix [m, n] → [n, m]
    public static Tensor Transpose(Tensor x, int dim1, int dim2)
    {
        int rank = x.Shape.Rank;
        int d1   = dim1 < 0 ? rank + dim1 : dim1;
        int d2   = dim2 < 0 ? rank + dim2 : dim2;

        // We swap the dimensions for the new shape
        var newDims       = x.Shape.Dimensions.ToArray();
        (newDims[d1], newDims[d2]) = (newDims[d2], newDims[d1]);

        var newShape = new TensorShape(newDims);
        var newData  = new float[x.Shape.TotalElements];

        // We rearrange the elements according to the new strides
        for (int flat = 0; flat < x.Shape.TotalElements; flat++)
        {
            // We convert a flat index into a multidimensional one
            var indices = FlatToIndices(flat, x.Shape);

            // We swap the needed indexes
            (indices[d1], indices[d2]) = (indices[d2], indices[d1]);

            // We write into the new position
            newData[newShape.FlatIndex(indices)] = x.Data[flat];
        }

        var result = new Tensor(newData, newShape);

        if (x.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(x);

            // The gradient of a transposition = the transposition of the gradient
            result.BackwardFunc = () =>
            {
                var gradX = Transpose(result.Grad!, dim1, dim2);
                AccumulateGrad(x, gradX);
            };
        }

        return result;
    }

    // Normalization of probabilities along an axis: softmax
    // It turns arbitrary numbers into probabilities (all ≥ 0, sum = 1)
    // Formula: softmax(x_i) = exp(x_i) / sum(exp(x_j))
    // For numerical stability we subtract the maximum before exp (the max subtraction trick)
    // Source: nanoGPT model.py, F.softmax()
    public static Tensor Softmax(Tensor x, int dim)
    {
        int normalizedDim = dim < 0 ? x.Shape.Rank + dim : dim;
        var resultData    = x.Data.ToArray();

        // We process every row along the given dimension
        int outerSize = 1;
        for (int i = 0; i < normalizedDim; i++)
            outerSize *= x.Shape.Dimensions[i];

        int dimSize  = x.Shape.Dimensions[normalizedDim];
        int innerSize = x.Shape.TotalElements / (outerSize * dimSize);

        for (int outer = 0; outer < outerSize; outer++)
        for (int inner = 0; inner < innerSize; inner++)
        {
            // We find the maximum for numerical stability
            float maxVal = float.NegativeInfinity;
            for (int d = 0; d < dimSize; d++)
            {
                int idx = (outer * dimSize + d) * innerSize + inner;
                if (resultData[idx] > maxVal) maxVal = resultData[idx];
            }

            // We compute exp(x - max) and their sum
            float expSum = 0f;
            for (int d = 0; d < dimSize; d++)
            {
                int idx = (outer * dimSize + d) * innerSize + inner;
                resultData[idx] = MathF.Exp(resultData[idx] - maxVal);
                expSum += resultData[idx];
            }

            // We normalize
            for (int d = 0; d < dimSize; d++)
            {
                int idx = (outer * dimSize + d) * innerSize + inner;
                resultData[idx] /= expSum;
            }
        }

        var result = new Tensor(resultData, x.Shape);

        if (x.RequiresGrad)
        {
            result.RequiresGrad = true;
            result.Children.Add(x);

            result.BackwardFunc = () =>
            {
                // The gradient of softmax: for every position i
                // grad_x[i] = softmax[i] * (grad_out[i] - sum(grad_out[j] * softmax[j]))
                // This is the Jacobian-vector product for softmax
                var gradData = new float[x.Shape.TotalElements];

                for (int outer = 0; outer < outerSize; outer++)
                for (int inner = 0; inner < innerSize; inner++)
                {
                    // We compute dot product = sum(grad_out[j] * softmax[j])
                    float dotProduct = 0f;
                    for (int d = 0; d < dimSize; d++)
                    {
                        int idx = (outer * dimSize + d) * innerSize + inner;
                        dotProduct += result.Grad!.Data[idx] * result.Data[idx];
                    }

                    for (int d = 0; d < dimSize; d++)
                    {
                        int idx = (outer * dimSize + d) * innerSize + inner;
                        gradData[idx] = result.Data[idx]
                            * (result.Grad!.Data[idx] - dotProduct);
                    }
                }

                AccumulateGrad(x, new Tensor(gradData, x.Shape));
            };
        }

        return result;
    }

    // Add a gradient to the accumulated gradient of a tensor
    // We use += because one tensor can be used several times
    // and the gradients from all uses have to be added up
    internal static void AccumulateGrad(Tensor target, Tensor gradToAdd)
    {
        if (!target.RequiresGrad) return;

        if (target.Grad == null)
        {
            // The first gradient: we create a copy
            target.Grad = new Tensor(gradToAdd.Data.ToArray(), gradToAdd.Shape);
        }
        else
        {
            // The following ones: we add
            for (int i = 0; i < target.Grad.Data.Length; i++)
                target.Grad.Data[i] += gradToAdd.Data[i];
        }
    }

    // A helper method: check that two tensors have the same shape
    private static void AssertSameShape(Tensor a, Tensor b, string opName)
    {
        if (!a.Shape.Dimensions.SequenceEqual(b.Shape.Dimensions))
            throw new ArgumentException(
                $"The operation {opName} requires tensors of the same shape. " +
                $"Received: {a.Shape} and {b.Shape}");
    }

    // Convert a flat index into a multidimensional array of indexes
    private static int[] FlatToIndices(int flatIndex, TensorShape shape)
    {
        var indices = new int[shape.Rank];
        int remaining = flatIndex;
        for (int i = shape.Rank - 1; i >= 0; i--)
        {
            indices[i] = remaining % shape.Dimensions[i];
            remaining  /= shape.Dimensions[i];
        }
        return indices;
    }

    // Summation along an axis, a helper method for Mean
    private static void SumAlongAxis(
        float[] srcData, TensorShape srcShape,
        float[] dstData, TensorShape dstShape,
        int axis)
    {
        // For every element of the result we sum the corresponding source elements
        for (int dstFlat = 0; dstFlat < dstShape.TotalElements; dstFlat++)
        {
            var dstIndices = FlatToIndices(dstFlat, dstShape);

            float sum = 0f;
            int axisSize = srcShape.Dimensions[axis];

            for (int k = 0; k < axisSize; k++)
            {
                var srcIndices = dstIndices.ToArray();
                if (srcShape.Rank == dstShape.Rank)
                    srcIndices[axis] = k;           // keepDims=true
                else
                    srcIndices = InsertAt(srcIndices, axis, k); // keepDims=false

                sum += srcData[srcShape.FlatIndex(srcIndices)];
            }

            dstData[dstFlat] = sum;
        }
    }

    // Distribute a gradient along an axis, a helper method for the backward of Mean
    private static void BroadcastGradAlongAxis(
        float[] gradOut, TensorShape gradOutShape,
        float[] gradIn, TensorShape gradInShape,
        int axis, float scale)
    {
        for (int srcFlat = 0; srcFlat < gradInShape.TotalElements; srcFlat++)
        {
            var srcIndices = FlatToIndices(srcFlat, gradInShape);
            var dstIndices = srcIndices.ToArray();
            dstIndices[axis] = 0;  // we project onto the axis that was averaged

            gradIn[srcFlat] = gradOut[gradOutShape.FlatIndex(dstIndices)] * scale;
        }
    }

    private static int[] InsertAt(int[] arr, int pos, int val)
    {
        var result = new int[arr.Length + 1];
        Array.Copy(arr, 0, result, 0, pos);
        result[pos] = val;
        Array.Copy(arr, pos, result, pos + 1, arr.Length - pos);
        return result;
    }
}
```

---

## Phase 3 — The linear layer, Parameter, Module (2 days)

```csharp
// Layers/Parameter.cs
// A trainable parameter of a neural network: a tensor whose gradient is always computed
// The analogue of torch.nn.Parameter
public sealed class Parameter
{
    // The values of the parameter (the weights of the neural network)
    public Tensor Value { get; }

    // The constructor: it always sets RequiresGrad = true
    // A parameter by definition requires its gradient to be computed in order to be trained
    public Parameter(Tensor initialValue)
    {
        Value = initialValue;
        Value.RequiresGrad = true;  // parameters are always trainable
    }

    // The gradient of the parameter: it is filled during backward()
    public Tensor? Grad => Value.Grad;

    // Zero the gradient before a new training iteration
    public void ZeroGrad() => Value.ZeroGrad();
}

// Layers/Module.cs
// The base class for all layers of a neural network
// The analogue of torch.nn.Module
// It stores a collection of parameters and child layers
public abstract class Module
{
    // All parameters of this layer, registered through RegisterParameter
    private readonly Dictionary<string, Parameter> _parameters = new();

    // Nested layers (submodules): for example, a transformer block contains attention and FFN
    private readonly Dictionary<string, Module> _submodules = new();

    // Register a parameter under a name
    // It is called in the constructor of a child class for every trainable weight
    protected void RegisterParameter(string name, Parameter parameter)
    {
        _parameters[name] = parameter;
    }

    // Register a child layer
    protected void RegisterModule(string name, Module module)
    {
        _submodules[name] = module;
    }

    // Get all parameters of this layer and of all child layers recursively
    // The optimizer uses it to know what to update
    public IEnumerable<Parameter> Parameters()
    {
        foreach (var p in _parameters.Values)
            yield return p;

        foreach (var sub in _submodules.Values)
        foreach (var p in sub.Parameters())
            yield return p;
    }

    // Zero the gradients of all parameters
    // It is called at the beginning of every training iteration
    public void ZeroGrad()
    {
        foreach (var p in Parameters())
            p.ZeroGrad();
    }
}

// Layers/Linear.cs
// A linear layer of a neural network
// Computes: output = input @ weight^T + bias
// The analogue of torch.nn.Linear
// A source for understanding: nanoGPT model.py, all Linear layers work the same way
public class Linear : Module
{
    // The weight matrix: [output_neurons, input_neurons]
    // It is transposed in the multiplication to get output = input @ weight^T
    public Parameter Weight { get; }

    // The bias vector: [output_neurons]
    // It is added to every row of the result
    // null if the layer was created without a bias (bias=false)
    public Parameter? Bias { get; }

    // The number of input neurons (the size of the input vector)
    public int InFeatures { get; }

    // The number of output neurons (the size of the output vector)
    public int OutFeatures { get; }

    public Linear(int inFeatures, int outFeatures, bool useBias = true)
    {
        InFeatures  = inFeatures;
        OutFeatures = outFeatures;

        // We initialize the weights by the Kaiming method (He initialization)
        // This is the standard initialization for neural networks: it provides
        // the right scale of activations in deep networks
        var weightData = Initializers.KaimingUniform(outFeatures, inFeatures);
        Weight = new Parameter(new Tensor(weightData, new TensorShape(outFeatures, inFeatures)));
        RegisterParameter("weight", Weight);

        if (useBias)
        {
            var biasData = new float[outFeatures];  // we initialize with zeros
            Bias = new Parameter(new Tensor(biasData, new TensorShape(outFeatures)));
            RegisterParameter("bias", Bias);
        }
    }

    // The forward pass: we compute output = input @ weight^T + bias
    // input can have any shape [..., in_features]
    // output will be [..., out_features]
    public Tensor Forward(Tensor input)
    {
        // We transpose the weight matrix: [out, in] → [in, out]
        // so that the matmul input[..., in] @ weight^T[in, out] gives [.., out]
        var weightT = TensorOps.Transpose(Weight.Value, 0, 1);

        // Matrix multiplication: input × weights
        var output = TensorOps.MatMul(input, weightT);

        // We add the bias if there is one
        if (Bias != null)
        {
            // The bias has to be expanded from [out] to [..., out] for broadcasting
            var biasExpanded = ExpandBias(Bias.Value, output.Shape);
            output = TensorOps.Add(output, biasExpanded);
        }

        return output;
    }

    // Expand the bias vector to a shape compatible with output
    // [out_features] → [1, 1, ..., out_features] for broadcast addition
    private static Tensor ExpandBias(Tensor bias, TensorShape outputShape)
    {
        // For simplicity we implement it so far only for 2D and 3D outputs
        if (outputShape.Rank == 2)
        {
            // We repeat the bias for every row of the batch
            var expandedData = new float[outputShape.TotalElements];
            int batchSize    = outputShape.Dimensions[0];
            int outSize      = outputShape.Dimensions[1];

            for (int b = 0; b < batchSize; b++)
            for (int o = 0; o < outSize; o++)
                expandedData[b * outSize + o] = bias.Data[o];

            return new Tensor(expandedData, outputShape);
        }

        // For 3D: [batch, seq, out]
        if (outputShape.Rank == 3)
        {
            var expandedData = new float[outputShape.TotalElements];
            int batch = outputShape.Dimensions[0];
            int seq   = outputShape.Dimensions[1];
            int outSz = outputShape.Dimensions[2];

            for (int b = 0; b < batch; b++)
            for (int s = 0; s < seq; s++)
            for (int o = 0; o < outSz; o++)
                expandedData[b * seq * outSz + s * outSz + o] = bias.Data[o];

            return new Tensor(expandedData, outputShape);
        }

        throw new NotImplementedException(
            $"ExpandBias for rank {outputShape.Rank} is not implemented yet");
    }
}
```

---

## Phase 4 — Weight initializers (0.5 day)

```csharp
// Init/Initializers.cs
// Algorithms for initializing the weights of a neural network
// The right initialization is critical: a wrong one leads to vanishing or exploding gradients
public static class Initializers
{
    private static readonly Random Rng = new(42);  // a fixed seed for reproducibility

    // Kaiming Uniform initialization (He initialization)
    // It was developed for networks with ReLU activation
    // The range: [-sqrt(6/fan_in), +sqrt(6/fan_in)]
    // fan_in is the number of input neurons
    // Source: the original paper He et al. 2015
    public static float[] KaimingUniform(int rows, int cols)
    {
        var data  = new float[rows * cols];
        float fanIn  = cols;  // the number of input connections
        float bound  = MathF.Sqrt(6.0f / fanIn);  // the bound of the range

        for (int i = 0; i < data.Length; i++)
            data[i] = (float)(Rng.NextDouble() * 2 * bound - bound);  // uniformly in [-bound, +bound]

        return data;
    }

    // Normal initialization: weights from a normal distribution
    // mean = 0, std = the given standard deviation
    // It is used in LoRA for matrix A
    public static float[] Normal(int rows, int cols, float std = 0.02f)
    {
        var data = new float[rows * cols];

        for (int i = 0; i < data.Length; i += 2)
        {
            // The Box-Muller transform: two uniform numbers → two normal ones
            double u1 = 1.0 - Rng.NextDouble();  // we do not take 0 in order to avoid log(0)
            double u2 = 1.0 - Rng.NextDouble();
            double r  = Math.Sqrt(-2.0 * Math.Log(u1));
            double theta = 2.0 * Math.PI * u2;

            data[i]     = (float)(r * Math.Cos(theta) * std);
            if (i + 1 < data.Length)
                data[i + 1] = (float)(r * Math.Sin(theta) * std);
        }

        return data;
    }

    // Zero initialization: all weights = 0
    // It is used in LoRA for matrix B (so that the adapter starts as a zero addition)
    public static float[] Zeros(int rows, int cols)
    {
        return new float[rows * cols];  // new float[] is filled with zeros automatically
    }
}
```

---

## Phase 5 — AdamW without TorchSharp (1 day)

The optimizer now works with our `Parameter` instead of the TorchSharp `Parameter`.

```csharp
// In project 04.TrainingLoop:

// Optimizers/AdamW.cs (a version rewritten without TorchSharp)
public class AdamW
{
    private readonly float _lr;
    private readonly float _beta1;
    private readonly float _beta2;
    private readonly float _weightDecay;
    private readonly float _eps;

    private int _step;
    // The state for every parameter: (the first moment m, the second moment v)
    // We use object as the key in order to identify parameters by reference
    private readonly Dictionary<Parameter, (float[] m, float[] v)> _state = new(
        ReferenceEqualityComparer.Instance
    );

    public AdamW(float lr = 1e-3f, float beta1 = 0.9f, float beta2 = 0.95f,
                 float weightDecay = 0.1f, float eps = 1e-8f)
    {
        _lr          = lr;
        _beta1       = beta1;
        _beta2       = beta2;
        _weightDecay = weightDecay;
        _eps         = eps;
    }

    // One step of updating the weights
    // It is called after backward(), when the gradients have already been computed
    public void Step(IEnumerable<Parameter> parameters)
    {
        _step++;

        foreach (var param in parameters)
        {
            // We skip parameters without a gradient (frozen ones)
            if (param.Grad == null) continue;

            int n = param.Value.Data.Length;

            // We create the state for a new parameter on the first access
            if (!_state.TryGetValue(param, out var state))
            {
                state = (new float[n], new float[n]);
                _state[param] = state;
            }

            var (m, v) = state;
            var weights = param.Value.Data;
            var grad    = param.Grad.Data;

            // Bias correction: it compensates the underestimation in the first steps
            float bc1 = 1f - MathF.Pow(_beta1, _step);  // the correction for the first moment
            float bc2 = 1f - MathF.Pow(_beta2, _step);  // the correction for the second moment

            for (int i = 0; i < n; i++)
            {
                // We update the exponential moving average of the gradient (the first moment)
                m[i] = _beta1 * m[i] + (1f - _beta1) * grad[i];

                // We update the exponential moving average of the squared gradient (the second moment)
                v[i] = _beta2 * v[i] + (1f - _beta2) * grad[i] * grad[i];

                // We apply the bias correction
                float mHat = m[i] / bc1;  // the corrected first moment
                float vHat = v[i] / bc2;  // the corrected second moment

                // Weight decay: we decrease the weight in proportion to its value
                // Implemented as a direct decrease (decoupled from the gradient step)
                weights[i] *= 1f - _lr * _weightDecay;

                // Updating the weight: we move against the gradient
                weights[i] -= _lr * mHat / (MathF.Sqrt(vHat) + _eps);
            }
        }
    }
}
```

---

## Updated dependencies after TensorCore is added

```
00 TensorCore      — independent, only pure C#
    ↓
03 TransformerModel (replace TorchSharp by TensorCore)
04 TrainingLoop     (replace TorchSharp by TensorCore)
05 Embeddings       (replace TorchSharp by TensorCore)
09 Inference        (replace TorchSharp by TensorCore)
10 LoRA             (replace TorchSharp by TensorCore)
11 DPO              (replace TorchSharp by TensorCore)
```

Projects 01, 02, 06, 07, 08, 12 do not use TorchSharp: they need not be touched.

---

## Tests that have to be written for Gate B

Gate B (algorithmic correctness): we check that our results match Python/PyTorch:

```python
# reference_outputs.py — launch once in Python to get the reference values
import torch

# Test 1: MatMul
a = torch.tensor([[1.0, 2.0], [3.0, 4.0]])
b = torch.tensor([[5.0, 6.0], [7.0, 8.0]])
print("MatMul result:", (a @ b).tolist())
# Expected: [[19, 22], [43, 50]]

# Test 2: Softmax
x = torch.tensor([[1.0, 2.0, 3.0]])
print("Softmax result:", torch.softmax(x, dim=-1).tolist())
# Expected: [[0.0900, 0.2447, 0.6652]]

# Test 3: backward through MatMul
a = torch.tensor([[1.0, 2.0], [3.0, 4.0]], requires_grad=True)
b = torch.tensor([[1.0], [1.0]])
out = (a @ b).sum()
out.backward()
print("grad a:", a.grad.tolist())
# Expected: [[1, 1], [1, 1]]
```

In the C# tests we check that our results match these values with a precision of 0.001.

---

## Acceptance criteria

1. **Gate A (automatic):** `dotnet build` without errors and warnings, all tests are green
2. **Gate B (correctness):** MatMul, Softmax, backward through a chain of operations match PyTorch to 0.001
3. **Gate C (approval):** an explicit "yes" from Luba

After Gate C projects 03, 04, 09, 10, 11 are rewritten: we remove `using TorchSharp` and add `using TensorCore`. The interfaces do not change, only the source of the tensor operations does.

---

## Time estimate

| Phase | Content | Days |
|---|---|---|
| 1 | TensorShape, TensorStorage | 1 |
| 2 | Tensor + all operations + autograd | 4–5 |
| 3 | Parameter, Module, Linear | 2 |
| 4 | Initializers | 0.5 |
| 5 | AdamW without TorchSharp | 1 |
| 6 | Moving projects 03,04,09,10,11 | 3–4 |
| **Total** | | **11–13 days** |

---

## The updated common table

| Subproject | Name | Dependencies | Days |
|---|---|---|---|
| **00** | **TensorCore (replaces TorchSharp)** | **no** | **12** |
| 01–12 | (existing) | (see the main plan) | 55 |
| 13 | Code Optimizer | no | 20 |
| **Total** | | | **87 days** |

---

*Plan version 1.0 — subproject 00, does not concern XIIGen*
