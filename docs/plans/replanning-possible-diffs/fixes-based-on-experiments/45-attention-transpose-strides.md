# FIX-ATS — the permutation of the attention axes without an array of coordinates for every element

## The current status · reconciliation of 16 November

**R10 is closed in the given area.** The transfer is `1448dfc2499`, the repair of the expectations is `8c49eebd728`. The current check is [AttentionTransposeStrideTransferTests](../../../../Tests/ExperimentFixes/AttentionTransposeStrideTransferTests.cs), not the future names ContractTests/LearningTests below. For the next task take [the queue of the registry](01-registry.md#executor-next); implementing Transpose anew or launching the old A/B program is not required here.

The original AT01: the allocations for four SFT updates 13 640 016 →12 457 296 B (−8.67%); TRAIN and EXAM1/2 →1/2. The time is 119.3876 →123.6514 ms, CPU93.75 →125 ms; these are saved single measurements, not a new statistical estimate. The success is a resource one, a growth of accuracy is not shown. The product check of different branches below has its own window and other numbers.

The lower sections of the original introduction, the future filters/helpers, the requirement to obtain the two stages anew and the final prompt are kept as history. They do not cancel the later acceptance and do not assign a repeat. The independent oracle of the permutation, fallback, backward/cancellation and the check of the former right answer are kept. The wrong T2 and the fixed share 1/2 do not become obligatory. [The code, raw and the limits of the conclusion](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-test-batching-and-learned-expectations.md>).

### R10. How to compare the allocations · reconciliation of 9–15 November

In the archived acceptance `1448dfc2499` the special path allocated 65 904 bytes per call. For the common branch of the fourth rank outside the middle axes 393 584 was measured, for the fifth rank 459 144.

In `8c49eebd728` the acceptance of R10 was corrected. The substitution of the right T2 gave 11/11, and the deliberate corruption of the mapping of the middle axes led to two failures of 11. In the ordinary archived run T2 stayed wrong. The substitution shows that the test admits an improvement. The result of the student can be observed at the next assigned transfer. [The archive of five runs](../../../../artifacts/fbe/R10-ATTENTION-TRANSPOSE-UNPIN/attempt-0001/отчёт-по-русски.md).

The obligatory result concerns the indices of the permutation. Leave the wrong T2 and the share 1/2 in the historical report even with a fully reproducible launch. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-INTEGRATION-02-test-batching.md#transfer-test-boundary>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r10>).

**A good example.** Check the correspondence of the source and output indices at 1↔2 and the result of the ordinary path on another permutation. **A bad example.** To require the former error of T2 or exactly one right answer of two, or to promise a speed-up of the whole training from a local saving of memory.


**A good example.** Compare the same rank and name the different axes. For the fourth rank the difference is 327 680 bytes. Evaluate the preservation of the answer on the already existing training example.

**A bad example.** To choose 459 144 as the expense of the same four-dimensional shape or to call a relative saving zero allocations. [The history and the primary sources](audits/2026-11-15/weekly-transfer-audit.md).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-ATS the original data, doses, model, domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-ATS. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-ATS. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-ATS

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The strengthening after R2/R4:** the exact rank4 swap1↔2 is now implemented; the former defect of the generic factor is removed according to the source. Keep direct indexing and the generic fallback separately. An example of a bad check: the permutation applied twice returned the original tensor, but both permutations are equally wrong; a good one: an independent formula and an asymmetric upstream check every index and gradient. This is not a replacement of this card's own AT01 learned-state receipt: `h64-attn-transpose/v1`, LoRA, optimizer400→404/RNG; do not take random H16 or the RD donor because of a similar name. The Resource/state axes go by this owner, not by the CS run of another owner. [67](67-transfer-repair-followup-audit-2026-10-27.md), [U1/68](68-transfer-repair-followup-plan-2026-10-27.md); new fit/assertion-only trainings are not added.

**Clarification of the execution, 27 October 2026.** In `046e0ded876` another area of the change was brought in: the reuse of the coordinate array in the generic Transpose. AT01 and this card set the rank4 swap1↔2 with a direct formula and an unchanged fallback. Therefore do not consider the transfer exact before the repair [R2](65-transfer-repair-plan-2026-10-27.md#r2-ats-factor). In future analogous cards record in advance the condition of the fast path, the formula of the index and the branches that do not change; a decrease of allocations does not permit widening the transformation without a separate ground.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Date: 22 October 2026, UTC. **Status: a transfer candidate, only a plan.** The ground is the completed **ATTN-TRANSPOSE-STRIDES-01 / AT01/a001**; the current code and documents were reconciled at [ebaf7760a36d43172bd88317ff469edfd09a615b](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). Neither the product, nor the tests, nor the saved results were changed or launched by this documentary session.

[The registry and the next ID](01-registry.md) · [the states](02-learning-state-and-fixtures.md) · [the common execution contract](03-test-and-execution-contract.md#native-ab-transfer) · [the novelty](04-evidence-and-novelty.md)

## 1. The benefit and the exact limit of the proof

During training, attention repeatedly changes the representation from "batch × positions × heads × head width" to "batch × heads × positions × width". Now the common Transpose creates an array of coordinates for every element. AT01 replaced only the addressing of the rank-4 permutation of axes 1 and 2 with direct arithmetic. For four real SFT updates **1 182 720 bytes less** were allocated, all final weights, states of the optimizer and answers matched.

This is a resource success **in the training of one H64 Student on the topic of the sign of a C# expression**. The accuracy did not grow here: one of the two TRAIN rows and one of the two EXAM rows are right before and after; the model did not acquire the general rule of subtraction. The saved start already has a learned row, therefore the comparison is not based on an empty 0→0.

| Reading of the original experiment | A | B | Change and limitation |
|---|---:|---:|---|
| Allocations of four SFT updates | 13 640 016 B | 12 457 296 B | −1 182 720 B, −8.67%; a useful measured gain |
| Wall of four updates | 119.3876 ms | 123.6514 ms | +4.2638 ms; one cold process/arm, a causal slowdown is not established |
| CPU | 93.75 ms | 125 ms | +31.25 ms; the regression of the observation is kept on record |
| GC0/1/2 | 2/1/0 | 2/1/0 | without a change |
| Peak working set | 45 289 472 B | 45 142 016 B | −147 456 B; a noisy process maximum, not a proven main axis |
| Allocations of the BEFORE-readout | 8 203 328 B | 8 203 328 B | the factor was switched off in both arms |
| Allocations of the AFTER-readout | 8 203 240 B | 7 558 120 B | −645 120 B; the factor is switched on in B |
| TRAIN exact | 1/2→1/2 | 1/2→1/2 | the learned state is retained; generalization is not proven |
| EXAM exact | 1/2→1/2 | 1/2→1/2 | the former errors are preserved |
| Native updates / optimizer step | 4 / 400→404 | 4 / 400→404 | a real continuation of SFT; DPO updates=0 |

**Primary sources:** [A/code-sign.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/results/A/code-sign.json), [B/code-sign.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/results/B/code-sign.json), [the report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/results/report.md), [one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/results/one-factor.diff), [source-copy manifest](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/results/source-copy-manifest.json). The original source pin of the experiment is `66947785d1318f7cbbc88118f3156cdc75001e16`, 36 files. The raw JSON are larger than 1 MiB: they must not be considered empty because of an empty Contents API response; the Git blobs A `9bb0308ff74466be9be37522290bcac3a906711e`, B `cbf2a15f6001c7578319c2ac4d6159c50a927315` are available as content.

In this pass the raw loss arrays, final parameter arrays, optimizer-final and last-logit arrays of A/B were compared: the match was confirmed. The four losses equal 1.1465623 / 1.2090048 / 1.1422932 / 1.2038769. This is a check of the published data, not a new native launch. During TRAIN 28 suitable transposes were performed, 29 568 elements in total; \(29\,568\times40=1\,182\,720\) B. After the training \(16\,128\times40=645\,120\) B. The size 40 B belongs to a four-element int array of the given runtime; the future native percentage is not pinned as expected.

**Novelty:** FIX-RMS/30 removes the coordinate allocations in MultiplyBroadcast; FIX-RRD/44 removes them in the summation of the last axis; FIX-GB/29 changes the locality of the MatMul-gradient. None of them covers the Transpose of the attention axes. Their percentages must not be added up, and a neighbouring factor must not be included in the A/B of this card. The former matrix/AST/KNN experiments and the old plans are kept.

## 2. Where to introduce the change and who really uses it

| Role | Existing code at the checked SHA | Decision |
|---|---|---|
| The only product edit | [00.TensorCore/Core/TensorOps.cs:710–782](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/TensorOps.cs#L710-L782), `Transpose(Tensor,int,int,CancellationToken)` | Add a separate rank-4 middle-axes branch immediately before the common `else`. Keep the old identity and last-two-axes branches |
| The real writers/consumers of the shape | [CausalSelfAttention.cs:320–353](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/Layers/CausalSelfAttention.cs#L320-L353), `Reshape4D` / `Reshape3D` | They already call Transpose 1↔2; do not change the caller/API/layout of Q/K/V |
| Training | [Trainer.cs:67–142](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/04.TrainingLoop/Trainer.cs#L67-L142), `TrainSupervisedNextTokenStep` → [LlmModel](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/LlmModel.cs#L213-L240) → [TransformerBlock.Forward](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/TransformerBlock.cs#L46-L65) → attention | This is the main native learner of the future test. Do not copy it into the experimental namespace |
| Backward | `TensorOps.Transpose`, line 779: `AccumulateGrad(x, Transpose(result.Grad!, dim1, dim2))` | Keep Children/RequiresGrad/closure and the accumulation. The new addressing automatically works in the reverse permutation as well |
| Cancellation | `TensorKernelProgress.Report("TensorOps.Transpose", flat)` and a token check every 4096 elements | The same frequency, kernel name and order before the write. Do not publish a partially filled result |

**The exact factor:** after the normalization of negative axes, check `rank == 4 && ((d1 == 1 && d2 == 2) || (d1 == 2 && d2 == 1))`. From the source dimensions take `aSize = dims[1]`, `cSize = dims[2]`, `width = dims[3]`. For every former position `flat`, obtain `d`, `c`, `a`, `b` by division/remainder; write `newData[((b*cSize+c)*aSize+a)*width+d] = x.Data[flat]`. The full source-flat order is preserved.

There is no public «experiment» flag, no product telemetry, no change of TensorStorage, the constructor, the LoRA parameters, the shape API, RNG, dropout, the optimizer or the checkpoint schema. The common branch stays for other ranks/axes. Real training uses the new B code; `XIIGEN_FBE_ARM` serves only provenance/output and does not choose the algorithm.

An important limit of the comparison of resources: the historical BEFORE-readout of B was performed with the factor switched off, while the future native B uses the new fast path already at BEFORE. Therefore the historical equality of the BEFORE allocations **is not an oracle of the future test**. The numerical answers and the state at BEFORE must coincide, while the BEFORE expenses of A/B are measured and shown as a separate delta. A product switch must not be included for the sake of reproducing the old boundary.

## 3. The mathematical ground and the limits

Let \(X\in\mathbb R^{B\times A\times C\times D}\) be stored contiguously. The source index and the destination index:

\[
i=(((bA+a)C+c)D+d),\qquad
j=(((bC+c)A+a)D+d).
\]

Sequential division of \(i\) by \(D,C,A\) restores \(d,c,a,b\) uniquely, because the sizes are positive. This is the same permutation that the common code computes through an array of coordinates. It is one-to-one: every source element is written exactly once, every destination element is filled exactly once; there is no float rounding, because an already existing value is moved.

In vector notation \(y=Px\), where \(P\) is a permutation matrix. Then \(P^{-1}=P^\top\), \(\nabla_x L=P^\top\nabla_yL\). The permutation of the two axes back gives exactly this pullback. For two uses of \(x\) the contributions **are added**, so a test with two branches is necessary: a check of the shape alone is not enough.

This is a direct proof of the addressing for the given code. The general mathematical basis is given by [Proposition 9.4, chain rule](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#proposition-9-4); the connection with the layout of the heads is given by [Theorem 9.11](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0325-0329-ch09-headwise-recursion-and-score-motors.md#theorem-9-11), with [the check of the dimensions in note 89](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/notes/89-qkv-paths-and-headwise-pullback.md). These statements do not prove a speed-up, a new learned rule or the independence of the heads.

The saving of temporary coordinate arrays is of the order \(O(N)\) per call; the size of result \(O(N)\) and the gradients do not disappear. In the experiment the reduction of the allocations is explained exactly. In the future integration test any measured useful resource gain is acceptable as long as the mathematical and training contracts are observed; the historical −8.67% is not a hard threshold.

## 4. One ready start and the exact set

Use **exactly** [`_shared-learned-starts/h64-attn-transpose/v1`](https://github.com/lubochka/llm_mvp_core/tree/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1); the prefix relative to the canonical root is `experiments-v2/RP01-MICRO/`. [bundle](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/bundle.json), [generation](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/generation.json), [authority](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/authority.json) define the identity, not a permission for a product publication.

| Payload | Bytes | SHA-256 |
|---|---:|---|
| S0.weights.bin | 320620 | `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec` |
| S0.optimizer.bin | 7384 | `539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0` |
| S0.rng.json | 771 | `1fbb9052b21b17a49d3b8fc159d3bc6c20dc64e47b6a2c9f50f61ffdef96e2b9` |
| data.source.jsonl | 121 | `5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514` |

The bundle digest from raw is `c0f6c7ad4a11f93a1bb8a26f7ccddf5ca6423e2904a905d6d5270653985d44da`. Topology `af80aff08cd28ec5c050f9fc17a02b55049bb263a096be9c7b86b8d2c78e9813`, LoRA identity `a963de9112c1a01dc2acc026734c0b5bfbc8b5b688b30c7caaf24dc7b2c2655a`, stream `attention-transpose-probe-v1`. The weights of neighbouring H64 families may coincide, but this does not permit substituting their RNG/authority.

The loader recipe is set according to [Program.cs:87–159](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/Program.cs#L87-L159): a native LlmModel under seed 62001; q/v LoRA rank=4, alpha=8, dropout=0 under seed 62002 and the named stream **before** LoadCheckpoint; four named arrays A/B for q_proj/v_proj; AdamW β1=.9, β2=.95, weightDecay=0, eps1e−8; `TryImportPortableState` at step 400; `RestoreRandomState` with the exact identity. Trainer: batch=1, seq=64, warmup=0, total=404, maxLR=minLR=.001, gradClip=1, gradAccum=1. Model: vocab=256, context=64, hidden=64, layers=1, heads=4, KV heads=2, FFN=176, RoPE=10000, RMS ε=1e−5.

For the portable AdamW use exactly [AdapterBindings:363–379](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/AT01/a001/Program.cs#L363-L379): obtain the attached q_proj/v_proj through GetAttachedProjectionAdapter, collect their AdapterParameters by reference identity, filter the native GetCheckpointParameterEntries by this set, create an AdamWParameterBinding from Key/Parameter and sort by Key Ordinal. Do not replace these four bindings with the order of model.Parameters or with the recipe of another family.

| Role | ID | Full prompt | Answer / byte ID |
|---|---|---|---|
| TRAIN | T1 | `C# result sign: 9-4 =` | `+` /43 |
| TRAIN | T2 | `C# result sign: 4-9 =` | `-` /45 |
| EXAM | E1 | `C# result sign: 8-3 =` | `+` /43 |
| EXAM | E2 | `C# result sign: 3-8 =` | `-` /45 |

UTF-8 byte IDs 0..255, without a BPE fit/EOS/added separator; the TRAIN sequence prompt+answer has 22 tokens, the shift gives 21 targets. Four updates: T1,T2,T1,T2 with weight=1; EXAM does not take part in the training or in the choice of the donor, the threshold or the number of steps. The saved 400-step producer **is not launched again**.

The future passport is `Tests/Fixtures/ExperimentFixes/v1/AttentionTranspose01/manifest.json`; it records the listed paths/hashes/config and the panel-gold. Do not move large binaries into this directory. Before the first model call check payload/hash/LFS hydration and the native origins; a pointer instead of 320620/7384 bytes is a missing input, not a bootstrap. Every arm restores separate model/optimizer from one S0; B does not continue A.

## 5. Native tests, the independent oracle and the budget

All the new files below are **planned**. The product source-copy hosts of AT01 are not relaunched.

| New file / class | Purpose |
|---|---|
| `Tests/ExperimentFixes/AttentionTransposeContractTests.cs` | Six Facts of the numerical/gradient contract |
| `Tests/ExperimentFixes/AttentionTransposeLearningTests.cs` | One Fact `RestoredSft_PreservesLearnedState`, per-arm native SFT |
| `Tests/ExperimentFixes/AttentionTransposeFixture.cs` | The exact loader, independent gold, receipts; it does not contain a copy of TensorOps/Trainer/attention |
| `Tests/Fixtures/ExperimentFixes/v1/AttentionTranspose01/manifest.json` | The contract of S0/data/identity |
| `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and `Compare-NativeAB.ps1` | Extend the future common orchestrator to FIX-ATS; not a learner |

The namespace of the new classes is `LlmFromScratch.Tests.ExperimentFixes`. Six contract Facts:

1. `Rank4MiddleAxes_MatchesCoordinateOracle`: input [2,3,4,5], explicit nested loops b/a/c/d compute the independent gold; check (1,2),(2,1),(-3,-2),(-2,-3). Do not call the native FlatIndex/Transpose in expected.
2. `Rank4MiddleAxes_RoundTripsWithoutAliasing`: a double permutation returns the same bits; a change of the returned array does not change the input.
3. `Rank4MiddleAxes_BackwardUsesInversePermutation`: a non-uniform upstream through the public `Backward(Tensor)`; an independent inverse map; not a single all-ones gradient.
4. `Rank4MiddleAxes_TwoBranchesAccumulate`: two uses of one trainable x, Add of the outputs, backward with a known upstream; the expected input-gradient is the sum of two independent inverse maps.
5. `Rank4MiddleAxes_CancellationLeavesInputUnchanged`: pre-cancel and cancellation at the first positive progress for [2,17,19,23], the existing `TensorKernelProgress.Observe`; an exception and unchanged source bytes, without a publication of the result. Do not replace the former last-two-axes path with this.
6. `OtherAxesAndRanks_KeepLegacyMapping`: the pinned `rank=3, shape=[2,3,5], axes=(0,2)`, `rank=4, shape=[2,3,4,5], axes=(0,2)`, the last axes `(2,3)` of the rank-4 shape, identity `(1,1)` of the same shape, `rank=5, shape=[1,2,3,4,5], axes=(1,2)`; a numerical oracle, shapes and graph flags.

The main Fact checks the native assemblies TensorCore/TransformerModel/TrainingLoop/LoRA and the SHA/MVID of the loaded DLLs, then restores S0, **4 BEFORE forwards**, **4 SFT updates**, **4 AFTER forwards**. The gold is the fixed 43/45, not the actual logits. It writes all logits of the last position, NLL/rank/exact, the four online losses, named trainable/frozen snapshots, the portable optimizer and RNG. TRAIN T1 must already be right before the updates; the absence of the learned row is a failed input qualification, not a reason to add 400 steps unnoticed.

Criteria: the native A/B start/config coincide; the updates really change the trainable state, the frozen one does not change; step 400→404; the answers, the losses, the gradients through the contracts and the final state of A/B are the same within the given bit contract with the same runtime; all resource deltas are shown. The new test is not obliged to «learn the rule» in 4 steps and does not declare the same 1/2 accuracy to be a gain. A different runtime/ISA does not justify a silent replacement of the bitwise oracle: this is an incompatible comparison until a meaningful repeated launch.

**The budget of the assignment:** 2 arms × 4 SFT = 8 updates, 168 shifted targets, 16 main readout forwards; producer/DPO/teacher updates = 0. The six contracts do not train the model; the existing ones below do not call Trainer either. In total A has 11 test executions and B has 11: 4 existing + 6 contract + 1 learning. Six test processes: existing A, contracts A, learning A; existing B, contracts B, learning B; two Rebuild/discovery. Compare reads the receipts without a fit. Every process has a separate output; no Fact hides a repeated main fit.

The states of A/B are saved under `artifacts/fbe/FIX-ATS/attempt-0001/learning/{A|B}/state/`. A repeated report, a comparison or a later E2E link reads these results; a separate card does not retrain the donor. No additional cold-load/continue-training cycle is assigned here beyond restore S0 and 400→404. A future load-final, if it is needed for another already assigned acceptance, uses these weights/optimizer/RNG and counts the readout separately.

## 6. The existing tests and the repair of a specific failure

A fresh run was not performed; **none of the following tests is declared to be failing now**. The exact existing filter is the union of four FQNs:

| File | Method | Fate of expected |
|---|---|---|
| [TensorCoreTests.cs:219](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TensorCoreTests.cs#L219-L229) | `LlmFromScratch.Tests.TensorCoreTests.Transpose_Matrix_SwapsDimensions` | Keep the initial values/dimensions |
| [SimdMatMulTests.cs:292](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/SimdMatMulTests.cs#L292-L303) | `LlmFromScratch.Tests.SimdMatMulTests.TensorOps_Transpose_LastTwoDimensionsFastPathMatchesBatchedReference` | Keep; this is another branch, do not replace it with the middle-axes case |
| [SimdMatMulTests.cs:305](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/SimdMatMulTests.cs#L305-L315) | `LlmFromScratch.Tests.SimdMatMulTests.TensorOps_CancellableTranspose_SuccessMatchesLegacyOutput` | Keep the numerical parity |
| [SimdMatMulTests.cs:317](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/SimdMatMulTests.cs#L317-L330) | `LlmFromScratch.Tests.SimdMatMulTests.TensorOps_TransposeCancellationInterruptsLargeActiveKernel` | Keep the interruption/input preservation |

On a failure of the mapping, correct the decomposition of flat or the destination stride in the new branch; do not change the old expected. On a failure of reverse-order/negative axes, use the normalized d1/d2 and the initial dims; do not delete the case. On a wrong gradient, keep the reverse permutation/accumulation and find the lost graph edge; do not increase the float tolerance for a pure transfer of bits. On a cancellation failure, restore the Report/token check in its former position, not Skip/Timeout-success.

The common precondition [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite) applies **before the first** Tests command, including discovery: Tests refers to 35, and the archive copies may get into the default Compile. Only the already described conditional Compile Remove of the archive is allowed, the same for A/B; this is not a new measured gain. The set of the current red tests is established by the future baseline, not from the April build-state.json.

## 7. The historical recipe of the two stages of the initial transfer

The recipe below precedes the acceptance of `1448dfc2499`; do not use its future tools and its list of 11 cases instead of the current class of tests and the current assignment.

The common lifecycle [03§9](03-test-and-execution-contract.md#native-ab-transfer) is in force in full. The extension of the runner for FIX-ATS sets the only product diff path `00.TensorCore/Core/TensorOps.cs` and the Transpose section; the new helpers/fixture are the same for A/B, an archive copy is not allowed for the native B.

**Baseline:** a common harness commit before the product edit → Rebuild Tests Release → discovery of exactly 11 selected cases → existing A → contracts A → learning A → terminal baseline-stage. **Candidate:** only the assigned Transpose diff/review/commit → Rebuild/discovery of the same list → existing B → contracts B → learning B → compare. No checkout/reset/worktree between them.

The commands after the implementation of these **future** files:

```powershell
Set-Location C:/Projects/llm_mvp_core
$atsBaselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-ATS -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $atsBaselineCommit
```

After a fully completed A and a separately assigned product diff:

```powershell
$atsCandidateCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-ATS -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $atsBaselineCommit -CandidateCommit $atsCandidateCommit
```

The runner forms the existing filter from the table of §6 with `FullyQualifiedName=` and the operator `|`; contracts: `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.AttentionTransposeContractTests.`; learning: `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.AttentionTransposeLearningTests.RestoredSft_PreservesLearnedState`. Stage calls — `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter ...`, distinct TRX/results paths. 0 discovered is not a PASS.

The output root is `artifacts/fbe/FIX-ATS/attempt-0001`; the subdirs are `baseline/A`, `contracts/A`, `learning/A`, `after/B`, `contracts/B`, `learning/B`. The baseline intent has candidate:null; B needs the immutable terminal of A; the candidate-binding is saved separately. HEAD/branch/ancestry, the source+fixture hashes, the native DLL identity and the same runtime/config/ISA are checked. A completed A is not launched anew, an occupied output is not erased. A partial failure saves the actual counts/not_reached in finally, without invented zeros and without an auto retry. The deadline is 5 minutes per test process and 15 minutes per Rebuild; this is a limit of waiting, not a right to repeat the training.

## 8. The connection with prompt→domain and the historical prompt

The connection with the recipient remains applicable. The prompt of the initial introduction below is not the next order; R10 is already closed in the named scope.

FIX-ATS does not train a router and does not choose a domain by shape. The choice prompt→domain stays in [FIX-E2E](20-prompt-domain-e2e.md): an unchanged prompt and a fixed identity of the state come to the real assigned C# learner. The receipt of FIX-ATS and the corresponding native DLL may be attached to its evidence; the absence of a cross-domain dispatch is not corrected by Transpose. These 16 direct forwards must not be called a performed product E2E, and an additional training of the router must not be opened for the sake of a resource card. The protection of the boundary: the resources are counted separately for the recipient; the domain/flow of another owner and a private helper cannot become a semantic authority.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/45-attention-transpose-strides.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> **The task for the future executor: only FIX-ATS after a separate assignment of the introduction.** Read AGENTS.md, CLAUDE.md, this card, 03§1–9 and 02§10. Skills: docs/skills/architect-behavior-classifier-SKILL.md, trainable-architecture-decision-SKILL.md, intent-to-plan-SKILL.md, phase-planning-SKILL.md, plan-review-SKILL.md, generated-code-review-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md, human-communication-GLOSSARY.md. Use the actual model of the current session by default. NAMED_CHECK ATS-MAPPING: WRONG: a new array of coordinates in every suitable permutation; CORRECT: the same bijective map without the array with the former gradient/cancellation and the native learner. Introduce one factor in the two stages of §7, keep the initial experiments. A repetition of the 400-step producer is forbidden; the budget is 8 native updates and 16 readouts. The Russian report.md and report-for-user.md, comparison.json, status.json go to the exact output root of §7, without a repeated fit for the sake of the report. Any measured improvement of a useful reading is a success of this axis/profile; record all deteriorations next to it. The choice in the role of the human and the evaluation of DPO belong to CODEX with astra 6 ultracode; the external open Chinese model generates DPO only when there is a separate need, there is no new DPO here. One launch means one handle: wait for the exec session_id with write_stdin with empty chars; for a yielded functions.exec cell use functions.wait; other tools only by their real schema. Wait in portions of ≤60 s until the terminal in the same turn, do not end with the answer «жду» (I am waiting), do not create a polling loop, a second launch or another attempt. On a direct STOP/NEXT stop the former ID immediately, including the report, the commit and the cleanup; read NEXT from the current row of FIX-ATS in 01 by the stable ID, not from the historical number 41 of the experiment. Report a live process and its handle without a relaunch. Do not turn this documentary publication into a permission for the introduction or for a broad CI.

The criterion for closing the future transfer: saved source-linked A/B receipts, the actual native path, a correct mapping/backward/cancellation, a non-zero trained start, the parity of the training state and an honest full table of resources. ProductReady or a universal improvement of quality does not follow from this.

