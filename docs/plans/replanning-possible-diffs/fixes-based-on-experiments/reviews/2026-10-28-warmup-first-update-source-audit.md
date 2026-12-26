# P12 / Q013: zero first LR, a valid update and the limit of the transfer

Date: **28 October 2026**. Researcher: `/root/p08_transfer_audit`, Astra ultra. Phase: **READ_ONLY_RESEARCH + this Markdown**. In the current work no build, test, inference, training, experiment entrypoint or change of product/runtime state was run. The numbers below were read from the saved attempt; additional percentages and sums were computed from JSON without model calls. This is one addressed audit of P12, not a repeated check of the whole catalogue and not a new experiment.

## 1. The result and the current status of the transfer

Confirmed: the direct `Trainer.TrainSupervisedNextTokenStep` with a fresh scheduler step0, warmup4, maxLR=.001 performs Forward, Backward and clipping, then rejects LR=0 **before AdamW**. In the saved A attempt, weights, moments, optimizer step400, SFT step0 and RNG did not change. B replaces only the first value of the schedule with .00025, then returns the original schedule and makes four real updates. This is a useful confirmation of the training mechanism and of a correctable contradiction between the scheduler and the SFT contract. No new correct sign rule was acquired: the answers stay 2/4; T2 and E1 are wrong.

**This variant B was not transferred to the main code.** The commit `f44195d55ea681eeaf3e215e4d13293f0207fe2a` was read locally: «Experiment thirteen: with a zero warm-up rate the first lesson is performed in full and thrown away, and one edit of the zero step is enough for it to reach the weights». Its 25 files are P1201 and `required-changes.md`; product Trainer/scheduler/optimizer are absent from the delta. The observed HEAD of the queue is `b47df140494fbcb0389c3aebb314c74bbeeef9d6`, the runtime source HEAD in raw is `47c914705e16113f2752160fe0baba6ac085629d`. Remote publication was not checked by this audit.

An important scope of applicability: the standard incremental factory already sets `WarmupSteps=0` before creating the Trainer. Therefore the experiment does not prove that ordinary incremental training now loses the first lesson. For pretraining a zero LR is allowed and AdamW still updates the moments/counter: the claim «the lesson is thrown away in full» does not apply to this path.

## 2. Primary sources and identity

All references below lead into the canonical repository. H=`experiments-v2/RP01-MICRO/P1201`, R=`H/results/attempt-0001`.

| What was checked | Exact source |
|---|---|
| Passport of PRIMARY and one factor | [P12 card:4](../../experimets/cards/P12-optimizer-boundaries.md), lines 8–18 |
| Saved human conclusion | [report.md:31](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/report.md), 119–190,195–318 |
| Initial state, scheduler, actual reader | [before.json:9](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/before.json), schedule89, panel142 |
| A refusal and state parity; B four updates; oracle | [arms.json:7](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/arms.json), state50/57, B75, oracle171/187 |
| Actual after | [after.json:2](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/after.json), B lines 156/194/232/270 |
| Budget, loss, full panels, resources | [metrics.json:2](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/metrics.json), panels88+, costs after 708 |
| Final receipt | [status.json:8](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/status.json) |
| Runtime source manifest | [source-hashes.json:3](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/source-hashes.json) |
| Native path and the real B call | [Program.cs:617](../../../../../experiments-v2/RP01-MICRO/P1201/Program.cs),683–710; [NativeAccess.cs:42](../../../../../experiments-v2/RP01-MICRO/P1201/src/NativeAccess.cs) |

The current native bytes were recalculated separately with SHA256 and matched the runtime manifest:

- `04.TrainingLoop/Trainer.cs`: `3d82a7edd6afa6303e09f8a4cdd7a20abc05d457ac2dc33ea41b27aba761fb60`.
- `04.TrainingLoop/Schedulers/CosineWithWarmup.cs`: `3a1b6d7e9d1dca2bccb1665980db24a1962066bc908a36598f610b31e06ecfab`.
- `04.TrainingLoop/Optimizers/AdamW.cs`: `d2df3110f6f88082fbea7b87fa55b4390f2ef1f6c63dcb84ed8f2ff5c03a2b38`.

