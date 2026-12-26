# P12. LR, clipping and a partial SFT state

**The subject boundary after POSTQ011:** [161](../../fixes-based-on-experiments/codex-161-postq011-executor-context-repair-2026-11-04.md) clarifies the entry of the executor; [159, §2](../../fixes-based-on-experiments/codex-159-postq011-addressed-repair-plan-2026-11-04.md#2-q007-safe-import-and-the-completeness-of-a-specific-continuation) sets the refusal of the importer itself and the trusted composition of a concrete continuation. Do not carry Q007 Step401/4 or MC Step1001/16 over to the own P12. Keep the lawful fresh/sparse and the existing LR/clipping controls. For a saved readback do not choose a training fixture; for an assigned training regression its real calls and expense are counted. The historical PASS of the external reader and a future native refusal of a damaged copy are different statements; the common transfer of MC remains suspended.

<!-- POSTQ011-2026-11-04:START -->
## POSTQ011 — 2026-11-04: the boundaries of the update and of the import are checked separately

**Basis:** [the POSTQ011 audit](../../fixes-based-on-experiments/codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md) and [the addressed plan](../../fixes-based-on-experiments/codex-159-postq011-addressed-repair-plan-2026-11-04.md). The source cut `45bd4e371f511e29c053f8117d61f43365abb460`. This is a refinement of the current owner and the acceptance; the queue, statuses and historical results are kept. The current native acceptance is **UNRUN**; the document audit did not launch training.

**What was added to the existing acceptance of P12.** Q007/P06 gave [native-result-002.json Q007](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/native-result-002.json): an empty optimizer Step401 and a NaN moment were accepted by the native importer, but rejected by the guard of the research reader. The current [AdamW.TryImportPortableState:234–307](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/04.TrainingLoop/Optimizers/AdamW.cs#L234-L307) confirms the absence of a check of the values of m/v before the publication. This is a numeric boundary of the import of a saved state; the former results of P12 about the first LR, clipping/scheduler and a non-numeric LR at the update do not check it and are not cancelled.

**Action of the existing owner.** In a future repair the native importer must reject NaN/±Infinity in m/v and `v<0` before a change of state/step. The trusted continuation consumer independently requires the needed initialized entries for its bundle: Q007 Step401/four entries does not turn into an empty package. This list comes from a trusted description, not from a changeable input. [PortableState_SparseAndKeyContractsRemainStable:286–300](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/Tests/AdamWOptimizerStateRecoveryTests.cs#L286-L300) remains a mandatory positive control of an empty Step0 and a sparse state; a global full set is forbidden as a wrong substitution of the contract.

**Path of acceptance.** In the assigned technical repair 02/101 pass [DpoTrainer.TryRestoreOptimizerState / TryRestoreContinuationState:572–676](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/11.DPO/DpoTrainer.cs#L572-L676) with an unchanged saved state and separate corrupted copies. Check the exact refusal and the full before/after directly after it; do not count a successful external guard as a successful native rejection. The genuine Q007 state is accepted by its continuation consumer. The lawful fresh/sparse are accepted by the common importer and by their permitted mode; they do not have to pass the Q007 contract with Step401/four entries. The trusted proof keeps its check of identity. The results of the direct import and of the wrapper guard are recorded separately. The historical native Q007 is not a current C# launch; the NaN/Infinity/v<0 controls of the current repair are UNRUN. A new P12 PRIMARY, training or an extension of the dose are not assigned by this clarification; Q04/FIX-MC paused, Q02 is PAIR.
<!-- POSTQ011-2026-11-04:END -->

<!-- POSTQ003-2026-11-03:START -->
## An addressed refinement after Q003 — P12-SHARED-S1-AND-COUNTER

**Established / area:** Shared p12-warmup4-r29/v1/S1.weights.bin: manifest/original431c105e… and 320620 bytes; current a84fc96e… and 320618 bytes.

**Action of the existing owner:** The existing owner 29-W1 / WarmupFirstSupervisedUpdateTests restores the exact donor, without repeating the four warmup updates. Keep the limitation of the manifest: the restored weights/moments do not prove the restoration of the unavailable private schedule counter.

**The distinguishing acceptance:** Positive control: the original S1 coincides with the manifest and is read by the assigned reader. Negative ones: a new S1 after a repeated warmup or a changed manifest does not substitute the original; an unknown counter does not become zero.

Mandatory are [contract 50](../codex-50-postq003-binary-and-historical-evidence-contract-2026-11-03.md) and [the addressed plan 155](../../fixes-based-on-experiments/codex-155-postq003-addressed-repair-plan-2026-11-03.md). This refines the acceptance and the preservation; the own factor, data, gold, historical budgets and the queue do not change. A new PRIMARY/Train for the repair of the document or bytes is not assigned. The native Load/technical checks are counted separately only in their own assigned repair; their absence is marked UNRUN.

### The mandatory part of the assignment being handed over

> P12-SHARED-S1-AND-COUNTER: The existing owner 29-W1 / WarmupFirstSupervisedUpdateTests restores the exact donor, without repeating the four warmup updates. Keep the limitation of the manifest: the restored weights/moments do not prove the restoration of the unavailable private schedule counter. Positive control: the original S1 coincides with the manifest and is read by the assigned reader. Negative ones: a new S1 after a repeated warmup or a changed manifest does not substitute the original; an unknown counter does not become zero. Hand over the exact attempt/path/donor authority, the actual commands/exit and the limit of the check. Keep the historical results; do not repeat the training for the sake of obtaining a missing file. For this repair use a separate reader by [157](../../fixes-based-on-experiments/codex-157-postq003-executor-context-repair-2026-11-04.md): the former save tests first train in constructor/fixture and are not a Train0 readback. The creation of a narrow technical test, the build, discovery and launch are part of the assigned repair by 46; the absence of a ready reader does not permit PRIMARY. Keep the training algorithm; escalate the missing original with exactpath/OID; do not create a similar S1.
<!-- POSTQ003-2026-11-03:END -->


<a id="current-executor-task"></a>
## The current task for the executor, 3 November 2026

**What is checked: The continuation of SFT.** Until a separate direct assignment of execution: an analysis of the saved data and documentation. Do not repeat the already recorded PRIMARY or alias; look at the current state by the ID in the index. [The index of experiments](00-execution-index.md) determines the queue; this correction does not add new work. The historical prompts below are not an alternative launch assignment.

**Good example:** One checkpoint, the actual moments/step and the parameters of each arm are linked with its next updates; the correct answers are compared before the intervention and after.

**Bad example and the expected reaction:** The parameters are restored, but the moments are zero anew, or the number of optimizer calls is presented as the number of learned answers. Separate the restoration, the effective updates and the subject result.

**The text of the task to hand over:**

> Work by the full card `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P12-optimizer-boundaries.md`, its data passport and this current section. Before the task, read again in full local/canonical AGENTS, CLAUDE and the skill stack from [contract 120, §1](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md#1-a-fresh-full-reading-before-a-new-audit-or-task); for acceptance also test-integrity, test-failure-triage and bug-to-tests. Apply [contract 44, §10–12](../codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md#10-one-current-entry-instead-of-several-contradictory-assignments): independent expectation → actual working path → overall outcome. Use the own good/bad examples above, do not extend the panel with foreign fixtures. On a failure keep input/expected/actual and the version; separate a regression, a wrong expectation, the meter and the infrastructure. Do not change gold/tolerance and do not hide missing/unknown for the sake of PASS. Give the measures before/after, accuracy and regressions separately in Russian. A documentary order does not permit code, builds, tests, Train/Execute. A future allowed check uses only the host/command/budget assigned in the passport; in the assigned technical repair a separate checking test/host, build, discovery, launch and a justified adaptation according to contract 46 are permitted. Before choosing the filter read constructor/setup/fixtures: they may train the model. Hand a new scientific factor, data, budget or a disputed contract to the author; the historical PRIMARY does not replace the technical repair entry. On an allowed launch wait for the original handle per contract 31 without relaunch. Execute a direct STOP/NEXT immediately; do not continue the earlier work for the sake of presentation. Any measured useful effect is kept by its own measure and domain, with the price next to it; the admission of a transfer is evaluated separately.

The basis of the strengthening: [audit 138](../../fixes-based-on-experiments/codex-138-post117-transfer-and-experiment-audit-2026-11-03.md) and [analysis of the executor's context](../../fixes-based-on-experiments/evidence/2026-11-03-post117-executor-context-review.md). For related cards this is a prevention of the same class of error, not a claim that their results were checked anew. The original results, sets, budgets and commands are kept below.


<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit LEARN/STATE:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**The original address from the passport:** `04.TrainingLoop/Schedulers/CosineWithWarmup.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST101-AUDIT-2026-11-02:START -->
## The current clarification of the acceptance — 2 November 2026

**The named check `P12-ENDPOINT-NOT-STEP-CAUSALITY`.** Basis: [audit 117](../../fixes-based-on-experiments/117-post101-transfer-and-experiment-audit-2026-11-02.md) and [plan 118](../../fixes-based-on-experiments/118-post101-addressed-repair-plan-2026-11-02.md), core `3194310941c428ef9a5e643c4dc9d7ad7d15447e`.

**WRONG — the error that must be excluded.** The mean |w_end−w_start|/updates measures the mean size of a step and proves a suppression by the second moment.

**CORRECT — the valid contract.** This is an endpoint displacement rate. Separate the cause from the observation; the moments and the signs of the gradient cannot be restored from two final weights.

**Addressed acceptance.** An arithmetic control of the steps +1, −1 gives endpoint-rate0 at a mean absolute step of 1. Keep the old numeric observation; lower the causality to a hypothesis without a new optimizer run.

This clarification limits the conclusion and sets the check of the named boundary. It does not launch PRIMARY, does not raise the dose, does not rewrite the saved raw and does not permit a repeat of Train for the sake of the report. The execution and NEXT are taken from [the index](00-execution-index.md); the ordinary product consumer and the experimental host are qualified separately.
<!-- POST101-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-hardening-2026-10-30:P12 -->
## Acceptance after the audit of 30 October 2026

This block clarifies the valid requirements according to [the general contract 39](../39-transfer-evidence-contract-2026-10-30.md) and has priority over the diverging promises below. The former DESIGNED / SHALL_IMPLEMENT are kept as the history of the design on the date stated there.

**Current status.** The current Trainer already corrects the first warmup update and validates LR before the forward. The old description «A: the present GetLr(0)=0 and fail» is kept only as a historical ablation, not as a fact of the current consumer.

The basis of the current remark: [the checked source](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/04.TrainingLoop/Trainer.cs).

### Check P12-FIRST-STEP-AND-ATOMIC-REFUSAL

**Where to check:** Trainer.TrainSupervisedNextTokenStep → CosineWithWarmup → optimizer.

**Requirement:** Only the zero supervised step with warmup gets the permitted schedule step1; steps 1+ keep the former schedule. An invalid LR is rejected before any model/optimizer mutation.

**WRONG:** Repair the first step by a common shift of the whole curve, or compare the memory only after the restoration and hide the side changes of the refusal.

**CORRECT:** Take weights/moments/step/RNG/scheduler directly before/after; the literal LR progression is checked separately from the weight delta.

**Positive acceptance:** The first warmup lesson reaches the permitted weights; the subsequent LRs correspond to the assigned sequence.

**Negative acceptance:** A NaN/Inf/nonpositive LR does not spend forward/backward and does not change the state; switching off the gradient is not masked by the optimizer history.

The block assigns criteria of acceptance. It does not assign a new Train and does not change the scientific NEXT; the already paid receipt and its original data are kept.
<!-- END audit-hardening-2026-10-30:P12 -->


**RESULT_RECORDED `f44195d55ea681eeaf3e215e4d13293f0207fe2a`; 28.10.2026.** Direct SFT Warmup4: A did Forward/Backward, then refused at LR0 before AdamW; B changes only step0 and did 4 updates. Both branches restore the AdamW moments/step400; a separate scheduler starts from 0. The checked LR sequence of B: [0.00025;0.00025;0.0005;0.00075], not a global step+1. The answers 2/4 are kept; E1 P(gold) deteriorated by 0.276359%. In total 37 model Forward/5 Backward/4 updates/16 greedy Sample. IncrementalTrainingSession already sets Warmup0; do not declare the whole continuous learning broken. There is no full S1 snapshot. [Audit 87](../../fixes-based-on-experiments/87-gradient-warmup-transfer-audit-2026-10-28.md), [plan 88](../../fixes-based-on-experiments/88-gradient-warmup-transfer-repair-plan-2026-10-28.md). The recommendation of the report about a shift of all steps is broader than the measured correction; a repeat of PRIMARY is not assigned.

<!-- BEGIN PRIMARY-2026-10-27:P12 -->
## P12-PRIMARY-01 — a zero first LR and the actual refusal of SFT

**Historical passport of PRIMARY of 27.10.2026; the execution is already RESULT_RECORDED above.** One subcase P12.1 is assigned in the domain C#: sign SFT. This filled passport replaces the old prohibitions below «reference / does not assign a launch / OUT_OF_LEARNING_SCOPE / return the fields to the author» only for this PRIMARY. The other variants and the historical results are kept. The development and launch of a new host require a separate order to execute the program; the document does not issue such a permission.

**The native path and one factor.** `04.TrainingLoop/Schedulers/CosineWithWarmup.cs::GetLr` → `Trainer.TrainSupervisedNextTokenStep`. A fresh schedule epoch0, warmup4, total8, maxLR.001, minLR.0001. A: the present GetLr(0)=0 and a native fail-closed; B changes only step 0 to maxLR/4=.00025; steps 1+ are the former ones. Do NOT switch off the native prohibition LR≤0.

**TRAIN / EXAM / independent gold.** TRAIN: T1 `C# result sign: 9-4 =`→`+` (rejected `-`), T2 `C# result sign: 4-9 =`→`-` (rejected `+`), exactly the bytes of the donor `data.source.jsonl`; framing prompt+response without an invented LF, SFT loss over the full sequence; the response positions refer only to the readout. EXAM: E1 `C# result sign: 8-3 =`→`+`, E2 `C# result sign: 3-8 =`→`-`; T1/T2 separately as retention, not heldout. Gold is the literal sign of the result of an ordinary integer difference. The readout is the own `TextGenerator.GenerateDetailed`, maxNewTokens 1, temperature 0, topK 0, topP 1, verified EOS=null; next to it logP(+),logP(-) on the same prompt, without passing gold into the generation.

**Model, tokenizer, start and restoration.** The common S0 is `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`: `bundle.json`, `S0.weights.bin`, `S0.optimizer.bin`, `S0.rng.json`, `tokenizer.json`, `data.material.json`. H64: vocab 256/context 64/hidden 64/1 layer/Q4/KV2/FF176; q/v LoRA rank 4 alpha 8 dropout 0. Weights SHA256 `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`, optimizer step 400; the other identities are exactly the bundle. Restore the separate policies A/B, the optimizer moments/step and RNG; the reference is a separate immutable copy of the original S0. The saved preparation proves only the acquired T1, not T2 and not generalization. For a new change a new experimental permission for H is issued; the old claim/authority is not reused. The regular DPO on the checked slice: exact response-sum, beta .1, LR1e-5, AdamW .9/.95/1e-8, DefaultWeightDecay=.01; StepVector does not perform clipping; only q/v adapters. The former decay 0 / clip 1 were an error of the common passport discovered in P04/P05; [the correction of the contract](../../fixes-based-on-experiments/80-followup-repair-plan-2026-10-27.md) does not change the executed experiments. The separately assigned settings of SFT and of ablations are kept; if exactly decay/clipping are the factor, apply their own passport, not this default. For PRIMARY SFT: warmup4/total8/maxLR.001/minLR.0001, weight1, decay0, q/v LoRA; the imported AdamW moments/step400, a new scheduler counter0. Reader BPE: P1201/src/byte-identity-tokenizer.json; the donor tokenizer.json describes the identity; do not substitute it as a Load-compatible BPE.

**The finite budget and consumer.** A one attempt T1, expectedly 0optimizer updates after a refusal; B4 SFT T1, T2, T1, T2. At most 5training forward/backward and 4optimizer updates; Do not continue A by calls of step 1 bypassing the refusal. On S0 and on the final state of each arm exactly 4 generation and 4 conditional-forward for T1,T2,E1,E2: in total 16 generation of 1 token each and 16 scoring forward. Before/after record the keyed parameters, the optimizer moments/step, RNG, reference hash, TRAIN loss and EXAM/retention, wall/CPU/peak RAM, actual token presentations. The full model Forward budget: 5 training+16 generation-prefill+16 scoring=37. The tolerance of numerical equality: max abs1e-5 and relative1e-4 outside |oracle|<1e-6; the independent finite-difference control has its own tolerance below. Deadline: build≤600s, runtime≤1200s, total≤1800s; reaching the limit is a terminal partial, without raising the dose.

**Control, oracle and benefit.** Keep params/moments/step/RNG and the scheduler counter directly before/after the failure of A; do not restore silently before the comparison. The subsequent LRs of B .00025, .0005, .00075; a reference is not needed for SFT. The oracle is the exact refusal of A, the full preservation of the state and the change of the permitted weights of B; do not call a step with LR0 an absence of backward. Costs and the retained T1 next to it. A useful measured improvement of any assigned axis is a success of this axis with the deteriorations next to it; a growth of accuracy is not obligatory. Do not count 0→0 as a confirmation of training/retention, an absence of observation as zero, or a change of the scorer as an improvement of the model.

**The assigned implementation of the experiment.** A common new SFT host with two explicit schedule implementations; only B GetLr step 0, neither clipping nor rollback at the same time. Only the future `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/Experiment.csproj`, `Program.cs`, narrow native adapters under `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/src/` and `Run-Experiment.ps1`; do not change the production source/tests. The original snapshot for this design is `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; pin the actual source hashes and the A/B patch before the first model call. The historical A, if stated, is an explicit experimental ablation on common dependencies, not a substitution of the current code by an old application.

**H / R / entry / receipt.** H=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201`; R=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001`; entry=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/Run-Experiment.ps1`. All three runtime files are SHALL_IMPLEMENT; an existing build/readiness of the command is not claimed. The script first creates an exclusive claim, checks the existing terminal receipt, then builds its Release host, restores the assigned state, executes exactly this bounded A/B/control program, saves the raw/state identities and returns a terminal exit code. The command after the implementation:

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/Run-Experiment.ps1"
```

**Status of the result.** The historical record of the design stage: «For this new PRIMARY no result was obtained in this documentary pass». Now the result is recorded in its own Q row of the index; this is not a command to repeat PRIMARY and not a confirmation of the fitness of each saved file. The absence of a commit does not prove the absence of someone else's/alias run; before the execution compare the receipt by this ID and the assigned H; do not re-issue the paid attempt. The contract of execution and reporting is [34-P-experiment-execution-contract](../34-P-experiment-execution-contract.md): the executor's model by default, a Russian report in R, STOP/NEXT, waiting for the same handle, without autonomous retries/a new run ID. Minimum raw: before/arms/after/metrics/status and report.md; actual calls, state/optimizer/RNG or an explicit «not applicable», gold separately from the consumer.
<!-- END PRIMARY-2026-10-27:P12 -->

---


<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](../31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Do not end a turn on waiting and do not invent work.** ISSUED/WAITING → a regular blocking/event wait of the original handle → terminal/exit → reading of the assigned raw → report. A final "I am waiting for a notification / I will report later" before the result is forbidden; a promise of auto-notification does not prove a resumption. Do not create a background waiter/monitor/watchdog, polling loops, progress events every N steps, summary scripts, manifests or other work "while we wait"; do not launch agents or the next card. Ordinary waiting does not require filling the pause with work. Observe the provider no-poll/no-sleep. Check the real wait/continuation in the catalogue before launch; if it is absent, prove a concrete blocker, keep the handle and INCOMPLETE, without an invented API or relaunch. STOP/NEXT from Luba are immediate. The full order and the exceptions: [contract 31](../31-tool-discovery-and-wait.md).

**Without actual training the task is not done.** For each new experimental program, including diagnostic/reader/restore, an assigned real training section is mandatory: the original file/method, learner→changed state→ordinary consumer, the exact TRAIN/EXAM, before/after and a finite budget. A saved trained S0 is a start, but does not replace this section. For retention/restore the skill is checked before the intervention; for acquisition a cold start with the acquisition of behaviour is admissible. Zero updates are admissible for a separate control arm or a reader after a common Train, but not for the whole new program. Unit/BPE really train memory/rules; neural updates=0 for them does not mean an absence of native Train. Updates, loss, hash and a random correct token by themselves do not prove a skill; 0→0 is not a training result, partial tokens are not declared a whole answer. Keep the historical training-less receipt; its repeat gets a separate assigned recipe by the original and a new output, and is not counted as a completed new experiment. Do not repeat an already performed training section of this same attempt for the sake of a counter after a failure of the report; continue its saved stages. A separate unit check of a ready receipt is not a new training experiment. The full coverage of the cards and the addressed recipes: [37](../37-full-catalogue-learning-coverage.md).

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](../30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
**The data composition limits the conclusion.** Before the launch the author sets the exact TRAIN/EXAM/CONTROL, the coverage of classes, the roles of negative examples, the families/overlaps and a concrete control of the constant answer. A one-class TRAIN and a gain on its only label do not prove the distinction of routes; updates/confidence do not replace this control. Different experiments do not establish the cause of a regression of the data composition. Measure any outcome, do not prescribe a deterioration; the executor does not change the set and the budget by itself. The full mandatory rule: [data composition and the admissible conclusion](../32-training-set-and-inference-contract.md).

**A kept training result is used without a repeated choice.** In an already allowed phase of execution suitable kept weights/a trained state have priority: restore them and continue the assigned experiment, without asking "A: use the result or B: train anew". A late error of a check, of a serialization or of a report by itself is not a ground to repeat Train. First read the actual receipts and establish whether the recovery/arms are not already performed; do not reissue the work that took place. Check only the compatibility and the training qualification necessary for the next step, using the available data; obtain the missing readings only by an explicitly limited recovery recipe, without optimizer updates and without a pretended restoration of the missing moments/RNG. If the fitness is proven, choose reuse automatically. If the necessary state is objectively absent, name the concrete technical gap; do not propose a repeated training "for purity", do not ask the user to remove a guard and do not pass off the size of a file/a drop of loss as a proof of a learned skill. The current document phase does not allow launches.

**The implementation does not cancel the contract.** "The code does not read RNG/optimizer/the check" means a deviation, not a permission to ignore it. Before the next model call correct the implementation in the already allowed scope or apply only the compatible restoration mode explicitly assigned in the card; do not invent an exception, do not ask to remove the guard and do not carry the weights-only DPO exception over to SFT continuation.

<!-- END mandatory-learning-and-recovery-2026-10-21 -->

**A mandatory refinement of the launch and the conclusions (new journal of 20.10).** First write/close the script and the inputs fully, then one sequential launch; do not launch at the same time as writing. Before build/Train check the existing result and an early protection against a repeat. A late FileMode.CreateNew after training protects the file, not the budget. With a timeout/unknown outcome observe the same process/session ID; a new copy, a deletion of partial/raw/claim or a third folder are forbidden. An existing JSON and an empty log do not prove a successful exit or a single launch. Equal first losses do not prove the identity of states; 4 steps/full-sequence/frozen head stay separate hypotheses. This rule enters each prompt below; the current documentary session does not launch runtime. [Details](../00-execution-policy-2026-10-20.md).

**Addition on the new conflicts (20.10).** This is the original family of hypotheses, not a separate runtime work order. Before the hand-over to the executor, the author of the concrete recipe assigns an observable positive training signal; identical 0→0, recorded weights or a saving do not prove mastering of the task. In an isolated experiment throw/try-catch/void and a minimal host are admissible, without remaking into product OperationResult/comments on each line. The session model by default is kept. On an ordinary completion of a successful assigned experiment, a Russian report and one short record of the candidate in [required-changes.md](../../required-changes.md) are mandatory; a separate order for registration, product tests/CI/Git or manual checksums are not needed. An immediate transition/stop has priority. Fixed-order time/CPU/process peak are observations without established causality. Details: [the valid rule](../00-execution-policy-2026-10-20.md); these restrictions are mandatory for each prompt below.

**Resolution of conflicts from the last audit (20.10).** The old ban on copies in `81-validation-program.md` does not apply: only the assigned A/B copy is used; product/tests/CI do not change. The restriction "do not change protected" in the helper's report related to its own order and does not cancel Luba's direct order to correct the cards. `NOT_RUN` means the absence of a result of this version, not a ban; a late card does not change the protocol of an already saved experiment and does not assign a repeat. Any useful measured improvement is a success by metric/domain, without the threshold 5% and the requirement of a growth of accuracy; incomparable costs are not attributed to the factor. Linked preparation, restore and reading of the learned state are admissible with an exact source→state→consumer; an unrelated scorer example does not assign an experiment. Instead of the missing 84 link: [the register of sources](../01-full-source-registry.md) and [the coverage map](../2026-10-19-small-learning-probes/06-findings-map.md); the next work is set by [the index](00-execution-index.md). The assigned data, domain, host and commands must not be replaced by an independent search for another experiment.

**Place in the catalogue:** a reference card. The order of the small launches and the exact recipes are in [the single index](00-execution-index.md); the number P is not the number of a launch.

## Immediate completion on Luba's instruction

**Mandatory for each subcase and each prompt to the executor of this card.** Luba's direct current instruction has priority over the requirements below to complete the report, the review or the whole cycle.

- **"Finish this experiment and go to the next one" means an immediate transition to the already assigned next task in the permitted phase.** It is forbidden first to finish writing the past report, register, passport or commands; to compute hashes; to check Git, the publication, skills or results; to perform one more review, a repeated launch or "the last useful check". It is forbidden to declare completion four times and continue the former work.
- If the next task is already named, do not choose another one and do not traverse the catalogue in search of a more ready one. If "next" is said or an ordinal number is named, take it from the single index `cards/00-execution-index.md`; do not look for N-KU-02 by analogy with N-KU-01 and do not ask a question about the choice. After the end of the assigned queue, report this briefly without resuming the past experiment. An assignment to edit cards or to describe an experiment does not by itself permit launching training.
- **"Stop everything" means stopping the work completely.** For one's own still running process only the necessary stopping action is admissible. Do not substitute a stop of the whole program for a transition command; do not substitute the next launch for a full stop command.
- Leave unfinished files and already written data as they are. Their presence does not permit continuing against the instruction. Do not delete raw/receipts and do not arrange a closing check; a short status is given only on already known facts, without new tools.
- The executor of an experiment does not take on the correction of cards: this is a separate assignment of the documentation session. Stopping one executor does not cancel a separate assignment of another session unless Luba stopped it too.

## How to execute this experiment: resolving conflicts of instructions

## The ready format of the report and the skills: without searching for a sample

**When the formatting is finished.** One Russian report.md by this frame is enough: up to 350 words of explanations plus a table of the actual metrics/answers and links to raw. At an ordinary completion of a useful measured experiment it is mandatory to add or refine one entry of up to 120 words in ../../required-changes.md with a link to the report; a separate assignment is not required. Do not perform the formatting after a command to immediately move on or stop. Read what was written once, fix only a factual error, a broken link or the encoding. Do not do cycles of stylistic improvement, Mermaid/SVG/render, Git research or a new check of the algorithm. Do not compute and do not reconcile a hash for the sake of the report. Leave the already existing technical receipts as they are; after an edit of the text the phrase «уточнён отчёт, данные и опыт не менялись» (the report was refined, the data and the experiment did not change) is enough. Do not delete old raw or receipts for the sake of simplifying the report. Record the state «независимый review не выполнен» (an independent review was not performed) honestly; it does not require looking for another model or keeping the formatting open. After these files the formatting task is completed; the next work is only the already assigned next experiment, without a new search for a format.

**The language is Russian. The format is ordinary Markdown.** The final file is `report.md` in the exact results directory of the chosen subcase named in this card; the original JSON/logs remain next to it. Do not look for other reports, a new register or a template. Before each new audit/task freshly and fully read the governance and the whole main/role stack of contract 120 from the entry block of this card; the old five skills are not a full list. Inside the same task the report/readback/wait do not require repeating the already performed full reading. Historical commands of the skills do not extend the current phase, model, data or budget.

Copy the following skeleton and fill it only with actual data. Write empty measurements as "not measured", a failure as "stage not completed", not as 0.

```markdown
# <ID>: <what changed in training, in simple words>
Domain: <subject topic>. Executor: <actual model and mode>.
Reviewer: <actual model or "was not performed">.
execution_status: <NOT_STARTED / PARTIAL / COMPLETED / FAILED / OUTCOME_UNKNOWN>.
learning_validity: <VALID_FOR_NAMED_UNIT / INVALID_NO_TRAINING / INVALID_ZERO_TO_ZERO / INVALID_UNQUALIFIED_BEFORE / INVALID_INCOMPLETE_COMPARISON / NOT_EVALUATED / UNKNOWN>; unit and raw before/after: <exactly>.
hypothesis_status: <OPEN / SUPPORTED_FOR_NAMED_METRIC / NOT_SUPPORTED_IN_VALID_COMPARISON>; invalid always leaves OPEN.
Sources: <passport, raw, commands>; completed updates separately from a saving error, unknown counts=null, an arm left undone is not measured.

## What was changed
<One factor, the source file/method, where the lesson writes the skill and who reads it.
A is the original code, B is a concrete edit of the experimental copy only.>
## What it was checked on
<Exact TRAIN/EXAM or a link to the saved data; the initial state; real calls/presentations.
The planned and the actual budget separately; list the extra operations.>
## What came out
| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| <accuracy/errors/state> | | | | | |
<The cost of the real training transition: A = …, B = …, B−A = ….
Time, CPU, allocated bytes, retained heap, RSS/peak are separate rows.
Model layers, levels Unit/Flow and preparation effort: values or not measured.
For a short panel give each actual answer and gold.>
## The gains and the deteriorations
<Any useful measured improvement is a success on this axis and domain;
an accuracy growth is not mandatory. All deteriorations next to it. An expectation is not a result.>
## The limit of the conclusion and the candidate of a change
<What the measurement proves and what it did not measure. Do not explain noise/JIT without a control.
The exact source method and the proposed diff for Luba's decision; the main code
is not changed automatically. No new launches for the sake of writing the report.>
```

**Good:** "For the same training transition A=12 MB, B=9 MB were allocated; the answers are identical. The gain in allocations is 3 MB. The peak of the process grew by 1 MB. One launch; the cause of the wall-time difference is not established". The numbers here are only a sample of the form, not a result.
**Terms and the limit of editing.** First a simple Russian name, then the exact ID/API in brackets; the status in words, the machine code next to it in backticks. Do not build Mermaid, a simulation of branches or a repeated computation of the algorithm for the sake of the report. Use the already recorded answers and counters. "Did not propose an extra cycle" does not mean "all the advice is correct"; "costs are not measured/noisy" does not mean "without additional costs". A push check, a traversal of the history and a restart of the model are not part of writing the report.
**Bad:** "All tests are green, training is fixed"; "accuracy did not grow, so the memory saving does not count"; "the memory became 9 MB" without stating what was measured.


**A relaxation for experimental code is Luba's direct refinement.** A small experimental host may use `throw`, `try/catch`, `void`, simple DTOs and its own log format. Do not rework the API of the copied algorithm for the sake of the product `OperationResult`, mandatory comments, the full code-slice workflow or the publication requirements. For an error it is enough to keep its text, the stage, the actual counters and a non-zero exit code; do not turn a failure into zero accuracy and do not swallow it. This relaxation refers to the shell of the experiment; it does not permit changing the data, the factor, the budget or the studied algorithm between A/B. The full product requirements apply later if Luba assigns the transfer of the result.

**Luba's direct refinement, 20.10.2026:** first check the change on an experimental copy of the same code and pass the results to the user; the transfer into the main code happens only by her separate decision. An assignment to design means an edit of the card; a direct assignment to launch means the execution of the experiment in the order below.

1. Execute the assigned subcase and subject topic by the concrete passport below. The lessons, EXAM, the initial state, one factor, the budget, the exact paths, dependencies and commands are set by the author of the card; the executor only materializes the given data and recipe. The executor is not assigned to choose another host, look for inputs, invent a correction or resolve a conflict of rules. There is no general `PENDING` and no repeated personal permission for each ID/SHA. If the available technical recipe is not filled in yet, this is `PREPARABLE`, an addressed shortcoming of the author of the card, not a ban on training and not a question for a new permission from Luba.

**After the completion of the two arms.** A continuation from a saved snapshot does not permit operations the user did not assign: additional warmup, equivalence, cosine, B→A or reviewer rerun. Record the already performed extra calls separately and do not perform the remaining unauthorized additions. Do not traverse the worktree, do not explore `.claire`/`.clone`, do not repair someone else's terminals, skills or agent memory for the sake of the hygiene of the experiment. An editorial edit of report.md does not require a new A/B or a hash computation: keep the old receipts, add one phrase "the text was refined, the data and the experiment did not change". Do not create new tables of checksums for the sake of the report. For the reviewer use the default model available in the session; another worker means an independent check, a self-check does not. Do not link the saving of results with a permission for commit/push or a transfer into the product.
2. This P card keeps the original variants, but does not assign a project, domain or launch by the template <ID>. The only source of the assignment is the concrete row of [the index](00-execution-index.md) and its executor card: the full path of the A/B copy, the host, the inputs, the Student, the commands and the output are assigned there. Do not look for and do not choose another project. If there is no such recipe yet for the requested subcase, this is documentary work of the author of the card, not an order to the executor to invent a host; in the permitted program move to the assigned «Next». The executor's model is the model of its session by default without override; do not confuse it with the trained Student.
3. A is the original implementation, B is its copy with one change. Keep the original commit, paths/methods, the hash of the copied files and the A/B diff. Common dependencies and initial states are identical; the actual learner is executed in the experimental project. Do not replace its computation with an expected answer or a manual imitation. The links below to the original are the origin of the code and the future address of the transfer, not a permission to edit production.
4. Perform identical lessons and control tasks before/after in A and B. For a section dependent on training a common saved trained state is admissible. Build only the exact host from the passport, then call its DLL by the command given there; do not load the assembly through PowerShell reflection and do not launch the common dispatcher. Do not add warmup, repeats, a check of the facade or new lessons beyond the counters of the card. For a very short measurement state the noise/limit of resolution rather than introducing 20+200 runs. An A/B difference does not permit an additional order B→A, a new diagnostic directory or a repeat by the reviewer. Keep the observed difference; without a separate control do not declare JIT, the launch order or "noise" a proven cause. Keep the operations already performed beyond the budget and list them separately; do not include them silently in the main result. Do not repair product tests, do not launch the full CI, the old Main500 or another S-slice for the sake of this experiment.
5. Record the real answers, training, time, memory, effort, model layers and levels Unit/Flow; mark the unmeasured explicitly. Any useful measured improvement is a success on the indicator and domain, without a mandatory accuracy growth; state the deteriorations next to it. Report and raw outputs: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/<дата>/<ID>/` (`<дата>` is the date). Show Luba the result and the exact candidate for the transfer. Even a successful experiment does not permit changing the main code, its tests, doing commit/push or deploying the full chain of introduction.

**Which old instructions do not apply here.** `AGENTS.md`/`CLAUDE.md`, the sections `GOLDEN RULE`, `EXECUTION_INTEGRITY_PUBLICATION_GATE` and `G-route/G-loop`, describe the product cycle; they do not turn this experiment into an introduction, a mandatory push or an endless next slice. `.kiro/skills/xiigen-code-slice/SKILL.md` sends to `.kiro/xiigen-slices/00-START.md` and someone else's active brief: do not use this transition for this card. The requirements below to change the original, to forbid an exact experimental copy or to wait for a personal admission of each version are replaced by this direct refinement of the user. Do not edit AGENTS, CLAUDE, skills and steering within the card.

**Skills and roles.** Before a new assignment read freshly and fully the main stack of [contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md#1-a-fresh-full-reading-before-a-new-audit-or-task) and the additional skills of the role from [40](../40-effective-executor-context-2026-11-02.md); the section "The ready format of the report and the skills" sets the format, and not a shortened list of reading. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct clarification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. The reviewer reads the sources, the diff and the saved raw/receipts. Independence means a separate reviewer, not another model; call a self-check just that. No repeated Train/Predict or warm-ups for the sake of the review. After compaction restore the passport, the stage and the actual counts; the summary is not a new assignment.

**The parallel session improving the cards.** By Luba's direct division of the work, another session reads the reasoning of the executor and edits only the cards: it does not change the code, data, weights or runtime and does not launch experiments. Therefore its documentation edits and a new HEAD with such edits do not create a conflict for launching a ready experiment. The executor works by the fixed passport; the documentation session does not require a stop, a repeated personal admission or a new traversal of AGENTS/skills. A real overlap is possible only with actual work on the same executable files or state; it must not be assumed from one Markdown edit.

**Keeping experiments is Luba's direct rule.** New experimental files and results may be added; old experiments, sources, results and build directories `bin/obj` must not be deleted, moved or overwritten. General cleanup instructions do not permit this. A match of the path with an already started experiment does not permit recreating it: continue its fixed version, if exactly it is assigned, keeping the results already obtained. A new edition of the card does not mean a second launch or an automatic migration of the current experiment. In the documentation session only the cards may be changed.

**A version without endless rereading.** Read the actual bytes of the chosen card, the sources and the applied skills once and record their hashes in the passport. A change of HEAD because of someone else's documents does not require a repeated traversal of all AGENTS/skills and does not change the already fixed conditions of the experiment. If the used mechanism itself or its inputs changed before the launch, compare exactly this change and fix the agreed version. Do not count the hash of old bytes as the hash of the current file. Do not roll back someone else's edits; do not overwrite results.

**A mandatory addition to each prompt of the executor in this card:** "Work on an exact experimental copy of the original mechanism in the order above. Do not change the main code and the product tests; after the measurements pass the results and the proposed transfer to Luba. Do not launch the product cycle and do not reassign models on your own".


## Original variants for the author — not an executor passport

This is a historical card of variants, **not a ready executor passport**. The requested executor and reviewer: **the model of the current session by default**, sequentially, not more than one active worker; the actual assignment is recorded at the execution. A separate personal approval of each card was cancelled by the user's instruction of 20.10.2026. Student/Unit is not equal to the executor's model: the exact name, configuration and initial state are assigned by the author of the concrete recipe for one subcase and subject profile. The executor does not choose the Student from the reference.

**The original assignment and restrictions, verbatim (originally in Russian):**

«Ok, please review the latest updates of the helpers and build experiments from them, as simple and small as possible, for each domain. The task is to speed up the checking process and to narrow the learning mechanism down to very simple small examples, so as to check that the indicators improve quite quickly. The reporting must be in human language, but must show exactly which part of the learning mechanism we change and how we will test.»

«Were the experiments not built by the formula: what was — a run over a small set, a change as the experiment, a measurement of how it became with the same set?»

«well, if so, then I do not have much choice: you must put the original prompt, the skills, the initial data, the model name and the expected result into the body of the experiment, and I will have to check you before the work starts.»

«One must not substitute the user's task - measure changes in the training process - if what is measured takes no part in the training process at all - it is not a valid experiment! It is not valid to spend tokens on it! Especially when the user forbade it!»

The user's criterion: any actually measured useful gain in the process of real training is a success on the indicator and domain; a growth of accuracy is not required. All other changes and losses next to it. A separate serving/report/cold control does not become a training experiment because of formal lessons. For a change of the training itself, both arms really learn and A0/A1/B0/B1 are recorded. For the restoration or the use of its result, a common provably trained state and a comparison of the dependent section before/after one edit are admissible; the code of this link and the way of correction are mandatory. The existing acquisition/no-update controls are not renamed into new training.

**Data and the expected result:** the concrete original rows, TRAIN/EXAM and gold are below in the chosen `Dxx — check profile` and `Pxx.n — independent comparison`. They do not automatically form one common launch. Before handing over the executor card, the author fixes in its body one Pxx.n, one Dxx, the exact lessons/exam/prompt/rubric, the native writer/update/reader, the admissible files, the budget and the expected distinguishing observations. If the data in the profile are described only by a condition, this is **NEEDS_INPUT**, not a permission for the executor to invent them during the experiment.

**Unfilled fields:** `selected_subcase`, `selected_domain_profile`, the exact initial data/state/model/config/tokenizer/reference/optimizer/RNG bytes and the applicable SHA256, the actual native caller/command, one permitted mutation, output/RunId, the final counts/cost bound and a link to the valid order of the user. For the Unit path the neural fields are explicitly N/A with a reason, not invented weights. The common source below does not fill these fields automatically. As long as the author has not assigned a subcase and a full recipe, this is a reference of variants. The author closes the listed original fields before the hand-over of the assignment; the executor records only the actual observations of the assigned execution. A concrete unavailable dependency is recorded exactly, without searching for another experiment. The phase is determined by the user's last order, not by the date of the card.

**Skills inside the body:** the following hashes and addressed requirements are reused from the checked passport 04/18; this is not a claim of a new full reading of eight files for each P card.

| Skill, SHA256 and range of the previously read text | Applied requirement |
|---|---|
| [architect-behavior-classifier-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md), `ffc5a9419be4ab42b5c1e80a3680aebbfca002ffa5f4941cdd47c7b0a6a541e3`, 281–295 | «human clarity, readable architecture» — name the real learner and the boundary of the proof |
| [planning-session-startup-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/planning-session-startup-SKILL.md), `10a5232a6d8a6539ce7c27c0b4c53cc3558be03de9ac216f7d083bbd47b940ae`, 1615–1636 | «Who executes the work and what is in scope?» — the roles, the allowed files and the current phase are written before the launch |
| [plan-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-review-SKILL.md), `1cd19e54daf995b47b2f9c7babcf710d0be5101060cf10b53e2636653ceac76e`, 2115–2143 | «exact source/prompt/file lookup presented as generalization» — do not pass off a lookup or a coincidence of a training input as a new answer of the Student |
| [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), `1b32d8a121fad463cdde6532cb86baa52974b6560f8a20b545f163b65e992a52`, 762–786 | «review must first verify the work-order boundary» — a check of the source does not extend the assignment to an implementation |
| [output-readability-gate-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/output-readability-gate-SKILL.md), `493e15347e7e28ad7780ad4aee088271107c64b403deb396db256846bd660a2d`, 197–218 | "What was expected and what was actually checked" — the expected and the actual fields are separate |
| [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), `a08e8f79995929fafa80f32c858329ffeb11a9080caa7b89b63fe50c4a5f6a7f`, 1–55 | «distinguish the learning subject (domain), the specific task and direction»: the learning subject is taken from the chosen D profile; the mechanism is stated separately |
| [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md), `39c3e64aa78733f542be3db562c0845d8c6e47ebe11b32127baa4fd4ca49d4eb`, 5–22 | "A domain is the subject topic on which a unit is trained." — do not call an optimizer or a hash a subject domain |
| [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), `e96526474e658664d1594dd3d72a7a0fa87c006c045eeb498774bb3c2d475409`, 1–95 | «A patch targets exactly one bottleneck per cycle.» — one chosen factor; a change of the whole pipeline does not localize the cause |

**The visible order before execution:** execute only the concrete subcase of the assigned row of [the single index](00-execution-index.md), with a recipe filled in advance by the author: subject, Student, initial state, data, host, command and budget. The executor's model is its current one by default without override. The executor does not choose another subcase and does not investigate how to fill the gaps; the author closes them before the hand-over of the assignment. Do not automatically launch the historical budgets and the whole set of subcases. In the absence of a proven training link the author refines source→state→consumer and does not assign a check entirely outside training. Do not invent additional lessons for a formal admission.

**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of the meter is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

18 October 2026. **READ_ONLY_RESEARCH; a design, not executed.**

## Mechanism and common control

**Recipient of the change:** Optimizer/schedule and the SFT trainer of a concrete source. LR0, a finite norm and a partial-state refusal are separate causes; it is forbidden to repair all of them by one branch and attribute the result to one factor.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P12.1 — Learning rate warm-up zero

A: the actual warmup schedule at step 0, B: a nonzero first LR chosen in advance with the same subsequent schedule. Log the LR, the optimizer updates and the delta; a zero LR does not mean the absence of a call of backward.

<a id="s-2"></a>
### P12.2 — Clipping overflow float norm

A: the norm in float32, B: a stable computation norm/clip with the same finite gradients. Large finite numbers, overflow and the ordinary range are separate inputs. Compare the rejection/clip coefficient, the finite state and the update.

<a id="s-3"></a>
### P12.3 — An SFT partial state and a refusal before an update

One invalid sample inside an SFT batch: A: a partial mutation before the error, B: validate-before-mutation of only this batch. State/optimizer snapshot equality and resumability. Do not turn a correct refusal into accelerated training.

<a id="s-4"></a>
### P12.4 — One non-finite gradient infects the common clip norm

A: ClipGradNorm on grad0=[NaN], grad1=[1], maxNorm1; B: a finite check of all coordinates and maxNorm before the first change of a gradient, then the same clip. Minimum: grad1 stays 1, a refusal before the optimizer; Inf is a separate input (Inf×0→NaN, finite grads→0 in A). Controls [3,4] at maxNorm5 and 1. Then the actual SFT/pretraining caller only with a safe controlled hook; the absence of a hook means component-only. params/moments/counters/checkpoint before/after the refusal, not only a finite loss; a rollback and the prevention of a mutation are different causes. Do not claim an incidence in RP01.

<a id="s-5"></a>
### P12.5 — The SFT schedule position after a new Trainer

A: two updates by one Trainer. B: after the first one the same model/optimizer state, but a new Trainer; WarmupSteps0, TotalSteps8, MaxLr>MinLr, the batch is identical. Compare LR(1) and LR(0), the allowed deltas and the ordinary outputs; the intervention is a lifecycle recreate. A separate repair B2 keeps only supervisedStep in a versioned state and does not change moments/schedule. Control: without recreate; edge: a restoration of the counter with an incompatible schedule is explicitly rejected. If the real continuation does not create a new Trainer, the native lifecycle hypothesis is CONDITIONAL, not a production regression.

<a id="s-6"></a>
### P12.6 — Pretraining: the first zero LR and the counter of updates

Separately from the SFT throw of .1: A: RunPretrainingCoreAsync with GetLr(0), WarmupSteps100; B: only a 1-based GetLr(completed+1) with the same material, seed, optimizer and budget. At the first step compare CompletedSteps, the AdamW moments/step and Δweights; A may change the moments at zero weights. The second step shows the limit of the local loss; do not declare the whole training zero. WarmupSteps0 is a control. Count the training speed by the actual parameter-changing updates and the nominal steps separately; a new schedule does not promise a quality gain.

## Direct sources

- [33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:1](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:1>) — The context of the setup; the direct causal links and the limit of each subcase are stated in 04/06. This link by itself does not confirm all subcases of the card.
- [33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:3](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:3>) — The context of the setup; the direct causal links and the limit of each subcase are stated in 04/06. This link by itself does not confirm all subcases of the card.
- [33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:15](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:15>) — The context of the setup; the direct causal links and the limit of each subcase are stated in 04/06. This link by itself does not confirm all subcases of the card.
- [33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:7](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-NONFINITE-GRAD-CLIP-CASCADE-AND-SFT-STATE-2026-10-16.md:7>) — One non-finite gradient infects the common clip norm.
- [33-NEW-AUTOGRAD-EMBEDDING-BIAS-AND-SUPERVISED-WARMUP-GAPS-2026-10-16.md:46](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-AUTOGRAD-EMBEDDING-BIAS-AND-SUPERVISED-WARMUP-GAPS-2026-10-16.md:46>) — The SFT schedule position after a new Trainer.
- [33-NEW-AUTOGRAD-EMBEDDING-BIAS-AND-SUPERVISED-WARMUP-GAPS-2026-10-16.md:42](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/33-NEW-AUTOGRAD-EMBEDDING-BIAS-AND-SUPERVISED-WARMUP-GAPS-2026-10-16.md:42>) — Pretraining: the first zero LR and the counter of updates.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d01"></a>
## D01 — check profile: C# documentation

**Topic of the training (domain):** Documentation.

**Task / language / direction:** Explanation of the behaviour of a C# method.

**Input/gold:** `int Size(string? s) => s is null ? 0 : s.Length;`: null→0, empty→0 through another branch, "ab"→2. A wrong answer mixes null and empty or invents an exception.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. The C# TextGenerator caller is described by the source. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D01):** correctly explained branches/applicable branches, full explanations, invented exceptions; the mechanical observable is the state/vector/gradient chosen above and the own output. Control/edge: renaming the method without a change of behaviour is a negative control; the needed distinguishing inputs are listed in advance; an identical number of the result does not replace the correct reason.

<a id="d03"></a>
## D03 — check profile: SQL

**Topic of the training (domain):** Programming language.

**Task / language / direction:** SQL: the meaning of the query, NULL and the composition of the result.

**Input/gold:** `LEFT JOIN orders o ON o.customer_id=c.id AND o.paid=1` keeps a customer without a paid order; moving `o.paid=1` into WHERE can remove it. A separate law: `IS NULL` differs from `= NULL`.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D03 needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D03):** the correct set of rows with multiplicity, preserved NULL/join conditions, critical losses of rows; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a customer without an order, nullable paid, duplicate orders; the SQL dialect is fixed. A permutation of aliases without a change of meaning is a negative control.

<a id="d04"></a>
## D04 — check profile: EN→RU

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→RU.

**Input/gold:** `Anna follows Boris` → «Анна следует за Борисом» (Anna follows Boris); a swapped source changes the roles. `Alice must not open the door` → «Алиса не должна открывать дверь» (Alice must not open the door): keep the prohibition.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. The EN→RU neural caller is described by the source; the memory is not connected. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D04):** preserved roles, negation, modality and entities; critical distortions; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: `may not` requires a given context; names with punctuation and an unknown name do not permit losing the negation.

<a id="d05"></a>
## D05 — check profile: RU→EN

**Topic of the training (domain):** Translation.

**Task / language / direction:** RU→EN.

**Input/gold:** «Борис не открыл окно» (Boris did not open the window) → `Boris did not open the window`; «Анна следует за Борисом» (Anna follows Boris) → `Anna follows Boris`. The source text is really Russian.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D05 needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D05):** polarity, tense, roles, numbers; false acceptance and independent translation; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: «не обязан открывать» (is not obliged to open) versus «обязан не открывать» (is obliged not to open); number 12 against 21. A permutation of whitespace is a control without a new law.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** The subject topic of the source documents is not established; in the conditional example, facts about the status of the project Cedar.

**Task / language / direction:** An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** Documents: «Проект Cedar отменён» (the project Cedar is cancelled) and «Проект Cedar утверждён» (the project Cedar is approved) have the same beginning and an opposite important tail. The query is the current status of Cedar with a date and a link to the source.

**Applicable subcases:** P12.1; P12.2; P12.3.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D09 needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D09):** claims supported by the source/all claims, the current version of the fact, critical unsupported claims, retrieval recall; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: no seeds, stale seeds, two conflicting dated documents, a short useful item after a too long one; the absence of knowledge admits a refusal.

<a id="d10"></a>
## D10 — check profile: TypeScript/Angular, conditional

**Topic of the training (domain):** Programming language.

**Task / language / direction:** TypeScript/Angular: semantics of the operators and the life cycle, a conditional profile.

**Input/gold:** `value ?? fallback` keeps 0/empty, `value || fallback` replaces them. An Angular component after destroy must not continue the effects of a subscription, if this is its declared contract.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D10 needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D10):** contract cases 0/empty/null, correctness of lifecycle and DOM effects, critical errors; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: null/undefined, late emission after destroy, identical identifier names in different scopes; the types and the framework version are fixed.

<a id="d11a"></a>
## D11a — check profile: HE→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** HE→EN, a conditional profile.

**Input/gold:** `דנה לא פתחה את הדלת` → `Dana did not open the door`; `דנה פתחה את הדלת` without not. The female referent is set by the name and the context.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D11a needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D11a):** polarity, subject, action, tense, losses of Hebrew Unicode and wrong-target-language; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown name, RTL punctuation, diacritics variants; gold is checked by a native speaker/a reliable source before the comparison.

<a id="d11b"></a>
## D11b — check profile: EN→HE, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→HE, a conditional profile.

**Input/gold:** `Dana did not open the door` → `דנה לא פתחה את הדלת`; an affirmative source gives `דנה פתחה את הדלת`. Hebrew is required, not a transliteration.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D11b needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D11b):** polarity, agreement by the given context, actual Hebrew target and Unicode integrity; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the gender/referent is given by the context; the absence of Cyrillic does not prove Hebrew. A Spanish answer is a negative control of the target language.

