# E02/E03 — Readable results (the third state)
## Fix Plan v1.0 · 4 files · ~15 lines

**Project:** llm-mvp-core — 35.ExperimentsV2\
**This document does not concern XIIGen.**

---

## Problem

Now `TUNE_OR_ABANDON` is the only outcome at delta=0%.
It is impossible to tell: is the approach broken, or are there just too few data.

E02: `confRatio=0%` → 27 calls, no statistics → **more data are needed**\
E03: `optimalN=1` → the bigram is worse than the unigram → **more data are needed**

Both must say: `SCALE_UP` — do not touch it, run it on Scale 1.

---

## Change 1 — `Core/ResultTypes.cs`

Add one property to `ExperimentV2Result` and change `NextAction`:

```csharp
// Add after line 54 (after Passed):
// True when delta=0 not because the approach is bad but because there are too few data.
// Signal: run the next Scale, do not redo the experiment.
public bool ShouldScaleUp { get; init; }

// Change line 57 (NextAction):
// BEFORE:
public string NextAction => Passed ? "PROMOTE_TO_NEXT_TIER" : "TUNE_OR_ABANDON";

// AFTER:
public string NextAction =>
    Passed       ? "PROMOTE_TO_NEXT_TIER" :
    ShouldScaleUp? "SCALE_UP_DATA_TOO_SMALL" :
                   "TUNE_OR_ABANDON";
```

---

## Change 2 — `Experiments/E02FrequencyRanking.cs`

In the block that creates `ExperimentV2Result` (line ~84), add one line:

```csharp
return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
{
    ExperimentId      = "E02-FREQUENCY-RANKING",
    Tier              = tier,
    BaselinePrimary   = baselineTop1,
    EnhancedPrimary   = enhancedTop1,
    PrimaryMetricName = "top1_accuracy",
    LowerIsBetter     = false,
    ScalingSignal     = confRatio,
    ScalingSignalNote = "confidence_ratio (pairs with >=10 obs / total pairs)",
    BaselineTimeMs    = baselineMs,
    EnhancedTimeMs    = enhancedMs,
    Notes             = $"totalCalls={total}, uniqueReceivers={freqTable.Count}, " +
                        $"confRatio={confRatio:P1}",
    // Add this line:
    // confRatio=0 means there is not a single pair with >=10 observations — too few data.
    ShouldScaleUp     = confRatio == 0
});
```

---

## Change 3 — `Experiments/E03NgramModel.cs`

In the block that creates the `ExperimentV2Result` summary (line ~113), add one line:

```csharp
var summary = new ExperimentV2Result
{
    ExperimentId      = "E03-NGRAM-MODEL",
    Tier              = tier,
    BaselinePrimary   = baselinePerp,
    EnhancedPrimary   = enhancedPerp,
    PrimaryMetricName = "perplexity",
    LowerIsBetter     = true,
    ScalingSignal     = optimalN,
    ScalingSignalNote = "optimal_n_this_tier (higher N needs more data)",
    BaselineTimeMs    = totalMs,
    EnhancedTimeMs    = totalMs,
    Notes             = $"optimalN={optimalN}, vocab={uni.VocabSize}, " +
                        $"tokenCount={tokens.Count}",
    // Add this line:
    // optimalN=1 means the bigram is worse than the unigram — there are not enough data even for N=2.
    ShouldScaleUp     = optimalN == 1
};
```

---

## Change 4 — `ExperimentRunner.cs`

Line 42 (status in the console) and line 102 (table):

```csharp
// Line 42 — BEFORE:
string status = r.Passed ? "PASSED" : "NOT PASSED";

// AFTER:
string status = r.Passed        ? "PASSED" :
                r.ShouldScaleUp ? "SCALE_UP" :
                                  "FAILED";
```

```csharp
// Line 102 (in the RunAll table) — BEFORE:
$"{(v.Passed ? "PASSED" : "FAILED")}"

// AFTER:
$"{(v.Passed ? "PASSED" : v.ShouldScaleUp ? "SCALE_UP" : "FAILED")}"
```

Line 64 (stop condition in `RunTierLadder`):

```csharp
// BEFORE:
if (!op.Value!.Passed)
{
    Console.WriteLine($"Лестница остановлена на Tier {tier}: улучшение < 5%.");  // "The ladder stopped at Tier {tier}: improvement < 5%."
    return;
}

// AFTER:
if (!op.Value!.Passed)
{
    string reason = op.Value.ShouldScaleUp
        ? "данных мало — запустите Scale 1 вручную"  // "too few data: run Scale 1 manually"
        : "улучшение < 5%, подход требует доработки";  // "improvement < 5%, the approach needs more work"
    Console.WriteLine($"Лестница остановлена на Tier {tier}: {reason}.");  // "The ladder stopped at Tier {tier}: {reason}."
    return;
}
```

---

## Expected output after the correction

```
========================================================================
SUMMARY -- all experiments at Tier 1
------------------------------------------------------------------------
ID       Metric                   Baseline   Enhanced  Delta%  Status
------------------------------------------------------------------------
E01      perplexity_3gram       7057795.28   2787.49  +100.0  PASSED
E02      top1_accuracy               0.778      0.778    +0.0  SCALE_UP
E03      perplexity               1742.262   1742.262    +0.0  SCALE_UP
E04      NOTE: E04 requires Tier 2+...
E05      top1_accuracy               0.508      0.508    +0.0  FAILED
E06      mrr                         0.268      0.205   -23.6  FAILED
E07      top1_accuracy               0.51X      0.5XX   +X.X%  ...
------------------------------------------------------------------------
Passed: 1/6 at Tier 1
```

Now:
- `PASSED` = works, move up to the next Scale
- `SCALE_UP` = the algorithm is correct, too few data, run Scale 1
- `FAILED` = the approach does not work or there is a bug (E05 before the correction, E06)

---

## Order for Claude Code

```
1. Core/ResultTypes.cs         — add ShouldScaleUp + change NextAction
   -> dotnet build -> 0 Error(s)

2. Experiments/E02FrequencyRanking.cs — add ShouldScaleUp = confRatio == 0
   -> dotnet build -> 0 Error(s)

3. Experiments/E03NgramModel.cs       — add ShouldScaleUp = optimalN == 1
   -> dotnet build -> 0 Error(s)

4. ExperimentRunner.cs                — update the status in the console and the table
   -> dotnet build -> 0 Error(s)
   -> dotnet test  -> 0 failures
   -> runner.RunAll(tier: 1)
      Check: E02 shows SCALE_UP, E03 shows SCALE_UP
```

---

*Fix Plan v1.0 — E02/E03 legibility · does not concern XIIGen*
