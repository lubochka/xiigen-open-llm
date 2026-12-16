# 33.MatrixAlgorithms - implementation documentation

Status: D1I documented - sub-agent pass pending parent review.

`33.MatrixAlgorithms` is a library of numerical algorithms: dense matrices, the decompositions LU/QR/SVD, sparse CSR operations, low-rank compression and int8 quantization. It is needed as infrastructure for training, inference, weight analysis and model compression. This is not a trainable semantic unit, not `ILearningMachine`, not `ILogicalUnit` and not a reasoning mechanism: the algorithms here deterministically transform numbers and return a mathematical result or `OperationResult` with an error.

The main thought for Luba: if a matrix in this project was decomposed, multiplied or compressed, this proves the work of a numerical helper. This does not prove that a model was trained, that an answer became smart, or that trainable product behavior appeared.

## 1. A simple UML scheme for draw.io

```plantuml
@startuml
title 33.MatrixAlgorithms - numerical infrastructure

class "DenseMatrix" as DenseMatrix {
  Rows
  Columns
  this[row,column]
  MultiplyVector(vector)
}

class "NumericalUtilities" as NumericalUtilities {
  Multiply(a,b)
  Transpose(m)
  FrobeniusNorm(matrix)
  NormalizeInPlace(vector)
}

interface "IMatrixDecomposer" as IMatrixDecomposer {
  Decompose(matrix, rows, columns)
}

class "LuDecompositionService" as LuDecompositionService
class "QrDecompositionService" as QrDecompositionService
class "SingularValueDecompositionService" as SingularValueDecompositionService

class "CsrSparseMatrix" as CsrSparseMatrix {
  Values
  ColIndices
  RowPointers
  MultiplyVector(vector)
  ToDenseArray()
}

class "SparseMatrixMultiplier" as SparseMatrixMultiplier {
  Multiply(a,b)
}

class "SvdWeightCompressor" as SvdWeightCompressor {
  Compress(weightMatrix, rows, columns, targetRank)
  Decompress(compressed)
}

class "Int8Quantizer" as Int8Quantizer {
  Quantize(weights, rows, columns)
  Dequantize(quantized)
}

class "MatrixAlgorithmsDispatcher" as MatrixAlgorithmsDispatcher {
  AvailableAlgorithms
  Dispatch(algorithmName, request)
}

class "DecompositionResult" as DecompositionResult
class "CompressedWeightMatrix" as CompressedWeightMatrix
class "QuantizedWeightMatrix" as QuantizedWeightMatrix

IMatrixDecomposer <|.. LuDecompositionService
IMatrixDecomposer <|.. QrDecompositionService
IMatrixDecomposer <|.. SingularValueDecompositionService

LuDecompositionService --> DenseMatrix : a copy of the input matrix
QrDecompositionService --> DenseMatrix : R and Q
SingularValueDecompositionService --> DenseMatrix : a work copy and vectors
SingularValueDecompositionService --> NumericalUtilities : norm/normalize/deflate
CsrSparseMatrix --> "SparseMatrixData" : ToData()
SparseMatrixMultiplier --> CsrSparseMatrix : CSR x CSR
SvdWeightCompressor --> SingularValueDecompositionService : through the truncated SVD family
SvdWeightCompressor --> CompressedWeightMatrix : U/S/V factors
Int8Quantizer --> QuantizedWeightMatrix : scale/zeroPoint/int8
MatrixAlgorithmsDispatcher --> IMatrixDecomposer : route lu/qr/svd
MatrixAlgorithmsDispatcher --> SvdWeightCompressor : route compress/decompress
MatrixAlgorithmsDispatcher --> Int8Quantizer : route quantize

note right of DenseMatrix
FULL: stores a dense matrix
in a flat row-major double[].
Contains no training algorithms.
end note

note right of LuDecompositionService
FULL: LU with partial pivoting.
Returns L/U or an error
for non-square/singular.
end note

note right of QrDecompositionService
FULL: thin QR through
Householder reflections.
end note

note right of SingularValueDecompositionService
FULL/simple: full SVD through
power iteration deflation.
Suits small/medium matrices.
end note

note right of CsrSparseMatrix
FULL: CSR storage,
vector multiply and dense export.
end note

note right of SvdWeightCompressor
FULL as a utility:
low-rank approximation,
not training evidence.
end note

note right of MatrixAlgorithmsDispatcher
FULL: a single route point
by the name of the algorithm.
end note
@enduml
```

