# E04 — PMI initialization of weights vs random
## PMI-SVD embedding init vs Xavier random
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
PMI (Pointwise Mutual Information):
PMI[a][b] = log(P(a,b) / P(a)×P(b))

PMI > 0: b follows a more often than would be expected by chance.
PMI < 0: a rare combination.

Initializing the embedding matrix from PMI (through SVD) instead of a random Xavier one gives
the model "prior knowledge" about co-occurrences. The first 10 000 training steps
are already "skipped" — the model does not spend them on discovering the obvious.

Markov level: PMI as a direct predictor (argmax PMI[current_token])
must be more accurate than count-based Markov.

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

**Baseline (original):** Count-based Markov: P(next|prev) = count(prev,next)/count(prev). Neural network: Xavier random init.

**Enhanced (improvement):** PMI-weighted: argmax(PMI[prev, :]). Neural network: init from the top-64 singular vectors of the PMI matrix.

**Uses subprojects:** 01.Tokenizer, 33.MatrixAlgorithms (SVD from subproject 28M)

---

## Markov implementation (Scale 0–2)

```csharp
// E04: PMI as a direct predictor instead of count-based
static double[,] ComputePmi(long[,] cooc, long[] marginals, int V)
{
    long total = marginals.Sum();
    var pmi = new double[V, V];
    for (int a = 0; a < V; a++)
    for (int b = 0; b < V; b++)
    {
        if (cooc[a,b] == 0) continue;
        double pAB = cooc[a,b] / (double)total;
        double pA  = marginals[a] / (double)total;
        double pB  = marginals[b] / (double)total;
        pmi[a,b] = Math.Log2(pAB / (pA * pB));
    }
    return pmi;
}

// baseline:  we predict argmax(counts[prev, :])
// enhanced:  we predict argmax(pmi[prev, :])
// (PMI filters out frequent but insignificant transitions like "the → the")
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs: compute the PMI matrix on 1000 tokens. Compare the prediction accuracy.

**Scale 1:** 01.Tokenizer: PMI on 9100 tokens. The matrix is denser → PMI is more accurate.

**Scale 2:** 5 subprojects: PMI matrix of a larger vocabulary. Sparsity grows → PPMI (positive PMI only) is needed.

**Scale 3:** Probe: initialize the embedding from SVD(PMI), train 100 steps. Compare with Xavier init.

**Scale 4:** Probe on 5 subprojects: we check that the PMI init converges faster.

**Scale 5:** Full transformer: the PMI init must cut the steps to the goal by 20–40%.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | +5 to +15% |
| time | +3% (computing PMI) |
| memory | ±0% |
| cpu | +5% |
| disk | +10% (storing the PMI matrix) |

---

## Alternative approach

THREE TRACKS (X02): instead of PMI on the whole vocabulary, separate PMI matrices for each track (code / documentation / technical language). Less noise from mixing the types.

---

## Stop condition (ABANDON)

If the PMI predictor is worse than or equal to count, PMI is too sparse on a small dataset. Try PPMI (zero out the negative values) or cluster first.

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E04/
  RESULT-E04-scale{N}.json    ← machine-readable
  RESULT-E04-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E04",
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
# E04 scale {N} — [name]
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
- `E04-pmi-init/RESULT-E04-scale*.json` — results of the runs

*E04 v1.0 — micro-experiments · LlmFromScratch.sln*