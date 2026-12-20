# E-SFT-MOMENT-CONTINUITY: the state of the optimizer between two lessons

The domain: the documentation of code. The executor is the default model of the session; a checker was not involved.

**execution_status: COMPLETED.** The only entry went through entirely with the code 0; the budget equals the assigned one; there are zero common updates.

**learning_validity: VALID_FOR_NAMED_UNIT.** Both lessons went through the real chain of the training; the start is restored exactly; the negative control is passed.

**hypothesis_status: SUPPORTED_IN_VALID_COMPARISON.** The transfer measurably preserves what was learned by the first lesson, the reset measurably destroys it.

| Passport | Value |
|---|---|
| Training unit | policy `rp01-csharp-small/v1`, adapters q/v, rank 8 |
| Training chain | `ProductionSupervisedTrainingStepExecutor` → `Trainer` → forward pass → cross entropy and backward pass → clipping of the norm → native AdamW(0.9; 0.95; 0; 1e−8) → check of finiteness |
| Common start | `h512-dt-joint/v1`, status COMPLETE, step 1000, 55 tensors (39 base ones), 16 bindings |
| Budget per arm | 2 updates, 2 passes forward and 2 backward, 4 diagnostic readings, 2 states of the assessment; per pair 32 paired assessments, 16 generations |
| Common updates and readings | 0 and 0 |
| Lessons | D-T1 and D-T2: one method signature with a reversed order of the subtraction, 125 tokens, 33 target positions; the examination D1–D4, the reference is not passed into the training and to the assessor |
| Raw data | `A/metrics.json`, `B/metrics.json`, `pair-summary.json`, the receipts of the assessments with a separate file for each assessment and generation, the checkpoints, the logs |
| Copy of the logic | `35.ExperimentsV2/Experiments/Rp01Micro/MC01`, 102 source files, 3 libraries, 27 assemblies as a binary boundary |

## What was changed

The only factor is the state of the optimizer at the boundary of the session; the symmetric part is identical and is taken out into the table. The answer mask, PAD and the cache of the reference scores are forbidden by the card and not included; the copies `Trainer.cs` are native byte for byte and equal to each other. The factor is implemented only in the bridge of the experiment, the libraries are not edited; the assessment is a word-for-word copy of the native one with the only edit of an address.

| Arm | Second lesson |
|---|---|
| Symmetrically, both | export of the state **before** the closing → saving of the full candidate and of the snapshot of the generator → opening of a fresh checked model → typed check of the artefact (rank 8, q_proj, v_proj) → loading → restoration of the same snapshot → a new trainer and a new AdamW with bindings from the new parameters |
| A, the control | the exported bytes are saved as a proof, the lesson goes on a clean optimizer |
| B, the change | the import is obliged to return true, the reverse export to match byte for byte, the step to be 1001; all three conditions are fulfilled; a fallback to a clean optimizer on a refusal is forbidden, the experiment would have stopped |

## The negative control is passed

| Comparison before the second lesson | A | B |
|---|---|---|
| Checksum of the full candidate | `6c9083592e4bd2c8…` | matched |
| Checksum of the snapshot of the generator | `805fb1e42cbc228a…` | matched |
| Training function of the first lesson | 0.00610363 | 0.00610363 |
| Training function of the second lesson before the step | 0.00610789 | 0.00610789 |
| Four margins of the examination | the state A0 | matched B0 |

## What came out

| Steps of the optimizer | Before the first | After the first | Before the second | After the second |
|---|---:|---:|---:|---:|
| A (reset) | 1000 | 1001 | **0** (0 records) | 1 |
| B (transfer) | 1000 | 1001 | **1001** (16 records) | 1002 |

| Change of the weights by the second lesson (53 248 values) | Norm of the difference | Maximum of one value |
|---|---:|---:|
| A (reset) | **0.22997** | 0.001000002 |
| B (transfer) | **0.01792** | 0.00064043 |

| Retention, teacher-forced at the positions of the answer | Before (both) | A after | B after |
|---|---:|---:|---:|
| D-T1, NLL of the answer | 0.0001560 | **0.0003115** (×2.00 worse) | **0.0001556** |
| D-T2, NLL of the answer | 0.0001604 | **0.0003124** (×1.95 worse) | **0.0001597** |
| Right tokens, exact answer, rank | 33/33, yes, 1 | 33/33, yes, 1 | 33/33, yes, 1 |

| Examination, normalised margin | A0 | A1 | Δ A | B0 | B1 | Δ B |
|---|---:|---:|---:|---:|---:|---:|
| D1 | 0,02023 | **−0,04153** | **−0,0618** | 0,02023 | 0,02803 | **+0,0078** |
| D2 | 0,27227 | 0,21567 | −0,0566 | 0,27227 | 0,27520 | +0,0029 |
| D3 | 0,15474 | 0,12552 | −0,0292 | 0,15474 | 0,16323 | +0,0085 |
| D4 | −0,20064 | −0,15271 | +0,0479 | −0,20064 | −0,19882 | +0,0018 |
| Right directions of 4 | 3 | **2** | −1 | 3 | **3** | 0 |
| Sum of the margins | 0.24660 | **0.14695** | −40.4% | 0.24660 | **0.26764** | +8.5% |

| Price and observations | A | B |
|---|---:|---:|
| Work with the state at the boundary, ms | 1.058 | 2.462 (a difference of 1.40) |
| File of the state of the optimizer, bytes | — | 426 788 (16 records) |
| Opening of a fresh model at the boundary, ms | 2 366.3 | 2 229.4 |
| Lessons, ms | 2 028.7 and 1 849.6 | 2 064.1 and 1 758.0 |
| Peak of the working set, bytes | 838 893 568 | 1 254 211 584 |
| Free generation, rows with "Returns the" of 16 | 0 | 0 |
| Calls of the optimizer in the assessment, external teachers and assessors | 0 | 0 |

The maximum of the change in arm A equals exactly the training rate of 0.001, the signature of the first step of Adam without a history: the shift is normalised by the current gradient itself, the step degenerates into "the sign of the gradient times the training rate" and overrides the first lesson. The transferred second moment damps the step 12.8 times.

## The gains and the deteriorations

A gain on two axes. Retention: the transfer keeps the NLL of both training rows at the level before the second lesson, the reset makes it twice as bad on **both**, including the row that arm A was teaching at that moment. The nearest skill: in B all four margins grow, in A three of four fall, D1 turns over, the right directions go 3 → 2.

The deteriorations of the transfer: 426 788 bytes and 1.40 ms per boundary are an obligatory price, without an export before the closing there is nothing to transfer; the peak memory is higher, one start, it is not claimed as a stable number.

Outside the factor: D4 is negative in all the states, a property of the start; the accuracy and the rank of the reference do not distinguish the arms, the destruction went into the probabilities and not into the chosen text.

## The limit of the conclusion and the candidate of a change

One A/B, a fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. What is proved on this root, carrier, training rate and pair of competing rows: the transfer preserves what was learned, the reset destroys it. What is not proved: another training rate, another number of lessons, lessons that do not compete, free generation, the stability of the time and the memory by one start, a transfer between topologies.

The candidate is in `candidate.md` next to it. The product code did not change, there were no new starts for the sake of the report.
