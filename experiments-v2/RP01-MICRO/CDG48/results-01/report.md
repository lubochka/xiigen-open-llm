# Experiment 122: before a correction what matters is not what the model is kept busy with but that the last thing is not other-row lessons

25 October 2026. The node `CDG48`, the run `results-01`, 19.6 minutes, two arms of 230 lessons each.
The card "whose practice exactly must be the last before the breakage"
(`COLLISION-REPAIR-LAST-PRACTICE-ROW-01`) was written before the launch and did not change after it.

## What was checked

Experiment 121 showed that after a hundred lessons of the far other row `Negate` ten
lessons of the repairing row `Abs` are enough to return three quarters of the transfer of the repair to the damaged
neighbour. It stayed unknown whether the point is the row itself. Two explanations gave the same
result: either the practice **of exactly the row by which the repair is later done** is needed, or it is enough
that **the last lessons are not other-row lessons**.

Both arms received one and the same: a hundred lessons of the far other row `Negate`, then exactly
ten lessons before the window, then the same window of the breakage of sixty lessons and the same
sixty lessons of repair of the row `Abs`. Only the text of these ten lessons differed:

| Arm | Lessons 1–100 | Lessons 101–110 | Window | Repair | Total |
|---|---|---|---:|---:|---:|
| A, its own row before the breakage | 100 lessons of `Negate` | 10 lessons of **`Abs`** | 60 | 60 | 230 |
| B, the neighbouring row before the breakage | 100 lessons of `Negate` | 10 lessons of **`Magnitude`** | 60 | 60 | 230 |

`Magnitude` is the nearest outside row: the same rule of the modulus, another name of the function and
of the variable. The number of lessons of the arms is the same, so there is no volume bias here at all,
of the kind that needed a caveat in experiment 121.

## The check of the composition, before any conclusions

In both arms there are exactly 100 lessons `pre-far` at the beginning; then in arm A ten lessons
`corrected`, in arm B ten lessons `pre-near`; in the window 15 spoiled and 15 correcting
lessons of each of the two rows; 60 lessons of repair; there is not a single one of the filler `filler-far`,
and not a single slow lesson `pre-far-slow`. The composition matched the declared one.

## The built-in checks

| Check | Declared in advance | In fact |
|---|---|---|
| All 230 lessons of arm A against the arm "ten lessons of its own row" of experiment 121 | 3220 values, zero divergences | 3220 values, **zero divergences** |
| The first 100 lessons of arm B against arm A | 1400 values, zero divergences | 1400 values, **zero divergences** |
| Lesson 101 must diverge | the texts are different | A `corrected`, the loss 2.446191; B `pre-near`, the loss 6.579165 |

Arm A repeated experiment 121 digit for digit, including the final rise of `Sign` of exactly +0.091929.
The schedule changed exactly where it is declared and nowhere else.

## The main yardstick

The main yardstick is declared in advance: the absolute rise of the damaged row `Sign` over sixty
lessons of repair, separately in every arm.

| Model | What stood before the window | `Sign` at the entry into the window | At the exit from the window | At the end | **The rise over the repair** |
|---|---|---:|---:|---:|---:|
| Cheap other-row lessons, experiment 119 | 100 other-row | +0.151195 | +0.009593 | +0.012187 | +0.002593 |
| Expensive other-row lessons, experiments 118–120 | 100 other-row | −0.026479 | −0.006783 | +0.021975 | +0.028757 |
| **Arm A, its own row**, experiment 122 | 100 other-row + 10 own | +0.014833 | −0.004963 | +0.086966 | **+0.091929** |
| **Arm B, the neighbouring row**, experiment 122 | 100 other-row + 10 neighbouring | −0.359326 | −0.008026 | +0.100326 | **+0.108353** |
| Forty lessons of its own row, experiment 121 | 100 other-row + 40 own | −0.035748 | −0.014618 | +0.100874 | +0.115492 |
| Eighty lessons of its own row, experiment 120 | 100 other-row + 80 own | −0.019059 | −0.008527 | +0.111713 | +0.120240 |
| There were no other-row lessons, experiments 116–118 | — | +0.119697…+0.164419 | −0.044462…−0.026673 | +0.069547…+0.145581 | +0.113648…+0.172254 |

The neighbouring row did not simply replace the model's own row, it worked **slightly better**: +0.108353 against
+0.091929 by the rise and +0.100326 against +0.086966 by the final level. The difference between the arms is
0.016 by the rise and 0.013 by the final level; this is less than the threshold of 0.02 that was named
in advance in the first rival prediction.

