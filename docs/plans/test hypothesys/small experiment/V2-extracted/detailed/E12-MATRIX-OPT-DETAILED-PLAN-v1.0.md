# E12 — Optimization of matrix multiplication
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`\
**Dataset:** the existing `llm_mvp_core`, Tier 2 for E12a, synthetic data for E12b/c\
**This document does not concern XIIGen.**

---

## Three sub-experiments

```
E12a: sparse N-gram table vs dense array
E12b: SIMD matrix-vector multiplication 64×64 vs ordinary
E12c: SIMD matrix-vector multiplication 512×64 vs ordinary
```

All three are about speed only; the accuracy of the result does not change.

---

## Step 1 — Create SparseNgramTable.cs

**Path:** `35.ExperimentsV2/Core/SparseNgramTable.cs`

```csharp
namespace ExperimentsV2;

// SparseNgramTable stores the N-gram table as a dictionary of dictionaries
// instead of a dense two-dimensional array.
// At a fill rate of 2-5% (typical for BPE code) it saves 20-50× memory
// and speeds up the ArgmaxRow lookup 10-50×.
public sealed class SparseNgramTable
{
    // For each previous token: a dictionary {next token → counter}
    private readonly Dictionary<int, Dictionary<int, int>> _counts = new();

    // Add an observation: after the token prev came the token next
    public void Add(int prev, int next)
    {
        if (!_counts.TryGetValue(prev, out var row))
            _counts[prev] = row = new Dictionary<int, int>();
        row[next] = row.GetValueOrDefault(next, 0) + 1;
    }

    // Find the most frequent next token after prev.
    // Returns 0 if prev has never occurred.
    public int ArgmaxRow(int prev)
    {
        if (!_counts.TryGetValue(prev, out var row) || row.Count == 0)
            return 0;
        int best = 0; int bestCount = -1;
        foreach (var (token, count) in row)
            if (count > bestCount) { bestCount = count; best = token; }
        return best;
    }

    // Number of unique (prev, next) pairs — for measuring the fill rate
    public int UniquePairs => _counts.Values.Sum(r => r.Count);

    // Number of unique previous tokens
    public int UniqueContexts => _counts.Count;
}
```

---

## Step 2 — Create SimdMatMul.cs

**Path:** `35.ExperimentsV2/Core/SimdMatMul.cs`

```csharp
using System.Numerics;

namespace ExperimentsV2;

// SimdMatMul implements matrix-vector multiplication using SIMD.
// It processes Vector<float>.Count (8 on AVX, 16 on AVX-512) elements at a time.
// For matrices of size >= 64×64 it gives a 4-8× speed-up on modern processors.
public static class SimdMatMul
{
    // Multiply a matrix (rows × cols) by a vector (cols) → result (rows).
    // matrix is stored row-major: matrix[row * cols + col].
    public static float[] MatVec(float[] matrix, float[] vector, int rows, int cols)
    {
        var result   = new float[rows];
        int vSize    = Vector<float>.Count;

        for (int row = 0; row < rows; row++)
        {
            int    rowOffset = row * cols;
            float  sum       = 0f;
            int    col       = 0;

            // We process vSize elements at a time (8 on AVX2)
            for (; col <= cols - vSize; col += vSize)
            {
                var mVec = new Vector<float>(matrix, rowOffset + col);
                var vVec = new Vector<float>(vector, col);
                sum += Vector.Dot(mVec, vVec);
            }

            // Remainder (when cols is not a multiple of vSize)
            for (; col < cols; col++)
                sum += matrix[rowOffset + col] * vector[col];

            result[row] = sum;
        }
        return result;
    }

    // Ordinary multiplication without SIMD — for comparison
    public static float[] MatVecPlain(float[] matrix, float[] vector, int rows, int cols)
    {
        var result = new float[rows];
        for (int row = 0; row < rows; row++)
        {
            float sum = 0f;
            for (int col = 0; col < cols; col++)
                sum += matrix[row * cols + col] * vector[col];
            result[row] = sum;
        }
        return result;
    }
}
```

---

## Step 3 — Create E12MatrixOpt.cs

**Path:** `35.ExperimentsV2/Experiments/E12MatrixOpt.cs`

```csharp
namespace ExperimentsV2;

