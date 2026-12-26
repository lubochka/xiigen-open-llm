# ATTN-TRANSPOSE-STRIDES-01: coordinate arrays when permuting the attention heads

## Result and continuation · reconciliation of 16 November

AT01 is already executed: over four SFT updates allocations 13 640 016 →12 457 296 B (−8.67%); TRAIN and EXAM1/2 →1/2. Time 119.3876 →123.6514 ms, CPU93.75 →125 ms: single saved measurements. The transfer [45/R10](../../fixes-based-on-experiments/45-attention-transpose-strides.md) is accepted in the named area; the old scientific next_id and the future recipe below do not assign it again. The next transfer: by [the current registry](../../fixes-based-on-experiments/01-registry.md#executor-next).

Good: independently check the index mapping 1↔2 and the ordinary branch, separately show the expense and the observed answer. Bad: pin the wrong T2 and the share 1/2 or declare a correction of the test new training. The original A/B check of numerical equivalence is kept as evidence; it does not require a bitwise match of all future trained answers. [Code, primary metrics and the saved acceptance](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-test-batching-and-learned-expectations.md>).

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit CORE:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**The original address and role:** The factor is `00.TensorCore/Core/TensorOps.cs::Transpose` rank4/axes1,2; caller `03.TransformerModel/Layers/CausalSelfAttention.cs::Reshape4D/Reshape3D`, learner `04.TrainingLoop/Trainer.cs`. `03.TransformerModel/Randomness/LlmModelRandomState.cs` is a dependency of the RNG restoration, not the changed transpose. The historical pin and this card's own budget below are kept; the role of a dependency does not equal the factor owner, and the runtime was not executed this time.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->

<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



<!-- BEGIN shared-start-binding-2026-10-21 -->
## Saved start: h64-attn-transpose/v1

**The current consumer contract:** [common restoration 33](../33-shared-learned-starts.md), family `h64-attn-transpose`. This section replaces the repeated common preparation in all commands and prompts below. The consumer performs **0 common updates,0 additional common readouts**; the original arm updates/readouts and the only factor are kept.

- The data of this family: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/data.source.jsonl` and `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/data.material.json`. The given source: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/ATTN-TRANSPOSE-STRIDES-01.md`; recipe: T+,T- bytes noLF;200cycles;stream=attention-transpose-probe-v1.
- Read only `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/bundle.json`, `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/S0.weights.bin`, `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/S0.optimizer.bin`, `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/S0.rng.json`, `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/preparation.json`; the generation/tokenizer/authority/source manifest is in the same place per 33. Missing/partial/unqualified → a concrete SHARED_START_UNAVAILABLE, without own training or another checkpoint.
- The only producer: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001`, the A semantics of [the assigned card](ATTN-TRANSPOSE-STRIDES-01.md); its finite budget 400updates/404Forward/400Backward is paid once **separately**. Existing source for the export: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results/common`.
- A future export without model calls: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/Export-Existing.ps1" -ContractPath "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/shared-learned-starts-2026-10-21.json"`.
- A future one-time producer, only if it is directly included in the assigned program: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/Prepare.ps1" -ContractPath "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/shared-learned-starts-2026-10-21.json"`. This is a given interface, not yet implemented by this documentary pass; the consumer does not call it automatically.
- Restoration: S0 weights/RNG and the full SFT optimizer (m/v/step) from the bundle. Check the named weights/keys/shapes, the full optimizer state and the native RNG identity; construction/ApplySeeded only **before** load. Only a DPO consumer creates the native admission/lease anew after load, without a transfer from the producer; SFT-only MASK/MOMENT/H64/SILU/CS01 do not create a DPO lease.
- The only consumer entry stays `C:/Python314/python.exe C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/run.py`; its future wrapper reads the fixed shared bundle instead of the common Train, keeps its path/digest in study and restores A/B. R=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results`; in R/common an unchanged input copy of the shared snapshot is allowed for the earlier internal paths. It does not create preparation.claim/new losses/updates. The reuse cost is the reading/restore, the historical producer cost separately. The claim of an already issued experiment must not be rewritten retroactively.

The old common recipes, the preparation methods and the total 1000/400+arm budgets below now describe **only the one-time producer plus consumer**, not the expense of each consumer. Do not call the old child `--prepare-learned`/prepare from the consumer wrapper. All tools and waiting: per 31; no exporters/manifest/scripts "while we wait". The artefacts and scripts are not created here and not checked by a launch.
**Keeping the paid state:** first independently write the assigned weights, optimizer, RNG and the available qualification; then the typed validation/readback; COMPLETE last per 33. An error of the weights check must not skip the writing of the other already available states. Do not add new Train/Forward and periodic snapshots; keep the partial.

**The exact weights API for this card:** `cfg` is the fixed ModelConfig of this card; LoRA rank4, targets strictly `q_proj,v_proj`. Producer: `model.SaveCheckpointToStream(stream)` on a new `FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)`, initially Length=0/Position=0; `Flush(flushToDisk:true)`. Then independently write the other state/receipt according to 33 and only after that open the saved weights for reading. Set Position=0; `var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(stream,cfg,new FullCheckpointLoraTopology(4,new[]{"q_proj","v_proj"}))`; require `checkedArtifact.IsSuccess && checkedArtifact.Value==true`. If maximumArtifactBytes is already assigned in a concrete recipe, pass it unchanged (CS01:8388608). An overload without topology is inadmissible for this LoRA snapshot. Before native `freshModel.LoadCheckpoint(stream)` again Position=0 or open a new read stream; construction/ApplySeeded only before load. Check the assigned named keys/shapes/value bits. An equal file size, a repeated reading of the file itself or a decrease of the loss do not prove the equality of the lost live memory. In the consumed/recovery case mark such equality UNKNOWN, do not invent. This entry clarifies the already assigned operations and adds no model calls.

<!-- END shared-start-binding-2026-10-21 -->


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
## The original recipe of the one-time producer S0: do not execute in the consumer

**The exact codec of the common RNG.** `S0.rng.json` is a private JSON of the **full** TransformerModel.LlmModelRandomStateSnapshot, not a native DPO filename. Write: System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(snapshot), FileStream(FileMode.CreateNew,FileAccess.Write,FileShare.None); read: JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(bytes) with null→refusal. Call the native policy.RestoreRandomState(snapshot,new LlmModelRandomStateIdentity(topologySha,loraConfigurationSha)); a repeated CaptureRandomState(topologySha,loraConfigurationSha,preparationStep) compares FormatVersion/Algorithm/all AdapterKey,StreamDomain,InitializationSeed,DropoutSeed,ConsumedCursor,TopologySha256,LoraConfigurationSha256,RandomStateStep. Types and guards: [Randomness/LlmModelRandomState.cs:11–39](C:/Projects/llm_mvp_core/03.TransformerModel/Randomness/LlmModelRandomState.cs:11), [LlmModel:286–375](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:286). preparationStep=1000 for H512, 400 for H64. Do not call RepositoryOwnedDpoRandomStateFile.WriteCreateNew for the name S0.rng.json. On a DPO arm callback the first checkpoint has the native step1 and a **new** metadata RandomStateStep1 with the kept restored stream cursors; the writer uses BuildFileName(bundle.Step). This is a new DPO epoch, not an import of the SFT optimizer/continuation proof.

**AUTHOR_FIXED_PREPARATION_NOT_RUN.** Instead of comparing four cold updates, one common native preparation before A/B is assigned. It was not performed and does not promise success. The number 400 is **DESIGN_CHOICE_NOT_MEASURED** for this exact model/stream/two rows. The historical LEARN-SANITY400 gave 1/2, not 2/2, and is not a ready checkpoint of this experiment. Do not transfer H16 PA01, H512 B0 or foreign streams. The limit is fixed before the result; do not choose seed/checkpoint and do not extend up to PASS.

One common W0 is built by the original branch A in this same assigned host, with V256/H64/L1/Q4/KV2/FF176/Context64, base seed62001, q/v-LoRA4/alpha8/dropout0, seed62002, stream `attention-transpose-probe-v1`. The native Trainer.TrainSupervisedNextTokenStep gets the UTF-8 bytes **Prompt+Answer without LF/BOS/EOS**: T1=`C# result sign: 9-4 =+`, T2=`C# result sign: 4-9 =-`. Exactly 200 cycles T1→T2 = **400 updates**, weight1. Native AdamW(.9,.95,decay0,eps1e-8); constantLR.001, Warmup0, TotalSteps404, Clip1, GradAccum1. The native full-sequence shifted objective and the frozen base/head do not change. The transition of 400 preparatory steps is not a factor of A/B.