**The main prediction is refuted.** I expected a partial replacement, +0.05…+0.085 in arm B, and
justified it by saying that a close row is trained by the other-row lessons only partly. In fact
the replacement is complete. **The first rival prediction was confirmed:** what decides is the very fact
that the last lessons are not other-row lessons.

## Why this conclusion is stronger than simply "arm B is not worse"

Arm B came to the window in a noticeably worse state by all three indicators that
are natural to consider conditions of a successful repair, and still transferred the repair better.

| The indicator at lesson 110 | Arm A | Arm B |
|---|---:|---:|
| The advantage of the repairing row `Abs` | +0.556284 | **+0.254586** |
| Right characters of its answer | 22 of 23 | **10 of 23** |
| The advantage of the damaged row `Sign` | +0.014833 | **−0.359326** |
| The advantage of the other row `Negate` (the smaller, the more is erased) | +0.278327 | **+0.418855** |

That is, in arm B the repairing row was twice as weak by the advantage before the breakage and could
produce less than half of the answer; the damaged neighbour was dropped 0.374 lower; the
training on the other row was erased **less** and not more. None of these conditions hindered the transfer.

This closes the second half of the question of experiment 121 finally: the transfer follows neither
the recovered advantage of the repairing row, nor its ability to produce the answer, nor
the erasure of the training on the other row.

## The window erases the difference at the entry but does not erase the history

The exit from the window is the most curious thing. The arms entered it with a difference of 0.374 on the row `Sign`
(+0.014833 against −0.359326) and left it practically from one point: −0.004963 and −0.008026.
A window of sixty lessons sets the accumulated difference on this row to zero.

On nine measured models the exit from the window lies in a narrow band from −0.044462 to +0.009593,
and the rise over the following sixty identical lessons of repair varies by a factor of
sixty-six, from +0.002593 to +0.172254, and the order does not match: the model with the highest exit
(+0.009593) rose least of all, and the model with the lowest one (−0.044462) almost most of all.

So what decides the fate of the repair **is not visible in the advantage itself**. Two runs that stand at
the beginning of the repair at an indistinguishable point diverge threefold and fourfold. The difference lives in a state
that the measured advantage does not show: in the geometry of the adapters and of the accumulated moments
of the optimizer.

## The form of the repair

| Model | The first 10 lessons of repair | The next 50 |
|---|---:|---:|
| Arm A, its own row | +0.050475 | +0.041453 |
| **Arm B, the neighbouring row** | **+0.100805** | **+0.007547** |
| Forty lessons of its own row, experiment 121 | +0.076744 | +0.038748 |
| Eighty lessons of its own row, experiment 120 | +0.083001 | +0.037239 |
| Expensive other-row lessons last | +0.051667 | −0.022910 |

In arm B the whole transfer happened over the first ten lessons of repair and then almost froze. Arm B
overtook arm A already at the first lesson of repair and held above for nineteen lessons in a row
(171–189), then gave way for thirty-three lessons (190–222) and came ahead again at the last
eight (223–230), ending 0.013 higher. That is, the arms alternated in the lead, and the final
advantage of arm B is small. The more practice of its own row stood before the window, the
more of the transfer falls on the first ten lessons; the neighbouring row brought this tendency to
the extreme.

## The repair of the repairing row itself: the tenth model in a row

| Model | `Abs` at the exit from the window | At the end | Gain | Answer |
|---|---:|---:|---:|---|
| Arm A, its own row | −0.003374 | +0.426793 | +0.430167 | 22 of 23 |
| Arm B, the neighbouring row | +0.011581 | +0.383443 | +0.371861 | 22 of 23 |

The final level got into the stable band of +0.38…+0.51 again, which the report of experiment 121 called
the real invariant instead of the gain. Now a second one, no less strong, is added to it:
**at the exit from the window the repairing row always returns to about zero**, on ten models
from −0.064180 to +0.036425, regardless of whether it came to the window with +0.161631 or with +0.985825.
The window equally sets to zero both the repaired row and the damaged neighbour.

A side observation: in arm B the answer of the repairing row sank to 9 characters of 23 on the lessons before the window
and to 11 inside the window, but by lesson 130 returned to 22 and stayed so to the end. A temporary
loss of the ability to produce the answer did not hinder the repair.

## The score of the predictions

