# FIX-MS — an explicit mask of response targets for a limited SFT profile

<!-- TRANSFER-AUDIT-2D66E13-20261123:START -->
## Current at 2d66e13 — The mask and the ordinary series are connected; keep the right of each step

**The connection of the series is already done in 504b6c2; do not write it again.** The ordinary IncrementalTrainer calls ExecuteSeries, the product executor calls TrainSupervisedNextTokenSteps. The explicit mapping of the modes, one copy of the token IDs/mask per lesson and the native cancellation d9c869c are kept.

**The open remainder is the between-lesson right to make changes.** IncrementalTrainer:861–887 replaced the per-step AcquireMutationPermit by one permit around the whole series. This is not equivalent to the former contract. ServerOwnedLegalTrainingTeacherAdmissionAuthority.AcquireMutationPermit:1617–1681 checks epoch/live/disposed only when it issues; BeginRevocation:1272–1292 changes epoch/Revoked at once, DisposeLease:1835–1844 sets Disposed, while an already issued MutationPermit only decreases ActivePermitCount at release. There is no long Monitor lock for the time of the permit. If the right is revoked after lesson 1 and cancellation is not triggered separately, lesson 2 inside the common permit will continue; the former issuing before lesson 2 would have refused. This is a conclusion from the code, the audit did not perform a separate runtime repeat. With a null admissionLease the former Noop permit is in force; the conclusion concerns the route with a real admission.

**The minimal repair:** one frozen scope remains per series; the permission covers each actual native step. Pass from ContinuousLearning a narrow callback for getting an IDisposable (a proposed extension, not an already existing API), call it inside the loop before the step and release it after the step. The policy remains with the existing authority; the original LEGAL_TRAINING_ADMISSION_REVOKED must reach the caller and not turn into the common SUPERVISED_ADAPTER_TRAINING_FAILED. Remove the common permit around the series. A Boolean/check that releases the right before the update is insufficient: the step being executed must be counted by the drain.

**A sufficient check:** the two former small lessons, after the first one a revoke or a Dispose without cancellation; the second does not perform an update, the active permits are at zero, the frozen owner is released. The existing termination by cancellation does not replace this case. Do not prove the cache, the kernel, the server parser, the native formula and the original experiment anew.

**A refusal does not mean a rollback of the whole series.** Before the start of the execution, unusable material gives zero updates. A revocation/cancellation/error after the first successful lesson does not cancel it automatically. The summary of TrainSupervisedNextTokenSteps now wrongly promises the return of an array with a non-finite loss; the actual single steps throw. Correct this comment in the same small repair without adding an unreachable check. Hypothesis 33 about finite gradients/rollback remains independent; the test of the finiteness of the loss does not close it.

This block supersedes only the outdated order to connect the caller and the contradictory statement that one right per series kept all per-step guarantees. The other accepted results and limitations are kept.

**The link with the legal DPO:** the SFT response-mask/series wiring does not prove the origin of both final DPO sides, the admission of a scored pair, a single DPO update or the publication of a checkpoint. Continue the existing permitted work without a new request for a transfer; do not create new pairs for the sake of this check. Count the immutability of the material from its capture/identity, and not only from the check of the form of the mask; an active race before the copying is not established by this audit.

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


<!-- RESPONSE-MODE-AUDIT-8FA38C3-20261123:START -->
## The current remainder after the accepted wiring 8fa38c3 — the server choice of the mode

**Checked on 23 November 2026 at `8fa38c3db48949c2cce0850b7771e06380ce478e`.** The section 93d3aec → 8fa38c3 is accepted in its own area: the explicitly assigned mode is read from the session request; the support is checked before the training updates; the actual mode enters the identity of the ordinary/corrected set; the ordinary IncrementalTrainer selects ExecuteMasked and passes the mask to the native SFT. Do not assign these enum/API/dispatch/identity/guard and the two existing checks anew. The former introductory block at 379247a and its statement "the loop calls Execute" are kept as the history before this wiring.

**The remaining product entry point stands before the resolver.** In `14.ContinuousLearning/Training/ContinuousLearningModelServerComposition.cs:3039–3044,3200–3236` the existing server builder CreateRepositoryStartRequest creates the request without a mode; therefore the property 303–304 in IncrementalTrainingSession.cs remains AllTargets. ResolveRepositoryStartRequest:2659–2672 already returns the whole record and does not require a correction. The positive test fills in the mode explicitly itself and uses its own resolver; server selection is not closed by it.

**The next minimal transfer, without a new request for approval:** add an explicit input of the mode to the existing server-owned Resolve(readEnvironment) and pass it to CreateRepositoryStartRequest/initializer of the request. The concrete setting of the next slice: `XIIGEN_CONTINUOUS_LEARNING_SUPERVISED_TARGET_MODE`, with the typed values AllTargets/ResponseTargets. A missing key keeps AllTargets; an unknown/incorrect set value returns the existing CONTINUOUS_LEARNING_CONFIGURATION_INVALID before the materialization. This is a proposed new key, it is not in the code now. Do not derive the mode from the text/domain and do not accept it as a client's right to change the model. Implement the passing of the mode and the refusal of a wrong value together; do not change the global default. The authorization of the transfer is already given, and the absence of a configuration input is the remaining implementation.

**The minimal acceptance of the next slice:** the same two short lessons, but the request must arise from the real server configuration/builder with an explicitly set ResponseTargets and then go the accepted way to the native masked executor. Without the key the former target is kept. A repeat of the inner wiring test does not by itself check the server producer. A large corpus, a repeat of the original experiment, a new teacher and a re-measurement of the margin are not required.

**Next, card 55:** connect the same prepared masked series with the existing owner of the unchangeable base. The native TrainSupervisedNextTokenSteps and the cache already exist; now the executor calls the single TrainSupervisedNextTokenStepMasked. Keep the mask of each lesson and the completion of the owner, use the same small series, do not add a DPO owner or a global cache.

**The limit of the evidence.** The positive test calls the real SFT through a recording wrapper; the DPO executor there is a fake, and the loader forcibly chooses the retained-base cold start. This is not an acceptance of a real DPO/teacher or of the continuation of an old checkpoint. The numbers 2/2, 73/73, 8/8 are reported by the author of 8fa38c3; this audit read the code of the checks but did not perform new runs. The saved receipt of these names may be attached at the next publication; the absence of a link to it does not assign a repeat of the whole suite.

The three encodings and the unused diagnostic digest, the BPE boundary on a vocabulary with merges and the order of the refusals remain addressed items of the lower note. They do not return the completed inner wiring to the queue. Clarify the enum comments that say session/caller does not read the mode, and the blanket comment of BoundaryUnresolvedErrorCode about ordinary training, next to the following edit; there is no separate campaign for the sake of comments.

[The analysis of the new slice and the queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/04-response-mode-8fa38c3-delta.ru.md). After the remaining transfers the continuation by the main registry within the current budget is in force.
<!-- RESPONSE-MODE-AUDIT-8FA38C3-20261123:END -->


<!-- AUDIT-379247A-20261123:START -->
> The clarification published earlier, [5437385](https://github.com/lubochka/llm_mvp_core/commit/5437385ffc1367a3584ebe4a72fa5728d63b858b), is restored. The original static reconciliation related to 27912ebdabfde1ba82320f0b9529aca3c359b6f4; in this audit the same places were checked again at 379247ae373068942008c797998dbac88211fc70. The current SHA given below denotes a new static reconciliation and not a new launch of training. The later product merges were not reverted. This upper block determines the current remainder; the lower records keep the history of their own slices.

## Current clarification at 379247a — 23 November 2026 — connect the parts already transferred

At the slice `379247ae373068942008c797998dbac88211fc70` the native masked step, `ExecuteMasked` and the refusal of a non-supporting executor (`1d19aa7`) are done, and also `SupervisedTargetMode` and the objective identity of the ordinary/corrected set (`eed6e3d`). Do not implement these pieces again. Three production calls of the hash builder still pass `AllTargets`, and the training loop calls `Execute`; session/composition and the masked series with card 55 remain the next joints.

The next minimal transfer: one immutable lesson material with an explicitly chosen mode and a correct boundary of the answer must feed both the identity and the executor. Pass the mode through the existing request/composition of the session; `ResponseTargets` must choose `ExecuteMasked` with the corresponding mask, `AllTargets` keeps the former behaviour and identity. It is forbidden to put the response label only into the hash while leaving the ordinary loss, or to switch on the mask while keeping the identity of another objective. Do not derive the mode by a guess from the text/domain.

Then link this with the existing series owner of card 55: the reuse of the frozen transpose must cover a series of masked lessons of the same owner. A change of the owner/the end of the series follows the current lifecycle, no global cache is introduced.

The minimal acceptance is two small existing lessons with a prompt and a response, one ordinary session call: make sure that the chosen mode and the corresponding mask reached the native masked executor, that prompt targets are excluded from the loss, that response targets take part, and that the series uses the existing owner of 55. Do not duplicate the former native checks of the formula, do not launch P110/P113 and the large corpus. The preference metric from the historical experiment does not turn into a new admission.

A rule for the neighbouring cards: the presence of enum/helper/receipt closes only its own part; the status of the whole transfer is given by the actual consumer. A training parameter passes the chain "request → material → identity → execution → continuation". For each change name one remaining joint and one distinguishing example.
<!-- AUDIT-379247A-20261123:END -->


**Q43 · The common switch-on is held.** The ordinary TrainSupervisedNextTokenStep uses all shifted targets and the scale weight / sequenceLength. A decrease of the loss when what is penalized changes does not prove an improvement of the answer. The common mode of the mask is held.

The historical plan proposed `SftResponseMaskLearningTests.cs` and `SftResponseMaskContractTests.cs`. At the slice `269916f26d1` these files are not in Git. The adjacent current check is in [TrainerTests.cs](<../../../../Tests/TrainerTests.cs>). Until the limitation of the card is lifted, new tests under this proposal are not assigned.

**A good example for the acceptance.** In the saved MS01 the multiplier for the positions of the question and of the separator changed from 1 to 0; in both arms the denominator is T−1 = 124. On one known input this is enough for a check of the formula. In the scoring of D1 the number 33 denotes the scored targets of the answer. State the saved observation of D1 separately. **A bad example.** To transfer the mode only because of a smaller loss, or to take the saved 33/33 for a proof of an improvement of the documents. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q43>).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q43](01-registry.md#work-fix-ms). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-MS: Do not admit the common transfer.** It entered the list because of one margin and a small saving, but a substantial loss of other scores was hidden. Do not raise the status for the mathematical preference of the mask.

- Accuracy: The training answers are 33/33 in both arms; the exam preferences 3/4 → 3/4.
- Useful result: D4 margin −0.198821 → −0.195105 (the gap shrank by approximately 0.003716; in both states the scorer gave rejected a higher mean score than chosen). Allocations 1 163 482 488 → 1 162 231 592 B (−0.1075%); two lessons 6 047.2759 → 5 707.6068 ms (−5.62%).
- Price and limitations: D1 margin 0.02803 → 0.00697 (−75.13%), D2 and D3 worse; the NLL of the first training answer about 0.000156 → 0.000159, of the second 0.000160 → 0.000164. Peak 831 016 960 → 848 408 576 B (+2.09%).
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-ms).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN:** Keep the assigned lesson/RowId and before→factor→after by the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