Legend:

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `DenseMatrix` | Stores a dense matrix in one `double[]` and translates `(row, column)` into an index of the array. | Full storage utility | `33.MatrixAlgorithms/Core/DenseMatrix.cs` |
| `NumericalUtilities` | Common operations: multiply, transpose, norms, dot product, normalize, deflation, identity. | Full math utility | `33.MatrixAlgorithms/Core/NumericalUtilities.cs` |
| `IMatrixDecomposer` | A single contract for LU/QR/SVD: input matrix/rows/columns, output `DecompositionResult`. | Full contract | `33.MatrixAlgorithms/Fabric/Interfaces.cs` |
| `LuDecompositionService` | Does an LU decomposition for square matrices with partial pivoting. | Full deterministic algorithm utility | `33.MatrixAlgorithms/Families/01-Decomposition/LuDecompositionService.cs` |
| `QrDecompositionService` | Does a thin QR through Householder reflections for `rows >= columns`. | Full deterministic algorithm utility | `33.MatrixAlgorithms/Families/01-Decomposition/QrDecompositionService.cs` |
| `SingularValueDecompositionService` | Does a full singular value decomposition through power iteration deflation. | Full but simple implementation for small/medium matrices | `33.MatrixAlgorithms/Families/01-Decomposition/SingularValueDecompositionService.cs` |
| `CsrSparseMatrix` | Stores a sparse matrix in CSR arrays and multiplies by a dense vector. | Full storage/operation utility | `33.MatrixAlgorithms/Families/02-Sparse/CsrSparseMatrix.cs` |
| `SparseMatrixMultiplier` | Multiplies two CSR matrices through row dictionaries. | Full deterministic utility | `33.MatrixAlgorithms/Families/02-Sparse/SparseMatrixMultiplier.cs` |
| `SvdWeightCompressor` | Compresses a dense weight matrix through truncated SVD and restores an approximation. | Full compression utility | `33.MatrixAlgorithms/Families/03-LowRankCompression/SvdWeightCompressor.cs` |
| `Int8Quantizer` | Converts weights from `double` into signed 8-bit values and back. | Full quantization utility | `33.MatrixAlgorithms/Families/03-LowRankCompression/Int8Quantizer.cs` |
| `MatrixAlgorithmsDispatcher` | Accepts `algorithmName` and a request dictionary, then calls the needed service. | Full routing boundary | `33.MatrixAlgorithms/Dispatcher/MatrixAlgorithmsDispatcher.cs` |

## 2. Simulations of connections and branches

