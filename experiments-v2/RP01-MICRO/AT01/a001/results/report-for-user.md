# The experiment "permutations at the move of attention" (card ATTN-TRANSPOSE-STRIDES-01, number 41) is performed: the training came out bitwise the same, and 8.67 % less memory was spent on it; the time and the processor time became worse

## What this was

In the attention layer a model constantly "lays out" numbers across the attention heads and then
gathers them back. Technically this is a permutation of two axes of a four-axis set of numbers:
it was "position × head", it became "head × position". The common code of the permutation is universal:
to move one single element it creates every time a small array of
four coordinates, swaps two positions in it and from this computes the new address.

- **Arm A, as it is now:** an array of coordinates is created for every element.
- **Arm B, the correction:** the address is computed directly by division and remainder, without an array.
  All other shapes and pairs of axes go by the former code without changes.

One factor. The order of moving the elements, the values themselves, the data, the adapters, the optimizer and
the random number generator are the same. The switch is off on the readings before training,
is turned on before the measured training and is kept until the readings after it.

## What was learned on

The student is the project's own Transformer with trainable adapters; the topic is the programming
language C#, a narrow task: to name the sign of a subtraction with one character.

A common trained start for this family of experiments did not exist, so I first
prepared it myself: 400 training steps with the original branch A on two pinned rows,
once and as a separate expense (3.4 seconds). Before them the model was wrong on both rows,
after them it answers `9-4 =` rightly (`+`). This is a memorization of one row and not a general rule
of the sign. The start is checked (a typed check of the weight file, a fresh loading into a new
model, a reading back of the optimizer and of the random number generator) and published as
the set of the family: the next cards will reuse it and will not have to pay for these 400 steps
a second time.

Then every arm restored the same weights, the same optimizer (step 400) and the same
generator, made 4 real training steps and took 8 readings without training.

## The main result

| What was compared | Arm A | Arm B |
|---|---:|---:|
| **Memory allocated over four training steps, bytes** | 13 640 016 | **12 457 296 (−1 182 720, −8.67 %)** |
| Allocated on the readings after training, bytes | 8 203 240 | **7 558 120 (−645 120)** |
| Allocated on the readings before training (the factor is off in both), bytes | 8 203 328 | 8 203 328 (exactly as much) |
| The time of four steps, ms | 119.39 | 123.65 (+4.26) |
| The processor time, ms | 93.75 | 125.00 (+31.25) |
| Garbage collections (young / middle / full) | 2 / 1 / 0 | 2 / 1 / 0 |
| The peak memory of the process, bytes | 45 289 472 | 45 142 016 (−147 456) |
| Four online losses | 1.146562 / 1.209005 / 1.142293 / 1.203877 | **the same to the last bit** |
| The weights after, the optimizer (step 404), the frozen ones | given | **bitwise the same** |
| All 16 readings of 256 logits | given | **bitwise the same** |

**The saving agreed with the arithmetic to a byte, and twice.** The counters standing in the common
code of both arms showed the same: over the training 28 suitable permutations and 29 568
moved elements, over every reading 16 permutations and 16 128 elements. An array of
four integers takes 40 bytes. 29 568 × 40 = 1 182 720, exactly the measured difference on
the training. 16 128 × 40 = 645 120, exactly the measured difference on the readings after training.
Exactly what the new branch stopped allocating was saved.

And on the readings **before** training the difference is exactly zero: the factor is off in both arms there. This is
a control point, and it worked as it should.

## How the model answered

The answers are the same in both arms, so there is one table.

| Row | What is right | Before four steps | After four steps |
|---|---|---|---|
| Training `9-4 =` | `+` | right, the loss 1.347864 | right, the loss 1.327626 |
| Training `4-9 =` | `-` | wrong (answered `+`), 2.428025 | wrong (answered `+`), 2.403050 |
| Check `8-3 =` | `+` | wrong (answered `-`), 3.050160 | wrong (answered `-`), 3.049721 |
| Check `3-8 =` | `-` | right, 2.547559 | right, 2.526272 |

The training side is weak, and I do not hide it: one training row of two and one
check row of two are right, four steps shifted the losses by thousandths. The model memorized a row and
not the rule of the sign. But the experiment asked about something else, about the price of training.

## The gain and the deteriorations next to it

**The gain.** The training needs 8.67 % less memory with bitwise the same result
of the training, and the same was repeated on the readings. This is exactly what the card was written for.

