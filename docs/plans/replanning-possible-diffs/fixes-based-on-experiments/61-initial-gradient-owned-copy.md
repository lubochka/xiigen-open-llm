# FIX-IGC: remove the external copy of the initial gradient, keep the ownership of the data

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q28](01-registry.md#work-fix-igc). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

**The limit of Q28.** The standard DPO passes `logits.Grad` to `logits.Backward`. Here `initialGradient.Data.ToArray()` precedes the protective copy inside TensorStorage. When this part is changed, check the values and the ownership: after a write into the source array the computed gradient keeps its values. It would be an error to switch off the protective copy in all constructors or to make 66/66 on familiar rows a condition of the correctness of the ownership. [Call site](../../../../11.DPO/DpoTrainer.cs) · [Primary result of LFG01](../../../../experiments-v2/RP01-MICRO/LFG01/results-01/verdict.json).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-IGC: Suspend the common transfer.** There is a saving, but the claim "without significant deterioration" is not supported by the saved measurements.

- Accuracy: 66/66 training tokens are kept.
- Useful result: The median allocations per update 1 879 191 087.2 → 1 878 565 130.4 B (−0.03331%).
- Price and limitations: Peak 1 333 448 704 → 1 451 937 792 B (+8.89%); time 124 313.6508 → 148 449.0313 ms (+19.41%), the ranges overlap; CPU +9.20%.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-igc).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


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

For FIX-IGC the initial data, the doses, the model, the domain area and the owner's oracle are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-IGC. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-IGC. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification by the new audit of 27 October: FIX-IGC

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and its negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

25 October 2026. **A plan, not an implementation.** The ground is the successful resource axis of No. 66 `INITIAL-GRADIENT-COPY-QUALIFIED-01 / LFG01`, commit `a410e4534a4`; the source was checked on `51c19ba2de3`. The next ID is **FIX-LFT** from [the registry](01-registry.md). The executor is the model of the current session by default; the working directory is `C:/Projects/llm_mvp_core`. The topic/profile/recipient is C# documentation / D-T1,D-T2 / native Transformer q/v LoRA, a real DPO.

## What is measured

[Report](../../../../experiments-v2/RP01-MICRO/LFG01/results-01/report.md), [verdict](../../../../experiments-v2/RP01-MICRO/LFG01/results-01/verdict.json), six `run-*/arm-result.json`, [Lfg01Bridge](../../../../experiments-v2/RP01-MICRO/LFG01/Lfg01Bridge.cs) and [Sources.TensorCore.props](../../../../experiments-v2/RP01-MICRO/LFG01/Sources.TensorCore.props) connect A/B with the copies of the old `LF-03/{A,B}/Core/Tensor.cs`. The order is A B B A B A, 10DPOupdates/run. The raw start/final parameter hashes, 10step records, panels and optimizerStep10 matched; every TRAIN row is 33/33 before/after, the actual state changed. There was no full independent byte compare of all historical optimizer/checkpoint here.

| Metric | A → B | Conclusion |
|---|---|---|
| Median of allocated bytes/update | 1 879 191 087.2 → 1 878 565 130.4 | −625956.8bytes, approximately −0.03331%; a successful useful axis |
| Ranges of allocated | A1 879 187 220–1 879 193 823.2; B1 878 564 620–1 878 568 100 | Three points/arm, the ranges do not intersect |
| Median of wall/update, ms | 12 431.36508→14 844.90313 | An observed deterioration; the overlapping ranges do not give a causal percentage |
| Median of CPU/update, ms | 10 376.5625→11 331.25 | A deterioration in the observation |
| Median of process peak, bytes | 1 333 448 704→1 451 937 792 | The peak grew; allocated bytes do not equal live memory |

Chosen NLL D-T1/D-T2 became slightly worse in the same way in A/B: `.0001682954→.0001711616`, `.0001697296→.0001762845`. EXAM/free generation were not studied. The new qualified experiment does not make the former cold LF-03 with 0→0 valid retroactively.

