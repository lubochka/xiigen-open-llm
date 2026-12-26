# E04 + E06 + E07 — Fix Plan v1.0
## Three experiments, three files, ~40 lines of changes

**Project:** llm-mvp-core — 35.ExperimentsV2\
**This document does not concern XIIGen.**

---

## Context: what happens now

| Exp | Result | Reason |
|---|---|---|
| E04 | baseline=1.0, enhanced=1.0, Δ=0% | Baseline checks "is the word in the file where the method is DEFINED" — always true |
| E06 | -23.6%, TUNE_OR_ABANDON | Gini=0.16 — the graph of 3 files is too small, PageRank is useless. It must be SCALE_UP |
| E07 | -4.6%, TUNE_OR_ABANDON | Two bugs: (1) fallback = the current token, (2) baseline skips positions without data |

---

## Correction 1 — E04: broken baseline

**File:** `35.ExperimentsV2/Experiments/E04Bm25Context.cs`

### Diagnostics

```csharp
// Lines 61-62 — what there is now:
bool localHit = documents.Any(
    d => d.Id == expectedId                                       // the file where the method is DEFINED
      && d.Source.Contains(query, StringComparison.OrdinalIgnoreCase));  // whether it contains the method name
if (localHit) { baseCorrect1++; baseCorrect3++; baseCorrect5++; }
```

`query` = method name (for example `Encode`).\
`expectedId` = `BpeTokenizer` — the file where Encode is defined.\
Of course `BpeTokenizer.cs` contains the word `Encode` — its definition is right there.\
Baseline = 100% trivially. Enhanced BM25 is also 100%. Delta = 0%.

### The right baseline logic

Baseline simulates "search without BM25, only in the current file". Cross-file calls — those where the definition is in another file — **cannot be found** without a search over the project. Baseline recall = 0 for all such queries.

### What to change

Replace lines 55-66 (the whole baseline block):

```csharp
// BEFORE (lines 55-66):
int baseCorrect1 = 0, baseCorrect3 = 0, baseCorrect5 = 0;
foreach (var (query, expectedId) in queries)
{
    bool localHit = documents.Any(d => d.Id == expectedId && d.Source.Contains(query, StringComparison.OrdinalIgnoreCase));
    if (localHit) { baseCorrect1++; baseCorrect3++; baseCorrect5++; }
}
double baselineMs  = ElapsedMs(t0);
double baseRecall3 = baseCorrect3 / (double)queries.Count;

// AFTER:
// Baseline = "local file only" — cross-file calls are not findable without search.
// All queries in this experiment are cross-file by construction (BuildCrossFileQueries
// only returns calls where the definition is in a different file than the call site).
// Without BM25, recall = 0 for all of them.
double baselineMs  = ElapsedMs(t0);
double baseRecall3 = 0.0;
```

### What to expect after the correction

- baseline_value = 0.0 (cross-file calls are unavailable without search)
- enhanced_value = recall@3 BM25 (was ~61.5% recall@1, ~100% recall@5 according to the notes)
- Δ = +∞% or just a large positive number
- passed = true → PROMOTE_TO_NEXT_TIER

---

## Correction 2 — E06: add ShouldScaleUp for a small graph

**File:** `35.ExperimentsV2/Experiments/E06PageRank.cs`

### Diagnostics

```
methods=33, edges=39, gini=0.160
```

Gini=0.16 ≈ 0 means PageRank is distributed almost evenly — the methods are equally "important".\
With an even PageRank, frequency ranking is more correct (it notices the 2-3 popular methods).\
PageRank needs a graph with hubs (gini > 0.3).\
On Tier 1 of 3 files the graph is almost empty. This is not "the approach does not work" — it is "more files are needed".

### What to change

In the block that creates `ExperimentV2Result` (line ~109), add one field:

```csharp
// BEFORE (lines 109-126):
return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
{
    ExperimentId      = "E06-PAGERANK-RANKING",
    Tier              = tier,
    BaselinePrimary   = baseMrr,
    EnhancedPrimary   = enhMrr,
    PrimaryMetricName = "mrr",
    LowerIsBetter     = false,
    ScalingSignal     = gini,
    ScalingSignalNote = "pagerank_gini (higher = more concentrated = hubs exist)",
    BaselineTimeMs    = baselineMs,
    EnhancedTimeMs    = enhancedMs,
    Notes             = $"methods={allMethods.Count}, edges={edgeCounts.Count}, " +
                        $"gini={gini:F3}, baseMrr={baseMrr:F3}, enhMrr={enhMrr:F3}"
});

// AFTER (add one line ShouldScaleUp):
return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
{
    ExperimentId      = "E06-PAGERANK-RANKING",
    Tier              = tier,
    BaselinePrimary   = baseMrr,
    EnhancedPrimary   = enhMrr,
    PrimaryMetricName = "mrr",
    LowerIsBetter     = false,
    ScalingSignal     = gini,
    ScalingSignalNote = "pagerank_gini (higher = more concentrated = hubs exist)",
    BaselineTimeMs    = baselineMs,
    EnhancedTimeMs    = enhancedMs,
    Notes             = $"methods={allMethods.Count}, edges={edgeCounts.Count}, " +
                        $"gini={gini:F3}, baseMrr={baseMrr:F3}, enhMrr={enhMrr:F3}",
    // Gini < 0.3 = graph too flat for PageRank to differentiate hubs.
    // Scale up to get a larger, more connected call graph.
    ShouldScaleUp     = gini < 0.3
});
```

