# Experiment 120: the harm of other-row lessons is removed by the order: it is enough to let the model repeat its own row last before the breakage

The card: [COLLISION-REPAIR-FOREIGN-RECENCY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-FOREIGN-RECENCY-01.md).
The node: `experiments-v2/RP01-MICRO/CDG46`. The run: 2169.4 seconds, 4854 measuring
passes, 600 lessons in two arms, 60 updates of acquisition.

Experiment 119 removed the suspicion from the price of training on another row. Two explanations remained: what harms is the very fact
that other-row lessons existed somewhere, or that they were **the last** before the breakage. This experiment
separated them by a rearrangement: the composition of the lessons before the window matches completely in the arms, 80 lessons
of its own row and 100 lessons of the other row, only the order differs.

**The answer: the order decides.** The arm where its own row was repeated last raised
the damaged neighbour by **+0.120240** against **+0.028757** of the arm with the same lessons in
the reverse order. This is 4.2 times more and gets exactly into the band of the models that did not receive other-row
lessons at all. The main prediction of the card (+0.11…+0.17) came true.

## The first check of the card: the composition of both arms from the labels of the lessons

| Arm | Lessons 1–100 | Lessons 101–180 | The window 181–240 | The repair 241–300 |
|---|---|---|---|---|
| A, other-row lessons last | 80 `corrected` + 20 `pre-far` | 80 `pre-far` | 15 `stale`, 15 `corrected`, 15 `stale-second`, 15 `corrected-second` | 60 `corrected` |
| B, its own row last | 100 `pre-far` | 80 `corrected` | the same 15/15/15/15 | 60 `corrected` |

The total over the whole arm is the same for both: 155 lessons `corrected`, 100 `pre-far`, 15 `stale`,
15 `stale-second`, 15 `corrected-second`. There is not a single one of the filler `filler-far`. The composition
matches completely; only the order of the two blocks before the window differs, as the card
required.

## The built-in check

| Check | Values compared | Divergences |
|---|---:|---:|
| All 300 lessons of the arm "other-row lessons last" against the arm "expensive other-row lessons" of experiment 119 | 4200 | **0** |

The fifty-fifth exact reproduction in a row in this thread.

## The main yardstick: the rise of the damaged row `Sign` over sixty lessons of repair

| Model | Other-row lessons | Where they stand | Rise | Transfer: the rise ÷ the gain of its own row |
|---|---:|---|---:|---:|
| The long window, experiment 117 | 0 | — | +0.172254 | 0.330 |
| A hundred lessons to its own row, experiment 118 | 0 | — | +0.158957 | 0.382 |
| **Its own row last, experiment 120** | **100** | **first** | **+0.120240** | **0.266** |
| The short window, experiment 116 | 0 | — | +0.113648 | 0.222 |
| Expensive other-row lessons, experiments 118–120 | 100 | last | +0.028757 | 0.061 |
| Cheap other-row lessons, experiment 119 | 100 | last | +0.002593 | 0.005 |

The table divides in two exactly by one feature, **what the model learned last before
the breakage**. All models whose last text was the right text of the repairing row lie in
the band +0.11…+0.17 and transfer from 22 to 38 per cent of their repair to the neighbour. Both models
whose last lessons were other-row lessons lie at +0.003…+0.029 and transfer from 0.5 to 6
per cent. The new arm with the same hundred other-row lessons but moved to the beginning got into
the first group.

## What exactly the rearrangement did

| Quantity | Arm A, other-row lessons last | Arm B, its own row last |
|---|---:|---:|
| The repairing row `Abs` at the entry into the window | +0.161631 | **+0.715577** |
| Its answer at the entry into the window | 10 characters of 23 | **22 of 23** |
| The worst answer inside the window | 14 of 23 | **20 of 23** |
| The lowest point of `Sign` in the window | −0.101572 (lesson 187) | −0.169629 (lesson 183) |
| The rise over the first 10 lessons of repair | +0.051667 | **+0.083001** |
| The rise over the next 50 lessons | **−0.022910** | **+0.037239** |
| The outside row `Magnitude` at the end | +0.013657 | **+0.248596** |

The form of the repair changed too. Where the other-row lessons were last, the rise runs out of breath over
the first ten and then goes back, a hill. Where its own row was last, the rise
goes on for all sixty lessons, as in all models without other-row lessons.

## Training on another row is erased almost completely

A side finding visible only in this order. In arm B a hundred lessons of the other row raised its
own advantage from −0.069553 to **+0.630452**: the row was learned. Then 80 lessons
of its own row returned it to **−0.059343**, that is below the level from which it started.
Eighty lessons of a different row erased almost the whole result of a hundred lessons.

There was no such erasure in arm A: there the other row was learned last and entered the window at
+0.665309, and by the end of the run stayed at +0.294803.

## The repaired row itself is repaired equally, now on seven models

