# E28v2 · E29v2 · E30v2 · E31v2 · E44v2 · E45v2 — ProbeNeuralNetwork
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** PatternClassifier (E18), LogicExtractor (E17), FamilyCollapser (E16)
**Reason for the revision:** the bigram model = a frequency counter without backpropagation.
Weighting, DPO, curriculum, cache — all of these are concepts of gradient training.
`ProbeNeuralNetwork` is needed — a small 1-layer classifier with loss and backprop.
**This document does not concern XIIGen.**

---

## Six hypotheses — one infrastructure

| Experiment | Hypothesis | Metric |
|---|---|---|
| E28v2 ProjectAdaptor | Fine-tuning on a project improves the accuracy for this project | accuracy delta |
| E29v2 DpoPairValue | DPO chosen/rejected gives a larger gradient signal than chosen alone | improvement per example |
| E30v2 PredicateCache | A semantic cache reduces the inference time without loss of quality | cache_hit_rate + accuracy |
| E31v2 ContinuousLoop | Feedback per domain improves accuracy over a few rounds | learning_slope |
| E44v2 DatasetWeighter | loss × 10 on security increases security-accuracy without regression | security_accuracy + overall |
| E45v2 CurriculumOrganizer | Security examples placed last increase security-accuracy (recency bias) | final_security_accuracy |

---

---

# ProbeNeuralNetwork — common infrastructure

## Why

PatternClassifier (E18) is already a trained neural network.
But the experiments need a small retrainable network with open access to the loss.

**Important:** `ProbeNeuralNetwork` is a **new file** in `35.ExperimentsV2/Infrastructure/`.
It **does not replace** `Core/ProbeNeuralNetwork.cs`, which already exists in the project.
Both are needed, they do not conflict. This one takes a 22-dimensional float[] of predicate frequencies;
the existing one takes pairs of tokens.

`ProbeNeuralNetwork` = a 1-layer linear classifier on top of the E17 predicates:
- Input: predicate vector (12 dimensions, one per predicate)
- One hidden layer: 32 neurons, ReLU
- Output: N classes (domain / predicate / stop-signal)
- Loss: CrossEntropy
- Optimizer: SGD (momentum=0.9)
- Implementation: pure C# without TorchSharp (matrix operations from 33.MatrixAlgorithms)

