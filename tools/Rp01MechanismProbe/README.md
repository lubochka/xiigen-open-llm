# MICRO-KNN-ORDER-01

An isolated diagnostic runner for E-01 from `docs/plans/replanning-possible-diffs/05-small-discriminating-experiments.md`.

It uses the real `KnnLogicalUnit.cs` through a Compile Link and project references to the core contracts, Tokenizer and VectorSearch. There is no copy of the vector/search algorithm. Reflection only reads the private tokenizer/index and calls the real private Vectorize; the product code does not change.

```powershell
dotnet build tools/Rp01MechanismProbe/Rp01MechanismProbe.csproj -c Release --nologo
dotnet tools/Rp01MechanismProbe/bin/Release/net9.0/Rp01MechanismProbe.dll <core-root> <fixture-json> <new-output-directory>
```

The runner fixes intent/recipe/hashes before Train, checks the preflight and stops on an unconfirmed bag-order premise. With the preflight fulfilled: three A/B rebuilds, a label flip and a disk recipe replay; a maximum of 8 Train / 128 ExecuteAsync, zero Student/Teacher/DPO. A scientific negative is not an error of the process. A technical error returns exit 1.

The HNSW RNG stays unseeded; the ANN difference is exploratory. The exact cosine control uses the core `BruteForceIndex` on the actual core vectors. A recipe replay is not a cold binary restore. The known labels are not used by the extractor: it accepts only the raw input and returns a FIRST_ACTION predicate.

All results are written into a new research directory; an existing intent must not be overwritten. The saved index/tokenizer/vectors serve as evidence; the ordinary consumer is not reconfigured by this tool.
