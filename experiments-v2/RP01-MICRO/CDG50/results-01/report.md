# Experiment 124: the window of a close practice is short: by the fortieth lesson there is no transfer any more

The card "where between ten and a hundred lessons the transfer breaks"
(`docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-FOREIGN-TAIL-LENGTH-01.md`)
was written before the run and was not changed. All numbers below are taken from the raw readings of this node.

## What was checked

Experiment 123 showed that what harms is not the order of the blocks but **the age** of the close practice before the breakage.
Three points were known: an age of zero lessons gives +0.091929…+0.120240, an age of ten
lessons +0.143430, an age of a hundred lessons +0.002593 and +0.028757. Between ten and a hundred there is a more
than fivefold fall, and the middle of the scale is not measured.

The only factor is **the length of the other-row tail** after the close practice, that is the age of this
practice. The composition of the arms matches exactly.

| Arm | Foreign before the practice | Close practice | Foreign tail | Window | Repair | Total |
|---|---:|---:|---:|---:|---:|---:|
| **A, a tail of ten** | 90 (lessons 1–90) | 10 (91–100) | **10** (101–110) | 60 | 60 | 230 |
| **B, a tail of forty** | 60 (lessons 1–60) | 10 (61–70) | **40** (71–110) | 60 | 60 | 230 |

## The check of the composition, before any conclusions

The labels of the lessons from the raw readings: in both arms exactly **100** other-row lessons and exactly **10**
lessons of the neighbouring row. In arm A it is 90 + 10 + 10, in arm B 60 + 10 + 40. In the window both have
15 spoiled and 15 correcting lessons of each of the two rows; the repair is 60 lessons of the repairing
row; there is not a single filler `filler-far` and not a single slow lesson `pre-far-slow`.

## The built-in checks: a match byte for byte

| Check | Expected | Received |
|---|---|---|
| Arm A against the arm "the other-row tail last" of experiment 123, all 230 lessons, 14 fields each | 3220 values, 0 divergences | 3220 values, **0** divergences |
| The first 60 lessons of arm B against arm A | 840 values, 0 divergences | 840 values, **0** divergences |
| Lesson 61 must diverge | different texts | A: `pre-far`, the loss 0.000618; B: `pre-near`, the loss 6.544593 |
| The file of the readings of arm A and the file of the readings of experiment 123 | — | one and the same fingerprint `7e599952…` |
| The file of the trained weights of arm A and the file of the weights of experiment 123 | — | one and the same fingerprint `50119dd0…` |

## The main yardstick: the rise of the damaged row over sixty lessons of repair

| The age of the close practice | Model | The rise of `Sign` | The final level |
|---|---|---:|---:|
| 0 lessons | ten lessons of its own row, experiment 122 | +0.091929 | +0.086966 |
| 0 lessons | ten lessons of the neighbouring row, experiment 123 | +0.108353 | +0.100326 |
| 0 lessons | forty lessons of its own row, experiment 121 | +0.115492 | +0.100874 |
| 0 lessons | eighty lessons of its own row, experiment 120 | +0.120240 | +0.111713 |
| **10 lessons** | **arm A (a repetition of experiment 123)** | **+0.143430** | **+0.171740** |
| **40 lessons** | **arm B** | **+0.001860** | **+0.028889** |
| 100 lessons | other-row lessons last, experiment 120 | +0.028757 | +0.021975 |
| 100 lessons | cheap other-row lessons, experiment 119 | +0.002593 | +0.012187 |

This is **a break and not a slope**. By the fortieth lesson of age there is no transfer of the repair left at all:
+0.001860 is not simply little, it is **the smallest value of all twelve models** of the thread, below
the former minimum (+0.002593). The damaged row ended the run at +0.028889 against
+0.171740 of the arm with a tail of ten lessons, a sixfold difference by the final level and a
seventy-sevenfold one by the rise.

The main prediction (a smooth decrease, +0.050…+0.090) **is refuted**. The second rival
prediction (a break, not higher than +0.045) **is confirmed**, and with a margin: the actual value
is twenty-four times below the declared threshold.

