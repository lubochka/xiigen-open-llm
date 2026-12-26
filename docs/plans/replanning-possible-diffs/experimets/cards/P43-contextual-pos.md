# P43. The POS/dictionary memory and the context of a word

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed TRANSLATION boundary:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**The original address from the passport:** `12.SemanticCompiler/Translation/PatternClassifier.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- BEGIN audit-hardening-2026-10-30:P43 -->
## Acceptance after the audit of 30 October 2026

This block clarifies the valid requirements according to [the general contract 39](../39-transfer-evidence-contract-2026-10-30.md) and has priority over the diverging promises below. The former DESIGNED / SHALL_IMPLEMENT are kept as the history of the design on the date stated there.

**Current status.** P4301 is performed: rule baseline 3/4, learned memory 2/4 on EXAM, TRAIN 7/8. This result does not support the replacement of the rule by the trained memory on the specified panel.

Basis: [the saved result on the checked SHA](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4301/results/attempt-0001/report.md).

### Check P43-RULE-BASELINE-AND-POS-SCHEMA

**Where to check:** PatternClassifier.Train/Predict/PredictByRules.

**Requirement:** Compare one and the same native POS schema and literal structures; the rule baseline and unseen POS bigrams are separated in raw.

**WRONG:** Declare a success on TRAIN or new labels an improvement at a weaker EXAM, or take a cast of a foreign POS enum for the same schema.

**CORRECT:** Show gained/lost rows relative to rule3/4, not only learned2/4; the version of POS and the feature producer are fixed.

**Positive acceptance:** A known tuple is decoded identically writer/reader and gives the expected structure.

**Negative acceptance:** A permutation of the POS codes is revealed independently of the size of the enum; an unknown bigram does not get gold from the adapter and is not hidden from the denominator.

The block assigns criteria of acceptance. It does not assign a new Train and does not change the scientific NEXT; the already paid receipt and its original data are kept.
<!-- END audit-hardening-2026-10-30:P43 -->

<!-- BEGIN primary-experiment-2026-10-27 -->
## The valid experiment P43-PRIMARY-01

**Status: DESIGNED_NOT_RUN. Host: SHALL_IMPLEMENT.** Date: 27 October 2026; the original snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. This passport turns the subcase chosen below into a concrete assignment. The old descriptions «reference / must not be launched without a recipe» below refer to the former state; the other subcases are kept as separate future comparisons and are not counted as executed by this PRIMARY.

- **Hypothesis / limit of the conclusion:** P43.9: a trainable structure of ready POS versus the rule baseline.
- **The source code and the consumer:** 12.SemanticCompiler/Translation/PatternClassifier.cs — Train/Predict/PredictByRules; 35.ExperimentsV2/Experiments/E25PatternClassifier.cs.
- **TRAIN, EXAM, gold:** TRAIN POS tuples: [3,8,7]→SVO,[7,8,7,1,7]→SVO,[3,7,8]→SOV,[7,7,1,7,8]→SOV,[8,3,7]→VSO,[8,7,7,1,7]→VSO,[8,7]→IMPERATIVE_V,[8,7,1,7]→IMPERATIVE_V. EXAM [3,8,9,7]→SVO,[3,9,7,8]→SOV,[8,3,9,7]→VSO,[8,9,7]→IMPERATIVE_V.. The exact common rows are [the sets of 35](../35-P-fixture-packs.md); the local clarifications below have priority. TEST is not passed to the learner.
- **Model, tokenizer, S0:** Native SemanticCompiler.PatternClassifier(k=3); fixed native POS IDs. Empty model before Train. No BPE, no neural weights; the learned state is eight POS-sequence→pattern entries.

### The assigned comparison

A PredictByRules. B native PatternClassifier(k=3), Train on the eight given tuples. The POS schema is exactly native: PRON3,PREP1,NOUN7,VERB8,ADJ9; no cast from TranslationPos. Do not train an additional shuffled-label C: the main limited experiment goes without it.

**Budget:** 8 lessons; 4 cold rule +8 TRAIN controls+4 B EXAM=16 Predict; the cold rule is A; do not count it again.

**Controls and criteria:** The context POS are given from outside. This is a training of structure, not an extraction of POS and not the quality of a full translation. Keep the votes and the errors of each category; do not mix VSO and imperative. Record the correct TRAIN controls, the independent EXAM, refusals, gained/lost and resources separately. Any measured improvement of a useful indicator is a success on this indicator and domain, with the deteriorations next to it. 0→0 without an acquired skill is not a training result. With retention the assertion is performed directly after the intervention, before any restoration.

### Files, launch and completion

H: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301`. The future executor creates only H/Experiment.csproj, H/Program.cs and H/Run-Experiment.ps1 according to [contract 34](../34-P-experiment-execution-contract.md). This is an explicitly assigned implementation of the experimental host, not a ready verified runner and not an edit of production.

R: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301/results/attempt-0001`. Keep the state, the raw before/after, metrics.json and the Russian report.md. First read an already existing attempt; do not overwrite it and do not launch a repeat on the mere fact of the existence of a new card.

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301/Run-Experiment.ps1"
```

The command is valid after the implementation of the host; it has not been launched now and its working order has not been checked.

