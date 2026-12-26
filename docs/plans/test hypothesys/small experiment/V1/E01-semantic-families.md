# E01 — Semantic token families vs flat BPE
## K-Means clustering of tokens instead of individual BPE ids
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
If every BPE token is replaced by the number of its semantic cluster (K-Means, K=50),
the transition matrix shrinks from 2000×2000 to 50×50 — by a factor of 1600.
Fewer states = each transition occurs more often = a more accurate prediction.

Analogy: instead of memorizing that "run", "rush", "dash" precede
"away", we memorize one rule: "motion → direction".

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

**Baseline (original):** Standard BPE. Every token = an integer. A vocabulary of ~2 000 unique tokens per .cs file. Transition matrix 2000×2000.

**Enhanced (improvement):** K-Means (K=50) clusters the BPE tokens into semantic families. Every token is replaced by a cluster id (0–49). Transition matrix 50×50.

**Uses subprojects:** 01.Tokenizer, 14.MachineLearning (K-Means), 28.SemanticNlp

---

## Markov implementation (Scale 0–2)

```csharp
// E01: replace BPE id → cluster id before building the Markov matrix
// The only change between baseline and enhanced is the tokenize function
static int[] TokensToClusterIds(int[] bpeTokens, Dictionary<int,int> tokenToCluster)
    => bpeTokens.Select(t => tokenToCluster.GetValueOrDefault(t, 0)).ToArray();

// baseline:  var tokens = BpeTokenizer.EncodeToInts(text);
// enhanced:  var tokens = TokensToClusterIds(BpeTokenizer.EncodeToInts(text), clusters);
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs (~1000 tokens): vocabulary ~150 BPE → ~50 clusters. Matrix 150²=22500 → 50²=2500.

**Scale 1:** 01.Tokenizer (~9100 tokens): vocabulary ~400 BPE → ~50 clusters. Matrix 160000 → 2500.

**Scale 2:** 5 subprojects (~30K tokens): vocabulary ~800 → ~50. We check the stability of the gain.

**Scale 3:** Probe 2L×64d on 01.Tokenizer: K-Means embedding instead of a one-dimensional lookup.

**Scale 4:** Probe on 5 subprojects: we confirm that the neural network gains too.

**Scale 5:** Full transformer + the whole project. Final confirmation.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | +15 to +25% |
| time | ±5% |
| memory | -96% |
| cpu | -90% |
| disk | 0% |

---

## Alternative approach

ASTROCYTE: instead of K-Means clusters use FrameNet frames (subproject 28) — more meaningful families.

---

## Stop condition (ABANDON)

If K=50 clusters give < 5%, try K=100 and K=200 before ABANDON.

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E01/
  RESULT-E01-scale{N}.json    ← machine-readable
  RESULT-E01-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E01",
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
# E01 scale {N} — [name]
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
- `E01-semantic-families/RESULT-E01-scale*.json` — results of the runs

*E01 v1.0 — micro-experiments · LlmFromScratch.sln*