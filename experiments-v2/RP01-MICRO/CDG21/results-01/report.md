# Experiment 95: ten preference steps won back +0.073 against +0.985 for ten lessons, but the steps do not weaken, they **strengthen**, and this is the only good news for the mechanism of preferences

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the prediction was declared in advance
("the affected row will stay at about −0.42…−0.35") and came true: **−0.4031**.

The raw files: [the summary](n63c-probe.json),
[ten lessons](A_ten_lessons/dose-curve.json),
[ten preference steps](B_ten_dpo_steps/dose-curve.json),
[the readings of all ten steps](B_ten_dpo_steps/recovery-dpo.json), [the work log](progress.log),
the card: [COLLISION-TEN-DPO-STEPS-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-TEN-DPO-STEPS-01.md).

## Both built-in checks are passed

All hundred lessons of arm A matched the arm "the recovery by lessons" of experiment 94 **byte for byte over
all eleven fields**. The first ninety lessons of arms A and B matched each other, zero
divergences. The twenty-fourth exact reproduction in a row.

## The answer with an equal number of applications

| Row | Reference | A: 10 lessons | B: 10 preference steps |
|---|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | **+0.5087** | **−0.4031** |
| near | +0.1723 | +0.0171 | −0.1059 |
| middle | +0.3243 | +0.0440 | +0.2925 |
| far | −0.2692 | −0.3367 | −0.3228 |
| **the sum of the set** | **+1.0630** | **+0.2331** | **−0.5392** |

From the common bottom of −0.4759:

| Way | Won back over ten applications |
|---|---:|
| lessons | **+0.9846** |
| preference steps | **+0.0728** |

**A difference of thirteen and a half times with an equal number of applications.** Experiment 94 gave
two hundred times, but one step was compared with ten lessons there; now the weakness of the mechanism
is measured honestly, and it is much smaller but stays decisive.

## Unexpected: the steps do not weaken, they strengthen

| Step | The advantage after the step | Gain | The advantage of the rewards |
|---:|---:|---:|---:|
| 2 | −0,4709 | **+0,0050** | −1,6188 |
| 3 | −0,4648 | +0,0060 | −1,6073 |
| 5 | −0,4512 | +0,0070 | −1,5782 |
| 7 | −0,4361 | +0,0077 | −1,5451 |
| 9 | −0,4200 | +0,0082 | −1,5091 |
| 11 | −0,4031 | **+0,0085** | −1,4711 |

The gain grows **monotonically, by 70 % from the first step to the tenth**. The sum over ten steps is
**+0.0728** against +0.0500, which a simple addition of ten single ones would give, 46 %
more than linear.

I supposed the opposite: that the steps would weaken as they come closer. They strengthen.

**A probable explanation is the acceleration of the optimizer.** All ten steps pull in one direction, and
the accumulated moments grow. This is **an interpretation and not a measurement**: the advantage of the rewards over the same
ten steps moved in the opposite direction (from −1.619 to −1.471), and so the
multiplier of the preference gradient itself slightly **decreased**. The strengthening does not come from it.

## How many steps would be needed

If the gain reaches a plateau of about 0.0085–0.010 per step, then from −0.4031 to +0.5087
about **a hundred steps** are needed, an order of magnitude more applications than lessons. This is **a rough
estimate from the tail of the measured curve** and not a measurement: the gains still grow, and the curve was not
measured that far.

## What follows from here for the product

1. **The gap between the means is smaller than it seemed after experiment 94 but stays decisive:**
   13.5 times with an equal number of applications instead of two hundred.
2. **The preference steps accelerate** and do not fade. A series of steps is worth noticeably more than
   the sum of single ones, by 46 % in this measurement. So when this means is estimated,
   the effect of one step must not be multiplied by their number.
3. **To catch up with ten lessons, about a hundred preference steps are needed** with the present
   settings. This is a question of aligning the learning rates and not of choosing a mechanism.
4. **For a quick recovery after an incident the lessons stay the only practical
   means** of the two checked.

## The limits

1. **One run per arm.**
2. **The comparison is equal in the number of applications but not in cost**: a preference step computes
   the reference model too. Nor in the learning rate: the lessons go at `3e-3`, the preferences at `1e-5`.
3. **The learning rate of the preferences was not equalized**, and it cannot be equalized here:
   `CreateForProjectLora` hard-codes `DefaultLearningRate`, there is no overload with
   a rate, the constructor with a rate is private, and the rules of the thread
   forbid editing the common product code. The question "a weakness from the rate or from the mechanism" stays **open** and
   requires either a separate decision of Luba about an edit of the code or another approach.
4. **The estimate "about a hundred steps" is an estimate from the tail** and not a measurement.
5. **The explanation through the acceleration of the optimizer is an interpretation** and not a measurement.
6. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 12 preference
steps, 190 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 96: the finding of this report, "the steps do not
> weaken, they strengthen", **is true only for the first fifteen steps**. Experiment 96 measured
> the curve up to fifty steps: the gain grows to **+0.0087 at the fifteenth step**, then
> **falls** and settles at **+0.0065**, that is below the value of +0.0085 by which I
> judged here. The right wording: the preference steps have a short **warm-up**
> of about fifteen steps and not a constant acceleration. The estimate "about a hundred steps" from this
> report turned out optimistic too: from the measured plateau **about 145** are needed. Meanwhile
> the ratio "one lesson ≈ 14 steps" agreed with the difference of 13.5 times measured here
> within seven per cent. The original text is kept.
