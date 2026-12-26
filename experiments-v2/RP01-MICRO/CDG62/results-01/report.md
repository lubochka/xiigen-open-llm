# Experiment 138: the main prediction came true: the series by the grain size is not monotonic, the protection of the neighbours holds everywhere except the solid block, and the final value of the repaired row turned out to be an unreliable yardstick

25 October 2026. The node CDG62, the run `results-01`. The card
[COLLISION-REPAIR-INTERLEAVE-GRAIN-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-INTERLEAVE-GRAIN-01.md)
was written **before** the run and did not change.

**All the built-in checks agreed. The main prediction came true in all three parts.** This is
the second hit of the thread over eight experiments, and the first where the prediction was nontrivial and
was made before the run without a hint from the code.

But the most important conclusion of the run is not the one that was predicted. It is that **the final
value of the repaired row turned out to be an unreliable yardstick**: the fluctuations inside one arm are larger
than the difference between the arms. More about this below, separately and in detail.

## Separately: a defect of my check and not of the instrument

The first variant of the checking script printed `FAIL` for the composition of the stretch. The cause is **my
arithmetic error in the check itself**: I expected `120 / крупность × 2` (120 / grain size × 2) blocks instead of
`120 / крупность` (120 / grain size). The data of the run were right from the very beginning: 24 blocks with a grain size of five and
6 blocks with a grain size of twenty. I corrected the check and started it again; after the correction all
the checks are clean. The instrument has nothing to do with this, not one indicator changed.

## The built-in checks: all agreed

1. **Lessons 1–170 of the arm "by five"** matched bit for bit with the arm of experiment 137: **2380 values,
   zero divergences**.
2. **Lessons 1–170 of the arm "by twenty"**, the same: **2380 values, zero**.
3. **Lessons 1–175 of both new arms** matched each other (**2450 values**) and the dense arm
   of experiment 137 (**2450 values**); lessons 1–190 of the arm "by twenty" matched the same dense
   arm (**2660 values**). All have zero divergences. This proves that the new setting of the
   grain size generalises both arrangements of experiment 137 **without having changed the previous behaviour**.
4. **The composition of the stretch is exact** in all four grain sizes of the series: 60 repair lessons and 60 lessons of other rows
   each, the stretch begins with a lesson of another row and ends with a repair one, the lengths of the blocks are exactly
   1, 5, 20 and 60, the number of blocks is 120, 24, 6 and 2.

## The main result: the series is not monotonic, and both new points went out of the band

| Grain size of the block | Repaired row at the end | Where from |
|---:|---:|---|
| 1 | **+0.031890** | experiment 137 |
| **5** | **−0.085819** | **new** |
| **20** | **−0.107431** | **new** |
| 60 | **−0.014668** | experiment 137 |

Both intermediate grain sizes turned out to be **worse than both extreme ones**. The series neither falls nor grows:
it collapses in the middle.

**The count of the predictions: all three parts came true:**

1. the series is not monotonic: **yes**, the order `1 > 5 > 20 > 60` is broken;
2. at least one new point is outside the band −0.014668…+0.031890: **yes, both** went out downwards;
3. there is a protection of the neighbouring row in both new arms: **yes**, +0.334413 and +0.290911 against
   the value at the entry of +0.213147.

The rivals: the first (a monotonic series) is refuted; the second (the grain size decides almost nothing) is refuted,
the largest divergence is 0.139321; the third (a protection only with the finest alternation)
is refuted; the fourth (the instrument is broken) is refuted.

The count of the thread by the main predictions: 131, zero of five; 132, 134, 135, 136, refuted;
133, came true, but the cause was found by reading the code before the run; 137, refuted by the rule
of the card; 138, **came true completely**. **Two hits of eight.**

## A result fit for practice: any alternation saves the neighbours, a solid block does not

| Grain size | Nearest outside row | Third row |
|---:|---:|---:|
| entry into the stretch | +0.213147 | +0.438392 |
| 1 | **+0.258139** protected | **+0.675209** |
| 5 | **+0.334413** protected | **+0.647277** |
| 20 | **+0.290911** protected | **+0.473503** |
| 60 | **−0.079470** broken | **+0.241145** |

This is the cleanest result of the run. **All three grain sizes with alternation protect the neighbouring row;
only a solid block breaks it.** The threshold of grain size that the card feared does not exist in the measured
range: even a block of twenty lessons is still an "alternation" and not a "block".

On the third row the series is **monotonic**: the finer the alternation, the better the row is preserved
(+0.675, +0.647, +0.474, +0.241). This is the only smooth series that the thread has found in all this time.

The values here are large: the gap between the finest alternation and the solid block is
0.338 on the neighbouring row and 0.434 on the third one, that is, an order of magnitude more than the threshold of distinguishability of 0.03.

## Why the final value of the repaired row is an unreliable yardstick

The analysis by blocks shows that inside one arm the level moves by amounts **larger than
the whole difference between the arms**.

The arm "by twenty", the change of the repaired row over each block:

| Block | Lessons | Change |
|---|---|---:|
| other row | 171–190 | +0.003198 |
| repair | 191–210 | −0.014986 |
| other row | 211–230 | **+0.355389** |
| repair | 231–250 | −0.099189 |
| other row | 251–270 | **−0.183888** |
| repair | 271–290 | −0.102642 |

