# P50. The graph heuristics of E49/E50 and robustness

<!-- ADDRESSED-TRANSFER-QA-20261112 -->
**The state of the acceptance on 14 November.** A fixture with eight lessons at nine assigned gives code 4. In the real P5001 with the entry `before.json` switched off the process ended with code 6. In the healthy arm all six mandatory results are present, code 0. The check in the code goes over six names; one entry at a time was switched off independently. The acceptance of the instrument of explanations and stages refers to `a7134e9a1c0`, `476c3e32c44` and `97c03a5f103`. For the next audit compare the external code of the process and the actual paths with the internal status. [The journal of two real processes](../../../../../artifacts/fbe/R03-B14-ADMISSIBILITY/attempt-0001/починка-прибора-и-отметки/журнал-ступени-4-прогоны.log) · [The plan of the completeness check](../../fixes-based-on-experiments/audits/2026-11-14/repair-plan.md#p50).

<!-- EXECUTOR-CONTEXT-20261112-BB1 -->
**Execution after the audit of 12 November — [R03 and CTX12-TERMINAL](../../fixes-based-on-experiments/audits/2026-11-12/executor-context-and-index-repair.md).** A violated mandatory guard must change both the fitness and the actual process exit. Do not erase the healthy saved 2/4→4/4. First clean invalid-dose/missing-stage/non-finite controls without training; check the real return, not only a JSON field. The series 2,4,1,4 distinguishes the endpoint gain and the monotonicity. A new scientific launch and a write over the frozen attempt are not permitted by this clarification.

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-P50:START -->
## The guard controls the verdict and the process exit — clarification of 11 November 2026

[The addition to P50](../audit-supplements/2026-11-11/P50-measurement-addendum.md) is now linked with the working card. F05 is confirmed by P5001/attempt-0002/Program.cs: guardProblems changes execution_status but does not forbid VALID/SUPPORTED, and the host returns 0. This is a logical path of the source, not a refutation of the saved healthy result 2/4→4/4.

A single decision first checks the mandatory stages, identity, dose and guards; only then does it compute the support of the hypothesis. A violation of a mandatory guard gives INVALID/OPEN and a non-zero real exit. A suitable negative scientific result may end normally. A list of warnings next to SUPPORTED does not replace the control of the decision.

Check **the same host→writer→exit** on the saved healthy measurement, changing one factor at a time: main lessons 8→9; an unknown step ID; a missing mandatory stage. Each check gets a new exclusive root. The proposed mode validate-measurements calls the common outcome builder and writer with learner calls=0; this is a project of a new mode, not an existing command. A cancellation of the dependence of validity on the guard must turn the checks red. A pure predicate or a hand-written status is insufficient for the process boundary.

In the attempt 0002 the growth indicator compared the edges of the series. In 0003 both assessments are kept. For the series 2, 4, 4, 4, 4 there is an improvement between the edges; a strict growth between all neighbouring points is absent. The accuracy after training is 4/4; the status of the hypothesis of strict growth is `OPEN`. In the next cards with a training curve write down in advance the rule of handling a plateau and separately the number of actual transitions. [The saved metrics](../../../../../artifacts/fbe/R03-B14-ADMISSIBILITY/attempt-0001/починка-прибора-и-отметки/прогон-1-обучение/results/metrics.json).

TRAIN, EXAM, graph/node calls, unit queries, restore and unknown-node outcomes are counted separately. One studied subcase does not close the whole card. Do not rewrite attempt-0002 and the raw; [the plan §1.3](../../fixes-based-on-experiments/audits/2026-11-11/repair-plan.md) refers to a future repair.
<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-P50:END -->


<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:START -->
## Clarification of the audit: 9 November 2026

**Keep the observed effect and name the boundary of restore.** The saved consumer answers: cold2/4, A2/4, B4/4; B has two right journals, A one. Literal EXAM/TRAIN input overlap0/4. A separate experimental reader is consistent 16/16 at a recorded Train0. [Audit](../../fixes-based-on-experiments/audits/2026-11-09/2026-11-09-experiment-transfer-audit.md), [A06](../../fixes-based-on-experiments/audits/2026-11-09/repair-plan.md).

The reader restores a closed experimental representation; this is not a regular native Import/Load `KnnLogicalUnit` with the ordinary `ExecuteAsync` and a continuation of training. In a new card list all parts of the state, the type of the restored object, serializer/schema, the loading API and the real consumer. The same live object, a clone, a separate reader process and a native product restore get different rows.

The positive native control is a full saved learned payload, a new object/process, the former answers without Train. The negative ones are an incomplete/mixed state, a foreign identity at the former count, an incompatible schema; the continuation uses the restored memory, not BuildLessons. These future checks are UNRUN and require their own full budget; the experimental 16/16 remain a performed result of their area.
<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:END -->


<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit FLOW:** The right string Unit/FlowRef does not replace the executed result: typed refs→called nodes, learned edge→Retry/Stop, graph order→sink. The positive control uses the trained payload, the negative reveals its loss/a foreign body; the trivial baseline and exact recall are shown separately.

**The original address from the passport:** `35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- AUDIT-2026-11-01:START -->
## Addition of the audit of 01.11.2026 — An old terminal does not permit a full repeat

**Basis:** [A02+A09/RF02+RF09; audit 107](../../fixes-based-on-experiments/107-transfer-and-experiment-audit-2026-11-01.md), core `790228c256168a336b01abae4387e28391048c0c`. This block clarifies the current boundary of what is proven; the original recipe and its historical date below are kept.

The new launch claim protects new started/live/unknown attempts. A legacy terminal without such a claim still passes the admission at an exact copy of the status. Further the script provides for a full Program, but the current source-pin DRIFT blocks it before the build; a full repeated training on the checked SHA is not declared.

**Addressed acceptance:** `LEGACY_TERMINAL_NO_CLAIM`: a terminal with an already performed training + no new claim + a byte-identical archive must give 0 learner calls. A report-only correction reads the saved outputs/state; a separate child ID by itself does not permit a repeat of Train. Count both existing physical executions in the accumulated budget. Check the state bundle by the actual typed reader, not only by the marker count.

The addition does not assign a repeat of Train, does not increase the former budget and does not change the scientific NEXT. The saved observations are checked before any new intervention; the ordinary product caller is mandatory for a claim of a transfer, and the experimental host keeps its declared boundary.
<!-- AUDIT-2026-11-01:END -->

<!-- BEGIN audit-hardening-2026-10-30:P50 -->
## Acceptance after the audit of 30 October 2026

This block clarifies the valid requirements according to [the general contract 39](../39-transfer-evidence-contract-2026-10-30.md) and has priority over the diverging promises below. The former DESIGNED / SHALL_IMPLEMENT are kept as the history of the design on the date stated there.

**Current status.** P5001 is performed: A 2/4, B 4/4, label-mutation 0/4. The learned output reaches the toy graph consumer. Two physical passes of one attempt, an incomplete total budget and the absence of a restorable actual unit state remain separate errors.

Basis: [the saved result on the checked SHA](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5001/results/attempt-0001/report.md).

### Check P50-SINGLE-USE-ENTRY

**Where to check:** P5001/Run-Experiment.ps1 execution.claim / ContinueAfterIncompleteCheck.

**Requirement:** A live, unknown or finished claim is not deleted for the sake of a new launch; the status of an archived pass does not give the right to repeat the main training part.

**WRONG:** Delete execution.claim when the file is present, or take the run-01 status as a permission of a full repeated Train.

**CORRECT:** The admission checks identity/owner/terminal before the learner; a diagnostic continuation has a separate child ID, parent and a saved state.

**Positive acceptance:** One permitted launch reaches the learner and keeps its terminal.

**Negative acceptance:** A concurrent/repeated launch does not start the learner and keeps the former claim/logs byte for byte; an arbitrary archived status does not open the admission.

### Check P50-STATE-AND-PHYSICAL-COST

**Where to check:** P5001 native KnnLogicalUnit state writer/reader and the attempt_total aggregator.

**Requirement:** The actual tokenizer/index/output records must be restored without Train; count each physical fit and query, including both saved passes and the diagnostics.

**WRONG:** Call a separate BPE witness or lessons+hash a state; show the total price of two main passes as 8 lessons/8 graphs/16 node calls.

**CORRECT:** Mark the historical absence of a bundle restorable_state_missing. The already saved receipts give at least main16 lessons/16 graphs/32 node calls, and the probes and witness fits are shown separately.

**Positive acceptance:** For a future permitted state bundle a new PID reads the same edges at train_calls=0; the total contains both run IDs.

**Negative acceptance:** The absence of index/tokenizer or an exclusion of the first pass from attempt_total is detected; the restoration is not replaced by a hidden fit.

The block assigns criteria of acceptance. It does not assign a new Train and does not change the scientific NEXT; the already paid receipt and its original data are kept.
<!-- END audit-hardening-2026-10-30:P50 -->

<!-- BEGIN primary-experiment-2026-10-27 -->
## The valid experiment P50-PRIMARY-01

**Status: DESIGNED_NOT_RUN. Host: SHALL_IMPLEMENT.** Date: 27 October 2026; the original snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. This passport turns the subcase chosen below into a concrete assignment. The old descriptions «reference / must not be launched without a recipe» below refer to the former state; the other subcases are kept as separate future comparisons and are not counted as executed by this PRIMARY.

- **Hypothesis / limit of the conclusion:** P50.1: typed dependencies of the learned memory up to the graph consumer.
- **The source code and the consumer:** 35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs; 35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs; 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs.
- **TRAIN, EXAM, gold:** U-OR, learned dependency outputs review-first:[review→implement], build-first:[implement→review]. The exact common rows are [the sets of 35](../35-P-fixture-packs.md); the local clarifications below have priority. TEST is not passed to the learner.
- **Model, tokenizer, S0:** KnnLogicalUnit<string, string> or a typed equivalent Output, vectorDimensions=64, k=1, confidenceFloor=0, BPE vocab320 on TRAIN. One and the same trained S0 for the reader A/B; if the factor changes TRAIN, two fit from an identical empty memory. The new experimental adapter is stated in the comparison.

### The assigned comparison

Train the native Unit on 8 U-OR lessons with ordered steps. A is the name-overlap heuristic of E49/E50. B: the graph builder reads typed edges from the actual Unit output: the neighbouring step IDs form directed edges. The names review/implement are linked with the registered nodes; both really add their name to the journal in the selected topological order.

**Budget:** 8 lessons; 16 Unit queries (4 cold+8 TRAIN+4 EXAM); 4 graphs per arm, 8 graphs in total; 16 node calls.

**Controls and criteria:** Gold is the U-OR order. Missing/extra edges and cycles separately. The graph builder is not trained; its input is the really learned edges. No artificial delay constants. Record the correct TRAIN controls, the independent EXAM, refusals, gained/lost and resources separately. Any measured improvement of a useful indicator is a success on this indicator and domain, with the deteriorations next to it. 0→0 without an acquired skill is not a training result. With retention the assertion is performed directly after the intervention, before any restoration.

### Files, launch and completion

H: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001`. The future executor creates only H/Experiment.csproj, H/Program.cs and H/Run-Experiment.ps1 according to [contract 34](../34-P-experiment-execution-contract.md). This is an explicitly assigned implementation of the experimental host, not a ready verified runner and not an edit of production.

R: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001/results/attempt-0001`. Keep the state, the raw before/after, metrics.json and the Russian report.md. First read an already existing attempt; do not overwrite it and do not launch a repeat on the mere fact of the existence of a new card.

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001/Run-Experiment.ps1"
```

The command is valid after the implementation of the host; it has not been launched now and its working order has not been checked.

**Prompt to the executor:** The full current context: the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md; fresh full reading of AGENTS/CLAUDE/skills — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1); roles — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2); applicability and analysis of failures — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short list below is additional. Only the directly assigned ID/stage is performed; a documentary order does not permit a launch. PRIMARY, the own examples, data, commands and budget of the full card are kept. execute only this PRIMARY and contract 34, the model of the current session by default. The training chain writer→state→ordinary consumer is mandatory; do not substitute gold into the answer. Before the launch find the means launch/wait by the schemas of the available tools. Wait for the terminal of the same handle; do not end the turn with the message «waiting» and do not poll frequently. Luba's STOP stops the work immediately; NEXT moves to the ID named by her, without continuing the previous experiment. After the report the next ID is **P51-PRIMARY-01**, by [the index](00-execution-index.md); do not return automatically to corrections. Success does not permit product/tests/CI/Git. The current work of the author of the card is only documentation; **a launch is forbidden now**.
<!-- END primary-experiment-2026-10-27 -->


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