## The window erased the difference at the entry again, and this made the conclusion stronger

The arms entered the window of the breakage with a difference of **0.165367** on the damaged row (−0.311893 against
−0.146526) and left it with a difference of **0.001282** (+0.028311 against +0.027029). The reset in this
experiment turned out almost ideal, and still the following sixty identical lessons of repair
gave a seventy-sevenfold difference.

| What is compared (12 models) | Spread |
|---|---:|
| The level of `Sign` at the entry into the window | 0.523745 |
| The level of `Sign` at the exit from the window | 0.072772 |
| The rise over the next 60 lessons of repair | 0.170394 |

This is the strongest form of the finding of experiment 123: at the moment of the breakage both arms look practically
the same, and the fate of the repair is already predetermined and is not visible in the advantage.

## What a long tail does

The trajectory of arm B by lessons shows how forty other-row lessons erase the close practice.

| The lesson of arm B | The neighbouring `Magnitude` | The other row `Negate` | The repairing `Abs` | The damaged `Sign` |
|---:|---:|---:|---:|---:|
| 60 (before the practice) | −0.051403 | +0.612843 | +0.185954 | −0.053608 |
| 70 (the end of the practice) | **+0.445768** | +0.466733 | +0.364858 | −0.293524 |
| 80 | +0,227860 | +0,549802 | +0,048854 | −0,174776 |
| 90 | +0,129435 | +0,590315 | −0,046185 | −0,103695 |
| 100 | +0,109176 | +0,566127 | −0,088404 | −0,134603 |
| 110 (the entry into the window) | **+0.152289** | +0.621825 | −0.086935 | −0.146526 |

Over the first ten lessons of the tail the neighbouring row loses half of what it gained, over twenty
three quarters, further it holds at about +0.11…+0.15. The other row returns to the level of a clean
hundred-lesson other-row block (+0.612843 at lesson 60 against +0.621825 at lesson 110). The repairing
row goes negative.

## The repair of the repairing row worked, the transfer did not

| Model | The repairing `Abs` at the breakage | The final level of `Abs` | Answer | The rise of the neighbour |
|---|---:|---:|---:|---:|
| Arm A, a tail of ten | +0.027149 | +0.365503 | 22 of 23 | +0.143430 |
| **Arm B, a tail of forty** | **−0.086935** | **+0.425798** | 22 of 23 | **+0.001860** |

Arm B repaired **its own** row even better (a gain of +0.414575 against +0.336416) and at the same time
transferred nothing to the neighbour. This is one more separation: the quality of the repair of the corrected row itself
and the transfer of the correction to the neighbouring one are different quantities, and one does not predict the other.

The invariant of the repairing row is confirmed for the twelfth and the thirteenth time: an exit from the window at about zero
(+0.029086 and +0.011223) regardless of the entry, the end of the repair in the band +0.365…+0.506 with 22 of 23
right characters of the answer.

## The form of the repair: first up, then down

| Model | The first 10 lessons of repair | The next 50 |
|---|---:|---:|
| Arm A, a tail of ten | +0.103463 | +0.039966 |
| **Arm B, a tail of forty** | **+0.066542** | **−0.064682** |

Arm B raised the damaged row over the first ten lessons and then dropped it back by almost
as much. This is the most negative late stretch among all twelve models (the former
minimum is −0.033269 in experiment 119). That is, with a practice from long ago the repair does not simply fail to transfer:
a continuation of the repair **spoils** the neighbour.

## The board of the predictions

