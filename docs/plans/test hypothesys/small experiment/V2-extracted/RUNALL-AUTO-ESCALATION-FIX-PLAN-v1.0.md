# RunAll — Auto-escalation Fix
## Fix Plan v1.0 · 1 file · ExperimentRunner.cs

**Problem:** `RunAll(tier:1)` runs all experiments on a fixed Tier 1.
E02, E03 get `SCALE_UP`. E04 fails at once with "requires Tier 2+".
The user sees a bunch of NOT PASSED and has to restart each one manually.

**Solution:** `RunAll` calls `RunTierLadder` for each experiment.
The ladder itself gets to the first significant result.
It requires the SCALE_UP plan (ShouldScaleUp in ResultTypes) — apply that plan first.

---

## Change 1 — `RunTierLadder`: continue on SCALE_UP and "Tier 2+"

```csharp
// BEFORE:
public void RunTierLadder(string id)
{
    for (int tier = 1; tier <= 3; tier++)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {id} -- Tier {tier} ===================================");
        var op = Run(id, tier);

        if (!op.IsSuccess)
        {
            Console.WriteLine($"The ladder stopped: {op.ErrorMessage}");
            return;
        }
        if (!op.Value!.Passed)
        {
            Console.WriteLine($"Лестница остановлена на Tier {tier}: улучшение < 5%.");  // "The ladder stopped at Tier {tier}: improvement < 5%."
            return;
        }
        if (tier == 3)
            Console.WriteLine($"ALL PASSED: {id} passed all three tiers!");
    }
}

// AFTER:
public OperationResult<ExperimentV2Result> RunTierLadder(string id, int startTier = 1)
{
    OperationResult<ExperimentV2Result> last =
        OperationResult<ExperimentV2Result>.Fail("was not run");

    for (int tier = startTier; tier <= 3; tier++)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {id} -- Tier {tier} ===================================");
        var op = Run(id, tier);

        // The error "Tier 2+ is needed" is not a code failure, just skip the tier.
        if (!op.IsSuccess)
        {
            if (op.ErrorMessage.Contains("Tier 2+") || op.ErrorMessage.Contains("Tier 2"))
            {
                Console.WriteLine($"  -> skipping Tier {tier}: {op.ErrorMessage}");
                last = op;
                continue;
            }
            Console.WriteLine($"The ladder stopped: {op.ErrorMessage}");
            return op;
        }

        last = op;
        var r = op.Value!;

        // SCALE_UP = too little data, go one level up.
        if (r.ShouldScaleUp)
        {
            Console.WriteLine($"  -> SCALE_UP: too little data on Tier {tier}, moving to Tier {tier + 1}");
            continue;
        }

        // PASSED = success.
        if (r.Passed)
        {
            if (tier == 3) Console.WriteLine($"ALL PASSED: {id} passed all three tiers!");
            return op;
        }

        // FAILED = the approach does not work, stop.
        Console.WriteLine($"  -> FAILED on Tier {tier}: improvement {r.ImprovementPct:+0.0;-0.0}%. Stopping.");
        return op;
    }

    return last;
}
```

Changes compared with the original:
- Returns `OperationResult<ExperimentV2Result>` (needed for RunAll)
- The parameter `startTier` is added (E04 can be called with `startTier:2`)
- `!op.IsSuccess` with "Tier 2+" → `continue` instead of `return`
- `ShouldScaleUp` → `continue` instead of `return`
- `!Passed && !ShouldScaleUp` → `return` (a real failure)

---

## Change 2 — `RunAll`: call `RunTierLadder`, remove the fixed tier

