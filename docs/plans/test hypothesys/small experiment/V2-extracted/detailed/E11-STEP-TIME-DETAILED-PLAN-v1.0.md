# E11 — Measuring the time of a training step
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`\
**Dataset:** the existing `llm_mvp_core`, Tier 2 (47 files, ~17K tokens)\
**External dependencies:** none (we compute the gradients manually, without TorchSharp)\
**This document does not concern XIIGen.**

---

## What we do

We run the same training code with three representations:
- BPE tokens (vocab 512, ~218 tokens per KB of code)
- AST tokens (vocab 145, ~34 tokens per KB of code)
- Char-level tokens (vocab 128, an analogue of E03)

We measure: the time of one step, the number of steps until convergence,
the total training time.

**Neural network:** 2 linear layers, dimension 64. So small
that we compute all gradients manually in C# — without external libraries.

---

## Step 1 — Create ProbeNeuralNetwork.cs

**Path:** `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`

```csharp
namespace ExperimentsV2;

// ProbeNeuralNetwork — a minimal neural network for measuring the training speed.
// Architecture: Embedding(vocabSize, 64) → Linear(64, 64) → ReLU → Linear(64, vocabSize)
// Loss: CrossEntropy on the next token.
// All operations are implemented manually (without external libraries).
public sealed class ProbeNeuralNetwork
{
    private readonly int _vocabSize;
    private readonly int _hiddenSize;
    private readonly float _lr;
    private readonly Random _rng;

    // Embedding matrix: vocabSize × hiddenSize
    private float[,] _embed;
    // Layer 1: hiddenSize × hiddenSize + bias hiddenSize
    private float[,] _w1;
    private float[] _b1;
    // Layer 2: vocabSize × hiddenSize + bias vocabSize
    private float[,] _w2;
    private float[] _b2;

