# GRAD-ACCUM-COPY-01: the external copy of the first contribution of the gradient is removed

The domain: the documentation of C#. The executor: the default model of the session (Claude Opus 5 in Claude Code).
The checker: a separate independent check was not performed; everything below is a self-check against the saved raw files.
The status: execution_status `COMPLETED`; learning_validity `VALID_FOR_NAMED_UNIT`; hypothesis_status `SUPPORTED_FOR_NAMED_METRIC` (the axis is the allocated bytes of one real preference update).

The source of the code: commit `883496bca18113bf37e0afe683c75b05a0075048`. The common trained start: the family `h512-postfix-one/v1`, `learning_qualified=true`, optimizerStep 1000, the acquired row `simulation-csharp-doc-f06-008`.
The raw files: `attempt-0001/A/metrics.json`, `attempt-0001/B/metrics.json`, `attempt-0001/A/state.before.json`, `attempt-0001/A/state.after.json`, `attempt-0001/B/state.before.json`, `attempt-0001/B/state.after.json`, `attempt-0001/comparison.json`, `attempt-0001/study.json`, `../source-copy-manifest.json`, `../preparation-notes.json`, `../../_shared-learned-starts/h512-postfix-one/v1/preparation.json`.

## What was changed

One branch of one method, `00.TensorCore/Core/TensorOps.cs::AccumulateGrad`, the case of the first arrival of the gradient.

- **Arm A** (the source): `target.Grad = new Tensor(gradToAdd.Data.ToArray(), gradToAdd.Shape);`: the array is copied by the external `ToArray`, then the constructor of the tensor copies it once more into the storage.
- **Arm B** (the factor): `target.Grad = new Tensor(gradToAdd.Data, gradToAdd.Shape);`: the external copy is removed, the protective copy of the constructor is kept.

The same are: the branch `+=`, the early exit `if (!target.RequiresGrad) return`, `Tensor`/`TensorStorage`, the shapes, the order of the graph traversal, the masks, the preference trainer, the model, the reference, the q/v-LoRA adapters, the optimizer, the random number generator and the publication. The trainable unit is the same Student q/v-LoRA as before (16 trainable tensors of the adapters, 53 248 values). The counter of the first arrivals of the gradient is added to the common copy of the core and is called identically in both arms; it only increases two static numbers.

## What it was checked on

One pinned simulation pair `simulation-csharp-doc-f06-008` (the postfix increment), the carrier is the checked `ChosenIds[0..121)`, 75 tokens of the request, 46 evaluated positions of the answer, the digest of the carrier `f7083c1c…`. The starting state of both arms is the common S0 after a one-time preparation; both sides received one and the same carrier and an independent frozen reference B0.

The actual expenses:

| Stage | updates | training forward | backward | readout forward |
|---|---:|---:|---:|---:|
| The one-time producer (paid separately) | 1000 | 1000 | 1000 | 2 |
| Arm A | 1 | 4 | 2 | 2 |
| Arm B | 1 | 4 | 2 | 2 |

Generations: 0, calls of external models: 0, common updates inside the consumer: 0.
The preparation: 2 281 350 ms, the loss 7.726629 → 0.0000188587, the answer of the row before the preparation is inexact, after it exact.

## What came out

