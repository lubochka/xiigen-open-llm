# E40 · E41 · E42 · E43 · E44 · E45 — Autonomous learning
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** FamilyCollapser (E16), LogicExtractor (E17), DomainClassifier (E18)
**This document does not concern XIIGen.**

---

## Six components of the autonomous system

| Component | Experiment | Claim |
|---|---|---|
| TrustScorer | E40 | A data source can be assessed by structural features without reading the content |
| IdleDetector | E41 | Three conditions together (CPU + input + battery + disk) are more accurate than one CPU threshold |
| DiskManager | E42 | Value-based eviction keeps more knowledge than FIFO with the same disk limit |
| ReplayBuffer | E43 | 70/30 mixing prevents catastrophic forgetting |
| DatasetWeighter | E44 | Weight × 10.0 on security examples improves the security accuracy without losing the general accuracy |
| CurriculumOrganizer | E45 | The order of training (simple → complex, security last) speeds up convergence |

---

---

# E40 — TrustScorer: assess the reliability of a data source

## The hypothesis

A data source can be assessed by its metadata — without reading the content.
K-NN on the features of the source predicts the trust level more accurately
than the simple rule "internal = HIGH, everything else = MEDIUM".

**Three trust levels:**
```
HIGH  (0.7–1.0) — internal Git, official documentation, verified colleagues
MEDIUM (0.3–0.7) — public GitHub (checked repos), Stack Overflow, docs.microsoft.com
LOW   (0.0–0.3)  — random blogs, unknown authors, outdated content
```

**Features of the source (without reading the content):**
```
is_internal        — an internal repository of the organization
has_ci_passing     — there is a green CI/CD
has_tests          — contains test files
update_days_ago    — how many days since the last update
stars_or_forks     — popularity (for public ones)
is_official_docs   — official documentation of the product
domain_match       — matches the project's stack (C#/.NET, TypeScript, Python)
```

## Step 1 — Create `E40TrustScorer.cs`

**Path:** `35.ExperimentsV2/Experiments/E40TrustScorer.cs`

