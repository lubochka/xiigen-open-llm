# Experiment 85: there is no middle, the choice is almost binary. Spreading the repair a little gives almost the whole benefit to the set, and the spoiled row can be returned only by giving it almost everything

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_REFUTED`: by the sum of the set the prediction hit, by the place
of the collision it **was not confirmed**: there is no proportion.

The raw files: [the summary](n63c-probe.json),
[the repair in equal parts](A_equal_share/dose-curve.json),
[the repair with weights](B_weighted_share/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-WEIGHTED-REPAIR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-WEIGHTED-REPAIR-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm "early and wide" of experiment 84 **byte for byte over all
eleven fields**, including the labels of the lessons. The first forty lessons of arms A and B matched
each other, zero divergences. The sixteenth exact reproduction in a row.

## Three distributions with one budget and one moment of detection

I count by **the averages over the last twenty-four lessons**: this number is a multiple of both periods
of the distribution (four and six), so neither distribution gets an advantage from what
the run ended with.

| Distribution | To the place of the collision of 80 lessons of repair | The place of the collision | The share of the reference point | The sum of the set |
|---|---:|---:|---:|---:|
| everything to the place of the collision | 80 | **+0.7193** | **86 %** | +1.0134 |
| weighted, half to it | 50 | +0.4473 | 54 % | **+1.8203** |
| equally to all four | 35 | +0.5111 | 61 % | **+1.8869** |

## There is no middle: both dependencies are sharply nonlinear

**By the sum of the set the spreading saturates almost at once.** The transition from "everything to one row" to
"equally" gives +0.874. But between the weighted distribution and the equal one the difference is only **0.067**,
four per cent. That is, **once it is spread at least a little, almost the whole benefit to the set is already
received**; further the share is almost unimportant.

**By the place of the collision it is the opposite.** To return this row to 86 %, it needs **everything**.
Half of the budget (50 lessons of 80) gives only 54 %. An increase of its share from 35 to 50 lessons,
that is by 43 %, **did not improve** its position, it stayed in the same area.

My prediction was "a middle without surprises": the sum +1.7…+1.9 and the place of the collision
72…80 %. By the sum I hit (+1.82). By the place of the collision **a miss**: 54 % instead of 72…80 %.
There is no proportion.

## An honest limit: I cannot claim non-monotonicity

Formally the weighted distribution gave the place of the collision **a worse** result than the equal one (0.447 against
0.511), although it had more lessons. This looks non-monotonic, but **one must not claim
this**: the advantage swings from lesson to lesson, and the span of the swings over the last
twenty-four lessons is 0.066 with the weighted distribution and 0.076 with the equal one, that is
**not smaller than the difference itself** of 0.064. One run per distribution is too little for such a conclusion.

What can be claimed with confidence: **between 35 and 50 lessons the place of the collision does not improve**,
staying at about 0.45…0.51, while with 80 lessons it equals 0.72. The gap to 80 lessons
(0.21…0.27) is **three times larger** than the span of the swings, and it is reliable.

## What follows from here for the product

1. **The choice is almost binary and not a smooth tuning.** An intermediate distribution does not give
   an intermediate result: it gives almost the full benefit to the set and almost no benefit
   to the spoiled row.
2. **If the set is important, the repair can be spread sparingly.** Even a share of one sixth per neighbour
   brings almost the whole gain; there is no reason to spend more.
3. **If exactly the spoiled row is important, practically the whole repair must be given to it.**
   Half of the budget does not return it.
4. **The fork from experiment 84 is real**, a compromise does not remove it. One will have to decide what
   is more important and not look for a middle.

## The limits

1. **One run per distribution.**
2. **One intermediate distribution is checked** and not a curve. Where exactly between 50 and 80
   lessons the place of the collision begins to recover the experiment does not say.
3. **The non-monotonicity is not proven**, see the section above; the difference is smaller than the span of the swings.
4. **The check set is complete and coincides with the measured one**, an upper estimate of the width.
5. **There is one moment of the switching off**, after the fortieth lesson.
6. **The sum of the set counts four rows with an equal weight**, the same reservation as in experiment 84.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.
