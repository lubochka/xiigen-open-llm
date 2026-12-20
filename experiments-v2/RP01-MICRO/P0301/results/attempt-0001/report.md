# P03-PRIMARY-01: does the backward pass really change the same small learner

The attempt: `attempt-0001`. The date of the run: 27 October 2026, 11:29:47–11:29:50.
`execution_status`: **TERMINAL_OK**. `learning_validity`: **VALID_FOR_NAMED_UNIT**.
`hypothesis_status`: **CONFIRMED_FOR_NAMED_UNIT**.

## The hypothesis in one paragraph

One single statement was checked: the backward pass is not a decoration of the training
step but the very place where the numbers of the small learner change. For this one and
the same training step was started twice from one and the same saved trained point.
In arm A exactly the backward pass is taken out of the step: the forward pass, the loss function, the clipping
of the gradient norm, the call of the optimizer and the learning rate remained the same, and all
the permitted gradients are filled with zeros before the step of the optimizer. In arm B a
real native training step of the product is performed. If the weights shifted after arm A, the
harness of the experiment is to blame, and such a run is unfit. If the weights shifted after arm B and the behaviour
of the model changed, the backward pass really does the work of the training.

## What was identical in the arms

| What | Value |
|---|---|
| Starting weights | the saved point `_shared-learned-starts/h64-rms-row/v1`, the fingerprint `8721dd57b1…` is confirmed before the first call of the model |
| Fingerprint of the restored model | `afc5e585a04d9473…`, identical in both arms |
| Moments of the optimizer and the step counter | zero in both arms (the saved step 400 was deliberately NOT loaded) |
| State of the generator of random numbers | restored from `S0.rng.json`, step number 400 |
| Training row | T1 `C# result sign: 9-4 =` → `+`, the bytes from the donor, 22 characters, 21 predicted positions |
| Learning rate | 0.001 constant, one and the same in both arms |
| Weight of the lesson, weight decay, clipping of the norm | 1, 0, 1 |
| Trainable / frozen arrays | 4 / 12 (q/v adapters, rank 4, alpha 8, dropout 0) |

The proof of the identity of the forward pass and of the loss: **the training loss in both arms
matched to the last digit: 1.1465623**. This is the check that exactly one factor
was different.

## The control of the harness

| Check | Result |
|---|---|
| Arm A left the fingerprint of the weights as before | **yes**, `afc5e585a04d9473…` = the start |
| Largest absolute shift of a weight in arm A | **0** (not one of the 896 numbers changed) |
| Fits into the tolerance (abs. 1e-5, rel. 1e-4) | yes |
| The unchanged separate copy of the original S0 was not spoiled | yes, `afc5e585a04d9473…` before and after |
| Moments of the optimizer of arm A after the step | all zero (the step counter 0 → 1, the moments remained zeros) |

The control is passed. The harness is fit: with zero moments, zero gradients and a zero
weight decay the call of the optimizer really does not move anything.

## The main numbers

### The shift of the named weights

| Named weight | Numbers | Changed in A | Changed in B | Largest shift in B |
|---|---|---|---|---|
| `lora.block_0000.q_proj.lora_a` | 256 | 0 | 256 | 1.000002e-3 |
| `lora.block_0000.q_proj.lora_b` | 256 | 0 | 256 | 1.000002e-3 |
| `lora.block_0000.v_proj.lora_a` | 256 | 0 | 256 | 1.000002e-3 |
| `lora.block_0000.v_proj.lora_b` | 128 | 0 | 128 | 1.000002e-3 |
| **Total** | **896** | **0** | **896** | — |

The fingerprint of the weights after arm A is `afc5e585a04d9473…` (the same as at the start). After
arm B it is `7060c91ac2aaf9ff…` (another one). The size of the shift is exactly equal to the learning rate:
this is the recognisable handwriting of AdamW at the first step with zero moments, where the correction equals
the rate multiplied by the sign of the gradient. That is, everything that had a nonzero
gradient shifted, and a gradient exists only because there was a backward pass.

### The loss of the training

| Arm | Loss at the step (on the weights BEFORE the update) | Loss at the position of the answer T1: before → after |
|---|---|---|
| A (without the backward pass) | 1.1465623 | 1.347864 → 1.347864 (shift 0) |
| B (a real backward pass) | 1.1465623 | 1.347864 → **1.117266** (shift −0.230598) |

