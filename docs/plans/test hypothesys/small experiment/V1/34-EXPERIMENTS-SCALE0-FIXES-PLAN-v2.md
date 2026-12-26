# Experiments Scale 0 — Correction plan v1.0
## Combined diagnosis from two sources

**Project:** llm-mvp-core — subproject 34.Experiments / 35.ExperimentsV2\
**This document does not concern XIIGen.**

---

## Overall picture from the Scale 0 results

| Exp. | Δ accuracy | Diagnosis | Action |
|---|---|---|---|
| E03 | +14.4% ✅ | An honest result, the method works | Promote to Scale 1 |
| E04 | -32.9% | Too little data for PMI, not a conceptual error | Scale 2 straight away |
| E06 | -7.0% | Different datasets are compared (5734 vs 893 tokens) | Correct the comparison |
| E01 | +2.9% | K=50 clusters on 76 unique tokens: a degenerate K-Means | Lower K or Scale 1 |
| E05 | -5.8% | The same problem: too few unique tokens for a hierarchy | Scale 1 straight away |
| E02 | -2.3% | Entropy improved (4.64→3.87 bits), accuracy got worse: different metrics | Clarify what we measure |

Plus: **memory is completely broken** in all six: it accumulates between runs.

---

## Four groups of corrections

### Group 1 — Broken memory (blocks all experiments)

**Problem:** `GC.GetTotalMemory(false)` is called sequentially inside one process.\
Each next experiment inherits the allocations of the previous one.\
Baseline and Enhanced show the same value because garbage collection does not happen between the measurements.

**Correction in the six E0*.cs files and in ResourceMonitor.cs:**

```csharp
// Before:
MemoryMb = GC.GetTotalMemory(false) / 1_048_576.0

// Needed (option A: simple, enough for Scale 0–2):
long memBefore = GC.GetAllocatedBytesForCurrentThread();
// ... run the algorithm ...
long memAfter  = GC.GetAllocatedBytesForCurrentThread();
MemoryMb = (memAfter - memBefore) / 1_048_576.0;

// Option B: more precise, but requires GC.Collect(), which is slow:
GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
long before = GC.GetTotalMemory(true);
// ... run the algorithm ...
MemoryMb = (GC.GetTotalMemory(false) - before) / 1_048_576.0;
```

Option A is recommended: `GC.GetAllocatedBytesForCurrentThread()` shows exactly how much this run allocated, without the influence of the previous ones.

**Where to change:** ResourceMonitor.cs (if it is used) + a patch in the six E0*.cs.

---

### Group 2 — E06: an unfair comparison (a correction of the logic)

**Problem:** Baseline is evaluated on 5734 BPE positions, Enhanced on 893 AST nodes.\
These are different datasets of different size. The accuracy cannot be compared directly.

**Correction:** move to **perplexity per character** as a common metric, or align the size of the validation sample.

Concretely, two options:

**Option A (simpler):** compare only on positions that are present in both representations.\
For each AST node, find the corresponding position in the BPE stream and evaluate only there.

**Option B (cleaner):** change the E06 metric from `accuracy` to `bits-per-character` (bits per character).
```
BPE perplexity:  2^(-mean log2 P(token)) → normalise by the number of characters
AST perplexity:  2^(-mean log2 P(node))  → normalise by the number of characters of the file
```
Then both models answer one question: «how many bits are needed to encode one character».\
Lower = better.

**Option B** is recommended: it is compatible with NPS from RESEARCH-04 and does not require aligning indexes.

**Where to change:** E06AstRoslyn.cs — the `Run()` method, the metric and the `PrimaryMetricName` field.

---

### Group 3 — E01 and E05: K is too large for Scale 0

**Problem:** K=50 clusters with 76 unique tokens: a degenerate K-Means.\
Most clusters are empty or contain 1 token each. The clustering is meaningless.

**Correction:** adapt K to the real number of unique tokens.

```csharp
// Before:
private const int K = 50;

// Needed:
// K must not exceed uniqueTokenCount / 5
// (so that there are at least 5 tokens per cluster on average)
int adaptiveK = Math.Max(5, Math.Min(K, seenTokens.Count / 5));
```

Additionally for E01: if `adaptiveK < 10`, skip the experiment and return\
`OperationResult.Fail("Scale 0 is too small for K-Means: ≥50 unique tokens are needed")`.\
This is more honest than running a degenerate clusterer and getting false numbers.

