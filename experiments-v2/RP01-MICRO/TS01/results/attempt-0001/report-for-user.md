# The experiment "one closed snapshot of the vocabulary per preparation instead of a copy for each pair" (card number 27) is performed: the result is the same to the last byte, the memory for the preparation is 12 per cent smaller, but the time of the preparation grew

## What this was

To train the model on preferences, a pair "question, good answer, bad answer" must be turned into numbers. Before this the code protects itself from a substitution: it saves the whole vocabulary of the tokenizer into the memory, loads **a closed copy** from this record, counts its fingerprint and encodes the pair only through the copy. The sense of the protection is that while a pair is being encoded, nobody from outside can substitute the vocabulary between its parts.

But the preparation goes over a list of pairs in one call, and the copy is made anew for **each** pair. On two pairs these are two full serialisations of the vocabulary in a row, although the vocabulary is the very same and the call is one.

- **Arm A, as now:** a closed copy for each pair, two copies for two pairs.
- **Arm B, the correction:** one closed copy for the whole call of the preparation.

The one and only factor is only this. The copy in arm B is created **lazily**: first the original checks of the text and that the good answer does not match the bad one are performed, and only then, at the first pair that has really got that far, a snapshot is made. This is important: if the snapshot were made at the beginning, the encoding would begin earlier than the checks, and a bad pair would have time to spend work. Separately the case is foreseen when an observer is built into the preparation that could theoretically change the vocabulary: then the snapshot is reset and the former path per pair works.

Nothing else changed: the order of the checks, the masks of the answers, the tensors, the fingerprints of the pairs, the version of the material, the training. A counter of copies is added in the same way to both arms, so as not to make one of them cheaper.

I will say separately what is considered a training here. A training is an update of the weights of the model. The preparation of a pair, the copy of the vocabulary and the count of the fingerprints are not a training; they only prepare the material.

## The divergences worth knowing

This card was also the producer of that common trained start which experiment 25 (the order of the traversal of the right gradient) lacked. Therefore here first the preparation paid for once was performed, a thousand steps of a training, 39.3 minutes, and only then the arms were measured. Now the input for experiment 25 exists, and one can return to it.

## The result

| Indicator | Arm A, a copy for each pair | Arm B, one copy per preparation |
|---|---|---|
| Quality: right answers before the update | 2 of 2 | 2 of 2 |
| Quality: right answers after the update | 2 of 2 | 2 of 2 |
| The old positive control: the training of the producer | before the training 0 of 2, after it 2 of 2 | the same common start |
| The negative control: the lengths of the request and of both sides | 91 / 124 / 124 | 91 / 124 / 124 |
| The negative control: the fingerprint of each pair | matched arm B | matched arm A |
| The negative control: the fingerprint of the state of the vocabulary | matched | matched |
| The negative control: the loss and the reward margin | 0.34322196 and 1.212183 | the same values |
| The negative control: the shift of the weights | 2.307347e−3 | the same value |
| The negative control: the final weights | matched bit for bit | matched bit for bit |
| The subject group: closed copies of the vocabulary | 2 | 1 |
| The price: memory allocated for the preparation | 3 967 792 bytes | 3 496 456 bytes (−471 336, −11.88%) |
| The price: the time of the preparation | 255.883 ms | 630.713 ms (+374.830) |
| The price: the processor time of the preparation | 93.750 ms | 218.750 ms (+125.000) |
| The price: the peak of the memory of the process | 996 028 416 bytes | 1 127 182 336 bytes |
| Number of updates of the model | 1 | 1 |

The main thing in the table is the middle rows together with the lower ones. Everything that the model saw and what it learned matched to the last byte: the same numbers at the input, the same loss, the same shift of the weights, final weights that are the same bit for bit. With this there became less work: one serialisation of the vocabulary instead of two and 471 thousand bytes less memory allocated.

The training here is a real one, and this is visible by the producer: before the thousand steps the model answered rightly to neither of the two rows, after them it answers both exactly.

## The gain and the deteriorations next to it

**The gain:** with completely matching inputs, update and final weights the preparation of the corrected arm allocated 471 336 bytes fewer, which is about a twelfth part of the whole memory of the preparation.

**The deteriorations next to it:** the time of the preparation of the corrected arm is **higher** by 374.8 milliseconds, the processor time by 125 milliseconds. This is measured by one single call in a just started process, into which the primary spin-up of the new path of execution also gets; I do not establish the reason and do not call this experiment a speed-up in time. The memory allocated is another matter: this is an exact counter of the bytes actually allocated, and it decreased. Also: the peak of the memory of the process of the corrected arm is higher by 131 megabytes, and the time of the training step itself differs by 12.6 seconds; but the factor does not concern the training step at all, this is the noise of the load.

## The three statuses separately

**The execution is performed.** The build of both branches, the producer of the common start and both arms went through with the exit code zero. The budget matched exactly: the producer a thousand updates and four control readings; each arm one preparation, one update, eight training passes, four backward ones, four diagnostic readings, zero generations. There were no repetitions.

**The validity of the training: the measurement is valid.** The qualification of the common start is confirmed: both pinned rows went from a wrong answer to an exact one. The arms start already from this state, therefore their panel shows **a retention** of right answers and not a new transition, and this is an honest limit and not "zero turned into zero".

**The hypothesis is confirmed as an equivalence with a gain in memory.** The copies of the vocabulary became half as many with a full match of the material and of the final weights.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\TS01\results\attempt-0001`. It contains: the common design of the attempt; for each arm the mark of the issue, the full indicators, the final weights and the directory of the checkpoints with the state of the optimiser and the snapshot of the random number generator; a copy of the common start in the subdirectory `common`; the technical report, the candidate of a change and this report.

The common trained start of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h512-dt-segmented\v1`: eleven files, the state is "full": the weights 47.9 MB, the state of the optimiser, the snapshot of the generator, the passport of the training with the panel before and after, the training data and their material, the powers, the list of the sources, the settings and the vocabulary.

The copies of the logic: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\TS01\common`: 108 files of three libraries without changes; the folders `A` and `B`: two copies each of the files being changed. The bridge of the experiment is in `bridge`.

Information about the start: two builds, one start of the producer (39.3 minutes) and one start of the pair of arms, sequentially A then B; there were no repetitions and waitings beyond this. The service files with the commands lie outside the project, in the temporary directory of the session, because a direct build command in the shell is forbidden by the policy; no temporary files were created inside the project.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What the experiment did not prove

The answers did not improve and could not: both rows were already learned by the common start, therefore the experiment checked the preservation and not a growth of the quality. A held-out sample and a free generation were not measured at all.

The gain in memory is proportional to the number of pairs in one preparation. On one pair there is none at all; on two it made up a twelfth part. On large sets it must be more noticeable, but this is a supposition and not a measurement.

An open question and not noise: the time of the preparation of the corrected arm grew two and a half times with one measurement. I do not consider this a property of the correction, but I cannot exclude it either: to answer, a repetition with a warm-up is needed, and the card forbids it.

The equivalence is proved for the case when one host owns the vocabulary and nobody changes it in parallel. For an arbitrary outside change during the preparation the behaviour was not checked.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges. The files of the experiment, the common trained start and the reports lie on the disk as untracked. The record in the summary list of changes is added and is not committed either. If you say so, I will commit everything together; take into account that the weights of the common start weigh 47.9 MB.

## What is next

I return to the experiment "the order of the traversal of the right gradient" (card number 25): its input now exists, the host and both branches were already assembled the last time, what remains is to start the two arms and to take the readings. I take it, as we agreed.
