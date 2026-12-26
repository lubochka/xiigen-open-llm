# Experiment 123: ten other-row lessons in the tail do not spoil a correction, they help it

The card "how strictly other-row lessons must not be last"
(`docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-FOREIGN-TAIL-01.md`)
was written before the run and was not changed. All numbers below are taken from the raw readings of this node.

## What was checked

Experiment 122 found that before a breakage it is not obligatory to repeat exactly the row by which the repair is later
done: ten lessons of the nearest outside row `Magnitude` worked no worse than ten lessons
of the repairing row `Abs` itself. An explanation through the sequence remained: it matters that
the last lessons before the breakage are not other-row lessons. This experiment checked how sharp such a rule is:
whether the transfer of the repair will be brought down by a small other-row tail of ten lessons put
**after** a close practice.

The only factor is the order of the last twenty lessons before the window. The composition of the arms matches
exactly.

| Arm | Lessons 1–90 | Lessons 91–100 | Lessons 101–110 | Window | Repair | Total |
|---|---|---|---|---:|---:|---:|
| A, the neighbouring row last | 90 of the other row `Negate` | 10 of the other row `Negate` | 10 `Magnitude` | 60 | 60 | 230 |
| B, the other-row tail last | 90 of the other row `Negate` | 10 `Magnitude` | 10 of the other row `Negate` | 60 | 60 | 230 |

## The check of the composition, before any conclusions

The labels of the lessons from the raw readings: in both arms exactly **100** other-row lessons and exactly **10**
lessons of the neighbouring row. In arm A these are 100 lessons `pre-far` in a row, then 10 `pre-near`.
In arm B, 90 `pre-far`, then 10 `pre-near`, then 10 `pre-far-tail`. In the window both have 15
spoiled and 15 correcting lessons of each of the two rows; the repair is 60 lessons of the repairing row;
there is not a single filler `filler-far` and not a single slow lesson `pre-far-slow`.
The composition is the same, only the order differs.

## The built-in checks: a match byte for byte

| Check | Expected | Received |
|---|---|---|
| Arm A against the arm "the neighbouring row before the breakage" of experiment 122, all 230 lessons, 14 fields each | 3220 values, 0 divergences | 3220 values, **0** divergences |
| The first 90 lessons of arm B against arm A | 1260 values, 0 divergences | 1260 values, **0** divergences |
| Lesson 91 must diverge | different texts | A: `pre-far`, the loss 0.000304; B: `pre-near`, the loss 6.573730 |
| The file of the readings of arm A and the file of the readings of experiment 122 | — | one and the same fingerprint `75408ab5…` |
| The file of the trained weights of arm A and the file of the weights of experiment 122 | — | one and the same fingerprint `e4365b3f…` |

The repetition came out not "within the margin of error" but bit for bit: both the readings and the weights themselves.
The schedule changed exactly where it is declared.

## The main yardstick: the rise of the damaged row over sixty lessons of repair

| Model | The close practice | What stands before the window | The rise of `Sign` | The final level |
|---|---|---|---:|---:|
| Cheap other-row lessons, experiment 119 | 80 own, 100 lessons ago | 100 cheap other-row | +0.002593 | +0.012187 |
| Other-row lessons last, experiment 120 | 80 own, 100 lessons ago | 100 other-row | +0.028757 | +0.021975 |
| Ten of its own row, experiment 122 | 10 own, right next to it | its own row | +0.091929 | +0.086966 |
| **Arm A: the neighbouring one last** | 10 neighbouring, right next to it | the neighbouring row | **+0.108353** | **+0.100326** |
| Forty of its own row, experiment 121 | 40 own, right next to it | its own row | +0.115492 | +0.100874 |
| Eighty of its own row, experiment 120 | 80 own, right next to it | its own row | +0.120240 | +0.111713 |
| **Arm B: the other-row tail last** | 10 neighbouring, 10 lessons ago | 10 other-row | **+0.143430** | **+0.171740** |
| A hundred and eighty of its own row, experiment 118 | 180 own, right next to it | its own row | +0.158957 | +0.114496 |

The other-row tail **did not bring** the transfer down. Arm B gave +0.143430 against +0.108353, 0.035 higher
by the rise and 0.071 higher by the final level. By the final level this is the best
result among all nine models of this thread with a window of sixty lessons.

The difference exceeds the threshold declared in the card in advance (0.025 by the rise). But there is one run per
arm, there are no statistics: the honest wording is **the tail did no harm, and in this run it helped**.

The main prediction (a partial collapse to +0.040…+0.065) is refuted. The first
rival one (a floor not higher than +0.040) is refuted. The second rival one (not lower than +0.085)
was confirmed by half: there really was no collapse, but it expected an approximate equality,
and arm B went higher.

