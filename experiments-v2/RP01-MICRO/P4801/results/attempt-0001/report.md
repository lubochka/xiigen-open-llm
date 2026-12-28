# Experiment forty-eight: a strengthened weight on some of the lessons changed nothing, because at the assigned learning rate the network broke in both arms

The domain (the subject matter of the training): the structure of C# code, the prediction of the next predicate in a method.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the default mode of the session, without an override.
The checker: an independent check of the result **was not performed**. In the course of the work the coordinator twice read the files of the runs on the disk and issued corrections: a prohibition of a third training and a demand to reconcile the accounting of the runs. This is an intervention in the course of the work and not an independent check of the outcome.

execution_status: **COMPLETED**: the assigned programme is performed completely, all 64 presentations are made, the protection from an empty run did not trigger, exit code 0.
learning_validity: **INVALID_ZERO_TO_ZERO**: neither arm acquired a distinction: after the training both networks give out one and the same answer `NULL_CHECK` to all sixteen presentations. The unit of the training is a line-by-line copy of the product network `WeightedProbeNetworkCopy` (the shape 22 → 32 → 22). The raw data before and after: `raw-before.json`, `raw-after.json`, the snapshots of the weights in the directory `state`.
hypothesis_status: **OPEN**: the thought being checked, "strengthening the gradient weight of some of the lessons with unchanged right answers changes the answers of the network", is not checked. The influence of a multiplier of the gradient cannot be compared if neither arm learned anything: there is nothing to compare.

The sources: the card of the experiment "the weight and the training order without a change of the right answers" (the passport P48-PRIMARY-01, the subcase P48.1) and the contract of execution (contract 34). The raw data: `raw-before.json`, `raw-after.json`, `arms.json`, `metrics.json`, `state/hashes.json`, `status.json`, the saved evidence of the training run in the subdirectory `first-run`. The completed updates are counted separately from the error of saving; what was not measured is denoted in words and not by a zero.

---

## What was changed

Exactly one multiplier was changed: **the size of the gradient of six training rows of twelve**. The right answers (the target predicates), the feeding order, the initial state, the learning rate and the number of updates are the same in both arms.

- **Arm A** is the gradient weight 1 for all twelve pairs. This is the literal arithmetic of the source code.
- **Arm B** is the gradient weight 10 for six pairs from the files `f1` and `f3`, the weight 1 for the other six.

The source code from which the logic is taken:

