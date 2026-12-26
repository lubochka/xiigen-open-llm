# 29. The locality of the computation of the right gradient of MatMul

**Q36 · Transferred.** The test passes a non-uniform incoming gradient and separately checks the accumulation and the batches. An intentional index error gave the value 17 instead of 18 in cell 1. The acceptance did not measure the time of the product training.

**A good example for the acceptance.** In the existing test compare the named cell with the analytical result and keep the check of the accumulation. **A bad example.** Attribute 61–63% to the whole product step or replace the check of the cell by the general fact that the weights changed. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q36>).

### What the accepted transfer confirms · 15 November

**A good example.** For Q36 the accepted transfer changes the order of the loops of the right gradient of MatMul. The measurement concerns this branch. A comparison of the computed gradient with the expected one on the small input provided confirms the computation. **A bad example.** Take a successful computation of the gradient for a problem correctly solved by the model, or train the model again only for the sake of the accepted order of the loops.

<!-- POST113-CURRENT-2026-11-02:START -->
## After P113: the numeric acceptance does not trust NaN

The common numeric comparator checks a finite expected/actual/tolerance and the errors before the final comparison. A positive lawful zero/finite gradient passes; a negative NaN/Infinity or one finite coordinate corruption is rejected even with the former argmax/norm. An overflow in the computation of the error is also invalid, do not widen the tolerance after the observation.

P110 checked the forward of a trained probe projection through an experimental adapter, not this arbitrary backward path. A transfer of the kernel into the existing ordinary owner requires its own full gradient/update parity; the equality of 16 classes and a wall speedup do not replace it. The training budget of the card stays its own; pure array controls add no model calls.

The basis: [the addressed plan 135](codex-135-post113-addressed-repair-plan-2026-11-02.md). The slice `21007e25ec3f6f6634dd8733fc8631ae267e518c`, 2 November 2026. This block clarifies the named conditions; the historical results, own data, the single factor, the training budget and the queue are kept. Spoiling a copy of a receipt does not assign new training or an additional reading of the model. The lower dated instructions apply in their original area; the new requirements do not make the old unobserved fields measured.
<!-- POST113-CURRENT-2026-11-02:END -->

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

For FIX-GB the source data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-GB. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-GB. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-GB

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

ID: **FIX-GB**. Status: **a plan of the transfer of GRADB-LOCALITY-01 / KGB**, documentation only. The checked slice is `7a9fa58d55127ae88e93cd5d71c24a579f730ca3`; the completed results were added by commit `6f0762405678bd45f8869dd63beb3af526a228e9`. The order and the next ID come only from [the registry](01-registry.md). The topic: **documentation of programs**, the profile C# / an explanation of the order of the arguments in a subtraction.

## 1. What was successfully measured

The primary sources: [A/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/experiments-v2/RP01-MICRO/KGB/results/A/metrics.json), [B/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/experiments-v2/RP01-MICRO/KGB/results/B/metrics.json), [report](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/experiments-v2/RP01-MICRO/KGB/results/report.md), [candidate](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/experiments-v2/RP01-MICRO/KGB/results/candidate.md). The old `A.blocked.json/B.blocked.json` refer to the former refusal before the training; do not delete them and do not mix them with the completed metrics.

| Indicator | A | B | Conclusion |
|---|---:|---:|---|
| Time of gradB, update 1 | 558.9294 ms | 209.0994 ms | **−62.5893%** |
| Time of gradB, update 2 | 570.4808 ms | 224.3966 ms | **−60.6654%** |
| The whole measured training cycle | 26 999.8673 ms | 18 495.4858 ms | An accompanying observation of one A→B |
| CPU of the cycle | 23 796.875 ms | 17 750 ms | An accompanying observation |
| Allocated bytes of the cycle | 3 765 261 568 | 3 765 294 024 | **A deterioration of +32 456 bytes** |
| Peak working set of the process | 1 552 293 888 bytes | 965 988 352 bytes | Not the volume of gradB itself |
| TRAIN D-T1 / D-T2, before and after | 33/33 / 33/33 | 33/33 / 33/33 | The full teacher-forced response sequences are preserved |
| DPO optimizer | 0→2 | 0→2 | Two real updates in each arm |