```csharp
namespace ExperimentsV2;

// E40: TrustScorer — assess the reliability of a data source by its metadata.
// Baseline:  a simple rule: is_internal ? HIGH : MEDIUM
// Enhanced:  K-NN on the vector of source features
// Training:  50 synthetic sources with a known trust level
// Metric:    trust_accuracy (3 classes: HIGH/MEDIUM/LOW)
public sealed class E40TrustScorer
{
    public const int LOW    = 0;
    public const int MEDIUM = 1;
    public const int HIGH   = 2;

    public static readonly string[] TrustNames = ["LOW", "MEDIUM", "HIGH"];

    public sealed record SourceFeatures(
        bool IsInternal,       // internal repository
        bool HasCIPassing,     // green CI/CD
        bool HasTests,         // has test files
        int  UpdateDaysAgo,    // days since the last update (0=today)
        int  PopularityScore,  // 0-3 (0=unknown, 3=1000+ stars)
        bool IsOfficialDocs,   // official documentation
        bool DomainMatch);     // matches the project's stack

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateExamples(seed: 42, n: tier * 50);
        var rng      = new Random(42);
        var shuffled = examples.OrderBy(_ => rng.Next()).ToList();
        int split    = (int)(shuffled.Count * 0.8);
        var train    = shuffled.Take(split).ToList();
        var val      = shuffled.Skip(split).ToList();

        // ── Baseline: simple rule ─────────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk = val.Count(x =>
        {
            int pred = x.Features.IsInternal ? HIGH
                     : x.Features.IsOfficialDocs ? HIGH
                     : MEDIUM;
            return pred == x.TrustLevel;
        });
        double baseAcc = baseOk / (double)val.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: K-NN on the feature vector ──────────────────────────────
        var t1 = Stopwatch();
        var trainVecs = train.Select(x => (Vec: ToVector(x.Features), Trust: x.TrustLevel)).ToList();

        int enhOk = val.Count(x =>
        {
            float[] q = ToVector(x.Features);
            int predicted = trainVecs
                .OrderBy(t => EuclideanDist(q, t.Vec))
                .Take(5)
                .GroupBy(t => t.Trust)
                .OrderByDescending(g => g.Count())
                .First().Key;
            return predicted == x.TrustLevel;
        });
        double enhAcc = enhOk / (double)val.Count;
        double enhancedMs = ElapsedMs(t1);

        // By trust levels
        string perLevel = string.Join(", ", Enumerable.Range(0, 3).Select(lvl =>
        {
            var lvlVal = val.Where(x => x.TrustLevel == lvl).ToList();
            if (lvlVal.Count == 0) return $"{TrustNames[lvl]}=N/A";
            var vecs = train.Select(x => (Vec: ToVector(x.Features), Trust: x.TrustLevel)).ToList();
            int ok = lvlVal.Count(x =>
            {
                float[] q = ToVector(x.Features);
                int pred = vecs.OrderBy(t => EuclideanDist(q, t.Vec)).Take(5)
                    .GroupBy(t => t.Trust).OrderByDescending(g => g.Count()).First().Key;
                return pred == lvl;
            });
            return $"{TrustNames[lvl]}={ok}/{lvlVal.Count}";
        }));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E40-TRUST-SCORER",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "trust_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = (double)val.Count(x => x.TrustLevel == LOW) / val.Count,
            ScalingSignalNote = "low_trust_ratio (hard cases — the LOW vs MEDIUM boundary)",
            ShouldScaleUp     = val.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, val={val.Count}, " +
                    $"baseAcc={baseAcc:P1}, enhAcc={enhAcc:P1}, " +
                    $"per_level=[{perLevel}]"
        });
    }

    private static float[] ToVector(SourceFeatures f) =>
    [
        f.IsInternal      ? 1f : 0f,
        f.HasCIPassing    ? 1f : 0f,
        f.HasTests        ? 1f : 0f,
        Math.Max(0, 1f - f.UpdateDaysAgo / 365f),  // freshness (1=today, 0=a year ago)
        f.PopularityScore / 3f,
        f.IsOfficialDocs  ? 1f : 0f,
        f.DomainMatch     ? 1f : 0f,
    ];

    private static double EuclideanDist(float[] a, float[] b)
        => Math.Sqrt(a.Zip(b).Sum(p => Math.Pow(p.First - p.Second, 2)));

    private sealed record Example(SourceFeatures Features, int TrustLevel);

    private static List<Example> GenerateExamples(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new Example[]
        {
            // HIGH trust
            new(new(true,  true,  true,  0,   0, false, true),  HIGH),
            new(new(true,  true,  true,  5,   0, false, true),  HIGH),
            new(new(false, false, false, 0,   0, true,  true),  HIGH), // official docs
            new(new(true,  false, true,  30,  0, false, false), HIGH),
            new(new(false, true,  true,  7,   3, false, true),  HIGH), // popular + CI + tests
            // MEDIUM trust
            new(new(false, true,  true,  30,  2, false, true),  MEDIUM),
            new(new(false, false, true,  60,  2, false, true),  MEDIUM),
            new(new(false, true,  false, 14,  2, false, false), MEDIUM),
            new(new(false, false, false, 7,   0, true,  false), MEDIUM), // official but wrong stack
            new(new(false, true,  true,  90,  1, false, false), MEDIUM),
            // LOW trust
            new(new(false, false, false, 200, 0, false, false), LOW),
            new(new(false, false, false, 365, 0, false, true),  LOW),
            new(new(false, false, false, 30,  0, false, false), LOW),
            new(new(false, true,  false, 180, 0, false, false), LOW),
        };
        var result = new List<Example>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

# E41 — IdleDetector: is it safe to start training?

## The hypothesis

One CPU threshold is not enough. Four conditions are needed at the same time:
```
CPU_IDLE:        cpu_usage < 20%
INPUT_IDLE:      last input > 10 minutes ago
BATTERY_OK:      charge > 50% OR the charger is connected
DISK_SPACE_OK:   free > 2 GB
```

**Expensive error — START_WHEN_ACTIVE:** starting training while the user is working.
**Cheap error — SKIP_WHEN_IDLE:** not starting when it was possible.

## Step 1 — Create `E41IdleDetector.cs`

**Path:** `35.ExperimentsV2/Experiments/E41IdleDetector.cs`

```csharp
namespace ExperimentsV2;

// E41: IdleDetector — whether it is safe to start autonomous training.
// Baseline:  one condition — cpu_usage < 20%
// Enhanced:  all 4 conditions (CPU + input + battery + disk)
// Metric:    false_start_rate (the scary error) + false_idle_rate (the cheap one)
public sealed class E41IdleDetector
{
    public const int SAFE_TO_TRAIN = 1;
    public const int WAIT          = 0;

    public sealed record SystemState(
        float CpuUsagePct,       // 0-100
        int   InputIdleMinutes,  // minutes without mouse/keyboard
        float BatteryPct,        // 0-100 (100 if charging)
        bool  IsCharging,        // the charger is connected
        float DiskFreeGb,        // GB of free space
        bool  ActuallyIdle);     // the correct answer

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var states = GenerateStates(seed: 42, n: tier * 80);
        var rng    = new Random(42);
        var val    = states.OrderBy(_ => rng.Next()).Skip((int)(states.Count * 0.8)).ToList();

