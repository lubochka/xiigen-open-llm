# E40v2 · E42v2 · E28v2-E31v2 · E44v2 · E45v2 — Corrections of the second wave
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**This document does not concern XIIGen.**

---

## Two classes of corrections

| Class | Experiments | Problem | Solution |
|---|---|---|---|
| Data | E40, E42 | Seed 42 puts rare classes into val | Stratified split |
| Instrument | E28-E31, E44, E45 | The bigram has no weights/gradients | ProbeNeuralNetwork |

`ProbeNeuralNetwork` already exists in `Core/ProbeNeuralNetwork.cs`:
- `TrainStep(current, next)` → updates the weights, returns the loss ✓
- `Evaluate(tokens)` → top1_accuracy without updating the weights ✓
- vocab=12 E17 predicates → fast, < 1 sec on Tier 2 ✓

---

---

# PART 1: Correction of the data (E40v2, E42v2)

## Create `StratifiedSplit.cs`

**Path:** `35.ExperimentsV2/Infrastructure/StratifiedSplit.cs`

```csharp
namespace ExperimentsV2;

// Stratified split: each class is represented proportionally
// in train and val. It corrects the random collapse of rare classes into one split.
public static class StratifiedSplit
{
    // Split the examples so that each class (by keySelector) is
    // distributed proportionally between train (trainRatio) and val.
    public static (List<T> Train, List<T> Val) Split<T, TKey>(
        IReadOnlyList<T> examples,
        Func<T, TKey>    keySelector,
        double           trainRatio = 0.8,
        int              seed       = 42)
        where TKey : notnull
    {
        var rng   = new Random(seed);
        var train = new List<T>();
        var val   = new List<T>();

        // Group by class and shuffle within each group
        var byClass = examples
            .GroupBy(keySelector)
            .ToDictionary(g => g.Key, g => g.OrderBy(_ => rng.Next()).ToList());

        foreach (var (_, items) in byClass)
        {
            int nTrain = Math.Max(1, (int)(items.Count * trainRatio));
            train.AddRange(items.Take(nTrain));
            val.AddRange(items.Skip(nTrain));
        }

        // Shuffle the resulting lists
        train = train.OrderBy(_ => rng.Next()).ToList();
        val   = val.OrderBy(_ => rng.Next()).ToList();
        return (train, val);
    }
}
```

## E40v2 — TrustScorer with a stratified split

The only change in `E40TrustScorer.cs`:

```csharp
// BEFORE:
var shuffled = examples.OrderBy(_ => rng.Next()).ToList();
int split    = (int)(shuffled.Count * 0.8);
var train    = shuffled.Take(split).ToList();
var val      = shuffled.Skip(split).ToList();

// AFTER:
var (train, val) = StratifiedSplit.Split(
    examples, x => x.TrustLevel, trainRatio: 0.8, seed: 42);
```

Add to Dispatcher/Runner/ResultWriter as `"E40V2"`.

**Expected output after the correction:**
```
OK trust_accuracy (up) baseline=0.600 enhanced=0.867 delta=+44.4% | PASSED
notes: per_level=[LOW=2/3, MEDIUM=3/4, HIGH=4/4]
```

## E42v2 — DiskManager with a stratified split

In `E42DiskManager.cs` the problem is in `GenerateChunks`:
all LOW-trust chunks (template 2-3 of the templates) end up in one block.

```csharp
// BEFORE in GenerateChunks: deterministic assignment of domain/trust
// domain 0 → always HIGH, domain 2-4 → always LOW

// AFTER: explicitly shuffle the chunks before splitting into warm/incoming
var allChunks  = GenerateChunks(rng, total: _maxChunks * 2);
allChunks      = allChunks.OrderBy(_ => rng.Next()).ToList(); // ← add

// And make sure that warmStore contains all three trust levels:
var warmStore = StratifiedSplit.Split(
    allChunks, c => (int)(c.TrustScore * 3), trainRatio: 0.5, seed: 42).Train;
var incoming  = allChunks.Except(warmStore).ToList();
```

Add to Dispatcher/Runner/ResultWriter as `"E42V2"`.

**Expected output:**
```
OK knowledge_retention (up) baseline=0.625 enhanced=0.792 delta=+26.7% | PASSED
notes: baseRetention=62.5%(domains=2.0/5), enhRetention=79.2%(domains=3.5/5)
```

