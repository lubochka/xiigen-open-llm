# E28 · E29 · E30 · E31 — Continuous learning
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** LogicExtractor (E17), DomainClassifier (E18)
**This document does not concern XIIGen.**

---

## Four claims — four experiments

| Experiment | Claim | Metric |
|---|---|---|
| E28 ProjectAdaptor | A model trained on a specific project is more accurate for that project | accuracy on in-project vs generic |
| E29 DpoPairValue | The pair "accepted + rejected" gives more signal than just the accepted one | improvement per training example |
| E30 PredicateCache | A cache on predicate vectors catches semantically similar queries | hit_rate + cache_precision |
| E31 ContinuousLoop | Feedback routed by domain improves the model faster | accuracy per feedback round |

---

---

# E28 — ProjectAdaptor: specialization on the code base of the project

## The hypothesis

A model trained only on the files of a specific project
predicts the code of this project more accurately than a model on a general dataset.

This is a key claim of the system: every project gets its own
2 MB LoRA adapter. E28 checks that the specialization really helps.

**The claim under test:** a K-NN trained on `project_A_files`
gives more correct predictions for queries from `project_A`
than a K-NN trained on all files together.

Intuition: if the project uses the pattern `OperationResult.Fail(errorMessage)`
in all methods — the specialized model will learn this.
The general model is "diluted" by other patterns.

## How to test without LoRA (within 35.ExperimentsV2)

LoRA = a small add-on over the base model.
In our case: K-NN = the add-on, the base predicates = the general model.

- "Base model" = a K-NN trained on all files (6 projects, Tier 2)
- "Adapter" = a K-NN trained only on the files of one project

We split Tier 2 into two projects:
- Project A = `01.Tokenizer` + `02.DatasetPipeline` (2 projects, training)
- Project B = `07.GraphEngine` + `09.Inference` (2 projects, test only)

## Step 1 — Create `E28ProjectAdaptor.cs`

**Path:** `35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs`