| Connection/branch | Example input | What happens now | Expected result | What must not be accepted as a proof |
|---|---|---|---|---|
| `DenseMatrix` -> decomposition service | `double[] [2,1,1,4]`, `rows=2`, `columns=2` | The service creates a copy of `new DenseMatrix((double[])matrix.Clone(), rows, columns)`. | The original array of the caller does not change; the algorithm works with flat row-major storage. | This is not a tensor autograd and not a training state. |
| `LuDecompositionService` -> `DecompositionResult` success | A square nonsingular matrix 3x3 | Checks the square/input length, looks for a pivot, zeroes below the diagonal, extracts L/U. | `FactorOne=L`, `FactorTwo=U`, `AlgorithmName="LU with partial pivoting"`. | LU must not be considered a proof of the quality of a model; this is only a factorization of numbers. |
| `LuDecompositionService` error branch | `rows=2`, `columns=3` | The branch `rows != columns`. | `OperationResult.Fail`, code `NOT_SQUARE`. | A shape error must not be hidden as a successful algorithm run. |
| `LuDecompositionService` singular branch | Two identical rows | The pivot is less than `1e-12`. | `OperationResult.Fail`, code `SINGULAR_MATRIX`. | JSON/report must not be accepted as algorithm evidence without a check of the error code. |
| `QrDecompositionService` -> `DecompositionResult` | Matrix 4x2 | Zeroes below the diagonal through Householder vectors and builds a thin Q. | `Q` shape 4x2, `R` upper triangular, `Q*R ~= A`. | QR does not choose a semantic route and is not a learned unit. |
| `QrDecompositionService` underdetermined branch | Matrix 2x3 | The check `rows < columns`. | `OperationResult.Fail`, code `UNDERDETERMINED`. | Least-squares coverage for such a shape must not be claimed without a separate solver behavior. |
| `SingularValueDecompositionService` -> `NumericalUtilities` | Matrix 3x2 | Looks for singular triplets, deflates the work matrix, sorts the singular values descending. | `U`, `S`, `V` in `DecompositionResult`; reconstruction possible. | SVD directions do not mean semantic understanding. |
| `CsrSparseMatrix` -> dense vector | CSR identity 3x3 and the vector `[2,3,4]` | Goes over `RowPointers[row]..RowPointers[row+1]`, sums the non-zero values. | Returns `[2,3,4]`. | Sparse storage does not prove training or graph reasoning. |
| `SparseMatrixMultiplier` -> `CsrSparseMatrix` | `diag(1,2)` x `diag(3,4)` | Accumulates the result row in dictionaries, sorts the columns, throws near-zero away. | Dense result `[3,0,0,8]`. | This is a deterministic multiplication, not a trainable shortcut. |
| `SvdWeightCompressor` -> `CompressedWeightMatrix` | 4x4 rank-2 matrix, `targetRank=2` | Delegates to the truncated SVD, saves U/S/V and the reconstruction error. | Decompress restores the matrix approximately/exactly for a low-rank case. | Compressed weights must not be considered a trained model asset without manifest/checkpoint/runtime evidence. |
| `Int8Quantizer` uniform branch | weights `[3.14,3.14,3.14,3.14]` | `max-min < 1e-15`, returns zeros, scale 1, max error 0. | Lossless for uniform weights. | A zero error on one case must not be passed off as the quality of quantization on all models. |
| `MatrixAlgorithmsDispatcher` success route | `algorithmName="LU"`, request with matrix/rows/columns | Lowercase/trim name, routes to `"lu"` branch. | Success dictionary with key `"result"`. | The dispatcher route does not replace a test of the LU algorithm itself. |
| `MatrixAlgorithmsDispatcher` unknown route | `algorithmName="not-a-real-algorithm"` | Falls through `_` branch. | `OperationResult.Fail`, code `UNKNOWN_ALGORITHM`. | An unknown name must not be accepted as a no-op success. |

## 3. Algorithms without code in plain language

### Algorithm A: a dense matrix as flat row-major storage

Analogy: this is a table laid on one long tape: first the whole first row, then the whole second one. To find the cell `(row, column)`, the width of a row has to be known.

Passport:

| Field | Value |
|---|---|
| Class | `DenseMatrix` |
| Methods | `DenseMatrix(int rows, int columns)`, `DenseMatrix(double[] existingData, int rows, int columns)`, the indexer `this[int row, int column]`, `MultiplyVector(double[] vector)` |
| File and lines | `33.MatrixAlgorithms/Core/DenseMatrix.cs:21-59`, `33.MatrixAlgorithms/Core/DenseMatrix.cs:110-125` |
| Input | rows/columns or an existing `double[]`; for vector multiply `double[] vector` of the length `Columns` |
| Output | A matrix with `Rows`, `Columns`, the backing array; or `double[]` of the length `Rows` |
| Status | Full storage/math utility |

Steps:
1. The constructor checks positive dimensions or a sufficient length of the existing array.
2. The indexer translates `(row, column)` into `row * Columns + column`.
3. `AsArray()` returns the actual backing array, not a copy.
4. `MultiplyVector` checks the length of the vector, then computes the dot product for every row.

What it does not do: it does not store gradients, does not learn, does not choose an algorithm, is not a tensor engine.

### Algorithm B: LU decomposition with partial pivoting

Analogy: we solve a system of equations, but before each step we swap rows so as to divide by the most stable available pivot and not by almost zero.

Passport:

| Field | Value |
|---|---|
| Class | `LuDecompositionService` |
| Method | `Decompose(double[] matrix, int rows, int columns)` |
| File and lines | `33.MatrixAlgorithms/Families/01-Decomposition/LuDecompositionService.cs:21-151` |
| Input | `matrix` flat row-major, `rows`, `columns`; example 3x3 `[2,1,1,4,3,3,8,7,9]` |
| Output | `OperationResult<DecompositionResult>`: success with L/U or a failure `NOT_SQUARE`, `BAD_INPUT`, `SINGULAR_MATRIX` |
| Status | Full deterministic numerical algorithm |