- `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the method `TrainStep` (lines 40–109), the fingerprint SHA256 `d58b8541…423f8a`. This is the teacher: it writes a lesson directly into the weights of the network.
- `35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs`, the fingerprint SHA256 `34022a17…8fb84365`. The design of the weighting and the shape of the network 22 → 32 → 22 are taken from there.

Both files are copied line by line into the experimental copy `src/WeightedProbeNetworkCopy.cs`; the product files were not changed. The fingerprints of the product sources are reconciled twice: by the launching script before the build and by the working process itself before the first call to the mechanism. Both times they matched.

The copy differs from the source by six items listed in its header. Only the first one is meaningful: a multiplier is added to `TrainStep` that multiplies the vector of the error **exactly once**, right after it is built and before any write into the weights. The other five are: access to the answer of the network is made public, a read without an update is added, a snapshot of the weights is added, a load of the weights from the disk is added and the boundaries of the blocks of weights are added; not one of them touches the arithmetic of the training.

**The main difference from the product code, for the sake of which the experiment was set up.** In the source `E44DatasetWeighterV2` the weight 10 is made by a repetition of the row ten times (lines 66–68). With such a "weighting" the arms get **a different number of updates**, and they stop being comparable: the strengthened arm simply learns longer. Here the row is not repeated: the number of updates of both arms is the same, 2400, and only the size of the step changes. This is a direct demand of the card.

Where a lesson is written and who reads it: a lesson is written into the weights of the network themselves (the table of representations of the predicates, two layers of connections and two sets of biases, 2486 numbers in all); they are read by the ordinary consumer, the method of choosing the greatest output, the very one by which the network answers the request "which predicate is next".

## What it was checked on

The set SEQ-CODE, a dictionary of six predicates: 0 = `NULL_CHECK` (a check for an empty reference), 1 = `RETURN` (a return), 2 = `LOAD` (a reading), 3 = `SAVE` (a saving), 4 = `CALL` (a call), 5 = `AWAIT` (a waiting).

Four training files, transitions only between neighbours inside a file, the feeding order `f1`, `f2`, `f3`, `f4`:

| File | Project | Sequence | Pairs | Weight in arm A | Weight in arm B |
|---|---|---|---|---:|---:|
| `f1` | A | 0, 1, 0, 1 | 0→1, 1→0, 0→1 | 1 | **10** |
| `f2` | A | 2, 3, 2, 3 | 2→3, 3→2, 2→3 | 1 | 1 |
| `f3` | B | 0, 3, 0, 3 | 0→3, 3→0, 0→3 | 1 | **10** |
| `f4` | B | 4, 5, 4, 5 | 4→5, 5→4, 4→5 | 1 | 1 |

Twelve pairs in all. The input of the network is the first six coordinates of twenty-two, a one-hot encoding of the current predicate, the other sixteen are zero; **there is no condition on the project in the input**: so it is assigned by the card.

The examination is four golden requests on the separate files `t1`–`t4`, which did not take part in the training: (project A, `NULL_CHECK`) → `RETURN`; (project A, `LOAD`) → `SAVE`; (project B, `NULL_CHECK`) → `SAVE`; (project B, `CALL`) → `AWAIT`. The control of the training rows is the same twelve pairs presented as requests. In all sixteen presentations before and after each arm, that is, the assigned 64 calls to the network.

The initial state: one seed 42 and one and the same initial layout of the weights for both arms. It is checked by a fingerprint: A and B have the state `9d356f4e…1b0e6a` before the training, byte for byte one and the same.

### What the composition of the set itself sets: the limits counted from the data

Since there is no condition on the project in the input, one and the same input predicate must give one and the same answer. From this:

| Limit | Value | Why |
|---|---|---|
| Limit of a constant answer on the examination | **2 of 4 (50 %)** | the golden answers of the examination are `RETURN`, `SAVE`, `SAVE`, `AWAIT`; whoever always answers `SAVE` guesses two times |
| Ceiling of the composition of the set on the examination | 3 of 4 | both requests with the input `NULL_CHECK` require different answers, one of them is always unreachable |
| Ceiling on the weighted group of the examination | **1 of 2** | these are exactly the two requests that conflict with each other |
| Ceiling on the other requests of the examination | 2 of 2 | the input `LOAD` and the input `CALL` are unambiguous |
| Ceiling on the control of the training rows | 9 of 12 | the disputes are on the inputs `NULL_CHECK` and `SAVE` |

The votes inside the training set for each input: it is seen what exactly the multiplier does:

| Input | Right answers | Sum of the weights in A | Sum of the weights in B | Dispute? |
|---|---|---|---|---|
| `NULL_CHECK` | `RETURN` (twice), `SAVE` (twice) | 2 against 2 | **20 against 20** | yes, and the multiplier does not resolve it |
| `RETURN` | `NULL_CHECK` | 1 | 10 | no |
| `LOAD` | `SAVE` (twice) | 2 | 2 | no |
| `SAVE` | `NULL_CHECK` (from `f3`), `LOAD` (from `f2`) | 1 against 1 | **10 against 1** | yes, and the multiplier resolves it |
| `CALL` | `AWAIT` (twice) | 2 | 2 | no |
| `AWAIT` | `CALL` | 1 | 1 | no |

This is an important observation about the setup itself: the assigned weighting strengthens both files that take part in the main dispute (`f1` gives `NULL_CHECK` → `RETURN`, `f3` gives `NULL_CHECK` → `SAVE`), therefore on the input `NULL_CHECK` the count remains even, 20 against 20. And both weighted golden requests of the examination are exactly on this input. The only place where the multiplier really changes the arrangement is the input `SAVE`, and it is not put on the examination.

### The budget and the accounting of the runs: reconciled with the files on the disk

**Two processes** were started, both by the launching script `Run-Experiment.ps1`:

| Process | Start (universal / local time) | Role | Updates | How it ended | Its claim |
|---|---|---|---:|---|---|
| 19768 | 02:03:59Z / 04:03:59 | the training of both arms | **4800** | both arms are trained with 2400 updates each; it crashed while writing the answers file because of a non-numeric loss | `results/attempt-0001/first-run/execution.claim` |
| 14044 | 02:15:05Z / 04:15:05 | only a reading of the saved states | **0** | all the final files are written, exit code 0 | `execution.claim` in the root of the host of the experiment |

**The rule of the claims, so that the accounting is read unambiguously:** a claim for the execution is created by **each** run of the launching script, both the training one and the reading one. Therefore the number of claims equals the number of runs and not the number of trainings, and the absence of a claim is not a proof of a reading. The last successful process 14044 has a claim: it is the one that lies in the root of the host of the experiment. The first claim did not disappear and is not a copy: I moved it into the subdirectory `first-run` at 04:07 to save the evidence of the crashed run. The different process identifier and start time in the two claims are explained simply: these are two different claims of two different runs.

**By what it is proved that the second process did not train: by files and not by a story.** The training branch of the program always rewrites the snapshot of the weights after the training. The modification time of all four snapshots in the directory `state` is **04:04:31**: half a minute after the start of the process 19768 and eleven minutes before the start of the process 14044. The process 14044 wrote twelve files at 04:15:09–04:15:22 (`head.txt`, `build.log`, `source-hashes.json`, `raw-before.json`, `raw-after.json`, `arms.json`, `state/hashes.json`, `metrics.json`, `status.json`, the logs and the exit code) and **did not touch a single snapshot of the weights**. If it had trained, the snapshots would have the time 04:15. So 4800 updates are spent and not 9600.

Separately I will note what proves nothing by itself: the match of the fingerprints of the states between `first-run` and the main directory. It is equally compatible both with copying and with a deterministic repeated training on the same seed. It is exactly the modification time of the snapshots that serves as the proof. The copies in `first-run` were made by ordinary copying at 04:07:33–04:07:35 between the two runs; there was no third process.

| Item of the budget | Assigned | Actually | Explanation |
|---|---:|---:|---|
| Updates per arm | 2400 | 2400 | equally for both arms |
| Updates in all | 4800 | **4800** | there is no overspending of updates |
| Training runs | 1 | **1** | the process 19768 |
| Runs of reading only | — | 1 | the process 14044, zero updates |
| Calls to the network | 64 | **128** | an overspending only in reading |
| Time limit | 1800 s | 0.39 s for the reading run, about 0.4 s for the training one | with a large margin |

**Why there are 128 calls to the network and not 64.** The training run performed its 64 presentations and crashed while writing the answers file: there were non-numeric values in the losses, and the JSON writer does not accept them. Before the crash both snapshots of the weights of each arm and the panel "before" had time to be saved; the panel "after" perished together with the process. Under the coordinator's correction and the project rule "a late saving error does not nullify the updates that took place" it is forbidden to repeat the training. Therefore I mended only the write, loaded the already saved weights from the disk and performed sixteen presentations per arm anew; this is reading, zero updates. In the end the assigned 64 calls are performed twice. The extra calls do not change the state and give no advantage to either arm, but I admit the overspending in reading.

**What is lost irretrievably.** The row-by-row trace of the losses per epoch: two hundred values per arm, with the weighting and without. It existed only in the memory of the crashed process. In `arms.json` "not measured" stands in its place and not a zero.

**The proof that the follow-up reading measures exactly the trained states.** The fingerprints of the loaded weights matched those obtained by the training: the initial `9d356f4e…1b0e6a` of both arms, after the training `a66d6c12…2dff1c52` of A and `942ed013…ace25e8f6` of B. The panel "before" restored at the follow-up reading matched the values recorded by the training run in all 32 rows of both arms.

**An edit of the acceptance document.** The block of the accounting of the budget in `status.json` is corrected by hand during this reconciliation: the former version asserted one claim, which is wrong. The former version is saved next to it in the file `status.json.as-generated-by-process-14044`, nothing is deleted. The number of updates 4800 in it was right and did not change. Not one measurement, not one answer of the panel and not one fingerprint of a state is touched by the edit. The source text of the program is brought into line, so that a future run produces the same corrected accounting.

## What came out

The main result: **at the assigned learning rate of 0.05 both arms went into a non-numeric state**. Of the 2486 weights 1971 became non-numeric in arm A and 1974 in arm B. After this the network stopped distinguishing the inputs at all and answers all sixteen presentations with one and the same `NULL_CHECK`.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Accuracy on the examination, right of 4 | 0 | 0 | 0 | 0 | no changes; below the limit of a constant answer of 2 of 4 |
| Accuracy on the examination, the weighted group, of 2 | 0 | 0 | 0 | 0 | no changes; the ceiling of the composition here is 1 of 2 anyway |
| Accuracy on the examination, the others, of 2 | 0 | 0 | 0 | 0 | no changes; the ceiling of 2 of 2 is not taken by either arm |
| Accuracy on the control of the training rows, of 12 | 0 | 2 | 0 | 2 | plus 2 in both, but this is not a skill: exactly two rows of the set have the right answer `NULL_CHECK`, and a constant answerer gets them for free |
| Different answers on the panel of 16 (a measure of the distinction) | 5 | **1** | 5 | **1** | a deterioration: before the training five different answers, after it one; a distinction is not acquired but lost |
| Average loss on the examination, without weights | 3.100483 | not measured | 3.100483 | not measured | after the training all four rows gave a non-numeric loss |
| Average loss on the training rows, without weights | 3.099609 | not measured | 3.099609 | not measured | the same; the unweighted loss is the one by which the arms are comparable |
| Average loss on the training rows, with the weighting | 3.098444 | not measured | 3.098444 | not measured | one and the same lens (the multiplier 10 on the weighted group) is applied to both arms |
| Finite weights of 2486 | 2486 | **515** | 2486 | **512** | in arm B three more weights are corrupted |
| Fingerprint of the state | `9d356f4e…` | `a66d6c12…` | `9d356f4e…` | `942ed013…` | the state changed in both, and it is different in the arms: the training took place and the multiplier acted on the weights |

The losses "before" of the arms match to the ninth decimal place: this is a built-in check that the initial state is really one and the same.

### Where exactly the network broke, by blocks

| Block of weights | In all | Finite in A | Non-numeric in A | Finite in B | Non-numeric in B |
|---|---:|---:|---:|---:|---:|
| Table of representations of the predicates | 704 | 512 | 192 | 512 | 192 |
| First layer of connections | 1024 | 0 | 1024 | 0 | 1024 |
| Biases of the first layer | 32 | 3 | 29 | 0 | 32 |
| Second layer of connections | 704 | 0 | 704 | 0 | 704 |
| Biases of the second layer | 22 | 0 | 22 | 0 | 22 |

This is read unambiguously: **everything that the training touched became non-numeric**. Exactly 512 numbers of the table of representations survived: these are the sixteen rows for the numbers 6–21, which do not occur in the set SEQ-CODE and therefore were not updated even once. The remaining 192 numbers of the table are the six predicates used, thirty-two coordinates each, and they are all corrupted. The distance between the final states of the arms over the 512 positions that are finite in both equals 0.000000: the only thing that matched in the arms is exactly the untouched part.

### All sixteen presentations: the actual answer and the right one

| Row | Kind | Group | Input | Right answer | A before | B before | A after | B after |
|---|---|---|---|---|---|---|---|---|
| examination t1 | examination | weighted | `NULL_CHECK` | `RETURN` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| examination t2 | examination | others | `LOAD` | `SAVE` | outside the dictionary (18) | outside the dictionary (18) | `NULL_CHECK` | `NULL_CHECK` |
| examination t3 | examination | weighted | `NULL_CHECK` | `SAVE` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| examination t4 | examination | others | `CALL` | `AWAIT` | outside the dictionary (11) | outside the dictionary (11) | `NULL_CHECK` | `NULL_CHECK` |
| control f1, pair 0 | training | weighted | `NULL_CHECK` | `RETURN` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| control f1, pair 1 | training | weighted | `RETURN` | `NULL_CHECK` | `RETURN` | `RETURN` | **`NULL_CHECK`: right** | **`NULL_CHECK`: right** |
| control f1, pair 2 | training | weighted | `NULL_CHECK` | `RETURN` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| control f2, pair 3 | training | others | `LOAD` | `SAVE` | outside the dictionary (18) | outside the dictionary (18) | `NULL_CHECK` | `NULL_CHECK` |
| control f2, pair 4 | training | others | `SAVE` | `LOAD` | `AWAIT` | `AWAIT` | `NULL_CHECK` | `NULL_CHECK` |
| control f2, pair 5 | training | others | `LOAD` | `SAVE` | outside the dictionary (18) | outside the dictionary (18) | `NULL_CHECK` | `NULL_CHECK` |
| control f3, pair 6 | training | weighted | `NULL_CHECK` | `SAVE` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| control f3, pair 7 | training | weighted | `SAVE` | `NULL_CHECK` | `AWAIT` | `AWAIT` | **`NULL_CHECK`: right** | **`NULL_CHECK`: right** |
| control f3, pair 8 | training | weighted | `NULL_CHECK` | `SAVE` | outside the dictionary (10) | outside the dictionary (10) | `NULL_CHECK` | `NULL_CHECK` |
| control f4, pair 9 | training | others | `CALL` | `AWAIT` | outside the dictionary (11) | outside the dictionary (11) | `NULL_CHECK` | `NULL_CHECK` |
| control f4, pair 10 | training | others | `AWAIT` | `CALL` | outside the dictionary (20) | outside the dictionary (20) | `NULL_CHECK` | `NULL_CHECK` |
| control f4, pair 11 | training | others | `CALL` | `AWAIT` | outside the dictionary (11) | outside the dictionary (11) | `NULL_CHECK` | `NULL_CHECK` |

Answers that differ between the arms after the training: **0 of 16**.

Before the training the network answered with the numbers 10, 11, 18, 20: they are not in the dictionary of the set of six predicates. This is an honest sign of being untrained and not an error: the output of the network has twenty-two positions, and only the first six of them are meaningful.

The two "right" hits after the training are the rows where the right answer is exactly `NULL_CHECK`. There are exactly two of them, and a constant answerer gets them for free. **This is the limit of a constant answer and not a distinction.** Separately I will note: on the examination the limit of a constant answer equals 2 of 4 with the answer `SAVE`, and neither arm reached it: both networks answer `NULL_CHECK`, which is not among the right answers of the examination at all, therefore it is 0 of 4 there.

### The resources, by separate lines

The training run, the process 19768 (the numbers are from the saved log `first-run/run-stdout.log`):

| Resource | Arm A | Arm B | Difference B − A |
|---|---:|---:|---:|
| Time of the arm, ms | 241.3 | 154.2 | −87.1 |
| Of it the training, ms | 191.5 | 148.8 | −42.7 |
| Processor time, ms | 203.1 | 109.4 | −93.7 |
| Bytes allocated | 3 984 928 | 3 987 232 | +2 304 |
| Peak of the memory of the process, bytes | 37 167 104 | 39 018 496 | +1 851 392 |

The read-only run, the process 14044 (zero updates):

| Resource | Arm A | Arm B | Difference B − A |
|---|---:|---:|---:|
| Time of the arm, ms | 62.7 | 8.5 | −54.2 |
| Processor time, ms | 46.9 | 0.0 | −46.9 |
| Bytes allocated | 113 048 | 112 248 | −800 |
| Peak of the memory of the process, bytes | 33 267 712 | 33 296 384 | +28 672 |

I do not declare a cause for the difference in time and processor costs: arm A goes first and carries the warm-up of the execution environment and the first compilation. No separate control was set for this, therefore this is an observation and not an established causality. The number of bytes allocated is almost the same (a difference of 2304 bytes of almost four million, that is, 0.06 %): this is expected, since the number of updates of the arms is the same. The peak of the memory of the process grows monotonically, therefore it is higher in arm B simply because it went second.

The layers of the model: two layers of connections plus the table of representations and two sets of biases; all 2486 numbers are trainable. The levels of units and flows (Unit/Flow): not applicable, the experiment works with an isolated copy of the network, without the shell of the product.

## The gains and the deteriorations

**There are no gains.** No measured improvement is obtained on any useful axis.

The deteriorations, measured and named directly:

1. **The network is destroyed by the training in both arms.** There were 2486 finite weights, now there are 515 in arm A and 512 in arm B. This is the heaviest deterioration.
2. **The distinction is lost.** Before the training the network gave five different answers to sixteen presentations, after it one single one. Formally the accuracy on the training rows grew from 0 to 2 of 12, but this is a growth of a constant answerer and not of a skill, and it must not be recorded as a success.
3. **The examination is below the limit of a constant answer.** 0 of 4 with a limit of 2 of 4: the network not only did not learn but answers with a label that is not among the right answers of the examination.
4. **It is impossible to measure the losses after the training**: all the rows give a non-numeric value. This is recorded by the words "not measured" and not by a zero.
5. **An overspending in reading:** 128 calls to the network instead of the assigned 64, because of the crash during the write and the follow-up reading. There is no overspending of updates.
6. **A part of the measurements is lost:** the row-by-row trace of the losses per epoch.

The only reliable positive fact, and it is not about a benefit but about the correctness of the setup: **the multiplier really acted on the weights**. The initial states of the arms matched byte for byte, the final ones differ, the number of updates of the arms is the same (2400 and 2400), the row was not repeated. That is, the mechanics of the experiment is assembled correctly; it was the training itself that failed at the assigned learning rate.

## The limit of the conclusion and the candidate of a change

### What this measurement proves

- At the learning rate 0.05, the seed 42, the shape 22 → 32 → 22 and 2400 updates the copy of the product network `ProbeNeuralNetwork` **diverges to non-numeric weights** on the set SEQ-CODE in both arms, including arm A with the weight 1, where there is no strengthening at all.
- The destruction affects exactly those weights that the training touched; the untouched rows of the table of representations remained intact.
- The strengthening of the weight slightly speeds up the destruction: in arm B there are three more non-numeric weights, and the biases of the first layer are corrupted completely (32 of 32 against 29 of 32 in arm A).
- The mechanics of the comparison is assembled correctly: one initial state, the same number of updates, final states that differ.

### What this measurement does not prove and did not measure

- **The influence of the gradient weight on the answers is not measured.** This is the thought under study, and it remains open. There is nothing to compare: both networks turned into a constant answerer, and the match of their answers (0 differences of 16) is explained by the destruction and not by an absence of an influence of the weight.
- The behaviour at other learning rates, other seeds, another number of epochs is not measured. I did not select them: the card sets the budget, and a selection of values until success is forbidden.
- The benefit of the weighting on a sound network is not measured.
- The losses per epoch are not measured.
- Separately I will note: **even on a sound network the assigned comparison could not have shifted the weighted group of the examination.** Both its golden requests stand on the input `NULL_CHECK`, and the strengthening is applied to both conflicting files at once, therefore the count of votes remains even: 20 against 20. This is a property of the composition of the set counted from the data and not a supposition. The only input where the multiplier changes the arrangement (`SAVE`: 10 against 1 instead of 1 against 1) is not put on the examination.

### A candidate change: for Luba to decide; the main code was not changed

**The first candidate, the main one: an error in the backward pass of the source network.**

The exact address: `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the method `TrainStep`, lines 80–88.

