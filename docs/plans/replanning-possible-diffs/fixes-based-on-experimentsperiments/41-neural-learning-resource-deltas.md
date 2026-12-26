# 41. Transfer of measured neural changes and the limits of the DPO context

### Q32. What the result of one step reports

**Q32 · Transferred.** The transfer concerns the contiguous axis. There are separate saved checks of axis 1 in the shape 2×3×4, of a negative axis and of the backward pass. The training step 400 → 401 checks the wiring.

**A good example for the acceptance.** Check the row sum and a separate axis with another stride using the existing check. State that the writes into already allocated memory were removed. For example, for the shape 2×3×1 axis 1 is also contiguous according to the index calculation in the code. In the saved November measurement on the middle axis, the shape 2×3×4 was used, where the stride is 4. Attributing to it a check of the shape 2×3×1 would be an error. **A bad example.** Call this result a saving of allocations or a stable speed-up of the whole training. [The analysis of the original experiment and of the history](<../fixes-based-on-experiments/audits/2026-11-15/additional-16-transfer-audit.md#follow-q32>).

**A good example.** In `8a5b1b12feb` Softmax reads the input directly when the axis stride is 1. For the other axis strides the copy remains. In the published check on the familiar T1, before and after the update 400 → 401, token 43 «+» was read. The common hash of the four trainable arrays changed. For this acceptance the saved tokens are enough. [The working kernel](../../../../00.TensorCore/Core/TensorOps.cs) · [The measurement and its result](../../../../artifacts/fbe/Q32-SOFTMAX-NO-PRECOPY/attempt-0001/05-human-summary-and-evidence-map.md).

**A bad example.** Claiming a change of each of the four arrays from the common hash, or accepting the correctness of the sign from exit code 0. The program writes `learnedSignPreserved` into the result and returns 0 even with a false value of the field, if it reached the end. In the original AC01 both variants gave 2/4 and the same allocations. The gain of 1.8815 ms is smaller than the spread of the control, 2.883 ms. The axis permutation R10 from the neighbouring commit has its own measurement. [The code that writes the observation](../../../../artifacts/fbe/Q32-SOFTMAX-NO-PRECOPY/attempt-0001/runner/Program.cs).

### What the accepted transfer confirms · 15 November

**A good example.** For Q32 on T1 the same right token was read before and after. In Q35, after the step, 2 of 20 positions were chosen correctly, as before it; the full answer is wrong in both readings. Both results are fit for describing what was preserved when the computation changed. The time and the number of computations belong to their own measurement.

**A bad example.** Calling 2/20 "an answer learned whole", or getting two independent questions from the same T1 in Q32 and Q34. These accepted transfers do not require repeating training for the sake of a new report.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q33](../fixes-based-on-experiments/01-registry.md#work-fix-rpe), [R07](../fixes-based-on-experiments/01-registry.md#work-fix-cs), [R09](../fixes-based-on-experiments/01-registry.md#work-fix-mb). The document contains several works. Each row has its own assignment and its own condition of completion. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](../fixes-based-on-experiments/03-test-and-execution-contract.md#read-and-apply) · [What to take now](../fixes-based-on-experiments/01-registry.md#executor-next).

**The acceptance is complete.** [Q35](#q35-min) was accepted in `eeacc115622`, [Q32](#q32-min) in `8a5b1b12feb`. The sections below keep the original tasks and the conditions of the performed steps. The queue of open transfers is kept in the [registry](../fixes-based-on-experiments/01-registry.md#executor-next).


## Clarification of the admission by the indicators — 3 November 2026

**FIX-MB: Suspend the common transfer because of the borderline timing.** The saving is proven, but +5.07% must not be rounded to the admissible 5%. A qualification of the saved exact measurements is needed; without a new launch in this session.

- Accuracy: The training/exam answers and the A/B state matched.
- Useful result: Allocations 13 642 496 → 12 782 336 B (−6.31%).
- Price and limitations: Time 74.021 → 77.774 ms (+5.07%): slightly above the 5% boundary, according to the rounded report.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-mb).

**FIX-RPE: Suspend the common transfer.** It entered the list because of a small saving; the growth of training time >5% is not covered by the exception for CPU.

- Accuracy: Training 1/2 → 1/2, exam 1/2 → 1/2; the final state is the same.
- Useful result: Constructions 4 → 1; allocations 13 640 016 → 13 623 456 B (−0.1214%).
- Price and limitations: Time 93.571 → 110.826 ms (+18.44%); a new cache of 1 344 B is retained; CPU 78.1 → 109.4 ms.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-rpe).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE/LEARN:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-SC, FIX-CS, FIX-AC, FIX-MB, FIX-RPE, FIX-SEXP the original data, doses, model, domain area and the owner's oracle are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](../fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-SC, FIX-CS, FIX-AC, FIX-MB, FIX-RPE, FIX-SEXP. The ground and the addressed checks: [plan 85](../fixes-based-on-experiments/85-reporting-sampling-cache-repair-plan-2026-10-27.md), [common contract 03](../fixes-based-on-experiments/03-test-and-execution-contract.md). This is a strengthening of the setup, not a claim that a defect exists in every given source, and not a new launch. The original experiment/budget/admission status are kept; continuing a skipped stage uses the same trained state, a new standalone program must contain the assigned real training. On STOP/NEXT follow the user's direct instruction, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-SC, FIX-CS, FIX-AC, FIX-MB, FIX-RPE, FIX-SEXP. Report control: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](../fixes-based-on-experiments/88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new standalone program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-SC, FIX-CS, FIX-AC, FIX-MB, FIX-RPE, FIX-SEXP

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](../fixes-based-on-experiments/76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](../fixes-based-on-experiments/77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**Addressed control of six external owners, 27 October 2026.** FIX-SC/CS/AC/MB/RPE/SEXP are here; the transferred AGC/FBM/RRD/ATS/SSR have their own current owner cards. Closing one tensor helper does not close these six rows.

| ID | Distinguishing control and the limit of the result |
|---|---|
| FIX-SC | The full IDs/mask carrier keeps the last target with input T−1. Removing only the last scored target must break the already assigned ScTensorContracts, even if the common digest of the input is unchanged. An admission refusal of A means 0 completed updates; a success of B means 200. A handler that sets success before StepVector is unacceptable. Do not compare the cost of A0 and B200 as a speed-up |
| FIX-CS | Compare all assigned logits/gradients, including the early causal row; a match of only the last position can hide a wrong mask. A Counter/shape helper does not replace this row's own H64 native training receipt |
| FIX-AC | The scratch must be fully overwritten before every reading of softmax. On the already assigned different rows the former content of the scratch does not affect the result; the same input twice does not reveal stale values. Keep the actual native softmax consumer and the price of the removed copy |
| FIX-MB | Do not mix backward Mean with forward RRD. A wrong distribution of upstream between rows must change an independent scalar gradient; the final full weights/optimizer/RNG are compared with A, not only B/B. A proven byte parity of published files does not equal a performed fresh restore |
| FIX-RPE | The identity of a cached training table includes the parameters and the actually requested positions; another context/position does not get the former row. The already assigned inference/fallback contracts stay separate; a saving of another cache is not attributed to RPE |
| FIX-SEXP | The control of the analytic gradient and of the number of Exp computations belongs to BackwardLoss, not to the loss Forward. H16 donor3/40 is a partial skill; keeping 0/2 whole answers does not prove full mastery. A comparison of the weight digest does not replace optimizer1000→1004 and typed RNG |

The full numerical oracle uses the names/shapes/bit arrays of the parameters, optimizer entries/moments/step and all typed RNG entries according to the rules of [68, U1/U2](../fixes-based-on-experiments/68-transfer-repair-followup-plan-2026-10-27.md), not ToString or an aggregated loss. The assigned donors, budgets and native admission §3/§5 are kept. The completed counter changes after a successful native call; messages about an attempt do not mean an update. The comparator checks work with copies of already taken data, without additional training/Forward. Primitive contracts without Train are admissible as unit checks, but not as a standalone new experiment.

Date: 23 October 2026. The phase of this document is **READ_ONLY_RESEARCH + planning**. Future changes and checks are assigned here; code, tests, training, builds and historical hosts were not launched by this order. Only this Markdown in the new folder `fixes-based-on-experimentsperiments` was written. The old folder `fixes-based-on-experiments` is not changed.

Eleven separate IDs are included: **FIX-AGC, FIX-FBM, FIX-RD, FIX-AT, FIX-SILU, FIX-CS, FIX-MB, FIX-RPE, FIX-AC, FIX-SEXP, FIX-SC**. The first ten concern the resources of actual training; FIX-SC concerns the agreement of the input length and the next-token targets. A small useful result is admissible; a growth of accuracy and a minimal percentage of gain are not introduced. The timing of one ordered A/B stays an observation, not a proven causal speed-up. Each ID is transferred separately, with its own A before the change and B after; the effects of different IDs are not added up.

## 1. Deduplication, status and order

The README and the rows of the [old registry](../fixes-based-on-experiments/01-registry.md), the target chapters of the [transfer contract](../fixes-based-on-experiments/03-test-and-execution-contract.md), the source symbols and the saved receipts below were reconciled. The old FIX-LC, FIX-TS, FIX-GB, FIX-NH and FIX-RMS already have plans 13/28/29/36/30. They are not described again here: FIX-FBM does not replace FIX-RMS, FIX-MB does not replace FIX-RD, FIX-CS does not change gradB from FIX-GB, FIX-SC does not repeat the selection of head rows from FIX-NH. The old weak/incomplete attempts NEURAL-FROZEN-TRANSPOSE and N62 are not used instead of the new qualified RD/AT/AGC/FBM receipts.

In the common registry FIX-SC has priority as the unblocking of training. Inside the resource group the recommended order is: AGC → FBM → RD → AT → MB → RPE → SILU → CS → AC → SEXP. This is an order of isolating dependencies and risks, not a permission to execute the program. Each A records the actually chosen product commit with the already accepted previous changes; B differs only by the current factor. Historical byte deltas must not be promised after other optimizations are layered on top.

The late SEXP receipt of 23 October updates precisely the ground of inclusion: the old 01-registry:84 and 04-evidence-and-novelty:44 recorded the absence of a measured gain/the non-execution in the former slice. This is not an existing implementation plan and not a ground to exclude the new result 39.6467→27.2809ms. The old documents are kept; **FIX-SEXP supersedes the former exclusion on the basis of the late result**, and does not rename FIX-SILU or FIX-AC.

Decision on admission:

| ID | Sufficient ground for the plan | Limitation |
|---|---|---|
| FIX-AGC, FBM, RD, AT, MB, RPE | A decrease of allocations under real updates is measured; the specified training/numeric endpoints are kept | No new proof of generalization, of a universal size of the gain or of a production transfer |
| FIX-SILU, CS, AC, SEXP | A positive wall/CPU observation is measured, there is exact reducible work and numeric parity | The causal size of the timing effect is not established; SILU and SEXP increase allocations; AC is an especially small effect |
| FIX-SC | B admits a correct shifted boundary and changes four adapter tensors; TRAIN1 correct tokens3/49→4/49 and the terminal NLL is lower | Full answers and terminal exact stay 0/2; response NLL and one rank deteriorate. This is a partial training signal and a repair of capacity, not mastery of the task |

## 2. Primary measurements: the useful and the regressions side by side

All numbers below were read from already saved reports/JSON; these are not results of the current order. There was one launch per variant, without a randomized repeated timing. `allocatedBytes` is the total allocated bytes in the named window, not retained memory and not the working-set peak.

| ID / primary receipt | A → B in one comparable window | Do not hide next to it |
|---|---|---|
| AGC: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/results/report.md), [comparison](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/results/attempt-0001/comparison.json), [A metrics](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/results/attempt-0001/A/metrics.json), [B metrics](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/results/attempt-0001/B/metrics.json) | Allocations inside step1,847,691,280→1,761,735,608: **−85,955,672 bytes**, −4.652%; wall−2590.3569ms, CPU−859.375ms | GC0/1/2 each +4; retained after the step +28,461,768 bytes. 424 first buffers/21,492,528float give a calculation of 85,970,112 bytes; it is close to the measurement, but not equal to it |
| FBM: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1/results/report.md), [comparison](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1/results/comparison.json), [A](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1/results/A/metrics.json), [B](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1/results/B/metrics.json) | Allocations inside step1,847,680,544→1,837,788,968: **−9,891,576 bytes**, −0.535%; 40 calls/2,478,080 map elements | wall+201.296ms, CPU+1640.625ms, GC+2/+2/+3. trainingAllocatedBytes has another window and the delta −9,989,776; do not substitute it for step |
| RD: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RD01/a001/results/report.md), [A](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RD01/a001/results/A/code-sign.json), [B](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RD01/a001/results/B/code-sign.json) | Allocations 13,640,016→12,984,816: **−655,200 bytes**, −4.804%; wall156.5045→105.9158ms, CPU140.625→109.375ms | peak41,893,888→42,139,648, +245,760 bytes; GC2/1/0 unchanged |
| AT: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results/report.md), [comparison](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results/comparison.json) | TRAIN13,640,016→12,457,296 bytes: **−1,182,720**, −8.671%; AFTER-readout8,203,240→7,558,120 | TRAIN wall119.3876→123.6514ms, CPU93.75→125ms. The gain of the reading after training is counted separately |
| SILU: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md), [raw](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/raw.json) | wall22.1668→19.9589ms: **−2.2079ms**; 14,784 repeated Exp removed | Allocations 13,639,760→13,698,992: **+59,232 bytes**; CPU15.625ms unchanged |
| CS: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CS01/a001/results/report.md), [comparison](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CS01/a001/results/comparison.json) | wall110.3624→85.2964ms: **−25.066ms**; computed score cells7,056→3,696 | Allocations 13,642,776 bytes, CPU93.75ms and GC2/0/0 unchanged; a transfer to the KV-cache is not proven |
| MB: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MB01/a001/results/report.md), [result](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MB01/a001/results/result.json) | Allocations 13,642,496→12,782,336: **−860,160 bytes**; 21,504 arrays of three int removed | wall74.0209→77.7742ms; CPU78.125ms and GC2/0/0 unchanged |
| RPE: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001/results/report.md), [A](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001/results/A/code-sign.json), [B](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001/results/B/code-sign.json) | Allocations 13,640,016→13,623,456: **−16,560 bytes**, about −0.12%; constructions 4→1, repeated reads 0→3 | wall93.5708→110.8264ms, CPU78.125→109.375ms; the cache retains 1,344 bytes. Do not round the small gain to zero |
| AC: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AC01/a001/results/report.md), [result](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AC01/a001/results/result.json) | wall71.1384→69.2569ms: **−1.8815ms**; CPU78.125→62.5ms | Allocations 13,642,496 bytes unchanged. NO_GAIN in the report relied on the time of the neighbouring MB; this is not a repeated comparable measurement of the AC noise |
| SEXP: [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/report.md:80), [result](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/result.json), [study](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/study.json) | Four updates: 39.6467→27.2809ms: **−12.3658ms**; CPU46.875→31.25ms; every B-step is shorter | Allocations 6,230,688→6,238,192: **+7,504 bytes**. Loading 289.0267→133.912ms points to a difference in cold costs. Even the last two steps are not independent proof of a causal speed-up |