Steps:
1. If `rows != columns`, returns `NOT_SQUARE`.
2. If the input array is shorter than `rows * columns`, returns `BAD_INPUT`.
3. Clones the matrix into `DenseMatrix work`.
4. For every `step` looks for the row with the maximum absolute pivot in the current column.
5. If the pivot is `< 1e-12`, returns `SINGULAR_MATRIX`.
6. If the pivot row found differs, swaps the rows.
7. For the rows below the pivot computes the multiplier, puts it into the lower triangle and updates the remaining columns.
8. After the elimination lays the combined `work` out into `lData` and `uData`.
9. Saves `"lu-last"`, writes the event `matrix.lu.completed`, returns `Ok(result)`.

What it does not do: it does not solve a semantic task, does not update model weights, does not prove training success.

### Algorithm C: QR decomposition through Householder reflections

Analogy: we take an inclined ruler of data and reflect it step by step so that zeros stay below the diagonal and the useful form becomes upper triangular.

Passport:

| Field | Value |
|---|---|
| Class | `QrDecompositionService` |
| Method | `Decompose(double[] matrix, int rows, int columns)` |
| File and lines | `33.MatrixAlgorithms/Families/01-Decomposition/QrDecompositionService.cs:20-108` |
| Input | Flat row-major matrix, usually `rows >= columns`; example 4x2 `[1,2,3,4,5,6,7,8]` |
| Output | `OperationResult<DecompositionResult>` with thin `Q` and `R`, or `UNDERDETERMINED`/`BAD_INPUT` |
| Status | Full deterministic numerical algorithm |

Steps:
1. Checks `rows >= columns`; otherwise `UNDERDETERMINED`.
2. Checks the length of the input array.
3. Creates `r` as a copy of the input and `q` as an identity matrix.
4. For every column takes the sub-column from the diagonal down.
5. Computes the Householder vector `(v, tau)`.
6. Applies the reflection to `r` to zero the elements below the diagonal.
7. Applies the reflections in the reverse order to accumulate `q`.
8. Takes the thin Q: `rows x columns`.
9. In `R` forcibly sets the entries below the diagonal to 0.
10. Saves `"qr-last"`, logs `matrix.qr.completed`, returns the result.

What it does not do: it does not solve ML quality, is not a route selector, does not guarantee production-scale numerical stability beyond current tests.

### Algorithm D: full SVD through power iteration deflation

Analogy: a matrix as a set of directions of stretching. First we look for the strongest direction, subtract it from the matrix, then look for the next.

Passport:

| Field | Value |
|---|---|
| Class | `SingularValueDecompositionService` |
| Methods | `Decompose(double[] matrix, int rows, int columns)`, internal `FindOneSingularTriplet(DenseMatrix a, Random rng)` |
| File and lines | `33.MatrixAlgorithms/Families/01-Decomposition/SingularValueDecompositionService.cs:27-122`, `33.MatrixAlgorithms/Families/01-Decomposition/SingularValueDecompositionService.cs:128-176` |
| Input | Flat row-major matrix, positive rows/columns |
| Output | `OperationResult<DecompositionResult>` with `U`, `S`, `V`, sorted singular values |
| Status | A full simple SVD utility for small/medium matrices |

Steps:
1. Checks positive dimensions and the input length.
2. Computes `rank = Math.Min(rows, columns)`.
3. Uses the fixed seed `Random(42)` for reproducibility.
4. Clones the matrix into the mutable `work`.
5. For every rank slot calls `FindOneSingularTriplet`.
6. Inside, the triplet search alternates `A*v`, normalize, `A^T*u`, normalize until convergence by tolerance.
7. Saves `sigma`, `u`, `v`.
8. Subtracts the contribution through `NumericalUtilities.DeflateInPlace`.
9. Sorts the singular values descending together with the vectors.
10. Packs U/V flat row-major and returns `DecompositionResult`.

What it does not do: it does not train embeddings, does not evaluate the semantic importance of a text, does not prove the usefulness of compression on a real model without downstream QA.

