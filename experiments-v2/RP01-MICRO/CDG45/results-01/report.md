# Experiment 119: the price of training on another row has nothing to do with it: the transfer of the repair is killed by the other-row lessons themselves, even almost free ones

The card: [COLLISION-REPAIR-FOREIGN-COST-VS-FACT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-FOREIGN-COST-VS-FACT-01.md).
The node: `experiments-v2/RP01-MICRO/CDG45`. The run: 1834.9 seconds, 4854 measuring
passes, 600 lessons in two arms, 60 updates of acquisition.

Experiment 118 found that a hundred lessons of another row right before the breakage cut the transfer of the repair to
the damaged neighbour sixfold. But "learned another row" meant two things at once there: **the fact** that
the lessons went not to the row by which the repair is later done, and **the price**: the model was grossly
wrong on that other row and shifted very strongly. This experiment separated them: both arms received one and
the same hundred lessons of the same other row at the same place of the stream, and only the rate
of these hundred lessons differed, that is the size of the shift.

**The answer: the price has nothing to do with it.** The cheap arm left the model practically intact, and the transfer
of the repair did not grow in it but fell almost to zero: **+0.002593** against +0.028757 of the expensive
arm and +0.158957 of the arm without other-row lessons at all. My main prediction (+0.13…+0.18)
is refuted; the rival prediction recorded next to it (below +0.06) was confirmed.

## The first check of the card: the composition of both arms from the labels of the lessons

| Arm | Before the window | The window, lessons 181–240 | The repair, 241–300 | Total |
|---|---|---|---|---|
| A, expensive other-row | 80 `corrected` + 100 `pre-far` | 15 `stale`, 15 `corrected`, 15 `stale-second`, 15 `corrected-second` | 60 `corrected` | 300 |
| B, cheap other-row | 80 `corrected` + 100 `pre-far-slow` | the same 15/15/15/15 | 60 `corrected` | 300 |

There is not a single one of the filler `filler-far` in either arm, as the card required. The windows
match completely; only the hundred lessons before the window differ, and only in the rate.

## The built-in checks: four of four

| Check | Values compared | Divergences |
|---|---:|---:|
| All 300 lessons of the expensive arm against the arm "a hundred lessons to another row" of experiment 118 | 4200 | **0** |
| The first 80 lessons of arms A and B with each other | 1120 | **0** |
| The first 80 lessons of the expensive arm against experiment 118 | 1120 | **0** |
| The first 80 lessons of the cheap arm against the arm "a hundred lessons to its own row" of experiment 118 | 1120 | **0** |

The complete match of the expensive arm with experiment 118 is the fifty-fourth exact
reproduction in a row in this thread.

## How cheap the cheap arm came out

| What we measure | Expensive other-row lessons | Cheap other-row lessons |
|---|---:|---:|
| The loss at the first other-row lesson | 5.4228 | 5.4228 |
| The loss at the hundredth other-row lesson | 0.0070 | 4.6225 |
| The loss at the last other-row lesson | 0.0002 | 2.0637 |
| The shift of the other row's own advantage over a hundred lessons | **+0.928379** | **+0.334080** |
| The shift of the repairing row `Abs` | −0.794148 | **+0.012888** |
| The shift of the row to be damaged, `Sign` | −0.190898 | **−0.013224** |
| The shift of the outside row `Magnitude` | −0.082768 | **+0.012167** |
| The answer of the repairing row at lesson 180 | 10 characters of 23 | **22 of 23** |
| The length of the vector being trained at lesson 180, input/output | 15.7912 / 7.8313 | **14.6787 / 6.3990** |

The length of the vector being trained at lesson 80, common for both arms, is 14.6571 / 6.3812. That is
after a hundred cheap lessons it grew by 0.15 per cent, and after a hundred expensive ones by 7.7 and 22.7
per cent.

**An honest deviation from what was declared.** My third prediction said that the other row
would stay negative in the cheap arm, in the band −0.26…−0.10, because a hundred lessons at a hundredth
of the rate would give a shift of about one full lesson (+0.08). It went positive, to
+0.071010, having shifted by 0.334. So a hundred small consistent steps accumulate
noticeably better than it seemed to me: they gave not one full lesson but about four, and a third
of the shift that a hundred full lessons gave. The arm is still **three times cheaper** than the expensive one and
left the model intact by all other measures, but the band that I declared was wrong.

## The main yardstick: the rise of the damaged row `Sign` over sixty lessons of repair

| Model | Before the repair | Own-row lessons | Other-row lessons | Pit | **Rise** | The share of the pit |
|---|---:|---:|---|---:|---:|---:|
| The short window, experiment 116 | 140 | 95 | 0 | +0.208519 | **+0.113648** | 54.5 % |
| The long window, experiment 117 | 240 | 120 | 0 | +0.191092 | **+0.172254** | 90.1 % |
| A hundred lessons to its own row, experiments 117 and 118 | 240 | 195 | 0 | +0.164159 | **+0.158957** | 96.8 % |
| A hundred expensive other-row lessons, experiments 118 and 119 | 240 | 95 | 100 expensive | −0.019697 | **+0.028757** | meaningless |
| **A hundred cheap other-row lessons, experiment 119** | 240 | 95 | 100 cheap | +0.141602 | **+0.002593** | 1.8 % |