COMMON W0 and S0 after 400: exactly 2prompt-only training:false forward per checkpoint, in total 4; the same last logit predicts the answer byte, as the arm TRAIN readout. Without backward, Generate, an additional BPE or EXAM during the preparation. Keep all 256logits, exact, NLL, strict-greater gold rank; argmax ties by minID, order-rank with ties as a separate field. No interpretation of the first logit as a full multi-token answer: the answer here is exactly one byte.

**The final qualification:** common/preparation.json contains `learning_qualified` (boolean), completed_updates, exact_by_id_W0, exact_by_id_S0, acquired_ids and failure_reason; the wrapper requires exit0 **and** learning_qualified=true, otherwise it does not issue the arms. At least one of the fixed T1/T2 must move from W0 exact=false to S0 exact=true. This is an acquired full **one-token answer to the named row**, not a general law of the sign. Show both results; 1/2 is not above the constant-label baseline1/2, while 2/2 of two different signs is distinguishable from it. For the cost factor a narrow conclusion on the acquired row is allowed; the general skill stays OPEN at 1/2. If there is no such transition, record PREPARATION_COMPLETED_LEARNING_UNQUALIFIED and do not issue the arms. The 400updates and 4scores are kept; the report does not close the goal, a repeat/auto NEXT is forbidden. Do not wait for the appearance of 2/2 by additional steps.

