# Experiment 109: with two damaged rows it is more profitable to share the budget of the repair: the sum is **+0.5577** against **+0.3811**. And the abandoned row does not fall, it rises by itself

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_CONFIRMED`: two predictions of three came true, the third
is refuted, and refuted in the opposite direction: this is the main finding of the experiment.

The raw files: [the summary](n63c-probe.json),
[the whole repair to the first row](A_repair_first_only/dose-curve.json),
[the repair in equal parts](B_repair_both/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-TWO-DAMAGED-ROWS-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-TWO-DAMAGED-ROWS-01.md).

## Both built-in checks are passed

**The first.** The first eighty lessons of both arms matched the arm "the repair by a repetition of a lesson"
of experiment 107: sixteen control lessons, zero divergences. The common part of the schedule
is reproduced exactly.

**The second.** The first hundred and forty lessons of arms A and B matched each other: 1960 values are compared,
zero divergences. The forty-fourth exact reproduction in a row. Both arms came to the repair in
one and the same state: `Abs` at −0.041808, `Magnitude` at −0.039535.

## The main thing: sharing the budget is more profitable, and noticeably so

| After sixty lessons of repair | `Abs` | `Magnitude` | **Sum** |
|---|---:|---:|---:|
| everything to the first row | **+0.366296** | +0.014810 | **+0.381106** |
| equally to the two | +0.280268 | **+0.277400** | **+0.557668** |

Sharing gives **0.1766 more in the sum**: this is a **46 per cent** gain over the concentrated
repair. The declared band was 0.15…0.40; the actual value lay in it.

The exchange is visible directly. Thirty lessons taken from `Abs` and given to `Magnitude` cost `Abs`
**0.0860** and brought `Magnitude` **0.2626**. The return of the move is **threefold**.

The cause is the one that was supposed: a repair comes to a shelf by the third ten of applications
(experiments 103 and 108). The second thirty lessons given to an already almost repaired row get onto
the shelf and give little; the same thirty given to an untouched row get onto its steep first
stretch.

## Unexpected: the abandoned row does not fall, it rises by itself

My second prediction was: the abandoned row will keep falling by at least 0.05. The actual result:
**it rose by +0.054346**, from −0.039535 to +0.014810, while the whole repair went to the other row.

This is **opposite** to what experiment 100 found. There the repair of the affected row carried the neighbours
down: the middle one went from +0.1644 to −0.0778. There is one difference between the experiments, and it is essential: **there
the neighbours were whole, here they are damaged**.

It looks like the repair of one document partly repairs a kindred damaged one. These two rows
are marked in the set as "the same rule, another name": `Abs` and `Magnitude` implement one and the
same, differing only in names. The right text of one, apparently, transfers to the other
as far as they are alike.

This was not measured directly: the experiment did not compare the transfer to a like row and to an unlike one, and I
do not claim it. But the direction of the effect is measured firmly, and it is the reverse of the former one.

## The answer did not recover in either arm

| | `Abs`, characters of the answer |
|---|---|
| before the window of the spoiling (lesson 80) | 22 of 23 |
| after the window (lesson 140) | **21 of 23** |
| after 60 lessons of repair (lesson 200) | **21 of 23 in both arms** |

With a single damage the answer returned to 22 in six lessons of repair (experiment 103) or in
twenty-one preference steps (experiment 106). Here sixty lessons did not return it either with
a concentrated repair or with a shared one.

This is worth noting as a separate observation: **when two rows are damaged, the answer is repaired
noticeably worse**, even if the advantage grows. The thread has already seen a divergence of the advantage and the answer in
experiments 99–102; here it appears in a new setting.

## A double spoiling hits more strongly than the sum of its parts

| Quantity | A single damage (experiment 103) | A double one (here) |
|---|---:|---:|
| the dose per row | 10 spoiled lessons | 10 spoiled lessons |
| the pit of `Abs` | 0.9554 | **0.9976** |

The dose per row is the same, but the pit is 4 per cent deeper. The window is twice as wide, and over this time the row
has time to sink more. The value is small, but I note the direction: **a spoiling of two rows is not
cheaper for each of them than a spoiling of one.**

The pit of `Magnitude` was only 0.1869: it simply started from a much lower level,
+0.1474 against +0.9558 of `Abs`. The pits of the two rows must not be compared with each other.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the sum is higher with a shared repair | +0.15…+0.40 | **+0.176562** | a hit |
| the abandoned row will keep falling | by at least 0.05 | **rose by +0.054** | **a miss, in the reverse direction** |
| the lag of the first row with sharing | less than 0.10 | **0.086027** | a hit |

The miss on the second prediction is the most useful result of the experiment. I carried the conclusion of experiment 100
about the sinking of the neighbours over to a case that differs from it exactly in the neighbouring row being
knocked down too. The carrying over turned out wrong.

## What follows from here for the product

1. **When several documents are damaged, the budget of the repair must be shared and not concentrated.**
   Sharing equally gave 46 per cent more of the total quality. The cause is in the shelf: finishing
   an almost repaired document is expensive and useless.
2. **The rule of the transition is simple:** as soon as the gain on the current document has fallen, move
   the lessons to the next damaged one. The shelf comes at about the third ten of lessons.
3. **Kindred documents repair each other.** The repair of one raised the other by 0.054 without
   a single lesson addressed to it. How much this depends on the likeness is not measured.
4. **Do not carry the conclusion about the sinking of the neighbours over to damaged neighbours.** For whole rows
   the repair of a neighbour is harmful (experiment 100), for damaged ones slightly useful. These are different cases.
5. **Watch the answer separately.** With two damages sixty lessons of repair raised
   the advantage but did not return the answer. A growth of the advantage again does not mean here that the answer is repaired.

## The limits

1. **One run per arm.**
2. **Two damaged rows are two.** The behaviour with three and more was not checked.
3. **The distribution of the budget is checked at two points**, "everything to one" and "equally". Intermediate
   shares were not checked, and the optimum is not determined by them.
4. **It is precisely `Abs` and `Magnitude` that are damaged**, the rows marked in the set as "the same
   rule, another name". The rise of the abandoned row may be entirely explained by their likeness;
   the experiment did not separate this. On an unlike pair the effect may be different or absent.
5. **The depth of the pit is not directly comparable with experiments 103–108**: the window is twice as wide.
6. **The node records the right characters of the answer only for the affected row.** For the second
   damaged row only the advantage is measured; this limitation was named in the card in advance.
7. **There is one rate of the lessons, `3e-3`;** preference steps were not used in this experiment at all.
   Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   All numbers of the report are taken from the arrays `arms[*]` and from the curves of the lessons.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2147.0 seconds.

> A note of 24.10.2026 (the executor), after experiment 110: the guess of this report, that the rise
> of the abandoned row is explained by its likeness to the repaired one, **is refuted**.
> An unrelated damaged row rose by +0.1136, that is **twice as strongly** as a like one
> (+0.0543). The picture turned out different and wider: all rows rise except a whole
> unrelated one, and only it falls (−0.085, which confirms experiment 100). A damaged one
> is pulled up regardless of the likeness; a whole like one grows; a whole unrelated one
> sinks. An important reservation named in the report of experiment 110: all three rows of the set
> are spoiled in one way, by a mixed-up branch of a condition, so "any
> damaged one is pulled up" and "one spoiled in the same way is pulled up" are not separated by this experiment. The original
> text is kept.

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
