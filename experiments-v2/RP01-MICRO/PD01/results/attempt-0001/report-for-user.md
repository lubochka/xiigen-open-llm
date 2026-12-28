# The experiment "the price of an empty tail in a training on preference pairs" (card number 21) is performed: the tail need not be computed: the training is the same, there is less work

## What this was

The model is trained on pairs: to one and the same question a good answer and a bad one are given, and the model is shifted towards the good one.

The two sides of a pair are almost never equal in length. The code brings them to a common length: it fills up the short one with an empty tail so that both sides become equal in length. The reason at the level of the code is simple: the carrier of a pair keeps both sides in tensors of one width equal to the length of the longer side.

This tail does not take part in the training: it is closed by a mask, and not one of its positions contributes to the error. But the model still runs it through the forward and backward passes, spending time and memory on this.

Exactly one thing was checked: whether this tail can be left unexecuted and whether the result of the training would then change.

- **Arm A, as now:** both sides are executed at the common aligned length.
- **Arm B, the correction:** each side is executed at exactly its own length.

The one and only factor is only this. Both sides of the comparison get one and the same trained start, the same two pairs, the same reference, the same fresh optimiser of preferences, the same checks of the admission. The observer that takes the intermediate numbers is the same in both arms.

I will say separately what was training here. First a one-time preparation: 1000 real supervised lessons, which taught the model two pinned rows. Then two real updates of preferences in each arm. The saving of the weights, the check of the file and the snapshot of the random number generator are not a training: they prove only the preservation of the state.

## The divergences worth knowing

There was no common trained start for this card on the disk: its family was listed as "not materialised yet", and its only producer is this card itself. Therefore the experiment included a one-time paid preparation: 40 minutes, 1000 lessons. For the next cards this start is already ready and will not be paid for again.

The second of the two inputs of the family described by the contract, an export of an already existing state, was not created: it is needed only when the state is taken from somebody else's ready directory, and here the preparation was performed anew.

## The result

| Indicator | Arm A, the aligned length | Arm B, its own length |
|---|---|---|
| Quality: the signal of the training at step 1 (the error) | 5.8157034 | 5.8157063: matched within the set boundary |
| Quality: the signal of the training at step 2 (the error) | 5.563154e−13 | 5.563154e−13: matched |
| Quality: the gap between the good and the bad answer, step 1 | −4.404846 | −4.404848: matched |
| Quality: the gap between the good and the bad answer, step 2 | 28.492544 | 28.492544: matched |
| Quality: the norms of the gradients over the 16 trainable tensors | — | the divergence is not greater than one two-billionth at step 1 and five ten-millionths at step 2 |
| Quality: the final change of the weights from the start | 0.0038733904916 | 0.0038733904915: matched to the tenth digit |
| The old positive control: the retention of the first learned row | 33 of 33 right, the error 0.000185 | the same |
| The old positive control: the retention of the second learned row | 69 of 69 right, the error 0.000277 | the same |
| Negative control: starting weights of the arms | matched bit for bit | matched bit for bit |
| The negative control: the active target positions | the same ones | the same ones |
| Subject group 1 (the pair PAD1): positions executed | 148 + 148 | **124** + 148: 24 empty ones taken off |
| Subject group 2 (the pair PAD2): positions executed | 160 + 160 | 160 + **124**: 36 empty ones taken off |
| Positions executed in all | 616 | 556 (**−9.7%**) |
| Memory allocated at the training | 4 455 460 456 bytes | 4 110 381 856 bytes (**−7.75%**) |
| Time of the training | 36 605 ms | 17 934 ms |
| Peak of the memory of the process | 1 348 935 680 bytes | 1 714 892 800 bytes |
| Number of updates of the model | 2 of its own, 0 common | 2 of its own, 0 common |

Why it came out so. The tail of the filler is closed by a mask, therefore it is part of the sum of the error in neither arm, and the result of the training must match. This was confirmed: four independent quantities (the error, the gap, the gradients, the change of the weights) matched within the boundary set before the experiment. But arm A performed the work over this tail all the same: 60 superfluous positions of 616.

## The gain and the deteriorations next to it

**The gain:** removing the empty tail eliminates 9.7% of the positions executed and 7.75% of the memory allocated without changing the result of the training: both learned rows remained entirely right, all the quantities compared matched.

**The deteriorations alongside:** the final weights did not match bit for bit: the remaining divergence is visible in the tenth digit of the norm of the change, that is, within the ordinary error of adding floating-point numbers, but an equality of bits must not be declared; the peak of the memory of the process of arm B turned out 27% higher: this is one launch, I do not declare it a stable number; the time of the training of B is half as long (36.6 against 17.9 seconds), but only 9.7% of the positions are taken off, therefore I do not call the twofold difference caused by the factor: this is an observation, the probable reason is in the behaviour of the garbage collector at four gigabytes of allocations, and it was not checked here.

## The three statuses separately

**The execution is done.** The producer and the consumer finished with exit code zero. The budget matched exactly: 1000 lessons of the preparation and 4 common readings for the producer; each arm has 2 updates, 8 training passes, 4 backward passes, 4 diagnostic readings, free generations zero.

**The validity of the training: the measurement is valid for the named unit.** The common start is qualified: both pinned rows went from a completely wrong answer to a completely right one (it was 0 of 33 and 0 of 69, it became 33 of 33 and 69 of 69). The arms started from weights that are the same bit for bit, both updates went through the real native chain of preferences with an admission, a lease and a publication.

**The hypothesis is confirmed in a valid comparison.**

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\PD01\results\attempt-0001`. It contains: the technical report, the candidate of a change, this report, the passport of the research, the frozen inputs with the lengths of the sides, the summary of the pair with the negative control, the salt of the lawful check and an unchanged input copy of the common start in the subfolder `common`. For each arm: the receipt of the output, the metrics with all the intermediate numbers, the checkpoints of the updates and the final weights.

The common trained start of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h512-pad-segmented\v1`, eleven obligatory files, the manifest is published last, after all the checks.

The host of the experiment itself: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\PD01`: 100 common copies of the source code and two variant copies of the trainer. All 101 files are checked against the pinned slice by content identifier, divergences zero.

Information about the start: the entry of the producer is issued once at 19:34:46, it ended at 20:16:07 with the code 0. The entry of the consumer is issued once, it ended at 20:18:51 with the code 0. There were no repeated issues. There were three waits, all of them regular: the mark of the build, the completion of the producer, the completion of the consumer. The experiment created no temporary files, there is nothing to delete.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What this experiment did not prove

The twofold gain in time is not explained causally. 9.7% of the positions are taken off, and the time fell by half: such a disproportion means that a part of the difference comes from the environment and not from the factor. This is an open question and not noise: to close it, a separate experiment with repetitions and a permutation of the order of the arms is needed.

The experiment did not check the case when the sides of a pair are equal in length: there is nothing to take off there and there will be no gain. It did not check large batches, another number of updates, other lengths and other pairs.

A free generation and held-out examples were not measured at all: the card assigned them zero calls. Therefore this experiment says nothing about the general quality of the answers of the model.

The peak of the memory and the time are observations of one launch per arm in a fixed order.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges.

The state of the files: the host of the experiment, the results and the published common start lie on the disk as untracked; the summary list of changes is supplemented with one record and is not committed either.

The cause: you did not order a commit and a publication for this card, and you explicitly forbade merges. If you say so, I will commit.

## What is next

According to the index of the program, the next card is number 22, "the order of supervised training and training on preference pairs". It waits for your word: if you say "go on", I will take it. It needs its own common start of another family, which is not on the disk yet, that is, it will also have a one-time paid preparation.