The current `P1201/Program.cs` is not identical to the executed bytes: raw SHA `22c15eeb9a2ae132d11bd30a41a9889f416d165b386749710365307bdd814ad0`, current `b0f19a7dfbb1a8c1c630c6f7ad13a22322e113b017a3ccd8fd51904bd0143a76`. LF/CRLF does not explain this. There is no working-tree delta of this file; it was committed by the same f441. **The reason for the post-run change is documented:** [run-log-encoding-note.md:65](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/run-log-encoding-note.md) reports a new UTF-8 file writer and no repeated build/run. The published host must not be called byte-for-byte the same host that was executed, and the build of its corrected logging must not be considered verified. The current line anchors of Program are the current source; the historical actions are additionally confirmed by raw. A full reconstruction of the former 112107 bytes was not done here.

A separate, already closed documentary correction is not a new finding: [source-snapshot-compare-correction.md:18](../../../../../experiments-v2/RP01-MICRO/P1201/results/attempt-0001/source-snapshot-compare-correction.md) explains `differing_count=5` instead of 1; 17 files, 16 matched, one TensorOps differs. Raw was not rewritten; a new run is not needed. The Git blob prefix from this document must not be confused with the SHA256 of the file.

## 3. What was trained and what the consumer showed

S0 is `_shared-learned-starts/h64-rms-row/v1`, weights SHA `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`; AdamW moments and step400 and the RNG were imported. A/B begin a separate **scheduler epoch0**. This is not a claim of restoring an arbitrary scheduler from the donor checkpoint. V256/C64/H64/L1/Q4/KV2/FF176, q/v LoRA rank4 alpha8 dropout0, 896 trainable scalars. AdamW β1=.9, β2=.95, eps1e−8, decay0 is the assigned SFT configuration, not a wrong carry-over of the old DPO default.

TRAIN/retention: T1 `C# result sign: 9-4 =`→`+`, T2 `C# result sign: 4-9 =`→`-`; EXAM: E1 `8-3`→`+`, E2 `3-8`→`-` with the same prefix. Each training row has 22 tokens; the native loss trains all 21 shifted targets. LF is not added. Native [Trainer.cs:102](../../../../../04.TrainingLoop/Trainer.cs) builds targets for the whole sequence; 125 divides the gradient by sequenceLength. The answer position in raw is a readout annotation, **not a loss mask**. Therefore the phrase `exact response masks` that remains in [P12 card:10](../../experimets/cards/P12-optimizer-boundaries.md) needs the same clarification that 84–86 have already made for other H64 cards. The objective of the paid experiment must not be changed for the sake of a label. The phrase of card12 «SFT LR=.001 constant» also contradicts the local schedule8/14; the local PRIMARY override should be named explicitly.

The real consumer is [Program.cs:514](../../../../../experiments-v2/RP01-MICRO/P1201/Program.cs): `TextGenerator.GenerateDetailed`, maxNewTokens1, temperature0, topK0, topP1, verifiedEOS=null. Gold is not passed to the generator. LogP is measured by a separate Forward on the same prompt. All 16 generations ended with LENGTH_LIMIT with 1 token. This is the original single-character reader, not a post-hoc truncation of a long answer to gold.

| Row | Correct sign / actual before→after B | P(gold) before→after B | Relative change of P(gold) | Margin gold−other before→after |
|---|---|---|---:|---|
| T1 | `+` / `+`→`+` | .2597945464→.2609583965 | +.447989% |1.861236334→1.863307476 |
| T2 | `-` / `+`→`+` | .0882108742→.0896576151 | +1.640094% |−.198426247→−.179077625 |
| E1 | `+` / `-`→`-` | .0473513544→.0472204946 | **−.276359%** |−.478856564→−.494457483 |
| E2 | `-` / `-`→`-` | .0782724805→.0794011292 | +1.441948% |.386182547→.401283979 |

