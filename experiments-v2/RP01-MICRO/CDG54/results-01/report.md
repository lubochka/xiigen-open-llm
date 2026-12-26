# Experiment 128: the foreign lessons of the interval are not only a price but also an inoculation; without their movement the window brings all neighbouring rows down

25 October 2026. The node CDG54, the run `results-01`. The card
`COLLISION-REPAIR-GAP-COST-UPDATES-OR-MOVEMENT-01` was written **before** the run and did not change.
The main prediction of the card **is refuted**, and refuted in the reverse direction: I expected
a gain, and the worst result over the whole thread came out.

## What was checked

Experiment 127 left a riddle: the window of the breakage erases the visible advantages of all four rows, but the length
of the interval between the close practice and the breakage still changes the final result by 0.14.
So a carrier of the influence exists, and it is not the advantage. A recomputation of four known arms during
the preparation of the card found the first candidate: the lengths of the vectors of the trained additions at the entry into the window
grow strictly monotonically with the length of the interval, while the advantage of the repairing row is not monotonic.

Here the text, the length and the place of the interval are fixed; only the learning rate on its
thirty lessons differs.

| Arm | An interval of 30 lessons | The number of updates | The movement of the weights |
|---|---|---:|---|
| A, the rate of the thread | the foreign row `Negate` at 3e-3 | 30 | ordinary |
| B, a hundredth of the rate | the same row at 3e-5 | 30 | about a hundred times smaller |

## Two built-in checks, both agreed

1. Arm A repeated bitwise the arm "a foreign interval" of experiment 127, which is also the long arm of experiment
   126 and the arm "a tail of thirty" of experiment 125: **230 lessons by 14 fields, 3220 values,
   zero divergences**.
2. Lessons 1–80 of both arms matched bitwise: **1120 values, zero divergences**. Lesson 81
   differs in the label exactly as declared: an ordinary lesson of the interval against a cheap one. The composition
   of the arms by the labels matched the declared one character for character.

## The cheap interval did exactly what was required of it

All four expectations about the state before the window came true. Thirty cheap lessons really
almost did not shift the model:

| Quantity at the entry into the window | Lesson 80, right after the practice | A, an ordinary interval | B, a cheap interval |
|---|---:|---:|---:|
| The advantage of the nearest outside row `Magnitude` | +0.428905 | +0.109154 | **+0.421330** |
| The advantage of the repairing row `Abs` | +0.320878 | −0.026162 | +0.337286 |
| The length of the entry vector of the additions | 15.269866 | 15.880754 | **15.269257** |
| The length of the exit vector of the additions | 7.197016 | 8.053736 | **7.199715** |
| The value of the additions largest in modulus | 0.264331 | 0.309146 | **0.264823** |

The practice is kept practically whole: the advantage of the close practice sank by 0.0076 instead of
0.3198. The geometry of the additions did not shift at all: the length of the entry vector even decreased by
0.000609. That is, the design of the experiment worked: thirty steps of the optimizer were made, almost no movement
happened.

## And still the result is the worst over the whole thread

| Quantity | A, an ordinary interval | B, a cheap interval |
|---|---:|---:|
| **The final level of the damaged row `Sign`** | **+0.078592** | **−0.082473** |
| The rise of `Sign` over sixty lessons of repair | +0.150735 | **−0.079493** |
| The final level of the repairing row `Abs` | +0.435866 (21 characters of 23) | +0.411000 (22 characters of 23) |
| The final `Magnitude` | +0.101564 | −0.075437 |
| The final `Negate` | +0.529767 | −0.168402 |

The damaged row ended the run **below zero**, that is broken, and for the first time over the whole thread
the repair of the repairing row did not raise it but **lowered** it: over sixty lessons of repair it lost
0.079. My main prediction (+0.14…+0.32, the point +0.22) missed by 0.30 and looked in
the opposite direction.

The direct repair itself did not suffer: the repairing row ended at +0.411000 with 22 characters
of the answer of 23, better by the characters than +0.435866 with 21 characters in the ordinary arm. Only
the transfer and all rows that are not repaired suffered.

## Where exactly the collapse happened: inside the window and not in the repair

A breakdown by phases, the sum of the advantages of three rows that are not repaired (`Magnitude` + `Sign` + `Negate`):

| The point of the run | A, an ordinary interval | B, a cheap interval |
|---|---:|---:|
| Lesson 80, right after the practice | +0.673302 | +0.673302 |
| Lesson 110, the entry into the window | +0.511602 | +0.829339 |
| Lesson 170, the exit from the window | +0.629238 | **−0.072914** |
| Lesson 230, the end | +0.709923 | **−0.326311** |

Arm B entered the window in a **better** state than arm A (+0.829 against +0.512) and left
the window in a catastrophically worse one. The loss over the window: 0.902 against a gain of 0.118 of the ordinary arm.
The foreign far row alone lost 0.775 over the window. The repair then returned nothing and took away
0,254.

In parallel the movement of the additions is visible. Over the window the length of the exit vector grew in arm B from
7.199715 to 8.325466, that is by 1.126, and in arm A from 8.053736 to 8.671707, that is by
0.618. Arm B entered the window "uncompressed", and the window moved it almost twice as strongly.

## What this means

