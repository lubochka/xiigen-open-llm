# A correction of the conclusion of 25 October 2026: experiment 47 (HNSW-QUERY-NORM-REUSE-01)

This is **a correction of the wording of the conclusion and not a new run**. No training was started: not one
new training step, not one new call of the model. The original report and the saved data are not
changed and not rewritten: the correction lies next to them.

## What was said too widely

The heading of the original report says: "The measured expense: there is no gain, and the cause cannot be
attributed", and the final line: "on the measured axis there is no gain". Read as a general conclusion,
this denies an improvement that is measured and saved in the same data.

## What the saved data show

The file of the indicators (`metrics.json`) has two different stretches, and they diverge in sign.

**The warm stretch**: there the change helped:

| Quantity | Arm A | Arm B | Difference |
|---|---:|---:|---|
| Training time | 100.7398 ms | 83.0755 ms | **faster by 17.6643 ms** |
| Processor time of the training | 109.375 ms | 78.125 ms | **less by 31.25 ms** |

**The main stretch**: there the change hindered: a training time of 3.1809 against 3.9071 ms, that
is, arm B is slower; the addition and the allocation of memory are worse too.

The quality of the training is kept without changes: the previous four answers of four are retained,
the new ones 0/4 → 4/4.

## The corrected wording

The right conclusion consists of two parts:

1. **On the warm stretch a gain is measured** both in time and in processor time.
2. **On the main stretch and in memory there is no gain**, there the change is worse.

The general wording "there is no gain" is right only about the total at the assigned size. As
a statement about all the measured axes it is wider than the available data.

## What this correction does not claim

The difference of the warm stretch can be neither declared a proved speed-up nor written off as a proved
noise: there was no separate protocol for measuring time here. A large graph and a stable time are
a separate goal, and this experiment was not set up for it.

## The limit

The correction touches only the wording of the conclusion. The numbers are taken from the saved file of
the indicators and the saved report; no new measurements were made.