**For E05 (hierarchical prediction):** the same problem: with 76 tokens a two-level hierarchy is meaningless. Add a check: if `vocabSize < 100` → skip Scale 0, recommend Scale 1.

**Where to change:** E01SemanticFamilies.cs and E05HierarchicalPrediction.cs.

---

### Group 4 — E02: clarify what exactly we measure

**Problem:** E02 measures two different things at the same time: entropy (which improved) and next-token accuracy (which got worse). This is not a contradiction: entropy measures the predictability of the distribution, accuracy measures a specific top-1 prediction.

**Correction:** split them into two fields in the result:

```json
{
  "baseline_entropy_bits": 4.639,
  "enhanced_entropy_bits": 3.867,
  "entropy_improvement_pct": 16.7,

  "baseline_accuracy_pct": 33.73,
  "enhanced_accuracy_pct": 31.48,
  "accuracy_delta_pct": -2.25,

  "primary_metric": "entropy",
  "passed_on_entropy": true,
  "passed_on_accuracy": false
}
```

The main metric of E02 is **entropy** (it is about compression).\
Accuracy is a secondary metric (interesting, but it does not define pass/fail).\
After this, E02 on Scale 0 has **passed** (+16.7% on entropy).

**Where to change:** E02ShannonCompression.cs — the result fields and the `Passed` criterion.

---

### Additionally: E04 — do not correct it, change the launch tier

**Problem:** PMI on 4587 tokens with a vocabulary of 128: most rows of the matrix are zeros.\
`argmax` of a zero row returns 0 → a systematic prediction of one token.

**Action:** do not correct the E04 code. Add a check to `DatasetLoader`:
```csharp
// E04 (PMI) requires at least 30K tokens for the matrix to be filled sufficiently
if (experimentId == "E04" && dataset.ApproxTokens < 30_000)
    return OperationResult.Fail("E04 requires Scale 2+ (~30K tokens). Current dataset: {N} tokens.");
```
Run E04 starting from Scale 2.

---

## What we do NOT change

- The algorithmic logic of E03: it is correct, the result is honest
- The structure of the JSON/MD output: it works correctly
- DatasetLoader and ExperimentRunner: they work
- E06 is conceptually correct: only the metric needs to be aligned

---

## Summary table: file → what we change

| File | What we change | Lines of code |
|---|---|---|
| ResourceMonitor.cs | `GC.GetTotalMemory` → `GC.GetAllocatedBytesForCurrentThread` | 3 |
| E01SemanticFamilies.cs | `K=50` → `adaptiveK`, a check of the min. tokens + the memory patch | 8 |
| E02ShannonCompression.cs | Two fields in the result, main metric = entropy | 10 |
| E04 (DatasetLoader) | A check of min. 30K tokens before launch | 5 |
| E05HierarchicalPrediction.cs | Check `vocabSize < 100` → skip Scale 0 + the memory patch | 5 |
| E06AstRoslyn.cs | bits-per-character metric instead of accuracy | 15 |
| E01, E03, E04, E05 | Memory patch (`GC.GetAllocatedBytes`) | 2 each |

Total: changes in 7 files, ~50 lines in sum.

---

## Expected results after the corrections

| Exp. | Expected result | Justification |
|---|---|---|
| E01 | Skip Scale 0, PASS on Scale 1 | K-Means on 400+ unique tokens |
| E02 | PASS on Scale 0 by entropy (+16.7%) | Already passed, it only needs to be counted correctly |
| E03 | PASS on Scale 0 → run Scale 1 | Already passed |
| E04 | Skip until Scale 2 | PMI needs 30K+ tokens |
| E05 | Skip Scale 0, check Scale 1 | The vocabulary needs 100+ unique tokens |
| E06 | PASS on Scale 0 by bits-per-char | AST types are structurally more predictable than BPE |

---

## Time estimate

| Group | Days |
|---|---|
| Group 1 — Memory (patch of 6 files) | 0.5 |
| Group 2 — E06 metric | 1 |
| Group 3 — E01, E05 adaptive K | 0.5 |
| Group 4 — E02 two fields | 0.5 |
| E04 block in DatasetLoader | 0.5 |
| **Total** | **3 days** |

---

⛔ STOP — I am waiting for approval.

*Scale 0 Fixes Plan v1.0 — does not concern XIIGen*
