# Experiment 65: 164 902 bytes per update, and the prediction by the structure of the code agreed with the measurement to 1.3 %

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training matched byte for byte in all six runs;
the trained start is confirmed: both lessons are answered completely right, 33 characters of 33.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`, the axis: allocated bytes per update.
The sign declared in advance is fulfilled: the ranges of three repetitions **do not overlap**.

The raw files: [the summary](verdict.json), six directories `run-NN-X`,
the card: [BACKWARD-SCRATCH-QUALIFIED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/BACKWARD-SCRATCH-QUALIFIED-01.md).

## What was measured

At the backward pass of preference training a softmax is computed for every active target
position, and it needs a temporary array as long as the vocabulary. The original code created
a new array **for every position**; the correction creates one array **per call of the backward
pass** and reuses it.

This is the third and last resource factor of the family 04–07 that was not remeasured. The factor of experiment 04
is remeasured by experiment 60, the factor of experiment 06 by experiment 64.

## The answer: the size can be named

| Setting | Three measurements, bytes per update | Median | Spread |
|---|---|---:|---:|
| as it was | 1 879 184 859 · 1 879 189 193 · 1 879 189 678 | 1 879 189 193 | **0.0003 %** |
| the correction | 1 879 024 252 · 1 879 024 291 · 1 879 029 264 | 1 879 024 291 | **0.0003 %** |

The ranges do not overlap, the gap is 155 595 bytes with a spread inside a setting of about five thousand.

**The saving: 164 902 bytes per every update**, 0.0088 % of the whole training.

## The prediction by the structure of the code agreed

The card required to compare the measured with what follows from the structure. We count:

| Quantity | Value | Where from |
|---|---:|---|
| The size of the vocabulary | 629 | the setting of the model of the common trained start |
| The size of one temporary array | 2 544 bytes | 629 × 4 bytes + 24 bytes of the header, alignment to 8 |
| Characters in the answer of a lesson | 33 | the panel of the run |
| Saved arrays per one backward pass | 32 | one array is created anyway |
| Backward passes per update | 2 | the right and the rejected sides |
| **The prediction** | **162 816 bytes** | 2 × 32 × 2 544 |
| **Measured** | **164 902 bytes** | the medians of three repetitions |
| The divergence | **1.3 %** | — |

One and a half per cent fall on the headers of objects and small things of the accounting. For me this is the main
check of the experiment: the measured number is not just "some number", it is derived from the size of the vocabulary,
the length of the answer and the number of backward passes. Exactly what was intended was measured.

## Time: again not a word of a conclusion

The spreads of time were **39.1 % and 40.0 %**, the ranges overlap. This is even worse than in
experiment 63, where the spread was 19 %. The machine keeps drifting, and there is no conclusion about time
here; the numbers lie in the readings as an observation.

## The conditions of lawfulness are fulfilled

The training matched **byte for byte in all six runs**: the same starting and final
states, the same ten losses, the same panels. The trained start is confirmed: 33 characters
of 33 on both lessons, and as many after the updates.

## How this differs from the original experiment 05

The original experiment reported minus 312 328 bytes **over two updates**, that is about 156 164 per
update. Here it is 164 902, a difference of 5.6 %. This is close, unlike the factor
of experiment 06, where the divergence was 1.65 times. The explanation is plausible: this saving depends
only on the size of the vocabulary and the length of the answer, which are the same in both experiments, and the saving
of the factor of experiment 06 depends on the optimizer state, which is different on an untrained model.

## The limits

1. **Three repetitions are three points.** For allocations this is enough: the own noise of the counter is
   thirty times smaller than the effect.
2. **The saving is proportional to the size of the vocabulary and the length of the answer.** On other data the size
   will be different; the formula above lets one recompute it.
3. **One backward pass inside a training step is measured** and not the whole training.
4. **No conclusion about time.**
5. **There was no independent check.** The product code was not changed; the node of experiment 05 was only read.

The expense: six runs of ten preference updates and 8 diagnostic forward
passes each; generations and calls of the external teacher: zero. The whole run took about 19 minutes.