### Algorithm E: CSR sparse matrix and CSR multiplication

Analogy: instead of storing a whole table with zeros we record only the non-zero numbers and where they lie. The multiplication goes only over these non-zero places.

Passport:

| Field | Value |
|---|---|
| Classes | `CsrSparseMatrix`, `SparseMatrixMultiplier` |
| Methods | `MultiplyVector(double[] vector)`, `ToDenseArray()`, `Multiply(CsrSparseMatrix a, CsrSparseMatrix b)` |
| File and lines | `33.MatrixAlgorithms/Families/02-Sparse/CsrSparseMatrix.cs:34-87`, `33.MatrixAlgorithms/Families/02-Sparse/SparseMatrixMultiplier.cs:13-80` |
| Input | CSR arrays: `Values`, `ColIndices`, `RowPointers`, dimensions; or two CSR matrices |
| Output | Dense vector, dense array, or `OperationResult<CsrSparseMatrix>` |
| Status | Full sparse math utility |

The steps of CSR vector:
1. Checks `vector.Length == Columns`.
2. For every row takes the non-zero slice by `RowPointers`.
3. Sums `Values[ptr] * vector[ColIndices[ptr]]`.
4. Returns the dense result vector.

The steps of CSR x CSR:
1. Checks `a.Columns == b.Rows`; otherwise `DIMENSION_MISMATCH`.
2. For every row of A creates a dictionary of result columns.
3. For every non-zero `a_ij` goes over the row `j` of B.
4. Accumulates `result[i][k] += a_ij * b_jk`.
5. Sorts the columns, skips near-zero, assembles the CSR arrays.

What it does not do: the sparse path is not graph reasoning or retrieval quality; this is storing and multiplying numbers.

### Algorithm F: SVD weight compression and restoration

Analogy: we try to describe a large table of weights by several main directions. This resembles a short map instead of a full photograph: usually it takes less space, but a loss of details is possible.

Passport:

| Field | Value |
|---|---|
| Class | `SvdWeightCompressor` |
| Methods | `Compress(double[] weightMatrix, int rows, int columns, int targetRank)`, `Decompress(CompressedWeightMatrix compressed)` |
| File and lines | `33.MatrixAlgorithms/Families/03-LowRankCompression/SvdWeightCompressor.cs:21-63`, `33.MatrixAlgorithms/Families/03-LowRankCompression/SvdWeightCompressor.cs:68-103` |
| Input | Dense weight matrix, dimensions, `targetRank`; or `CompressedWeightMatrix` |
| Output | `OperationResult<CompressedWeightMatrix>` or a reconstructed `double[]` |
| Status | Full compression utility |

Steps:
1. `Compress` calls the truncated SVD service for top rank singular triplets.
2. If the SVD failed, returns the mapped failure.
3. Packs U, the singular values and V into `CompressedWeightMatrix`.
4. Saves `"svd-compress-last"`, logs the event and returns the compressed result.
5. `Decompress` checks that `SingularValues.Length == rank`.
6. For every singular component adds `sigma * u[r] * v[c]` into the reconstructed matrix.

What it does not do: a compressed matrix is not a checkpoint manifest and does not prove that the model quality was kept after the compression.

### Algorithm G: int8 quantization and dequantization

Analogy: instead of an exact weight with many digits we put it on a scale of 256 divisions. It takes less memory, but the value becomes approximate.

Passport:

| Field | Value |
|---|---|
| Class | `Int8Quantizer` |
| Methods | `Quantize(double[] weights, int rows, int columns)`, `Dequantize(QuantizedWeightMatrix quantized)` |
| File and lines | `33.MatrixAlgorithms/Families/03-LowRankCompression/Int8Quantizer.cs:16-71`, `33.MatrixAlgorithms/Families/03-LowRankCompression/Int8Quantizer.cs:76-85` |
| Input | Dense weights and shape; or `QuantizedWeightMatrix` |
| Output | `QuantizedWeightMatrix` with `sbyte[]`, `Scale`, `ZeroPoint`, `MaxAbsoluteError`; or approximate `double[]` |
| Status | Full quantization utility |