```csharp
// BEFORE:
public void RunAll(int tier)
{
    string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06"];
    var results  = new List<(string Id, OperationResult<ExperimentV2Result> R)>();

    foreach (var id in ids)
    {
        Console.WriteLine();
        results.Add((id, Run(id, tier)));
    }

    // ... summary table with a fixed tier in the header ...
    Console.WriteLine($"SUMMARY -- all experiments at Tier {tier}");
    // ... without a Tier column in the table ...
    Console.WriteLine($"Passed: {passed}/{ids.Length} at Tier {tier}");
}

// AFTER:
public void RunAll()
{
    string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06", "E07"];
    var results  = new List<(string Id, OperationResult<ExperimentV2Result> R)>();

    foreach (var id in ids)
    {
        Console.WriteLine();
        // Each experiment finds its own minimal working tier.
        // E04 starts with Tier 2 because Tier 1 is known in advance not to apply.
        int startTier = id == "E04" ? 2 : 1;
        results.Add((id, RunTierLadder(id, startTier)));
    }

    Console.WriteLine();
    Console.WriteLine(new string('=', 78));
    Console.WriteLine("SUMMARY -- auto tier (each experiment found its minimum viable tier)");
    Console.WriteLine(new string('-', 78));
    // A Tier column is added
    Console.WriteLine($"{"ID",-8} {"Metric",-22} {"Tier",4} {"Baseline",10} {"Enhanced",10} {"Delta%",7}  Status");
    Console.WriteLine(new string('-', 78));

    foreach (var (id, op) in results)
    {
        if (!op.IsSuccess)
        {
            Console.WriteLine($"{id,-8} {"--",-22} {"--",4} {"--",10} {"--",10} {"--",7}  ERROR: {op.ErrorMessage}");
            continue;
        }
        var v = op.Value!;
        string status = v.Passed ? "PASSED" : v.ShouldScaleUp ? "SCALE_UP" : "FAILED";
        Console.WriteLine($"{id,-8} {v.PrimaryMetricName,-22} {v.Tier,4} {v.BaselinePrimary,10:F3} " +
                          $"{v.EnhancedPrimary,10:F3} {v.ImprovementPct,7:+0.0;-0.0}  {status}");
    }

    Console.WriteLine(new string('-', 78));
    int passed  = results.Count(r => r.R.IsSuccess && r.R.Value!.Passed);
    int scaleUp = results.Count(r => r.R.IsSuccess && r.R.Value!.ShouldScaleUp);
    int failed  = results.Count(r => r.R.IsSuccess && !r.R.Value!.Passed && !r.R.Value!.ShouldScaleUp);
    Console.WriteLine($"PASSED: {passed}  SCALE_UP: {scaleUp}  FAILED: {failed}  of {ids.Length}");
    Console.WriteLine($"Results: {_outputRoot}");
    Console.WriteLine($"Summary: {Path.Combine(_outputRoot, "progress", "progress.md")}");
    Console.WriteLine(new string('=', 78));
}
```

Changes compared with the original:
- The parameter `int tier` is removed — it is no longer needed (each tier finds itself on its own)
- `Run(id, tier)` → `RunTierLadder(id, startTier)`
- E04 starts with `startTier:2`
- E07 is added to the array
- The table got a `Tier` column — one can see on which tier each experiment passed
- Final line: `PASSED: N  SCALE_UP: N  FAILED: N`

---

## Expected output after both corrections

```
=== E02 -- Tier 1 ===================================
[E02] Tier 1 loading... 3 files...
[E02] Running... OK top1_accuracy (up) ... delta=+0.0% | SCALE_UP
  -> SCALE_UP: too little data on Tier 1, moving to Tier 2

=== E02 -- Tier 2 ===================================
[E02] Tier 2 loading... 47 files...
[E02] Running... OK top1_accuracy (up) ... delta=+34.2% | PASSED
  -> .../E02-FREQUENCY-RANKING/results/run-2026-05-01-002.json

...

==============================================================================
SUMMARY -- auto tier (each experiment found its minimum viable tier)
------------------------------------------------------------------------------
ID       Metric                 Tier   Baseline   Enhanced  Delta%  Status
------------------------------------------------------------------------------
E01      perplexity_3gram          1 7057795.285   2787.487  +100.0  PASSED
E02      top1_accuracy             2      0.423      0.567   +34.2  PASSED
E03      perplexity                2   1742.262    412.115   +76.4  PASSED
E04      top1_accuracy             2      0.345      0.412   +19.4  PASSED
E05      top1_accuracy             1      0.508      0.508    +0.0  FAILED
E06      mrr                       1      0.268      0.205   -23.6  FAILED
E07      top1_accuracy             1      0.51X      0.5XX   +X.X%  ...
------------------------------------------------------------------------------
PASSED: 4  SCALE_UP: 0  FAILED: 2  of 7
```

The numbers for E02-E04 on Tier 2 are approximate; the real ones will come after the run.

---

## Order for Claude Code

```
Beforehand: apply the SCALE_UP plan (ShouldScaleUp in ResultTypes) — mandatory.

1. ExperimentRunner.cs — change RunTierLadder (signature + continue logic)
   -> dotnet build -> 0 Error(s)

2. ExperimentRunner.cs — change RunAll (remove tier, call RunTierLadder)
   -> dotnet build -> 0 Error(s)
   -> dotnet test  -> 0 failures

3. runner.RunAll()
   Check:
   - E02 went through Tier 1 (SCALE_UP) → Tier 2
   - E03 went through Tier 1 (SCALE_UP) → Tier 2
   - E04 skipped Tier 1 → started with Tier 2
   - The table contains the Tier column
   - E07 is in the table
   - Final line: PASSED / SCALE_UP / FAILED separately
```

---

## What NOT to touch

All files except `ExperimentRunner.cs`.
ResultTypes, experiments E01-E07, NgramModel — without changes.

---

*Fix Plan v1.0 — RunAll auto-escalation · does not concern XIIGen*
