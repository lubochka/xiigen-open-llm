# RMS-MEAN-BACKWARD-01: an address instead of two arrays of coordinates: minus 860 160 bytes over four updates

The topic is the arithmetic of C#: the sign of an integer difference. The trained mechanism is a real native
Transformer with low-rank adapters on `q_proj`/`v_proj`, supervised training on the next
token and the AdamW optimizer. The common trained start was taken ready-made: zero new common lessons.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is the backward pass of an averaging inside a real
training (`Trainer.TrainSupervisedNextTokenStep` → the changed four arrays of the adapters →
the reading of the next token). The donor is qualified: 400 real updates, the row T1 is acquired.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the indicator is the allocations of managed memory for
four real updates. In time the result is negative and is shown next to it.

The raw data: [`result.json`](result.json), [`execution.json`](execution.json),
[`A/code-sign.json`](A/code-sign.json), [`B/code-sign.json`](B/code-sign.json),
the states of the arms `A/S1.*` and `B/S1.*`, the receipts of writing
[`A/artifact-write.json`](A/artifact-write.json), [`B/artifact-write.json`](B/artifact-write.json),
the manifest of 36 copies: [`../source-copy-manifest.json`](../source-copy-manifest.json),
the only difference: [`../one-factor.diff`](../one-factor.diff), the logs: [`../logs`](../logs).

## What was changed

In the normalisation of a row, first the mean of the squares over the last axis is computed. In the backward pass
the original code builds two temporary arrays of coordinates for **each** element of the gradient: one
by a decomposition of the flat number, the second as its copy with a zeroed last coordinate. Both are needed
only in order to get the address of the source.

But in an averaging over the last kept axis this address equals a simple integer division,
`srcFlat / axisSize`. Arm B takes it directly; the branch switches on only when the axis is really
the last one, the ranks match, the last size of the output equals one and all the previous sizes are equal.
In all other shapes the previous code works. The multiplier, the order of the multiplication, the accumulation of the gradient
and the numerical chain do not change.

In the assigned model two averagings have a backward pass: after the attention and in the final
normalisation. This gives **2 × 1 × 21 × 64 × 2 = 5 376** arrays per update and **21 504** over
four. The measured saving is **860 160 bytes**, that is, exactly 21 504 × 40 bytes: this is how much
an object `int[3]` takes in the runtime. The count and the measurement agreed to the byte.

## The trained before

| What is checked | Value |
|---|---|
| The donor | `h64-rms-row/v1`, the status `COMPLETE`, the producing card `RMS-ROW-REDUCE-01` |
| Real updates of the donor | 400 |
| Acquired | `T1` (one full one-token answer of two) |
| The optimizer step at the restoration | 400 |
| Fingerprints of the identifiers | matched the literals of the card: the topology `96829954…`, the adapters `5fd70f9b…` |
| Integrity of the 10 files of the donor | the length and the fingerprint of each are checked, there are no divergences |
| Snapshot of the weights of the donor | passed the typed check with an explicit topology of the adapters |
| Prompts of the donor | matched the panel of this card |
| New common lessons | 0 |

The restoration in both arms is complete: the transfer of the state of the optimizer is accepted, the reverse output gave the same
keys, shapes and moments at step 400; the state of the randomness is restored and compared in all
fields; the four trainable arrays are found by a match of the references, the frozen weights did not change.

## A0 → A1 and B0 → B1

| Row | Section | Reference | Answer before | Answer after | NLL before | NLL after | Rank before → after |
|---|---|---|---|---:|---:|---:|---|
| T1 | training | `+` | `+` right | `+` right | 1.347864 | 1.327626 | 1 → 1 |
| T2 | training | `-` | `+` wrong | `+` wrong | 2.428025 | 2.403050 | 2 → 2 |
| E1 | exam | `+` | `-` wrong | `-` wrong | 3.050160 | 3.049721 | 4 → 4 |
| E2 | exam | `-` | `-` right | `-` right | 2.547559 | 2.526272 | 1 → 1 |

There is one table because **both arms gave exactly these values**. 2 of 4 right before and 2 of 4 after in
both arms; the difference of the differences in accuracy and in NLL equals zero on each row.

The equivalence is bit for bit on all axes:

