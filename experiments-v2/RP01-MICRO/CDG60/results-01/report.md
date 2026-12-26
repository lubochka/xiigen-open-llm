# Experiment 136: a longer repair does not close the lag but increases it, and the training indicators of both arms are indistinguishable while this happens

25 October 2026. The node CDG60, the run `results-01`. The card
[COLLISION-REPAIR-LENGTH-RATE-OR-CEILING-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-LENGTH-RATE-OR-CEILING-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed, including the exact check for identity. The main
prediction is refuted. The first rival came true, and more strongly than it was worded.**

The lag did not shrink and did not even remain the same: it **doubled**. This closes
the question "a rate or a ceiling" in favour of a ceiling and removes the only knob that the thread
was going to get.

## What was checked

Experiment 135 found that the length of the interval almost does not change the size of the breakage but changes the transferability
of a later repair: two arms entered the repair almost identically but diverged by 0.078793 over
sixty lessons of the repair. It remained unclear whether this is a difference of rate (then a longer repair
will close it) or of a ceiling (then it will not).

The only changed factor is **the duration of the repair: 180 lessons instead of 60**. Everything else
repeats experiment 135 character for character.

## The four built-in checks: all agreed

1. **Lessons 1–170 of the arm "thirty five"** matched bit for bit with the arm of the same name of experiment 135:
   **2380 values compared, zero divergences**.
2. **Lessons 1–170 of the arm "twenty three"** matched bit for bit with the arm of the same name of experiment 135:
   **2380 values, zero divergences**.
3. **Lessons 1–65 of both arms** matched each other: **910 values, zero divergences**.
4. **The composition by marks is exact:** 65 / 10 / 35 and 77 / 10 / 23, 350 lessons in each arm, 180
   lessons of the repair each, all with the mark `corrected`; zero marks of a slowed interval.

**The fifth check is for identity.** It follows from checks 1 and 2 that the difference between the arms at
lesson 230 is obliged to be exactly the same as in experiment 135. Measured: `0,07879269123077393`
against `0,07879269123077393` of experiment 135, a divergence of **zero down to the ninth digit**. This is the strongest
proof in the whole thread that the instrument is in order: two independent runs reproduced
one and the same number bit for bit.

## The main result: the lag grows

| Lessons of repair | Interval 35 | Interval 23 | **Difference** |
|---:|---:|---:|---:|
| 0 (the entry into the repair) | −0.085993 | −0.065312 | −0.020681 |
| 60 | +0,056130 | −0,022663 | **+0,078793** |
| 120 | +0,113938 | −0,016753 | **+0,130690** |
| 180 | +0,244398 | +0,079480 | **+0,164918** |

At the entry into the repair the lagging arm stood **better** by 0.021. After 180 lessons of repair it
lags by 0.165: the lag doubled relative to the mark of 60 lessons.

**The count of the predictions.** The main prediction was checked by three parts:

1. both arms go on growing: **came true** (+0.188268 and +0.102143 over lessons 230→350);
2. the difference at lesson 350 in the band 0.020…0.060: **no**, it is +0.164918, three times above the upper
   boundary of the band;
3. in each arm the last third of the repair gives no more than the first: **no**, in the arm "twenty
   three" the last third gave +0.096232 against +0.042648 of the first.

The main prediction is refuted. **The first rival came true** (a difference of the ceiling, a lag not
less than 0.070), and in a harsher form than it was written down: not "remained the same" but
"grew". The second rival (a difference of the rate) is refuted. The third (a long repair harms
the repaired row) is refuted by its letter, all three thirds are positive on the repaired row,
but below it is visible that there is a price after all, only not where the card looked for it. The fourth (the instrument
is broken) is refuted.

The count of the thread by the main predictions: 131, zero of five; 132, refuted; 133, came true;
134, refuted; 135, refuted; 136, refuted. **One hit of six.**

## The second result, more important than the first: the training indicators are blind to this effect

At the end of the repair both arms learned the corrected material practically to the limit and are **indistinguishable
by the training indicators**:

| | Interval 35 | Interval 23 |
|---|---:|---:|
| right tokens of the answer | 22 of 23 | 22 of 23 |
| training loss | 0.000076 | 0.000078 |
| held-out row `Sign` | **+0.244398** | **+0.079480** |

A training loss identical to the fifth digit, an identical number of right tokens, and a difference on
the held-out row of 0.165. **By the training indicators these two states cannot be told apart.**
Any acceptance that rests on the fall of the loss or on the share of right tokens would recognise both arms
as equally successful.

This is a direct practical consequence, and it is stronger than the question of the card itself: the effect that the thread
has been measuring since experiment 123 **is not visible in the training metrics at all** and shows itself only on
the held-out rows.

## The third result: the repair does not saturate, it goes in waves

The gain by the thirds of the repair:

| Third of the repair | Interval 35 | Interval 23 |
|---|---:|---:|
| the first (170→230) | +0.142122 | +0.042648 |
| the second (230→290) | +0.057808 | +0.005911 |
| the third (290→350) | +0.130460 | +0.096232 |

Not one arm saturates. In both the middle third almost stops, and the third one speeds up
again, and the form of both arms is **the same**: fast, slow, fast. The card
expected a fading curve, as with ordinary further training; there is none.

This is the third time in a row that the thread measures something finer than the previous step and finds a non-smoothness:
experiment 131 by the length of the interval at a tenth of the rate, experiments 134 and 135 by the length of the interval
at full rate, experiment 136 by the duration of the repair. The conclusion about the method is confirmed once more:
**rare points in this thread say nothing about the form between them.**

## The price of a long repair: it is not the repaired row that suffers but the neighbouring ones

The card looked for the price of a long repair on the repaired row itself and did not find it there. There is a price, but
on other rows:

| | Interval 35 | Interval 23 |
|---|---:|---:|
| the nearest outside row Magnitude, the entry into the repair | +0.091140 | +0.213147 |
| the same row at the end of 180 lessons of repair | **−0.014165** | +0.265292 |
| change | **−0.105305** | +0.052145 |
| the third row, the entry into the repair | +0.541808 | +0.438392 |
| the same row at the end | +0.381701 | +0.178589 |
| change | −0.160107 | −0.259803 |

In the arm "thirty five" the nearest outside row **passed through zero** over the long repair:
it was right with an advantage of +0.091140, it became wrong with an advantage of −0.014165. The third row
sank in both arms, more strongly in the arm "twenty three" (−0.259803).

An observation that must not be passed off as a conclusion: the arm that raised the repaired
row most of all (+0.330 over the whole repair) also dropped the nearest neighbouring one most of all (−0.105). It looks like
an exchange, but these are two points, there is no mechanism under them, and no separate experiment has been made for this so far.

## What this means for the thread

**There is no knob "teach longer".** The question "a rate or a ceiling" is closed in favour of a ceiling: over
the measured 180 lessons the lag did not shrink even once at any mark, it grew
monotonically. The gain of the lag itself slows down at the same time (+0.051897 in the second third,
+0.034228 in the third), therefore it must not be claimed that the difference will go on growing: it is measured
only up to 180 lessons.

**The next step is obliged to look for a knob in another place.** The duration of the repair is checked and
rejected. What remains is the composition of the repair (what exactly is shown to the row), the order of the lessons and
the interval between the breakage and the repair. A direct check: keep the duration of the repair
constant and change its composition. This is the assignment for the next experiment and not a conclusion of this one.

**And a separate task that this run opened:** the training indicators are blind to the effect.
Any further experiment of the thread is obliged to record the held-out rows and not the training loss.

## The limitations of this run

1. **Two lengths of the interval are two lengths.** The conclusion about the ceiling refers to the pair 23 and 35.
2. **Three marks by the duration of the repair** (60, 120, 180) are three points; the form between them is not
   measured, and the report deliberately does not draw a curve. The waviness is visible exactly because there are
   now three points and not two.
3. **It is measured only up to 180 lessons of repair.** The behaviour beyond this boundary is not checked, and
   the statement "the difference will go on growing" is not made in the report.
4. **The exchange between the repaired and the neighbouring row is an observation over two arms**, not a mechanism.
5. **One training rate is checked**, the full one.
6. **The material of the repair did not change**: only the duration is checked.
7. **The gain is counted from different lessons of the practice:** with the length 35 the practice ends at lesson 75,
   with the length 23 at lesson 87.
8. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
9. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window,
   therefore its fall in the arm "thirty five" is a forgetting of what was learned and not a spoiling of something untouched.
10. All readings were taken with a forced feeding of the right prefix; free generation was not
    measured.
11. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
    did not change.

## The cost of the run

The acquisition of the initial state is 60 updates, 22 right characters of 23. Two arms of 350
lessons each (700 training updates), 2 correcting steps of preferences, 5654 measuring
passes.

**The time is 89 minutes 3 seconds of the run itself (from 17:56:14 to 19:25:17), 94 minutes 6 seconds
together with the build.** The card declared 80–120 minutes, that is, **the run fitted into the budget**.
The widening of the band after the miss of experiment 135 turned out to be right.