| Prediction | Expected | Received | Outcome |
|---|---|---|---|
| The main one: the rise of arm B | +0.050…+0.090 | +0.001860 | refuted |
| Rival 1: a plateau | not lower than +0.120 | +0.001860 | refuted |
| Rival 2: a break | not higher than +0.045 | +0.001860 | confirmed |
| 2. The built-in checks | 3220 and 840 values, 0 divergences, a match of the fingerprints | 0 and 0, both fingerprints matched | confirmed |
| 3. Lesson 110 of arm B: the other row is higher | +0.55…+0.75 | +0.621825 | confirmed |
| 3. Lesson 110 of arm B: the neighbouring row is lower | +0.05…+0.30 | +0.152289 | confirmed |
| 4. Lesson 110 of arm B: the damaged row is higher | −0.20…+0.05 | −0.146526 | confirmed |
| 5. The exit of both arms from the window | −0.05…+0.03 | +0.028311 and +0.027029 | confirmed |
| 6. The final level of the repairing row | +0.36…+0.51 with 22 of 23 | +0.365503 and +0.425798 with 22 of 23 | confirmed |
| 7. The form of the repair of arm B is more even | the first 10 below +0.080 | +0.066542 | confirmed |
| 8. The final level of the other row in arm B is higher | +0.33…+0.55 | +0.373489 | confirmed |

Of eleven statements recorded in advance nine were confirmed, two are refuted
(the main one and the first rival one). The mistake of the main prediction was in **the form of the curve**: I expected
a smooth decrease and received a break.

## Conclusions

1. **The window of a close practice is short.** Ten lessons of age are still the best point of all
   measured (+0.143430). Forty lessons of age are already zero (+0.001860). The break lies between
   ten and forty lessons.
2. **With an age of forty the transfer is worse than with an age of a hundred.** +0.001860 against +0.028757;
   the value matched the worst former model (+0.002593). There is nowhere further to fall: the curve comes
   to the floor already by the fortieth lesson and then simply does not change.
3. **The visible state at the breakage deceived again.** Arm B entered the window with a **less**
   damaged neighbour (−0.146526 against −0.311893) and transferred the repair seventy-seven times
   worse.
4. **The reset in the window is almost ideal, and the fate of the repair is already decided.** The difference at the entry is 0.165367, the difference
   at the exit 0.001282, the difference in the rise 0.141570. What determines the transfer is not visible in the advantage
   at all.
5. **The repair of its own row and the transfer to the neighbour are different things.** Arm B repaired its own row
   better (+0.414575) and transferred nothing.
6. **With a practice from long ago a continuation of the repair harms the neighbour.** The first ten lessons raised it
   by +0.066542, the following fifty dropped it by −0.064682.

For practice this means: when a model is corrected by further training, the close practice must be
**fresh**, within about ten lessons before the place of the breakage. After forty lessons it already does not
work, and further training of the corrected row does not repair the neighbouring rows but slightly spoils them.

## A new open question

The break is localized in the interval from ten to forty lessons: this is still wide for a practical
rule. The next step narrows it by one run with the same composition and the same total number of lessons
(a hundred other-row, ten neighbouring, 230 in total): a tail of **twenty** lessons against a tail of
**thirty**. If twenty give about +0.10 and thirty about zero, the break is named with a precision
of ten lessons, and the rule receives a number. If both give about zero, the break lies between
ten and twenty, and the rule becomes even stricter: the practice must be right next to it.

## The limits

One run per arm, there is no statistical error; however, the difference of +0.143430 against +0.001860
is two orders of magnitude larger than any spread observed between repetitions (the repetitions in this thread
matched bitwise). Two lengths of the tail are measured, ten and forty; the intermediate lengths are not
measured, so the break is localized to an interval and not named by a number. The points "an age of a hundred
lessons" are taken from experiments 119 and 120, where the close practice was its own row in a dose of 80 lessons and not
ten lessons of the neighbouring one; this is not an ideally comparable end of the scale. In both arms the row
`Magnitude` is not a clean held-out measure: it is trained on directly. The other row is one
specific row, the farthest one, `Negate`; it receives lessons in both arms and is not an untouched
control. One form of the error is a swap of the branches. All lessons have one rate, `3e-3`; preference
steps are not used, and the declared deviation from the card (`1e-5`) is recorded in
the passport of the run. The node records the right characters of the answer only for the repairing row.
The acquisition is common, 60 updates, 22 right characters of 23, there is no exact match of the answer.
The run took 1410 seconds. The product code was not changed; a transfer of the finding to the product is decided by Luba.
