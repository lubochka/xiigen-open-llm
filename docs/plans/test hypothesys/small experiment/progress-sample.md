# Progress of the micro-experiments
**Updated:** 30 April 2026\
**Dataset:** llm_mvp_core (our project as training data)\
**Current tier:** Tier 1 — micro (~9 100 tokens, 47 files)

---

## Status of the experiments

| Exp. | Name | Subproject | Status | Error Δ | Time Δ | RAM Δ | CPU Δ | Disk Δ | Tier |
|---|---|---|---|---|---|---|---|---|---|
| E01 | AST tokenization | 33 | ⚠️ TUNE | -18.3% ✅ | +13.3% ❌ | -22.0% ✅ | -7.4% ✅ | -68.8% ✅ | 1 |
| E02 | Call frequency | 34 | ⏳ | — | — | — | — | — | — |
| E03 | N-grams | 35 | ⏳ | — | — | — | — | — | — |
| E04 | BM25 context | 36 | ⏳ | — | — | — | — | — | — |
| E05 | Filter of allowed tokens | 37 | ⏳ | — | — | — | — | — | — |
| E06 | PageRank | 38 | ⏳ | — | — | — | — | — | — |

**✅ = improved by ≥5%  ❌ = got worse or < 5%  ⏳ = not run yet**

---

## Dataset tiers

| Tier | Name | Tokens | Files | Time limit |
|---|---|---|---|---|
| **1 ← here** | micro | ~9 100 | 47 | 30 sec |
| 2 | small | ~61 000 | 155 | 5 min |
| 3 | medium | ~141 000 | 195 | 10 min |
| 4 | large | external project | — | 10 min |
| 5 | full | CodeSearchNet C# | — | hours (1 time) |

---

## What to do now

1. **E01-v2:** add an AST cache, run it again on Tier 1 → we expect time < +5%
2. **E02:** run it on Tier 1 (< 5 ms, very fast)
3. **E03:** run the bigram and the trigram on Tier 1

---

## Experiment rules

- **Forbidden:** training a neural network, even for 1 step
- **Forbidden:** downloading external data
- **Required:** each run → a `.json` + `.md` file in `experiments/results/`
- **Goal:** all 5 metrics improve by ≥ 5% → **PROMOTE_TO_NEXT_TIER**