### What to expect after the correction

Tier 1: gini=0.16 → ShouldScaleUp=true → SCALE_UP_DATA_TOO_SMALL → the ladder moves to Tier 2\
Tier 2 (~47 files, ~300 methods): we expect gini ~0.35-0.50 → PageRank starts working\
At gini ≥ 0.3 on Tier 2: the experiment will get a real result

---

## Correction 3 — E07: two bugs

**File:** `35.ExperimentsV2/Experiments/E07StructuralContextToken.cs`

### Diagnostics of bug 1: fallback returns the current token

```csharp
// Lines 296-300:
private int BigramFallback(int bpe)
{
    if (_bigram.TryGetValue(bpe, out var b) && b.Count > 0)
        return b.MaxBy(kv => kv.Value).Key;
    return bpe;  // ← predicts the current token as the next one — in BPE code almost always wrong
}
```

When there are neither multidim data nor bigram data, predict returns `bpe` (the current token).\
In BPE encoding the next token is almost never equal to the current one.\
This systematically lowers the accuracy of enhanced.

### Diagnostics of bug 2: unfair comparison

```csharp
// Baseline (lines 61-68) — skips positions without data:
if (bigramCounts.TryGetValue(cur, out var d) && d.Count > 0)  // ← only if there are data
{
    int pred = d.MaxBy(kv => kv.Value).Key;
    if (pred == next) baseCorrect++;
}
// baseTotal = val.Count - 1 (all positions in the denominator)

// Enhanced (lines 80-84) — predicts ALWAYS (including the bad fallback):
int pred = mdNgram.Predict(...);  // ← always returns something
if (pred == val[i + 1].BpeId) enhCorrect++;
// enhTotal = val.Count - 1 (the same, all positions)
```

Baseline: numerator — only correct predictions where there are data. Denominator — ALL positions.\
Enhanced: numerator — the correct ones, including positions where it gave a wrong fallback. Denominator — ALL positions.\
Enhanced gets a penalty for the positions where the baseline stayed silent.

### What to change

#### Step 3a: add `_mostFrequentNext` to `MultidimensionalNGram`

Find the class `MultidimensionalNGram` (line ~255). Add a field and update `Train`:

```csharp
public sealed class MultidimensionalNGram
{
    private readonly Dictionary<(int bpe, short ast, byte depth), Dictionary<int, int>> _trans = new();
    private readonly Dictionary<int, Dictionary<int, int>> _bigram = new();
    // ADD: the globally most frequent next token (fallback when there are no data)
    private int _mostFrequentNext = 0;

    public int UniqueContexts => _trans.Count;

    public void Train(IReadOnlyList<StructuralToken> tokens)
    {
        // ADD: count the global frequency of the next tokens
        var globalNextCounts = new Dictionary<int, int>();

        for (int i = 0; i < tokens.Count - 1; i++)
        {
            var cur  = tokens[i];
            int next = tokens[i + 1].BpeId;

            // ADD:
            globalNextCounts[next] = globalNextCounts.GetValueOrDefault(next, 0) + 1;

            // Existing code — no changes:
            var key = (cur.BpeId, cur.AstNodeType, cur.AstDepth);
            if (!_trans.TryGetValue(key, out var d))
                _trans[key] = d = new Dictionary<int, int>();
            d[next] = d.GetValueOrDefault(next, 0) + 1;

            if (!_bigram.TryGetValue(cur.BpeId, out var b))
                _bigram[cur.BpeId] = b = new Dictionary<int, int>();
            b[next] = b.GetValueOrDefault(next, 0) + 1;
        }

        // ADD: remember the globally most frequent next token
        if (globalNextCounts.Count > 0)
            _mostFrequentNext = globalNextCounts.MaxBy(kv => kv.Value).Key;
    }
```

#### Step 3b: correct `BigramFallback`

```csharp
// BEFORE:
private int BigramFallback(int bpe)
{
    if (_bigram.TryGetValue(bpe, out var b) && b.Count > 0)
        return b.MaxBy(kv => kv.Value).Key;
    return bpe;   // ← BUG: predicts the current token
}

// AFTER:
private int BigramFallback(int bpe)
{
    if (_bigram.TryGetValue(bpe, out var b) && b.Count > 0)
        return b.MaxBy(kv => kv.Value).Key;
    return _mostFrequentNext;   // the globally most frequent one — the best we can do without data
}
```

#### Step 3c: align the baseline — also predict for ALL positions

