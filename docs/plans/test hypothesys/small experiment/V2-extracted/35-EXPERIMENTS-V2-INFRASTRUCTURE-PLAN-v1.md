# 35.ExperimentsV2 — Diagnosis and correction plan
## Why the result is unclear — and what needs to be added

**Project:** llm-mvp-core — subproject 35.ExperimentsV2\
**This document does not concern XIIGen.**

---

## What is good in V2

The algorithms are implemented correctly. Compared with V1 (34.Experiments):
- The metrics are more concrete: perplexity, MRR, Recall@3 — not just "accuracy"
- Each experiment has its own scaling axis (vocabulary saturation, confidence ratio, Gini, etc.)
- The plans are written well: a README, a separate file for each experiment

---

## Diagnosis: four missing components

### Problem 1 — No file loading (the same as in V1)

Each experiment takes ready data from the caller:

```
E01: string csharpSource       ← who reads the file?
E02: IReadOnlyList<string>      ← who collects the list of texts?
E03: IReadOnlyList<int>         ← who tokenizes?
E04: IReadOnlyList<(Id, Source)> + IReadOnlyList<(Query, ExpectedId)>  ← who builds the pairs?
E05: string csharpSource       ← who reads the file?
E06: IReadOnlyList<(Caller, Callee)>  ← who extracts the call graph?
```

Nobody. The experiments are "engines" without a "gearbox".

### Problem 2 — Different input formats require different adapters

V2 is more complex than V1 at this point: each experiment expects data in a special format.
E04 expects ready pairs "query → expected file". E06 expects call graph edges.
You cannot just "pass the text" — a separate adapter is needed for each experiment.

### Problem 3 — No JSON/MD output (the same as in V1)

`ExperimentV2Result` is returned from the method into memory. Not a single file is written.

### Problem 4 — Tier always = 1

All six files contain `Tier = 1` hard-coded. There is no mechanism of increasing load.\
Additionally: the README says that E04 "starts with Tier 2" — but the code does not check this.

---

## What to add: three files + a patch

```
35.ExperimentsV2/
├── Infrastructure/                     ← new folder (three files)
│   ├── DatasetLoader.cs                — reads .cs files by tier
│   ├── InputAdapters.cs                — prepares the needed format for each experiment
│   └── ResultWriter.cs                 — writes JSON + MD after each run
└── ExperimentRunner.cs                 ← new file (entry point)
```

Plus: a patch of `Tier = 1` in all six `E0*.cs` → `Tier = tier` (passed in from outside).

---

## Phase 1 — DatasetLoader (1 day)

**The same as V1 in meaning.** Reads `.cs` files by tier.

| Tier | What it reads | Files | ~Tokens |
|---|---|---|---|
| 1 | `01.Tokenizer` | ~3 files | ~2 000 |
| 2 | 6 small subprojects | ~47 files | ~9 100 |
| 3 | All 24 subprojects | ~195 files | ~141 000 |

Output type: `DatasetContents` — a list of pairs `(path, text)` + the concatenated text.

**Gate A:** compiles, the tests are green.\
**Gate B:** `Load(tier: 1)` returns 3+ files; `Load(tier: 2)` returns 47+.

---

## Phase 2 — InputAdapters (1.5 days)

**This is new compared with V1** — because V2 has different input formats.

Six static methods, each one takes `DatasetContents` and returns the ready input for its experiment:

```
AdaptForE01(DatasetContents) → string csharpSource
  Takes CombinedText — all project code as one string.

AdaptForE02(DatasetContents) → IReadOnlyList<string>
  Returns a list of file texts — each file separately (E02 looks for method calls).

AdaptForE03(DatasetContents) → IReadOnlyList<int>
  BPE-tokenizes CombinedText through BpeTokenizer from subproject 01.

AdaptForE04(DatasetContents) → (documents, queries)
  documents = list of (file_name, file_text)
  queries   = built automatically: for each method call from another file
              → query = method name, expected document = the file where it is defined
  Note: at Tier 1 (<20 files) it returns a warning that E04 needs Tier 2+.

AdaptForE05(DatasetContents) → string csharpSource
  Takes CombinedText (the same as E01).

AdaptForE06(DatasetContents) → IReadOnlyList<(Caller, Callee)>
  Builds the call graph through Roslyn: for each file it finds
  InvocationExpressionSyntax → pair (caller_method_name, callee_name).
```

