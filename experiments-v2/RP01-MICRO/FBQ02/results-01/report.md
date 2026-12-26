# Experiment 61: the gain in time is confirmed in the reverse order, but it is smaller than the claimed one, and the gain in memory turned out to be an artefact of the order

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the trained start is confirmed again: both lessons
are answered entirely right, 33 characters of 33, and the answer is preserved after ten updates.
hypothesis_status: `PARTIALLY_SUPPORTED`: the direction of the gain is confirmed in both orders,
the value is lowered, and one of the three claimed gains is withdrawn.

The raw files: [arm A](A/arm-result.json), [arm B](B/arm-result.json), [the comparison](verdict.json),
the card: [FROZEN-BASE-CHECK-ORDER-CONTROL-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/FROZEN-BASE-CHECK-ORDER-CONTROL-01.md).

## What was checked

Experiment 60 measured the gain of the correction with the order "first as it was, then the correction" and itself
named its weakness: one ordered pair does not prove causality, the second process could
gain from a warmed-up disk cache. Here the same measurement is made **in the reverse order**,
the correction first. Everything else matches; the budget is halved, therefore the comparison is made
per update.

## The first result: the gain in time is real

| Order | Time per update, as it was | Time per update, the correction | Ratio |
|---|---:|---:|---:|
| Experiment 60: first as it was | 10 188 ms | 7 750 ms | **0.761** |
| **Experiment 61: first the correction** | **10 548 ms** | **8 900 ms** | **0.844** |

The correction is faster **in both orders**. The order as an explanation falls away: if the
gain were created by a warmed-up cache, with the reverse order it would disappear or change its sign.

The same holds for the processor time, which does not depend on waiting for the disk: a ratio of 0.779 in experiment
60 and **0.842** here.

## The second result: the value is smaller than the claimed one

Experiment 60 said "minus 23.9 % of the time". With the reverse order the gain is **minus 15.6 %**.

The difference can be explained: in experiment 60 the correction went second and got a warmed-up cache in addition to
its own gain. This is visible by the numbers themselves too: the arm with the correction spent 7 750 ms
per update when it went second and 8 900 ms when it went first, that is, 14.8 % more.
The arm without the correction almost did not change at that: 10 188 and 10 548 ms.

**The honest wording of the gain: from 16 % to 24 %, and in future one has to rest on the lower
boundary, 16 %.** It is measured under conditions unfavourable for the correction.

## The third result: the gain in memory is withdrawn

Experiment 60 recorded that the peak of the working set of the correction is 13.4 % lower. The control
refutes this.

| Run | First process | Peak of the first | Second process | Peak of the second |
|---|---|---:|---|---:|
| Experiment 60 | as it was | 1 628 614 656 | the correction | 1 410 789 376 |
| Experiment 61 | the correction | 1 489 752 064 | as it was | 1 351 299 072 |

**In both runs the peak is higher for the one that was started first**, regardless of the arm. So the peak
of the working set follows the position in the queue and not the factor. The statement of experiment 60 about
a gain in memory is **withdrawn**; in the report of that experiment it remains as the original record, and
here is its refutation.

The allocated bytes are here too at the level of rounding: minus 355 200 of 18.8 billion, that is,
minus 0.0019 %. This matches experiment 60 and confirms that in memory the factor gives nothing.

## The conditions of a lawful comparison are fulfilled

The trained start is confirmed: 33 characters of 33 on both lessons, and as many after ten
updates. The arms matched byte for byte in the starting and the final state, in all ten steps and
both panels. Without this the difference in the price would mean nothing.

## The limits

1. **Two orders are two points and not statistics.** The experiment answers the question "is the
   gain not created by the order", and answers "no". It does not establish the exact value, that is why
   a range is named.
2. **The machine is not isolated**: an outside load influences the time and is not controlled.
3. **What is measured is the price of one check inside a training step** and not of the whole training.
4. **Ten updates** are a small budget; the comparison with experiment 60 is made per update.
5. **There was no independent check.** The product code was not changed; the node of experiment 60 and the sources
   of the node of experiment 04 were only read.

Expense: 8 diagnostic forward passes per arm, 10 preference updates per arm,
generations and calls of an external teacher: zero.

> A note of 23.10.2026 (the executor), after the publication: when sending to the store nothing was
> uploaded anew, not one snapshot of the model. The cause is checked by a direct comparison of the fingerprints:
> the snapshots of this experiment **match byte for byte** the first ten snapshots of experiment 60; steps
> 1, 5 and 10 of arm A are checked, all three matched. This is not an accident but a consequence of the same
> trained start, the same lessons and the same order of the training, and at the same time a free
> additional proof: the training is reproduced between independent runs
> byte for byte. The store addresses the content by its fingerprint, therefore the repeated bytes did not take up
> any space.

> A note of 23.10.2026 (the executor), after experiment 62: **the value "minus 15.6 % of the time" and
> the range "16–24 %" are lowered to "the direction is confirmed, the value is not established".**
> Experiment 62 showed that three repetitions of the setting "comparison by byte ranges" give 7 750,
> 8 900 and 9 222 ms per update, a spread of 19 % with identical work. The range named here
> was obtained from two points and did not take this spread into account. What remains in force:
> the conclusion that the order does not create the gain, and the withdrawal of the gain in memory; both rest
> on the sign and on the repeating artefact of the position and not on percentages. The original text of the report
> is kept.