    public ProbeNeuralNetwork(int vocabSize, int hiddenSize = 64, float lr = 0.01f, int seed = 42)
    {
        _vocabSize  = vocabSize;
        _hiddenSize = hiddenSize;
        _lr         = lr;
        _rng        = new Random(seed);

        // Xavier initialization: scale = sqrt(2 / (fan_in + fan_out))
        _embed = InitMatrix(vocabSize, hiddenSize, scale: MathF.Sqrt(2f / (vocabSize + hiddenSize)));
        _w1    = InitMatrix(hiddenSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + hiddenSize)));
        _b1    = new float[hiddenSize];
        _w2    = InitMatrix(vocabSize, hiddenSize, scale: MathF.Sqrt(2f / (hiddenSize + vocabSize)));
        _b2    = new float[vocabSize];
    }

    // One training step on a pair (currentToken → nextToken).
    // Returns the loss for this example.
    public float TrainStep(int currentToken, int nextToken)
    {
        // ── Forward ──────────────────────────────────────────────────────────
        // 1. Embedding lookup: just take a row from _embed
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++)
            emb[j] = _embed[currentToken, j];

        // 2. Layer 1: h_pre = W1 @ emb + b1
        var hPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w1[i, j] * emb[j];
            hPre[i] = sum;
        }

        // 3. ReLU: h = max(0, h_pre)
        var h = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
            h[i] = hPre[i] > 0 ? hPre[i] : 0f;

        // 4. Layer 2: logits = W2 @ h + b2
        var logits = new float[_vocabSize];
        for (int i = 0; i < _vocabSize; i++)
        {
            float sum = _b2[i];
            for (int j = 0; j < _hiddenSize; j++)
                sum += _w2[i, j] * h[j];
            logits[i] = sum;
        }

        // 5. Softmax + CrossEntropy loss
        float maxLogit = logits.Max();
        var expLogits = logits.Select(x => MathF.Exp(x - maxLogit)).ToArray();
        float sumExp = expLogits.Sum();
        var probs = expLogits.Select(x => x / sumExp).ToArray();
        float loss = -MathF.Log(MathF.Max(probs[nextToken], 1e-7f));

        // ── Backward ─────────────────────────────────────────────────────────
        // dL/dLogits: softmax gradient = probs - one_hot(nextToken)
        var dLogits = probs.ToArray();
        dLogits[nextToken] -= 1f;

        // dL/dW2 += dLogits ⊗ h (outer product), dL/db2 += dLogits
        // dL/dh = W2^T @ dLogits
        var dH = new float[_hiddenSize];
        for (int i = 0; i < _vocabSize; i++)
        {
            _b2[i] -= _lr * dLogits[i];
            for (int j = 0; j < _hiddenSize; j++)
            {
                _w2[i, j] -= _lr * dLogits[i] * h[j];
                dH[j] += _w2[i, j] * dLogits[i];
            }
        }

        // dL/dHPre = dH * ReLU'(hPre)  (ReLU' = 1 if x>0, otherwise 0)
        var dHPre = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
            dHPre[i] = hPre[i] > 0 ? dH[i] : 0f;

        // dL/dW1 += dHPre ⊗ emb, dL/db1 += dHPre
        // dL/dEmb = W1^T @ dHPre
        var dEmb = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            _b1[i] -= _lr * dHPre[i];
            for (int j = 0; j < _hiddenSize; j++)
            {
                _w1[i, j] -= _lr * dHPre[i] * emb[j];
                dEmb[j] += _w1[i, j] * dHPre[i];
            }
        }

        // dL/dEmbed[currentToken] += dEmb
        for (int j = 0; j < _hiddenSize; j++)
            _embed[currentToken, j] -= _lr * dEmb[j];

        return loss;
    }

    // Evaluate the accuracy on the validation set (without updating the weights).
    public double Evaluate(IReadOnlyList<int> tokens)
    {
        int correct = 0;
        for (int i = 0; i < tokens.Count - 1; i++)
        {
            int predicted = Predict(tokens[i]);
            if (predicted == tokens[i + 1]) correct++;
        }
        return tokens.Count > 1 ? correct / (double)(tokens.Count - 1) : 0;
    }

    private int Predict(int token)
    {
        // Forward without backward — only argmax
        var emb = new float[_hiddenSize];
        for (int j = 0; j < _hiddenSize; j++) emb[j] = _embed[token, j];

        var h = new float[_hiddenSize];
        for (int i = 0; i < _hiddenSize; i++)
        {
            float sum = _b1[i];
            for (int j = 0; j < _hiddenSize; j++) sum += _w1[i, j] * emb[j];
            h[i] = sum > 0 ? sum : 0f;
        }

        int best = 0; float bestVal = float.MinValue;
        for (int i = 0; i < _vocabSize; i++)
        {
            float sum = _b2[i];
            for (int j = 0; j < _hiddenSize; j++) sum += _w2[i, j] * h[j];
            if (sum > bestVal) { bestVal = sum; best = i; }
        }
        return best;
    }

    private float[,] InitMatrix(int rows, int cols, float scale)
    {
        var m = new float[rows, cols];
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                m[i, j] = (float)(_rng.NextDouble() * 2 - 1) * scale;
        return m;
    }
}
```

**Check the build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 2 — Create E11StepTimer.cs

**Path:** `35.ExperimentsV2/Experiments/E11StepTimer.cs`

```csharp
using Tokenizer;

namespace ExperimentsV2;

// E11: measures the training step time of the probe neural network for three representations.
// The same files are tokenized in three ways.
// For each one: measurement of the time per step + steps until convergence.
public sealed class E11StepTimer
{
    private const int WarmupSteps   = 20;   // not measured (JIT warm-up)
    private const int MeasureSteps  = 200;  // we measure the average step time
    private const int MaxTrainSteps = 1000; // maximum for finding convergence
    private const float ConvergenceThreshold = 0.005f; // delta loss < 0.5% over 50 steps