AGC/FBM kept the final adapters, the weights file, step loss/margin, the norm of the change and the TRAIN panel. RD/AT/MB/AC compare weights, optimizer, losses and logits; SILU — 896 trainable float, 4loss and 1024logits of each end; CS — also the logits of all positions. These results of copies of the sources justify the future transfer, but are not a pass of product tests.

## 3. Exact data, trained start and expense

The new checks use builds of the real product from C:/Projects/llm_mvp_core. The old src/A and src/B are only the provenance of the evidence. The ready start is restored, and the producer's training is not repeated.

### H512: AGC and FBM

Donor: C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1. Files: bundle.json,generation.json,tokenizer.json,data.source.jsonl,data.material.json,authority.json,source-manifest.json,preparation.json,S0.weights.bin,S0.optimizer.bin,S0.rng.json.

[Generation](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1/generation.json) records V629/C2048/H512/L4/Q8/KV2/FF1408,RoPE10000,RMS1e−5;LoRA rank8/alpha16/dropout0/q_proj,v_proj;base/adapter seed20261014. Tokenizer/material bytes are kept without a repeated BPE.

TRAIN — simulation-csharp-doc-f06-008: 121chosen IDs, 75prompt, 46response targets. Historically 46/46 before/after; this is a reproduction of the row, not an independent generation. Policy restores SFT1000; reference stays the original frozenB0. **DPO starts a new optimizer0**; SFT moments are not imported. The SFT optimizer/RNG files are the donor's provenance, not an invented DPO continuation.

