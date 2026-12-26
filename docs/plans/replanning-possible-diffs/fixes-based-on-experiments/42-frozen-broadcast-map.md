# FIX-FBM — do not build a backward map for a fully frozen broadcast

**Q31 · Transferred.** The index of the right operand is computed in the forward pass. In 38f57139a51 the requirements of 46/46 and of a matching fingerprint after the update were removed from FrozenBroadcastLearningTests, also for the reading of a saved result. The actual numbers are still recorded. On a fixed input the restored start is checked before the step. [The five original TRX](../../../../artifacts/fbe/Q31-SNAPSHOT-OBSERVATION/attempt-0001/tests).

**A good example for the acceptance.** In the existing table of the four combinations of flags check the forward product and the gradient of every requested input. With a trainable A and a frozen B the map still has a reader: gradA. Only with two frozen inputs is the array not created. **A bad example.** To consider that with the freezing the forward calculation of the index has disappeared too, or to require exactly 46/46 from a new set for the acceptance of the work of the map. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q31>).

### Q31. Which computation was preserved

**A good example.** In `MultiplyBroadcast` the index of the right operand is computed for every element of the forward pass. With two frozen operands the array of stored indices is spared. When at least one operand needs a gradient, the map stays for the backward pass. This was changed in `4a727793306`. The accepted DPO step and the reading of 46/46 positions are already recorded. [The branching in the kernel](../../../../00.TensorCore/Core/TensorOps.cs) · [The saved result](../../../../artifacts/fbe/FIX-FBM/attempt-0001/report.md).

**A bad example.** To promise the removal of the computation of all indices or to consider a repeated launch of the test a new training step. For the published attempt the test reads the saved results and, if necessary, adds the completion receipt. Such a receipt belongs to the concrete directory of the attempt. [The behaviour of the test at a repeat](../../../../Tests/ExperimentFixes/FrozenBroadcastLearningTests.cs).

### What the answer of the trained unit is checked for · 15 November

**A good example.** For this optimization use the published reading of one saved answer on given preceding tokens: 46/46 before and after the step. State that a repeated launch of the test on the published attempt reconciles artifacts. The edit of the repeated reading is part of `ed4fef31197`.

**A bad example.** To call the repeated reconciliation of JSON one more DPO step, to call the 46 positions 46 independent answers, or to infer a strengthening of the preference without reading the rejected side after the step. For the preservation of the already received answer no new training is required under this card.

