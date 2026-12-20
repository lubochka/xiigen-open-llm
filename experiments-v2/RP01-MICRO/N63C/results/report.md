# N63-CORRECTION-COLLISION: an old SFT answer after a correcting DPO

```text
What was changed: only the source SFT.Response after one DPO.
Writer → state → reader: StepVector and the native SFT TrainSupervisedNextTokenStep →
the same q/v-LoRA → teacher-forced scores of the policy, not free generation.
The actual status/error: ARM A IS MEASURED, ARM B WAS NOT EXECUTED.
The refusal: CODE_DOCUMENTATION_DPO_RANDOM_STATE_UNAVAILABLE at the last step of arm A.
The actual model of the executor: not disclosed by the platform. Student: rp01-csharp-small/v1.
```

## Which part of the mechanism was changed and how it was checked

The collision is confirmed byte for byte: `CurrentIndexedSource` equals `Rejected`, and
`CorrectedSource` differs from it. All twelve literal texts of the card
are compared. Arm A teaches the old mistaken text, arm B the corrected one; the order
DPO→SFT, the model, the reference and the optimizers are identical. The public
`IncrementalTrainer` was not called, the passport of the teacher was not forged:
`TeacherProvenanceProvided` remained `false`. There are exactly 16 trainable tensors,
q/v-LoRA of four blocks; the base and the reference did not change.

## Arm A: what is actually measured

Both updates are performed: DPO step 1 returned the loss 0.750909 (the target
`response-sum-softplus-signal-weighted-v3`, 2 reference passes, 2 policy passes,
2 backward, 1 application of the optimizer), then the SFT returned 7.777759 before its own
update. The panel performed 18 of 36 scorings.

| Text | S0 | S1 (after DPO) | S2 (after SFT) |
|---|---|---|---|
| T1 margin | 0,2279687 | **0,2314248** | 0,2309461 |
| T1 chosen NLL | 7,307878 | 7,305786 | 7,303571 |
| T1 right tokens / denominator | 0 / 23 | 0 / 23 | 0 / 23 |
| T1 average rank of the right token | 301.348 | 301.174 | 300.913 |
| Q1 margin | −0,0717554 | −0,0716305 | −0,0717173 |
| Q1 chosen NLL | 7,193537 | 7,193426 | 7,193436 |
| Q2 margin | −0,0638599 | −0,0639563 | −0,0638981 |
| Q2 chosen NLL | 8,067877 | 8,067904 | 8,067668 |

The correcting DPO raised the margin of T1 by 0.0034561; the following matching mistaken
SFT lowered it by 0.0004788. The direction matched the hypothesis, the value is in thousandths.
Q1 and Q2 remained negative: the model prefers the wrong text both on a close
transfer and on a control of another rule.

| Price of arm A, separately | wall, ms | CPU, ms | allocated, bytes |
|---|---|---|---|
| Loading of B0 | 6782.74 | 3937.50 | 290 812 928 |
| DPO | 6672,64 | 6609,38 | 937 035 776 |
| SFT | 744,41 | 750,00 | 253 031 760 |
| 18 scorings | 8097.45 | 8156.25 | 3 569 316 168 |
| Saving | not completed | — | — |

There are 4 layers, 16 trainable tensors, Unit/Flow are not called here. The total peak of the process
is not recorded: the final file was not created because of the refusal.

## The refusal: the exact place and the cause

The native `RepositoryOwnedDpoRandomStateFile.WriteCreateNew` accepts a path only
with the canonical name: `14.ContinuousLearning/Training/RepositoryOwnedDpoRandomStateFile.cs:427`
compares `Path.GetFileName(path)` with `BuildFileName(step)` and otherwise returns
`UNAVAILABLE`. Item 7 of the card demands that the RNG snapshot be written by **this same** native
writer into the file `after-sft.rng.json`. The demands are incompatible. The native check
was not weakened, the admission was not forged, a retry was not performed.

The refusal came after both updates and after the saving of `after-sft.bin` and
`after-sft.optimizer.bin`, therefore in `arm-result.json` the fields `dpoUpdates` and
`sftUpdates` equal zero: they are filled only when an arm is completed successfully.
This is a property of the recording of the report and not an absence of updates: the updates are confirmed
by the field `dpoMetrics` (optimizerStep 1) and by the measured price of the SFT.

## The conclusion: this is not a valid test of training

**The main thing.** There are no right tokens of the answer either before or after: 0 of 23 in all
the states. By the permanent rule of the owner of the project such a test is not considered
valid, therefore row 10 **has no measured training result**, and not
simply "the verdict is invalid". Shifts of the margin in thousandths prove nothing: neither
an acquisition of the lawful authority by the correcting DPO nor its destruction by a matching
outdated SFT. They must not be given as a finding.

The cause of the invalidity is in the recipe itself: four updates with a training rate of
1e-5 on the model rp01-csharp-small/v1 do not give a mastering, therefore the "before" is empty for certain.

**A valid answer is obtained by a separate instrument**,
[N63C-PROBE](../../N63C-PROBE/report.md): on a trained "before" (22 right tokens
of 23 instead of zero) a matching outdated supervised lesson turns over the lawful
preference T1 from +1.125295 to **−0.119724**, while the corrected source
keeps it at +1.115156 with an identical correcting DPO step. That is, the hypothesis
of the card is right, but it can be measured only on a trained state and not on
the four assigned updates.

**The assigned comparison of A and B is not established either:** arm B was not executed, of 36
scorings 18 are performed, of 4 updates 2.

**What remains a valid finding** is the mechanical refusal: the native writer
of the state of the random number generator accepts only the canonical name of the file, therefore item 7 of the card
cannot be fulfilled in the written form. This is a statement about the contract and not about the training, and it
is confirmed by the call stack.

The record in `required-changes.md` is added on the basis of the measurement of the instrument and not
of this partial run; the proposal of the transfer is in `candidate.md`.

The evidence is preserved completely and was not deleted: `A/arm-result.json`,
`A/checkpoints/dpo_policy_step_000001.bin` (sha256 `ef1169b8…`, 47 899 519 bytes),
`A/after-sft.bin`, `A/after-sft.optimizer.bin`, `runner-failure.txt`,
`../build.log`, `../cycle.log`, `../execution.claim`, `../dependency-manifest.json`.
The composition of the copy: 6 + 14 + 81 product sources plus the bridge of the experiment, the boundary of 27
ready assemblies is confirmed by the message `N63C boundary ok`.
