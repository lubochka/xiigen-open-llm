# The experiment "the keys of the features of the wiki" (the card WIKI-FEATURE-KEYS-01, number 29) is performed: the collision of the keys turned out to be real, but the quality of the routing did not change on a single request, and the memory became dearer

## What this was

When a request comes to the project, the router decides where to give it: to a training of the builder of the code trace or to an answer by the project wiki. It decides not by rules but by trained weights: the text of the request is parsed into features, separate words and pairs of neighbouring words, and each feature has a weight for each route. This is a real training: the weights appear from the training rows, and the same native code that stands in the project reads them.

The reason at the level of the code. The features are put into one common directory by an ordinary string key. A separate word is put as it is, and a pair of neighbouring words is glued with an underscore. Therefore **the identifier `load_customer` from the code and the two ordinary words "load customer" from a human question get one and the same key** and share one cell of the weight. For the router this is one and the same feature, although the first is the name of a method and the second is living speech.

- **Arm A, as now:** a common directory, the keys collide.
- **Arm B, the correction:** single words and pairs have their own namespaces, the lengths of the parts are added to the key. Now `load_customer` and "load customer" are two different features.

The one and only factor is only the encoding of the key. The frequencies themselves, the order of the traversal, the number of epochs, the rate of the training, the threshold of the confidence, the native reader of answers and the training data are the same in both arms.

## The divergences worth knowing

1. **The host is copied from the past experiment of the wiki** ("the margin of the confidence of the wiki", number 23): the identifier of that experiment and the expected sizes of the data, 2 and 4 rows, remained in it. I readjusted them to this card (4 training and 6 examination ones) and rewrote the description of the area. This is visible in the receipts, so that nobody reads the result as somebody else's experiment.
2. **A false "matched" at the preparation of the data.** When copying the training data, I named the variable of the loop the same as the variable with the path, and the Windows shell does not distinguish the case of names. The variable of the path was overwritten, the file was not copied, and the comparison of the fingerprints of two absent files honestly printed "matched". I caught this **before** the start, copied anew with a separate name and checked the match of the real fingerprints. Nothing of the false check got into the measurement.

## The result

| Indicator | Arm A (as now) | Arm B (separate keys) |
|---|---|---|
| **Quality: right routes of 6 after the training** | 3 | **3, without changes** |
| Quality: erroneous routes of 6 | 1 | 1 |
| Quality: refusals "a second pass is needed" of 6 | 2 | 2 |
| Quality: the decisions row by row, all 6 requests | — | **matched completely** |
| The positive control: it was before the training | 0 right, 6 refusals | 0 right, 6 refusals |
| The negative control: the group "simple control" without a collision, 2 requests | 1 right, 1 refusal | the same, the numbers matched to the digit |
| The subject group "identifier against words", 4 requests | 2 right, 1 error, 1 refusal | the same |
| Number of updates of the model / presentations of rows | 3 / 72 | 3 / 72 |
| The mechanism: how many features are learned in all | 38 | **39, the collision was real** |
| The mechanism: the confidence on the request "load customer" | 0.271 | **0.462** |
| The mechanism: the lead of the first route over the second in the same place | 0.011 | 0.019 |
| **The price: memory allocated at the training** | 227 648 bytes | **325 280 bytes (+42.9%)** |
| The price: the size of the saved state | 9 737 bytes | 10 135 bytes (+4.1%) |
| The price: the time of the training | 6.09 ms | 4.01 ms |
| The price: the processor time | 15.63 ms | 15.63 ms |
| The price: the peak of the memory of the process | 33 910 784 bytes | 33 951 744 bytes |

This table must be read from top to bottom as a whole. The top: **the quality did not move on a single one of the six requests**: not one new right answer, not one corrected one. The middle: **the mechanism worked exactly where the card predicted**: there are now 39 features instead of 38, that is, in the old encoding two different features really sat in one cell, and exactly on the request with the collision the inner confidence grew from 0.271 to 0.462. But this was not enough for a change of the decision: the threshold is not passed, the request goes off to a second pass as before. The bottom: 42.9% of superfluous memory is paid for this.