Only the producer after 400 creates the bundle `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1/S0.weights.bin`, S0.optimizer.bin, S0.rng.json, preparation.json. Native CreateNew SaveCheckpointToStream; after writing the other state/receipt, the exact typed weights API from the binding above and LoadCheckpoint with a new/rewound stream; the named weights+shapes+floatbits coincide with the live S0. Bindings from the actual GetCheckpointParameterEntries, filtered by the attached q/v AdapterParameters reference identity, unique ordinal keys. ExportPortableState→ToBytes→FromBytes; A/B new AdamW.TryImportPortableState must return true; a repeated Export reconciles each key/shape/m/v bit/step400. Model CaptureRandomState/RestoreRandomState uses exactly the original topology/LoRA identity and the stream of this card. This is a real common restore, not the same seed instead of a snapshot. First construction+ApplySeeded, then Load; after Load no initialization. A0/B0 are S0, optimizer400; after the earlier four arm updates both sides 404. A fresh Trainer counter0 is allowed by the constant LR, the optimizer counter is not reset.

The consumer run.py after build reads the qualified shared bundle; there is no internal launch of the preparation before A:
The historical local `--prepare-learned` is removed from the route of the consumer. The only future preparation is a separate producer from the shared binding at the beginning of the card and contract 33; LC stays export-only. The consumer reads the COMPLETE bundle, in its absence it refuses without Train.
The producer is a separate future entry from contract 33 with the original A semantics and its own common claim. The consumer wrapper creates the root claim/study/nonce before build and the arm claim before load. The direct mode without a live owner refuses; do not bypass an existing claim/result by a new aNN. The factor B is applied only after the S0 restore.

**Consumer:8 optimizer updates,8 training Forward/Backward,16 diagnostic Forward; in total 24 Forward/8 Backward. Common Train/readout=0.** A separate producer:400 updates/404 Forward/400 Backward; the sum of the one-time producer and one consumer:408/428/408. Generate/DPO/teacher0. The consumer keeps the outer cap1800s, build≤180s, each arm≤120s, summary≤60s; an unused preparation≤1200s is not carried over into new calls. The producer cap is set in 33. A healthy same-handle wait per 31; silence is not a reason for abort/relaunch.

A0/B0 state/readout must coincide with S0; in A1/B1 show the learned answer retention separately from EXAM. A resource comparison is admissible only with completed real updates, a finite state/logit/gradient/optimizer equivalence by the earlier tolerance and a shown before; a regression of exact/NLL is not hidden behind allocations. Any useful measured change is kept without a new gain threshold. Sources: [native updater:67–147](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:67), [portable m/v:188–290](C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamW.cs:188), [constant scheduler:28](C:/Projects/llm_mvp_core/04.TrainingLoop/Schedulers/CosineWithWarmup.cs:28). This section enters each prompt of the card; the default model of the future session without override, an immediate STOP/NEXT, no retry. By the current order neither the host nor S0 is created.

**Readiness of the training setup:** DESIGNED_REQUIRES_LEARNING_VALIDATION. The start/data/schedule assigned below do not promise acquisition and do not permit repeating an already known zero recipe. With acquisition the acquired behaviour is checked; retention/restore is admissible only with a skill shown before the intervention. If the signal is absent, the learning objective stays OPEN: the author corrects the concrete start/minimal set/budget before a new attempt, the executor does not look for a replacement and does not add steps up to PASS. One report with INVALID_ZERO_TO_ZERO does not complete the task and does not turn it into a resource success. A direct NEXT from Luba is executed at once; there are no other automatic repeats. [Mandatory contract 30](../30-failure-recovery-and-learning-validity.md).


**The current next_id is [JSON-OPTIONS-REUSE-01](JSON-OPTIONS-REUSE-01.md); the numerical position: [index](00-execution-index.md).** If only one ID is assigned, finish the work after it. If a program is already assigned or the transition "next" is given, follow this literal NEXT from [the registry](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md>), without searching for another experiment.

## Status and priority