Steps:
1. Checks that `weights.Length >= rows * columns`.
2. Finds min/max over the used weights.
3. If all weights are almost identical, returns zero quantized values, scale 1, max error 0.
4. Otherwise computes `scale = (max-min)/255`.
5. Computes and clamps `zeroPoint`.
6. Rounds every weight into the signed byte range `[-128,127]`.
7. Computes the max absolute reconstruction error.
8. `Dequantize` restores the approximate value `(quantized - ZeroPoint) * Scale`.

What it does not do: quantization does not prove that the compressed model remains accurate; a model-level validation is needed.

### Algorithm H: the single dispatcher/fabric boundary

Analogy: this is a registration desk. The user says the name of the service `"lu"` or `"quantize"`, and the desk passes the request to the needed specialist and returns one envelope.

Passport:

| Field | Value |
|---|---|
| Class | `MatrixAlgorithmsDispatcher` |
| Method | `Dispatch(string algorithmName, Dictionary<string, object> request)` |
| File and lines | `33.MatrixAlgorithms/Dispatcher/MatrixAlgorithmsDispatcher.cs:16-80`, `33.MatrixAlgorithms/Dispatcher/MatrixAlgorithmsDispatcher.cs:179-235` |
| Input | Algorithm name plus dictionary keys like `matrix`, `rows`, `columns`, `targetRank`, `weights` |
| Output | `OperationResult<Dictionary<string, object>>` with `"result"` and sometimes `"error"`/`"maxError"` |
| Status | Full route utility |

Steps:
1. Stores `AvailableAlgorithms`.
2. In `Dispatch` normalizes the name via lowercase/trim.
3. Switch routes to LU/QR/SVD/sparse/compression/quantization helpers.
4. Unknown name returns `UNKNOWN_ALGORITHM`.
5. Missing typed request keys return `MISSING_KEY`.
6. Service failures are mapped back into dispatcher result.

What it does not do: the dispatcher does not choose the best algorithm intellectually and is not a trainable router.

## 4. Short code quotes and an explanation

`33.MatrixAlgorithms/Core/DenseMatrix.cs:51-59` shows the storage contract:

```csharp
public double this[int row, int column]
{
    get => _data[row * Columns + column];
    set => _data[row * Columns + column] = value;
}
public double[] AsArray() => _data;
```

Why it matters: it is visible that a matrix is flat row-major storage, and `AsArray` returns the actual array. This proves the storage behavior but does not prove the numerical correctness of the algorithms.

`33.MatrixAlgorithms/Families/01-Decomposition/LuDecompositionService.cs:23-35` shows the LU guards and the copy:

```csharp
if (rows != columns)
    return OperationResult<DecompositionResult>.Fail(..., "NOT_SQUARE");
...
var work = new DenseMatrix((double[])matrix.Clone(), rows, columns);
```

Why it matters: LU honestly refuses a non-square input and does not change the original matrix. This does not prove model training, only a safe input boundary.

`33.MatrixAlgorithms/Families/01-Decomposition/LuDecompositionService.cs:60-88` shows the pivot/singular/elimination branch:

```csharp
if (largestValue < 1e-12)
    return OperationResult<DecompositionResult>.Fail(..., "SINGULAR_MATRIX");
...
double multiplier = work[eliminationRow, step] / work[step, step];
work[eliminationRow, step] = multiplier;
```

Why it matters: `1e-12` is a practical numerical threshold for a singular pivot; the multiplier becomes an L entry. This does not prove robustness on all ill-conditioned matrices.

`33.MatrixAlgorithms/Families/01-Decomposition/QrDecompositionService.cs:42-59` shows the Householder loop:

```csharp
for (int col = 0; col < columns; col++)
{
    ...
    var (v, tau) = HouseholderReflection.Compute(subColumn);
    HouseholderReflection.ApplyFromLeft(r, v, tau, col, col);
}
```

Why it matters: QR is really built through reflections and not through a placeholder. This does not prove the least-squares behavior by itself; the solver has separate tests.

`33.MatrixAlgorithms/Families/01-Decomposition/SingularValueDecompositionService.cs:53-64` shows the SVD deflation:

```csharp
var (u, sigma, v) = FindOneSingularTriplet(work, rng);
singularValues[k] = sigma;
...
NumericalUtilities.DeflateInPlace(work, sigma, u, v);
```

Why it matters: after every singular direction found its contribution is subtracted, so that the next pass finds the next direction. This does not prove a production-grade SVD for huge matrices.