Correct 2/4→2/4; TRAIN1/2→1/2, EXAM1/2→1/2. T1 is really mastered in this reader before and after; T2 is not mastered. The E1 deterioration is kept; the unchanged aggregate does not cancel it. The probability percentages were obtained as `100*expm1(logP_after−logP_before)`, not as a relative percentage of a negative logarithm. For E1 the margin decreased by .0156009197; the scale of the deterioration relative to |before| is ≈3.258%. Do not automatically turn a signed margin into success/failure by percentage: on T2 it grew by ≈9.751%, but the sign is still negative.

Report:231–238 itself keeps the absence of an accuracy gain and E1. Its phrase «four lessons are too small a dose» is more correctly read as a hypothesis about the cause: an alternative dose was not checked. A directed change of three margins does not prove the mastering of the conditional arithmetic rule.

## 4. The cause and the mathematics: what exactly B checked

[CosineWithWarmup.cs:28](../../../../../04.TrainingLoop/Schedulers/CosineWithWarmup.cs): for `0≤s<W`, `lr(s)=maxLR*s/W`. With W4 at step 0 it is 0. [Trainer.cs:117](../../../../../04.TrainingLoop/Trainer.cs) does Forward, 125 Backward, 126 clip, 128 computes LR and 129–132 rejects `<=0`. AdamW is called at 135; `_supervisedStep++` only at 145. Therefore A reached neither the optimizer step nor the advance of the scheduler. A repeat of the same call without changing the configuration/state would, according to this control flow, meet step0 again; a repeated run was not performed here.

[FirstStepRateSchedules.cs:38](../../../../../experiments-v2/RP01-MICRO/P1201/src/FirstStepRateSchedules.cs) temporarily sets a native constant scheduler max=min=.00025; [Program.cs:683](../../../../../experiments-v2/RP01-MICRO/P1201/Program.cs) replaces the private scheduler only for B index0, 689 calls the real Trainer, 695–699 returns the original object. The verified series of B: **[.00025,.00025,.0005,.00075]**. This differs from a global `(s+1)/W` or SFT `GetLr(s+1)`: both such edits give **[.00025,.0005,.00075,.001]**. A general shift is not a mechanical transfer of the proven factor; it changes the following updates and pretraining or the whole SFT warmup.

The existing A attempt: 0/896 changed scalars, optimizer400→400, scheduler0→0, identical weights/moments/RNG hashes without a hidden restore. B: 4 updates, optimizer400→404, scheduler0→4, 896/896 scalars changed, deltaL2=.01747221544, maxAbs=.00190778077. A has 1 Forward/Backward, B 4; this is not a matched-work timing experiment.

Native [AdamW.cs:72](../../../../../04.TrainingLoop/Optimizers/AdamW.cs) first increments t, 96–97 update m/v, then 103–106 change the weights:

`m'=β1*m+(1−β1)g`, `v'=β2*v+(1−β2)g²`, `w'=w−η*(λ*w + mHat/(sqrt(vHat)+eps))`.

Oracle [AdamWStepOracle.cs:88](../../../../../experiments-v2/RP01-MICRO/P1201/src/AdamWStepOracle.cs) restores g from m/m', checks v', then the expected w'. In raw all four steps have 0 weight/moment mismatches. At step0 the candidate rates0/.00025/.0005/.001 give 704/0/704/832 weight mismatches. This is an independent arithmetic check of **the applied dose and AdamW consistency**, not an independent gradient/finite-difference oracle: g is obtained from optimizer moments. The correctness of the full derivative must not be claimed on its basis.

**Why pretraining is different:** [Trainer.cs:240](../../../../../04.TrainingLoop/Trainer.cs) allows 0 (`<0`, not `<=0`) and 251 calls AdamW. At η=0 the weights do not move, but m/v/t change. They influence the following updates. Such a step must not be removed as «empty» without a separate contract.

## 5. Real gaps and what is not a defect yet