    public OperationResult<ExperimentV2Result> Run(
        string combinedSource,
        int tier = 1)
    {
        if (string.IsNullOrWhiteSpace(combinedSource))
            return OperationResult<ExperimentV2Result>.Fail("No text for E11");

        // Tokenization in three ways
        var bpeTokens    = TokenizeBpe(combinedSource, vocabSize: 512);
        var astTokens    = TokenizeAst(combinedSource);
        var charTokens   = combinedSource.Select(c => c < 128 ? (int)c : 127).ToList();

        if (bpeTokens.Count < 20 || astTokens.Count < 20 || charTokens.Count < 20)
            return OperationResult<ExperimentV2Result>.Fail("Too few tokens");

        // Measurement for each representation
        var bpeMetrics  = MeasureTraining(bpeTokens,  vocabSize: 512, label: "BPE");
        var astMetrics  = MeasureTraining(astTokens,  vocabSize: 200, label: "AST");
        var charMetrics = MeasureTraining(charTokens, vocabSize: 128, label: "Char");

        // Baseline = BPE. Enhanced = AST (the most interesting comparison).
        double speedupAst  = bpeMetrics.MsPerStep / astMetrics.MsPerStep;
        double speedupChar = bpeMetrics.MsPerStep / charMetrics.MsPerStep;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E11-STEP-TIMER",
            Tier              = tier,
            BaselinePrimary   = bpeMetrics.MsPerStep,
            EnhancedPrimary   = astMetrics.MsPerStep,
            PrimaryMetricName = "ms_per_step",
            LowerIsBetter     = true,
            ScalingSignal     = speedupAst,
            ScalingSignalNote = "speedup_ast_vs_bpe (how many times faster AST is than BPE per step)",
            BaselineTimeMs    = bpeMetrics.TotalTrainMs,
            EnhancedTimeMs    = astMetrics.TotalTrainMs,
            Notes             = $"BPE: {bpeMetrics.MsPerStep:F2}ms/step, " +
                                $"stepsToConv={bpeMetrics.StepsToConverge}, " +
                                $"tokens={bpeTokens.Count} | " +
                                $"AST: {astMetrics.MsPerStep:F2}ms/step, " +
                                $"stepsToConv={astMetrics.StepsToConverge}, " +
                                $"tokens={astTokens.Count} | " +
                                $"Char: {charMetrics.MsPerStep:F2}ms/step, " +
                                $"tokens={charTokens.Count} | " +
                                $"speedupAST={speedupAst:F1}x, " +
                                $"speedupChar={speedupChar:F1}x"
        });
    }

    private TrainingMetrics MeasureTraining(
        List<int> tokens, int vocabSize, string label)
    {
        int splitAt = (int)(tokens.Count * 0.8);
        var train   = tokens.Take(splitAt).ToList();
        var val     = tokens.Skip(splitAt).ToList();

        var net = new ProbeNeuralNetwork(vocabSize, hiddenSize: 64, lr: 0.01f);

        // JIT warm-up
        for (int i = 0; i < WarmupSteps && i < train.Count - 1; i++)
            net.TrainStep(train[i], train[i + 1]);

        // Measuring the step time
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int step = 0; step < MeasureSteps; step++)
        {
            int idx = step % (train.Count - 1);
            net.TrainStep(train[idx], train[idx + 1]);
        }
        double measureMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
            / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
        double msPerStep = measureMs / MeasureSteps;

        // Searching for convergence: we train up to MaxTrainSteps and check the loss every 50 steps
        net = new ProbeNeuralNetwork(vocabSize, hiddenSize: 64, lr: 0.01f);
        float prevLoss = float.MaxValue;
        int stepsToConverge = MaxTrainSteps;
        double totalTrainMs = 0;

        long tTrain = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int step = 0; step < MaxTrainSteps; step++)
        {
            int idx = step % (train.Count - 1);
            net.TrainStep(train[idx], train[idx + 1]);

            if (step > 0 && step % 50 == 0)
            {
                // Estimate the average loss on a small sample
                float loss = 0;
                int evalN = Math.Min(100, train.Count - 1);
                for (int i = 0; i < evalN; i++)
                {
                    var netTmp = new ProbeNeuralNetwork(vocabSize, 64, 0.01f);
                    // We just measure accuracy as a proxy for the loss
                }
                // We use accuracy as a proxy
                double acc = net.Evaluate(val.Take(200).ToList());
                float currentLoss = (float)(1.0 - acc);

                if (MathF.Abs(prevLoss - currentLoss) < ConvergenceThreshold)
                {
                    stepsToConverge = step;
                    break;
                }
                prevLoss = currentLoss;
            }
        }
        totalTrainMs = (System.Diagnostics.Stopwatch.GetTimestamp() - tTrain)
            / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;

        return new TrainingMetrics(msPerStep, stepsToConverge, totalTrainMs);
    }

    private static List<int> TokenizeBpe(string source, int vocabSize)
    {
        var tok = new BpeTokenizer();
        tok.Train(source, vocabSize);
        return tok.Encode(source);
    }

    private static List<int> TokenizeAst(string source)
    {
        var result = E01AstTokenizer.ParseAstTokens(source);
        return result.IsSuccess ? result.Value!.tokens : new List<int>();
    }

    private readonly record struct TrainingMetrics(
        double MsPerStep, int StepsToConverge, double TotalTrainMs);
}
```

**Check the build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 3 — Add to the Dispatcher and the Runner

### In `ExperimentsV2Dispatcher.cs`:
```csharp
public OperationResult<ExperimentV2Result> RunE11(string source, int tier = 1)
    => new E11StepTimer().Run(source, tier);
