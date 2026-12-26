# 34.Experiments — Infrastructure Fix Plan
## Subproject 34: three missing components for closing the measurement loop

**Project:** llm-mvp-core — subproject 34.Experiments\
**Language:** C# / .NET 9\
**External packages:** only Microsoft.CodeAnalysis.CSharp (Roslyn, already used in subproject 13)\
**Document:** a correction plan, not an implementation\
**This document does not concern XIIGen.**

---

## What Claude Code built, and what is missing

Claude Code implemented six algorithms (E01–E06) and they work correctly: 544 tests are green. The problem is not in the algorithms: the problem is that the measurement loop is not closed.

**Three missing components:**

```
What exists:
  E01..E06 — algorithms, take List<int> tokens from outside ✅
  ExperimentsDispatcher — router ✅
  BigramMarkov, TrigramMarkov — utilities ✅
  ExperimentResult — result type ✅

What is missing:
  ❌ DatasetLoader  — nobody reads .cs files from the project
  ❌ ResultWriter   — results stay in memory, JSON/MD are not written
  ❌ ExperimentRunner — no mechanism for increasing load (Scale Ladder)
  ❌ MemoryMb = 0  — memory measurement is not implemented
```

Consequence: an experiment cannot be run without writing code outside.\
Not a single `RESULT-*.json` or `RESULT-*.md` file is created.

---

## The Infrastructure folder — four new files

```
34.Experiments/
├── Infrastructure/                  ← new folder
│   ├── DatasetLoader.cs             — reads .cs files by load tier
│   ├── ExperimentRunner.cs          — connects loading + algorithm + writing
│   ├── ResourceMonitor.cs           — memory measurement (GC-based, without external tools)
│   └── ResultWriter.cs              — writes JSON + MD after each run
└── (everything else unchanged)
```

Plus: a patch of six `Experiments/E0*.cs` files: replace `MemoryMb = 0` with a real measurement.

---

## Phase 1 — DatasetLoader (1 day)

**What it does:** reads the project's `.cs` files from the needed subfolders and returns their contents as `DatasetContents`.

**Six load tiers:**

| Scale | Name | What it reads | ~Tokens |
|---|---|---|---|
| 0 | Markov-micro | BpeTokenizer.cs (one file) | ~1 000 |
| 1 | Markov-small | the whole 01.Tokenizer subproject | ~9 100 |
| 2 | Markov-medium | 01 + 02 + 05 + 07 + 09 | ~30 000 |
| 3 | Probe-small | the same as Scale 1 | ~9 100 |
| 4 | Probe-medium | the same as Scale 2 | ~30 000 |
| 5 | Full | the whole project (00–14) | ~141 000 |

**Input parameter:** `(int scale, string projectRoot)` — path to the root of `llm_mvp_core`.\
**Output type:** `OperationResult<DatasetContents>` where `DatasetContents` contains:
- a list of file paths
- the contents of each file
- the whole text glued into one string (for E01–E05)
- the number of characters and the approximate number of tokens

**Filtering rule:** skip files from `/bin/`, `/obj/`, `*.g.cs`, `*.generated.cs`.

**Gate A:** `dotnet build` without errors, tests green.\
**Gate B:** `Load(scale: 0, projectRoot)` returns one file with text; `Load(scale: 1)` returns 9+ files.

---

## Phase 2 — ResourceMonitor (0.5 days)

**What it does:** measures the memory allocated by the algorithm (above the baseline of the process) and the time.

**Why GC-based:** `GC.GetTotalMemory()` works without external packages, without administrator rights, on any OS.

**Interface:** `Start()` / `Stop()` → returns `ResourceSnapshot { ElapsedMs, PeakMemoryMb }`.\
Before `Start()`, `GC.Collect()` is called to clear the baseline.

**Patch of six files:** replace `MemoryMb = 0` with `GC.GetTotalMemory(false) / 1_048_576.0`.\
One line in each file, two occurrences (baseline and enhanced).

**Gate A:** compiles.\
**Gate B:** `monitor.Start(); AllocateSomeMb(10); var s = monitor.Stop();` → `s.PeakMemoryMb > 5`.

---

## Phase 3 — ResultWriter (1 day)

**What it does:** takes `ExperimentResult` + `DatasetContents` and writes two files:

```
experiments/results/RESULT-{EXX}-scale{N}.json   ← machine-readable
experiments/results/RESULT-{EXX}-scale{N}.md     ← human-readable table
experiments/results/progress.md                  ← summary of all runs
experiments/results/progress.json
```

**JSON format:** a flat object with the fields `experiment_id`, `scale`, `tier_name`, `dataset.*`, `baseline.*`, `enhanced.*`, `delta.*`, `passed`, `next_action`, `notes`. It matches `experiment-result.schema.json` from the folder `docs/experiments/schema/`.

**MD format:** one comparison table:

```markdown
| Metric | Baseline | Enhanced | Δ |
|---|---|---|---|
| Accuracy | 34.2% | 41.8% | +22.2% ✅ |
| Time | 45 ms | 48 ms | 6.7% slower ⚠️ |
| Memory | 87 MB | 12 MB | 86.2% less ✅ |
```

Signs: `✅` = improvement ≥ 5%, `⚠️` = improvement 0–5% or neutral, `❌` = deterioration.

**The directory is created automatically** if it does not exist.

**Gate A:** compiles, tests green.\
**Gate B:** after `Write(result, dataset)` the files exist on disk and parse correctly as JSON.

---

## Phase 4 — ExperimentRunner (1 day)

**What it does:** closes the chain. It takes the experiment name and the Scale and does everything else itself.

**Two methods:**

```
Run(experimentId, scale, projectRoot)
  → Load data → Tokenize → Run E0N → Correct Scale in result → Write → Return

RunScaleLadder(experimentId, projectRoot, maxScale = 5)
  → Run(scale=0) → if Passed: Run(scale=1) → ... → stop at < 5%
  → after each Scale: update progress.md
```

**Tokenization:** character level (ASCII codes 0–127): it does not require a BPE model and is enough for the Markov experiments.

**Correcting Scale:** the experiments return `Scale = 0` hard-coded. `ExperimentRunner` overwrites it: `result with { Scale = scale }`.

**Console output** after each Scale (for running by hand):
```
E06 Scale 0: Markov-micro (~1 000 tokens)
  Baseline accuracy:  42.1%
  Enhanced accuracy:  91.3%
  Delta:              +117.1%
  Result:             PROMOTE_TO_NEXT_SCALE
```

**Gate A:** compiles, tests green.\
**Gate B:** `runner.Run("E06", scale: 0, projectRoot)` → the file `RESULT-E06-scale0.json` exists, `passed` is correct.\
**Gate C:** explicit approval from Luba before Gate B.

---

## Plan check

### Are all components covered?

| Problem | Solution | Phase |
|---|---|---|
| No file loading | DatasetLoader | Phase 1 |
| MemoryMb = 0 | ResourceMonitor + patch | Phase 2 |
| No JSON/MD output | ResultWriter | Phase 3 |
| Scale always = 0 | ExperimentRunner | Phase 4 |
| No increasing load | RunScaleLadder() | Phase 4 |

### DNA rules

| Rule | Check |
|---|---|
| Rule 1 (no typed models) | DatasetContents, ResourceSnapshot are sealed records with primitive fields ✓ |
| Rule 3 (OperationResult everywhere) | DatasetLoader.Load, ResultWriter.Write → OperationResult<T> ✓ |
| Rule 7 (idempotency) | The file name includes Scale → a repeated run creates a new file ✓ |
| Rule 8 (store before the event) | ResultWriter.Write writes to disk before progress is updated ✓ |

### What does not change

Six files `E01–E06`, `BigramMarkov`, `TrigramMarkov`, `ExperimentsDispatcher`, `ExperimentTypes`: no changes in the logic. Only the `MemoryMb = 0` patch in six places.

---

## Time estimate

| Phase | Days |
|---|---|
| Phase 1 — DatasetLoader | 1 |
| Phase 2 — ResourceMonitor + MemoryMb patch | 0.5 |
| Phase 3 — ResultWriter | 1 |
| Phase 4 — ExperimentRunner | 1 |
| **Total** | **3.5 days** |

---

⛔ STOP — I am waiting for approval of the plan before implementation.

*34.Experiments Infrastructure Fix Plan v1.0 — does not concern XIIGen*