1. **Confirmed late detection of an invalid LR.** The invalidity can be determined before the model call, but is checked after expensive work. The future minimal target: `Trainer.TrainSupervisedNextTokenStep`, LR resolve/validate before allocating inputs and Forward. This keeps the refusal and saves the thrown-away work; by itself it does not make warmup SFT learn. Do not pass off two changes, the timing of the refusal and a positive first LR, as one A/B factor.

2. **A confirmed transfer mismatch in the proposed general solution.** Report303–315 discusses a global shift/SFT shift; only the step0 replacement was really tested. For an exact native transfer a reasonable narrow candidate is an SFT-only first-step policy at W>0, s=0 and a correct positive maxLR, η=maxLR/W; s≥1 uses the former schedule. The default W0 is kept; a zero/NaN maxLR is not «cured» by a positive constant. A generalization from W4 to another W is a candidate with boundary controls, not an observed result. Do not choose max(minLR,η) silently: that is one more factor.

3. **A confirmed consumer boundary.** [IncrementalTrainingSession.cs:403](../../../../../14.ContinuousLearning/Training/IncrementalTrainingSession.cs) contains a comment about a non-zero first step and `trainingConfig with { WarmupSteps=0 }`, then Trainer/AdamW. [ProductionSupervisedTrainingStepExecutor:19](../../../../../14.ContinuousLearning/Training/SupervisedTrainingExecution.cs) really calls Trainer. This current bypass should be kept and covered by a configuration test. It must not be removed on the basis of P12. P12 is not a reason to change FIX-MC schedulerPolicy=NewSession or DPO.

4. **A confirmed limited state claim.** A fully keeps the listed numerical states at dropout0; after the refusal the gradient buffers are already allocated and cleared. This is not a byte-identical process state, not an absence of allocations and not a proven rollback guarantee for dropout>0. A Forward with random layers potentially changes the RNG before the late refusal; such a mode was not measured in P12. An early refusal eliminates exactly this path, but rollback for any late errors is a separate task.

5. **An addressed gap of the writer, not a refutation of the current raw.** [Program.cs:959](../../../../../experiments-v2/RP01-MICRO/P1201/Program.cs) derives learningValidity from weight movement, the external bundleQualified and the reference hash. The actual qualified BEFORE and the completeness of the after panel are not arguments of this condition. In the raw here T1 before/after is correct, so the result does not equal the P05 error 0→0. The next writer must separately accept the observed qualified BEFORE, actual updates and the full AFTER, and keep learned/retained/lost IDs. **1→0 stays a validly measured regression**, not automatically an invalid experiment; the decision transfer/goal is separated from validity. A new general FIX duplicating 80 is not needed: this is a concrete address of the same writer contract.

6. **Part of the declared guards does not take part in the terminal closure.** `guardArmABackwardRan`/`guardArmAPanelUnchanged` are written into guards793/796, but are not part of hypothesisHolds956–957; the per-step oracle results after the first are also not part of guardDoseVerified783. For the narrow hypothesis of the first update, the all-step oracle is not a mandatory criterion; for the claims «all doses are verified» and «Backward took place», these flags must be explicitly included in the corresponding claim receipt. In the current raw they are true/0 mismatches; no false actual PASS was found. The check must mutate a copy of the saved receipt and call the real builder, without a new Forward.

7. **The A/B resources are not measured; universal admission is not established.** Whole-program wall1823.6761ms, CPU1187.5ms, peak59990016B, allocated87557024B. They do not give an arm-specific delta. Neither the useful update nor the CPU exception permits considering RAM/load-save/disk regressions absent. A1/B4 are predefined different work counts.

8. **There is no saved P12 S1 for a repeated consumer.** After contains only panel/final hashes/change counts; the snapshots arrays/moments existed in memory, and only summaries were written out. The checked attempt directory has no checkpoint/S1 files; the Program writer does not save the final weights/optimizer/RNG. The model cannot be restored from SHA or oracle summaries. A repeated readout with «P12 S1» requires an artifact that is really found and verified; its existence is not confirmed. Do not repeat the historical run for the arithmetic of a report. In a separately permitted native parity validation, save the new final state once and reuse it afterwards.