## For the third time in a row: the one that looks worse at the breakage is repaired better

Arm B came to the window in a **worse** visible state than arm A and transferred the repair better.
Three models of one family (a hundred other-row lessons plus ten lessons of a close practice, 230
lessons, one window, one repair) lined up in strictly the reverse of the expected order.

| Model | The advantage of the repairing row at the breakage | Its answer | The rise of `Sign` | The final `Sign` |
|---|---:|---:|---:|---:|
| Experiment 122, its own row last | +0.556284 | 22 characters of 23 | +0.091929 | +0.086966 |
| Arm A, the neighbouring row last | +0.254586 | 10 of 23 | +0.108353 | +0.100326 |
| **Arm B, the other-row tail last** | **+0.027149** | **9 of 23** | **+0.143430** | **+0.171740** |

The lower the advantage of the repairing row at the moment of the breakage, the larger the transfer of the repair turned out.
The ten other-row lessons of the tail cut the advantage of `Abs` from +0.317855 (lesson 100) to +0.027149
(lesson 110), almost to zero, and exactly this arm repaired the neighbour best of all.

This rule is not universal: experiment 120 gives a low advantage at the breakage (+0.161631) and the worst transfer
(+0.028757), and experiment 119 a high advantage (+0.968667) and an almost zero transfer. That is,
the advantage at the breakage does not predict the transfer either directly or in reverse. Inside one
family the connection is reverse, over all ten models there is none.

## What this does to the explanation of experiment 120

Experiment 120 compared "80 of its own row, then 100 other-row" (+0.028757) and "100 other-row, then 80 of its own"
(+0.120240) and was read as "other-row lessons must not go last". This experiment shows
that the reading was wrong: here other-row lessons go last, and the transfer is the best in the family.

Together with the order experiment 120 changed a second quantity too, **the distance from the close practice to
the breakage**: zero lessons against a hundred. Experiment 123 keeps this distance equal to ten and finds no
harm.

| The distance from the last close practice to the window | The rise of `Sign` |
|---|---|
| 0 lessons (six models) | +0.091929 … +0.158957 |
| **10 lessons (this is arm B)** | **+0.143430** |
| 100 lessons (experiments 119 and 120) | +0.002593 and +0.028757 |

The corrected rule: what matters is not that the close practice stands literally last but
that it is **recent**. Ten other-row lessons after it cancel nothing. A hundred do.
Where between ten and a hundred the break lies is not measured.

## The window as a reset: the invariant weakened but held

Experiment 122 found that the window of the breakage erases the difference at the entry. A check on ten models:

| Quantity | Spread |
|---|---:|
| The level of `Sign` at the entry into the window | 0.523745 (from −0.359326 to +0.164419) |
| The level of `Sign` at the exit from the window | 0.072772 (from −0.044462 to +0.028311) |
| The rise over the next 60 lessons of repair | 0.169661 (from +0.002593 to +0.172254) |

The spread at the exit is seven times smaller than the spread at the entry: there is a reset. But arm B left at
**+0.028311**, for the first time above +0.01: the former eight windows sixty lessons long ended in the band
from −0.044462 to +0.009593. My prediction about the band −0.05…+0.01 for both arms is
refuted, and so is the predicted divergence of less than 0.02 at the exit: the arms entered the window with
a difference of 0.047 and left it with a difference of 0.036. The reset in this experiment turned out **incomplete**.

This is important for reading the main yardstick: the rise of arm B is counted from a higher point of the exit
and is still larger. By the final level (+0.171740 against +0.100326) the superiority is even more
noticeable. Both measures say one and the same.

## The repairing row: the eleventh model

The repairing row `Abs` again left the window at almost zero regardless of the level from which
it entered it: +0.029086 in arm B with an entry of +0.027149, +0.011581 in arm A with an entry of +0.254586.
On eleven models the exit lies in the band from −0.064180 to +0.036425 with entries from +0.027149
to +0.985825.

The final level of the repair of the repairing row: +0.365503 in arm B and +0.383443 in arm A, both with
22 of 23 right characters of the answer. The former band over ten models was +0.383443…+0.505138;
arm B widened it a little downwards, and my prediction +0.37…+0.51 missed by 0.0045.
I correct the wording of the invariant: the final level is **+0.365…+0.506** on eleven models,
the answer is 22 characters of 23 on ten of eleven.

## The form of the repair

| Model | The first 10 lessons of repair | The next 50 |
|---|---:|---:|
| Arm A, the neighbouring one last | +0.100805 | +0.007547 |
| **Arm B, the other-row tail last** | **+0.103463** | **+0.039966** |
| Experiment 122, its own row last | +0.050475 | +0.041453 |

I expected arm B to be more even. Refuted: it gave the same initial burst as arm
A **and** kept growing further, while arm A almost stood still. The whole gain of arm B
was gained in the second half of the repair.