The spread of the rise between the top and the bottom of the table is **66 times**. All three models without other-row lessons
lie in a narrow band of +0.11…+0.17. Both models with other-row lessons lie in the band +0.003…+0.029.
The price of these lessons differed threefold, yet the result is almost zero for both alike.

## The decisive comparison: one and the same practice of its own row, the difference is only in the other-row lessons

The short window of experiment 116 and the cheap arm of this experiment are built almost identically: **one and
the same 95 lessons of the right text of the repairing row before the repair** (80 before the window and 15 inside it),
**one and the same window** of 60 lessons with the same dose of spoiling, **the same 60 lessons of repair**. The difference
is exactly one: in the cheap arm a hundred almost free
other-row lessons are inserted between the lessons before the window and the window.

| | The short window, experiment 116 | Cheap other-row ones, experiment 119 |
|---|---:|---:|
| The level of `Sign` before the window | +0.164419 | +0.151195 |
| The level of `Sign` at the exit from the window | −0.044101 | +0.009593 |
| Pit | +0.208519 | +0.141602 |
| **The rise over 60 lessons of repair** | **+0.113648** | **+0.002593** |
| The rise over the first 10 lessons of repair | +0.081191 | +0.035863 |
| The rise over the next 50 lessons | +0.032457 | **−0.033269** |

The insertion of a hundred other-row lessons cut the transfer of the repair **44-fold**, although these lessons themselves almost did not
shift the model. The model also became a hundred lessons older, and experiment 117 showed that the age
**helps** the repair and does not hinder it. That is, the result was obtained against the direction of the only
known helping factor.

## The repaired row itself is repaired equally everywhere, now on five models

| Model | The level of `Abs` at the exit from the window | The level at the end | **Gain** | Transfer: the rise of the neighbour ÷ the gain |
|---|---:|---:|---:|---:|
| The short window, experiment 116 | −0.062211 | +0.449734 | +0.511945 | 0.222 |
| The long window, experiment 117 | −0.059171 | +0.463443 | +0.522614 | 0.330 |
| A hundred lessons to its own row | +0.020459 | +0.436928 | +0.416470 | 0.382 |
| A hundred expensive other-row lessons | −0.064180 | +0.411111 | +0.475291 | 0.061 |
| A hundred cheap other-row lessons | +0.023083 | +0.505138 | +0.482055 | **0.005** |

The gain of the repaired row's own advantage lies in a narrow band of **+0.42…+0.52** for all
five models, the final answer is 22 characters of 23 everywhere. And the share of this repair that goes to
the damaged neighbour differs **71-fold**. This is the same finding as in experiment 118, but
now it holds on five models and on a spread twice as large: **a row is always repaired
equally, but this repair transfers haphazardly**.

## The model after a hundred cheap lessons looks the same but behaves differently

At lesson 180 the cheap arm is almost indistinguishable by all recorded measures from itself at
lesson 80: the repairing row +0.968667 against +0.955779, the outside one +0.159563 against +0.147397,
the one to be damaged +0.151195 against +0.164419, the answer 22 of 23 in both cases, the length of the
vector being trained differs in the third digit. Only the other row shifted: −0.263070 → +0.071010.

And still this is a **different** model. The same window of spoiling drops it differently (a pit of +0.1416 against
+0.2085 in experiment 116), and the very same repair raises the neighbour 44 times more weakly. So my
measures (the advantages of three rows, the length of the vector being trained and the number of right characters) do not see
the change that decides the matter.

## A candidate that I checked and weakened: the optimizer state

The most tempting explanation: the cheap lessons almost did not move the weights, but a hundred large
gradients of the other row retuned the inner accumulators of the optimizer, and then it steps differently.
It does not survive a numerical check. The accumulator of the second moment fades with a coefficient of
0.95 per step, that is over 60 lessons of the window 0.95⁶⁰ ≈ **4.6 per cent** of the other row's contribution remains, and
by the beginning of the repair even less. And the effect is visible exactly in the phase of the repair, 60–120 steps
after the last other-row lesson. Therefore the optimizer state does not hold up as the only
cause; it cannot be excluded completely, because there was no direct check, a reset of the accumulators
before the window, in this run.

## The bottom of the pit: the constancy finally broke

Four windows sixty lessons long ended at −0.044101 (experiment 116), −0.044462 (experiment 118,
its own row), −0.006783 (expensive other-row lessons) and **+0.009593** (cheap other-row lessons). I predicted that
the bottom would return to −0.044 for an intact model, and was wrong. The match of the first two to the fourth digit
turned out a coincidence of two cases and not a law: the exit from the window depends on what the model
learned before it.