**Recipient of the change:** The historical E49 dependency heuristic and the E50 graph closure; not the whole GraphRAG and not the neural Student. The selected graph consumer must return a real reachable goal.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P50.1 — E49/E50 dependency heuristic

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** In the specified variant the fixed graph expansion/closure, the frozen trajectory criterion or the report change. An updater of knowledge whose lessons depend on this factor is not established. The saved topologies/series are initial conditions and possible controls, not a separate program of execution.

A: the former E49 dependency heuristic, B: the same heuristic with an explicit typed dependency input instead of lexical/name overlap. This is a proposed transfer: if the source gives no typed schema, a controlled-input component is checked, not an automatic understanding. All gold edges are kept; a missing dependency and a superfluous link are measured separately.

<a id="s-2"></a>
### P50.2 — Noise/rename robustness

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** In the specified variant the fixed graph expansion/closure, the frozen trajectory criterion or the report change. An updater of knowledge whose lessons depend on this factor is not established. The saved topologies/series are initial conditions and possible controls, not a separate program of execution.

A/B from .1 are repeated on a semantics-preserving rename and an added irrelevant node. This is a robustness panel, not one more intervention in the algorithm. Keep the relation IDs and the topology; the deletion of a needed edge is a positive control of sensitivity, not an admissible noise.

