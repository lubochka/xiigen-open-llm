# ATTN-SOFTMAX-COPY-01: the extra copying pass is removed, but on this model the measurement does not tell it apart

The topic is the arithmetic of C#: the sign of an integer difference. The trained mechanism is a real native
Transformer with low-rank adapters on `q_proj`/`v_proj`, supervised training on the next
token and the AdamW optimizer. The common trained start was taken ready-made: zero new common lessons.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`, the unit: the normalization of the attention scores inside a real
training (`Trainer.TrainSupervisedNextTokenStep` → four changed arrays of the adapters → the reading of
the next token). The donor is qualified: 400 real updates, row T1 is acquired.
hypothesis_status: **`NOT_PROVEN_FOR_NAMED_METRIC`**: the removed work is real and counted, but not
a single measured resource resolves it on this model. The details and the numbers are below.

The raw data: [`result.json`](result.json), [`execution.json`](execution.json),
[`A/code-sign.json`](A/code-sign.json), [`B/code-sign.json`](B/code-sign.json),
the states of the arms `A/S1.*` and `B/S1.*`, the receipts of writing
[`A/artifact-write.json`](A/artifact-write.json), [`B/artifact-write.json`](B/artifact-write.json),
the manifest of 36 copies: [`../source-copy-manifest.json`](../source-copy-manifest.json),
the only difference: [`../one-factor.diff`](../one-factor.diff), the logs: [`../logs`](../logs).

## What was changed

The normalization of attention first copies the whole input into the output array and only then looks for the maximum and
computes the exponents, already over the copy. The copy is needed only as a working place: the input itself does not
change at that. The arm with the edit, when normalizing **over the last axis**, skips this preliminary
pass and reads the input directly where the maximum is sought and the exponent is computed. The output array
stays, the division by the sum, the output tensor and its backward pass do not change, the input is not mutated,
the result does not refer to it. For any other axis the former code works.

In the assigned model the tensor of attention scores has 4 × 21 × 21 = **1764 cells**. So many extra
pairs "a read and a write" are made by the original pass on one training forward pass; on four
updates of an arm these are 7056 pairs. This is an analytic count of the pass and not a measurement of time or memory.

## The trained before

| What is checked | Value |
|---|---|
| The donor | `h64-rms-row/v1`, the status `COMPLETE`, the producing card `RMS-ROW-REDUCE-01` |
| Real updates of the donor | 400 |
| Acquired | `T1` (one full one-token answer of two) |
| The optimizer step at the restoration | 400 |
| The identifiers, the integrity of 10 files, the snapshot of the weights | matched, checked, passed a typed check |
| New common lessons | 0 |

The restoration is full in both arms: the transfer of the optimizer state is accepted and compared at step 400,
the state of the randomness is restored and compared over all fields, the four trainable arrays are found by
reference identity, the frozen weights did not change.

## A0 → A1 and B0 → B1

| Row | Section | Reference | Answer before | Answer after | NLL before | NLL after | Rank |
|---|---|---|---|---|---:|---:|---|
| T1 | training | `+` | `+` right | `+` right | 1.347864 | 1.327626 | 1 → 1 |
| T2 | training | `-` | `+` wrong | `+` wrong | 2.428025 | 2.403050 | 2 → 2 |
| E1 | exam | `+` | `-` wrong | `-` wrong | 3.050160 | 3.049721 | 4 → 4 |
| E2 | exam | `-` | `-` right | `-` right | 2.547559 | 2.526272 | 1 → 1 |

There is one table because **both arms gave exactly these values**: 2 right of 4 before and after,
the difference of differences in accuracy and in NLL equals zero on every row.

The equivalence is bitwise on all axes: the logits of the panel before and after, the final weights, four values
of the loss (1.1465623 · 1.2090048 · 1.1422932 · 1.2038769), the optimizer state and step 404,
the frozen weights did not change, all values are finite. Important: in arm B the factor was switched on **also for
the reading after training**, and the logits still matched bitwise; this means that the forward pass is numerically
identical and not only the training one.

## The price of TRAIN

| Reading | A (control) | B (edit) | Δ = B − A |
|---|---:|---:|---:|
| Time, ms | 71.138 | 69.257 | −1.881 |
| Processor time, ms | 78.125 | 62.500 | −15.625 |
| Allocations of managed memory, bytes | 13 642 496 | 13 642 496 | **0** |
| Garbage collections 0/1/2 | 2 / 0 / 0 | 2 / 0 / 0 | 0 / 0 / 0 |

The peak working memory of the process is 48 508 928 and 48 353 280 bytes; a separate context and not the price
of training.

## Improvements and deteriorations

**The allocations did not change, and this was expected.** The card warns directly: only
the copying pass is removed, the output array itself stays. Zero is a confirmation and not a failure.

**The processor time must not be read as a gain of 15.6 ms.** The difference is exactly one tick of the Windows clock
(15.625 ms): five ticks against four on a window of about 70 ms. The counter is not able to resolve a difference
smaller than a tick, so this is a limit of the measurement and not a measured saving.

**The difference in time is smaller than the measurement's own noise.** −1.881 ms was observed. But the arm "control"
is unchanged code doing exactly the same work from the same donor, and in a neighbouring experiment of the same
day it gave 74.021 ms against 71.138 ms here: a spread of **2.883 ms** between two runs
of identical code. This spread is larger than the observed difference. Moreover, in the same neighbouring experiment
an edit that **provably** removes 21 504 objects turned out 3.753 ms
*slower* in time. That is, on this model the sign of the difference in time is not governed by the amount of removed
work.

**The conclusion on the hypothesis.** The removed work is real and counted (1764 extra pairs "a read and a write" per
training forward pass). But there is **no** measured useful improvement on this model: the allocations
are unchanged by construction, the processor time is not resolved by the counter, the difference in time lies
within the measurement's own noise. Therefore an improvement is not claimed and a candidate is not created.

**The quality did not change**: 2 right of 4 in both arms. The edit is about resources; the card does not
require a growth of accuracy either.

## Boundaries and the candidate

1. **There is no candidate.** A useful measured effect was not obtained, so `candidate.md` is not
   created and a record in the common list of possible edits is not added. This is an honest outcome directly
   permitted by the card.
2. **The donor acquired one answer of two.** This does not surpass a constant label and does not prove
   the general law of the sign; a conclusion about telling two signs apart needs a result of 2 of 2.
3. **The exam repeats the training scheme**: a transfer to arbitrary C# arithmetic is not proven.
4. **The equivalence is proven only for this synchronous experiment.** The removal of the copying pass
   moves the place where an early cancellation of the operation is possible. There is no parallel change of the input here, but
   the general equivalence with respect to cancellation in the product is **not proven** and must be checked separately
   if the edit is ever going to be transferred.
5. **A defect of the shell, honestly:** the last line of the shell prints the label of the previous experiment
   (`MB01_RUN_COMPLETE`) instead of its own. This is only the text of a message: it touches neither the ownership claim, nor
   the measured section, nor the saved numbers. The file is left exactly in the form in
   which it was executed so that the bytes match the run; a correction was not made retroactively.

The actual budget matched the assigned one: 8 optimizer updates, 8 forward training passes,
8 backward, 16 diagnostic forward ones; zero common continued trainings, generations, DPO runs and external teachers.
The whole run took 5.0 s with a limit of 600 s.

The environment: the development kit `dotnet` 10.0.302, the runtime `net9.0`, Python 3.14.7. The build gave
0 errors and 0 warnings. Of 36 pinned sources 35 are copied byte for byte; exactly
one is changed, `00.TensorCore/Core/TensorOps.cs`, and the edit is limited to the body of the normalization (the same lines
exist in another method higher in the file and were not touched). The pinned core is
`43e2337d68dad0e4ab8d7fbb0cea38406b592b61`. The snapshots of both arms are written and passed a typed
check: five artifacts per arm, all writes are successful. The pre-flight build of the node was made in
a temporary directory outside the repository, there was no training in it, the directory is deleted, its absence is checked
by a reading.
