# FIX-LFT — reuse the transposed frozen matrix during training

<!-- TRANSFER-AUDIT-2D66E13-20261123:START -->
## Current at 2d66e13 — The series is connected; restore the admission between lessons

**The connection of the series is already done in 504b6c2; do not write it again.** The ordinary IncrementalTrainer calls ExecuteSeries, the product executor calls TrainSupervisedNextTokenSteps. The explicit mapping of the modes, one copy of the token IDs/mask per lesson and the native cancellation d9c869c are kept.

**The open remainder is the between-lesson right to make changes.** IncrementalTrainer:861–887 replaced the per-step AcquireMutationPermit by one permit around the whole series. This is not equivalent to the former contract. ServerOwnedLegalTrainingTeacherAdmissionAuthority.AcquireMutationPermit:1617–1681 checks epoch/live/disposed only when it issues; BeginRevocation:1272–1292 changes epoch/Revoked at once, DisposeLease:1835–1844 sets Disposed, while an already issued MutationPermit only decreases ActivePermitCount at release. There is no long Monitor lock for the time of the permit. If the right is revoked after lesson 1 and cancellation is not triggered separately, lesson 2 inside the common permit will continue; the former issuing before lesson 2 would have refused. This is a conclusion from the code, the audit did not perform a separate runtime repeat. With a null admissionLease the former Noop permit is in force; the conclusion concerns the route with a real admission.

**The minimal repair:** one frozen scope remains per series; the permission covers each actual native step. Pass from ContinuousLearning a narrow callback for getting an IDisposable (a proposed extension, not an already existing API), call it inside the loop before the step and release it after the step. The policy remains with the existing authority; the original LEGAL_TRAINING_ADMISSION_REVOKED must reach the caller and not turn into the common SUPERVISED_ADAPTER_TRAINING_FAILED. Remove the common permit around the series. A Boolean/check that releases the right before the update is insufficient: the step being executed must be counted by the drain.

**A sufficient check:** the two former small lessons, after the first one a revoke or a Dispose without cancellation; the second does not perform an update, the active permits are at zero, the frozen owner is released. The existing termination by cancellation does not replace this case. Do not prove the cache, the kernel, the server parser, the native formula and the original experiment anew.

**A refusal does not mean a rollback of the whole series.** Before the start of the execution, unusable material gives zero updates. A revocation/cancellation/error after the first successful lesson does not cancel it automatically. The summary of TrainSupervisedNextTokenSteps now wrongly promises the return of an array with a non-finite loss; the actual single steps throw. Correct this comment in the same small repair without adding an unreachable check. Hypothesis 33 about finite gradients/rollback remains independent; the test of the finiteness of the loss does not close it.

This block supersedes only the outdated order to connect the caller and the contradictory statement that one right per series kept all per-step guarantees. The other accepted results and limitations are kept.

[The detailed audit and the continuation queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/07-series-continuation-label-audit.ru.md).
<!-- TRANSFER-AUDIT-2D66E13-20261123:END -->


<!-- SERVER-SERIES-AUDIT-4106932-20261123:START -->
## The current remainder after 64b8f1e and 4106932 — the ordinary consumer of the series

**Current on 23 November 2026, the head 4106932ca7c759543993d67cb11663c27842de33 was checked.** The native masked/unmasked series is accepted in 64b8f1e: distinguishable refusals of the target material and a narrow contract of zero work are already done. The server choice of the mode, published as the draft a2b6e0dd, is accepted in 4106932: the descriptions are corrected, an explicitly set AllTargets is checked separately from a missing key. Do not implement these completed parts again and do not assign a repeated experiment to them.

The setting XIIGEN_CONTINUOUS_LEARNING_SUPERVISED_TARGET_MODE already exists. For a composition that is switched on, the exact AllTargets/ResponseTargets are admissible; its absence keeps AllTargets, a wrong string gives the existing configuration refusal before the plan of the composition. The setting enters the real server request and is already read by the ordinary IncrementalTrainer. The earlier lower blocks about a "proposed key", a native series that is not accepted and the absence of server selection are the history of their own slices, not a current task.

**The next minimal transfer:** IncrementalTrainer:801–837 / ProductionSupervisedTrainingStepExecutor → the already finished TrainSupervisedNextTokenSteps. The ordinary caller so far calls single native steps. Pass the prepared token IDs, the weight and the same mask of each lesson; map SupervisedTargetMode to SupervisedStepTargetMode explicitly, reject an unknown value. The frozen scope does not choose the objective. Keep the per-step AcquireMutationPermit, the cancellation checks, the finite-loss refusal and the release of the owner at all exits. One batch call with the loss of these boundaries is not enough; a global cache and a DPO owner are not assigned.

**The ownership of the training material:** the token IDs and the mask must remain unchanged from the capture of the material/identity until the end of the series. A check that the length is right, the values are binary and not all are zero does not protect against a change of [0,0,1] to [1,0,0]. Use the already prepared collections of one owner; if a concrete caller allows an external write, capture the material once at the boundary of the preparation. Do not copy it at each Forward and do not add a check of all weights of the base.

**The minimal acceptance:** the same short series of two existing lessons through the ordinary caller, the selected mode and the exact mask reach the steps, there is one scope per series, the current boundaries of permission/cancellation/refusal are kept. Do not prove the native owner, the formula, the five negative cases and the server parser again. After this take the next permitted card according to the queue and the main registry.

**The limit of the evidence:** the new server test uses the real Resolve/request and the ordinary session builder/native SFT inside the test factory; the whole activated ModelServer and the real DPO are not checked by it. This is a limit of the evidence, not a new break of the implementation. The 5/5, 10/10, 7/7, 198/198 and 84/84 reported by the author are not the audit's own runtime PASS. The six failures of the server composition and the 267 warnings remain a separate reported debt; a search for the missing mode names in the log does not by itself prove the independence of the causes. A repeat of the wide set for the sake of this audit is not assigned.

[The fresh analysis and the full list of the continuation](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/06-server-mode-fcc9fae-delta.ru.md). This upper block supersedes the former order to finish the acceptance of 8fd14fb; its original analysis is preserved in the history and in report 05.
<!-- SERVER-SERIES-AUDIT-4106932-20261123:END -->


<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q29](01-registry.md#work-fix-lft). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-LFT: Suspend the common transfer because of the training time.** It entered the list because of memory. CPU is the same, but the training clock time got worse by >5%; one short run does not establish the cause.

- Accuracy: After preparation 2/2 training ones; after the window A and B 2/2. Exam 1/2, no gain is shown.
- Useful result: Allocations 13 631 888 → 12 124 496 B (−11.06%).
- Price and limitations: Time 16.4268 → 17.9350 ms (+9.18%). Peak +0.70%; the new cache is 249 856 B.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-lft).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE/LEARN:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality. Keep the assigned lesson/RowId and before→factor→after by the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-LFT the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-LFT. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-LFT. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification by the new audit of 27 October: FIX-LFT

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**Clarification of the execution, 27 October 2026.** A check of repetitions on one matrix will miss a faulty global cache. Use the already assigned lifecycle: finish the owner, change the base in a permitted way, open a new owner and compare with an uncached oracle; then cold-load the former full state. Two graphs alive at the same time go through backward in the reverse order and do not share a rewritable scratch. A reset of the moments or repeated 250updates after the restore are forbidden; the primitive/learned call budgets of §7 are preserved.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Status: **a plan, not an introduction**. The ground is the qualified repetition of №02, `NEURAL-FROZEN-TRANSPOSE-RETRAINED-01 / FTR01`, published in `f12e190b47`. This is a new candidate: the former exclusion of the cold LFT01 did not take this repetition into account. The next ID is **FIX-AGC**, the order is defined by the [registry](01-registry.md). The working directory of the future executor: `C:/Projects/llm_mvp_core`; the model of the executor is the one configured by default, without a forced replacement.

## 1. The measured ground and the limitations

