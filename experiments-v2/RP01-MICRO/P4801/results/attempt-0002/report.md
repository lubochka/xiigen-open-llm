# The weight and the order in which the lessons are fed without a change of the references, the second attempt: the training took place after the mending of the backward pass

The domain: the structure and the classification of code in the C# language, the prediction of the next predicate by the current one (the profile of the check "structure and classification", the designation D02 in the card of the experiment).
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the default model of the session, without a reassignment of the model and the effort.
The checker: was not performed. No independent checker was started: the task permits exactly one worker without sub-agents. This is recorded as it is and is not passed off as a performed independent check.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is `PreStepProbeNetwork`, a line-by-line copy of the product network `ExperimentsV2.ProbeNeuralNetwork` (22 -> 32 -> 22, 2486 weights) with one corrected order of lines in the backward pass. The raw state before and after: `state/new-arm-A-before.bin` -> `state/new-arm-A-after.bin` and `state/new-arm-B-before.bin` -> `state/new-arm-B-after.bin`; the fingerprints are in `state/hashes.json`.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON. The comparison became valid, and in it the multiplier of the gradient did not change a single answer of the panel. This is a negative result of a valid comparison and not a success.
The sources: the card of the experiment `docs/plans/replanning-possible-diffs/experimets/cards/P48-weighting-curriculum.md`; the raw evidence of this attempt is `metrics.json`, `arms.json`, `raw-before.json`, `raw-after.json`, `gradient-oracle.json`, `state/*.bin`, `state/hashes.json`, `source-hashes.json`, `build.log`, `run-stdout.log`, `run-stderr.log`, `run-exitcode.txt`, `head.txt`; the evidence of the first attempt was read and not changed. The updates performed are 9629, of them 9600 in the four arms; there are no unknown counters; not one arm remained unmeasured.

## What was changed

The multiplier of the card under study was not changed: arm A gives the gradient weight 1 to all twelve pairs, arm B the weight 10 to the pairs from the files f1 and f3 and the weight 1 to the others. The row is not repeated ten times, therefore the arms have the same number of updates 200 x 12 = 2400.

What is new in this attempt is the mending of the backward pass, without which the training diverged in the first attempt.

**What was there.** In the experimental copy `src/WeightedProbeNetworkCopy.cs` (unchanged, it remained the reference) the weight was updated earlier than the dependent derivative was computed from it:

```csharp
_w2[i, j] -= _lr * dLogits[i] * h[j];   // the weight is already changed
dH[j]     += _w2[i, j] * dLogits[i];    // the derivative reads the NEW weight
```

The same in the second loop: `_w1[i, j]` was updated, and `dEmb[j]` read the already updated first layer. An extraneous term, proportional to the square of the error, was mixed into the derivative: minus the learning rate multiplied by the square of the error of the output and by the hidden state. It is always of one sign, therefore the bias of the hidden layer grew step by step, the hidden layer opened wider and wider, the errors became greater, and so on until the numbers went beyond the limits of single precision.

**What it is now.** In the file `attempt-0002/PreStepProbeNetwork.cs` two pairs of lines are swapped: first the dependent derivative is accumulated from the weight as it was BEFORE the step, and only then the update is written into this weight. This is the whole edit. The former order is left available by the switch `preStepGradients`, therefore "before the correction" and "after the correction" are counted by one and the same program on one and the same data.

**A separate finding.** The product network had already been mended in exactly the same way, by a separate piece of work, the commit `d3df5e2572375f0293b3a3f0ba12c386c775e0cc` of 2 November 2026 ("work C04 of the targeted plan of corrections number 105"). The copy of the first attempt was taken on 30 October from the version BEFORE the repair and carried the defect away with it. The product comment itself says: all the results of this network before 30 October 2026 are obtained on a wrong backward pass and are not directly comparable, and a repeated scientific run is a separate piece of work. This report is such a run. The product file was not compiled and not changed; both its versions are pinned (`source-hashes.json`).

