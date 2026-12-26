# E03 — N-gram model: which N is optimal?
## Separate experiment plan · LlmFromScratch.sln

**ID:** E03-NGRAM-MODEL\
**Source subproject:** 35.CodeCompletion (Level 2B — N-grams)\
**Alternative approach taken into account:** RESEARCH-04 (perplexity as a single metric), EXPERIMENT-HARNESS-v2-MARKOV-PROXY (Markov = the first level of validation)

---

## The hypothesis

An N-gram model trained on the project itself predicts the next token more accurately than random guessing. As N increases (bigram → trigram → 4-grams) the accuracy grows — but only if there is enough data for reliable statistics.

**The key point from RESEARCH-04:** the perplexity of an N-gram and the perplexity of a neural network are measured with one metric. If the N-gram perplexity decreases when going from bigram to trigram — the same will happen with the neural network. N-grams = a fast proxy for finding the optimal "memory depth" of the model.

**Unique scaling angle:** each tier adds one level of N. Tier 1 → bigram only. Tier 2 → bigram + trigram. Tier 3 → we add 4-grams. And so on.

---

## What changes

| N | Name | What it uses for prediction | Minimum data |
|---|---|---|---|
| 1 (unigram) | Random by frequency | Nothing from the context | 100 tokens |
| 2 (bigram) | Bigram model | 1 previous token | ~500 tokens |
| 3 (trigram) | Trigram model | 2 previous tokens | ~2000 tokens |
| 4 | 4-grams | 3 previous | ~8000 tokens |
| 5 | 5-grams | 4 previous | ~32000 tokens |

Comparison metric — perplexity (from RESEARCH-04):
```
Perplexity = 2^(-mean_log2(P(correct_token)))
Lower = the model is more confident = it predicts better

Baseline (unigram): we expect perplexity ~400–800 (vocabulary ~500 tokens)
Bigram:   we expect ~80–200
Trigram:  we expect ~20–60
4-gram:   we expect ~10–25 (only if there is enough data)
```

---

## Unique scaling axis: the optimal N for each volume of data

Each tier tests the maximum N at which we still have reliable statistics.

**Reliability rule:** an N-gram table is reliable if the average number of observations per entry is ≥ 5.
```
Entries in the bigram table:   vocab_size²     = 500² = 250 000
Entries in the trigram table:  vocab_size³     = 500³ = 125 000 000 (a very large amount of data is needed)

There are far fewer real unique N-grams (code repeats itself),
but the dependency is the same: a larger N needs more data.
```

---

## Ladder of tiers

### Tier 1 — micro (< 5 seconds, < 50 MB RAM)

**Dataset:** `01.Tokenizer` — ~2000 tokens\
**We test:** unigram vs bigram\
**Expected bigram perplexity:** ~100–200 (a decrease from the ~500 baseline)\
**Optimal N on this tier:** 2 (not enough data for reliable trigrams)

Transition: bigram perplexity < bigram_baseline × 0.6 → Tier 2

---

### Tier 2 — small (< 30 seconds, < 120 MB RAM)

**Dataset:** 6 small subprojects — ~9 100 tokens\
**We test:** bigram vs trigram\
**Expected trigram perplexity:** ~40–80 (a further decrease)\
**Optimal N on this tier:** 3\
**Specific test:** compare the bigram perplexity on Tier 1 vs Tier 2 — did it improve thanks to the larger dataset?

---

### Tier 3 — medium (< 2 minutes, < 250 MB RAM)

**Dataset:** all subprojects — ~141 000 tokens\
**We test:** trigram vs 4-gram\
**Expected 4-gram perplexity:** ~15–35\
**Key question:** at which N does the perplexity stop improving significantly? This is the "optimal memory depth" for this project.

---

### Tier 4 — external (< 10 minutes)

**Dataset:** an external C# project\
**We test:** 4-gram vs 5-gram\
**Key question:** does the optimal N transfer between projects?\
**Hypothesis:** the optimal N for C# code ≈ 3–4, independently of the project (the grammar of the language is fixed)

---

### Tier 5 — full dataset (one-time)

**Dataset:** CodeSearchNet C# or the technical part of WikiText-103\
**We test:** N-grams vs a probe neural network (2 layers, 64 dim, 100 steps)\
**Goal:** show that the N-gram perplexity predicts the neural perplexity (the connection from RESEARCH-04)\
**Expectation:** the neural network is better than the N-gram, but the difference in relative improvement between the approaches stays the same

---

## Resource budget

| Tier | We test N | Time | RAM | Disk |
|---|---|---|---|---|
| 1 | N=1,2 | < 5 sec | < 50 MB | < 4 KB |
| 2 | N=2,3 | < 30 sec | < 120 MB | < 8 KB |
| 3 | N=3,4 | < 2 min | < 250 MB | < 15 KB |
| 4 | N=4,5 | < 10 min | < 500 MB | < 30 KB |
| 5 | N=5 + neural network | hours | < 2 GB | < 100 KB |

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E03-NGRAM-MODEL-v1",
    "hypothesis": "Higher N reduces perplexity when dataset is large enough; find optimal N per dataset size",
    "run_timestamp_utc": null,
    "tier": 1,
    "n_values_tested": [1, 2]
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "tokens_count": null,
    "vocab_size": null
  },
  "results_per_n": [
    {
      "n": 1,
      "name": "unigram",
      "perplexity": null,
      "top1_accuracy": null,
      "unique_ngrams": null,
      "avg_observations_per_ngram": null,
      "is_reliable": null
    },
    {
      "n": 2,
      "name": "bigram",
      "perplexity": null,
      "top1_accuracy": null,
      "unique_ngrams": null,
      "avg_observations_per_ngram": null,
      "is_reliable": null
    }
  ],
  "resources": {
    "total_time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "scaling_signal": {
    "optimal_n_this_tier": null,
    "perplexity_improvement_bigram_vs_unigram_pct": null,
    "note": "optimal_n = highest N where avg_observations_per_ngram >= 5"
  },
  "verdict": {
    "passed": null,
    "next_action": null,
    "notes": ""
  }
}
```

---

## MD result (template)

```markdown
# E03 — N-gram model · Tier [N] · testing N=[values]
Run: [date] · [N] tokens · vocabulary [V]

## Result: ✅ / ⚠️ / ❌

| N-grams | Perplexity | Top-1 accuracy | Reliability | Time |
|---|---|---|---|---|
| Unigram (N=1) | — | —% | base | — ms |
| Bigram (N=2) | — | —% | — obs/entry | — ms |
| Trigram (N=3) | — | —% | — obs/entry | — ms |

## Optimal N for this tier: [N]
Justification: with N>[optimal] the average number of observations < 5 → unreliable

## Prediction for the neural network
With N=[optimal] perplexity = [X]
The neural network must show perplexity ≈ [X/4] (from RESEARCH-04: neural network ≈ 4× better than the N-gram)

## Next step: [PROMOTE / TUNE + what exactly]
```

---

*E03 plan v1.0 — N-gram model experiment · does not concern XIIGen*
