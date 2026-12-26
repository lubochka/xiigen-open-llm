# E40v2 · E42v2 · E32-check · E33-check — DATA fixes
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** LogicExtractor (E17), DomainClassifier (E18), EpisodeCorpusLoader
**Reason for the revision:** seed=42 created an anomalous split — all LOW-trust / all-perfect-retention examples landed in the val-set. The same risk exists in E32/E33.
**This document does not concern XIIGen.**

---

## Four tasks

| Task | What we do | Metric |
|---|---|---|
| E40v2 TrustScorer | stratified split by classes LOW/MEDIUM/HIGH | trust_accuracy |
| E42v2 DiskManager | stratified split by retention_tier | knowledge_retention |
| E32-check | check the class distribution in the val-set, rerun if needed | count_accuracy |
| E33-check | check the distribution of the StopSignal classes in the val-set | binary_accuracy |

---

---

# E40v2 — TrustScorer: stratified split

## Problem

`GenerateExamples(seed: 42)` put all LOW-trust examples into validation.
The model was trained only on HIGH/MEDIUM → accuracy on LOW = 0% → overall accuracy 0%.

## Correction: StratifiedSplit

```csharp
// E40v2: TrustScorer with a correct stratified split.
// Baseline:  the same rule is_internal ? HIGH : MEDIUM
// Enhanced:  K-NN on the source features
// Change:    StratifiedSplit instead of RandomSplit(seed:42)
public sealed class E40v2TrustScorer
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateExamples(tier);

        // ── Correction: stratified split ────────────────────────────────
        // Each class (LOW=0, MEDIUM=1, HIGH=2) is split 70/30 independently.
        // Guarantees that all three classes are represented in train and val.
        var (train, val) = StratifiedSplit(examples, trainFraction: 0.7);

        // Check: each class must be in val at least 1 time
        var valClasses = val.Select(e => e.Label).Distinct().OrderBy(x => x).ToList();
        if (valClasses.Count < 3)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Val-set содержит только классы: {string.Join(",", valClasses)}. " +  // "The val-set contains only the classes: ..."
                "Увеличьте размер датасета или проверьте GenerateExamples.");  // "Increase the size of the dataset or check GenerateExamples."

        // ── Baseline ────────────────────────────────────────────────────
        int baseCorrect = val.Count(e =>
            BaselinePredict(e.Features) == e.Label);
        double baselineAcc = baseCorrect / (double)val.Count;

        // ── Enhanced: K-NN ──────────────────────────────────────────────
        var knn = new StructuralKnnPredictor(k: 5);
        knn.Train(train.Select(e => (ToVector(e.Features), e.Label)).ToList());

        int enhCorrect = val.Count(e =>
            knn.Predict(ToVector(e.Features)) == e.Label);
        double enhancedAcc = enhCorrect / (double)val.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId:  "E40v2",
            Tier:          tier,
            BaselineValue: baselineAcc,
            EnhancedValue: enhancedAcc,
            MetricName:    "trust_accuracy",
            Notes: $"val_size={val.Count}, " +
                   $"val_classes={string.Join(",", valClasses.Select(c => TrustNames[c]))}"));
    }

    // Stratified split: split each class independently.
    private static (List<TrustExample> Train, List<TrustExample> Val) StratifiedSplit(
        IReadOnlyList<TrustExample> examples, double trainFraction)
    {
        var train = new List<TrustExample>();
        var val   = new List<TrustExample>();

        // Group by class, split each group separately
        foreach (var group in examples.GroupBy(e => e.Label))
        {
            var items = group.ToList();
            // Shuffle deterministically but without class bias
            items = items.OrderBy(e => HashCode.Combine(e.Label, e.Features.IsInternal,
                                                         e.Features.UpdateDaysAgo)).ToList();
            int trainCount = (int)(items.Count * trainFraction);
            train.AddRange(items.Take(trainCount));
            val.AddRange(items.Skip(trainCount));
        }

        return (train, val);
    }

    private static int BaselinePredict(SourceFeatures f) =>
        f.IsInternal ? HIGH : f.IsOfficialDocs ? HIGH : MEDIUM;

    private static double[] ToVector(SourceFeatures f) => new[]
    {
        f.IsInternal ? 1.0 : 0.0,
        f.HasCIPassing ? 1.0 : 0.0,
        f.HasTests ? 1.0 : 0.0,
        Math.Max(0, 1.0 - f.UpdateDaysAgo / 365.0),
        f.PopularityScore / 3.0,
        f.IsOfficialDocs ? 1.0 : 0.0,
        f.DomainMatch ? 1.0 : 0.0,
    };
}
```

**Gate B:** `trust_accuracy enhanced > baseline`, all three classes in the val-set.

---

# E42v2 — DiskManager: stratified split by retention_tier

## Problem

All perfect-retention examples landed in val → ceiling effect.
Enhanced could not show an improvement — the baseline was already 100% on this subset.

## The correction

