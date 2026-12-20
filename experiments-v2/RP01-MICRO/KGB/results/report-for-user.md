# The experiment "the order of going round the right gradient" (card number 25) is performed: the same result to the last byte, and the changed stretch itself became 2.6 times faster

## What this was

When a model learns, after the forward pass a correction to the weights is computed, the gradient. For the right matrix of a matrix multiplication it is computed by a triple nested loop: over the batch, over the inner index, over the column and over the row. The order of these loops **does not change the result**: exactly the same numbers are added up. But it changes how well the processor reads the memory in sequence: with a bad order each next number lies far from the previous one, and the processor waits.

- **Arm A, as it is now:** the order batch → inner index → column → row.
- **Arm B, the correction:** the order batch → row → inner index; the left number is taken once and reused, and the inner loop goes over the column, that is, over neighbouring cells of the memory.

The one and only factor is this alone. The offsets, the division by batches, the array of the result and the accumulation of the gradient did not change; neither vector instructions, nor threads, nor another way of summation was added. The meter of the stretch, how many times it was called, how long it took and how many multiplications with addition it made, is identical in both arms, therefore it is not a second factor.

What learns is a real model: four blocks, sixteen trainable tensors of the adapters, the other thirty nine weights are frozen. The lessons are two pinned pairs about the direction of a subtraction.

## The divergences worth knowing

This is the second attempt of this experiment. The first one, last time, honestly refused to work before a single access to the model: there was no common trained start, which the host of another card makes. Now there is a start: it was produced by experiment 27, which we took forward out of the queue.

I did not delete the files of the first attempt and did not change the number of the run: the host read the old mark and the receipt of the refusal, made sure by them that at that time there was not one training call, not one pass of the model and not one update, recorded this as a permitted previous attempt in the current issue and went on.

## The result

| Indicator | Arm A, the original order | Arm B, going round by the row |
|---|---|---|
| Quality: right answers before the updates | 2 of 2 | 2 of 2 |
| Quality: right answers after the updates | 2 of 2 | 2 of 2 |
| Negative control: calls of the stretch per step | 46 | 46 |
| Negative control: multiplications with addition per step | 123 420 672 | 123 420 672: matched |
| Negative control: loss of the lesson | 0.3575644 and 0.3298104 | the same values |
| Negative control: reward margin | 1.1646881 and 1.2564831 | the same values |
| Negative control: shift of the weights | 2.307378e−3 and 1.603898e−3 | the same values |
| Negative control: final weights | — | **matched arm A bit for bit** |
| **Subject group: the time of the stretch itself** | 558.9 and 570.5 ms | **209.1 and 224.4 ms (−62.6% and −60.7%)** |
| Price: the time of a training step | 14 739.9 and 11 664.7 ms | 9 197.3 and 8 835.6 ms |
| Price: the processor time of the training | 23 796.9 ms | 17 750.0 ms |
| Price: memory allocated over the whole training | 3 765 261 568 bytes | 3 765 294 024 bytes (+32 456) |
| Price: the peak memory of the process | 1 552 293 888 bytes | 965 988 352 bytes |
| Number of updates of the model | 2 | 2 |

The main thing here is the combination of two groups of rows. Everything that was counted matched: an identical number of operations, identical losses, an identical shift of the weights and final weights identical bit for bit. That is, the rearrangement of the loops broke nothing and changed nothing in the training. And the stretch itself became two and a half times faster at that, and this was repeated on both lessons and not once by accident.

## The gain and the deteriorations next to it

**The gain:** the time of the stretch of the right gradient fell by 349.8 and 346.1 milliseconds, by 62.6% and 60.7%, with a completely matching work and final weights identical bit for bit.

**The deteriorations and honest reservations next to it:** 32 456 bytes more memory are allocated: a vanishing share of 3.7 gigabytes, but it is there. And a much more important reservation in the other direction, not in my favour: the whole training step became shorter by 5 542 and 2 829 milliseconds, and the stretch itself explains only about 350 of this. The stretch takes 3.8–4.9% of the step, therefore I **do not attribute** the remaining difference to the factor: this is one start per arm, and the load of the machine, the garbage collection and the initial warming up of the code could have played a part there. The peak memory of the process of the corrected arm is 586 megabytes lower; I do not establish the cause either.

## The three statuses separately

**The execution is performed.** Both arms went through with the exit code zero, two real updates each, the step of the optimizer from zero to two. The budget is the assigned one: two lessons, one update per lesson, four diagnostic readings per arm, zero generations. There were no repeated starts.

**The validity of the training: the measurement is valid.** The common start is qualified by the producer: before a thousand steps both rows are answered wrong, after them exactly. The arms start already trained on these rows, therefore their panel shows **the retention** of right answers and not a new transition: this is an honest boundary and not "zero turned into zero".

**The hypothesis is confirmed as an equivalence with a gain in the time of the stretch.** The work matched to the operation, the result matched bit for bit, the time of the stretch fell more than twice.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KGB\results`. In it: the marks and the receipts of the refusal of the first attempt, preserved untouched; for each arm the mark of the issue with a reference to the previous attempt, the full indicators, the final weights and the directory of the checkpoints with the state of the optimizer and a snapshot of the generator of random numbers; the technical report, the candidate of the change and this report.

The copies of the logic: `C:\Projects\llm_mvp_core\35.ExperimentsV2\Experiments\Rp01Micro\KGB`, 114 files of four libraries without changes, the meter of the stretch, the bridge of the experiment and two copies of the file being changed that differ by exactly seven lines. The host of the experiment: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KGB`.

Information about the run: two builds after the edit of the host and one start of the pair of arms, sequentially A and then B; there was no waiting and no repetitions. The service files with the commands lie outside the project, in the temporary directory of the session, because a direct build command in the shell is forbidden by the policy; no temporary files were created inside the project.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What the experiment did not prove

The answers did not improve and could not have improved: both rows were already learned by the common start, therefore what was checked is the preservation and not a growth of the quality. A held-out sample and free generation were not measured.

The gain is proved for this stretch, this topology and these sizes of the matrices. On other shapes, another ratio of rows and columns, another size of the batch, the gain may be different; this was not checked.

An open question and not noise: the difference in the time of the whole step is several times larger than the one the stretch explains. So far this only says that a single measurement of the step is noisy, and that one has to trust the nested measurement of the stretch and not the difference over the step.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges. The files of the experiment, the build outputs and the reports lie on the disk untracked. The record in the summary list of changes is added and is not committed either. If you say so, I will commit.

## What is next

By the index the next card is number 26: "an array of coordinates inside real steps of training with a teacher", one factor, on a smaller model. It waits for your word: say "go on" and I will take it.