<a id="s-3"></a>
### P50.3 — Early graph closure

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** In the specified variant the fixed graph expansion/closure, the frozen trajectory criterion or the report change. An updater of knowledge whose lessons depend on this factor is not established. The saved topologies/series are initial conditions and possible controls, not a separate program of execution.

A: E50 stops the expansion at the current closure predicate; B: the proposed completion only when all required reachable goals are confirmed and the pending dependency queue is empty. One bounded topology; cycle/diamond/unreachable goal edges. Do not declare an unsuccessful goal a speed-up; more work at a smaller false closure may be useful. B takes the required goals and the pending queue only from the available runtime task contract/state, not from hidden TEST gold edges and not from the evaluator verdict. In the controlled-input variant the contract is given explicitly before the experiment and is equally available to A/B; such a result refers to the mechanism at the given contract. If the product does not provide the obligation, the ordinary consumer variant is conditional.

<a id="s-4"></a>
### P50.4 — E50 an early low delta versus a stable window

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** In the specified variant the fixed graph expansion/closure, the frozen trajectory criterion or the report change. An updater of knowledge whose lessons depend on this factor is not established. The saved topologies/series are initial conditions and possible controls, not a separate program of execution.

On one saved series A is ever(delta<.05), B both last delta<.05. This is an assessment of the criterion, not two trained models. The historical D3=0, D4=1 and final≈.0714 do not satisfy B; [.20,.02,.01] is the positive control, [0,1,.20] the negative. The rounded notes limit the accuracy of the arithmetic. The ordinary stopping stage is CONDITIONAL until an actual caller of exactly the temporal-delta stop; the production reachability closure is another mechanism.