**`DESIGN_DOCUMENTED / TODO_IMPLEMENT_EXPERIMENT_HOST / NOT_RUN`.** The sources are read, one new factor is separated from the neighbouring experiments, the composition of the source-copy host is fixed. The new `Program.cs`/runner is not yet implemented and not built. Neither training nor a benchmark was launched. There is no measured improvement or proven cause of bad answers now. This is a candidate for a small study, not a ready fix of the product.

Priority: **the real cost of training**, after unblocking the current training chain and removing the conflicts of active cards. Launch only after the assignment of its ID in the current registry; the earlier `E-OPT-STEP` after the late update is already executed and is not assigned again. The old experiments/results stay. The historical ban for the auditor on changing protected does not apply to the current documentary edit.

**Late reconciliation:** during the audit the core moved to `827a1acdbef95d220886e54f9d36bce0b405c8cd`. [The identical Git tree SHA of all six source subtrees of the host were checked](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-827a1acd/ATTN-TRANSPOSE-STRIDES-01-LATE-SOURCE-IDENTITY.json>), therefore pin669 stays a reproducible version of the same 36 sources. The presence of a new commit does not mean that this experiment is already executed. The fresh protected AST/ROPE/BPE cards were checked separately in [the addition to the novelty receipt](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-827a1acd/ATTN-TRANSPOSE-STRIDES-01-NOVELTY-799.json>); the transfer of the queue/results takes 827 into account, the source pin does not change silently.

**Any measured improvement of a useful measure is counted as a success on this measure and domain; a growth of accuracy is not necessary for this. Next to it the changes of the other measures are shown, including deteriorations.** For a single pair A/B distinguish `observed_metric_success` and `causal_attribution`: a reduction of the measured time stays an observed success of time, even if a stable acceleration/its cause is not yet established. Success does not mean a transfer into the product.

## Ban on continuing an old experiment

A mandatory protocol of the incident: the user reported that the agent **«четыре раза вместо переходя к следущему эксперименту продолжаешь прошлую задачу!!!»** (four times instead of moving to the next experiment you continue the previous task!!!), and demanded **«Закончить немедленно!!!!!!»** (Finish immediately!!!!!!). Reproducing this behaviour is inadmissible.

On a new direct "stop"/"finish immediately" stop the actions immediately, including tools, the report, hash checks, review and git, and briefly report the already known state. On "next experiment" stop improving/checking/completing the previous one and move only to the named next one. Do not justify the continuation by an unfinished presentation. It is forbidden to repeat the launch, to polish the report stylistically, to delete the attempt, to repair the earlier experiment or to continue it after the transition command. The quote above records a past incident; it is not a current command to stop the documentary audit.

## Proof of participation in real training

All core links are pinned to **`66947785d1318f7cbbc88118f3156cdc75001e16`**.

| Link | What the concrete code does and why this relates to training |
|---|---|
| [Trainer:102–145][trainer] | From the training token IDs it builds next-token targets, calls `Forward(training:true)`, loss, native backward, clipping, `AdamW.Step` and clears the gradients. |
| [LlmModel:219–242][model] | The same forward passes the Transformer blocks, the final norm and the vocabulary head. |
| [CausalSelfAttention:129–170][attention] | The outputs of the Q/K/V projections are directed into `Reshape4D`; the attention context into `Reshape3D`. With q/v LoRA the projections change, but the permutations stay on the active path. |
| [Reshape4D/Reshape3D:323–352][reshape] | They convert `[B,T,heads,D] ↔ [B,heads,T,D]` through `TensorOps.Transpose(x,1,2)`. |
| [TensorOps.Transpose:710–783][transpose] | The optimization of the last two axes does not suit rank4/axes1,2. The general branch on **each scalar** calls `FlatToIndices`, swaps two indices and copies the float into a new buffer. |
| [FlatToIndices:1008–1017][coords] | Each call creates `new int[shape.Rank]`; for these attention tensors this is `int[4]`. |
| [Transpose backward:775–779][transpose-backward] | It includes the same transpose for the gradient in `BackwardFunc`, then `AccumulateGrad`; the service addressing is repeated also in the reachable backward branches. |

Consequently, this is not a separate test of a bare permutation: **training rows → native SFT/LoRA → Q/K/V and context transpose → backward → AdamW → real changed LoRA weights → readout before/after**. The presence of extra temporary arrays is established statically; the actual price and the influence on the available training budget are not yet measured. Not all projections must have a trainable backward in each profile: the number of calls is measured, not assumed equal for the frozen K and the trainable Q/V.

## Why this is a new check in the read corpus

[The full receipt of the search over 799 Markdown possibleDifs and 339 Markdown of the protected corpus](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-827a1acd/ATTN-TRANSPOSE-STRIDES-01-NOVELTY-799.json>) keeps the queries, the number of files and the matches. For `ATTN-TRANSPOSE-STRIDES|Reshape4D|Reshape3D` there are no matches; a broader search was checked by meaning. This is a limited check of the read snapshot, not a claim of the absence of the idea in the whole Git history.

