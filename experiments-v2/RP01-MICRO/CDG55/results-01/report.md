# Experiment 129: inside one schedule the transfer grows together with the movement of the weights and quickly saturates; but the size of the additions by itself does not determine the outcome

25 October 2026. The node CDG55, the run `results-01`. The card
`COLLISION-REPAIR-GAP-MOVEMENT-CURVE-01` was written **before** the run and did not change.
The main prediction was confirmed **completely, all six parts**, the first complete hit
after experiment 126. And the same run, together with the readings of experiment 123 that already lay on the disk,
**refuted the wider frame that the card itself proposed**.

## What was checked

Experiment 128 left a hole: with an almost zero movement of the weights in the interval the transfer of the repair collapses
(−0.082473), with the movement of thirty full-rate lessons it is +0.078592, and the best transfer of the thread,
+0.171740, stands between them. The interval was not measured at all. Two new arms put two points
into it: the same thirty lessons of the interval, the same number of their updates, the same text and the same
place; only the learning rate on them differs.

| Arm | The rate of the thirty lessons of the interval | The share of the rate of the thread |
|---|---:|---|
| A | 3e-4 | one tenth |
| B | 1e-3 | one third |

## Three built-in checks: all agreed

1. Lessons 1–80 of arm A matched bitwise the arm "the rate of the thread" of experiment 128: **1120 values,
   zero divergences**.
2. Lessons 1–80 of both new arms matched each other bitwise: **1120 values, zero
   divergences**. Lesson 81 in both arms has the label `pre-far-tail-slow`, as declared.
3. The composition of the arms according to the labels matched the declared one exactly: in every arm exactly 70 `pre-far`,
   10 `pre-near`, 30 `pre-far-tail-slow`, 15 `stale`, 15 `stale-second`, 15 `corrected-second`,
   75 `corrected`, 230 in total. Not a single `filler-far`, `pre-far-tail` or `pre-gap-own`.

## The main result: inside one schedule the movement decides

| The rate of the interval | The actual growth of the length of the output vector over the interval | The length of the output vector at the entry into the window | **The final `Sign`** | The loss of the sum of three rows that are not repaired over the window |
|---|---:|---:|---:|---:|
| 3e-5, a hundredth (experiment 128) | +0.002699 | 7.199715 | **−0.082473** | −0.902253 |
| **3e-4, a tenth (the new arm A)** | **+0.042512** | **7.239527** | **−0.019958** | **−0.643886** |
| **1e-3, a third (the new arm B)** | **+0.200218** | **7.397233** | **+0.090184** | **−0.268596** |
| 3e-3, the rate of the thread (experiments 125–128) | +0.856720 | 8.053736 | +0.078592 | +0.117636 |

Four arms of one schedule that differ in exactly one thing, the rate of the thirty lessons
of the interval. The transfer of the repair grows together with the movement of the weights: −0.082 → −0.020 → +0.090, then
stops growing: the last step, which increases the movement another fourfold (from 0.200 to 0.857), gives
nothing (+0.090 → +0.079, a difference of 0.012 with a threshold of distinguishability of 0.03). The harm that the window
of the breakage does to the three rows that are not repaired improves monotonically over the whole range and does not
saturate: −0.902 → −0.644 → −0.269 → +0.118.

That is, the movement before the breakage buys two different things at different prices. It buys the protection of the neighbouring rows from
the window all the time; the transfer of the repair to the damaged row, only up to some
limit between a third and the full rate; beyond it nothing more comes for free.

## The score of the predictions: six of six

1. The final `Sign` of arm A in the band −0.09…+0.06: **yes**, −0.019958 (the point estimate was
   −0,03).
2. The final `Sign` of arm B in the band +0.02…+0.16: **yes**, +0.090184 (the point estimate was
   +0,09).
3. Arm B is above arm A by more than 0.03: **yes**, a difference of +0.110142.
4. Both are below the measured top of +0.171740: **yes**.
5. The length of the output vector at the entry into the window: arm A in 7.21…7.38, **yes**, 7.239527; arm B in
   7.33…7.62, **yes**, 7.397233; A is strictly less than B, **yes**.
6. The advantage of the nearest outside row `Magnitude` at the entry into the window: A is above B, **yes**,
   +0.372149 against +0.324987; both are between +0.109154 and +0.428905, **yes**.

None of the four rival predictions worked: the arms do not equal the value of thirty
updates, do not equal each other, the order is not reverse, the instrument is not broken.

Additional declared expectations: the repair of the repairing row `Abs` ended in the band
+0.3655…+0.5051 with 22 characters of 23 in both arms (+0.421443 and +0.401274), the nineteenth and
the twentieth models of the thread in this band; the sum of the three rows that are not repaired is above −0.10 at the end in both
arms (+0.354649 and +0.704239) and is ordered in the same way as the final `Sign`. One expectation
missed: the advantage of `Negate` at the entry into the window in arm A came out +0.683882 with the declared
band +0.52…+0.68, a miss by 0.0039; in arm B +0.677484, inside the band.

## How this run refuted its own card

The card brought five arms of different experiments onto one axis, the length of the output vector of the additions being trained
at the entry into the window, and read them as a single hump. A check of the origin of all arms of the thread against
the raw files, performed after the run, shows that this axis is **insufficient**.

| Arm | The schedule before the window | The geometry at the entry into the window | **The final `Sign`** |
|---|---|---:|---:|
| experiment 129, arm A | 70 other-row + 10 of practice + **30 lessons of the interval at a tenth** | 15.289047 / 7.239527 / 0.269392 | **−0.019958** |
| experiment 123, arm A | 100 other-row + **10 lessons of practice last, there is no interval** | 15.306038 / 7.243100 / 0.270950 | **+0.100326** |