<a id="s-5"></a>
### P50.5 — E50 average/last is not a treatment effect

**Clarification of the training applicability by N59: OUT_OF_LEARNING_SCOPE for the independent variant below; allowed calls 0.** In the specified variant the fixed graph expansion/closure, the frozen trajectory criterion or the report change. An updater of knowledge whose lessons depend on this factor is not established. The saved topologies/series are initial conditions and possible controls, not a separate program of execution.

The A-report on one trajectory calls the avg delta baseline and the last delta enhanced. The B-report keeps both numbers as different descriptive statistics of one trajectory and does not derive the causal uplift 75.22%. For a future comparison a separately given second algorithm/state trajectory on an identical stream of graph updates is needed; without it, only a correction of the interpretation. Control: two really independent matched policies are not merged. The F1 of lawful edges and the task completion are not substituted by delta.

## Direct sources

- [27-INDEX-CROSSWALK-NOVEL-E48-E49-E50-2026-10-16.md:1](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/27-INDEX-CROSSWALK-NOVEL-E48-E49-E50-2026-10-16.md:1>) — The distinction of the E49/E50 algorithms and transfers.
- [27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:1](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:1>) — A missing goal at a premature closure.
- [27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:12](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:12>) — E50 an early low delta versus a stable window.
- [27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:23](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/27-NEW-E50-PREMATURE-GRAPH-CLOSURE-FALSE-PASS-2026-10-16.md:23>) — E50 average/last is not a treatment effect.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d08"></a>
## D08 — check profile: The sequence of actions Unit/Flow

**Topic of the training (domain):** Orchestration and the representation of the links of tasks; for a graph of facts the subject is set by the sources.

**Task / language / direction:** The choice or assessment of the handling of the input; the content of the checked query: The order of actions and the analysis of the result of the flow Unit/Flow.

**Input/gold:** validate→transform→persist; persist depends on a successful check. A renaming of all nodes does not change the dependencies; a diamond graph has a common dependency.

**Applicable subcases:** P50.1; P50.2; P50.3; P50.4; P50.5.

**This mechanism:** Use only the specified graph owner on this type of nodes; the mandatory dependencies are given by the orchestration task. Measure the real edges, the pending goals and the final result; a synthetic input does not replace a measured output.

**M(D08):** lawful completions of the goal, missing/superfluous effects, errors of the chosen branch, trace-to-result correspondence; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: cancellation before/after completion, diamond dependency, empty output, two valid alternatives; a faulty dependency is not counted as an accelerated successful Flow.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** Orchestration and the representation of the links of tasks; for a graph of facts the subject is set by the sources.