Composition of AGC/FBM: B0 through the original guards→policyS0→the exact material→new recipient/profile/content admission/lease/capability→[CreateForProjectLora](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:450). These are private test authorities, not a canonical parent. LR1e−5 and the native default AdamW stay as before. RNG is set in the same way from generation with dropout0; the missing DPO snapshot is not declared restored.

Per arm: 1StepVector, 4 training Forward, 2Backward, 2TRAIN-readout Forward. Pair: **2updates /12Forward /4Backward /0Generate /0 common updates**. Step loss/margin are measured before the update inside StepVector; do not call them a new post-update loss and do not add calls for its sake.

### H64: RD, AT, MB, RPE, SILU, CS, AC

V256/C64/H64/L1/Q4/KV2/FF176,RoPE10000,RMS1e−5;rank4/alpha8/dropout0/q,v;base62001/adapter62002. TRAIN: «C# result sign: 9-4 =»→«+» and «C# result sign: 4-9 =»→«-». EXAM: «C# result sign: 8-3 =»→«+» and «C# result sign: 3-8 =»→«-». Between prompt and answer there is **no LF**; 22UTF8 bytes give 21 shifted positions of full-sequence SFT. Such an EXAM does not prove a general rule of arithmetic.

| ID | Folder under C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/ | RNG |
|---|---|---|
|RD,MB,AC|h64-rms-row/v1|rms-row-reduce-probe-v1|
|AT|h64-attn-transpose/v1|attention-transpose-probe-v1|
|RPE|h64-rope-table/v1|rope-training-table-probe-v1|
|SILU|h64-silu/v1|frozen-transpose-probe-v1|
|CS|h64-causal-scores/v1|frozen-transpose-probe-v1|

The set of 11 files is the same. The exact topology/LoRA SHA are taken from the **assigned** authority.json. A matching stream name does not unite SILU/CS: topology c8d4a2f9fc2a338c39618bd8f76146c799d99c5385b2e2629dce1bb2d19403e2 and 8f58ee5df35f811e786804b8fef417d36461117404c24d8301af61548aa8e0ad respectively.

Preparation recorded 400updates, T1 W0false→S0true. TRAIN is usually 1/2 and compatible with a constant baseline; the resource PASS does not become 2/2. Typed validation receives FullCheckpointLoraTopology(4,new[]{"q_proj","v_proj"}). Restore the keyed AdamW moments/step400 and the RNG of this family; do not look for another donor, do not zero the optimizer and do not repeat 400updates.

[Trainer67](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:67) performs trainingForward117,loss/backward/AdamW135. Beta1=.9,beta2=.95,eps1e−8,decay0,LR1e−3,clip1,accum1,warmup0. Order T1,T2,T1,T2; [RD96](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RD01/a001/Program.cs:96), [SILU787](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/Program.cs:787).

Per arm 4updates+4BEFORE+4AFTER, optimizer400→404. Pair: **8updates /24Forward /8Backward /0Generate /0 common updates**. Saving/restoring checks the already measured logits and the restored arrays without new Forward. A pure resource edit keeps the numeric results of the fixture.

### H16: SEXP

