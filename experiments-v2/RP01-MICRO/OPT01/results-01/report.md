# Experiment 64: 387 050 bytes per update: the first value in this series that can be named honestly

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training matched byte for byte in all six runs;
the trained start is confirmed: both lessons are answered completely right, 33 characters of 33.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`, the axis: allocated bytes per update.
The criterion declared in advance is met: the ranges of three repetitions **do not overlap**.

The raw files: [the summary](verdict.json), six directories `run-NN-X`,
the card: [OPTIMIZER-STEP-READ-QUALIFIED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/OPTIMIZER-STEP-READ-QUALIFIED-01.md).

## What was measured

Inside the preference training there is a callback that saves the state of the generator of random
numbers. It needs **only the step number of the optimizer**. For the sake of this one number the original code
made a full portable export of the state of the optimizer, that is, it copied the arrays of the accumulated
estimates of the first and the second moments. The correction reads the checked metadata, the version of the format,
the step number, the names, the shapes and the lengths, **without copying the arrays themselves**. The checks are the same.

Experiment 63 proved that the time cannot be measured on this machine: over sixteen minutes it
becomes twice as slow. Therefore the main metric here is the **allocated bytes**, a deterministic
counter, with three repetitions per setting.

## The answer: the size can be named

| Setting | Three measurements, bytes per update | Median | Spread |
|---|---|---:|---:|
| as it was | 1 879 189 810 · 1 879 191 334 · 1 879 194 781 | 1 879 191 334 | **0.0003 %** |
| the correction | 1 878 803 744 · 1 878 804 285 · 1 878 806 926 | 1 878 804 285 | **0.0002 %** |

**The ranges do not overlap.** The gap between them is 382 884 bytes, while the spread inside
a setting is less than five thousand bytes. This is a separation more than seventy times wider than the measurement's own
noise.

**The saving: 387 050 bytes per update.** As a share of the whole training this is 0.0206 %:
not much, but the number is named honestly and confirmed by three repetitions of each setting.

## An internal reconciliation: the saving matched the size of what is no longer copied

The file of the portable state of the optimizer in this model weighs 426 788 bytes: these are exactly the
arrays of the accumulated estimates that the correction no longer copies. The measured saving is
387 050 bytes. The difference of 39 738 bytes is accounted for by the metadata, which are still read:
the names, the shapes and the lengths.

That is, the measured value is not simply "some number" but matches the size of the data
that are no longer there. This is a strong check that exactly what was intended was measured.

## The time is recorded but is not a conclusion

| Setting | Spread of the time | Ranges |
|---|---:|---|
| as it was | 6.6 % | overlap |
| the correction | 13.4 % | overlap |

Exactly as experiment 63 predicted. There is no conclusion about the time here and there cannot be one; the numbers
lie in the readings as an observation.

## The conditions of lawfulness are fulfilled

The training matched **byte for byte in all six runs**: the same starting and final
states, the same ten losses, the same panels. The trained start is confirmed: 33 characters
of 33 on both lessons, and as many after the updates. Without this the comparison would make no sense.

## How this differs from the original experiment 06

The original experiment reported minus 467 944 bytes **over two updates**, that is, about 233 972 per
update. Here it came out as 387 050 per update, 1.65 times more. I do not undertake to explain this
difference: the original experiment had only two updates, into which one-off
expenses could have fallen, and it was measured on an untrained model. I claim only my own number: it is obtained on
a trained start, with three repetitions, with ranges that do not overlap.

## The limits

1. **Three repetitions are three points.** For the allocations this was enough, because the counter's own noise
   turned out to be seventy times smaller than the effect; for the time even thirty would not be enough.
2. **The saving is proportional to the size of the accumulated estimates**, that is, to the number of the trainable
   parameters. On a model with another number of adapters the share will be different.
3. **What is measured is one callback inside a training step** and not the whole training.
4. **No conclusion about the time**: the machine is not isolated, and experiment 63 showed why.
5. **There was no independent check.** The product code was not changed; the node of experiment 06 was only read.

The expense: six runs of ten preference updates and 8 diagnostic forward
passes each; generations and calls of the external teacher: zero. The whole run took about 18 minutes.
