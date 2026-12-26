# Experiment 75: a repair with a check set saves the neighbours: the same budget keeps 68 % of the advantage of the set instead of 3.5 %, but the repaired row goes into minus

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: it was checked whether a repair that repairs the neighbours
too will save them. **It will, and with a large margin, but at the price of the row for the sake of which
the repair was undertaken.**

The raw files: [the summary](n63c-probe.json),
[the arm "repair only the broken"](A_cycles_target_only/dose-curve.json),
[the arm "repair the whole set"](B_cycles_regression_set/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-REGRESSION-SET-REPAIR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REGRESSION-SET-REPAIR-01.md).

## Where the question comes from

Experiment 73 established: the cycle "spoiling, repair" protects only the row that guides the repair,
and the neighbouring one loses more. Experiment 74 clarified that it is precisely the contradiction that is to blame and not ordinary
forgetting. From here an obvious treatment suggests itself: **train on the neighbours too**, which is what
an engineer does when running the whole check set after a cleanup. Experiment 75 checks this treatment.

## What changed

A hundred lessons per arm, five cycles "spoiling, repair", one trained start, one learning
rate, one seed. The fifty lessons of spoiling are the same to a byte in both arms.
**Only the content of the fifty lessons of repair** differed.

| Arm | The lessons of repair | The actual distribution |
|---|---|---|
| A | only the repaired row | 50 to the repaired one |
| B | in rotation, three rows of the set | 17 to the repaired one, 17 to neighbour 1, 16 to neighbour 2 |

## The built-in check is passed completely

Arm A matched the arm of five cycles of experiment 73 **over all hundred lessons and all nine
measured fields**, zero divergences. This is the sixth exact reproduction in a row in the thread.
The reference points of both arms matched to the last digit: +0.8356108 / +0.17233801 / +0.32427168.

## The answer

| Row | Reference | A: repair only the broken | B: repair the whole set |
|---|---:|---:|---:|
| repaired | +0.8356 | +0.0640 (−0.772) | **−0.1264** (−0.962) |
| neighbour 1 | +0.1723 | +0.0329 (−0.139) | **+0.4958** (**+0.323**) |
| neighbour 2 | +0.3243 | −0.0505 (−0.375) | **+0.5331** (**+0.209**) |
| **the sum of the set** | **+1.3322** | **+0.0464** | **+0.9025** |

**The share of the kept advantage of the whole set: 3.5 % in arm A against 67.7 % in arm B.**
With one and the same number of lessons.

Both neighbours in arm B end **above their reference point** and do not merely survive. The second
neighbour in arm B did not go into minus **at a single one of the hundred lessons**; in arm A it spent
thirty lessons in minus and ended there. The first neighbour: five lessons in minus against sixty.

## The trade-off counted directly

The repaired row loses **0.1903**. The two neighbours acquire **1.0464**. The return is **5.5 to one**.

The yield of one lesson of repair depends on where it is put:

| Where the lesson of repair goes | The gain per lesson |
|---|---:|
| the first 17 lessons to the neglected neighbour 1 | **+0.0272** |
| the first 16 lessons to the neglected neighbour 2 | **+0.0365** |
| lessons 18 to 50 to the already repaired row | +0.0058 |

**A lesson given to a neglected row is worth 4.7–6.3 times more than the thirty-fourth
lesson to the row that is being repaired anyway.** This is a diminishing return in its pure form.

## The price that must not be passed over in silence

The repaired row in arm B ends **in minus** (−0.126) and spends 81 lessons of
a hundred in minus against 52 in arm A. That is, exactly the row whose repair was the purpose of it all
prefers the wrong text at the end.

This is the meaning of the trade-off: **a redistribution of the budget does not create a protection, it moves
the damage.** The neighbours in arm B are healthy not because they were shielded but because they are trained. The rule
"what you teach is what grows stronger" is confirmed in both directions and does not go away.

## What follows from here for the product

1. **After a cleanup of data the model must be trained on the whole check set and not only on the corrected piece.**
   With an equal budget this keeps two thirds of the advantage of the set instead of one thirtieth.
2. **The budget of the repair must grow together with the size of the set you are responsible for.** Three
   rows cannot be repaired with a budget meant for one: the arithmetic above shows what exactly
   will have to be paid.
3. **Extra lessons to an already repaired row are the worst investment available.** If the budget is limited,
   it is more profitable to give them to a row that has not been touched yet.
4. The conclusion of experiment 73 **is kept completely**: a repair cures exactly what it trains on. Experiment 75 does not
   refute it but shows how to use it.

## The limits

1. **One run per arm.**
2. **The check set here is complete**: it has exactly the three rows that are measured. This is
   the most favourable case for the method; in life a set is almost always incomplete, and the experiment gives
   **an upper estimate** of the benefit.
3. **The yield per lesson is computed from two points and not from a curve.** It honestly compares
   "the first 17 lessons to a neglected row" with "lessons 18–50 to an already repaired one", and this is the comparison
   needed for a decision about the budget, but the experiment does not give a full curve of the decrease.
4. **Two neighbouring rows are two points**, both from the same topic. About far topics the experiment is silent.
5. **The advantage is measured** and not the overall quality of the model.
6. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 842 diagnostic forward passes, 2 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero.

> Note of 23.10.2026 (executor), after experiment 76: recommendation No. 2 of this report, "the budget
> of the repair must grow together with the size of the set", **stood, but its grounds here
> are wrong**. Experiment 76 grew the budget by 50 % (150 lessons: the same spoiling, the full 50 lessons
> of repair to the repaired row plus 50 added to the neighbours) and measured the averages over the last cycle:
> the set as a whole gained only **+0.043** (0.841 against 0.798 with sharing), practically nothing for one and a half
> times the price. A growth of the budget buys not the health of the set but **the repaired row**:
> +0.112 instead of −0.190, that is it stops being a new victim. Therefore No. 2 must be read
> as follows: the budget must be grown when the repaired row is critical; if not, the sharing gives
> almost the same set for two thirds of the bill. Besides, experiment 76 refuted the premise on which
> my prediction stood: the lessons **do not add up but compete**: neighbour 1 received 25
> lessons there instead of 17 and came out twice as bad, because next to it the repaired row received three times
> more repair. The original text of the report is kept.

> Note of 23.10.2026 (executor), after experiment 77: sharing the repair **between two** turned out
> better than the three-way sharing in this report. With the distribution "half to the place of the collision,
> half to the nearest row" the set kept 69.0 % of the advantage, and the repaired row itself did not sink
> noticeably, while with the three-way sharing here it went into minus. Therefore
> the recommendation "train on the whole check set" should be clarified: the repair is worth sharing but
> not deeply. Besides, experiment 77 showed that the neighbourhood for the repair must be selected by
> the match of characters and patterns of the text and not by semantic closeness: the row "far in meaning"
> gained more from the repair of the near one than the "middle" one. The original text is kept.