**Q31, what the tolerance means.** A good example: at a repeated reading of the receipt check the step number, the positional count and the permissible deviation of the recorded number according to the actual formula. A bad example: to consider the promise "below the resolution of float" proven, or to make this tolerance a quality rule for other training. With the recorded reward margin 11.076641 the relative limit 10⁻⁶ gives an absolute deviation of about 0.0000111. In commit `94a448cb7af` the reconciliation prints the width of this limit: approximately 11.615 float steps to each side at the given value. The numbers belong to one receipt. The accepted transfer stays closed. [The formula of the reconciliation](../../../../Tests/ExperimentFixes/FrozenBroadcastLearningTests.cs).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q31](01-registry.md#work-fix-fbm). The mechanism and the repeated reconciliation are accepted. The next product works are given in the registry. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="q31-next"></a>
## Q31. The training step and the published edit of the repeated check

On the slice `598a4f90e09` the optimization works. The saved run gave 46/46 tokens of the right answer before and after one DPO step, the optimizer 0 → 1, the length of the change of the adapters 0.00225587145855641. The reader receives only `chosen`. The rewards of both sides were measured before the update. The data here are not enough to compare the preferences after the step. The acceptance of this row is limited to the preservation of the learned answer. The memory expense belongs to the two arms of the original FBM1. [Primary data](../../../../artifacts/fbe/FIX-FBM/attempt-0001) · [The reader](../../../../Tests/ExperimentFixes/PostfixDpoStateFixture.cs).

**15 November.** On `ed4fef31197` the repeated reconciliation of the published attempt entered the code. The historical failure on `598a4f90e09` and the two successful readings during the repair are kept in [the audit of 14 November](audits/2026-11-14/transfer-audit.md#q31). An ordinary repeat checks the saved evidence. The only training step stays with the original attempt. [The current scope](audits/2026-11-15/learned-behavior-audit.md).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->

<a id="current-q31-boundary"></a>
## The current instruction: the transfer is finished, do not launch the old recipe

The reconciliation of 15 November with the code of `MultiplyBroadcast`, with both checks and with the saved JSON: Q31 does not require a repeated transfer, a new A/B or a repetition of the thousand steps of preparing the donor. The next product task is taken from [the live registry](01-registry.md#executor-next). The sections below are kept as the history of the original plan; their words "now", "is still to be done", "future files" and the launch commands do not describe the present state.

| What is checked | Sufficient evidence | What it does not prove |
|---|---|---|
| The contract of the multiplication and of its derivatives | `FrozenBroadcastContractTests`: independent small numbers, four combinations of `RequiresGrad`, shapes and a call cancelled in advance | The quality of training or a memory saving of a whole new launch |
| The saved attempt | The branch `RepeatVerificationOfPublishedAttempt` reads the numbers already recorded; the exact expectation belongs to this document | The execution of a new `StepVector` or the state of today's model |
| The training observation | In the original attempt one `StepVector`, 46/46 answer positions before and after; separate `before.json` and `after.json` | 46 independent tasks, free generation, generalization or an improvement of the preference after the step |

**The limit for a later use of the harness.** In `WriteFreshObservation` three comparisons of the new loss, the reward margin and the length of the change of the adapters with the `step_numbers_ru` of the old attempt still remain for now. This is not a universal criterion of new training. If the next assigned transfer needs this helper, the executor separates, in the same small repair, the reading of the old record from the fresh step: the old numbers stay with the reader; the new step checks its own approved contract and writes the actual answer before/after. The selection of a new tolerance for the sake of the former number is forbidden. A nonzero difference of the weights does not by itself prove the right derivative: that is protected by the analytical cases `RequiresGradCombinations_PreserveBackward`, not by a match of the length of the difference with the old launch. This is a targeted recommendation for the reuse of the test, not a new order to launch Q31.

**A good example:** "The operation on A=[1…6], B=[0.5; −1; 2] preserved the product and the requested derivatives. In the published training observation 46/46 positions of one answer were preserved. In the present repeat this report was read". **A bad example:** "JSON passed again, so today's model learned the answer anew", or "the new loss differs from the old one, so it is necessary to retrain until they match".

A full rereading of the skills is needed in order to apply them to this scope. The historical requirements of a common suite, of an increase of the Tier or of additional rounds from other tasks do not turn the closed Q31 into a new research programme. For a separately assigned repair the executor builds the affected project and performs the minimal targeted check; the executor has no ban on build/test.

<details>
<summary>The history of the plan and of the former commands, 22 October — 2 November. Not the current queue.</summary>

**The historical area.** All sections up to the closing boundary below belong to the original recipe and its clarifications. Their old criteria of the A/B comparison, 46/46 after the step and a new native measurement do not reopen the accepted work. The current instruction and the limits of the evidence are above.

<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-FBM the original data, doses, model, domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-FBM. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-FBM. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-FBM

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**Clarification after the audit of 27 October 2026:** pin the guard **both RequiresGrad=false**, the unchanged numeric result and the unchanged gradient branch with at least one trainable input. A check of only the fully-frozen case will miss the loss of the gradient of a mixed pair. The acceptance must read the actual native consumer and the full state after the assigned DPO, not only loss or the fixture shape. There is no reference-score cache here: guard-before-cache and eviction from FIX-LC must not be mechanically turned into a new requirement for FBM. The historical allocation gain and the growth of CPU/wall/GC are shown separately. The budget of the owner is kept, the resource success of another implementation is not appropriated. [03§24](03-test-and-execution-contract.md#transfer-audit-20261027) is in force. This is a clarification of the plan; new checks were not run.

Date: 22 October 2026, UTC. Status: **the plan of a candidate; production, tests and new runs are not carried out yet**. The ground is the positive FROZEN-BROADCAST-MAP-01 / FBM1. The checked slice: [ebaf7760a36d43172bd88317ff469edfd09a615b](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). The order and the next ID are taken only from [the registry](01-registry.md).

**Decision:** in `TensorOps.MultiplyBroadcast` skip the creation of `mappedBIndices` when **both** inputs have `RequiresGrad=false`. The values of the multiplication, shape, cancellation and the existing gradient branch are preserved. In one real DPO update of the historical experiment this reduced the allocation by **9 891 576 bytes, 0.535%**, preserving the acquired 46/46 tokens of the answer and the same adapters. Wall time, CPU and the number of GC grew at the same time; this is a candidate on the memory of training, not an established speed-up.

## 1. The ground, the limitations and the novelty

| Evidence at the pinned SHA | Purpose |
|---|---|
| [FBM1 report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/FBM1/results/report.md) | The historical factor, the freeze condition, acquisition and the limitations |
| [Raw A](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/FBM1/results/A/metrics.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/FBM1/results/B/metrics.json) | `steps[0]`, `learningSignal`, `frozenBroadcast`, `finalWeights` |
| [Source manifest](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/FBM1/source-manifest.json) | The experiment used an isolated host; the original base `883496bca18113bf37e0afe683c75b05a0075048` does not equal a performed native transfer |
| [The ready h512 donor](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1/bundle.json) | COMPLETE and `learning_qualified=true`, producer1000 is already finished |

| Reading of one StepVector | A | B | Interpretation |
|---|---:|---:|---|
| Allocated bytes | 1 847 680 544 | 1 837 788 968 | −9 891 576, −0,535% |
| Teacher-forced TRAIN correct before→after | 46/46→46/46 | 46/46→46/46 | The acquired answer is preserved |
| Mean NLL before→after | 0.000013250273→0.000013182895 | The same | The change is identical |
| Optimizer step | 0→1 | 0→1 | A real DPO update |
| Adapter delta L2 | 0.00225587145855641 | The same | 16 arrays, 53 248 values |
| Wall ms | 10 357.8352 | 10 559.1312 | +201.296; a deterioration |
| CPU ms | 8 890.625 | 10 531.25 | +1 640.625; a deterioration |
| GC0/1/2 | 108/7/4 | 110/9/7 | +2/+2/+3 |
| Retained heap after the step | 622 051 000 | 534 046 256 | −88 004 744; an observation of one process |
| Retained heap after a full GC | 99 654 872 | 99 605 200 | −49 672 |
| Peak working set | 986 337 280 | 728 317 952 | The peak of the whole process; a separate causal decrease is not established |

The needed interval is **`steps[0]`**, not the wider `costs.training*`. In raw the DPO loss `0.000019336709`, the reward margin `11.076641`, the carrier and the declared final hashes match: adapters `ac1e9e5945d8b362ba011bdc26f2fdb22a91691214e5a989de6c9b278e1ed997`, weights `8cbe9ccbbdbed652536c18bb81e1d2cc2c3d59982b997d8c1d7dfaa0b1b93c0e`. These StepVector loss/reward belong to the computations of the step before the update is applied; there is no new post-update DPO-loss in the experiment. `comparison.json` was available at the check as an LFS pointer; the full A/B metrics were reconciled, not the comparison payload or the binary weights. A native launch must check the real bytes of the donor by SHA.

**Any measured improvement of a useful reading is a success exactly on this reading and this profile; no growth of accuracy is required.** Here a success was found on the allocated bytes of real training. There is no proof of an improvement of generation, generalization, latency or the peak on another domain. 46/46 is one teacher-forced TRAIN, not an independent EXAM.

Plan [30 / FIX-RMS](30-broadcast-coordinate-allocation.md) removes another cost: the creation of coordinates for broadcast. FIX-FBM removes only the unneeded backward map of a fully frozen call. Do not combine the factors in one A/B pair and do not add up the percentages. If FIX-RMS is already accepted in the baseline, it must be the same in A/B and reflected in the source passport; do not rewrite the gradient branch along the way. [FIX-AGC](41-grad-accum-copy.md) uses the same donor but changes another method. Its result does not replace the native check of FBM.

## 2. The exact code, the connection with training and the mathematical ground

The recipient is [00.TensorCore/Core/TensorOps.cs:148–214, MultiplyBroadcast](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/TensorOps.cs#L148-L214). Now `new int[data.Length]` is created after the check of the compatibility of the shapes, regardless of `RequiresGrad`, and stores the index of B for every element of A. The map is read only from the backward closure, which is created at all only when `a.RequiresGrad || b.RequiresGrad`.

The narrow diff: after the existing shape-guards and the allocation of `data`, **before** the allocation of the map, add the branch `if (!a.RequiresGrad && !b.RequiresGrad)`. In it repeat the same scalar forward: `flat` in the former order, `FlatToIndices`, the same right-aligned `rankOffset`, the former computation of `bFlat`, then `data[flat] = a.Data[flat] * b.Data[bFlat]`. Keep the cancellation check at `(flat & 4095) == 0`. Return `new Tensor(data, a.Shape)` without a map, children and a backward callback. The existing branch with `mappedBIndices`, the accumulation of `aGrad`/`bGrad` and `AccumulateGrad` stays unchanged. `TensorStorage` continues to own a copy; do not introduce shared memory, a runtime experiment switch or a new public API.

Do not change the condition to "both leaf frozen" or "reference model": the decision is determined by the **actual** `RequiresGrad` of the input tensors. If at least one input requires a gradient, the map stays. A frozen coefficient can take part in the backward of the other input; this branch must not be switched off. Shape errors are checked before both paths, therefore the fast path does not accept a broadcast that was inadmissible earlier.

The native consumer is [RmsNorm.Forward:29–40](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/Layers/RmsNorm.cs#L29-L40): squared→Mean→RSqrt, then two MultiplyBroadcast. It is part of the policy/reference forward of `DpoTrainer.StepVector` and of SFT. In the historical DPO update there were 72 broadcast calls; **40 of them fully frozen**, together 2 478 080 elements. The arrays being removed were exactly inside the measured training. The frozen forward remains a computation of values for loss/metrics; these intermediate arrays do not themselves have to be trained for their cost to affect the step.

Let φ denote the right-aligned mapping of the indices of A into B. Element by element:

\[
y_i=a_i b_{\varphi(i)},\qquad
\frac{\partial L}{\partial a_i}=g_i b_{\varphi(i)},\qquad
\frac{\partial L}{\partial b_j}=\sum_{\varphi(i)=j}g_i a_i.
\]

The map stores φ(i), not the parameters of the model. When both inputs are frozen, neither of the two gradients is requested by the graph: the stored map has no reader. The value y is computed with the same operations and in the same order. If a downstream trainable node uses y as a constant, its gradient depends on the preserved values of y; they do not change. The proof ceases to apply if at least one input is trainable, therefore the guard is a necessary part of the change, not a heuristic.

The rule of the composition of local derivatives is confirmed by [Proposition 9.4](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#proposition-9-4). The absence of a reader of the map with two frozen inputs is established separately from the native closure above. The book does not prove this guard or the runtime gain; they are checked by the code, the contract cases and the saved experiment.

The predicted payload to be removed is `4 × 2 478 080 = 9 912 320` bytes. The measurement of −9 891 576 differs by 20 744 bytes, about 0.21%; this is an independent check of the mechanism, not a replacement of the runtime metric. The contracts below check both sides of the guard, the rank alignment and the preservation of backward. The benefit is architecturally possible in different topics when there are frozen calls; its size depends on the shapes and the graph. For AST/KNN/the order of words no separate improvement is proven.

## 3. One common S0 and the exact inputs

The planned helper is **the same** `Tests/ExperimentFixes/PostfixDpoStateFixture.cs` whose full contract of restoration is set in [FIX-AGC §3](41-grad-accum-copy.md#3-the-exact-donor-data-and-restoration). If it is already created for AGC, reuse its file and API, do not create a second producer/loader. The manifest of this card is `Tests/Fixtures/ExperimentFixes/v1/FrozenBroadcastMap01/manifest.json`. All paths are counted from `C:/Projects/llm_mvp_core`; the helper and the manifest are still to be implemented.

The only donor: `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1/`:

| File | SHA-256 |
|---|---|
| S0.weights.bin | `9da6b8ae5562481815f342b440e5adbee3942fd36a1c71aa68c37a2d9ff49496` |
| S0.rng.json | `f819248e615f50e41c22db16d5fac5116809857d195d3b9d149c9b6ec580ba9b` |
| generation.json | `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40` |
| tokenizer.json | `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066` |
| data.source.jsonl | `5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6` |
| data.material.json | `697aaa26b6b3de6fe01fde6e301868096e41877635df0e5f5d7074f01be6a5b4` |

Settings: V629/C2048/H512/L4/Q8/KV2/FF1408, q/v-LoRA rank8/alpha16/dropout0, base/root seed20261014, `rp01-policy`/`rp01-reference`. Two independent native `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart` from B0; the reference stays B0 and frozen, the policy loads S0 and its RNG after topology-validation. The B0 weights are `training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1/checkpoints/000001/weights.bin`, SHA `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`, manifest SHA `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`. RNG topology `f220de4520adbec3ddb8c23eabb0d485f6bb052f0c0dc9a50a8a5d9c3448cbfb`, LoRA identity `4df9bab2d5115d8368c3f36fdf6c4f31ba8ed43bb65200c41a5c563795d02c35`.

**B0 is chosen by the full START contract 41§3, not by the name of the donor.** The shared helper builds the existing `CodeDocumentationRepositoryOwnedModelCheckpointStartRequest` from the checked frozen `generation.json`, sets the canonical root/slugs, all real compatibility fields and `ColdStartPolicy.Denied`, and calls `PrepareStart(..., initialOnly:false)` twice. On the current native API the service uses latest-compatible discovery; therefore both returned `ParentManifest` must explicitly pass Step1/ParentCheckpoint=null/InitialBaselineNoUpdate, the pinned path/manifest SHA/weights SHA and 55entries/39base before the S0 import and Forward. A later chosen checkpoint is `POSTFIX_B0_NOT_SELECTED`, without training or the selection of another baseline. `initialOnly:true` does not fit: [loader:118–127](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/14.ContinuousLearning/Training/RepositoryOwnedModelCheckpointLoader.cs#L118-L127) rejects **any** existing candidate, including B0. There is no new product API, no temporary model tree and no bypass of the native loader; all checks are performed in the already assigned restore, adding 0Forward/Train.

The topic is **documentation**, the profile is C# postfix increment. One original JSONL row `simulation-csharp-doc-f06-008`; the exact prompt:

~~~text
C# 12 / .NET 8. Explain this code's observable behavior in one sentence.
int x=10; int y=x++; System.Console.Write(y);
~~~

Chosen `It writes 10 because postfix increment assigns the old value to y.`; rejected `It writes 11 because postfix increment assigns the new value to y.`. The source is a simulation, C# runtime verification false; keep the provenance, do not call it a legal-teacher set. The carrier through the native `LogicalDpoPreparedBatchMaterializer.Prepare`: prompt75/chosen121/rejected118/padded121,46 response targets, SHA `f7083c1cb18d7469779568ae09e23521449540f5351b3a764f64aeef88a55327`.

**The DPO optimizer is fresh 0→1**, the native `ProductionOptimizerSettings` LR1e−5/weightDecay0.01, KL beta0.1, the other parameters are pinned from the native config without tuning them to the result. The historical SFT1000 moments `S0.optimizer.bin` are **not to be imported**; `data.material.json.order` with 1000 steps describes the producer, do not execute it. Only one `StepVector([batch],1,timing)` per arm. If the donor/B0/LFS payload is absent or a hash did not match, record the concrete setup defect before Forward. Forbidden are the search for another model, a new bootstrap, a reduction of the model and a replacement of the reference by S0.

## 4. Tests directly from the mechanism of the experiment

The planned files: `Tests/ExperimentFixes/FrozenBroadcastLearningTests.cs`, `Tests/ExperimentFixes/FrozenBroadcastContractTests.cs`, the common helper and the manifest from §3. Namespace `LlmFromScratch.Tests.ExperimentFixes`. These are future files; the present publication of the card does not claim that they exist.

One learning Fact **`RestoredPostfixDpo_PreservesLearningState`**: independent policy/reference from the donor, one teacher-forced TRAIN before, one native StepVector, one after. Pass native DPO through the existing test-only lease/capability/recipient pattern [DpoStepVectorTimingTests:212–245](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/DpoStepVectorTimingTests.cs#L212-L245). Do not copy the historical issuer and do not weaken production admission.

Qualification: before46/46, after46/46, optimizer0→1, a nonzero delta of the adapters, unchanged base/reference. A/B must have one carrier, the same raw predicted IDs/ranks/NLL/loss, named adapter values and the state of optimizer/RNG. The result answers for the preservation of the acquired answer and for the cost of the update; it does not declare the acquisition of a new rule or generalization. A new post-update DPO-forward for the sake of one more loss metric is not assigned.

The area of the measurement is one StepVector with its regular publication; restore/readout/hash/export are outside the window. Take the allocated bytes through `GC.GetTotalAllocatedBytes(precise:true)` in a separate test process, with wall/CPU/GC/heap/peak working set next to them. The historical host had additional diagnostics/callbacks; native A/B are compared with each other, not with the absolute allocation of the historical host. The export of the current optimizer/RNG after the window must not start the model. Get the native policy/metrics filenames through `DpoTrainer.BuildPolicyCheckpointFileName(1)` / `BuildMetricsFileName(1)` in the arm-owned `state/dpo`, do not invent incompatible RNG names.

**The budget of one arm:** 1 DPO-update,4 training forwards (2reference+2policy),2 backward,2 diagnostic TRAIN forwards. A+B:2updates,8training forwards,4backward,4diagnostic. There are 0 Producer/SFT/EXAM/Generate/teacher calls. One learning receipt per arm; a repeat of assertions/report reads it without training.

The new contract tests are **9 cases**, without model/optimizer:

| Name | Condition and independent oracle |
|---|---|
| `FrozenValues_PreserveDataAndStorage` — Fact | A[2,3]=[1,2,3,4,5,6], B[3]=[0.5,−1,2], both frozen. Output[0.5,−2,6,2,−5,12], RequiresGrad=false; after a mutation of the input arrays the output is the former one |
| `FrozenRankOffset_PreservesRightAlignment` — Fact | A[2,2,3]=1..12, B[2,1]=[2,3]. Output[2,4,6,12,15,18,14,16,18,30,33,36] |
| `RequiresGradCombinations_PreserveBackward` — Theory,4cases | The inputs of the first Fact, flags FF/TF/FT/TT. With at least one true, upstream[1..6]: dA=[0.5,−2,6,2,−5,12], dB=[17,29,45]. Grad appears only at the requested inputs. FF checks the absence of trainable result/leaf grads without Backward |
| `FrozenInvalidShapes_PreserveErrors` — Theory,2cases | A[2,3],B[1,2,3] is a rank violation; A[2,3],B[2,2] are incompatible dimensions. Both frozen; the former ArgumentException |
| `PreCancelledFrozenBroadcast_Throws` — Fact | A[4097],B[1],both frozen, a token cancelled in advance. OperationCanceledException before the first multiplication; cancellation is not removed from the fast path |

The contracts check the native `MultiplyBroadcast` directly. They are not singled out as an independent "experiment without training" and do not replace the learning Fact; this is the protection of concrete code from the real training path.

## 5. Existing tests and what to do with a failure

**No existing fresh failures were reproduced here.** Before/after, preserve the following four native checks, their assertions and original tolerances:

| Full name after `LlmFromScratch.Tests.` | Decision |
|---|---|
| `LoraTests.TensorOps_MultiplyBroadcastBackwardReducesPerRowScale` | Preserve the reference/finite-difference oracle; it protects the trainable B reduction |
| `LoraTests.TensorOps_MultiplyBroadcastBackwardReducesGammaAcrossRows` | Preserve the summation over rows and the gamma gradient |
| `LoraTests.RmsNorm_BackwardMatchesReferenceForInputAndGamma` | Preserve both analytical gradients of the normalization |
| `LoraTests.LoraAttention_AllProjectionBGradientsMatchFiniteDifferenceThroughFinalNorm` | Preserve the link of q/v and the final norm; do not weaken the tolerances |

The source is [LoraTests:696–920](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/LoraTests.cs#L696-L920). No existing test must expect the fact that a map is allocated with a frozen input: the public contract is values/gradients/errors. If B breaks one of these tests, mend the guard/the indexing/cancellation in the assigned method, not expected. If A does not start because of native build prerequisites, apply only the same A/B order [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite); record the root cause separately and do not declare baseline PASS.

The exact existing filter is an OR of the four full names with the operator `FullyQualifiedName=`. The contract filter is `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.FrozenBroadcastContractTests.`; the learning exact filter is `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.FrozenBroadcastLearningTests.RestoredPostfixDpo_PreservesLearningState`. Discovery must show **4existing +9contracts +1learning=14 cases** on each side; absent or extra cases are an error of the filter, not a reason to launch the whole suite. These four existing tests use small native operations/finite difference and do not assign DPO/SFT updates.

## 6. Native A before the change, B after; commands and artifacts

Follow [03§9 native-ab-transfer](03-test-and-execution-contract.md#native-ab-transfer): one checkout `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`, sequential native product A/B. `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and `Compare-NativeAB.ps1` are **planned common helpers**, not commands that exist at the current SHA. First implement their contract and the same tests/fixture/helper on the original production; record `$baselineCommit`. Carry out A, save the terminal receipt. Only then change the assigned branch of `MultiplyBroadcast`, make `$candidateCommit`, carry out B. Do not create a temporary checkout or a switch of the algorithm.

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-FBM -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

After the completed A and a separate product commit:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-FBM -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

For each stage the runner does one `dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -t:Rebuild`, one discovery of the assigned 14cases, then **existing → contracts → learning**, three separate test processes, all `-c Release --no-build`. In total 2Rebuild/2discovery/6test processes; a new model is trained only in the two assigned learning Facts. The A/B tests/helpers/fixtures/csproj are the same; the permitted product diff is only `TensorOps.MultiplyBroadcast`. In B check the loaded native TensorCore/TransformerModel/DPO DLL Location/SHA/MVID and the source SHA; a stale A assembly is a build defect, not parity.

Watchdog:15min for Rebuild,15min for the learning process,5min for each existing/contract process. A deadline does not add updates; an unfinished stage stays a named unfinished/failed, without an auto retry and without an unfounded declaration that the process was killed.

Output: `artifacts/fbe/FIX-FBM/attempt-0001/`; subpaths `baseline/A`, `after/B`, `contracts/A`, `contracts/B`, `learning/A`, `learning/B`. Before the work CreateNew `intent.json`; B separately creates `candidate-binding.json`, linking the exact SHA and the original intent. In an arm: `ownership.json`, `status.json`, TRX/stdout, `native-assemblies.json`, `input-manifest.json`, `before.json`, `after.json`, `train-cost.json`, `adapter-delta.json`, optimizer/RNG snapshots, completed/not_reached counters. After B the read-only comparer makes `comparison.json` and the Russian `report.md`; a new Forward for the sake of writing up the report is forbidden. With an already existing output read ownership/status: wait for a live handle; use a terminal one; register an unfinished foreign/lost owner as a defect. Do not delete, do not overwrite and do not assign attempt-0002 on your own.

The passing of the candidate requires the preservation of the learned state/contracts and a measured allocation advantage of **native** B. Do not make a flaky CI assertion "B is necessarily faster by 0.535%": the percentage is historical, the timing is not confirmed. If a fresh native pair does not show a useful improvement, keep the facts and the status "native benefit not reproduced", without new automatic runs; do not erase the historical gain. Any other useful measured improvement is also recorded on its own axis together with the deteriorations.

## 7. The link with prompt→domain and the limits of application

FBM does not change router/KNN, the choice of the domain, authority or the verdict. In [FIX-E2E](20-prompt-domain-e2e.md) its native TensorCore can become part of the already chosen documentation learner. Connect it only after the decision on the transfer; use the former route/the assigned learned state and evidence, do not add a new TRAIN of mixed topics. If the target route chooses another profile or the graph has no fully frozen broadcast at all, the size of the FBM gain is unknown. A check of the routing does not replace the measured DPO training of this card. A new independent router/E2E launch is not assigned by this card.

## 8. The historical prompt for the executor and the completion

~~~text
The historical entry of the task of 02.11.2026; do not copy it as a current order. Read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/42-frozen-broadcast-map.md and its current section current-q31-boundary. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

ID FIX-FBM; the Russian report: artifacts/fbe/FIX-FBM/attempt-0001/report.md.
The executing model is the default of the current session. Read AGENTS/CLAUDE and 02/03.
Skills in docs/skills: architect-behavior-classifier-SKILL.md,
trainable-architecture-decision-SKILL.md,phase-planning-SKILL.md,
plan-review-SKILL.md,code-examination-SKILL.md,test-integrity-SKILL.md,
experiment-design-SKILL.md,prompt-patch-authoring-SKILL.md,
human-communication-GLOSSARY.md; the other mandatory roles are in 03§4.
The task is only the chosen ID and the conditions of the present card; do not widen the scope.
S0=h512-postfix-one/v1; referenceB0;freshDPO0→1;0bootstrap/new DPO.
One canonical root C:/Projects/llm_mvp_core; A before the product diff,B after.
Only the map of a fully frozen MultiplyBroadcast changes; the gradients stay the former ones.
Any measured useful improvement is a success on its axis/profile,accuracy does not have to grow.
Show the GC/time/CPU regressions; 46/46 is teacher-forced TRAIN, not EXAM.
Wait for the same process/handle until the terminal with the regular wait-tools in this same turn;
intervals ≤60 seconds, no blind polling/new watcher loops/repeated launches.
Do not end the turn instead of waiting. STOP/NEXT immediately stops the former ID:
it is forbidden to finish writing its report/tests/commit/cleanup. NEXT only from registry 01.
Do not delete the old experiments/results. The report is built from raw, without a repeated Train.
If new DPO are assigned separately: the generator is an external open Chinese model;
the selection in the role of the human and the quality evaluation belong to CODEX with astra 6 ultracode.
Do not pass the default executor off as an evaluation already performed by this model.
~~~

The waiting for an `exec` session is carried out through `write_stdin` of the same session_id; for a yielded functions-cell it is carried out through `functions.wait` of the same cell_id, only if it was really issued. Do not replace this with an immediate reading of files that are not ready yet. The limits, the exceptions and the mode terminal/deadline are in [03§5](03-test-and-execution-contract.md). At the date when the original plan was created, its native restore, tests and training **were not launched**; the later execution is described in the current section above.

</details>