```csharp
for (int i = 0; i < _vocabSize; i++)
{
    _b2[i] -= _lr * dLogits[i];
    for (int j = 0; j < _hiddenSize; j++)
    {
        _w2[i, j] -= _lr * dLogits[i] * h[j];   // the weight is already changed
        dH[j]     += _w2[i, j] * dLogits[i];    // and right here the changed one is used
    }
}
```

Now: the accumulation of the correction for the hidden layer (`dH`) uses the **already updated** second layer of connections. Why it is bad: under the rules of backpropagation the weight **before** the update must stand here. Having substituted `_w2_new = _w2_old − lr·dLogits[i]·h[j]`, we get a superfluous summand `− lr·h[j]·(sum of squares of dLogits)`. This is not a trifle: the needed signal grows linearly with the weight, and the parasitic summand **quadratically**, because the vector of the error enters it twice. At the weight 10 the useful part is strengthened 10 times, and the parasitic one 100 times. That is, the edit under study itself, "to multiply the gradient once", does not work cleanly on this code, and this directly concerns the subject of the experiment.

What it should become: first to accumulate `dH` from the old weights, then to update the second layer. The proposed edit is two passes instead of one:

```csharp
// first accumulate the correction for the hidden layer from the weights BEFORE the update
for (int i = 0; i < _vocabSize; i++)
    for (int j = 0; j < _hiddenSize; j++)
        dH[j] += _w2[i, j] * dLogits[i];

// and only then update the second layer and its biases
for (int i = 0; i < _vocabSize; i++)
{
    _b2[i] -= _lr * dLogits[i];
    for (int j = 0; j < _hiddenSize; j++)
        _w2[i, j] -= _lr * dLogits[i] * h[j];
}
```

What this will affect: all the experiments of the family E44/E45 that use `ProbeNeuralNetwork`, and their saved results. How to check: a repetition of this same experiment with the same seed and budget; the sign of soundness is that the state remains numeric (zero non-numeric weights), and the accuracy on the unambiguous inputs (`LOAD` → `SAVE`, `CALL` → `AWAIT`) rises above the limit of a constant answer. **Not measured:** whether this one edit will mend the divergence at the learning rate 0.05: I did not check this and do not assert it.

**The second candidate, an auxiliary one: an inconsistency of the learning rate.** The learning rate 0.05 assigned by the card is two and a half times greater than the one that the product `E44DatasetWeighterV2` uses itself (0.02, lines 45 and 59). I propose that the author of the card decide whether to reissue the subcase with a rate at which the network is stable. This is a decision of the owner and not of the executor: I neither selected nor changed the rate.

**The third candidate, about the setup itself: the weighted group of the examination cannot be distinguished by construction.** Not both conflicting files at once should be strengthened but one; or the input `SAVE`, where the multiplier really changes the arrangement of the votes, should be put on the examination. This too is an edit of the card and not of the code.

No new training runs were made for the sake of composing this report. The product code, the product tests, other cards and the results of others were not changed.
