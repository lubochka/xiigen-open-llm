# Experiment 90: one bad lesson hits by −0.61, and it is "almost harmless" only because ninety-nine corrections go after it; a trained row holds the blow twice as well

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the direction is guessed, the size is not: I expected
a damage of −0.2…−0.4, it came out **−0.1745**, and this is 1.6 times and not 2–4.

The raw files: [the summary](n63c-probe.json),
[the bad lesson is first](A_bad_lesson_first/dose-curve.json),
[the bad lesson is last](B_bad_lesson_last/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-BAD-LESSON-POSITION-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-BAD-LESSON-POSITION-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm of one bad lesson of experiment 89 **byte for byte over all
eleven fields**. The nineteenth exact reproduction in a row.

## The outcome by the position: there is a difference but a small one

| Row | Reference | A: the bad lesson is first | B: the bad lesson is last | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | +0.7277 | +0.6611 | **−0.108** | **−0.175** |
| near | +0.1723 | +0.1344 | +0.1495 | −0.038 | −0.023 |
| middle | +0.3243 | +0.2823 | +0.1627 | −0.042 | −0.162 |
| far | −0.2692 | −0.3207 | −0.2793 | −0.051 | −0.010 |
| **the sum of the set** | **+1.0630** | **+0.8238** | **+0.6941** | −0.239 | −0.369 |

A bad lesson at the end of the stream is more harmful than at the beginning, **1.6 times**. I predicted 2–4 times
and the range −0.2…−0.4, a miss, although the direction is guessed.

## But the main thing is not in the outcome but in the size of the blow itself

| Arm | Before the blow | After the blow | **The size of the blow** |
|---|---:|---:|---:|
| A: the lesson is first | +0.8356 (this is the reference point) | +0.2209 | **−0.615** |
| B: the lesson is last | +0.9656 (99 lessons raised it above the reference point) | +0.6611 | **−0.305** |

**One spoiled lesson takes off 0.615 of the advantage.** This is **80 %** of what fifty
such lessons do (−0.772). The blow from one document is almost full.

Then why is the outcome in arm A only −0.108? Because ninety-nine corrections
go after the blow, and they **win back 82 %** of what was inflicted (0.507 of 0.615).

## This corrects my reading of experiment 89

In experiment 89 I wrote: "one bad document is almost harmless". **One must not say so.**
The right thing is this: **one bad document inflicts an almost full blow, and it
becomes harmless only because ninety-nine corrections have time to go after it.**

The difference is practical and large. If a model is rolled out **right** after a bad
document got in, it gets a blow of −0.615 and not −0.108. "Almost harmless" refers to
the state after long correct continued training and not to the fact of getting in.

## A trained row holds the blow twice as well

The very same lesson took 0.615 off the reference point and only 0.305 off a state raised by ninety-nine
corrections to +0.9656. **A margin accumulated by correct training works as
armour**: it halves the depth of the blow.

The 1.6 times are made up of two oppositely directed effects: at the end the row is stronger
(the blow is half as strong), but there are no corrections after the blow at all. The two effects almost cancel each
other, and a moderate difference remains.

As a by-product the limit of the training is visible too: at lessons 95–99 the advantage stood exactly at +0.9656 and did not grow:
further corrections no longer added anything.

## What follows from here for the product

1. **One bad document is a full blow and not a scratch.** −0.615 of the −0.772
   that fifty give.
2. **What decides is not the presence of the blow but the presence of continuing correct training after it.**
   Ninety-nine corrections remove 82 % of the blow.
3. **That is why rolling out right after taking data in is dangerous.** Between taking in a suspicious
   portion and the rollout either a check or sufficient correct continued training is needed.
4. **A well trained row is twice as resistant.** A margin above the reference point is not an excess but
   a protection.
5. **The freshness of the contamination matters, but more weakly than expected** (1.6 times), because
   the resistance and the absence of a repair pull in different directions.

## The limits

1. **One run per arm.**
2. **Two extreme positions are checked** and not a curve; about a bad lesson in the middle of the stream the experiment
   does not say.
3. **There is one spoiled lesson.** The case when there are several bad lessons and they stand at the end was not
   checked, and according to the saturation curve of experiment 89 it should be much worse.
4. **The advantage in arm B is measured right after the blow**, without a pause. This is deliberate: this is
   what the state looks like at the moment of the rollout.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.