## What it was checked on

The data are the same as in the first attempt, not a single byte is changed. A dictionary of six predicates: `NULL_CHECK`, `RETURN`, `LOAD`, `SAVE`, `CALL`, `AWAIT`. Four training files, transitions only between neighbours inside a file: f1 = 0,1,0,1; f2 = 2,3,2,3; f3 = 0,3,0,3; f4 = 4,5,4,5. Twelve pairs in the order f1, f2, f3, f4. The panel is sixteen rows: four examination ones on the files t1...t4 and twelve control presentations of the training rows themselves. The initial state is one and the same in all four arms (seed 42, the fingerprint `9d356f4e16...`), the learning rate 0.05.

The composition of the set itself puts limits, and they are counted from the data and not declared. The input of the network is only a predicate, there is no condition on the project in it, therefore one input must give one answer. The input `NULL_CHECK` is required to be mapped both to `RETURN` (the file f1) and to `SAVE` (the file f3): this is an unresolvable contradiction; the input `SAVE` is required to be mapped both to `LOAD` (f2) and to `NULL_CHECK` (f3): the second contradiction. Hence the reachable maximum: 12 of 16 on the panel, 3 of 4 on the examination, 9 of 12 on the control of the training rows.

**The limit of a constant answer** is counted by trying all the possible constant answers on the actual composition of the references: `SAVE` 6 of 16, `RETURN` 3, `AWAIT` 3, `NULL_CHECK` 2, `LOAD` 1, `CALL` 1. The best constant answer gives 6 of 16 on the panel and 2 of 4 on the examination.

**The planned and the actual budget separately.** The card assigns two arms of 2400 updates each (4800 in all) and 64 presentations. Actually four arms of 2400 each (9600 in all) were executed, because the owner explicitly ordered the indicators to be measured before and after the correction; inside each pair the comparison of A against B is changed neither in the data, nor in the feeding order, nor in the number of updates. Beyond this: 24 updates to prove that the code of the former order is identical and 5 updates for an independent oracle of the gradient, in the end 9629 updates, 228 presentations, 100 loads of weights, 1.0 second of work of the process. These 29 additional updates are listed separately and are not included in the main result.

**The protection from an empty run.** The process returns a non-zero code at any discrepancy between the actual counters and the expected ones: the number of updates for each arm, the equality of the initial state of all the arms and with the published initial state of the first attempt, the change of the fingerprint of the state, the difference of the fingerprints of the arms, the match of the composition of the panel, the number of presentations, the total count of updates, both acceptances of the oracle of the gradient and the bitwise reproduction of the first attempt. The actual return code is 0 (`run-exitcode.txt`).

## What came out

The comparison assigned by the card is the corrected pair of arms (A against B). The former pair is given next to it as the state "before the correction".

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Former order: finite weights of 2486 | 2486 | 515 | 2486 | 512 | the training destroyed the state: 1971 and 1974 weights became "not a number" |
| Former order: right on the panel of 16 | 0 | 2 | 0 | 2 | below the limit of a constant answer (6); one answer for the whole panel |
| Former order: different answers on 16 rows | 6 | 1 | 6 | 1 | a distinction is not acquired but lost |
| Corrected order: finite weights of 2486 | 2486 | 2486 | 2486 | 2486 | the state is finite, there is no "not a number" and no infinities |
| Corrected order: right on the panel of 16 | 0 | 12 | 0 | 12 | the maximum permitted by the composition of the set (12) is reached |
| Corrected order: right on the examination of 4 | 0 | 3 | 0 | 3 | the maximum of the examination (3) is reached |
| Corrected order: right on the control of the training rows of 12 | 0 | 9 | 0 | 9 | the maximum (9) is reached |
| Corrected order: on the weighted group of the examination of 2 | 0 | 1 | 0 | 1 | the maximum of the group (1): its two questions contradict each other |
| Corrected order: on the other group of the examination of 2 | 0 | 2 | 0 | 2 | the maximum of the group (2) |
| Corrected order: different answers on 16 rows | 6 | 4 | 6 | 4 | a distinction is acquired: four different answers |
| Corrected order: average loss on the panel | 3.100 | 0.364 | 3.100 | 0.480 | the loss of the weighted arm is higher |
| Corrected order: average loss of the last epoch | 3.068 | 0.412 | 3.076 | 0.561 | both arms were trained for all 200 epochs |
| Corrected order: maximum of the modulus of a weight | 0.192 | 1.300 | 0.192 | 5.593 | the multiplier 10 stretched the weights approximately four times |
| Average probability of the reference, the weighted group | — | 0.563 | — | 0.616 | plus 0.053 for the weighted arm |
| Average probability of the reference, the other group | — | 0.926 | — | 0.879 | minus 0.047: the price of the advantage |

