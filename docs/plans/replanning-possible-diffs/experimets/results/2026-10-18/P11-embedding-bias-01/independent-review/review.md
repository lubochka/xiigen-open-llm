# P11.1 / P11.2: an independent check confirms the component result

18 October 2026. **REVIEW_ACCEPT_COMPONENT_ONLY.** Reviewer `/root/p86_independent_astra_review` confirms two separate component comparisons: the restoration of backward of Embedding and of Linear Bias inside the isolated harness. No fixes of the author's package are required for this narrow conclusion. The final acceptance comes after the personal check by the parent. Training, a production fix and the quality of RP01 are not proven by this.

The phase is an independent check of the allowed P11.1/.2, with one repetition of the ready harness and an own recomputation. Requested model/effort — `gpt-6-astra / ultra`; an independent runtime attestation of the model is not available. The author is `/root/p86_native_mask_experiment`; the reviewer did not write its harness. There is no nested delegation.

## The checked actions and the boundary of independence

Read in full: the card P11, preregistration, report, inputs, harness Program.cs/csproj/run.ps1 and source-caller-map. Checked: cases, controls, all coordinates, summary, freeze, provenance, command receipts and timing/memory. Of the current sources, Embedding, Linear, Parameter, Module, Tensor and the corresponding Add/Multiply/Sum/MatMul/Transpose were read; the addressed parts of Trainer, LlmModel, LoRA and the RP01 caller map. The previously loaded context of the methodology and of the chosen governance/skills was reused; a full repeated load of the big skills is not claimed.

**One independent repetition of the ready P11Harness.dll** was performed, exit 0, wall 435.2704 ms, without a build. All records are under `independent-review/rerun/`; the exact command, arguments and environment: [rerun-command-receipt.json](rerun-command-receipt.json), launcher: [rerun.cjs](rerun.cjs). The PowerShell policy did not change; the author's build/run script was not launched.

52 author files and 10 unique protected files of sources/builds did not change. 22 hashes of the author's manifest and 5 hashes of freeze matched. Six files of the repetition are bytewise equal to the author's: inputs, cases, controls, coordinates, summary, native-provenance. The original report is kept; its former "the independent review is not yet performed" describes the time before this check.

The independent JS recomputation [verify-evidence.cjs](verify-evidence.cjs) and [arithmetic-validation.json](arithmetic-validation.json) derived the expected derivatives from IDs/input/upstream, without reading the author's oracle to get the answer. This is not a second independently implemented native library; the repetition uses the same checked harness and DLL.

## Why B really computes the gradient

The current `Embedding.cs:38–54` copies the rows of Weight into a new Tensor without Children/BackwardFunc. `Linear.cs:64–85` copies Bias into a separate Tensor; the comment about accumulation through RegisterParameter does not implement backward: `Module.cs:18–19` only writes the parameter into the dictionary.

In the harness `Program.cs:82–92` B adds output→Weight and a callback that **reads output.Grad** and adds the values in the rows of the corresponding IDs. The oracle does not enter this callback. At IDs `[1,1,2]` the contributions of the first and second appearance of ID1 are added; the unused ID0/3 stay zero in the existing gradient Tensor.

For Bias `Program.cs:94–107` adds expanded-bias→Bias and a callback summing **expanded.Grad** over the positions. The guard checks the existing second child of Add, the shape and the values. The native `TensorOps.Add:55–64` already stores matmul and expanded-bias; its callback checks RequiresGrad at execution. B does not replace Add, MatMul, Transpose or their callbacks. The original expanded-bias had no callback; the added link does not duplicate the weight path. `Tensor.Backward:64–90` walks the graph by topology with a visited-set.

In each A/B a new layer; the values are fully overwritten by a fixed input; the leaf Grad before backward=null. Forward A/B is bytewise identical; the separate numerical A/B are identical too. Weight Linear `[5,-5]` / `[5,-5,-5,10]` matched between A/B exactly. Therefore on the chosen cases there are no signs of a replacement or of double counting of the weight path.

The limitation of B: Linear with a trainable Weight was checked. The variant "only Bias trainable, Weight frozen" is not in the panel; for it the existence of the Add graph is not proven by this harness. B stays an experimental link in the memory of the process, not a ready general fix of Linear.

## Numbers and controls