Primary files: [A.json](../../../../experiments-v2/RP01-MICRO/FTR01/results-01/A.json), [B.json](../../../../experiments-v2/RP01-MICRO/FTR01/results-01/B.json), [verdict.json](../../../../experiments-v2/RP01-MICRO/FTR01/results-01/verdict.json), [report.md](../../../../experiments-v2/RP01-MICRO/FTR01/results-01/report.md). The execution is [Program.cs:83](../../../../experiments-v2/RP01-MICRO/FTR01/Program.cs#L83); its [Runner.csproj](../../../../experiments-v2/RP01-MICRO/FTR01/Runner.csproj) compiles copies of LFT01. This is a proof of the factor in an experiment, not an already introduced native correction.

Both arms acquired TRAIN `0/2→2/2` in 250 native SFT updates; the four measured updates preserved `2/2`. TRAIN NLL `2.3840828715→2.3331911820` equally in A/B. EXAM stays `1/2`, both predicted labels are `-`: the mastering of the general rule of the sign is not proven. The acquisition loss stream, the starting weights/optimizer/readouts, the four subsequent losses and the final weights/optimizer/readouts coincided; the frozen hashes did not change, the trainable weights changed.

| Axis for four updates | A: transpose every time | B: cache | Conclusion |
|---|---:|---:|---|
| Allocations, bytes | 13 631 888 | 12 124 496 | −1 507 392, about −11.06%: a useful measured success |
| Retained bytes of the cache | 0 | 249 856 | Additional live memory |
| Cache misses / hits | 0 / 0 | 8 / 24 | One initial transposition for each of the eight matrices, then reuse |
| Wall, ms | 16.4268 | 17.9350 | A deterioration in this short observation |
| CPU, ms | 15.625 | 15.625 | There is no measured improvement |
| Process peak, bytes | 45 010 944 | 45 326 336 | +315 392; the peak of the whole process, not only of the window |

The GC counts are the same. Do not turn the allocations into "the memory of the process fell" or into a promise of a speed-up. The historical observation after 400 updates with TRAIN1/2 does not prove that stopping at 250 is optimal: this is not a comparison of two equally attested S0 in the given A/B.

## 2. Where to transfer and why RequiresGrad alone is not enough

The native recipients:

- [00.TensorCore/Layers/Linear.cs](../../../../00.TensorCore/Layers/Linear.cs), `Forward(Tensor, CancellationToken)`: now every call does `TensorOps.Transpose(Weight.Value,0,1,...)` and then MatMul.
- [10.LoRA/LoraLinear.cs:112](../../../../10.LoRA/LoraLinear.cs#L112): the base projection calls this Linear. Transpositions of the trainable A/B of LoRA **must not be cached** between updates.
- [03.TransformerModel/LlmModel.cs](../../../../03.TransformerModel/LlmModel.cs): the ownership of the model, the load of the base/adapter checkpoint and the life cycle of the model scope.
- [04.TrainingLoop/Trainer.cs:67](../../../../04.TrainingLoop/Trainer.cs#L67), `TrainSupervisedNextTokenStep`: the consumer of the scope in a series of SFT updates. DPO is connected only by a subsequent separate transfer with its own proof; do not extend this budget to it.

`Parameter.Value` has a getter, but the Tensor stores mutable values. `RequiresGrad=false` forbids the computation of the gradient, **not the writing of weights at LoadWeights or through storage**. A cache by the object reference and this flag without a lifetime contract is wrong.

The chosen boundary of the transfer: **an explicit scope of an immutable base for a model that belongs to the trainer**, switched on only between the load of the common S0 and the completion of the assigned four SFT updates. The ordinary `Linear.Forward` outside the scope keeps the current semantics. Do not add global static counters/flags from the experimental copy to the product.

1. Add an internal `FrozenLinearTransposeScope` in `00.TensorCore/Layers/FrozenLinearTransposeScope.cs`: `Open(IEnumerable<Linear>)`, `Dispose()`. Every selected Linear gets an internal reference to this scope; `Linear.Forward` requests its detached transpose. The table owns an entry by the identity of the Linear, only for the frozen allowlist; the creation is lazy. A cancellation before the publication of an entry leaves no partial tensor. In `00.TensorCore/Layers/Module.cs` add an internal traversal of the registered modules with the elimination of duplicates by object identity; it is needed for all eight frozen Linears, including the FFN/head, not only for q/v. Do not traverse the model through reflection in the product.
2. In `03.TransformerModel/LlmModel.cs` add an internal `ExecuteWithFrozenBaseTransposes<T>(Func<T> action)`. Under `_adapterMutationSync` it checks that there is no active scope, marks `_frozenBaseTrainingActive`, traverses the Linears, opens the scope, calls the action and in the finally removes the scope/flag. In `04.TrainingLoop/Trainer.cs` add a concrete owner of the series `TrainSupervisedNextTokenSteps(LlmModel model, AdamW optimizer, IReadOnlyList<SupervisedTokenStep> steps)`; the new public readonly DTO `TrainingLoop.SupervisedTokenStep(IReadOnlyList<int> tokenIds, float weight)` stores the token IDs and the weight, the batch returns `float[]` loss in the original order. The owner calls the named operation of the model once and the former `TrainSupervisedNextTokenStep` for each element. This is the SFT consumer of the new path; the former single API stays without a cache. For the access between assemblies add exactly `InternalsVisibleTo("TransformerModel")` in `00.TensorCore/AssemblyInfo.cs` and `InternalsVisibleTo("TrainingLoop")` next to the existing friends of LlmModel; before applying them reconcile the AssemblyName of these native csproj. Do not make the scope public and do not permit a new global friend to all assemblies.
3. Before the entry the load/attachment are finished. The explicit active-scope guard refuses **before the first write** in both overloads of `LoadCheckpoint`, both of `LoadAdapterCheckpoint` and in `ExecuteAdapterMutation` (it covers attach/rebind/unfreeze through the mutation lease). Take into account the native private readers that are called by these entrypoints: the guard stands before the reading with a subsequent copy, not after it. The reentrancy of the C# lock does not bypass this guard: a callback of the same thread gets a refusal; another thread is serialized and can load only after Dispose. This transfer introduces no new merge/reset entrypoints. A direct change of `RequiresGrad=true` on a concrete matrix makes the Linear remove its cache entry and use a fresh Transpose; this is checked separately. Do not hash and do not compare all values of the base at every Linear call. At a hit only identity/layout/RequiresGrad/allowlist are checked according to §7.1; the immutability of the values inside the series is ensured by the contract of exclusive ownership and by the guards of the regular entrypoints.
4. The new batch owner requires exclusive ownership of the model and the base for the whole time of the call. Raw external writes into the public Tensor.Data inside the series are not supported, including sequential writes between Forwards, not only concurrent writes. A lock alone does not prevent such writes, and the metadata stamp does not detect a change of the values; calling code that does not ensure exclusive ownership uses the old single API. This is a limitation of the API, not an assumption that the Tensor became immutable. The scope must not be given outside and continued after the return of the owner.
5. Dispose clears the references; the next independent training scope, a load of another checkpoint, another instance of the model or a trainable base do not inherit the old transposes. There is no autograd history, optimizer moments or logits in the cache. Bias and LoRA are computed as before. Outside the new owner the Linear stays fresh; it is forbidden to switch the cache on automatically for all callers by `RequiresGrad=false`.

Such ownership is a mandatory part of the future diff. If it turns out during the implementation that the narrow owner does not cover a write of the base, keep the default path and mark the part that was not transferred. Do not declare the experimental saving a proof of the safety of a global cache.

**The limit of the new measurement:** the scope, the owner, the traversal of the Linears and the guard entrypoints are necessary parts of the future native implementation. Their total cost was not measured by the historical FTR01. The A/B window must include the entry/exit of the owner, the misses and the guards; the historical −1 507 392 B are not promised to this variant automatically. Do not add a per-hit full-base bit validation or a persistent cache from another design: this is another factor.

A published detached transpose is immutable. Dispose removes the references of the owner, but does not change the storage that the created graph still needs. The exclusive ownership of the model for the time of the series is an explicit premise of the new API; raw external writes into the mutable Tensor.Data inside the series are not supported. The old single API remains available without a cache.

## 3. The mathematical ground

For a constant matrix W every access uses one and the same Wᵀ. The materialization of the transposition does not change the numbers and the order of MatMul; a repeated reading of the same detached Wᵀ preserves the forward and the gradient by the input. The gradient by W is absent only in the chosen frozen mode. For the changing A/B of LoRA the condition is not met.

With k accesses to an m×n matrix the transfer replaces k copyings of mn elements each by one copying and the storage of mn elements. Over the eight matrices of FTR01 the sum of the useful payload is 249856bytes; three repeated accesses give a minimum of 749568bytes of eliminated payload copies. The measured difference of 1507392bytes is larger: it also contains structures/temporary allocations of the implementation of Transpose. The whole measured number must not be derived from the payload formula alone. The equality of the arithmetic supports the priority of the candidate, but does not prove a decrease of wall/peak.

The area of applicability is models with a repeatedly used immutable base, including this LoRA SFT profile. In the given experiment the topic is C# result sign; no conclusions about the domain router, AST, POS or translation follow from it.

## 4. The exact state and the minimal future test

The fixed configuration from the raw: byte BPE without merges/EOS, V256/C64/H64/L1/Q4/KV2/FF176, RoPE10000/RMS1e−5; base seed62001, LoRA seed62002, stream `frozen-transpose-probe-v1`, q/v r4/alpha8/dropout0. This is the **model under test**, not a choice of the model of the agent.

TRAIN is strictly two rows: `C# result sign: 9-4 =`→`+`; `C# result sign: 4-9 =`→`-`. EXAM: `8-3`→`+`, `3-8`→`-` with the same framing. The materialization of the sequences and Observe come from the named Program, without a change of the spaces and the tokens. EXAM does not take part in the acquisition or in the choice of the stop.

`results-01` contains JSON/hashes/logs, **there is no saved full S0**. `CaptureState()` in Program saves a snapshot in memory for the hash; a hash does not restore the moments. Therefore it is forbidden to write that a ready FTR donor already exists, or to replace it with a weights-only state of another experiment.

Assign the only future store: `C:/Projects/llm_mvp_core/Tests/Fixtures/ExperimentFixes/v1/FTR01/S0/`. The files of the future bundle: `model.bin`, `optimizer.bin`, `rng.json`, `tokenizer.json`, `manifest.json`; the manifest stores the recipe, named weights, shapes, dtype, source identity, the SHA of each file, the optimizer step250/moments, the data cursor (T1 is the next), the readouts TRAIN2/2 and EXAM1/2. The model: `LlmModel.SaveCheckpoint/LoadCheckpoint` after coinciding topology/adapters are created. AdamW: `ExportPortableState(named bindings).ToBytes()` → `AdamWPortableState.FromBytes(...)` → `TryImportPortableState` with **four named trainable bindings of the new model**; a refusal of the import is not replaced by a fresh optimizer. The owner-bound `CaptureState/RestoreState` is not transferred between instances. RNG: `LlmModel.CaptureRandomState(topologySha, loraIdentitySha,250)` → typed `LlmModelRandomStateSnapshot` JSON → `RestoreRandomState(snapshot, identity)`. The identity SHA are taken from the built canonical topology/LoRA config of this profile and are recorded in the manifest; do not use the hashes of H512. Dropout0 is not a permission to invent a historical RNG: this is a new native bundle saved once with its own receipt.

First read this **concrete** bundle. If it is already suitable, there are no 250 new updates. If it is absent, a separate producer assigned in advance inside the permitted future implementation makes **one** preparation of exactly 250updates, with the cache disabled, LR.001, AdamW(.9,.95,decay0,eps1e−8), clip1, batch1, accumulation1, T1/T2 alternately. Its only process gets CreateNew ownership and a terminal receipt; complete and pin the bundle/hashes **before the baseline input commit and the intent are recorded**. The Candidate never starts the producer. Save the full S0; check 2/2 and the compatibility. If this is not met, then `fixture_not_qualified`, do not continue up to 3000 and do not change LR/seed. The primary experiment admitted 3000, but this is not the budget of the new transfer. An unsuitable bundle that already exists is not overwritten and is not silently replaced by a new preparation.

The concrete future producer: `Tests/ExperimentFixes/FtrLearnedStateProducerTests.cs`, method `CreateQualifiedS0Once`, namespace `LlmFromScratch.Tests.ExperimentFixes`. The common `Run-NativeAB.ps1` gets a stage `PrepareFixture` only for FIX-LFT: it checks the assigned path, returns a suitable completed bundle without build/Train, and when it is absent performs one Rebuild, an exact discovery and one process with the filter `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.FtrLearnedStateProducerTests.CreateQualifiedS0Once`. The ownership is `artifacts/fbe/FIX-LFT/prepare-0001/`; a repeated entry reads the receipt or waits for its handle. The producer is not included in the learning/existing filters and is not executed in B. After it the bundle/input hashes and the baseline commit are recorded; its build does not replace the mandatory baseline Rebuild.

Then independent A/B restore **one and the same** full S0, including the AdamW step/moments. 4SFT updates each, T1,T2,T1,T2 with the same parameters; A is the original native code without a scope, B is the new native owner/scope. One new preparation of at most 250, a measurement of 8updates, no DPO/Generate/external teacher. With a ready S0 the whole training budget is 8updates. The pre/post readout in each arm is 4TRAIN/EXAM prompts before and 4 after, in total 16 scoring forwards. The producer has 4 cold and 4 terminal readouts; with a fixed 250updates the intermediate panels at every 25 are not assigned. This is a minimal new test recipe, not a replay of all historical diagnostics. The contract assertions read the raw again without Train; four additional learned restore/oracle forwards are counted explicitly in §7.3.

Save `C:/Projects/llm_mvp_core/artifacts/fbe/FIX-LFT/attempt-0001/` according to the common harness: `intent.json`, `{contracts,learning}/{A,B}/`, `comparison.json`, `report.md`. The four B-only contracts have separate receipts, in A they are marked `not_applicable`, not a false PASS. Do not create a runtime-owned output in advance if the native writer requires CreateNew. An existing complete A/B is read, a live process is waited for; artifacts are not deleted for the sake of a rerun. The measured window includes the entry/exit of the scope and the initial misses, it does not include the preparation and the diagnostic forwards. The parity of losses/weights/optimizer/readouts is mandatory, together with 2/2→2/2 and the parameter updates. A useful reduction of allocations is enough for a success of this axis; show any wall/CPU/peak deteriorations next to it.

## 5. The tests and the repair of the expectations

The new future tests in `Tests/ExperimentFixes/FrozenLinearTransposeTests.cs`, namespace `LlmFromScratch.Tests.ExperimentFixes`:

| Test | Checked property |
|---|---|
| `Scope_ReusesFrozenTransposeAndPreservesInputGradient` | B-only:2fresh Linear forwards +2scoped forwards,4Backwards,0optimizer. Compare the output/input gradient; the second scoped call is a hit |
| `TrainableWeightAndLoraUpdates_BypassFrozenCache` | B-only:2Linear and 2LoraLinear forwards with a direct controlled write of the trainable matrices between them;0Backward/optimizer. Neither the trainable base nor the A/B of LoRA freezes |
| `LoadAndUnfreeze_InvalidateOrRejectBeforeMutation` | B-only after the learning receipt:4readouts of the restored final B according to §7.4 and 2Linear forwards at the unfreeze;0Backward/optimizer. Reentrant LoadCheckpoint/LoadAdapterCheckpoint/ExecuteAdapterMutation inside the scope are rejected before the write; the base changes only outside the scope, after Dispose a restore is permitted |
| `DisposeCancellationAndSeparateModels_DoNotShareCache` | B-only:4Linear forwards, including one cancelled before the materialization;0Backward/optimizer. There is no global entry, partial tensor or reuse by another model |
| `NativeSft_FromQualifiedS0_PreservesTrajectory` | The described 4updates/arm, the native A/B parity, the correctness 2/2 and the resource readouts |

In the first new scope test pin rectangular data: X shape[2,3] = [−0.4,0.2,0.7,0.1,−0.3,0.9], W shape[2,3] = [0.3,−0.2,0.5,−0.6,0.4,0.1], bias=[0.05,−0.07], upstream G shape[2,2] = [0.2,−0.3,0.7,0.4]. An independent scalar oracle computes XWᵀ+b and GW; compare with the fresh and the scoped paths with the tolerance `1e−6+1e−5·abs(expected)`, keeping the exact A/B state assertions of the training test. Before each of the four comparisons use an independent X or zero its gradient: an accumulation of the previous backward must not replace GW. The oracle does not call a new Linear/model and does not add Forward/Backward to the already assigned four. A check of one and the same wrong result of two paths is not enough.

Keep the current `Tests/LoraTests.cs`: `LoraLinear_Construction_DoesNotMutateBase`, `LoraApplicator_ValidApplyFreezesBaseAndOwnsOnlyCanonicalAdapterParameters`, `LoraAttention_AllProjectionBGradientsMatchFiniteDifferenceThroughFinalNorm`, `LlmModel_BaseOnlyCheckpointWritesVersionTwoAndRoundTrips`, `LlmModel_LegacyLoadIntoAttachedModelPreservesAdapterValues`. Distinguish the already existing mutation/restore checks and the new training test; do not additionally run the whole LoraTests for the sake of this factor.

If the check of the number of Transpose calls fails, replace only the outdated expectation of repeated work by a check of one-miss + reuse **inside the scope**. Outside the scope the old contract is preserved. Do not weaken the numeric, finite-difference, base-immutability, cancellation and checkpoint assertions. Do not formulate the measurement of allocations as an exact machine-independent requirement −1507392; the permanent test checks the absence of a repeated materialization, the native A/B report shows the actual useful axis.

## 6. The execution after a separate permission for the implementation

The common lifecycle, the skills, the Russian report, the native assembly provenance, the exact discovery and the way of waiting are in [03](03-test-and-execution-contract.md); they are applied without a search for alternative projects. Use the already planned common `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` and do not create one more runner. Extend it with the concrete PlanId `FIX-LFT`, SourceRoot, the two measured stages Baseline/Candidate and the conditional stage PrepareFixture. This entry must still be implemented; the commands below **are not an existing ready capability**. `$baselineCommit` and `$candidateCommit` are full checked SHAs of the stages according to 03§9, not values chosen arbitrarily by the model:

```powershell
Set-Location C:/Projects/llm_mvp_core
# Only when a full suitable S0 is absent; before $baselineCommit is recorded.
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-LFT -Stage PrepareFixture -SourceRoot C:/Projects/llm_mvp_core
# Pin the common tests/fixture inputs and get $baselineCommit according to 03§9.
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-LFT -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
# After the native diff, in the same checkout; do not perform A again.
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-LFT -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
```

One targeted Rebuild/discovery per stage. **A:** the five listed existing methods and the learning Fact with the old 4-step call. **B:** the same 5existing, then the learning Fact through the new batch owner, then the four new scope contracts. A performs two sequential exact-filter runs, existing5, then learning; B performs three: existing5, learning, then contracts4. Every Fact is executed once; do not rely on the xUnit order. The restore contract reads the final B only after the terminal learning receipt. The test source is common before the baseline; the new APIs are called through a narrow lazy reflection bridge only in B, their absence in A does not break the compilation/discovery. It is forbidden to put the cache scope into the baseline in advance for the sake of compiling the tests. The learning Fact of each stage writes only its own receipt; Compare reads them after the terminal of B.

The full additional expense of existing5:0optimizer updates, the finite-difference method gives 28 model Forward +4Backward per stage, 56/8 in all. The four new B contracts:14Linear/LoraLinear calls (one is cancelled before the computation),4learned-model forwards,4primitive Backward,0optimizer; do not count the nested primitive calls of ordinary model forwards separately as new model runs. The main learning is 8updates/8native backward,16scoring forwards, plus the optional **one-time** producer250updates/250backward,4cold and 4terminal readouts. The full sums and the split of the model/primitive Backward are in §7.3. Keep the categories separate; do not include these tests in the resource window. Discovery checks the exact method names, not a wildcard of the whole LoraTests. Do not connect an experiment-copy DLL instead of the native one and do not repeat the fit for the sake of formatter/restore assertions.

The processes without the producer: 2Rebuild,2discovery,5test processes (A:existing then learning; B:existing then learning then contracts with a reading of the final B),16test-case executions: 6 in A and 10 in B. When S0 is really absent, add **one** producer Rebuild/discovery/test process and one producer case, and do not secretly enlarge each arm. The preparation does not measure the useful factor and gets no success of its own.

At a run stay in the task until the terminal state. Use the available blocking wait of the original handle, not a frequent polling of a file, a second monitor or invented parallel work. If the tool returns a session ID, wait for exactly it by the regular wait; the expiry of one waiting does not mean the death of the process. Before a restore/repetition check the original handle, the exit and the saved artifacts. A correction of the formatter/path does not require new training. A direct instruction of Luba to stop or to go to another ID is carried out at once; the old experiment is not continued under the guise of reporting. These rules do not permit a run now: the current stage is only planning.


**STOP/NEXT:** stop the former card immediately; it is forbidden to first finish its report, mend the tests, do commit/cleanup or one last run. At NEXT go to the exact ID from the current registry. Historical quotations are not a live command. The default model of the executor, the Russian report and a bounded wait of the original handle≤60 seconds are according to 03; do not create a new process instead of one that is still alive.

## 7. The missing conditions of a protected native transfer

This section supplements the **internal scope + batch Trainer owner** chosen in §2. There is no second public scope and no new chain of forward overloads. The clarifications from `82860557802f4f5cf3065010011c50056d07dc25` are included: exclusive ownership of the immutable base, the guards of the regular writers and the metadata stamp; a per-hit full-base bit scan is not part of this factor. The historical saving does not prove the cost of the new native owner.

### 7.1. The entry, exclusive ownership and old graphs

The entry is bound to the instance of the Linear, the reference of `Weight.Value`, the reference of storage/Data, both dimensions and strides, and a consistent row-major length. Dimensions/strides are stored as its own metadata values, not as mutable references. The cache is applicable only to a rank2 frozen W from the allowlist with a supported contiguous layout. At a hit this stamp and RequiresGrad are checked, without reading every float of the base, a hash or a comparison with the transpose. Equality of the length does not prove equality of the shape. With an unsupported layout the former native path is in force, not a new interpretation of the storage.

When the reference, shape/strides, RequiresGrad or the allowlist do not match, remove the entry and use a fresh result of the former Transpose; a malformed shape keeps the former error. A new entry is published only after a fully successful construction. Do not change the old detached tensor in-place, do not reuse its storage as a scratch and do not return it to a pool at Dispose: a live previous graph keeps its content for backward. A cancellation is checked at the entry and by the regular Transpose at the materialization; a partial entry is not published. A trainable W and the A/B of LoRA are not cached.

Inside an active owner the values of the selected frozen matrices do not change. Raw external writes between Forwards violate this contract and get no promise of detection; the ordinary single-step API remains the path for callers without such ownership. The regular LoadCheckpoint/LoadAdapterCheckpoint/ExecuteAdapterMutation inside the owner are forbidden before the write. After Dispose a load and a change of the base are permitted, and the next scope begins with an empty cache. The native A/B includes the owner, the traversal of the Linears, the misses, the metadata checks and the guards; the historical −1507392allocated bytes and +1.5082ms are not promised. If the useful axis is not confirmed, record the result; do not switch off the regular guards and do not add a per-hit scan as a second untested factor.

### 7.2. The real assemblies and the only owner

The native projects are [TensorCore.csproj](../../../../00.TensorCore/TensorCore.csproj), [TransformerModel.csproj](../../../../03.TransformerModel/TransformerModel.csproj), [TrainingLoop.csproj](../../../../04.TrainingLoop/TrainingLoop.csproj). They have no AssemblyName override of their own; the preflight checks the evaluated names TensorCore/TransformerModel/TrainingLoop. In TensorCore [AssemblyInfo.cs](../../../../00.TensorCore/AssemblyInfo.cs) already has the friend Tests; LlmModel has LoRA and Tests. Keep them, add only the two exact friends from §2. Do not make the scope public for the sake of the access of the trainer and do not create a reflection traversal in the product.

The traversal of the registered modules by identity includes the eight base Linears of the L1 profile: q/k/v/o, gate/up/down, lm_head. The new public `Trainer.TrainSupervisedNextTokenSteps` opens **one** internal model scope around the four former `TrainSupervisedNextTokenStep`; it returns four losses without a repeated Forward. Its fixed list of steps is created before the owner. The single-step API and inference outside the scope keep the old semantics. The active-scope guard in the load/mutation entrypoints is mandatory even under a reentrant lock.

This native batch owner does not require the introduction of FIX-MC. The binding with the server-owned SFT transaction is performed only after a separately accepted MC and within the limits of the already assigned E2E; it is not secretly added to the LFT diff or budget. The DPO owner is not connected. The Scope/gradient tests and the native SFT capture check exactly the new Trainer owner; they do not prove the server wiring, which has not been performed yet.

### 7.3. One donor, the serialization, the scheduler and the full budget

The only address is `Tests/Fixtures/ExperimentFixes/v1/FTR01/S0/` from §4. The only producer is `FtrLearnedStateProducerTests.CreateQualifiedS0Once` and the stage `PrepareFixture` of the common runner from §4/6. A separate Prepare-FrozenTransposeStart.ps1 is not created. The producer is called only when the bundle is absent, before the baseline input commit/intent; the Candidate never repeats it. Another folder or an unsuitable existing bundle does not permit a silent new fit. The historical FTR01 stores the hashes/JSON of the results, not an already available full donor.

The format of the optimizer is `AdamW.ExportPortableState(canonicalBindings).ToBytes()` with the native `FromBytes/TryImportPortableState` after the final adapter attachment; an owner-bound state and JSON float moments do not replace a portable state. `rng.json` in §4 is a **typed JSON snapshot**, not a file of the strict binary writer. Do not call `RepositoryOwnedDpoRandomStateFile.WriteCreateNew` with the name rng.json: that API requires its own `BuildFileName(step)`. Save `JsonSerializer.SerializeToUtf8Bytes(snapshot)` and read `JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(bytes)` with the same default options, with a check of null and of the presence of all mandatory fields. The native carrier [LlmModelRandomState.cs](../../../../03.TransformerModel/Randomness/LlmModelRandomState.cs) is a public positional record; such a restore and IReadOnlyList are supported by the [constructor contract](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/immutability) and the [table of collections of System.Text.Json](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/supported-types#systemcollectionsgeneric-namespace).

The round-trip compares FormatVersion/Algorithm/TopologySha256/LoraConfigurationSha256/RandomStateStep by values and `Entries.SequenceEqual`: the record equality of the whole Snapshot does not prove the content of the IReadOnlyList after deserialization. Each entry keeps AdapterKey/StreamDomain/InitializationSeed/DropoutSeed/ConsumedCursor; the last three fields remain ulong, without a JS Number/double. The fixture separately requires `RandomStateStep==250`: the native RestoreRandomState checks only that the step is not negative. Then call `RestoreRandomState(snapshot,new LlmModelRandomStateIdentity(topologySha,loraSha))`, which checks the identity and the full slot mapping before the cursors change. This carrier contains the RNG of the adapters; it does not replace the optimizer, the trainer counter or the data cursor. The manifest binds the actual file SHA, the config/topology/LoRA identity, the four trainable binding keys, the optimizer step250, the cursor and the readouts. Dropout0 does not replace the saving of the state.

Historical producer TrainingConfig: batch1/seq64, warmup0, **TotalSteps3000**, minLR=maxLR=.001, clip1, accumulation1, decay0. The external budget is strictly 250updates: TotalSteps3000 does not permit a continuation. The measured Trainer has **TotalSteps4**, supervised counter0 and a restored AdamW step250. The LR is constant. It is forbidden to substitute the optimizer step for the trainer counter or to take the scheduler of H64-404. After the four measured updates the full final A/B bundle has AdamW step254 and an RNG snapshot RandomStateStep254; the restore contract reads these 254, while the check of 250 above refers only to the original S0. The counter of the new measured Trainer is 4 in this case.

| Category | Model.Forward | Model Backward | Primitive Forward attempts / Backward | Optimizer updates |
|---|---:|---:|---:|---:|
| One optional producer:4cold+250training+4qualified | 258 | 250 | Do not add those nested in the model separately | 250 |
| Main A+B:4updates and 8scoring per arm | 24 | 8 | Do not add the nested ones separately | 8 |
| The five existing Facts on A and B | 56 | 8 | Do not add the nested ones separately | 0 |
| The four new B-contracts, including the learned restore/oracle | 4 | 0 | 14 /4; one Forward is cancelled before the computation | 0 |
| **With a ready donor** | **84** | **16** | **14 /4** | **8** |
| **The maximum when the donor is absent** | **342** | **266** | **14 /4** | **258** |

The existing finite-difference Fact really does 28Forward+4Backward per stage: the B sizes q4/k2/v2/o4, two numeric Forwards per element and one analytic Forward/Backward per projection. The other four selected existing Facts do not call Model.Forward/Train. This is a conclusion from the bodies of [LoraTests.cs](../../../../Tests/LoraTests.cs), not a new run. The metadata stamp and the scalar-oracle assertions add no Forward. No other seeds, panels, repeats or increase of the dose.

### 7.4. The exact test map, baseline compatibility and the restoration

The learning and the four contract Facts from §5 are in `LlmFromScratch.Tests.ExperimentFixes.FrozenLinearTransposeTests`; the producer is assigned separately in §4. The common harness and test source are created before the baseline. There are no direct references from the common source to DTOs/methods that do not exist yet: the narrow **lazy reflection bridge** resolves in B only `TrainingLoop.Trainer.TrainSupervisedNextTokenSteps`, `TrainingLoop.SupervisedTokenStep` and the internal scope seams for the contract tests. A performs the former four single-step calls, B requires the batch API before the training and calls it exactly once; the absence of the API in B is a FAIL, not a quiet fallback. The arm label chooses the expected source contract/output, not the algorithm of the learner. The Tests are already friends of the native assemblies, but this does not permit a compile-time reference to an API that is absent in A.

The learning exact filter: `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.FrozenLinearTransposeTests.NativeSft_FromQualifiedS0_PreservesTrajectory`; discovery exactly 1. Then come the Candidate exact filters of the four named contract Facts of §5; there is no common class filter that repeats the learning. The Existing5 are started exactly by the names of §5, the finite-difference is not added a second time. Before the comparison a terminal learning receipt, TRAIN2/2 before and after, 4actual updates/arm, the equality of the trajectories and the full state are required.

`Scope_ReusesFrozenTransposeAndPreservesInputGradient` uses the data and the scalar oracle of §5 in the planned 4primitive Forward/Backward. For every Forward there is an independent X with RequiresGrad=true. Two scoped graphs are alive at the same time; after their Forward close the scope and perform their backward in the reverse order, checking that the saved detached storage and GW are unchanged. These are the same four Backward, without an additional call for the sake of Dispose. In the load/unfreeze Fact 2Linear calls and **four** model readouts are planned, all with `training:true`, without Backward/update, after the main B receipt:

1. Load an independent model from the full final B; inside a new internal owner perform the first Forward on one TRAIN row.
2. Finish the first owner. Only outside any scope change one finite float, chosen in advance, of the frozen Weight of an allowlisted Linear and save its new bits for the check. Open a new owner with an empty cache, perform the second Forward on the same TRAIN row and close this scope. The first lookup of each selected Linear is a miss, the new entry does not borrow the storage of the old scope; this is checked on the same calls, without an additional Forward. A change of the base inside an owner is not performed and is not considered a supported scenario.
3. On the same changed weights make the third, uncached Forward outside the scope; the logits must coincide with the second one. This is an oracle of a fresh scope after a change of the base, not a check of the detection of a raw write inside the series, not a fifth call and not a requirement that top1 changes.
4. Outside the scope restore the same full final B by the regular LoadCheckpoint and restore its optimizer/RNG state254; open a new scope and make the fourth Forward on the same row. The logits must coincide with the first one, the base bits with the original final B.

The reentrant load/mutation guard is checked inside the first owner before the write, without an additional Forward; the unchanged base/checkpoint bits are compared directly. Shape/stride/reference/RequiresGrad/allowlist are checked directly on the metadata entry-validation predicate without additional model runs. The content-bit predicate and the scenario of a raw external write inside the owner are excluded from this plan. The resource window is already closed, the main receipt is not rewritten. The cancelled primitive call is included in the 14attempts, the successful primitive Forward are 13. The Formatter/report/restore assertions do not cause a repeated fit.

**The prompt FIX-LFT:** The full current context: the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/55-frozen-linear-transpose-cache.md; fresh full reading of AGENTS/CLAUDE/skills — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1); the roles — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2); applicability and analysis of failures — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short list below is additional. Only the directly assigned ID/stage is performed; a documentary order does not permit a launch. PRIMARY, the full card's own examples, data, commands and budget are kept. the model of the executor is the default of the session; the skills architect/phase-planning/plan-review/code-examination/test-integrity/prompt-patch-authoring/human-communication are according to 03. One checkout, one chosen LFT, one donor of §4/7, a Russian report `artifacts/fbe/FIX-LFT/attempt-0001/report.md`. Keep the internal batch owner with exclusive ownership, the guards of the regular entrypoints, the immutable graph storage and the eight base recipients. Do not add a per-hit full-base bit scan and a persistent cache; do not promise the historical percentage after the native owner/guards are included. The budget of §7.3 is final, the producer at most once, 250. Any measured useful improvement is recognized on its own axis next to the regressions. Wait for the original live handle by a regular wait≤60s until the terminal state in the same turn; do not create a second monitor/a repeated run. A direct STOP/NEXT stops the old ID immediately, including the report/commit/cleanup. The next ID is taken only from 01, there is no automatic continuation. Do not delete the old experiments/results.

> Note of 22 November 2026 (executor): the transfer is performed in the way assigned in §2.
> Changed: the new file `00.TensorCore/Layers/FrozenLinearTransposeScope.cs`
> (a frozen scope with an entry by the identity of the layer, lazy creation and publication
> only after a fully successful construction); in `00.TensorCore/Layers/Linear.cs`
> the forward pass asks the open scope instead of the unconditional `TensorOps.Transpose`,
> and an empty answer and the absence of a scope mean the former call; in
> `00.TensorCore/Layers/Module.cs` an internal traversal of the registered
> modules with the elimination of duplicates by object identity is added; in `03.TransformerModel/LlmModel.cs`
> the internal owner `ExecuteWithFrozenBaseTransposes` is added; in
> `04.TrainingLoop/Trainer.cs` the batch owner of the series
> `TrainSupervisedNextTokenSteps` and the value `SupervisedTokenStep` are added, and the former
> single step is left without a memory; exactly two friends of the assembly are added:
> `TransformerModel` in `00.TensorCore/AssemblyInfo.cs` and `TrainingLoop` next to
> the existing friends of `LlmModel`. The assembly names are checked against the output paths:
> `TensorCore`, `TransformerModel`, `TrainingLoop` (§7.2).
>
> What determines the freezing: the cleared gradient flag of the parameter value.
> A parameter is born trainable (`00.TensorCore/Layers/Parameter.cs:21`), and
> the flag is cleared by the application of the overlay
> (`10.LoRA/LoraApplicator.cs:893` in `FreezeBaseParameters` and `:476`). The flag
> is taken from the code, not from the name. This flag alone is really not enough:
> `Parameter.Value` and `Linear.Weight` are read-only, therefore the matrix object
> of a layer is never replaced, and a check of "the same reference" cannot be
> a guard: only the numbers in the open array `Tensor.Data` and the flag
> itself can change.
>
> The found ways of changing the base matrix and what closes each of them: both entries
> of `LoadCheckpoint` (`:1095`, `:1106`, the write `Array.Copy` in `:1156`–`:1159` and
> `:1166`) and both entries of `LoadAdapterCheckpoint` (`:1194`, `:1215`, the write
> `:1267`–`:1270`) by a refusal before the reading with a subsequent write; the attachment,
> the rebinding and the unfreezing of the overlay through `ExecuteAdapterMutation` (`:428`)
> by a refusal before the lease is issued; the optimizer step is already safe, because
> `Trainer` selects only the trainable parameters; a direct write
> `RequiresGrad = true` by the removal of the entry and a fresh transposition at
> the access; a raw external write into `Tensor.Data` inside the series by a limitation
> of the API (exclusive ownership for the time of the series, otherwise the former single path) and
> not by a promise of detection. There are exactly five refusals, the reentrancy of the lock does not
> bypass them: a callback of the same thread gets a refusal by the ownership flag, another
> thread is serialized by the lock and can load only after the scope is closed.
>
> What proves the absence of silent staleness and of memory sharing: four
> new checks in `Tests/ExperimentFixes/FrozenLinearTransposeTests.cs` on
> the data pinned in §5 with an independent scalar oracle `XWᵀ+b` and `GW` and
> the tolerance `1e−6 + 1e−5·|expected|`; an unfreezing inside the scope throws out
> the entry; all five regular writers refuse, and the bytes of the base are compared before and after
> the refusals; the closing of the scope does not damage the storage that is read by two
> graphs alive at the same time with backward passes in the reverse order; the next
> independent scope and another instance of the layer do not inherit a foreign copy; a cancellation
> before the computation leaves no partial entry. Memory sharing is closed by the fact that
> the published copy is detached (`Transpose` with the cleared flag sets neither
> the flag, nor the children, nor the backward function), its storage is its own copy
> (`TensorStorage` copies the input array), the sizes and the strides are stored as separate
> numbers and not as references to the open shape arrays, and the copy is not given outside.
> The sensitivity control: six runs of corruptions within the limits of the changed
> place; five are detected by the checks. The honest reservations: a literal return of
> the former behaviour turned out GREEN in all numeric comparisons and in the comparison
> of the object identity; only the instrument that corrupts the remembered copy caught it; the removal
> of the freeze selection in one of the two points is not detected by any check;
> a matrix shape rewritten in place is provided for by the fingerprint, but is not covered
> by a check.
>
> The existing checks that were run (with addressed method filters, 12 of 12
> green): `TensorCoreTests.Linear_Forward_OutputShapeIsCorrect`,
> `Linear_WeightsRequireGrad`, `Linear_Backward_WeightGradNotNull`,
> `Transpose_Matrix_SwapsDimensions`,
> `Backward_MatMul_GradMatchesPyTorchReference`;
> `IntegrationTests2.Chain_ForwardBackwardStep_UpdatesLinearWeights`;
> `LoraTests.LoraLinear_Construction_DoesNotMutateBase`,
> `LoraApplicator_ValidApplyFreezesBaseAndOwnsOnlyCanonicalAdapterParameters`,
> `LoraAttention_AllProjectionBGradientsMatchFiniteDifferenceThroughFinalNorm`,
> `LoraAttention_ZeroDropoutTrainingAndInferenceForwardAreValueIdentical`,
> `LlmModel_BaseOnlyCheckpointWritesVersionTwoAndRoundTrips`,
> `LlmModel_LegacyLoadIntoAttachedModelPreservesAdapterValues`. The build
> of the test project in Release is without errors and without warnings in the changed
> files. The evidence: `artifacts/fbe/FIX-LFT/q29-frozen-transpose/console.txt` and
> the subdirectory `steps`.
>
> The price number recorded in this card (the training clock time +9.18%, the peak and
> the allocations) was accepted by the owner on 22 November 2026, it is not a gate;
> the historical number was not remeasured, no counters were set for the sake of checking it.
> The training Fact `NativeSft_FromQualifiedS0_PreservesTrajectory` and the comparison of the two
> arms were not performed: the assigned donor S0 does not exist, and this transfer
> did not create it. The executor made no commit.

## Addition of the audit of 22 November 2026 — the status of the native owner and the next step of the composition

The slice `299656ac7ab1efbd59615f1be39675efe5da7d76`. The primitive and the assigned native batch-owner are done: `Linear.Forward` reads the scoped transpose, `LlmModel.ExecuteWithFrozenBaseTransposes` owns the scope, `Trainer.TrainSupervisedNextTokenSteps` opens it for the series. Do not reopen the saved checks of the scope and the guards; the absence of the historical donor does not require repeating FTR01.

§7.3 correctly separates the server-owned SFT wiring from this transfer. In the live `ProductionSupervisedTrainingStepExecutor.Execute` a single call of `TrainSupervisedNextTokenStep` remains, therefore native-owner done does not mean reuse in the current ContinuousLearning. Include the next step in the existing work of MC on the owner of the series: gather the already prepared steps, hold one scope for the series, leave the former single-step fallback for a caller without such ownership. Do not add a DPO owner to this change.

Reconcile this with card 23 before the response mode is connected: the current series `Trainer.cs:357–403` performs only AllTargets, while the masked-step exists separately. The owner of the series passes the really selected target material to the corresponding ready step, so that after the mask is connected the series does not bypass the accepted reuse. The typed mode and the identity of the lesson stay with the composition of cards 23/MC; the frozen scope does not choose the objective.

The minimal check of the connection is one series of two small lessons through the ordinary owner: one scoped series is really reached, the frozen transpose is reused inside it, the chosen objective reaches every step. One addressed scenario is enough; a new proof of benefit, a new donor, a repetition of the historical A/B and bitwise traversals of the state are not assigned. The historical resource price is kept as an observation; do not claim a new measurement and a common effect with MS.

## Execution note of 23 November 2026 — the selected target material is brought to every step of the series

Done in this piece of work. A step of the series (`SupervisedTokenStep` in `04.TrainingLoop/Trainer.cs`) now carries the selected target material: the mode of the step and its mask. Both are additional initialization properties with the default value "all targets", therefore the former calls with two values (tokens, weight) compile as before and mean exactly the former mode. The owner of the series `Trainer.TrainSupervisedNextTokenSteps` routes every step inside ONE frozen scope to the corresponding already ready step: an ordinary one to `TrainSupervisedNextTokenStep`, one assigned "answer only" to `TrainSupervisedNextTokenStepMasked` with its mask. The primitive, the frozen scope, the traversal of the modules and the single steps did not change.

The decision about unfit material. A step assigned "answer only" with a mask that is absent, empty, of a mismatching length, non-integer or entirely zero gets a refusal BEFORE the scope is opened, next to the former check of the tokens, in the former way of this file (`ArgumentException` with the name of the series parameter and the number of the step). An unknown value of the mode and the contradictory material "all targets plus a mask" are rejected there too. There is no silent fallback to training on all targets for any unfit material: exactly such a fallback would have learned the task instead of the answer.

Proven by numbers, not by the absence of an exception. One addressed check in the series owner's own check file (`Tests/ExperimentFixes/FrozenLinearTransposeTests.cs`, the check `SeriesRoutesEachStepToItsReadyStepInsideOneFrozenScope`): the scope is opened once per series (inside an already open scope the series is refused with the code `LLM_FROZEN_BASE_TRANSPOSES_ALREADY_ACTIVE` at zero updates); the transposition is reused inside the series: the corruption of one cell of the frozen matrix, triggered exactly between the steps (after the first optimizer update), is not visible to the second step, and its number coincided with the number of the uncorrupted base and not of the corrupted one; the selected mode reached every step: the first step gave the number of the answer mask 0.693743, not the number of the former mode 2.1300564 and not the number of the task mask; the targets of the task do not take part in the loss, the divisor stayed the number of shifted targets; there are exactly two updates (the number of optimizer steps); the series without target material coincided bit for bit with two former single steps in all numbers of the model.

The limits of this note. There is no new measurement of the benefit, the memory and the time; the historical resource price remains an accepted observation and is not a gate. The consumer in continuous learning is not switched to the series: this is a separate junction that requires a separate decision about the exclusive ownership of the model inside the training transaction. A new donor of a saved trained start was not created, the historical comparison of the two arms was not repeated, the large corpus was not started.

## Contract facts of the ownership of the series tokens — 23 November 2026

**The invariant of the two enumerations.** The choice of the target mode lives in two enumerations: the carrier of the mode of a series step in the training module (`SupervisedStepTargetMode` in `04.TrainingLoop/Trainer.cs`) and the typed mode of the session composition (`SupervisedTargetMode` in `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`). Their values must be swept TOGETHER: a third value of the mode is either added to both or explicitly rejected at the seam between them by a loud refusal; there must be no silent mapping of a new value to the former mode "all targets".

**The ownership of the series material, clarified by the audit of 23 November.** The series copies the list of STEPS, but TokenIds and ResponseTargetMask remain references of the caller: an IReadOnlyList is not a snapshot of a mutable array. The check of the mask inside the native step confirms the admissibility of the shape, but not that the selected targets are unchanged: [0,0,1] and [1,0,0] pass the same checks and set different positions. Therefore the owner of the material keeps the tokens and the mask unchanged until the series is completed; this also rules out sequential changes between the steps. The next ordinary caller uses the prepared material that belongs to it; when there is an external mutable owner, one snapshot at the boundary of the preparation is needed, without copying at every Forward. A race in the current production caller is not established by this clarification. The diagnostic list that corrupts the frozen base in order to distinguish the reuse remains an instrument of the test; keeping such an instrument does not define the contract of the product API. An external write into the base inside a frozen scope is still not supported. There is no new measurement of the price of the snapshot and no new training campaign by this clarification.

The limits of this note: contract facts are recorded, there is no new work here: no new measurement of the benefit, the memory and the time was made, the historical resource price remains an accepted observation and is not a gate.

> Note of 23.11.2026 (executor): two boundaries of the ordinary training loop
> are preserved at the transition to the owner of the series of lessons
> `TrainSupervisedNextTokenSteps` (`04.TrainingLoop/Trainer.cs`), but different
> places hold them: the cancellation is held by the series itself, the refusal at a non-finite loss by the already ready
> single step. The new signature adds as the LAST one
> an optional cancellation token with a default value
> (`System.Threading.CancellationToken cancellationToken = default`), therefore without exception
> the existing callers stayed unchanged: all calls pass the former three
> arguments by position.
>
> The first boundary is the cancellation. It is checked BEFORE each lesson and AFTER each
> lesson, inside the only frozen scope, in the same way as it is done by
> the ordinary training loop of continuous learning
> (`14.ContinuousLearning/Training/IncrementalTrainer.cs`). The check of the target
> material stayed in its place and first: it stands before the opening of the scope, and
> the check of the cancellation is deliberately not put there: otherwise a token cancelled at the same time
> would hide unfit target material. The scope is closed at a cancellation by itself,
> because its owner holds the scope through `using` and clears the ownership flag
> in `finally` (`03.TransformerModel/LlmModel.cs`).
>
> The second boundary is the non-finite loss, and the series does NOT hold it: a non-finite number
> does not reach the series. Both ready single steps themselves refuse by a THROW with
> the words "Supervised next-token loss is not finite" before the number is returned, and
> before the throw they clear the gradients (the refusal of the ordinary ready step,
> `04.TrainingLoop/Trainer.cs`, lines 203-207; the refusal of the masked ready
> step, the same file, lines 372-376). Because of this throw the other lessons of the series are not
> performed, and the frozen scope is closed by its own `finally` at the owner
> of the scope (`03.TransformerModel/LlmModel.cs`, lines 508-513), that is,
> the required behaviour "the other lessons are not performed, the scope is closed"
> is ensured even without a separate branch inside the series.
>
> At the consumer this throw is considered non-fatal and gives the former refusal code
> of the training "SUPERVISED_ADAPTER_TRAINING_FAILED", while the cancellation is considered fatal and
> goes outside uncaught (the separation of the fatal and the non-fatal in
> the refusal classifier, `00.Core/SnapshotExceptionGraphClassifier.cs`, lines
> 26-37; the interception of a non-fatal training refusal,
> `14.ContinuousLearning/Training/IncrementalTrainer.cs`, lines 840-846).
> So both boundaries of the ordinary loop are preserved at the transition to the series: the same
> refusal code at a non-finite loss and the same cancellation that goes outside uncaught.
>
> A correction of this same piece's own former note: it said
> that at a non-finite number the series "stops immediately and returns
> what was collected, including this non-finite number as the last one". Such a branch was
> really written into the series, but it is unreachable, and therefore it is removed by this same
> piece as dead code that misleads a future reader. Not one
> check could cover it, and an unreachable branch is considered
> a defect in this project.
>
> A deliberately named narrowing of the former behaviour: there is one frozen scope for
> the whole series, therefore the caller holds the exclusive ownership of the model for the whole
> series and takes the permission to change the model once per series, and not for each
> lesson, as the ordinary training loop does. For a caller that needs the former
> step-by-step issuing of the permission the former single step
> `TrainSupervisedNextTokenStep` remains, which did not change by a single line.
>
> What the first boundary is proven by. One new check in the series owner's
> own check file (`Tests/ExperimentFixes/FrozenLinearTransposeTests.cs`,
> the check `SeriesStopsOnCancellationBetweenLessonsAfterOneUpdate`): a series of
> two lessons; the cancellation is triggered by the instrument that reads the tokens of the first lesson, at the moment when
> the step itself reads the tokens for the first time: this is already inside the scope and still before the update
> of the first step. The numbers: a refusal of the cancellation type; EXACTLY ONE optimizer update, and
> not two; the tokens of the second lesson were not read even once, that is, the series did not reach the second
> lesson. This check proves that the series stops in the middle of the series, but it does NOT
> distinguish which of the two cancellation checks fired: the check after
> the first lesson and the check before the second stand in a row, and after the removal of the unreachable
> branch there is literally nothing between them.
>
> At the same time two comments in the same check file, named by the audit
> of the owner, are corrected: the wording "there are exactly two updates" now tells the truth: two for
> the investigated series, while the whole check sets eight on a successful pass
> (the investigated series 2, two control single masked calls 1 each,
> the series in the former mode 2, two former single steps 2; the two refusal branches
> zero), and this is a count from the code and not a measurement; to the description of the technique with the corruption
> of the frozen base it is added that this is a diagnostic way to distinguish
> the reuse inside the check and that it does NOT mean support of external changes
> of the base inside a frozen series.
>
> The limits of this note. The consumer of continuous learning is NOT switched to the series:
> this is a separate next piece, it was not part of this work. A new measurement
> of the benefit, the memory and the time was not made; the historical resource price remains an accepted
> observation and is not a gate. The donor of a saved trained start was not
> created, the historical comparison of the two arms was not repeated, the large corpus was not
> started. The executor made no commit.

> Note of 23.11.2026 (executor): the very junction that the upper block
> of this card called the next minimal transfer is closed: the ordinary training loop
> of continuous learning NO longer runs single steps per lesson, but gives the whole
> series of lessons to the accepted owner of the series. The meaning for the product is one: one frozen
> scope covers all lessons of the series, therefore the transposed unchanged
> base is materialized once per series and not anew for each lesson. The owner
> of the series, its check of the target material, the frozen scope, the traversal of the modules and both
> single steps did not change by a single line: the training module was not edited at all.
>
> How it is connected. In the contract of the training step executor
> (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) the series method
> `ExecuteSeries` appeared, with a DEFAULT implementation right in the contract. The default
> body repeats today's behaviour of the loop step for step: the check of the cancellation
> before the lesson, the former call in the "all targets" mode and the masked one in the
> "answer only" mode, the refusal at a non-finite loss, the check of the cancellation after the lesson, the losses into
> an array in the original order. Exactly for this reason not one existing fake
> executor of the checks required an edit. The product implementation
> overrides the series method by one call of the series owner of the trainer and does not pass the adapters
> to the trainer: exactly the same boundary as in the two former single paths.
>
> The mapping of the two enumerations of the target mode is made explicit and lives at the seam between
> them, in the same contract file: the class `SupervisedTargetModeSeam` translates the mode
> of the session composition into the carrier of the step mode by the names of the values, and any other
> value gets a loud refusal with the name `SUPERVISED_TARGET_MODE_UNMAPPED`.
> This refusal is named PROTECTIVE with a reason: the question about the support of the mode stands earlier
> and lists the supported modes by values, therefore in the product an unknown
> value does not reach the mapping; the protection will turn red at once if a third
> mode is added to only one of the two enumerations.
>
> The preserved boundaries of the ordinary loop. The cancellation is checked BEFORE the series and AFTER the series
> in the same way as before, and inside the scope the owner of the series itself checks it
> before and after each lesson. The refusal at a non-finite loss is preserved, but it moved into
> the default body of the contract, with the same words as in the ready steps: over
> the returned array at the consumer it is absent deliberately: there it would be
> an unreachable branch, because the ready steps refuse by a throw before the number
> is returned. In the default body it is reachable, and this is not an assumption: the set has
> a check where a fake executor RETURNS a not-a-number and expects the former code
> of the training refusal. The throw is considered non-fatal and gives the former code
> `SUPERVISED_ADAPTER_TRAINING_FAILED`, the cancellation stays fatal and goes
> outside.
>
> A deliberately named NARROWING of the former behaviour: the permission to change
> the model is now taken once per series and not for each lesson, because one
> frozen scope covers the series and the caller holds the exclusive ownership
> of the model for the whole series. For one lesson the number of permissions did not change, and
> the ordinal numbers of the live permission checks in the set stayed the same.
> For a caller that needs the former step-by-step issuing the former
> single step remains.
>
> The ownership of the training material: the series is built from its OWN copies of the lesson tokens
> and of its mask: one snapshot per lesson at the boundary of the preparation, zero copyings per
> model pass. The reason is exactly the one that the contract facts of this
> card name: the check of the length, of being binary and of being non-zero equally lets through
> `[0,0,1]` and `[1,0,0]`, that is, a penalty of different positions.
>
> What this is proven by, in numbers. EXACTLY ONE new check was added
> (`Tests/IncrementalTrainerDpoWiringTests.cs`, the check
> `RepositoryOwnedColdStartTraining_ResponseTargetsLessonsReachTheSeriesOwnerWithoutSingleSteps`)
> on the existing test harness and the existing recording wrapper around the real
> product executor: two lessons arrived by one call of the series (series 1,
> single paths 0 and 0), the series carried two steps, both are named with the assigned mode,
> the masks of both lessons are exactly `[0,0,1,1]` and `[0,0,1,1,1]`, there are two losses and both
> are finite. The sensitivity control: in the routing of the consumer the former
> step-by-step routing was temporarily returned; the check turned red by a number, "expected 1, got
> 0", and not by a crash; the source was returned bit for bit (the fingerprint of the file coincided with
> the fingerprint before the corruption), the modification time was updated and the solution was rebuilt with
> `--no-incremental`, and only after that the conclusion was made. The honest limit of this
> control: the first corruption, in the product implementation of the seam, where the series was routed
> into single steps instead of the owner of the series, did NOT turn the new check red, because
> the wrapper sees only what the loop called it with; so the new check proves
> that the seam of the series is reached and that there are no single calls from the loop, but it does not prove
> by itself that the product implementation goes exactly to the owner of the series. This is
> recorded as a limit of the evidence and not as a closed axis.
>
> The runs on the rebuilt source: the build of the solution in Release
> `--no-incremental`: 0 errors, 267 warnings (the former reported number, not one
> of them in the edited files); the wiring of continuous learning 85 of 85 (it was 84,
> there is one new check); continuous learning 170 passed, 7 skipped, 177 in all,
> failed 0; the frozen transposition 11 of 11 (it was 11); the trainer 198 of 198
> (it was 198).
>
> The limits of this note. There is no new measurement of the benefit, the memory and the time;
> the historical resource price remains an accepted observation and is not
> a gate. The donor of a saved trained start was not created, the historical
> comparison of the two arms was not repeated, the large corpus was not started, the DPO owner
> and the global cache were not connected. The executor made no commit.

> Note of 23.11.2026 (executor): the between-lesson right to change the model
> is restored; this is exactly the open remainder that the upper block of this card
> calls the main one. The former piece of work replaced the issuing of the right before each
> lesson by one right around the WHOLE series, and this is not equivalent to the former contract:
> the right is checked only at the moment of issuing, therefore a revocation that happened between
> the lessons was noticed by nobody, and the second lesson updated the model already without the right.
>
> What was changed, in three files. (1) The owner of the series
> (`04.TrainingLoop/Trainer.cs`) got an OPTIONAL last argument, a way
> to take the right to change the model; inside the loop the right is taken before the lesson and
> lives until the end of the loop body, that is, it is HELD during the update
> of the weights itself and is not released before it. The order inside a lesson repeats the former
> training loop letter for letter: the right, the cancellation before the lesson, the lesson, the cancellation after the lesson,
> the release of the right. (2) The seam of the execution
> (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) got the same
> optional last argument in the contract method of the series and in the product
> implementation; the default body is preserved and takes the right in the same way, the product
> implementation passes the way to the owner of the series without changes. (3) The training loop
> (`14.ContinuousLearning/Training/IncrementalTrainer.cs`) no longer takes one
> right around the series: it gives the series a way to take the right, which calls the former
> issuing method of the former owner of the admission. There is not a single line of an admission policy of its own,
> the file of the owner of the admission is not edited.
>
> The one frozen scope per series is PRESERVED and is not split back: the series
> is still opened once, and this is proven by the number of calls of the series in
> the check.
>
> The original refusal code reaches the caller. This had to be solved separately:
> the refusal is born inside the series, the series can report trouble only by a throw, and
> the interception of non-fatal refusals turns any throw into the common code
> `SUPERVISED_ADAPTER_TRAINING_FAILED`. Therefore the original refusal with its code
> is remembered in a variable of the outer method, the series is interrupted by its own private
> exception type, and the interception first returns the ORIGINAL refusal. Before, until
> the transition to the series, an ordinary `return` from the loop over the lessons gave the same.
>
> The erroneous description of the native method of the series is corrected: it promised the return
> of an array with the non-finite loss as the last one. There is no such return: both ready
> single steps refuse by a throw before returning the number. Only the TEXT is corrected;
> no unreachable check was added for the sake of agreement with the former promise.
>
> What this is proven by, in numbers. EXACTLY ONE new check was added to the current file
> (`Tests/IncrementalTrainerDpoWiringTests.cs`, the check
> `RepositoryOwnedColdStartTraining_AdmissionRevokedBetweenLessonsStopsTheSecondUpdateAndReturnsTheAdmissionRefusal`):
> two former small lessons, the right is revoked by the real method of the real
> owner of the admission exactly between the lessons, the cancellation was NOT set. The numbers: EXACTLY ONE
> optimizer step (the first lesson performed the update, the second did not); there are two requests
> for the right, and not one; the series is called once, the single paths of the step zero times;
> the returned refusal code is the original `LEGAL_TRAINING_ADMISSION_REVOKED` and not
> the common training code; the draining task of the owner of the admission completed, that is,
> the active rights are zeroed; the frozen scope opens again, that is,
> it is released; there is no overlay file, that is, the new artifact is not saved.
>
> The control of the distinguishing power. The corruption is exactly the one that the card assigns: the right
> is returned as a single one for the whole series. The order is observed completely: the fingerprints before,
> the corruption, a full rebuild `--no-incremental`, the run, the restoration, the comparison
> of the fingerprints, the update of the modification time, the second full rebuild, the comparison
> of the freshness, the final run. On the corrupted code the check turned red by a NUMBER:
> `Expected: "LEGAL_TRAINING_ADMISSION_REVOKED", Actual: ""`. This means more
> than was expected: with one right per series the second lesson does not ask for the right at all,
> therefore the point of a revocation between the lessons does not exist, and the training goes to the end
> together with the second update and the publication. The restoration is bitwise: the fingerprint
> `a42ed70bdf0baf62564ecc0f2ee07222ee5fce47`, 64 296 bytes, matched. The freshness
> is proven by numbers: the newest source 1795458970, the built files 1795459005,
> 1795459024 and 1795459083.
>
> The honest limit of this control: the redness fell on the assertion about the code of the refusal and
> not on the counter of optimizer steps, because with the corruption the run ends
> with a success. The second update is proven by the fact that the training went to the end and
> published an artifact, and it is not read by a counter in the same run.
>
> The runs. The baseline one BEFORE the edit: the wiring of continuous learning 85 of 85, failed
> 0, exit code 0. The final one of the same set on the rebuilt source: 86 of 86,
> failed 0 (exactly one new check). The new check by its separate name: 1 of 1.
> The set of the frozen transposition: 11 of 11 (it was 11). The build of the solution
> `--no-incremental`: 0 errors, 268 warnings, not one in the edited files.
> The first run of the new check failed, and I do not hide this: `Assert.Single()
> Failure: The collection was empty`: my INSTRUMENT was wrong, the recording
> wrapper stores the losses only when the series returned an array, while an interrupted series
> does not return it; the expectation of the instrument is corrected to "zero losses" with an explanation
> of the cause, the distinguishing assertion about the optimizer step is not weakened.
>
> The limits of this note. The second case named by the card, the closing of the lease
> instead of a revocation, is NOT added as a separate data row: the closing of the lease is
> unreachable from the check, the training loop itself holds it, and the closing at the owner
> of the admission is closed to an external call. There is no new measurement of the benefit, the memory and the time;
> the historical resource price remains an accepted observation and is not
> a gate. The training was not started, the weights and the training sets were not changed, the donor
> was not created, the large corpus was not started. The file of the owner of the admission was only
> read. The executor made no commit and no push.