## The exact native transfer and the proof

[00.TensorCore/Core/Tensor.cs:94](../../../../00.TensorCore/Core/Tensor.cs), `Backward(Tensor initialGradient)`: replace only

```csharp
Grad = new Tensor(initialGradient.Data.ToArray(), initialGradient.Shape);
```

by

```csharp
Grad = new Tensor(initialGradient.Data, initialGradient.Shape);
```

[Tensor constructor](../../../../00.TensorCore/Core/Tensor.cs) passes the data to [TensorStorage(float[])](../../../../00.TensorCore/Core/TensorStorage.cs), which **still makes its own `data.ToArray()`**. The assignment `Grad=initialGradient`, a removal of the storage copy, a change of the Shape, the DFS, the BackwardFunc, the accumulate/zero semantics are not in the diff. The call site in the real training is [DpoTrainer.BackwardLogProbs](../../../../11.DPO/DpoTrainer.cs), which ends with `logits.Backward(logits.Grad)`.

If C is an owned copy of the array x, the old chain C(C(x)) and the new C(x) give identical bytes without an alias with x. The constructor is synchronous; a change of the external x after the return does not influence Grad. For a coinciding `initialGradient == old Grad` the RHS is fully created before the assignment of the new Grad, the old bytes are also copied safely. This is not a support of a concurrent external write into the array during the copy; there was no such guarantee before either.

For DPO there are two sides of logits `[1,124,629]`, for each one float[] is removed: `4×124×629=311984` payload bytes, with the 24-byte header accepted for this runtime it is 312008; two arrays give 624016. The observed median difference of 625956.8 differs by 1940.8bytes. The cause of the remainder is not attested by a separate allocation trace; do not attribute it exactly to unknown objects. The size/header depends on the runtime; the formula explains the order and the scale, it does not give an exact CI threshold. The time complexity remains O(TV), and there is one copying instead of two.

**Not a duplicate of [FIX-AGC41](41-grad-accum-copy.md):** that plan removes the external copy in the first `TensorOps.AccumulateGrad`, this one only the seed in `Tensor.Backward(initialGradient)`. In the baseline/candidate of every factor the other algorithms are identical. Also do not switch on scratch60 or optimizer58 along the way. The sum of the savings of 04–07 from report 66 is arithmetic of separate experiments; there was no joint A/B of the four factors, therefore "0.065% is proven together" is not carried into the plans.

## The common learned start and the artifacts

The profile fully matches [60-BWS](60-backward-softmax-scratch.md): the ready `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/S0.weights.bin`, SHA `a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5`, 47899519bytes; **policy and reference=S0**, the DPO optimizer is fresh0, identical fresh native random streams. Do not import the SFT moments/RNG of the producer; do not repeat the acquisition. The native model/optimizer/RNG APIs and hashes are in 54§4 and 58§5.

The two source rows are `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFG01/train.jsonl`, SHA `abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41`; the future fixture `Tests/Fixtures/ExperimentFixes/v1/Igc/{train.jsonl,manifest.json}` keeps the bytes/config/material identities. The composition and the framing are not extended; a new topic/EXAM are not added. Before must be 33/33 on every row, otherwise a stop with a concrete fixture/load cause and not a 0→0 result or a new 1000-step producer.

The output of the new native transfer is `artifacts/fbe/FIX-IGC/attempt-0001/{contracts,learning}/{A,B}/`. The completed A/B and the checkpoints are read again, are not overwritten and are not trained anew for the sake of the serialization of the report.

## Tests that keep the mathematical and ownership contract

The new files: `Tests/ExperimentFixes/InitialGradientCopyContractTests.cs`, `InitialGradientCopyTransferTests.cs`; namespace `LlmFromScratch.Tests.ExperimentFixes`. Identical tests are compiled on the original and on the corrected native library, no new product API or reflection is required.

