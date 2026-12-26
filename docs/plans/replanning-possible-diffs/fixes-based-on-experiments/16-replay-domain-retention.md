# FIX-N63R: preserve an available lesson of the domain in the common replay memory

<a id="implemented-20261209"></a>
## 9 December 2026: marked as implemented at the owner's instruction

Note of 09.12.2026 (the executor at the owner's instruction). The mechanism is already in the live code: in `16.AutonomousLearning/Training/ReplayBuffer.cs` the method `Add` at an overflow removes lessons one at a time, and the choice of the victim is moved into a separate method `IndexOfLessonToDropWhenSharedBufferOverflows`: the lessons are counted by the name of the domain, and what is given up is the oldest EXTRA lesson of a domain that will still have a lesson left, therefore the common oldest range is not deleted. It is published by the commit `80f94824ae0` of 19 November 2026; the seam that was named a defect is not in the source tree. Why the architect did not take this card into work in the session of 9 December 2026 and went to look for another one: the mechanism is already in the live code, therefore there is nothing to transfer: a new slice on this row would give zero executable product lines, and the owner directly forbade passing off such a slice as a transfer. The former sections of the card are kept without edits and remain the history of their slices.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q21](01-registry.md#work-fix-n63r). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

**A prevention for the acceptance, not a lifting of the ban on the common transfer:** pass [the addition 48](../experimets/codex-48-post128-executor-verification-2026-11-03.md) to a separately assigned QA. Show acquired/retained/lost by IDs and the actual dose of each side; the same total accuracy does not exclude a loss of old answers. An honest loss is a scientific result and a limitation of the admission; a missing/false record is a procedural defect. Do not correct gold by actual, do not bring buffer replay to a fictitious DPO, do not restore S0 before the measurement of the loss. The old results and the refusal of the transfer that is in force are kept.

## Clarification of the admission by the indicators — 3 November 2026

**FIX-N63R: Do not admit the common transfer.** It entered the list because of the retention of one old lesson. There are substantial losses of other lessons and an incomparable training dose.

- Accuracy: The old A07: the trained start is 22/49; after A 2/49, B 15/49 (+26.53 p.p. A→B), C 4/49.
- Useful result: The retention of the selected old lesson is noticeably better.
- Price and limitations: The new N01 22 → 18 correct tokens (−18.18%), N02 28 → 25 (−10.71%), the old A01 2 → 1. Allocations 5 863 987 776 → 12 124 886 728 B (+106.77%); time 12 217.55 → 28 327.05 ms (+131.86%). 800 against 1200 updates.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-n63r).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[120-executor-context-and-test-repair-contract](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks REPLAY/CONTINUITY:** WRONG: a correct Sample or a call of a new learner proves the continuation of an old skill. CORRECT: named donor → independent A/B/C weights+keyed optimizer → the actually passed replay rows → Trainer → the same 32 assigned qualification/final readouts. Consumer-five separately: sessionFactory returns the restored H32, the final LoRA preparation keeps its adapters, PrepareBatch/TrainPreparedAsync passes 6 rows; 22before/after readouts refer to this same owner. A change/zeroing of the state before the "after" reading makes the retention unproven. The retained A07/EO02 is a partial useful axis; do not hide the other losses. No additional Forward at reload, bootstrap or external mutation fixtures.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
**The POST102 agreement:** [40-effective-executor-context](../experimets/40-effective-executor-context-2026-11-02.md) is mandatory for a concrete assignment together with the full stack of the contract 120. [120-post102-transfer-and-executor-audit](https://github.com/lubochka/llm_mvp_core/blob/d18b716e4a855f6dd94415104f48999876108a51/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-post102-transfer-and-executor-audit-2026-11-02.md) is a separate source of facts, [121-post102-addressed-repair-plan](https://github.com/lubochka/llm_mvp_core/blob/d18b716e4a855f6dd94415104f48999876108a51/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md) are future addressed repairs. The acceptance uses the actual caller and the same callable/options as the calibration. A number of a document, a new object or a nonzero exit do not allow a repeat of a paid update: record owner/checkpoint/stage, after a saved S1 restore only the assigned readings/report with additionalTrain0. An unknown stage is HOLD, not a new entry suffix. Do not mix Mechanism N/A with an unmeasured existing state.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

**A comparison of replay must continue one lineage of memory.** P103 showed how two independent results of Train were mistakenly called forgetting. Here explicitly record the identity of S0, the operation of the continuation, S1 and the composition of replay; if there is no continuation in the API, mark CONTRACT_ABSENT, do not substitute a new singleton factory for it.

**Observation:** the full answer of every former and new row, the correct steps/terms, the target owner, the state hashes. The number of records or the length of the result does not replace retention. A corrupted former answer of the same length must fail with the same evaluator; a wrong routing owner does not get a success from the common sum of correct rows.

**Restoration:** Save→a new object→Load→the ordinary consumer, without a repeated replay-training. If several learned components change, a partial failure of the loading leaves the former published state in place. Separate the price of the new lesson, of replay and of the independent diagnostic fits, including the failed attempts. Correct historical conclusions by an addressed correction receipt, without rewriting raw and without training for the sake of a wanted report.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

In a training check the actual logits/vector/mask from the restored state must get into the assigned trainer/reader; a canned tensor is allowed only in a separately named component test. A zero optimizer step delta and unchanged weights do not prove the absence of Backward. The receipt distinguishes measured/structural/unknown; this boundary of the P08 consumer already had to be corrected. A reading of the reference cache or of the learned memory that is provided for by the contract is allowed: what is checked is the actual hit/miss and the binding to the correct state/key. The prohibition concerns a substitution of the checked producer by an oracle prepared in advance, and not the mechanism of FIX-LC itself.

For FIX-N63R the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

For a DPO metric state the unit pair/step/panel, the weights and the phase. A counterexample of one step with margins [+1,-3]: the share of positive pairs is 0.5, the sign of a positive average is 0; a coincidence of these counts on the original experiment does not make them one metric. The check calls the full writer with metric_definitions, and not only the internal builder. An unmeasured time of SFT is null, not 0; do not rewrite the historical receipts.

Applicability: FIX-N63R. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the statement of the task, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check separately the optimizer step, the scheduler step and the number of updates really applied. The counterexample P12: the imported moments of AdamW400 are compatible with a new epoch scheduler0; P10, on the contrary, uses a fresh DPO0. Do not carry the fresh/import rule over from a neighbouring experiment. After a refusal reconcile the weights, the moments, the RNG and the executed Forward/Backward; a report about correct answers without the assigned training does not close the training goal.

Applicability: FIX-N63R. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements by [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-79-followup -->
## A clarification after the later corrections and P03–P05

Retention is first qualified on the saved original reader. A change of maxTokens/EOS between the donor and the check is INVALID_UNQUALIFIED_BEFORE, and not forgetting. Keep both records: the raw of the current consumer and the separate evaluation of the former one; do not mix them in an average. A new replay cycle is not needed to correct an erroneous reader if the original observations are already recorded.

The grounds are [79](79-followup-transfers-and-learning-audit-2026-10-27.md), the addressed plan is [80](80-followup-repair-plan-2026-10-27.md). This is a change of the requirements and of the status by the sources read; checks that were not applied are not declared passed. The card's own budgets and historical results are kept.
<!-- END audit-79-followup -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification by the new audit of 27 October: FIX-N63R

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN/STATE by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The distinguishability of the effect and of the preserved skill, 27 October 2026.** The presence of CODE_Q in the buffer is checked together with its actual participation in the native SFT and with the item-by-item old/new responses. A buffer with correct IDs whose lessons did not reach the Trainer does not pass the test. Save the actual number of completed updates, the total shifted/response token exposures and the weight of each lesson by arms: an equal number of steps or size of the replay buffer does not mean an equal training dose. The original unequalized token budget is not passed off as an isolated proof of the policy at an equal dose.

After the final LoRA preparation learned-before is taken; a repeated zeroing of adapters/moments, a repair-Train before the evaluation and a replacement of the acquired gold with a new stale target are forbidden. The already assigned consumer-five and the training panel remain separate; adding a new matched-dose arm or raising the budget is not assigned here. A partial retention of tokens with wrong whole answers does not close full-answer retention and does not qualify a common rollout when there are regressions of other rows.

**A clarification of the execution, 27 October 2026.** Check not only the size of the replay list, but the identity of the saved lesson of each assigned topic before it is passed to the real learner. After the new lesson record the retention immediately, without a preliminary repeated presentation of the forgotten gold: such a replay would hide the loss that is being studied. In the retention readout there is one unchanged correct target; the number of replay entries and a successful reading of the file do not replace a nonzero training result. The negative controls and the budget of this card are kept.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Status: **a conditional candidate by the measured retention of a part of the tokens; not a readiness for release**. Date: 21.10.2026. The sources are pinned at `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`. This document plans future changes and checks; the code, the training and the tests were not executed in this session. The next ID and the dependencies are taken only from the [registry](01-registry.md). [The state and the fixtures](02-learning-state-and-fixtures.md) and [the contract of execution](03-test-and-execution-contract.md) are mandatory.

## 1. The measured ground and the exact boundary of the success

The ground is **N63R-PROBE**, and not the former nine-step card attempt N63-AR-CAP with `0→0`. The probe first acquired a partial skill on A01/A07 and saved the weights with the moments. Then the common FIFO evicted CODE_Q from the buffer after BUG was added; the experimental policy left one lesson of CODE_Q that really took part in the subsequent SFT updates. This is a useful retention of tokens, and not only a check of the composition of a list. [The program](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/Program.cs#L77), [raw](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/results/n63r-probe.json#L7952).

All the numbers below are correct response tokens when the correct prefix is fed. The whole answer is wrong **in all the states and rows shown**; free generation is not measured.

| Row | Trained "before" | A: FIFO, without replay | B: A07 is kept | C: without replay, as many updates as B |
|---|---:|---:|---:|---:|
| Old A07, 49 tokens | 22 | 2 | **15** | 4 |
| Old A01, 43 tokens | 23 | 2 | **1 — worse than A/C** | 2 |
| New N01, 26 tokens | 0 | 22 | **18 — worse than A/C** | 24 |
| New N02, 31 tokens | 0 | 28 | **25 — worse than A/C** | 28 |
| EXAM EO01, 45 tokens | 6 | 1 | **0 — worse than A/C** | 1 |
| EXAM EO02, 49 tokens | 15 | 1 | **15** | 3 |
| EXAM EN01, 35 tokens | 1 | 4 | **1 — worse than A/C** | 2 |
| EXAM EN02, 29 tokens | 0 | 3 | **1 — worse than A** | 1 |

For A07 the response NLL after A/B/C is `5.588743 / 3.593689 / 5.751105`; before it was `3.252996`. B loses less than A, but is still worse than its own "before". For EO02 B keeps 15/49. This is a success by these metrics and by the topic **explanation of the behaviour of C# / CODE_Q**. It must not be concluded from it that all the former lessons are preserved, that all the new lessons are successful or that it is fit for other domains. BUG here creates a load on the common buffer and is not part of the training of CODE_Q. [The full per-row readouts](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/results/n63r-probe.json#L7979).

| Cost of the continuation | A | B | C |
|---|---:|---:|---:|
| Updates | 800 | 1200 | 1200 |
| Presented input tokens | 63 600 | 118 800 | 95 400 |
| Bytes allocated | 5 863 987 776 | 12 124 886 728 | 8 795 992 464 |
| Wall, ms | 12 217.5506 | 28 327.0492 | 17 791.1449 |
| CPU, ms | 10 406.25 | 22 125 | 16 484.375 |

B received 50% more updates, 86.79% more input tokens, 106.77% more allocations and 131.86% more wall than A. C equalizes only the updates; the number of tokens and the content of the training remain different. One process with the order A→B→C does not prove a causal deterioration of the time by the method of eviction alone. Do not call this experiment a comparison at an equal compute budget. [The raw arms](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/results/n63r-probe.json#L46).

The result is already taken into account in [required-changes](../required-changes.md). The new layer here is the concrete product method, the behaviour when the number of domains is greater than capacity, a correct continuation from the donor, the current threshold MinExamples and the tests of the real consumer. The old experiments, their limitations, the source IDs and raw are kept.

## 2. Where to transfer and what exactly to change

The point of the change is [`16.AutonomousLearning/Training/ReplayBuffer.cs::Add`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/16.AutonomousLearning/Training/ReplayBuffer.cs#L32). Now at an overflow the common old prefix is deleted. The future variant:

1. After a row is added, at an overflow count the number of rows of each `Domain` with `StringComparer.Ordinal`.
2. Find the first row, by the order of insertion, of a domain that has more than one row; delete it.
3. If all the domains are represented by a single row, delete the oldest row of the common FIFO. Capacity remains a hard limit: when there are more domains than places, it is impossible to preserve each one.
4. Repeat only while the size is greater than capacity. Do not change `DefaultMaxCapacity=4096`, the minimum capacity1, `ReplayRatio=.3`, the seed/RNG, the order of the returned rows, the filter of the domain and the random sampling `Sample`.

Steps 1–2 correspond to [the experimental B](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.B.cs#L44). Step 3 is explicitly a new behaviour for the production common buffer: the original experiment is limited to CODE_Q/BUG and threw an exception when there was no candidate. This exception and the list `AllowedDomains` **must not be transferred** into the universal product. The fallback is covered by a contract test and does not get a foreign proof of the quality of training. With capacity2 and the historical four insertions it does not change the measured case.

The real consumer: [`AutonomousTrainer.PrepareBatch`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/16.AutonomousLearning/Training/AutonomousTrainer.cs#L69) → `ReplayBuffer.Sample` → manifest → [`TrainPreparedAsync`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/16.AutonomousLearning/Training/AutonomousTrainer.cs#L113) → `IIncrementalTrainer.TrainAsync` → real SFT updates. New rows are added to the buffer only after a successful artifact/provenance result. In the first edit `AutonomousTrainer` does not require a change of the algorithm; the test confirms the existing path. `14.ContinuousLearning/Training/AutonomousLearningReplayMixer` is another mechanism and is not a recipient of this correction.

**The threshold `AutonomousTrainer.MinExamples=5` is kept.** The original N01/N02 are two rows; it is forbidden to pass them directly into `AutonomousTrainer` and to expect training. `PrepareBatch` will lawfully return `INSUFFICIENT_EXAMPLES` before replay. The gate must not be lowered to 2, the two rows must not be multiplied to 5, and a mocked call must not be called a successful training. [Guard](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/16.AutonomousLearning/Training/AutonomousTrainer.cs#L77).

## 3. Two separate sets of future tests

The root is **`Tests/Fixtures/ExperimentFixes/v1/N63R/`**; `manifest.json`, `native-retention.json`, `consumer-five.json` are planned. Create them only at the stage of the implementation. The existing source: [`experiments-v2/RP01-MICRO/N63R/fixtures/input.json`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R/fixtures/input.json). The exact bytes and hashes are pinned by the common contract 02.

### 3.1. The training regression: the former two new rows

The composition is unchanged: old TRAIN A01/A07; new TRAIN N01/N02; BUG B01/B02 are used only for the eviction in the common memory; EXAM EO01/EO02/EN01/EN02. The four CODE_Q TRAIN readouts and the four EXAM readouts are serialized separately. The insertions into the buffer are strictly A01,A07,B01,B02, capacity2, seed42. A-baseline gives B01,B02 and Sample(N01,N02); B-product gives A07,B02 and Sample(N01,N02,A07). In B the real `AutonomousLearning.ReplayBuffer` is called, and not a copy of B from the experiment; A is a limited unchanged FIFO baseline copy of the pinned `Add`, separated from the product under test.

The direct native learner is used, as in [experiments-v2/RP01-MICRO/N63R/NativeLearner.cs](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R/NativeLearner.cs#L113): `TrainingLoop.Trainer.TrainSupervisedNextTokenStep`, `LlmModel.LoadCheckpoint`, `AdamW.TryImportPortableState`. It is exactly this helper that is connected by [N63R-PROBE/Probe.csproj](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/Probe.csproj#L20); in `35.ExperimentsV2/Experiments/Rp01Micro/N63R/` there are only two copies of ReplayBuffer, not the learner. The new helper `Tests/ExperimentFixes/N63RNativeFixture.cs` only composes these calls; it does not copy the optimizer, the gradient or LoRA. This layer deliberately does not call `AutonomousTrainer`, therefore it does not bypass its MinExamples.

The model is H32: vocab256/context256/layers1/heads4/kvheads2/ffn64; BPE with 256 byte tokens without merges. LoRA q_proj/v_proj, rank8/alpha16/dropout0, seed42/stream `n63-ar-cap`. Framing `prompt + LF + response`, a maximum of 257 full tokens, without truncation; the response targets begin with `Encode(prompt+LF).Count-1`. The config and the scorer are taken from the named NativeLearner, the response gold from the fixture, not from the answer of the model.

For the native regression **and** the consumer explicitly create the same original `TrainingConfig`: `BatchSize=1`, `SeqLen=256`, `WarmupSteps=0`, `TotalSteps=1000`, `MaxLr=.001f`, `MinLr=.001f`, `GradAccumSteps=1`, `GradClipNorm=1f`, `WeightDecay=0f`. Create AdamW with `beta1=.9f`, `beta2=.95f`, `weightDecay=0f`, `eps=1e-8f` and then import the saved keyed moments/step. `TotalSteps` is a parameter of the schedule of the trainer, and not the number of calls of the consumer; its future budget remains 6 SFT updates. These values are taken from [N63R-PROBE/Program.cs:46–62](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N63R-PROBE/Program.cs#L46), not from the defaults of the current product.

The donors: `experiments-v2/RP01-MICRO/N63R-PROBE/results/wa-trained.bin` and `wa-trained-optimizer.bin`; an additional source of the base identity is `w0-base.bin` from the same folder. First set the original topology, then load the full weights, check the keyed binding and import the original moments/step. The three independent objects A/B/C get the same bytes; they do not share the mutable model/optimizer. Check the old "before" A01=23/43, A07=22/49 and the panel from raw. Do not substitute LC H512, do not zero the optimizer and do not train anew the 1000+400 preparatory steps. A snapshot of the RNG of the probe is not saved separately: for dropout0 the same newly created RNG are fixed, and this is not declared a proof of an exact continuation of a nonzero dropout.

The budget of the future addressed check: A800, B1200, C1200 SFT updates in the historical order of the rows; in total 3200, DPO0/Generate0/external models 0. The qualification readout of the common start is 8 forward, after A/B/C 8 each, in total 32 readout-forward; preparatory updates0. This is a known limited training transition, and not a proven optimal minimum. It is forbidden either to cut it to the former 9 steps with 0→0 or to extend the budget automatically. If the donor is absent/incompatible, the status is `missing_or_incompatible_fixture`, without a hidden bootstrap.

**What to check at the transfer.** For the current FIFO after the insertions A01,A07,B01,B02 with a capacity of 2, B01,B02 remain. If the proposed policy is permitted separately, after the same insertions A07,B02 will remain, and N01,N02,A07 will get into the CODE_Q batch. This is a computable expectation for the buffer. Two new lessons also give the regular INSUFFICIENT_EXAMPLES at the input of AutonomousTrainer.

**What the experiment measured.** A07 and EO02 contain a condition of equality to one, but return different expressions. In the original N63R-PROBE 1/15/3 correct tokens are recorded for EO02 with A/B/C, 1/0/1 for EO01, 4/1/2 for EN01. B and C have 1 200 updates each with 118 800 and 95 400 presented tokens. The requirement to get the victory of B on EO02 again mistakenly made an observation a condition of passing CI. The card keeps the measurements of the original experiment and the restriction of the common transfer. The evaluation of retention belongs to separate work on real sets. The historical protocol and its budget below and above are left for a reconciliation of the provenance.

### 3.2. The real consumer: five new CODE_Q rows

`consumer-five.json` is **a new author's set for checking the connection**, not a change of the old experiment and not new, already measured evidence of quality. The order of TRAIN: the former N01,N02 and the following three unique rows; all have Domain=`CODE_Q`, weight1, capturedAt=`2026-10-20T00:00:00Z`.

| ID | Exact prompt | Exact response |
|---|---|---|
| N03 | `Explain in unchecked C#: int F(int x){return x-4;}` | `Returns unchecked x minus four.` |
| N04 | `Explain in unchecked C#: int F(int x){return x*3;}` | `Returns unchecked three times x.` |
| N05 | `Explain in unchecked C#: int F(int x){return x^1;}` | `Returns x with its least significant bit toggled.` |

There is one topic, explanation of the behaviour of C#; BUG is not part of TRAIN. EXAM remains the four original rows. No selection of additional rows by the executor. The two old lessons are used as a readout of the trained donor; A07 additionally comes from ReplayBuffer. After the historical four insertions `PrepareBatch` gets 5 new ones and 1 admissible replay, 6 in total, because `min(round(5*.3/.7), eligible1)=1`.

The historical `simulation:n63:<id>` are unfit for the product manifest. Only in **new fixture objects** assign to each ID `TrainingSourceProvenance.CreateSourceId("fixes-based-on-experiments/FIX-N63R/v1/" + id, prompt + "\n" + response)`. Keep the historical ID in a separate metadata field; do not edit the old input.json. This is needed exactly for [`PrepareBatch`→`BuildManifest`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/14.ContinuousLearning/Core/TrainingProvenance.cs#L71), which rejects noncanonical/duplicate IDs. The manifest covers the real six rows, not only the five new ones.

The consumer test uses the real `AutonomousTrainer` and the real `ContinuousLearning.IncrementalTrainer` with the public factory constructor: `new IncrementalTrainer(storage, sessionFactory, adapterDir: consumerOutput, loraConfig: donorConfig)`, where `donorConfig = new LoraConfig { Rank=8, Alpha=16f, Dropout=0f, TargetModules=["q_proj", "v_proj"] }`; `DpoPairs=[]`. The parameter `loraConfig` must not be omitted: [production default Dropout=.05](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/14.ContinuousLearning/Training/IncrementalTrainer.cs#L821) is incompatible with the restored topology dropout0. The new test-owned `IIncrementalTrainingSessionFactory` in `N63RNativeFixture.cs` returns an independent `IncrementalTrainingSession` with the restored H32, the tokenizer, a Trainer with the TrainingConfig given above and AdamW with the given coefficients and the imported moments. The hashes/ModelIdentity are computed from the bytes/config that were read, `CheckpointStart` does not pretend to be a canonical repository parent. This is a legal local injection test, not a publication of the donor in the production registry. `consumerOutput` is `artifacts/fbe/FIX-N63R/attempt-0001/resources/consumer-adapters`; the directory is not used for the results of other checks.

Before the first SFT check that a repeated `LoraApplicator.Apply` in [`IncrementalTrainer:505`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/14.ContinuousLearning/Training/IncrementalTrainer.cs#L505) keeps the compatible installed adapters. Their reuse is provided for by [`LoraApplicator.BuildPlan`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/10.LoRA/LoraApplicator.cs#L747); do not declare the existing code a reinitialization without evidence. Nonzero "before" readouts are needed after the final preparation of the topology, and not before it.

One call of `TrainPreparedAsync` passes 6 actual rows into the [`IncrementalTrainer` supervised loop](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/14.ContinuousLearning/Training/IncrementalTrainer.cs#L644): 6 SFT updates, DPO0; not 400 repeated consumer cycles. Record before/after for 7 CODE_Q TRAIN readouts (A01,A07,N01–N05) and 4 EXAM, that is 22 readout-forward. Check the nonzero preserved skill, the real adapter changes with an unchanged base and the full returned provenance. At a repeated loading of the adapter into a fresh compatible model compare the named keys/shapes/value bits and the frozen base hash without additional Forward: this is a separate check of the preservation of the state, not one more readout or a new proof of quality. The budget of 22 readouts refers only to the before/after of the training; reload adds 0. The number of calls/a saved file are not by themselves a training result. This check establishes the connection of the consumer and the preservation of the contract, it does not transfer the former 15/49 to the new five-row curriculum.

## 4. The existing and the new tests

No current failures are established. The addressed existing tests are in [`Tests/AutonomousLearningTests.cs`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/AutonomousLearningTests.cs#L294), exactly project16. `AutonomousLearningReplayMixerTests` checks project14 and does not replace them.

| Test / group | Plan of the transfer |
|---|---|
| `AutonomousLearning_ReplayBuffer_MixRatio_Is70New30Old`, `EmptyBuffer_Returns100PercentNew`, `NeverMixesAnotherAdapterDomain` | Keep the formula, the new-first order and the ban on mixing domains. In the names of the table the repeated prefix `AutonomousLearning_ReplayBuffer_` is omitted for the last two methods. |
| `AutonomousLearning_ReplayBuffer_CapsHistoryAtConfiguredCapacity` | The existing one-domain scenario still leaves the last 3 rows: do not change the expectation `[old-p2,old-p3,old-p4]`. Add a separate mixed-domain case. |
| `AutonomousLearning_ReplayBuffer_MinimumCapacityIsOne` | Keep the minimum capacity and the last one-domain lesson; add an all-unique-domain fallback case, do not make an unbounded buffer. |
| `AutonomousLearning_AutonomousTrainer_MinimumExamplesNotMet_ReturnsFail` | Keep the strict `INSUFFICIENT_EXAMPLES` for 2 rows and the immutability of the buffer. This test does not "hinder the experiment". |
| `AutonomousLearning_TrainPrepared_RejectsManifestNotBoundToFrozenBatch`, `AutonomousLearning_AutonomousTrainer_MixedNewDomainsFailBeforeReplayOrTraining`, `AutonomousLearning_AutonomousTrainer_ForwardsCancellationToken` | Keep the manifest/domain/cancellation boundaries; the canonical IDs are corrected in the new fixture, not by a weakening of the guards. |
| The new `Tests/AutonomousReplayRetentionLearningTests.cs` | `ReservedDomainLesson_ReachesNativeTrainingAndRetainsMeasuredPartialSkill` is the main A/B/C. `FiveNewRows_ReachNativeIncrementalTrainerWithOnlySameDomainReplay` is the real consumer above. |
| The same new file, contract tests | `Overflow_RemovesOldestFromRepeatedDomain`; `AllUniqueDomains_FallsBackToBoundedFifo`; `TwoNewRows_KeepInsufficientExamplesGuard`; `HistoricalSourceIds_AreRejectedAndCanonicalFixtureIdsAreAccepted`. Explicitly do not count these four tests as four training experiments. |

If after the change a test expected the common FIFO for **several** domains, separate the scenarios and derive the new expected from the explicit sequence of insertions. Do not rewrite the observed actual into gold and do not delete the one-domain/negative assertions. If ratio, manifest, MinExamples, base freeze or actual readouts fail, mend the transfer or leave the candidate not switched on, do not weaken the tests.

## 5. The limited steps of the future work and the commands

After an assignment by the user: (1) check the fixtures/donors and the current addressed baseline; (2) change only `ReplayBuffer.Add` and add a private helper of the counting/choice; (3) add the named fixtures and the native helper; (4) execute the contract tests, one training A/B/C and one five-row consumer; (5) save a Russian report with every regression and the resource price, carry out the assigned review. This is not a permission to launch the old `Run-Probe.ps1`, to change other retention policies or the global Windows/solution chain.

The commands **after the implementation** from `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~AutonomousReplayRetentionLearningTests|FullyQualifiedName~AutonomousLearningTests.AutonomousLearning_ReplayBuffer|FullyQualifiedName~AutonomousLearningTests.AutonomousLearning_AutonomousTrainer|FullyQualifiedName~AutonomousLearningTests.AutonomousLearning_TrainPrepared_RejectsManifestNotBoundToFrozenBatch" --logger "trx;LogFileName=FIX-N63R.trx" --results-directory artifacts/fbe/FIX-N63R/attempt-0001/tests
```

Save the Before/after panels and the expenses in `artifacts/fbe/FIX-N63R/attempt-0001/resources/native-retention.json` and `consumer-five.json`, the report in `artifacts/fbe/FIX-N63R/attempt-0001/report.md`. It is forbidden to delete an existing directory or to choose an autosuffix instead of reading the result/handle. The common training budget of the assignment: 3200+6 SFT updates without a repeated preparation; the separate guard-tests without updates. Do not count the current old failed run as a cost of the new test and do not forget the already paid 1000+400 in the description of the historical probe. The saved partial gain remains a candidate even when there is no absolute growth of accuracy; the release gates that did not pass remain visible.

## 6. The ready prompt to the executor

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/16-replay-domain-retention.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a foreign mechanism.
>
> Execute only the assigned FIX-N63R from the registry 01 after the decision about the transfer. Use the current default model of the session. Read AGENTS.md, CLAUDE.md, the common contract 03 and the skills `docs/skills/architect-behavior-classifier-SKILL.md`, `trainable-architecture-decision-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`. Transfer only the described policy of Add; Sample, ratio and MinExamples5 are kept. Do not repeat the consumed probe, do not delete the old experiments, do not invent a new domain/set/model, do not load LC H512 instead of N63R H32. The partial retention 15/49 is a useful result; show the full answers false and the regressions of other rows next to it. Execute the native learning and the five-row consumer separately; do not call mock counts training. Canonicalize the source IDs only in the new fixture. With an incompatible donor do not launch bootstrap. The report is in Russian by the contract 03: exact sources, before/after, all rows, updates/tokens/time/memory, reload, what is proven and what is not proven. Wait for a live process with the regular wait of the original handle, do not end the turn instead of waiting and do not create a polling-loop/a repeated launch. At STOP immediately stop the actions. At NEXT immediately go to the named ID: it is forbidden to finish writing the former report, to correct the former tests, to commit or to launch the former card again under the pretext of completion. The next ID is taken only from the registry. New DPO are not generated here; the roles of the external teacher/the choice/the evaluation are not ascribed to the SFT-fixture.

> Note of 19.11.2026 (executor): In the product replay buffer with a capacity of 2 and the order of insertions A01, A07, B01, B02 the lessons A07 and B02 remain. A01 is deleted because the capacity is 2: of the older domain only the last lesson is kept. B01 is deleted by the same capacity, so that the last lesson of the other domain remains next to it. The sampling of new rows of the same domain still sees A07. The large training dose was not launched. The historical losses of tokens, N01 from 22 to 18, N02 from 28 to 25 and A01 from 2 to 1, are not corrected by this edit. The jump of the memory allocation was not measured.