[Study](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/study.json) pins PA01/repos/B and PA01/results/accepted-parent-handoff.json under C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO. SftAcceptedParent.PrepareStartLatest chooses the already existing accepted ordinal2. [Module 197–215](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/host/SftAcceptedParent.cs:197):H16/C64/L1/Q2/KV1/FF32/V256,rank2alpha4dropout0q,v,weights/moments/RNG,optimizer1000. This is a private accepted parent, not a product canonical one. New PA01/1000updates are not assigned.

LR3e−4,totalSteps2000,warmup0,clip1,accum1,decay0; AdamW is restored. [Lines 79–85](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SEXP01/host/Program.cs:79): «// file: One.cs\nstatic int One()=>1;»,Two→2; EXAM Three→3,Four→4; CONTROL «// file: Pos.cs\nstatic bool Pos(int n)=>n>0;». Here \n is one LF, without EOS/an additional LF. Lengths 36/36/40/38/44 bytes. Four updates: One,Two,One,Two, 35 shifted positions/V256.

The initial logicalstateSHA db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386;3/40partial,full0/2. Pair: **8updates /28Forward /8Backward /0Generate /0DPO /0teacher /0tokenizer-training /0 preparation**; per arm 4 training and 5+5 diagnostic Forward, optimizer1000→1004. NLL4.766696420→4.765654100 is the same in A/B; 3/40 and 0/2 unchanged. Full mastery is open; the former PA01 preparation and failedentries are provenance, not permission to repeat them.


## 4. Product changes, formulas and exact tests

All paths are relative to C:/Projects/llm_mvp_core. New methods in Tests/ExperimentFixes/NeuralResourceContractTests.cs are assigned below. Each ID has one Fact with Trait("PlanId","FIX-…") and Trait("Case","Contract"), which runs the finite subcases one after another. The listed shapes, axes and subcases are finite; **Model.Forward, training and optimizer updates are forbidden**. A limit on the number of tensor operations is not invented: the loops execute exactly the assigned data. SILU additionally has 14 scalar computations for the finite difference. The existing tests serve as sources of requirements; their current failure or pass is not claimed.

### FIX-AGC — the first copy of the gradient

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[AccumulateGrad984](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:984) calls new Tensor(gradData.ToArray(),shape), and [TensorStorage23](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorStorage.cs:23) copies the data again. Replace only this branch with new Tensor(gradData,shape); the protective copy remains. The later +=, the order of addition and the cancellation stay as before. Do not assign the external array directly.

The formula of the first accumulation g:=d, of the next one g_i:=g_i+d_i. AgcContracts: 5 subcases — independence of the first grad[.25,−.5,1,−2] from a later mutation of the input; the second addition [1,1,−1,−1]→[1.25,.5,0,−3]; the graph x*x+x at x[−2,0,3]→grad[−3,1,7]; frozen input; pre-cancel. Keep the requirements of [TensorCore237](C:/Projects/llm_mvp_core/Tests/TensorCoreTests.cs:237) and [ZeroGrad282](C:/Projects/llm_mvp_core/Tests/TensorCoreTests.cs:282). Native path: DPO→autograd→AccumulateGrad→AdamW. H512 pair §3; 4×the number of float explains the payload and does not set a platform-specific assertion.

### FIX-FBM — the broadcast map only with backward

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[MultiplyBroadcast148–214](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:148). Before allocating mappedBIndices compute a.RequiresGrad||b.RequiresGrad; the map exists only when true. Do not change the direct indices/multiplications. A frozen weight with a differentiable activation requires the map. Do not include the coordinate optimization of FIX-RMS here.

y_i=a_i*b_map(i); gradA_i=u_i*b_map(i), gradB_j=Σu_i*a_i in the former order. FbmContracts: 10 subcases — shapes [2,3,4]×[2,3,1] and ×[4], four combinations of RequiresGrad for each; incompatible shape; pre-cancel. Values −.7+.037*i, an independent analytic gold. Keep [PerRowScale696](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:696) and gamma746. The measured consumer is the frozen H512reference, not an arbitrary training:false.

### FIX-RD — sequential reduction of the last axis

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[SumAlongAxis1020](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1020), consumer [RmsNorm](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/RmsNorm.cs). For a positive last axis of contiguous storage sum rowBase+k in the old float order; leave the other axes as before. KeepDims,shape,Mean division,epsilon,cancellation are unchanged; SIMD/reassociation are excluded.

sum_r=(((0+x[rD])+x[rD+1])+…). RdContracts: 12 subcases — [2,3,4],[7],[2,5],[2,1]×keepDims true/false; axis0; negative last axis; invalid axis; pre-cancel. Gold is an independent sequential sum. Keep [Mean202](C:/Projects/llm_mvp_core/Tests/TensorCoreTests.cs:202), [RmsNorm35](C:/Projects/llm_mvp_core/Tests/TransformerModelTests.cs:35), [backward795](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:795). 655200 bytes refer to the measured 3RMS/update×21 rows×64 width and to a concrete CLR.

### FIX-AT — transposition through strides

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[Transpose710](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:710): keep identity and the 2D path; the generic rank computes strides once, without allocating FlatToIndices per element. The output stays an owning tensor, not a view. Backward is the inverse permutation. dstIndex=Σcoord*dstStride,srcIndex=ΣswappedCoord*srcStride.

AtContracts: 28 subcases — all i≤j rank3[2,3,4] (6) and rank5[1,2,3,2,2] (15); two negative-axis equivalents; two invalid axes; pre-cancel; immutability of the input; attention roundtrip. The last one uses [Lora349–398](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:349):B2/S3/H2/D4,x=−.7+.037*i,upstream=.013*(i+1)−.21. H64AT-family, TRAIN and AFTER-readout separately.

### FIX-MB — Mean backward without coordinates

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[BroadcastGradAlongAxis1049](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1049). For last-axis keepDims with a positive width take gradOut[i/axisSize]*scale; keep the accumulation order and the generic fallback. Do not change RD forward. The derivative of mean: dL/dx[rD+c]=dL/dmean[r]/D.

MbContracts: 7 subcases — [2,3,4], upstream[−.6,.2,1.1,−.4,.8,.3] with a zero and with the former grad.1; axis0; axis1; keepDimsfalse; singleton; pre-cancel. Gold is analytic. Keep Mean202/RmsNorm795. Donor h64-rms-row; the 21,504 arrays refer only to the measured graph.

### FIX-RPE — a bounded cache of training frequencies

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[GetFrequencies31](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/RotaryEmbedding.cs:31), [attention148](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:148), [diff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001/one-factor.diff). An internal training-only accessor: offset0, 1≤seqLen≤64. Public API, inference, KV/offset unchanged. Per instance one immutable record (seqLen,cos,sin); theta/dim are already immutable. Atomic publication under lock; the replacement does not mutate the table of the old graph; do not hand out a mutable cached tensor.

