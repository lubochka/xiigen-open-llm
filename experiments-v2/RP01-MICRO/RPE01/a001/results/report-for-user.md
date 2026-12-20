# The experiment "a table of rotation coefficients at a training" (the card ROPE-TRAIN-TABLE-01, number 33) is performed: the training came out the same bit for bit, the mechanism worked, a saving of 0.12%

## What this was

The model must understand at which place in a row each token stands. For this a pair of tables is built for each pass, the cosines and the sines for all the positions. These tables **depend only on the length of the row** and not on the weights of the model. But in the code they are recomputed anew at **each** training pass, although inside one lesson the length does not change.

- **Arm A, as now:** the tables are built anew at each training pass.
- **Arm B, the correction:** the layer keeps one pair of tables for the last length (not greater than 64) and reuses it while the length is the same; at another length it builds a new one. It does not write over the old pair, therefore the backward pass quietly finishes reading the tables that it has already captured.

The one and only factor, and only in the training. The formulas, the data of the tables, the open path of obtaining the frequencies, the path of an answer without a training and the path with a cache of keys are not touched. The switch is off at all the readings, so that arm B does not get a ready cache for free, and is switched on right before the four measured steps.

## The divergences worth knowing

1. **My error at the beginning of the experiment, and you were right.** At first I refused to prepare the common trained start of the family, referring to the contract: "an assignment to a consumer does not include a preparation". This item is written for the case when the producer is **somebody else's card** (so it was in experiment 25, where card 27 prepared the start). Here the producer is **this same host and branch A of this same card**, and the recipe of the preparation is written inside card 33. I got a dead end that nobody would have unblocked. The first receipt of the refusal is saved in the directory of the results as a historical one; the present verdict replaces it.
2. **The build fell at the first attempt, and this worked normally.** Having added a mode of the preparation, I did not notice that this program lacks two auxiliary functions of writing. The build fell, the training did not begin, I added the functions and built anew. A separate "insurance" build, which I needlessly added in past experiments, was not needed here: a fall of the build is an honest "the preparation failed" and not a burned attempt of a training.

## The result

First the preparation of the common start (branch A, once):

| Preparation | Value |
|---|---|
| Training steps | 400 (200 cycles of two rows) |
| "9-4 =" before the training → after | **wrong → right** |
| "4-9 =" before the training → after | wrong → **wrong** |
| Qualification | passed: one row of two is acquired |
| Losses | 6.62 → 1.15 |
| Price | 3 672 ms, the processor 3 219 ms |

Then two arms of 4 real training steps each, on the restored start:

| Reading | Arm A | Arm B |
|---|---|---|
| **Losses of the four steps** | 1.146562 / 1.209005 / 1.142293 / 1.203877 | **the same to the last digit** |
| Final weights, optimiser, frozen ones | set | **matched bit for bit** |
| All eight readings before and after | set | **matched** |
| **Mechanism: buildings of the tables / reuses** | 4 / 0 | **1 / 3** |
| Tables held | 0 bytes | 1 344 bytes |
| **The price: memory allocated** | 13 640 016 bytes | **13 623 456 (−16 560, −0.12%)** |
| The price: the time of the four steps | 93.6 ms | 110.8 ms |
| The price: the processor time | 78.1 ms | 109.4 ms |
| The price: garbage collections | 2 / 1 / 0 | 2 / 1 / 0 |
| Price: peak memory of the process | 41 885 696 bytes | 41 832 448 bytes |

The mechanism is visible directly in the counters: where the original arm built the tables four times, the corrected one built them once and reused them three times, and with this the result of the training matched bit for bit. This is exactly the proof that the cache neither replaced the data nor cut off the backward pass.

**About the time, honestly.** The corrected arm showed more time and processor. I do not call this a slowdown: each arm is one process about 100 milliseconds long with a warm-up of the environment, and the difference in the processor equals two steps of the system counter. Only the saving of the allocations is trustworthy: it is deterministic and equals 0.12%.

## The gain and the deteriorations next to it

**The gain:** with a result of the training that is the same bit for bit 16 560 bytes fewer are allocated (−0.12%), and the mechanism is confirmed by the counters (four buildings against one).

**The deteriorations next to it:** the corrected arm holds 1 344 bytes of live tables; the time is greater by 17.3 ms, the processor time by 31.2 ms (both numbers are within the spread of one short start).

## The three statuses separately

**The execution is performed.** One build (after one honest failed one), one preparation of the common start, two arms once each. The budget matched the set one: the preparation 400 updates and 4 common readings; each arm 4 updates, 8 training passes and 8 readings; generations and accesses to external models zero.

**The validity of the training: the measurement is valid, but the training side is weak.** The weights really changed both in the preparation and in the arms: the optimiser reached step 404, the fingerprints of the weights before and after are different, the frozen parameters are not touched. But the model learned a little: one of two training rows is right, one of two check rows, and the four steps of an arm shifted the loss by thousandths. This experiment is about **the price** of the training and not about the ability to count the sign.

**The hypothesis is confirmed as an equivalence with a negligible saving.** The reuse of the tables does not change the result of the training at all and saves 0.12% of the allocations.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\RPE01\a001\results`. It contains: the full receipts of both arms (all 256 numbers of the last distribution for each reading, the losses, the ranks, the fingerprints of the states, the price), the journal of the build, the historical receipt of my first erroneous refusal and both reports.

The common trained start of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h64-rope-table\v1`: the weights, the state of the optimiser, the state of the random number generator, the passport of the preparation with both panels before and after, the data and their material, the numerical configuration, the description of the byte codec, the origin and a set with the fingerprints of all ten files. It is published last and only after the checks: a typed check of the artefact, a fresh loading with a byte-by-byte comparison of the weights, a reading back of the state of the optimiser and of the generator.

The host: 36 pinned sources, the file of differences with the only factor, the passport of the sources, the program and the entry of the start.

I did not touch the card, other experiments and the product code. I did not start tests and checksums: by your rule they are not needed for these experiments.

## What the experiment did not prove

It did not prove that the reuse of the tables gives a noticeable saving: on this model (the vocabulary 256, the hidden size 64, one layer, a row of 24 bytes) the tables are tiny, and 0.12% is the limit. On long sequences and large models the tables are much larger, and there the effect may be different; but this was not checked here.

It proved nothing about the quality of the model: for the most part it does not guess the sign of the subtraction, and this is expected for such a tiny model and 404 steps.

The time and the processor time by one start per arm are not trustworthy; I show them as an observation and not as a conclusion.

## About Git

I did not commit and did not merge. The branch is `codex/dpo-implementation`, the former one. The host, the results and the common trained start of the family lie on the disk as untracked. I did not write out a candidate into the summary list of changes: a saving of 0.12% with an uninterpretable time is too little for this.

## What is next

By the route of the card the next experiment is "a cache of neighbouring parse nodes" (number 34 in the index). If you say "go on", I will take it.
