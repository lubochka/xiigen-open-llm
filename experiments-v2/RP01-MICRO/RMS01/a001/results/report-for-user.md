# The experiment "an array of coordinates inside real training steps" (card number 26) is performed: the result of the training matched bit for bit, and there became 9.5% less garbage in the memory

## What this was

Inside the model there is a normalisation: it brings the numbers of a layer to a common scale. To do this, it twice calls an element-by-element multiplication where one factor is "stretched" to the form of the other. And in this multiplication the original code creates for **each separate number** a tiny service array of several coordinates, only to understand which element of the second factor to take. The array is thrown out at once.

There are tens of thousands of numbers in a layer, the normalisation is called several times per pass, and there are many passes over four training steps. A stream of one-time tiny arrays is obtained, which loads the garbage collector and computes nothing of substance: this is address arithmetic and not the weights and not the knowledge of the model.

- **Arm A, as it is now:** an array of coordinates is created for every element.
- **Arm B, the correction:** the very same index is counted by an integer division with a remainder, from right to left, without any array.

The one and only factor is only this. The data, the order of the operations with the numbers, the graph of computations, the backward pass, the optimiser and the set of trainable weights did not change. The branch is chosen once per call of the method and not inside the loop, so that the choice itself does not make either arm more expensive.

A real small model learns: one block, a vocabulary of 256 bytes, a hidden size of 64, trainable attachments on two projections. The task is the sign of an integer subtraction: to "9-4" the answer "plus", to "4-9" the answer "minus".

## The divergences worth knowing

The first start fell at the build: there were two compilation errors in my host. It did not come to the model: not a single training step was performed. I saved the journals of that failed build in the root of the attempt (`build-attempt-001.stdout` and `build-attempt-001.stderr`), corrected the errors and started the only assigned run anew.

The second thing is more important and concerns the quality of the training. The common trained start of this card acquired in 400 steps **only one row of two**: it answers "plus" both to "9-4" and to "4-9". One right of two is exactly as many as a constant answer with one sign would give. The card directly foresaw such an outcome and permits a narrow conclusion on the acquired row, but the general rule of the sign remains not acquired, and I do not call this a success.

## The result

| Indicator | Arm A, an array of coordinates | Arm B, arithmetic without an array |
|---|---|---|
| Quality: "9-4" before and after the four steps | right → right | right → right |
| Quality: "4-9" before and after | wrong → wrong | wrong → wrong |
| Quality: the examination "8-3" and "3-8" | 1 of 2 → 1 of 2 | 1 of 2 → 1 of 2 |
| The old positive control: a constant answer with one sign | would give 1 of 2 | would give 1 of 2 |
| The negative control: the error on "9-4" | 1.3479 → 1.3276 | the same values |
| The negative control: the losses of the four steps | 1.146562; 1.209005; 1.142293; 1.203877 | the same values |
| The negative control: the trainable weights after | — | **matched arm A bit for bit** |
| The negative control: the frozen weights | did not change | did not change |
| **The price: memory allocated over the four steps** | 13 642 856 bytes | **12 352 616 bytes (−1 290 240, −9.46%)** |
| The price: the time of the four steps | 78.6 ms | 91.5 ms (+12.9) |
| The price: the processor time | 78.1 ms | 93.8 ms (+15.7) |
| The price: garbage collections (the younger/the middle/the older) | 2 / 1 / 0 | 2 / 1 / 0 |
| The price: the peak of the memory of the process | 42 233 856 bytes | 42 409 984 bytes |
| Number of updates of the model | 4 | 4 |

The main thing is the combination of the middle and of the bottom of the table. Everything that the model learned matched to the last bit: the same losses at each of the four steps, the same answers, the same final trainable weights. With this the corrected arm threw 1.29 megabytes less into the garbage.

The training here is a real one: the step of the optimiser reached 404 from 400 in both arms, the writing of the parameters is confirmed by the change of the fingerprint of the trainable weights, the frozen part is not touched.

## The gain and the deteriorations next to it

**The gain:** with a completely matching result of the training 1 290 240 bytes of allocations are removed, 9.46% of all the memory that the four steps allocate.

**The deteriorations next to it:** the time of the four steps of the corrected arm is **greater** by 12.9 milliseconds, the processor time by 15.7. The whole measurement lasts about 80 milliseconds, this is one start per arm, and I do not establish the reason; I do not call the experiment a speed-up in time. The bytes allocated are another matter: this is an exact counter, it decreased. The peak of the memory of the process of the corrected arm is higher by 176 kilobytes. The quality did not improve in either arm: "4-9" was wrong and remained so.

## The three statuses separately

**The execution is performed.** The build, the preparation paid for once and both arms went through with the exit code zero; the whole run took 10 seconds. The budget is the assigned one: 400 preparatory updates and 4 control readings for the producer; each arm has 4 updates and 8 diagnostic readings, generations and steps of a training of preferences zero.

**The validity of the training: for a comparison of the price it is valid, the training goal remains open.** The inputs, the initial state and all four steps are the same, the weights are written, the frozen ones did not change, so the price may be compared honestly. But one row of two is acquired, which equals a constant answer, therefore the general rule of the sign is not proved, and the examination did not shift.

**The hypothesis is confirmed on the main axis.** Fewer allocations with a result that is the same bit for bit; in time a deterioration.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\RMS01\a001\results`. It contains: for each arm a full receipt with 256 logits for each question, the answers, the errors, the ranks, the losses, the fingerprints of the weights and the price; the journals of the build and of both arms; the course of the start; the only factor as a separate file of differences; the composition of the sources.

The common trained start of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h64-rms-coordinate\v1`: eleven files, the state is "full": the weights, the state of the optimiser, the snapshot of the random number generator, the passport of the training with the panel before and after, the data and their material, the powers, the list of the sources, the settings and the description of the encoding.

The copies of the logic: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\RMS01\a001\src`: exactly 36 files from the pinned state of the code, copied without changes except the only file with the factor.

Information about the start: one build, one preparation and two arms, sequentially A then B, one process per arm; there were no repetitions, not counting the first failed build, whose journals are saved. No temporary files were created inside the project.

I did not touch the card, other experiments and the product code. I did not count checksums by hand: the host itself counted them by its contract; I did not start tests, by your rule they are not needed for these experiments.

## What the experiment did not prove

The main thing: the model did not learn the rule of the sign. It memorised one row, and to the second it answers wrongly as before; on the examination of two tasks one is right both before and after. Any assertion about "it learned to count the sign" would be untrue.

The gain in memory is proved for four steps on this small model. On a large model the share may be both greater and smaller: this was not measured.

The time is measured by one start 80 milliseconds long and turned out worse for the corrected arm. This is an open question and not noise: to answer it, a repetition with a warm-up is needed, and the card does not foresee it.

The bytes allocated are not the memory occupied, and the peak of the process is not the heap of the training itself.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges. The host of the experiment, the common trained start and the reports lie on the disk as untracked. The record in the summary list of changes is added and is not committed either. If you say so, I will commit.

## What is next

By the index this card was followed by the one that we already took ahead (one snapshot of the vocabulary per preparation). So the next one not performed is number 28: "weighted pieces at the training of a vocabulary". It waits for your word: if you say "go on", I will take it.