In [the protected review 47][protected47] the correctness of the permutations and the transfer of the gradient are already analysed. **The new hypothesis is the resource price of coordinate arrays inside these correct active-activation permutations.** `NEURAL-FROZEN-TRANSPOSE-01` caches the transposed **frozen weight matrices** in `Linear`; `RMS-COORD-ALLOC-01` changes the indexing of **broadcast multiplication**; `GRADB-LOCALITY-01` changes the access order in **MatMul gradient**. These are other owners, lifetimes and interventions. None of them is included in arm B here.

## One A/B factor and the proposed repair

**A:** the original generic mapping `Transpose` on rank4 axes1↔2. **B:** for this same case compute the address directly by integer operations, without allocating `int[4]` per scalar. The other shape/axes go by the original code.

Into the **experimental copy** `TensorOps.cs` add `internal static bool ExperimentAttentionTransposeOffsets`. After the original branches identity and last-two-axes, before the generic `else`, insert the branch:

```csharp
else if (ExperimentAttentionTransposeOffsets && rank == 4 &&
         ((d1 == 1 && d2 == 2) || (d1 == 2 && d2 == 1)))
{
    int aSize = x.Shape.Dimensions[1];
    int cSize = x.Shape.Dimensions[2];
    int width = x.Shape.Dimensions[3];
    for (int flat = 0; flat < x.Shape.TotalElements; flat++)
    {
        if (flat > 0 && (flat & 4095) == 0)
        {
            TensorKernelProgress.Report("TensorOps.Transpose", flat);
            cancellationToken.ThrowIfCancellationRequested();
        }
        int d = flat % width;
        int remaining = flat / width;
        int c = remaining % cSize;
        remaining /= cSize;
        int a = remaining % aSize;
        int b = remaining / aSize;
        int destination = ((b * cSize + c) * aSize + a) * width + d;
        newData[destination] = x.Data[flat];
    }
}
```

For `[B,A,C,D]` the source address is `((b*A+a)*C+c)*D+d`, the target address after the swap is `((b*C+c)*A+a)*D+d`. The same formula applies to the backward transpose with reversed sizes. This is a justification of the addressing, **not a result of execution**.

Keep the original normalization of negative axes, shape validation, `newData`, Tensor construction, `Children`, `BackwardFunc`, `AccumulateGrad`, float copies and the order of the `flat` pass. The Cancellation/progress cadence stays on the earlier flat offsets; do not remove the existing safeguards. Do not introduce SIMD, pooled buffers, views, cache, a new objective, mask, RoPE or optimizer. `Linear.cs` is taken original from the core, without the frozen-transpose cache. Into the common part of rank4 axes1↔2 two scalar counters identical for A/B may be added, `ExperimentEligibleCalls` and `ExperimentEligibleElements`; reset outside the measurements, one increment per call and an addition of `TotalElements`, without objects/logging in the scalar loop. They confirm the actual reachability and do not substitute the bytes/time measurements.

## Fixed model, data and the limits of the domain

The executor and the sequential checker use **the default model of their session**, without override and without a search for another model. Keep the known actual name in the metadata; if the platform does not disclose it, write so. The trainable Student is the own native Transformer below. The project role CODEX / Astra 6 ultracode for choosing code/specification and evaluating quality is separate from the Student and from the default executor: in this ready tiny fixture there are no calls of an external judge or teacher. A generation of new DPO pairs by a Chinese open model is not needed here; external calls0, DPO updates0. Do not replace the Student by an external LLM.

| Field | Fixed value |
|---|---|
| Student | `XIIGEN-native-1block-SFT-LoRA-64` |
| Config | Vocab256, Context64, Hidden64, 1 block, 4 Q heads, 2 KV heads, FFN176, RoPE10000, RMS eps1e−5 |
| Base initialization | `Initializers.UseDeterministicSeed(62001UL)` |
| LoRA | `ApplySeeded`, q_proj/v_proj, rank4, alpha8, dropout0, rootSeed62002, the stream `attention-transpose-probe-v1` is the same for A/B |
| Learning | `Trainer.TrainSupervisedNextTokenStep`, full-sequence shifted next-token SFT, weight1 |
| Optimizer | Native AdamW beta1=.9, beta2=.95, eps1e−8, weightDecay0 |
| Schedule | Warmup0, TotalSteps404, MaxLr=MinLr=.001, clip norm1, gradAccum1 |
| Tokens | UTF-8 bytes IDs0…255, zero BPE merges, no EOS, without a change of the tokenizer |
| TRAIN | 4 update/arm, order T1,T2,T1,T2; in total **8 optimizer updates** |
| Readout | In each A0/A1/B0/B1 exactly 2 TRAIN and 2 EXAM forward, **16 diagnostic forward** in sum; backward on the readout is forbidden |
| Structure | 1 learner/block, 2 LoRA slots; Flow/units router do not take part |