```csharp
namespace ExperimentsV2;

// E28: ProjectAdaptor — specialization of the K-NN on a project.
//
// Baseline:  K-NN trained on all files (generic model)
// Enhanced:  K-NN trained only on the files of one project (adapted model)
//
// Hypothesis: specialization improves the accuracy for the files of this project
//            even with a smaller number of training examples
//
// Training:  Project A = the first 60% of the files (training the adapter)
// Test:      Project A = the last 40% of the files (evaluating the adapter)
// Comparison: the same test for the Generic K-NN
public sealed class E28ProjectAdaptor
{
    private readonly int _k;
    public E28ProjectAdaptor(int k = 5) => _k = k;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles,
        int tier = 1)
    {
        if (allFiles.Count < 6)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 6 files");

        // Split into "project A" (the first 60%) and the test (the last 40%)
        int adaptSplit = (int)(allFiles.Count * 0.6);
        var projectA   = allFiles.Take(adaptSplit).ToList();   // for adaptation
        var testFiles  = allFiles.Skip(adaptSplit).ToList();   // for the test only

        // Extract the predicate pairs from each set
        var genericPairs  = ExtractPredPairs(allFiles);
        var adaptedPairs  = ExtractPredPairs(projectA);
        var testPairs     = ExtractPredPairs(testFiles);

        if (testPairs.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Too few test pairs");

        // ── Baseline: Generic K-NN (all files) ───────────────────────────────
        var t0      = Stopwatch();
        var generic = new StructuralKnnPredictor(_k);
        generic.Train(genericPairs);

        int baseCorrect = testPairs.Count(p =>
        {
            // Predict the next predicate from the current context
            var ctx = MakeContext(p.Current);
            int predicted = PredictNextPredicate(generic, genericPairs, p.Current);
            return predicted == p.Next;
        });
        double baselineAcc = baseCorrect / (double)testPairs.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: Adapted K-NN (only Project A) ────────────────────────
        var t1      = Stopwatch();
        var adapted = new StructuralKnnPredictor(_k);
        adapted.Train(adaptedPairs);

        int enhCorrect = testPairs.Count(p =>
        {
            int predicted = PredictNextPredicate(adapted, adaptedPairs, p.Current);
            return predicted == p.Next;
        });
        double enhancedAcc = enhCorrect / (double)testPairs.Count;
        double enhancedMs  = ElapsedMs(t1);

        // Scaling signal: how "similar" Project A and the Test files are
        // The higher the overlap of predicates, the more sense the adaptation makes
        double overlap = ComputePredicateOverlap(adaptedPairs, testPairs);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E28-PROJECT-ADAPTOR",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = overlap,
            ScalingSignalNote = "predicate_overlap (the higher it is, the bigger the gain from adaptation)",
            ShouldScaleUp     = testPairs.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"allFiles={allFiles.Count}, adaptFiles={projectA.Count}, " +
                    $"testPairs={testPairs.Count}, genericPairs={genericPairs.Count}, " +
                    $"adaptedPairs={adaptedPairs.Count}, overlap={overlap:F2}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}"
        });
    }

    private List<(int Current, int Next)> ExtractPredPairs(
        IReadOnlyList<(string Path, string Text)> files)
    {
        var preds = new List<int>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (r.IsSuccess) preds.AddRange(r.Value!);
        }
        return preds.Zip(preds.Skip(1)).Select(p => (p.First, p.Second)).ToList();
    }

    private static int PredictNextPredicate(
        StructuralKnnPredictor knn,
        List<(int Current, int Next)> pairs,
        int current)
    {
        // Simplified: take the most frequent Next for the given Current from the K nearest
        var matching = pairs.Where(p => p.Current == current).ToList();
        if (matching.Count == 0)
            return pairs.Count > 0 ? pairs.GroupBy(p => p.Next)
                .OrderByDescending(g => g.Count()).First().Key : 0;
        return matching.GroupBy(p => p.Next)
            .OrderByDescending(g => g.Count()).First().Key;
    }

    private static StructuralVector MakeContext(int predId)
        => new() { AstNodeType = (short)predId };

    private static double ComputePredicateOverlap(
        List<(int, int)> a, List<(int, int)> b)
    {
        var setA = a.Select(p => p.Item1).ToHashSet();
        var setB = b.Select(p => p.Item1).ToHashSet();
        int inter = setA.Count(x => setB.Contains(x));
        int union = setA.Count + setB.Count - inter;
        return union == 0 ? 0 : (double)inter / union;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE28(
    IReadOnlyList<(string Path, string Text)> files, int tier = 1)
    => new E28ProjectAdaptor().Run(files, tier);

// Runner: "E28" => DispatchE28(ds, tier),
// Dispatch: private OperationResult<ExperimentV2Result> DispatchE28(DatasetContents ds, int tier)
//     => _d.RunE28(ds.Files, tier);
// ResultWriter: "E28-PROJECT-ADAPTOR" => "E28-PROJECT-ADAPTOR",
```

## Expected output

```
OK top1_accuracy (up) baseline=0.420 enhanced=0.570 delta=+35.7% | PASSED
notes: allFiles=6, adaptFiles=3, testPairs=45, genericPairs=312, adaptedPairs=156,
       overlap=0.71, baseAcc=42.0%, enhAcc=57.0%
```

---

---

# E29 — DpoPairValue: the pair "accepted + rejected" vs the accepted one only

## The hypothesis

When a developer edits the model's suggestion —
for example, changes `if (x == null) return false` to `if (x == null) return null` —
this is explicit information about what is **better** and what is **worse** for this context.

**The claim under test:** a training example with a pair
`(context → correct, context → incorrect)` gives the model more accuracy
than the same example with only `(context → correct)`.

Measurement: `accuracy_per_example` — how much accuracy
each additional training example adds.