**Prompt to the executor:** The full current context: the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P43-contextual-pos.md; fresh full reading of AGENTS/CLAUDE/skills — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1); roles — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2); applicability and analysis of failures — C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short list below is additional. Only the directly assigned ID/stage is performed; a documentary order does not permit a launch. PRIMARY, the own examples, data, commands and budget of the full card are kept. execute only this PRIMARY and contract 34, the model of the current session by default. The training chain writer→state→ordinary consumer is mandatory; do not substitute gold into the answer. Before the launch find the means launch/wait by the schemas of the available tools. Wait for the terminal of the same handle; do not end the turn with the message «waiting» and do not poll frequently. Luba's STOP stops the work immediately; NEXT moves to the ID named by her, without continuing the previous experiment. After the report the next ID is **P44-PRIMARY-01**, by [the index](00-execution-index.md); do not return automatically to corrections. Success does not permit product/tests/CI/Git. The current work of the author of the card is only documentation; **a launch is forbidden now**.
<!-- END primary-experiment-2026-10-27 -->


<!-- BEGIN learning-economy-2026-10-25 -->
<a id="learning-economy-2026-10-25"></a>
## In short: a structural pattern can be used for different words

**Successful evidence and its boundary.** [The archive E25](../../../../../35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json): 128 training POS sequences; on 32 check ones the rules gave 11/32, the trained memory 28/32. This is a classification of structure, not a full translation. In [the separate PQ01](#book-math-pass9-pos-exam-boundary) the gain fell entirely on the familiar sequences: **9/26 → 26/26**; the unfamiliar ones stayed **2/6 → 2/6**. A positive total gain on new structures is not established; this split is not carried over automatically to the old archive.

**A training example and mathematics.** «Она читает книгу» (she reads a book) and «Он проверяет отчёт» (he checks the report) have the pairs PRON→VERB and VERB→NOUN. For a binary vector $\phi$ marking the presence of directed POS bigrams, the Jaccard similarity equals:

$$
J(s,t)=\frac{\phi(s)^\top\phi(t)}
{\|\phi(s)\|^2+\|\phi(t)\|^2-\phi(s)^\top\phi(t)}.
$$

The formula assumes a non-empty union. [The formulas of the book (2.1)–(2.3), printed pp. 32–33 / PDF pp. 68–69](https://github.com/lubochka/xiigen-planning/blob/ca3871ebcf2177470ced65ea4d763cf9654ec896/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0064-0075-ch02-single-head-and-scores.md#equation-2-3) give the bilinear comparison $s(x,y)=x^\top My/\sqrt{d_k}$. At $M=I$ its numerator is the same scalar product of common features. This is a concrete algebraic link; the normalization and the decision of E25 are different: three neighbours vote for a class.

**What needs less teaching.** Lexical replacements that keep the structure and the right label can use one structural pattern. However, E25 gets ready POS, and the baseline already uses the position of the verb. The experiment does not isolate the benefit of the addition of grammar itself and does not measure the necessary minimum of lessons.

**What is known about time.** In the archive obtaining 32 answers after Train took **0.4 → 15.4 ms**: the more accurate variant is slower here. This is not the training time. The possibility of reusing the structure is explained mathematically; a speed-up of reaching an identical quality is not proven by these data.
<!-- END learning-economy-2026-10-25 -->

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

**Recipient of the change:** By subcases: the historical E26 ContextualDictionary chooses the TRANSLATION of a word by ready neighbouring POS; the present ExecutorWordMap, TranslationSemanticTokenizer prevConcept/POS and Tatoeba lexicon/phrase builders are different named owners. The static E26 dictionary is not a trained POS classifier.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P43.1 — Historical E26: a static context choice of translation

A: the same ContextualDictionary filled in advance chooses the translation of a word without neighbouring POS (the first by a fixed Priority); B: the actual TranslateWithContext with ContextBefore/ContextAfter, the former entries/priority. On the source fixed15case panel the historical .40→1.00 is kept as a supplied result, not a new run. _k=3 is not used: this is 1-nearest, not a vote. New book noun/verb, «пила» (saw / drank), ספר, bajo cases require admissible dictionary entries and POS labels in advance; this is a controlled lookup, not a learned generalization and not automatic POS parsing. Control: identical contexts; an unknown word is honestly no-match. A real training of a context memory is a separate .7.

<a id="s-2"></a>
### P43.2 — Lexicon cooccurrence versus direct gold

A: the cooccurrence score confidence×specificity with the original thresholds; B: the same accepted pairs, but only the source-token→target-token links aligned independently in advance. This is a change of supervision, not of the scorer. dog→«лает» (barks) must become an error at any high score. A control of an unambiguous link and an edge with synonyms; the presence of an alignment gold is an explicit dependency.

<a id="s-3"></a>
### P43.3 — The context of the previous sentence reset/carry

A: prevConcept is carried across a full stop; B: it is reset at an explicitly defined boundary of a sentence (.!?); the other rules are identical. Compare «ошибка. записать» (error. record) and «ошибка записать» (error record); the preservation of a real inter-sentence link is a separate case, negative for an unconditional reset. The price of losing a useful context is shown.

<a id="s-4"></a>
### P43.4 — Induced word lexicon switched on/off

A: the actual InduceLexicon and its mappings; B: delete only the automatically induced word mappings before the same ToTrainReadyPair; explicit mappings and phrase mappings are the former ones. Four lawful dog barks here/loudly/daily/softly rows with the target «собака» (dog) in 3/4, «пёс» (hound) in 1/4, «лает» (barks) 4/4; the source predicts dog→«лает». Frozen thresholds/corpus/Unit initialstate, then noun/verb gold of the new panel. Control: an unambiguously aligned pair; edge: the consumer ignores this mapping. Count bad association, coverage and final quality; a disabled feature may lower coverage. An independent alignment supervision is a separate .2.

<a id="s-5"></a>
### P43.5 — Induced phrase mappings separately from the word lexicon

A: the actual InducePhraseMappings; B: exclude only its automatically induced ngrams; the word lexicon and the explicit phrase lessons are the former ones. The TRAIN sentences contain a repeating source phrase and two lawful target paraphrases; an alignment approved in advance marks that the common target ngram refers to another action. First the actual emitted ngram/source association, then the ordinary new compositions; gold is not passed to the mapper. An unambiguous phrase alignment is the control; no emitted phrase means NO_CONTRAST. The concrete bilingual rows and the current thresholds must be frozen before SEALED: the source gives no ready phrase fixture, therefore the stage is CONDITIONAL until this material.

<a id="s-6"></a>
### P43.6 — Non-RU NOUN/UNKNOWN: a controlled distinguishing representation

A: the real TranslationSemanticTokenizer signature for I always check locks/I never check locks. B: at the controlled component boundary add a POS and polarity tuple given in advance (PRON, ADV, VERB, NOUN; POSITIVE/NEGATIVE) only to the versioned signature; source text/guards/learned output are identical, the whole memory/query encoding is consistent. This is a check of the sufficiency of the representation, not of an automatic understanding. A separate ordinary stage is CONDITIONAL until an actual POS/polarity provider; the E26context dictionary is not counted as a ready multilingual parser. Control: an identical polarity/paraphrase; edge: an ambiguous scope, and a source-aware guard already distinguishes the inputs. HE/ES require their own lawful contrasting source/gold; the EN example is not carried over to them automatically.

<a id="s-7"></a>
### P43.7 — Transfer of POS-before/after into a trainable word-map key

A: the actual ExecutorWordMap(lemma, concept), the surface fallback is the former one. B: a versioned key(lemma, concept, leftPOS, rightPOS); both entries are trained from one TRAIN feed; at an unknown context do not choose an arbitrary other entry but the former fallback with an explicit trace. The Russian «поток» (flow/stream/thread) with independently confirmed thread/flow/stream and an identical concept is a controlled structural fixture; the real sentence contexts/gold before SEALED. E26 BuildDefault must not be loaded as if the Unit had learned it. Only key/lookup changes, targets/phrase/exact/KNN/verifier frozen. Exact/phrase may intercept the request: count route-not-reached, not a POS gain. Same-source retention and source-disjoint transfer separately; do not count the word-context key as automatically available in the actual DTO — producer/schema conditional. For the controlled fixture S121:L31–49 gives six structural tuples: «поток»+leftVERB→thread, +rightNOUN→flow, +leftADJ→stream; «запрос»+rightWORD→request, +rightNOUN→query, +leftNOUN→prompt. This is an artificial check of the addressing of the context, not a linguistic proof of the correctness of such translations; ordinary sentences require an independent gold.

<a id="s-8"></a>
### P43.8 — Numeric POS enums of different schemas must not be transferred directly

A: a diagnostic transfer of an old integer tag into the current enum without schema conversion. B: an explicit name-based mapping of only the matching values NOUN→NOUN, VERB→VERB and other really confirmed names; missing DET/AUX/CONJ/NUM/WORD and ambiguous new NOUN_GEN/TECH_TERM/CODE_IDENTIFIER return UnsupportedPosMapping, not a silent cast. Frozen source tuple/translation dictionary; count correctly mapped, rejected, lossiness and downstream lookup. Control: the schema is the same; edge: the old NOUN=7 is not obliged to mean NOUN now. This contract control does not state that the runtime does a cast now; the ordinary migration stage is CONDITIONAL until an actual importer.

<a id="s-9"></a>
### P43.9 — E25 learned POS-bigram classifier versus its rule baseline

A: PredictByRules; B: SemanticCompiler.PatternClassifier of project 12, Train on the same TRAIN POS sequences, Jaccard POS bigrams, k=3, the former vote. The input is a given POS sequence, gold one of eight structures; NOUN, VERB, NOUN→SVO and NOUN, NOUN, VERB→SOV. Separate the template families before the extension by ADJ; 160/32 and .3438→.875 are a supplied archive. Control: the untrained fallback separately, shuffled labels only TRAIN; unknown pattern and repeated POS are edges. This is a real trainable classification by given features, not an automatic extraction of POS and not the E26 static dictionary.

<!-- BEGIN book-math-2026-10-22:p43-9-pos -->
<a id="book-math-p43-9-pos"></a>
#### Why E25 carries a structural lesson over between different words

**Example and the actual mechanism.** «Она читает книгу» (she reads a book) and «Он проверяет отчёт» (he checks the report) have one sequence PRON, VERB, NOUN. E25 gets already given parts of speech and stores training sequences with structure labels. Three nearest neighbours vote for the answer; the distance is Jaccard over the set of **directed neighbouring POS pairs**. Therefore a replacement of words keeps the structural pattern, while PRON, NOUN, VERB gives other pairs.

**The exact mathematical link.** The book G. Cirrincione, *Mathematical Theory of the Transformer*, Vol. I, 15.05.2026, Proposition 1.19 (printed pp. 15–16 / PDF pp. 51–52) links the distance matrix with the geometry of features:

$$
B=-\tfrac12 HDH,\qquad B=PP^\top,\qquad
\|p_i-p_j\|^2=B_{ii}+B_{jj}-2B_{ij}.
$$

Here in the book $D$ contains the squares of Hellinger distances, $H$ centres the points; an exact representation requires a sufficient dimension. [The source of the book](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/math-theory/giansalvo-transformer-vol1/SOURCE.md). For E25 we use **another** geometry: a binary vector $\phi(s)$ marks the presence of each directed POS bigram. Directly from the definition of the sets, at a non-empty union:

$$
J(s,u)=
\frac{\phi(s)^\top\phi(u)}
{\|\phi(s)\|_1+\|\phi(u)\|_1-\phi(s)^\top\phi(u)},
\qquad d(s,u)=1-J(s,u).
$$

The scalar product counts the common structural features. This is a link through the geometry of the representation, **not an application of the MDS theorem to kNN**. Jaccard is symmetric, although the pairs PRON→VERB and VERB→PRON themselves differ. The set of bigrams does not keep the whole order and the multiplicity of repeats.

**Why less training may be required.** One saved pattern serves a whole class of phrases with a common structure, instead of a separate entry for each set of words. This is a reuse of memory; there are no neural gradient steps in E25. The statement about a smaller number of necessary lessons remains an explanation of the mechanism: this launch did not measure the curve of quality against the size of TRAIN.

**What really came out.** [The archive E25 of 01.05.2026](../../../../../35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json): 160 synthetic sequences, 128 TRAIN and 32 validation; rule baseline 0.3438 (11/32), kNN 0.875 (28/32), the hard subset 0.8571 on 28 cases. [The classifier](../../../../../12.SemanticCompiler/Translation/PatternClassifier.cs) and [the runner](../../../../../35.ExperimentsV2/Experiments/E25PatternClassifier.cs) show that 0.4 → 15.4 ms is the time of obtaining 32 answers **after Train**. This is a gain of the accuracy of the classification of ready POS on this template panel, not a speed-up of training, not a full translation and not a check of new independent families. The archive is not a new execution of P43.9 or a proof of the connection of the learner to the present production consumer.
<!-- END book-math-2026-10-22:p43-9-pos -->

<!-- BEGIN book-math-pass2-2026-10-22:p43-md-source -->
<a id="book-math-p43-md-source"></a>
**The direct MD primary source for the explanation of E25:** [Proposition 1.19, printed pp. 15–16 / PDF pp. 51–52](https://github.com/lubochka/xiigen-planning/blob/6e062c9709fce91bc3065949b14ed87fc961779f/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0051-0063-ch01-geometry-normalisation-and-residuals.md#proposition-1-19); [the Russian explanation of the geometry and of the limits of MDS](https://github.com/lubochka/xiigen-planning/blob/6e062c9709fce91bc3065949b14ed87fc961779f/llm%20mvp/math-theory/giansalvo-transformer-vol1/notes/05-information-optimal-position-and-mds.md). These links reveal the source of the already given mathematical analogy; the data of E25 do not change.
<!-- END book-math-pass2-2026-10-22:p43-md-source -->

<!-- BEGIN book-math-pass3-2026-10-22:p43-useful-invariance -->
<a id="book-math-p43-useful-invariance"></a>
#### Which replacement of words E25 can merge into one structural lesson

In the replacement «Она читает книгу» (she reads a book) → «Он проверяет отчёт» (he checks the report) the vocabulary changes, but PRON–VERB–NOUN remains. For the task of recognizing this structure the replacement $g$ is admissible: our formalization has the form $\phi(gx)=\phi(x)$ at the same right label. One pattern of memory can therefore serve different words with ready right POS.

**The link with the new chapter.** [Formula (5.16) and Remark 5.16](https://github.com/lubochka/xiigen-planning/blob/3eaff8094b8f6c4d478fd8a5cd378c5aac7c28ec/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0172-0178-ch05-refinements-equivariance-and-stability.md#equation-5-16), G. Cirrincione, Vol. I, printed pp. 138–139 / PDF pp. 174–175, describe the limit of prediction at an invariant final representation. Our application to E25: the merging is safe for the given task when it keeps the right label; at a merging of different labels an ambiguity arises, analysed in [P16](P16-semantic-order-roles.md#book-math-p16-information-limit). This is a link by the logic of information, not a theorem of the book about kNN.

**Which structure is kept.** For two different orders the code builds the sets:

$$
B_{\mathrm{SVO}}=\{(\mathrm{PRON},\mathrm{VERB}),(\mathrm{VERB},\mathrm{NOUN})\},\qquad
B_{\mathrm{SOV}}=\{(\mathrm{PRON},\mathrm{NOUN}),(\mathrm{NOUN},\mathrm{VERB})\}.
$$

At $d=1-J$ these sets have $d=1$, and two identical POS sequences $d=0$. This is our computation of the features: the symmetric distance compares directed pairs. The set does not keep the multiplicity and the whole order of a long sequence.

**What the archive confirms.** [E25 raw](../../../../../35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json), [the classifier](../../../../../12.SemanticCompiler/Translation/PatternClassifier.cs) and [the runner](../../../../../35.ExperimentsV2/Experiments/E25PatternClassifier.cs): 160 synthetic sequences, 128 TRAIN, on 32 validation 11/32 for the fixed rules and 28/32 for the memory. The baseline rules **already take into account the position of the verb**; this is not an A/B «bag versus bigrams». The result refers to the classification of ready POS on a template panel. The curves of the required number of lessons and of the training time were not measured; the transfer to independent families and a full translation are not proven by this.
<!-- END book-math-pass3-2026-10-22:p43-useful-invariance -->

<!-- BEGIN book-math-pass9-2026-10-23:pos-exam-boundary -->
<a id="book-math-pass9-pos-exam-boundary"></a>
#### Clarification of 23.10.2026: a familiar structure and the transfer to an unfamiliar one are different checks

**A human example.** If a student has already solved the template PRON–VERB–NOUN, a new phrase with the same template can be read from the same memory. A success on a completely new POS sequence requires a separate check. [The explanation of the invariance above](#book-math-p43-useful-invariance) shows why identical features can serve different words; by itself it does not prove a transfer to an unfamiliar structure.

In the fresh `PQ01/attempt-0001` [all input sequences](https://github.com/lubochka/llm_mvp_core/blob/ff6ed114e49f275da50891b8dd13e9d9288a8692/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/fixture.json), [the raw answers of A](https://github.com/lubochka/llm_mvp_core/blob/ff6ed114e49f275da50891b8dd13e9d9288a8692/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/A/arm.json) and [B](https://github.com/lubochka/llm_mvp_core/blob/ff6ed114e49f275da50891b8dd13e9d9288a8692/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/B/arm.json) are available. **Our repeated count**: take the first `Split=128` rows of `Rows` as TRAIN, the other 32 as EXAM; check the exact match of `PosSeq` with TRAIN, then add up the right answers before/after inside each group. Of the 32 check rows 26 contain an already met sequence with the same label; there are 6 unfamiliar sequences.

| EXAM group in the new PQ01 | Before Train | After Train |
|---|---:|---:|
| The sequence is already in TRAIN | 9/26 | 26/26 |
| The sequence is not in TRAIN | 2/6 | 2/6 |
| The whole panel | 11/32 | 28/32 |

The A/B answers match. The total gain of 17 right answers falls entirely on the familiar group. In the unfamiliar group two answers became right and two stopped being right, therefore its total did not change. This is a useful reading of the trained memory on the given panel; **a positive gain of generalization to new POS sequences is not established here**. The result also does not prove a smaller number of necessary lessons.

The clarification refers exactly to the new PQ01. The match of the final 11/32 and 28/32 with the archive E25 of 01.05.2026 does not prove the identity of its concrete rows; the found intersection TRAIN/EXAM is not carried over automatically to the old archive. The separate factor [PQ01](https://github.com/lubochka/llm_mvp_core/blob/ff6ed114e49f275da50891b8dd13e9d9288a8692/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md) builds the set of bigrams of the query once at `Predict`: its saving of allocations refers to obtaining answers, not to a speed-up of Train. The mathematical possibility of reusing features and a proven transfer to independent structures remain different levels of conclusion.
<!-- END book-math-pass9-2026-10-23:pos-exam-boundary -->

<a id="s-10"></a>
### P43.10 — E25: text→POS separately from the classifier

A: the actual SemanticCompiler29.InferPos on the same words; B: independent given POS labels in the controlled component input at an unchanged classifier. This diagnoses the loss of information text→POS and does not declare B an automatic parser. A contrast of an interrogative and a VSO pattern, absent/unreachable by the supplied source; gold POS/structure is given before the answers. An ordinary automatic B is CONDITIONAL until a concrete provider of the same enum. Control: a simple SVO; edge: a homonym. Count POS errors, pattern errors and the cost of the provider separately.

<a id="s-11"></a>
### P43.11 — The E25 label reaches the unchanged fusion consumer

**Clarification of the primary source 14308 (21.10.2026).** This is an already known difference of two recipients, not a new POS hypothesis: [12.SemanticCompiler/Translation/PatternClassifier:34–86](C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs:34) stores the real Train examples in _train and uses k3/Jaccard bigrams; [29.SemanticCompiler/Translation/PatternClassifier:23–65](C:/Projects/llm_mvp_core/29.SemanticCompiler/Translation/PatternClassifier.cs:23) outputs rules without Train. The real fusion now creates exactly SemanticCompiler29 and uses its label with the coefficient 0.20: [LlmIngredientLogicalUnits:213–245](C:/Projects/llm_mvp_core/18.CapabilityTraining/LlmIngredientLogicalUnits.cs:213). In [E25PatternClassifier:21–43](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E25PatternClassifier.cs:21) GenerateExamples160 is split into 128TRAIN/32val; Train is performed before the measurement of Predict. The historical 11/32→28/32 refer to this POS-sequence classifier, and 0.4→15.4ms to the reading of 32 answers after Train, not to the price of training. The success of E25 must not be carried over to the current project29 consumer, and its one rule label must not be declared trained. Text→POS and the string/int label schema remain explicitly separate contracts; the PQ01 cost factor does not correct this wiring automatically.

A: the actual TransformerEmbeddingKnnLogicalUnit ScoreCandidates with the label from the SemanticCompiler29 fixed rules. B: the same corpus, candidates, BM25/cosine/bonus .20 and frozen state, but the label from the trained E25 classifier at an explicit schema-compatible text→POS binding. The controlled variant uses the given POS of the query and of each candidate; the text stage is CONDITIONAL until the binding; NormalizeRoots does not create it by itself. Two answers with equal semantic scores: one keeps the source order, the other changes the roles; the gold of correctness is independent of the label. Control: the label is identical in A/B, and a wrong candidate with a right structure. The choice of the answer, false boosts and time separately from pattern accuracy; there is no neural update.

## Direct sources

- [../17-positive-pos-knn-versus-production-rules.md:1](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/17-positive-pos-knn-versus-production-rules.md:1>) — The historical POS memory and production rules.
- [23-MICRO-LEXICON-COOCCURRENCE-PROXY.mjs:8](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-MICRO-LEXICON-COOCCURRENCE-PROXY.mjs:8>) — The attached model of cooccurrence dog→«лает» (barks), not a native result.
- [23-INDEPENDENT-LANGUAGE-ROUTING-POS-AND-CROSS-CLAUSE-GAPS-2026-10-16.md:37](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-INDEPENDENT-LANGUAGE-ROUTING-POS-AND-CROSS-CLAUSE-GAPS-2026-10-16.md:37>) — prevConcept is kept across the boundary of a sentence.
- [23-INDEPENDENT-TATOEBA-QUALITY-SCORER-LEXICON-CACHE.md:39](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-INDEPENDENT-TATOEBA-QUALITY-SCORER-LEXICON-CACHE.md:39>) — Induced word lexicon switched on/off.
- [23-INDEPENDENT-TATOEBA-QUALITY-SCORER-LEXICON-CACHE.md:43](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-INDEPENDENT-TATOEBA-QUALITY-SCORER-LEXICON-CACHE.md:43>) — Induced phrase mappings separately from the word lexicon.
- [23-INDEPENDENT-LANGUAGE-ROUTING-POS-AND-CROSS-CLAUSE-GAPS-2026-10-16.md:27](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-INDEPENDENT-LANGUAGE-ROUTING-POS-AND-CROSS-CLAUSE-GAPS-2026-10-16.md:27>) — Non-RU NOUN/UNKNOWN: a controlled distinguishing representation.
- [23-NEW-E26-POS-CONTEXT-TO-LEARNED-UNIT-2026-10-16.md:17](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-E26-POS-CONTEXT-TO-LEARNED-UNIT-2026-10-16.md:17>) — Transfer of POS-before/after into a trainable word-map key.
- [23-NEW-E26-POS-CONTEXT-TO-LEARNED-UNIT-2026-10-16.md:30](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-E26-POS-CONTEXT-TO-LEARNED-UNIT-2026-10-16.md:30>) — Numeric POS enums of different schemas must not be transferred directly.
- [25-MICRO-E26-POS-CONTEXT-CAUSAL-EXPERIMENT-2026-10-16.md:31](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/25-MICRO-E26-POS-CONTEXT-CAUSAL-EXPERIMENT-2026-10-16.md:31>) — Six controlled POS tuples; not a linguistic oracle.
- [26-HISTORICAL-RUN-EVIDENCE-AND-RP01-CAUSAL-BOARD-2026-10-16.md:11](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/26-HISTORICAL-RUN-EVIDENCE-AND-RP01-CAUSAL-BOARD-2026-10-16.md:11>) — The E25 result and the boundary of the metric.
- [../17-positive-pos-knn-versus-production-rules.md:19](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/17-positive-pos-knn-versus-production-rules.md:19>) — POS-bigram learner, fixed classifier and fusion caller.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d04"></a>
## D04 — check profile: EN→RU

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→RU.

**Input/gold:** EN→RU: book a flight → «забронировать рейс» (book a flight); read a book → «читать книгу» (read a book). POS book=verb/noun; an identical context-free word key does not distinguish this pair.

**Applicable subcases:** P43.1 [The contrast EN book directly corresponds to the task; the language of the component is fixed]; P43.2; P43.4; P43.5; P43.6; P43.7; P43.10.

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D04; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D04):** preserved roles, negation, modality and entities; critical distortions; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: `may not` requires a given context; names with punctuation and an unknown name do not permit losing the negation.

<a id="d05"></a>
## D05 — check profile: RU→EN

**Topic of the training (domain):** Translation.

**Task / language / direction:** RU→EN.

**Input/gold:** RU→EN: «Она пила воду» → She drank water; «Острая пила» → A sharp saw. One source token «пила» has POS verb/noun. For .3 «ошибка. записать» (error. record) versus «ошибка записать» (error record) with a separately given discourse gold.

**Applicable subcases:** P43.1 [CONDITIONAL for this language/caller: the concrete POS contrast is stated below; an available context-aware owner and an independent gold are required]; P43.2; P43.3; P43.5; P43.7 [CONDITIONAL: the same POS-key producer and training tuples]; P43.8 [CONTRACT_ONLY; an ordinary importer is not established]; P43.10.

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D05; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D05):** polarity, tense, roles, numbers; false acceptance and independent translation; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: «не обязан открывать» (is not obliged to open) versus «обязан не открывать» (is obliged not to open); number 12 against 21. A permutation of whitespace is a control without a new law.

<a id="d06"></a>
## D06 — check profile: POS, morphology and relations

**Topic of the training (domain):** Natural language: grammar and morphology; the concrete language sets the material of the chosen source.

**Task / language / direction:** Tagging of parts of speech, morphological features and relations; the language is fixed for the concrete material.

**Input/gold:** EN: book a flight / read a book → book=verb/noun. RU: «Она пила воду» (she drank water) / «Острая пила» (a sharp saw) → «пила»=verb/noun. HE: הוא קרא ספר / ספר את הכיסאות → ספר=noun/verb. ES: yo bajo las escaleras / el techo bajo → bajo=verb/adjective. The gold of the language is confirmed before the experiment. Cooccurrence dog→«лает» (barks) and the carry-over «ошибка. записать» (error. record) are separate subcases.

**Applicable subcases:** P43.1 [The contrast EN book directly corresponds to the task; the language of the component is fixed]; P43.2; P43.3; P43.6; P43.7; P43.8 [CONTRACT_ONLY; an ordinary importer is not established]; P43.9; P43.10.

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D06; the other translation Units are frozen. The real POS/structure is measured, then separately its use by the translator. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D06):** POS/morph features exact tuple, relation direction, false family merges, abstention on ambiguity; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown form, one family with different roles, the context is absent; the language subpanels are not merged into one percentage.

<a id="d11a"></a>
## D11a — check profile: HE→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** HE→EN, a conditional profile.

**Input/gold:** HE→EN: הוא קרא ספר → He read a book; ספר את הכיסאות → Count the chairs. ספר is noun/verb. An independent Hebrew POS gold and the same context-aware owner are necessary; the existence of the Russian rule does not prove them.

**Applicable subcases:** P43.1 [CONDITIONAL for this language/caller: the concrete POS contrast is stated below; an available context-aware owner and an independent gold are required]; P43.2; P43.6; P43.7 [CONDITIONAL: the same POS-key producer and training tuples].

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D11a; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D11a):** polarity, subject, action, tense, losses of Hebrew Unicode and wrong-target-language; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown name, RTL punctuation, diacritics variants; gold is checked by a native speaker/a reliable source before the comparison.

<a id="d11b"></a>
## D11b — check profile: EN→HE, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→HE, a conditional profile.

**Input/gold:** EN→HE: book a flight / read a book. POS book=verb/noun; the target respectively להזמין טיסה / לקרוא ספר. The gold target and the reachability of the English POS owner through the EN_HE caller are conditional.

**Applicable subcases:** P43.1 [CONDITIONAL for this language/caller: the concrete POS contrast is stated below; an available context-aware owner and an independent gold are required]; P43.2; P43.6; P43.7 [CONDITIONAL: the same POS-key producer and training tuples].

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D11b; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D11b):** polarity, agreement by the given context, actual Hebrew target and Unicode integrity; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the gender/referent is given by the context; the absence of Cyrillic does not prove Hebrew. A Spanish answer is a negative control of the target language.

<a id="d12a"></a>
## D12a — check profile: ES→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** ES→EN, a conditional profile.

**Input/gold:** ES→EN: yo bajo las escaleras → I go down the stairs; el techo bajo → the low ceiling. bajo=verb/adjective. A Spanish POS gold and a real context input of the same owner are needed.

**Applicable subcases:** P43.1 [CONDITIONAL for this language/caller: the concrete POS contrast is stated below; an available context-aware owner and an independent gold are required]; P43.2; P43.6; P43.7 [CONDITIONAL: the same POS-key producer and training tuples].

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D12a; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D12a):** polarity, past tense, subject and the meaning of the diacritics; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: diacritics, an admissible null subject with a known referent, an unfamiliar name; a Russian input is not ES→EN.

<a id="d12b"></a>
## D12b — check profile: EN→ES, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→ES, a conditional profile.

**Input/gold:** EN→ES: book a flight / read a book → reservar un vuelo / leer un libro. POS book=verb/noun; check the actual use of POS at the choice of the lexical mapping.

**Applicable subcases:** P43.1 [CONDITIONAL for this language/caller: the concrete POS contrast is stated below; an available context-aware owner and an independent gold are required]; P43.2; P43.6; P43.7 [CONDITIONAL: the same POS-key producer and training tuples].

**This mechanism:** The specified POS/cooccurrence/context owner gets the material of the profile D12b; the other translation Units are frozen. For this direction an actual path from the Executor to the same owner is required; the presence of another language memory is not enough. The gold of the direction and the real source of the context are fixed. Without this the product stage is conditional. Check an error of role/negation in the model's own output, not in chosen. The subcase .2 uses a controlled unambiguous alignment labelling of exactly the language of the profile; EN dog→«лает» (barks) is not passed off as an RU/HE/ES measurement. The subcase .3 applies only to the really reachable Russian rule prevConcept (D05/D06); in other source languages this specific stem is not an established trigger.

**M(D12b):** polarity, tense, subject, target language, admissible grammatical variants; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a Spanish against a Hebrew target with a common source signature; exact-match does not penalize the variants allowed in advance.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** The subject topic of the source documents is not established; in the conditional example, facts about the status of the project Cedar.

**Task / language / direction:** An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** A query and two saved answers about who causes the action: actor→verb→object versus object→verb→actor; the checked gold of the answer and the POS tuple separately. The real phrases and the admissible text→POS binding are fixed before SEALED.

**Applicable subcases:** P43.1; P43.2; P43.7; P43.11.

**This mechanism:** Only .11: CONDITIONAL until a schema-compatible POS input at the real LlmIngredient consumer. .1–.10 are not carried over here automatically.

**M(D09):** the right saved answer, false structural boosts, coverage, time and memory; labels are an intermediate metric; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: no seeds, stale seeds, two conflicting dated documents, a short useful item after a too long one; the absence of knowledge admits a refusal.

## Branches not included

D10, D13, D14, D01, D02, D03, D07, D08: The other profiles are not inputs of the specified translation/POS component. Its linguistic token/pattern schema is not equal to Roslyn AST, SQL AST, layout or orchestration trace; a transfer through a new producer would be a separate mechanism not yet given.

## Historical prompt and the originally planned evidence

This section keeps the original setup. Its commands do not assign a repeat of the recorded experiment. For the present assignment use the current entry of the card and its own Q row of [the index](00-execution-index.md); the scientific result, the repair of an artefact and the acceptance of a transfer are different kinds of work.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P43-contextual-pos.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.
>
> **Wait for the result in this task:** after ISSUED/WAITING the next step is a regular blocking/event wait of the original handle, after terminal exit and raw, then the report. Do not end the turn with the phrase "I am waiting / I will report later" and do not count a promise of a notification as a proven continuation. Do not create an additional background waiter/monitor, a polling loop, a summary script, a manifest or other work "while we wait", do not launch agents/the next experiment. Observe no-poll/no-sleep of the provider; discovery and a confirmed wait from contract 31, without invented tools. A proven external blocker is INCOMPLETE with the handle kept, without relaunch. STOP/NEXT from Luba are immediate.

> **Without an unnecessary choice on repeated training:** use a fit saved training result automatically. Do not propose to train the model anew because of a late validation/writing error; do not ask whether the user prefers to keep an already paid result. First check the current receipts: do not repeat already performed recovery and A/B. A minimal fitness check stays; an absence of the necessary state is recorded honestly. A mandatory check or RNG/optimizer restore missing in the code is an implementation defect, not a permission to remove the condition; use only the explicitly assigned compatible mode of the card.

«A self-sufficient entry: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1: AGENTS/CLAUDE and the full skill stack); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2: roles); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md (applicability and failures). Only the ID/stage directly assigned by the user; a documentary order does not permit a launch. The full card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P43-contextual-pos.md is mandatory. The default model of the session, without an override. Only the assigned row of the single index and its ready host/data/commands; return what is missing to the author, do not design it and do not look for a replacement. A documentary order does not permit runtime. On «заканчивай и переходи» (finish and move on) immediately NEXT without formatting/review/retry/Git of the previous one; on «остановить всё» (stop everything) cease all work and keep raw/partial. The report at the assigned path in Russian; a useful measured effect is a success of its axis with the deteriorations next to it. Execute only the directly assigned row of the single index and its concrete recipe; this reference P card does not assign a launch by itself. Before the execution record P43, one specified subcase and one check profile (D section). Use only the named mechanism and its A/B; keep the original state/data/tokenizer hashes, an identical panel and the real raw outputs. First show the distinguishing condition, the negative control and the edge, then the subject result. Fill in M separately for this check profile, including the model total/trainable layers and the Unit/Flow levels before/after. Show any useful effect and the price. If caller/schema/gold is missing, name the concrete dependency. Do not substitute the reference for the result and do not extend the permitted program. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not obligatory. Show all other changes and deteriorations next to it; a local effect is recognised as a local success without mandatory repeated runs. Do not call a correction of the meter a physical speedup. Before the execution, show how the checked section is linked to training or to the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded. Enter the actual observations into the already assigned passport. Return a missing project, inputs, method or command to the author of the card; do not look for a replacement and do not change the experiment. When the order is for design only, prepare the card; when the order is for execution, continue without asking again about the ID, path or SHA. Name an unresolvable missing input exactly.».

The formula/model of the algorithm is a **simulation**; its time is not a native cost. Artificial inputs are admissible for a real component, but its measured state/output must be real. Training of memory and a neural update are reflected separately. The future package: raw cases and gold, state deltas, actual caller trace, measurements M and the list of gained/lost cases; at the time of the original design these artefacts had not been obtained yet; the current recorded result is stated in the Q row of the index, and the availability and fitness of the concrete files are checked separately.