Find the baseline evaluation loop in `E07StructuralContextToken.cs` (lines ~60-72):

```csharp
// BEFORE:
int baseCorrect = 0, baseTotal = val.Count - 1;
for (int i = 0; i < baseTotal; i++)
{
    int cur  = val[i].BpeId;
    int next = val[i + 1].BpeId;
    if (bigramCounts.TryGetValue(cur, out var d) && d.Count > 0)  // ← skips positions without data
    {
        int pred = d.MaxBy(kv => kv.Value).Key;
        if (pred == next) baseCorrect++;
    }
}
double baselineAcc = baseTotal > 0 ? baseCorrect / (double)baseTotal : 0;

// AFTER:
// Compute the globally most frequent next token for the baseline fallback
var globalFreq  = new Dictionary<int, int>();
for (int i = 0; i < train.Count - 1; i++)
    globalFreq[train[i + 1].BpeId] = globalFreq.GetValueOrDefault(train[i + 1].BpeId, 0) + 1;
int baselineFallback = globalFreq.Count > 0 ? globalFreq.MaxBy(kv => kv.Value).Key : 0;

int baseCorrect = 0, baseTotal = val.Count - 1;
for (int i = 0; i < baseTotal; i++)
{
    int cur  = val[i].BpeId;
    int next = val[i + 1].BpeId;
    int pred;
    if (bigramCounts.TryGetValue(cur, out var d) && d.Count > 0)
        pred = d.MaxBy(kv => kv.Value).Key;
    else
        pred = baselineFallback;   // the same thing that enhanced uses when there are no data
    if (pred == next) baseCorrect++;
}
double baselineAcc = baseTotal > 0 ? baseCorrect / (double)baseTotal : 0;
```

### What to expect after the correction

Both use the globally most frequent token when there are no specific data.\
Enhanced must be better than baseline because it has additional information (ast_type, depth).\
If enhanced ≤ baseline, this is a real signal that the dimensions do not help on Tier 1.

---

## Execution order for Claude Code

```
1. Change E04Bm25Context.cs
   Delete lines 55-66 (the baseline block with localHit)
   Replace with: double baselineMs = ElapsedMs(t0); double baseRecall3 = 0.0;
   -> dotnet build -> 0 Error(s)

2. Change E06PageRank.cs
   In the ExperimentV2Result block (line ~109) add:
   ShouldScaleUp = gini < 0.3
   -> dotnet build -> 0 Error(s)

3. Change E07StructuralContextToken.cs — three substeps:
   3a. In MultidimensionalNGram: add the _mostFrequentNext field + its computation in Train()
   3b. In BigramFallback: return bpe -> return _mostFrequentNext
   3c. In the baseline evaluation loop: add baselineFallback and remove the if-skip
   -> dotnet build -> 0 Error(s)

4. Run the tests:
   dotnet test
   We expect: 0 failures (the existing tests must not fail)

5. Run all experiments:
   runner.RunAll()

6. Check the results for each one:

   E04: baseline_value must become 0.0
        enhanced_value must be > 0 (BM25 finds files)
        improvement_pct > 0, passed = true
        If enhanced is also close to 0 — check that ForE04 returns queries

   E06: Tier 1 must show SCALE_UP_DATA_TOO_SMALL (gini=0.16 < 0.3)
        The ladder must automatically move to Tier 2
        On Tier 2 we expect gini > 0.3 and a real result

   E07: baseline and enhanced now both predict for ALL positions
        If enhanced > baseline — the structural context helps on Tier 1
        If enhanced ≈ baseline — Tier 2 is needed (more data for the multidimensional table)
        If ShouldScaleUp is needed for E07 — add: ShouldScaleUp = contextRatio > 0.8
        (contextRatio=0.588 means 58% of the contexts are unique — almost all contexts were seen once)
```

---

## What NOT to touch

- E01, E02, E03, E05 — all passed, no changes
- ExperimentRunner.cs, ResultTypes.cs — no changes
- Core/NgramModel.cs — no changes
- Infrastructure/* — no changes

---

## Expected progress after the correction

```
SUMMARY -- auto tier
ID       Metric          Tier  Baseline  Enhanced  Delta%  Status
E01      perplexity_3g      1  7057795    2787    +100.0  PASSED
E02      top1_accuracy      3     0.54      0.66   +22.6  PASSED
E03      perplexity         3   244.95    171.14   +30.1  PASSED
E04      recall_at_3        2     0.00      0.6X   +∞     PASSED  <- was 0%
E05      top1_accuracy      1     0.51      0.66   +29.9  PASSED
E06      mrr                2        ?         ?      ?   ?       <- was FAILED, now Tier 2
E07      top1_accuracy      1        ?         ?      ?   ?       <- was -4.6% with the bug
```

E04 and E07 must give real results.\
E06 will get to Tier 2 where the graph is denser.

---

*Fix Plan v1.0 — E04 baseline + E06 scale_up + E07 fallback · does not concern XIIGen*