An honest reservation: the "loss after" is not measured by a repeated training pass: the exact budget
of the passport permits exactly two training passes forward. Instead the loss at the position
of the answer is taken, computed by the same scoring pass of the panel that is included in the budget.

### The reading panel: 4 rows, an answer of one character each, a choice without randomness

The reference of the right answer is computed independently of the model: the literal sign of an ordinary
integer difference from the prompt itself; it matched both the bytes of the donor and the passport.
The reference was not passed into the generation.

The state of the start S0 (identical in both arms): right are **2 of 4**: T1 `+` is right,
T2 outputs `+` instead of `-`, E1 outputs `-` instead of `+`, E2 `-` is right.

| Row | Reference | A: before → after | B: before → after |
|---|---|---|---|
| T1 (training) | `+` | `+` → `+` right | `+` → `+` right |
| T2 (training) | `-` | `+` → `+` wrong | `+` → `+` wrong |
| E1 (examination) | `+` | `-` → `-` wrong | `-` → **an unreadable character**, wrong |
| E2 (examination) | `-` | `-` → `-` right | `-` → **an unreadable character**, wrong |
| **Right of 4** | | **2 → 2** | **2 → 1** |

| Row | logP(+) A before → after | logP(−) A before → after | logP(+) B before → after | logP(−) B before → after |
|---|---|---|---|---|
| T1 | −1.347864 → −1.347864 | −3.209100 → −3.209100 | −1.347864 → **−1.117266** | −3.209100 → −3.649653 |
| T2 | −2.229599 → −2.229599 | −2.428025 → −2.428025 | −2.229599 → −2.163572 | −2.428025 → −2.815772 |
| E1 | −3.050160 → −3.050160 | −2.571303 → −2.571303 | −3.050160 → −2.932496 | −2.571303 → −2.938609 |
| E2 | −2.933741 → −2.933741 | −2.547559 → −2.547559 | −2.933741 → −2.841917 | −2.547559 → −2.917466 |

In arm A all eight numbers matched to the last digit. In arm B all eight shifted.

### The benefit and the deteriorations next to each other, without averaging

| What is measured | Arm A | Arm B |
|---|---|---|
| Confidence in the right answer of the training row T1 | without a change | **an improvement by 0.2306** |
| Confidence in the right answer of T2 | without a change | a deterioration by 0.3877 |
| Confidence in the right answer of E1 | without a change | an improvement by 0.1177 |
| Confidence in the right answer of E2 | without a change | a deterioration by 0.3700 |
| Right answers of 4 | 2 → 2 | 2 → **1** (E2 is lost) |
| Retention of the training rows (of 2) | 1 → 1 | 1 → 1 |
| Examination (of 2) | 1 → 1 | 1 → **0** |

This is not a victory in the accuracy and is not passed off as one. One lesson on the row T1 shifted the model
towards this row (its loss fell) and along the way broke the answer to E2: after the step
the largest probability on the examination prompts was received by a byte that is
neither `+` nor `-` at all and is not readable as an independent character. This is a real regression,
and it is recorded next to the improvement and not hidden in an average.

### The time and the memory

| Indicator | Value |
|---|---|
| Build | 51 s (limit 600 s) |
| Run of the experiment | 1.92 s (limit 1200 s) |
| Processor time | 1.06 s |
| Peak of the working set | 58 531 840 bytes (about 55.8 MiB) |
| Training step of arm A | 14.85 ms |
| Training step of arm B | 145.97 ms (9.8 times longer: the price of the backward pass) |

### The budget: the plan and the fact matched

| What was counted | Plan | Fact |
|---|---|---|
| Calls of the optimizer | 2 | 2 |
| Training passes forward | 2 | 2 |
| Backward passes | 1 | 1 |
| Generations of one character each | 16 | 16 |
| Scoring passes | 16 | 16 |
| Characters presented in the training | — | 44 |
| Characters presented on the panel | — | 672 |

There is no divergence. The step counter of the optimizer in each arm grew exactly from 0 to 1.

## The conclusion in plain words

**Yes, the backward pass really changes the same small learner, and without it nothing
changes.** The two arms differed in exactly one thing: whether there was a backward pass or not. Everything
else (the starting weights, the forward pass, the loss function, the call of the optimizer, the learning
rate, the clipping of the norm, the zero weight decay) matched, and this is proved by the match
of the training loss to the last digit. The arm without the backward pass left all 896 numbers
untouched and output exactly the same answers with the same probabilities. The arm with the backward
pass shifted all 896 numbers, reduced the loss on the trained row and changed the answers.
A PASS mark, the name of the saved point or the grown step counter of the optimizer would not
prove anything here: the counter grew identically in both arms, and the weights changed only where
there was a backward pass.