```csharp
// ProbeNeuralNetwork.cs — reused by all of E28v2-E45v2
// Path: 35.ExperimentsV2/Infrastructure/ProbeNeuralNetwork.cs
namespace ExperimentsV2;

// A small neural network for checking gradient hypotheses.
// Input: predicate vector from E17 (12 dimensions).
// Architecture: Input(12) → Linear(32) → ReLU → Linear(N) → Softmax
// Training: SGD with momentum, support for example weights and DPO.
public sealed class ProbeNeuralNetwork
{
    private readonly int _inputSize;
    private readonly int _hiddenSize;
    private readonly int _outputSize;

    // Layer 1 weights: [hiddenSize × inputSize]
    private double[][] _w1;
    // Layer 2 weights: [outputSize × hiddenSize]
    private double[][] _w2;
    // Learning rate
    private readonly double _lr;
    // Momentum buffers
    private double[][] _m1, _m2;

    public ProbeNeuralNetwork(int inputSize, int outputSize,
        int hiddenSize = 32, double lr = 0.01)
    {
        _inputSize  = inputSize;
        _hiddenSize = hiddenSize;
        _outputSize = outputSize;
        _lr         = lr;

        // Xavier initialization
        double scale1 = Math.Sqrt(2.0 / inputSize);
        double scale2 = Math.Sqrt(2.0 / hiddenSize);
        _w1 = InitWeights(hiddenSize, inputSize, scale1);
        _w2 = InitWeights(outputSize, hiddenSize, scale2);
        _m1 = ZeroMatrix(hiddenSize, inputSize);
        _m2 = ZeroMatrix(outputSize, hiddenSize);
    }

    // Predict: return the class with the maximum probability.
    public int Predict(double[] input)
    {
        var (_, probs) = Forward(input);
        return Array.IndexOf(probs, probs.Max());
    }

    // Train one example with a given weight (1.0 = normal, 10.0 = critical).
    public void TrainStep(double[] input, int label, double sampleWeight = 1.0)
    {
        var (hidden, probs) = Forward(input);
        Backward(input, hidden, probs, label, sampleWeight);
    }

    // TrainDpo: train on a DPO pair (chosen is better than rejected).
    // loss = -log(P(chosen)) + log(P(rejected)) × beta
    public void TrainDpoStep(double[] chosenInput, double[] rejectedInput,
        int chosenLabel, int rejectedLabel, double beta = 0.1)
    {
        // Step on chosen with weight 1.0
        TrainStep(chosenInput, chosenLabel, sampleWeight: 1.0);
        // Step on rejected with a negative gradient
        TrainStep(rejectedInput, rejectedLabel, sampleWeight: -beta);
    }

    // Forward pass: return the hidden layer and the softmax probabilities.
    private (double[] Hidden, double[] Probs) Forward(double[] input)
    {
        // Layer 1: hidden = ReLU(W1 × input)
        double[] hidden = new double[_hiddenSize];
        for (int h = 0; h < _hiddenSize; h++)
        {
            double sum = 0;
            for (int i = 0; i < _inputSize; i++)
                sum += _w1[h][i] * input[i];
            hidden[h] = Math.Max(0, sum); // ReLU
        }

        // Layer 2: logits = W2 × hidden
        double[] logits = new double[_outputSize];
        for (int o = 0; o < _outputSize; o++)
        {
            double sum = 0;
            for (int h = 0; h < _hiddenSize; h++)
                sum += _w2[o][h] * hidden[h];
            logits[o] = sum;
        }

        // Softmax
        double maxLogit = logits.Max();
        double[] probs  = logits.Select(l => Math.Exp(l - maxLogit)).ToArray();
        double   sumExp = probs.Sum();
        for (int o = 0; o < _outputSize; o++) probs[o] /= sumExp;

        return (hidden, probs);
    }

    // Backward pass: update the weights through SGD with momentum.
    private void Backward(double[] input, double[] hidden,
        double[] probs, int label, double sampleWeight)
    {
        // Output gradient: dL/dlogits = probs - one_hot(label)
        double[] dLogits = probs.ToArray();
        dLogits[label] -= 1.0;
        for (int o = 0; o < _outputSize; o++)
            dLogits[o] *= sampleWeight; // apply the example weight

        // Update W2, accumulate the gradient for hidden
        double[] dHidden = new double[_hiddenSize];
        for (int o = 0; o < _outputSize; o++)
            for (int h = 0; h < _hiddenSize; h++)
            {
                double grad = dLogits[o] * hidden[h];
                _m2[o][h]   = 0.9 * _m2[o][h] + _lr * grad;
                _w2[o][h]  -= _m2[o][h];
                dHidden[h] += dLogits[o] * _w2[o][h];
            }

        // ReLU backward
        for (int h = 0; h < _hiddenSize; h++)
            dHidden[h] *= hidden[h] > 0 ? 1.0 : 0.0;

        // Update W1
        for (int h = 0; h < _hiddenSize; h++)
            for (int i = 0; i < _inputSize; i++)
            {
                double grad = dHidden[h] * input[i];
                _m1[h][i]   = 0.9 * _m1[h][i] + _lr * grad;
                _w1[h][i]  -= _m1[h][i];
            }
    }

    private static double[][] InitWeights(int rows, int cols, double scale)
    {
        var rng = new Random(42);
        return Enumerable.Range(0, rows)
            .Select(_ => Enumerable.Range(0, cols)
                .Select(__ => (rng.NextDouble() * 2 - 1) * scale).ToArray())
            .ToArray();
    }

    private static double[][] ZeroMatrix(int rows, int cols) =>
        Enumerable.Range(0, rows)
            .Select(_ => new double[cols]).ToArray();
}
```

---

# E28v2 — ProjectAdaptor: specialization through gradient training

## The hypothesis

A model with continued training only on the files of a particular project more accurately
predicts the next predicate for the files of this project.

Expected delta: +5-15% (specialized patterns dominate).

