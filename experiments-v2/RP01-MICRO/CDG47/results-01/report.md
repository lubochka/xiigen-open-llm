# Experiment 121: ten lessons of its own row are enough to return three quarters of the transfer of the repair

The card: [COLLISION-REPAIR-OWN-ROW-DOSE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-OWN-ROW-DOSE-01.md).
The node: `experiments-v2/RP01-MICRO/CDG47`. The run: 1651.2 seconds, 3974 measuring
passes, 490 lessons in two arms, 60 updates of acquisition.

Experiment 120 proved that the harm of a hundred other-row lessons is reversible by the order: it is enough to let the model
repeat its own row last before the breakage. But there were eighty such lessons there, and
nothing was measured between zero and eighty. This experiment sets two intermediate
points, ten lessons and forty, with a completely identical beginning of the stream.

**The answer: the curve saturates very early.** Ten lessons of its own row give **+0.091929**,
three quarters of what eighty give. Forty give **+0.115492**, that is practically everything.
The main prediction of the card (+0.06…+0.11 and +0.11…+0.17) came true in both arms.

## The first check of the card: the composition of both arms from the labels of the lessons

| Arm | Lessons 1–100 | The block of its own row | Window | Repair | Total |
|---|---|---|---|---|---:|
| A, ten lessons | 100 `pre-far` | 10 `corrected` (101–110) | 15/15/15/15 | 60 `corrected` | 230 |
| B, forty lessons | 100 `pre-far` | 40 `corrected` (101–140) | 15/15/15/15 | 60 `corrected` | 260 |

There is not a single one of the filler `filler-far`, and not a single slow lesson `pre-far-slow`.
The composition matches the one declared in the card completely.

## The built-in check

| Check | Values compared | Divergences |
|---|---:|---:|
| The first 110 lessons of arm A against the arm "its own row last" of experiment 120 | 1540 | **0** |
| The first 140 lessons of arm B against the same arm of experiment 120 | 1960 | **0** |
| The first 100 lessons of arm A against arm B | 1400 | **0** |

The card named in advance the exact numbers at the last lesson before the window of every arm, and they
repeated digit for digit: in arm A at lesson 110 `Abs` = +0,556284, `Sign` = +0.014833,
`Negate` = +0.278327, the answer 22 characters of 23; in arm B at lesson 140 `Abs` = +0.702322,
`Sign` = −0,035748, `Negate` = −0.021974, the answer 22 of 23. These are the fifty-sixth, the fifty-seventh
and the fifty-eighth exact comparisons in a row in this thread.

## The main yardstick: the rise of the damaged row `Sign` over sixty lessons of repair

| Model | Other-row lessons | Own-row lessons after them | Rise | Share of the result of eighty lessons |
|---|---:|---:|---:|---:|
| The long window, experiment 117 | 0 | — | +0.172254 | — |
| A hundred lessons to its own row, experiment 118 | 0 | — | +0.158957 | — |
| Its own row last, experiment 120 | 100 | 80 | +0.120240 | 100 % |
| **Forty lessons of its own row, experiment 121** | **100** | **40** | **+0.115492** | **96 %** |
| The short window, experiment 116 | 0 | — | +0.113648 | — |
| **Ten lessons of its own row, experiment 121** | **100** | **10** | **+0.091929** | **76 %** |
| Expensive other-row lessons, experiments 118–120 | 100 | 0 (a reference) | +0.028757 | 24 % |
| Cheap other-row lessons, experiment 119 | 100 | 0 (a reference) | +0.002593 | 2 % |

The gain by the steps of the dose: from zero to ten lessons **+0.063172**, from ten to forty
**+0.023563**, from forty to eighty **+0.004748**. Almost the whole benefit comes over the first
ten lessons.

## Which part of the difference can honestly be ascribed to the dose

The arms differ not only in the length of the block of its own row but also in the total number of lessons before the window:
110 against 140. Experiment 118 measured the price of the volume separately: a hundred extra lessons of its own row
raised the transfer from +0.113648 to +0.158957, that is about +0.00045 per lesson. On a difference of
thirty lessons this gives about **+0.014** of the observed **+0.0236**, that is more than
half of the difference between ten and forty lessons may be the volume and not the dose. Therefore
this experiment does not cleanly separate the step "ten → forty", and the conclusion about it stays weak.

The step "zero → ten" is separated cleanly and even with a margin against itself: arm A received before the window
**seventy lessons fewer** than the zero reference (110 against 180) and still raised
the transfer threefold. The volume works here against the observed effect and not for it.