Three quantities of the geometry match to within 0.017 / 0.0036 / 0.0016: this is practically one and
the same point of the axis. The final levels diverge by **0.120284**, four times more than the threshold
of distinguishability. So the size of the additions being trained at the entry into the window does **not determine** the outcome: two
states of one size behave differently, and the schedule matters beyond the geometry.

This is visible directly too: with an equal size of the additions the sums of the advantages of the three rows that are not repaired at the entry into
the window are different in these arms, +0.998096 against +0.588271. The same length of a vector does not mean
the same state.

Why the card did not notice this: its table gathered only the arms **with an interval** (a tail of
10, 20, 30, 40 and a cheap tail of 30). The arm of experiment 123 without an interval, where the practice stands
last, did not get into the table, and the single-axis picture looked convincing. This is a mistake
of selection made during the preparation of the card; it is admitted here and is not corrected in the card
itself, because a card is not changed after a run.

## A correction to the references of the card

A check of the origin against the raw files clarifies two references of the card; the numbers themselves were confirmed
bitwise, only the numbers of the experiments are mistaken:

- the point "an interval of 10, the final `Sign` +0.171740" was first taken in **experiment 123** (the arm
  `B_foreign_tail_last`) and repeated in experiment 124 (the arm `A_tail_ten`); the card ascribed it to
  experiment 125;
- the point "an interval of 30, the final `Sign` +0.078592" was first taken in **experiment 125** (the arm
  `B_tail_thirty`) and repeated in experiments 126, 127 and 128; the card named only experiments 126–128.

The points "an interval of 20" (experiment 125) and "an interval of 40" (experiment 124) are named correctly.

## What this means

**The first.** Inside one schedule the harm and the benefit of the interval are measured by the movement of the weights and not
by the number of steps of the optimizer. This is confirmed directly: four arms with the same number
of updates give four different outcomes ordered by the movement.

**The second.** The connection saturates. Between a third of the rate and the full rate the transfer does not change within the threshold of
distinguishability, although the movement differs fourfold. So "tuning the interval"
is possible only in the lower part of the range; above some threshold there is nothing to regulate.

**The third.** The protection of the neighbouring rows and the transfer of the repair are not one and the same. The harm of the window improves
monotonically beyond the point of saturation of the transfer too. The two effects are worth measuring and tuning separately.

**The fourth, against the card's own frame.** A single axis "the size of the additions" does not exist: two
states of one size gave a divergence of 0.12. Therefore the quantity that survives the window
of the breakage is not found yet. The geometry of the additions correlates with the outcome inside one schedule and
loses force between schedules.

## What remains to be found out

The main question is now different from the one after experiment 128. Not "where the top lies along the size of the additions" but
**what distinguishes two states of one size**. The nearest pair for a check already exists: arm A
of experiment 129 (an interval at a tenth) and arm A of experiment 123 (there is no interval, the practice is
last). Three quantities of their geometry match and the outcome diverges. There are two differences between them:
the presence of a thirty-lesson interval after the practice and the composition of the lessons before the window (70 against
100 other-row). The next run must separate these two differences: take the schedule of experiment 123 without
an interval but with seventy other-row lessons instead of a hundred and compare it with both.

The second question is where exactly between a third and the full rate the transfer stops growing, and
whether this point matches the top along the length of the interval.

## The limitations of this run

1. **The built-in check is partial, as was declared.** Only
   lessons 1–80 of 230 had to match; they matched twice, 1120 values each time. The other 150 lessons of every arm
   are new, and a mistake of the schedule in them is not caught by this check.
2. **The movement grows more slowly than the rate.** An estimate linear in the rate promised a growth of about
   0.086 and 0.286; in fact 0.042512 and 0.200218 came out, that is about half as much and a third
   less. This was declared in advance as a risk, and the axis of the analysis was built on the actual
   geometry and not on the nominal values. This does not influence the conclusions: the order of the arms and the bands were set
   through the final level and not through the rate.
3. **A comparison of the gains is correct only inside the family.** The gain over the interval is counted
   from lesson 80, and lesson 80 is the end of the practice only for the arms with a tail of thirty. For the arms with
   a tail of 10, 20 and 40 the practice ends later, so their gains must not be put into one column with
   these four, and they are not in the table above.
4. **Not only the movement changes.** Together with the rate the whole entry into the window changes. The run
   measures the form of the dependence inside the family and not the cause.
5. **The optimizer state is common to the two trainers**, as in experiments 119 and 128.
6. **The row `Magnitude` is not a clean held-out measure**: it is trained on directly in the block
   before the window; here it was used as a measure of the preservation of the practice.
7. **One run per arm.** A difference of less than about 0.03 in the final level is not
   interpreted; therefore the saturation between a third and the full rate (0.012) is stated as
   "indistinguishable" and not as a decrease.
8. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
9. This is a diagnostic instrument. The product code was not changed, the cards of other experiments were not changed.

## The cost of the run

The acquisition of the initial trained state took 60 updates and gave 22 right characters
of the answer out of 23 without a complete match. Then two arms of 230 lessons, one correcting
preference step per arm, 3734 measuring passes, 32 minutes. The first launch was stopped
from outside at lesson 185 of arm B when the aim of the session was being reset; its incomplete readings are deleted, and
the run was performed anew from the beginning: only the readings of the full run got into the report. The readings
of both arms, the checkpoints and the passport of the experiment lie next to this report.
