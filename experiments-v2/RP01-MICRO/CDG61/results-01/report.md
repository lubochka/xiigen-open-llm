# Experiment 137: the first working knob is found: the same repair, spread over lessons of other rows, wins on all three rows at once

25 October 2026. The node CDG61, the run `results-01`. The card
[COLLISION-REPAIR-MASSED-VERSUS-SPACED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-MASSED-VERSUS-SPACED-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed. The main prediction is formally refuted: of its three
parts two came true, the third did not.** The substantive part of the prediction, that a spread
repair is transferred better, **came true**, and this is the first hit of the thread in substance over six
experiments. But the card demanded the third part as well, therefore by its own rules the prediction
is considered not fulfilled. Below it is said exactly what came true and what did not.

## What was checked

Experiment 136 closed the duration of the repair as a knob: more repair increased the lag.
The composition and the order remained. Here the order is checked, because it is the cheapest of
the possible knobs: the same number of lessons, another arrangement.

Both arms have an interval of 23 lessons (the lagging case of experiments 135 and 136), get exactly
**60 lessons of repair** and exactly **60 filler lessons of other rows** and total 290 lessons. The dense
arm puts first all the lessons of other rows and then all the repair ones in a row; the spread one alternates them one to
one. **The age of the last repair lesson is made equal:** in both arms the last lesson is
a repair one, therefore the experiment measures the arrangement and not the age.

## The four built-in checks: all agreed

1. **Lessons 1–170 of the dense arm** matched bit for bit with the arm "twenty three" of experiment 136:
   **2380 values compared, zero divergences**.
2. **Lessons 1–170 of the spread arm** matched bit for bit with the same arm: **2380 values,
   zero divergences**.
3. **Lessons 1–171 of both arms** matched each other: **2394 values, zero divergences**.
   The arms diverge, as assigned, from lesson 172.
4. **The composition of the stretch is exact:** each arm has 77 / 10 / 23 in the block before the window, 120 lessons
   of the recovery stretch, in it exactly 60 repair lessons and 60 lessons of other rows, the last lesson is a repair one,
   290 lessons in all, zero labels of a slowing down. The arrangement is visible right in the labels: in the dense arm
   the first eight lessons of the stretch are lessons of other rows in a row, in the spread one they go other row, repair, other row, repair.

## The main result: the spread repair wins

| | Dense | Spread |
|---|---:|---:|
| entry into the stretch (lesson 170) | −0.065312 | −0.065312 |
| end (lesson 290) | **−0.014668** | **+0.031890** |
| change over the stretch | +0.050644 | +0.097201 |

**The difference in favour of the spread one: +0.046557.** With an absolutely equal number of repair lessons,
an equal number of lessons of other rows and the same age of the last repair. The dense arm remained
negative, the spread one became positive.

### The count of the predictions

1. the spread one is above the dense one: **came true** (+0.031890 against −0.014668);
2. the difference is not less than 0.03: **came true** (+0.046557);
3. in the spread arm the gain over each quarter of the stretch is positive: **no**: the last
   quarter gave −0.015871 with three positive ones (+0.033417, +0.025801, +0.053853).

**The main prediction is refuted by the rule of the card** (all three parts were needed), while
both substantive parts came true. The rivals: the first (the dense one is better) is refuted, the second
(the arrangement does not decide) is refuted, the third (a gain at the price of the neighbouring row) is refuted, and
refuted in the opposite direction, see below; the fourth (the instrument is broken) is refuted.

The count of the thread by the main predictions: 131, zero of five; 132, refuted; 133, came true;
134, refuted; 135, refuted; 136, refuted; 137, refuted by the rule, but
two parts of three came true. **Strictly: one hit of seven.**

## A result larger than the main one: a dense repair breaks the neighbouring rows, a spread one heals them

The card allowed that the spread arm would win on the repaired row at the price of the neighbouring ones. It came out
exactly the other way round, and with an enormous lead.

| Row | Dense: entry → end | Spread: entry → end |
|---|---|---|
| the repaired `Sign` | −0.065312 → **−0.014668** (+0.050644) | −0.065312 → **+0.031890** (+0.097201) |
| the nearest outside `Magnitude` | +0.213147 → **−0.079470** (−0.292617) | +0.213147 → **+0.258139** (+0.044992) |
| the third row | +0.438392 → **+0.241145** (−0.197247) | +0.438392 → **+0.675209** (+0.236817) |

The dense repair led the nearest outside row **through zero**: it was right with an advantage of
+0.213147, it became wrong with an advantage of −0.079470. The third row sank by 0.197.

The spread repair, with the same number of the same lessons, **improved both**: the neighbouring one by +0.045, the third one
by +0.237.

The gap between the arms on the neighbouring row is **0.338**, on the third one **0.434**. This is seven and
nine times more than the gap on the row that the experiment was repairing. **The arrangement decides first of
all the fate of what the repair does not touch.**

The same explains the price of a long repair found by experiment 136: there too the nearest row went
through zero, and there too the repair went as a dense block.

## The third result: the training loss is not simply blind, it points in the opposite direction

| | Dense | Spread |
|---|---:|---:|
| right tokens of the answer | 22 of 23 | 22 of 23 |
| training loss at the last lesson | **0.000644** | **0.026066** |
| repaired row | −0.014668 | **+0.031890** |
| neighbouring row | −0.079470 | **+0.258139** |
| third row | +0.241145 | **+0.675209** |

The training loss of the dense arm is **forty times lower**, and on all three held-out rows it
is worse. Both last lessons are repair ones, that is, the quantities are comparable in meaning.

Experiment 136 showed that the training indicators are **blind** to this effect (identical indicators with
a different result). Here something worse is visible: they are **directed against it**. An acceptance that chooses
the variant with the smaller training loss would choose the worse variant on all three measured rows.

A reservation: this is one pair of arms and not a law. But together with experiment 136 these are already two independent
runs in which the training indicators do not reflect what the thread measures.

## Why it works: an attempt to take it apart by lessons, and why it is not convincing

In the spread arm the contribution of the lessons can be counted by type:

- a lesson of another row right after a repair one (59 cases): on average **+0.001722**, a spread from −0.005459
  to +0.014354;
- a repair lesson right after one of another row (60 cases): on average **−0.000288**, a spread from −0.003156
  to +0.011193.

The direct reading, "the lessons of other rows raise, the repair ones do not", I **do not make**. First, the averages are
small compared with the spread. Second, in the dense arm the same types of lessons behave differently:
a block of 60 lessons of other rows gave +0.016800 (+0.00028 per lesson), a block of 60 repair ones gave
+0.033844 (+0.00056 per lesson): there the repair lessons are more useful than those of other rows, that is, the sign is the reverse.

The conclusion that can be made honestly: **the contribution of a lesson is not a property of its type and depends on
what stands around it.** This agrees with everything the thread has found about the non-smoothness beginning with
experiment 131.

The quarters of the dense arm confirm this: −0.009125, +0.025925, −0.034548, +0.068392: the sign
changes three times. The spread one is more even: +0.033417, +0.025801, +0.053853, −0.015871.

## What this means for the thread

**A knob is found, and it is cheap.** No more lessons are needed, no other material is needed: it is enough
not to put the repair as one block. A gain of +0.047 on the repaired row and of +0.338 / +0.434 on those
rows that the repair did not touch at all.

**The main benefit is a protection from forgetting.** The gap on the neighbouring rows is seven to nine times larger
than on the repaired one. A dense repair is not a "slow treatment", it is **a breakage of the neighbours**.

**The next step.** Only one ratio was checked, one to one. A direct check: change
the density of the alternation (one to three, three to one) with the same number of repair lessons and find
where the gain is the largest, and also check whether the effect holds at another length of the interval.
This is the assignment for the next experiment and not a conclusion of this one.

## The limitations of this run

1. **One length of the interval, 23.** The conclusion is not carried over to other lengths without a check.
2. **One ratio of the alternation, one to one.** Other densities were not measured.
3. **One filler, another, distant row.** Another material between the repair lessons can
   behave differently.
4. **The age of the last repair lesson is made equal, the age of the last lesson of another row is not:** in
   the dense arm the lessons of other rows end at lesson 230, in the spread one at lesson 289. This is declared in
   the card in advance and remains an unchecked possible explanation of a part of the gap.
5. **The analysis by types of lessons is not convincing** and is not taken into the conclusions: the averages are small relative
   to the spread, and in the two arms the signs are opposite.
6. **One pair of arms.** The conclusion about the opposite direction of the training loss rests on one
   comparison plus an indirect confirmation by experiment 136.
7. **The four quarters of the stretch are just four points**; the form between them was not measured.
8. **Only one training rate was checked**, the full one.
9. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
10. **The row Magnitude is not a clean held-out measure**: it is trained on directly in the block before
    the window, therefore its fall in the dense arm is a forgetting of what was learned and not a spoiling of something untouched.
    The third row has no such reservation, and on it the gap is even larger.
11. All readings were taken with a forced feeding of the right prefix; free generation was not
    measured.
12. This is a diagnostic instrument. The product code did not change, the cards and the results of other
    experiments did not change.

## The cost of the run

The acquisition is 60 updates, 22 right characters of 23. Two arms of 290 lessons each (580 training
updates), 2 correcting preference steps, 4694 measuring passes.

**The time is 41 minutes 27 seconds (from 19:40:51 to 20:22:18) with a declared budget of 65–100 minutes.**
The budget is again named wrongly, this time on the generous side: after the miss of experiment 135 I widened
the band, and now the run fitted in almost twice as fast as the lower boundary. The assumption that the time is
proportional to the number of lessons was not confirmed; I did not check the cause and do not name it here.
A reference for the next card of this thread: 580 lessons of the arms = about 41 minutes, 700 lessons =
about 89 minutes, that is, the dependence on the number of lessons is nonlinear and itself requires a check,
if the budget becomes important.