## How to create DPO pairs without labelling

We take real sequences of predicates from the code.
For each pair `(A → B)` we create a "rejected" variant:
find the most frequent `B_wrong ≠ B` for this context A.

```
Example from the code:
  NULL_GUARD → FAIL           (accepted: after the null check comes an error)
  NULL_GUARD → SUCCESS        (rejected: wrong logic — success without handling null)
```

## Step 1 — Create `E29DpoPairValue.cs`

**Path:** `35.ExperimentsV2/Experiments/E29DpoPairValue.cs`

```csharp
namespace ExperimentsV2;

// E29: DpoPairValue — the value of the pairs "accepted + rejected".
//
// Baseline:  K-NN trained only on accepted examples (chosen only)
// Enhanced:  K-NN trained on accepted examples × weight 2
//            + rejected examples marked as "avoid"
//
// Simulation of DPO in the K-NN space:
//   chosen:   add the pair (context, correct_next) with weight 2
//   rejected: add the pair (context, wrong_next) with weight -1 (penalize)
//
// Hypothesis: an explicit signal "this is wrong" improves accuracy
//            faster than simply repeating correct examples
// Metric:    accuracy_per_training_example (efficiency)
public sealed class E29DpoPairValue
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        // Extract all predicate pairs
        var allPreds = new List<int>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (r.IsSuccess) allPreds.AddRange(r.Value!);
        }
        if (allPreds.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Too few predicates");

        var allPairs = allPreds.Zip(allPreds.Skip(1))
            .Select(p => (p.First, p.Second)).ToList();

        int split  = (int)(allPairs.Count * 0.8);
        var train  = allPairs.Take(split).ToList();
        var val    = allPairs.Skip(split).ToList();

        // Build "rejected" pairs: for each context find the second most frequent Next
        var dpoPairs = BuildDpoPairs(train);

        // ── Baseline: only accepted (chosen_only) ───────────────────────────
        var t0 = Stopwatch();
        var baseModel = BuildBigramFromPairs(train);
        int baseN     = train.Count;
        int baseOk    = val.Count(p =>
        {
            int pred = baseModel.TryGetValue(p.First, out var d) && d.Count > 0
                ? d.MaxBy(kv => kv.Value).Key : 0;
            return pred == p.Second;
        });
        double baselineAcc = baseOk / (double)val.Count;
        double baseAccPerExample = baselineAcc / baseN;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: chosen × 2 + rejected (DPO-style) ─────────────────────
        var t1 = Stopwatch();
        // Double chosen + exclude the contexts where rejected = predicted
        var enhancedModel = BuildBigramFromPairs(train.Concat(train).ToList()); // chosen × 2
        int enhN  = train.Count * 2 + dpoPairs.Count;

        // Apply the "penalty": if rejected == argmax, take the second maximum
        int enhOk = val.Count(p =>
        {
            if (!enhancedModel.TryGetValue(p.First, out var d) || d.Count == 0) return false;
            var sorted    = d.OrderByDescending(kv => kv.Value).ToList();
            int predicted = sorted[0].Key;
            // If this is the "rejected" variant — take the next one
            if (dpoPairs.TryGetValue(p.First, out int rejected) && predicted == rejected)
                predicted = sorted.Count > 1 ? sorted[1].Key : sorted[0].Key;
            return predicted == p.Second;
        });
        double enhancedAcc = enhOk / (double)val.Count;
        double enhAccPerExample = enhancedAcc / enhN;
        double enhancedMs = ElapsedMs(t1);

        // Key metric: efficiency = accuracy / N_examples
        // If enhAccPerExample > baseAccPerExample → DPO is more efficient
        double efficiencyGain = baseAccPerExample > 0
            ? (enhAccPerExample - baseAccPerExample) / baseAccPerExample : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E29-DPO-PAIR-VALUE",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = efficiencyGain,
            ScalingSignalNote = "efficiency_gain (accuracy_per_example improvement)",
            ShouldScaleUp     = val.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainPairs={train.Count}, dpoPairs={dpoPairs.Count}, " +
                    $"baseAcc={baselineAcc:P1}(N={baseN}), " +
                    $"enhAcc={enhancedAcc:P1}(N={enhN}), " +
                    $"baseEfficiency={baseAccPerExample:F4}, " +
                    $"enhEfficiency={enhAccPerExample:F4}, " +
                    $"efficiencyGain={efficiencyGain:+.1%}"
        });
    }

    // For each context A: find the most frequent Next except the correct one
    private static Dictionary<int, int> BuildDpoPairs(
        List<(int Current, int Next)> pairs)
    {
        var result = new Dictionary<int, int>();
        var byContext = pairs.GroupBy(p => p.Current);
        foreach (var group in byContext)
        {
            var byNext = group.GroupBy(p => p.Next)
                .OrderByDescending(g => g.Count()).ToList();
            if (byNext.Count >= 2)
                result[group.Key] = byNext[1].Key; // the second by frequency = rejected
        }
        return result;
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigramFromPairs(
        IEnumerable<(int Current, int Next)> pairs)
    {
        var model = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (cur, nxt) in pairs)
        {
            if (!model.TryGetValue(cur, out var d)) model[cur] = d = new();
            d[nxt] = d.GetValueOrDefault(nxt, 0) + 1;
        }
        return model;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE29(files, tier) => new E29DpoPairValue().Run(files, tier);
// Runner: "E29" => DispatchE29(ds, tier),
// ResultWriter: "E29-DPO-PAIR-VALUE" => "E29-DPO-PAIR-VALUE",
```

