# N62-R2: one softmax array per call of the backward pass instead of an array at each position

Domain: documentation of C# code. Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: A/B COMPLETED by the receipts; the historical binding of the exact B binary is incomplete (see below). Sources: [the passport card](../../../cards/N62-neural-update-costs.md#queue-r2), [the launch passport](study.json), [provenance](provenance.json), [input](train.jsonl), raw data [arm A](A/arm-result.json) and [arm B](B/arm-result.json), [the source manifest](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N62-R2/source-manifest.json).

## What was changed

One factor. The original method is `DpoTrainer.BackwardLogProbs` in `11.DPO/DpoTrainer.cs` (lines 1072–1121 at ref `62bcc8f`). In the original code `var expVals = new float[v]` stands inside the loop over the positions, that is, a new array is created at each active target position.

A is the full original copy. B: this single allocation is moved after the check `if (cnt <= 0f) return;` and the computation of `scale`, before the loop over the positions. The array stayed local to the call, therefore chosen and rejected each have their own; there is no common array for the two sides. Kept: the full overwriting of all `v` elements at each position, the order max/exp/sum/gradient, the masks, `cnt`, `scale`, the sign, the former allocation `logits.Grad` and the call `logits.Backward`. No static, no common array, no `ArrayPool` and no length cut were added. At `cnt = 0` the array is still not created.

The former q/v-LoRA adapter of rank 8 on all four blocks is trained, 16 trainable tensors.

## What it was checked on

The two lessons of the card verbatim, the order D-T1 → D-T2, batch 1, exactly two updates per arm. The input `train.jsonl`, 2 pairs, sha256 `abb353b3…` is the same as in N62-R1.

The initial state is the real saved B0 `rp01-csharp-small/v1` of step 1, weights `a65887cc…`, manifest `c5f4f7da…`, 55 tensors and 39 base ones; three canonical loads per arm. The build: the same three full experimental libraries of 101 files plus a thin executable on the boundary of 27 ready assemblies; the check after the reference resolution passed in all projects of both arms. External teachers, scorers, Evaluate and Generate: zero.

The actual material: prompt 91 tokens, 33 tokens per answer each, row length 124, vocabulary 629. So there are 33 active target positions per side, two calls of the backward pass per update.

The budget by the plan: one build per arm, 4 calls of `StepVector`. Actually the same. Beyond the budget, separately: the external process of the combined script broke off after two successful builds and **before** any training; the log was not completed; the arms were then launched by a separate run-only script — this was the first training attempt, not a repetition. The preparation script is tooling beyond the exact list of Host-root files.

## What came out

By the saved receipts both arms performed two updates each; the recorded hashes/metrics matched. This is a local observation, not a proof of the match of any training or of mastering the target. The report was refined; the raw and the launch did not change.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Policy hash, all 55 tensors | `2ba6bd6d…` | `7676e8b1…` | `2ba6bd6d…` | `7676e8b1…` | matched bytewise |
| Changed adapter tensors, of 16 | — | 16 | — | 16 | a real writing of the parameters |
| Changed base tensors, of 39 | — | 0 | — | 0 | the base is frozen bitwise |
| Reference hash | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | the reference did not change |
| DPO loss, steps 1 and 2 | — | 0.91264373 / 0.9189987 | — | 0.91264373 / 0.9189987 | matched |
| Preference margin, step 2 | — | −0.009629821 | — | −0.009629821 | matched and is still negative |
| Pair accuracy, step 2 | — | 0 | — | 0 | matched |

Readback in both arms: optimizer step 2, the optimizer bytes equal the live ones, the fresh weights equal the live ones, the RNG state is reopened.

The cost of two real updates:

| Reading and scope | A | B | B−A |
|---|---:|---:|---:|
| **Bytes allocated** | 3 764 947 024 | 3 764 634 696 | **−312 328 (−0.0083 %)** |
| Backward pass, where the edit lies, ms | 8 983.96 | 7 167.71 | −1 816.25 (−20.2 %) |
| Forward pass of the reference, ms | 8 815.75 | 8 136.25 | −679.50 (−7.7 %) |
| Forward pass of the policy, ms | 7 378.59 | 6 203.84 | −1 174.75 (−15.9 %) |
| `applyOptimizer`, ms | 2 153.55 | 1 498.39 | −655.16 (−30.4 %) |
| Total training time, ms | 40 459.81 | 34 658.27 | observation, causality not established |
| CPU time, ms | 34 593.75 | 30 546.88 | observation, causality not established |
| Peak working set of the process, bytes | 949 817 344 | 980 291 584 | **+30 474 240 — worse in B** |
| Generation 0 garbage collections | 188 | 189 | +1, a numeric worsening; significance unknown |
| Generation 1 garbage collections | 12 | 13 | +1, a numeric worsening; significance unknown |
| Generation 2 garbage collections | 9 | 10 | +1, a numeric worsening; significance unknown |

## The gains and the deteriorations

A decrease of allocated bytes by 312 328 (about 0.0083% of 3.76 GB) was measured: a local success of the recorded axis, with the custody limitation below. The source computation of 33 positions/v629/four BackwardLogProbs predicts the removal of 128 float arrays, 322 048 bytes of payload. This is an analytical expectation, not an allocation counter. The measured total difference is smaller by 9 720 bytes; the cause is not established. Payload is not the retained heap.

On this budget the recorded final hashes/metrics of A/B matched; 16 adapter tensors changed, the base was kept. The change of the weights itself does not prove a positive learning output; the values of two different lessons are not before/after of one target. A new TRAINv2 panel is absent in these saved raw and is not assigned retroactively.

A worsening: the peak working set of the process in B is higher by 30 474 240 bytes. This is a measure of the whole process, and its causality is not established either, but it must be shown: smaller allocations did not give a smaller peak.

## The limit of the conclusion and the candidate of a change

The data support a local match of the recorded state/metrics and a decrease of the total allocations. The source computation of 128 arrays and the measured −312 328 bytes are different evidence, not an exact equality or a universal proof of equivalence.

A gain in time is not proven, neither here nor in R1. The changed backward is shorter by 20.2%, the untouched applyOptimizer by 30.4%, the policy forward by 15.9%. With one process per arm and a fixed A→B the causality of these observations is not established. The measurements are kept without claiming a proven speed-up; additional launches are not assigned.

The quality of answers and long schedules were not measured. The process peak was measured: B is higher by 30 474 240 bytes; the causal influence of the edit on it is unknown. GC0/1/2 grew by one each, [188,12,9]→[189,13,10]. Do not repeat the saved R2 for the sake of a new panel or a causal conclusion.

**Binding of the source:** in study.json armTrainerASha256 and armTrainerBSha256 are identical: 09d03fc1…; they were computed before the separate edit of B. In the source-manifest of B a placeholder APPLIED_AFTER_FACTOR_EDIT is written. A static readback of the actual A/B texts found the single needed move of expVals (B SHA01824714…); the props/build/run chain separates Variant and outputs. This confirms the current text scheme, but does not restore the hash of the exact historical B binary. Raw/manifests are not rewritten, the binaries were not loaded, a repetition is not assigned. The history of the break of the external script and of the subsequent Run-Arms in the section above stays report-level: the available logs are not enough for a full proof of the boundary of the attempts. [Detailed evidence](../../../../2026-10-20-learning-results-new-gaps-evidence.md).

The candidate: DpoTrainer.BackwardLogProbs, one expVals per call, a separate chosen/rejected. Performance and universal equivalence are not proven; the binary custody is incomplete. The product did not change; the user decides the transfer.