| New Fact | What to check |
|---|---|
| `CallerMutationAfterBackwardDoesNotChangeOwnedGradient` | A leaf root and a seed; after 1Backward change seed.Data. The Root.Grad bytes do not change, the arrays are not of one identity |
| `OwnedGradientMutationDoesNotChangeCaller` | After 1Backward change root.Grad.Data; the seed bytes are the former ones |
| `ExistingGradientCanBeUsedAsSeedWithoutAlias` | Pass `root.Backward(root.Grad)` with a Grad set in advance; the new Grad contains the same values, it is not an alias of the old one; 1Backward |
| `WrongShapeRejectsBeforeReplacingGradient` | A shape mismatch gives the former ArgumentException, the old Grad identity/bytes are kept; 0Backward graph traversal |
| `SeededGraphKeepsDerivative` | x=[2], y=Scale(x,3), seed=[5] →y.Grad=[5],x.Grad=[15];1Backward,0optimizer |

Keep the three existing [TensorCoreTests](../../../../Tests/TensorCoreTests.cs): `Backward_AddOp_GradPassedToBothInputs`, `Backward_MultiplyOp_GradIsOtherOperand`, `Backward_MatMul_GradMatchesPyTorchReference`. They give 3unseeded Backward/stage, 0model forward/optimizer and do not replace the new seeded ownership coverage.

Do not claim now that failing tests were found: they were not launched. In the future a failing alias/gradient/shape test is a regression and not a reason to weaken the oracle. Only an expectation of an extra allocation is changed, if such a test really exists; it must check a separate owned storage and the actual resource gain and not two copies as a mandatory behaviour.

## The finite native A/B and the link with E2E

The exact contract filter of the common runner (one process/stage, eight Facts):

```text
FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyContractTests.CallerMutationAfterBackwardDoesNotChangeOwnedGradient|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyContractTests.OwnedGradientMutationDoesNotChangeCaller|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyContractTests.ExistingGradientCanBeUsedAsSeedWithoutAlias|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyContractTests.WrongShapeRejectsBeforeReplacingGradient|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyContractTests.SeededGraphKeepsDerivative|FullyQualifiedName=LlmFromScratch.Tests.TensorCoreTests.Backward_AddOp_GradPassedToBothInputs|FullyQualifiedName=LlmFromScratch.Tests.TensorCoreTests.Backward_MultiplyOp_GradIsOtherOperand|FullyQualifiedName=LlmFromScratch.Tests.TensorCoreTests.Backward_MatMul_GradMatchesPyTorchReference
```

The ready commands of the future execution; the SHAs are pinned in the common/factor order described below, the values are not selected from another's result:

```powershell
Set-Location C:/Projects/llm_mvp_core
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-IGC -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
# Only after the native diff; the completed A is not repeated.
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-IGC -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
```

The common future `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` according to [03](03-test-and-execution-contract.md) receives the PlanId `FIX-IGC`. First, on the old native code, the common tests/fixtures and `$baselineCommit` are pinned; Baseline is completed. Then exactly the named one-line diff in the same checkout, `$candidateCommit`, Candidate with the ready A. No worktrees/reset/copy learner. Stage/SourceRoot/BaselineCommit/CandidateCommit and the commands are recorded above.

Learning filter: `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.InitialGradientCopyTransferTests.NativeQualifiedLearning_RecordsArm`. It performs 10native StepVector/arm from the common S0, alternating D-T1/D-T2. Each stage has a contract process: 5 new +3existing facts, then 1learning Fact. In total 2Rebuild, 2discovery, 4test processes, 18test-case executions; discovery checks 9cases/stage, 0tests is an error.

The total expense of A+B: 20DPOupdates/optimizer applications, 80training forwards, 40training backward, 16scoring forwards; the contracts add 14tiny Tensor.Backward, 0optimizer and 0model calls. Acquisition/SFT/Generate/teacher=0. All diagnostic/readback/formatter operations run on ready artifacts, outside the measured10-step window with an unchanged publication/logging.

