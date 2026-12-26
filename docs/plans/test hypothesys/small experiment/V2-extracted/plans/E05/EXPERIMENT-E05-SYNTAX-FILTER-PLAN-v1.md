# E05 — Filter of syntactically allowed tokens
## Separate experiment plan · LlmFromScratch.sln

**ID:** E05-SYNTAX-FILTER\
**Source subproject:** 37.CodeCompletion (Level 4 — Roslyn mask of allowed tokens)\
**Alternative approach taken into account:** MICRO-EXPERIMENT-FRAMEWORK (syntactic correctness as the 6th metric)

---

## The hypothesis

An N-gram model may suggest any token from the vocabulary — including tokens that are syntactically impossible in the given context (for example, `public public` or `return if`). Roslyn can compute the mask of allowed tokens in ~2 ms. Applying this mask: (1) guarantees the correctness of the suggestions, (2) reduces the choice space → increases accuracy.

**Key difference from the other experiments:** E05 is the only one that has a hard binary criterion (syntactically correct / not) besides the probabilistic metrics. This makes its scaling unique: as the complexity of the code grows, the filter blocks more invalid suggestions → the improvement grows.

---

## What changes

| Parameter | Baseline | Enhanced |
|---|---|---|
| What predicts | N-gram model from an arbitrary vocabulary | N-gram model restricted to syntactically allowed tokens |
| Roslyn | Not used | `SemanticModel.GetMemberGroup()` or `CompletionService` |
| Choice space | The whole vocabulary (~500 tokens) | Only the tokens allowed at the position (~5–50 tokens) |

Special 6th metric — syntactic correctness:
```
For 100 predictions:
  Baseline: (we insert the prediction into the code → we check the compilation)
            we expect ~70–75% correct
  Enhanced: we expect ~98–100% correct (the filter removes invalid ones)

Metric = % of syntactically correct suggestions
```

---

## Unique scaling axis: the complexity of syntactic contexts

**Central question:** at what level of code complexity does the filter block the largest percentage of invalid suggestions — and thereby give the largest improvement?

```
Complexity metric = the average size of the mask of allowed tokens

Simple code (Tokenizer): positions with 50–100 allowed tokens
  → the filter blocks little → a small improvement
Complex code (TransformerModel, SemanticNlp): positions with 5–20 allowed ones
  → the filter blocks a lot → a large improvement
```

Hypothesis: **the improvement from the filter grows when moving to more complex subprojects** — not just to a larger volume, but to syntactically rich code.

---

## Ladder of tiers

### Tier 1 — simple code (< 10 seconds, < 80 MB RAM)

**Dataset:** `01.Tokenizer` — simple methods, few generics and little LINQ\
**Expectation:** a modest improvement (+5–10%) — the mask contains 60–100 tokens in simple positions\
**Specific test:** the distribution of mask sizes (histogram)\
**Case:** `void AddToken(` — after the opening bracket, parameters are allowed (many options)

---

### Tier 2 — medium complexity (< 30 seconds, < 150 MB RAM)

**Dataset:** 6 subprojects including `07.GraphEngine` (a graph with more complex types)\
**Expectation:** improvement +10–20% — positions appear where the mask is very small\
**Specific test:** find the top 10 positions where the mask is the smallest → these are the most "valuable" positions for the filter

---

### Tier 3 — complex code (< 2 minutes, < 300 MB RAM)

**Dataset:** all subprojects including `28.SemanticNlp`, `24.Compression`\
**Expectation:** improvement +20–35% — many generic types and complex patterns\
**Specific test:** the correlation between the complexity of a position (mask size) and the improvement of the prediction

---

### Tier 4 — an external complex project (< 10 minutes)

**Dataset:** a complex C# project (for example, ASP.NET Core — many generics and LINQ)\
**Expectation:** the largest improvement — complex code = small masks = a big gain from the filter\
**Specific test:** rank the types of positions by "value of the filter"

---

### Tier 5 — mixed corpus (one-time)

**Dataset:** simple + complex code together\
**Goal:** build a "complexity curve" — at what level of complexity does the filter give ≥20% improvement?\
**Application of the result:** to know for which projects the filter is the most valuable

---

## Resource budget

| Tier | Code | Time | RAM | Disk |
|---|---|---|---|---|
| 1 | Simple | < 10 sec | < 80 MB | < 5 KB |
| 2 | Medium | < 30 sec | < 150 MB | < 10 KB |
| 3 | Complex | < 2 min | < 300 MB | < 20 KB |
| 4 | Complex external | < 10 min | < 500 MB | < 50 KB |
| 5 | Mixed | hours | < 2 GB | < 150 KB |

**Optimization:** cache the Roslyn semantic models between positions in one file

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E05-SYNTAX-FILTER-v1",
    "hypothesis": "Roslyn valid-token mask reduces invalid suggestions and improves accuracy, especially in complex code",
    "run_timestamp_utc": null,
    "tier": 1,
    "code_complexity": "simple"
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "positions_tested": null,
    "source_project": "01.Tokenizer"
  },
  "baseline": {
    "name": "ngram-no-filter",
    "top1_accuracy": null,
    "syntactically_correct_pct": null,
    "avg_candidate_count": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "enhanced": {
    "name": "ngram-with-roslyn-mask",
    "top1_accuracy": null,
    "syntactically_correct_pct": null,
    "avg_mask_size": null,
    "avg_candidate_count": null,
    "mask_computation_ms": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "delta": {
    "top1_accuracy_pct": null,
    "syntactically_correct_pct_delta": null,
    "candidate_reduction_pct": null,
    "time_ms_pct": null,
    "memory_peak_mb_pct": null
  },
  "scaling_signal": {
    "avg_mask_size": null,
    "mask_size_p10": null,
    "mask_size_p90": null,
    "note": "smaller avg_mask_size = more constrained context = filter helps more"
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
# E05 — Filter of syntactically allowed tokens · Tier [N] · [code complexity]
Run: [date] · [N] files · [N] positions tested

## Result: ✅ / ⚠️ / ❌

| Metric | Baseline (without filter) | Enhanced (with mask) | Δ | ≥5%? |
|---|---|---|---|---|
| Top-1 accuracy | —% | —% | — | — |
| Syntactically correct | —% | —% | — | — |
| Average candidates | — | — | — | — |
| Time | — ms | — ms | — | — |
| Memory | — MB | — MB | — | — |

## Complexity signal
Average mask size: [N] tokens
Minimum size (p10): [N] — the most valuable positions for the filter
→ Code complexity [high / medium / low] → improvement [large / moderate / modest]

## Next step: [PROMOTE to more complex code / TUNE]
```

---

*E05 plan v1.0 — syntax filter experiment · does not concern XIIGen*