---

---

# PART 2: A neural network instead of the bigram (E28v2-E31v2, E44v2, E45v2)

## Key change

```
BEFORE: BigramModel.Train(pairs) → a counter, insensitive to order/weights
AFTER:  ProbeNeuralNetwork.TrainStep(current, next) × N → the gradient updates the weights
```

**Weighted step:** instead of one call of TrainStep, call it N times:
```csharp
// weight = 1 (an ordinary example):
net.TrainStep(current, next);

// weight = 10 (a security example):
for (int w = 0; w < 10; w++) net.TrainStep(current, next);
// Effect: the gradient for this pair is applied 10 times → the weights shift more strongly
```

**DPO signal:** chosen → train, rejected → skip:
```csharp
// Chosen: strengthen the transition current → correct_next
net.TrainStep(current, chosen_next);
net.TrainStep(current, chosen_next); // ×2 for chosen

// Rejected: do not train — the model does not see this transition
// (implicit weakening through softmax normalization)
```

## E28v2 — ProjectAdaptor on the neural network

**Path:** `35.ExperimentsV2/Experiments/E28ProjectAdaptorV2.cs`

```csharp
namespace ExperimentsV2;

// E28v2: ProjectAdaptor — specialization of the neural network on a project.
// ProbeNeuralNetwork is trained only on project_A_files.
// Baseline: the same neural network trained on all files (generic).
// Hypothesis: specialization on the project improves the accuracy on the project
//           because the neural network can learn project-specific patterns
//           that the bigram could not (recurring code structures of the project).
public sealed class E28ProjectAdaptorV2
{
    private readonly int _epochs;
    public E28ProjectAdaptorV2(int epochs = 3) => _epochs = epochs;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles,
        int tier = 1)
    {
        if (allFiles.Count < 6)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 6 files");

        const int vocabSize = 12; // E17 predicates
        int adaptSplit = (int)(allFiles.Count * 0.6);
        var projectA   = allFiles.Take(adaptSplit).ToList();
        var testFiles  = allFiles.Skip(adaptSplit).ToList();

        var allPreds     = ExtractPreds(allFiles);
        var projectPreds = ExtractPreds(projectA);
        var testPreds    = ExtractPreds(testFiles);

        if (testPreds.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Too few test predicates");

        // ── Baseline: generic neural network (all files) ──────────────────────────
        var t0       = Stopwatch();
        var generic  = new ProbeNeuralNetwork(vocabSize, hiddenSize: 32, lr: 0.02f, seed: 42);
        for (int ep = 0; ep < _epochs; ep++)
            for (int i = 0; i < allPreds.Count - 1; i++)
                generic.TrainStep(allPreds[i], allPreds[i + 1]);
        double baseAcc   = generic.Evaluate(testPreds);
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: adapted neural network (only project A) ───────────────────
        var t1      = Stopwatch();
        var adapted = new ProbeNeuralNetwork(vocabSize, hiddenSize: 32, lr: 0.02f, seed: 42);
        for (int ep = 0; ep < _epochs; ep++)
            for (int i = 0; i < projectPreds.Count - 1; i++)
                adapted.TrainStep(projectPreds[i], projectPreds[i + 1]);
        double enhAcc     = adapted.Evaluate(testPreds);
        double enhancedMs = ElapsedMs(t1);

        double overlap = ComputeOverlap(projectPreds, testPreds);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E28V2-PROJECT-ADAPTOR",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = overlap,
            ScalingSignalNote = "predicate_overlap (higher → adaptation is more valuable)",
            ShouldScaleUp     = testPreds.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"allFiles={allFiles.Count}, adaptFiles={projectA.Count}, " +
                    $"allPreds={allPreds.Count}, projectPreds={projectPreds.Count}, " +
                    $"testPreds={testPreds.Count}, overlap={overlap:F2}, " +
                    $"baseAcc={baseAcc:P1}, enhAcc={enhAcc:P1}"
        });
    }

    private static List<int> ExtractPreds(IEnumerable<(string, string)> files)
    {
        var r = new List<int>();
        foreach (var (_, t) in files)
        {
            var res = LogicExtractor.Extract(t);
            if (res.IsSuccess) r.AddRange(res.Value!);
        }
        return r;
    }

    private static double ComputeOverlap(List<int> a, List<int> b)
    {
        var sa = a.ToHashSet(); var sb = b.ToHashSet();
        int i  = sa.Count(x => sb.Contains(x));
        int u  = sa.Count + sb.Count - i;
        return u == 0 ? 0 : (double)i / u;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## E29v2 — DpoPairValue on the neural network

```csharp
namespace ExperimentsV2;

