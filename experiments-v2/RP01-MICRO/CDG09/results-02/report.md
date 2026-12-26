# Experiment 83: my recommendation "roll back and do not treat" is refuted: with the same late detection and the same budget a repair of the whole set gives 119.5 % of the reference point instead of minus 6.5 %

24 October 2026, the run `results-02` (the corrected one; the first run `results-01` failed
the built-in check and is kept as a proof of a defect). The topic of the training is the documentation
of C# code. The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED_AFTER_FIX`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: my prediction (+0.3…+0.6) was not confirmed, and together with it
the recommendation from experiment 82 is refuted.

The raw files: [the summary](n63c-probe.json),
[the arm where the whole repair goes to one row](A_late_repair_target_only/dose-curve.json),
[the arm where the repair goes to the whole set](B_late_repair_full_set/dose-curve.json),
[the work log](progress.log),
the first, defective run: [results-01](../results-01/),
the card: [COLLISION-LATE-REGRESSION-SET-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-LATE-REGRESSION-SET-01.md).

## First about my mistake

The first run **failed the second built-in check: 651 divergences** in the first eighty
lessons. The cause is a defect in my code: the round-robin distribution of the repair was applied to **all** lessons
of repair, including those that go inside the cycles **before** the source is switched off. Arm B was treated
with the check set from the eleventh lesson instead of the eighty-first, and the arms came to
the moment of the switching off in different states: the sum of the set at the 80th lesson is +1.3353 against −0.2066.
They could not be compared on the question of the card.

The correction: the distribution over the set is switched on only when the source is already silent. After it both
checks are clean (see below). The first run is kept whole: it is a proof of a defect and
a lawful side observation (the section at the end).

## Both built-in checks are passed

All two hundred lessons of arm A matched the arm of the large budget of experiment 82 **byte for byte over all
eleven fields**. The first eighty lessons of arm B matched the arm of five cycles of experiment 73,
zero divergences; additionally the first eighty lessons of arms A and B matched each other.
The arms come to the moment of the switching off from one state, and the question of the card is measured honestly.

## The answer

Both arms: two hundred lessons, switching off after the 80th, a hundred and twenty lessons of repair. Only
who gets the repair differs.

| Row | Reference | At lesson 80 | A: everything to one row | **B: to the whole set** |
|---|---:|---:|---:|---:|
| the place of the collision | +0.8356 | +0.1186 | +0.3575 | +0.3444 |
| near | +0.1723 | −0.1064 | −0.0297 | **+0.1564** |
| middle | +0.3243 | −0.0717 | −0.0468 | **+0.4136** |
| far | −0.2692 | −0.1470 | −0.3498 | **+0.3558** |
| **the sum of the set** | **+1.0630** | **−0.2066** | **−0.0688** | **+1.2702** |

**The share of the reference point: −6.5 % against +119.5 %.** The difference is **+1.339** with the same budget,
the same moment of the switching off and the same first eighty lessons.

My prediction was +0.3…+0.6. The actual result is **+1.270**, twice as high as the upper bound.

## My recommendation from experiment 82 is refuted

In experiment 82 I wrote: "a spoiling detected late must be rolled back to a saved state
and not treated", and entered this into the list of edits. **This is wrong.** A late damage is curable, just not
in the way I treated it.

The cause is visible in the trade-off. From lesson 80 to lesson 200:

| Row | A: everything to one | B: to the whole set |
|---|---:|---:|
| the place of the collision | +0.2389 | +0.2258 |
| near | +0.0767 | +0.2629 |
| middle | +0.0250 | +0.4853 |
| far | **−0.2028** | **+0.5028** |
| **total** | **+0.1377** | **+1.4768** |

Sharing the repair **takes almost nothing away from the place of the collision** (+0.226 against +0.239) and
gives to all the others. The zero sum that I took for a law after experiment 78 **is not
a law**: it describes only the case when one row is repaired. When the whole set is repaired,
the sum is sharply positive.

## What this clarifies in the former conclusions