<a id="d12a"></a>
## D12a — check profile: ES→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** ES→EN, a conditional profile.

**Input/gold:** `Ana no abrió la puerta` → `Ana did not open the door`; `Ana abrió la puerta` is affirmative. `año` and `ano` are not normalized into one meaning.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D12a needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D12a):** polarity, past tense, subject and the meaning of the diacritics; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: diacritics, an admissible null subject with a known referent, an unfamiliar name; a Russian input is not ES→EN.

<a id="d12b"></a>
## D12b — check profile: EN→ES, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→ES, a conditional profile.

**Input/gold:** `Ana did not open the door` → `Ana no abrió la puerta`; omitting `no` changes the law. An admissible formulation with a null subject is listed in advance.

**Applicable subcases:** P12.1; P12.2; P12.3; P12.4; P12.5; P12.6.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D12b needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D12b):** polarity, tense, subject, target language, admissible grammatical variants; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a Spanish against a Hebrew target with a common source signature; exact-match does not penalize the variants allowed in advance.

<a id="d13"></a>
## D13 — check profile: Figma→HTML/CSS, conditional

**Topic of the training (domain):** Interface development: structure and layout of elements.

**Task / language / direction:** Figma→HTML/CSS: structure and layout of elements, a conditional profile.

**Input/gold:** A card with a heading above a button: desktop two columns, mobile one; the label is linked with the input, the important text is not cut. A permutation of the DOM parent changes flex/grid and the behaviour.