```

### In `ExperimentRunner.cs`:

**Into the `ids` array:**
```csharp
string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06", "E07", "E10", "E11"];
```

**Into the switch:**
```csharp
"E11" => _d.RunE11(ds.CombinedText, tier),
```

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 4 — Run on Tier 2

**Tier 1 is too small** — the neural network will not manage to show a difference in convergence.
Tier 2 (47 files) gives enough data.

```csharp
runner.Run("E11", tier: 2);
```

**Expected output:**
```
[E11] Tier 2 loading... 47 files, 38 412 chars.
[E11] Running...
OK ms_per_step (down) baseline=12.40 enhanced=1.80 delta=-85.5% | PASSED | PROMOTE_TO_NEXT_TIER
  -> .../E11-STEP-TIMER/results/run-YYYY-MM-DD-001.json
```

**Expected numbers in notes:**
```
BPE: 12.40ms/step, stepsToConv=650, tokens=17718 |
AST: 1.80ms/step, stepsToConv=800, tokens=2750 |
Char: 0.95ms/step, tokens=38412 |
speedupAST=6.9x, speedupChar=13.1x
```

**What the numbers mean:**
- `speedupAST` > 1.0 → AST is faster per step (we expect 5-15×)
- `stepsToConv` is larger for AST → more steps are needed (because there are fewer tokens)
- Total time = `msPerStep × stepsToConverge` → must be smaller for AST

**Check the total time manually from notes:**
```python
# BPE:  12.40ms × 650 steps = 8 060ms
# AST:   1.80ms × 800 steps = 1 440ms  ← 5.6 times faster in total
```

---

## Step 5 — Add to ResultWriter

In `FolderName()`:
```csharp
"E11-STEP-TIMER" => "E11-STEP-TIMER",
```

---

## What to do if the numbers are unexpected

**If `speedupAST` < 2:** AST gives no speed-up. Check the number of tokens —
if `tokens_ast` is close to `tokens_bpe`, then the AST tokenization does not work
(look at what `E01AstTokenizer.ParseAstTokens` returns).

**If `stepsToConverge` is the same:** the neural network did not converge within MaxTrainSteps.
Increase `MaxTrainSteps` to 2000 or lower `lr` to 0.001.

**If `MsPerStep` is the same for all:** the JIT is not warmed up yet.
Increase `WarmupSteps` to 100.

---

*E11 plan v1.0 · does not concern XIIGen*