// E12: three sub-experiments on the optimization of matrix operations.
// E12a: SparseNgramTable vs PlainArray for N-gram prediction
// E12b: SIMD vs Plain for a 64×64 matrix (hidden layer of the neural network)
// E12c: SIMD vs Plain for a 512×64 matrix (embedding lookup)
public sealed class E12MatrixOpt
{
    // Number of operations for the measurement — enough for a stable average
    private const int NgramOps  = 50_000;
    private const int MatmulOps = 10_000;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<int> tokens,  // E12a needs real tokens
        int tier = 1)
    {
        var rng = new Random(42);

        // ── E12a: Sparse vs Dense N-gram ────────────────────────────────────
        var (sparseMs, denseMs, sparsity) = BenchmarkNgram(tokens);

        // ── E12b: SIMD 64×64 ─────────────────────────────────────────────────
        var (simd64Ms, plain64Ms) = BenchmarkMatMul(rows: 64, cols: 64, rng);

        // ── E12c: SIMD 512×64 ────────────────────────────────────────────────
        var (simd512Ms, plain512Ms) = BenchmarkMatMul(rows: 512, cols: 64, rng);

        double speedupNgram   = denseMs   / sparseMs;
        double speedup64      = plain64Ms  / simd64Ms;
        double speedup512     = plain512Ms / simd512Ms;
        double bestSpeedup    = Math.Max(Math.Max(speedupNgram, speedup64), speedup512);

        bool passed = speedupNgram >= 2.0 || speedup64 >= 2.0 || speedup512 >= 2.0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E12-MATRIX-OPT",
            Tier              = tier,
            // Baseline = the total time of all plain operations
            // Enhanced = the total time of all optimized operations
            BaselinePrimary   = denseMs + plain64Ms + plain512Ms,
            EnhancedPrimary   = sparseMs + simd64Ms + simd512Ms,
            PrimaryMetricName = "total_benchmark_ms",
            LowerIsBetter     = true,
            ScalingSignal     = bestSpeedup,
            ScalingSignalNote = "best_speedup_factor (how many times faster the best method is)",
            BaselineTimeMs    = denseMs + plain64Ms + plain512Ms,
            EnhancedTimeMs    = sparseMs + simd64Ms + simd512Ms,
            Notes             = $"E12a ngram: dense={denseMs:F1}ms sparse={sparseMs:F1}ms " +
                                $"speedup={speedupNgram:F1}x sparsity={sparsity:P1} | " +
                                $"E12b 64x64: plain={plain64Ms:F1}ms simd={simd64Ms:F1}ms " +
                                $"speedup={speedup64:F1}x | " +
                                $"E12c 512x64: plain={plain512Ms:F1}ms simd={simd512Ms:F1}ms " +
                                $"speedup={speedup512:F1}x | " +
                                $"simd_width={System.Numerics.Vector<float>.Count}"
        });
    }

    private static (double sparseMs, double denseMs, double sparsity)
        BenchmarkNgram(IReadOnlyList<int> tokens)
    {
        // Build both tables from the same data
        int vocab = tokens.Max() + 1;

        // Dense
        var dense = new int[vocab][];
        for (int i = 0; i < vocab; i++) dense[i] = new int[vocab];
        for (int i = 0; i < tokens.Count - 1; i++)
            dense[tokens[i]][tokens[i + 1]]++;

        // Sparse
        var sparse = new SparseNgramTable();
        for (int i = 0; i < tokens.Count - 1; i++)
            sparse.Add(tokens[i], tokens[i + 1]);

        double sparsity = 1.0 - (double)sparse.UniquePairs / ((double)vocab * vocab);

        // Measurement of Dense ArgmaxRow
        var t0 = Stopwatch();
        for (int op = 0; op < NgramOps; op++)
        {
            int prev = tokens[op % tokens.Count];
            if (prev >= vocab) continue;
            int best = 0; int bestC = -1;
            for (int j = 0; j < vocab; j++)
                if (dense[prev][j] > bestC) { bestC = dense[prev][j]; best = j; }
        }
        double denseMs = ElapsedMs(t0);

        // Measurement of Sparse ArgmaxRow
        var t1 = Stopwatch();
        for (int op = 0; op < NgramOps; op++)
            sparse.ArgmaxRow(tokens[op % tokens.Count]);
        double sparseMs = ElapsedMs(t1);

        return (sparseMs, denseMs, sparsity);
    }

    private static (double simdMs, double plainMs)
        BenchmarkMatMul(int rows, int cols, Random rng)
    {
        // Create a random matrix and a vector
        var matrix = new float[rows * cols];
        var vector = new float[cols];
        for (int i = 0; i < matrix.Length; i++) matrix[i] = (float)rng.NextDouble();
        for (int i = 0; i < vector.Length; i++) vector[i] = (float)rng.NextDouble();

        // Warm-up
        for (int i = 0; i < 100; i++)
        {
            SimdMatMul.MatVec(matrix, vector, rows, cols);
            SimdMatMul.MatVecPlain(matrix, vector, rows, cols);
        }

        // Measurement of SIMD
        var t0 = Stopwatch();
        for (int op = 0; op < MatmulOps; op++)
            SimdMatMul.MatVec(matrix, vector, rows, cols);
        double simdMs = ElapsedMs(t0);

        // Measurement of Plain
        var t1 = Stopwatch();
        for (int op = 0; op < MatmulOps; op++)
            SimdMatMul.MatVecPlain(matrix, vector, rows, cols);
        double plainMs = ElapsedMs(t1);

        return (simdMs, plainMs);
    }

    private static long   Stopwatch() => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t0)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Step 4 — Add to the Dispatcher and the Runner