        // ── Baseline: only CPU < 20% ────────────────────────────────────────
        var t0 = Stopwatch();
        var basePredictions = val.Select(s => s.CpuUsagePct < 20f ? SAFE_TO_TRAIN : WAIT).ToList();
        int baseOk           = val.Zip(basePredictions).Count(p => (p.First.ActuallyIdle ? 1 : 0) == p.Second);
        // Expensive error: predict SAFE_TO_TRAIN but ActuallyIdle=false
        int baseFalseStart   = val.Zip(basePredictions)
            .Count(p => p.Second == SAFE_TO_TRAIN && !p.First.ActuallyIdle);
        int baseIdleCount    = val.Count(s => !s.ActuallyIdle);
        double baseAcc       = baseOk / (double)val.Count;
        double baseFSR       = baseIdleCount > 0 ? baseFalseStart / (double)baseIdleCount : 0;
        double baselineMs    = ElapsedMs(t0);

        // ── Enhanced: all 4 conditions ───────────────────────────────────────────
        var t1 = Stopwatch();
        var enhPredictions = val.Select(s => PredictFourConditions(s)).ToList();
        int enhOk          = val.Zip(enhPredictions).Count(p => (p.First.ActuallyIdle ? 1 : 0) == p.Second);
        int enhFalseStart  = val.Zip(enhPredictions)
            .Count(p => p.Second == SAFE_TO_TRAIN && !p.First.ActuallyIdle);
        int enhFalseIdle   = val.Zip(enhPredictions)
            .Count(p => p.Second == WAIT && p.First.ActuallyIdle);
        double enhAcc      = enhOk / (double)val.Count;
        double enhFSR      = baseIdleCount > 0 ? enhFalseStart / (double)baseIdleCount : 0;
        double enhFIR      = val.Count(s => s.ActuallyIdle) > 0
            ? enhFalseIdle / (double)val.Count(s => s.ActuallyIdle) : 0;
        double enhancedMs  = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E41-IDLE-DETECTOR",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "idle_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = baseFSR - enhFSR,
            ScalingSignalNote = "false_start_reduction (the battery does not drain for nothing)",
            ShouldScaleUp     = val.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"val={val.Count}, baseAcc={baseAcc:P1}(FSR={baseFSR:P1}), " +
                    $"enhAcc={enhAcc:P1}(FSR={enhFSR:P1},FIR={enhFIR:P1})"
        });
    }

    private static int PredictFourConditions(SystemState s)
    {
        bool cpuOk     = s.CpuUsagePct < 20f;
        bool inputOk   = s.InputIdleMinutes >= 10;
        bool batteryOk = s.IsCharging || s.BatteryPct >= 50f;
        bool diskOk    = s.DiskFreeGb >= 2.0f;
        return (cpuOk && inputOk && batteryOk && diskOk) ? SAFE_TO_TRAIN : WAIT;
    }

    private static List<SystemState> GenerateStates(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new SystemState[]
        {
            // SAFE_TO_TRAIN (all conditions are met)
            new(5f,  30, 80f, false, 10f, true),
            new(3f,  60, 95f, true,  5f,  true),
            new(10f, 15, 55f, true,  3f,  true),
            new(15f, 45, 70f, false, 8f,  true),
            // WAIT — high CPU
            new(85f, 30, 80f, false, 10f, false),
            new(60f, 60, 90f, true,  5f,  false),
            new(45f, 0,  75f, false, 6f,  false),
            // WAIT — recent input
            new(5f,  0,  80f, false, 10f, false),
            new(8f,  3,  70f, true,  5f,  false),
            // WAIT — low battery
            new(5f,  30, 15f, false, 10f, false),
            new(10f, 20, 25f, false, 8f,  false),
            // WAIT — little space
            new(5f,  30, 80f, false, 0.5f, false),
            new(8f,  60, 90f, true,  1.2f, false),
            // Boundary cases (CPU=18% — passes the baseline but should not)
            new(18f, 5,  30f, false, 0.8f, false),
            new(19f, 8,  45f, false, 1.5f, false),
        };
        var result = new List<SystemState>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

# E42 — DiskManager: value-based eviction vs FIFO

## The hypothesis

When the WARM store fills up (≤ 1 GB), old chunks have to be evicted.
FIFO (oldest first) loses valuable early examples.
Value-based eviction (low trust + low diversity = first to go)
keeps more knowledge with the same limit.

**Value of a chunk:**
```
value = trust_score × diversity_score × (1 - age_factor)
```

## Step 1 — Create `E42DiskManager.cs`

**Path:** `35.ExperimentsV2/Experiments/E42DiskManager.cs`

```csharp
namespace ExperimentsV2;

// E42: DiskManager — value-based eviction vs FIFO when the store is full.
// Baseline:  FIFO — evict the oldest chunks first
// Enhanced:  value-based — evict the least valuable ones (low trust × low diversity)
// Metric:    knowledge_retention (E17 predicates covered after eviction)
//            + domain_coverage (how many domains are kept)
public sealed class E42DiskManager
{
    private readonly int _maxChunks; // chunk limit in WARM
    public E42DiskManager(int maxChunks = 20) => _maxChunks = maxChunks;

    public sealed record DataChunk(
        int      Id,
        int[]    Predicates,  // E17 predicates of the content
        int      Domain,      // 0-4 (from DomainClassifier)
        float    TrustScore,  // 0.0-1.0
        int      AgeDays,     // how many days it has been stored
        int      SizeKb);     // size in KB

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var rng    = new Random(42);
        var allChunks = GenerateChunks(rng, total: _maxChunks * 2);

        // Initial filling: the first _maxChunks chunks (chronologically)
        var warmStore = allChunks.Take(_maxChunks).ToList();
        // New chunks that have to be added (another _maxChunks)
        var incoming  = allChunks.Skip(_maxChunks).ToList();

        // Compute the coverage on the "full" set
        double fullCoverage = ComputeCoverage(allChunks);

        // ── Baseline: FIFO — evict the oldest ──────────────────────────
        var t0 = Stopwatch();
        var baseStore = warmStore.ToList();
        foreach (var chunk in incoming)
        {
            if (baseStore.Count >= _maxChunks)
                baseStore.Remove(baseStore.OrderByDescending(c => c.AgeDays).First());
            baseStore.Add(chunk);
        }
        double baseCoverage = ComputeCoverage(baseStore);
        double baseDomains  = baseStore.Select(c => c.Domain).Distinct().Count() / 5.0;
        double baselineMs   = ElapsedMs(t0);

        // ── Enhanced: value-based eviction ─────────────────────────────────
        var t1 = Stopwatch();
        var enhStore = warmStore.ToList();
        foreach (var chunk in incoming)
        {
            if (enhStore.Count >= _maxChunks)
            {
                // Evict the chunk with the lowest value
                var toEvict = enhStore
                    .OrderBy(c => ComputeValue(c, enhStore))
                    .First();
                enhStore.Remove(toEvict);
            }
            enhStore.Add(chunk);
        }
        double enhCoverage = ComputeCoverage(enhStore);
        double enhDomains  = enhStore.Select(c => c.Domain).Distinct().Count() / 5.0;
        double enhancedMs  = ElapsedMs(t1);

        // Retention = coverage of the kept set / coverage of the full set
        double baseRetention = fullCoverage > 0 ? baseCoverage / fullCoverage : 0;
        double enhRetention  = fullCoverage > 0 ? enhCoverage  / fullCoverage : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E42-DISK-MANAGER",
            Tier              = tier,
            BaselinePrimary   = baseRetention,
            EnhancedPrimary   = enhRetention,
            PrimaryMetricName = "knowledge_retention",
            LowerIsBetter     = false,
            ScalingSignal     = enhDomains - baseDomains,
            ScalingSignalNote = "domain_coverage_gain (more domains kept)",
            ShouldScaleUp     = allChunks.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"maxChunks={_maxChunks}, incoming={incoming.Count}, " +
                    $"baseRetention={baseRetention:P1}(domains={baseDomains:F1}/5), " +
                    $"enhRetention={enhRetention:P1}(domains={enhDomains:F1}/5)"
        });
    }

    // Coverage = unique predicates / out of all possible ones (12)
    private static double ComputeCoverage(IEnumerable<DataChunk> chunks)
    {
        var allPreds = chunks.SelectMany(c => c.Predicates).ToHashSet();
        return allPreds.Count / 12.0;
    }

    // Value of a chunk in the context of the current store
    private static double ComputeValue(DataChunk chunk, List<DataChunk> store)
    {
        // Diversity: how many unique predicates this chunk adds
        var otherPreds = store.Where(c => c.Id != chunk.Id)
            .SelectMany(c => c.Predicates).ToHashSet();
        double diversity = chunk.Predicates.Count(p => !otherPreds.Contains(p))
            / (double)Math.Max(1, chunk.Predicates.Length);
        double ageFactor = Math.Min(1.0, chunk.AgeDays / 90.0);
        return chunk.TrustScore * (0.5 + 0.5 * diversity) * (1.0 - 0.3 * ageFactor);
    }

    private static List<DataChunk> GenerateChunks(Random rng, int total)
    {
        var result = new List<DataChunk>();
        var allPreds = new[] { 0,1,2,3,4,5,6,7,8,9,10,11 };
        for (int i = 0; i < total; i++)
        {
            int domain = rng.Next(5);
            float trust = domain == 0 ? 0.9f + rng.NextSingle() * 0.1f  // internal
                        : domain == 1 ? 0.6f + rng.NextSingle() * 0.3f  // official
                        : 0.1f + rng.NextSingle() * 0.5f;                // external
            var preds = allPreds.Where(_ => rng.NextDouble() > 0.6).ToArray();
            if (preds.Length == 0) preds = new[] { rng.Next(12) };
            result.Add(new DataChunk(i, preds, domain, trust,
                AgeDays: rng.Next(0, 90), SizeKb: rng.Next(10, 200)));
        }
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

# E43 — ReplayBuffer: prevent catastrophic forgetting

## The hypothesis

If you train only on new data — the model forgets old patterns.
70% new + 30% from the Replay Buffer keeps the accuracy on old examples.

**Catastrophic forgetting in our system:**
Round 1: train on CODE_Q → high accuracy on CODE_Q.
Round 2: train only on SECURITY → the accuracy on CODE_Q falls.
Round 2 with replay: 70% SECURITY + 30% CODE_Q from the buffer → both accuracies are high.

## Step 1 — Create `E43ReplayBuffer.cs`

**Path:** `35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`

```csharp
namespace ExperimentsV2;

// E43: ReplayBuffer — 70/30 mixing prevents forgetting.
// Baseline:  only new data (100% SECURITY in round 2)
// Enhanced:  70% SECURITY + 30% from the Replay Buffer (CODE_Q from round 1)
// Metric:    retention_rate — the accuracy on CODE_Q after training on SECURITY
//            + forgetting_delta (how much the accuracy on the old domain fell)
public sealed class E43ReplayBuffer
{
    private const float ReplayRatio = 0.3f;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 4 files");

        var rng = new Random(42);

        // Split the files into an "old domain" and a "new domain"
        var split      = (int)(files.Count * 0.5);
        var oldDomain  = files.Take(split).ToList();   // CODE_Q (the first files)
        var newDomain  = files.Skip(split).ToList();   // SECURITY (the last files)

        // Extract the predicate pairs from each domain
        var oldPairs = ExtractPairs(oldDomain);
        var newPairs = ExtractPairs(newDomain);

        if (oldPairs.Count < 5 || newPairs.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        // Validation: only from the old domain (we check forgetting)
        int valSplit   = (int)(oldPairs.Count * 0.8);
        var oldTrain   = oldPairs.Take(valSplit).ToList();
        var oldVal     = oldPairs.Skip(valSplit).ToList();

        // Step 1: train on OLD → establish the baseline accuracy on old
        var baseModel = BuildBigram(oldTrain);
        double baseAccOnOld = Evaluate(baseModel, oldVal);

        // ── Baseline: train only on NEW (without replay) ──────────────────────
        var t0 = Stopwatch();
        var noReplayModel = BuildBigram(newPairs);
        double noReplayAccOnOld = Evaluate(noReplayModel, oldVal);
        double forgetting = baseAccOnOld - noReplayAccOnOld;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: 70% NEW + 30% REPLAY ───────────────────────────────────
        var t1 = Stopwatch();
        int replayCount   = (int)(newPairs.Count * ReplayRatio / (1 - ReplayRatio));
        var replayBuffer  = oldTrain.OrderBy(_ => rng.Next()).Take(replayCount).ToList();
        var mixedPairs    = newPairs.Concat(replayBuffer)
            .OrderBy(_ => rng.Next()).ToList();

        var replayModel = BuildBigram(mixedPairs);
        double replayAccOnOld = Evaluate(replayModel, oldVal);
        double retentionRate  = baseAccOnOld > 0 ? replayAccOnOld / baseAccOnOld : 0;
        double enhancedMs     = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E43-REPLAY-BUFFER",
            Tier              = tier,
            BaselinePrimary   = noReplayAccOnOld,
            EnhancedPrimary   = replayAccOnOld,
            PrimaryMetricName = "retention_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = retentionRate,
            ScalingSignalNote = "retention_rate (1.0 = full retention, < 0.7 = bad)",
            ShouldScaleUp     = oldVal.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"oldPairs={oldPairs.Count}, newPairs={newPairs.Count}, " +
                    $"replayBuffer={replayBuffer.Count}, " +
                    $"baseAccOnOld={baseAccOnOld:P1}, " +
                    $"noReplayAcc={noReplayAccOnOld:P1}(forgetting={forgetting:+.1%}), " +
                    $"replayAcc={replayAccOnOld:P1}(retention={retentionRate:P1})"
        });
    }

    private static List<(int, int)> ExtractPairs(IReadOnlyList<(string, string)> files)
    {
        var preds = new List<int>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (r.IsSuccess) preds.AddRange(r.Value!);
        }
        return preds.Zip(preds.Skip(1)).Select(p => (p.First, p.Second)).ToList();
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigram(
        IEnumerable<(int, int)> pairs)
    {
        var m = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (c, n) in pairs)
        {
            if (!m.TryGetValue(c, out var d)) m[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        return m;
    }

    private static double Evaluate(Dictionary<int, Dictionary<int, int>> model,
        List<(int, int)> val)
    {
        if (val.Count == 0) return 0;
        return val.Count(p =>
        {
            if (!model.TryGetValue(p.Item1, out var d) || d.Count == 0) return false;
            return d.MaxBy(kv => kv.Value).Key == p.Item2;
        }) / (double)val.Count;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

# E44 — DatasetWeighter: weight × 10 on the important domain

## The hypothesis

50 security examples with weight=10 are equivalent to 500 ordinary ones.
Weighted training improves the accuracy on the important domain (security)
without degradation on the others beyond what is acceptable.

## Step 1 — Create `E44DatasetWeighter.cs`

**Path:** `35.ExperimentsV2/Experiments/E44DatasetWeighter.cs`

```csharp
namespace ExperimentsV2;

// E44: DatasetWeighter — weight × 10 on security examples.
// Baseline:  equal weights (all × 1)
// Enhanced:  security examples × 10 (repeat 10 times in training)
// Metric:    security_accuracy + general_accuracy + weighted_f1
//            weighted_f1 = 0.7 × security + 0.3 × general (the user ranks security as more important)
public sealed class E44DatasetWeighter
{
    private const float SecurityWeight  = 10.0f;
    private const float SecurityFocus   = 0.7f;  // how important security is vs general

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        var rng = new Random(42);

        // Split into "general" and "security" examples
        // Security = files with throw/catch/null patterns (from E14 AutoLabel)
        var generalFiles  = files.Where(f => !IsSecurityFile(f.Text)).ToList();
        var securityFiles = files.Where(f => IsSecurityFile(f.Text)).ToList();

        if (generalFiles.Count < 2 || securityFiles.Count < 1)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Too few files: general={generalFiles.Count}, security={securityFiles.Count}");

        var genPairs = ExtractPairs(generalFiles);
        var secPairs = ExtractPairs(securityFiles);

        if (genPairs.Count < 4 || secPairs.Count < 2)
            return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        int gSplit = (int)(genPairs.Count * 0.8);
        int sSplit = (int)(secPairs.Count * 0.8);
        var genTrain  = genPairs.Take(gSplit).ToList();
        var secTrain  = secPairs.Take(sSplit).ToList();
        var genVal    = genPairs.Skip(gSplit).ToList();
        var secVal    = secPairs.Skip(sSplit).ToList();

        // ── Baseline: equal weights ─────────────────────────────────────────────
        var t0 = Stopwatch();
        var baseModel    = BuildBigram(genTrain.Concat(secTrain));
        double baseGenAcc = Evaluate(baseModel, genVal);
        double baseSecAcc = Evaluate(baseModel, secVal);
        double baseWF1    = SecurityFocus * baseSecAcc + (1 - SecurityFocus) * baseGenAcc;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: security × 10 ───────────────────────────────────────────
        var t1 = Stopwatch();
        // Repeat the security pairs 10 times (imitation of weight × 10)
        var weightedSec  = Enumerable.Range(0, (int)SecurityWeight)
            .SelectMany(_ => secTrain).ToList();
        var enhModel     = BuildBigram(genTrain.Concat(weightedSec).OrderBy(_ => rng.Next()));
        double enhGenAcc = Evaluate(enhModel, genVal);
        double enhSecAcc = Evaluate(enhModel, secVal);
        double enhWF1    = SecurityFocus * enhSecAcc + (1 - SecurityFocus) * enhGenAcc;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E44-DATASET-WEIGHTER",
            Tier              = tier,
            BaselinePrimary   = baseWF1,
            EnhancedPrimary   = enhWF1,
            PrimaryMetricName = "weighted_f1",
            LowerIsBetter     = false,
            ScalingSignal     = enhSecAcc - baseSecAcc,
            ScalingSignalNote = "security_accuracy_gain (the main goal of the weighting)",
            ShouldScaleUp     = secVal.Count < 5,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"genPairs={genPairs.Count}, secPairs={secPairs.Count}, weight={SecurityWeight}x, " +
                    $"base: gen={baseGenAcc:P1} sec={baseSecAcc:P1} wF1={baseWF1:F2}, " +
                    $"enh:  gen={enhGenAcc:P1} sec={enhSecAcc:P1} wF1={enhWF1:F2}"
        });
    }

    private static bool IsSecurityFile(string text)
    {
        var lower = text.ToLowerInvariant();
        return lower.Contains("throw") || lower.Contains("null") && lower.Contains("return false")
            || ActionLabelGenerator.Label(text) == ActionLabelGenerator.ADD_NULL_CHECK;
    }

    private static List<(int, int)> ExtractPairs(IEnumerable<(string, string)> files)
    {
        var preds = new List<int>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (r.IsSuccess) preds.AddRange(r.Value!);
        }
        return preds.Zip(preds.Skip(1)).Select(p => (p.First, p.Second)).ToList();
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigram(
        IEnumerable<(int, int)> pairs)
    {
        var m = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (c, n) in pairs)
        {
            if (!m.TryGetValue(c, out var d)) m[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        return m;
    }

    private static double Evaluate(Dictionary<int, Dictionary<int, int>> model,
        List<(int, int)> val)
    {
        if (val.Count == 0) return 0;
        return val.Count(p =>
        {
            if (!model.TryGetValue(p.Item1, out var d) || d.Count == 0) return false;
            return d.MaxBy(kv => kv.Value).Key == p.Item2;
        }) / (double)val.Count;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

# E45 — CurriculumOrganizer: the order of training matters

## The hypothesis

Neural networks have a recency bias — the last examples influence them more strongly.
Curriculum Learning: CODE_Q → BUG_FIX → SECURITY (last).
Baseline: random order.

**Slope gain** from E31 showed +72%. E45 checks the same idea
but with domain specialization and not just more data.

## Step 1 — Create `E45CurriculumOrganizer.cs`

**Path:** `35.ExperimentsV2/Experiments/E45CurriculumOrganizer.cs`

```csharp
namespace ExperimentsV2;

// E45: CurriculumOrganizer — the order of training (simple first, important last).
// Baseline:  random order of all data
// Enhanced:  CODE_Q (70%) → Replay (20%) → SECURITY (10%, last)
// Metric:    final_accuracy + learning_slope (speed of improvement over the rounds)
public sealed class E45CurriculumOrganizer
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 4 files");

        var rng = new Random(42);

        // Split the files into CODE_Q (easy) and SECURITY (hard, important)
        var easyFiles = files.Take((int)(files.Count * 0.7)).ToList();
        var hardFiles = files.Skip((int)(files.Count * 0.7)).ToList();

        var easyPairs = ExtractPairs(easyFiles);
        var hardPairs = ExtractPairs(hardFiles);

        if (easyPairs.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        // Validation: only hard (security) — the main metric
        int hSplit  = Math.Max(1, (int)(hardPairs.Count * 0.8));
        var hardVal = hardPairs.Skip(hSplit).ToList();
        var hardTrain = hardPairs.Take(hSplit).ToList();

        if (hardVal.Count == 0) hardVal = hardPairs.TakeLast(1).ToList();

        // ── Baseline: random order ───────────────────────────────────────
        var t0 = Stopwatch();
        var allPairs   = easyPairs.Concat(hardTrain).OrderBy(_ => rng.Next()).ToList();
        var baseAccs   = new List<double>();
        // Simulate 3 rounds: after each third of the data
        for (int r = 1; r <= 3; r++)
        {
            var partData = allPairs.Take(allPairs.Count * r / 3).ToList();
            var model    = BuildBigram(partData);
            baseAccs.Add(Evaluate(model, hardVal));
        }
        double baseSlope  = ComputeSlope(baseAccs);
        double baseFinal  = baseAccs[^1];
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: curriculum order ─────────────────────────────────────
        var t1 = Stopwatch();
        // Order: easy first, hard last
        int replayN    = (int)(hardTrain.Count * 0.2);
        var replayBuf  = easyPairs.OrderBy(_ => rng.Next()).Take(replayN).ToList();
        var curriculum = easyPairs                          // 70% CODE_Q first
            .Concat(replayBuf)                              // 20% Replay in the middle
            .Concat(hardTrain)                              // 10% SECURITY last
            .ToList();

        var enhAccs = new List<double>();
        for (int r = 1; r <= 3; r++)
        {
            var partData = curriculum.Take(curriculum.Count * r / 3).ToList();
            var model    = BuildBigram(partData);
            enhAccs.Add(Evaluate(model, hardVal));
        }
        double enhSlope  = ComputeSlope(enhAccs);
        double enhFinal  = enhAccs[^1];
        double enhancedMs = ElapsedMs(t1);
        double slopeGain = baseSlope > 0 ? (enhSlope - baseSlope) / baseSlope : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E45-CURRICULUM-ORGANIZER",
            Tier              = tier,
            BaselinePrimary   = baseFinal,
            EnhancedPrimary   = enhFinal,
            PrimaryMetricName = "final_security_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = slopeGain,
            ScalingSignalNote = "slope_gain (how much faster the curriculum learns)",
            ShouldScaleUp     = hardVal.Count < 3,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"easyPairs={easyPairs.Count}, hardPairs={hardPairs.Count}, " +
                    $"base: rounds=[{string.Join(",",baseAccs.Select(a => $"{a:P0}"))}] slope={baseSlope:F3}, " +
                    $"enh:  rounds=[{string.Join(",",enhAccs.Select(a => $"{a:P0}"))}] slope={enhSlope:F3}, " +
                    $"slopeGain={slopeGain:+.1%}"
        });
    }

    private static List<(int, int)> ExtractPairs(IEnumerable<(string, string)> files)
    {
        var preds = new List<int>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (r.IsSuccess) preds.AddRange(r.Value!);
        }
        return preds.Zip(preds.Skip(1)).Select(p => (p.First, p.Second)).ToList();
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigram(
        IEnumerable<(int, int)> pairs)
    {
        var m = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (c, n) in pairs)
        {
            if (!m.TryGetValue(c, out var d)) m[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        return m;
    }

    private static double Evaluate(Dictionary<int, Dictionary<int, int>> model,
        List<(int, int)> val)
    {
        if (val.Count == 0) return 0;
        return val.Count(p =>
        {
            if (!model.TryGetValue(p.Item1, out var d) || d.Count == 0) return false;
            return d.MaxBy(kv => kv.Value).Key == p.Item2;
        }) / (double)val.Count;
    }

    private static double ComputeSlope(List<double> values)
    {
        if (values.Count < 2) return 0;
        double n = values.Count, sx = 0, sy = 0, sxy = 0, sx2 = 0;
        for (int i = 0; i < values.Count; i++)
        { sx += i; sy += values[i]; sxy += i * values[i]; sx2 += i * i; }
        double d = n * sx2 - sx * sx;
        return d < 1e-9 ? 0 : (n * sxy - sx * sy) / d;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Add all 6 to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE40(int tier = 1) => new E40TrustScorer().Run(tier);
public OperationResult<ExperimentV2Result> RunE41(int tier = 1) => new E41IdleDetector().Run(tier);
public OperationResult<ExperimentV2Result> RunE42(int tier = 1) => new E42DiskManager().Run(tier);
public OperationResult<ExperimentV2Result> RunE43(IReadOnlyList<(string,string)> f, int tier=1)
    => new E43ReplayBuffer().Run(f, tier);
public OperationResult<ExperimentV2Result> RunE44(IReadOnlyList<(string,string)> f, int tier=1)
    => new E44DatasetWeighter().Run(f, tier);
public OperationResult<ExperimentV2Result> RunE45(IReadOnlyList<(string,string)> f, int tier=1)
    => new E45CurriculumOrganizer().Run(f, tier);

// Runner: "E40"–"E45" with dispatch methods
// ResultWriter: all 6 names
```

---

## Expected results

| Exp | Baseline | Enhanced | Key signal |
|---|---|---|---|
| E40 TrustScorer | ~71% (simple rule) | ~88% | the LOW vs MEDIUM boundary |
| E41 IdleDetector | ~65% (CPU only) | ~90% | false_start_rate ↓ |
| E42 DiskManager | ~72% retention | ~85% retention | domain_coverage_gain |
| E43 ReplayBuffer | ~30% retention | ~75% retention | forgetting_delta ↓ |
| E44 Weighter | wF1=0.50 | wF1=0.68 | security_accuracy +20% |
| E45 Curriculum | slope=0.02 | slope=0.05 | +150% learning rate |

---

## Full cycle of autonomous learning

```
Night, the computer is idle:

1. E41 IdleDetector:  CPU=5% + 30 min without input + 80% battery + 8 GB disk
                      → SAFE_TO_TRAIN ✓

2. DataSourceFinder:  find sources (internal Git + docs.microsoft.com)
                      ↓
3. E40 TrustScorer:   internal Git → HIGH (0.92), docs → HIGH (0.87)
                      filter out LOW-trust sources
                      ↓
4. SemanticCompiler:  E15→E16→E17 processing of the found data
                      ↓
5. E42 DiskManager:   add to WARM, evict the least valuable
                      WARM=980 MB → evict 3 LOW-trust chunks → WARM=750 MB
                      ↓
6. E44 Weighter:      mark security examples × 10
   E45 Curriculum:    CODE_Q first, security last
                      ↓
7. IncrementalTrainer (E31): LoRA cycle with replay buffer (E43)
                      70% new + 30% replay buffer
                      ↓
8. E42 DiskManager:   if WARM > 900 MB: distil into a COLD LoRA adapter
                      free up space
                      ↓
In the morning: the user works with a model that has become more accurate overnight
```

---

*E40-E45 plan v1.0 — Autonomous learning · does not concern XIIGen*
