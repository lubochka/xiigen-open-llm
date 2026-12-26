# Experiments — Scale 2 plan
## What exactly to do next

**Project:** llm-mvp-core — subproject 34.Experiments\
**This document does not concern XIIGen.**

---

## State after Scale 0

| Exp. | Scale 0 | What to do next |
|---|---|---|
| E01 | ✅ +33.0% | Run Scale 1 |
| E02 | ✅ +11.0% | Run Scale 1 |
| E03 | ✅ +14.4% | Run Scale 1 |
| E04 | ⏭ SKIPPED | Run Scale 3 (~100K tokens needed) |
| E05 | ❌ -12.5% | Run Scale 2 (~30K tokens needed) |
| E06 | ✅ +30.4% | Run Scale 1 |

**progress.json is outdated**: it shows old E01 results (passed: false). Update it.

---

## Task 1 — Correct DatasetLoader Scale 2

**File:** `Infrastructure/DatasetLoader.cs`

**Problem:** the current Scale 2 reads `01+02+05+07+09` = **~8 000 BPE tokens**.\
This is not enough for E05 (10+ observations per cell of the cluster matrix are needed).

**Calculation:**

```
Current Scale 2:
  01.Tokenizer      ~1 566 BPE
  02.DatasetPipeline ~1 535 BPE
  05.Embeddings      ~1 015 BPE
  07.GraphEngine     ~1 937 BPE
  09.Inference       ~1 898 BPE
  TOTAL:             ~7 953 BPE tokens ← too few

Needed Scale 2 (≥30K tokens):
  00.TensorCore     ~12 968 BPE
  01.Tokenizer       ~1 566 BPE
  02.DatasetPipeline ~1 535 BPE
  03.TransformerModel ~4 346 BPE
  04.TrainingLoop    ~2 370 BPE
  05.Embeddings      ~1 015 BPE
  06.VectorSearch    ~2 699 BPE
  07.GraphEngine     ~1 937 BPE
  08.GraphRag        ~2 107 BPE
  TOTAL:            ~30 543 BPE tokens ✅
```

**Correction in DatasetLoader.cs:**

```csharp
// Before:
[2] = new[] { "01.Tokenizer", "02.DatasetPipeline", "05.Embeddings",
              "07.GraphEngine", "09.Inference" },

// Needed:
[2] = new[] { "00.TensorCore", "01.Tokenizer", "02.DatasetPipeline",
              "03.TransformerModel", "04.TrainingLoop", "05.Embeddings",
              "06.VectorSearch", "07.GraphEngine", "08.GraphRag" },
```

```csharp
// Update TierNames:
[2] = "Markov-medium (~30 000 tokens, 9 subprojects 00–08)",
```

**Gate B:** `DatasetLoader.Load(2, projectRoot).Value.ApproxTokens > 25_000`.

---

## Task 2 — Correct DatasetLoader Scale 3 (for E04)

Add Scale 3 = the whole project (~129K BPE tokens).

**Why E04 needs Scale 3:**

A PMI matrix with vocab=500 has 250 000 cells.\
Scale 2 gives 24 000 training pairs = **0.1 observations per cell**: a degenerate matrix.\
Scale 3 (the full project) gives 103 000 pairs = **10 observations per cell**: reliable.

**E04 in ExperimentRunner:** change the block from 30K to 100K:

```csharp
// Before:
if (experimentId == "E04" && dataset.ApproxTokens < 30_000)

// Needed:
if (experimentId == "E04" && dataset.ApproxTokens < 100_000)
    return OperationResult<ExperimentResult>.Fail(
        $"E04 requires Scale 3+ (~100K tokens for a reliable PMI matrix). " +
        $"Current dataset: {dataset.ApproxTokens:N0} tokens. Run with scale: 3.");
```

**Update Scale 3 in DatasetLoader** (now Scale 3 = Probe-small = 01.Tokenizer):

```csharp
// Before:
[3] = new[] { "01.Tokenizer" },   // Probe-small

// Needed: Scale 3 is now the full project:
[3] = new[] { "00.TensorCore", "01.Tokenizer", "02.DatasetPipeline",
              "03.TransformerModel", "04.TrainingLoop", "05.Embeddings",
              "06.VectorSearch", "07.GraphEngine", "08.GraphRag",
              "09.Inference", "10.LoRA", "11.DPO", "12.SearchEngine",
              "13.CodeOptimizer", "14.MachineLearning" },
```

```csharp
[3] = "Full (~129 000 tokens, all subprojects 00–14)",
```

**Gate B:** `DatasetLoader.Load(3, projectRoot).Value.ApproxTokens > 100_000`.

---

## Task 3 — Update progress.json

**File:** `Infrastructure/ResultWriter.cs`, method `UpdateProgress()`

**Problem:** after a new run progress.json was not updated: it shows old data (E01 passed: false, timestamp 14:54).

**Correction:** call `_writer.UpdateProgress(results)` at the end of every `Run()`, not only in `RunScaleLadder()`.

