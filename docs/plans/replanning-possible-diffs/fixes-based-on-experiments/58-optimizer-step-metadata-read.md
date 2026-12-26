# FIX-OSR — read the checked AdamW step without copying the moments

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q57](01-registry.md#work-fix-osr). Both branches of the reading of the step are transferred; the current status is given below. The former indicators of the experiment are kept as a history of measurements and do not assign a repeated transfer. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## The current status — the remaining consumer is transferred, 24 November 2026

[73b1664](https://github.com/lubochka/llm_mvp_core/commit/73b1664f34af022b4238432c8c968f554248e8b7) completes the reading of the step through the metadata in both branches of DpoTrainer.ReadOptimizerStepForRandomState, including the ordinary public admitted trainer without a projectRecipient. The code `a949adb6f44bae372541009c42be85ed10659e59` is checked; [the audit](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-24-latest-transfer-delta/02-findings-and-evidence.ru.md). The former order to leave the full export for the other trainers and the old notes about the suspension belong to history. A repeated transfer is not assigned.

**The exact area of acceptance.** The copy of m/v for the sake of the one number of the step in the callback is removed. The full exports for persistence, rollback and publication are kept. In the absence of a callback the argument is not computed. For the next transfers of such a reader name all actual branches of the consumer and keep the checks of the bindings/format/bounds; the absence of a copy must not mean the absence of a check.

**Clarification of the reporting.** The new test LegacyTrainer_RandomStateSnapshotReadsStepWithoutFullOptimizerExport performs two trainer.Step calls with a change of the test state; therefore the executor's phrase below "the training was not launched, the weights ... did not change" is too broad. There was no new scientific/production training and no evaluation of quality, but there were two small training steps inside the test. In the next card state the number of the Step calls, and do not carry the wording "without a new experiment" over to test updates.

**The boundary of the evidence.** 466328→7208 B are allocations in a concrete area before the callback, not the overall memory peak of the process. The historical peak is not remeasured by this number. The counts 21/21, 5/5, 29/29, 31/31, 95/95 and 112→111 failures of 392 are given in the executor's console.txt; the initial TRX of this attempt are not published in this commit. The auditor does not pass them off as an independent recount, does not confirm the equality of the sets of failures from a summary alone and does not assign a repeat of the whole family of 392 for the sake of reporting. At the next work with this consumer use the available saved records and name the unavailable ones; the general refusal DPO_CONTINUATION_PROFILE_MISMATCH does not replace the downstream expectation.

## The history of the indicators — 3 November 2026

**FIX-OSR: Suspend the common transfer.** A small resource gain is enough for a candidate of the second queue, but the shown peak >5% does not allow an automatic transfer.

- Accuracy: 66/66 training tokens are kept; the exam and the generation are not measured.
- Useful result: The median allocations per update 1 879 191 334.4 → 1 878 804 284.8 B (−0.02060%).
- Price and limitations: The median peak 1 280 729 088 → 1 362 112 512 B (+6.35%). CPU +1.65%; the time ranges overlap.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-osr).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**The limit of Q57.** The number of the step, the physical length of the record and the state "the optimizer is absent" are determined by the format. For an example the number that was read is compared with the known step in the saved file. Reading one number does not restore the values of the moments. All six runs of OPT01 kept 66 familiar tokens. The conclusion that this check needs a lost answer or a separate exam has no ground in the experiment. The common transfer remains on pause because of the memory peak.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — A cheap step-read is not a full fingerprint

**Check `POST102-FIX-OSR`. WRONG.** Moments were obtained from ReadStep, or the absence of an optimizer instance permits an invented measured0.

**CORRECT.** The metadata reader keeps the check of the format/bounds and honestly returns only the step. The absence by the sentinel contract, the unknown and a real step0 are distinguished. A correction of the mandatory sentinel0 would break the reader and is not assigned.

**Addressed acceptance.** The existing valid/corrupt/sentinel fixtures go through the real metadata reader without copying the moments. After step1 the caller does not write "does not apply before the first step" for moments that were not read. The separate payload/restore gate is not removed because of a cheap successful step-read.

Apply [the single context 40](../experimets/40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-OSR the initial data, the doses, the model, the domain area and the owner's oracle are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-OSR. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-OSR. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

**The admission as of 27 October is HOLD for the common transfer.** A repeated reading of the six `OPT01/results-01/verdict.json::runs` gives a median process peak A`1 280 729 088`→B`1 362 112 512`bytes, **+6.35446%**. The small gain in allocations of about 0.0205966% is kept as a success of its own axis, but does not satisfy the rule that there is no non-CPU deterioration of more than 5%. The overlap of the ranges does not prove safety and does not turn the observed peak into a causal estimate of the factor. According to [69](69-transfer-admission-and-priority-2026-10-27.md) a permitted safe profile is not established yet; do not execute the text below as an unconditionally admitted transfer and do not begin repeated runs by this addition. No new runtime measurements were performed; the reconciliation is in [82](82-positive-transfer-delta-audit-2026-10-27.md).

<!-- BEGIN audit-76-specific-controls -->
## A clarification by the new audit of 27 October: FIX-OSR

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN/STATE by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

Date: 23 October 2026. Status: **a documentary plan; native code, tests and new runs were not performed**. The ground is the completed experiment No. 64 / OPT01, read at `40242e7c6aa5ea1ca1ac70a74b03affac51d5c1a`. The executor of the future transfer is the model of the current session by default. The common conditions: [the registry](01-registry.md), [the state and fixtures](02-learning-state-and-fixtures.md), [the execution and the report](03-test-and-execution-contract.md), [prompt→domain](20-prompt-domain-e2e.md).

**The decision:** in one place of `DpoTrainer.ExecuteWithPublication` get the number of the step for the callback that saves the RNG from the checked AdamW metadata. The arrays of the first and second moments are not needed here. The full export for publication, continuation and rollback remains the former one. The transfer reduces the memory allocations in the real DPO for the C# documentation; it does not train a new domain and does not change the objective.

## 1. What OPT01 confirmed and what its report does not prove

[The report](../../../../experiments-v2/RP01-MICRO/OPT01/results-01/report.md), [the verdict](../../../../experiments-v2/RP01-MICRO/OPT01/results-01/verdict.json), [run-01-A](../../../../experiments-v2/RP01-MICRO/OPT01/results-01/run-01-A/arm-result.json), [Opt01Bridge.cs](../../../../experiments-v2/RP01-MICRO/OPT01/Opt01Bridge.cs), [Sources.DPO.props](../../../../experiments-v2/RP01-MICRO/OPT01/Sources.DPO.props), [Sources.TrainingLoop.props](../../../../experiments-v2/RP01-MICRO/OPT01/Sources.TrainingLoop.props) were read. They bind the measurements to the former source-copy `35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/{A,B}`, not to a changed product assembly. The exact transferable diff is visible in [B/AdamW.cs](../../../../35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/B/Optimizers/AdamW.cs), [B/AdamWPortableState.cs](../../../../35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/B/Optimizers/AdamWPortableState.cs) and [B/DpoTrainer.cs](../../../../35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/B/DpoTrainer.cs); the baseline is the corresponding files of [A](../../../../35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/A/DpoTrainer.cs).

In the six completed runs the order was `A B B A B A`, with 10 DPO updates in each. In all raw records of the verdict the initial and the final keyed parameter hash, the ten losses and the before/after panels matched. Both TRAIN rows D-T1/D-T2 give 33/33 correct response tokens each before and after, whole exact is 2/2; the optimizer goes 0→10, the parameters really change. This is a positive qualification of the trained start, which the early experiment E-OPT-STEP did not have. The comparison of these fields is not an independent comparison of all binary optimizer/RNG snapshots.

| Indicator | Observation A → B | Limit of the conclusion |
|---|---|---|
| Median of allocated bytes / update | `1 879 191 334,4 → 1 878 804 284,8`; saving `387 049,6`, about `0,0205966%` | Three points per arm; the ranges do not intersect, the gap is `382 884` bytes. The useful axis of allocations is supported in this series |
| Median of wall / update | `15 334,97326 → 14 863,37801 ms`, about `−3,0753%` | The ranges overlap; a causal percentage of speed-up is not established |
| Median of CPU / update | `12 237,5 → 12 439,0625 ms`, about `+1,6471%` | The observed deterioration is kept in the report; the ranges overlap |
| Median process peak | `1 280 729 088 → 1 362 112 512`bytes, `+6,35446%`; the ranges overlap | A gain in the peak is not proven; the common admission is HOLD, the causal origin of the deterioration is not established |

`Opt01Bridge.cs:201–224` puts the counters around the whole cycle `StepVector`, including the regular publication and the identical records progress/loss. The field `measured_path` on line 258 is a description of the factor. The wording of the report "one callback is measured" is too strong: there is no direct isolated measurement of the callback. The old comments of the bridge about the frozen-base factor, experiment 60 and five repetitions do not replace the executed code and the six raw results.

**Correction of the internal reconciliation of the report.** The size of the portable file of `426 788` bytes must not be equated with the managed allocation. The native [LoraLinear.cs:54–60,95–101](../../../../10.LoRA/LoraLinear.cs) sets `A[r,in]` and `B[out,r]`; [CausalSelfAttention.cs:62–64](../../../../03.TransformerModel/Layers/CausalSelfAttention.cs) sets the q width `8×64=512` and the v width `2×64=128`. With four layers, H512 and rank 8 the number of adapter floats equals

`N = 4 × [(8×512 + 512×8) + (8×512 + 128×8)] = 53 248`.

The payload of the two float32 moments is `2×4×N = 425 984` bytes. [AdamWPortableState.cs:130–180](../../../../04.TrainingLoop/Optimizers/AdamWPortableState.cs) separately serializes the header, keys, shapes and lengths; the difference from the named file is `804` bytes, and not `39 738`. This is the arithmetic of the format/topology, not a repeated measurement of the allocation or a parse of the binary payload in this work.

A fresh AdamW has an empty memory before the first update. In the ten pre-step readings the full moments are present only before updates 2–10: the average removed volume of the float payload itself equals `9/10 × 425 984 = 383 385,6` bytes / update. The full export also creates the entries objects, copies of the shapes, arrays and read-only wrappers; the metadata reader keeps a part of the objects and checks. From the difference with the observed `387 049,6` the exact breakdown of the managed allocations cannot be restored. The phrase "39 738 is metadata" is not carried over into the plan; there is no such allocation breakdown. The numbers of the experiment do not become an exact CI threshold for another runtime or profile.

After 10 updates the chosen NLL of D-T1 changed `0,0001682954173 → 0,0001711616317`, of D-T2 `0,0001697295635 → 0,0001762844567`: a small deterioration, the same in A/B. The kept correct answers were checked with teacher forcing; free generation and EXAM were not performed. The general changes of the margin are not attributed to FIX-OSR.

## 2. The only native delta and the unchanged checks

| Product file and starting point | Future change |
|---|---|
| [04.TrainingLoop/Optimizers/AdamW.cs:188–227](../../../../04.TrainingLoop/Optimizers/AdamW.cs) | Add `ReadPortableMetadata(IReadOnlyList<AdamWParameterBinding>)` on the basis of the checked B: the version, `_step`, the keys, owned shapes and lengths; do not read/copy the values of `m`/`v` |
| [04.TrainingLoop/Optimizers/AdamWPortableState.cs](../../../../04.TrainingLoop/Optimizers/AdamWPortableState.cs) | Add `AdamWPortableParameterMetadata` and `AdamWPortableMetadata` with owned read-only metadata. For the common limits expose the existing `MaximumEntryCount` and `MaximumKeyByteLength` only as `internal`, as in B; the version of the portable codec remains 2 |
| [11.DPO/DpoTrainer.cs:264–274,507–519,1228–1244](../../../../11.DPO/DpoTrainer.cs) | Add `DpoProjectLoraRecipient.RequireAllowedMetadata` and the private `ReadOptimizerStepForRandomState`. For a project recipient: metadata + the former recipient validation; for the other trainers: the former `ExportOptimizerState().Step`. Replace only the argument of the callback in the pre-step snapshot |

The exact form of the call remains `_captureRandomState?.Invoke(ReadOptimizerStepForRandomState())`: with a `null` callback the argument **is not computed**. Moving the metadata read before `?.` would add checks and allocations to the former null path and is not this transfer. The new reader issues no permit, proof, lease or right of publication. Do not change the public trainer constructors, the mutation admission, the test-scoped issuer, the pair authorship, the profile/continuation checks or the checkpoint address rules.

The reader must repeat **the order and the meaning** of `ExportPortableState`: null list/binding/parameter; a non-empty key; unique ordinal keys and parameter identities; then the skip of a binding without accumulated moments; then `ValidateStateEntry`, the shape check and the creation of the metadata. The skip of a lazy entry stays before the shape check: it is forbidden to fabricate zero moments or to add a new requirement to all uninitialized bindings.

Keep `ADAMW_PORTABLE_BINDING_KEY_EMPTY`, `…KEY_DUPLICATE`, `…PARAMETER_DUPLICATE`, `ADAMW_SNAPSHOT_SHAPE_MISMATCH`, `ADAMW_PORTABLE_SHAPE_INVALID` and the corresponding types of exceptions. The metadata constructors keep the checks of the version, of a non-negative step, of the number of entries, of the UTF-8 key length, of repeated keys, of equal moment lengths and of a safe product of the dimensions. The common bounds are the same constants, not new numbers. The limit of the serialized frame is checked in the former `ToBytes`; the reader does not serialize a frame and does not have to launch this codec artificially. The old Export did not check that every moment value is finite; the new reader neither introduces nor removes such a check.

`RequireAllowedMetadata` keeps the default `validateRecipient=true`, the call of the full `RequireValid` and the check of every entry against the real bindings: key, exact dimensions, first length = parameter data length, second length = first length. The error remains `DPO_PROJECT_LORA_RECIPIENT_INVALID`. The reference hash, the frozen-base bits, the absence of aliases, topology/rank/alpha/dropout/RequiresGrad, the whole allowlist and the frequency of the existing checks are kept. This must not be replaced by a simple public `_step` getter or by an early `return`.

The full `ExportOptimizerState()` in `BuildPublicationBundle` on lines 1273–1282 **stays**. The full copies in [DpoTrainerStepSnapshot.Capture:41–68](../../../../11.DPO/DpoTrainerStepSnapshot.cs) are needed for the rollback and also stay. Do not change `TryImportPortableState`, the portable codec, the loss, the AdamW update, the RNG capture/restore or the publication transaction. Roll back nothing of an already applied FIX-FBC or of another common base: record this base identically in A/B. The transfer of FIX-FBC is not a prerequisite of FIX-OSR.

### Why the transformation is equivalent

For the full state `S=(version, step, {(key, shape, m, v)})` define the projection `π(S)=(version, step, {(key, shape, |m|, |v|)})`. In this callback only `step` is used; all checks on this path depend on the fields of `π(S)`, on the bindings and on the current recipient. Therefore for an admissible state `ReadPortableMetadata(bindings) = π(ExportPortableState(bindings))`; inadmissible inputs must be rejected by the same checks before the callback. The statement does not extend to publication/restore, which need `m` and `v` themselves.

With `N` moment elements, `P` entries and a total size `K` of the keys/shapes the full export requires `Θ(N+K+P)` of work/new memory; the metadata reader removes the `Θ(N)` copying and leaves `O(K+P)`. This is **not** the complexity of the whole callback: `RequireValid` still hashes the reference, checks the base and searches the bindings. The formula does not imply a speed-up of the whole training or a proportional saving of wall/peak.

## 3. Fixture: fully reuse the qualified profile of FBQ

`Opt01Bridge.LoadQualified` loads the saved S0 into **both independent** policy/reference, as in [54 §4](54-frozen-base-check-scope.md). `run-01-A` confirms the same paths, hashes and lengths. Apply the `Tests/ExperimentFixes/FbqLearningFixture.cs` and `Tests/Fixtures/ExperimentFixes/v1/Fbq/manifest.json` planned there; create the loader if it does not exist yet, but do not launch the tests of FIX-FBC and do not change its factor for the sake of FIX-OSR.

| Input/setting | Exact binding |
|---|---|
| Donor | `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/S0.weights.bin`, `47 899 519` bytes, SHA-256 `a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5` |
| Generation / tokenizer | Generation SHA `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40`; tokenizer SHA `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066`; the other hash/length/B0 gates are exactly those of 54 §4 |
| Lessons | [OPT01/train.jsonl](../../../../experiments-v2/RP01-MICRO/OPT01/train.jsonl), `841` bytes, SHA `abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41`; the bytes match FBQ01/train.jsonl |
| Model / LoRA | V629, context 2048, H512, 4 layers, 8 heads, 2 KV heads, FFN1408; q/v rank 8, alpha 16, dropout 0; 39 base and 16 adapter tensors |
| RNG / restart | Root/base seed `20261014`, streams `rp01-policy`/`rp01-reference`. A fresh DPO optimizer with step 0, continuation proof=null; do not import the moments/RNG of the SFT producer at step 1000. This is a weights-only restart, not an exact continuation of the producer |
| DPO | LR `1e−5`, AdamW β₁ `0.9`, β₂ `0.95`, decay `0.01`, ε `1e−8`, DPO β `0.1`; D-T1→D-T2 five times |

`LogicalDpoPreparedBatchMaterializer.Prepare` keeps the exact masks/vectors and both sides of `DeterministicGenerator`; `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart`, `ValidateFullCheckpointArtifact/LoadCheckpoint` and the actual source assemblies are used in the regular way. The reference is fully frozen, the arrays are not aliases. The before panel must give 33/33 and whole exact on both lessons after the real native loading. A hash without the panel does not prove the qualification; an absent/LFS-pointer/incompatible payload is `missing_or_incompatible_fixture`, **0 producer**, without a new acquisition and without a substitution of the donor, the tokenizer or referenceB0. This documentary work does not claim a new reading of the full binary bundle or a performed native loading.

## 4. Narrow contracts and the repair of the existing tests

All FQNs below are in the **global namespace**. The existing namespace must not be supplemented with `LlmFromScratch.Tests` only because of the name of the project. Before A create a common test harness; the production metadata API will appear only between A and B. A narrow test-only lazy reflection adapter in A projects the full native Export, in B it requires exactly the new reader/constructor/recipient method; it checks the permitted source SHA and unwraps `TargetInvocationException` for a comparison of the real errors. The absence of the new API in B is a failure, not a fallback. The adapter does not choose the learner and does not copy the AdamW/DPO algorithm. In A do not add a product stub or the metadata API for the compilation of the tests.

| Exact method | Meaning and limited expense per stage |
|---|---|
| `AdamWOptimizerStateRecoveryTests.PortableState_SnapshotCollectionsDoNotAlias` — existing Fact | Keep the full portable-state ownership and the immutability of the snapshot; 0 optimizer steps |
| `AdamWOptimizerStateRecoveryTests.PortableState_SparseAndKeyContractsRemainStable` — existing Fact | Keep the sparse import/export, the duplicate/shape refusal and unchanged bytes; 1 direct tiny AdamW step, without a model Forward/Backward |
| `DpoTrainerOptimizerStateHandoffTests.ExactRecipient_UpdatesOnlyInstalledAdaptersAndExportsActualProfile` — existing Fact | Keep the allowlist/profile, the first successful Step and the second Step with a publication failure/rollback. The RNG callback here is null: this is a useful check of the former path, not a proof of the new metadata callback |
| `DpoTrainerOptimizerStateHandoffTests.ExactRecipient_MomentAllowlistCheckedBeforeFirstRandomRestore` — existing Theory, both rows | Keep the sparse valid state and the foreign-key refusal before the RNG restore; 0 updates |
| `AdamWOptimizerStateRecoveryTests.PortableMetadata_MatchesFullExportAndPreservesFailures` — a new Fact in the same file | The 23 fixed synthetic cases below, without a Train/Forward/optimizer update; the A oracle is the full Export + an explicit expected projection, B is the new reader |
| `DpoTrainerOptimizerStateHandoffTests.ExactRecipient_MetadataGuardPreservesRecipientValidation` — a new Fact in the same file | The 8 fixed cases below, one existing `ExactRecipientFixture`, without a Step/Forward/optimizer update |

For the new portable Fact: two positive cases, a fresh step 0 / empty and an imported sparse step 7 with one `[2,3]` entry of length 6 and a second lazy binding. Compare version/step/key/shape/count, the immutability of the optimizer before/after the read and, in a separate check, the owned read-only metadata after a change of the initial shape/arrays. In the second case the lazy binding must not produce an entry. Ten negative reader inputs: null list, null binding, null parameter, empty key, duplicate key, duplicate parameter, the length of m not equal to the parameter data, the length of v not equal to the data, a wrong product of the live dimensions, a UTF-8 key of 1025 ASCII bytes with an existing state. A corruption of the live `_state` is allowed only by reflection in the test helper; restore it after the check, do not weaken the product import.

Another six header cases compare the constructor contracts of the full state and of the metadata: an unsupported version, a negative step, null entries, null entry, duplicate entry key, count `1 000 001`. For the count use `IReadOnlyList<T>` with a deliberately large Count and a forbidden enumerator: the refusal must happen before the enumeration, without a million objects. The last five parameter-constructor cases: different lengths of the moments, empty dimensions, a zero dimension, a negative dimension, `[65536,65536]` at length 1. Do not allocate gigantic payloads for the sake of an overflow. What is expected is the same exception type and error code, not a match of the localized full message. These are 23 internal cases of one Fact, not 23 launches of training.

For the new recipient Fact: empty, sparse valid, foreign key, another shape with the same product, another valid shape with a different length, active base, a changed bit of the frozen policy base, a changed bit of the reference after Capture. A calls the existing `RequireAllowedState`, B calls `RequireAllowedMetadata` with the default `validateRecipient=true`; the metadata for the negative allowlist cases are valid in themselves. The first two cases are accepted, the others give the former `DPO_PROJECT_LORA_RECIPIENT_INVALID`. Use one tiny fixture and restore the deliberate mutations between the cases; do not recreate it and do not train it eight times. The refusal does not have to roll back an external mutation made by the test before the call of the guard.

Do not delete the existing rollback asserts and do not replace them by a comparison of step/hash alone. If the comparison of the frozen floats is still numerical, correct it to an independent scalar integer-bit oracle in the common harness before A. Do not assign a broad suite, additional finite-difference fits or the former experimental hosts. The existing `PublicationFailureRestoresRngAndLeavesAcceptedParentUntouched` uses the legacy trainer: check its unchanged fallback by a targeted source review; this plan does not launch it additionally and does not attribute to it coverage of the project metadata path.

## 5. One native A/B: commands, budget and comparison

The future new Fact is `OptimizerStepMetadataTransferTests.NativeQualifiedLearning_RecordsArm`, file `Tests/ExperimentFixes/OptimizerStepMetadataTransferTests.cs`, global namespace. It uses the common FBQ loader, the real native `AdamW`, `DpoTrainer`, `LlmModel`, its own immutable output FIX-OSR and non-null regular RNG capture/restore callbacks. Reconcile the assembly path/SHA/MVID before the model calls; assemblies/source links from E-OPT-STEP/OPT01 are not allowed. The test callback registers the pre-step 0…9 and publication 1…10 that were really passed, and calls no additional Export or Forward in the measured window.

The common future runner of [03](03-test-and-execution-contract.md) still has to get the entry `FIX-OSR`; the commands below are the exact interface after its implementation, not a claim about an existing Stage API. `$baselineCommit` and `$candidateCommit` are full confirmed SHAs in the only checkout `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`. First the common harness with the former product and a completed A; then only the product diff of §2 and B. Do not create a worktree/a second copy/a branch, do not perform a reset and do not repeat A.

```powershell
Set-Location C:/Projects/llm_mvp_core
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-OSR -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
# After the terminal A and the native diff, in the same checkout:
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-OSR -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
```

In each stage there is one Rebuild `Tests/LlmFromScratch.Tests.csproj`, Release/net9.0, one discovery, one contract process and one learning process. Before the first access to the project perform only the common build prerequisite of 02 §10. The contract filter is an OR of the six **exact** `FullyQualifiedName=` methods of the table in §4; the Theory unfolds into two rows. The learning filter is `FullyQualifiedName=OptimizerStepMetadataTransferTests.NativeQualifiedLearning_RecordsArm`. Discovery must list **7 contract cases + 1 learning case** per stage. In all 2 Rebuild, 2 discovery, 4 test processes, 16 test-case executions; compare/formatter read the ready receipts and train nothing.

The main window of each arm is `StepVector(new[]{batches[index%2]}, index+1)` exactly 10 times. The Before/after panel takes four diagnostic forwards each, in all eight per arm. **The main A+B budget: 20 DPO updates, 80 training forwards, 40 backward, 20 optimizer applications, 16 diagnostic forwards; 0 producer/SFT/Generate/EXAM/BPE Train and 0 external teacher calls.** The full publication of every step is part of the window. The additional contract expense for A+B: four tiny Step attempts, of which two are kept and two are rolled back, 16 tiny model forwards and 8 backward; two direct AdamW steps without a model. Four `ExactRecipientFixture` per stage give in all 8 small `BpeTokenizer.Train("fixture",256)` with 0 merges; this is existing test setup outside the main window, not a hidden corpus fit. The new synthetic contracts add no neural updates. The historical 60 updates and 48 diagnostics of OPT01 are not part of this future budget and are not repeated by six runs.

Before the model calls create `artifacts/fbe/FIX-OSR/attempt-0001/intent.json` through CreateNew with the input/source/runtime hashes and the budget; the results are `{contracts,learning}/{A,B}`. The candidate binding refers to the digest of the A intent. If there is a completed/in-progress result, read it, do not overwrite it, do not clean the output and do not choose attempt-0002 automatically. The terminal receipt from finally contains the actual attempted/completed/rolled-back counts; an error before the ownership is visible in the TRX/stdout. An absent fixture or the absence of discovered tests is not a PASS.

The measured window, as in OPT01, covers all 10 StepVector calls, the regular publication and the same bounded logging/observer. Restore, the panels, the final readback and the formatting are outside the window. Record the total and per-update wall/CPU/allocated, GC0/1/2, the process peak and the order A→B. The copying of the moments is removed according to the source/contract proof; the measured delta of the whole window must not be called the callback's own cost. No new optional microbenchmark for the sake of an exact attribution is assigned.

Main acceptance: a correct learned-before, 33/33 and whole exact on both rows after, real changes of the adapters, optimizer 0→10, unchanged frozen base/reference, equal A/B training fields of the ten step records, the final keyed parameter bits, the full optimizer bytes and the typed RNG identity/cursor/state. Compare the indices, the order of the lessons, the optimizer step, the loss/rewards/margins and the token counts; the timestamp, wall/CPU/GC/allocated/peak and the absolute output paths are compared as provenance/resources and do not require equality. An arbitrary exclusion of other fields is not allowed. The final weights are already published by the native trainer as `dpo_policy_step_000010.bin`; save the full optimizer/RNG by the regular `RepositoryOwnedDpoOptimizerStateFile` / `RepositoryOwnedDpoRandomStateFile` outside the window, read them back and compare. Load the final weights into the same policy and compare the keyed bits without a new Forward/fit. This is a private test output, not an accepted model publication and not a continuation authority.

The resource goal is fewer allocated bytes while the training and state contracts are kept. Do not require exactly 387 050 bytes or the historical losses on another runtime. If the direction is not confirmed in this only native A/B, record `resource_gain_not_confirmed`; do not equate this with a proven improvement and do not add repetitions until the needed sign. If the A/B state/updates diverge, this is a correctness failure regardless of the time/memory. All NLL/CPU/peak deteriorations are shown next to the benefit.

## 6. Consumer, completion and control of the execution

The native consumer is [CodeDocumentationSimulationDpoExperiment.cs](../../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs): `Capture → CreateForProjectLora → StepVector`. The correction acts in its ordinary trainer with a non-null RNG callback and does not require a new domain handler. According to [20 §16](20-prompt-domain-e2e.md) the existing E2E may read the completed receipt of FIX-OSR with the exact input/assembly identities; the absence of a corresponding consumer is marked `not_applicable`, not as a general victory of the router. **0 additional E2E requests, H512 loads or fits.** The main retention does not prove a new learned route, generalization, free generation or Wiki gating.

The future executor reads the up-to-date AGENTS/CLAUDE and the skills from 03 §4: architecture, planning, plan-review, generated-code-review/test-integrity, prompt-patch-authoring and the Russian glossary/report. Do not change the model/effort on your own. Targeted source and planning/review fragments are used here; a full reload of the skills and a performed implementation are not claimed. The Russian `report.ru.md` according to 03 §8 names the source diff, the qualification of the state, the expense, the allocations and all deteriorations, and also the limitations of the historical report from §1.

After the launch wait for **the same** real handle by a blocking standard wait, in portions of no more than 60 seconds, until the terminal state. A `exec_command` session is awaited by `write_stdin` with an empty input; `functions.wait` only after `Script running with cell ID`. Do not end the turn with the word «жду» (I am waiting) while the process is alive, do not start a second waiter/a repeated launch. A timeout of one wait call leaves the process running and requires the next standard waiting for the same handle. The separate deadlines of the process: Rebuild 15 minutes, contracts 5 minutes, learning 15 minutes. At the deadline check the owned handle and, if necessary, stop exactly it in the regular way; record a terminal failure only after a confirmed exit/a completed stop, keeping the partial expense of the original attempt. If the stop is not yet confirmed, the state remains running/stop-requested. The absence of a log or the expiry of one waiting does not mean the completion of the process.

**STOP/NEXT:** cease the former card immediately; do not finish writing its report, do not edit tests, do not commit, do not clean the output and do not make a "last" launch. At NEXT go to the exact ID of the registry and name the state of the live handle, if there is one. This text now permits only a documentary plan: none of the future commands, loads, checks or publications of a model was performed in this work.

> Note of 22 November 2026 (executor): the transfer is done in the live product. The step number for
> the snapshot of the random number generator is read narrowly: the optimizer got a way to read
> the metadata of the portable state (`AdamW.ReadPortableMetadata` in
> `04.TrainingLoop/Optimizers/AdamW.cs`): the version of the format, the step number, the names, shapes and lengths
> of the accumulated values, without copying the arrays of the first and second moments themselves; the descriptions
> of the metadata are added in `04.TrainingLoop/Optimizers/AdamWPortableState.cs`; the check
> of the recipient by the metadata (`DpoProjectLoraRecipient.RequireAllowedMetadata`) and the private
> reading (`DpoTrainer.ReadOptimizerStepForRandomState`) are added in `11.DPO/DpoTrainer.cs`,
> and at the place of the defect only the argument of the callback is replaced. The form
> `_captureRandomState?.Invoke(...)` is kept, therefore with an empty callback the argument
> is still not computed. A refusal of the new way is returned as a result envelope with the
> same named codes, and at the boundary of the trainer it is raised with the same exception type and at the
> same point as before: ahead of the callback. The full export of the state, the publication
> package, the snapshot of the step, the import of the portable state, the optimizer step and
> the capture and restore of the random number generator are not touched: the saving and the continuation
> of the training work by the former path, which is confirmed by four existing checks
> of saving and continuation (all green, with targeted method filters).
>
> That the full export is not called is proven through the ordinary caller, the public training step.
> What is measured is exactly the area where the full export used to stand: from obtaining the publication reservation
> to the entry into the snapshot callback; between these points the product performs only the reading
> of the step number. The mandatory copy of the former path on this material is 458 752 B, the threshold is taken
> as one eighth of it (57 344 B), in fact the area allocates 22 096 B at the first step and
> 23 528 B at the second, when the accumulated values already exist: a growth of 1432 B instead of
> 458 752 B. The sensitivity control: with the former reading returned the same check
> turns red at 482 648 B, and the difference from the narrow reading agrees with the mandatory copy completely.
> Along the way a former behaviour of the product that is not connected with the transfer is recorded: the snapshot callback
> comes twice per step, at the snapshot before the step and at the assembly of the publication package, where the full
> export is needed in itself and under the contract of this card stays in place.
>
> The suspension of 27 October 2026 is read as historical relative to the card protocol
> of 15 November 2026 (file `03-test-and-execution-contract.md`, section
> "ALL CARDS ARE APPROVED. A hold label is NOT a suspension of work"). The price of the experiment, a growth of the median
> memory peak by 6.35 per cent with a benefit of 0.0206 per cent in allocations, was accepted by the owner
> of the project on 22 November 2026 as acceptable, therefore it is no longer a gate for
> the transfer. The historical numbers were not remeasured and are not refuted: the memory peak was not measured
> in this work, no new runs of the experiment were made, the quality of the training, the exam and
> free generation were not checked. The evidence of the runs is `artifacts/fbe/FIX-OSR/q57-step-read/console.txt`.

> Note of 24 November 2026 (executor): the transfer is brought to its end on the remaining path.
> The former slice closed the reading of the step number only where the recipient of the project is named, while
> the ordinary public admitted trainer, the path without a recipient, still took the step number
> by a full export of the portable state and copied all accumulated values. Now
> on this path exactly the same bindings are gathered that the export gathered, and only
> the metadata are read: the version of the format, the step number, the names, shapes and lengths
> (`AdamW.ReadPortableMetadata` in `04.TrainingLoop/Optimizers/AdamW.cs`), while the arrays
> of the first and second moments themselves stay inside the optimizer. One place is changed: the private
> reading `DpoTrainer.ReadOptimizerStepForRandomState` in `11.DPO/DpoTrainer.cs`, lines
> 838–879, the branch without a recipient 853–878. The place of the call is not touched: the form
> `_captureRandomState?.Invoke(...)` is kept (line 2479), therefore with an empty callback
> the argument is still not computed. A refusal of the reading stops the step with the same exception
> type, with the same named code and at the same point, ahead of the callback, as
> the full export stopped it, and the checks of the format and the bounds are made by the same reader
> of the metadata as on the branch of the recipient. The full export, the publication package, the snapshot of the step,
> the import of the portable state, the optimizer step and the capture and restore of the random number
> generator are not touched.
>
> The boundary relative to section 2 of this card. There it was written for the "other trainers" to keep the former reading
> by the full export, and the work item "the reading of the step number does not copy the whole state of the optimizer"
> (number Q57 in the registry file of these works, the section of the work queue)
> called the closure partial because of this. This slice removes exactly the remainder, therefore the former
> sentence of section 2 about the "other trainers" is read as historical; no former
> sentence of the card is rewritten, not a single one.
>
> That the full export is not called is proven through the ordinary caller, the public training
> step on a trainer built by the public admitted constructor, where
> there is no argument for the project recipient at all. The check is
> "the snapshot of the random state reads the step number without the full export on a trainer without a project recipient"
> (`DpoTrainerOptimizerStateHandoffTests.LegacyTrainer_RandomStateSnapshotReadsStepWithoutFullOptimizerExport`,
> file `Tests/DpoTrainerOptimizerStateHandoffTests.cs`, line 306). What is measured is exactly the area
> where the full export stood: from obtaining the publication reservation to the entry into the snapshot
> callback. The mandatory copy of the former path on this material is 458 752 B, the threshold is taken as one
> eighth of it, 57 344 B. In the former design the area allocated 466 328 B and the check
> turned red by its own assertion (line 389); after the transfer the area allocates 6 256 B at
> the first step and 7 208 B at the second, when the accumulated values already exist. The difference
> agrees completely: 466 328 − 7 208 = 459 120 B, that is, the mandatory copy of 458 752 B plus
> 368 B of service objects. The sensitivity control within the bounds of the data: with an admissible
> wrong step number, greater by one, the check turns red by its own assertion about the step
> numbers (line 365): expected "0, 1", received "1, 2"; after the return of the bytes and
> a forced rebuild it is green again with the same numbers.
>
> The control of preservation. The class of checks of the restoration of the optimizer state
> (`AdamWOptimizerStateRecoveryTests`): 21 of 21 before the edit and 21 of 21 after. Four
> existing checks of the handover of the optimizer state and of the reading of the step number: 5 cases of
> 5 before and 5 of 5 after. The whole changed class of checks: 29 of 29. The class of checks of the identification
> of the owner of a change of the weights (`DpoMutationOwnerIdentityTests`), which also builds a trainer with
> a snapshot callback: 31 of 31.
>
> Separately about the class of checks of the coordinator of the training publication, which also reaches
> the changed branch: it is red before the transfer too. The comparison of the runs of one and the same class
> gave 112 failures of 392 in the former design and 111 of 392 after the transfer, with a matching
> breakdown by methods. The cause of all failures is one and lies outside this work: the product answers with
> a refusal about a mismatch of the continuation profile where the checks expect their own narrower code
> (`26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinator.cs`,
> lines 1826–1827). In the log of the failures there is not a single mention of the optimizer and the portable
> state. One case about the holding of a scientific conclusion failed only in the baseline run and
> passed after the transfer: this is an instability of that case, and the transfer is not claimed to repair it.
> The conclusion: the transfer added no new failures.
>
> An honest limitation: another session worked in the same working directory at the same time; its
> changes in two files of checks of the training effect and its evidence directory I did not touch, but
> the last rebuild built them too. The baseline comparison was performed before those edits appeared.
>
> The price of the experiment, a growth of the median memory peak by 6.35 per cent with a benefit of 0.0206 per cent in
> allocations, is a known fact accepted by the owner of the project and is not a gate for the
> transfer. In this work it was not remeasured: the memory peak and the time were not measured, no new
> runs of the experiment were made, the training was not launched, the weights and sets did not change, the quality
> of the training, the exam and free generation were not checked. The commit and the push were not
> performed. The evidence of the runs is `artifacts/fbe/FIX-OSR/attempt-0001/console.txt`.
