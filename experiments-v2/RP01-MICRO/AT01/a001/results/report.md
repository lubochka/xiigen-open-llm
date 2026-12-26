# The experiment "permutations at the move of attention" (card ATTN-TRANSPOSE-STRIDES-01, number 41)

The technical report. The human report is next to it: [report-for-user.md](report-for-user.md).

## 1. What was checked

Inside the attention layer a tensor of the shape "batch × positions × heads × head size" several times
swaps the second and the third axes: first to lay out the queries, the keys and the values across
the heads, then to gather the result back. The common permutation in
`00.TensorCore/Core/TensorOps.cs::Transpose` is built universally: for every element it
calls `FlatToIndices`, which creates a new array of coordinates, swaps two positions in it
and computes the address through `IndicesToFlat`.

- **Arm A (as it is now):** an array of coordinates is created for every element.
- **Arm B (the correction):** for a four-axis tensor, when the second and the third
  axes are permuted, the address is computed by a direct integer arithmetic, without an array of coordinates. All
  other ranks and pairs of axes go completely by the former code.

The only factor is the switch `TensorOps.ExperimentAttentionTransposeOffsets`.
The order of copying the elements, the values, the data, the adapters, the optimizer and the random
number generator are the same. The text of the edit: [one-factor.diff](one-factor.diff).

Two counters of reachability (`ExperimentEligibleCalls`, `ExperimentEligibleElements`)
stand in the common part of both arms, before the branching, and count identically in A and in B.

## 2. How it was measured

The pinned state of the sources is `66947785d1318f7cbbc88118f3156cdc75001e16`, 36 files,
for each the git object hash is checked against the card's source-closure passport
(`docs/plans/replanning-possible-diffs/2026-10-20-card-reconciliation/0ea-attn-source-closure.json`).
The passport of the copies: [source-copy-manifest.json](source-copy-manifest.json).

The common trained start of the family `h64-attn-transpose/v1` did not exist, so it was
prepared once with the original branch A in a separate process and with a separate budget: 400
updates, 400 passes forward and back, 4 common readings, 3.38 s. Before training the model
was wrong on both pinned rows, after it answers `9-4 =` rightly. The start
is qualified, checked (a typed check of the weight file against the declared topology
of the adapters, a fresh loading into a new model with a comparison of the weights, a reading back of the state
of the optimizer and of the state of the generator) and published.

Every arm in a separate process restored the same weights, the same full optimizer
state (step 400) and the same snapshot of the generator, took 4 readings without training, performed
exactly 4 real training steps and took 4 more readings. The factor is off in both arms at
the first diagnostic point, is turned on directly before the measured training and
is kept until the second point. The metrics of the readings are computed outside the measurement window, over the tensors already
obtained. The result file is opened exclusively before the model is built.

The order of the arms is fixed: A, then B. The four diagnostic points are named as follows:
A0 is the readings of arm A before training, A1 is the same after it; B0 and B1 are the same for arm B.

The logs and the receipts: [execution.json](execution.json), [arm A](A/code-sign.json),
[arm B](B/code-sign.json), [the comparison](comparison.json),
[the build log](build.stdout), [the preparation log](prepare.stdout).

## 3. The named axis: the allocations of memory over four training steps

The table of the cost as assigned by the card.

| What was measured | A TRAIN | B TRAIN | B − A | Success on the metric | Causality |
|---|---:|---:|---:|---|---|
| **Memory allocated, bytes** | 13 640 016 | **12 457 296** | **−1 182 720 (−8.67 %)** | yes | `SUPPORTED_IN_THIS_PAIRED_RUN` |
| Time, ms | 119.39 | 123.65 | +4.26 | no | not claimed |
| Processor time, ms | 93.75 | 125.00 | +31.25 | no | not claimed |
| Garbage collections (young / middle / full) | 2 / 1 / 0 | 2 / 1 / 0 | no difference | — | — |
| The peak of the working set of the process, bytes | 45 289 472 | 45 142 016 | −147 456 | no axis assigned | not claimed |

