# Promotion of the experiments that passed — detailed plan
## E01 · E02 · E03 · E05

**This document does not concern XIIGen.**

For each experiment:
- what we know now (numbers from real runs)
- what exactly to run next
- what concretely must change
- the criterion "passed"
- what to do if it did not pass

---

## E01 — AST tokens vs BPE tokens

### What we know now (Tier 1 — 3 files, ~2 000 BPE tokens)

```
BPE trigram:     perplexity = 7 057 795  top1 = 21.2%
AST trigram:     perplexity =     2 787  top1 = 50.8%
Improvement:     +100% (99.96%)
AST saturation:  0.147 (14.7% new types in validation vs training)
AST types found: 70 of ~200 possible in C#
```

**Why the baseline is so bad:** BPE with vocab=512 on 3 files (~2 000 tokens) — almost every trigram is unique. Most positions in validation did not occur in training → the perplexity explodes to millions. This is not a bug, this is the mathematics of a small dataset.

**What signal=0.147 means:** 14.7% of the AST types in validation were new compared with training. The vocabulary has not saturated yet — we have not yet seen all ~200 types of C# nodes.

**The key question for the next tier:** will the AST vocabulary saturate with a larger dataset, and will the advantage persist when BPE also gets more data?

---

### Next step: Tier 2 — 6 subprojects (~47 files, ~17 000 tokens)

**Includes:** `01.Tokenizer`, `02.DatasetPipeline`, `05.Embeddings`, `07.GraphEngine`, `09.Inference`, `10.LoRA`

**Run:**
```csharp
runner.Run("E01", tier: 2)
// or automatically through:
runner.RunTierLadder("E01")  // start with Tier 1, automatic climb
```

**What concretely will change:**
- BPE on 17K tokens: the perplexity will fall from 7M to ~500-2000 (more patterns covered)
- AST vocabulary: it will grow from 70 types to ~120-150 of 200 (it will practically saturate)
- the signal `ast_saturation_ratio` must fall below 0.05 (≤5% new types)

**The criterion "passed" on Tier 2:**
- `improvement_pct` ≥ +5%
- `scaling_signal` (ast_saturation_ratio) < 0.10 — the vocabulary has stabilized

**What to look at in notes:**
```
bpeVocab=512, astTypes=XXX  ← we expect 120-150 (it was 70)
bpeTop1=XX%, astTop1=XX%    ← we expect both to grow, AST still better
```

**If it did not pass on Tier 2:** unlikely, but if delta < 5% — check that vocab=512 is not too small (try vocab=1024 in the argument `bpeVocabSize`).

**If it passed on Tier 2:** run `runner.Run("E01", tier: 3)` for confirmation on the full project.

---

## E02 — Ranking by frequency (T9 style) vs alphabetical order

### What we know now (progression over all tiers)

```
Tier 1:  27 calls,    17 receivers,  confRatio=0.0%  →  delta=0%     SCALE_UP
Tier 2: 153 calls,    60 receivers,  confRatio=0.0%  →  delta=+14.1% PASSED
Tier 3: 2296 calls,  579 receivers,  confRatio=2.9%  →  delta=+22.6% PASSED
```

**Key observations:**
1. On Tier 2 (153 calls) it already works (+14.1%) despite confRatio=0% — which means that frequency already helps with 1-3 observations
2. When scaling Tier 2 → Tier 3: calls ×15, but delta only +8.5% (from 14% to 22%)
3. On Tier 3 confRatio=2.9% — only 2.9% of the pairs have ≥10 observations. Most methods are seen 1-3 times

**Question:** growth is slowing down. How far can delta go with an even larger volume?

---

### Next step: external C# project (Tier 4)

Tier 3 = the whole llm_mvp_core (~195 files). The next one is an external real project.

**Recommended project:** any public C# repository with real code.\
Suitable options (all MIT or Apache):
- `dotnet/runtime` (very large, take a sample of 500 files)
- `dotnet/aspnetcore` (medium-sized, all of it)
- Any corporate C# project

**How to add it to DatasetLoader:**

