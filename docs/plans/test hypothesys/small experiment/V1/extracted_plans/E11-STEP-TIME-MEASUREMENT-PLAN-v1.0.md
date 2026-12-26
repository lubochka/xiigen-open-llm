# E11 — Measuring the training step time (BPE vs AST vs Structural)
## Experiment Plan v1.0 · LlmFromScratch.sln

**Question:** by how many training steps and by how many seconds is
training with the AST representation really faster than with BPE?

**This document does not concern XIIGen.**

---

## What is not measured now

All previous experiments measured:
- Prediction accuracy at the N-gram level ✅
- Data preparation time (Roslyn, K-Means) ✅
- Number of tokens for the same code ✅

Never measured:
- The time of one neural network training step with different representations ❌
- The number of steps to convergence ❌
- The real total training time ❌

---

## Probe neural network

For the measurement we use a minimal neural network:

```
Architecture:
  Embedding:    vocab_size × 64
  Layer 1:      Linear(64 → 64) + ReLU
  Layer 2:      Linear(64 → vocab_size)
  Loss:         CrossEntropyLoss on the next token
  Optimizer:    SGD, lr=0.01

Parameters:
  BPE variant:  vocab=512 → 512×64 + 64×64 + 64×512 = 98K parameters
  AST variant:  vocab=145 → 145×64 + 64×64 + 64×145 = 22K parameters
  Very small — so that training takes seconds, not hours
```

---

## What we measure exactly

```csharp
// StepTimer.cs — measures the time of one training step
public sealed class StepTimerResult
{
    // Time of one forward pass, ms
    public double ForwardPassMs { get; init; }

    // Time of one backward pass (gradients), ms
    public double BackwardPassMs { get; init; }

    // Time of the optimizer step (weight update), ms
    public double OptimizerStepMs { get; init; }

    // Total of one training step, ms
    public double TotalStepMs { get; init; }

    // Number of tokens in the batch
    public int BatchSizeTokens { get; init; }

    // Sequence length (context window)
    public int SequenceLength { get; init; }
}
```

**Three variants on one batch:**

| Variant | Vocab | Tokens per 1 KB of code | Seq length |
|---|---|---|---|
| BPE | 512 | ~218 | long |
| AST node types | 145 | ~34 | short (6.4× shorter) |
| AST + structural vector | 145 + extra features | ~34 | short |

Important: **the same code** in different representations.
Then the time difference reflects only the sequence length.

---

## Theoretical expectation

Attention costs `O(n²)` where n is the sequence length.
AST gives 6.4× fewer tokens:
```
BPE attention time:    n² = 218² = 47 524 operations
AST attention time:    n² = 34²  =  1 156 operations
Theoretical speed-up: 47524 / 1156 = 41×
```

The real speed-up will be smaller because of:
- Memory overhead (allocation, cache)
- Matrix multiplication is parallelized
- Small model → overhead dominates the computation

**We expect:** a 5-15× speed-up per step (not the theoretical 41×).

---

## How many steps to convergence

Key question: if each step is faster, are more steps needed?

We measure: loss on the validation set every 10 steps.
We record `steps_to_convergence` — when the loss stops falling.

```
Convergence criterion: loss does not improve by more than 0.01 over 50 steps
```

**Possible results:**

1. AST faster per step AND fewer steps needed → a clear win
2. AST faster per step, the same number of steps needed → the speed-up is proportional
3. AST faster per step, more steps needed → depends on the ratio

---

## Scaling signal

```
time_efficiency_ratio = (steps_bpe × time_per_step_bpe) /
                        (steps_ast × time_per_step_ast)

Ratio > 1.0 → AST faster in the end
Ratio = 1.0 → the same
Ratio < 1.0 → AST slower (unexpected — needs investigation)
```

---

## Full results table (what will be filled in after the launch)

| Metric | BPE | AST | Structural |
|---|---|---|---|
| Tokens / KB of code | 218 | 34 | 34 |
| Forward pass time, ms | ? | ? | ? |
| Backward pass time, ms | ? | ? | ? |
| Time of 1 step in total, ms | ? | ? | ? |
| Steps to convergence | ? | ? | ? |
| Total time, sec | ? | ? | ? |
| Final loss | ? | ? | ? |
| Speed-up × | 1.0× | ? | ? |

---

## Implementation

```csharp
// E11StepTimer.cs — runs 100 training steps of the probe neural network
// for each of the three representations, measures the exact time.

public sealed class E11StepTimer
{
    // Number of steps for the measurement
    // 100 is enough for a stable average (the first 10 are warm-up)
    private const int WarmupSteps = 10;
    private const int MeasureSteps = 100;

    public OperationResult<ExperimentV2Result> Run(
        string csharpSource,
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        // Variant 1: BPE tokens
        var bpeResult = MeasureTraining(TokenizeBpe(csharpSource), "BPE");

        // Variant 2: AST tokens
        var astResult = MeasureTraining(TokenizeAst(csharpSource), "AST");

        // Variant 3: AST + structural vector (E09 style)
        var structResult = MeasureTraining(TokenizeStructural(files), "Structural");

        return BuildResult(bpeResult, astResult, structResult, tier);
    }

    private TrainingMetrics MeasureTraining(
        IReadOnlyList<int> tokens,
        string name)
    {
        // Create the probe neural network for the vocab of these tokens
        // Run WarmupSteps (without measurement)
        // Run MeasureSteps measuring each one
        // Return the average step time + steps_to_convergence
    }
}
```

---

## Order of execution

```
1. Implement ProbeNeuralNetwork.cs (2 layers, 64 dim, forward + backward + step)
2. Write E11StepTimer.cs
3. runner.Run("E11", scale: 1)  ← Scale 1 is sufficient, a stable baseline is needed
4. Fill the table above with real numbers
5. Compute time_efficiency_ratio
6. If ratio > 2.0 → confirm in the documentation that AST speeds up training
   and use this as an argument for moving to the full neural network
```

**This experiment is critical for the business case:**
it turns the theoretical "the N-gram is more accurate" into the practical
"training will take X hours instead of Y hours".

---

*E11 plan v1.0 — step time measurement experiment · does not concern XIIGen*
