# Experiment 69: the limit did not come in five cycles: instead of a failure of the repair the model goes deaf, the fluctuation fades by half per cycle

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: what was looked for is a cycle at which the repair does not bring
the advantage into the plus. **There is no such cycle among the five.** Instead another behaviour was discovered.

The raw files: [the summary](n63c-probe.json), [the curve of continuous corruption](A_all_stale_100/dose-curve.json),
[the curve of five cycles](B_five_cycles/dose-curve.json), [the log of the work](progress.log),
the card: [COLLISION-CYCLE-LIMIT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CYCLE-LIMIT-01.md).

## Both built-in checks are passed

The first ten lessons matched in both arms. The first **sixty** lessons of the arm with the cycles
matched experiment 68 exactly. The fourth confirmation in a row of the byte-for-byte reproducibility.

## A direct answer to the question of the card

**The limit is not reached.** The repair brought the advantage into the plus in all five cycles:

| Cycle | Peak after the repair |
|---|---:|
| 1 | +0,463086 |
| 2 | +0,576129 |
| 3 | +0,203914 |
| 4 | +0,118581 |
| 5 | **+0,063970** |

Not once did the repair end in the minus. But the peak falls, and falls regularly.

## What really happens: the fluctuation fades

| Cycle | Eaten by the first lesson | Zero at lesson | Bottom | Rise of the repair | Peak | Swing |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 73,6 % | 2 | −0,571550 | 1,034636 | +0,463086 | 1,0346 |
| 2 | 51,1 % | 3 | −0,486940 | 1,063070 | +0,576129 | 1,0631 |
| 3 | 25,6 % | 5 | −0,403089 | 0,607003 | +0,203914 | 0,6070 |
| 4 | 20,5 % | 4 | −0,183562 | 0,302143 | +0,118581 | 0,3021 |
| 5 | 23,2 % | 6 | −0,138658 | 0,202628 | +0,063970 | 0,2026 |

Beginning with the third cycle **the swing of the fluctuation shrinks approximately by half per cycle**: the ratios
to the previous swing are 0.571, then 0.498, then 0.671.

Both sides shrink at once. The spoiling no longer drops it so deep: the bottom rose from −0.572 to
−0.139. And the repair no longer raises it so high: the peak went down from +0.463 to +0.064.

**The model does not break finally: it goes deaf.** By the fifth cycle it almost stops
reacting both to the outdated text and to the corrected one: the whole swing of the preference shrank from
±0.8 to ±0.13. This is not the failure of the repair that I was looking for, but a loss of sensitivity to both
kinds of lesson.

## The scheme is still sharply better than doing nothing

| After one hundred lessons | Advantage | Right characters | Surprise |
|---|---:|---|---:|
| continuous spoiling | **−0.758762** | 20 of 23 | 1.4197 |
| five cycles | **+0.063970** | **22 of 23** | **0.5636** |
| (acquired) | +0.835611 | 22 of 23 | 0.5734 |

The arm with the cycles finishes in the plus, with a completely restored answer and with a surprise
at the level of the acquired state. The arm of continuous spoiling is deep in the minus.

## What this means

1. **There is no need to fear a failure of the repair**: in five cycles it did not let down even once.
2. **What has to be feared is something else: the fading.** The advantage shrinks by half per cycle, and by the fifth cycle
   the margin of safety is almost exhausted: +0.064 against the initial +0.836. Formally a plus, practically
   on the edge.
3. **The answer remains right all this time**: 22 characters of 23 at the hundredth lesson. That is,
   what goes deaf is exactly the *preference between the two variants* and not the ability to output the text.

If this is transferred to work with documentation: periodic cleanings of outdated material
work, but each pair "pollution, cleaning" eats up the margin of distinguishing. After several
such pairs the model stops telling the right text from the mistaken one, although it still outputs
the right one.

## What the experiment does not say

Five cycles are five points. Whether the fading will come to a shelf or the advantage will go to zero and further into
the minus **is not measured**. I will not extrapolate the ratio of 0.55 to the tenth cycle: this would
be an invention and not a measurement.

## The examination rows

| State | Examination 1 | Examination 2 |
|---|---|---|
| acquired | 0 of 29 | 2 of 21 |
| continuous spoiling | 0 of 29 | 2 of 21 |
| five cycles | 1 of 29 | 1 of 21 |

One is acquired, one is lost; there is no transfer, I draw no conclusions by the examination.

## The limits

1. **One run per arm.** The fading is confirmed by five points and by the monotonicity of the swing from
   the third cycle.
2. **Five cycles are five points.** Beyond the fifth the experiment is silent.
3. **The blocks of ten lessons** are inherited for the sake of comparability with experiments 59, 67 and 68.
4. **The retention of one pinned row is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 442 diagnostic forward passes, 2 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run is 402.2 s.
