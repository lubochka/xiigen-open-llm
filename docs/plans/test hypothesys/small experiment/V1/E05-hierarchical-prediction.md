# E05 — Hierarchical prediction vs flat softmax
## Two-level Markov: first the cluster, then the token inside it
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
Predicting "1 out of 2000" is expensive. But if it is split into two steps:
  Step 1: predict the cluster (1 out of 50) — cheap, matrix 50×50
  Step 2: predict the token inside the cluster (1 out of ~40) — cheap, 50 matrices of 40×40

In total: 2500 + 80000 = 82500 cells against 4000000 for the flat one.
48 times less memory. A small loss of accuracy (an error at Step 1 is not corrected).

This is the Markov analogue of hierarchical softmax (used in Word2Vec and language models).

---

## Increasing load levels (Scale Ladder)

Every experiment goes through three levels. Moving on is allowed only if the previous one gave ≥5% improvement.

| Level | Name | Dataset | Run time | Instrument |
|---|---|---|---|---|
| Scale 0 | Markov-micro | 1 file (~1 000 tokens) | < 10 ms | Markov chain |
| Scale 1 | Markov-small | 1 subproject (~9 000 tokens) | < 100 ms | Markov chain |
| Scale 2 | Markov-medium | 5 subprojects (~45 000 tokens) | < 500 ms | Markov chain |
| Scale 3 | Probe-net | 1 subproject + probe network 2L×64d | < 3 min | Probe neural network |
| Scale 4 | Probe-medium | 5 subprojects + probe network | < 15 min | Probe neural network |
| Scale 5 | Full | The whole project + transformer | hours | Subprojects 03+04 |

**Stop rule:** if Scale N gave < 5% on all metrics, the experiment is marked ABANDON.
We do not launch the next level for nothing.

## Dataset tiers

```
Scale 0 (Markov-micro):   BpeTokenizer.cs                   ~1 000 tokens
Scale 1 (Markov-small):   01.Tokenizer/                     ~9 100 tokens
Scale 2 (Markov-medium):  01 + 02 + 05 + 07 + 09            ~30 000 tokens
Scale 3 (Probe-net):      01.Tokenizer + probe (2L, 64d)    ~9 100 tokens
Scale 4 (Probe-medium):   01+02+05+07+09 + probe             ~30 000 tokens
Scale 5 (Full):           whole project + transformer        ~141 000 tokens
```

---

## What changes

**Baseline (original):** Single-level Markov: one V×V matrix. Neural network: full softmax over the whole vocabulary.

**Enhanced (improvement):** Two-level: matrix[cluster_prev → cluster_next] + matrix_within[cluster][token_prev → token_next].

**Uses subprojects:** 01.Tokenizer, 14.MachineLearning (K-Means for the clusters)

---

## Markov implementation (Scale 0–2)

```csharp
// E05: two-level prediction
// Level 1: predict the cluster of the next token
int clusterPrev = tokenToCluster[currentToken];
int predictedCluster = FindArgmax(clusterTransitionMatrix, clusterPrev, nClusters);

// Level 2: predict the token inside the predicted cluster
int predictedToken = FindArgmax(
    withinClusterMatrix[predictedCluster],
    currentToken,                         // or clusterPrev — depends on the implementation
    clusterMembers[predictedCluster].Count);

// Metric: accuracy of the cluster prediction (must be very high)
//        + accuracy of the token prediction inside the cluster
//        × total accuracy = the product
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs: cluster matrix 50×50 + 50 matrices of 40×40. Memory: 82500 float vs 22500 float for the baseline.

**Scale 1:** 01.Tokenizer: test on 9100 tokens. Vocabulary ~400 → 50 clusters. Matrix 160000 vs 82500.

**Scale 2:** 5 subprojects: vocabulary ~800. Matrix 640000 vs 82500. The saving grows with the size.

**Scale 3:** Probe: hierarchical softmax in the neural network. Accuracy slightly worse, but many times faster.

**Scale 4:** Probe on 5 subprojects: we check that the accuracy loss is < 5%.

**Scale 5:** Full transformer: hierarchical softmax on the whole project.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | -2 to -5% |
| time | -70% |
| memory | -95% |
| cpu | -80% |
| disk | -95% |

---

## Alternative approach

PROGRESSIVE CURRICULUM: use the hierarchy dynamically — in the early training steps predict only clusters, then add the second level.

---

## Stop condition (ABANDON)

If the accuracy loss is > 10%, the clusters are too large (the tokens inside them are too different). Try K=100 or K=200.

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E05/
  RESULT-E05-scale{N}.json    ← machine-readable
  RESULT-E05-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E05",
  "scale": N,
  "dataset_tokens": 9100,
  "baseline": {
    "accuracy_pct": 34.2,
    "time_ms": 45,
    "memory_mb": 87,
    "cpu_ms": 120,
    "disk_kb": 0
  },
  "enhanced": {
    "accuracy_pct": 41.8,
    "time_ms": 48,
    "memory_mb": 12,
    "cpu_ms": 35,
    "disk_kb": 0
  },
  "delta": {
    "accuracy_pct": +22.2,
    "time_pct": -6.7,
    "memory_pct": +86.2,
    "cpu_pct": +70.8,
    "disk_pct": 0.0
  },
  "passed": true,
  "next_action": "PROMOTE_TO_SCALE_2",
  "notes": ""
}
```

### MD template

```markdown
# E05 scale {N} — [name]
**Dataset:** ~9 100 tokens | **Level:** Markov-small

| Metric | Baseline | Enhanced | Δ |
|---|---|---|---|
| Accuracy | 34.2% | 41.8% | **+22.2% ✅** |
| Time | 45 ms | 48 ms | -6.7% ✅ |
| Memory | 87 MB | 12 MB | **+86.2% ✅** |
| CPU | 120 ms | 35 ms | **+70.8% ✅** |
| Disk | 0 KB | 0 KB | 0% ✅ |

**Result: PASSED → PROMOTE_TO_SCALE_2**
```

---

## Related documents

- `EXPERIMENT-HARNESS-v2-MARKOV-PROXY.md` — Markov framework
- `EXPERIMENT-INDEX.md` — index of all six experiments
- `E05-hierarchical-prediction/RESULT-E05-scale*.json` — results of the runs

*E05 v1.0 — micro-experiments · LlmFromScratch.sln*