```csharp
// E28v2ProjectAdaptor.cs
// Path: 35.ExperimentsV2/Experiments/E28v2ProjectAdaptor.cs
//
// Baseline:  ProbeNeuralNetwork trained on ALL files (generic)
// Enhanced:  ProbeNeuralNetwork with continued training on the files of one project (adapted)
// Metric:    top1_accuracy on test files of the same project
public sealed class E28v2ProjectAdaptor
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        var predPairs = ExtractPredicatePairs(allFiles); // from E17

        // Split: project A = first 60%, test = last 40%
        int split      = (int)(predPairs.Count * 0.6);
        var projectA   = predPairs.Take(split).ToList();
        var testPairs  = predPairs.Skip(split).ToList();

        // ── Baseline: Generic (all files) ───────────────────────────────
        var generic = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next) in predPairs)
            generic.TrainStep(ctx, next);

        int baseCorrect = testPairs.Count(p => generic.Predict(p.Context) == p.Next);
        double baseline = baseCorrect / (double)testPairs.Count;

        // ── Enhanced: Adapted (projectA only, fine-tune on top of generic) ─
        var adapted = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next) in predPairs)   // first the general data
            adapted.TrainStep(ctx, next);
        foreach (var (ctx, next) in projectA)    // then fine-tune
            adapted.TrainStep(ctx, next, sampleWeight: 2.0); // double weight

        int enhCorrect  = testPairs.Count(p => adapted.Predict(p.Context) == p.Next);
        double enhanced = enhCorrect / (double)testPairs.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E28v2", Tier: tier,
            BaselineValue: baseline, EnhancedValue: enhanced,
            MetricName: "top1_accuracy",
            Notes: $"project_a={projectA.Count}, test={testPairs.Count}"));
    }
}
```

**Gate B:** `enhanced > baseline` — specialization helps, does not hinder.

**Escalation rule:** if E28v2 FAILED at Tier 2 → **automatically run Tier 3**
(add `xiigen` 343 files + TypeScript + Python from ComparisonHarness) before the
final verdict is issued. A failure at Tier 3 means that K-NN is not a good proxy
for LoRA specialization — then the real test moves to subproject 14.

---

# E29v2 — DpoPairValue: DPO signal > a normal example

## The hypothesis

A pair (chosen, rejected) gives the optimizer 5-10x more information
than just one positive example. DPO loss = -log P(chosen) + β·log P(rejected).

```csharp
// E29v2DpoPairValue.cs
// Baseline:  train ProbeNN only on chosen examples
// Enhanced:  train ProbeNN on DPO pairs (chosen + rejected)
// Metric:    accuracy on the test after an equal number of steps
public sealed class E29v2DpoPairValue
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        // DPO pairs: chosen = file with the correct next predicate,
        //           rejected = file with an INCORRECT next predicate
        var (dpoPairs, testPairs) = GenerateDpoPairs(allFiles);

        // ── Baseline: chosen only (normal training) ─────────────────────
        var baseNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (chosen, _, label, _) in dpoPairs)
            baseNet.TrainStep(chosen, label);

        int baseCorrect = testPairs.Count(p => baseNet.Predict(p.Context) == p.Next);
        double baseline = baseCorrect / (double)testPairs.Count;

        // ── Enhanced: DPO pairs ─────────────────────────────────────────
        var dpoNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (chosen, rejected, chosenLabel, rejectedLabel) in dpoPairs)
            dpoNet.TrainDpoStep(chosen, rejected, chosenLabel, rejectedLabel);

        int enhCorrect  = testPairs.Count(p => dpoNet.Predict(p.Context) == p.Next);
        double enhanced = enhCorrect / (double)testPairs.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E29v2", Tier: tier,
            BaselineValue: baseline, EnhancedValue: enhanced,
            MetricName: "improvement_per_example",
            Notes: $"dpo_pairs={dpoPairs.Count}, test={testPairs.Count}"));
    }
}
```

**Gate B:** `enhanced > baseline` with the same number of training steps.

---

# E30v2 — PredicateCache: a semantic cache reduces the inference time

## The hypothesis

If two prompts have cosine_similarity > 0.95 in the E17 space,
they will get the same prediction. The cache can be used safely.

