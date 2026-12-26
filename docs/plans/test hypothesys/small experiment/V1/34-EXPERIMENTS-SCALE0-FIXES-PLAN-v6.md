# Experiments — Scale 3 plan
## Running E01 E02 E03 E06 on the full project

**Project:** llm-mvp-core — subproject 34.Experiments\
**This document does not concern XIIGen.**

---

## State after Scale 2

| Exp. | Scale 0 | Scale 1 | Scale 2 | Trend |
|---|---|---|---|---|
| E01 K-Means | +33.0% | +41.5% | +42.4% | Growing, has stabilised |
| E02 Entropy | +11.0% | +13.4% | +10.6% | Fluctuates at ~11% |
| E03 Trigram | +14.4% | +15.4% | +11.7% | Slowly decreasing |
| E06 AST nodes | +30.4% | +60.5% | +50.7% | High, a small decrease |

---

## Task 1 — Correct the comment in DatasetLoader

**File:** `Infrastructure/DatasetLoader.cs`

The comment says `~129 000 tokens` for Scale 3, the real size is **~55 360 BPE tokens**.

```csharp
// Before:
[3] = "Full          (~129 000 tokens, all subprojects 00–14)",

// Needed:
[3] = "Full          (~55 000 tokens, all subprojects 00–14)",
```

Also in the header comment of the file:
```csharp
// Before:
//   Scale 3  Full  00–14 subprojects (all)  ~129 000 tokens

// Needed:
//   Scale 3  Full  00–14 subprojects (all)   ~55 000 tokens
```

This is only an edit of the comment: the behaviour does not change.

---

## Task 2 — Run Scale 3 for E01 E02 E03 E06

**Scale 3 = subprojects 00–14, ~55 360 BPE tokens, ~44 288 training pairs:**

```
Already in Scale 2 (00–08):  ~30 543 tokens
Added in Scale 3:
  09.Inference        ~1 898 BPE
  10.LoRA             ~1 173 BPE
  11.DPO              ~2 009 BPE
  12.SearchEngine     ~4 834 BPE
  13.CodeOptimizer    ~6 488 BPE
  14.MachineLearning  ~8 410 BPE
  New:               ~24 812 BPE
TOTAL Scale 3:       ~55 355 BPE tokens
```

**Exact command for Claude Code:**
```csharp
var runner = new ExperimentRunner(
    projectRoot: @"path\to\llm_mvp_core",
    outputDir:   @"experiments\results");

runner.Run("E01", scale: 3);
runner.Run("E02", scale: 3);
runner.Run("E03", scale: 3);
runner.Run("E06", scale: 3);
```

**Expected results of Scale 3:**

| Exp. | Scale 2 | Expectation for Scale 3 | Justification |
|---|---|---|---|
| E01 | +42.4% | +40–45% | Vocab ~480/500 is saturated, the clusters are stable |
| E02 | +10.6% | +9–13% | More different code patterns, both directions grow |
| E03 | +11.7% | +10–15% | The trigram is more reliable on a larger corpus |
| E06 | +50.7% | +45–55% | The C# AST grammar is finite: ~130–150 types at most |

**Transition criterion:** accuracy_delta ≥ 5% → Scale 3 passed.\
If the result is stably above 5% on Scale 0, 1, 2, 3, the theory is considered confirmed on the whole code base of the project.

---

## What to expect after Scale 3

**E01 and E06** will pass with high probability: the trend is stable.

**E02 and E03**: if delta falls below 5%, this is not a failure of the theory.\
This is normal behaviour: with a large corpus the baseline improves too,\
and the relative improvement of enhanced may decrease slightly.\
In this case the absolute numbers will be higher.

---

## Order of execution

```
Step 1: Correct the comment in DatasetLoader.cs (2 lines)
        Gate A: compiles, tests green

Step 2: Run runner.Run("E01", scale: 3)
        runner.Run("E02", scale: 3)
        runner.Run("E03", scale: 3)
        runner.Run("E06", scale: 3)
        Gate B: four RESULT-*-scale3.json + .md exist,
                progress.json contains 9 entries (Scale 0-2 + Scale 3 for the four)
```

---

## Summary table of code changes

| File | What we change | Lines |
|---|---|---|
| `Infrastructure/DatasetLoader.cs` | Correct the comment: ~55K instead of ~129K | 2 |

Total: **1 file, 2 lines** + a run of four experiments.

---

⛔ STOP — I am waiting for approval.

*Experiments Scale 3 Plan v1.0 — does not concern XIIGen*