| Split | ID | Prompt literally | Answer literally |
|---|---|---|---|
| TRAIN | T1 | `C# result sign: 9-4 =` | `+` |
| TRAIN | T2 | `C# result sign: 4-9 =` | `-` |
| EXAM | E1 | `C# result sign: 8-3 =` | `+` |
| EXAM | E2 | `C# result sign: 3-8 =` | `-` |

The subject area is programming in C#, the task is the sign of an integer subtraction. These are basic short cases of the existing host, not a check of general competence or of building an AST. Documentation materials, translation and other topics may use the same native learner and the same tensor shapes, therefore a resource transfer is possible; **they are not measured by this panel**. Do not declare an improvement of docs/translation without a separate assigned domain experiment. The effect depends first of all on the sequence/heads/reachability of the backward, not on the presence of a syntax tree.

## The exact place and composition of the future host

The working platform of the recipe is Windows, the already used .NET9 SDK and Python. The only root of the first attempt is **`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001`**. If it exists, keep it and finish the preparation with the status `ATTEMPT_EXISTS`; there is no automatic deletion, continuation or choice of a new folder. A new attempt requires a new assignment. In the absence of SDK/commit/source, name the concrete missing thing and finish this experiment, do not look for a project/version/model.

1. In the new attempt create `src`, `Program.cs`, the flat `Runner.csproj`, `run.py`, `compare.py`. **Do not create `results/bin/obj`** during preparation. Now this is `TODO_IMPLEMENT_EXPERIMENT_HOST`, not files that are already available for launch.
2. [The neighbouring source manifest](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/2026-10-20-card-reconciliation/0ea-attn-source-closure.json>) contains **exactly 36** core paths and the Git blob SHA-1 of the current pin. From `C:/Projects/llm_mvp_core` export these paths through `git show 66947785d1318f7cbbc88118f3156cdc75001e16:<path>` into `src/<path>` keeping the stdout bytes; do not switch or edit the working checkout of the core. All 36 blobs matched the inventory of the earlier host. This fact concerns the sources, not the success of the build. Especially `Linear.cs` is the core original, not a patched copy of the old experiment.
3. Use exactly [the existing Program][host-program] and [Runner.csproj][host-project] of the frozen-transpose host on planning **`53cbcabd3926cda714bab428d294eb666301e9e4`** as templates; [the old source manifest][host-manifest] sets the provenance of the composition. If the source is already in the local planning checkout, export the pin through `git show`, do not take an uncommitted changed variant. No search for another training project.
4. In the new Program replace the ID/commit/LoRA stream by the values of the card. Remove all accesses `Linear.ExperimentReuseFrozenTranspose`, `ExperimentCacheHits`, `ExperimentCacheMisses`, `ExperimentCachedFloats` and cache readouts. Add only the switch/same counters from the A/B section. For both A0/B0 switch=false; directly before TRAIN switch=`arm == "B"`, keep this value until A1/B1. Exactly one build contains both arms; each arm is a separate process.
5. Instead of the earlier `Observe(Exam)` make `Observe(Train)` and `Observe(Exam)` before/after. The old `Observe` includes NLL and `ToArray`, therefore split it explicitly: inside the readout cost window perform exactly four native forward and hold the returned Tensors; after the window is closed obtain from these same Tensors argmax, target NLL, rank, `ToArray`/float bits and the report DTO. There is no additional inference for computing the metrics. Collect the actual `optimizer.CaptureState()` outside TRAIN, the initial/final trainable and frozen arrays in the stable order of `model.Parameters()`. Do not move `CaptureState` inside the step loop.
6. Flat project: `TargetFramework=net9.0`, `AssemblyName=ATTN-TRANSPOSE-STRIDES-01`, `EnableDefaultCompileItems=false`, Compile only `src/**/*.cs` and `Program.cs`, without ProjectReference. Set `ImportDirectoryBuildProps=false` and `ImportDirectoryBuildTargets=false` **before the SDK imports**; all outputs/intermediates/extensions inside `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/bin` and `/obj`. Do not build solution/dispatcher, do not launch NUnit, CI or production tests.
7. The new no-argument `run.py` is based on [the existing runner][host-run], but does not read the legacy `experiment.json`/`--results-root`: literal `root=Path(__file__).resolve().parent`, `host=root/'Runner.csproj'`, `result=root/'results'`, `jobs=[('A','code-sign'),('B','code-sign')]`. Create the manifest **last**, after the edits: SHA256 `Program.cs`, `Runner.csproj`, `run.py`, `compare.py`, `one-factor.diff`, plus 36 copied source SHA256 and the original blobs from the neighbouring manifest. `one-factor.diff` is only the experiment switch/counters and the rank4 branch in TensorOps. No changes of other core methods. The preparation does not launch build/training.
8. The runner checks the ready checksums once, rejects the existing `results/bin/obj`, then exclusively creates `results` and copies the prepared manifest/diff there. Exactly one build≤180s; then common preparation≤1200s, after learning_qualified=true A and B≤120s each; the common deadline1800s. Before creating the model the Program exclusively opens the output JSON `FileMode.CreateNew`; do not delete a partial file after a failure. It is forbidden to build the model/train and only then check an output conflict. The standard stdout/stderr paths are set below.
9. `compare.py` **only reads the ready raw JSON**, checks the identity/float bit equality and computes the deltas; it launches nothing, restores nothing and does not retrain. It saves the new `results/comparison.json` exclusively. With an incomplete raw it gives PARTIAL and null for the unknown, not accuracy0. After the comparison exactly one Russian report from these artefacts.

