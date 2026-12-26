# Experiment 76: my prediction is refuted in both directions at once: the growth of the budget saves the repaired row but makes it worse for the neighbours than the sharing does

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the recommendation "grow the budget together with the set"
is confirmed in substance, but **the predicted mechanism turned out wrong**, and this is the main thing
the experiment gives.

The raw files: [the summary](n63c-probe.json),
[the arm with the old budget](A_budget_target_only/dose-curve.json),
[the arm with the grown budget](B_budget_grown/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-REPAIR-BUDGET-GROWTH-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-BUDGET-GROWTH-01.md).

## What was checked

Experiment 75 showed that sharing the budget of the repair between the rows of the set keeps 67.7 % of the advantage
instead of 3.5 %, but the repaired row goes into minus. From this I derived the recommendation
"the budget of the repair must be grown together with the set" and **wrote it into the list of edits without
checking it in any way**. Experiment 76 checks it.

Arm A is a hundred lessons: fifty of spoiling, fifty of repair of the repaired row. Arm B is a hundred
and fifty: the same spoiling, **the full fifty lessons of repair to the repaired row** (nothing is
taken away from it) and fifty added for the two neighbours.

## Both built-in checks are passed

Arm A matched byte for byte **both experiment 73 and the arm "repair only the broken" of experiment 75**,
over all hundred lessons and all ten fields, including the schedule. The first twenty lessons of arm B
matched the first twenty lessons of arm A, zero divergences, as it must be: until
the third stretch of the cycle the arms are indistinguishable. This is the seventh exact reproduction in a row in the thread.

## The prediction and the fact

I declared in advance: if the rows do not hinder each other, in arm B the repaired row will stay
at about **+0.06**, and the neighbours will rise to about **+0.50 and +0.53**.

In order not to be deceived by what the run accidentally ended with, I count **the average over the last
cycle**: for arm A it is twenty lessons, for arm B thirty.

| What we compare | repaired | neighbour 1 | neighbour 2 | the sum of the set |
|---|---:|---:|---:|---:|
| the prediction | +0.06 | +0.50 | +0.53 | — |
| **76 A, 100 lessons, the old budget** | −0.023 | −0.007 | −0.010 | −0.041 |
| **76 B, 150 lessons, the budget is grown** | **+0.112** | +0.248 | +0.481 | **+0.841** |
| 75 B, 100 lessons, the budget is shared | −0.190 | **+0.477** | **+0.511** | +0.798 |

**The prediction is wrong in both directions at once.** The repaired row came out **four times better**
than predicted and, the main thing, **stayed in plus** (+0.112 against −0.190 with sharing). But
the neighbours came out **worse** than predicted and worse than with sharing, although they received **more** lessons:
25 each instead of 17 and 16.

## What this really means

My prediction rested on a silent premise: the rows do not hinder each other, and the lessons
add up. **This premise is refuted.**

A direct proof: neighbour 1 had **25 lessons of repair** in arm B of experiment 76 and **17** in arm B
of experiment 75. 47 % more lessons, and the result is **twice as bad** (+0.248 against +0.477).
The only thing that changed next to it is that the repaired row received 50 lessons of repair instead of 17,
that is three times more. **Training one row takes away from the others, and this is measured.**

The same rule that spoiled the neighbours in experiments 73–75 also works when the model is trained on the "right" text:
the repair of the repaired row is the same kind of training, and it presses on the neighbours too.

## What the growth of the budget is really worth

Fifty extra lessons, **a 50 % larger bill**, give:

| What we buy | The gain |
|---|---:|
| the health of the set as a whole (the sum) | **+0.043** (+5 %) |
| **the repaired row: from minus to plus** | **+0.302** |

That is, the growth of the budget **adds almost nothing to the set as a whole**: the sharing gives practically
as much for two thirds of the bill. It buys something else: **the very row for the sake of which everything was
undertaken**. With sharing it became a new victim; with the growth of the budget it does not.

## Separately: even the grown budget does not hold the set forever

| The end of the cycle | repaired | neighbour 1 | neighbour 2 | sum |
|---:|---:|---:|---:|---:|
| 1 (lesson 30) | +0.435 | +0.362 | +0.746 | **+1.542** |
| 2 (lesson 60) | +0.446 | +0.296 | +0.778 | +1.519 |
| 3 (lesson 90) | +0.465 | +0.333 | +0.711 | +1.509 |
| 4 (lesson 120) | +0.307 | +0.420 | +0.612 | +1.338 |
| 5 (lesson 150) | +0.262 | +0.204 | +0.473 | **+0.940** |

For the first three cycles the set holds **above its reference point** (+1.51 against +1.33). At the fourth
it returns to the reference point, at the fifth it falls through. This echoes experiments 68 and 69 about
the limit of the number of cycles: the growth of the budget shifts the limit but does not cancel it.

## What follows from here for the product

1. **The recommendation "grow the budget together with the set" stays in force, but its grounds must be
   rewritten.** The budget must be grown not for the sake of the health of the set as a whole, where the gain is 5 % for
   one and a half times the price, but so that the repaired row does not become a new victim.
2. **If the repaired row is not critical, the sharing is more profitable than the growth:** almost the same set for two
   thirds of the bill.
3. **Lessons do not add up, they compete.** More repair for one row means less
   health for the others, even when the total budget is grown. A repair must not be planned as a sum
   of independent pieces.
4. **The number of cycles stays a separate limiter**, which the budget does not remove.

## The limits

1. **One run per arm.**
2. **The arms differ in the total number of lessons** (100 against 150): this is the subject of the experiment, but
   it follows from this that in terms of expense the arms are not comparable.
3. **The comparison with experiment 75 is between experiments.** The start, the seed, the spoiling and the schedule of the first two
   stretches of the cycle are common for them, and arms A of both experiments matched byte for byte, which makes
   the comparison meaningful; but these are still two runs and not two arms of one run.
4. **The averages over the last cycle** removed the influence of what the run ended with but do not replace
   a full averaging over several runs.
5. **Two neighbouring rows are two points**, both from the same topic. The set is complete, that is, this is an upper
   estimate of the benefit.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **There is one outdated field in the summary.** `budget.armSftUpdates` shows 200: it is
   inherited from the nodes where both arms had a hundred lessons each and is computed as "a hundred times two".
   The real sum of the lessons of the arms here is **250** (100 and 150). The field is not used in a single
   conclusion of this report; the measured quantities in the summary are right. I did not correct it in the node of the earlier
   experiment so as not to touch the results of another experiment; here it is named directly.

The expense (measured, the field `budget.scoringForwards`): 1542 diagnostic forward passes,
2 preference steps, 250 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.