The panel is complete relative to the preregistration: **51 unique rows = 17 coordinates × 3 h**, all float32. Recomputed: representable perturbations, central differences, abs/rel errors, signs, null handling, pass flags and stability. The float fields of the JSON were first restored as Single; the arithmetic of the finite difference matches the expression of the harness. There are no divergences. The independent computation of the weighted forward differs from the raw Single loss by not more than `1.0952353477478027e-6` — a diagnostic estimate of rounding, not a replacement of the derivative tolerances.

| Parameter | Native A | B and the independent derivation | B max abs FD error | B within tolerance |
|---|---|---|---:|---:|
| Embedding Weight | Grad=null, unreachable | `[0,0,4,1,-2,4,0,0]` | 0.00023842164868570492 | 24/24 |
| Scalar Bias | Grad=null, unreachable | `[-1]` | 0.000044703392987566204 | 3/3 |
| Vector Bias | Grad=null, unreachable | `[-1,3]` | 0.00007450565497924 | 6/6 |
| Scalar Linear Weight | `[5,-5]` | the same | 0.00017881623651394563 | 6/6 |
| Vector Linear Weight | `[5,-5,-5,10]` | the same | 0.00035763247302789125 | 12/12 |

For the vector Weight the last value is above abs=3e-4, but it passes the preset **abs OR rel=5e-3**. All 17 coordinates are stable at the registered h=0.01/0.003/0.001. Null A is not replaced by a zero derivative; the absence of a comparable sign is not declared an agreement of signs.

All six control records agree: frozen Embedding and frozen Bias keep null; frozen-bias/biasless keep the weight gradients; direct-leaf autograd returns the real gradient of the set weighted scalar loss. The unused embedding coordinates are included in the finite differences. The frozen controls check flags/reachability/null; **there is no separate FD grid for the frozen leaf**; this is not a numerical failure, because autograd intentionally must not compute its gradient.

## Native provenance, applicability and resources

Before the measurements the guard over the six sources fired again: Embedding, Linear, Parameter, Module, Tensor, TensorOps. Portable PDB GUID/stamp/age is linked with the DLL; the document checksum is linked with the current bytes of the source; the hash of the loaded DLL matched. TensorCore SHA-256 `2d366af5850d81e71ccf2666c79a2f9299be8c59847df33824842cb64c439912`. Freeze matched by content and by local time precedes runtime; there is no external immutable attestation of the time. This is a check of the named files, not of the whole TensorCore/repository.

The caller map is confirmed by an addressed reading: Trainer chooses the RequiresGrad parameters and calls model.Forward; LlmModel calls Embedding. On the checked ContinuousLearning path LoRA is applied; `LoraApplicator.cs:475–476` freezes the base. The RP01 baseline with LoRA uses ApplySeeded. LlmModel lmHead, the attention projections and the FFN Linear are created with useBias:false. Therefore the defect of the trainable Embedding/Bias **is not established as a cause of the quality of the current RP01**. Another ordinary bias-training consumer is not established; there is no full SFT/consumer run.

Timing: single series of 1000 operations after 100 warmup. The author's A/B μs: embedding 3.3722/5.9272, scalar 7.3997/6.1750, vector 5.9923/6.5958; the reviewer's 2.3419/8.4034, 8.8585/8.7126, 9.3127/10.9272. The order A then B, the reflection of B and the incomplete work of the detached A do not allow passing off the numbers as a speed-up of full training. The raw managed allocation accounting is kept.

The author's RAM at the end/peak=39.015625 MiB; reviewer=38.890625 MiB. Only the harness process, the common lifetime of all cases; the isolated A/B peaks and the whole group of processes were not measured. Updates=0; model layers and Unit/Flow are not applicable — LlmModel/Unit/Flow were not created. One Module component per case/arm, active trainable scalars 8/3/6, frozen 0/2/4; the flags do not equal the actual reachability. GPU, tokenizer, optimizer, checkpoint and the subject accuracy were not used/not measured.

The review/raw/hash list is recorded and the daily README/execution-log are updated. Production, the former runs, datasets and weights did not change; builds, broad tests, training, inference of the model, git commit/push and the next subcases were not launched.

claim_scope: one independent review of two component comparisons P11.1/.2
evidence_scope: actual source/raw, one reviewer rerun, own derivatives and JSON/hash arithmetic
count_claimed: 1 independent review; 1 isolated reviewer harness invocation
independent_evidence_count: 1 reviewer packet; 51 coordinate-step observations, not 51 reviews
subagent_id_or_NONE: /root/p86_independent_astra_review
downgrade_needed: COMPONENT_ONLY; production fix, P11.4, full training and ordinary consumer quality are not proven
