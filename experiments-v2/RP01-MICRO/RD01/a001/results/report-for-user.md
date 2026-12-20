# The experiment "the reduction of a row in the normalisation" (the card RMS-ROW-REDUCE-01, number 40) is performed: the training came out the same bit for bit, and it took 4.8 % less memory; only the noisy peak of the memory of the process deteriorated

## What this was

Inside the training of one's own model there is a very frequent small operation, the normalisation of features. It counts an average over a row of numbers. The common code of the summation over an axis is arranged universally: to take the next summand, it each time creates a small array of coordinates anew, "row such-and-such, element such-and-such". But when the summation goes over the last axis, all the elements of the row lie in the memory in succession, and the address can be obtained by a simple multiplication of the number of the row by the width.

- **Arm A, as now:** for each summand a copy of the array of coordinates is created.
- **Arm B, the correction:** with the last axis the row is read in succession, the beginning of the row is the number of the row multiplied by the width. All the other forms go by the former code without changes.

One factor. The order of the addition, the division by the length of the row, the backward pass, the data, the adapters and the optimiser are the same. The switch is off at all the readings and is switched on only before the measured training.

## What was learned on

The student is the project's own Transformer with trained adapters; the subject is the programming language C#, the narrow task is to name the sign of a subtraction by one character.

A common trained start for this family of experiments did not exist yet, therefore I first prepared it myself: 400 training steps by the original branch A on two pinned rows, once and by a separate account. Before them the model erred on both rows, after them it answers rightly to `9-4 =` (`+`). This is a memorisation of one row and not a general rule of the sign: 1 of 2 equals a constant answer. The start is checked (a typed check of the file of the weights, a fresh loading into a new model, a reading back of the optimiser and of the random number generator) and published as a set of the family; now the next cards reuse it, and these 400 steps will not have to be paid for a second time.

Then each arm restored the same weights, the same optimiser (step 400) and the same generator, made 4 real training steps and took 8 readings without a training.

## The main result

| What was compared | Arm A | Arm B |
|---|---:|---:|
| **Memory allocated over the four training steps, bytes** | 13 640 016 | **12 984 816 (−655 200, −4.8 %)** |
| Time of the four steps, ms | 156.5 | 105.9 |
| Processor time, ms | 140.6 | 109.4 |
| Garbage collections (young/middle/full) | 2 / 1 / 0 | 2 / 1 / 0 |
| Peak of the memory of the process, bytes | 41 893 888 | 42 139 648 (+245 760) |
| Four online losses | 1.146562 / 1.209005 / 1.142293 / 1.203877 | **the same to the last bit** |
| The weights after, the optimizer (step 404), the frozen ones | given | **bitwise the same** |
| All 16 readings of 256 logits | given | **bitwise the same** |

The saving agreed with the arithmetic to a byte: there are three normalisations per pass (two in the block and one final one), 21 rows in each, the width of a row is 64, an array of coordinates takes 40 bytes. The original path creates 64 copies plus one array of coordinates per row: 3 × 21 × 65 × 40 = 163 800 bytes per step, exactly 655 200 over four steps. What is saved is exactly what the new branch ceased to allocate: this is not a coincidence of numbers but an explained mechanism.

## How the model answered

The answers are the same in both arms, so there is one table.

| Row | What is right | Before four steps | After four steps |
|---|---|---|---|
| Training `9-4 =` | `+` | right, the loss 1.347864 | right, the loss 1.327626 |
| Training `4-9 =` | `-` | wrong (answered `+`), 2.428025 | wrong (answered `+`), 2.403050 |
| Check `8-3 =` | `+` | wrong (answered `-`), 3.050160 | wrong (answered `-`), 3.049721 |
| Check `3-8 =` | `-` | right, 2.547559 | right, 2.526272 |

The training side is weak, and I do not hide this: one training row of two and one check row of two are right, four steps shifted the losses by thousandths. The model memorised a row and not the rule of the sign. But the experiment asked about something else, about the price of the training.

## The gain and the deteriorations next to it

**The gain.** The training needs 4.8 % less memory with a result of the training that is the same bit for bit. This is exactly what the card was written for.

**The deteriorations.** The peak of the working set of the process in arm B is higher by 245 760 bytes: this is not the held heap but a noisy quantity of the greatest value over the life of the process. The time and the processor time of B are lower (by 50.6 ms and 31.2 ms), but I do not call this a speed-up: one cold process per arm and the fixed order A → B. Only the saving of the allocations is deterministic.

## The three statuses separately

**The execution is performed.** One build (6.0 s), one preparation of the common start (400 updates, 3.5 s) and two processes of the arms in the order A → B. In each arm exactly 4 updates of the optimiser, 4 passes forward and back and 8 readings without a training; in all the consumer has 8 updates, 24 passes forward, 8 back. Accesses to external models 0, steps of a training of preferences 0, repetitions 0, the deadlines did not expire, there are no messages about errors in the journals. The machine label: `COMPLETED`.

**The validity of the training: the measurement is valid.** This is a continuation of a shown skill: before the four steps the model already answered rightly to `9-4 =`, that is, the skill existed before the intervention. The four steps really changed the trainable state (the fingerprints of the weights before and after differ, the losses decreased), the frozen parameters did not change. So two real trainings were compared and not two empty runs. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named axis.** The card supposed that a sequential addressing would decrease the allocations of memory and preserve the mathematics and the state obtained. The allocations decreased by 4.8 %, the state and all the answers matched bit for bit. In time there is a gain in the numbers, but it is not proved as a causal one. The machine label: `SUPPORTED_FOR_NAMED_METRIC`.

## What is written to the disk

The directory of the result: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\RD01\a001\results`. It contains: the technical report, this report, the card of the candidate, the receipt of the execution with the actual counters, the journals of the build, of the preparation and of both arms, the full readings of each arm (all 16 readings of 256 logits each, the fingerprints of the states, the price of the training) and unchanged copies of the only factor and of the passport of the sources.

In the directory of the experiment: 36 pinned sources (for each the hash of the git object is checked against the passport of the card), the program of the arm, the file of the build, the entry of the experiment, the text of the only factor and the passport of the copies.

The new set of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h64-rms-row\v1`: the weights, the full state of the optimiser, the state of the random number generator, the passport of the preparation with the full panels before and after, the data, their material, the codec of bytes, the origin and the passport of the sources.

## What the experiment did not prove

This is not a proof of a speed-up: the time is measured once per arm, the order of the arms is fixed.

This is not a proof of learning arithmetic: the model memorized one row of two.

This is not a proof of a transfer: other sizes of the model, other lengths of the sequence, the path of an answer without a training and a training of preferences were not checked.

## About Git

I commit and push by your instruction: all files are added completely, the commit is named by the number of the experiment, the branch is the former one, `codex/dpo-implementation`. The product code was not changed: both branches are assembled from pinned copies.

I wrote out the candidate: `candidate.md` and one record in the summary list of changes: the measured saving of 4.8 % with a result of the training equal bit for bit deserves this, together with the deterioration of the peak of the memory named next to it.

## What is next

By the route of the card the next experiment is "permutations at a transfer of attention" (number 41 in the index, the card ATTN-TRANSPOSE-STRIDES-01). I will begin it from zero: I will read the agent files and the obligatory skills again, read the card and prepare everything it needs.
