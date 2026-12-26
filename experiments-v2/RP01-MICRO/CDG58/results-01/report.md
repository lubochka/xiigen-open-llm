# Experiment 134: the non-smoothness turned out to be general: the even full-rate series was a consequence of measuring only round tens

25 October 2026. The node CDG58, the run `results-01`. The card
[COLLISION-REPAIR-FULL-SPEED-GAP-SMOOTHNESS-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-FULL-SPEED-GAP-SMOOTHNESS-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed. The main prediction is refuted in all four
parts.** The first rival came true, and this is the most severe of the declared outcomes: the non-smoothness is
a property of the instrument in general and not of the slowed interval. The even straight line on which the thread built
its reasoning was a consequence of the fact that only lengths that are multiples of ten were measured.

## What was checked

Experiment 131 proved two things: the instrument has no spread between runs, and at a tenth of the rate
the dependence of the transfer of the repair on the length of the interval is not smooth. It also named the nearest question:
the same thing at **full** rate, where the four measured points (10, 20, 30, 40) looked
almost ideally linear. The lengths 15 and 25 at full rate were never measured.

The only factor is the length of the interval; both arms go at the full rate of the thread. The difference from
experiment 131 is exactly one: the interval is not slowed down.

## The four built-in checks: all agreed

1. **Lessons 1–95 of the arm "fifteen"** matched the arm "fifteen" of experiment 131 bit for bit:
   **1330 values compared, zero divergences**.
2. **Lessons 1–85 of the arm "twenty five"** matched the arm "twenty five" of experiment 131:
   **1190 values, zero divergences**.
3. **Lessons 1–75 of both new arms** matched each other: **1050 values, zero divergences**.
4. **The composition by labels is exact:** 85 / 10 / 15 in the first arm and 75 / 10 / 25 in the second, 230
   lessons each; there are **zero** labels of a slowed interval in both arms, that is, the factor is set correctly.

Checks 1 and 2 are strong by construction: the rate of the interval cannot influence the lessons that go before
it, therefore the match proves that exactly what was declared was changed.

## The main result: the series at full rate is not smooth

| Length of the interval | Final `Sign`, full rate | Where the value comes from |
|---:|---:|---|
| 10 | +0.171740 | experiment 124 |
| **15** | **+0.081717** | **new** |
| 20 | +0.128518 | experiment 125 |
| **25** | **−0.026379** | **new** |
| 30 | +0.078592 | experiment 125 |
| 40 | +0.028889 | experiment 124 |

Both new points lie **below** the straight line between their measured neighbours: the length 15 is
**0.068412** lower (+0.081717 against +0.150129), the length 25 is **0.129934** lower (−0.026379
against +0.103555). The monotonicity of the five is broken: the series goes down, up, down, up. The steps between
neighbouring lengths: −0.090023, +0.046801, −0.154897, +0.104971. The largest step is **0.154897**,
three times as large as the declared threshold of 0.06 and more than three times as large as the largest step between
the round tens (0.049926).

## The score of the predictions

The main prediction was checked in four parts; **not one came true**:

1. the length 15 in the band +0.120…+0.180: **no**, +0.081717, below the band by 0.038;
2. the length 25 in the band +0.074…+0.134: **no**, −0.026379, below the band by 0.100;
3. the monotonicity of the five: **no**, broken twice;
4. not one step above 0.06: **no**, the largest is 0.155.

**The first rival came true:** the non-smoothness is general, the deviation of one of the points exceeded 0.1.
The other rivals: the second (a weak non-smoothness, deviations of 0.03…0.1) is refuted, one
deviation is larger than 0.1; the third (a broken monotonicity with deviations of less than 0.03) is
refuted; the fourth (the instrument is broken) is refuted, all the checks are clean.

The count of the thread by the main predictions: experiment 131, zero of five; experiment 132, refuted; experiment
133, came true; experiment 134, refuted.

## What this means for the whole thread

**The even straight line was an artefact of the step of the measurement.** The four points 10, 20, 30 and 40 really
lie almost on a straight line (the steps are −0.043222, −0.049926, −0.049703), and the thread took this for the form
of the dependence. In fact this is a series taken with a step of ten over a surface that has
a structure with a step of five. The two added points lay neither next to the straight line nor at random around
it: both went down.

**All the interpolations of the thread are now not simply unchecked: they are refuted as a method.** Experiment 131
already said that curves must not be built from sparse points, but it left a hope that this is a property
only of a slowed interval. There is no hope: at full rate it is the same.

**This does not call into question a single measured value.** The instrument is deterministic: the length 30 at
full rate was measured by four independent runs (experiments 125, 126, 127 and 128) and gave
+0.078592 in all four. What is invalid are precisely the statements about the form between the measured
points.

## The second consequence: the price of the slowing down is not a function of the length either

Now we have both rates at five lengths, and it is visible that "the price of the slowing down" behaves just as
raggedly:

| Length | Full rate | A tenth | The price of the slowing down |
|---:|---:|---:|---:|
| 10 | +0,171740 | +0,066571 | **−0,105169** |
| 15 | +0,081717 | +0,082361 | **+0,000643** |
| 20 | +0,128518 | −0,161950 | **−0,290468** |
| 25 | −0,026379 | +0,006636 | **+0,033015** |
| 30 | +0,078592 | −0,019958 | **−0,098550** |

At the lengths 15 and 25 slowing the interval down tenfold **costs nothing** (0.0006) or even
helps slightly (+0.033). At the lengths 10, 20 and 30 it costs from 0.099 to 0.290.

This narrows the conclusion of experiment 130 "one and the same slowing down costs three times as much in the middle" even more.
Experiment 131 already replaced "the middle of the range" with "a particular setting". Now more is visible: the price
of the slowing down is not simply not smooth: at two lengths out of five it is not there at all.

## An observation that must not be passed off as a conclusion

In both tables the round tens behave differently from the odd fives. At full rate
the tens (10, 20, 30, 40) lie on a straight line, and both fives (15, 25) are noticeably lower. In the price
of the slowing down the tens are expensive and the fives are free.

**This is an observation over six points, and it may be a coincidence.** Nothing in the schedule of the arms
depends on the remainder of the division of the length of the interval by ten: the block before the window is always 110 lessons,
the window always begins at lesson 110, the only difference is how many lessons of other rows stand before the near
practice (90, 85, 80, 75, 70). Therefore I call this an observation and not a mechanism.

It is checked directly: measure the length **35** at full rate (one more odd five) and
one length that is not a multiple of five, for example **17** or **23**. If 35 goes down as well, and 17 and 23
lie differently, the structure is connected with being a multiple of five. If 17 and 23 turn out to be low too, the cause lies in
the round tens themselves. This is the assignment for the next experiment and not a conclusion of this one.

## What is visible along the way

**A fast interval erases the near practice much more strongly.** The advantage of the nearest outside
row Magnitude at the entry into the window: +0.165162 and +0.110206 at full rate against +0.429217 and
+0.357124 at a tenth. This agrees with experiment 128: a cheap interval preserves the practice.

**And all the same the full rate more often gives the better outcome.** Of the five lengths the full rate is better at
three (10, 20, 30), almost the same at one (15) and worse at one (25). The inverted sign
found by experiment 128 is confirmed once more: the preservation of the practice does not predict the outcome.

**The size of the trainable additions again does not explain the outcome.** At the entry into the window the length of the exit vector
of the additions is 7.794472 with the length 15 and 7.999857 with the length 25 (full rate) against 7.256701 and
7.246241 (a tenth). The gain over the interval: +0.567558 and +0.793071 against +0.029788 and
+0.039455, exactly the difference in the movement of the weights that the tenfold rate sets. At
the same time the arm with the larger additions (25) gave the worse outcome, and at a tenth the additions of the two arms are
almost identical (a band of 0.010460), while the outcomes diverge by 0.076. The axis "the size of the additions" remains
closed.

**The rise over the repair is positive in both new arms:** +0.162730 with the length 15 and +0.024363 with
the length 25. There is no harmful repair here; the two known cases (experiments 128 and 130) remain
exceptions.

## The limitations of this run

1. **Six points along the length at full rate are just six points.** Between them, as before, nothing
   is measured, and this report deliberately does not draw a curve. Exactly such a habit was the mistake.
2. **Only one rate was checked.** The conclusion about the non-smoothness of the full-rate series is not carried over to
   intermediate rates.
3. **Together with the length of the interval, the number of lessons of other rows that stand before the near practice changes**,
   because the total length of the block before the window is pinned at 110 lessons. This limitation is common to
   all arms of the thread beginning with experiment 125.
4. **The gain is counted from different lessons:** with the length 15 the practice ends at lesson 95, with the length
   25 at lesson 85.
5. **The observation about being a multiple of five is not checked** and is not considered a conclusion in this report.
6. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128, 129, 130 and 131.
7. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
8. All readings were taken with a forced feeding of the right prefix; free generation was not
   measured.
9. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
   did not change.

## The cost of the run

The acquisition of the initial state is 60 updates (22 right characters of 23, as in the whole thread).
Then two arms of 230 lessons each, one correcting preference step per arm, 3734
measuring passes, 45 minutes (from 15:04:29 to 15:49:05). This is inside the budget of 30–50 minutes
declared by the card.