Add Tier 4 to `Infrastructure/DatasetLoader.cs`:
```csharp
// In ResolveFolders():
4 => new[] { externalProjectRoot }  // path to the external project
// Where externalProjectRoot is a parameter or a constant
```

Or simpler — run `InputAdapters.ForE02` manually on the new files and pass the result to `_d.RunE02(sources, tier: 4)`.

**What concretely will change:**
- Calls will grow ~10-50x (tens of thousands of method calls)
- confRatio will grow from 2.9% to ~20-40% (popular methods will have tens of observations)
- Expected delta: +30-45%

**The criterion "passed" on Tier 4:**
- `improvement_pct` ≥ +5% (very likely)
- `confRatio` > 10% — sufficiently reliable statistics
- `totalCalls` > 5000

**What to look at in notes:**
```
totalCalls=XXXXX         ← we expect >5000
confRatio=XX%            ← we expect >10%
```

**If confRatio is still < 5%:** the external project is too small, a larger one is needed.

**If delta stops growing (plateau):** this is normal — we have found the accuracy limit of the given algorithm. Record it as the final result.

---

## E03 — The optimal N for the N-gram model

### What we know now (progression over the tiers)

```
Tier 1:     2 158 tokens, optimalN=1  →  delta=0%     SCALE_UP
Tier 2:    17 718 tokens, optimalN=1  →  delta=0%     SCALE_UP
Tier 3:   410 897 tokens, optimalN=2  →  delta=+30.1% PASSED
```

**Key observations:**
1. It took **410 000 BPE tokens** for the bigram to finally exceed the unigram
2. Why so many: vocab=512 → bigram table 512² = 262 144 possible pairs. ~5 observations per pair are needed = ~1.3M transitions. At 410K tokens it is around the point of sufficiency
3. The trigram has not helped yet (optimalN=2, not 3) — many times more data is needed
4. Perplexity: 244 → 171 (unigram → bigram). The trigram still has a large potential

**Question:** at what volume will the trigram (N=3) start working?

---

### Next step: an external large C# project (Tier 4)

**Minimum size for the trigram:**\
vocab=512 → trigram table: 512³ = 134M pairs. With ≥5 obs each → ~670M transitions.\
This is unrealistic for one project. Conclusion: **with vocab=512 the trigram is unreachable in practice**.

**Two options:**

**Option A (recommended first): reduce vocab to 128**
```csharp
// In InputAdapters.ForE03 or in the call:
tok.Train(d.CombinedText, vocabSize: 128);  // was 512
```
With vocab=128: bigram = 128² = 16K pairs. Trigram = 128³ = 2M pairs.\
On 410K tokens the trigram may already become optimal.

**Run after changing vocab:**
```csharp
runner.Run("E03", tier: 3)  // the same Tier 3 data, but vocab=128
```

We expect: optimalN=3, delta ≥ +40%

**Option B: enlarge the dataset with vocab=512**\
An external project with ≥ 2M tokens is needed.\
Lower priority — option A checks the hypothesis faster.

**The criterion "passed" (for option A):**
- `optimalN` = 3 (the trigram has become optimal)
- `improvement_pct` ≥ +5%

**What to look at in notes:**
```
optimalN=3         ← target
tokenCount=410897  ← the same data, smaller vocab
```

**If optimalN=2 again:** try vocab=64 or add external data.

---

## E05 — Roslyn grammar mask

### What we know now (two runs on Tier 1)

```
Run 1 (the old tautological mask):
  baseline=0.508, enhanced=0.508, delta=0%
  syntaxCorrectPct=73.3%, avgMask=3.0

Run 2 (the corrected mask from all files):
  baseline=0.508, enhanced=0.660, delta=+29.9%
  syntaxCorrectPct=99.5%, avgMask=3.8, maskP10=1, maskP90=12
  astNodes=962
```

**Key observations:**
1. The correction of the mask gave a huge jump: 0% → 30% improvement
2. `syntaxCorrectPct=99.5%` — almost all predictions are syntactically correct (it was 73.3% before the correction)
3. `avgMask=3.8` — on average only 3.8 allowed continuations out of a vocabulary of ~200 AST types. A very hard restriction
4. `maskP10=1` — 10% of the positions have only 1 allowed option (deterministic grammar!)