```csharp
// E30v2PredicateCache.cs
// Baseline:  ProbeNN without a cache (every request = a forward pass)
// Enhanced:  ProbeNN with a semantic cache (cosine > 0.95 = return the cached one)
// Metric:    cache_hit_rate with accuracy no worse than the baseline
public sealed class E30v2PredicateCache
{
    private readonly double _similarityThreshold;

    public E30v2PredicateCache(double threshold = 0.95)
        => _similarityThreshold = threshold;

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        var (trainPairs, testPairs) = SplitPairs(ExtractPredicatePairs(allFiles));

        var net = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next) in trainPairs)
            net.TrainStep(ctx, next);

        // ── Baseline: without a cache ───────────────────────────────────
        int baseCorrect = testPairs.Count(p => net.Predict(p.Context) == p.Next);
        double baseline = baseCorrect / (double)testPairs.Count;

        // ── Enhanced: with a semantic cache ────────────────────────────
        var cache       = new Dictionary<int, int>(); // hash(roundedVector) → prediction
        int hits        = 0;
        int enhCorrect  = 0;

        foreach (var p in testPairs)
        {
            int cacheKey = ComputeCacheKey(p.Context, _similarityThreshold);
            int prediction;

            if (cache.TryGetValue(cacheKey, out int cached))
            {
                prediction = cached;
                hits++;
            }
            else
            {
                prediction = net.Predict(p.Context);
                cache[cacheKey] = prediction;
            }

            if (prediction == p.Next) enhCorrect++;
        }

        double enhanced  = enhCorrect / (double)testPairs.Count;
        double hitRate   = hits / (double)testPairs.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E30v2", Tier: tier,
            BaselineValue: baseline, EnhancedValue: enhanced,
            MetricName: "cache_hit_rate",
            Notes: $"hit_rate={hitRate:P1}, " +
                   $"accuracy_delta={enhanced - baseline:+0.3;-0.3}"));
    }

    // Round the vector to the given precision = the cache key.
    private static int ComputeCacheKey(double[] vec, double threshold)
    {
        double bucketSize = 1.0 - threshold; // 0.05 for threshold=0.95
        var rounded = vec.Select(v => (int)(v / bucketSize));
        return rounded.Aggregate(HashCode.Combine);
    }
}
```

**Gate B:** `hit_rate > 15%` with `accuracy_delta >= -0.01` (the cache does not spoil the quality).

---

# E31v2 — ContinuousLoop: feedback improves the model

## The hypothesis

Routing the feedback by domain gives a measurable learning_slope
(accuracy grows with every round of feedback).

```csharp
// E31v2ContinuousLoop.cs
// Baseline:  accuracy without feedback (static model)
// Enhanced:  accuracy after 5 rounds of domain-routed feedback
// Metric:    learning_slope (delta accuracy per round)
public sealed class E31v2ContinuousLoop
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        var allPairs = ExtractPredicatePairs(allFiles);
        var (initTrain, rounds) = SplitIntoRounds(allPairs, numRounds: 5);

        // ── Baseline: train once, do not update ──────────────────────────
        var staticNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next) in initTrain)
            staticNet.TrainStep(ctx, next);

        double staticAccuracy = Evaluate(staticNet, rounds.Last());

        // ── Enhanced: feedback loops ─────────────────────────────────────
        var adaptNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next) in initTrain)
            adaptNet.TrainStep(ctx, next);

        var roundAccuracies = new List<double>();
        foreach (var round in rounds)
        {
            // Simulate feedback: examples that the model predicted wrongly
            // get an additional training step (increased weight)
            foreach (var (ctx, next) in round)
            {
                if (adaptNet.Predict(ctx) != next)
                    adaptNet.TrainStep(ctx, next, sampleWeight: 3.0); // apply the correction
            }
            roundAccuracies.Add(Evaluate(adaptNet, round));
        }

        // learning_slope = average gain per round
        double slope = ComputeSlope(roundAccuracies);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E31v2", Tier: tier,
            BaselineValue: staticAccuracy,
            EnhancedValue: roundAccuracies.Last(),
            MetricName: "learning_slope",
            Notes: $"slope={slope:+0.4;-0.4}_per_round, " +
                   $"rounds={string.Join(",", roundAccuracies.Select(a => a.ToString("P1")))}"));
    }

    private static double ComputeSlope(IReadOnlyList<double> accuracies)
    {
        if (accuracies.Count < 2) return 0;
        return (accuracies.Last() - accuracies.First()) / (accuracies.Count - 1);
    }
}
```

**Gate B:** `learning_slope > 0` — every round of feedback helps.

---

# E44v2 — DatasetWeighter: weight × 10 on security

## The hypothesis

`loss × 10` on security examples increases security-accuracy
without loss of overall accuracy (recency bias compensates for the data imbalance).