`33.MatrixAlgorithms/Families/02-Sparse/CsrSparseMatrix.cs:55-64` shows the CSR vector multiply:

```csharp
for (int row = 0; row < Rows; row++)
{
    double sum = 0.0;
    for (int ptr = RowPointers[row]; ptr < RowPointers[row + 1]; ptr++)
        sum += Values[ptr] * vector[ColIndices[ptr]];
    result[row] = sum;
}
```

Why it matters: the operation goes only over the non-zero ranges. This proves a sparse computation path but does not prove graph intelligence.

`33.MatrixAlgorithms/Families/02-Sparse/SparseMatrixMultiplier.cs:31-49` shows the CSR x CSR accumulation:

```csharp
for (int rowA = 0; rowA < a.Rows; rowA++)
{
    for (int ptrA = a.RowPointers[rowA]; ptrA < a.RowPointers[rowA + 1]; ptrA++)
    {
        int colA = a.ColIndices[ptrA];
        ...
        slot += valueA * valueB;
```

Why it matters: the result is built through non-zero pairs, without a dense allocation. This does not prove performance on large production sparse graphs.

`33.MatrixAlgorithms/Families/03-LowRankCompression/SvdWeightCompressor.cs:25-45` shows the compression path:

```csharp
var svdResult = _tsvdService.DecomposeRank(weightMatrix, rows, columns, targetRank);
...
var compressed = new CompressedWeightMatrix(
    d.FactorOne, ... d.FactorTwo, d.FactorThree!, "TruncatedSVD",
    d.ReconstructionError);
```

Why it matters: the compressor delegates to a real truncated SVD and saves U/S/V. This does not prove that the compressed model still passes task-level QA.

`33.MatrixAlgorithms/Families/03-LowRankCompression/Int8Quantizer.cs:34-71` shows the quantization branches:

```csharp
if (maxWeight - minWeight < 1e-15)
{
    var trivial = new sbyte[count];
    return new QuantizedWeightMatrix(trivial, 1.0, 0, rows, columns, 0.0);
}
...
rawQ = Math.Clamp(rawQ, -128, 127);
```

Why it matters: the uniform weights branch is lossless, the ordinary branch clamps into the signed byte range. This does not prove quality preservation for a neural network.

`33.MatrixAlgorithms/Dispatcher/MatrixAlgorithmsDispatcher.cs:54-79` shows the route boundary:

```csharp
string name = algorithmName.ToLowerInvariant().Trim();
return name switch
{
    "lu" => RunDecomposition(new LuDecompositionService(_storage, _logger), request),
    ...
    _ => OperationResult<Dictionary<string, object>>.Fail(..., "UNKNOWN_ALGORITHM")
};
```

Why it matters: the dispatcher is case-insensitive and fail-fast for unknown algorithms. This is not trainable algorithm selection.

## 5. QA, tests and honest gaps

The tests were not launched in D1I because of the limit of the work order. Below is a source mapping over the existing tests.

| Evidence | What it covers | Honest gap |
|---|---|---|
| `Tests/MatrixAlgorithmsTests.cs:73-190` | LU: reconstruction finite/permuted rows, L diagonal, U upper triangular, singular/non-square failures, event/storage. | Does not prove the behaviour on all ill-conditioned matrices. |
| `Tests/MatrixAlgorithmsTests.cs:283-348` | QR: `Q*R ~= A`, `Q^T*Q=I`, R upper triangular, event. | Does not cover very large rectangular matrices. |
| `Tests/MatrixAlgorithmsTests.cs:397-469` | SVD: singular values descending, U orthonormal, reconstruction, event. | Does not prove performance/accuracy on production-size matrices. |
| `Tests/MatrixAlgorithmsTests.cs:693-738` | CSR multiplication: identity x matrix and known diag product. | Does not cover all sparse cancellation/order edge cases. |
| `Tests/MatrixAlgorithmsTests.cs:818-853` | SVD compressor: rank-2 roundtrip, compressed structure shape. | Shape test honestly notes rank-5 identity may store 105 values vs dense 100; not a universal memory-saving proof. |
| `Tests/MatrixAlgorithmsTests.cs:857-890` | Int8 quantizer: signed byte range, approximate roundtrip, uniform zero error. | Does not prove model-level accuracy after quantization. |
| `Tests/MatrixAlgorithmsTests.cs:949-1044` | Dispatcher: routes `"lu"`, unknown name failure, missing key failure, algorithm list, case-insensitive names. | Does not prove every route's algorithm quality; only dispatcher boundary. |

