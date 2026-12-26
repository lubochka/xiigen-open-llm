# Experiment 96: the acceleration of the preference steps turned out to be a warm-up: the gain reaches 0.0087 by the fifteenth step and settles at 0.0065; about 145 steps are needed and not 70–90

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: the prediction did not come true on any of three numbers, and it
was **more optimistic** than the truth.

The raw files: [the summary](n63c-probe.json),
[ten steps](A_ten_steps/dose-curve.json),
[fifty steps](B_fifty_steps/dose-curve.json),
[the readings of all fifty steps](B_fifty_steps/recovery-dpo.json), [the work log](progress.log),
the card: [COLLISION-DPO-STEPS-CURVE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DPO-STEPS-CURVE-01.md).

## The built-in check is passed, and for the first time by the steps themselves

All ninety lessons of arm A and **all its ten preference steps** matched the arm
"ten preference steps" of experiment 95 byte for byte. The twenty-fifth exact
reproduction in a row, and for the first time in the thread not lessons but preference steps are reproduced.

## The curve of the gain: this was a warm-up and not an acceleration

| Step | The advantage of the affected row | Gain |
|---:|---:|---:|
| 1 | −0,4709 | +0,0050 |
| 5 | −0,4438 | +0,0074 |
| 10 | −0,4031 | +0,0085 |
| **15** | **−0.3595** | **+0.0087, the top** |
| 20 | −0,3181 | +0,0080 |
| 30 | −0,2461 | +0,0068 |
| 40 | −0,1797 | +0,0066 |
| **50** | **−0.1138** | **+0.0065, the plateau** |

The gain grows **only for the first fifteen steps**, reaches 0.0087 and then **falls**,
settling at about **0.0065**, that is **lower** than it was at the tenth step.

## This corrects the finding of experiment 95

In experiment 95 I saw a growth of the gain over the first ten steps and wrote: "the steps do not weaken, they
strengthen". **This is true only for the first fifteen steps.** After that they weaken and
reach a plateau below the value by which I judged.

The right wording: **the preference steps have a short warm-up of about
fifteen steps, after which the gain settles at a level of about 0.0065 per step.** The acceleration is
transitional and not constant.

## My prediction was more optimistic than the truth on all three numbers

| What I predicted | Expected | Actual |
|---|---|---|
| the gain at the 50th step | 0.012…0.015 | **0.0065** |
| the sum over 50 steps | +0.45…+0.60 | **+0.3620** |
| the advantage of the affected row | +0.05…+0.20 | **−0.1138** |
| steps in total to the level of ten lessons | 70–90 | **about 145** |

Fifty steps did not bring the row even above zero. And a separate irony: my **original**
rough estimate from experiment 95, "about a hundred steps", turned out closer to the truth than the one refined
here. Both were optimistic, the refined one more so.

## The cross-check agreed

If about 145 steps are needed for the level of ten lessons, then one lesson is worth about
**14.5 steps**. Experiment 95 measured the difference in effectiveness with an equal count and received
**13.5 times**. Two independent counts agreed within seven per cent: this is a good sign
for both quantities.

## What about the set

| Row | Reference | After 50 steps | For comparison: 10 lessons |
|---|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | −0.1138 | **+0.5087** |
| near | +0.1723 | −0.1143 | +0.0171 |
| middle | +0.3243 | +0.2856 | +0.0440 |
| far | −0.2692 | −0.3175 | −0.3367 |
| **the sum of the set** | **+1.0630** | **−0.2600** | **+0.2331** |

The preference steps **spoil the outside rows too**: the near one went from +0.1723 to −0.1143.
That is, they have their own side price, not smaller than that of the lessons, although its nature was not
studied here.

## What follows from here for the product

1. **The preference steps with the default settings are not a means of recovery.**
   Fifty steps did not bring the affected row even above zero; about 145 are needed.
2. **The acceleration will not help out.** It is transitional, lasts about fifteen steps and is then replaced by
   a plateau below the peak value. One must not plan by relying on the observed speeding up.
3. **The ratio "one lesson ≈ 14 steps" is stable** and is obtained in two independent
   ways.
4. **Both means have a side price.** The preference steps spoil the outside rows
   not less than the lessons.

## The limits

1. **One run per arm.**
2. **The curve is measured up to fifty steps.** The estimate "about 145" is an extrapolation from the plateau and not
   a measurement, although the plateau is measured with confidence: the last ten steps give 0.0065–0.0066.
3. **The learning rate of the preferences is still `1e-5` against `3e-3` of the lessons**, and
   it cannot be equalized here, see the limits of experiment 95. All conclusions about "the weakness of preferences"
   refer to the present settings and not to the mechanism as such.
4. **The nature of the side harm to the outside rows from the preference steps was not studied.**
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1974 diagnostic passes, 62 preference
steps, 180 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.
