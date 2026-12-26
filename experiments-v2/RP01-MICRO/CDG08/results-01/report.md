# Experiment 82: there is no break, there is an even steep slope; and my statement is refuted: a larger budget does not cure a late damage, it must be rolled back

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED` for arm B: my statement from experiment 81 was not confirmed;
`PARTIALLY_SUPPORTED` for arm A: the point is set, but the form of the curve turned out different.

The raw files: [the summary](n63c-probe.json),
[switching off after the 60th](A_cut_after_60/dose-curve.json),
[a late switching off with 120 lessons of repair](B_cut_after_80_big_budget/dose-curve.json),
[the work log](progress.log),
the card: [COLLISION-CLIFF-AND-LATE-BUDGET-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CLIFF-AND-LATE-BUDGET-01.md).

## All three built-in checks are passed

The first sixty lessons of arm A and the first eighty lessons of arm B matched the arm of five
cycles of experiment 73 **byte for byte**. The first hundred lessons of arm B matched the arm "after the 80th"
of experiment 81, also byte for byte, over all six compared fields. The thirteenth exact
reproduction in a row.

## Arm A: there is no break, there is an even slope

| The source is silent after lesson | The sum of the set | The share of the reference |
|---:|---:|---:|
| 20 | +0,8872 | 83,5 % |
| 40 | +1,0464 | 98,4 % |
| **60** | **+0,5775** | **54,3 %** |
| 80 | +0,0147 | 1,4 % |
| not switched off | −0.2058 | −19.4 % |

| Step | Change | Per one lesson of delay |
|---|---:|---:|
| 40 → 60 | −0,469 | −0,0234 |
| 60 → 80 | −0,563 | −0,0281 |

**The fall is almost even.** Two steps of twenty lessons cost almost the same, about
0.026 of the advantage per lesson of delay.

With two points (40 and 80) this looked like a break with an edge, and in experiment 81 I wrote "detection
has a shelf life". **This wording must be downgraded.** There is no threshold that one must
manage to slip through. There is **an even steep price for every lesson of delay**, and so
the gain comes from any speeding up of the detection, not from getting in before some line.

My prediction for this arm (+0.2…+0.5) turned out slightly pessimistic: it came out +0.578.

## Arm B: my statement is refuted

In experiment 81 I wrote: "Switching off after the 80th is not useless, it is simply too late with
the remaining budget. A recovery is possible but will require many more lessons than
are left." This was a statement and not a measurement. Now it is measured.

| Run | Switching off | Lessons of repair after it | The sum of the set |
|---|---:|---:|---:|
| experiment 81 | after the 80th | 20 | **+0.0147** |
| **experiment 82** | after the 80th | **120** | **−0.0688** |
| experiment 79 | after the 40th | 80 | +1.0464 |

**A budget six times larger gave a worse result.** The statement is wrong.

The course of the recovery explains why:

| Lesson | 80 | 100 | 120 | 140 | 160 | 180 | 200 |
|---|---:|---:|---:|---:|---:|---:|---:|
| the sum of the set | −0.207 | **+0.015** | −0.120 | −0.101 | −0.086 | −0.074 | −0.069 |

The set rises to **its highest point at the hundredth lesson**, then **falls back** and further
crawls sluggishly without reaching even its own maximum. A hundred and twenty lessons of repair are worse
than twenty.

## Where the hundred and twenty lessons of repair went

| Row | Lesson 80 | Lesson 200 | Change |
|---|---:|---:|---:|
| the place of the collision | +0.1186 | +0.3575 | **+0.239** |
| near | −0.1064 | −0.0297 | +0.077 |
| middle | −0.0717 | −0.0468 | +0.025 |
| **far** | −0.1470 | **−0.3498** | **−0.203** |

The place of the collision gained 0.239, but the far row lost 0.203. This is **the same almost
zero sum from experiment 78**: the repair of one row does not create an advantage but drags it over.
The budget has nothing to do with it: the obstacle is not the number of lessons but that there is no longer anywhere
to drag from.

## Why a timely switching off cures and a late one does not

| Row | The state at lesson 40 | at lesson 60 | at lesson 80 |
|---|---:|---:|---:|
| the place of the collision | +0.5761 | +0.2039 | +0.1186 |
| near | **+0.1753** | −0.0541 | **−0.1064** |
| middle | **+0.1243** | +0.0733 | **−0.0717** |
| far | **+0.0441** | +0.0079 | **−0.1470** |
| **sum** | **+0.9199** | +0.2310 | **−0.2066** |

At the fortieth lesson **all three outside rows are still positive**. At the eightieth **all three are
negative**. The repair of one row can raise a healthy set and **cannot resurrect
a spoiled one**: the treatment works while there is something to protect and not when there is nothing any more.

## What follows from here for the product

1. **There is no threshold, there is an even price of delay.** Every lesson of delay in the dangerous window costs
   about 0.026 of the advantage. Speeding up the detection by any amount pays off linearly.
2. **A spoiling detected late must be rolled back to a saved state and not treated.**
   This is directly opposite to what I wrote in experiment 81, and it is measured: a sixfold
   budget of the recovery gave a worse result than its absence.
3. **So saved states are obligatory.** If there is no rollback, a late spoiling becomes
   an irreplaceable loss: the repair does not pull it out with any budget.
4. **The limit of the applicability of the treatment is named by a number:** it works while the outside rows
   are still positive. As soon as they have gone negative, the repair of one row only drags
   the advantage over.

## The limits

1. **One run per arm.** The arms answer different questions and are not compared with each other.
2. **Five points of a curve are five points.** The slope between the 40th and the 80th lesson is measured by two
   stretches of twenty lessons; what happens inside every stretch the experiment does not say.
3. **All points of the switching off fall on the end of a stretch of repair** in the cycle, so the phase of the cycle
   drops out of the comparison, but by the same token the conclusion applies only to this phase.
4. **Arm B is twice as long as all former arms of the thread.** This is deliberate, the question was about the budget.
5. **The repair goes only to the place of the collision.** Perhaps a late damage is cured by sharing
   the repair over the set, as in experiment 75; this experiment did not check that, and I cannot claim
   the opposite. The check is a separate experiment.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2454 diagnostic forward passes,
2 preference steps, 300 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 83: the recommendation of this report **"a spoiling
> detected late must be rolled back to a saved state and not treated" is refuted**,
> exactly along the limit that I named right here. Experiment 83 took the same moment of the switching off
> (after the 80th lesson) and the same budget (120 lessons of repair) and changed one thing: it distributed the repair
> over all four rows of the set instead of one. The result is **+1.2702 against −0.0688**, that is
> 119.5 % of the reference point instead of minus 6.5 %. The sharing takes almost nothing away from the place of the collision
> (+0.226 against +0.239) and gives to all the others. **A late damage is curable**; I did not treat it
> in the right way. What of this report **stays true**: a larger budget given to one
> row really does not help; what decides is not the budget but the width of the set of the repair. The conclusion about
> the even price of delay is not affected either. The original text is kept.
