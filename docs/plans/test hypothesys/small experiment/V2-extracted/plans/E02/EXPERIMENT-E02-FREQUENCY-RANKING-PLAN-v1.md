# E02 — Ranking by call frequency vs alphabetical order
## Separate experiment plan · LlmFromScratch.sln

**ID:** E02-FREQUENCY-RANKING\
**Source subproject:** 34.CodeCompletion (Level 2A — usage statistics)\
**Alternative approach taken into account:** RESEARCH-03-T9 (T9 analogy: frequent words → short codes)

---

## The hypothesis

T9 on an old phone worked because it stored a table: "4-6-8-6" → {«town»: 847, «tово»: 0, «uoun»: 0}. It offered the most frequent one first. The same works for code autocompletion: if `myList.` — offer `Add` (called 38% of the time) and not `Aggregate` (called 0.1%).

**Key question when scaling:** how many observations are needed for reliable statistics? With 3 calls of one type the frequencies are noisy. With 50 they are stable.

---

## What changes

| Parameter | Baseline | Enhanced |
|---|---|---|
| Order of suggestions | Alphabetical (`Add`, `Aggregate`, `All`, `Any`...) | By call frequency in the project (`Add` → `Count` → `First` → ...) |
| Source of statistics | None | `UsageFrequencyCollector` — counting `type.method()` over all files |
| Metric | Top-1 accuracy: was the correct method suggested first? | The same |

Measurement:
```
1. Find all expressions of the form `type.method()` in the code
2. For 50 such expressions hide the part after the dot
3. Baseline: suggest the first method alphabetically
4. Enhanced: suggest the method with the highest frequency for the given type
5. Top-1 accuracy = % where the suggestion matched the real method
6. Top-5 accuracy = % where the real method was among the first 5 suggestions
```

---

## Unique scaling axis: statistical confidence

**Central question:** at what number of observations does frequency ranking stabilize?

```
Confidence metric = (methods with ≥10 observations) / (all methods)

Tier 1 (~2000 tokens): we expect confidence ~20–30% (little data, noisy)
Tier 2 (~9100 tokens): we expect ~50–60% (growing improvement)
Tier 3 (~141000 tokens): we expect ~80–90% (reliable statistics)
```

Hypothesis: **the improvement of Top-1 accuracy will grow together with the tier** — precisely because the T9 table becomes more reliable. This distinguishes E02 from E01 (E01 works well even on Tier 1; E02 shows its strength with a larger volume).

---

## Ladder of tiers

### Tier 1 — micro (< 3 seconds, < 40 MB RAM)

**Dataset:** `01.Tokenizer` — 3 files\
**Expectation:** Top-1 accuracy will improve modestly (+5–15%) — too few calls for reliable statistics\
**Confidence metric:** we expect ~20–30%\
**Goal:** make sure that the mechanism works, even if the improvement is small

---

### Tier 2 — small (< 30 seconds, < 100 MB RAM)

**Dataset:** 6 small subprojects (`01, 02, 05, 07, 09, 10`) — ~47 files\
**Expectation:** the improvement grows (+15–25%), confidence metric ~50%\
**Specific test:** for which types (List, IEnumerable, string) are the statistics already reliable?

---

### Tier 3 — medium (< 2 minutes, < 200 MB RAM)

**Dataset:** all 24 subprojects — ~195 files\
**Expectation:** Top-1 accuracy improvement +25–40%, confidence ~85%\
**Specific test:** Build a "T9 learning curve" — X axis = number of files, Y axis = Top-1 accuracy. Find the inflection point where the improvement slows down.

---

### Tier 4 — external project (< 10 minutes)

**Dataset:** an external C# project\
**Expectation:** the statistics of our project partly transfer (List.Add is frequent everywhere)\
**Specific test:** what percentage of the top methods coincides between the projects?

---

### Tier 5 — cross-project (one-time)

**Dataset:** several GitHub projects in C#\
**Goal:** build a universal "T9 table" for C# that works without training on a specific project

---

## Resource budget

| Tier | Time | RAM | Disk |
|---|---|---|---|
| 1 | < 3 sec | < 40 MB | < 3 KB |
| 2 | < 30 sec | < 100 MB | < 8 KB |
| 3 | < 2 min | < 200 MB | < 15 KB |
| 4 | < 10 min | < 400 MB | < 40 KB |
| 5 | hours | < 1 GB | < 100 KB |

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E02-FREQUENCY-RANKING-v1",
    "hypothesis": "Frequency-based method ranking (T9 style) outperforms alphabetical ordering for method completion",
    "run_timestamp_utc": null,
    "tier": 1
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "method_call_sites_found": null,
    "source_project": "01.Tokenizer"
  },
  "baseline": {
    "name": "alphabetical-order",
    "top1_accuracy": null,
    "top5_accuracy": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "enhanced": {
    "name": "frequency-ranked",
    "top1_accuracy": null,
    "top5_accuracy": null,
    "confidence_ratio": null,
    "methods_with_10plus_observations": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "delta": {
    "top1_accuracy_pct": null,
    "top5_accuracy_pct": null,
    "time_ms_pct": null,
    "memory_peak_mb_pct": null,
    "cpu_avg_pct_pct": null,
    "disk_write_bytes_pct": null
  },
  "scaling_signal": {
    "confidence_ratio": null,
    "learning_curve_point": null,
    "note": "confidence_ratio > 0.7 means statistics are reliable → top-1 improvement should be >20%"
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
# E02 — Call frequency vs alphabetical order · Tier [N]
Run: [date] · [N] files · [N] call sites found

## Result: ✅ / ⚠️ / ❌

| Metric | Baseline (alphabet) | Enhanced (frequency) | Δ | ≥5%? |
|---|---|---|---|---|
| Top-1 accuracy | —% | —% | — | — |
| Top-5 accuracy | —% | —% | — | — |
| Statistical confidence | — | —% | — | — |
| Time | — ms | — ms | — | — |
| Memory | — MB | — MB | — | — |

## T9 learning curve
With [N] files: confidence [ratio] → Top-1 improvement: [pct]%
The inflection point is expected at ~[N] files

## Next step
[PROMOTE / TUNE]
```

---

*E02 plan v1.0 — frequency ranking experiment · does not concern XIIGen*
