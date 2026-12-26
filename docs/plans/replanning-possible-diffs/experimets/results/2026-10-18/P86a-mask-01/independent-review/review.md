# The independent check of P86.a: the component result is confirmed

18 October 2026. **REVIEW_ACCEPT_COMPONENT_ONLY** is the preliminary decision of the independent reviewer `/root/p86_independent_astra_review`. The inconsistency of the derivative of the real legacy helper on artificially supplied fractional masks is confirmed. This is not the completion of the whole card P86.a, not a fix of the product and not a training result. The final acceptance belongs to the parent after its own check.

**The API boundary matters:** [DpoBatch.cs:16](C:/Projects/llm_mvp_core/11.DPO/Models/DpoBatch.cs#L16) documents the masks as 1 for a real token and 0 for padding. The legacy capture actually lets fractional values through, but a supported contract of fractional weights and an ordinary consumer passing them are not established by this. The result must not be declared a proven cause of the quality of RP01.

The author of the experiment is `/root/p86_native_mask_experiment`; the reviewer did not take part in writing its harness. For the check `gpt-6-astra / ultra` were requested; there is no independent attestation of the model that actually served. The phase is a check of the already performed P86.a: reading, one isolated repetition of the ready build and an arithmetic check. The ground is the user's direct instructions passed on by the parent about launching experiments, recording results and the work of Astra 6 ultra. There are no nested agents.

## What was read and really performed

Read in full: the card P86, `03-metrics-and-reporting.md`, preregistration, amendment, the author's report, inputs, `Program.cs`, csproj and run.ps1. Checked: the raw coordinates, summary, edges, capture, provenance, environment, time/memory and the receipts of both author attempts. Read: the corresponding sources of the methods `DpoTrainer`, the whole `DpoExactPairMaterial` and `DpoBatch`, the part of `Tensor.Backward(Tensor)`.

1. **One repetition of the already built harness**, without build. The command and arguments, time, exit 0, environment and hashes are kept in [rerun-command-receipt.json](rerun-command-receipt.json). The outputs are placed exclusively in `independent-review/rerun/`. The author's `run.ps1`, which builds the harness and overwrites fixed names, was not launched.
2. **One independent arithmetic analysis** of all original 216 rows: [verify-evidence.cjs](verify-evidence.cjs), [arithmetic-validation.json](arithmetic-validation.json). This is a check of the data of one experiment, and not 216 experiments or 216 independent reviews.
3. Before the repetition the hashes of 77 files of the author's package and of 11 unique protected files of sources/builds were kept. After the repetition there are no changes. All 31 records of the author's `artifact-sha256.json` matched. The original report is kept without an edit, therefore its phrase "no review yet" stays the historical state before this check; the current status is given here and in the daily index.

The initial attempt to launch the reviewer PowerShell wrapper was rejected by the execution policy **before calling the harness**. The error is kept in [wrapper-rejection.json](wrapper-rejection.json); this is not a second measuring launch. Then the DLL was launched directly from Node through [rerun.cjs](rerun.cjs). The Windows policy did not change.

## The native call and the origin of the build

In `Program.cs:19–22,128–139` A gets the real private methods `DpoTrainer` reflection, creates `PolicyLogProbGraph` and reads the gradient of the original logits Tensor. There is no substituted formula instead of A. `Tensor.cs:94–102` copies initialGradient and calls the backward functions of the graph; the artificial logits have no neural graph before LoRA. No policy/reference models are created and `Step` is not called.

`Program.cs:104–121` compares the GUID/stamp/age DLL debug entry with the portable PDB content ID, the checksum of the exact document with the source, then the hash of the really loaded DLL with the checked DLL. Checked: `DpoTrainer.cs`, `DpoExactPairMaterial.cs`, `DpoBatch.cs`, `Tensor.cs`; the guard runs before the derivatives. The repetition gave a bytewise identical [native-provenance.json](rerun/native-provenance.json), including the IL hashes of the methods. DPO DLL SHA-256: `0f9197d7786483e7b67d4a6518eba500a7efd758ed8c358ac2f082c98e563b1e`.

The author's Debug attempt is kept with exit 2 and the source/PDB mismatch before the measurements. The independent comparison shows: between the saved first harness and the current one only the reference paths changed `/Debug/net9.0` → `/Release/net9.0`; preregistration, inputs and run.ps1 are identical. Five hashes of the current freeze matched; its local time precedes the runtime receipt. These are consistent local records, not an external immutable attestation of the time.

## The formula and the recomputed result

The current [DpoTrainer.cs:1044–1068](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs#L1044) computes `S = sum(mask_i * log p_i) / sum(mask_i)`. Its backward on `1083–1115` divides the upstream by the **number of positive** masks and does not multiply by the value of the mask. The derivative of the weighted mean equals `(oneHot − softmax) * mask_i / sum(mask)`. Exactly this coefficient is computed by B. This is an analytical comparator, and not a fixed native implementation.

All 216 keys case/dtype/coordinate/h are unique: 108 native float32 and 108 of a separate float64 simulation. For each of the four masks and each dtype there are 9 coordinates × 3 steps. Recomputed: the actual float32 perturbations, `(ScorePlus − ScoreMinus)/(ThetaPlus − ThetaMinus)`, abs/rel errors, signs, pass flags and sweep stability. There are no divergences from raw/summary.

| Two target masks | Maximal abs error of native A | Maximal abs error of B against the native score | A within tolerance | B within tolerance |
|---|---:|---:|---:|---:|
| `[0.25,1]` | 0.15100765043883269 | 0.00005052446938885735 | 9/27 | 27/27 |
| `[0.75,1]` | 0.035969204947982114 | 0.000044132474317615245 | 9/27 | 27/27 |
| `[1,1]` | 0.00002527958759615534 | 0.00002527958759615534 | 27/27 | 27/27 |
| `[0,1]` | 0.000040807282462085315 | 0.000040807282462085315 | 27/27 | 27/27 |

For fractional A, 18 observations of the active coordinates do not pass: all 6 coordinates at each of the 3 h. Only the 9 observations of the unused row pass. There are no sign errors. All coordinates are stable by the registered criterion. The zero mask really gives exactly zero derivative of the excluded row.

B uses the weights 0.2/0.8 and 3/7–4/7 against A=0.5/0.5. The masks, logits and IDs are identical between A/B; upstream=1. Beta/reference are only context; they do not take part in the measured function. The input and tolerances were registered before the measurements: float32 abs=3e-4 or rel=5e-3; float64 abs=1e-8 or rel=1e-6. The reviewer did not change these criteria.

In addition, the formula of softmax and the weighted score was written independently in JS double, without using the author's B or backward to get the expected value. The maximal divergence of its derivative from the recorded B is `5.830073035451022e-8`, from the A formula `5.7322794511094344e-8`; the difference of the score is `1.2038399999081406e-7`. Separate reviewer bounds for comparing the rounding are written in the JSON; they do not replace the tolerances of the experiment. Float64 B has errors `1.28540511568076e-10` and `9.133885314760448e-11` for the two fractional masks, but this is a **simulation**, not a native double.

The repetition reproduced bytewise `inputs.json`, `coordinates.json`, `summary.json`, `edges.json`, `legacy-caller.json`, `native-provenance.json`. Independence here means another checker and an own recomputation, and not a second independently implemented native system.

## The empty-mask contract and RP01

All-zero and sequence length=1 returned score=0 and a finite zero gradient. This matches the explicit branches of the helper: `cnt > 0 ? sum/cnt : 0` and `if (cnt == 0) return`. The refusal desired in advance by the card was not obtained; B throws an exception at a zero sum. However there is no found promise of the public API to "necessarily refuse". The fields `expectedNativeRejection` and `desiredRejectionContractMet` express an experimental expectation, and not a proven violation of the current API. The result of the edge is a local zero/no-op; this is not a confirmation of the correctness of an undefined weighted mean.

`CaptureAndValidate` in [DpoExactPairMaterial.cs:107–112](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs#L107) returns the legacy snapshot without a check of the mask values. The native capture of fractional masks was repeated. Admission, mutation permit, execution profile and a full `Step` were not executed in this check. The original `Step:652–679` really links capture → admission/permit → forward → backward, which does not replace a check of the reachability through it.

The exact-v2 material creates masks of 0/1 (`DpoExactPairMaterial.cs:43–46,178–181`), checks non-empty response segments (`120–146`) and includes `sumTargets` (`DpoTrainer.cs:1002–1016`). `DpoExecutionProfile:134–147` requires the exact material/objective. Therefore the measured fractional legacy case must not be carried over to the current exact-v2 RP01. The user's RP01 consumer and its quality were not launched or checked by this review.

## Resources and the limit of acceptance

The author: 100 warmup + 1000 calls, 4.6841 ms, 4.6841 μs/call; the reviewer: 3.7432 ms, 3.7432 μs/call. This is a repetition of one process, including the creation of Tensor/graph, the native score and reflection. The difference in time between the two launches is not a speed-up of the product or an A/B comparison. The reviewer's command wall time is 285.3353 ms; there is no build.

RAM of the harness only: the author 39.35546875 → 41.60546875 MiB, peak 46.72265625 MiB; the reviewer 39.078125 → 41.33984375 MiB, peak 46.84375 MiB. The managed allocations in the timing loop of both launches are 2,832,040 bytes. The full relevant group of processes/the computer and independent A/B memory peaks were not measured. Therefore the mandatory common resource picture of the methodology stays incomplete; the author stated this honestly.

Updates=0; the subject accuracy, the training speed, the LoRA derivative, B0/optimizer/checkpoint and a change of the trainable model are absent. The neural layers and Unit/Flow are not applicable, because the model and these entities were not created. GPU is not called; VRAM is not applicable. B is not an executed fix of the native backward; P86.b was not performed.

For this limited check no fixes of the author's package are required. The next evidence boundary of P86 is a proven supported caller, a real LoRA coordinate and a separately assigned stage of training/consumer. This review does not replace them and does not by itself allow launching them.

Governance/skills: used the exact chosen fragments of AGENTS, CLAUDE and of seven skill/dictionary files named by the parent, the parent's context and the full RTK.md. A full repeated load of the big governance/skill files is not claimed. Broad tests/CI, production builds, inference/training, git commit/push, worktree, edits of the product/data/weights were not performed. A check of the other cards and an exhaustive check of the links were not done.

claim_scope: one independent review of the limited native logits result of P86.a
evidence_scope: the exact sources, the author's raw receipts, one separate rerun, independent JSON/hash arithmetic
count_claimed: 1 independent review; 1 reviewer harness rerun
independent_evidence_count: 1 reviewer packet; 216 rows are observations, not reviews
subagent_id_or_NONE: /root/p86_independent_astra_review
downgrade_needed: only COMPONENT_ONLY is accepted; the whole P86.a, P86.b, a supported fractional consumer and quality are not closed
