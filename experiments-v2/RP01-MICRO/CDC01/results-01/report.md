# Experiment 68: the resistance to spoiling grows every cycle, but at the third one the repair loses almost half of its force

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the resistance really grows, as experiment 67
supposed, but a limit of the scheme was found from the other side: the repair weakens.

The raw files: [the summary](n63c-probe.json), [the curve of continuous corruption](A_all_stale_60/dose-curve.json),
[the curve of three cycles](B_three_cycles/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-CYCLES-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CYCLES-01.md).

## Two built-in checks are passed

The first ten lessons of the arms matched. The first **thirty** lessons of the arm with the cycles matched
experiment 67 **exactly: the maximal divergence is zero**. This is the third confirmation in the series that
the training is reproduced byte for byte between independent runs.

## The resistance grows every cycle: all three signs

| The cycle of spoiling | The margin before the block | Eaten by the first lesson | The lesson of crossing zero | The bottom of the block |
|---|---:|---:|---:|---:|
| first | +0.835611 | **73.6 %** | **2** | −0.571550 |
| second | +0.463086 | **51.1 %** | **3** | −0.486940 |
| third | +0.576129 | **25.6 %** | **5** | −0.403089 |

All three quantities improve monotonically. By the third cycle one outdated lesson eats a share of the margin
four times smaller than at the beginning, and the advantage holds in plus twice as long. The supposition
of experiment 67 is confirmed and strengthened.

## But the repair weakens, and at the third cycle sharply

| Repair | From where | Up to where | Rise |
|---|---:|---:|---:|
| first | −0.571550 | +0.463086 | 1.034636 |
| second | −0.486940 | **+0.576129** | **1.063070** |
| third | −0.403089 | **+0.203914** | **0.607003** |

The first two repairs raise the advantage by about the same amount. **The third raises it
by 43 % less.** And this despite the fact that it got the shallowest bottom of the three.

From here comes the main number of the experiment: **the top after the repair went down: 0.463, then 0.576, then
0.204.** The third cycle ends at a quarter of the original margin of +0.836.

## The scheme still wins, and by a lot

| After sixty lessons | Advantage | Right characters | Surprise |
|---|---:|---|---:|
| continuous spoiling | **−0.740817** | 20 of 23 | 1.3698 |
| three cycles of spoiling and repair | **+0.203914** | **22 of 23** | **0.5262** |
| (for comparison: acquired) | +0.835611 | 22 of 23 | 0.5734 |

The arm with the cycles ends **in plus**, with a completely restored answer, 22 characters of 23,
as in the acquired state, and with a surprise even better than the acquired one. The arm
of continuous spoiling ends deep in minus and with lost characters.

That is, over sixty lessons the scheme "gets spoiled and repaired" turned out not merely viable
but noticeably better than doing nothing.

## What this means and what the experiment does not say

The scheme withstands three cycles: the answer is restored completely, the advantage stays
positive, the resistance to spoiling grows.

But its limit is visible, and it is not where I looked for it. The danger is not that the model becomes
fragile, on the contrary. The danger is that **the repair loses force**: the third one raised the advantage almost
twice as weakly as the first two. If this goes on, at some cycle the repair will stop pulling
the advantage into plus. **This experiment does not answer at which cycle exactly**, and I will not invent one: three
points do not set a law.

## The examination rows

| State | Examination 1 | Examination 2 |
|---|---|---|
| acquired | 0 of 29 | 2 of 21 |
| continuous spoiling | 0 of 29 | 2 of 21 |
| three cycles | **1 of 29** | **1 of 21** |

One is acquired, one is lost. There is still no transfer to unfamiliar rows; the examination here
is tiny, and I make no conclusions from it.

## The limits

1. **One run per arm.** The direction is confirmed by the monotonicity of three quantities and by the exact
   match of the first thirty lessons with experiment 67.
2. **Three cycles are three points and not a law.** The behaviour at the fourth cycle and later is not measured.
3. **The blocks of ten lessons** are inherited from experiments 59 and 67 for the sake of the comparability of the curves. With
   another length of the block the picture may be different.
4. **The retention of one pinned row is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of experiments 57, 58, 59 and 67
   were only read.

The expense: 282 diagnostic forward passes, 2 preference steps, 120 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run took 305.6 s.