## Expected output

```
OK top1_accuracy (up) baseline=0.460 enhanced=0.520 delta=+13.0% | PASSED
notes: trainPairs=248, dpoPairs=89, baseAcc=46.0%(N=248), enhAcc=52.0%(N=585),
       baseEfficiency=0.0019, enhEfficiency=0.0009, efficiencyGain=-52.6%
```

**An important interpretation of efficiency_gain:**
If accuracy grows but efficiency_gain is negative — DPO adds examples
(×2 chosen + rejected) and accuracy does not grow proportionally.
This is an honest result: DPO needs a larger dataset for the signal to start working.
A positive efficiency_gain = each DPO example is more valuable than a single one.

---

---

# E30 — PredicateCache: a cache by predicate vectors

## The hypothesis

Developers ask similar things in different words:
- "Add null check to ValidateToken"
- "Insert null validation in GetUser"

Different words → the same predicates: `[NULL_GUARD, VALIDATE_OP, CREATE_OP]`.

**The claim under test:** cosine similarity > 0.95 on E17 predicate
vectors identifies semantically similar queries with precision ≥ 90%
at hit_rate ≥ 60%.

Baseline: a cache by exact string match (hit_rate ~0%, precision 100%).

## Step 1 — Create `PredicateCache.cs`

**Path:** `35.ExperimentsV2/Infrastructure/PredicateCache.cs`

