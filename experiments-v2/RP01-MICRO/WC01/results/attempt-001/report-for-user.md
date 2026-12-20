# The experiment "one calculation of the features of the wiki instead of a repeated one" (the card WIKI-FEATURES-ONCE-01, number 30) is performed: the trained model came out the same to the fingerprint, and the training needed almost nine times less memory

## What this was

The router decides where to give a request: to a training of the builder of the code trace or to an answer by the project wiki. It learns so: the text of each training row is parsed into features, separate words and pairs of neighbouring words, and the weights are edited by them. The pass over all the rows is repeated 18 times in a row (18 epochs), because the weights are not set at one go.

The reason at the level of the code: **the features of a row are recomputed anew in each of the 18 epochs**, although the row itself does not change and the calculation of the features depends on not one trained weight. On eight training rows these are 144 identical buildings instead of eight.

- **Arm A, as now:** the features are counted inside each epoch.
- **Arm B, the correction:** the features of each row are counted once before the epochs and are reused in all 18.

The one and only factor is only this. The order of the rows, the values of the features themselves, the choice of the class, the condition "if the answer is already right, skip", the size of the correction of the weights, the shifts and the reader of answers are the same in both arms. The directory of features is a local variable of the training; it does not get into the saved state of the model. The price of the creation of the directory is included in the measurement of arm B and not taken out of the brackets.

## The divergences worth knowing

1. **The host is again copied from the past experiment of the wiki** ("the margin of the confidence of the wiki", number 23): the identifier of that experiment and the expected sizes of the data, 2 and 4 rows, remained in it. I readjusted it to this card: 8 training and 4 examination rows, its own identifier, its own pinned code and its own description of the area.
2. **I added what was missing in the past experiment.** The recipe of the preparation requires that at any error after the beginning of the work a separate file be written with the reason, the last known phase and the counters of the phases issued and completed. In the host of the previous experiment (number 29) this was not there; I missed it then. Here I did it: the whole course after the opening of the journal is wrapped in a catching of an error, and at a failure `failed.json` is written, and the process ends with a non-zero code without a repetition. In this start it was not needed: both arms went through with the zero code.

## The result

| Indicator | Arm A (as now) | Arm B (one calculation) |
|---|---|---|
| **Quality: right routes of 4 after the training** | 4 | **4, the same number** |
| Quality: erroneous / refusals of 4 | 0 / 0 | 0 / 0 |
| The positive control: it was before the training | 0 right, 4 refusals | 0 right, 4 refusals |
| The negative control: the answers of A and B at the examination | — | **matched completely, together with the confidence** |
| The negative control: the fingerprint of the trained state | set | **the very same** |
| The subject group "code trace", 2 requests | 2 right | 2 right |
| The subject group "answer by the wiki", 2 requests | 2 right | 2 right |
| Number of updates of the model / presentations of rows | 7 / 144 | 7 / 144 |
| Features learned / non-zero weights | 264 / 590 | 264 / 590 |
| **The price: memory allocated at the training** | 1 321 440 bytes | **150 656 bytes (−88.6%)** |
| The price: the time of the training | 23.22 ms | **10.54 ms (−54.6%)** |
| The price: the growth of the managed heap over the training | 1 318 856 bytes | **149 112 bytes (−88.7%)** |
| Price: peak memory of the process | 35 819 520 bytes | 34 603 008 bytes |
| The price: the processor time | 0 ms | 0 ms |
| The price: the size of the saved state | 59 834 bytes | 59 834 bytes |

The top must be read together with the bottom. The top: the model came out **literally the very same**: not only the size matched but also the fingerprint of the whole trained state, the number of features, the number of non-zero weights and all four answers at the examination together with the inner confidence to the fourth digit. The bottom: with this almost nine times less memory was allocated for the training and half as much time was spent.

The training here is a real one, and this is visible: before the training both arms refused to choose on all four requests and went off into "a second pass is needed", after it they chose all four rightly, two in each subject; the state changed, 144 presentations of rows, 7 updates of the weights.

Separately the apprehension of the card itself is worth noting: the directory of features keeps all the features alive during the training, and one could have paid for this with memory. The measured growth of the heap and the peak of the memory of the process of the corrected arm turned out **lower** and not higher: in the original arm 143 superfluous sets of features become garbage and pass through the memory all the same.