| What is compared | Result |
|---|---|
| Logits of the panel before the training | matched by the fingerprint on all four rows |
| Logits of the panel after the training | matched by the fingerprint on all four rows |
| Final weights | the summary fingerprint matched |
| Four values of the losses | the bits matched: 1.1465623 · 1.2090048 · 1.1422932 · 1.2038769 |
| State of the optimizer | matched completely, step 404 in both |
| Frozen weights | did not change in either arm |
| Finiteness of the values | all the values are finite in both arms |

## The price of TRAIN

Exactly four real updates are measured. The build, the restoration, the readings of the panel, the fingerprints and
the serialisation are outside the measured stretch.

| Reading | A (control) | B (edit) | Δ = B − A |
|---|---:|---:|---:|
| **Allocations of managed memory, bytes** | 13 642 496 | **12 782 336** | **−860 160** (0.937×) |
| Time, ms | 74.021 | 77.774 | **+3.753** |
| Processor time, ms | 78.125 | 78.125 | 0.000 |
| Garbage collections 0/1/2 | 2 / 0 / 0 | 2 / 0 / 0 | 0 / 0 / 0 |

The peak working memory of the process is 48 275 456 and 48 779 264 bytes; this is a separate context and not the price
of the training.

## Improvements and deteriorations

**The improvement.** The allocations of managed memory for four real updates fell by 860 160 bytes,
by 6.31 %. The value is not an estimate: it equals exactly the analytical count of the removed objects
(21 504 arrays of 40 bytes each). The training did not suffer by a single bit at that: all logits, losses, weights,
moments and the step matched.

**A deterioration in time.** The arm with the edit turned out to be 3.753 ms slower (74.021 → 77.774 ms).
This is one pair of runs in the fixed order A → B on one machine; the processor time of both
sides is identical (78.125 ms, exactly five ticks of the Windows clock of 15.625 ms), the number of garbage collections
is identical. I have no explanation of this difference, and I **do not claim** a speed-up in time: in
time the result is negative and is recorded so.

**Nothing is gained in quality.** The accuracy is 2 of 4 both before and after, in both arms. The edit
is a resource one; the card does not demand a growth of the accuracy either.

## Boundaries and the candidate

1. **The donor acquired one answer of two.** This does not exceed a constant mark (1 of 2) and does not
   prove a general law of the sign. For a conclusion about distinguishing two signs a result of 2 of 2 is needed;
   the executor has no right to increase the budget.
2. **Four updates did not switch anything.** The answers before and after match; only the
   NLL changed, in the fourth digit. What was measured is the price of the updates and not their usefulness.
3. **The examination repeats the training scheme.** A transfer to arbitrary arithmetic of C# is not proved.
4. **Three "different" families of donors turned out to be one and the same bytes.** The fingerprints
   `S0.weights.bin` and `S0.optimizer.bin` of `h64-rms-row`, `h64-causal-scores` and `h64-silu`
   match completely; only the declared name of the stream of randomness differs. This is expected with
   identical settings, seeds, data and a recipe of 400 updates and with zero dropout, but it
   means that a "family" here is a label and not separate learned bytes. The fact does not influence this
   experiment: the assigned donor is qualified and checked; but by itself it deserves a separate
   decision.
5. **One pair of runs.** There are no statements about a stable average time. The saving of the allocations
   is deterministic by construction and reproducible by a count; the difference in time is not.

The actual budget matched the assigned one: 8 optimizer updates, 8 forward training passes,
8 backward, 16 diagnostic forward; common further trainings, generations, DPO and external teachers: zero.
The whole run took 6.8 s with a limit of 600 s.

The environment: the development kit `dotnet` 10.0.302, the runtime `net9.0`, Python 3.14.7. The build gave
0 errors and 0 warnings. Of 36 pinned sources 35 are copied byte for byte; exactly
one is changed: `00.TensorCore/Core/TensorOps.cs`. The pinned core
`43e2337d68dad0e4ab8d7fbb0cea38406b592b61`. The snapshots of both arms are written and passed a typed
check: five artifacts per arm, all writes are successful. The pre-flight build of the node was made in
a temporary directory outside the repository, there was no training in it, the directory is deleted, its absence is checked
by a reading.

A measured improvement of a useful indicator is obtained, therefore a candidate is created:
[`candidate.md`](candidate.md). The product code did not change; the transfer is a separate decision of Luba.