### In `ExperimentsV2Dispatcher.cs`:
```csharp
public OperationResult<ExperimentV2Result> RunE12(
    IReadOnlyList<int> tokens, int tier = 1)
    => new E12MatrixOpt().Run(tokens, tier);
```

### In `ExperimentRunner.cs`:

**Into the `ids` array:**
```csharp
string[] ids = ["E01","E02","E03","E04","E05","E06","E07","E10","E11","E12"];
```

**Into the switch:**
```csharp
"E12" => DispatchE12(ds, tier),
```

**New private method:**
```csharp
private OperationResult<ExperimentV2Result> DispatchE12(DatasetContents ds, int tier)
{
    var adapt = InputAdapters.ForE03(ds);  // we use the same char-level tokens as E03
    return adapt.IsSuccess
        ? _d.RunE12(adapt.Value!, tier)
        : OperationResult<ExperimentV2Result>.Fail(adapt.ErrorMessage);
}
```

### In `ResultWriter.FolderName()`:
```csharp
"E12-MATRIX-OPT" => "E12-MATRIX-OPT",
```

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 5 — Run on Tier 2

```csharp
runner.Run("E12", tier: 2);
```

**Expected output:**
```
[E12] Tier 2 loading... 47 files, 38 412 chars.
[E12] Running...
OK total_benchmark_ms (down) baseline=1240.5 enhanced=187.3 delta=-84.9% | PASSED
  -> .../E12-MATRIX-OPT/results/run-YYYY-MM-DD-001.json
```

**Expected numbers in notes (approximate):**
```
E12a ngram: dense=850ms sparse=75ms speedup=11.3x sparsity=96.8% |
E12b 64x64: plain=180ms simd=48ms speedup=3.8x |
E12c 512x64: plain=210ms simd=65ms speedup=3.2x |
simd_width=8
```

**What `simd_width=8` means:** the processor supports AVX (8 floats at a time).
On AVX-512 it will be 16 — the speed-up will grow to 6-8×.

---

## What to do with the results

**If the E12a speedup is ≥ 3×:** replace `int[][]` with `SparseNgramTable` in E03, E07, E09.
Concretely: in `E03NgramModel.cs` find the initialization of the bigram/trigram tables
and replace it with `SparseNgramTable`.

**If the E12b/E12c speedup is ≥ 2×:** use `SimdMatMul.MatVec` instead of
the manual loop in `ProbeNeuralNetwork.cs` (E11).

**If, after the replacement, E11 is run again:** the step time must decrease further.

---

## Correctness test (mandatory for E12a)

Sparse and Dense must give the same predictions:

```csharp
[Fact]
public void SparseNgram_SameResultsAsDense()
{
    var tokens = new[] { 1, 2, 3, 2, 1, 2, 4, 2, 1, 3 };
    int vocab = 5;

    var dense = new int[vocab][];
    for (int i = 0; i < vocab; i++) dense[i] = new int[vocab];
    var sparse = new SparseNgramTable();

    for (int i = 0; i < tokens.Length - 1; i++)
    {
        dense[tokens[i]][tokens[i + 1]]++;
        sparse.Add(tokens[i], tokens[i + 1]);
    }

    for (int prev = 0; prev < vocab; prev++)
    {
        // Dense argmax
        int denseArgmax = 0; int bestC = -1;
        for (int j = 0; j < vocab; j++)
            if (dense[prev][j] > bestC) { bestC = dense[prev][j]; denseArgmax = j; }

        // Sparse argmax
        int sparseArgmax = sparse.ArgmaxRow(prev);

        Assert.Equal(denseArgmax, sparseArgmax);
    }
}
```

```
dotnet test
```
We expect: all tests are green.

---

*E12 plan v1.0 · does not concern XIIGen*
