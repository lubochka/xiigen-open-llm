# Experiments — Plan of concrete actions v1.0
## What exactly to do with each experiment

**Project:** llm-mvp-core — subproject 34.Experiments\
**This document does not concern XIIGen.**

---

## Root problem: the tokenizer is wrong for three experiments

`ExperimentRunner` uses `CharLevelTokenize()`: each character → ASCII code 0–127.\
This gives `vocabSize = 128` and `seenTokens ≈ 76` on any C# file.

For **E03** (trigram) and **E06** (AST) this is fine: they need sequences, not the semantics of words.\
For **E01** (K-Means clusters), **E04** (PMI) and **E05** (hierarchy) this is wrong.\
Their theory works on words/subwords, not on characters.

**Rule:** if an experiment tests the idea «group similar tokens»,\
the tokens must be words or BPE subwords, not letters.

---

## Problem 2: a bug in E05: the guard never fires

```
Code: if (vocabSize < 100)  // vocabSize = max_token + 1 = 128 always for ASCII
128 < 100 = FALSE → the guard does not fire → the experiment runs on 76 characters
```

`seenTokens.Count < 100` must be checked, not `vocabSize < 100`.

---

## Seven concrete tasks

---

### Task 1 — ExperimentRunner: a tokenizer switch

**File:** `Infrastructure/ExperimentRunner.cs`

**What to add:** instead of one `CharLevelTokenize()`, two methods and a choice per experiment:

```csharp
// Char-level: for E03 (n-grams), E06 (AST comparison): characters carry enough structure
// BPE: for E01 (K-Means), E04 (PMI), E05 (hierarchy): words/subwords are needed

OperationResult<ExperimentResult> runResult = experimentId switch
{
    "E01" => _dispatcher.RunE01(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
    "E02" => _dispatcher.RunE02(CharLevelTokenize(dataset.CombinedText)),
    "E03" => _dispatcher.RunE03(CharLevelTokenize(dataset.CombinedText)),
    "E04" => _dispatcher.RunE04(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
    "E05" => _dispatcher.RunE05(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
    "E06" => _dispatcher.RunE06(CharLevelTokenize(dataset.CombinedText), dataset.CombinedText),
    _     => OperationResult<ExperimentResult>.Fail($"Unknown: {experimentId}"),
};
```

**BpeTokenize — a new private method:**

```csharp
// Tokenize the text through BPE from subproject 01 (already in the Solution).
// vocabSize — vocabulary size: 500 for Scale 0-1, 1000 for Scale 2+.
// Result: subwords such as "pub", "lic", "bool", "Validate" → integers.
private static IReadOnlyList<int> BpeTokenize(string text, int vocabSize)
{
    var bpe = new Tokenizer.BpeTokenizer();
    bpe.Train(text, Math.Max(256, vocabSize));
    return bpe.Encode(text);
}
```

**Expected effect:**
- E01: vocabSize ~300–500 BPE subwords, seenTokens ~300–400 → K-Means on words
- E04: a 300×300 PMI matrix instead of 128×128, filled much better
- E05: a real hierarchy «word → cluster of words → prediction of the next one»

**Gate B:** `BpeTokenize(csharpCode, 500)` returns tokens with `Max() > 255` (there are merges).

---

### Task 2 — E05: correct the guard

**File:** `Experiments/E05HierarchicalPrediction.cs`

**Before:**
```csharp
int vocabSize = train.Max() + 1;
if (vocabSize < 100)  // WRONG: vocabSize = 128 always for ASCII
```

**Needed:**
```csharp
int vocabSize = train.Max() + 1;
var seenTokens = Enumerable.Range(0, vocabSize).Where(t => tokenCounts[t] > 0).ToList();
if (seenTokens.Count < 50)  // RIGHT: how many tokens actually occur
    return OperationResult<ExperimentResult>.Fail(
        $"E05 needs ≥50 unique tokens, found {seenTokens.Count}. " +
        "With BPE (Task 1) this guard will not fire.");
```

After Task 1 this guard will become a safety net: with BPE there will be 300+ unique tokens.

---

### Task 3 — E04: remove the old result file

**What to do:**\
Delete `RESULT-E04-scale0.json` and `RESULT-E04-scale0.md` from the results folder.\
E04 has not been run with the new code: the file is from an old run with the mark `14:08`.\
When E04 is correctly skipped (Task 1 will add the token check), RunScaleLadder\
will write a new file with the note `SKIPPED` or `FAIL("Scale 2 needed")`.

**Additionally:** add to `ResultWriter.WriteSkipped()` a method for explicitly writing skips:

```json
{
  "experiment_id": "E04",
  "scale": 0,
  "status": "SKIPPED",
  "reason": "E04 requires Scale 2+ (~30K tokens). Current dataset: 1 433 tokens.",
  "next_action": "RUN_AT_SCALE_2"
}
```

---

### Task 4 — E01, E05: recompute the expected results after BPE

After Task 1, E01 and E05 will get the correct input data. New expectations:

**E01 at Scale 0 with BPE (vocabSize ~350):**
- K-Means K=50 on 350 unique BPE subwords → meaningful clusters
- `adaptiveK = min(50, 350/5) = 50`: now K is not cut down
- Expected result: accuracy +10–20% (the clusters will merge variants of one word)
- If it did not pass: Scale 1 (9 100 tokens): more data for K-Means

**E05 at Scale 0 with BPE (vocabSize ~350):**
- seenTokens ~300 → the guard `< 50` will not fire
- K=50 clusters on 300 tokens → 6 tokens per cluster on average
- Expected result: accuracy -5 to +5% (the hierarchy is still small, Scale 1 is needed)
- If it did not pass: Scale 1: at 9 100 tokens the hierarchy becomes significant

---

### Task 5 — Define what «Scale 1» means for each experiment

**Concrete instructions for Claude Code:**

```
Scale 1 = DatasetLoader.Load(scale: 1, projectRoot)
Reads: the whole 01.Tokenizer folder (all .cs files)
Files: ~9
Characters: ~6 267
BPE tokens (vocabSize=500): ~1 500–2 000
ASCII tokens: ~6 267

For each experiment on Scale 1:
  E01: BPE vocabSize=500, K=50: it should pass if the theory is right
  E02: CharLevel, K=50: more data for the clusters
  E03: CharLevel: a larger corpus, the trigram is more reliable
  E04: DO NOT RUN: Scale 2 is needed (~30K tokens from 5 subprojects)
  E05: BPE vocabSize=500: it should show a meaningful hierarchy
  E06: CharLevel + Roslyn: more AST nodes, more reliable statistics
```

**Launch command (add to the README):**
```csharp
var runner = new ExperimentRunner(
    projectRoot: @"path\to\llm_mvp_core",
    outputDir:   @"experiments\results");

// Run a specific experiment on Scale 1:
runner.Run("E01", scale: 1);

// Or run all on Scale 1:
foreach (var id in new[] { "E01", "E02", "E03", "E05", "E06" })
    runner.Run(id, scale: 1);

// Or an automatic ladder from Scale 0 to the first failure:
runner.RunScaleLadder("E01");
```

---

### Task 6 — E04: a concrete Scale 2 plan

E04 (PMI predictor) checks the theory: PMI is better than count-based Markov.\
This is a plausible idea: it just needs enough data.

**Scale 2 for E04:**
```
DatasetLoader.Load(scale: 2, projectRoot)
Reads: 01.Tokenizer + 02.DatasetPipeline + 05.Embeddings + 07.GraphEngine + 09.Inference
Files: ~47
BPE tokens (vocabSize=1000): ~7 000–10 000
PMI matrix 1000×1000: filled (not zero)
```

**Launch:**
```csharp
runner.Run("E04", scale: 2);
// ExperimentRunner will make sure that ApproxTokens >= 30_000 before the launch
```

---

### Task 7 — Update the pass/fail criterion in notes

Right now only technical details are written to notes (K=50, vocabSize=128).\
Add an **interpretation** to notes: what the result means for the theory:

```json
"notes": "K=50 clusters on 350 BPE tokens. The clusters merged variants of one word. accuracy_delta=+12.3% confirms the hypothesis: semantic families help prediction."
```

or

```json
"notes": "The PMI matrix is sparse: only 34% of rows have non-zero values. A reliable PMI needs a larger corpus. Run Scale 2."
```

---

## Summary table: file → task → lines of code

| File | Task | Lines |
|---|---|---|
| `Infrastructure/ExperimentRunner.cs` | Task 1: BpeTokenize + switch | 20 |
| `Experiments/E05HierarchicalPrediction.cs` | Task 2: correct the guard | 3 |
| `Infrastructure/ResultWriter.cs` | Task 3: WriteSkipped method | 15 |
| Results: delete `RESULT-E04-scale0.*` | Task 3: delete the old files | — |
| `Infrastructure/ExperimentRunner.cs` | Task 7: extend notes | 10 |

Total: ~4 files, ~50 lines.

---

## Expected results after all corrections

| Exp. | Scale 0 (now) | Scale 0 after Task 1 | Scale 1 (if Scale 0 did not pass) |
|---|---|---|---|
| E01 | ❌ +1.5% (ASCII) | ✅ we expect +10–20% (BPE) | If it did not pass: run |
| E02 | ✅ +11% | No changes | Run for confirmation |
| E03 | ✅ +14% | No changes | Run for confirmation |
| E04 | ⛔ Skip | Skip | ⛔ Skip → Scale 2 |
| E05 | ❌ -14% (ASCII + guard bug) | We expect neutral | If it did not pass: run |
| E06 | ✅ +30% | No changes | Run for confirmation |

---

## Time estimate

| Task | Days |
|---|---|
| 1 — BpeTokenize in ExperimentRunner | 0.5 |
| 2 — E05 guard | 0.5 |
| 3 — ResultWriter.WriteSkipped + file deletion | 0.5 |
| 7 — Extended notes | 0.5 |
| **Total** | **2 days** |

---

⛔ STOP — I am waiting for approval.

*Experiments Fix Plan v1.0 — does not concern XIIGen*
