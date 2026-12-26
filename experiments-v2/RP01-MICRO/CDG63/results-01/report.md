# Experiment 139: the prediction came true, but the mending did not work, and this cancels the comparative conclusions of experiments 134–138, including my own

25 October 2026. The node CDG63, the run `results-01`. The card
[COLLISION-REPAIR-STABLE-READOUT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-STABLE-READOUT-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed, including the largest in the thread, 4060 values per
arm. The main prediction came true in all three parts.**

And nevertheless this is the hardest report of the thread: **the mending of the yardstick did not reach its goal**, and
the analysis of the cause showed that **the comparative conclusions of experiments 134–138 are not backed by the measurement**.
Among the cancelled ones are the main conclusions of my own reports 137 and 138. Below this is taken apart
completely.

## The built-in checks: all agreed

1. **Lessons 1–290 of the arm "by five"** matched bit for bit with the arm "by five" of experiment 138: **4060
   values compared, zero divergences**.
2. **Lessons 1–290 of the arm "by twenty"**, the same: **4060 values, zero**.
3. **Lessons 1–175 of both arms** matched each other: **2450 values, zero**.
4. **The composition of the stretch is exact:** 240 lessons of the recovery stretch each, 120 repair lessons and 120
   lessons of other rows each, blocks of exactly five and of twenty, the number of blocks is 48 and 12, the stretch ends with a repair
   lesson, 410 lessons in all.

### A defect of my check, for the second time in a row

The script printed `DIFFERS!` when comparing lesson 290 with the numbers of the report of experiment 138. The cause is
**my mistake in the check**: I compared the full number with a literal rounded to six digits,
taken from the text of the report, with a tolerance of one billionth. The bit-for-bit comparison of 4060 values,
which is the real check, passed cleanly; a direct comparison of the numbers confirms
a full equality (`-0.08581924438476562` in both runs). The instrument and the data have nothing to do with it.

## The main prediction came true in all three parts

1. **The spread of the previous yardstick is large:** 0.249369 with a grain size of five, **0.555212** with a grain size of twenty;
   the threshold was 0.10.
2. **The averaging reduces the spread by more than half:** 0.067594 against half of 0.249369, and
   0.254377 against half of 0.555212.
3. **The order of the arms by the previous yardstick changed:** at lesson 290 the arm "by five" stood higher
   (−0.085819 against −0.107431), at lesson 410 the arm "by twenty" is higher (−0.050965 against
   −0,069308).

The rivals: the first (the trajectory calms down by itself) is refuted; the second (the averaging does not help)
is refuted as literally worded; the third (the order is stable) is refuted; the fourth (the instrument is broken)
is refuted.

The count of the thread by the main predictions: 131, zero of five; 132, 134, 135, 136, refuted;
133, came true, but the cause was found by reading the code before the run; 137, refuted by the rule
of the card; 138, came true; 139, **came true**. **Three hits of nine.**

## But the mending did not work: the prediction came true, the goal is not reached

The second part of the prediction demanded "less than half". This is fulfilled. But **the goal was another one**:
to get a yardstick fit for comparing the arms:

| Grain size | Spread of one point | Spread of the average over 40 lessons | Difference between the arms that has to be distinguished |
|---:|---:|---:|---:|
| 5 | 0,249369 | **0,067594** | 0,021612 |
| 20 | 0,555212 | **0,254377** | 0,021612 |

With a grain size of twenty the mended yardstick still wanders by **0.254**: this is **twelve times
more** than the difference that it has to distinguish. The threshold "less than half" was chosen by me
badly: it is formally fulfilled and at the same time guarantees nothing.

A longer window helps but does not save it:

| Length of the averaging window | Spread with a grain size of 5 | Spread with a grain size of 20 |
|---:|---:|---:|
| 40 | 0,067594 | 0,254377 |
| 60 | 0,041994 | 0,130141 |
| 80 | 0,035378 | 0,125233 |
| 120 | 0,027077 | **0,104047** |

Even a window of 120 lessons, half of the whole stretch, leaves with a grain size of twenty a spread of
0.104, that is, five times more than the quantity to be distinguished. **Averaging over the cycle does not give a fit
yardstick.**

And one more thing: the order of the arms by the **mended** yardstick also changes between the stopping points: at lesson
290 "by twenty" is higher (−0.044678 against −0.045539), at lesson 410 "by five" is higher (−0.106826
against −0.207197). Both yardsticks are unfit for ranking.

## The analysis of the cause: the fluctuations are not common, each yardstick has its own

This is the main thing the run gave beyond the card. The gains of the three held-out rows over one lesson
**show almost no connection with each other**:

| Grain size | neighbouring against repaired | neighbouring against third | repaired against third |
|---:|---:|---:|---:|
| 5 | +0,018 | −0,002 | +0,070 |
| 20 | −0,108 | −0,020 | −0,037 |

No connection exceeds 0.108 by modulus. If the state of the model as a whole fluctuated, the rows
would move together. They move **separately**.

Meanwhile, the size of the step over one lesson is identical and does not depend on the type of the lesson:

| Grain size | other-row lesson | repair lesson |
|---:|---:|---:|
| 5 | 0,013532 | 0,012893 |
| 20 | 0,017983 | 0,021418 |

Each lesson, any lesson, shifts the reading by approximately 0.015 in a direction that is not
predicted either by the type of the lesson or by the behaviour of the other rows. Over a hundred-odd lessons such
a wandering easily accumulates the observed 0.25–0.56.

**The conclusion about the cause: one held-out pair is not a yardstick of an ability but one realisation
of a wandering.** This also explains why averaging over a window helps only partly: inside the window the
wandering has no return to the average.

## What this cancels, including my own conclusions

A measurement by one held-out pair does not back a single comparison where the difference is smaller than
the swing of the wandering. I check each conclusion of the thread honestly.

**Cancelled: the conclusion of experiment 138 about the protection of the neighbouring rows.** I wrote: "any alternation
protects the neighbouring row; only a solid block breaks it". On the segment 290…410:

| Grain size | "protected" of 121 stopping points | "broken" |
|---:|---:|---:|
| 5 | 88 | 33 |
| 20 | **21** | **100** |

With a grain size of twenty, one hundred stopping points out of one hundred and twenty-one give the verdict "broken".
I measured at the only point that gave "protected". The full picture over all the arms
of the thread with an interval of 23, all of them readings at one point:

| Arm | Neighbouring row | Verdict |
|---|---:|---|
| experiment 136, a repair of 180 in a row, without lessons of other rows | +0.265292 | protected |
| experiment 137, a repair of 60, a solid block | −0.079470 | broken |
| experiment 137, a repair of 60, an alternation by 1 | +0.258139 | protected |
| experiment 138, a repair of 60, blocks of 5 | +0.334413 | protected |
| experiment 138, a repair of 60, blocks of 20 | +0.290911 | protected |
| experiment 139, a repair of 120, blocks of 5 | +0.081535 | broken |
| experiment 139, a repair of 120, blocks of 20 | +0.093577 | broken |

The swing of this row over the stopping points is 0.39 with a grain size of five and 0.38 with a grain size of
twenty. It is of the same order as the whole table. **The conclusion about the protection of the neighbours is not backed.**

**Cancelled: the conclusion of experiment 138 about the training loss.** I wrote that the training loss falls
strictly monotonically with the grain size (0.026066, 0.025482, 0.006605, 0.000644), while the result is not
monotonic. But the swing of the training loss itself over the stopping points inside one arm is
**0.665** with a grain size of five and **0.780** with a grain size of twenty. The difference between the arms was
0.019. **The ranking by the training loss is not backed either.**

**Cancelled: the main figure of experiment 137** (+0.046557 in favour of the alternation) and **the series of experiments 134
and 135 by the length of the interval** (deviations of 0.066…0.132). All of them are smaller than the swing of the wandering and
were obtained from one point.

**What remains in force** is what is not a comparison of readings:

- the bit-for-bit repeatability of the instrument is an exact equality and not a comparison of numbers; it is proved
  many times, in this run by 4060, 4060 and 2450 values;
- all the built-in checks of the composition of the arms and of the schedule of the lessons;
- the conclusion of experiment 133 about the format of the measurement: it is built on exact equalities (23 of 23, 21 of 21,
  states that match byte for byte) and not on a comparison of advantages;
- the very fact that the advantages wander strongly: it is the subject of this report.

## What to do next

The cause is named exactly, and a particular mending follows from it: **measure not by one held-out
pair but by many.** If the wanderings of separate pairs are not connected with each other, and here they are not
connected, then the average over several pairs damps the wandering the more strongly, the more pairs there are, while
averaging over time inside one pair does not give this.

A direct check by the next experiment: record the same trajectory while measuring each row by several
held-out pairs, and compare the swing of the average over the pairs with the swing of one pair. This is the assignment
for the next experiment and not a conclusion of this one.

**Until then new comparative experiments are senseless**: each of them will produce a number that
will have to be cancelled just as today's ones are cancelled. This is the main practical consequence of the report.

## The limitations of this run

1. **Two grain sizes are just two grain sizes.** The behaviour of the yardstick with a grain size of one and sixty was not
   measured.
2. **The segment of the stopping points is 290…410.** The behaviour before lesson 290 as a set of stopping points was not
   analysed, although the data for this exist in the previous runs.
3. **The conclusion about the cause rests on the connection of the gains**, that is, on the fact that the rows move separately.
   This is a strong indication, but the direct check, a measurement by several pairs, is not made yet.
4. **The cancellation of the previous conclusions is based on the swing and not on a recalculation of each of them.** I do not
   claim that the previous conclusions are wrong; I claim that they are **not backed** by the available
   measurement. Which of them will survive after the yardstick is mended, a recalculation will show.
5. **One length of the interval, 23.**
6. **One learning rate is checked**, the full one.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
9. All readings were taken with a forced feeding of the right prefix; free generation was not
   measured.
10. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
    did not change.

## The cost of the run

The acquisition is 60 updates, 22 right characters of 23. Two arms of 410 lessons each (820 training
updates), 2 correcting preference steps, 6614 measuring passes.

**The time is 48 minutes 41 seconds (from 21:19:17 to 22:07:58) with a declared budget of 40–80 minutes.
The run fitted into the budget.** The wide band taken after two misses in a row turned out to be
the right decision.
