# Experiment 63: the value cannot be named: over sixteen minutes the machine became twice as slow, and this is larger than any measured effect

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training matched **in all ten runs
byte for byte**: identical starting and final states, identical ten losses, identical
panels. The trained start is confirmed.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: by the criterion declared in advance the value
cannot be named: the ranges of the five repetitions overlap almost completely.

The raw files: [the summary](verdict.json), ten directories `run-NN-X`,
the card: [FROZEN-BASE-CHECK-REPEATS-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/FROZEN-BASE-CHECK-REPEATS-01.md).

## What was checked

Experiment 62 showed that three repetitions of one setting diverge by 19 %, and demanded five
repetitions with an alternation of the order before percentages are named. Here this is done: ten
runs, five per setting, the order `A B B A B A A B A B`, the sums of the positions are 27 against 28.

The card declared the criterion in advance: **the value may be named only if the ranges of the five
repetitions do not cross.**

## A direct answer: it cannot

| Setting | Five values, ms per update | Median | Spread |
|---|---|---:|---:|
| as it was, element by element | 7 516 · 10 566 · 16 715 · 20 217 · 21 855 | 16 715 | **190.8 %** |
| the correction, byte ranges | 6 964 · 7 299 · 13 414 · 14 413 · 14 630 | 13 414 | **110.1 %** |

The ranges overlap almost entirely. For the processor time it is the same: a spread of 110.5 % and
66.5 %, the ranges overlap.

The shift of the medians, minus 19.7 % of the time and minus 22.9 % of the processor time, agrees with all
the previous measurements, but with such a spread this is **not a value of the effect but a match of the direction**.

## Why the spread is such: the machine drifted

The values grow in the course of the run and do not jump at random:

| Position | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Setting | A | B | B | A | B | A | A | B | A | B |
| ms per update | 10 566 | 7 299 | 6 964 | 7 516 | 13 414 | 21 855 | 20 217 | 14 413 | 16 715 | 14 630 |

The first four runs fit into 6 964…10 566 ms, the last six into 13 414…21 855.
**2.22 times slower.** Sixteen minutes of continuous work, and the machine became twice
as slow regardless of the setting.

This is exactly the reason why the alternation of the order did not save it: it evens out the position in a pair
but does not protect from a drift that is larger than the effect itself.

## What can still be said about the direction

The drift is slow, therefore **neighbouring** runs are comparable with each other. This is a post-hoc analysis, in
the card it was not declared, and therefore it cannot be a ground for a value, only for
a direction:

| Neighbouring positions | as it was | the correction | difference |
|---|---:|---:|---:|
| 1-2 | 10 566 | 7 299 | −30,9 % |
| 3-4 | 7 516 | 6 964 | −7,3 % |
| **4-5** | **7 516** | **13 414** | **+78.5 %** ← the pair fell on the jump of the drift |
| 5-6 | 21 855 | 13 414 | −38,6 % |
| 7-8 | 20 217 | 14 413 | −28,7 % |
| 8-9 | 16 715 | 14 413 | −13,8 % |
| 9-10 | 16 715 | 14 630 | −12,5 % |

The correction is faster in **six pairs of seven**; the only exception is the pair that fell
exactly on the jump of the slowing down. Together with experiments 60 and 61, where the direction matched too, this is
a sufficient ground **to take the correction** but not a sufficient one to name a percentage.

## A strong side result: reproducibility

Ten independent processes gave **a training identical byte for byte**: one and the same fingerprint
of the starting state, one and the same fingerprint of the final one, one and the same ten values of the losses,
one and the same panels. This is the widest check of reproducibility in the series, and it passed
completely.

## A conclusion about the method of the whole series

The training time **must not** be measured by separate processes on this machine: the environment's own drift
over the time of one experiment exceeds the measured effect several times. All the percentages of time
named in experiments 60, 61 and 62 are hereby confirmed as premature; there they are already
lowered.

In order to get a value, another setup is needed: both implementations alternate **inside one
process** many times in a row, so that the drift acts on both identically and cancels out. This is
a separate piece of work, and it is worth doing only if somebody really needs the value:
it does not change the decision about transferring the correction, because the direction is already confirmed.

## The limits

1. **Five repetitions are five points.** The median and the boundaries are named as observations; confidence
   intervals were not computed.
2. **The analysis of neighbouring pairs is made post-hoc** and was not declared in the card. It is fit for
   a direction and not fit for a value: I say this directly and do not pass it off as a plan.
3. **The machine is not isolated**, and this turned out to be not a reservation but the main result.
4. **What is measured is the price on this model and this budget.**
5. **There was no independent check.** The product code was not changed; the node of experiment 04 was only read.

Expense: ten runs of ten preference updates each and 8 diagnostic forward
passes each; generations and calls of the external teacher: zero. The whole run took about 38 minutes.

Separately about a hitch: the first summary failed on a mismatch of the name of a field: the trainer writes the names
of the fields with a small letter, and in the summary I addressed the name with a capital one. By that
moment all ten runs had already finished and been saved; the summary was started again separately, without a repeated training.