## What is NOT checked and what is not proved

- **The correctness of the gradients was not checked.** The experiment showed that the backward pass changes
  the weights but did not check that it computes exactly the right derivatives. An independent control
  by finite differences would require additional forward passes beyond the exact budget
  of the passport and was not performed.
- **A generalisation is not proved.** One lesson, one row T1, one domain (the sign of an integer
  difference in C#), one model H64 with q/v adapters. The result is transferred neither to other domains nor to other
  models.
- **The historical 49/50 are neither confirmed nor refuted by this experiment**: there is no agreed
  lineage, and the passport directly forbids asserting this.
- **The exact number of the "unreadable" byte chosen by arm B on E1/E2 is not recorded.**
  The taking of the panel saves the text of the answer and not the number of the chosen character; at decoding
  a single byte above 0x7F turns into a replacement character. This is a limitation of the measurement and not
  a failure.
- **An improvement of the accuracy is not reached and is not claimed.** There is a measured improvement only
  on one axis, the confidence in the right answer of the trained row T1; by the number of right answers
  arm B got worse from 2 to 1.
- **This is not a continuation of step 400.** The moments of the optimizer and its counter are zeroed by the direct
  demand of the passport, otherwise the accumulated momentum would have let arm A move the weights without
  a new backward pass and the control would have stopped checking anything.

## The native path being analysed and the fingerprints of the sources

| Role | File and method | SHA256 fingerprint | Bytes |
|---|---|---|---|
| Native training step | `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep` | `3d82a7edd6afa6303e09f8a4cdd7a20abc05d457ac2dc33ea41b27aba761fb60` | 16 445 |
| Native backward pass | `04.TrainingLoop/Trainer.cs::BackwardLoss` (the same file) | the same | the same |
| Native step of the optimizer | `04.TrainingLoop/Optimizers/AdamW.cs::Step` | `d2df3110f6f88082fbea7b87fa55b4390f2ef1f6c63dcb84ed8f2ff5c03a2b38` | 14 030 |
| Patch of arm A | `P0301/src/A/NoBackwardAblationStep.cs` | `33ec44fda9028edc455c3d5abeb842a20d7bf2b1647caf788e882e6e1a47cf09` | 13 082 |

The fingerprints are pinned before the first call of the model. Arm A is an explicit experimental ablation
on the same dependencies, and neither an old version of the application nor the current behaviour of the product.
The product sources and the product tests were not changed.

## The candidate of a correction in the product

There is nothing to correct: the analysed native path behaved exactly as it must.
The backward pass is in place, it creates the gradients, the optimizer reacts to them, and without them,
with zero moments and a zero weight decay, the step of the optimizer correctly leaves
the weights at rest. This experiment gives rise to no proposals for `required-changes.md`.

The only remark concerns the harness of the measurement (not the product): it would be worth supplementing the taking
of the panel with the number of the chosen character and not only with its text; then the case with the unreadable
byte would be named by an exact number. This is a proposal for a future experiment and not an edit
of the product.

## The raw files of this attempt

All the paths are inside `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0301/results/attempt-0001/`:

| File | What is in it |
|---|---|
| `before.json` | the inventory of the inputs with the fingerprints, the fingerprints of the sources and of the patch, the state of the start, the moments and the counter of the optimizer, the state of the generator, the fingerprint of the reference copy, two takings of the panel on S0 |
| `arms.json` | both arms in full: the loss, the rate, the counter of the optimizer, the fingerprints of the weights before and after, the shift of each named weight, the result of the control |
| `after.json` | the final takings of the panel, the fingerprints of the named weights, the state of the optimizer and of the generator, the fingerprint of the unchanged copy of S0 |
| `metrics.json` | the summary indicators, the plan and the fact of the budget, the oracle of the benefit, the cost, the list of what was not checked |
| `status.json` | `execution_status`, `learning_validity`, `hypothesis_status`, the counters, the time |
| `build.log` | the full output of the build of the isolated host |
| `run.log` | the full output of the run with time marks |
| `report.md` | this report |

The exact command of a repeated entry:

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0301/Run-Experiment.ps1" -RunHost
```

A repeated start with an already saved `TERMINAL_OK` is not performed: the launcher reads
the acceptance document and exits with zero, so that an attempt that took place is not reissued.