The training here is a real one, and this is visible: before the training both arms refused to choose on all six requests, after it they chose on four, and three of them rightly; the state changed, 72 presentations, 3 updates of the weights.

## The gain and the deteriorations next to it

**The gain:** by the useful indicators there is none: the right, erroneous and refused answers are equal in number, the decisions matched row by row. The only measured movement is the inner numbers of the confidence on the rows with a collision; by the rule of the card itself this is a diagnostics of the mechanism and not a useful gain.

**The deteriorations next to it:** 42.9% more memory is allocated (227 648 → 325 280 bytes), the saved state is larger by 4.1%. This is a direct consequence of the keys that became longer. The time of the corrected arm is smaller (6.09 → 4.01 ms), but the processor time in both arms is the same and equals one step of the system counter, and each arm is measured by one short process with a warm-up of the environment; therefore I do not consider the difference in time a signal and do not write it down as a gain.

## The three statuses separately

**The execution is performed** (`COMPLETED`). One check of the environment, one restoration of the dependencies, one build, two processes of the training, arm A, then arm B, once each, in the order assigned by the card. The budget matched: 4 training rows each, 18 epochs each, 12 examination readings per arm, generations zero.

**The validity of the training: the measurement is valid** (`VALID_FOR_NAMED_UNIT`). The weights really changed: 72 presentations and 3 updates in each arm, the fingerprint of the state before and after is different, non-zero weights 94 and 95. The reference answers are not visible to the reader, it gets only the text of the request; the fingerprint of the state before and after the reading matched, so the reading taught nothing further.

**The hypothesis is not confirmed** (`NO_GAIN`). The collision of the keys is real, but its removal changed not one decision on this panel, and it raised the price.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\WK01\results\attempt-001`. It contains: the design of the attempt and the receipts about the issue and the return of both arms; for each arm a full receipt with the passport of the start, the state before and after, all six examination rows before and after the training, the counters of the work and the price, plus the snapshots of the state before and after and a copy of the training data with their fingerprint; the journals of the check of the environment, of the restoration and of the build; the technical report `report.ru.md` and this report.

The copies of the logic: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\WK01`: a copy of the contracts of the routing, two copies of the trainable model (arm A and arm B) and a file of the differences between them: it contains only the change of the namespace and the codec of the keys. Next to it are the information about the origin of the sources and the training data.

Information about the start: one start of the block of commands assigned by the card, without waitings and without background tasks; there were no repetitions. The service file with the commands lies outside the project, in the temporary directory of the session: a direct build command in the shell is forbidden by the policy. Inside the project the working directories of the build `bin` and `obj` of the experiment remained; they are untracked; if you say to remove them, I will.

I did not touch the card, other experiments and the product code. I did not run tests and checksums: under your rule they are not needed for these experiments.

## What the experiment did not prove

The panel is tiny: 4 training rows and 6 examination ones. On it the other words of the request ("wiki", "answer", "train", "trace") solve the task even without a separation of the keys, therefore the absence of a gain here **does not mean** that the collision is harmless on a real corpus. The right check of this hypothesis is a corpus where the names of methods and the same words separately occur often and in both routes.

An open question and not noise: on the request "save order records" both models confidently chose the wrong route, and in the corrected arm the lead over the second place even decreased (0.075 → 0.060). That is, the model learned a skew towards the training of the trace, and separate keys do not cure this skew.

The growth of the memory by 42.9% is measured by one start per arm; I consider the direction reliable (the keys are objectively longer), the exact quantity on a large corpus I do not.

## About Git

I did not commit and did not merge. The branch is `codex/dpo-implementation`, the previous one, I did not switch it. The whole experiment lies on the disk untracked: `git status` shows one new directory `experiments-v2/RP01-MICRO/WK01/`. No candidate of a change is written out and there is no record in the summary list of changes: by the rule of the card they are written only at a measured useful gain, and there is none. If you say so, I will commit it.

## What is next

By the route of the card the next experiment is "one calculation of the features of the wiki instead of a repeated one" (number 30 in the index). It is on the same model of the routing, but the factor is another: not the encoding of the keys but how many times the features are recomputed inside a real training. It waits for your word: if you say "go on", I will take it.
