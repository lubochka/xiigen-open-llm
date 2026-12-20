# A correction of the conclusion of 25 October 2026: experiment 44 (IDENTITY-TRAIN-INDEX-01)

This is **a correction of the wording of the conclusion and not a new run**. No training was started: not one
new training step, not one new call of the model. The original report and the saved data are not
changed and not rewritten: the correction lies next to them.

## What was said too widely

The final line of the original report says: "the comparison is valid, but there is no expected benefit in the price
at the assigned size". Read as a general conclusion, this wording erases
a positive training axis that is measured and saved in the same data.

## What the saved data show

The file of the comparison (`comparison.json`) records:

| Quantity | Arm A | Arm B | Difference |
|---|---:|---:|---|
| Time of the training stretch | 22.2294 ms | 19.2621 ms | **faster by 2.9673 ms** |
| Processor time of the training stretch | 31.25 ms | 15.625 ms | **half as much** |

In the original report the deterioration of the memory is kept in the same line: 483 816 against
492 016 bytes are allocated, that is, **+8 200 bytes (+1.69 %)**, and the common phase is worse in time.

The quality of the training is measured and is kept without changes: training rows 11/24 → 19/24, exact
matches 4/8 → 8/8, and arms A and B give an identical result.

## The corrected wording

The right conclusion consists of two parts, and neither must be left out:

1. **On the training stretch the change helped**: the time and the processor time are measurably lower.
2. **In memory and in the common phase the change did not pay off**: 8 200 bytes more are allocated,
   the total time of the phase is worse.

The general negative wording is admissible only about the **total** price at the assigned
size. It does not cancel the measured positive training axis.

## What this correction does not claim

A stable percentage of a speed-up must not be declared from one measurement: this is one run and not
a protocol for measuring time. There is no need to repeat 128 common batches for the sake of rewriting the heading,
and it is not assigned.

## The limit

The correction touches only the wording of the conclusion. The numbers are taken from the saved file of the comparison
and the saved report; no new measurements of the time, the memory or the quality were made.
