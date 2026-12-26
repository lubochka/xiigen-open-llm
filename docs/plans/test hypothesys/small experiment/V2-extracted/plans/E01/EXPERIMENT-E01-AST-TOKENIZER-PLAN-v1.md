# E01 — Roslyn AST nodes instead of BPE tokens
## Separate experiment plan · LlmFromScratch.sln

**ID:** E01-AST-TOKENIZER\
**Source subproject:** 33.CodeCompletion (Level 1 — static analysis)\
**Alternative approach taken into account:** MICRO-EXPERIMENT-FRAMEWORK-v1 + RESEARCH-04 (unification through perplexity)

---

## The hypothesis

Representing C# code as a sequence of AST node types (SyntaxKind, ~200 unique values) instead of BPE tokens (substrings of code, 500–2000 unique values) makes the task of predicting the next token simpler: fewer options to choose from → higher accuracy with the same N-gram model.

The key consequence from RESEARCH-04: if the AST vocabulary saturates (stops growing) faster than the BPE vocabulary — this means that the model spends less capacity on «discovering» the structure of the code.

---

## What changes

| Parameter | Baseline | Enhanced |
|---|---|---|
| Tokenizer | `BpeTokenizer` from subproject 01 | `CSharpSyntaxTree.ParseText` → `DescendantNodes()` → `node.Kind().ToString()` |
| Token unit | Substring of code: `"public"`, `" bool"`, `"Validate"` | Node type: `"MethodDeclaration"`, `"PredefinedType"`, `"IdentifierName"` |
| Vocabulary size | 500–2000 on a typical C# project | ~150–200 (all SyntaxKind values of C#) |
| Prediction model | 3-gram model on BPE tokens | 3-gram model on AST types |

Measuring accuracy without a neural network (from MICRO-EXPERIMENT-FRAMEWORK):
```
1. Take 100 random positions in the code
2. For each one: take the 3 previous tokens (trigram)
3. Find all occurrences of the same trigram in the rest of the code
4. Predict the next one as the most frequent after this trigram
5. Error = the share of positions where the prediction did not match the real one
```

---

## Unique scaling axis: vocabulary saturation

**The central question of this experiment as the dataset grows:** at what moment does the AST vocabulary stop growing (saturate), while the BPE vocabulary keeps growing?

If AST saturates on Tier 2, and BPE saturates only on Tier 4 — this means that the AST representation is much more compact and generalizing.

```
Saturation metric = (new_unique_tokens_on_this_tier) / (all_unique_tokens_before_this_tier)

Value 0.05 = 5% new = close to saturation
Value 0.50 = 50% new = the vocabulary is still growing fast
```

---

## Ladder of tiers

### Tier 1 — micro (< 5 seconds, < 60 MB RAM)

**Dataset:** `01.Tokenizer` — 3 files, ~197 lines, ~2 000 BPE tokens\
**What we check:** does the principle work at all?\
**Focus:** the difference in vocabulary size (BPE vs AST)

Expected BPE vocabulary: 300–400 tokens\
Expected AST vocabulary: 50–80 node types\
Expected improvement of 3-gram accuracy: +15–25%

Transition step: prediction_error improved by ≥5% → we run Tier 2

---

### Tier 2 — small (< 30 seconds, < 150 MB RAM)

**Dataset:** 6 small subprojects — `01, 02, 05, 07, 09, 10` — ~47 files, ~9 100 tokens\
**What we check:** has the AST vocabulary already saturated here?\
**Focus:** the saturation metric for both vocabularies

The BPE vocabulary must grow roughly proportionally (×6 files → ~×3–4 new tokens)\
The AST vocabulary must grow less (most node types have already occurred on Tier 1)

Transition step: AST saturation metric < 0.15 (the vocabulary almost does not grow) → Tier 3

---

### Tier 3 — medium (< 2 minutes, < 300 MB RAM)

**Dataset:** all 24 subprojects — ~195 files, ~141 000 tokens\
**What we check:** is the advantage stable on the full project?\
**Focus:** absolute prediction accuracy + saturation