```csharp
// E44v2DatasetWeighter.cs
// Baseline:  train ProbeNN, all examples weight=1.0
// Enhanced:  train ProbeNN, security examples weight=10.0
// Metric:    weighted_f1 (security recall × 2, overall accuracy × 1)
public sealed class E44v2DatasetWeighter
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        var (trainPairs, testPairs) = SplitWeighted(allFiles);

        // ── Baseline: equal weights ─────────────────────────────────────
        var baseNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next, _) in trainPairs)
            baseNet.TrainStep(ctx, next, sampleWeight: 1.0);

        double baseSecurityF1 = EvaluateSecurityF1(baseNet, testPairs);
        double baseOverall    = EvaluateOverall(baseNet, testPairs);

        // ── Enhanced: security weight × 10 ─────────────────────────────
        var wgtNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next, isSecurity) in trainPairs)
            wgtNet.TrainStep(ctx, next, sampleWeight: isSecurity ? 10.0 : 1.0);

        double enhSecurityF1 = EvaluateSecurityF1(wgtNet, testPairs);
        double enhOverall    = EvaluateOverall(wgtNet, testPairs);

        // weighted_f1 = security_f1 × 2 + overall × 1 (security matters more)
        double baseWeighted = baseSecurityF1 * 2 + baseOverall;
        double enhWeighted  = enhSecurityF1  * 2 + enhOverall;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E44v2", Tier: tier,
            BaselineValue: baseWeighted, EnhancedValue: enhWeighted,
            MetricName: "weighted_f1",
            Notes: $"security: {baseSecurityF1:P1}→{enhSecurityF1:P1}, " +
                   $"overall: {baseOverall:P1}→{enhOverall:P1}"));
    }
}
```

**Gate B:** `security_f1 enhanced > security_f1 baseline` with `overall_accuracy delta >= -0.02`.

---

# E45v2 — CurriculumOrganizer: security last

## The hypothesis

Neural networks have a recency bias: the last examples have a stronger influence.
Security examples last = strengthening without changing the weights.

```csharp
// E45v2CurriculumOrganizer.cs
// Baseline:  random order (security examples evenly distributed)
// Enhanced:  curriculum: first CODE_Q/BUG/PLAN, then security LAST
// Metric:    final_security_accuracy (accuracy on the security tests)
public sealed class E45v2CurriculumOrganizer
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles, int tier = 1)
    {
        var (allTrain, testPairs) = SplitCurriculum(allFiles);

        // ── Baseline: random order ──────────────────────────────────────
        var shuffled = allTrain.OrderBy(_ => HashCode.Combine(_.Context)).ToList();
        var baseNet  = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next, _) in shuffled)
            baseNet.TrainStep(ctx, next);

        double baseSecAcc = EvaluateSecurityAccuracy(baseNet, testPairs);

        // ── Enhanced: curriculum (security last) ────────────────────────
        var nonSecurity = allTrain.Where(p => !p.IsSecurity).ToList();
        var security    = allTrain.Where(p => p.IsSecurity).ToList();

        var curriculum = nonSecurity.Concat(security).ToList(); // security LAST

        var currNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 12);
        foreach (var (ctx, next, _) in curriculum)
            currNet.TrainStep(ctx, next);

        double enhSecAcc = EvaluateSecurityAccuracy(currNet, testPairs);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E45v2", Tier: tier,
            BaselineValue: baseSecAcc, EnhancedValue: enhSecAcc,
            MetricName: "final_security_accuracy",
            Notes: $"security_train={security.Count}, " +
                   $"non_security_train={nonSecurity.Count}"));
    }
}
```

**Gate B:** `enhanced > baseline` — the curriculum order helps for a rare domain.

---

## Add all v2 experiments to the Dispatcher

```csharp
// ExperimentDispatcher: add the ProbeNeuralNetwork experiments
new E28v2ProjectAdaptor().Run(allFiles, tier),
new E29v2DpoPairValue().Run(allFiles, tier),
new E30v2PredicateCache().Run(allFiles, tier),
new E31v2ContinuousLoop().Run(allFiles, tier),
new E44v2DatasetWeighter().Run(allFiles, tier),
new E45v2CurriculumOrganizer().Run(allFiles, tier),
```

---

## Expected results

| Experiment | Expected delta | Why |
|---|---|---|
| E28v2 | +5-15% | specialized patterns of the project dominate |
| E29v2 | +10-20% | DPO gives information about what NOT to predict |
| E30v2 | hit_rate > 15%, accuracy delta ≥ -1% | developers repeat similar requests |
| E31v2 | slope > 0 | every round of feedback shifts the weights in the right direction |
| E44v2 | security_f1 +10-30%, overall delta ≥ -2% | 50 × 10 = 500 effective examples |
| E45v2 | security_acc +5-15% | recency bias confirmed by neural networks |

**Time:** 3-4 days (ProbeNeuralNetwork infrastructure + 6 experiments).