The frequency is defined by seqLen/theta/dim/offset; do not unite different keys. RpeContracts: 9 subcases — 1/21/64; 21→22→21 with the backward of the old graph; 65; offset1; invalid length; pre-cancel; two deterministically alternating consumers. Keep [offset14](C:/Projects/llm_mvp_core/Tests/RotaryEmbeddingPositionOffsetTests.cs:14), [rotary508](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:508), odd dimension573. The retained cache is a price; an inference gain is not claimed.

### FIX-SILU — the denominator only with safe ownership

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[Silu1132](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1132), [SwiGLU43](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/SwiGluFeedForward.cs:43), [TransformerBlock46](C:/Projects/llm_mvp_core/03.TransformerModel/TransformerBlock.cs:46). Forward x/(1+exp(−x)); cache the denominator, backward s=1/denom and the former s+x*s*(1−s), without reassociation.

[Tensor.Data16](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:16) is mutable. Therefore keep the old public overload. A new overload(Tensor,CancellationToken,bool reuseForwardDenominator), defaultfalse; pass training from TransformerBlock to SwiGLU, opt-in only for the private gate projection with training&&RequiresGrad and without mutation between forward/backward. Inference/cached/direct callers stay as before; do not transfer the static experiment flag.

SiluContracts: 6 subcases — stable-input parity; existing gradient; legacy mutation after forward; frozen; inference-false overload; pre-cancel. Gold/upstream from [Silu964](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:964), x[−3.1,−1.2,−.35,0,.42,1.7,3.4]. The numeric sweep is exactly 14 additional scalar-Silu, epsilon1e−3, tolerance2e−6/4e−4/4e−3. [Model parity930](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:930) is a requirement, not an assigned additional run.

### FIX-CS — only causally visible scores

The full square block calls CausalScores with the limit Math.Min(row + 1, bCols). The rectangular block with past keys has a separate path. The November acceptance confirms the restoration of the state of step 400. [Analysis of R07](../fixes-based-on-experiments/audits/2026-11-15/sixteen-pass-transfer-audit.md#case-r07).

The values on the visible triangle belong to the attention matrix of the given input. The output probability of a token and the saved panel of the donor have other purposes. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/SIMPLE-EXPLANATION.ru.md:53>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r07>).

**A good example.** Check the boundary of the visible positions and the values at them in the square block. Use the saved step for the claim about restoration. **A bad example.** Count the restoration of step 400 as a repetition of the four training steps, or extend the measurement to the rectangular cache.


<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[ScaledDotProduct263](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:263), [diff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CS01/one-factor.diff). A narrow causal-score kernel checks rank4, batch/head/inner dims and squareness; it keeps the SIMD dot and the summation order of each visible cell. Only j≤row are computed; the former mask turns the upper zeros into −Infinity. Scale/mask/softmax, GQA and rectangular WithPast294 stay as before.

This is not a general MatMul: backward is admissible with a zero upstream above the diagonal after the mask. A narrow named public causal API is admissible; do not invent IVT/assembly names. CsContracts: 8 subcases — B1/H4/T1,3,21/D16; B2/H2/T5/D4; upper upstream through mask; bad heads; nonsquare; bad rank. x=−.2+.007*i, compare fullMatMul→mask and causal→mask, probabilities/context/gradQ,K without a model. Keep [mask13](C:/Projects/llm_mvp_core/Tests/TensorOpsCausalMaskWithPastTests.cs:13), [backward639](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:639). The model finite-difference878 is not run here. The calculation 4×4×21²→4×4×21×22/2 concerns score cells, not all FLOP of the model.

<a id="q32-min"></a>
### FIX-AC — Q32. Remove the preliminary copy of Softmax

In [TensorOps.Softmax](../../../../00.TensorCore/Core/TensorOps.cs) for a contiguous last axis read the maximum and the exponential from the input. Normalize the result in its own output array. In the original AC01 the factor was switched on only on the last axis. In the product the condition is wider: with axis stride 1 the input is read directly, including when all later axes have length 1. With a larger stride the preliminary copy remains. The gradient and the cancellation are part of the contract. The preliminary full write of the input into the output memory is no longer needed in the chosen branch.

**Why we transfer it second.** In AC01 the time was 71.1384 → 69.2569 ms (−2.64%), allocations stayed 13 642 496 bytes. The answers of the original arms matched. The spread of the control time, 2.883 ms, exceeds the observed gain of 1.8815 ms. The card promises to remove a superfluous copy. The stability of the gain in time is unknown for now.