**The deteriorations, and they are real here.** The time of four steps is higher by 4.26 ms in arm B, and
the processor time by 31.25 ms. I do not call this a slowdown (one cold process per
arm, a fixed order A → B, no repetitions), but there is nothing to call an acceleration either:
the numbers move in the worse direction. It looks like the same arithmetic is now computed without allocations but
also without reusing an array that already exists; to check this a separate experiment with
repetitions is needed. Only the saving of memory is firmly proven: it is confirmed by the arithmetic twice.

The peak memory of the process is lower by 147 456 bytes in B, but this is a noisy quantity (the largest value
over the life of the process), and it is not a proof.

## Three statuses separately and two evaluations of the card

**The execution is done.** One build (0 errors, 0 warnings), one preparation
of the common start (400 updates) and two processes of the arms in the order A → B. In every arm exactly
4 optimizer updates, 4 passes forward and back and 8 readings without training. Calls of
external models: 0, preference training steps: 0, repetitions: 0, no time limits expired,
there are no error messages in the logs. The whole run took 20.5 seconds. The machine label:
`COMPLETED`.

**The validity of the training: the measurement is valid.** This is a continuation of a shown skill: before
the four steps the model already answered `9-4 =` rightly. The four steps really changed
the trainable state (the fingerprints of the weights before and after differ, the losses went down),
the frozen parameters did not change. This means that two real trainings were compared and not
two empty runs. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named axis.** The card supposed that the direct computation
of the address would remove the allocations and keep the mathematics and the resulting state. The allocations
decreased, the state and all answers matched bitwise. The machine label:
`SUPPORTED_FOR_NAMED_METRIC`.

**A success on the measured metric: yes.** The named metric is the allocations of memory over four
real training steps; they went down by 1 182 720 bytes.

**Causality is confirmed for this paired setup.** Exactly the assigned
factor differed, the studied case is reachable (28 calls over the training), the counters of reachability matched
in A and B. The machine label: `SUPPORTED_IN_THIS_PAIRED_RUN`. This does not extend
to time.

## What is written to the disk

The directory of the result:
`C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\AT01\a001\results`. In it: the technical
report, this report, the card of the candidate, the comparison of the arms, the receipt of the execution with the actual
counters, the logs of the build, of the preparation and of both arms, the full readings of every arm (all
8 readings of 256 logits with bit records, bitwise records of all parameters and of both
moments of the optimizer before and after, the price of training) and unchanged copies of the only factor
and of the passport of the sources.

In the directory of the experiment: 36 pinned sources (for each the git object hash is checked against
the passport of the card), the program of the arm, the build file, the entry of the experiment, the comparison of the arms, the text
of the only factor and the passport of the copies.

The new set of the family:
`C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h64-attn-transpose\v1`
— the weights, the full optimizer state, the state of the random number generator, the passport
of the preparation with the full panels before and after, the data, their material, the byte codec, the origin
and the passport of the sources.

## What the experiment did not prove

This is neither a proof of an acceleration nor a proof of a slowdown: the time is measured once
per arm, the order of the arms is fixed.

This is not a proof of learning arithmetic: the model memorized one row of two.

This is not a proof of a transfer: other sizes of the model, other sequence lengths,
other shapes and pairs of axes, the path of an answer without training and preference training were not
checked.

## An honest reservation

Ten files that the .NET program writes (the receipts of both arms and eight files
of the set of the family) use the Windows line feed. Because of this the check before the commit
counted a trailing space on every line of them: 11 490 remarks, plus two on empty
lines inside the file with the text of the edit, which is normal for the diff format. These bytes
must not be rewritten: their fingerprints are already pinned inside the manifest of the set and the passport of the copies, and all 39
earlier experiments are recorded the same way. I record it as it is and assign the correction to the next
host: to write the Unix line feed.

## About Git

I commit and push at your instruction: all files are added completely, the commit is named after the number
of the experiment, the branch stays the same as before, `codex/dpo-implementation`. The product code was not changed: both branches
are built from pinned copies.

I wrote out a candidate: `fix-candidate.md` and one record in the summary list of changes;
a measured saving of 8.67 % with a bitwise equal result of the training deserves this,
together with the deterioration in time and processor time named next to it.

## What is next

According to the card's route, the next experiment is "a reuse of the JSON parsing settings"
(number 42 in the index, card JSON-OPTIONS-REUSE-01). I will begin it from scratch: I will read
the agent files and the obligatory skills again, read the card and prepare everything it needs.