From the frozen tokenizer/framing to model/trainer the actually obtained IDs, masks and boundaries are passed; the saved tensor serves as the oracle and not as a replacement for the output of the link being checked. A Partial-path/component PASS does not close the learned consumer. The evidence kind and the real calls are recorded separately from structural zeros; without an extension of the assigned training budget.

For FIX-MS the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Separate the exact bytes of prompt/response, the readout positions and the actual loss function. A saved skill may be diagnosed by the same reader, but response-position scoring does not mean response-only SFT. The counterexample of P08/P09: the native full-sequence TrainSupervisedNextTokenStep was executed with the erroneous phrase exact response masks. Do not change the original training target for the sake of making the label agree; keep the training, the state and a separate correcting receipt.

Applicability: FIX-MS. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Record exactly the function of the training loss and the assigned trainable recipient; a response-position reader does not mean a response-only loss. The counterexample P11: full-sequence SFT and the single embedding recipient; the row "the same q/v keys" was incompatible with PRIMARY. Before/after require the same set of unique RowId, Kind and gold; an equal Count does not protect against a lost row.

Applicability: FIX-MS. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-79-followup -->
## A clarification after the later corrections and P03–P05

Before the before/after of the SFT mask pin the framing, the response targets and the rule of completion. A donor skill is qualified by the same reader; adding EOS or another output length is an explicit new setup with training of this completion. The control: raw '+x…' is not equal to the full '+', but it does not prove the loss of the former 1-token skill. The SFT decay/clip are not inherited from the DPO default.

The grounds are [79](79-followup-transfers-and-learning-audit-2026-10-27.md), the addressed plan is [80](80-followup-repair-plan-2026-10-27.md). This is a change of the requirements and of the status by the sources read; checks that were not applied are not declared passed. The card's own budgets and historical results are kept.
<!-- END audit-79-followup -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification by the new audit of 27 October: FIX-MS

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The oracle of the mask and the limit of the improvement, 27 October 2026.** On the already assigned masked gradient data an independent check of the divisor 124, and not 33, is mandatory: a replacement of the normalization can improve a separate margin and still violates the factor being measured. Common A/B measure identical native windows; an additional enumeration of adapters or SaveCheckpoint in only one arm must not be attributed to the price of the mask. The full checkpoint, the moments and the typed RNG are compared as the state of the corresponding arm, they are not obliged to be equal in A/B with a deliberately different objective; the expected immutability concerns the frozen base/reference and a correct continuation contract. Do not convert a signed negative margin into an arbitrary relative "percentage of training". D4 remains wrong, the deteriorations of TRAIN NLL/D1–D3/peak from §1 keep the limited opt-in status. This is a clarification of the assertions of the former budget, without additional training.

Status: **a plan of a local candidate with substantial regressions; the default does not change, the introduction is not assigned**. An addition of 2026-10-21 UTC. The ground is `E-SFT-RESPONSE-MASK` / MS01, `attempt-0001`, source `4e993a33c9396f155a4aaeb42170e0251f34aa77`. The former package `8ea3e78c039971288b12ecf2657c8e9f6804e98a` and the original reports are kept.

Mandatory are [the registry](01-registry.md), [fixture/state](02-learning-state-and-fixtures.md), [the tests, skills, waiting, STOP/NEXT](03-test-and-execution-contract.md). The next ID comes only from [the current registry 01](01-registry.md), unless the user assigned another one; the numbers and the old pointers do not set a separate queue. Neither this queue nor a positive particular observation permits switching the mask on globally.

## 1. Why the candidate is admitted with a negative overall result

The topic is code documentation; the profile is an English description of the order of subtraction of the arguments of a C# method. The recipient is the q/v LoRA `rp01-csharp-small/v1`, H512. The real SFT train step gets the same prompt+LF+response; the factor B switches off **the direct loss of the response-independent targets prompt/LF**, keeping the whole prompt as the causal context. On the trained start a small improvement of the D4 margin and fewer allocations were found, although other useful metrics got worse.

[The original report](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md) and [candidate](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/candidate.md) call the result negative without a gain along the axes. We do not rewrite them: by the current user rule any measured useful gain is counted separately. **A new interpretation of raw**, and not a new measurement: the local D4 and allocation gain exist, the causal purity of the resource effect is not established, there is no overall improvement.

The primary [pair-summary](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/pair-summary.json), [A metrics](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/A/metrics.json), [B metrics](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/B/metrics.json), [A0 EXAM](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/A/evaluation/A0/evaluation-receipt.json), [A1](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/A/evaluation/A1/evaluation-receipt.json), [B1](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/B/evaluation/B1/evaluation-receipt.json).

| Measurement | The common trained "before" | A: all shifted targets | B: response mask | Conclusion |
|---|---:|---:|---:|---|
| D4 normalizedMargin | −0.2006387710571289 | −0.1988210678100586 | −0.19510507583618164 | B is better than its own start by 0.005533695220947266, than A by 0.003715991973876953; **the sign is wrong** |
| D1 margin | 0.0202293395996 | 0.0280327796936 | 0.0069723129272 | **B is worse than A and BEFORE** |
| D2 margin | 0.2722663879395 | 0.2751965522766 | 0.2715287208557 | **B is worse than A and BEFORE** |
| D3 margin | 0.1547441482544 | 0.1632280349731 | 0.1408348083496 | **B is worse than A and BEFORE** |
| EXAM correct signs | 3/4 | 3/4 | 3/4 | A growth of accuracy is not shown and is not required for a local gain |
| TRAIN D-T1 response NLL | 0.00015603148 | 0.0001555981 | 0.00015854169 | **B is worse than A and BEFORE** |
| TRAIN D-T2 response NLL | 0.00016043046 | 0.00015968285 | 0.00016411449 | **B is worse than A and BEFORE** |
| TRAIN correct, each row | 33/33 | 33/33 | 33/33 | Whole response exact; the original skill is non-zero |
| Allocations | — | 1163482488 bytes | 1162231592 bytes | −1250896, about 0.1075%; the scope is below |
| Wall time | — | 6047.2759 ms | 5707.6068 ms | −339.6691 ms; one A/B |
| Peak working set | — | 831016960 bytes | 848408576 bytes | **+17391616 bytes** |

Free generation remains incoherent. `3/4` are the signs of the preference score, not 3 right free answers. The qualified TRAIN33/33 is not a forbidden 0→0; a separate D4 gain is not passed off as a mastered D4 answer. The objective train losses A≈.0061 and B≈.000042 count different targets, therefore their difference does not prove quality.