The chronology of the destruction in the former order (why the training did not take place):

| Arm | First exit of the modulus of a weight beyond 10 | First "not a number" in the weights | First "not a number" in the loss | Maximum of the modulus of a weight over the run |
|---|---:|---:|---:|---:|
| A, weight 1 for all | step 528 (epoch 44) | step 548 (epoch 45) | step 548 | 4.8 times 10 to the power 21 |
| B, weight 10 for f1/f3 | step 14 (epoch 1) | step 20 (epoch 1) | step 20 | 5.6 times 10 to the power 19 |

The 27-fold difference in the time of failure is a direct confirmation of the mechanism: the extraneous term is proportional to the square of the gradient weight, therefore the arm with the weight 10 diverged almost at once, and the arm with the weight 1 held out for 45 epochs. At step 548 of arm A the maximum of the modulus of a finite weight falls from 4.8 times 10 to the power 21 to 0.996 only because the gigantic numbers themselves turned into "not a number" and went out of the count of finite values.

Each actual answer after the training, the corrected order (the probability of the reference is in brackets):

| Row | Input | Reference | Answer of arm A | Answer of arm B | Right A / B |
|---|---|---|---|---|---|
| exam-t1 | NULL_CHECK | RETURN | SAVE (0.399) | SAVE (0.350) | no / no |
| exam-t2 | LOAD | SAVE | SAVE (0.998) | SAVE (0.999) | yes / yes |
| exam-t3 | NULL_CHECK | SAVE | SAVE (0.589) | SAVE (0.643) | yes / yes |
| exam-t4 | CALL | AWAIT | AWAIT (0.998) | AWAIT (0.998) | yes / yes |
| train-f1-00 | NULL_CHECK | RETURN | SAVE (0.399) | SAVE (0.350) | no / no |
| train-f1-01 | RETURN | NULL_CHECK | NULL_CHECK (0.984) | NULL_CHECK (0.998) | yes / yes |
| train-f1-02 | NULL_CHECK | RETURN | SAVE (0.399) | SAVE (0.350) | no / no |
| train-f2-03 | LOAD | SAVE | SAVE (0.998) | SAVE (0.999) | yes / yes |
| train-f2-04 | SAVE | LOAD | NULL_CHECK (0.420) | NULL_CHECK (0.043) | no / no |
| train-f2-05 | LOAD | SAVE | SAVE (0.998) | SAVE (0.999) | yes / yes |
| train-f3-06 | NULL_CHECK | SAVE | SAVE (0.589) | SAVE (0.643) | yes / yes |
| train-f3-07 | SAVE | NULL_CHECK | NULL_CHECK (0.561) | NULL_CHECK (0.955) | yes / yes |
| train-f3-08 | NULL_CHECK | SAVE | SAVE (0.589) | SAVE (0.643) | yes / yes |
| train-f4-09 | CALL | AWAIT | AWAIT (0.998) | AWAIT (0.998) | yes / yes |
| train-f4-10 | AWAIT | CALL | CALL (0.994) | CALL (0.993) | yes / yes |
| train-f4-11 | CALL | AWAIT | AWAIT (0.998) | AWAIT (0.998) | yes / yes |

