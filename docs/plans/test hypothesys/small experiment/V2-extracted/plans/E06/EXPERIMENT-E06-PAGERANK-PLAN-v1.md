# E06 — PageRank ranking vs mention frequency
## Separate experiment plan · LlmFromScratch.sln

**ID:** E06-PAGERANK-RANKING\
**Source subproject:** 38.CodeCompletion (Level 5 — PageRank dependency graph)\
**Uses ready-made:** `07.GraphEngine.PageRankCalculator`, `07.GraphEngine.KnowledgeGraph`\
**Alternative approach taken into account:** RESEARCH-03-T9 (PageRank = T9 with an understanding of importance)

---

## The hypothesis

The frequency of mentions of a method in the text (a simple counter) ≠ its architectural importance. The method `GetId()` may be mentioned 200 times, and `ValidateAndAuthenticate()` 5 times. But `ValidateAndAuthenticate` is called from 20 different places, each of which is itself called from many places — PageRank must rank it higher.

**From RESEARCH-03-T9:** PageRank is T9 with a "social" assessment of importance. T9 offers what is pressed often. PageRank offers what is important for the system as a whole.

**Unique scaling angle:** PageRank needs a connected graph. With 3 files the call graph is almost empty, PageRank will rate all methods the same. With 50+ files "hubs" appear — methods with many incoming calls. The experiment scales by **graph density**, and not just by the number of tokens.

---

## What changes

| Parameter | Baseline | Enhanced |
|---|---|---|
| Ranking | By the frequency of mentions in the text (count) | By PageRank in the call graph |
| Graph | Not built | `KnowledgeGraph` with edges of the type "calls" |
| PageRank | — | `PageRankCalculator.Compute()` (already implemented!) |
| Metric | MRR (Mean Reciprocal Rank) | MRR |

MRR = mean(1 / position_of_the_correct_answer):
```
If the correct method was suggested first  → contribution = 1.0
If second                                  → contribution = 0.5
If third                                   → contribution = 0.33
If it did not get into the top 10          → contribution = 0

MRR = 1.0 → ideal, the correct one is always first
MRR = 0.5 → on average the correct one is in second position
```

---

## Unique scaling axis: density of the call graph

```
Graph density = edges / (nodes × (nodes-1))

Tier 1 (3 files, ~30 methods): sparse graph, PageRank = random
Tier 2 (47 files, ~300 methods): the graph starts to be connected, PageRank starts to discriminate
Tier 3 (195 files, ~1500 methods): dense graph, PageRank is reliable
```

**Gini PageRank metric = the inequality in the distribution of PageRank scores:**
```
Gini = 0.0 → all methods are equally important (PageRank does not help)
Gini = 1.0 → one method is infinitely more important than the others (PageRank is very useful)

With a small graph: we expect Gini ~0.2–0.3
With a large graph: we expect Gini ~0.5–0.7
```

---

## Ladder of tiers

### Tier 1 — micro (< 5 seconds, < 50 MB RAM)

**Dataset:** `01.Tokenizer` — 3 files, ~30 methods\
**Expectation:** PageRank gives no advantage (the graph is almost empty)\
**Specific test:** Gini PageRank — we expect ~0.15–0.25\
**Useful result even with zero improvement:** we confirm that the mechanism works

---

### Tier 2 — small (< 30 seconds, < 120 MB RAM)

**Dataset:** 6 small subprojects — ~47 files, ~300 methods\
**Expectation:** PageRank starts to give an improvement (+5–15% MRR)\
**Specific test:** we expect Gini ~0.35–0.50\
**Key question:** which methods got a high PageRank? Are they really "more important"?

---

### Tier 3 — medium (< 2 minutes, < 250 MB RAM)

**Dataset:** all 24 subprojects — ~195 files, ~1500 methods\
**Expectation:** a stable improvement (+15–30% MRR)\
**Specific test:** build the connectivity graph — are there explicit hubs?\
**Visualization:** top 10 methods by PageRank vs top 10 by frequency → how much do they coincide?

---

### Tier 4 — external (< 10 minutes)

**Dataset:** an external C# project\
**Expectation:** PageRank transfers better than frequency (architectural patterns are similar between projects)\
**Specific test:** train PageRank on our project, apply it to the external one → how much worse is MRR?

---

### Tier 5 — large connected graph (one-time)

**Dataset:** several C# projects together\
**Goal:** find the saturation point of PageRank — at what graph size does the MRR improvement stop growing?\
**Hypothesis:** PageRank saturates at ~500–1000 nodes (methods)

---

## Resource budget

| Tier | Methods in the graph | Time | RAM | Disk |
|---|---|---|---|---|
| 1 | ~30 | < 5 sec | < 50 MB | < 3 KB |
| 2 | ~300 | < 30 sec | < 120 MB | < 8 KB |
| 3 | ~1500 | < 2 min | < 250 MB | < 20 KB |
| 4 | ~3000 | < 10 min | < 500 MB | < 50 KB |
| 5 | ~10000 | hours | < 2 GB | < 200 KB |

**PageRank complexity:** O(iterations × edges). 20 iterations × 1500 edges = 30 000 operations → milliseconds.\
**Uses ready-made:** `07.GraphEngine.PageRankCalculator.Compute()` — already implemented!

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E06-PAGERANK-RANKING-v1",
    "hypothesis": "PageRank on call graph ranks methods better than raw frequency for code completion",
    "run_timestamp_utc": null,
    "tier": 1
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "methods_in_graph": null,
    "call_edges_in_graph": null,
    "source_project": "01.Tokenizer"
  },
  "baseline": {
    "name": "frequency-count-ranking",
    "mrr": null,
    "top1_accuracy": null,
    "top3_accuracy": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "enhanced": {
    "name": "pagerank-call-graph",
    "mrr": null,
    "top1_accuracy": null,
    "top3_accuracy": null,
    "pagerank_gini_coefficient": null,
    "pagerank_iterations": 20,
    "pagerank_computation_ms": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "delta": {
    "mrr_pct": null,
    "top1_accuracy_pct": null,
    "time_ms_pct": null,
    "memory_peak_mb_pct": null,
    "cpu_avg_pct_pct": null,
    "disk_write_bytes_pct": null
  },
  "scaling_signal": {
    "graph_density": null,
    "pagerank_gini": null,
    "note": "gini > 0.4 means PageRank has meaningful variance → improvement expected"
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
# E06 — PageRank vs frequency · Tier [N]
Run: [date] · [N] files · [N] methods in the graph · [N] call edges

## Result: ✅ / ⚠️ / ❌

| Metric | Baseline (frequency) | Enhanced (PageRank) | Δ | ≥5%? |
|---|---|---|---|---|
| MRR | — | — | — | — |
| Top-1 accuracy | —% | —% | — | — |
| Top-3 accuracy | —% | —% | — | — |
| Time | — ms | — ms | — | — |
| Memory | — MB | — MB | — | — |

## Graph signal
Nodes: [N] · Edges: [N] · Density: [ratio]
Gini PageRank: [value] → graph [connected / sparse]
PageRank [helps / the graph is still too sparse]

## Top 3 methods by PageRank vs by frequency
PageRank: [m1, m2, m3] · Frequency: [m1, m2, m3]
Match: [N of 3]

## Next step: [PROMOTE to a larger graph / TUNE]
```

---

*E06 plan v1.0 — PageRank ranking experiment · does not concern XIIGen*