Take [the AC01 state after 400 updates](../../../../experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1) and lesson T1 from its `data.source.jsonl`. Read the sign of T1, perform one ordinary training step of attention and read the sign again. A finite loss, a working backward and the saved learned answer are enough. In a correct edit the answers may coincide with the old ones. The removal of the preliminary copying is visible in the branch itself. The former Softmax checks may be used on a failure. The time 71.1384 → 69.2569 ms is a result of AC01 with a spread larger than the difference. Moving on through the registry does not require a new benchmark, ten new tests or bitwise equality of the training results. [Experiment AC01](../../../../experiments-v2/RP01-MICRO/AC01/a001/results/report.md) · [Data](../fixes-based-on-experiments/codex-158-learning-sets-transfer-coverage-2026-11-04.md#open-transfer-data).

<a id="q35-min"></a>
### FIX-SEXP — Q35. Use the same exponential when computing the gradient

Trainer allocates a working array of the vocabulary size once per call and overwrites it for each next row. The 2/20 recorded for One.cs before and after step 1000 → 1001 do not identify the coinciding positions. [Analysis of Q35](../fixes-based-on-experiments/audits/2026-11-15/sixteen-pass-transfer-audit.md#case-q35).

Match the saved exponential with the gradient of the same row. The check of the formula and the count of computations can be executed without a threshold on the accuracy of the model's answer. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/BOOK-FORMULAS.md:89>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-q35>).

**A good example.** Point to the place where the exponential is written and where the same value is read when the gradient of this row is computed. **A bad example.** Require exactly 2/20 or a match of all logits for the acceptance of the reuse of the exponential.


In [Trainer.BackwardLoss](../../../../04.TrainingLoop/Trainer.cs) compute `exp(logit − max)` once per row for each element. Write the values into one working array per call and use them both for the denominator and when computing the gradient. For the next row fill the array again. Keep the scale, target and gradient accumulation.

**Why we transfer it.** On four updates SEXP01 reduced the number of exponential computations from 71 680 to 35 840. The measured time was 39.6467 → 27.2809 ms, allocations grew by 0.12%. Correct tokens stayed 3/40, full answers 0/2 in both arms.

**How to prepare the start.** In the working PA01/B, `000002/weights.bin` had 43 499 bytes at the moment of the reconciliation. The manifest requires 43 500. The other four files from the list `payloads` in this folder matched the manifest. For your own run copy `experiments-v2/RP01-MICRO/PA01/repos/B` into the attempt folder as `B`. In the copy replace only `training-artifacts/models/code-documentation/sft/rp01-ingress-h16/v1/checkpoints/000002/weights.bin` with the bytes of the local object `.git/lfs/objects/ba/8e/ba8ec8c20250bc431da4bf9993ff22c508422cd7224b5c57cec33ce7b98c6e0e` from the core root. Pass the root of this copy to `SftAcceptedParent.PrepareStartLatest` with the original `accepted-parent-handoff.json`. If the working file already matches this SHA, the loader may take the original B at once.

Restore the accepted parent step 1000 from [PA01](../../../../experiments-v2/RP01-MICRO/PA01/results/accepted-parent-handoff.json) through the same loader as in the [SEXP01 training example](../../../../experiments-v2/RP01-MICRO/SEXP01/host/Program.cs). Take one lesson `// file: One.cs` with the answer `static int One()=>1;`. One SFT step must pass through the changed backward, give a finite loss and move the optimizer step by one. Next to it record the number of correct answer tokens before and after. In the original experiment it was 3/40 on the panel and 0/2 full answers. The reduction of the number of computations is confirmed by that experiment; a new right full answer is not required from this optimization. With a wrong gradient check the rewriting of the buffer for each row, target and scale. After the addressed check go to Q34. [Primary result](../../../../experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/result.json) · [Data](../fixes-based-on-experiments/codex-158-learning-sets-transfer-coverage-2026-11-04.md#open-transfer-data).

## 5. FIX-SC — the last target and the input capacity

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[Report 152](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/report.ru.md:152), [compareA](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/compare/A/arm-result.json), [compareB](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/compare/B/arm-result.json), [prepareB](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/prepare/B/arm-result.json), [calibrateA](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/calibrate/A/arm-result.json). The completed attempt-0001 was used, not the CRLF/failed roots.

Historically T65 does not fit into C64, and inputprefix64 predicts all 64targets. B200updates changed 4adapter tensors; TRAIN1correct3/49→4/49, first20:2→3; terminalNLL improved by .027169/.004342. Fullresponse0/2, terminal exact0/2 unchanged; the two-candidate accuracy1/2 is a constant baseline. ResponseNLL is worse by .000151/.000713, rank124→125 worse, EXAMcorrecttokens0. The old full expense **400updates/1672Forward/808Backward** included CalibrateA200; this diagnostic expense is not assigned again.

A single factor requires two consistent edits:

1. [DpoExactPairMaterial.Validate94–129](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs:94): for exactT≥2 check T−1≤min(policyC,referenceC). Digest/admission/IDs/masks/tokenbounds unchanged. T>C+1 is rejected; do not cut targets and do not replace the input capacity by the number of scored labels.
2. [DpoTrainer1007](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1007): exactpolicy/reference get prefix[0..T−1), the graph keeps the full IDs/masks. The common TargetRowCount checks logitrows=T−1; scoring/Backward use target[i+1],responseMask[i+1] and the former sum-normalization. Legacy nonexact keeps fullinput; the last target does not disappear.

Causal attention makes the last full input unnecessary for the previous logits. The historical A/Bdiff are SC01/src/A/DPO and src/B/DPO in these two files. The helper checks rank before Dimensions[1]; do not transfer unsafeordering. Do not add FIX-PD/NH to this diff at the same time.

Data: [control](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/fixture-control.jsonl), [boundary](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/fixture-boundary.jsonl), 2 rows each. Prompt «// file: One.cs\n»/Two; controlchosen «static int One()=>1;\n// expected return value: 1»/Two→2; boundary changes return to numeric. Rejected changes the last 1↔2. JSONbytes/LF are kept, vocab256/no merges/noEOS; T64control/T65boundary.

[LoadModels421–453](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SC01/src/Common/ContinuousLearning/Sc01ExperimentBridge.cs:421):H16/C64/L1/Q2/KV1/FF32/V256,rank2alpha4dropout0q,v,base777,LoRA20261020,stream restore-minimal-set. Donor C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/trained-weights.bin,43,500 bytes; logicalstateSHA db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386. FileSHA is pinned by savedrequest/prepare; do not confuse it with the logicalhash. The SFT1000 donor is partial: 3/40, full0/2; the same policy/reference weights, referencefrozen, freshDPOoptimizer0. No SFTmomentimport/fakeDPOlineage.

### Minimal future check without a repeated calibration

Fact ScTensorContracts: 6 finite subcases without a model: TargetRowCount(T/T−1); the last gold differs from the second-to-last; sum against mean; zero mask; incompatible shape; legacy full. A fixed delegate calls the real private scoring/backward helpers on artificial logits; the seam is the same in A/B.

Fact ScLearning: the same donor and 4readout — boundaryOne, boundaryTwo, EXAM «// file: Three.cs\nstatic int Three()=>3;» and «// file: Four.cs\nstatic int Four()=>4;». Each reading is one policy Forward on the prefix without the last token and the response mask. This is the same observer in A/B: it reads T65 through input64, although the old training admission rejects it. BEFORE/AFTER4+4 per arm; full/partial/terminal exact/rank/NLL are taken from the same logits.

Before the updates, one numeric control, **only controlOne**, per arm: policy chosen/rejected and reference chosen/rejected — 4Forward, 2policy Backward, 0updates. Compare the full A and the shifted B gradients with tolerance1e−6 (historical max3e−7); then clear the gradients and check that weights/optimizer/RNG are unchanged. Do not train the control. Do not launch CalibrateA200.

A makes one admission attempt on boundary: a refusal before Forward/update is expected; AFTER reads the original state. B performs exactly 200StepVector, One/Two alternately, the native SC settings/LR unchanged, without topping up. Overflow/digest/legacy guards are checked without model calls. This is a new authored finite plan, not an already measured shortened replay.

| Stage | Updates | Forward | Backward |
|---|---:|---:|---:|
| A:control+4before/4after+expected refusal |0|12|2|
| B:the same control/readout+200×4F/2B |200|812|402|
| **Full future FIX-SC** |**200**|**824**|**404**|

Generate/teacher/tokenizer-training/preparation=0. New Forward for the sake of report/save/load are forbidden. The forecast 3/49→4/49 does not become a mandatory gold; the full skill at 0/2 stays open. The time A0/B200 must not be compared as a speed-up.


## 6. Future files and an unambiguous launch of the chosen ID

The [contract 02](02-native-transfer-and-test-repair.md) is mandatory together with the [canonical A/B](../fixes-based-on-experiments/03-test-and-execution-contract.md#native-ab-transfer). The working folder is C:/Projects/llm_mvp_core, without a worktree and without a copy of the product. The future executor uses the default model of their session, without override and without a nested AI. The report is written in Russian. The researcher does not launch the program now.

| Future path under the canonical root | Purpose |
|---|---|
| Tests/ExperimentFixes/NeuralResourceContractTests.cs | Ten separate Facts from §4, without model calls |
| Tests/ExperimentFixes/DpoShiftedContextContractTests.cs | ScTensorContracts and the refusal checks from §5 |
| Tests/ExperimentFixes/NeuralResourceLearningTests.cs | Eleven Facts, one per ID, the exact expense of §3/§5 |
| Tests/ExperimentFixes/NeuralResourceFixture.cs | Reading of the pinned bytes, typed validation, restoration, composition of authorities and results; without a copy of learner/kernel |
| Tests/Fixtures/ExperimentFixes/v1/NeuralResourceDeltas/ID/manifest.json | The exact source paths/SHA256, profile, data, RNG/optimizer, budget; the same file in A/B |
| Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 | Explicit dispatcher11ID, Baseline/Candidate, one launch of a stage |
| Tests.Support/ExperimentTransfer/Compare-NativeAB.ps1 | Reading of the results and the check of identity/parity/counters/regressions; without model calls |

These new files are **not created**. Project: [Tests/LlmFromScratch.Tests.csproj](C:/Projects/llm_mvp_core/Tests/LlmFromScratch.Tests.csproj), Release/net9.0. Each Fact has Trait("PlanId","FIX-…") and Trait("Case","Contract") or "Learning". The filter is strictly **PlanId=FIX-AGC&Case=Contract**, then **PlanId=FIX-AGC&Case=Learning**; only the assigned ID changes. Before the launch the dispatcher requires exactly one discovered Fact per filter. Zero or two and more is an error without a launch. No Theory with an opaque ID, no class wildcard and no launch of the whole assembly.

| ID | Contract Fact / subcases | Learning Fact / full native expense A+B |
|---|---|---|
| FIX-AGC | AgcContracts /5 | AgcLearning:2U/12F/4B |
| FIX-FBM | FbmContracts /10 | FbmLearning:2U/12F/4B |
| FIX-RD | RdContracts /12 | RdLearning:8U/24F/8B |
| FIX-AT | AtContracts /28 | AtLearning:8U/24F/8B |
| FIX-MB | MbContracts /7 | MbLearning:8U/24F/8B |
| FIX-RPE | RpeContracts /9 | RpeLearning:8U/24F/8B |
| FIX-SILU | SiluContracts /6 and 14scalar probes | SiluLearning:8U/24F/8B |
| FIX-CS | CsContracts /8 | CsLearning:8U/24F/8B |
| FIX-AC | AcContracts /10 | AcLearning:8U/24F/8B |
| FIX-SEXP | SexpContracts /6 | SexpLearning:8U/28F/8B |
| FIX-SC | ScTensorContracts /6 | ScLearning:200U/824F/404B |

107 finite subcases in total in the full list for one variant. Only the chosen row is launched in each of the two stages A/B; only SILU additionally has 14 scalar computations for the finite difference. An arbitrary limit of operations inside the fixed tensor loops is not introduced. This is not Model.Forward. The expensive LoraTests878/930, DpoObjective195, TrainerTests71 are **not assigned here for launch**; they were used as requirements. A wide regression suite requires a separate explicit finite list and expense, not a free addition.

[Native DpoObjective195](C:/Projects/llm_mvp_core/Tests/DpoObjectiveConsistencyTests.cs:195) confirms the real StepVector and the checks of allowed keys/reference. The test capability is valid only in the test assembly. H512 uses original B0 guards→policyS0→material→recipient/profile→private admission/lease→CreateForProjectLora. The donor does not pass on a licence. Full-checkpoint validation receives rank8/H512, rank4/H64, rank2/H16 and q/v; the optimizer is restored by the real parameter names, not by the traversal order.

Before A the common harness/fixtures are created and baselineCommit is recorded; the production factor is still the old one. Order: build/discovery, Contract Fact, Learning A. The new contract may give an expected fail of A; an existing fail must not be hidden. Then one product diff, candidateCommit and the same checks of B. The B-only API is resolved by a lazy concrete delegate/reflection; its absence in A is recorded and does not break the compilation of A.

The designed commands are **not executed**. First the named extension of the harness must be implemented:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-AGC -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
# Only after a separately allowed product diff:
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-AGC -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

The other ten IDs use the same CLI with the assigned PlanId. The limit of 1800 seconds per stage is the author's finite limit, not a proven sufficient time. A normal wait of your own process is not limited to two reads; yield/handle does not mean completion. Do not promise a notification without a real wait, do not create a background monitor, unrelated work or a new attempt. On STOP end only your own process according to 02; on a direct NEXT leave the goal open and do not finish the old reports/checks.

### Ownership of the stages A and B

Assigned: C:/Projects/llm_mvp_core/artifacts/fbe/ID/attempt-0001/{A,B}. Names: source.json, fixture.json, calls.json, before.json, steps.jsonl, after.json, costs.json, state-write-status.json, S1.weights.bin, S1.optimizer.bin, S1.rng.json, completed.json. These are future paths.

**A completed A is a mandatory input of B, not a reason to refuse the whole attempt.** It is allowed to read and reuse a checked completed receipt of the same stage, but not to execute the stage again. A live owner handle of the same stage is waited for; UNKNOWN is diagnosed by the same owner. A foreign identity, incompatible manifest/commit or unfinished artefacts without a confirmed owner forbid a new launch. They must not be bypassed by attempt-0002 or by a new root. B gets a separate stage claim bound to the completed A and to the same fixture/harness hashes; A is not overwritten.

First capture the available terminal weights/optimizer/RNG and the already measured readings; save them with independent CreateNew calls with separate errors; then typed validation/readback; completed.json last. An error in the validation of the weights must not cost the available moments/RNG. Train/Forward are not repeated to restore a report.

## 7. Levels of checks and the change of old tests

Unit confirms the formula, the indices, the cancellation and the ownership of arrays. Native integration confirms the real chain learner→model/autograd→optimizer→save/restore→reading of the same readings. This is E2E **inside the training mechanism**, not userprompt→domainrouter→answer. The latter stays a separate [plan 20](../fixes-based-on-experiments/20-prompt-domain-e2e.md); these resource fixtures do not require new router fits.

Existing tests are not declared failing; their fixed gold and negative cases are kept. In FIX-SC only the admissibility of exact T=C+1 with a check of the last target changes; legacy/overflow/digest/frozen state are mandatory. In the other factors a change of the arithmetic order is another factor, not a reason to weaken the tolerance.

Time and allocations do not become hard platform unit assertions. Useful and negative axes are shown separately. Full response, partial token and NLL are not interchangeable. A resource-side preservation of a narrow skill is admissible, but the full acquisition of the answer is not closed by it.

## 8. Coverage and what is not verified

Read in a targeted way: TensorOps148–214/710–852/984–1065/1132–1163, Tensor16–70, TensorStorage1–27, RotaryEmbedding1–84, SwiGLU1–53, CausalSelfAttention130–168/263–320, TransformerBlock calls, Trainer67/117/135/389–426, DpoTrainer995/1007–1120/CreateForProjectLora, the exact SC diff of the two files. Bodies of existing tests: Lora349–398/696–745/795–830/930–1003, DpoObjective195–225. Other names were found in a targeted way; their full reading or execution is not claimed.

The reports/target sections and the structured raw of the eleven candidates were read; SEXP report1–166/result/study/one-factor.diff is a late addition. Binary checkpoints were not loaded into a model; ABI was not checked by a launch. Pins: AGC/FBM883496bca18113bf37e0afe683c75b05a0075048; RD/AT/MB/AC66947785d1318f7cbbc88118f3156cdc75001e16; RPE0b76ab950d82534f5904005dda096545505ae307; SILU/SEXPfb9175cc752d41e1cb525e0609b7c96140940217; CS26332500f76ea8345256c73ecfd44c0023b7e883. These are not future baseline commits. The parent inventory named ff6ed114; the worker did not publish to Git.

TARGETED_READ skills under C:/Projects/llm_mvp_core/docs/skills: architect-behavior-classifier26–52, planning-session-startup26–50, phase-planning26–50, plan-review40–65, code-examination41–67, generated-code-review54–78, prompt-patch-authoring63–100, output-readability-gate1–6, human-communication-GLOSSARY5–25. This is not a full reload. Historical instructions are evidence; the current phase defines the authority. Tables are not "check cycles". The ContextMode reading did not complete, a limited file analysis was used; truncated outputs are not presented as a full reading.

Not executed: eleven transfers, build/discovery new tests, native A/B, wide regression, portability of timing, full applied E2E and mastery of the answers. No future check is marked PASS.

> Note of 22 November 2026 (executor): the transfer "rotary positions reuse the frequencies of the training pass" (work item Q33 in the transfer registry, card code FIX-RPE) is done according to the prescription of the section above; the architecture was not invented.
>
> What was changed. In `03.TransformerModel/Layers/RotaryEmbedding.cs` the following were added: a limit of the narrow area (window length from 1 to 64), a description of one immutable record (window length, cosines, sines), a publication lock, a record field and an internal method of getting the frequencies of the training pass `GetTrainingFrequencies`. In `03.TransformerModel/Layers/CausalSelfAttention.cs` (line 148) the training pass takes the frequencies through this method, and the inference path is left with the former call. Public overloads, the application of the rotation, the mathematics of the angles, the tensor shapes, the error semantics and the path with the key cache and its own position offset (line 219) were not changed. The static experiment switch and the counters of constructions and reuses from the pinned sample edit were not transferred into the product.
>
> The full list of quantities on which the content of the table depends is exactly four: the window length (sets the number of rows), the position offset (sets the position value), theta (the frequency denominator) and the head dimension (sets the width of the table and the frequency exponent). Nothing more: there is no random number generator, no mutable setting and no external state in the construction.
>
> What proves that the key includes each of the four. theta and the dimension are fields of `private readonly`, assigned only in the constructor and nowhere else in the class, and the record lies on the same instance, so for its lifetime both quantities are constant; an instance is created one per attention layer. The offset is pinned to zero by construction: the internal method does not accept an offset and goes to the overload without an offset, and the path with an offset does not access the record and does not change it. The window length is the only remaining quantity, and it is compared explicitly before handing out. Checked not only by reading: the deliberate corruption "the key loses the window length" and the deliberate corruption "the record is built for offset 1" both turn red with a mismatch of numbers, and the second one does so with matching array shapes, that is, exactly in the silent case that had to be feared.
>
> What happens when the length changes. A length smaller than the former one and a length larger than the former one behave the same: the key does not match, a new pair of tensors is built, the record is replaced as a whole, the former tensors are not changed. This is essential, because the backward pass of the rotation holds references to the cosines and sines in its closure and reads them at the moment of the backward pass; therefore an already started backward pass reads exactly the numbers it captured, and this is pinned by the subcase 21 -> 22 -> 21 on a gradient of 1344 numbers. A length larger than 64 and a length not larger than zero go to the former open path, neither read nor change the record, and the former refusal at a non-positive length is kept. Cancellation before the call refuses before any reading and construction.
>
> Who owns the table and whether a consumer can spoil it. The owner is the instance of the rotary encoding, that is, the attention layer in which it was created; the record is private, there are no static fields shared between layers or models, each layer has its own record. The record is not handed out: the method is declared internal and is absent from the public set of the class (checked by reflection). An honest limit: the data array of a tensor is open for writing, so inside its own assembly an edit is theoretically possible; the only product consumer — the application of the rotation in the tensor kernel — was read in full: it only reads the cosines and sines and writes the result into a separate new array. Besides, the tables are not entered into the computation graph: only the input is added to the children of the result, and the flag of needing a gradient is taken only from the input, so neither gradient accumulation on the tables nor a linking of two graphs through a common table arises. A protective copy at hand-out was deliberately not added: it would reduce the transfer to nothing, because the tables would be assembled again, and it would go beyond the card's prescription.
>
> Which existing checks were run — 30 named methods with targeted method filters, without a class filter and without a run of the whole project: all seven methods of the checks of the rotary encoding offset; the backward pass of the rotation against rotation by transposition and against the finite difference; an odd last dimension; the round trip of the attention shape; the permutation of attention axes (nine methods); causally visible attention cells (four methods); the backward pass of the model through the final norm against the finite difference over four projections; the match of the forward pass of the full model in training and in inference with zero tolerance; the path with the key cache (five methods). All green: 30 requested, 30 executed, skipped 0, 40 cases, exit code 0. The new check — one method `RpeContracts` with nine subcases assigned in the section above — is green; by the card's identifiers exactly one such method was discovered.
>
> The price number recorded at this row — training wall-clock time plus 18.44 percent — was accepted by the project owner on 22 November 2026, is not a gate and was not remeasured by this work: counters for checking the price were not transferred into the product, time and memory were not measured, the two arms were not compared.
>
> Evidence: `artifacts/fbe/FIX-RPE/q33-rotary-frequency-reuse/console.txt` and the subfolder `steps` next to it. No commit was made.