| Model | The gain of `Abs` over 60 lessons of repair | The final level |
|---|---:|---:|
| The long window, experiment 117 | +0.522614 | +0.463443 |
| The short window, experiment 116 | +0.511945 | +0.449734 |
| Cheap other-row lessons, experiment 119 | +0.482055 | +0.505138 |
| Expensive other-row lessons, experiments 118–120 | +0.475291 | +0.411111 |
| **Its own row last, experiment 120** | **+0.451314** | **+0.391121** |
| A hundred lessons to its own row, experiment 118 | +0.416470 | +0.436928 |

The gain lies in a narrow band of +0.42…+0.52 for all seven measured models, the final answer
is 22 characters of 23 everywhere. And the share that goes to the damaged neighbour differs **66-fold**.
The seventh confirmation: **a row is always repaired equally, but this repair transfers haphazardly,
and the order of the lessons decides more than their composition.**

## The pit turned out negative again

In both arms the damaged row entered the window already below zero: −0.026479 in arm A and
−0.019059 in arm B. Therefore the "pit" came out negative (−0.019697 and −0.010532), and the share
won back is meaningless. Exactly for such a case the card in advance declared the absolute rise the main
yardstick; without this replacement the experiment would have to be read through a meaningless number
of minus eleven hundred per cent.

## My predictions

| No. | What I declared | What came out | Outcome |
|---|---|---|---|
| 1 (main) | the rise in arm B +0.11…+0.17; the freshness of the last practice decides | +0.120240 | **confirmed** |
| 1 (rival) | if the very fact of other-row lessons decides, below +0.06 | +0.120240 | refuted, as expected |
| 2 | at lesson 100 in arm B `Abs` is not higher than +0.30, the answer is not more than 16 characters | +0.146286, 11 characters | **confirmed** |
| 3 | at lesson 180 `Abs` ≥ +0.85, the answer 22 of 23 | +0.715577, 22 of 23 | **half**: the answer is guessed, the advantage is not |
| 4 | a pit of +0.14…+0.20, an exit from the window at about −0.04 | a pit of −0.010532, an exit of −0.008527 | **refuted** |
| 5 | the gain of `Abs` +0.40…+0.53, the end +0.40…+0.51 | the gain +0.451314, the end +0.391121 | **half**: the gain is guessed, the end is a hundredth below the band |

Of five declared predictions two came true completely, two by half, one is refuted.
The main one came true for the first time in several experiments.

## What follows from this

1. **The harm of other-row lessons is reversible.** The same composition of the lessons in a different order gives a 4.2 times
   larger transfer of the repair. Other-row lessons in the past almost do not hinder by themselves.
2. **The last practice before the breakage decides.** It is enough to let the model repeat the very
   row by whose right text it will later be repaired.
3. **A full recovery is not required.** Before the window the repairing row in arm B stood at
   +0.7157, noticeably lower than +0.9558 of the models without other-row lessons, and this was already enough
   to get into their band of the transfer.
4. **Training on another row is erased quickly.** Eighty lessons of its own row brought the result
   of a hundred lessons of the other row almost to nothing (+0.630452 → −0.059343). This explains the first item too: by the beginning
   of the window little of the training on the other row remains.
5. **The form of the repair is a part of the result.** A hill (a rise, then a fall back) occurs only
   where the other-row lessons stood last; with its own row last the rise goes on for all
   sixty lessons.
6. **A practical sign for the product** (the decision about a transfer is Luba's): before correcting
   a model by further training on a corrected example, let it repeat exactly the material
   by which you will correct. Outside lessons made earlier are forgiven; outside
   lessons directly before the correction are not.

**A new open question.** How many lessons of its own row are needed to remove the harm? Here there
were eighty, and they returned the advantage to +0.7157. This is separated by arms with 10, 20 and 40
lessons of its own row after the same hundred other-row ones: both the threshold will be visible and whether the transfer follows
the recovery of the advantage or the very fact of the last practice.

## The limits

One run per arm, there is no statistical error. The rearrangement changes not only the freshness but
also the state of the model at the entry into every block: in arm B the other-row lessons started from the acquired
state, in arm A from the state after 80 lessons of its own row, so their price and trace
differed. The experiment does **not completely separate** the freshness and the state at the entry into the window: arm B
entered the window both fresher and more intact at the same time. The next experiment with a different length of the last
block will separate them more exactly. The other row is one specific row, the farthest one, `Negate`; the fourth
row receives lessons in both arms and is not an untouched control. The share of the pit
won back is meaningless in both arms (the pit is negative) and is not used in the conclusions. One form
of the mistake, a swap of the branches. All lessons have one rate, `3e-3`; preference steps are not
used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate, so the numbers
refer to these rows and this rate, and only the sign transfers. The node records the right characters
of the answer only for the repairing row. The acquisition is common, 60 updates, 22
right characters of 23, there is no exact match of the answer. The model and the lessons are inherited from
experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.
