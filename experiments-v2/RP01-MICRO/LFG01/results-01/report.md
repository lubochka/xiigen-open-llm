# Experiment 66: 625 957 bytes per update, the prediction matched within 0.3 %, and the whole family 04–07 is finally put together

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training matched byte for byte in all six runs;
the trained start is confirmed: both lessons are answered completely right, 33 characters of 33.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`, the axis: allocated bytes per update.
The criterion declared in advance is met, and the prediction from the card was confirmed.

The raw files: [the summary](verdict.json), six directories `run-NN-X`,
the card: [INITIAL-GRADIENT-COPY-QUALIFIED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/INITIAL-GRADIENT-COPY-QUALIFIED-01.md).

## What was measured

At the start of the backward pass the initial gradient was copied twice: by the outer call and once
more inside the storage of the tensor, which by its construction always makes its own copy.
The correction removes the outer copy; the protective one remains.

This is the **last** resource factor of the family 04–07 that had not been measured again.

## The answer

| Setting | Three measurements, bytes per update | Median | Spread |
|---|---|---:|---:|
| as it was | 1 879 187 220 · 1 879 191 087 · 1 879 193 823 | 1 879 191 087 | 0.0004 % |
| the correction | 1 878 564 620 · 1 878 565 130 · 1 878 568 100 | 1 878 565 130 | 0.0002 % |

The ranges do not overlap. **The saving: 625 957 bytes per update**, 0.0333 % of the whole
training. This is the largest of the three remeasured savings of the family.

## The prediction matched within 0.3 %

The card declared the calculation **before** the run: the initial gradient has the shape of the logits, 124 positions
times 629 words of the vocabulary, 4 bytes each, 311 984 bytes per copy, two backward passes per update,
624 016 bytes in all.

Measured: 625 957. **A divergence of 0.3 %.** This is the best reconciliation in the whole series: the number is not simply
reproducible, it is derived from the length of the sequence, the size of the vocabulary and the number of passes
even before the run is started.

## The time: again without a conclusion

The spreads are 20.8 % and 24.4 %, the ranges overlap. The third experiment in a row confirms the conclusion
of experiment 63: the time is not measurable on this machine.

## The conditions of lawfulness are fulfilled

The training matched in all six runs byte for byte. The trained start is confirmed: 33 characters of 33
on both lessons, and as many after the updates.

## The family 04–07 is put together completely

Now all four resource factors are measured again where the training is real:

| Experiment | What it saves | Bytes per update | Share |
|---|---|---:|---:|
| 07 (remeasured by experiment 66) | a superfluous copy of the initial gradient | **625 957** | 0.0333 % |
| 06 (remeasured by experiment 64) | the copying of the accumulated estimates for the sake of the step number | **387 050** | 0.0206 % |
| 05 (remeasured by experiment 65) | a temporary array for each position | **164 902** | 0.0088 % |
| 04 (remeasured by experiment 60) | the element-by-element comparison of the frozen base | 42 091 | 0.0022 % |
| **all four together** | | **1 220 000** | **0.065 %** |

Here is the answer to the question for the sake of which the family was set up. **All four optimisations together
save six hundredths of a per cent of the allocated memory.** Separately each is measurable and
confirmed by ranges that do not overlap; together they do not change the order of magnitude of the expense.

The factor of experiment 04 stands separately: in memory it gives almost nothing, but in time its
direction is confirmed three times (experiments 60, 61, 63), though without a value, because the time
cannot be measured on this machine.

## The limits

1. **Three repetitions are three points.** For the allocations it is enough: the noise is thousands of times smaller than the effect.
2. **The saving is proportional to the length of the sequence and the size of the vocabulary.** The formula in the card
   allows it to be recalculated for other data.
3. **The share of 0.065 % refers to this model and these lessons.** On a model with another ratio
   of the size of the base and the length of a lesson the share will be different.
4. **No conclusion about time.**
5. **There was no independent check.** The product code was not changed; the node of experiment 07 was only read.

The expense: six runs of ten preference updates and 8 diagnostic forward
passes each; generations and calls of the external teacher: zero. The whole run took about 17 minutes.
