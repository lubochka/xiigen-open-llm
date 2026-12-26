# Experiments — Master README
## 6 independent plans · LlmFromScratch.sln

Each experiment is a separate file with a separate scaling axis.\
Source: subprojects 33–38 (CODE-COMPLETION-ALGORITHMS) +\
alternative approaches from `MICRO-EXPERIMENT-FRAMEWORK-v1` +\
the scaling framework from `RESEARCH-04-UNIFIED-PREDICTION-FRAMEWORK-v1`.

---

## Map of the experiments

| ID | Plan file | Subproject | What we test | Primary metric | Unique scaling axis |
|---|---|---|---|---|---|
| E01 | E01/EXPERIMENT-E01-AST-TOKENIZER-PLAN-v1.md | 33 | AST nodes vs BPE tokens | prediction_error | Vocabulary saturation: AST stabilizes earlier than BPE |
| E02 | E02/EXPERIMENT-E02-FREQUENCY-RANKING-PLAN-v1.md | 34 | Call frequency vs alphabet | top1_accuracy | Statistical confidence: the improvement grows with the volume |
| E03 | E03/EXPERIMENT-E03-NGRAM-MODEL-PLAN-v1.md | 35 | Optimal N for N-grams | perplexity | Context window: the optimal N grows with the data |
| E04 | E04/EXPERIMENT-E04-BM25-CONTEXT-PLAN-v1.md | 36 | BM25 search over the project | recall_at_3 | Corpus threshold: BM25 starts to work at N≥20 files |
| E05 | E05/EXPERIMENT-E05-SYNTAX-FILTER-PLAN-v1.md | 37 | Roslyn mask of allowed tokens | syntactically_correct_pct | Code complexity: the more complex, the bigger the gain |
| E06 | E06/EXPERIMENT-E06-PAGERANK-PLAN-v1.md | 38 | PageRank vs frequency | mrr | Graph density: PageRank works with a connected graph |

---

## Shared dataset tiers

All experiments use the same tiers, but each one has its own transition criterion:

| Tier | Dataset | Tokens | Files | Time limit | RAM limit |
|---|---|---|---|---|---|
| 1 | `01.Tokenizer` | ~2 000 | 3 | 30 sec | 80 MB |
| 2 | 6 small subprojects (01,02,05,07,09,10) | ~9 100 | 47 | 5 min | 200 MB |
| 3 | All 24 subprojects | ~141 000 | 195 | 10 min | 500 MB |
| 4 | External C# repository | ~200 000+ | 500+ | 20 min | 1 GB |
| 5 | CodeSearchNet C# or WikiText-103 CS | 500 000+ | — | hours | 4 GB |

---

## Experiment rules (shared by all)

```
FORBIDDEN: training a neural network (even 1 step of gradient descent)
FORBIDDEN: downloading external data during a run
FORBIDDEN: keeping files open longer than 1 second
FORBIDDEN: mixing several experiments in one run

REQUIRED: each run → one .json + one .md file
REQUIRED: file name = run-YYYY-MM-DD-NNN.json (NNN = the ordinal number of the run)
REQUIRED: update progress.json after each run

ALLOWED: cache the Roslyn AST between runs (parse a file once)
ALLOWED: use any already implemented subproject (01–38)
```

---

## Criteria for moving to the next tier (unique for each experiment)

| Experiment | Transition criterion | If it did not pass |
|---|---|---|
| E01 | prediction_error improvement ≥5% AND ast_saturation_ratio < 0.15 | Optimize the Roslyn cache |
| E02 | top1_accuracy improvement ≥5% AND confidence_ratio > 0.5 | Collect more call sites from the files |
| E03 | bigram perplexity < 0.6 × unigram perplexity | Check the vocabulary size (too big?) |
| E04 | recall_at_3 improvement ≥5% AND files_count ≥ 20 | E04 skips Tier 1, starts with Tier 2 |
| E05 | syntactically_correct_pct ≥ 95% AND top1_accuracy improvement ≥5% | Check the SemanticModel cache |
| E06 | mrr improvement ≥5% AND gini > 0.35 | E06 may not work on Tier 1 — this is normal |

---

## Structure of the result files

```
experiments/
├── README.md                              ← this file
├── schema/
│   └── experiment-result-v1.json         ← JSON Schema (already created)
├── E01-AST-TOKENIZER/
│   ├── EXPERIMENT-E01-AST-TOKENIZER-PLAN-v1.md    ← plan
│   └── results/
│       ├── run-YYYY-MM-DD-001.json        ← run results
│       └── run-YYYY-MM-DD-001.md
├── E02-FREQUENCY-RANKING/
│   ├── EXPERIMENT-E02-FREQUENCY-RANKING-PLAN-v1.md
│   └── results/
├── E03-NGRAM-MODEL/
│   ├── EXPERIMENT-E03-NGRAM-MODEL-PLAN-v1.md
│   └── results/
├── E04-BM25-CONTEXT/
│   ├── EXPERIMENT-E04-BM25-CONTEXT-PLAN-v1.md
│   └── results/
├── E05-SYNTAX-FILTER/
│   ├── EXPERIMENT-E05-SYNTAX-FILTER-PLAN-v1.md
│   └── results/
├── E06-PAGERANK-RANKING/
│   ├── EXPERIMENT-E06-PAGERANK-PLAN-v1.md
│   └── results/
└── progress/
    ├── progress.json                      ← summary over all experiments
    └── progress.md                        ← for a human
```

---

## Connection with the theory (RESEARCH-04)

All 6 experiments check the same idea:

> An N-gram/statistical model and the trained weight matrix of a neural network
> answer one question: P(next token | context)
> If approach X improves the N-gram accuracy → it will also improve the neural accuracy.

Therefore these experiments are not just useful in themselves. They **validate hypotheses before launching expensive training** (EXPERIMENT-HARNESS-v2-MARKOV-PROXY).

Order of work:
```
1. Run E01–E06 on Tier 1 (minutes, without a GPU)
2. The experiments that passed → promote them to Tier 2 (hours, without a GPU)
3. Tier 3–5 → with these experiments one can already move on to the neural network (EXPERIMENT-HARNESS-v1)
```

---

## Quick start — where to begin

**Recommended order of the first run:**

1. **E01** (AST tokenizer) — the fastest, the result is visible at once (< 5 sec)
2. **E03** (N-grams) — builds the base model, which the others need as a baseline
3. **E02** (Frequency) — uses the same data as E03
4. **E05** (Syntax filter) — also uses Roslyn, cache it together with E01
5. **E06** (PageRank) — needs the graph from `07.GraphEngine`, built once
6. **E04** (BM25) — start with Tier 2, not Tier 1 (a corpus of ≥20 files is needed)

---

## Progress (updated manually)

```json
{
  "last_updated": null,
  "experiments": {
    "E01": { "status": "NOT_STARTED", "best_tier_passed": null },
    "E02": { "status": "NOT_STARTED", "best_tier_passed": null },
    "E03": { "status": "NOT_STARTED", "best_tier_passed": null },
    "E04": { "status": "NOT_STARTED", "best_tier_passed": null },
    "E05": { "status": "NOT_STARTED", "best_tier_passed": null },
    "E06": { "status": "NOT_STARTED", "best_tier_passed": null }
  }
}
```

---

*README v1.0 — master experiment index · does not concern XIIGen*