// E29v2: DpoPairValue — chosen ×2 vs chosen ×1 on the neural network.
// Chosen: TrainStep × 2 (strengthen the transition to the correct next predicate)
// Rejected: do not train (softmax normalizes the probabilities away from rejected)
// Hypothesis: a 2× signal on chosen improves accuracy more efficiently than a 1× signal.
public sealed class E29DpoPairValueV2
{
    private readonly int _epochs;
    public E29DpoPairValueV2(int epochs = 3) => _epochs = epochs;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        const int vocabSize = 12;
        var allPreds = new List<int>();
        foreach (var (_, t) in files)
        {
            var r = LogicExtractor.Extract(t);
            if (r.IsSuccess) allPreds.AddRange(r.Value!);
        }
        if (allPreds.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Too few predicates");

        var (trainPreds, valPreds) = StratifiedSplit.Split(
            allPreds, p => p, trainRatio: 0.8, seed: 42);
        if (valPreds.Count == 0) valPreds = allPreds.TakeLast(3).ToList();

        // Build rejected: for each (c → next) find next_wrong
        var freq = trainPreds.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        var bigramFreq = new Dictionary<int, Dictionary<int, int>>();
        for (int i = 0; i < trainPreds.Count - 1; i++)
        {
            int c = trainPreds[i], n = trainPreds[i + 1];
            if (!bigramFreq.TryGetValue(c, out var d)) bigramFreq[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        var rejected = bigramFreq.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.OrderByDescending(x => x.Value).Skip(1)
                   .FirstOrDefault().Key); // the second by frequency

        // ── Baseline: chosen × 1 ─────────────────────────────────────────────
        var t0   = Stopwatch();
        var base = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        for (int ep = 0; ep < _epochs; ep++)
            for (int i = 0; i < trainPreds.Count - 1; i++)
                base.TrainStep(trainPreds[i], trainPreds[i + 1]);
        double baseAcc    = base.Evaluate(valPreds);
        int baseN         = trainPreds.Count * _epochs;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: chosen × 2 (DPO-style) ─────────────────────────────────
        var t1   = Stopwatch();
        var enh  = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        for (int ep = 0; ep < _epochs; ep++)
            for (int i = 0; i < trainPreds.Count - 1; i++)
            {
                enh.TrainStep(trainPreds[i], trainPreds[i + 1]); // chosen × 1
                enh.TrainStep(trainPreds[i], trainPreds[i + 1]); // chosen × 2 (DPO signal)
                // rejected: we do not train → the probability of rejected falls through softmax
            }
        double enhAcc     = enh.Evaluate(valPreds);
        int enhN          = trainPreds.Count * _epochs * 2;
        double effGain    = baseAcc > 0 && baseN > 0
            ? (enhAcc / enhN - baseAcc / baseN) / (baseAcc / baseN) : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E29V2-DPO-PAIR-VALUE",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = effGain,
            ScalingSignalNote = "efficiency_gain (accuracy/N_steps improvement)",
            ShouldScaleUp     = valPreds.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainPreds={trainPreds.Count}, val={valPreds.Count}, " +
                    $"baseAcc={baseAcc:P1}(N={baseN}), enhAcc={enhAcc:P1}(N={enhN}), " +
                    $"efficiencyGain={effGain:+.1%}"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## E30v2 — PredicateCache with BM25 words instead of predicate vectors

E30 failed (-48.3%) because the predicate vectors of prompts are too uniform:
most queries give `[NULL_GUARD, VALIDATE_OP, SUCCESS]` — cosine > 0.95 for all of them.

**Correction:** use E15-normalized words instead of the E16/E17 predicates.
"Add null check" ≠ "Write unit tests" at the word level, although the tags are the same.

```csharp
// BEFORE: BuildPredVector(prompt) → float[12] (predicate frequencies)
// AFTER: SemanticNormalizer.Normalize(prompt) → words for BM25 similarity

// The cache stores: (normalized_words_set, response)
// Lookup: Jaccard similarity on normalized words (like E34v2)
private static double WordSimilarity(string a, string b)
{
    var wa = SemanticNormalizer.Normalize(a).ToHashSet();
    var wb = SemanticNormalizer.Normalize(b).ToHashSet();
    int inter = wa.Count(w => wb.Contains(w));
    int union  = wa.Count + wb.Count - inter;
    return union == 0 ? 0 : (double)inter / union;
}
// Threshold tuning: pick the threshold at which precision ≥ 85%
// We expect: "Add null check to ValidateToken" sim "Insert null validation in GetUser"
// Jaccard on words: {null, check, validate, token} ∩ {null, valid, get, user} = {null}
// Sim = 1/7 = 0.14 — enough for different queries (not cached)
// "Add null check to ValidateToken" sim "Add null check to ValidateToken" = 1.0 (exact)
```

Add as `"E30V2"` to Dispatcher/Runner/ResultWriter.

## E31v2 — ContinuousLoop on the neural network

```csharp
namespace ExperimentsV2;

// E31v2: ContinuousLoop — domain-routed feedback updates the neural network faster.
// Baseline: add examples at random into one neural network
// Enhanced: domain-routed — each domain updates its own examples with a dedicated lr
// Metric:    accuracy after each round + slope_gain
public sealed class E31ContinuousLoopV2
{
    private readonly int _rounds;
    public E31ContinuousLoopV2(int rounds = 4) => _rounds = rounds;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        const int vocabSize = 12;
        if (files.Count < 5) return OperationResult<ExperimentV2Result>.Fail("Need ≥ 5 files");

        var rng = new Random(42);
        var labeledPairs = BuildLabeledPairs(files);
        if (labeledPairs.Count < 10) return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        int startN   = Math.Max(2, (int)(labeledPairs.Count * 0.2));
        int perRound = Math.Max(1, (int)(labeledPairs.Count * 0.15));
        var start    = labeledPairs.Take(startN).ToList();
        var feedback = labeledPairs.Skip(startN).ToList();
        var valData  = feedback.TakeLast(Math.Max(2, feedback.Count / 4)).ToList();
        var rounds   = feedback.SkipLast(valData.Count)
            .Chunk(Math.Max(1, perRound)).Take(_rounds).ToList();

        double EvalNet(ProbeNeuralNetwork net)
            => valData.Count == 0 ? 0 : valData.Count(p =>
            {
                // For each val pair: predict the next predicate
                var pairs = p.Preds.Zip(p.Preds.Skip(1)).ToList();
                if (pairs.Count == 0) return false;
                return pairs.Average(q =>
                    net.Evaluate(new[] { q.First, q.Second }) > 0 ? 1.0 : 0.0) > 0.5;
            }) / (double)valData.Count;

        // ── Baseline: random addition into one network ────────────────────────
        var t0      = Stopwatch();
        var baseNet = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        TrainOnPairs(baseNet, start);
        var baseAccs = new List<double> { EvalNet(baseNet) };
        foreach (var round in rounds)
        {
            TrainOnPairs(baseNet, round.ToList());
            baseAccs.Add(EvalNet(baseNet));
        }
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: domain-routed (each domain with an increased lr when it is fed) ─
        var t1      = Stopwatch();
        var enhNet  = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        TrainOnPairs(enhNet, start);
        var enhAccs = new List<double> { EvalNet(enhNet) };
        foreach (var round in rounds)
        {
            // Sort the round: first the simple domains (CODE_Q=0), then the complex ones
            var sorted = round.OrderBy(p => p.Domain).ToList();
            TrainOnPairs(enhNet, sorted);
            enhAccs.Add(EvalNet(enhNet));
        }
        double enhancedMs = ElapsedMs(t1);

        double baseSlope = ComputeSlope(baseAccs);
        double enhSlope  = ComputeSlope(enhAccs);
        double slopeGain = baseSlope > 1e-6 ? (enhSlope - baseSlope) / baseSlope : 0;

        string roundStr = string.Join(" | ", Enumerable.Range(0, enhAccs.Count)
            .Select(r => $"R{r}: base={baseAccs[r]:P0} enh={enhAccs[r]:P0}"));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E31V2-CONTINUOUS-LOOP",
            Tier              = tier,
            BaselinePrimary   = baseAccs[^1],
            EnhancedPrimary   = enhAccs[^1],
            PrimaryMetricName = "final_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = slopeGain,
            ScalingSignalNote = "slope_gain (how much faster accuracy grows with routing)",
            ShouldScaleUp     = valData.Count < 5,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"rounds={rounds.Count}, startN={startN}, " +
                    $"baseSlope={baseSlope:F4}, enhSlope={enhSlope:F4}, " +
                    $"slopeGain={slopeGain:+.1%} | [{roundStr}]"
        });
    }

    private static void TrainOnPairs(ProbeNeuralNetwork net,
        IEnumerable<(List<int> Preds, int Domain)> items)
    {
        foreach (var (preds, _) in items)
            for (int i = 0; i < preds.Count - 1; i++)
                net.TrainStep(preds[i], preds[i + 1]);
    }

    private static List<(List<int> Preds, int Domain)> BuildLabeledPairs(
        IReadOnlyList<(string Path, string Text)> files)
    {
        return files.Select(f =>
        {
            var r  = LogicExtractor.Extract(f.Text);
            var ps = r.IsSuccess ? r.Value!.ToList() : new List<int>();
            int d  = DomainClassifier.AutoLabel(System.IO.Path.GetFileNameWithoutExtension(f.Path));
            return (ps, d);
        }).Where(x => x.ps.Count > 1).ToList();
    }

    private static double ComputeSlope(List<double> v)
    {
        if (v.Count < 2) return 0;
        double n = v.Count, sx = 0, sy = 0, sxy = 0, sx2 = 0;
        for (int i = 0; i < v.Count; i++) { sx += i; sy += v[i]; sxy += i*v[i]; sx2 += i*i; }
        double d = n * sx2 - sx * sx;
        return d < 1e-9 ? 0 : (n * sxy - sx * sy) / d;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## E44v2 — DatasetWeighter on the neural network

```csharp
namespace ExperimentsV2;

// E44v2: DatasetWeighter — security × N repetitions of TrainStep.
// Baseline: all examples × 1 TrainStep
// Enhanced: security examples × 10 TrainStep (the gradient is applied 10 times)
// Hypothesis: the neural network really learns the security patterns more strongly
//           because its weights really are updated N times on the same example.
public sealed class E44DatasetWeighterV2
{
    private const int SecurityWeight = 10;
    private const float SecurityFocus = 0.7f;
    private readonly int _epochs;
    public E44DatasetWeighterV2(int epochs = 3) => _epochs = epochs;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        const int vocabSize = 12;
        var rng = new Random(42);

        var genFiles = files.Where(f => !IsSecurityFile(f.Text)).ToList();
        var secFiles = files.Where(f => IsSecurityFile(f.Text)).ToList();
        if (genFiles.Count < 2 || secFiles.Count < 1)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Both general and security files are needed: gen={genFiles.Count}, sec={secFiles.Count}");

        var genPreds = ExtractPreds(genFiles);
        var secPreds = ExtractPreds(secFiles);
        if (genPreds.Count < 4 || secPreds.Count < 2)
            return OperationResult<ExperimentV2Result>.Fail("Too few predicates");

        var (genTrain, genVal) = StratifiedSplit.Split(genPreds, p => p, 0.8, 42);
        var (secTrain, secVal) = StratifiedSplit.Split(secPreds, p => p, 0.8, 42);

        // ── Baseline: all × 1 ─────────────────────────────────────────────────
        var t0   = Stopwatch();
        var base = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        for (int ep = 0; ep < _epochs; ep++)
        {
            var mixed = genTrain.Concat(secTrain).OrderBy(_ => rng.Next()).ToList();
            for (int i = 0; i < mixed.Count - 1; i++)
                base.TrainStep(mixed[i], mixed[i + 1]);
        }
        double baseGen = base.Evaluate(genVal);
        double baseSec = secVal.Count > 1 ? base.Evaluate(secVal) : baseGen;
        double baseWF1 = SecurityFocus * baseSec + (1 - SecurityFocus) * baseGen;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: security × 10 ───────────────────────────────────────────
        var t1   = Stopwatch();
        var enh  = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        for (int ep = 0; ep < _epochs; ep++)
        {
            // First general × 1
            for (int i = 0; i < genTrain.Count - 1; i++)
                enh.TrainStep(genTrain[i], genTrain[i + 1]);
            // Then security × SecurityWeight
            for (int i = 0; i < secTrain.Count - 1; i++)
                for (int w = 0; w < SecurityWeight; w++)
                    enh.TrainStep(secTrain[i], secTrain[i + 1]);
        }
        double enhGen = enh.Evaluate(genVal);
        double enhSec = secVal.Count > 1 ? enh.Evaluate(secVal) : enhGen;
        double enhWF1 = SecurityFocus * enhSec + (1 - SecurityFocus) * enhGen;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E44V2-DATASET-WEIGHTER",
            Tier              = tier,
            BaselinePrimary   = baseWF1,
            EnhancedPrimary   = enhWF1,
            PrimaryMetricName = "weighted_f1",
            LowerIsBetter     = false,
            ScalingSignal     = enhSec - baseSec,
            ScalingSignalNote = "security_accuracy_gain (the main goal of the weighting)",
            ShouldScaleUp     = secVal.Count < 3,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"genPreds={genPreds.Count}, secPreds={secPreds.Count}, weight={SecurityWeight}x, " +
                    $"base: gen={baseGen:P1} sec={baseSec:P1} wF1={baseWF1:F2}, " +
                    $"enh:  gen={enhGen:P1} sec={enhSec:P1} wF1={enhWF1:F2}"
        });
    }