## The gain and the deteriorations next to it

**The gain:** with a trained state that matched to the fingerprint and answers of the examination that are the same bit for bit, 1 170 784 bytes fewer are allocated (−88.6%), the time of the training is smaller by 54.6%, the growth of the managed heap is smaller by 88.7%, the peak of the memory of the process is smaller by 1 216 512 bytes.

**The deteriorations next to it:** there is not one measured deterioration. Honest reservations are obligatory: each arm is measured by one short process 10–23 milliseconds long, it includes the warm-up of the environment and a one-time compilation; the processor time showed zero in both arms, that is, the quantity is below a step of the system counter and confirms nothing; the peak of the live memory exactly during the epochs was not taken by a separate measurement.

## The three statuses separately

**The execution is performed.** One check of the environment, one restoration of the dependencies, one build, two processes of the training, arm A, then arm B, once each, in the order assigned by the card. The budget matched the set one: 8 training and 4 examination rows each, 2 calls of the training per arm (one of them an empty one, for the zero start), 18 epochs each, 144 presentations each, 8 readings of the examination each; accesses to external models zero.

**The validity of the training: the measurement is valid.** The weights really changed: the state before and after is different, 7 updates, 264 features, 590 non-zero weights. The reference answers are not visible to the reader, it gets only the text of the request; the fingerprint of the state before and after the reading matched, so the reading itself taught nothing further. The comparison is honest: both arms start from zero, the data are the very same byte for byte.

**The hypothesis is confirmed.** This is an optimisation without a change of the meaning: the result of the training is the same, the price is noticeably lower.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\WC01\results\attempt-001`. It contains: the design of the attempt, the receipts of the issue and of the return of both arms, the journals of the check of the environment, of the restoration and of the build. In each arm: its own receipt of the design, the receipts of the beginning and of the end of both phases of the training with counters, the state before and after, a copy of the training data with a fingerprint, the information about the origin and the full receipt of the start with all four examination rows before and after, the counters of the work and the price. There too are the technical report `report.ru.md`, the candidate of a change `candidate.md` and this report.

The copies of the logic: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\WC01`: a copy of the contracts of the routing, two copies of the trainable model (arm A and arm B) and a file of the differences between them: it holds only the change of the namespace and the factor itself, eleven changed lines. The training data are copied byte for byte, their fingerprint matched both the source and the number in the card (`e684017b…`).

Information about the start: one start of the block of commands assigned by the card, without waitings and background tasks, there were no repetitions. The service files with the commands lie outside the project, in the temporary directory of the session: a direct build command in the shell is forbidden by the policy. Inside the project the working directories of the build `bin` and `obj` of the experiment remained; they are untracked; if you say to remove them, I will.

The record about the candidate is added to the summary list of necessary changes (the section "WIKI-FEATURES-ONCE-01", the file `required-changes.md`). I did not touch the card, other experiments and the product code. I did not start tests and checksums: by your rule they are not needed for these experiments.

## What the experiment did not prove

The panel is small and simulated by the author of the card: 8 training and 4 examination rows, and all four answers are right already in the original arm. This is an experiment about **the price of the training**, not about the quality of the routing; about the quality it says only one thing: it did not suffer.

I did not count the number of buildings of the features: 144 against 8 is a consequence of the source code and not a measured quantity. To say "eighteen times less work" on the grounds of the measurements is not possible, the bytes and the time are measured.

The gain refers to this lexical router and to the exactly established places that call the same training. It is not transferred to a vocabulary of pieces, a structural search of neighbours or features that change in the course of the training: there a repeated calculation may be obligatory.

One short process per arm is an observation and not a confirmed throughput. I consider the direction of the gain in memory reliable (superfluous sets of features objectively are not created), the exact quantity on a large corpus I do not.

## About Git

I did not commit and did not merge. The branch is `codex/dpo-implementation`, the previous one, I did not switch it. The experiment lies on the disk untracked; the record in the summary list of necessary changes is added and is not committed either. If you say so, I will commit it.

## What is next

By the route of the card the next experiment is "the full context, a projection of only the rows being evaluated" (number 31 in the index). It is no longer about the router of the wiki but about the training of preferences on the documentation of C#: it is checked whether the projection can be computed only for the rows being evaluated while the full context is preserved. It waits for your word: if you say "go on", I will take it.