## 6. The full expense and criterion 69

Raw honestly separates 5 training Forward, 5 Backward, 0A+4B updates, 16 generations, 16 scoring Forward. Native [TextGenerator.cs:203](../../../../../09.Inference/TextGenerator.cs) has one prefill ForwardWithCache; 234–235 with maxNewTokens1 exits before decode 238. Therefore the derived full count is **37 model Forward =5training+16prefill+16scoring**, 5 Backward, 16 greedy Sample, 105 training token presentations. Guard queries23/state captures12 make no additional model calls. This is a statically reconciled full count, not a new instrumented runtime counter.

Under [69:28](../69-transfer-admission-and-priority-2026-10-27.md): the useful probability improvements here are <5%, accuracy did not change; the E1 regression is visible and <5% in P(gold). 0→4 updates must not be turned into an infinite percentage. For the explicit logical incompatibility scheduler/SFT a separate repair ground applies. General-default admission on resources is for now **NOT_MEASURED**, not PASS. The CPU-time exemption concerns only CPU; RAM, allocations, disk/checkpoint bytes, load/save, accuracy and the other protected indicators stay under control. Wall time is not renamed into CPU. Small positive changes are kept; the absence of a large accuracy gain does not cancel the mechanism and the result of the attempt.

## 7. Existing coverage, exact future checks and the budget

Checked by reading, **not by running**:

| Existing test | What it already checks / the missing boundary |
|---|---|
| [SchedulerTests.cs:13](../../../../../Tests/SchedulerTests.cs) `Warmup_StartsNearZeroAndRisesToMaxLr` | Only `step0<step50<step100=max`; the exact first-step policy is not pinned |
| [SchedulerTests.cs:27](../../../../../Tests/SchedulerTests.cs) `Decay_DropsBelowMaxLrAfterWarmup` | Decay/end bound, not SFT integration |
| [ContinuousLearningTests.cs:2071](../../../../../Tests/ContinuousLearningTests.cs) `Trainer_SupervisedNextTokenStep_InvalidLearningRate_DoesNotUpdateParameters` | W0, max=min0/NaN, no-dropout, weights unchanged; not workload/moments/counters/RNG |
| [TrainerTests.cs:272](../../../../../Tests/TrainerTests.cs) `SupervisedSteps_DoNotAdvancePretrainingCounterOrScheduler` | Separate counters/trajectory; fixture W0. Keep it; do not rewrite the expected value to suit a global shift |
| [ContinuousLearningTests.cs:2035](../../../../../Tests/ContinuousLearningTests.cs) token/weight boundaries | The input boundaries already exist; extend them in a targeted way |

A future work order after direct permission of the implementation, **not executed** now:

- First a separate source-only/writer stage: make a correction receipt from the existing before/arms/after with 0model calls/updates; this is processing of the paid attempt, not a new experiment without training. Put the real status builder under unit tests and check an observed BEFORE mismatch, a missing/duplicated AFTER, regression1→0 with a valid comparison and a blocked transfer, a separate false backward guard, a late-step oracle mismatch. Keep the raw attempt, its ID and the parent reference. Mark the Logging/source mismatch; do not overwrite the recorded runtime SHA with the current one.
- Check the change of the early refusal in the existing invalid-LR test: 0/NaN/±Infinity and a negative LR; the inputs are valid; snapshots weights/moments/optimizer/scheduler/RNG before/after, no newly created Grad when initially null, and the preservation of predefined gradients under an explicitly chosen contract. For dropout>0, RNG before/after is a separate control, not a claim about an already discovered corruption. Guard tests are not a new standalone training PRIMARY.
- The native first-step policy is its own narrow method/branch inside Trainer; a public API and a product reflection seam are not required. Do not transfer the experimental reflection helper of the historical P1201 into the product. In the new `Tests/ExperimentFixes/P12WarmupFirstUpdateTests.cs`, pin W=0/1/4, s=0/1/W−1/W/total, invalid maxLR, a min=max constant, separate SFT/pretraining epochs. For W4 exactly [.00025,.00025,.0005,.00075] is expected, not a hidden global shift. The existing pretraining behaviour at lr0 separately keeps the moments/counter progression; do not rewrite AdamW.Step.
- **One proposed finite native transfer validation**, if separately permitted: a common saved S0, two independent restores, the native candidate and a test-only reference composition of the original step0 override, 4 real full-sequence SFT T1,T2,T1,T2 each. Both have the same imported moments400/RNG and schedule epoch0; W4/total8/max.001/min.0001, decay0/clip from the exact donor config. This is a check of the new native transfer, not a repeat of the original A failure for the sake of a nice metric. Actual BEFORE is mandatory; a regression AFTER is kept and blocks the transfer at the corresponding threshold.
- The budget of this **proposed new** programme, not yet assigned for launch: 8 updates/8training Forward/8Backward, a common before-panel4generation+4scoring and two after-panels of 4generation+4scoring each. In total **32model Forward=8training+12prefill+12scoring**, 12greedy Sample, 168training token presentations. No additional qualification sweeps/seed retries. Build≤600s, runtime≤1200s, total≤1800s; an append-only receipt with source/config/data/tokenizer/state hashes. Guard-model calls, if added, must be named in advance and included in the new budget, not hidden in «controls». Keep S1 of both arms, typed optimizer/RNG and the qualification; later readout/resource checks are an explicitly counted continuation of this trained attempt. Do not append anew to the original P1201 raw.
- A match of candidate/reference weights/moments and the readout within the declared tolerance checks the transfer. Measure resources around the same stage boundaries: CPU/wall/allocations separately; do not pass off the process peak as an isolated per-arm peak. If peak attribution is impossible without a new separate process, leave it unknown. Do not assign extra repetitions to reduce noise without a separate budget.

## 8. Applicability to the current plans

- [21 / FIX-MC](../21-sft-optimizer-continuity.md),113–114 already distinguishes optimizer continuation and the session-local scheduler, `schedulerPolicy=NewSession`; P12 does not replace this contract and is not new proof of scheduler resume.
- [23 / FIX-MS](../23-sft-response-mask.md) and [62 / framing](../62-supervised-framing-and-learning-readout.md): add P12 to the addresses of donor objective/readout-mask drift; do not change the full-sequence training objective of the paid run.
- [80 / P05 writer repair](../80-followup-repair-plan-2026-10-27.md): reuse the separation of real training, qualification, outcomes, transfer admission; do not bring back the rule «a weight delta means a mastered skill». At the same time do not declare a valid measured regression invalid merely because of an error after training.
- [84](../84-reporting-sampling-cache-transfer-audit-2026-10-27.md), [85](../85-reporting-sampling-cache-repair-plan-2026-10-27.md), [86](../86-reporting-sampling-cache-card-coverage-2026-10-27.md): reuse only of really saved S1, all implicit model calls are included in the expense, constructor/adapter is not proof of the consumer. P12 differs in the absence of a saved S1; the P08 continuation must not be copied literally.
- The existing plans with Warmup0/constant LR (for example 30 and 17) do not require a global schedule migration; a guard of the explicit effective config before training is useful to all of them. In the checked 01/21/85 no separate owner of a first-warmup-step fix was found; before a new FIX-ID, the parent links this finding to its new plan and does not hide the scheduler change in optimizer continuity.

The limit of reading: the primary report was read in full, the raw JSON were parsed in the listed sections, native scheduler/AdamW/SFT/pretraining and the existing tests were read in targeted ranges; governance/skills — targeted excerpts, not a full reload of thousands of lines. The unread neighbouring variants of P12, all other catalog raw files and a full behavioural diff of the historical host bytes are not claimed as checked. There are no new runtime results.