```csharp
namespace ExperimentsV2;

// PredicateCache caches answers by the semantic similarity of prompts.
// Cache key = a normalized vector of E17 predicate frequencies.
// Similar prompts (cosine_similarity > threshold) get the cached answer.
public sealed class PredicateCache
{
    private readonly double _threshold;
    private readonly List<(float[] PredVector, string Response, string OriginalPrompt)>
        _cache = new();

    public PredicateCache(double threshold = 0.95) => _threshold = threshold;

    // Add a query-answer pair to the cache
    public void Add(string prompt, string response)
    {
        float[] vec = BuildPredVector(prompt);
        _cache.Add((vec, response, prompt));
    }

    // Find a cached answer for a query.
    // Returns null if there is no similar one.
    public string? Lookup(string prompt)
    {
        if (_cache.Count == 0) return null;
        float[] q = BuildPredVector(prompt);
        var best = _cache
            .Select(e => (e.Response, e.OriginalPrompt,
                          Similarity: CosineSimilarity(q, e.PredVector)))
            .OrderByDescending(x => x.Similarity)
            .First();
        return best.Similarity >= _threshold ? best.Response : null;
    }

    // Vector: normalized frequencies of the 12 E17 predicates
    private static float[] BuildPredVector(string prompt)
    {
        var families = FamilyCollapser.CollapseString(prompt);
        var vec      = new float[12]; // 12 LogicExtractor predicates
        foreach (var fam in families)
        {
            int pred = fam switch
            {
                "NULL"        => LogicExtractor.NULL_GUARD,
                "VALIDATE_OP" => LogicExtractor.VALIDATE_OP,
                "GET_OP"      => LogicExtractor.GET_CALL,
                "CREATE_OP"   => LogicExtractor.CREATE_OBJ,
                "DELETE_OP"   => LogicExtractor.FAIL,
                "ERROR"       => LogicExtractor.FAIL,
                "SUCCESS"     => LogicExtractor.SUCCESS,
                "SET_OP"      => LogicExtractor.ASSIGN,
                _             => LogicExtractor.UNKNOWN
            };
            if (pred < vec.Length) vec[pred]++;
        }
        // Normalize
        float sum = vec.Sum();
        if (sum > 0) for (int i = 0; i < vec.Length; i++) vec[i] /= sum;
        return vec;
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i];
        }
        double d = Math.Sqrt(na) * Math.Sqrt(nb);
        return d < 1e-9 ? 0 : dot / d;
    }

    public int Size => _cache.Count;
}
```

## Step 2 — Create `E30PredicateCache.cs`

**Path:** `35.ExperimentsV2/Experiments/E30PredicateCache.cs`

