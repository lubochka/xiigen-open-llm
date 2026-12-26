# E04 — BM25 search over the local context vs the current file only
## Separate experiment plan · LlmFromScratch.sln

**ID:** E04-BM25-CONTEXT\
**Source subproject:** 36.CodeCompletion (Level 3 — BM25 search) + 12.SearchEngine (already implemented!)\
**Alternative approach taken into account:** MICRO-EXPERIMENT-FRAMEWORK (BM25 cross-file recall), RESEARCH-03-T9 (search = T9 with context)

---

## The hypothesis

In code autocompletion the model often calls methods defined in another file. It is impossible to predict them from the current file alone. BM25 search over all files of the project finds the relevant context → improves Recall@3 (the correct method among the first 3 suggestions).

**Key point:** BM25 does not work with 2–3 files. It starts to work well only when the corpus has enough files to find semantically similar examples. This makes E04 unique — **it is the only experiment that has a minimum corpus threshold** below which it gives no improvement.

**From RESEARCH-03:** BM25 is T9 with context. Instead of one character (T9) we use several key words of the context for the search. The same principle — a frequency table, only multidimensional.

---

## What changes

| Parameter | Baseline | Enhanced |
|---|---|---|
| Source of predictions | Only the current file (N-grams) | Current file + BM25 search over the whole project |
| BM25 implementation | — | `12.SearchEngine.InvertedIndex` + `BM25Scorer` (already exists!) |
| Strategy | Suggest a method from the current context | Find 3 similar files → take the top methods from them |

Measurement (from MICRO-EXPERIMENT-FRAMEWORK):
```
1. Find 30 places where the method is defined in ANOTHER file (cross-file calls)
   For example: jwtService.Validate() — JwtService is defined in another .cs
2. Baseline: predict only from the current file → often a miss
3. Enhanced: BM25 by the key word "jwtService" → finds the file with the definition
             → the first 3 methods from the found file go into the suggestions
4. Recall@3: did the correct method get into the top 3?
```

---

## Unique scaling axis: the minimum corpus threshold

**Central question:** how many files are needed for BM25 to start giving an improvement?

```
Connectivity metric = (cross-file calls with a findable definition) / (all cross-file calls)

With 3 files: BM25 searches among 3 files → Recall@3 almost does not improve
With 20 files: it starts to find the needed files
With 100+ files: it works reliably
```

**BM25 threshold curve:** we want to build the dependency "Recall@3 improvement" vs "number of files in the corpus". Find the inflection point where BM25 starts to help substantially.

---

## Ladder of tiers

### Tier 1 — micro (< 5 seconds, < 60 MB RAM)

**Dataset:** `01.Tokenizer` — 3 files\
**Expectation:** BM25 almost does not help (3 files are too few)\
**Goal of the tier:** make sure that the mechanism starts, even if the result is ~0%\
**Specific test:** how many cross-file calls are there in these 3 files? (if 0 — we skip tier 1)

---

### Tier 2 — small (< 30 seconds, < 150 MB RAM)

**Dataset:** 6 small subprojects — ~47 files\
**Expectation:** BM25 starts to work, Recall@3 improvement +10–20%\
**Specific test:** build the "threshold curve" — add files one by one and watch how Recall@3 grows

---

### Tier 3 — medium (< 2 minutes, < 300 MB RAM)

**Dataset:** all 24 subprojects — ~195 files\
**Expectation:** BM25 works well, Recall@3 improvement +25–45%\
**Specific test:** find the minimum N of files at which the improvement stabilizes (BM25 saturation)

---

### Tier 4 — external (< 10 minutes)

**Dataset:** our project + an external project (mixed corpus)\
**Expectation:** BM25 works across projects if they use shared libraries\
**Specific test:** cross-project Recall@3 — does BM25 work when the definition of the method is from another project?

---

### Tier 5 — large corpus (one-time)

**Dataset:** several large C# projects\
**Goal:** show that BM25 scales — a corpus of 10 000 files gives reliable search\
**Expectation:** Recall@3 > 60% for cross-file methods

---

## Resource budget

| Tier | Time | RAM | Index disk |
|---|---|---|---|
| 1 | < 5 sec | < 60 MB | < 2 MB |
| 2 | < 30 sec | < 150 MB | < 5 MB |
| 3 | < 2 min | < 300 MB | < 20 MB |
| 4 | < 10 min | < 500 MB | < 80 MB |
| 5 | hours | < 2 GB | < 2 GB |

**Uses:** `12.SearchEngine.InvertedIndex` and `BM25Scorer` — already implemented!

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E04-BM25-CONTEXT-v1",
    "hypothesis": "BM25 cross-file search improves Recall@3 for cross-file method calls when corpus is large enough",
    "run_timestamp_utc": null,
    "tier": 1
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "cross_file_calls_found": null,
    "source_projects": ["01.Tokenizer"]
  },
  "baseline": {
    "name": "local-file-only-ngram",
    "recall_at_1": null,
    "recall_at_3": null,
    "recall_at_5": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "enhanced": {
    "name": "bm25-cross-file-search",
    "recall_at_1": null,
    "recall_at_3": null,
    "recall_at_5": null,
    "corpus_connectivity_ratio": null,
    "avg_bm25_candidates_returned": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null,
    "index_size_mb": null
  },
  "delta": {
    "recall_at_3_pct": null,
    "time_ms_pct": null,
    "memory_peak_mb_pct": null,
    "cpu_avg_pct_pct": null
  },
  "scaling_signal": {
    "corpus_size_files": null,
    "connectivity_ratio": null,
    "threshold_note": "BM25 starts helping when connectivity_ratio > 0.4 and files_count > 20"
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
# E04 — BM25 context vs local file · Tier [N]
Run: [date] · [N] files · [N] cross-file calls found

## Result: ✅ / ⚠️ / ❌

| Metric | Baseline (local) | Enhanced (BM25) | Δ | ≥5%? |
|---|---|---|---|---|
| Recall@1 | —% | —% | — | — |
| Recall@3 | —% | —% | — | — |
| Recall@5 | —% | —% | — | — |
| Time | — ms | — ms | — | — |
| Memory | — MB | — MB | — | — |
| Index size | — | — MB | — | — |

## BM25 threshold curve
With [N] files: corpus connectivity [ratio]
BM25 [helps / does not help enough yet]

## Next step: [PROMOTE / TUNE]
```

---

*E04 plan v1.0 — BM25 context search experiment · does not concern XIIGen*