We expect: the AST vocabulary has saturated (saturation < 0.05), BPE is still growing\
The perplexity of the AST model must stay below that of the BPE model

Transition step: the accuracy improvement is stably ≥5% → Tier 4

---

### Tier 4 — external project (< 10 minutes)

**Dataset:** an external C# repository (for example, `dotnet/runtime` — a sample of 500 files)\
**What we check:** does it work on unfamiliar code?\
**Focus:** transferability — how much the AST vocabulary of one project helps on another

We expect: the AST vocabulary is fully stable (the same ~150–200 types, they are defined by the C# grammar)\
The BPE vocabulary for the new project will differ substantially

---

### Tier 5 — CodeSearchNet C# (hours, one-time)

**Dataset:** CodeSearchNet C# subset — ~500 000 functions\
**What we check:** the final confirmation\
**Focus:** perplexity over the whole corpus (the metric from RESEARCH-04)

We expect: the AST perplexity is consistently lower than the BPE perplexity

---

## Resource budget

| Tier | Time | RAM | CPU | Disk (results) |
|---|---|---|---|---|
| 1 | < 5 sec | < 60 MB | 1 thread | < 5 KB |
| 2 | < 30 sec | < 150 MB | 1 thread | < 10 KB |
| 3 | < 2 min | < 300 MB | 2 threads | < 20 KB |
| 4 | < 10 min | < 500 MB | 2 threads | < 50 KB |
| 5 | hours | < 2 GB | 4 threads | < 200 KB |

**Forbidden:** training a neural network, downloading data\
**Optimization:** cache the Roslyn AST between runs (parse a file once)

---

## JSON result (template, filled in during a run)

```json
{
  "meta": {
    "experiment_id": "E01-AST-TOKENIZER-v1",
    "hypothesis": "AST vocab (200 types) vs BPE vocab (500-2000) reduces prediction error via smaller choice space",
    "run_timestamp_utc": null,
    "tier": 1
  },
  "dataset": {
    "tier": 1,
    "files_count": 3,
    "tokens_bpe_approx": 2000,
    "source_project": "01.Tokenizer"
  },
  "baseline": {
    "name": "BPE-flat-tokens",
    "vocab_size": null,
    "prediction_error": null,
    "top1_accuracy": null,
    "top5_accuracy": null,
    "perplexity_3gram": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "enhanced": {
    "name": "AST-roslyn-node-types",
    "vocab_size": null,
    "vocab_saturation_ratio": null,
    "prediction_error": null,
    "top1_accuracy": null,
    "top5_accuracy": null,
    "perplexity_3gram": null,
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "delta": {
    "vocab_size_pct": null,
    "prediction_error_pct": null,
    "time_ms_pct": null,
    "memory_peak_mb_pct": null,
    "cpu_avg_pct_pct": null,
    "disk_write_bytes_pct": null
  },
  "scaling_signal": {
    "ast_saturation_ratio": null,
    "bpe_saturation_ratio": null,
    "note": "ast_saturation < 0.15 means vocabulary is stable → ready for Tier N+1"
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
# E01 — AST nodes vs BPE tokens · Tier [N]
Run: [date] · Dataset: [subproject] · [N] files · [N] tokens

## Result: ✅ PASSED / ⚠️ TUNE / ❌ FAILED

| Metric | Baseline (BPE) | Enhanced (AST) | Δ | Target ≥5%? |
|---|---|---|---|---|
| Vocabulary size | — | — | — | — |
| Prediction error | — | — | — | — |
| Perplexity (3-gram) | — | — | — | — |
| Time | — ms | — ms | — | — |
| Memory | — MB | — MB | — | — |
| CPU | —% | —% | — | — |
| Disk | — bytes | — bytes | — | — |

## Vocabulary saturation signal
AST saturation: [ratio] · BPE saturation: [ratio]
→ AST vocabulary [stable / keeps growing]

## Next step
[PROMOTE_TO_TIER_N+1 / TUNE_AND_RETRY: what exactly to tune]
```

---

*E01 plan v1.0 — AST tokenizer experiment · does not concern XIIGen*