Two **other-row** blocks of one and the same kind in one and the same arm gave +0.355389 and −0.183888,
a spread of 0.539. The whole difference between the best and the worst grain size of the series is 0.139.

A direct consequence follows from this: **one value at the end of an arm characterises the grain size poorly.** If the
run had ended at lesson 270 and not 290, the arm "by twenty" would have shown +0.000488 instead of
−0.107431, and the order in the series would have become different.

This is **not a spread of the instrument**: the thread proved the bit-for-bit repeatability in experiments 131–138, and in this
run 2380, 2450 and 2660 values matched. The numbers are exact. What is unreliable is the **yardstick**: taking
one point of a trajectory that fluctuates strongly.

Therefore I consider the ranking of the grain sizes by the repaired row **unfit for conclusions**, and
the conclusions about the neighbouring and the third rows fit: there the gaps of 0.34 and 0.43 are noticeably larger than
the internal fluctuations.

The same weakens the main figure of experiment 137 as well (+0.046557 in favour of the alternation on the repaired row):
it is also smaller than the internal fluctuations. The conclusion of experiment 137 about the protection of the neighbouring rows remains in force:
it rested on the gaps of 0.338 and 0.434.

## What this means for my previous observation

In experiment 137 I noticed that the lessons of other rows raise the repaired row and the repair ones do not, and **directly
refused** to draw a conclusion from this. Now it is visible that the refusal was right:

| Grain size | The other-row blocks give | The repair blocks give |
|---:|---:|---:|
| 1 | +0,114453 | −0,017251 |
| 5 | **−0,252234** | **+0,231726** |
| 20 | +0,174698 | −0,216817 |
| 60 | +0,016800 | +0,033844 |

The sign changes from grain size to grain size. With a grain size of five the picture is **the reverse** of the one
with a grain size of one. The contribution of a lesson is not a property of its type: this is now confirmed on
four points and not on one.

## The training indicators: the third confirmation in a row

| Grain size | Training loss | Repaired row |
|---:|---:|---:|
| 1 | 0,026066 | +0,031890 |
| 5 | 0,025482 | −0,085819 |
| 20 | 0,006605 | −0,107431 |
| 60 | 0,000644 | −0,014668 |

The training loss falls **strictly monotonically** with the growth of the grain size, and the result on the held-out
rows is not monotonic at all. The number of right tokens is 22 of 23 everywhere. Experiment 136 showed that
the training indicators are blind; experiment 137, that they are directed against the result; experiment 138
shows that they are **monotonic where the result is not monotonic**, that is, they carry no information
about it at all.

## What this means for the thread

**There is a practical rule, and it is simple:** do not put the repair as one solid block. Any
alternation, by one lesson, by five or by twenty, protects the rows that the repair does not
touch. The finer, the better on the third row.

**There is a methodical rule as well, and it is more important:** in this thread the final result must not be
measured by one point of the trajectory. What is needed is either a yardstick averaged over the tail of the stretch or a measurement at several
stopping points. This is a requirement for the design of the next experiments and not for the product.

**The next step.** A direct check: take one composition of the stretch and record the repaired row at
several stopping points, in order to see the size of the fluctuations and to choose a stable yardstick. As long as
there is no such yardstick, it is senseless to build series by the repaired row. This is the assignment for the next experiment
and not a conclusion of this one.

## The limitations of this run

1. **Four points along the grain size are just four points.** Between 1 and 5, between 5 and 20 and between 20 and 60
   nothing is measured.
2. **The ranking of the grain sizes by the repaired row is unfit for conclusions**: the internal fluctuations
   (up to 0.539 between blocks of the same type of one arm) are larger than the difference between the arms (0.139).
3. **The conclusions about the neighbouring and the third rows rest on one stopping point each**, but their
   gaps (0.338 and 0.434) are noticeably larger than the internal fluctuations of the repaired row, therefore
   they are considered fit. The stability of these rows to the stopping point was not checked.
4. **One length of the interval, 23.**
5. **One filler**, another, distant row.
6. **The ratio of the number of lessons is one to one** at all four points; the share of the repair did not change.
7. **The age of the last repair lesson is made equal, the age of the last lesson of another row is not.**
8. **Only one training rate is checked**, the full one.
9. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
10. **The row Magnitude is not a clean held-out measure**: it is trained on directly in the block before
    the window, therefore its fall with a solid block is a forgetting of what was learned. The third row has no such
    reservation, and on it the series is monotonic.
11. All readings were taken with a forced feeding of the right prefix; free generation was not
    measured.
12. This is a diagnostic instrument. The product code did not change, the cards and the results of other
    experiments did not change.

## The cost of the run

The acquisition is 60 updates, 22 right characters of 23. Two arms of 290 lessons each (580 training
updates), 2 correcting preference steps, 4694 measuring passes.

**The time is 34 minutes 10 seconds (from 20:34:03 to 21:08:13) with a declared budget of 35–60 minutes.**
The run came out 50 seconds faster than the lower boundary. The way of estimating, to take a direct timing of an experiment with
the same composition of the stretch, turned out to be almost exact: experiment 137 with the same composition took 41 minutes
27 seconds, this one 34 minutes 10 seconds, a divergence of 7 minutes. For the next card with the same
composition a reasonable band is 30–50 minutes.