The cost in [MS01ConsumerBridge:244–277](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/35.ExperimentsV2/Experiments/Rp01Micro/MS01/Common/ContinuousLearning/MS01ConsumerBridge.cs#L244-L277) covers **two Execute and the intermediate SaveCheckpointToStream+flush after the first lesson**. A additionally enumerates the adapters in the bridge, B calls ExecuteMasked by another path. Therefore −0.1075% is not declared a causal memory gain of the pure mask. One fixed A/B does not establish a stable speed-up; the source receipt keeps this uncertainty.

## 2. The exact product recipient and the chosen way of the transfer

The native code now trains all shifted targets: [Trainer.TrainSupervisedNextTokenStep:67–145](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/04.TrainingLoop/Trainer.cs#L67-L145). The same method is called from [ProductionSupervisedTrainingStepExecutor](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/14.ContinuousLearning/Training/SupervisedTrainingExecution.cs), and [IncrementalTrainer:385–418](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/14.ContinuousLearning/Training/IncrementalTrainer.cs#L385-L418) builds the tokens from prompt+LF+response and [658–663](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/14.ContinuousLearning/Training/IncrementalTrainer.cs#L658-L663) sends them to the learner. The experimental [Trainer masked overload:455–628](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/35.ExperimentsV2/Experiments/Rp01Micro/MS01/B/Trainer.cs#L455-L628) performs real Forward/Backward/AdamW; it does not just measure the mask.

| The exact future change | Decision |
|---|---|
| `04.TrainingLoop/Trainer.cs` | Add a masked overload, keeping the old full-target method. The common guards, clipping, finite checks, the clearing of gradients and the session counters remain |
| The new `14.ContinuousLearning/Training/SupervisedTargetMaterial.cs` | Typed immutable material: IDs, shifted0/1mask, source byte boundary, tokenizer identity, mode, digest. The builder gets the existing prompt/response, not EXAM/gold |
| `IncrementalTrainer` token preparation385–418 | For an explicitly assigned response mode build/check the exact spans before BeginMutation; the default tokenization/all-target material remains the former one |
| `SupervisedTrainingExecution.cs` | Add `ExecuteMasked` with an explicit mask. The production implementation calls the native overload; an unsupported test/consumer implementation must fail, not silently Execute all-target |
| `ContinuousLearningModelServerComposition.cs::CreateRepositoryStartRequest:3199–3237`, `ContinuousLearningDeferredCompositionPlan.ResolveRepositoryStartRequest:2652–2672`; session and Execute658 | The new typed `SupervisedTargetMode` = `AllTargets` by default is an additive init property of the existing `RepositoryOwnedIncrementalTrainingSessionStartRequest` without a change of the 7/8-argument compatibility. `ResponseTargets` is set by an exact server-owned profile in the named builder, passes the existing domain-checked resolver and is stored immutable in the session. It is not an HTTP prompt field, not a derivation from the name of the method/keyword/EXAM |
| `IncrementalTrainer.BuildTrainingExampleBatchSha256` and the durable candidate identity | The response mode/material digest are linked with the transactional input before the update: a retry does not count a different objective as the same accepted lesson. The old AllTargets identity is kept, the response mode gets a versioned identity |

Since the default remains AllTargets, the old semantics of all callers is kept. For the internal `ISupervisedTrainingStepExecutor` the new `SupportsTargetMode(SupervisedTargetMode mode)` admits only AllTargets by default, the production executor explicitly supports both modes. `IncrementalTrainer` checks the capability of the selected session mode **before BeginMutation, adapter attach and any DPO/SFT Execute**; false gives a typed unsupported-mode error with 0updates. `ExecuteMasked` additionally has a default fail implementation with the same explicit error; the existing fakes do not get a masked capability automatically. The new masked tests use the production executor. Do not replace the interface by two outwardly identical calls with a different hidden normalization.

The mathematics is closed in advance: with T tokens the shifted targets have N=T−1; loss = `weight * sum(mask[i] * CE[i]) / N`; the direct gradient of a row of logits = `weight * mask[i] * (softmax−oneHot) / N`. In the measured fixture **N=124, active mask count=33**. A division by 33 instead of 124 is another factor, it is not allowed by this plan. The values of the mask are only 0/1, length=N, at least one 1; a invalid/empty/nonfinite mask is rejected before Forward. The common shape, the prompt attention and the causal positions are not reduced.

The Prompt/LF target rows have a zero **direct** loss gradient. This is not a ban on gradients of the prompt embeddings/attention: the prompt remains the context of the response and may get a backward signal from the response. A test "all prompt gradients equal 0" must not be written.

The byte boundary is determined as UTF-8 bytes(prompt)+one LF. The token spans are restored from the exact bytes of the tokenizer and are compared with the full carrier. Shifted mask[i] relates to token[i+1]. A token wholly after the boundary gets 1; prompt/LF0. A token that crosses the boundary is not rounded and not relabelled: a typed `SUPERVISED_RESPONSE_BOUNDARY_UNREPRESENTABLE` before the training; the default AllTargets does not change in this case. An automatic switch to another tokenizer/framing is forbidden.

## 3. The state, the set and the limits of application

The source is `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1/`, [bundle](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1/bundle.json), [authority](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1/authority.json). This is the same prepared donor as in FIX-MC, but **the mask is an independent factor**. Both arms of MS restore optimizer1000 and go through two lessons to 1002 without a reset boundary. The execution of the native masked A/B does not depend on the introduction of MC: the test loader lawfully reads the existing portable state directly. The production continuation from FIX-MC is connected only if it is selected separately; this card does not give a hidden permission to change publisher/recovery.

| File | Bytes | SHA256 |
|---|---:|---|
| S0.weights.bin | 47899519 | `99325ae2d693e1b73c3bcf653b5f5744117b2bd30e405211b27fe06b6a3c04c1` |
| S0.optimizer.bin | 426788 | `7e3f3fa2b98259325725110bc901ff82f5acb634cbb422b74d72f2cad72cbda2` |
| S0.rng.json | 1573 | `f819248e615f50e41c22db16d5fac5116809857d195d3b9d149c9b6ec580ba9b` |
| data.source.jsonl | 610 | `efedf046d90e69b3eda5f5200c412ae200a28917396147683b94278c89d58573` |
| data.material.json | 9140 | `af2ec74db4323d98033811583fdf1cbd9438f2cb2844f167aec2dc5675097204` |

The tokenizer file SHA256 is `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066`; the source-manifest SHA256 of the file `generation.json` is `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40`. Inside the file `runtimeCompatibility.configSha256` is `8cf38d269f806356191c614ccbf3bcafdb3c7e339f02e9d77bdade4e9fcd68ae`; exactly this one is used for compatibility. The exact source file and the runtime identity are described separately in [02](02-learning-state-and-fixtures.md); the source-declared file hash is not declared verified on the basis of a normalized local copy. Model V629/C2048/H512/L4/Q8/KV2/FF1408, q/v rank8/alpha16/dropout0, seed20261014. Constant LR.001,clip1,AdamW beta1.9,beta2.95,weightDecay0,epsilon1e−8. This is a fixed research recipe, not a set of new product defaults. The private research authority is not a canonical DPO parent/admission/lease.

The future passport is `Tests/Fixtures/ExperimentFixes/v1/Ms01/manifest.json`; TRAIN D-T1→D-T2 from the exact data.source, a separate EXAM D1–D4 from [bridge Rows/Exam](https://github.com/lubochka/llm_mvp_core/blob/4e993a33c9396f155a4aaeb42170e0251f34aa77/35.ExperimentsV2/Experiments/Rp01Micro/MS01/Common/ContinuousLearning/MS01ConsumerBridge.cs#L60-L81), the source bytes and hashes in the passport. TRAIN125tokens, boundary148UTF-8 bytes,33response targets. Do not mix topics, do not add a balanced batch, do not select another S0 for the sake of a greater effect. A small improvement of the D4 margin does not justify a runtime selector by `Diff`, `right-left` or the gold of D4.

Missing/incompatible trained bytes, an LFS pointer or a qualification that is not 33/33 → `missing_or_incompatible_fixture`; state the path/field and do not start producer1000steps. The neighbouring h512-pad-segmented is used only by FIX-PD. The two sets differ in framing and response; they must not be interchanged for convenience.

The compatibility with a separately selected FIX-MC: the future SFT-only v3 bundle links the target mode/framing. `ResumeSft` does not change `AllTargets→ResponseTargets` with the former moments; a change of the mode requires an explicit `NewSftEpoch`. MS A/B uses the restored research optimizer as a fixed experimental factor and does not prove a combined production resume. The implementation of MC is not a dependency of this card, there is no new joint experiment here.

## 4. The rebuilding of the tests without fitting the result

No new failures were established by this session. After the assignment first the existing baseline, then a correction of only the causally affected expectations.

| Existing test/implementation | How to keep or extend it |
|---|---|
| `TrainerTests.SupervisedSteps_DoNotAdvancePretrainingCounterOrScheduler` | The old AllTargets remains; add a masked analogue with the same separation of counters, do not rewrite the existing expected |
| `RetainedCheckpointBackedIncrementalTrainingSessionFactoryTests.RetainedParent_LoadsAfterAttachmentBeforeAnyTrainingSideEffect` | The loading before any masked Execute remains mandatory |
| `IncrementalTrainerDpoWiringTests.NonAdmittedPairs_FailBeforeSessionExecutorOrFilesystemMutation` | The response mode does not open a bypass of the DPO admission/transaction |
| `MutatingSupervisedStepExecutor` / `NonFiniteSupervisedStepExecutor` in the same test file | Do not change the legacy Execute; check separately that an unsupported masked mode fails before training. Do not count a fake as new learning evidence |

The new planned files: `Tests/ExperimentFixes/SftResponseMaskLearningTests.cs`, `SftResponseMaskContractTests.cs`. The main `NativeTwoLessonPair_ReportsEveryMeasuredAxis` is **one** native A/B receipt with both ready S0. A calls the unchanged all-target, B the new native masked overload. Pass to both the same adapter list prepared once; the checkpoint after the first lesson is made in both. Record that such an alignment of the harness removes the known asymmetry of enumeration and therefore the new allocation delta is not an exact repeat of the historical cost.

The main test requires a qualified before33/33 for both rows; native4updates per pair; the same initial state and 1000→1002; the full-target default without a change; a preserved non-zero TRAIN after; the measured response NLL and **each** D1–D4 before/after in both arms; the base frozen, there is an adapter update; the scoring without training. It does not require an overall improvement or a right sign of D4, which the original experiment did not give. For D4 compare B separately with BEFORE and with A and record the actual delta; the numerical reference comparisons are `abs(a-b)<=1e-6+1e-4*max(abs(a),abs(b))`, with the actual sign next to them. If the local gain is not reproduced, honestly note the absence of reproduction, do not select seed/steps/the set. The check of the right implementation of the mask and the conclusion about the benefit are different fields of the receipt.

Do not set the flaky invariant `allocations_B<=allocations_A` because of the 0.1075% historical observation. Record allocations/wall/peak with the exact scope and all deteriorations. One test process with independent model objects does not reproduce the historical process peak. The 16 generations with the same settings (max64tokens,temperature0,topK0,topP1,seed17,max160chars) are saved as raw without a statement about right answers; the 32preference score calls must not be hidden in the TRAIN readout.

Tiny companions: H8/L1/Q2/KV1/FF16/V256/C8,rank2,dropout0,seed17,LR.001,weightDecay0,clip1. Exactly 3SFT updates/3Forward/3Backward: two independent instances on the token IDs `[1,2,3,4]` compare AllTargets with the all-one mask `[1,1,1]`; the third instance makes one masked update with `[0,0,1]`. Pure tensor fixtures independently compute the gradient logits and the denominator for 124targets/33ones, 0 additional model forwards. An invalid mask/zero-mask/token-boundary crossing and an unsupported executor are checked without Train. The boundary contract gets fixed byte spans, including one token that crosses the boundary; do not train a new tokenizer to generate the control case. The qualification of the benefit is taken only from the H512 A/B, not from these 3tinyupdates.

## 5. The commands, the limits and the ready prompt

All commands are future ones, after the selection of FIX-MS, from `C:/Projects/llm_mvp_core`, Release/net9.0:

```powershell
Set-Location C:/Projects/llm_mvp_core
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~TrainerTests.SupervisedSteps_DoNotAdvancePretrainingCounterOrScheduler|FullyQualifiedName~RetainedCheckpointBackedIncrementalTrainingSessionFactoryTests.RetainedParent_LoadsAfterAttachmentBeforeAnyTrainingSideEffect|FullyQualifiedName~IncrementalTrainerDpoWiringTests.NonAdmittedPairs_FailBeforeSessionExecutorOrFilesystemMutation" --logger "trx;LogFileName=baseline.trx" --results-directory artifacts/fbe/FIX-MS/attempt-0001/baseline
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~SftResponseMaskContractTests" --logger "trx;LogFileName=contracts.trx" --results-directory artifacts/fbe/FIX-MS/attempt-0001/tests/contracts
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~SftResponseMaskLearningTests.NativeTwoLessonPair_ReportsEveryMeasuredAxis" --logger "trx;LogFileName=learning.trx" --results-directory artifacts/fbe/FIX-MS/attempt-0001/tests/learning
```

After the change repeat the existing filter once in `tests/existing`, logger `existing.trx`. Implement the new classes first; 0discovered/Skip is not PASS. Save the actual failures and the independent oracles, do not weaken the assertions for the sake of the "success of the candidate".

The main budget:2SFT updates/2training Forward/2Backward/4TRAIN diagnostic Forward/2evaluation states per arm; the pair **4updates,4training Forward,4Backward,8TRAIN diagnostic Forward,32preference score calls,16Generate**,0producer,0external calls. With the new tiny companions7updates/7training Forward/7Backward; the expense of the existing baseline/regression is separate, according to their own small fixtures. One `artifacts/fbe/FIX-MS/attempt-0001/resources/pair.json`; a Russian `report.md` per 03. The limit of the main launch is 15 minutes; it is forbidden to increase steps or to repeat a consumed A/B in order to turn a weak effect into a strong one. A runtime timeout does not mean that the launch did not take place: first the terminal evidence of the original handle.

**Prompt to the executor.** The full current context: the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/23-sft-response-mask.md; fresh full reading of AGENTS/CLAUDE/skills — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1); roles — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2); applicability and analysis of failures — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short list below is additional. Only the directly assigned ID/stage is performed; a documentary order does not permit a launch. PRIMARY and the full card's own examples, data, commands and budget are kept. Work with the actual model of the session by default, without an override; read AGENTS/CLAUDE, skills03, `planning-session-startup-SKILL.md`, `code-examination-SKILL.md`, `improvement-measurement-SKILL.md`. Only FIX-MS, the default AllTargets is unchanged. WRONG: declare "there is not a single gain", hide the D1–3/NLL/peak regressions, divide the loss by 33, zero the whole prompt gradient, select a domain selector from EXAM, silently implement MC. CORRECT: the exact response mask/124, the trained donor, an all-axis receipt, a narrow opt-in and a separately expressed decision about the introduction.

Wait for a live launch by the regular wait of the same handle in portions of ≤60 seconds until the terminal outcome; do not end the turn by waiting, do not launch a second copy and do not add a polling loop. **A direct STOP/NEXT immediately stops the previous card, including its report, tests, commit and cleanup.** Quotes of old stops do not activate STOP. The transition is made by the stable ID from 01, a direct instruction of the user is above the queue.

> Note of 22 November 2026 (executor): I transferred to the product exactly what is assigned by
> section 2 of this card for the file `04.TrainingLoop/Trainer.cs`: I added
> a masked training step, keeping the former step over all targets. Added were
> the public `TrainSupervisedNextTokenStepMasked` (line 199) and two private
> subroutines `MaskedCrossEntropyLoss` (706) and `MaskedBackwardLoss` (755).
> The checks, the clipping of the norm, the checks of finiteness, the clearing of gradients, the rule
> of the warm-up and the counter of the continued-training step are the same as in the former step. The loss equals
> `weight * sum(mask[i] * CE[i]) / N`, the direct gradient of a row of logits equals
> `weight * mask[i] * (softmax − oneHot) / N`, the divisor is the number of shifted targets
> `N = T−1`; a division by the number of ones of the mask was not introduced. An unusable, empty,
> short, long, fractional, non-numeric or infinite mask is rejected before
> the pass of the model.
>
> The default mode is "all shifted targets", and it **does not change**. The assigned
> mode lives in a separate method and requires an explicit passing of the mask, therefore there is no
> existing caller whose meaning of training changed, not one; the only
> product caller, `ProductionSupervisedTrainingStepExecutor.Execute` in
> `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs` (line 27), is not
> touched. That the former path did not shift is proven in two ways: by the structure:
> `git diff --numstat` for the file gives 292 added lines and 0 removed, that is,
> not a single line that existed before is changed; and by numbers: on a tiny model
> the former step gave the loss 5.4624596 with the independently written out expectation
> 5.462459321829784 (a divergence of 2.42e-07 at a tolerance of 1e-06), while the assigned mode
> with a mask of ones only reproduced it bit for bit (the same bits 1085197432) and gave,
> bit for bit, the same weights after the step.
>
> That the assigned mode excludes the task is proven on the measured set of this
> card (124 shifted targets, 33 answer positions, 91 task positions):
> the largest divergence from the independent expectation is 3.07e-10 at a tolerance of 1e-06; in
> all 23296 cells of the task positions the direct gradient equals zero; at the positions
> of the answer the numbers coincided with the former path cell for cell (a divergence of exactly 0), while from
> the expectation with the divisor 33 they diverged by 0.0166778 at the ratio 124/33 =
> 3.757576. The positive control of the instrument in the same run: by the same method
> of counting the largest gradient of the answer positions equals 0.00604798 at a threshold of 1e-04, that
> is, the zeros of the task are not a blindness of the meter. The zero here is only the direct
> contribution of the task rows; the task remains in the graph at its full length and may get
> a signal through the answer positions, therefore a check that
> "all gradients of the task equal zero" was not set.
>
> The sensitivity control is four deliberate corruptions within the bounds of the changed place, each
> turned red by numbers: the substitution of the default mode by the assigned one (the former path gave
> 1.8803416 instead of 5.462459321829784); a leak of the mask into one task position
> (cell 217, that is, row 0, gave −0.0060380786 instead of zero); the replacement of the divisor
> by the number of ones (cell 25721 gave −0.02272576 instead of −0.006047984); a mask
> taken into account in the loss but not in the gradient (the zero of the task is violated, and the weights of the arm with
> the mask coincided with the former path).
>
> Run with addressed method filters, all passed (12 cases):
> `TrainerTests.SupervisedSteps_DoNotAdvancePretrainingCounterOrScheduler`,
> `TrainerTests.SupervisedWarmup_UsesStepOneRateOnlyOnTheFirstStep`,
> `TrainerTests.SupervisedWithoutWarmup_KeepsProductRateOnEveryStep`,
> `TrainerTests.InvalidBatch_FailsBeforeOptimizerOrCheckpointAndClearsGradients`,
> `BackwardSoftmaxScratchContractTests.ScoredRowsKeepTheirOwnSoftmaxGradientWithoutLeftoverFromThePreviousRow`,
> `RetainedCheckpointBackedIncrementalTrainingSessionFactoryTests.RetainedParent_LoadsAfterAttachmentBeforeAnyTrainingSideEffect`,
> `IncrementalTrainerDpoWiringTests.NonAdmittedPairs_FailBeforeSessionExecutorOrFilesystemMutation`.
> The new permanent coverage is `Tests/ExperimentFixes/SftResponseMaskContractTests.cs`
> (three checks, exactly three training updates on tiny models). The evidence:
> `artifacts/fbe/FIX-MS/q43-sft-response-mask/console.txt` and the subfolder `steps`.
>
> Not implemented, and not assigned by this work order, remained the other rows of the table
> of section 2: the typed target mode, the target material, the preparation of the boundary by
> bytes in `IncrementalTrainer`, `ExecuteMasked` in the execution seam with a refusal for
> non-supporting executors, the server composition and the versioned identity of the lesson;
> therefore there is no product route to the assigned mode so far.
>
> The number recorded in this card, "the preference margin on the first set minus 75.13 percent",
> was accepted by the owner of the project on 22 November 2026, it is not a gate
> and was not measured again here: the benefit, the resources and the quality of training were not
> measured in this work order.

## Addition of the audit of 22 November 2026 — bring the ready step to the assigned consumer

The slice `299656ac7ab1efbd59615f1be39675efe5da7d76`. The native primitive is done: `Trainer.TrainSupervisedNextTokenStepMasked` exists, the mask takes part in the loss and in the gradient, the divisor remains the number of shifted targets. Do not design this section again and do not repeat the historical MS01. The completion of the primitive is separate from the completion of the connection: `ProductionSupervisedTrainingStepExecutor.Execute` in `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:27` still calls the old `TrainSupervisedNextTokenStep`.

Take the next small changes from the already existing table of §2: (1) a typed `SupervisedTargetMaterial` with the exact boundary of the answer; (2) `ExecuteMasked` and an explicit check of the support of the mode; (3) the passing of the selected mode through the existing server/session composition and the identity of the lesson. Include this wiring in the current work on the composition/continuation of MC, keeping the separation of the objectives; a repeated transfer of the mathematical core of MS is not needed. The answer mode is selected by the assigned profile, the default AllTargets is kept. An executor without support refuses before the training and does not substitute the mode.

At the same time take card 55 into account: its `TrainSupervisedNextTokenSteps` calls only the unmasked step, and `SupervisedTokenStep` carries only IDs/weight. The future owner of the series must pass the selected target material to the already ready masked step inside one scope of the frozen-base reuse. Do not declare the masked series connected because two separate APIs exist.

The minimal acceptance of the connection is one tiny scenario of two pinned lessons through the real owner: the explicitly selected response mode reaches the masked executor, the answer targets are right and two updates are performed; the former default is not switched. One addressed check instead of a repeated campaign, without a new trained donor, a bitwise traversal of the whole state or a new permission. The saved results of MS01 remain the ground of the transfer, and the quality/resources of this integration are not declared measured anew.

> Note of 22 November 2026 (the architect's decisions on this card, recorded
> by the executor literally in meaning, so that a future executor does not build
> anything superfluous; these are the architect's decisions and not the executor's measurements):
>
> 1. **The boundary of the answer is reused from the existing owner of the format.**
>    This is the resolution of the answer boundary in the training sequence
>    (`SupervisedTextSequence.ResolveResponseSpan`) and its field with the numbers
>    of the answer targets (`SupervisedResponseSpan.ResponseTargetIndices`). The byte
>    mechanism that is assigned by lines 124 and 136 of this card (a separate
>    typed target material and the restoration of the boundary by the exact bytes
>    of the source) **is not built**: the live resolution already solves the same task, its
>    arithmetic coincides with the measured set of the card cell for cell, and the file
>    of the owner declares itself the only owner of the format of the training
>    sequence and warns directly against a second implementation
>    of the separator. A second name of the refusal is not introduced: the existing one
>    (`response_boundary_unresolved`) remains, and the name
>    `SUPERVISED_RESPONSE_BOUNDARY_UNREPRESENTABLE` from line 136 is not created.
>
> 2. **The fingerprint of a lesson must include the target mode before the mode reaches**
>    **the executor in the product.** Today the same lesson in another mode gives the same
>    fingerprint and will be accepted as already accepted. This is a hard precondition of the piece
>    of work about wiring the mode through the server composition and the session, and not a later
>    completion after it.
>
> 3. **The owner of the series of training steps is connected last**, after
>    the mode really reaches the execution seam: the series of training steps
>    (`Trainer.TrainSupervisedNextTokenSteps`, card 55) has zero
>    callers today.
>
> 4. **Line 5 of this card is outdated relative to its own line 251.** The file
>    of the checks of the contract of the masked step
>    (`Tests/ExperimentFixes/SftResponseMaskContractTests.cs`) exists.
>    Mark line 5 as historical, do not rewrite it.

> Note of 23 November 2026 (executor): **only the execution seam** is done for
> the mode "penalize only the answer": one row of the table of section 2 about
> `SupervisedTrainingExecution.cs`.
>
> What was changed. In the contract of the executor of the training step
> (`ISupervisedTrainingStepExecutor` in
> `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) a method of training
> only on the answer appeared, `ExecuteMasked`: the same values as in the former
> `Execute` (session, tokens, weight, adapters), plus the mask of the targets
> `IReadOnlyList<float>` as the last parameter; the type is taken from the ready step of the trainer.
> Next to it the permanent refusal name `SUPERVISED_MASKED_STEP_UNSUPPORTED` is declared.
> The default implementation is a **refusal** by the typed error
> `NotSupportedException` with this name, and not a delegation to `Execute`:
> a delegation would train the task too, that is, exactly the forbidden silent
> behaviour of the assigned mode. The refusal stands as the only expression of the body,
> therefore there is nothing to be executed before it: zero passes of the model, zero backward
> passes, zero optimizer steps. The second purpose of this body is that the six
> existing fake executors (in five check files) compile
> without a masked implementation of their own; no edits in them were needed.
> The product implementation `ProductionSupervisedTrainingStepExecutor.ExecuteMasked`
> calls the ready `Trainer.TrainSupervisedNextTokenStepMasked` in the same way
> as the former `Execute` calls the former step, including the fact that the adapters
> are not passed to the trainer; not a single rule of the mask is duplicated here.
> To the guard test of the server composition
> (`Tests/ContinuousLearningModelServerCompositionTests.cs`) three
> forbidden boundaries were added: the contract of the seam, the product implementation of the seam and, by a separate
> instruction of the architect after my finding, the masked step of the trainer itself,
> which had no guard, whereas the former step had one. The lists of types of the masked
> boundaries are assembled from the lists of the former boundaries plus the mask, so that they do not drift apart.
>
> **This is a seam, not a route.** Still nobody calls the masked path in
> the product: the assigned target mode, the target material, the preparation of the boundary by
> bytes, the wiring of the mode through the server composition and the session and the versioned identity
> of the lesson are not here. The minimal acceptance of the connection from this card (one
> tiny scenario of two pinned lessons through the real owner, where
> the explicitly selected mode reaches the masked executor) is **not**
> **closed** by this piece.
>
> The corruptions of the guard and what each half proved. First the assigned half,
> "the former step delegates to the masked one": the guard stayed **green**; this half
> checks nothing, because the former step itself stands on the forbidden list and is not reached
> from the activation graph, and a delegation from an unreachable method does not
> make anything reachable. The working anchor is a call of the masked path from the constructor
> of the product implementation, which the activation graph does reach: with the records added
> the guard **turned red** and named the product implementation of the seam and, transitively,
> the masked step of the trainer; with the same anchor and the records removed my names
> **disappeared** from the message, only the former boundaries of the model pass remained. A full
> green distinction was obtained on the anchor through the contract whose body only
> refuses: with the record it is red with exactly one name of mine (the contract of the seam), without
> the record it is **fully green**. The corruption of the default refusal was run separately:
> with the refusal replaced by a delegation to the former step the negative check
> turned red with the words "there was no exception". And two corruptions of the product path:
> a call of the former step instead of the masked one is red on arrival; a call of
> the masked step with an inverted mask is red on the bitwise comparison
> of a number (expected 1067617064, got 1079274298), that is, the bitwise comparison
> is sensitive to a wrong value and not only to a crash.
>
> **A separate finding that must not be lost: the guard test of the server composition**
> **has been dead since 15 October 2026.** The check "a permitted activation of the policy does not touch training"
> fails not on the forbidden list but much earlier, on the search for the exact
> signature of the method that creates an inactive provider, which got in a foreign commit
> `025c42c74b1` an eighth optional parameter; and after a temporary
> correction of the signature it fails for a second, independent cause from the same commit:
> the activation graph began to reach the assembly of the training router, which is not on
> the list of those allowed for the traversal. The expectation of the test was pinned on 21 August 2026
> (`85ded0ad3c6`) and has not been updated since then. As long as it fails before the forbidden
> list, **not one** of its forbidden boundaries is checked, including the former ones.
> Therefore my three records are proven only under temporary props that are the same
> in both halves; the props are removed, they are not in the source, and **there is no guard today**:
> the records are added, their work is proven, but the guard does not execute them. The repair
> of the guard is separate work: the second cause requires a decision whether
> a permitted activation has the right to reach the training router, and this decision
> was not taken by the executor.
>
> The preservation control: with addressed method filters, 16 names from the filter file,
> 16 of 17 cases passed; the only failure is the same former failure of the guard
> with literally the same message as before the edit. In this way each of the six
> existing fake executors was run. The evidence:
> `artifacts/fbe/FIX-MS/q43-masked-execution-seam/console.txt` and the subfolder
> `steps`.
>
> The number recorded in this card, "the preference margin on the first set minus 75.13 percent",
> was accepted by the owner of the project on 22 November 2026, it is not a gate
> and was not measured again here: the benefit, the resources and the quality of training were not
> measured in this work order.

> Note of 23 November 2026 (executor): the next piece in dependency order is closed:
> **the typed target mode and the mode in the fingerprint of the lesson**. This is the architect's
> decision number 2 from his record of 22 November 2026, which is named there
> a hard precondition.
>
> What was added. In the contract of the executor of the training step
> (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) there is declared
> the public typed target mode `SupervisedTargetMode` with two values:
> "all targets" `AllTargets` and "answer only" `ResponseTargets`. The name and the composition
> of the values are taken from the connection table of section 2 of this card, they are not invented.
> "All targets" is the first member and the zero value, therefore an unfilled field
> means the former training objective and not training only on the answer. The type is declared
> public because according to the same table its purpose is an optional
> property of the public record of the session request; the property itself is NOT added here.
>
> What became of the fingerprint. Both builders of the fingerprint of the lesson set in
> `14.ContinuousLearning/Training/IncrementalTrainer.cs`, that of the first version and
> that of the corrected set of the second version, now accept the target mode and put
> the target label right after the name of their version. The second version was touched because
> the corrected set is also a lesson set, and without this the same hole would have remained one
> level lower. The whole compatibility rests on one helper,
> `AppendSupervisedTargetMode`: the default mode "all targets" adds to the hash
> ZERO bytes: no label, no number, no zero byte; therefore the byte stream for
> the former lessons is byte for byte the same as before the edit. Only the mode "answer only"
> adds its version label
> `xiigen.dpo-supervised-example-batch.objective.response-targets.v1` and thereby
> gets a separate identity. The fingerprint rejects a nameless value of the mode
> and does not silently take the identity of the default.
>
> How the compatibility with the former one is proven. The strongest proof turned out to be
> a check written before me and by a hand that is not mine:
> "the fingerprint of the first version did not change, while the corrected one differs"; in
> `Tests/ExperimentFixes/DpoSftCorrectionCollisionTests.cs` it contains its own
> independent recount of the byte stream in the order of the fields WITHOUT the target label. The edit does not
> touch a single line of it, and not one expectation in this check
> changed. It is green. In addition my new compatibility check compares
> the value of the product with the independently written out former byte stream and got
> the fingerprint `2a3eb25201a155ebc57247a084d3f0f5538857265f7bf97565036ddb692f4c63`
> for the default mode. The corruption "the default mode begins to add something"
> turned red at once in TWO checks: in my compatibility check (expected
> `2a3eb252…`, got `8c9aad68…`) and in the former check of the independent recount
> (expected `76893d45…`, got `4f871e70…`). So the former check
> is really sensitive and is not always green.
>
> What happens to the already accepted lessons. Nothing: they get the same fingerprint
> and are recognized as accepted. The fingerprint is the key of the acceptance: it goes as the last
> field of the seed of the candidate identity into the record of the durable transaction
> (`14.ContinuousLearning/Feedback/FileDpoPairStore.Transactions.cs`, the record
> of the seed and the field `trainingExampleBatchSha256`), and at a resumption it is compared
> literally. At a mismatch what arises is not a new candidate but the refusal
> `DPO_TRANSACTION_RECOVERY_REQUIRED` or `DPO_TRANSACTION_INPUT_CHANGED`. That
> is, an unconditional addition of the mode would have nullified the recovery of all open and
> published transactions, and this is directly forbidden by a comment inside
> the helper. The schema of the saved state and the version labels did NOT change: fields
> were not added and not renamed, the fingerprint remains the same string of
> 64 characters, the schema numbers of the transaction record and of the replay journal are not touched, the names
> of the versions of the fingerprint itself are not touched; the versioning of the answer mode lives as a separate
> label inside the same existing string field.
>
> Which checks were run. A Release build of the module of incremental training and
> of the project of checks: zero errors in each. Five new checks with addressed method
> filters: the contract of the mode type, the compatibility of the default mode, the distinction
> of the modes, the refusal of a nameless mode and the same distinction for the corrected set:
> 5 of 5 green, the coverage coincided. The former check of the unchanged fingerprint of the first
> version was run separately and by name: green. Four corruptions: the mode is removed from
> the fingerprint (the distinction of the modes, the distinction for the corrected set
> and the refusal of a nameless mode turned red, since a nameless value no longer reaches the helper;
> the compatibility stayed green), the default mode adds a label
> (my compatibility check and the former check of the independent recount turned red),
> the nameless mode gets the identity of the default (the refusal turned red) and a typo in
> the label of the answer mode (the comparison with the independent expectation turned red, so
> the expectation is not read from the product). After each corruption the source was restored
> bit for bit, and the restoration is proven by the hash of the file and not by eye. The preservation control:
> 15 addressed method names, 17 executed cases, 17 green, 0 red,
> not one name was lost; a class filter and a run of the whole project were not
> used. The evidence:
> `artifacts/fbe/FIX-MS/q43-target-mode-and-digest/console.txt` and the subfolder
> `steps`.
>
> **This is a precondition of the wiring of the mode and not the wiring itself**: neither the server composition
> nor the session request nor the execution seam so far gets or reads the mode, and
> this piece does not close the minimal acceptance of the connection from this card.
> The number recorded in this card, "the preference margin on the first set minus 75.13 percent",
> was accepted by the owner of the project on 22 November 2026, it is not
> a gate and was not measured again here.

> Note of 23 November 2026 (executor): **the wiring itself** is assembled: the selected
> target mode now travels from the session request through the ordinary training loop to
> the masked executor, and the mask is built by the existing owner of the format.
>
> What was added. (1) In the session request
> (`RepositoryOwnedIncrementalTrainingSessionStartRequest` in
> `14.ContinuousLearning/Training/IncrementalTrainingSession.cs`) there appeared
> an optional property of the target mode with the default value "all targets".
> The forms of the explicit constructor with seven values and of the explicit deconstruction into seven values
> did not change by a single argument. (2) In the contract of the executor of the training step
> (`ISupervisedTrainingStepExecutor` in
> `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) there appeared
> a question about the support of the mode, `SupportsTargetMode`: the default implementation
> permits only the former training objective, the product implementation explicitly
> supports both modes. The name and the meaning are taken from the connection table of section 2,
> they are not invented. (3) In the ordinary training loop
> (`14.ContinuousLearning/Training/IncrementalTrainer.cs`) the mode is read from
> the session request; the support is asked for before the start of the mutation, before the attachment
> of the adapters and before the first step, and an unsupported mode gives a typed
> refusal with the existing name `SUPERVISED_MASKED_STEP_UNSUPPORTED` with zero
> updates; three former hard-coded passings of "all targets" to the builders of the fingerprint
> are replaced by the actual mode of the session; at the place of the step call the assigned mode
> goes to `ExecuteMasked` with its mask, the former mode goes by the former call.
> The mask is built only by the existing owner of the format
> (`SupervisedTextSequence.ResolveResponseSpan` and its field with the numbers of the answer
> targets): the length equals the number of shifted targets, a one at each named number,
> a zero at the others. A separate typed target material and a restoration
> of the boundary by the exact bytes of the source are NOT here, by the architect's decision number 1
> of 22 November 2026; there is no second name of the refusal either, the existing
> `response_boundary_unresolved` remains. The divisor of the loss remained the number of shifted targets.
>
> One structural detail that must not be lost: the block of the replacement
> of an outdated lesson answer is moved to the place right after the creation of the session.
> Before, it was computed earlier than the session, while the mode lives in the session request, therefore
> the fingerprint of the set before the replacement could not otherwise have named the actual training objective.
> The move mutates nothing: the analysis only compares texts and either replaces
> one answer or refuses. All former boundaries are kept: the pair is already
> admitted, while the origin, the tokens of the training rows and the fingerprint of the candidate
> are still not built at that point.
>
> How it is proven. The build of the module of incremental training, of the project of checks and of the whole
> solution in Release: zero errors in each. The new addressed acceptance is
> `IncrementalTrainerDpoWiringTests.RepositoryOwnedColdStartTraining_ResponseTargetsModeReachesMaskedStepWithExactAnswerPositions`
> in the existing check file: two pinned lessons go by the ordinary training
> path through the product implementation of the step, the mode is selected explicitly in the request, the support
> was asked for exactly once and exactly about the assigned mode, the former call was not used,
> not even once, the masked one was used twice, the masks equal the numbers written out,
> `[0,0,1,1]` and `[0,0,1,1,1]`, and the fingerprint of the accepted set coincided with the independently
> written out expectation of the mode "answer only" and differs from the fingerprint of the former
> mode. The preservation control: 46 cases with addressed method filters,
> 46 green, 0 red, including both checks that run the replacement of the answer
> of a lesson through the whole trainer, the former invariance of the fingerprint of the first version and all
> existing fake executors of the step.
>
> Four corruptions within the bounds of the changed place, each turned red by a number and not
> by a crash: a leak of the mask into one task position (expected `[0,0,1,1]`,
> got `[0,1,1,1]` at position 1); the assigned mode silently goes by the former
> call (expected 0 former calls, got 2); the former default mode
> is replaced by the assigned one: both halves turned red, for the session without a request and for
> the session with a request, by the exact name of the refusal instead of a success; the fingerprint names
> the former objective instead of the actual one (expected the fingerprint of the mode "answer only",
> got the fingerprint of the former mode). After each corruption the source was restored
> bit for bit, and the restoration is proven by the hash of the file and not by eye. A separate reservation about
> my own defect: once I ran the checks on the old build after
> reverting a corruption and got a false redness; after a rebuild the set is green;
> a conclusion is drawn only from a run on the rebuilt source.
>
> **What is NOT done and why.** The owner of the series of training steps
> (`Trainer.TrainSupervisedNextTokenSteps`, card 55) is not connected: by
> the architect's decision number 3 it is connected last, by a separate work order.
> The guard test of the server composition, dead since 15 October 2026, was not repaired:
> this is separate work. In the server composition the place that resolves the request
> (`ContinuousLearningDeferredCompositionPlan.ResolveRepositoryStartRequest`)
> was checked and does not require an edit: it returns the same record whole, therefore
> the mode passes through it without a loss. The place that assembles the request
> (`CreateRepositoryStartRequest`) is deliberately left without changes: it has no
> input for the mode, and to add such an input means to decide which product
> profile selects training only on the answer. This decision is not in the card, and
> the work order forbids inventing it. **The remainder of the transfer is one joint: who selects**
> **the mode `ResponseTargets` in the server composition, and when.** The distinguishing example
> that will show it: a request assembled by the product launch of the server now
> always comes into the training loop with the value "all targets", therefore in the product
> the masked path is still not selected for a single request: it is selected
> only by an explicitly filled request, as in the new acceptance.
>
> The benefit, the resources and the quality of training were not measured in this work order. The number recorded in
> this card, "the preference margin on the first set minus 75.13 percent",
> was accepted by the owner of the project on 22 November 2026, it is not a gate and was not
> measured again here.

> Note of 23 November 2026 (executor, repair after an independent check): two
> consequences of the wiring that the checker found, and an analysis of the reachability of the protections.
> These are recorded remainders and observations, and NOT work that is done.
>
> **The first consequence: the price of the assigned mode on the training path.** In the mode
> "penalize only the answer" each lesson takes three encodings of the training
> row and one fingerprint of the sequence that nobody reads, against
> one encoding and zero fingerprints in the default mode. Where this comes from: the training
> loop encodes the row itself (the fast encoding of the owner of the format) and then calls
> the resolution of the answer boundary, and that encodes the task with the separator and the full row
> once more and unconditionally computes a fingerprint that the builder of the mask does not need.
> This is a direct consequence of the architect's decision number 1 to reuse the owner
> of the format instead of a second implementation of the separator, and removing the superfluous work would change
> the contract of this owner, therefore it is NOT assigned by the current transfer. Two
> comments of the owner of the format, which promised "one encoding on the hot path"
> and "the fingerprint is not computed during training", are corrected in this repair
> so that they tell the truth about the actual behaviour; the behaviour did not change.
>
> **The second consequence: the order of the refusals after the move of the answer replacement block.** The block
> of the replacement of an outdated lesson answer is now executed after the creation of the session.
> Therefore for an input that has AT THE SAME TIME an ambiguous replacement of the answer and
> an unusable base of the model the observed refusal became a different one: before, the first to come was
> the refusal of the analysis of the replacement, now the first to come is the refusal of the creation of the session, and before it
> the whole base of the model will be read. The rule itself, "do not guess an ambiguous replacement, but reject it",
> is not lost and is covered by checks, but exactly this change
> of the order of the refusals is not covered by any check.
>
> **The analysis of the reachability of the five protections of the assigned mode.** Protection number one,
> the refusal with an executor that cannot do the assigned mode, is REACHABLE and since this
> repair is covered by the addressed check
> `IncrementalTrainerDpoWiringTests.RepositoryOwnedColdStartTraining_ResponseTargetsModeWithUnsupportingExecutorRefusesBeforeAnyUpdate`:
> zero updates are proven by the numbers of calls of both step paths, by zero calls of the preference
> stage and by the bitwise equality of the session model before and after the run.
> The other four are analysed honestly, no artificial path to them was invented and
> the code was not weakened for the sake of green:
>
> — The refusal of training with a mask that was not built: REACHABLE IN THE PRODUCT, but unreachable in
> the tiny setup at hand. It fires only when the resolution
> of the answer boundary refused. The resolution refuses either on an empty task or an empty
> answer, which the training loop rejects earlier and more strictly (empty and whitespace),
> even before the creation of the session; or when the task with the separator is not an exact
> beginning of the full row, and this requires a tokenizer with merges. The
> setup has no merges by construction: the base vocabulary of the tokenizer is 256
> single bytes, the merge loop runs while the size of the vocabulary is smaller than the requested one, and
> the setup requests exactly 256, that is, zero merges; this is also confirmed by the numbers
> of the acceptance, where "ab" plus a line feed plus "cd" gave exactly 5 tokens, that is,
> a count of bytes. A tokenizer with merges cannot be taken into this setup: the session
> builder rejects a tokenizer whose vocabulary is larger than the vocabulary of the model, and in the model
> of the setup it equals 256. In the product, where the vocabulary is larger and there are merges, the refusal
> is reachable, for example when the answer begins with a whitespace character and a whitespace
> stretch merges into one token. The refusal of the owner of the format on this same case is already
> covered by the former green check
> `SupervisedFramingTests.BoundaryMergedByBpe_IsNotScoredAsResponse`. The remainder:
> the coverage of this refusal through the training loop requires a separate setup with a model
> of a larger vocabulary and a tokenizer with merges; this is a separate limited
> task and not an edit of the current transfer.
>
> — The refusal "the resolved row did not coincide in length with the one that is trained on": PROTECTIVE,
> unreachable. Both numbers are obtained by one and the same fast encoding of the owner
> of the format, called with the same task and answer on the same tokenizer;
> the tokenizer is deterministic and does not change its state between the calls, therefore the lengths
> are always equal.
>
> — The refusal "not one answer target": PROTECTIVE, unreachable. The owner of the format
> returns a success only after it has itself rejected the case "the full row is not longer than the task with the separator",
> while the number of answer targets equals the difference of these
> lengths, that is, on a success it is always not less than one. This is exactly the case
> that the rule of the reachability of branches speaks about: an earlier condition rejects
> everything that would have reached the next one.
>
> — The refusal "the number of an answer target went beyond the number of shifted targets": PROTECTIVE,
> unreachable. The numbers that the owner of the format gives out go from
> "the length of the task with the separator minus one" to "the length of the full row minus two", while the length of the mask equals
> "the length of the full row minus one"; the lower bound is non-negative, because a zero
> length of the task is already rejected earlier, and the upper one is strictly smaller than the length of the mask.
>
> These three protective refusals are left in the code deliberately: they stand on the boundary with
> a foreign contract and turn red immediately if the owner of the format ever
> changes its guarantees. They are named protective with the cause stated, and are not
> passed off as checked.

## Execution note of 23 November 2026 — the masked series is connected to the owner of card 55

Exactly the joint that this card named as the next one is closed (the section "the current clarification", the item about the owner of the series of training steps): the series no longer performs only the "all targets" mode. A step of the series `SupervisedTokenStep` in `04.TrainingLoop/Trainer.cs` now carries not only the tokens and the weight but also the selected target material (the mode of the step and its mask), and the owner of the series `Trainer.TrainSupervisedNextTokenSteps`, inside one frozen scope, sends an assigned "answer only" step into the already ready `TrainSupervisedNextTokenStepMasked` with its mask, and an ordinary one into the former `TrainSupervisedNextTokenStep`. The ready masked step, its formula, divisor and refusals did not change by a single line; no second implementation of the mask appeared.

The compatibility technique is taken from the already accepted session request (`14.ContinuousLearning/Training/IncrementalTrainingSession.cs`, the property `SupervisedTargetMode`): an additional init property with the default value "all targets", the zero of its enumeration. Therefore the former calls with two values compile and mean the former training objective, and a zeroed carrier does not mean training only on the answer. The carrier is declared as a value of its own in `04.TrainingLoop` and not as a reference to the typed mode of the session composition: `14.ContinuousLearning` refers to `04.TrainingLoop`, there is no visibility in the reverse direction, and this carrier cannot assign the mode, it only delivers a choice that is already made. The typed mode of the lesson and the identification of the lesson remain with the session composition.

Proven by numbers in one addressed check (`Tests/ExperimentFixes/FrozenLinearTransposeTests.cs`, the check `SeriesRoutesEachStepToItsReadyStepInsideOneFrozenScope`): the selected mode and the corresponding mask reached the masked step: the first step of the series gave 0.693743, that is, the contribution of one answer target divided by the number of shifted targets, and not the 2.1300564 of the former mode and not the number that a mask of the task would give; the targets of the task do not take part in the loss, the answer target does, the divisor remained the number of shifted targets; the series uses the existing owner of card 55 and its reuse (a corruption of the frozen matrix between the steps is not visible to the second step); there are exactly two updates; a series without target material matched two former single steps bit for bit. The former checks of the formula were not duplicated, the large corpus and the historical sets were not launched.

What is NOT done by this piece. The ordinary training loop of continuous learning is not switched to the series: `ProductionSupervisedTrainingStepExecutor` still calls single steps, and "one ordinary session call" from the minimal acceptance of this card remains the next joint; it requires a separate decision about the exclusive ownership of the model inside the training transaction. Therefore the masked series is considered connected only within the bounds of a direct call of the series owner; it is not declared connected by the existence of two separate contracts. There is no new measurement of the benefit, the memory and the time; the preference indicator from the historical experiment does not become a new admission.

## The contract facts of the refusal of the series — 23 November 2026

**The type of the refusal of the series is named and significant.** A step of the series with unusable target material always gets the refusal "invalid argument" (`ArgumentException`) with the name of the series parameter and the number of the step; this is the former way of the file of the series owner, and it does not change. The exactness of the type is not a formality here but a part of the proof of the PLACE of the refusal: the preliminary check of the series rejects the material BEFORE the opening of the frozen scope with exactly this type (all six refusals of the check `ValidateStepTargetMaterial` in `04.TrainingLoop/Trainer.cs`, on the day of the record lines 543, 555, 569, 579, 594 and 610), while the already ready masked step rejects the same violations of the mask NOT with it: a missing mask with the refusal "the argument is not set" (`ArgumentNullException`, line 271), and a mask that is not of the right length, a non-integer one and a fully zero one with the refusal "the argument is out of the permitted range" (`ArgumentOutOfRangeException`, lines 303, 317 and 332). Neither of these two types is an exact match with "invalid argument", although both are its descendants: the instrument of the check requires the EXACT type and does not accept a descendant. Therefore a check that requires exactly "invalid argument" turns red if the refusal came inside the scope, where the valid steps of the series have already managed to update.

**The invariant of the two enumerations.** The choice of the target mode lives in two enumerations: the carrier of the mode of a series step in the training module (`SupervisedStepTargetMode` in `04.TrainingLoop/Trainer.cs`) and the typed mode of the session composition (`SupervisedTargetMode` in `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`). The separation is deliberate, there is no reverse visibility from the training module into continuous learning, but the values of these two enumerations must be swept TOGETHER: a third value of the mode is either added to both or explicitly rejected at the seam between them by a loud refusal. A silent mapping of a new value to the former "all targets" mode is exactly the error that would make the model learn the task instead of the answer.

The limits of this note: contract facts are recorded, there is no new work and no new measurement here: the benefit, the memory and the time were not measured, the consumer of continuous learning is not switched to the series, the preference indicator from the historical experiment does not become a new admission.

> Note of 23.11.2026 (executor): the consumer of continuous learning is SWITCHED
> to the series of lessons; this is exactly the remainder that the former note of this card
> called the next joint ("the ordinary training loop is not switched to the series").
> Now the ordinary training loop
> (`14.ContinuousLearning/Training/IncrementalTrainer.cs`) does not call single
> steps per lesson: it assembles a series of ready steps and hands it over by one call, and
> inside one frozen scope an assigned "answer only" lesson gets into the
> ready masked step with its mask. The ready masked step, its
> formula, divisor and refusals did not change by a single line, no second implementation of the mask
> appeared, and the training module was not edited at all.
>
> What exactly was added. In the contract of the executor of the training step
> (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) there appeared the method
> of the series `ExecuteSeries` with a DEFAULT implementation: the default body repeats
> the former loop step for step: the cancellation before the lesson, the former call in the "all targets" mode and
> the masked one in the assigned mode, a refusal at a non-finite loss, the cancellation after the lesson.
> Therefore all existing fake executors in the check files remained without
> edits, and their counters of the single paths go on counting the same calls.
> The product implementation overrides the method of the series by one call of the series owner
> of the trainer; the adapters, as in the two former single paths, are not passed
> to the trainer.
>
> The invariant of the two enumerations that the contract facts above require is now
> fulfilled by code and not by a promise: the translation of the mode of the session composition into the carrier of the mode
> of a series step is made by the explicit class `SupervisedTargetModeSeam` at the seam between them, by
> the names of the values, and any other value gets a loud refusal with the name
> `SUPERVISED_TARGET_MODE_UNMAPPED`. There is no silent mapping of a new value
> to the former "all targets" mode in any place. The refusal is named PROTECTIVE with
> the cause: the question about the support of the mode stands earlier and lists the supported
> modes by values, therefore in the product an unknown value does not reach the
> mapping.
>
> The ownership of the lesson material is closed exactly as the record of the contract
> facts of card 55 requires: the series is built from its own copies of the lesson tokens and of its
> mask, one snapshot per lesson at the boundary of the preparation, without copying at each
> pass of the model. The tokens no longer go into the series as a reference held by the tokenizer, nor
> the mask as a reference held by the builder, therefore a replacement of `[0,0,1]` by `[1,0,0]` between the steps
> of the series is impossible.
>
> The kept boundaries of the former loop: the cancellation is checked before the series and after the series
> in the same way; the refusal at a non-finite loss is kept in the same words, but
> it moved into the default body of the contract, where it is reachable (the set has a check
> where a fake executor returns a not-a-number and expects the former code of the training
> refusal), while over the returned array it is deliberately absent: there it would have been
> an unreachable branch. The permit to change the model is now taken once per
> series; this is a consciously named narrowing, the cause is architectural: one frozen
> scope covers the series, therefore the caller holds the exclusive ownership
> of the model for the whole series. For one lesson the number of permits did not change.
>
> What this is proven by, in numbers. Exactly one new check was added
> (`Tests/IncrementalTrainerDpoWiringTests.cs`, the check
> `RepositoryOwnedColdStartTraining_ResponseTargetsLessonsReachTheSeriesOwnerWithoutSingleSteps`):
> two lessons came by one call of the series, the single paths of the step were not called even once,
> both steps are named with the assigned mode, the masks are exactly `[0,0,1,1]` and `[0,0,1,1,1]`,
> there are two losses and both are finite. The two former accepted acceptances of the mode stayed in place,
> and only the expectation of the counters is changed in them: the lessons come by one series, therefore
> instead of "two masked calls" there is now "the series once, the single ones zero times";
> the masks of both lessons, the numbers of tokens, the fingerprint of the set and the question about the support
> of the mode did not change in them. The sensitivity control: the former
> step-by-step wiring was temporarily returned in the consumer, and the new check turned red with the number "expected 1, got 0";
> the source was restored bit for bit with a match of the file fingerprint, the time
> of modification was updated, the solution was rebuilt with `--no-incremental`, and only after
> that was the conclusion made. The limit of this control is named honestly: a corruption of the product
> implementation of the seam (the series is split into single steps instead of the series owner) did NOT
> turn the new check red, because the recording wrapper sees only what the loop
> called it with.
>
> The runs on the rebuilt source: the build of the solution in Release
> `--no-incremental`: 0 errors, 267 warnings (the former reported number, not one
> of them in the edited files); the wiring of continuous learning 85 of 85 (it was 84);
> continuous learning 170 passed, 7 skipped, 177 in total, failed 0; the frozen
> transposition 11 of 11; the trainer 198 of 198.
>
> What is NOT done by this piece: the server composition is not edited, and the choice of the mode
> `ResponseTargets` by a product launch is still made only by an explicitly filled
> setting; the guard test of the server composition, dead since 15 October 2026, was not
> repaired; the three encodings of the training row and the unused fingerprint in
> the assigned mode remain a named remainder. The benefit, the memory, the time and the quality
> of training were not measured in this work order; the number recorded in this card, "the preference
> margin on the first set minus 75.13 percent", remains an accepted
> observation, it is not a gate and was not measured again here. The commit
> was not made by the executor.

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
> the release of the right. (2) The execution seam of this file
> (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs`) got the same
> optional last argument in the contract method of the series and in the product
> implementation; the default body is kept and takes the right in the same way. (3) The training loop
> (`14.ContinuousLearning/Training/IncrementalTrainer.cs`) no longer takes one
> right around the series: it gives the series a way to take the right, which calls the former
> issuing method of the former owner of the admission. There is not a single line of an admission policy of its own,
> the file of the owner of the admission is not edited.
>
> For this card it is important separately: the selected target material still reaches
> EACH step of the series. The new check compares this by numbers in the same assigned
> mode: the series carried two steps, both are named with the "answer only" mode, the masks of both
> lessons are exactly `[0,0,1,1]` and `[0,0,1,1,1]`. The masked step, its formula,
> divisor and refusals did not change by a single line; no second implementation of the mask
> appeared. One frozen scope per series is kept and is not split back.
>
> The original code of the refusal reaches the caller. This was solved separately: the refusal
> is born inside the series, the series can report trouble only by a throw, and the interception
> of non-fatal refusals turns any throw into the common code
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
> the returned code of the refusal is the original `LEGAL_TRAINING_ADMISSION_REVOKED`;
> the drain task of the owner of the admission finished, that is, the active rights are
> brought to zero; the frozen scope opens again, that is, it is released; there is no
> overlay file, that is, the new artifact is not saved.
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
> unreachable from the check. The server composition is not edited, the choice of the mode `ResponseTargets`
> by a product launch is still made only by an explicitly filled setting;
> the guard test of the server composition, dead since 15 October 2026, was not repaired;
> the three encodings of the training row and the unused fingerprint in the assigned mode
> remain a named remainder. There is no new measurement of the benefit, the memory and the time;
> the number recorded in this card, "the preference margin on the first set minus 75.13 percent",
> remains an accepted observation and is not a gate. The training
> was not launched, the weights and the training sets did not change, the large corpus was not
> launched. The file of the owner of the admission was only read. The commit and the push
> were not made by the executor.