**Key question:** the mask is built from 3 files (Tier 1). On Tier 2 the mask will cover more C# patterns — will this improve the result, or have we already reached the limit?

---

### Next step: Tier 2 — 6 subprojects (~47 files)

```csharp
runner.Run("E05", tier: 2)
```

**What concretely will change:**

On Tier 1: the grammar table is built from 3 files of the Tokenizer. This gives good coverage of the basic C# constructs (methods, conditions, loops), but it may miss patterns from other subprojects (GraphEngine, Embeddings).

On Tier 2: the table includes 47 files with more diverse code:
- `05.Embeddings` — matrix operations, LINQ, generic types
- `07.GraphEngine` — recursive structures, graph traversal
- `09.Inference` — complex generation patterns

**We expect:**
- `avgMask` will grow slightly (more patterns in the table)
- `syntaxCorrectPct` will stay at ~99%+ (the C# grammar does not change)
- `improvement_pct` will stay in the range +20-35%
- Or: delta will grow to +35-45% because the mask from 47 files reflects the C# grammar more precisely

**The criterion "passed" on Tier 2:**
- `improvement_pct` ≥ +5% (almost guaranteed)
- `syntaxCorrectPct` ≥ 95%

**What to look at in notes:**
```
syntaxCorrectPct=99.X%    ← must stay high
avgMask=X.X               ← we expect 3.8-5.0 (slightly more patterns)
maskP10=X                 ← if it grows — the mask has become softer (less benefit)
```

**Important signal:** if `maskP10` grows from 1 to 5+ — the mask has become too wide. This means that with a larger dataset the grammar table has become too permissive and the advantage will shrink. If this has happened — consider restricting the table to strictly grammatical transitions only (not empirical ones).

---

## Summary: what to run

| Exp | Current tier | Next action | Command |
|---|---|---|---|
| E01 | Tier 1 (+100%) | Run Tier 2 | `runner.Run("E01", tier: 2)` |
| E02 | Tier 3 (+22.6%) | Add the external project as Tier 4 | Add Tier 4 to DatasetLoader |
| E03 | Tier 3 (+30.1%) | Reduce vocab: 512→128, repeat Tier 3 | Change vocabSize in InputAdapters.ForE03 |
| E05 | Tier 1 (+29.9%) | Run Tier 2 | `runner.Run("E05", tier: 2)` |

---

## Order for Claude Code

```
1. E01 and E05 — run them at once (no code changes):
   runner.Run("E01", tier: 2)
   runner.Run("E05", tier: 2)
   We expect: both PASSED with a smaller delta than on Tier 1 (but ≥5%)

2. E03 — change one parameter:
   In Infrastructure/InputAdapters.cs find ForE03:
     tok.Train(d.CombinedText, vocabSize: 512);
   Change it to:
     tok.Train(d.CombinedText, vocabSize: 128);
   -> dotnet build -> 0 Error(s)
   runner.Run("E03", tier: 3)
   We expect: optimalN=3, delta > 30%

3. E02 — add Tier 4 to DatasetLoader:
   In Infrastructure/DatasetLoader.cs add Tier 4:
     // Tier 4 = external C# project
     // In ResolveFolders add case 4
   Specify the path to the external project
   runner.Run("E02", tier: 4)
   We expect: confRatio > 5%, delta > 25%

4. After all runs:
   runner.RunAll()
   Check progress.md — all 4 experiments must be PASSED on the new tiers
```

---

## What the results mean for the big picture

When all 4 experiments pass the next tier, this means:

- **E01** is confirmed at a real scale: AST tokens are consistently better than BPE, not only on a tiny dataset
- **E02** shows that the T9 analogy works with sufficient statistics (~10+ observations per method)
- **E03** finds the optimal N for C# code — this is a direct parameter for the N-gram stage in the pipeline
- **E05** confirms that the grammar mask improves quality, which is important for autocompletion in agents

All four together close Scale 1 and give the ground for building the next level — a probe neural network (2 layers, 64 dim, 100 steps) on top of the same datasets.

---

*Promotion Plan v1.0 — E01/E02/E03/E05 · does not concern XIIGen*