**Applicable subcases:** P12.1; P12.2; P12.3.

**This mechanism:** Only the specified neural/materializer/optimizer mechanism of P12 is used; a separate discrete Executor/KNN does not replace it. D13 needs the same neural API with a confirmed materializer and its own output consumer; the existence of such a route is not proven here. First compare the observable of the chosen subcase on the tokens of this contrast, then a separate subject evaluation, if it is available and permitted.

**M(D13):** DOM order, constraint/layout errors in px, accessibility of the label, overflows per viewport, visual divergences; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a long localized caption, a narrow viewport, identical colours with a different hierarchy; a text judge does not prove the rendered geometry.

## Branches not included

D14, D02, D06, D07, D08: The applicability of exactly this mechanism to these profiles is not established yet; the absence of a recipe is not a measured negative result. The same owner/schema is needed, not another component with a similar name.

<a id="промпт-и-будущие-свидетельства"></a>
## Historical text of the task and the evidence

The current text to hand over is at [the beginning of the card](#current-executor-task). The lower text is kept as history; its imperatives do not assign a new launch or a continuation of an already closed stage.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P12-optimizer-boundaries.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.
>
> **Wait for the result in this task:** after ISSUED/WAITING the next step is a regular blocking/event wait of the original handle, after terminal exit and raw, then the report. Do not end the turn with the phrase "I am waiting / I will report later" and do not count a promise of a notification as a proven continuation. Do not create an additional background waiter/monitor, a polling loop, a summary script, a manifest or other work "while we wait", do not launch agents/the next experiment. Observe no-poll/no-sleep of the provider; discovery and a confirmed wait from contract 31, without invented tools. A proven external blocker is INCOMPLETE with the handle kept, without relaunch. STOP/NEXT from Luba are immediate.

> **Without an unnecessary choice on repeated training:** use a fit saved training result automatically. Do not propose to train the model anew because of a late validation/writing error; do not ask whether the user prefers to keep an already paid result. First check the current receipts: do not repeat already performed recovery and A/B. A minimal fitness check stays; an absence of the necessary state is recorded honestly. A mandatory check or RNG/optimizer restore missing in the code is an implementation defect, not a permission to remove the condition; use only the explicitly assigned compatible mode of the card.

«A self-sufficient entry: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1: AGENTS/CLAUDE and the full skill stack); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2: roles); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md (applicability and failures). Only the ID/stage directly assigned by the user; a documentary order does not permit a launch. The full card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P12-optimizer-boundaries.md is mandatory. The default model of the session, without an override. Only the assigned row of the single index and its ready host/data/commands; return what is missing to the author, do not design it and do not look for a replacement. A documentary order does not permit runtime. On «заканчивай и переходи» (finish and move on) immediately NEXT without formatting/review/retry/Git of the previous one; on «остановить всё» (stop everything) cease all work and keep raw/partial. The report at the assigned path in Russian; a useful measured effect is a success of its axis with the deteriorations next to it. Execute only the directly assigned row of the single index and its concrete recipe; this reference P card does not assign a launch by itself. Before the execution record P12, one specified subcase and one check profile (D section). Use only the named mechanism and its A/B; keep the original state/data/tokenizer hashes, an identical panel and the real raw outputs. First show the distinguishing condition, the negative control and the edge, then the subject result. Fill in M separately for this check profile, including the model total/trainable layers and the Unit/Flow levels before/after. Show any useful effect and the price. If caller/schema/gold is missing, name the concrete dependency. Do not substitute the reference for the result and do not extend the permitted program. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not obligatory. Show all other changes and deteriorations next to it; a local effect is recognised as a local success without mandatory repeated runs. Do not call a correction of the meter a physical speedup. Before the execution, show how the checked section is linked to training or to the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded. Enter the actual observations into the already assigned passport. Return a missing project, inputs, method or command to the author of the card; do not look for a replacement and do not change the experiment. When the order is for design only, prepare the card; when the order is for execution, continue without asking again about the ID, path or SHA. Name an unresolvable missing input exactly.».

The formula/model of the algorithm is a **simulation**; its time is not a native cost. Artificial inputs are admissible for a real component, but its measured state/output must be real. Training of memory and a neural update are reflected separately. The future package: raw cases and gold, state deltas, actual caller trace, measurements M and the list of gained/lost cases; at the time of the original design these artefacts had not been obtained yet; the current recorded result is stated in the Q row of the index, and the availability and fitness of the concrete files are checked separately.