Of six predictions recorded before the launch: two came true completely, two by half, two
are refuted.

1. **The main one is refuted.** I expected +0.05…+0.085 in arm B and received +0.108353. The first
   rival prediction was confirmed: the arms are in the band +0.085…+0.12 and diverged by 0.016 with
   the declared threshold of 0.02. The second rival one is refuted.
2. **The built-in check came true exactly.** 3220 values and 1400 values, zero divergences,
   including all numbers at lesson 110 of arm A that were named one by one.
3. **The state at lesson 110 of arm B, by half.** The advantage of `Abs` of +0.254586 got into
   the declared band +0.20…+0.45; the advantage of `Magnitude` of +0.528742 got into +0.40…+0.80; and
   the right characters of the answer turned out 10 of 23 with the declared band 11…20, a miss by one
   character down.
4. **The exit from the window came true.** −0.004963 and −0.008026 with the declared band −0.05…+0.01.
5. **The repair of the repairing row, by half.** The final level in both arms got into
   +0.38…+0.51 with 22 characters of 23, as declared. But the sub-prediction about the gain is
   refuted: I expected a gain in arm B **larger** than +0.430167, because that arm enters the
   repair from a lower level, and received a smaller one, +0.371861. The cause is visible in the table above:
   the window set `Abs` to zero in both arms, to almost one point, so "enters lower" turned out
   a wrong premise.
6. **The other row at the end, by half.** In arm A exactly +0.074206, as the built-in
   check required. In arm B +0.300857 against the declared band +0.03…+0.15, refuted. The lessons
   of the neighbouring row did not suppress the other row, and the first two lessons even raised it from +0.630452 to
   +0.764200, and it came to the window at +0.418855.

## Conclusions

1. Before correcting a model by further training, what matters is **not what the model is kept busy with but that the last thing is not
   other-row lessons**. Ten lessons of the nearest outside row worked no worse than ten lessons of the very
   material by which the repair is later done.
2. It is not obligatory to repeat exactly the needed material, at least when the "outside"
   material is close in meaning to the needed one.
3. Neither the recovered advantage of the repairing row, nor its ability to pronounce the answer, nor the degree
   of erasure of the training on the other row explains the transfer: in arm B all three were noticeably worse, and
   the transfer came out slightly better.
4. The level of the advantage at the entry into the repair predicts nothing either: nine models enter
   the repair from one narrow band and diverge sixty-six-fold.
5. A new invariant on ten models: the window of the breakage returns the repairing row to about zero
   regardless of the level from which it entered it.

## A new open question

If exactly **the sequence** decides, how sharp is it? This is checked by one
rearrangement with a completely identical composition, exactly as in experiment 120: both arms
receive a hundred lessons of the other row and ten lessons of the neighbouring one, 230 lessons in total, and only
the order of the last ten differs. In one arm it is "a hundred other-row, then ten neighbouring", already
measured in this experiment (+0.108353) and serving as a built-in check. In the other, "ninety
other-row, ten neighbouring, ten other-row", that is a small other-row tail right before the window. If
a tail of ten other-row lessons brings the transfer down to +0.03 again, the rule is rigid and simple:
other-row material must not be put last at all. If the transfer stays at about +0.10, what matters is not
the last lesson but the presence of one's own practice somewhere close to the end.

## The limits

One run per arm, there is no statistical error. There is no volume bias: the arms have the same
number of lessons and the same schedule. In arm B the row `Magnitude` **stopped being a clean
held-out measure**: it was trained on directly, and its column in this arm is read as a quantity
of the arm and not as an independent observation; this was declared in the card in advance. Only
the near end of the scale "whose row" is checked: `Magnitude` is the nearest outside row, the same
rule of the modulus. The far end is measured separately (a hundred lessons of `Negate` right before the window give
+0.028757), the middle of the scale is not measured at all, so the conclusion "any practice is suitable" is not
proven; what is proven is "a close practice is suitable". The other row is one specific row, the farthest one,
`Negate`. One form of the error is a swap of the branches. All lessons have one rate, `3e-3`; preference
steps are not used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate,
so the numbers refer to these rows and this rate, and only the sign transfers. The node records the right
characters of the answer only for the repairing row. The acquisition is common, 60 updates at
`3e-3`, 22 characters of 23, there is no exact match of the answer. The model and the lessons are inherited from experiments
57, 69, 73 and 88. A transfer to the product is decided by Luba.