The full picture, including the diagnostic points:

| Quantity | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| **Allocated over the training, bytes** | 13 640 016 | **12 457 296** | **−1 182 720 (−8.67 %)** |
| The time of training, ms | 119.39 | 123.65 | +4.26 |
| Processor time, ms | 93.75 | 125.00 | +31.25 |
| Garbage collections (young / middle / full) | 2 / 1 / 0 | 2 / 1 / 0 | none |
| The peak of the working set of the process, bytes | 45 289 472 | 45 142 016 | −147 456 |
| Allocated over the readings before training, bytes | 8 203 328 | 8 203 328 | 0 |
| Allocated over the readings after training, bytes | 8 203 240 | 7 558 120 | −645 120 |

## 4. The mechanism agreed with the numbers twice

The counters of reachability matched in both arms: over the training 28 suitable permutations and
29 568 elements, over every diagnostic point 16 permutations and 16 128 elements.

The original path creates an array of four integers for every element: 16 bytes of the header,
8 bytes of the length and 16 bytes of the data, 40 bytes.

- The training: 29 568 × 40 = **1 182 720** bytes, exactly the measured difference.
- The readings after training: 16 128 × 40 = **645 120** bytes, exactly the measured difference.

Two independent matches to a byte. This is not a fitting of numbers: exactly what
the new branch stopped allocating was saved.

The readings before training gave exactly zero difference because the factor is off in both
arms there; this is a control point, and it worked.

## 5. The result of the training matched bitwise

| What was compared | Result |
|---|---|
| Four online losses | equal: 1.1465623 / 1.2090048 / 1.1422932 / 1.2038769 |
| All parameters after training (bits and fingerprints) | equal |
| The optimizer state after training (step 404, both moments) | equal |
| The trainable and the frozen sets | equal |
| The logits of all 8 readings of every arm, 256 numbers each | equal bitwise |

In both arms the trainable state really changed and the frozen one did not:
4 optimizer updates here, 404 in total, 0 calls of external models, 0 steps of preference
training.

## 6. How the model answered

The table of quality by the parts of the set and the metrics as assigned by the card. A0 and B0 are before
the four steps, A1 and B1 after; Δ is the shift inside an arm.

| Part | Metric | A0 | A1 | B0 | B1 | ΔA | ΔB | ΔB − ΔA |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Training | exact of 2 | 1 | 1 | 1 | 1 | 0 | 0 | **0** |
| Training | average loss | 1.887945 | 1.865338 | 1.887945 | 1.865338 | −0.022607 | −0.022607 | **0** |
| Training | average rank of the right answer | 1.5 | 1.5 | 1.5 | 1.5 | 0 | 0 | **0** |
| Check | exact of 2 | 1 | 1 | 1 | 1 | 0 | 0 | **0** |
| Check | average loss | 2.798860 | 2.787996 | 2.798860 | 2.787996 | −0.010863 | −0.010863 | **0** |
| Check | average rank of the right answer | 2.5 | 2.5 | 2.5 | 2.5 | 0 | 0 | **0** |

The zero column ΔB − ΔA is exactly the main conclusion about the training: the factor did not shift the quality
on any of the six measured quantities.

Row by row the answers in arms A and B match bitwise, so there is one table.

| Row | Right answer | Before four steps | After four steps |
|---|---|---|---|
| Training `9-4 =` | `+` | right, the loss 1.347864, rank 1 | right, the loss 1.327626, rank 1 |
| Training `4-9 =` | `-` | wrong (`+`), 2.428025, rank 2 | wrong (`+`), 2.403050, rank 2 |
| Check `8-3 =` | `+` | wrong (`-`), 3.050160, rank 4 | wrong (`-`), 3.049721, rank 4 |
| Check `3-8 =` | `-` | right, 2.547559, rank 1 | right, 2.526272, rank 1 |

