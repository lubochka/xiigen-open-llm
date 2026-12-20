# RMS-ROW-REDUCE-01, a sequential reading of a row in the normalisation: the training came out the same bit for bit, the allocations are 4.8 % smaller

The status: the execution `COMPLETED`; the validity of the training `VALID_FOR_NAMED_UNIT`; the hypothesis `SUPPORTED_FOR_NAMED_METRIC` on the axis of the bytes allocated, on the time it is not proved.

## What was changed

One factor. The normalisation of features calls an average over the last axis, and the common summation over an axis **copies the array of coordinates of the row** anew for each summand. Arm A leaves this as it is. Arm B, only with the last axis, a preserved number of axes and a resulting last dimension of 1, reads the same row in succession: the beginning of the row is counted by a multiplication of the number of the row by the width. The summation remains a scalar one from left to right, the division by the length of the axis, the backward pass, the broadcast multiplication, the constructors of tensors, the adapters, the optimiser, the data and the readings are not touched. The original loop is kept whole and works for all the other forms; the switch is off at all the readings and is switched on only before the measured training. The only difference is [the inserted branch](one-factor.diff) in `TensorOps.SumAlongAxis`.

36 sources are taken from the pinned state `66947785d1318f7cbbc88118f3156cdc75001e16`; the hash of each object is checked against the passport of the card before the copying, the fingerprints of the copies and of the files of the host are compared once more before the build ([the passport of the copies](source-copy-manifest.json)).

## The subject, the task and the student

The subject of the training is the programming language C#; the narrow task is to name the sign of an integer subtraction by one byte. The student is the project's own Transformer (the vocabulary 256, the context 64, the hidden dimension 64, one block, 4 query heads, 2 key-value heads, FFN 176) with trainable adapters of rank 4 on the projections of the query and the value. Logical units and flows do not take part: the native `Trainer.TrainSupervisedNextTokenStep` teaches, the native AdamW updates. External models 0, steps of a training of preferences 0.

The common start of the family is prepared by this same card, by branch A, once and by a separate budget: 400 training steps (200 cycles of two rows) and four common readings. Before them both training rows are predicted wrongly, after them one is right (`9-4 =` → `+`). The losses fell from 6.6209 to 1.1509, the price of the preparation is 3 504 ms and 3 109 ms of processor time. This is an acquisition of one pinned row and not a general law of the sign: 1 of 2 equals a constant answer. The set is checked by a typed check of the artefact, a fresh loading into a new model, a reading back of the optimiser and of the random number generator, and is published by the last file ([the passport of the preparation](../../_shared-learned-starts/h64-rms-row/v1/preparation.json), [the set of the family](../../_shared-learned-starts/h64-rms-row/v1/bundle.json)).

Then each arm restored the same weights, the full state of the optimiser (step 400) and the state of the generator, made 4 real training steps in the order T1, T2, T1, T2 and took 8 readings without a training.

## A0/A1 and B0/B1: the state, the answers and the price of TRAIN

| Indicator | A | B |
|---|---|---|
| Weights of the adapters before the training | the common start is set | **the same bit for bit** |
| Four online losses | 1.146562 / 1.209005 / 1.142293 / 1.203877 | **the same to a bit** |
| The weights after, the optimizer (step 404), the frozen ones | given | **bitwise the same** |
| All 16 readings of 256 logits | given | **bitwise the same** |

| Panel, a reading without a training | Label | Before 4 steps | After 4 steps |
|---|---|---|---|
| The training one `C# result sign: 9-4 =` | `+` | right, the loss 1.347864, rank 1 | right, the loss 1.327626, rank 1 |
| The training one `C# result sign: 4-9 =` | `-` | wrong (the answer `+`), 2.428025, rank 2 | wrong (the answer `+`), 2.403050, rank 2 |
| The check one `C# result sign: 8-3 =` | `+` | wrong (the answer `-`), 3.050160, rank 4 | wrong (the answer `-`), 3.049721, rank 4 |
| The check one `C# result sign: 3-8 =` | `-` | right, 2.547559, rank 1 | right, 2.526272, rank 1 |

| Price of the four training steps | A | B | Difference B−A |
|---|---:|---:|---:|
| **Bytes allocated** | 13 640 016 | **12 984 816** | **−655 200 (−4.804 %)** |
| Time, ms | 156.505 | 105.916 | −50.589 |
| Processor time, ms | 140.6 | 109.4 | −31.2 |
| Garbage collections 0/1/2 | 2 / 1 / 0 | 2 / 1 / 0 | 0 |
| Peak of the memory of the process, bytes | 41 893 888 | 42 139 648 | +245 760 |

The actual expense of the consumer: 4 updates of the optimiser, 4 training passes forward and back and 8 readings per arm; in total 8 updates, 24 passes forward, 8 back. Common updates and additional common readings 0. One build, 6.01 s; there are no repetitions, the deadlines did not expire, the journals of the arms are empty ([the execution](execution.json), [the build](build.stdout) and [its errors](build.stderr), [arm A](A/code-sign.json), [arm B](B/code-sign.json)).

## What improved and what deteriorated

**The improvement.** 655 200 bytes fewer are allocated, this is 4.8 % of the whole memory of the four training steps. The mechanism agrees with the arithmetic: there are three normalisations per pass (two in the block and one final one), 21 rows in each, the width of a row is 64, an array of coordinates of a three-axis tensor takes 40 bytes. The original path creates 64 copies plus one array of coordinates per row: 3 × 21 × 65 × 40 = 163 800 bytes per step, exactly 655 200 over four steps. That is, what is saved is exactly what the branch ceased to allocate.

**The equivalence is strict.** All four losses, the weights before and after, the state of the optimiser, the frozen parameters and all 16 vectors of 256 logits each matched. The factor changed neither the training nor the answers.

**The deteriorations next to it.** The peak of the memory of the process in arm B is higher by 245 760 bytes: this is not the held heap but the greatest value of the working set of the process, and it is a noisy one. The time and the processor time of B are lower (by 50.6 ms and 31.2 ms), but I do not call this a speed-up: one cold process per arm, the fixed order A → B, a warm-up of the environment. Only the saving of the allocations is deterministic.

**The training side is weak, and this is honest.** After 400 common and 4 own steps one training row of two and one check row of two are right; four steps shifted the losses by thousandths. The model memorised one row and not the rule of the sign: to `8-3 =` it answers `-`. The experiment measures the price of the training and not the ability to count the sign.

## The limitations and the candidate

One attempt, one model of this size, two training and two check rows, one subject and one check profile are measured. Not proved are: a transfer to other sizes of the model and lengths of the sequence, an influence on a training of preferences, an influence on an inference without a training (there the normalisation is called by the same path, but this was not measured), the behaviour with a form where the last axis is not reduced to one. The product code was not changed: both branches are assembled from pinned copies, the switch is a tool of the experiment and not a proposed setting.

The candidate is written out: [candidate.md](candidate.md). The decision about a transfer into the product is taken by Luba; there is no automatic transfer.
