# Experiment 84: with an equal budget the width of the repair and the timeliness of the detection are worth almost the same and add up, but for the spoiled row itself a wide repair is worse than a narrow one

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the width is really slightly stronger but **not
as much as I predicted**: the levers turned out comparable.

The raw files: [the summary](n63c-probe.json),
[early and wide](A_timely_full_set/dose-curve.json),
[late and wide](B_late_full_set/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-TIMING-VS-BREADTH-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-TIMING-VS-BREADTH-01.md).

## Both built-in checks are passed

The first forty lessons of arm A and the first eighty lessons of arm B matched the arm of five cycles
of experiment 73 **byte for byte over all ten compared fields**. The fifteenth exact
reproduction in a row.

## The matrix is filled, all cells with a hundred lessons

| The sum of the set | A narrow repair | A wide repair | **What the width gives** |
|---|---:|---:|---:|
| **early** (after the 40th) | +1.0464 | **+2.1283** | **+1.082** |
| **late** (after the 80th) | +0.0147 | **+1.2020** | **+1.187** |
| **What the timeliness gives** | **+1.032** | **+0.926** | |

**The main answer to the question left by experiment 83: yes, it surpasses.** A late detection with
a wide repair (**+1.202**) is better than a timely one with a narrow repair (**+1.046**) with the same hundred
lessons. This is a strict comparison with equal budgets and not a rough estimate.

**But the levers are almost equal.** The width gives +1.08…+1.19, the timeliness +0.93…+1.03. My
prediction that the width would turn out **more important** was confirmed only weakly: it is ahead but
not by much.

**The levers add up almost without hindering each other.** The gain from the width changes with the moment
of detection by only 0.105, and the gain from the timeliness changes by exactly as much with
the width of the repair. There is an interaction, but it is five times smaller than the levers themselves.

As for the predictions: I expected arm B at +0.9…+1.2, it came out **+1.202**, the upper bound, a hit.
Arm A I expected above +1.3, it came out **+2.128**, I underestimated it twofold.

## An obligatory reservation: the sum of the set is not everything

The sum grows partly because three rows that were weak or negative before
are now **trained for the first time**. This is a growth from training and not a return of what was lost. Here is the same
picture row by row, each against **its own** reference point:

| Row | Reference | early+wide | late+wide |
|---|---:|---:|---:|
| **the place of the collision** | +0.8356 | +0.5347 (**64 %**) | +0.1536 (**18 %**) |
| near | +0.1723 | +0.5135 (298 %) | +0.1862 (108 %) |
| middle | +0.3243 | +0.5927 (183 %) | +0.2164 (67 %) |
| far | −0.2692 | +0.4873 (the reference point was negative) | +0.6458 (the same) |

**A wide repair does not restore the place of the collision.** And moreover, for this
particular row it is **worse than a narrow one**:

| What we do | The place of the collision, the share of the reference point |
|---|---:|
| early + narrow (experiment 79) | **86 %** |
| early + wide | 64 % |
| late + narrow (experiment 81) | 28.5 % |
| late + wide | 18 % |

A wide repair **levels** the set: in arm A all four rows converged into a corridor of
+0.49…+0.59. The row that was initially stronger than all the others pays for this.

## So there are two answers, and they depend on the aim

| What is important for the product | What to choose |
|---|---|
| **the health of the set as a whole** | a wide repair, and the wider, the better; the timeliness adds on top |
| **a particular spoiled answer** | a narrow repair and an early detection; a wide repair harms this row |

This is not a contradiction but different tasks. Until now the thread measured the sum of the set and therefore
naturally led in favour of the width; once one looks at one row, the answer changes.

## As a by-product: a wide repair acts very quickly

In arm B the switching off took place at the eightieth lesson, and only twenty
lessons were left for the repair: every outside row got **five**. This was enough to raise
the sum of the set from −0.207 to +1.202. Five lessons per row is very cheap for such a shift.

## What follows from here for the product

1. **A wide check set for the repair is a lever of the same order as an early
   detection.** Both are worth investing in; they add up.
2. **If one is to be chosen, a wide set is slightly more profitable**, and it saves the situation even with
   a late detection, which nothing else does.
3. **But if it is precisely the corrected row that matters, a wide repair harms it.** It needs
   an early detection and a narrow repair.
4. **Five lessons per outside row are already enough** for a noticeable effect: a wide
   set does not require a large budget for every row.

## The limits

1. **One run per arm.**
2. **Two cells of the matrix are taken from experiments 79 and 81**, that is the comparison is partly between experiments;
   the built-in checks compensate for this by proving the byte-for-byte match of the common stretches.
3. **The check set is complete and coincides with the measured one**: this is an upper estimate of the width. In life
   a set is incomplete, and the advantage of the width will be smaller.
4. **The sum of the set counts four rows with an equal weight**, although three of them had not been
   trained before. A real product would weight the rows by importance, and then the conclusion would shift
   towards a narrow repair. This is exactly why both pictures are given above.
5. **There are two moments of the switching off**, the experiment gives no intermediate ones.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 85: the fork "the health of the set or a particular
> answer" named in this report **is not removed by a compromise**. Experiment 85 checked
> an intermediate distribution where the place of the collision receives half of the lessons of repair instead of
> a quarter. On the averages of the last cycle: the sum of the set is +1.8203 against +1.8869 of the equal
> distribution, a difference of only 4 %, that is over the set the spreading saturates almost at once. And
> the place of the collision gave only **54 %** of the reference point against 61 % with the equal one and 86 % with a narrow
> repair: an increase of its share from 35 to 50 lessons of 80 **did not improve** it. The middle gives
> almost the full benefit to the set and almost no benefit to the spoiled row, that is the choice is almost
> binary. The original text is kept.