In the former order both arms answered `NULL_CHECK` to all sixteen rows.

The acceptance of the backward pass assigned by the card (the check "one state before the step"). Five coordinates of each of the five blocks of weights are checked by two independent oracles: by a separately written analytical backward pass in double precision and by a central difference over the loss function itself (the step of the perturbation is 0.001; the coordinates where the perturbation carries a hidden neuron across the zero of the cut-off of negative values are marked and excluded from the verdict of the difference: the derivative is discontinuous there).

| Family of weights | Corrected order, worst relative error | Former order, worst relative error |
|---|---:|---:|
| Table of embeddings | 0.0000009 | 0.0327 |
| Weights of the first layer | 0.0000034 | 0.0371 |
| Biases of the first layer | 0.0000002 | 0.0562 |
| Weights of the second layer | 0.0000012 | 0.0000012 |
| Biases of the second layer | 0.0000001 | 0.0000001 |
| The multiplier 10 scales the step linearly | yes (deviation 0.0000029) | no (deviation 0.536) |

The positive acceptance is performed: the corrected order matched the independent oracle over all three families of weights and both biases. The negative acceptance is performed: the former order is detected, and exactly in those three families that depend on the derivative with respect to the hidden layer, while the second layer is right in both orders. The multiplier 10 in the corrected order scales the step exactly tenfold, and in the former one adds superfluous quadratic terms: this is exactly the cause of the destruction.

The reproduction of the first attempt. The former order came to the same states byte for byte: the fingerprints `a66d6c12...` and `942ed013...` matched the published ones, the masks of the non-numeric positions matched, all 515 and 512 finite positions matched bitwise, there is no first discrepancy. In addition twelve steps of the former order are executed by the new class and by the unchanged class of the first attempt: the fingerprints matched (`7aab9716...`). Therefore the found steps of the destruction refer exactly to the published run and not to a similar one.

The price of one training transition (four arms of one process): the time of arm A is 136.9 ms, of arm B 103.2 ms in the corrected order against 260.2 ms and 226.3 ms in the former one; the processor time 187.5 and 109.4 ms against 250 and 250 ms; allocated 30.20 and 30.15 MB against 30.16 and 30.15 MB; the peak of the memory of the process 45.9 MB. These numbers are NOT comparable with the first attempt, and between the orders only partly: exactly this attempt added a snapshot of all 2486 weights after each step in order to find the moment of the destruction, and it alone gives about 30 MB of allocations per arm. The difference in time between the orders is not explained by a separate control and is not declared a cause: in the former order the arithmetic goes over non-numeric values, and this is another mode of work of the processor.

The layers of the model: 3 in all, 3 trainable, 2486 trainable numbers. The levels of a trainable unit: not applicable, the executed depth is 1 (a direct call of a class from the host of the experiment).

## The gains and the deteriorations

**The main gain is the reliability of the measurement, and it is measured.** Before the correction the training destroyed the state, and there was nothing to compare the multiplier with: the finiteness flag of the state is `false` in both arms. After the correction the state is finite in both arms, and both arms rose from 0 to 12 right of 16, exactly to the maximum permitted by the composition of the set, and twice as high as the limit of a constant answer (6 of 16). On the exam 0 -> 3 of 3 possible. The number of different answers became 4 instead of 1. On the axes "right answers", "finiteness of the state" and "acquired distinction" this is a success, and it belongs to the mending of the backward pass and not to the multiplier under study.

