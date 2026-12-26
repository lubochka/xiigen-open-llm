# Experiment 60: on a trained start the gain turned out to be not in the memory but in the time: a quarter of the training time

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the trained start is confirmed by a direct reading: both
lessons are answered **entirely right**, 33 characters of 33, the average rank of the right character is 1.00,
the surprise is 0.00017. After twenty updates the answer is preserved completely.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the axis is the time and the processor time of twenty
updates with a training identical byte for byte.

The raw files: [arm A](A/arm-result.json), [arm B](B/arm-result.json), [the comparison](verdict.json),
the card: [FROZEN-BASE-CHECK-QUALIFIED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/FROZEN-BASE-CHECK-QUALIFIED-01.md).

## Why this experiment

Today's panel proved that in experiments 04, 05, 06 and 07 there was no training: zero right
characters of the answer in all nine states. Their resource numbers are right as a measurement of the price, but
they had no right to be called "the same training work, only cheaper". The panel itself only measured:
there was no step of correction in it. This experiment makes that step: the same factor, but measured where
the training is real.

## The trained start is confirmed, and this is a striking contrast

| State | First lesson | Second lesson |
|---|---|---|
| Saved states of experiments 04–07 (the panel today) | 0 characters of 33 | 0 characters of 33 |
| **The trained start of this experiment** | **33 of 33, the answer is entirely right** | **33 of 33, the answer is entirely right** |

The surprise of the right answer is 0.000168 and 0.000170, the average rank of the right character is exactly
1.00. This is not "partly mastered": it is a completely learned answer.

After twenty preference updates the answer is **preserved entirely**, and the advantage of the right
text over the rejected one grew:

| Lesson | Advantage before | Advantage after |
|---|---:|---:|
| the first | +0.368063 | **+0.511103** |
| the second | +0.331574 | **+0.413142** |

The loss of the preference training fell from 0.912644 to 0.755932, the reward for the right side
grew from zero to 0.254148. That is, the training went for real and in the needed direction.

## The arms matched byte for byte

All seven checks of equality passed: the fingerprint of the starting state, the fingerprint of the state after,
all twenty records of the steps, both panels, the step of the optimizer, the number of updates. The trainable
parameters were really written in both arms.

Without this equality the difference in the price would mean nothing. Here it means exactly what it must.

## The main result: the gain is not where it was looked for

| Measurement | Arm A, as it was | Arm B, the correction | Difference |
|---|---:|---:|---:|
| **Time of twenty updates** | 203 769 ms | **154 996 ms** | **−48 773 ms, −23.9 %** |
| **Processor time** | 192 812 ms | **150 188 ms** | **−42 625 ms, −22.1 %** |
| Peak of the working set | 1 628 614 656 | **1 410 789 376** | −217 825 280, −13.4 % |
| Bytes allocated | 37 583 971 872 | 37 583 130 048 | −841 824, **−0.0022 %** |
| Garbage collections | 1865 · 111 · 76 | 1864 · 115 · 74 | within the noise |

The original experiment 04 reported a gain in the **allocated memory** (minus 312 328 bytes) and explicitly
recorded that no gain in time is observed. On a trained start and on a real model
the picture is the reverse: **the gain in memory is zero within the rounding, and in time it is almost
a quarter.**

## Why it is so, if one looks at the mechanism

An element-by-element comparison creates only a pair of enumerators per array, and that is why the difference in
the allocated memory comes out tiny. But for each element it pays with a call through
a delegate and a passage through an interface. A comparison by byte ranges does the same work in whole
blocks.

Hence the form of the result: **little memory, much time**. The original experiment measured exactly the axis
on which the factor gives almost nothing, and missed the one on which it gives much.

The scale can be explained: the check goes through all 39 arrays of the frozen base at each of the twenty
steps, and the base is almost the whole model of 47.9 MB in size.

## The limits

1. **One run per arm and a fixed order A, then B.** The time and the processor time
   remain observations: one ordered pair does not by itself prove causality. What speaks in
   favour of the conclusion is that the processor time, which does not depend on waiting for input and output,
   shows the same value, minus 22 %, and that the form of the result matches the construction of the code.
2. **Twenty updates are a small budget.** The conclusion concerns the price on this trajectory and not
   the quality of the training.
3. **What is measured is the price of one check inside a training step** and not of the whole training.
4. **The package of the trained state is accepted on the basis of its passport** and checked by the panel, but it was not
   trained anew. Its fingerprint is compared byte for byte before the loading.
5. **There was no independent check.** The product code did not change; the sources and both variants
   of the factor in the node of experiment 04 were only read.

Expense: 8 diagnostic forward passes per arm, 20 preference updates per arm,
generations and calls of an external teacher: zero. Arm A took 219.3 s in total, arm B 173.7 s.

> Note of 23.10.2026 (executor), after experiment 62: **the value "minus 23.9 % of the time"
> is lowered to "the direction is confirmed, the value is not established".** Experiment 62 put six
> measurements of three experiments together and showed that three repetitions of one and the same setting,
> the comparison by byte ranges, give 7 750, 8 900 and 9 222 ms per update, that is,
> a spread of 19 % with completely identical work. This is comparable with the measured
> effect itself, therefore it was too early to name a percentage from one ordered pair. The conclusion about the benefit
> of the correction remains: both measurements of the element-by-element comparison (10 188 and 10 549) are above all three
> measurements of the byte ranges, the ranges do not cross. The original text of the report is preserved.