In each update 46 gradB calls and 123 420 672 multiply-add were measured. The total saving of the nested section is 695.9142 ms; it does not explain the whole 8.5-second change of the wall of the cycle. Do not attribute the whole wall/peak gain to one factor. There was one process per arm, the statistical stability is not studied.

The loss over the two steps `0.3575644 / 0.3298104`, the reward margin `1.1646881 / 1.2564831` and the final parameters matched in A/B. These are results of the step before the application of the corresponding update, not "after" accuracy. The adapter delta L2 is nonzero in both steps. The final file SHA is `554ac64bb4ce644d7c6d7102123081a17b967e2d8a6574703332710da3870546`; the adapter-value digest is `c804e021c00269bba4fc9cc109f86e6f18002afd551915efdf6cf904f0993121`. EXAM and free generation were not measured.

**Any measured improvement of a useful indicator counts as a success on this indicator and profile; a growth of accuracy is not obligatory.** Here the success is the time of gradB, which takes part in the training, with the acquired skill preserved. The deteriorations are shown next to it. The new plan does not require repeating the consumed KGB and does not pass the historical percentage off as an obligatory CI threshold.

**A correction of the interpretation of the budget:** [bridge:339–345](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/35.ExperimentsV2/Experiments/Rp01Micro/KGB/Common/ContinuousLearning/GradBExperimentBridge.cs#L339-L345) recorded `backwards=batches.Count*4`. Native [DpoTrainer:900–905](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/11.DPO/DpoTrainer.cs#L900-L905) makes two backwards per batch, and the raw timing confirms `Backward.CompletedCalls=2` in each step. In total **4 backwards per arm**, not 8. The original raw is preserved; the future receipt uses the actual timing.

## 2. Where to introduce it

The only algorithmic product diff is [00.TensorCore/Core/TensorOps.cs:679–698](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/00.TensorCore/Core/TensorOps.cs#L679-L698), the branch `b.RequiresGrad` of the method `MatMul`.

Change the order of the loops from `batch → inner → column → row` to `batch → row → inner → column`; before the inner `column` read `aValue = a.Data[aOffset + row*aCols + inner]` once. The accumulation stays:

~~~csharp
gradB[bOffset + inner * bCols + column] +=
    aValue * result.Grad.Data[resultOffset + row * bCols + column];
~~~

For each cell of B the sequence of the summation over batch/row is preserved. Preserve `bBatch = batch % bBatchSize`, the offsets, the shape, `AccumulateGrad`, gradA, the forward SIMD and the cancellation. Do not add a parallel reduction, a new formula, a transposition/a cache of the weights or the experimental `GradBExperimentTelemetry` into production.

The path of participation: [LoraLinear.Forward:112–125](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/10.LoRA/LoraLinear.cs#L112-L125) → q/v projections in attention → `LlmModel.Forward` → `DpoTrainer.StepVector` → backward → AdamW adapter update. This is a computation of real training, not a separate benchmark of multiplication.

FIX-LC, FIX-PD and FIX-TS change other sections. Their changes accepted in advance, if there are any, are the same in both arms and are recorded in the baseline SHA. Do not introduce them for the sake of FIX-GB, do not change the padding, the objective, the materialization, reference or LoRA. After a change of the common base a new resource number is not called an exact reproduction of the KGB percentage.

### 2.1. The mathematical update: the same full gradient and the conditions to check

[The new evidential insert of the original card at 858e984](https://github.com/lubochka/llm_mvp_core/blob/858e98452abdcbca43971bb00f749417ea659991/docs/plans/replanning-possible-diffs/experimets/cards/GRADB-LOCALITY-01.md#book-math-gradb-locality) refers to [Proposition9.22 and Theorem9.23, PDF334](https://github.com/lubochka/xiigen-planning/blob/0c5c0b2b9222cf1d0b94d0b5ed62b7480570b351/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0330-0334-ch09-sa-maps-and-low-rank-motors.md#proposition-9-22) and [the continuation of the proof, PDF335](https://github.com/lubochka/xiigen-planning/blob/0c5c0b2b9222cf1d0b94d0b5ed62b7480570b351/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0335-0341-ch09-motor-rank-anisotropy-and-bounds.md#theorem-9-23-continued). For C=AB, A of size m×k and B of size k×n we get G_B=AᵀG, where G=dL/dC. This is the ground for the preservation of the computed gradient; the speedup is established by the separate KGB measurements of §1, not by this formula.

**Application to the actual native broadcast.** For the stored B matrix q the code sums `(G_B[q])[r,j] = Σ over b with b % bBatchSize = q Σ over i A[b,i,r]·G[b,i,j]`. In [the source TensorOps:679–698 at 858e984](https://github.com/lubochka/llm_mvp_core/blob/858e98452abdcbca43971bb00f749417ea659991/00.TensorCore/Core/TensorOps.cs#L679-L698) A and the proposed B visit the summands of **each separate cell** in the former order batch/row; only the alternation of the work with different cells changes. Therefore the formula, the offsets and the order of the float accumulation are preserved at the same dtype/runtime/ISA. The algebraic equality over real numbers does not by itself permit rearranging the reduction, switching on a parallel/FMA implementation or weakening the numeric oracle.

The conditions of the proof are checked by the **already assigned** tests of §5 and not by new ones: `RightGradient_NonUniformUpstreamMatchesAnalyticalResult` checks the formula AᵀG; `BothGradients_PreserveAccumulation` checks the addition to the former gradient; `BatchedRightGradient_PreservesBatchMapping` and the existing broadcast finite-difference check offsets/reduction. The main native learning receipt of §4 checks the preserved 33/33 and the real adapter/optimizer updates. New fits, counters, thresholds and kernel benchmarks are not added.

[Remark9.24](https://github.com/lubochka/xiigen-planning/blob/0c5c0b2b9222cf1d0b94d0b5ed62b7480570b351/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0335-0341-ch09-motor-rank-anisotropy-and-bounds.md#remark-9-24) separately limits the conclusion about LoRA: a local formula/estimate of the rank does not prove the success of a concrete continued training. FIX-GB does not introduce a low-rank approximation, does not change the LoRA rank and does not reduce the number of lessons. The formula of MatMul does not depend on the topic, but the useful effect is measured precisely on the C# code-documentation S0; other domains are not qualified by this. The mathematics supports the existing priority FIX-GB→FIX-NH; the preceding ID is taken from the current registry 01, without a new ID and without a repeated KGB.

## 3. One ready start and two lessons

The future small files: `Tests/Fixtures/ExperimentFixes/v1/GradBLocality01/{manifest.json,train.jsonl,historical-A.json,historical-B.json}`. The loader is the common planned `Tests/ExperimentFixes/ExperimentFixtureLoader.cs`. The passport of the state and the hashes are in [02 §11](02-learning-state-and-fixtures.md#new-resource-fixtures). The large bytes are read in read-only mode from the source repository, they are not copied into each attempt.

The family is **`_shared-learned-starts/h512-dt-segmented/v1`**, already used by FIX-TS, not `h512-dt-joint`, not the LC donor. The model is `rp01-csharp-small/v1`: V629/C2048/H512/L4/heads8/KV2/FFN1408; q/v LoRA rank8/alpha16/dropout0; 16 adapter tensors, 53 248 trainable elements. The exact topology/tokenizer/RNG identity are checked before forward.

The order of the restoration repeats [the native loader in bridge](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/35.ExperimentsV2/Experiments/Rp01Micro/KGB/Common/ContinuousLearning/GradBExperimentBridge.cs#L581-L611): independently create policy/reference through `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart` from B0; freeze reference; load S0.weights and the S0 RNG **only into policy**. The DPO optimizer is a fresh step0. S0.optimizer is the historical SFT1000, it is not imported into DPO. Do not turn reference into S0. The ready producer1000 is repeated **0 times**. DPO uses the native `ProductionOptimizerSettings` of this slice: learningRate1e-5, weightDecay0.01, beta/epsilon from the regular AdamW; save the full settings record and require its equality in A/B. KL beta0.1, the native teaching vector/weight from one and the same Materializer, without a manual override. It is forbidden to change the defaults for the sake of a matching number.

The prompt prefix is the exact string with a trailing space: `Explain in one short English sentence what the method returns. Describe argument order. Code: `. After it, without a separator, comes Code from the table.

| ID | Code | Chosen | Rejected |
|---|---|---|---|
| D-T1 | `int Delta(int first,int second){return first-second;}` | `Returns the first argument minus the second argument.` | `Returns the second argument minus the first argument.` |
| D-T2 | `int Delta(int first,int second){return second-first;}` | `Returns the second argument minus the first argument.` | `Returns the first argument minus the second argument.` |

The materialization is the native exact path from [bridge Materialize](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/35.ExperimentsV2/Experiments/Rp01Micro/KGB/Common/ContinuousLearning/GradBExperimentBridge.cs), metadata `dataset_version=n62-csharp-subtraction-v1`; do not put in the TS01 metadata only because of the common S0. The lengths are prompt91/chosen124/rejected124/padded124; 33 response targets. Digests: D-T1 `7b96136c03f8d04797f3c9b6e93775468fb09b1d4065657eb535aac4d19199a3`, D-T2 `c82e8b8eccdaf4081efff76c502710475ebf05644ee45a34e58e2705469929d6`. A difference of digest/length blocks the step before the training and is not "cured" by a change of expected.

## 4. A permanent native training test

The new files, **not implemented so far**:

- `Tests/ExperimentFixes/GradBLocalityLearningTests.cs`, one Fact `RestoredDpoPair_PreservesLearningState`;
- `Tests/ExperimentFixes/GradBLocalityContractTests.cs`;
- the common two-stage runner from [03 §9](03-test-and-execution-contract.md#native-ab-transfer).

Both arms use ordinary native ProjectReference in one canonical checkout. First the original kernel A creates a finished learning receipt; then the chosen product diff and Rebuild give B from the changed `TensorCore.Core.TensorOps`, not a KGB assembly. In both arms there is one and the same test source and one runtime/ISA/config. The old A receipts stay read-only, a separate working copy or a production feature flag is not created.

The native Tests already have a suitable test-scoped access: [DpoStepVectorTimingTests:212–220,241–245](https://github.com/lubochka/llm_mvp_core/blob/7a9fa58d55127ae88e93cd5d71c24a579f730ca3/Tests/DpoStepVectorTimingTests.cs#L212-L245). Use the existing private TestLease pattern with `DpoMutationAdmissionCapability.Issue`, `DpoProjectLoraRecipient.Capture`, `DpoExecutionProfile.Capture` and `CreateForProjectLora`; do not add a friend assembly/public bypass or copy the experiment authority issuer. This is a native core learning test, **not** a proof of a production admission, of a publication or of the closing of the governance/E2E requirements of FIX-TS.

The CheckpointDir of the test trainer is `<stageOutput>/state/dpo`, unique for the arm; StepVector itself writes policy/metrics. For reading use `DpoTrainer.BuildPolicyCheckpointFileName(step)` and `BuildMetricsFileName(step)`, do not invent names for the native codecs. The test harness saves separate optimizer/RNG snapshots after the measurement with its own test-state serializer, it does not pass them off as a canonical product publication. The existing native publication inside StepVector is preserved.

One Fact per arm:

1. Check bytes/identity/loaded native assemblies before the first model call; restore S0/B0 and a fresh DPO0.
2. Two teacher-forced TRAIN readouts; 33/33 and exact=true are expected on each row. Another result is an incompatible start, not a new producer.
3. `StepVector` with one batch D-T1, then with one D-T2. Save the real `DpoStepVectorTiming`, loss/margin, the optimizer step and the adapter deltas after each step.
4. Two more TRAIN readouts. Save the full weights and the keyed optimizer/RNG state in the test artifacts; the sources are read-only. The parameters of reference/base do not change, the adapter delta is nonzero, optimizer2.
5. An external comparison of the two receipts: an exact match of the carriers, the readouts, loss/margin, the named float values and the optimizer tensors/step in the same runtime. Do not compare JSON with timestamp/path as a mathematical state. Do not remove an insignificant numeric divergence by weakening the oracle: find out the changed order of accumulation/the build.

Measure wall/CPU/allocated around the two real `StepVector`, excluding the external restore/readout/hash/export and the contract tests; the regular policy/metrics publication inside StepVector remains part of the measurement. Do not add an observer with an additional model forward inside the step. Keep the scope of the measurement explicit: it is narrower than the historical cycle with diagnostic snapshots, therefore the absolute bytes/ms of the old host and of the native test are not directly comparable. The historical section of −62% is not measured by this new whole-step timing and does not become a CI threshold. CI checks the training/parity; the future receipt honestly shows all resource deltas, including an absence of a gain.

**The budget of the main A+B:** 4 DPO updates, 16 training forwards (8 reference + 8 policy), 8 backwards, 8 diagnostic TRAIN forwards, 4 optimizer applications; 0 SFT/producer/EXAM/Generate. Per arm it is half. One receipt per arm is used by all assertions; a separate test does not repeat the training for the sake of another indicator.

## 5. The existing tests, the new contract and the repair of failures

Fresh failures were not measured. First the A baseline with the exact methods below, then the same methods in B; the policy of [03 §2](03-test-and-execution-contract.md) is obligatory. The namespace everywhere is `LlmFromScratch.Tests`.

| Existing method | Meaning and the action on a failure |
|---|---|
| `TensorCoreTests.MatMul_2x2_MatchesPyTorchReference` | Forward does not change; keep the former expected |
| `TensorCoreTests.MatMul_IncompatibleDimensions_Throws` | Keep the checks of the shape |
| `TensorCoreTests.Backward_MatMul_GradMatchesPyTorchReference` | Keeps gradA; in the current test B is not trainable, therefore alone it **does not cover gradB** |
| `LoraTests.TensorOps_MatMulBroadcastBackwardReducesAllLeadingMatrices` | Keep the finite-difference oracle for broadcast/reduction |
| `LoraTests.LoraAttention_AllProjectionBGradientsMatchFiniteDifferenceThroughFinalNorm` | Keep the real q/v/attention/final-norm gradient path |

In the new contract class assign exactly three Facts:

| New method | Fully specified input and an independent expected |
|---|---|
| `RightGradient_NonUniformUpstreamMatchesAnalyticalResult` | A=[[1,2,3],[4,5,6]], RequiresGrad=false; B=[[2,-1],[0,3],[-2,4]], RequiresGrad=true; upstream G=[[1,2],[3,4]]. Expected gradB=[[13,18],[17,24],[21,30]] |
| `BothGradients_PreserveAccumulation` | The same A/B/G, both sides RequiresGrad=true. After one fresh output backward gradA=[[0,6,6],[2,12,10]], gradB as above. The second fresh MatMul output with the same leaves and G, without ZeroGrad: both gradients exactly double |
| `BatchedRightGradient_PreservesBatchMapping` | A[2,2,3]: batches [[1,2,3],[4,5,6]] / [[7,8,9],[10,11,12]]; B[2,3,2]: [[2,-1],[0,3],[-2,4]] / [[1,2],[-1,0],[3,-2]]; G[2,2,2]: [[1,2],[3,4]] / [[-1,1],[2,-2]]. Both sides are trainable. Expected gradB: the former first matrix / [[13,-13],[14,-14],[15,-15]]; gradA: the former first one / [[1,1,-5],[-2,-2,10]] |

The existing shared-B broadcast finite-difference test is preserved. The three new contract Facts are exact integer arithmetic, 0 optimizer updates; they do not train the model and do not replace the main learning receipt. The oracle is set independently of the new order of the loops.


If B fails on the former independent expected, mend indexing/accumulation in the assigned branch of MatMul. Do not change the tolerances, the accuracy gate, the data, the optimizer keys or expected to fit actual. If A fails too, save the baseline diagnostic and its belonging to the native path; do not mend the whole solution. The common and only permitted build prerequisite is [02 §10](02-learning-state-and-fixtures.md#native-build-prerequisite).

## 6. Two stages of the future transfer and the link with E2E

The only working surface is `C:/Projects/llm_mvp_core`, the branch `codex/dpo-implementation`; the output is `artifacts/fbe/FIX-GB/attempt-0001/` inside it. [The common contract 03§9](03-test-and-execution-contract.md#native-ab-transfer) sets two sequential stages. First the assigned executor creates and commits the common test/helper/fixture harness on the unchanged native algorithm A, records its SHA as `$baselineCommit` and performs only Baseline. A worktree, sibling/copy, checkout/reset and switching the branch are forbidden; the runner does not materialize another checkout.

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-GB -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

Baseline performs the existing tests → the assigned contract tests → one learning arm A and saves its terminal receipts **before** the change of the code. Then only a human or the assigned executor in the same root makes the chosen gradB diff, checks it and records the candidate commit; `$candidateCommit` is the resulting SHA. The Test/helper/fixture bytes stay the former ones. After that the second stage is performed:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-GB -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

Candidate performs the existing tests → the same contract tests → one learning arm B, then reads the ready A/B receipts; a repetition of A or a rollback to the baseline is not permitted. In each stage, before `--no-build`, `Rebuild` of the assigned Tests project is performed according to 03§9. The loaded native assembly Location/SHA-256/MVID and the source SHA are saved separately for A/B: the common directory does not allow taking an old DLL for the new code. If completed A receipts are absent, Candidate stops without training, without an automatic retry/cleanup or a new output.

This is a **planned** runner, not an existing command for an immediate launch. The SHA values are issued by the assigned preparatory stage 03, they are not chosen by a search. It launches only the listed methods and the new classes, checks the discovery and saves the baseline/after/learning receipts. The number of processes, the number of tests and the training budget are the former ones. The limit of one learning process is 15 minutes, there are no more than two; an absence of terminal does not permit a repetition. The waiting is 03 §5, the same handle in the same turn.

[FIX-E2E §9](20-prompt-domain-e2e.md#resource-transfer-e2e) preserves the already chosen learned selector, the three topics and the queries. The matrix of the weights and this code-documentation state are not a checkpoint of the router. The positive neural test is performed here once; E2E receives only the assertions of the isolation of the existing recipients, 0 additional training updates. The speed of gradB is not declared an improvement of the choice of the domain.

## 7. The prompt to the executor and the closing

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/29-matmul-right-gradient-locality.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Perform only the assigned FIX-GB; the current document by itself does not permit the transfer.
The model: the current default without an override. The report: Russian.
Read AGENTS.md/CLAUDE.md; docs/skills/architect-behavior-classifier-SKILL.md,
phase-planning-SKILL.md, plan-review-SKILL.md, code-examination-SKILL.md,
test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md,
human-communication-GLOSSARY.md, bug-to-tests-SKILL.md; the common 02/03 and this card.
Change only the gradB traversal of TensorOps.MatMul; the test/helper/fixture addresses are set above.
WRONG: repeat KGB/producer1000, import the SFT moments into DPO, reference=S0,
call 8 backwards the correct budget, transfer the telemetry or weaken the oracle.
CORRECT: native A/B from one harness, policy=S0/reference=B0, fresh DPO0,
2 updates/4 backwards per arm, the preserved TRAIN and all resource regressions.
In the canonical C:/Projects/llm_mvp_core first Stage Baseline and the saved A receipts,
then the assigned product diff/review/commit, then Stage Candidate without a repeated A.
Before each arm a Rebuild and the native DLL SHA/MVID; no worktree/checkout/reset/branch switch.
Any useful measured improvement is a success on its metric and profile; a growth of accuracy is not obligatory.
0→0 does not confirm training. An absent donor is an exact blocked input, not a new search/fit.
One launch is one handle, the regular wait in this turn until terminal/deadline; not a polling loop/a repetition.
STOP/NEXT immediately: it is forbidden to finish writing the old report, a test, a commit or a cleanup.
NEXT is taken by the exact ID from 01; preserve all former results, delete nothing.
~~~

The future Russian `report.md` is in the named attempt folder, according to template 03: the source/assembly/fixture identities, the restore and the actual budget; A/B before→after; the deltas of the time, the CPU, the memory and the quality; the independent controls; the exact diff and the remaining limitations. `report-for-user.md` briefly separates the historical success of gradB from the new result of the transfer. A documentary candidate does not count as a production PASS until the assigned implementation and its actual check.


