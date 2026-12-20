# A repetition of experiment 02: the saving is confirmed on a trained start, and along the way it is found that the accuracy passes through a maximum and then spoils

23 October 2026, the run `results-01`. The topic of the training is the sign of the result of a subtraction in C#.
The trained unit is a Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training took place before the measured window: both training
rows were brought from zero right ones to two right ones of two, and both remained right after the window.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the axis is the allocated bytes over four native
updates with a course of the training identical byte for byte.

The raw files: [arm A](A.json), [arm B](B.json), [the comparison](verdict.json), [the log of A](arm-A.log),
[the log of B](arm-B.log), the card:
[NEURAL-FROZEN-TRANSPOSE-RETRAINED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/NEURAL-FROZEN-TRANSPOSE-RETRAINED-01.md).

## What this repetition mended

The analysis of all fifty six experiments named experiment 02 the first of the seven that need a corrected
experiment design. The original experiment measured the saving over four updates, but over these four updates
the model learned nothing: zero right answers before and zero after. So it came out that the price measured was that
of a trajectory that teaches nothing.

Here the same is measured **on a really trained start**: first a stretch of acquisition without the cache, common to both
arms, and only then the same four updates with the cache and without it.

## The training took place

| Moment | Right training ones | What it answers | Surprise | Average rank |
|---|---|---|---:|---:|
| cold start | 0 of 2 | `=` to both rows | 7.960885 | 206.5 |
| after 250 updates | **2 of 2** | `+` and `−`: both right | 2.384083 | **1.0** |
| after the measured window, arm A | 2 of 2 | `+` and `−` | 2.333191 | 1.0 |
| after the measured window, arm B | 2 of 2 | `+` and `−` | 2.333191 | 1.0 |

This is exactly the "nonzero mastered answer at the entry and its preservation" that the analysis demanded.
It is important that the answers are **different**: `+` to one row and `−` to the other. Such a match
cannot be explained by a constant answer: this is a learned distinction on the training rows.

On the examination rows there is no distinction: the model answers both with `−`, hitting one of the two.
The rule of the sign in a general form **is not claimed**: the analysis warned directly that one hit of
two equals a constant answer.

## The arms matched byte for byte

All thirteen checks of equality passed: an identical number of updates of the acquisition, an identical
fingerprint of the whole sequence of the losses, identical weights and moments of the optimizer on the trained
start, all recorded logits identical; in the measured window identical four values of the losses,
identical final weights, moments and logits; the frozen base did not change in both arms;
the trainable parameters were really written in both.

Without this equality the difference in the price would mean nothing. Here it means exactly what it
must: **the same training work performed more cheaply**.

## The price

| Measurement | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| Bytes allocated | 13 631 888 | 12 124 496 | **−1 507 392 (−11.06 %)** |
| Cache misses | 0 | 8 | the mechanism is as predicted |
| Cache hits | 0 | 24 | the mechanism is as predicted |
| Held by the cache | 0 | 249 856 bytes | the payment for the reuse |
| Time, ms | 16.4268 | 17.9350 | there is no gain in time |
| Processor time, ms | 15.625 | 15.625 | below the resolution of the counter |
| Peak of the working set | 45 010 944 | 45 326 336 | +315 392 bytes |
| Garbage collections | 2 · 2 · 1 | 2 · 2 · 1 | identical |

**The saving matched the original experiment to the byte.** There it was 13 647 840 → 12 140 448, a difference of
−1 507 392. Here 13 631 888 → 12 124 496, the difference is the same −1 507 392. Both arms are shifted by a
constant 15 952 bytes relative to the original experiment: this is the price of the added reading of the training
panel. A match of the difference to the byte means that the saving depends only on the matrices and the number
of accesses and not on whether the model is trained or not. The original conclusion stood on a trained start.

There is still no gain in time: the arm with the cache is one and a half milliseconds slower and holds
approximately 250 kilobytes more. The saving here is in copying and garbage, not in speed.

## A side finding: the accuracy passes through a maximum and then spoils

The run of the acquisition was inspected every twenty five updates, and this showed what was not
visible in the saved long probe, which looked at the points 0, 4, 20, 100 and 400:

| Updates | Right training ones | What it answers | Surprise | Average rank |
|---:|---|---|---:|---:|
| 100 | 0 of 2 | `X` to both | 3.8370 | 9.5 |
| 150 | 0 of 2 | — | 3.4309 | 4.0 |
| 175 | 1 of 2 | — | 3.1388 | 2.5 |
| 225 | 1 of 2 | — | 2.6692 | 1.5 |
| **250** | **2 of 2** | `+` and `−` | **2.3841** | **1.0** |
| 400 (the saved probe) | 1 of 2 | `+` to both: a constant answer | 1.8879 | 1.5 |

**The surprise goes on falling, and the correctness of the answer gets worse.** At the two hundred and fiftieth
update the model answers both rows right; by the four hundredth it slides down to a constant
`+`, although the average loss became smaller. The averaged loss improves because the probability
of one row grows faster than the probability of the other falls.

Hence a direct consequence for the previous conclusion: the saved long probe measured a point **after**
the maximum and therefore looked like "the training does not work". It did work; the looking was late.

The comparison is lawful because this is one and the same deterministic trajectory: what matched is the first
loss of 6.620899, the cold surprise of 7,960885496452843 to the fifteenth digit and the point at the
hundredth update, 3.8370 with a rank of 9.5 in both runs. The seeds, the order of the rows, the training
rate and the construction of the model are identical.

## The limits

1. **This run has no measurement of its own at the four hundredth update**: the acquisition is stopped
   at the two hundred and fiftieth, as was assigned. The point 400 is read from the saved probe.
   The match of the trajectories is confirmed at three points and not at all of them.
2. **The examination is not learned.** On unfamiliar rows the answer is constant; there is no transfer of the rule of the sign.
3. **What is measured is the price of four updates** and not of the whole training. The saving in copying is not
   a measured speed-up: by time the arm with the cache is even slightly slower.
4. **One execution per arm.** The time and the peak memory are noisy by nature; the match of the difference
   of the allocations with the original experiment to the byte speaks exactly about the allocations, not about the time.
5. **This is training with a teacher and low-rank adapters.** The result directly proves nothing
   for preference training.
6. **There was no independent check.** The product code was not changed; the copy of the sources of the original
   experiment 02 was only read.

Expense: the acquisition of 250 native updates per arm in 1.43 s, the measured window of 4 updates per
arm, 10 inspections per arm of 2 forward passes each, panels of 4 forward passes each; generations and
calls of an external teacher: zero. Both arms together took about 4 s.