**Why the adapters matter:** without them every user has to write 6 different pieces of data preparation code. With the adapters — one line per experiment.

**Gate A:** compiles.\
**Gate B:** `AdaptForE04(tier1Data)` returns a warning; `AdaptForE04(tier2Data)` returns ≥20 documents and ≥10 queries.

---

## Phase 3 — ResultWriter (1 day)

**Similar to the V1 ResultWriter, but for the new type `ExperimentV2Result`.**

After each run it writes two files:
```
experiments/E01-AST-TOKENIZER/results/run-YYYY-MM-DD-001.json
experiments/E01-AST-TOKENIZER/results/run-YYYY-MM-DD-001.md
```

**JSON** — a flat object according to the schema from `experiment-result-v1.json`:
```json
{
  "experiment_id": "E01-AST-TOKENIZER",
  "tier": 1,
  "run_at": "2026-04-30T12:00:00Z",
  "primary_metric": "prediction_error",
  "baseline_value": 0.312,
  "enhanced_value": 0.255,
  "improvement_pct": 18.3,
  "passed": true,
  "next_action": "PROMOTE_TO_NEXT_TIER",
  "scaling_signal": 0.04,
  "scaling_signal_note": "vocab_saturation_ratio — AST is close to saturation",
  "baseline_time_ms": 45,
  "enhanced_time_ms": 51,
  "notes": "..."
}
```

**MD** — a comparison table + a result line + a line with what to do next.

Additionally: updates `experiments/progress/progress.json` and `progress.md`.

**Gate B:** after `Write(result)` the files exist and parse correctly through `JsonDocument`.

---

## Phase 4 — ExperimentRunner + Tier patch (1 day)

**ExperimentRunner** — the entry point, connects all components:

```
Run(experimentId, tier, projectRoot):
  1. DatasetLoader.Load(tier, projectRoot)
  2. InputAdapters.AdaptFor{EXX}(dataset)
  3. Dispatcher.RunE{XX}(adaptedInput)
  4. result with { Tier = tier }   ← patch of the hard-coded Tier = 1
  5. ResultWriter.Write(result)
  6. Return result

RunTierLadder(experimentId, projectRoot):
  → Run(tier=1) → if Passed → Run(tier=2) → ...
  → stop at the first TUNE_OR_ABANDON
```

**Special logic for E04:** if tier < 2 → return `OperationResult.Fail("E04 требует Tier 2+, сейчас <20 файлов")` (E04 requires Tier 2+, now <20 files) without running.

**Patch of `Tier = 1`** in all six `Experiments/E0*.cs`: it is one commit, six lines.

**Gate B:** `runner.Run("E01", tier: 1, projectRoot)` → the file `run-YYYY-MM-DD-001.json` exists, `passed` and `improvement_pct` are correct.

---

## Order of the phases and dependencies

```
Phase 1 (DatasetLoader)
    ↓
Phase 2 (InputAdapters)   ← depends on DatasetLoader
    ↓
Phase 3 (ResultWriter)    ← can run in parallel with Phase 2
    ↓
Phase 4 (ExperimentRunner) ← depends on 1 + 2 + 3
```

---

## Plan check

### Are all four problems covered?

| Problem | Solution | Phase |
|---|---|---|
| No file loading | DatasetLoader | 1 |
| Different input formats | InputAdapters | 2 |
| No JSON/MD output | ResultWriter | 3 |
| Tier always = 1 | patch + ExperimentRunner | 4 |

### DNA rules

| Rule | Check |
|---|---|
| Rule 1 | DatasetContents — a sealed record with primitives ✓ |
| Rule 3 | DatasetLoader.Load, ResultWriter.Write → OperationResult<T> ✓ |
| Rule 7 | The file name includes the date and a sequence number → idempotent ✓ |
| Rule 8 | ResultWriter writes JSON to disk before updating progress ✓ |

### What does not change

Six files `E01–E06`, `NgramModel`, `ResultTypes`, `ExperimentsV2Dispatcher` — no changes in logic. Only the patch `Tier = 1` in six places.

---

## Time estimate

| Phase | Days |
|---|---|
| 1 — DatasetLoader | 1 |
| 2 — InputAdapters | 1.5 |
| 3 — ResultWriter | 1 |
| 4 — ExperimentRunner + patch | 1 |
| **Total** | **4.5 days** |

---

⛔ STOP — I am waiting for approval of the plan.

*35.ExperimentsV2 Infrastructure Plan v1.0 — does not concern XIIGen*