## The advantage of the repairing row does not help the transfer and is not needed

Two points next to each other answer the second half of the question of the card.

| Model | The advantage of `Abs` at the entry into the window | What the model learned last | Transfer |
|---|---:|---|---:|
| Cheap other-row lessons, experiment 119 | **+0.968667** | the other row | **+0.002593** |
| Ten lessons of its own row, experiment 121 | **+0.556284** | its own row | **+0.091929** |

A high advantage of the repairing row does not buy a transfer: in experiment 119 it was almost
maximal, and the transfer turned out zero. And a recovered advantage is not needed for the transfer:
here it is half as high at the entry into the window as for the clean models (+0.9558), and noticeably lower than for
eighty lessons (+0.7156), and the transfer is already three quarters full.

The third quantity answers the same way. At lesson 110 the other row `Negate` keeps its own advantage
still high, +0.278327 of the +0.630452 raised by a hundred lessons, that is the training on the other row is erased
by less than half, and the transfer has already returned. **A complete erasure of the training on the other row is not
required.** The second rival prediction of the card is refuted.

## The form of the repair returns already at ten lessons

| Model | The rise over the first 10 lessons of repair | The rise over the next 50 |
|---|---:|---:|
| Its own row last, experiment 120 | +0.083001 | **+0.037239** |
| Forty lessons of its own row, experiment 121 | +0.076744 | **+0.038748** |
| Ten lessons of its own row, experiment 121 | +0.050475 | **+0.041453** |
| Expensive other-row lessons, experiments 118–120 | +0.051667 | **−0.022910** |
| Cheap other-row lessons, experiment 119 | +0.035863 | **−0.033269** |

A hill, a rise over the first ten and a fall back over the remaining fifty, occurs only
where the other-row lessons were last. For both new arms the model's own row was enough to keep the rise
going for all sixty lessons. Ten lessons are enough for this too.

## A side finding: the first lessons of its own row first drop the neighbour

| Lesson | What is learned | `Abs` | `Sign` | `Negate` | Answer |
|---:|---|---:|---:|---:|---:|
| 100 | the last other-row one | +0.146286 | −0.028468 | +0.630452 | 11 of 23 |
| 101 | its own row | +0.341405 | −0.053328 | +0.585604 | 15 of 23 |
| 105 | its own row | +0.611916 | **−0.154434** | +0.382933 | 22 of 23 |
| 110 | its own row | +0.556284 | **+0.014833** | +0.278327 | 22 of 23 |

The damaged neighbour `Sign` first falls through to −0.154434 at the fifth lesson and only then
comes out above zero. That is, ten lessons are not "helped a tiny bit" but a full cycle:
a fall and a return. This explains why five lessons, at which the advantage of the repairing row is already
almost restored, would not be enough: the neighbour is at the bottom at this moment.

## The repaired row itself: the final level is more stable than the gain

| Model | The gain of `Abs` over 60 lessons of repair | The final level |
|---|---:|---:|
| The long window, experiment 117 | +0.522614 | +0.463443 |
| The short window, experiment 116 | +0.511945 | +0.449734 |
| Cheap other-row lessons, experiment 119 | +0.482055 | +0.505138 |
| Expensive other-row lessons, experiments 118–120 | +0.475291 | +0.411111 |
| Its own row last, experiment 120 | +0.451314 | +0.391121 |
| **Ten lessons of its own row, experiment 121** | **+0.430167** | **+0.426793** |
| A hundred lessons to its own row, experiment 118 | +0.416470 | +0.436928 |
| **Forty lessons of its own row, experiment 121** | **+0.365804** | **+0.402229** |

On nine models the final level lies in a narrow band of **+0.39…+0.51**, and the gain
diverged more widely, from +0.37 to +0.52, because it also depends on the bottom from which the row
starts. The stable quantity is exactly the final level, and this is a clarification of the former reports:
the band of the gain "+0.42…+0.52", which was named five times in a row, is broken from below in this experiment.
The final answer is 22 characters of 23 everywhere. And the share of this repair that goes to the damaged
neighbour still differs **46-fold** (from +0.002593 to +0.120240).

## My predictions

