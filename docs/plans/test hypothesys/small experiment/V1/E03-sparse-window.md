# E03 — Local attention window vs full context
## CSR sparse attention (40 positions) vs dense (full length)
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
Most of the important information for predicting the next token
is in the last 32 tokens + 8 random distant ones.
Looking at all 2048 previous tokens is expensive and mostly unnecessary.

Markov analogue: a trigram (context 2) is better than a bigram (context 1)
by 5–15%, but at the same time the matrix is small if the cluster vocabulary is 50.
Key question: how strong is the improvement when the context grows?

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

**Baseline (original):** Bigram: P(next | prev1). Full transition matrix V×V. With a neural network: full dense attention.

**Enhanced (improvement):** Trigram: P(next | prev2, prev1). With a neural network: local window 32 + 8 random (CSR mask from subproject 29M).

**Uses subprojects:** 01.Tokenizer, 33.MatrixAlgorithms (CSR format)

---

## Markov implementation (Scale 0–2)

```csharp
// E03: Markov-level: bigram vs trigram
// baseline: bigram — P(next | prev)
// enhanced: trigram — P(next | prev2, prev1)

// Build the trigram transition matrix
// Key = (prev2, prev1), value = counters for each next
var trigramCounts = new Dictionary<(int,int), int[]>();
for (int i = 2; i < trainTokens.Count; i++)
{
    var key = (trainTokens[i-2], trainTokens[i-1]);
    if (!trigramCounts.ContainsKey(key))
        trigramCounts[key] = new int[vocabSize];
    trigramCounts[key][trainTokens[i]]++;
}

// Prediction: find the argmax over the row (prev2, prev1)
int prev2 = valTokens[i-2], prev1 = valTokens[i-1];
var key = (prev2, prev1);
int predicted = trigramCounts.ContainsKey(key)
    ? Array.IndexOf(trigramCounts[key], trigramCounts[key].Max())
    : bigramFallback(prev1, vocabSize);  // fallback to the bigram if the trigram is not found
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs: bigram vs trigram. Trigram matrix on 50 clusters: 50²=2500 vs 50³=125000 — still small.

**Scale 1:** 01.Tokenizer: the same test. We check whether the gain disappears on a larger dataset.

**Scale 2:** 5 subprojects: stability test. The trigram must stay better than the bigram.

**Scale 3:** Probe network: window=32+8random vs full attention. We measure accuracy + memory.

**Scale 4:** Probe on 5 subprojects: we confirm that sparse attention does not lose accuracy.

**Scale 5:** Full transformer with a sparse mask: the final test of E03.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | +5 to +15% |
| time | -30 to -50% |
| memory | -60 to -80% |
| cpu | -40 to -60% |
| disk | 0% |

---

## Alternative approach

PROGRESSIVE CURRICULUM (X04): instead of a fixed window, an adaptive one. We start with window=8 and gradually widen it to 256 as training proceeds.

---

## Stop condition (ABANDON)

If the trigram gave < 5% improvement in accuracy, increasing the context does not help. Try Kneser-Ney smoothing (a modification of the counters).

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E03/
  RESULT-E03-scale{N}.json    ← machine-readable
  RESULT-E03-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E03",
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
# E03 scale {N} — [name]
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
- `E03-sparse-window/RESULT-E03-scale*.json` — results of the runs

*E03 v1.0 — micro-experiments · LlmFromScratch.sln*