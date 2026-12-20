# Experiment 78: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued. The calculation is made by hand by
the live code of the monitor and of the caller and not by a report of the executor. This
file was not passed to the executor.

## What is read in the live code

**The monitor of convergence** `11.DPO/DpoConvergenceMonitor.cs::ShouldStop`, lines
23-39:

```csharp
StepsTaken += _windowSteps;                       // line 25
if (_previousLoss == float.MaxValue) { _previousLoss = currentLoss; return false; }
if (MathF.Abs(_previousLoss - currentLoss) < _threshold) _stableWindowCount++;
else _stableWindowCount = 0;
_previousLoss = currentLoss;
return _stableWindowCount >= 2;
```

**The caller** `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, line 1499:

```csharp
if (step % windowSteps == 0 && monitor.ShouldStop(lastMetrics.Loss)) break;
```

## The main finding: the window does not take part in the decision about a stop

The size of the window `_windowSteps` inside `ShouldStop` is used **only** for
the increment of the counter `StepsTaken` (line 25). The decision is taken by a comparison with
the previous CALL of the monitor and not with the state W steps back. Therefore the window
influences the behaviour in exactly one way: through the condition `step % windowSteps == 0`
of the caller, that is, through the FREQUENCY of the calls of the monitor.

From here comes a general rule that is not in the passport:

**A stop by a plateau requires at least three calls of the monitor**: the first always
returns false (`_previousLoss == float.MaxValue`), the second can give
`stable = 1`, and only the third can give `stable = 2` and a stop. The calls
happen once in W steps, so **an early stop is impossible until
3·W steps are performed**. With a budget maxSteps = 5 and a window of 5, 15 steps are needed,
that is, arm B is structurally not able to stop early.

## The prediction

1. **Arm A, window 1: the monitor is called 5 times** (steps 1,2,3,4,5), and with
   the illustrative sequence of losses from the passport
   [.6931, .6929, .6927, .6926, .6925] the stop will happen **at step 3**:
   step 1 is the first call, false, it remembered .6931; step 2: |.6931−.6929| = .0002 <
   .002, stable ones 1, false; step 3: |.6929−.6927| = .0002 < .002, stable ones 2,
   **true, an exit**. The passport itself says "explains stop3", and this matches
   my calculation by the code.

2. **Arm B, window 5: the monitor is called exactly 1 time** (step 5), the only
   call returns false, because the previous loss is not recorded yet. The loop
   will end by the limit maxSteps. **5 steps, the reason of the exit is the limit and not
   a plateau.**

3. **The actual updates:** with batch 2 each StepVector gives 2 presentations
   of a pair. If A stops at 3 steps, it has 3 StepVector; B has 5.
   So A is cheaper by 2 StepVector, that is, by 4 presentations of pairs.

4. **But the "saving" of window 1 is not a detection of convergence but an artefact of the frequency
   of the calls.** Window 5 is not more cautious: it simply gets too few calls
   to accumulate two stable comparisons in a row. To call this "a larger window
   is safer" is an error. The right wording: with a window W and a budget less than
   3·W the mechanism of an early stop is switched off entirely.

5. **The counter `StepsTaken` of the monitor of the two arms will diverge from the actual number
   of steps.** In A it will equal the number of calls (3 at a stop at step 3). In B
   after the only call it will become 5, which by chance will match the actual
   5 steps. This is a coincidence and not a correctness: with a window of 5 and 10 steps the monitor
   would get 2 calls and would count 10, matching by chance too. To check and
   record both numbers separately: the actual steps and the counter of the monitor.

6. **I do not predict the signs of the answers on the examination as an improvement.** The passport directly
   says that the saved preparation proves an acquisition of the first lesson
   only. At 3-5 steps of preference training with a rate of training 1e-5 a noticeable
   change of the signs must not be expected. An honest forecast: logP(+) and logP(−) will shift
   measurably, and the rightness of the signs on the examination will remain the former one. If
   2 of 4 comes out in both arms, this is exactly as many as a constant answer gives, and
   it must not be considered a training.

7. **The decay of the weight 0.01 is now a regular one** (the passport corrected the former error of the common
   passport, where 0 and clip 1 stood). So even without a change of the loss the weights
   will be slightly drawn towards zero. This must be distinguished from a training: a shift of the weights
   by itself is not a training.

8. **The budget will agree:** not more than 5 StepVector per arm, a maximum of 10 updates
   and 20 presentations of pairs in total, 80 forward and 40 backward passes of the training;
   16 generations of one token and 16 scoring forward passes (4 on S0 and 4 on
   the final state of each arm for T1, T2, E1, E2).

## What the experiment will not prove

It will not prove that window 5 is "worse" or "better": it will show that with a budget less
than three windows an early stop does not work at all. It will not prove that the loss really
reaches a plateau: the illustrative sequence is not substituted into the run, and
the real one may decrease faster than the threshold. It will not prove a generalisation of the rule of the sign. It will not
prove a benefit for the product: this is an isolated copy. An independent checker is not
involved.

## A risk of the setting that I am obliged to name in advance

If the real loss decreases faster than the threshold 0.002, then **arm A will also
reach 5 steps**, and the passport directly says: "If A reaches 5 too, no saving
is shown". In this case the result of the experiment is not a saving but a measured fact that
on this material a plateau does not come in 5 steps. This is a lawful result, and
to fit the threshold, the material or the number of steps for the sake of a plateau appearing is FORBIDDEN.