```csharp
// In ExperimentRunner.Run() after Step 6:
// Step 7: update progress summary after every run
_writer.UpdateProgress(new[] { result });  // append, do not overwrite
```

Or simpler: in `Program.cs` (the entry point) call it explicitly after all runs:
```csharp
writer.UpdateProgress(allResults);
```

**Gate B:** after E01 Scale 1 is run, an entry with `scale: 1` and the correct `accuracy_delta_pct` appears in progress.json.

---

## Task 4 — Run Scale 1 for E01, E02, E03, E06

These four passed Scale 0. It needs to be checked that the advantage holds with a larger dataset.

**Scale 1 = the whole `01.Tokenizer`:**
- Files: 3 (BpeTokenizer.cs + RegexSplitter.cs + Tokenizer.cs)
- Characters: ~6 267
- BPE tokens (~vocabSize=500): ~1 500–2 000

**Exact command for Claude Code:**
```csharp
var runner = new ExperimentRunner(
    projectRoot: @"path\to\llm_mvp_core",
    outputDir:   @"experiments\results");

runner.Run("E01", scale: 1);
runner.Run("E02", scale: 1);
runner.Run("E03", scale: 1);
runner.Run("E06", scale: 1);
```

**Transition criterion:** accuracy_delta ≥ 5% → we move to Scale 2.

**Expected results of Scale 1:**

| Exp. | Scale 0 | Expectation for Scale 1 | Justification |
|---|---|---|---|
| E01 | +33.0% | +25–35% | K-Means on ~400 BPE tokens: more data, denser clusters |
| E02 | +11.0% | +12–18% | Entropy improves with volume |
| E03 | +14.4% | +12–18% | The trigram is more reliable with a larger corpus |
| E06 | +30.4% | +30–40% | More AST nodes → a denser transition matrix |

---

## Task 5 — Run Scale 2 for E05

**E05 (hierarchical prediction)** failed on Scale 0 because on 1 file there were only 0.5 observations per cell of the cluster matrix.

**Scale 2 = 9 subprojects (~30K BPE tokens):**

```
E05 at Scale 2:
  Training pairs: ~24 000
  Cluster matrix: 50×50 = 2 500 cells
  Observations per cell: ~10 ✅ (≥5 needed)
```

**Exact command for Claude Code:**
```csharp
runner.Run("E05", scale: 2);
```

**Expected result of Scale 2:**

| Metric | Scale 0 | Expectation for Scale 2 |
|---|---|---|
| accuracy_delta | -12.5% ❌ | +3–8% |
| Justification | Sparse matrix | 10 obs./cell: the hierarchy is stable |

If Scale 2 gives less than +5%, try K=20 instead of K=50 (fewer clusters = a denser matrix).

---

## Task 6 — Run Scale 3 for E04

**E04 (PMI predictor)** needs the full project (~129K tokens).

**Exact command for Claude Code:**
```csharp
runner.Run("E04", scale: 3);
```

**Expected result of Scale 3:**

| Metric | Scale 0 | Scale 3 |
|---|---|---|
| Status | SKIPPED | Will run |
| PMI matrix vocab=500 | 0.1 obs./cell | 10 obs./cell |
| accuracy_delta | — | +5–15% expected |
| Justification | Degenerate | PMI will filter out noisy transitions |

---

## Final order of execution

```
Step 1: Correct DatasetLoader
        Scale 2 = subprojects 00-08 (~30K tokens)
        Scale 3 = subprojects 00-14 (~129K tokens)
        → Gate B for both

Step 2: Correct the E04 block in ExperimentRunner
        ApproxTokens < 100_000 instead of < 30_000
        → Gate B: E04 runs on Scale 3 and is skipped on Scale 0-2

Step 3: Run E01 E02 E03 E06 on Scale 1
        → All should pass ≥5%

Step 4: Run E05 on Scale 2
        → Should pass ≥5% at 10 obs./cell

Step 5: Run E04 on Scale 3
        → Should pass ≥5%

Step 6: Update progress.json
        → Reflects all current results
```

---

## Summary table of code changes

| File | What we change | Lines |
|---|---|---|
| `Infrastructure/DatasetLoader.cs` | Scale 2 = 00–08, Scale 3 = 00–14, update TierNames | 10 |
| `Infrastructure/ExperimentRunner.cs` | E04 block: threshold 30K → 100K | 2 |
| `Infrastructure/ResultWriter.cs` or Program.cs | Update of progress.json after each Run | 5 |

Total: 3 files, ~17 lines.

---

## Time estimate

| Task | Days |
|---|---|
| 1–3: Code (DatasetLoader + ExperimentRunner + progress) | 1 |
| 4: Scale 1 run (E01 E02 E03 E06) | 0.5 |
| 5: Scale 2 run (E05) | 0.5 |
| 6: Scale 3 run (E04) | 0.5 |
| **Total** | **2.5 days** |

---

⛔ STOP — I am waiting for approval.

*Experiments Scale 2 Plan v1.0 — does not concern XIIGen*