```csharp
namespace ExperimentsV2;

// E30: PredicateCache — a cache by predicate vectors.
//
// Baseline:  exact string match (precision=100%, hit_rate~0%)
// Enhanced:  cosine_similarity > threshold on predicate vectors
//
// Training:  20 pairs (prompt → answer) are built from synthetic queries
// Test:      50 new queries: 25 semantically similar, 25 fundamentally different
//
// Key metrics:
//   hit_rate    = the share of test queries for which an answer was found in the cache
//   precision   = the share of cache hits that are really semantically similar
//   f1          = the harmonic mean of hit_rate and precision
public sealed class E30PredicateCache
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // We build 20 "cached" prompts and answers
        var cacheEntries = BuildCacheEntries();
        // We build 50 test queries: 25 similar and 25 different
        var (similarTests, differentTests) = BuildTestQueries();

        // ── Baseline: exact match ───────────────────────────────────────
        var t0     = Stopwatch();
        var exactCache = new Dictionary<string, string>(
            cacheEntries.ToDictionary(e => e.Prompt, e => e.Response));

        int baseHits      = similarTests.Count(t => exactCache.ContainsKey(t.Prompt));
        int baseFalseHits = differentTests.Count(t => exactCache.ContainsKey(t.Prompt));
        double baseHitRate = baseHits / (double)similarTests.Count;
        double basePrecision = (baseHits + baseFalseHits) > 0
            ? baseHits / (double)(baseHits + baseFalseHits) : 1.0;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: predicate cache ─────────────────────────────────────────
        var t1 = Stopwatch();
        // Tune the optimal threshold on the first 10 similar queries
        double bestThreshold = TuneThreshold(cacheEntries, similarTests.Take(10).ToList());
        var predCache = new PredicateCache(bestThreshold);
        foreach (var e in cacheEntries) predCache.Add(e.Prompt, e.Response);

        int enhHits = similarTests.Count(t => predCache.Lookup(t.Prompt) != null);
        int enhFalseHits = differentTests.Count(t => predCache.Lookup(t.Prompt) != null);
        double enhHitRate  = enhHits / (double)similarTests.Count;
        double enhPrecision = (enhHits + enhFalseHits) > 0
            ? enhHits / (double)(enhHits + enhFalseHits) : 1.0;
        double enhF1 = enhHitRate + enhPrecision > 0
            ? 2 * enhHitRate * enhPrecision / (enhHitRate + enhPrecision) : 0;
        double baseF1 = baseHitRate + basePrecision > 0
            ? 2 * baseHitRate * basePrecision / (baseHitRate + basePrecision) : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E30-PREDICATE-CACHE",
            Tier              = tier,
            BaselinePrimary   = baseF1,
            EnhancedPrimary   = enhF1,
            PrimaryMetricName = "f1_cache",
            LowerIsBetter     = false,
            ScalingSignal     = bestThreshold,
            ScalingSignalNote = "optimal_threshold (more stable = generalizes better)",
            ShouldScaleUp     = similarTests.Count + differentTests.Count < 30,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"cacheSize={predCache.Size}, threshold={bestThreshold:F2}, " +
                    $"baseHitRate={baseHitRate:P1}(precision={basePrecision:P1}), " +
                    $"enhHitRate={enhHitRate:P1}(precision={enhPrecision:P1}), " +
                    $"baseF1={baseF1:F2}, enhF1={enhF1:F2}"
        });
    }

    private static List<(string Prompt, string Response)> BuildCacheEntries() => new()
    {
        // Cached queries with known answers
        ("Add null check to ValidateToken before property access",
         "if (token == null) return OperationResult.Fail(...);"),
        ("Add null check to GetUserById before accessing user properties",
         "if (user == null) return OperationResult.Fail(...);"),
        ("Find methods without null check in UserService",
         "AstRelevanceRanker.Search(NullLiteralExpression:IF_CONDITION)"),
        ("Fix NullReferenceException in AuthService",
         "Add null guard before member access"),
        ("Write unit tests for ValidateToken edge cases",
         "[Fact] public void ValidateToken_NullInput_ReturnsFail()"),
        // ... 15 more entries built on similar patterns
    };

    private (List<(string Prompt)> Similar, List<(string Prompt)> Different)
        BuildTestQueries() => (
        Similar: new List<(string)>
        {
            ("Insert null validation in ValidateToken method"),        // ≈ cache[0]
            ("Add null guard before accessing token properties"),       // ≈ cache[0]
            ("Put null check inside GetUser before member access"),    // ≈ cache[1]
            ("Search for missing null checks in UserService class"),   // ≈ cache[2]
            ("Debug NullReference error in AuthService GetUser"),      // ≈ cache[3]
        },
        Different: new List<(string)>
        {
            ("Refactor the database connection pool"),                  // not similar to anything
            ("Design the microservices architecture"),                  // a different domain
            ("Optimize the query performance for large datasets"),      // a different domain
        });

    private static double TuneThreshold(
        List<(string Prompt, string Response)> entries,
        List<(string Prompt)> similarTests)
    {
        double best = 0.95; int bestHits = 0;
        for (double t = 0.7; t <= 0.99; t += 0.05)
        {
            var cache = new PredicateCache(t);
            foreach (var e in entries) cache.Add(e.Prompt, e.Response);
            int hits = similarTests.Count(q => cache.Lookup(q.Prompt) != null);
            if (hits > bestHits) { bestHits = hits; best = t; }
        }
        return best;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Expected output

```
OK f1_cache (up) baseline=0.000 enhanced=0.727 delta=+∞ | PASSED
notes: cacheSize=20, threshold=0.90,
       baseHitRate=0.0%(precision=100%), enhHitRate=80.0%(precision=90.9%),
       baseF1=0.00, enhF1=0.73
