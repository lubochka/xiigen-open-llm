# Experiment 127: the interval is counted by lessons and not by their content: the window of the breakage erases almost everything that was before it

25 October 2026. The node CDG53, the run `results-01`. The card
`COLLISION-REPAIR-GAP-CONTENT-FOREIGN-OR-OWN-01` was written **before** the run and did not change.
The main prediction of the card **is refuted**; the rival prediction number one
is confirmed completely.

## What was checked

Experiments 123–126 built a rule: the farther the last close practice stands from the future
breakage, the less the repair transfers to the damaged row. But in all these arms
the interval between the practice and the breakage was filled with **foreign** lessons. Therefore "thirty
lessons of distance" and "thirty foreign lessons after the practice" were one and the same event, and
it was unknown what exactly this rule counts: lessons in general or only foreign ones.

Here the length of the interval is fixed at thirty lessons in both arms, and only its
text differs.

| Arm | Beginning | Close practice | An interval of 30 lessons | Window | Repair | Total |
|---|---:|---:|---|---:|---:|---:|
| A, a foreign interval | 70 lessons of the foreign far row | 10 lessons of the row `Magnitude` | **the foreign row `Negate`** | 60 | 60 | 230 |
| B, an own interval | 70 lessons of the foreign far row | 10 lessons of the row `Magnitude` | **the right text of the repairing row `Abs`** | 60 | 60 | 230 |

## Three built-in checks: all agreed completely

1. Arm A had to repeat the long arm of experiment 126 bitwise. **230 lessons by 14 fields,
   3220 values, zero divergences.** The edit of the schedule did not break the instrument.
2. Lessons 1–80 of both arms had to match bitwise, because until lesson 81 the schedules are
   identical. **1120 values, zero divergences.** Lesson 81 differs in the label exactly
   as declared: in arm A it is a foreign lesson of the interval, in arm B a lesson of the repairing row.
3. The composition of the arms by the labels of the lessons matched the declared one character for character: 70 + 10 + 30 + 15 + 15 + 15
   + 75 = 230 in both, and not a single lesson of outside kinds.

## The main yardstick: the arms are indistinguishable

| Quantity | A, a foreign interval | B, an own interval | Difference |
|---|---:|---:|---:|
| **The final level of the damaged row `Sign`** | **+0.078592** | **+0.063800** | −0.014792 |
| The share passed on (the final `Sign` / the final `Abs`) | 0.1803 | 0.1614 | −0.0189 |
| The rise of `Sign` over sixty lessons of repair | +0.150735 | +0.090765 | −0.059970 |

The difference by the main yardstick is 0.0148 with a threshold of distinguishability of 0.03 declared in advance. The arms
are indistinguishable. The straight line of experiment 126, `конечный уровень = 0,2195 − 0,00478 × длина промежутка` (the final level = 0.2195 − 0.00478 × the length of the interval), gives
the value **+0.0761** at an interval of thirty lessons: arm A lay on it with an error of 0.0025,
arm B with an error of 0.0123. The straight line predicted **both** arms, although their intervals are filled
with completely different material.

My main prediction was different and missed on all three parts: I expected arm B in
the band +0.13…+0.26 with a point estimate of +0.18, a gain of more than 0.05 and a share above 0.20. It came out
+0.0638, a loss of 0.0148 and a share of 0.1614. The reasoning about interference, "foreign lessons
rewrite what the practice has just put in, and own ones do not", turned out
wrong.

**The conclusion: the rule of distance counts lessons and not their content.** The interval between the practice and
the future correction cannot be made harmless by filling it. The only governed quantity is its
length. This is a more rigid rule and a more valuable warning than the one I expected.

## Why it came out so: the window of the breakage turned out to be an eraser

An analysis of the course of the lessons explains the result and gives a finding stronger than the question itself. Thirty lessons
of the right text of the repairing row did exactly what was expected of them: by lesson 110 the row
`Abs` in arm B stood at +0.592505 and gave 22 characters of the answer of 23, while in arm A it
was at −0.026162 and gave 8 characters of 23. The gap between the arms before the window is **0.618667**.

Further the window of the breakage ate this gap entirely:

| The point of the run | `Abs` in arm A | `Abs` in arm B | The distance between the arms |
|---|---:|---:|---:|
| The entry into the window, lesson 110 | −0.026162 | +0.592505 | **0.618667** |
| The bottom inside the window | −0.121975 | −0.111747 | **0.010229** |
| The exit from the window, lesson 170 | −0.061329 | −0.105215 | 0.043886 |
| The end of the run, lesson 230 | +0.435866 | +0.395241 | 0.040624 |

Four lessons of the window were enough to knock arm B from +0.592505 down to +0.128793, lower than where
arm A stood at the same point. At the bottom of the window the arms differ by 0.01: sixty lessons of alternating
spoiling and repair bring the row to about one and the same place regardless of where it
came from.

The same with the damaged row `Sign`: the entry into the window −0.190331 against −0.028434 (a gap of
0.161896), the exit −0.072143 against −0.026966 (0.045178), the end +0.078592 against +0.063800
(0.014792). The arms converge at every step.

After the window both models go by one and the same curve of the repair: at lesson 180 it is +0.186200
against +0.194017, at lesson 190 +0.316913 against +0.315543, at lesson 200 +0.353541 against
+0.353332. The gain of `Abs` over sixty lessons of repair is **+0.497194 against +0.500456**,
a difference of 0.0033. This is the third pair of arms of equal length in a row where the repair adds one and the same
size regardless of where it began.

