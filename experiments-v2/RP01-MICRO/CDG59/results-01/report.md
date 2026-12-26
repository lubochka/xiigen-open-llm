# Experiment 135: both named hypotheses about the structure are dead, and the difference is created entirely in the last sixty lessons of the repair

25 October 2026. The node CDG59, the run `results-01`. The card
[COLLISION-REPAIR-GAP-LENGTH-STRUCTURE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-GAP-LENGTH-STRUCTURE-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed. The main prediction is refuted in both parts.**
The third rival came true, exactly the reverse picture: the length that is not a multiple of five went deep down, and
the third odd five lay exactly on the straight line. This closes **both** hypotheses that the thread
could propose about the form of the non-smoothness, and at the same time opens something more useful.

## What was checked

Experiment 134 refuted the smoothness of the full-rate series and noticed that the round tens lie on
a straight line and both odd fives below it. It honestly marked this as an observation over six
points and assigned a direct check: one more odd five (35) and a length that is not a multiple of five
(23). The straight line through the tens, `0,21936 − 0,004762 × длина` (0.21936 − 0.004762 × the length), gives for them +0.052690 and +0.109834.

The only factor is the length of the interval; both arms are at the full rate of the thread.

## The four built-in checks: all agreed

1. **Lessons 1–65 of the arm "thirty five"** matched bit for bit with the arm "fifteen" of experiment 134:
   **910 values compared, zero divergences**.
2. **Lessons 1–77 of the arm "twenty three"** matched bit for bit with the same arm of experiment 134:
   **1078 values, zero divergences**.
3. **Lessons 1–65 of both new arms** matched each other: **910 values, zero divergences**.
4. **The composition by labels is exact:** 65 / 10 / 35 in the first arm and 77 / 10 / 23 in the second, 230
   lessons each; there are **zero** labels of a slowed interval in both.

The checks are strong by construction: the length of the interval cannot influence the lessons that go before it.

## The main result

| Length | Final `Sign` | Straight line | Deviation | |
|---:|---:|---:|---:|---|
| 10 | +0.171740 | +0.171740 | +0.000000 | the straight line is built through this point |
| 15 | +0.081717 | +0.147930 | **−0.066213** | below |
| 20 | +0.128518 | +0.124120 | +0.004398 | on the straight line |
| **23** | **−0.022663** | +0.109834 | **−0.132497** | **below, new** |
| 25 | −0.026379 | +0.100310 | **−0.126689** | below |
| 30 | +0.078592 | +0.076500 | +0.002092 | on the straight line |
| **35** | **+0.056130** | +0.052690 | **+0.003440** | **on the straight line, new** |
| 40 | +0.028889 | +0.028880 | +0.000009 | the straight line is built through this point |

**Neither part of the main prediction came true:**

1. the length 35 was supposed to go more than 0.05 below the straight line: **no**, it deviates by
   +0.003440, that is, it lies on the straight line;
2. the length 23 was supposed to lie within 0.03 of the straight line: **no**, it is 0.132497 lower.

**The third rival came true** ("the reverse picture"). The first (both points are lower) is refuted. The second
(being a multiple of five has nothing to do with it) came true partly and is included in the third. The fourth (the instrument is broken)
is refuted: all the checks are clean.

The count of the thread by the main predictions: experiment 131, zero of five; 132, refuted; 133,
came true; 134, refuted; 135, refuted. One hit of five.

## Both hypotheses about the structure are closed

**"The cause is being a multiple of five" is refuted directly.** Thirty five is a multiple of five and lies on the straight line
with a deviation of 0.0034. If being a multiple worked, this point would have had to go down.

**"The special ones are the round tens" is refuted by the same number.** Thirty five is not a ten, but it
lies on the straight line no worse than the tens.

**No arithmetic rule is left.** Below the straight line lie the lengths 15, 23 and 25; on
the straight line 10, 20, 30, 35 and 40. Inside the segment 15…25 three points of four went down, but
twenty, which stands exactly in the middle of this segment, lies on the straight line best of all (+0.0044).
There is no period, no remainder of a division, no boundary of a segment.

**How tight the straight line itself is.** The straight line is built through two points, 10 and 40, therefore their
zero deviation is not evidence. The evidence is the six other points.
Of them three (20, 30, 35) lie within a band of 0.0044 of a straight line built through two other points,
and this is very tight. And three (15, 23, 25) deviate by 0.066…0.132. That is, the dependence is not "noisy":
it consists of a tight straight line and three deep collapses.

## What turned out to be more important: the collapse is created in the repair and not in the breakage

This is the main thing the run gave beyond the card. The four full-rate arms have curves
lesson by lesson, and they can be divided into three stretches: 110 lessons before the window, 60 lessons of the window of the breakage
(lessons 111–170) and 60 lessons of the repair (lessons 171–230).

| Length | `Sign` at the entry into the window (110) | `Sign` at the entry into the repair (170) | Final (230) | Over the window | **Over the repair** |
|---:|---:|---:|---:|---:|---:|
| 15 | −0,263101 | −0,081013 | +0,081717 | +0,182088 | **+0,162730** |
| 23 | −0,153537 | −0,065312 | −0,022663 | +0,088225 | **+0,042648** |
| 25 | −0,110255 | −0,050742 | −0,026379 | +0,059513 | **+0,024363** |
| 35 | −0,162741 | −0,085993 | +0,056130 | +0,076748 | **+0,142122** |

Compare the two arms of this run. At the entry into the window they are almost indistinguishable: −0.153537 and
−0.162741, a difference of 0.009. At the entry into the repair they stand side by side too: −0.065312 and −0.085993, a difference of
0.021, and it is **the arm "twenty three" that stands better**. But they finish at a distance of 0.079 from each
other, and the better one is the arm "thirty five".

The whole difference is created in the last sixty lessons: a rise over the repair of +0.042648 against
+0.142122, that is, **more than three times as much**. The same is visible in the pair 25 against 35: at the entry into
the repair twenty five stands better (−0.050742 against −0.085993), but it finishes worse
(−0.026379 against +0.056130), and again because of the rise (+0.024363 against +0.142122).

A caution: this is a comparison of arms and not a proved mechanism. But the direction is unambiguous and
is reproduced on two independent pairs: **the length of the interval does not noticeably change how much
the row is damaged; it changes how well a later repair reaches it.**

With the length 15 the picture is different: it went below the straight line not because of a weak repair (its rise of +0.162730 is
the largest of the four) but because it entered the window much lower than all the others (−0.263101 against
−0.11…−0.16). So the three points below the straight line do not have even one common mechanism.

## What is visible along the way

**The size of the trainable additions again explains nothing.** At the entry into the window the length of the exit
vector of the additions is 8.073335 with the length 35 and 7.970988 with the length 23; the length of the entry vector is
15.902129 and 15.825073; the largest value by modulus is 0.316789 and 0.302637. Here the arm with
the larger additions gave the better outcome. In experiment 134 it was the other way round: the arm with the larger additions
(7.999857) gave the worse outcome. The direction does not hold: the axis remains closed.

**The inverted sign is confirmed for the fourth time.** The advantage of the nearest outside row
Magnitude at the last lesson before the window: +0.102774 with the length 35 and +0.127625 with the length 23. The arm
that preserved the practice **worse** finished **better**. This is the same as what experiments 128 and 134 found:
the preservation of the near practice does not predict the outcome.

**The gain of the additions over the interval is proportional to its length:** +0.887433 over 35 lessons and +0.759956
over 23 lessons. The movement of the weights behaves exactly as it is set: one more confirmation that
the instrument does what is assigned.

**The repair is useful in both arms:** +0.142122 and +0.042648. There is no harmful repair here.

## What this means for the thread

The thread spent three experiments (131, 134, 135) on the question "what form does the dependence on the length
of the interval have" and got an answer that was worth getting: **there is no form, it is senseless to look for it from sparse
points, and the interesting quantity is not the length of the interval but the transferability of the repair.**

A direct check of the next step: take **one** length and change only the repair, its volume or
its material, keeping the entry into the repair the same. If the rise over the repair turns out to be controllable
with an unchanged state at lesson 170, this is the working knob. This is the assignment for the next
experiment and not a conclusion of this one.

## The limitations of this run

1. **Eight points along the length are just eight points.** Between 10 and 15, between 15 and 20, between 25 and 30,
   between 30 and 35 and between 35 and 40, as before, nothing is measured. The report does not draw a curve.
2. **The straight line is built through two points (10 and 40)**, therefore their zero deviation is not
   evidence in favour of the straight line.
3. **The conclusion about the repair rests on four arms**, of which only two pairs are comparable in
   the state at the entry into the repair. This is a strong indication and not a proved mechanism.
4. **Only one rate was checked**, the full one; nothing is carried over to a tenth.
5. **Together with the length of the interval, the number of lessons of other rows that stand before the near practice changes**,
   because the block before the window is pinned at 110 lessons.
6. **The gain is counted from different lessons:** with the length 35 the practice ends at lesson 75, with the length
   23 at lesson 87.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
9. All readings were taken with a forced feeding of the right prefix; free generation was not
   measured.
10. This is a diagnostic instrument. The product code did not change, the cards and the results of other
    experiments did not change.

## The cost of the run

The acquisition of the initial state is 60 updates, 22 right characters of 23, as in the whole thread,
2 minutes 6 seconds. Then two arms of 230 lessons each (460 training updates), 2 correcting
preference steps, 3734 measuring passes.

**The time is 59 minutes 37 seconds (from 16:11:01 to 17:10:38), with a budget of
30–50 minutes declared by the card.** This exceeds the declared band by approximately ten minutes. The card declared
an overrun of more than double the budget (over 100 minutes) a sign of a fault, therefore the run remains
valid, but the budget was named wrongly and in the next card of this thread it must be
set as 45–70 minutes.