Three conclusions, and the first turns over the frame of the whole thread.

**The first: thirty foreign lessons of the interval are not only a price but also an inoculation.** Before this experiment
the interval was read as a pure harm: it erases the close practice. Now it is visible that it does
two things at once. It really erases the practice, and it also stretches the trained additions
in advance, before the breakage. A model that entered the window already stretched moves less in the window and
keeps the neighbouring rows. A model that entered "fresh", right after the practice, receives in the window
an almost twice as large displacement and loses everything.

**The second: the rule of distance is two-sided.** The straight line `0,2195 − 0,00478 × длина промежутка` (0.2195 − 0.00478 × the length of the interval),
built by the intervals 10, 20, 30 and 40, gives +0.2195 when continued to zero. The measurement with
an almost zero movement gives −0.082473. So the straight line does not continue to zero: somewhere between
the zero and the ten-lesson interval lies a maximum, and the measured arms are on the far
side of it. Too little movement before the breakage is as bad as too much.

**The third: keeping the practice is not the aim.** The close practice was kept almost
ideally, an advantage of +0.421330 instead of +0.109154, and this did not help but coincided with the worst outcome.
So the mechanism of the decrease that the thread called "the forgetting of the practice" is not a forgetting
of the practice.

## The score of the predictions

Of twelve own numeric expectations nine came true. All four expectations about the state before
the window (the advantage of the close practice, the advantage of the repairing row and three quantities of the geometry of the additions)
came true exactly. Also came true the exit from the window by the damaged row (−0.002980 with an expectation of
−0.12…+0.05) and the band of the repair of the repairing row in both arms (+0.435866 and +0.411000 with the band
+0.3655…+0.5051; the seventeenth and the eighteenth models in the band).

Three are refuted: both parts of the main prediction (the band of the final level and the sign of the difference
between the arms) and the band for the foreign row at the entry into the window (I expected +0.45…+0.62, it came out +0.657774).

Of the rival predictions the second came true by the direction, "a cheap interval harms",
the final level below +0.05. Its sign was also confirmed only partly: the pit of the repairing row
inside the window turned out **shallower** (−0.090767 against −0.121975) and not deeper, as I wrote.
Formally the fourth one worked too, "none of the three", because −0.082473 lies below
the declared band −0.05…+0.35: my bands were too narrow for the found effect. This is not
a breakdown of the instrument: the first built-in check agreed bitwise.

An honest record: of the last six main predictions of this thread five are refuted (experiments
123, 124, 125, 127, 128), one came true (experiment 126).

## What remains to be found out

The main new question: **where is the maximum?** Two points by the movement in the interval are measured: an almost
zero movement gives −0.082473, thirty full-rate lessons give +0.078592, ten give
+0.171740. The maximum lies between the zero and the ten-lesson movement and is not measured. The next
run must put two points inside this interval: the same length of thirty lessons and the same
number of updates but a rate of a tenth and of a third of the rate of the thread. Then the movement
of the interval will be about three and ten ordinary lessons, and the length and the number of steps will stay
fixed, and the curve "the movement before the breakage against the transfer of the repair" will be built by
four points instead of two.

The second question follows from the mechanism: if the point is that the additions enter the window
insufficiently stretched, then **any** training before the window should help to stretch them, not necessarily
a foreign one. This is checked by replacing the cheap interval with thirty lessons of any row at the full
rate; a part of such a check is already made in experiment 127, where an own interval gave +0.063800,
that is almost like a foreign one. This agrees with the mechanism of stretching and is against the mechanism
of interference.

## The limitations of this run

1. **There is no such thing as a zero rate.** A hundredth of the rate is not zero. By the calibration of experiment 119
   thirty cheap lessons give about three tenths of the movement of an ordinary lesson. The actually
   measured geometry confirms this: the lengths of the vectors did not change in the fourth digit.
2. **Not only the movement changes.** Together with the rate the whole entry into the window changes: the advantages,
   the answer of the repairing row, the geometry. This run cannot separate "the practice was kept" and "the additions did not
   stretch"; it proves only that keeping the practice does not
   bring a transfer.
3. **The optimizer state is common for the two trainers**, as in experiment 119. The moments continue the same
   history; this is done for the sake of comparability, but it is an additional connection between the arms.
4. **The mechanism of stretching is an explanation and not a proof.** It is measured that arm B entered
   the window with smaller additions and received almost twice as large a growth of them in the window, and that
   the neighbouring rows collapsed. Causality is not proven by this; it is checked by the next
   run.
5. **The row `Magnitude` is not a clean held-out measure**: it is taught directly in the block
   before the window. Here this did not hinder: it was used as a measure of how well the practice is kept.
6. **One run per arm.** A difference of less than about 0.03 by the final level
   of the damaged row is not interpreted; the found difference of 0.161 is five times larger than the threshold.
7. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
8. This is a diagnostic instrument. The product code was not changed, the cards of other experiments were not changed.

## The cost of the run

The acquisition of the original trained state took 60 updates and gave 22 right characters
of the answer of 23 without a complete match. Then two arms of 230 lessons, one correcting
preference step per arm, 3734 measuring passes. The run finished with the code 0; the readings
of both arms, the checkpoints and the passport of the experiment lie next to this report.
