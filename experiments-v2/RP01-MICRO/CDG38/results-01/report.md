# Experiment 112: a damage of another form **is won back with an excess** by the repair of a neighbour, by 187 per cent of the pit against 55. But my numeric hit turned out to be a hit for a wrong reason

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_REFUTED`: the first prediction is refuted, the second formally
came true but for a wrong reason, and an honest yardstick points in the opposite direction.

The raw files: [the summary](n63c-probe.json),
[a swap of the branches](A_branch_swap/dose-curve.json),
[an absence of the condition](B_no_condition/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-ERROR-SHAPE-02](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-ERROR-SHAPE-02.md).

## Both built-in checks are passed

**The first.** All two hundred lessons of the arm with the swap of the branches matched the arm of experiment 111
entirely: 2800 values, zero divergences. The forty-seventh exact reproduction in a row.
The correction of the yardstick is made so that in this arm it coincides with the former one, and this was confirmed
byte for byte.

**The second.** The first eighty lessons of both arms matched each other: sixteen control
lessons, zero divergences.

## This time the spoiling took place but turned out six times weaker

| The form of the mistake | Before the window | After the window | **Pit** |
|---|---:|---:|---:|
| a swap of the branches | +0.164419 | −0.044101 | **0.208519** |
| an absence of the condition | +0.122431 | +0.091139 | **0.031292** |

The spoiling registered: the pit is positive, unlike experiment 111, where it was
negative. The correction of the yardstick worked.

But I predicted a pit of **not less than 0.10**, and it came out **0.0313**, 6.7 times shallower than for
a swap of the branches with the same dose of lessons. The prediction is refuted.

By itself this is a finding: **the mistake "there is no condition at all" is assimilated by the model much worse than
the mistake "the branches are swapped"**, although in meaning it is cruder. Ten identical lessons did
six times less damage.

## The main number: getting into the band turned out accidental

| The form of the mistake | The rise over 60 lessons of repair | The share of the pit |
|---|---:|---:|
| a swap of the branches | **+0.113648** | **54.5 %** |
| an absence of the condition | **+0.058685** | **187.5 %** |

I declared a band of 0.00…+0.07 for the other form, and the actual +0.0587 fell into it. **But this hit
does not count.** The band was meant for both spoilings being comparable in force; they differ
by a factor of 6.7, and absolute rises must not be compared with different pits.

An honest yardstick is **the share of the pit won back**, and it points in the opposite direction:
the swap of the branches is won back by 55 per cent, the absence of the condition by **187 per cent**.
The second row in the experimental arm ended **higher** than it was before the spoiling: +0.1498 against +0.1224.

## What still follows from this for the original question

The question was: is a damage **of another form** pulled up during the repair of a neighbour, or only
one like that of the row being repaired.

The answer that these data support: **it is pulled up, and completely.** A damage of the form
"there is no condition" did not simply roll back, it rolled back with an excess, although the repair of the first row
teaches the right order of the branches and has nothing to do with an absence of the condition.

The explanation "only a damage of the same type is pulled up" is not needed for this.

How firm this conclusion is must be said directly. It rests on the share won back with pits
that differ by a factor of 6.7, and a shallow pit is easier to win back. I consider the conclusion **grounded but not
proven**: to prove it, two spoilings of a comparable depth are needed, and for this the form "there is no
condition" would have to be given in a larger dose.

## A side effect: a neighbour's spoiling of another form cost the first row more

| | A swap of the branches in the neighbour | An absence of the condition in the neighbour |
|---|---:|---:|
| the first row at the end | **+0.449734** | **+0.367094** |
| its characters of the answer | **22 of 23** | **21 of 23** |

This is unexpected: a weaker spoiling of the neighbour left the first row **worse**, 0.0826 lower and
with an answer that did not recover. I have no explanation, and I do not invent one. I note it as
measured.

The whole like row grew in both arms but differently: +0.0968 and +0.0238.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the spoiling will take place, the pit is not less than 0.10 | — | **0.031292** | **a miss**: the spoiling took place but is six times weaker |
| the rise of the other form is weaker | 0.00…+0.07 | **+0.058685** | formally a hit, **for a wrong reason** |
| by the share of the pit I did not predict | — | 187.5 % against 54.5 % | — |

I write this down as a miss and not as a hit. The band was derived from an assumption of
comparable pits; the assumption did not hold, and the number lay in the band by accident. If I had
declared the share won back as the yardstick in advance (and this was the right yardstick), the prediction
"weaker" would have been refuted with a large margin.

This is the third methodological mistake in a row in the choice of a yardstick: experiment 107, three averages instead of a law,
experiment 108, a summary quantity instead of the primary ones, here, an absolute rise instead of a share.
**The rule that I derive and write down: before declaring a band, name a yardstick that
will stay honest with any outcome of the intermediate quantities.**

## What follows from here for the product

1. **The repair of one document rolls back the damages of the neighbouring ones, whatever form they have.**
   The damages do not have to be sorted by types before a repair.
2. **Not all mistakes are equally contagious.** A mixed-up logic is assimilated by the model six times
   more strongly than a missed condition, with an equal number of bad documents. Sorting
   the stream by the type of the mistake is more useful than by their quantity.
3. **Small damages are won back with an excess**: the row ended higher than it was. This
   agrees with experiment 108, where a repair also raised the row above the original level.
4. **The conclusion is grounded but not proven.** The comparison is made with pits of different depths. For the product
   this is enough not to complicate the plan of a repair; for the thread it is not, and this is recorded.

## The limits

1. **One run per arm.**
2. **The pits of the two arms differ by a factor of 6.7.** This is the main limitation: the share won back with
   a shallow pit is higher by construction. A clean comparison requires a spoiling of a comparable depth.
3. **The yardstick of the second row is changed** and directed at its own text of the spoiling. The numbers measured with it
   are comparable with experiments 109–111 only for the arm with the swap of the branches, where it coincides with
   the former one.
4. **The text of the spoiling of the experimental arm is composed by the executor**; the characters are taken from the texts of the set,
   the form of the mistake already occurs in the thread (the far row of experiment 77). The set was not changed.
5. **The text of the spoiling is shorter than the right answer**, and the advantage is counted as an average quantity per
   character; the length influences the numbers.
6. **The worsening of the first row with a weaker spoiling of the neighbour is not explained.**
7. **The node records the right characters of the answer only for the first row.**
8. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
9. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2031.6 seconds.

> **A correction of 24.10.2026 (the executor), after a recount before experiment 113.** The card
> and this report say that in the window of a double spoiling every row receives **ten**
> spoiled lessons. This is wrong: there are **fifteen** of them. A recount from the records of the lessons in the window
> (lessons 81–140) gives exactly 15 lessons `stale`, 15 `corrected`, 15 `stale-second` and 15
> `corrected-second` in all nodes of experiments 109–112. I repeated the mistake in four
> cards and four reports in a row.
>
> **This does not influence the conclusions:** the dose was one and the same in all compared arms, and
> all comparisons stay in force. Only the description of the schedule is wrong. The numbers of the depth of the pits,
> of the rises and of the shares won back need no recomputation: they are measured and not derived from
> the number of lessons.
>
> The comparisons with the single spoiling of experiments 103–108, where the dose really was ten
> lessons, are clarified by this: a double spoiling gave every row one and a half times more
> spoiled lessons than a single one. Where the report compared the pits of a double and a single
> spoiling, this must be taken into account. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 113: the weakness of the conclusion named here,
> that the shares won back were compared with pits differing by a factor of 6.7, **was not
> checked**. Experiment 113 was to separate the depth and the form of the mistake by giving one form in two
> doses, and could not: decreasing the dose of the spoiling, I replaced it by correcting lessons of the same
> row, so the arm of the small dose received ten more lessons of repair, and over "the window
> of the spoiling" the row did not worsen but improved: the pit came out negative. I promised to withdraw
> the conclusion of this report if the share won back grows with a shallow pit; the check did not
> take place, so there is nothing to withdraw and nothing to confirm: the conclusion "the repair of a neighbour
> rolls back a damage of any form" **was grounded but not proven and stays
> so**. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 115: the conclusion of this report **is downgraded** but not
> withdrawn. The promise to withdraw it referred to the case when the share won back grows with a shallow
> pit; experiment 115 did not create a shallow pit, and this condition did not occur. But it measured something else:
> inside one form of the mistake the rise is almost constant, +0.113648 and +0.119629 with pits
> differing by 21 per cent. The rise of the other form of the mistake here is +0.058685, half as much.
> So in terms of the size of the repair itself the other form rolled back twice as weakly, and the 187 per cent
> are large only because the pit in the denominator is small. As a share of the pit the statement is true and
> measured; as the force of the repair it is wrong. The original text is kept.
