# E02 — Shannon entropy and compression of the token stream
## Zstandard compression vs plain uint16 shards
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
Sstandard compresses well what is predictable.
Predictability = low Shannon entropy: H = -Σ p_i × log2(p_i).

Hypothesis: replacing BPE tokens with cluster ids lowers the entropy by 30–50%
because ~40 variants are distributed more evenly than 2000.
Lower entropy → better compression → less disk.

This is the only experiment without a Markov matrix: it is enough to compute the entropy.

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

**Baseline (original):** uint16 tokens (BPE). Stream entropy ~10–11 bits per token. Zstandard compression without a dictionary.

**Enhanced (improvement):** Cluster id (0–49). Entropy ~5–6 bits per token. Sstandard with a dictionary trained on the project.

**Uses subprojects:** 01.Tokenizer, 24.Compression (Zstandard), 14.MachineLearning (K-Means)

---

## Markov implementation (Scale 0–2)

```csharp
// E02: no Markov — only Shannon entropy
static double ShannonEntropy(IReadOnlyList<int> tokens)
{
    var counts = new Dictionary<int,int>();
    foreach (var t in tokens) counts[t] = counts.GetValueOrDefault(t,0) + 1;
    double n = tokens.Count, h = 0;
    foreach (var c in counts.Values)
    { double p = c/n; h -= p * Math.Log2(p); }
    return h;  // bits per token
}

// baseline:  ShannonEntropy(BpeTokenizer.EncodeToInts(text))
// enhanced:  ShannonEntropy(TokensToClusterIds(BpeTokenizer.EncodeToInts(text), clusters))
// then: compress both streams with Zstandard → compare the file size
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs: entropy count < 1 ms. Compress both streams → compare the size.

**Scale 1:** 01.Tokenizer: the same count, more data. We check the stability.

**Scale 2:** 5 subprojects: train a Zstandard dictionary on the training part, compress the test part.

**Scale 3:** Probe: N/A — compression does not depend on the neural network. We go straight to Scale 4.

**Scale 4:** Full project: measure the final size on disk. This is the final test for E02.

**Scale 5:** WikiText-103 C# subset: confirmation on external data.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | N/A |
| time | ±0% |
| memory | ±0% |
| cpu | ±0% |
| disk | -40 to -60% |

---

## Alternative approach

Instead of K-Means clusters use Huffman coding (subproject 25): frequent tokens get short codes — essentially the same thing but a different algorithm.

---

## Stop condition (ABANDON)

If the compression improved by < 5%, the clusters are too uneven. Try K=200 or frequency quantization.

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E02/
  RESULT-E02-scale{N}.json    ← machine-readable
  RESULT-E02-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E02",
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
# E02 scale {N} — [name]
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
- `E02-shannon-compression/RESULT-E02-scale*.json` — results of the runs

*E02 v1.0 — micro-experiments · LlmFromScratch.sln*