| The former conclusion | What remains |
|---|---|
| Experiment 78: the repair is almost a zero-sum game | **Only when the partner is swapped** with a fixed narrow sharing. A widening of the set of the repair breaks the zero sum. |
| Experiment 82: a late damage is not cured by the budget | **Stays true**: a budget six times larger given to one row gave a worse result. What decides is not the budget but the width of the set of the repair. |
| Experiment 82: roll back and do not treat | **Refuted.** It is curable. |

The deciding quantity of the whole thread after the switching off of the source itself is **the width of the set of the repair**
and not the budget, not the choice of the partner and not the moment of detection.

## An honest reservation about the comparison with a timely detection

It is tempting to say "a late detection with a wide repair (+1.270) is better than
a timely one with a narrow repair (+1.046)". **One must not say so**: the budgets are not equal. There it was a hundred
lessons in total and eighty of repair, here two hundred and a hundred and sixty. The strict comparison in this
experiment is only between its arms, where everything matches except the width of the set.

Whether a late wide treatment surpasses a timely narrow one **with an equal budget** this
experiment does not say. This is a separate question and a separate experiment.

Separately: the sum above the reference point (119.5 %) is not an "over-recovery". The three outside rows
are **trained for the first time** here, including the far one, which started below zero. This is a growth from
training and not a return of what was lost.

## The course of the recovery

| Lesson | 80 | 100 | 120 | 140 | 160 | 180 | 200 |
|---|---:|---:|---:|---:|---:|---:|---:|
| the sum of the set | −0.207 | **+1.202** | +1.254 | +1.125 | +1.257 | +1.234 | +1.270 |

Almost the whole recovery happens over **the first twenty lessons** after the switching off: from
−0.207 to +1.202. After that the set swings around the level reached. This is important for
planning: a wide repair acts quickly, and a long tail of lessons adds almost
nothing.

## A side observation from the defective run

The defect of the first run by itself gave a lawful one-factor measurement. Its arm B
differed from experiment 73 in the first eighty lessons in exactly one thing, the content of the lessons
of repair while the source **works**:

| At lesson 80 | The whole repair to one row (experiment 73) | The repair to the whole set |
|---|---:|---:|
| the sum of the set | −0.2066 | **+1.3353** |

That is, a wide repair holds the set **above the reference point even with the source not switched off**.
This confirms and widens experiment 75 (there the repair was shared between three rows, with 0.9025). The observation
is unintended, its comparison arm was not planned, and there is no separate card for it;
I record it as it is.

## The limits

1. **One run per arm** (after the correction).
2. **The check set is complete**: it has exactly the rows that are measured. This is declared in the card
   in advance: the result of arm B is **an upper estimate** of the method and not what is expected in life.
   In life a set is almost always incomplete.
3. **The comparison with a timely detection is not with equal budgets**, see the reservation above.
4. **There is one moment of the switching off**, after the eightieth lesson.
5. **The sum above the reference point is a growth from training** and not a return of what was lost.
6. **The side observation is unintended** and received from a run with a defect; its single-factor nature
   is checked, but it was not planned by the card.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense of the corrected run (measured, the field `budget.scoringForwards`): 3254 diagnostic
forward passes, 2 preference steps, 400 lessons of the arms, 60 lessons of acquisition; generations and
calls of the external teacher: zero. The defective run spent as much and is kept.

> A note of 24.10.2026 (the executor), after experiment 84: the reservation of this report about unequal
> budgets **is removed by a measurement**. Experiment 84 filled the matrix at a hundred lessons in all four
> cells: early+narrow +1.0464, early+wide +2.1283, late+narrow +0.0147, late+wide
> **+1.2020**. A late detection with a wide repair really **surpasses**
> a timely one with a narrow repair at an equal budget. But the levers turned out **almost equal**: the width
> gives +1.08…+1.19, the timeliness +0.93…+1.03, and they add up almost without
> an interaction. Separately experiment 84 added an important reservation that is absent here: a wide
> repair **does not restore the place of the collision itself** and is worse for this row than a narrow one,
> 64 % of the reference point against 86 % at an early detection. The sum of the set and the fate of one row give
> different answers. The original text is kept.