## The board of the predictions

| Prediction | Expected | Received | Outcome |
|---|---|---|---|
| The main one: the rise of arm B | +0.040…+0.065 | +0.143430 | refuted |
| Rival 1: a rigid rule | not higher than +0.040 | +0.143430 | refuted |
| Rival 2: a soft rule | not lower than +0.085, a difference of less than 0.025 | not lower ✓, a difference of 0.035 ✗ | by half |
| 2. The built-in checks | 3220 and 1260 values, 0 divergences | 0 and 0, plus a bitwise match of the weights | confirmed |
| 3. Lesson 110 of arm B: `Negate` is higher | +0.55…+0.80 | +0.496518 (higher but below the band) | by half |
| 3. Lesson 110 of arm B: `Magnitude` is lower | +0.20…+0.45 | +0.396890 | confirmed |
| 4. Lesson 110 of arm B: `Sign` is much higher | −0.15…+0.05 | −0.311893 (higher by only 0.047) | by half |
| 5. The exit of both arms from the window | −0.05…+0.01, a divergence of less than 0.02 | arm B +0.028311, a divergence of 0.036 | refuted |
| 6. The final level of the repairing row | +0.37…+0.51 with 22 of 23 | +0.365503 and +0.383443 with 22 of 23 | refuted (by 0.0045) |
| 7. The form of the repair of arm B is more even | the first 10 below +0.080 | +0.103463 | refuted |
| 8. The final level of the other row in arm B is higher | +0.33…+0.50 | +0.293086 (lower than in arm A) | refuted |

Of eleven statements recorded in advance two were confirmed completely, three by half,
six are refuted. The experiment went against my model of this system.

## Conclusions

1. **A small other-row tail is harmless.** Ten other-row lessons put between the close
   practice and the breakage did not take the transfer of the repair away: +0.143430 against +0.108353 with the same
   composition of the lessons. By the final level of the damaged row the arm with the tail turned out the best
   among all nine models with a window of sixty lessons.
2. **The explanation "other-row lessons must not be last" is wrong.** The right explanation is the distance:
   the close practice must be recent. Zero and ten lessons before the breakage give an equally
   good transfer, a hundred lessons an almost zero one.
3. **The visible state at the breakage turned out deceptive again.** Arm B entered the window with an almost
   zero advantage of the repairing row (+0.027149) and nine of
   twenty-three right characters of the answer, the worst state among all models, and repaired the neighbour best of all
   in its family. This is the third model in a row where the worst entry gives the best transfer.
4. **The reset in the window is incomplete.** The window brings the arms strongly closer (the spread of the entry is 0.524 against the spread
   of the exit of 0.073) but not to a point: arm B left higher than all former eight windows of the same length.
5. **The repairing row keeps its invariant for the eleventh time**: an exit from the window at about zero
   regardless of the entry, the end of the repair in the band +0.365…+0.506 with 22 of 23 characters of the answer.

For practice this means: when a model is corrected by further training, the close practice does not have to be put
right next to the place of the breakage. Ten or so outside lessons after it spoil nothing. What is dangerous is not
the order but the age: if the close practice was a hundred lessons ago, the correction almost does not transfer.

## A new open question

Where between ten and a hundred lessons the transfer breaks. This is checked by one run with the same
composition and the same total number of lessons: both arms receive a hundred other-row lessons and ten lessons
of the neighbouring row, 230 in total. In one arm a tail of ten other-row lessons, already measured here
(+0.143430) and serving as a built-in check. In the other a tail of forty: sixty other-row lessons,
ten neighbouring, forty other-row. If forty other-row lessons in the tail give about +0.14, an age of
forty lessons is still safe, and the break lies closer to a hundred. If about +0.03, the break lies
between ten and forty, and the rule receives a number: the close practice must stand away from the breakage
by no more than ten or twenty lessons.

## The limits

One run per arm, there is no statistical error; the difference of 0.035 by the rise and 0.071 by
the final level exceeds the threshold of 0.025 declared in advance but is not a statistical
statement. One length of the tail is measured, ten lessons; the form of the curve by the length of the tail
is unknown. In both arms the row `Magnitude` is not a clean held-out measure: it is trained on
directly, and its column is read as a quantity of the arm. The other row is one specific row, the
farthest one, `Negate`; it receives lessons in both arms and is not an untouched control. One
form of the mistake, a swap of the branches. All lessons have one rate, `3e-3`; preference steps are not
used, and the declared deviation from the card (`1e-5`) is recorded in the passport of the run.
The node records the right characters of the answer only for the repairing row. The acquisition is common, 60
updates, 22 right characters of 23, there is no exact match of the answer. The run took 1628
seconds. The product code was not changed; a transfer of the finding to the product is decided by Luba.