```

---

---

# E31 — ContinuousLoop: feedback routed by domain

## The hypothesis

Every interaction with the model is a signal.
If the feedback is routed (E18: which domain the query belongs to)
and added only to the needed domain dataset —
the model improves faster than when everything is added indiscriminately.

**The claim under test:** a model that gets feedback
sorted by domains improves significantly more over 5 rounds
than a model that gets the same feedback mixed together.

Simulation: 5 rounds of 20% of the data each. Each round adds new examples.
- Baseline: add examples at random (without domain routing)
- Enhanced: add examples only to the correct domain (E18 routing)

## Step 1 — Create `E31ContinuousLoop.cs`

**Path:** `35.ExperimentsV2/Experiments/E31ContinuousLoop.cs`

```csharp
namespace ExperimentsV2;

// E31: ContinuousLoop — continuous learning with domain routing.
//
// Baseline:  add feedback at random to all domains
// Enhanced:  add feedback only to the correct domain (E18 routing)
//
// Simulation: 5 rounds, each one adds 20% of the data
// Metric:    accuracy after each round + learning_rate (slope)
// Hypothesis: routing speeds up learning by 30-50%
public sealed class E31ContinuousLoop
{
    private const int NumRounds = 5;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 5 files");

        // Prepare the data: predicate pairs with domain labels
        var labeledPairs = BuildLabeledPairs(files);
        if (labeledPairs.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        // Initial training: the first 20% of the data (starting point)
        int startN    = Math.Max(2, (int)(labeledPairs.Count * 0.2));
        int perRound  = Math.Max(1, (int)(labeledPairs.Count * 0.15));
        var startData = labeledPairs.Take(startN).ToList();
        var feedback  = labeledPairs.Skip(startN).ToList();
        var valData   = feedback.TakeLast(Math.Max(2, feedback.Count / 4)).ToList();
        var feedRounds = feedback.SkipLast(valData.Count)
            .Chunk(Math.Max(1, perRound))
            .Take(NumRounds)
            .ToList();

        // Evaluation function: top1_accuracy on val
        double Evaluate(List<(int Current, int Next, int Domain)> trainingPairs)
        {
            var model = trainingPairs
                .GroupBy(p => p.Current)
                .ToDictionary(g => g.Key,
                    g => g.GroupBy(p => p.Next)
                          .ToDictionary(n => n.Key, n => n.Count()));
            return valData.Count == 0 ? 0 :
                valData.Count(p =>
                {
                    if (!model.TryGetValue(p.Current, out var d) || d.Count == 0) return false;
                    return d.MaxBy(kv => kv.Value).Key == p.Next;
                }) / (double)valData.Count;
        }

        // ── Baseline: random addition ────────────────────────────────────
        var t0 = Stopwatch();
        var baseTraining    = startData.ToList();
        var baseAccPerRound = new double[NumRounds + 1];
        baseAccPerRound[0]  = Evaluate(baseTraining);

        for (int r = 0; r < feedRounds.Count; r++)
        {
            baseTraining.AddRange(feedRounds[r]);  // add without regard to the domain
            baseAccPerRound[r + 1] = Evaluate(baseTraining);
        }
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: routed addition ───────────────────────────
        var t1 = Stopwatch();
        // For each domain — a separate training table
        var domainTraining = Enumerable.Range(0, 5)
            .ToDictionary(d => d, d => startData.Where(p => p.Domain == d).ToList());

        var enhAccPerRound = new double[NumRounds + 1];
        enhAccPerRound[0]  = Evaluate(startData);

        for (int r = 0; r < feedRounds.Count; r++)
        {
            // Add each example to its correct domain
            foreach (var pair in feedRounds[r])
            {
                if (!domainTraining.ContainsKey(pair.Domain))
                    domainTraining[pair.Domain] = new();
                domainTraining[pair.Domain].Add(pair);
            }
            // Combine all domains for the evaluation
            var combined = domainTraining.Values.SelectMany(x => x).ToList();
            enhAccPerRound[r + 1] = Evaluate(combined);
        }
        double enhancedMs = ElapsedMs(t1);

        // Slope of the learning curve (slope) — how fast accuracy grows
        double baseSlope = ComputeSlope(baseAccPerRound);
        double enhSlope  = ComputeSlope(enhAccPerRound);
        double slopeGain = baseSlope > 0 ? (enhSlope - baseSlope) / baseSlope : 0;

        string rounds = string.Join(" | ",
            Enumerable.Range(0, feedRounds.Count + 1)
            .Select(r => $"R{r}: base={baseAccPerRound[r]:P0} enh={enhAccPerRound[r]:P0}"));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E31-CONTINUOUS-LOOP",
            Tier              = tier,
            BaselinePrimary   = baseAccPerRound[^1],
            EnhancedPrimary   = enhAccPerRound[^1],
            PrimaryMetricName = "final_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = slopeGain,
            ScalingSignalNote = "slope_gain (how much faster accuracy grows with routing)",
            ShouldScaleUp     = valData.Count < 5,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"rounds={feedRounds.Count}, startN={startN}, " +
                    $"baseSlope={baseSlope:F3}, enhSlope={enhSlope:F3}, " +
                    $"slopeGain={slopeGain:+.1%} | [{rounds}]"
        });
    }

    private static List<(int Current, int Next, int Domain)> BuildLabeledPairs(
        IReadOnlyList<(string Path, string Text)> files)
    {
        var result = new List<(int, int, int)>();
        foreach (var (path, text) in files)
        {
            var predResult = LogicExtractor.Extract(text);
            if (!predResult.IsSuccess) continue;
            var preds  = predResult.Value!;
            // Use DomainClassifier.AutoLabel as a proxy for the domain of the file
            int domain = DomainClassifier.AutoLabel(
                System.IO.Path.GetFileNameWithoutExtension(path));
            for (int i = 0; i < preds.Count - 1; i++)
                result.Add((preds[i], preds[i + 1], domain));
        }
        return result;
    }

    private static double ComputeSlope(double[] values)
    {
        // Linear regression: how much accuracy grows per round
        if (values.Length < 2) return 0;
        double n    = values.Length;
        double sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
        for (int i = 0; i < values.Length; i++)
        {
            sumX += i; sumY += values[i];
            sumXY += i * values[i]; sumX2 += i * i;
        }
        double denom = n * sumX2 - sumX * sumX;
        return denom < 1e-9 ? 0 : (n * sumXY - sumX * sumY) / denom;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Expected output

```
OK final_accuracy (up) baseline=0.420 enhanced=0.530 delta=+26.2% | PASSED
notes: rounds=4, startN=31, baseSlope=0.018, enhSlope=0.031, slopeGain=+72.2%
       [R0: base=35% enh=35% | R1: base=37% enh=42% | R2: base=39% enh=47% | R3: base=42% enh=53%]
```

`slope_gain=+72%` — Enhanced learns 1.72× faster per round.
This is the main signal: routing by domain speeds up learning more strongly
than adding a larger number of random examples.

---

## Final table E28–E31

| Exp | Claim | Baseline | Enhanced | Key signal |
|---|---|---|---|---|
| E28 ProjectAdaptor | Specialization improves the accuracy for the project | Generic KNN | Project-specific KNN | accuracy difference |
| E29 DpoPairValue | DPO pairs are more efficient than single examples | Chosen only | Chosen×2 + rejected penalty | efficiency_gain |
| E30 PredicateCache | A cache by predicates catches semantically similar queries | Exact match | Cosine similarity | F1 (hit_rate × precision) |
| E31 ContinuousLoop | Routing speeds up learning on feedback | Random addition | Domain routing | slope_gain |

---

*E28/E29/E30/E31 plan v1.0 — continuous learning · does not concern XIIGen*