## What this means together with experiment 126

Two facts now stand next to each other and look contradictory until they are joined.

- The length of the interval **decides**: with intervals of 10, 20, 30 and 40 lessons the final level equals
  +0.171740, +0.128518, +0.078592 and +0.028889, a straight line with an error of not more than 0.0006.
- The content of the interval does **not decide**, and the whole visible state of the model before the window does not
  decide either: a gap of 0.62 on the repairing row and of 0.16 on the damaged one disappears by the end.

So the harm of the interval is not an interference with the close practice in the sense in which I
understood it, and not the visible state of the rows. It is something that survives the window, although the advantages do not
survive it. The simplest guess: what counts is the number of updates between the practice and the breakage and
not what they taught.

The practical conclusion did not change but was strengthened: **keep the practice within about three
tens of lessons from the place of the future correction**, and the interval cannot be "occupied" by useful work:
useful work costs exactly as much as useless work.

## The other rows

The foreign far row `Negate` in arm A went through +0.592779 before the window and +0.529767 at the end; in
arm B it received thirty fewer lessons and sank to +0.034619 before the window and −0.228504
at the end. The row `Magnitude` ended at +0.101564 in arm A and −0.155738 in arm B. That is, in
arm B two rows of four are noticeably worse by the end of the run, and the damaged row is the same. One more
confirmation that the transfer of the repair is not read from the state of the neighbours.

The repair of the repairing row itself ended in the band +0.365503…+0.505138 in both arms:
+0.435866 with 21 characters of 23 and +0.395241 with 22 characters of 23. The band held on
fourteen models in a row, was broken for the first time by the short run of experiment 126 and is now
confirmed for the fifteenth and the sixteenth time; both arms here went by a full run of 230
lessons, as predicted in the card.

## The score of the predictions

Of nine own numeric expectations five came true. Four are refuted: three parts of the main
prediction and the band for the foreign row before the window (I expected +0.20…+0.55, it came out +0.034619: I
underestimated how quickly the foreign row sinks without its lessons). Came true: the advantage
of the repairing row before the window in arm B (+0.592505 with an expectation of +0.55…+1.10), the advantage
of `Magnitude` (+0.138956 with an expectation of −0.10…+0.25), the exit from the window by `Sign` (−0.026966 with
an expectation of −0.12…+0.05) and the band of the repair of `Abs` in both arms.

Of four rival predictions exactly one is confirmed, "the content of the interval does not
matter", and is confirmed on both its parts: arm B is in the band +0.05…+0.11 and the difference is not
more than 0.03. The prediction about a saturation is refuted: the final level of `Abs` in arm B did not
go beyond the band but turned out **lower** than in arm A. The prediction "an own practice harms"
is refuted: arm B is above +0.05. All five built-in checks passed.

An honest record: of the last five main predictions of this thread four are refuted (experiments
123, 124, 125 and 127), one came true (experiment 126).

## What remains to be found out

The main new question is put by the table of the convergence: **what exactly survives the window of the breakage?**
The visible advantages of all four rows converge by the end of the window, but the length of the interval still
changes the final result by 0.14 between the intervals of ten and forty. So the carrier of this
influence is not the advantage. The first candidate that can be checked directly by the readings already
taken is the geometry of the trained additions. At the end of the run the lengths of their vectors almost match
(the entry 16.267488 against 16.278701, the exit 8.748925 against 8.787825), and the value largest in
modulus differs more noticeably: 0.381413 against 0.321024. The next run must take these
quantities at the point of the entry into the window for arms with a different length of the interval and check whether they lie on the
same straight line as the final level of the damaged row.

The second question: the law is checked on an interval of the foreign row and of the repairing row. It is not checked
what will happen if the interval teaches **the damaged row itself**. This is the only one left of
four variants of the content and the only one where a qualitatively different outcome is possible.

## The limitations of this run

1. The arms differ not only in the content of the interval: together with it the total number of
   foreign lessons changed, a hundred against seventy. Experiment 126 measured that a difference of sixty foreign
   lessons with a fixed distance does not shift the transfer beyond the threshold of distinguishability, so
   a difference of thirty was expected to be negligible; but it is not zero and is not separated in this run.
2. The lessons of the own row in the interval are not neutral: this is an early practice of the very row
   by which the repair is later done. The negative result does not suffer from this (if either of the two
   mechanisms worked, the arms would diverge), but there is no neutral filler in the instrument.
3. One length of the interval and one variant of its content are measured. The law is checked at two
   points and not built.
4. The row `Magnitude` is not a clean held-out measure: it is taught directly in the block before the window.
5. One run per arm. A difference of less than about 0.03 in the final level of `Sign` is not
   interpreted, and exactly into this zone the observed difference got.
6. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
7. This is a diagnostic instrument. The product code was not changed, the cards of other experiments were not changed.

## The cost of the run

The acquisition of the original trained state took 60 updates and gave 22 right characters
of the answer of 23 without a complete match. Then two arms of 230 lessons, one correcting
preference step per arm, 3734 measuring passes. The run finished with the code 0; the readings
of both arms, the checkpoints and the passport of the experiment lie next to this report.