| No. | What I declared | What came out | Outcome |
|---|---|---|---|
| 1 (main) | arm A +0.06…+0.11, arm B +0.11…+0.17 | +0.091929 and +0.115492 | **confirmed** |
| 1 (rival 1) | both in +0.11…+0.17 and will diverge by less than 0.03 | diverged by 0.0236, but arm A is below the band | refuted by half |
| 1 (rival 2) | arm A below +0.06 | +0.091929 | refuted, as expected |
| 2 | the exact values at lessons 110 and 140 | matched digit for digit | **confirmed** |
| 3 | an exit from the window of −0.05…+0.01; the pit of A is positive, of B about zero | −0.004963 and −0.014618; the pits +0.019796 and −0.021130 | **confirmed** |
| 4 | the gain of `Abs` +0.40…+0.53, the end +0.38…+0.51, the answer 22 of 23 | A: +0.430167 and +0.426793; B: **+0.365804** and +0.402229 | **half**: in arm B the gain is below the band |
| 5 | `Negate` at the end: A +0.05…+0.25, B −0.10…+0.05 | +0.074206 and +0.020166 | **confirmed** |

Of five declared predictions four came true completely, one by half. This is the best
result over the last experiments, and it was obtained on predictions declared before the launch.

I note separately that the reasoning behind the main prediction did not fully hold. I relied on
the moments of the optimizer: the coefficient of the second moment, 0.95, leaves after ten lessons about
60 per cent of the other-row history, which would predict about 40 per cent of the result
at ten lessons. In fact it came out 76 per cent, faster than the second moment fades and closer
to the first moment with a coefficient of 0.9 (after ten lessons 35 per cent remains). The right
sign, an overstated deficit.

## What follows from this

1. **Ten lessons are already almost everything.** Three quarters of the transfer return over ten repetitions
   of the very material by which the correction is later done. This is the cheapest of the ways found in the thread
   not to lose the transfer of the repair.
2. **Forty lessons pick up the rest,** but more than half of this addition may be explained
   simply by a larger volume of training and not by the dose. This experiment does not cleanly separate the step
   "ten → forty".
3. **The advantage of the repairing row is not the quantity that the transfer follows.** It is not sufficient
   (experiment 119: +0.9687 with a transfer of +0.0026) and not necessary (here: +0.5563 with a transfer
   +0,0919).
4. **Training on the other row does not have to be erased.** At lesson 110 the other row still holds +0.2783 of
   the raised +0.6305, and the transfer has already returned by three quarters.
5. **The form of the repair is repaired together with the transfer.** The hill, a rise and a fall back, disappears already at
   ten lessons of its own row.
6. **The final level of the repaired row is more stable than the gain.** Nine models: +0.39…+0.51 by
   the level against +0.37…+0.52 by the gain. The former band of the gain in the reports should be read
   as less reliable.
7. **A practical sign for the product** (the decision about a transfer is Luba's): before correcting a model
   by further training on a corrected example, give it about ten repetitions of the same material.
   This is enough for the repair to transfer to the neighbouring damaged places almost as
   well as in a model that did not learn anything unrelated at all.

**A new open question.** Must the last practice be the practice of exactly the row
by which the repair is later done, or is it enough that the last lessons are not other-row lessons? This is separated
by two arms with ten lessons each before the window after the same hundred other-row ones: in one it is the repairing row
`Abs` (already measured, +0.091929, and serves as a built-in check), in the other the outside
row `Magnitude`, "the same rule, another name". If the second arm also gives about +0.09,
the rule is simple: do not train on another row right before the correction. If it stays at about +0.03,
exactly the material by which the correction is done must be repeated.

## The limits

One run per arm, there is no statistical error. The arms differ not only in the dose but also
in the total number of lessons before the window (110 against 140); the estimate of the price of the volume from experiment 118 covers
more than half of the difference between them, so the step "ten → forty" is not separated. The zero point
of the curve is a reference and not a measurement: in it eighty lessons of its own row stand before the other-row ones and
not after; it also has seventy more lessons before the window, that is the comparison with it
understates the effect of the dose and does not overstate it. The other row is one specific row, the farthest one, `Negate`;
the fourth row receives lessons in both arms and is not an untouched control. The share
of the pit won back is meaningless in both arms (in arm A the pit is small and positive, in arm B
negative) and is not used in the conclusions. One form of the error is a swap of the branches. All lessons
have one rate, `3e-3`; preference steps are not used. Experiments 87 and 97–99 showed
that the numbers are tied to the row and to the rate, so the numbers refer to these rows and this
rate, and only the sign transfers. The node records the right characters of the answer only for
the repairing row. The acquisition is common, 60 updates, 22 right characters of 23, there is no exact
match of the answer. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to
the product is decided by Luba.