### Commands after a separate assignment and a completed preparation

```powershell
Set-Location 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001'
C:/Python314/python.exe ./run.py
C:/Python314/python.exe ./compare.py
```

Inside `run.py` the commands are fixed, cwd is this attempt:

```text
dotnet build Runner.csproj -c Release --output bin -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false
dotnet bin/ATTN-TRANSPOSE-STRIDES-01.dll A code-sign results/A/code-sign.json
dotnet bin/ATTN-TRANSPOSE-STRIDES-01.dll B code-sign results/B/code-sign.json
```

Build logs: `results/build.stdout`, `results/build.stderr`; native logs: `results/A/code-sign.stdout`, `.stderr` and similarly B. `results/execution.json`: status/stage/exit code/jobs/deadline/actual count from the completed receipt/`no_auto_retry=true`. A build failure is `results/status.json` with `BUILD_FAILED`, `BUILD_TIMEOUT` or `BUILD_TOOL_MISSING`; the training did not start. A native timeout without a full receipt: actual steps `null`, not 0. An error ends the attempt: without cleanup, retry, a change of SDK or a repair of production. Stop/transition has priority even over writing these files.

## What is measured and how it is compared

**TRAIN cost is the price of four updates A0→A1 and B0→B1**, not a fictitious zero expense "before". Measure `GC.GetAllocatedBytesForCurrentThread`, elapsed Stopwatch, process CPU with `Refresh` before the readings, GC0/1/2 strictly around the four native updates. Build, loading, diagnostics, snapshots, serialization and the report are outside. Do not recreate Student/optimizer between the steps. Do not make hidden warmup updates, additional seeds or repeats.

In each of the four diagnostic points A0/A1/B0/B1 measure separately **the readout allocation bytes** around the existing TRAIN+EXAM forward, then outside this window compute/write the metrics from their outputs. Do not add them to TRAIN cost. Their before/after deltas relate to the readout of the trained model and are not passed off as the cost of an update. `process_peak_working_set_bytes` separately, the area "process until the end of TRAIN", not the retained heap and not the sum of allocations. Take the peak before the after-readout and serialization.

| Data in raw | Rule |
|---|---|
| TRAIN/EXAM for each row in A0/A1/B0/B1 | Keep prompt, gold, predicted byte, exact, target NLL, target rank, 256 last logits. NLL is `logsumexp(last_logits)−target_logit`; rank is 1 + the number of logits greater than the target + the number of logits equal to the target with a smaller token ID. Argmax ties also by the smaller token ID. |
| Numerical equivalence | For the same forward keep the shape and **the float32 bit patterns of all logits**, not only argmax. For the initial/final trainable/frozen parameters: ordinal, shape, bits. For the optimizer: step, the ordinal of the corresponding parameter, the bits of both moments; also record an empty initial optimizer. These arrays are kept outside the TRAIN/readout cost windows. |
| Training transition | Exactly 4 online pre-step losses, `actual_optimizer_steps=4`, `actual_parameter_write` from the real change of the trainable bits, frozen unchanged, the counters eligible calls/elements separately for TRAIN. The Step counter alone does not prove training. |
| Paired comparison | A0=B0 by model/config/data/state; A1=B1 by full outputs, trainable/frozen state and optimizer moments; all 4 online loss bits are equal. The comparator compares the recorded bits without new model calls. |

For each quality separately: `ΔA=A1−A0`, `ΔB=B1−B0`, the difference `ΔB−ΔA`. Do not mix TRAIN and EXAM, NLL, rank, exact. Low NLL/rank/bytes/time are better; a higher exact is better. With an answer of one byte argmax really sets the whole answer of this fixture; this equality must not be carried over to a long generation.