## The form of the repair: in both arms with other-row lessons it is a hill

| Lessons of repair | Expensive other-row ones | Cheap other-row ones | A hundred lessons to its own row |
|---|---:|---:|---:|
| The first 10 | +0.051667 | +0.035863 | +0.123819 |
| The next 50 | −0.022910 | −0.033269 | **+0.035138** |

Where there were no other-row lessons, the repair keeps raising the neighbour for all sixty lessons.
Where there were some, the rise runs out of breath over the first ten and then goes back down, eating
two thirds and more of what was already gained. The form is the same in the expensive and in the cheap arm: one
more argument that the point is not the price.

## My predictions

| No. | What I declared | What came out | Outcome |
|---|---|---|---|
| 1 (main) | the rise in the cheap arm +0.13…+0.18; the price cuts | +0.002593 | **refuted** |
| 1 (rival) | if the very fact cuts, below +0.06 | +0.002593 | **confirmed** |
| 2 | at lesson 180: `Abs` ≥ +0.90, the answer 22 of 23, `Sign` +0.14…+0.17 | +0.968667, 22 of 23, +0.151195 | **confirmed completely** |
| 3 | the other row will stay negative, −0.26…−0.10 | +0.071010 | **refuted** |
| 4 | a pit of +0.14…+0.19 and an exit from the window at about −0.04 | a pit of +0.141602, an exit of +0.009593 | **half**: the pit is guessed, the exit is not |
| 5 | the gain of the repaired row +0.40…+0.53, the end +0.40…+0.47 | the gains +0.475291 and +0.482055; the ends +0.411111 and +0.505138 | **half**: the gains are guessed, one end is above the band |

Of five declared predictions one came true completely. The main one is refuted, and refuted
in favour of the variant that I myself recorded next to it as a rival one.

## What follows from this

1. **The price of training on another row does not explain the loss of the transfer.** A three times smaller shift did not return
   the transfer but gave a result ten times worse than the expensive arm. The version on which my
   main prediction was built is closed.
2. **A shortage of practice of the repairing row does not explain it either.** The same 95 lessons of its own row without
   other-row lessons give +0.113648 (experiment 116); with them, +0.002593. The number of lessons is one and the same.
3. **What remains is the very fact of other-row lessons in the stream.** A hundred lessons addressed to another row break
   the ability of the repair to transfer to the neighbour even when they change almost nothing in the model
   by all measures that the node records.
4. **The repair and the transfer are two different things.** A row is repaired equally in all five models
   (a gain of +0.42…+0.52), and the share that goes to the neighbour varies 71-fold. One must not judge
   the health of the neighbours by how well the row itself was repaired.
5. **A practical sign for the product** (the decision about a transfer is Luba's): if a model is corrected
   by further training on a corrected example, outside lessons between the past practice of this
   example and the correction cost a lot, not in that they spoil the model but in that the correction
   stops spreading to kindred places. The cheapness of an outside lesson does not protect.
6. **My measures are insufficient.** The change that decides the matter is invisible in the advantages of three
   rows, in the length of the vector being trained and in the number of right characters. The next instrument must
   record something more.

**A new open question.** Is it important that the other-row lessons stand **directly before** the window,
or is it enough that they existed at all? This is separated by an arm where the same hundred other-row lessons
are moved to the very beginning of the stream, and eighty lessons of its own row go right before the window.
If the transfer returns, the point is the freshness of the last practice; if it stays zero, the point is
the very presence of other-row lessons anywhere before the repair.

## The limits

One run per arm, there is no statistical error. The cheapness is made by lowering the rate a hundred
times and not by selecting a text; the accumulated shift came out three times smaller than the expensive one but not zero
(+0.334 against +0.928), so "almost free" here means exactly this number and not zero.
The experiment separates the price of the shift from the number of lessons of the repairing row but does **not** separate cheap
training on another row from no training at all: there is no direct check that skips the hundred lessons in this run,
it is replaced by the comparison with experiment 116, which has a different total age (140 against 240) and
a different place of the window in the stream. The optimizer-state explanation is weakened by a calculation of the decay but not
excluded by a measurement. The other row is one specific row, the farthest one, `Negate`; for a closer
row both the price and the transfer would be different. The fourth row receives lessons in both arms and
stops being an untouched control; its own advantage grew by the end to +0.294803 and
+0.329017 without a single lesson addressed to it after the 180th. The share of the pit won back is meaningless in the expensive
arm (the pit is negative) and is given only for the others. One form of the mistake,
a swap of the branches. All other lessons have one rate, `3e-3`; preference steps are not
used. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate, so the numbers
refer to these rows and these rates, and only the sign transfers. The node records the right characters
of the answer only for the repairing row. The acquisition is common, 60 updates, 22
right characters of 23, there is no exact match of the answer. The model and the lessons are inherited from experiments
57, 69, 73 and 88. A transfer to the product is decided by Luba.
