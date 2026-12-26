# FIX-RRD — sum the last axis of RMSNorm without coordinate arrays

## What remains · reconciliation of 16 November

**The repair of the test is accepted, not the whole transfer.** R08 already uses the row sum and the restored RD01; in [the registry](01-registry.md#work-fix-rrd) the resource panel of the product is open. Commit `16bef83c321` removed the wrong expectations after the training. It did not measure the resource remainder and did not cover all the boundaries of the primitive test.

When the remainder is assigned, use the existing `RmsRowReductionLearningTests` and the donor `h64-rms-row/v1`, do not create a second harness and do not retrain the start to 400. Name the measured window of the ordinary SFT path; keep the independent checks of the sums and fallback. Do not repeat the four archived checks of the repair for the sake of the write-up. The original experiment already proved the saving of allocations 13 640 016 →12 984 816 B (−4.804%); TRAIN and EXAM stayed 1/2 →1/2. This is a resource success, not the mastering of the sign rule.

**How to read the lower sections.** The recipe of 22 October, the additions of 27–28 October and the old prompt of 02 November are kept as the history of the setup. Their commands to create future helpers, to carry out a new A/B pair and to reconcile the whole panel after the update are not a current order. The technical invariants of the operation are preserved; the new scope of work is set by the remainder of row R08 and [the minimal acceptance](03-test-and-execution-contract.md#minimal-transfer). [The reconciliation with the code and raw](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-test-batching-and-learned-expectations.md>).


**The repair of the test was accepted on 15 November.** In `16bef83c321` R08 stopped requiring the error of T2, the share 1/2, the bitwise trajectory of losses and the equality of the whole panel after the step. In the saved TRX the substitution of the right answer passed, the deliberate corruption of the content of a row was detected. The ordinary and the clean final runs passed. [The current test](<../../../../Tests/ExperimentFixes/RmsRowReductionLearningTests.cs>) · [The protocol](<../../../../artifacts/fbe/R08-RMS-ROW-REDUCE-UNPIN/attempt-0001/отчёт-по-русски.md>) · [The substitution of the right answer](<../../../../artifacts/fbe/R08-RMS-ROW-REDUCE-UNPIN/attempt-0001/tests/run-03-correct-answer-substitution.trx>) · [The corruption of the row](<../../../../artifacts/fbe/R08-RMS-ROW-REDUCE-UNPIN/attempt-0001/tests/run-02-mutation-row-content.trx>).

Even with a fixed start the reproducibility of the archived T2 does not make its error a contract of the summation. Distinguish the reconciliation of the original snapshot before the step from the inadmissible expectation of the former error after the update. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-INTEGRATION-02-test-batching.md#transfer-test-boundary>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r08>).

**A good example.** Keep the comparison of numbers on different rows and on the needed axis. If the card needs a confirmation of the training wiring, the result of one already existing step is enough. **A bad example.** To assign as obligatory the error of T2, the share 1/2 or a bitwise copy of the trajectory of losses. Leave the archived panels in the protocol of the original run. To call the comparison of the current answer with the whole panel in an ordinary check of the operation would mean to require the former T2 again.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R08](01-registry.md#work-fix-rrd). For the accepted part the boundary of applicability is kept. Open an extension of it only by a separate assignment. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-RRD the original data, doses, model, domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-RRD. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-RRD. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-RRD

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The priority correction R4:** [FU-01/67](67-transfer-repair-followup-audit-2026-10-27.md), [U1/68](68-transfer-repair-followup-plan-2026-10-27.md). Random H16/0→0 from `RestoredStateLearningQualificationTests` does not close RD01. What is needed is the existing `h64-rms-row/v1`, LoRA and optimizer400→404, the full keyed state/RNG A/B. Keep the Scalar/consumer checks: a wrong share of one row must be caught by an asymmetric upstream, not only by ones. The last update can damage a parameter without a change of the former losses, so the final state is compared with an independent arm/receipt, not only with a repeat of B. The snapshots are taken after the assigned steps, not after additional training. Fallback/keepDims stay separate boundaries, do not extend the fast path under the former success.

**Clarification of the execution, 27 October 2026.** The code was introduced in `416a64d7e0e`. A direct scalar sum is an independent primitive oracle, but it does not replace the restored four SFT updates and the comparison of the full state from RD01. Check the last axis with keepDims=true and the former fallback separately; do not widen the conditions of the accelerated branch under the same experiment ID. A loss of the gradient should be detected by an asymmetric upstream, not by ones alone.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Date: 22 October 2026, UTC. Status: **the plan of a candidate on the ground of a successful resource experiment; the product diff and the new tests are not carried out yet**. The ground is RMS-ROW-REDUCE-01 / RD01, not an assumption about a speed-up of normalization. The checked sources/evidence: [ebaf7760a36d43172bd88317ff469edfd09a615b](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). The queue and the next ID are determined by [the registry](01-registry.md), not by the number of this file.

**Decision:** add into the private `TensorOps.SumAlongAxis` a narrow path for the last axis with a kept dimension. A direct reading of the contiguous row replaces the computation/copying of coordinates for every summand. In the historical experiment four real native SFT updates from the restored learned S0 allocated **655 200 bytes less, −4.804%**, with the same losses, parameters and optimizer. The student kept one acquired TRAIN answer but did not master the sign rule: the quality 1/2 equals a simple constant baseline. It is exactly the expense of training that makes up the measured success; an improvement of accuracy is not claimed.

## 1. The experimental base and the limits of the conclusion

| Source at the pinned SHA | What follows from it |
|---|---|
| [RD01 report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/RD01/a001/results/report.md) | One factor, the resource gain and the limitation "the rule is not mastered" |
| [Raw A code-sign](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/RD01/a001/results/A/code-sign.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/RD01/a001/results/B/code-sign.json) | `train_cost`, `training_losses`, `training_panel_before/after`, EXAM, state hashes |
| [The historical host](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/RD01/a001/Program.cs) | The restoration of S0/AdamW/RNG, four calls of the native Trainer, the factor only inside the training interval |
| [h64-rms-row/v1 bundle](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/bundle.json) and [generation](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/generation.json) | COMPLETE, qualified acquisition T1, the finished producer400 and the exact configuration |

The historical base of the host is `66947785d1318f7cbbc88118f3156cdc75001e16`. The positive experiment used an isolated copy and an experiment switch; this plan moves it to the real product without such a switch. The existing [FIX-RMS / 30](30-broadcast-coordinate-allocation.md) concerns `MultiplyBroadcast`; it does not cover the private reduction `SumAlongAxis`. [FIX-ATS / 45](45-attention-transpose-strides.md) changes the attention transpose, not this reduction. The common weights of similar H64 families do not permit replacing the donor/RNG of this card.

| Metric | A | B | What is established |
|---|---:|---:|---|
| Allocated bytes of four SFT calls | 13 640 016 | 12 984 816 | −655 200, −4.804% |
| TRAIN correct before→after | 1/2→1/2 | 1/2→1/2 | The acquired T1 is preserved; T2 is wrong |
| EXAM correct before→after | 1/2→1/2 | 1/2→1/2 | E1 is wrong, E2 is right; not a proof of the rule |
| Optimizer step | 400→404 | 400→404 | Four real updates |
| Online losses of four calls | 1.1465623;1.2090048;1.1422932;1.2038769 | The same | The loss of each call before its update, not a post-update loss |
| Wall / CPU ms | 156.5045 /140.625 | 105.9158 /109.375 | One short observation, a causal speed-up is not established |
| GC0/1/2 | 2/1/0 | 2/1/0 | No change |
| Peak working set bytes | 41 893 888 | 42 139 648 | +245 760, the deterioration is kept on record |

After the training the declared trainable digest `37e94d41663ddd6a6df7c570c14ebb665d3b8b6fd4f947e22f2a6805ea387416` and optimizer digest `d48755488f778d1c841cdf93cdc447d4b7f1266c34223103b694d913b2cb80ff` match; the frozen state is unchanged. Raw contains a nonzero change of the trainable state and the imported optimizer400. These statements were checked from the saved JSON; a new native launch/a rehashing of the binaries was not carried out in this work.

For T1 the answer NLL1.3478641664→1.3276255042, rank1, the answer `+` is right; T2 NLL2.4280250332→2.4030496808, rank2, the model continues to answer `+` instead of `−`. EXAM shows the opposite constant tendency, not the learning of subtraction. The improvement of NLL is the same in A/B and is not an effect of RRD. **Any measured improvement of a useful reading counts as a success on this reading and profile; a growth of accuracy is not obligatory.** This resource success must not be turned into a statement that arithmetic has been learned or that the quality is above the constant baseline.

## 2. The exact recipient and the mathematical proof

The recipient is [00.TensorCore/Core/TensorOps.cs:1020–1048, SumAlongAxis](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/TensorOps.cs#L1020-L1048). It is called by [Mean:532–585](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/TensorOps.cs#L532-L585). The native [RmsNorm.Forward:29–40](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/Layers/RmsNorm.cs#L29-L40) uses `Mean(squared, axis:-1, keepDims:true)`. This path is inside `LlmModel.Forward` of the real [Trainer.TrainSupervisedNextTokenStep:67–137](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/04.TrainingLoop/Trainer.cs#L67-L137) before CE/backward/AdamW.

The narrow product diff: at the start of the private SumAlongAxis add the guard:

~~~csharp
axis == srcShape.Rank - 1
    && srcShape.Rank == dstShape.Rank
    && dstShape.Dimensions[axis] == 1
~~~

Inside it there is one loop over `dstFlat`, `axisSize = srcShape.Dimensions[axis]`, `start = dstFlat * axisSize`; scalar `float sum = 0f`, the loop `k=0..axisSize-1` and `sum += src[start + k]`. At the start of every row keep `ThrowIfCancellationRequested()`, inside the loop keep the former guard `(k & 4095) == 0`. Write `dst[dstFlat] = sum`, after all rows return control. The whole original general branch below stays unchanged.

Do not change `Mean`/the normalization of a negative axis, the division by the size of the axis, `BroadcastGradAlongAxis`, the epsilon of RMSNorm, the float type, the order of addition, the Tensor constructor and the shape contract. Do not apply SIMD/parallel reduction or re-association: that is already another numeric factor. Do not carry this branch over to a middle axis or to keepDims=false without a new proof/experiment. If another TensorOps candidate was accepted earlier, it must be identical in A/B; it is forbidden to switch on several optimizations unnoticed.

For the row-major shape `[d₀,…,dₖ₋₁,w]` and a kept last axis of size 1 the index of the output row r sets the elements:

\[
\operatorname{FlatIndex}(i_0,\dots,i_{k-1},j)=r\,w+j,
\qquad
\mu_r=\frac{1}{w}\sum_{j=0}^{w-1}x_{rw+j}.
\]

Both branches read the same elements in the order j=0,1,…,w−1, start with `0f` and perform the same FP32 additions; the original `Mean` then performs the same division. Therefore only the intermediate integer coordinates change. The derivative `∂μᵣ/∂xᵣⱼ=1/w` stays the same; the existing backward does not change. For RMSNorm `r=(mean(x²)+ε)^(−1/2)` and `y=γ⊙x r`, an unchanged mean and an unchanged subsequent graph mean that y and its derivatives are unchanged with the same inputs. This is a conclusion for the given scalar code, not a statement about any implementation of RMSNorm.

The general rule of carrying a gradient through a composition is given by [Proposition 9.4](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#proposition-9-4). The exact row-major addressing and the preservation of the FP32 order are proven above independently; the LayerNorm formulas from the book do not replace the RMSNorm of the native code and do not justify the measured resource percentage.

In the profile of the experiment, hidden64/21 input positions/1 layer+final norm: three norms per forward, 21 rows per norm. The old path creates one coordinate and 64 copies of it for every row; in the observed 64-bit runtime an array of 3int takes 40 bytes. For 4updates the estimate of the removal, `3 × 21 × (1 + 64) × 40 × 4 = 655 200` bytes, matches the raw delta exactly. Such a check of the mechanism strengthens the priority of the plan, but it does not turn the size of an object of another runtime into a promised constant coefficient.

**The known limit of the check of the current code:** `BroadcastGradAlongAxis` keeps the full-rank `dstIdx` even for a reduced-rank output keepDims=false. According to the source files this is a separate backward risk; there is no executed failure here, and no successful experiment of correcting it is presented. Therefore the fallback keepDims=false is checked below on forward, and the gradient contracts are for keepDims=true, including the unchanged middle axis. RRD does not assign an extension/a mending of this separate mechanism and does not mask former errors by a change of expected.

## 3. Restore h64-rms-row/v1, do not train a new start

The planned common files of this card: `Tests/ExperimentFixes/RmsRowStateFixture.cs` and `Tests/Fixtures/ExperimentFixes/v1/RmsRowReduce01/manifest.json`. They contain only native loader/data/receipt plumbing, without a copy of TensorOps/Trainer. The only donor is `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/`; producer400 is already finished. Neither an "almost the same" H64 checkpoint nor new training until the first right answer is assigned.

| Donor file | SHA-256 | Bytes |
|---|---|---:|
| S0.weights.bin | `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec` | 320 620 |
| S0.optimizer.bin | `539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0` | 7 384 |
| S0.rng.json | `f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc` | 761 |
| preparation.json | `1515ff51ee2c13c25ff1f7910207d92c2df3d63637adb9fe60b71055aa3c8a6e` | 24 586 |
| generation.json | `1ccf772ac2a8802b5bcf0ed9beebb99cffbd27127898bc4f81ea181a8ea82d2c` | 850 |
| tokenizer.json | `65fbb5934ce9a9e997250d6c625408acb841fb20cb271977d328c21fd87de68a` | 819 |
| data.source.jsonl | `5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514` | 121 |
| data.material.json | `0f20c602f16eb23e2ec3c5171068b04adf5178402ef951c5f34b8693f24d6f56` | 1 928 |

First check the actual bytes and bundle COMPLETE/learning_qualified/acquired_ids=[T1]. An LFS pointer instead of the bin, an absent payload or a mismatch of the SHA is a concrete setup defect before Forward, without an attempt to select another model. Do not copy the large donor files once for every test; the manifest refers to the common immutable bundle.

The restoration through the native API, in an explicit order:

1. `Initializers.UseDeterministicSeed(62001UL)` → `new LlmModel`: V256/C64/H64/L1/Q4/KV2/FF176/RoPE10000/RMS ε1e−5. `LoraApplicator.ApplySeeded`: q_proj/v_proj,rank4,alpha8,dropout0,seed62002,stream **`rms-row-reduce-probe-v1`**.
2. `model.LoadCheckpoint(S0.weights.bin)`. Compose `AdamWParameterBinding` only for the actually attached q/v adapter parameters by reference identity, get the keys through `GetCheckpointParameterEntries`, sort them with `StringComparer.Ordinal`. Do not take all parameters/do not change the order.
3. Create the native `AdamW(beta1:0.9f,beta2:0.95f,weightDecay:0f,eps:1e-8f)`. `AdamWPortableState.FromBytes` → `TryImportPortableState(bindings, portable)`; a refusal is an error, not a start with zero moments. Require `portable.Step==400` and a full import of moments/keys.
4. RestoreRandomState with the native `LlmModelRandomStateIdentity`: SHA256 of the UTF-8 literal `RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj` and SHA256 of the literal `RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1`. Do not put in the stream of the attention/SILU family and do not rename the identity.
5. Create the native `Trainer` with BatchSize1/SeqLen64/Warmup0/TotalSteps404/MaxLr=MinLr0.001/GradClipNorm1/GradAccumSteps1/WeightDecay0. Its new local scheduler is admissible here because the LR is constant; this is not a permission to reset the scheduler in experiments with warmup/decay. AdamW continues **400→404**.

### The assigned set without a mixture of topics

The topic is **programming**, the profile is C#/the sign of integer subtraction; the historical domain key `programming-language-csharp` is kept as provenance. This is not the training of a router, of translation or of a separate topic "mathematics".

| Section / ID | Exact prompt | Gold |
|---|---|---|
| TRAIN T1 | `C# result sign: 9-4 =` | `+` |
| TRAIN T2 | `C# result sign: 4-9 =` | `-` |
| EXAM E1 | `C# result sign: 8-3 =` | `+` |
| EXAM E2 | `C# result sign: 3-8 =` | `-` |

Tokenization is UTF-8 byte IDs0..255, without BPE fit/Encode, BOM/BOS/EOS, a newline or a space between the prompt and the answer. Each TRAIN sequence is 22bytes,21shifted next-token targets. Keep the **full-sequence SFT** of the experiment, do not introduce a response-mask at the same time. The order of the four calls is T1,T2,T1,T2, weight1. EXAM does not take part in the training and does not change the schedule. The answers `+`/`-` are derived from the independent gold set, not from the answer of the baseline or of the changed SumAlongAxis.

## 4. The native training test and the limited budget

The planned file is `Tests/ExperimentFixes/RmsRowReductionLearningTests.cs`, namespace `LlmFromScratch.Tests.ExperimentFixes`, one Fact **`RestoredSft_PreservesLearningState`**. It restores the assigned S0, takes 4readouts before (T1,T2,E1,E2), does 4native `TrainSupervisedNextTokenStep`, takes the same 4readouts after. There is no automatic increase of steps up to 2/2, no new producer and no change of the dataset.

The qualification requires retained acquired T1, correct TRAIN before≥1/2 and after≥1/2, the recorded wrong T2, real optimizer400→404, a nonzero change of adapter parameters and unchanged frozen parameters. All 4raw predictions/logits, gold NLL/rank, losses4, named trainable arrays and portable optimizer/RNG are saved. A/B are compared by values, not only by the summary PASS. The historical digests serve as provenance; fresh A/B must match each other on one runtime, and must not be adjusted to the old serialized binary hash.

In the historical host the factor was switched off on the before/after readouts and switched on only in training B. In the native transfer the B code acts **on the diagnostic forward too**; an experiment flag is not added. Therefore the new native contract additionally requires A/B parity before and after, which checks a wider real path. This differs explicitly from the scheme of the historical host, without attributing to the historical experiment a check that was not performed.

The main resource envelope is exactly 4synchronous TrainSupervisedNextTokenStep in one test thread, including the regular CE/backward/clipping/AdamW. Outside it are restore,8readouts, hashing, exports, JSON/report. The primary allocation is `GC.GetAllocatedBytesForCurrentThread`, as in the historical scalar host; a process-wide total can also be taken on the same boundaries, but the fields must not be mixed. Wall/CPU/GC/peak are saved next to it. After the window the native state is exported without an additional forward.

**Per arm:**4SFTupdates,4training forwards,4backward,8diagnostic forwards,4optimizer applications. **For A+B:**8updates,8training forwards,8backward,16diagnostic forwards. DPO/producer/Generate/external0. The reuse of a receipt for the report costs 0training; the contract tests and the existing tiny tests below do not perform learner/optimizer updates.

The Learning/readout budget ends after this pair. One useful improvement is a measured success on its axis; the absence of a resource advantage in the new native B means "not reproduced at the transfer", not a permission to repeat until a successful number. Semantic parity is obligatory for this exact factor; an improvement of allocation does not justify damage to the learned state. The timing of one pair does not turn into a flaky speed-up CI-threshold.

## 5. Contract tests and the current tests that are kept

The planned `Tests/ExperimentFixes/RmsRowReductionContractTests.cs` contains **six Facts**, each calls the native `TensorOps.Mean`. They protect exactly the assigned training operation, they are not considered independent proofs of training.

| New Fact | Input / oracle |
|---|---|
| `LastAxisNegativeIndex_PreservesValuesAndGradients` | X[2,2,3]=1..12,axis−1,keepDims=true,requiresGrad=true. Shape[2,2,1],means[2,5,8,11]. Upstream[1,2,3,4] → every triple of dX equals the corresponding upstream/3 |
| `LastAxisWithoutKeepDims_PreservesForwardFallback` | The same values,axis2,keepDims=false,requiresGrad=false. Shape[2,2],means[2,5,8,11]; the backward of this unchanged branch is not assigned |
| `MiddleAxisKeepDims_PreservesValuesAndGradients` | X[2,2,3]=1..12,axis1,keepDims=true. Shape[2,1,3],means[2.5,3.5,4.5,8.5,9.5,10.5]. Upstream[1..6] → each of the two original rows of the batch gets the corresponding vector upstream/2 |
| `FirstAxisWithoutKeepDims_PreservesForwardFallback` | X[2,2,3]=1..12,axis0,keepDims=false,requiresGrad=false. Shape[2,3],means[4,5,6,7,8,9] |
| `LeftToRightRounding_IsPreserved` | X[1,1,4]=[16777216,1,−16777216,1],axis−1,keepDims=true. Scalar FP32 sum1,mean0.25 (bitwise),upstream8→dX=[2,2,2,2]. Tree/SIMD re-association is not permitted by this |
| `PreCancelledLastAxis_Throws` | X[1,1,4097], a token cancelled in advance,axis−1,keepDims=true. OperationCanceledException, not a completed reduction |

Do not create a test that simply calls the new private loop and computes expected with a copy of it. The oracles in the table are independent, gradient1/w is derived mathematically. The integer results of forward are compared exactly; dX at 1/3 is compared with the same fixed analytical scale, without a comparison with the changed method. The contract cases use native tensors, not the historical copied TensorOps.

**Five existing tests**, without a change of assertions/tolerances:

| Full name after `LlmFromScratch.Tests.` | Reason to keep |
|---|---|
| `TensorCoreTests.Mean_AlongLastAxis_ReducesDimension` | The current last-axis expected[2,3] |
| `TransformerModelTests.RmsNorm_ZeroInput_DoesNotThrow` | The behaviour of a zero input and epsilon |
| `TransformerModelTests.RmsNorm_NormalisesEachVector_ApproximatelyToUnitRms` | The semantics of the native RmsNorm |
| `LoraTests.RmsNorm_BackwardMatchesReferenceForInputAndGamma` | Input/gamma backward, analytic/finite-difference oracle |
| `LoraTests.LoraAttention_AllProjectionBGradientsMatchFiniteDifferenceThroughFinalNorm` | The link of the adapters being updated with the final norm |

The sources: [TensorCoreTests](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TensorCoreTests.cs#L202-L216), [TransformerModelTests](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TransformerModelTests.cs#L35-L81), [LoraTests](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/LoraTests.cs#L795-L920). The present documentary check **did not launch these tests and did not establish fresh failures**. If A is green/B is red, mend the guard/start/the order/cancellation of the assigned reduction; it is forbidden to change expected to actual or to widen the tolerance. If A is already red, record the ID/stack and the exact classification under 03; do not start a broad solution repair.

The existing filter is an OR of five full FQN through `FullyQualifiedName=`. The contracts filter is `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.RmsRowReductionContractTests.`; the learning filter is `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.RmsRowReductionLearningTests.RestoredSft_PreservesLearningState`. Discovery **5existing+6contracts+1learning=12 cases** per arm; a mismatch is a setup error. The only common build prerequisite is [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite), the same in A/B, without deleting other failing tests.

## 6. One canonical checkout, native A/B and the report

Contract [03§9](03-test-and-execution-contract.md#native-ab-transfer) applies with PlanId **FIX-RRD**. The future helpers `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and `Compare-NativeAB.ps1` **are not implemented yet**. First create them and the given tests/helper/small fixture in a common harness commit with an unchanged product A. `$baselineCommit` is the actual SHA of this commit. Canonical root `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`; there are no other checkouts, test assembly copies, worktrees and branch switches.

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-RRD -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

Only after terminal A, outside the runner, bring in the assigned last-axis branch of SumAlongAxis, review/commit → `$candidateCommit`:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-RRD -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

A stage on the same root does one `dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -t:Rebuild`, one discovery of 12cases and three separate `dotnet test -c Release --no-build` processes: **existing → contracts → learning**. In total 2Rebuild/2discovery/6test processes; only learning performs 4updates. B checks that A is an ancestor of B, the exact product diff of one method, the unchanged tests/helper/fixtures/csproj and runtime/ISA. Before the model calls save the native TensorCore/TransformerModel/TrainingLoop assembly Location/SHA/MVID; a loaded A DLL in B is a separate build defect.

Output `artifacts/fbe/FIX-RRD/attempt-0001/`. CreateNew `intent.json` before the work; B separately does CreateNew `candidate-binding.json` with the candidate SHA and the digest of the A intent. Subpaths `baseline/A`, `after/B`, `contracts/A`, `contracts/B`, `learning/A`, `learning/B`; every process has its own ownership/status/TRX/stdout. Learning receipts: exact inputs/donor hashes, `native-assemblies.json`, `before.json`, `after.json`, `losses.json`, `train-cost.json`, named state arrays, portable optimizer/RNG, completed/not_reached counters. Report/comparison read the saved receipts; `report.md` and `report-for-user.md` are in Russian, without Train/Forward.

Build watchdog15min/stage, learning and the other test processes5min/process; this is a deadline, not additional steps. An already completed stage is used as ready evidence; a live owner is waited for; an unknown/unfinished owner is a named defect. Do not delete output, do not change past raw, do not choose attempt-0002 automatically. After an error in saving the report only the reading of the former raw to correct the formatter is admitted, without new training.

## 7. The link with E2E and the area of action

The optimization applies to a learner with a row-major last-axis Mean, not to a topic as such. C# is the measured profile; for another hidden size/number of layers/sequence length the expense will change. The proof of numeric equivalence applies with the same guard; the resource percentage and the training of a new domain must not be carried over without an experiment. AST/the order of sentences/KNN are not changed by this card.

[FIX-E2E](20-prompt-domain-e2e.md) can, after the candidate is accepted, use the new native TensorCore in the already assigned chosen learner. Router state and teacher authority stay separate from the H64 learned state; the `C# result sign` S0 must not be passed off as a router fixture. The existing E2E plan answers for prompt→the right domain→recipient→answer, and this card answers for the price of a real SFT-update inside the chosen learner. There is no new router training or E2E run beyond the assigned RRD budget.

## 8. The historical prompt of the original transfer

Do not send the next block as a new task: it precedes the implemented code and the repair `16bef83c321`. The current entry is "What remains" at the start of the card; the archived budget is not assigned again.

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/44-rms-row-reduce.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Carry out only the separately assigned FIX-RRD; now this is a documentary plan.
The default model of the current session; the Russian report.md and report-for-user.md under
artifacts/fbe/FIX-RRD/attempt-0001/. Read AGENTS/CLAUDE,02/03 and this card.
Skills: docs/skills/architect-behavior-classifier-SKILL.md,
trainable-architecture-decision-SKILL.md,phase-planning-SKILL.md,
plan-review-SKILL.md,code-examination-SKILL.md,test-integrity-SKILL.md,
experiment-design-SKILL.md,prompt-patch-authoring-SKILL.md,
human-communication-GLOSSARY.md; the other mandatory roles are listed in 03§4.
One factor: contiguous scalar last-axis SumAlongAxis with same-rank keepDims.
Do not change Mean/backward/epsilon/float-order and do not mend the separate keepDims=false risk.
The existing h64-rms-row/v1,full weights+AdamW400+RNG;0bootstrap.
T1,T2,T1,T2;four SFT updates per arm,eight diagnostics;the exact data/config are above.
A before the product edit,B after,one canonical root; no copied native assemblies.
Any measured useful gain is a success on its axis/profile,accuracy does not have to grow.
Do not call 1/2 a mastered rule;show the constant baseline and all regressions.
One process/handle; wait for the terminal with the regular wait-tools in the same turn,
in portions of ≤60 seconds. Do not end the round instead of waiting;no blind polling,
no duplicate watcher loops,no automatic repeats and no new fit for the sake of writing up the report.
STOP/NEXT immediately stops the former ID: it is forbidden to finish writing its report,
tests,commit or cleanup. NEXT only by the ID of registry 01;do not delete the old experiments.
There are no new DPO. If they are assigned separately: the generator is an external open Chinese
model;the choice in the role of the human and the quality evaluation belong to CODEX with astra 6 ultracode.
The default executor does not pass its own check off as the performance of these roles.
~~~

The `exec_command` session is waited for through `write_stdin` of the same session_id; the yielded functions-cell is waited for through `functions.wait` of the same cell_id after a real yielded answer. The conclusion "the process does not work" is not drawn only because the output has not appeared yet. At a direct NEXT do not continue the previous ID for the sake of finishing it. The present work created the plan from source/raw; **the new restore/build/test/training commands were not launched**.
