# Experiment 110: the likeness of the content has nothing to do with it: an unrelated abandoned row rose **twice as strongly** as a like one. But the set cannot separate the likeness of the rule from the likeness of the mistake

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: all three declared predictions missed, the main one of them in
the opposite direction.

The raw files: [the summary](n63c-probe.json),
[the second damaged row, a like one](A_second_similar/dose-curve.json),
[the second damaged row, an unrelated one](B_second_unrelated/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-CROSS-REPAIR-SIMILARITY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CROSS-REPAIR-SIMILARITY-01.md).

## Both built-in checks are passed

**The first.** All two hundred lessons of the arm with a like second row matched the arm "the whole repair
to the first row" of experiment 109: **2800 values** are compared, zero divergences. The forty-fifth
exact reproduction in a row, and this is the widest single comparison of the thread.

**The second.** The first eighty lessons of both arms matched each other: sixteen control
lessons, zero divergences. Further the arms diverge by construction: from the 81st lesson another
second row is spoiled.

## The main thing: the prediction is refuted in the reverse direction

| The abandoned second damaged row | Before | After | Change |
|---|---:|---:|---:|
| **like** (`Magnitude`, the same rule) | −0.039535 | +0.014810 | **+0.054346** |
| **unrelated** (`Sign`, another rule) | −0.044101 | +0.069547 | **+0.113648** |

I declared that the unrelated row would not rise and its change would lie between −0.05 and +0.02.
It rose **by +0.1136, twice as strongly as the like one**.

**The explanation through the likeness of the content is refuted.** The rise of an abandoned damaged row
does not require that it compute the same thing.

## But the data gave more than an answer "yes or no"

In every arm one outside row was damaged and the other stayed whole. This gives
four cases, and they add up to an understandable picture:

| Row | Damaged? | Like the repaired one? | The change over 60 lessons |
|---|---|---|---:|
| `Magnitude` in arm A | **yes** | yes | **+0.054** |
| `Sign` in arm B | **yes** | no | **+0.114** |
| `Magnitude` in arm B | no | yes | **+0.097** |
| `Sign` in arm A | no | no | **−0.085** |

The rule reads at once: **all rise except a whole unrelated row, and only it
falls.** The fall of a whole unrelated row is exactly what experiment 100 measured, and it
was confirmed here.

That is, the repair of the first row:
- **pulls up** any damaged row, like or not;
- **pulls up** a whole like row: a transfer by likeness;
- **pulls down** a whole unrelated row: a displacement.

## An honest reservation: this set does not separate the likeness of the rule from the likeness of the mistake

Before making a rule out of this, the weak spot must be named, and it is a serious one.

The three rows of the set differ in **what** they compute: a modulus, a modulus under another name,
a sign. But the wrong texts of all three are built **identically**: in all three the branches
of the condition are mixed up:

```
Abs       right  n<0?-n:n      wrong  n<0?n:-n
Magnitude right  x<0?-x:x      wrong  x<0?x:-x
Sign      right  x<0?-1:1      wrong  x<0?1:-1
```

`Sign` is named in the set as an unrelated control, and by the rule of the computation it is one. But **by the form
of the mistake it is kindred to the others**: it is the same mixed-up branch.

Therefore the experiment proves less than it seems. It refuted the explanation through the likeness
of **the content**. It **does not distinguish** the two remaining explanations: either any
damaged row rises, or rows with **the same form of the mistake** rise. To separate them,
a row spoiled differently, not by a mixed-up branch, is needed, and there is none in the set.

I call this a limitation of the set and not of the experiment, and the next step from here is clear: spoil a row
in another way.

## A side effect: damage to a like row costs more

| | Arm A (a like one is damaged) | Arm B (an unrelated one is damaged) |
|---|---:|---:|
| the first row at the end | +0.366296 | **+0.449734** |
| its characters of the answer | **21 of 23** | **22 of 23, recovered** |

The first row ended **0.0834 higher** in arm B, and its answer recovered, while in
arm A it stayed incomplete. My second prediction, a divergence of less than 0.05, missed too, and
the third as well: the answer recovered where I expected that it would not.

The reading is simple and agrees with the rest: **like rows are connected more tightly, so a spoiling
of a like row hits the first one more strongly than a spoiling of an unrelated one.** The likeness works in both
directions: both the repair and the damage are transmitted by it.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the unrelated abandoned row will not rise | −0.05…+0.02 | **+0.113648** | **a miss, in the reverse direction** |
| the first row will end identically | a divergence of less than 0.05 | **0.083438** | a miss |
| the answer of the first row will stay 21 of 23 | in both arms | **21 in A, 22 in B** | a miss for arm B |

Three of three missed. All three have one cause: I expected the likeness to help the repair, and in reality
the likeness **connects the rows in general**: both the repair and the damage are transmitted by it.

## What follows from here for the product

1. **Damaged documents are pulled up during the repair of a neighbour regardless of what they are
   about.** This simplifies the plan of a repair: the damages do not have to be sorted by topics.
2. **Whole documents behave oppositely: like ones grow, unlike ones sink.** For
   them the likeness does matter, and this clarifies experiment 100.
3. **A contamination of a like document is more expensive than of an unlike one.** The same dose of spoiling inflicted
   on a kindred file cost the first one 0.083 of the advantage and a character of the answer that did not recover.
4. **Do not derive from this "anything can be repaired".** All three rows of the set are spoiled
   in the same way, and the experiment does not distinguish "any damaged one is pulled up" from
   "one spoiled in the same way is pulled up". Until it is checked, this is an open question.

## The limits

1. **One run per arm.**
2. **The main limitation is in the set.** All three rows are spoiled in one and the same way,
   by a mixed-up branch of a condition. The experiment refuted the explanation through the likeness of the content but does not
   distinguish "any damaged one" from "damaged in the same way". Another way of spoiling is needed.
3. **The damages of the second row in the two arms are not numerically the same**: the pits are 0.1869 and 0.2085.
   This is a consequence of the studied factor, but it means that the comparison is made on the direction and
   the order of magnitude.
4. **The rows start from different levels**, so the changes are compared and not the levels.
5. **The node records the right characters of the answer only for the first row.**
6. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   All numbers of the report are taken from the curves of the lessons.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2278.7 seconds.

> A note of 24.10.2026 (the executor), after experiment 111: the reservation named here, that all
> three rows of the set are spoiled in one way and therefore "any damaged one" and
> "damaged in the same way" are not separated, **stays in force**. Experiment 111 was to
> close it and did not: the text of a spoiling of another form that I composed differed from
> the right one by one character of thirty-three, so it did not spoil the row but improved it: its
> advantage grew by 0.26 over the window of the "spoiling" instead of a fall. The question is open, the corrected
> material of the spoiling is named in the report of experiment 111. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 112: the reservation named here,
> that all rows of the set are spoiled in one way and therefore "any damaged one" and
> "damaged in the same way" are not separated, **is closed in favour of the first**. Experiment 112 spoiled
> the second row with the form "there is no condition at all" and measured it against its own text
> of the spoiling: the damage rolled back by 187 per cent of the pit against 55 for a swap of the branches,
> that is the row ended above the original level. The repair of a neighbour rolls back a damage
> of any form. A reservation to the conclusion: the pits of the two forms differ by a factor of 6.7, so the conclusion is
> grounded but not proven. The original text is kept.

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