```csharp
// E42v2: DiskManager with a correct stratified split.
// Three retention_tier values: CRITICAL (always keep), NORMAL, STALE (candidates for deletion).
// StratifiedSplit guarantees all three tiers in train and val.
public sealed class E42v2DiskManager
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateChunks(tier);

        // ── Stratified split by retention_tier ──────────────────────────
        var (train, val) = StratifiedSplitByTier(examples, trainFraction: 0.7);

        var valTiers = val.Select(e => e.RetentionTier).Distinct().OrderBy(x => x).ToList();
        if (valTiers.Count < 3)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Val-set содержит только tier: {string.Join(",", valTiers)}.");  // "The val-set contains only the tiers: ..."

        // ── Baseline: FIFO (delete the oldest) ──────────────────────────
        int baseRetained = SimulateEviction(val, strategy: EvictionStrategy.Fifo);
        double baselineRetention = baseRetained / (double)val.Count;

        // ── Enhanced: Value-based (delete by weight × age) ──────────────
        int enhRetained = SimulateEviction(val, strategy: EvictionStrategy.ValueBased);
        double enhancedRetention = enhRetained / (double)val.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId:  "E42v2",
            Tier:          tier,
            BaselineValue: baselineRetention,
            EnhancedValue: enhancedRetention,
            MetricName:    "knowledge_retention",
            Notes: $"val_tiers={string.Join(",", valTiers)}, " +
                   $"critical_count={val.Count(e => e.RetentionTier == CRITICAL)}"));
    }
}
```

**Gate B:** CRITICAL chunks are never evicted under the ValueBased strategy.

**Note:** `RetentionTier` is a new field added to `GenerateChunks` only for this experiment.
It does not change the structure of `DataChunk` in production code — only in the synthetic test data.

---

# E32-check — check E32 EpisodeDecomposer

## What we check

E32 uses `GenerateExamples` with a fixed order.
Check that all episode types are represented in the val-set: RESEARCH / BUILD / FIX / MIGRATE / DESIGN.

```csharp
// E32Check: run a diagnostic of the val-set distribution.
// Add it to ExperimentDispatcher as a diagnostic step before E32.
public static void CheckE32Distribution(IReadOnlyList<EpisodeExample> examples)
{
    // Split the way E32 does (the first 70% train, the rest val)
    int trainCount = (int)(examples.Count * 0.7);
    var val = examples.Skip(trainCount).ToList();

    var typeGroups = val.GroupBy(e => e.EpisodeType)
                        .ToDictionary(g => g.Key, g => g.Count());

    Console.WriteLine($"E32 val-set distribution (total={val.Count}):");
    foreach (var kv in typeGroups.OrderBy(kv => kv.Key))
        Console.WriteLine($"  {kv.Key}: {kv.Value}");

    // If some type is missing from val → apply StratifiedSplit
    var missingTypes = new[] { "RESEARCH","BUILD","FIX","MIGRATE","DESIGN" }
        .Where(t => !typeGroups.ContainsKey(t)).ToList();

    if (missingTypes.Any())
        Console.WriteLine($"  ⚠ MISSING in val: {string.Join(",", missingTypes)}");
    else
        Console.WriteLine("  ✓ All types present in val-set");
}
```

If missing types are found → apply the same `StratifiedSplit` as in E40v2, rerun E32.

---

# E33-check — check E33 StopSignalDetector

## What we check

E33 is a binary classifier (STOP / CONTINUE).
Check that the val-set contains both classes in a reasonable proportion (not 90/10).

```csharp
public static void CheckE33Distribution(IReadOnlyList<StopExample> examples)
{
    int trainCount = (int)(examples.Count * 0.7);
    var val = examples.Skip(trainCount).ToList();

    int stopCount     = val.Count(e => e.ShouldStop);
    int continueCount = val.Count(e => !e.ShouldStop);
    double ratio      = stopCount / (double)val.Count;

    Console.WriteLine($"E33 val-set: STOP={stopCount}, CONTINUE={continueCount}, ratio={ratio:P1}");

    if (ratio < 0.15 || ratio > 0.85)
        Console.WriteLine("  ⚠ Сильный дисбаланс классов — применить StratifiedSplit");  // "Strong class imbalance: apply StratifiedSplit"
    else
        Console.WriteLine("  ✓ Распределение приемлемо");  // "The distribution is acceptable"
}
```

**Action:** if ratio < 0.15 or > 0.85 → apply StratifiedSplit, rerun E33.

---

## Add the check functions and the v2 experiments to the Dispatcher

```csharp
// In ExperimentDispatcher.RunAll():

// 1. Diagnostics of E32/E33 before they are launched
CheckE32Distribution(EpisodeCorpusLoader.LoadAll());
CheckE33Distribution(StopSignalDataset.LoadAll());

// 2. Run the v2 versions instead of v1 for E40/E42
new E40v2TrustScorer().Run(tier),
new E42v2DiskManager().Run(tier),
```

---

## Expected results

| Experiment | Was | We expect |
|---|---|---|
| E40v2 | 0.0% (floor) | enhanced > baseline, all 3 classes in val |
| E42v2 | 0.0% (ceiling) | CRITICAL retention > FIFO retention |
| E32-check | PASSED 11.1% | confirm or rerun with stratified |
| E33-check | PASSED 25.0% | confirm or rerun with stratified |

**Time:** 1-2 days.