| Indicator | A0 | A1 | B0 | B1 | ΔA / ΔB / difference |
|---|---:|---:|---:|---:|---|
| DIAG_TRAIN_PANEL: the average NLL of the target | 1.3250273e-05 | 1.3182895e-05 | 1.3250273e-05 | 1.3182895e-05 | −6.7378e-09 / −6.7378e-09 / 0 |
| DIAG_TRAIN_PANEL: the average rank of the right token | 1.0 | 1.0 | 1.0 | 1.0 | 0 / 0 / 0 |
| DIAG_TRAIN_PANEL: exact tokens of 46 | 46 | 46 | 46 | 46 | 0 / 0 / 0 |
| DIAG_TRAIN_PANEL: the whole answer is exact | yes | yes | yes | yes | no change |
| The named weights of the adapters (SHA-256 of the values) | `75a2e4e5bca0f70d…` | `ac1e9e5945d8b362…` | `75a2e4e5bca0f70d…` | `ac1e9e5945d8b362…` | matched bitwise |
| The file of the final weights (SHA-256, 47 899 519 B) | — | `8cbe9ccbbdbed652…` | — | `8cbe9ccbbdbed652…` | matched bitwise |
| The shift of the weights per transition, L2 / max | — | 0.00225587145855641 / 1.0013580e-05 | — | 0.00225587145855641 / 1.0013580e-05 | the difference is 0 |
| The step of the preference optimizer | 0 | 1 | 0 | 1 | the same |
| The price of the transition: bytes allocated | — | 1 847 691 280 | — | 1 761 735 608 | **−85 955 672 B (−4.652 %)** |
| The price of the transition: time, ms | — | 15 965.7 | — | 13 375.3 | −2 590.4 |
| The price of the transition: processor time, ms | — | 13 328.1 | — | 12 468.8 | −859.4 |
| Garbage collections Gen0 / Gen1 / Gen2 per arm | — | 110 / 10 / 4 | — | 114 / 14 / 8 | +4 / +4 / +4 (worse) |
| The retained heap right after the transition, B | — | 422 111 616 | — | 450 573 384 | +28 461 768 (worse) |
| The retained heap after a full collection, B | — | 99 599 592 | — | 99 601 152 | +1 560 |
| The peak of the working set of the process, B | — | 952 815 616 | — | 773 287 936 | −179 527 680 |
| First arrivals of the gradient per transition | — | 424 calls / 21 492 528 values | — | 424 calls / 21 492 528 values | the same |

`TRAIN_STEP_PRE_UPDATE` (StepVector returned it before the optimizer step, this is not A1/B1): the loss 1.9336709e-05, the reward of the chosen side 35.547302, of the rejected one 24.470661, the gap 11.076641, the accuracy 1, the same in both arms.
Post-update native DPO loss/margin: not measured (not assigned in the budget of the card).
The price of the panel separately: the reading before the transition 2041.5 ms / 326 797 736 B (A) and 2000.3 ms / 326 793 752 B (B); the reading after the transition 1428.0 ms / 326 788 736 B (A) and 1465.9 ms / 326 788 712 B (B). This price is not subtracted from the price of training and is not credited as a saving of the factor.
The inner segments of the transition, ms: the reference passes 4266.5 (A) against 3268.8 (B), the passes of the trained model 2911.8 against 2639.8, the backward passes 3102.9 against 2978.8, the optimizer step 767.2 against 646.8.

## The gains and the deteriorations

**The gain on the assigned axis.** One and the same real training transition allocated 85 955 672 bytes less in arm B (−4.652 % of 1 847 691 280). The removed quantity calculated from the trace is 85 970 112 bytes (4 bytes × 21 492 528 values over 424 reached first arrivals of the gradient); the measurement differs from the computation by 14 440 bytes, that is by 0.017 %. This is an agreement of a computation and a measurement and not a substitution of one for the other.

**The equivalence of the training is kept.** The weights of the adapters after the transition, the file of the final weights, the shift of the weights, the loss and the reward gap, the optimizer step and the whole panel DIAG_TRAIN matched; `allEqual=true` in `comparison.json`. The order of the gradient accumulation and the ownership of the array are not violated: the number of the reached first arrivals and the total length of the arrays are the same in the arms.

**The deteriorations next to it.** There are more garbage collections in arm B: Gen0 114 against 110, Gen1 14 against 10, Gen2 8 against 4. The retained managed heap right after the transition is higher by 28 461 768 bytes in arm B; after a forced full collection the difference converges to 1 560 bytes. That is, a smaller allocation does not mean a smaller retained memory at the same moment.

**The resource numbers of time are an observation of one cold launch per arm.** The time of the transition 15 965.7 against 13 375.3 ms and the processor time 13 328.1 against 12 468.8 ms are measured once each; causality on these axes is not established. The peak of the working set of the process (952.8 MB against 773.3 MB) refers to the whole process and not to the transition and is taken once too.

**Not measured:** a held-out sample, free generation, a stable throughput, the behaviour with other sequence lengths and with several updates in a row, video memory.

## The border and the candidate

The experiment isolates one branch of one method on one real preference update with a restored common start. It does not prove a gain on other shapes of the graph, on long sequences or on multi-step training and does not measure throughput. The source of a possible change of the product is only `00.TensorCore/Core/TensorOps.cs::AccumulateGrad`, the exact diff is recorded in `../source-copy-manifest.json` (the field `a_b_diff`) and in `candidate.md`. The product code was not changed in this experiment: the source was read from the pinned state. The transfer to the product is decided by Luba.