**Task / language / direction:** The choice or assessment of the handling of the input; the content of the checked query: An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** Dated facts: a decision is approved after review; a document about the cancellation does not depend on the same approval. Gold is concrete directed edges, not a match of words.

**Applicable subcases:** P50.1; P50.2; P50.3.

**This mechanism:** Use only the specified graph owner on this type of nodes; the topic of the facts is determined by the documents; GraphRAG is not counted as a domain. Measure the real edges, the pending goals and the final result; a synthetic input does not replace a measured output.

**M(D09):** claims supported by the source/all claims, the current version of the fact, critical unsupported claims, retrieval recall; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: no seeds, stale seeds, two conflicting dated documents, a short useful item after a too long one; the absence of knowledge admits a refusal.

## Branches not included

D10, D13, D14, D01, D02, D03, D04, D05, D06, D07, D11a, D11b, D12a, D12b: The other topics may be the content of nodes, but the comparison of directed dependencies is already given by D08/D09. A separate neural or translation learner does not update this algorithm.

## Historical prompt and the originally planned evidence

This section keeps the original setup. Its commands do not assign a repeat of the recorded experiment. For the present assignment use the current entry of the card and its own Q row of [the index](00-execution-index.md); the scientific result, the repair of an artefact and the acceptance of a transfer are different kinds of work.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.
>
> **Wait for the result in this task:** after ISSUED/WAITING the next step is a regular blocking/event wait of the original handle, after terminal exit and raw, then the report. Do not end the turn with the phrase "I am waiting / I will report later" and do not count a promise of a notification as a proven continuation. Do not create an additional background waiter/monitor, a polling loop, a summary script, a manifest or other work "while we wait", do not launch agents/the next experiment. Observe no-poll/no-sleep of the provider; discovery and a confirmed wait from contract 31, without invented tools. A proven external blocker is INCOMPLETE with the handle kept, without relaunch. STOP/NEXT from Luba are immediate.

> **Without an unnecessary choice on repeated training:** use a fit saved training result automatically. Do not propose to train the model anew because of a late validation/writing error; do not ask whether the user prefers to keep an already paid result. First check the current receipts: do not repeat already performed recovery and A/B. A minimal fitness check stays; an absence of the necessary state is recorded honestly. A mandatory check or RNG/optimizer restore missing in the code is an implementation defect, not a permission to remove the condition; use only the explicitly assigned compatible mode of the card.

«A self-sufficient entry: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1: AGENTS/CLAUDE and the full skill stack); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2: roles); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md (applicability and failures). Only the ID/stage directly assigned by the user; a documentary order does not permit a launch. The full card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md is mandatory. The default model of the session, without an override. Only the assigned row of the single index and its ready host/data/commands; return what is missing to the author, do not design it and do not look for a replacement. A documentary order does not permit runtime. On «заканчивай и переходи» (finish and move on) immediately NEXT without formatting/review/retry/Git of the previous one; on «остановить всё» (stop everything) cease all work and keep raw/partial. The report at the assigned path in Russian; a useful measured effect is a success of its axis with the deteriorations next to it. Execute only the directly assigned row of the single index and its concrete recipe; this reference P card does not assign a launch by itself. Before the execution record P50, one specified subcase and one check profile (D section). Use only the named mechanism and its A/B; keep the original state/data/tokenizer hashes, an identical panel and the real raw outputs. First show the distinguishing condition, the negative control and the edge, then the subject result. Fill in M separately for this check profile, including the model total/trainable layers and the Unit/Flow levels before/after. Show any useful effect and the price. If caller/schema/gold is missing, name the concrete dependency. Do not substitute the reference for the result and do not extend the permitted program. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not obligatory. Show all other changes and deteriorations next to it; a local effect is recognised as a local success without mandatory repeated runs. Do not call a correction of the meter a physical speedup. Before the execution, show how the checked section is linked to training or to the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded. Enter the actual observations into the already assigned passport. Return a missing project, inputs, method or command to the author of the card; do not look for a replacement and do not change the experiment. When the order is for design only, prepare the card; when the order is for execution, continue without asking again about the ID, path or SHA. Name an unresolvable missing input exactly.».

The formula/model of the algorithm is a **simulation**; its time is not a native cost. Artificial inputs are admissible for a real component, but its measured state/output must be real. Training of memory and a neural update are reflected separately. The future package: raw cases and gold, state deltas, actual caller trace, measurements M and the list of gained/lost cases; at the time of the original design these artefacts had not been obtained yet; the current recorded result is stated in the Q row of the index, and the availability and fitness of the concrete files are checked separately.