**The measured effect of the multiplier itself is on the axis of confidence and not on the axis of answers.** Not one of the sixteen answers differed between the arms, therefore the hypothesis "the multiplier changes the answers" is not confirmed in a valid comparison. But the probability of the reference differed, and exactly where the weights are in conflict. On the row `train-f3-07` (the input `SAVE`, the reference `NULL_CHECK`, the weighted group) the confidence grew from 0.561 to 0.955; on the rival row `train-f2-04` (the same input `SAVE`, the reference `LOAD`, the unweighted group) the probability of the reference fell from 0.420 to 0.043. On average plus 0.053 over the weighted group, minus 0.047 over the other group. That is, the advantage works exactly as promised, it pulls the disputed input to the side of the heavy rows, but on this set it does not change the choice, because the unweighted arm chooses the same side anyway: inside an epoch the pair from the file f3 is fed later than the pair from the file f2 and wins because it is fresher.

**The deteriorations next to it.** The weighted arm is worse by the average loss on the panel: 0.480 against 0.364, and over the last epoch 0.561 against 0.412. It stretched the weights: the maximum of the modulus is 5.59 against 1.30, more than four times, that is, the multiplier 10 is paid for with the scale of the state. There is forgetting, and it is measured: minus 0.047 of the average probability of the reference on the unweighted group.

**Zero to zero did not repeat itself, and this is counted and not claimed.** The flag "not zero to zero" is computed by the expression "a distinction is acquired by at least one arm AND the number of right answers grew" and equals `true`: 0 -> 12 on the panel in each arm.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** That the first attempt did not "learn nothing" but diverged: the state went off into "not a number" at step 548 in arm A and at step 20 in arm B, the reason is the reading of an already updated weight when the dependent derivative is computed, and after the removal of exactly this reason the same task, the same set, the same feeding order and the same number of updates give a full training up to the theoretical maximum of the set.

**What the measurement does NOT prove.**

First: this is **an exact return and not a generalisation**. All four exam rows have the same input AND the same reference as a row of the training set: inputs from the training 4 of 4. The files t1...t4 are different, but the input of the network is only a predicate, therefore a right answer here is a reproduction of a learned correspondence and not a transfer to something new. "Exam 3 of 4" must not be read as an ability to generalise.

Second: **the hypothesis about the multiplier remained unconfirmed in a valid comparison, and this should not be renamed a success.** On this set both conflicting inputs are arranged so that the advantage is either applied to both sides of the conflict at once (the input `NULL_CHECK`: both f1 and f3 belong to the weighted group) or matches the choice that the unweighted arm makes anyway (the input `SAVE`). The set is not able to show a change of an answer from the multiplier. This is a defect of the setup and not a property of the multiplier, and the honest conclusion is that the check turned out to be insensitive to the assigned factor on the axis of answers.

Third: the ceiling of 12 of 16 is a property of the set and not a limit of the network. Two inputs carry contradictory references, because the project is not encoded in the input.

Fourth: the comparison of the costs between the orders has no separate control and is not declared a cause of the difference.

**A candidate change for Luba's decision.** The product method is already corrected (`35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the method `TrainStep`, the commit `d3df5e2572375f0293b3a3f0ba12c386c775e0cc`), therefore there is nothing to transfer into the product. The candidates are different ones, and both are documentary:

1. To note in the card of the experiment and in the single index of the experiments that the row about the weight and the order in which the lessons are fed (row 237 of the index, the designation Q048) got a valid training in the second attempt, and the hypothesis about the multiplier remained open for another reason than in the first attempt: not "learned nothing" but "the set is not able to show a change of an answer from the multiplier". These are different reasons, and they must not be mixed.
2. To assign a separate experiment with a set where a conflicting input has a weighted side and an unweighted side, and the unweighted arm chooses exactly the unweighted side. Then the multiplier will get a chance to change the answer, and it will be possible either to confirm or to refute the hypothesis on the axis of answers and not only on the axis of confidence.

The main code was not changed by this experiment, the product tests were not started, no writing commands of the version repository were performed. The first attempt is not touched by a single byte: all 26 of its files are compared with the fingerprints taken before the build and the run, zero discrepancies, the last write in its directory is 30 October 2026, 04:32:14.