Compare the A/B final parameter bits, the full portable optimizer states, the typed RNG, all 10step records and 33/33retention; the actual adapters must change, the frozen base/reference must not. Record the native assembly/source hashes, the runtime, the shapes of the seed and the resource deltas. The final checkpoint is already created by the learner; the native optimizer/RNG writers are used outside the window, without a new update. A useful allocation gain is recognized as a success of the axis, while the wall/CPU/peak/NLL deteriorations stay next to it. If in the new native A/B the gain is not confirmed, write exactly that, without an automatic collection of more repeats.

In [20-E2E](20-prompt-domain-e2e.md) this is a computation of an already selected neural handler; a ready receipt does not prove the quality of the selector. There are no new routing queries, H512 loads and training for the sake of this link. The exact skills/Russian report are in 03. After the launch use a blocking wait of the original handle; do not end the turn instead of waiting, do not poll the file often and do not create unnecessary work. An error of the report is not a reason to repeat the training. **STOP/NEXT is immediate**, the transition goes only by the stable ID of the registry; do not delete old results. Now only this document is implemented.

> Note of 22 November 2026 (executor): the transfer is performed by exactly the assigned edit of one line in `00.TensorCore/Core/Tensor.cs`, the method of the backward pass with a given initial gradient: the external `ToArray` of the seed is removed, and the array of the seed is now given to the constructor of the tensor as it came. The traversal of the graph, the order, the backward pass without an initial gradient, the work with the shape, the semantics of errors and the unconditional copy inside the storage of the tensor were not changed. It was checked by the source that the constructor of the storage `TensorStorage(float[])` copies the input array unconditionally (`00.TensorCore/Core/TensorStorage.cs:21-24`) and that the path of this line goes precisely through it (`00.TensorCore/Core/Tensor.cs:39-47`, `Storage = new TensorStorage(data);`): so the removed copy was the second one in a row, and the ownership stayed as before. The absence of shared memory is proven by the new check `Tests/ExperimentFixes/InitialGradientOwnedCopyTests.cs` in the form of the ordinary caller: the tensor is passed its own gradient, as the preference trainer (`11.DPO/DpoTrainer.cs:1770`) and the common trainer (`04.TrainingLoop/Trainer.cs:449`) do: the gradient of the input equals the initial gradient multiplied by the factor of the graph, what was written is neither the tensor nor the array of the calling side, and a corruption of the array of the seed after the launch does not change what was computed. The control of sensitivity is four corruptions with a rebuild in the Release mode: a direct assignment of the seed turns red in line 101, a substitution of the seed by ones in line 90 (expected 5, actual 1), a removal of the call of the derivatives at the nodes in line 95, a stop of the copy in the storage of the tensor in line 102; a literal return of the former behaviour stayed green, and this is expected, because the removed copy was precisely superfluous. The existing checks of the backward pass were run by addressed method filters: the three named here, `Backward_AddOp_GradPassedToBothInputs`, `Backward_MultiplyOp_GradIsOtherOperand`, `Backward_MatMul_GradMatchesPyTorchReference`, and also twelve checks of precisely the changed path with a given seed from `LastAxisMeanBackwardTests`, `AttentionTransposeStrideTests`, `GradBLocalityContractTests`, `FrozenBroadcastContractTests` and `RmsRowReductionContractTests`, in total 15 filters, 22 cases, all green. The price numbers recorded in this file, a memory peak of plus 8.89 per cent and a time of plus 19.41 per cent, were accepted by the owner on 22 November 2026 and are not gates; the historical number was not remeasured here, and this transfer made no counters, comparisons of arms, medians and measurements of time. The evidence: `artifacts/fbe/FIX-IGC/q28-initial-gradient/console.txt` and the subfolder `steps`. No commit was made.
