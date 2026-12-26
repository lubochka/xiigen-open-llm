# E12 — Optimizing matrix multiplication (sparsity + SIMD)
## Experiment Plan v1.0 · LlmFromScratch.sln

**Question:** how much do specialized matrix multiplication algorithms
speed up the N-gram tables and the probe neural network?

**This document does not concern XIIGen.**

---

## Where matrix multiplication occurs now

In the N-gram experiments (E01-E07) matrices are not used explicitly,
but they are present implicitly:
- N-gram table: `counts[prev][next]` is a sparse matrix of counters
- `ArgmaxCount()` — searching for the maximum in a matrix row
- K-Means (E01): matrix multiplication when computing the distances to the centroids

In the probe neural network (E11): matrix multiplication is the main operation:
- `W_embed × one_hot` → embedding lookup
- `W1 × input` → first layer
- `W2 × hidden` → second layer

---

## Three optimizations

### Optimization 1: Sparse storage of the N-gram tables

Now the N-gram table is stored as a dense array `int[][]`:
```csharp
// Current code (dense):
var cooccur = new int[vocabSize][];
for (int i = 0; i < vocabSize; i++) cooccur[i] = new int[vocabSize];
// At vocab=512: 512×512 = 262 144 cells, most of them = 0
```

Fill rate of a typical N-gram table: 2-5%
(on 410K tokens with vocab=512 there are far fewer real pairs than 262K).

**CSR (Compressed Sparse Row) format:**
```csharp
// SparseNgramTable.cs — stores only non-zero values
public sealed class SparseNgramTable
{
    // For each row (prev token): only the tokens that really followed
    // Dictionary instead of a dense array
    private readonly Dictionary<int, Dictionary<int, int>> _data = new();

    // ArgmaxRow: find the next token with the maximum count
    // We iterate only over the non-zero ones — O(k) where k << vocab_size
    public int ArgmaxRow(int prev)
    {
        if (!_data.TryGetValue(prev, out var row)) return 0;
        return row.MaxBy(kv => kv.Value).Key;
    }

    // Memory: O(actual_pairs) instead of O(vocab²)
    // Search speed: O(k) instead of O(vocab)
    // where k = the average number of unique next tokens for a given previous one
}
```

**Expected speed-up:** 10-50× on ArgmaxRow at a fill rate of 2-5%.

---

### Optimization 2: SIMD for the probe neural network

Modern processors can process 8-16 floats in one instruction
(AVX/AVX-512). .NET provides this through `System.Numerics.Vector<T>`.

```csharp
// SimdMatMul.cs — matrix-vector multiplication with SIMD
public static class SimdMatMul
{
    // Multiply a rows×cols matrix by a vector of length cols
    // Result: a vector of length rows
    // Uses Vector<float> to process 8 floats at a time
    public static float[] MatVecMultiply(float[] matrix, float[] vector,
                                          int rows, int cols)
    {
        var result = new float[rows];
        int vectorSize = Vector<float>.Count;  // 8 on AVX, 16 on AVX-512

        for (int row = 0; row < rows; row++)
        {
            float sum = 0;
            int col = 0;

            // We process vectorSize elements at a time
            for (; col <= cols - vectorSize; col += vectorSize)
            {
                var matVec = new Vector<float>(matrix, row * cols + col);
                var inVec  = new Vector<float>(vector, col);
                sum += Vector.Dot(matVec, inVec);
            }

            // Remainder (if cols is not a multiple of vectorSize)
            for (; col < cols; col++)
                sum += matrix[row * cols + col] * vector[col];

            result[row] = sum;
        }
        return result;
    }
}
```

**Expected speed-up:** 4-8× for matrices of size ≥ 64×64.
For small matrices (< 32×32) the overhead may eat the gain.

---

### Optimization 3: Structured matrix for the embedding layer

If the tokens are ordered by semantic closeness (for example,
all MethodDeclaration types stand next to each other), the embedding matrix
becomes approximately Toeplitz (shift invariance).

Multiplying a Toeplitz matrix by a vector through FFT: `O(n log n)` instead of `O(n²)`.

```
Applicability condition:
  - The tokens are sorted by AST node type (all MethodDecl next to each other)
  - vocab ≥ 256 (for the FFT gain to be noticeable)
  - Applicable only to the embedding layer, not to all layers
```

This is an experimental optimization — test it last.

---

## Structure of experiment E12

Three sub-experiments, each one measures time:

```
E12a: SparseNgramTable vs PlainArray on N-gram prediction
  Metric: ArgmaxRow time on 10K requests
  Expectation: 10-50× faster at vocab=512

E12b: SimdMatMul vs Plain on a 64×64 matrix (probe neural network, hidden layer)
  Metric: time of 1000 matvecmul operations
  Expectation: 4-8× faster

E12c: SimdMatMul vs Plain on a 512×64 matrix (embedding lookup)
  Metric: time of 1000 operations
  Expectation: 4-8× faster, but less than E12b
```

**Important:** prediction accuracy does not change — only speed.
This is a pure engineering optimization.

---

## How to integrate with other experiments

After E12 is confirmed:
1. Replace `int[][]` with `SparseNgramTable` in E03, E04, E07, E09
2. Use `SimdMatMul` in E11 (probe neural network)
3. Compare `runner.Run("E11", scale: 2)` before and after — how much was saved

We expect that E11 with E12 will be:
```
Was: BPE step time = 50ms
Now: AST + SIMD = 50ms / 41 (fewer tokens) = 1.2ms per step
       (theoretically; in reality 5-10×)
```

---

## Order of execution

```
1. Write SparseNgramTable.cs with a correctness test
   (the same predictions as PlainArray, but faster)
2. Measure E12a: compare the time on the E03 dataset, Scale 2
3. Write SimdMatMul.cs
4. Measure E12b and E12c on synthetic matrices of the needed size
5. Integrate into E11 (probe neural network)
6. Final measurement: E11 + E12 together → the total training time
```

**"Passed" criterion:** at least one of the three optimizations speeds up
the corresponding operation by ≥ 2× with unchanged accuracy.

---

*E12 plan v1.0 — matrix multiplication optimization · does not concern XIIGen*