The validity of the causal comparison requires identical inputs/seeds/model/init, 4 updates in each arm, an actual parameter write, an unchanged frozen state and a single factor. **Do not hide a bit mismatch**: this is not a confirmed exact optimization. Keep the measured improvements and deteriorations, set `exact_optimization_supported=false`, explain the change of behaviour; do not continue "repairing" and do not rename the mismatch into a success of equivalence.

The result has two independent axes: `observed_metric_success` (for each useful metric by its actual delta) and `causal_attribution` (`SUPPORTED_IN_THIS_PAIRED_RUN` / `NOT_ESTABLISHED` / `INVALID_COMPARISON`). A single fixed-order A→B launch does not establish a stable average time/CPU/peak; its useful measured delta is recorded anyway. Missing/failed values are "not measured". A statically expected reduction of the number of arrays does not fill in the measured allocated bytes.

## Report, skills and candidate

The result of the future execution is **`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001/results/report.md`**, Russian Markdown, **up to 350 words plus a table**. Sections: what was changed; on what it was checked; A0/A1/B0/B1; the price of TRAIN; gains and deteriorations; causal attribution/limitations/candidate. The quality table contains by split/metric A0,A1,B0,B1,ΔA,ΔB,ΔB−ΔA; a separate cost table: A TRAIN,B TRAIN,B−A,observed success,attribution. Neither contains invented numbers.

Use the already given project skills: `trainable-architecture-decision-SKILL.md`, `intent-to-plan-SKILL.md`, `plan-self-validation-SKILL.md`, `generated-code-review-SKILL.md`, `experiment-design-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md` from `docs/skills` of the pinned core. The user's small budget and bans are above the general skill requirements to production tests/promotion. Do not look for one more format, language, model or skill stack.

Links from the report: `A/code-sign.json`, `B/code-sign.json`, `comparison.json`, `execution.json`, `one-factor.diff`, `source-copy-manifest.json` and the existing logs without an extra prefix `results/`. With any measured useful improvement create **`results/fix-candidate.md`**, up to 120 words: the original `TensorOps.Transpose`, the proposed rank4 branch, metric/domain/delta, all known deteriorations, attribution and `report.md (относительная ссылка внутри R)` (a relative link inside R). The status "candidate for Luba's decision", not prod-ready. It is forbidden to add a candidate with an invented success, to delete earlier results, to carry the diff over into the original core automatically or to launch the full chain of tests.

After one reading of the report correct only a factual error, a broken link or an encoding and finish. If the user has already ordered the next experiment, do not perform even this reading. Further corrections of the original `00.TensorCore/Core/TensorOps.cs` and a full check are possible after her separate decision.

[trainer]: <C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:102>
[model]: <C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:219>
[attention]: <C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:129>
[reshape]: <C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:323>
[transpose]: <C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:710>
[coords]: <C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1008>
[transpose-backward]: <C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:775>
[protected47]: <C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/47-current-attention-backprop-and-position-contract.md:30>
[host-program]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold/experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01/Program.cs>
[host-project]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold/35.ExperimentsV2/Experiments/Rp01Micro/NEURAL-FROZEN-TRANSPOSE-01/Runner.csproj>
[host-manifest]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold/source-manifest.json>
[host-run]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold/run.py>


**Application in this session:** only Markdown/JSON; the source blocks given remain a future task, the real host/source/data/weights are not created now. The executor is the default model of its session without an override. The Student is given separately. At "stop everything" stop immediately; at "next" go over immediately by the assigned NEXT, without report/hash/review/Git/retry of the former experiment. At a separate order of one ID, END.

At an ordinary completion of a measured useful experiment: a Russian report by the card and one record of up to 120 words in [required-changes.md](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/required-changes.md) with a reference to the report, the metric, the domain and the deteriorations. A separate candidate next to the raw files serves as the content of this record; there are no additional launches. STOP/NEXT stands above the formalities. All experimental relaxations (minimal host, throw/try-catch/void) apply; the full product lifecycle is not required.

**Protection of the old attempt:** before preparation read the presence of C:/x/at01/a001; any existing legacy root/claim/raw means ATTEMPT_EXISTS. Moving the path does not permit a repeat. The only new root is C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AT01/a001. The runner exclusively creates root/execution.claim before results/build. The creator of results is only run.py; the output JSON of an arm is opened CreateNew before model/Observe/Train. The outer run.py is executed once, then one compare.py; do not repeat their internal commands separately.

**The exact skills:** [trainable-architecture-decision-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/trainable-architecture-decision-SKILL.md), [intent-to-plan-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/intent-to-plan-SKILL.md), [plan-self-validation-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-self-validation-SKILL.md), [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), [experiment-design-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/experiment-design-SKILL.md), [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md). Do not choose a new stack/model.