One training row of two and one check row of two are right; four steps shifted the losses
by thousandths. This is a memorization of a row and not the rule of the sign. The experiment asked about the price
of training and not about the quality of training.

## 7. Three statuses and two evaluations of the card

**The execution: `COMPLETED`.** One build (the return code 0, 0 warnings), one
preparation of the common start (the return code 0), two arms in a row, each in its own process,
the return codes 0. The whole entry point of the experiment took 20.53 s. There are no repetitions, no time limits expired,
there are no error messages in the logs.

**The validity of the training: `VALID_FOR_NAMED_UNIT`.** This is a continuation of a shown skill:
the row `9-4 =` was right already before the intervention. The four steps really changed
the trainable state, the frozen one did not change. Two real trainings were compared.

**The hypothesis: `SUPPORTED_FOR_NAMED_METRIC`.** The allocations of memory decreased, the state and
all answers matched bitwise.

**The success on the measured metric (`observed_metric_success`): `true`.** The named metric is
the allocations of memory over four real training steps; they went down by 1 182 720 bytes.

**Causality (`causal_attribution`): `SUPPORTED_IN_THIS_PAIRED_RUN`.** The comparison
is valid: exactly the assigned factor differed, the studied case is reachable
(28 calls over the training), the counters of reachability matched. Causality is claimed only for
this paired setup and only for the allocations of memory.

The comparison: [comparison.json](comparison.json).

## 8. The deteriorations named next to it

The time of training is higher by 4.26 ms in arm B, the processor time by 31.25 ms. This is not
an acceleration, and I do not call it a slowdown either: one cold process per arm,
a fixed order A → B, not a single repetition. A plausible explanation is that the same
integer arithmetic is now performed without allocations but also without reusing
the array; a check of this requires a separate experiment with repetitions. Deterministic here is
only the saving of allocations, confirmed by the arithmetic twice.

The peak of the working set of the process is lower by 147 456 bytes in B, a noisy quantity, since it is the largest
value over the life of the process, and it is not a proof.

The garbage collections are equal: 2 / 1 / 0.

## 9. What the experiment did not prove

This is neither a proof of an acceleration nor a proof of a slowdown: the time is measured once
per arm.

This is not a proof of learning arithmetic: the model memorized one row of two.

This is not a proof of a transfer: other sizes of the model, other sequence lengths,
other ranks and pairs of axes, the path of an answer without training and preference training were not
checked.

## 10. An honest reservation about line feeds

Ten files written by the .NET program (both receipts of the arms and eight files of the set
of the family) use the Windows line feed, so `git diff --cached --check` counts
every line of them as a line with a trailing space, 11 490 remarks in total; two more are empty
context lines inside `one-factor.diff`, which is normal for the unified diff format.
These bytes must not be rewritten: their fingerprints are already pinned inside the manifest of the set
(`bundle.json`) and the passport of the copies, and all 39 earlier experiments are recorded the same way. The remark
is recorded as it is; the correction, to write the Unix line feed, is assigned to the next host.

## 11. What is written to the disk

The directory of the result is `experiments-v2/RP01-MICRO/AT01/a001/results`:
the receipt of the execution with the actual counters, the logs of the build and of the preparation, for every arm
the logs and the full receipt (all 8 readings of 256 logits with bit records, bitwise
records of all parameters and of both moments of the optimizer before and after, the price of training), the comparison
of the arms, unchanged copies of the only factor and of the passport of the copies, this report, the human
report and the card of the candidate.

The directory of the experiment is `experiments-v2/RP01-MICRO/AT01/a001`: 36 pinned sources,
the program of the arm and of the producer, the build file, the entry of the experiment, the comparison of the arms, the text of the only
factor, the passport of the copies.

The new set of the family is
`experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1`: the weights, the full
optimizer state, a snapshot of the random number generator, the passport of the preparation with the full
panels before and after, the data, their material, the byte codec, the origin, the passport of the sources
and the manifest of the set. The next cards of this family reuse the start and do not pay for
400 updates a second time.