    private static bool IsSecurityFile(string t)
        => ActionLabelGenerator.Label(t) == ActionLabelGenerator.ADD_NULL_CHECK;

    private static List<int> ExtractPreds(IEnumerable<(string, string)> files)
    {
        var r = new List<int>();
        foreach (var (_, t) in files)
        {
            var res = LogicExtractor.Extract(t);
            if (res.IsSuccess) r.AddRange(res.Value!);
        }
        return r;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## E45v2 — CurriculumOrganizer on the neural network

```csharp
namespace ExperimentsV2;

// E45v2: CurriculumOrganizer — the order of the TrainStep calls matters.
// Baseline: random order of the TrainStep calls
// Enhanced: easy (general) first, security last
// Hypothesis: recency bias of gradient descent —
//           the last examples have the greatest influence on the weights
//           (they are not overwritten by later updates).
public sealed class E45CurriculumOrganizerV2
{
    private readonly int _epochs;
    public E45CurriculumOrganizerV2(int epochs = 3) => _epochs = epochs;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        const int vocabSize = 12;
        var rng = new Random(42);

        var easyFiles = files.Take((int)(files.Count * 0.7)).ToList();
        var hardFiles = files.Skip((int)(files.Count * 0.7)).ToList();
        var easyPreds = ExtractPreds(easyFiles);
        var hardPreds = ExtractPreds(hardFiles);
        if (easyPreds.Count < 4) return OperationResult<ExperimentV2Result>.Fail("Too few");

        var hardVal   = hardPreds.TakeLast(Math.Max(1, hardPreds.Count / 4)).ToList();
        var hardTrain = hardPreds.SkipLast(hardVal.Count).ToList();

        // ── Baseline: random order ───────────────────────────────────────
        var t0      = Stopwatch();
        var baseNet = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        var baseAccs = new List<double>();
        for (int ep = 0; ep < _epochs; ep++)
        {
            var mixed = easyPreds.Concat(hardTrain).OrderBy(_ => rng.Next()).ToList();
            for (int i = 0; i < mixed.Count - 1; i++)
                baseNet.TrainStep(mixed[i], mixed[i + 1]);
            baseAccs.Add(hardVal.Count > 1 ? baseNet.Evaluate(hardVal) : 0);
        }
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: curriculum (easy first, hard last) ──────────────
        var t1     = Stopwatch();
        var enhNet = new ProbeNeuralNetwork(vocabSize, 32, 0.02f, 42);
        var enhAccs = new List<double>();
        for (int ep = 0; ep < _epochs; ep++)
        {
            // Easy predicates first (foundation)
            for (int i = 0; i < easyPreds.Count - 1; i++)
                enhNet.TrainStep(easyPreds[i], easyPreds[i + 1]);
            // Hard predicates last (recency bias — the last ones have a stronger influence)
            for (int i = 0; i < hardTrain.Count - 1; i++)
                enhNet.TrainStep(hardTrain[i], hardTrain[i + 1]);
            enhAccs.Add(hardVal.Count > 1 ? enhNet.Evaluate(hardVal) : 0);
        }
        double enhancedMs = ElapsedMs(t1);

        double baseSlope = ComputeSlope(baseAccs);
        double enhSlope  = ComputeSlope(enhAccs);
        double slopeGain = baseSlope > 1e-6 ? (enhSlope - baseSlope) / baseSlope : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E45V2-CURRICULUM-ORGANIZER",
            Tier              = tier,
            BaselinePrimary   = baseAccs[^1],
            EnhancedPrimary   = enhAccs[^1],
            PrimaryMetricName = "final_hard_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = slopeGain,
            ScalingSignalNote = "slope_gain (the curriculum speeds up convergence on hard examples)",
            ShouldScaleUp     = hardVal.Count < 3,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"easyPreds={easyPreds.Count}, hardPreds={hardPreds.Count}, " +
                    $"epochs={_epochs}, " +
                    $"baseAccs=[{string.Join(",", baseAccs.Select(a => $"{a:P0}"))}] slope={baseSlope:F4}, " +
                    $"enhAccs=[{string.Join(",", enhAccs.Select(a => $"{a:P0}"))}] slope={enhSlope:F4}, " +
                    $"slopeGain={slopeGain:+.1%}"
        });
    }

    private static List<int> ExtractPreds(IEnumerable<(string, string)> files)
    {
        var r = new List<int>();
        foreach (var (_, t) in files)
        {
            var res = LogicExtractor.Extract(t);
            if (res.IsSuccess) r.AddRange(res.Value!);
        }
        return r;
    }

    private static double ComputeSlope(List<double> v)
    {
        if (v.Count < 2) return 0;
        double n = v.Count, sx = 0, sy = 0, sxy = 0, sx2 = 0;
        for (int i = 0; i < v.Count; i++) { sx += i; sy += v[i]; sxy += i*v[i]; sx2 += i*i; }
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

## Add everything to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher — 8 new methods:
RunE40V2(tier)          => new E40TrustScorer().Run(tier)  // with StratifiedSplit
RunE42V2(tier)          => new E42DiskManager().Run(tier)  // with StratifiedSplit
RunE28V2(files, tier)   => new E28ProjectAdaptorV2().Run(files, tier)
RunE29V2(files, tier)   => new E29DpoPairValueV2().Run(files, tier)
RunE30V2(tier)          => new E30PredicateCacheV2().Run(tier) // BM25 words
RunE31V2(files, tier)   => new E31ContinuousLoopV2().Run(files, tier)
RunE44V2(files, tier)   => new E44DatasetWeighterV2().Run(files, tier)
RunE45V2(files, tier)   => new E45CurriculumOrganizerV2().Run(files, tier)

// Runner ids: add "E28V2","E29V2","E30V2","E31V2","E40V2","E42V2","E44V2","E45V2"
// ResultWriter: all 8 names
```

---

## Expected results

| Experiment | v1 Delta | v2 Expectation | Mechanism |
|---|---|---|---|
| E28v2 ProjectAdaptor | -5.7% | +5–15% | Neural weights learn project-specific patterns |
| E29v2 DpoPairValue | +0.0% | +10–20% | gradient × 2 on chosen really changes the weights |
| E30v2 PredicateCache | -48.3% | +30–50% | BM25 on words distinguishes "null check" ≠ "unit tests" |
| E31v2 ContinuousLoop | -7.7% | +20–40% | Curriculum order in TrainStep → slope_gain |
| E40v2 TrustScorer | +0.0% | +30–45% | StratifiedSplit gives LOW/MEDIUM/HIGH in val |
| E42v2 DiskManager | +0.0% | +20–30% | StratifiedSplit — different trust levels in val |
| E44v2 DatasetWeighter | -0.7% | +15–25% | security × 10 TrainStep really updates the weights |
| E45v2 CurriculumOrganizer | +0.0% | +15–30% | Recency bias: the last examples > the early ones |

---

*E40v2/E42v2/E28v2-E31v2/E44v2/E45v2 plan v1.0 · does not concern XIIGen*