## 6. Checks against false readiness

- `33.MatrixAlgorithms` must not be considered a trainable unit. There is no `ILearningMachine`, `ILogicalUnit`, train/export/import/checkpoint lifecycle here.
- A successful LU/QR/SVD must not be accepted as a proof that a model was trained or began to understand text.
- A deterministic helper must not be hidden as trainable semantic reasoning: dispatcher, sparse multiply, quantizer and decompositions are math infrastructure.
- A JSON/report/smoke/static grep must not be accepted as real algorithm quality evidence. Algorithm quality needs numeric assertions, reconstruction checks, error codes and runtime tests.
- Compression success for a real model must not be claimed without downstream checkpoint/model QA, reload, metrics and task evaluation.
- `AvailableAlgorithms` must not be considered a proof of the implementation of every algorithm; it is only a list of route names.

## 7. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `DenseMatrix` | `33.MatrixAlgorithms/Core/DenseMatrix.cs` | Full utility | Constructors, row-major indexer, row/column extraction, row swap, clone, vector multiply. |
| `NumericalUtilities` | `33.MatrixAlgorithms/Core/NumericalUtilities.cs` | Full utility | Matrix multiply/transpose, norms, dot product, normalize, outer product, deflation, random matrix, identity. |
| `DecompositionResult`, `CompressedWeightMatrix`, `QuantizedWeightMatrix` | `33.MatrixAlgorithms/Core/Types.cs` | Full DTOs | Carry factor matrices, sparse data, compressed weights, quantized weights and spectral reports. |
| `LuDecompositionService` | `33.MatrixAlgorithms/Families/01-Decomposition/LuDecompositionService.cs` | Full algorithm utility | LU with partial pivoting, square/input guards, singular pivot failure, storage/event side effects. |
| `QrDecompositionService` | `33.MatrixAlgorithms/Families/01-Decomposition/QrDecompositionService.cs` | Full algorithm utility | Thin QR through Householder reflections with underdetermined/input guards and event. |
| `SingularValueDecompositionService` | `33.MatrixAlgorithms/Families/01-Decomposition/SingularValueDecompositionService.cs` | Full simple SVD utility | Power iteration deflation, fixed seed, sorted singular values, U/S/V output. |
| `CsrSparseMatrix` | `33.MatrixAlgorithms/Families/02-Sparse/CsrSparseMatrix.cs` | Full sparse utility | CSR storage, vector multiply, dense export, `SparseMatrixData` export. |
| `SparseMatrixMultiplier` | `33.MatrixAlgorithms/Families/02-Sparse/SparseMatrixMultiplier.cs` | Full sparse utility | CSR x CSR multiplication with dimension failure branch. |
| `SvdWeightCompressor` | `33.MatrixAlgorithms/Families/03-LowRankCompression/SvdWeightCompressor.cs` | Full compression utility | Compress via truncated SVD, decompress U/S/V approximation, validation for bad compressed rank. |
| `Int8Quantizer` | `33.MatrixAlgorithms/Families/03-LowRankCompression/Int8Quantizer.cs` | Full quantization utility | Quantize to signed byte range, uniform branch, dequantize with scale/zero point. |
| `MatrixAlgorithmsDispatcher` | `33.MatrixAlgorithms/Dispatcher/MatrixAlgorithmsDispatcher.cs` | Full routing utility | Case-insensitive algorithm routing, known route list, missing-key and unknown-name failures. |

## 8. Summary for Luba

`33.MatrixAlgorithms` is a useful foundation component: it gives the project its own C# implementations for matrix decompositions, sparse storage/multiply and compression helpers. It is right to use it as numerical infrastructure under training/compression/model analysis. It must not be described as a trained model, a semantic router or a proof that product-level ML behavior works.

Documentation status: draft/pass for D1I sub-agent; parent review pending.
Last verified against source: 2026-06-08.
Known gaps: no fresh test run by work-order rule; no production-scale numerical benchmark evidence in this documentation slice.
