# P102. Teacher forcing and own decoding

<a id="current-p102-evidence"></a>
## Clarification of 16 November: what remained after the repair of the reader

**A repeat of the experiment is not assigned.** PRIMARY is recorded. The repair of the common criterion Q53 was performed in `269916f26d1`: the calibration and the reading of the answer call `P102AnswerCriterion.Decide`. The instruction below «the calibration/actual scorers differ» describes the former code. The old JSON were not rewritten and did not get new fields. An exact match with the reference is not an evaluation of all admissible paraphrases; do not add a separate semantic evaluation to the already closed repair.

By a fresh reading of the saved `metrics.json`, `before.json`, `after.json`: under the reference prefix EXAM36→37/47 is a useful improvement of this indicator, +2.13 percentage points. The own answer before and after is identical: «It writes 10 because postfix increment assigns the old value to y.» with x=20; correct full EXAM answers 0→0, TRAIN1→1. Seven is the length of the common beginning of the re-encoded text, not the number of all correct decisions of the generator. EXAM NLL1.5593541→1.5593718 deteriorated by 0.00114%; TRAIN NLL improved by 0.509%. This is a limited result, not a new growth of the quality of free generation.

**The mathematical boundary for the next card.** The phrase of the historical report «two sides receive backward, the third is held by nothing» does not prove the absence of a gradient of the other tokens. In [DpoTrainer.BackwardLogProbs](../../../../../11.DPO/DpoTrainer.cs) `upstream × (oneHot(target) − softmax)` is computed over the whole vocabulary of the evaluated position. The unnamed tokens have a contribution through the normalization; the opposite contributions of the two branches may cancel. The absence of a separate correct third answer in a lesson is a different question. Do not choose a new loss function by one erroneous answer and do not exclude the unnamed vocabulary logits from backward.

**Good:** reuse the published Q53, name both different metrics and check the found explanation by the derivative. **Bad:** repeat the training for the sake of new report fields, call 37/47 the quality of the own answer, or declare a new «repair of the gradient» out of two backward calls. [The full analysis of the code, tests and the minimal acceptance](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-student-generation-and-test-boundaries.md>).

<!-- POSTMERGE-HARDENING-2026-11-02:START -->
## M02/M04 — an identical unit of comparison and a real acceptance

The saved 37 teacher-forced positions and the 7 matching re-encoded tokens remain different quantities. The new byte-admission rule is checked by the generated IDs and the whole decoded sequence, not by separately restored characters. The actual scorer must detect an unlawful terminal suffix and keep a lawful Russian answer. A new .cs test or exit0 of a separate codec helper does not rename the original experiment into an accepted ordinary generation.

Basis and the chosen repair: [plan 127](../../fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The original results and the learning doses are kept. The controls of the implementation do not add hidden Train/Read to the scientific passport; their cost and scope are given separately.
<!-- POSTMERGE-HARDENING-2026-11-02:END -->

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit teacher-forced/own prefix:** the same learned state and the own corpus are read by A with the gold prefix and by B only with the prompt and the own rollout. Measure the positive learned readout and the errors of the accumulation of the prefix by the unchanged gold; do not pass gold into B. Only the assigned greedy mode and budget; decoder unknown/EOS/UTF8 and stochastic fixtures are not added.

**The original address from the passport:** `03.TransformerModel/LlmModel.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**Currency of PRIMARY P102:** the actual status is taken from its own Q row of [the live index](00-execution-index.md); there it is already RESULT_RECORDED. The DESIGNED/SHALL_IMPLEMENT below is a historical passport, not a permission for a repeat. The saved indicators and the current reader were checked in the clarification of 16 November above; there is no independent new run; the other subcases are not declared executed.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- POST107-CODEX-AUDIT-2026-11-02:START -->
## The valid clarification POST107 — The full own answer and the honest sensitivity of the grader

**Check `POST107-P102`. WRONG:** call teacher-forced36→37/47 a correction of the free EXAM answer, or accept the first correct fragment as a full explanation of postfix. **CORRECT:** `LlmModel.Forward` under the gold prefix and `TextGenerator.GenerateDetailed` under the own prefix remain separate readers of one S0/S1. Keep the literal prompt, the generated IDs/text, the first divergence, the stdout claim and the explanation of the old-value semantics. The re-encoded prefix length7 is not the same metric as the 37 teacher-forced tokens; the free wrong answer with 10 instead of 20 is kept in the result.

**An honest and a corrupted control.** The scorer must accept an independently correct formulation about stdout20 and the old value of postfix, then reject a copy of the actual answer with 20→10 or with a wrong reason at the same prompt. The data of the answer change; the scorer itself and the oracle are unchanged; the mutation name is not passed and false is not substituted. A positive first response token checks an identical prefix of A/B, but does not replace full-answer correctness. Retention refers to the same trained S1 before any reload, not to a re-created S0.

**Limit and budget.** The historical 1 update, 2 Backward, ≤192 Forward and 4 generation are kept; the technical correction scorer/receipt does not permit a repeat of this trajectory. A zero semantic accuracy and an unproven acquisition are not corrected by renaming a partial metric or by a new gold prefix in the decoder.

The basis and the common order of the check: [audit POST107](../../fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md) and [instruction 41](../codex-41-post107-executor-checks-2026-11-02.md). This top block refines only the named evidence and the future acceptance; the original text/results below are kept, the queue and the launch permission do not change.
<!-- POST107-CODEX-AUDIT-2026-11-02:END -->

<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The correction of the measurements of the saved P102

**Check `POST102-P102`. WRONG.** 37/47 and 7/47 are one accuracy with a fivefold gain; Trim==gold calibrates StartsWith; cap46 holds the canonical EXAM47.

**CORRECT.** RESULT_RECORDED is kept; the measurement/causal claims are NEEDS_FIX. TF36→37 are all correct positions; own7 is the re-encoded prefix. All 4free texts are identical, and EXAM still says 10 instead of 20. A new ability is not proven; the first chosen ID is known; the full actual trace is unknown.

**Addressed acceptance.** Apply R01–R04 to the saved evidence without Train: the shared callable accepts the canonical/a correct paraphrase and rejects a contradicting tail; do not mix the unnamed argmax4/6 with strongest-unnamed1/9. Take into account 6build/4runtime, the partial input manifest and the moments NOT_MEASURED after step1. A full trace/cap replay only by a separate bounded continuation from S0/S1; the historical cap/raw are unchanged.

Apply [the single context 40](../40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](../../fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- POST101-AUDIT-2026-11-02:START -->
## The current clarification of the acceptance — 2 November 2026

**The named check `P102-TEACHER-FORCING-VS-FREE-GENERATION`.** Basis: [audit 117](../../fixes-based-on-experiments/117-post101-transfer-and-experiment-audit-2026-11-02.md) and [plan 118](../../fixes-based-on-experiments/118-post101-addressed-repair-plan-2026-11-02.md), core `3194310941c428ef9a5e643c4dc9d7ad7d15447e`.

**WRONG — the error that must be excluded.** A correct teacher-forced score or a lowered objective means a correct free generation.

**CORRECT — the valid contract.** Show both named modes on the same checkpoint, with identical RowId/gold and a separate teacher input. P101 demonstrates a loss gain with an EXAM regression.

**Addressed acceptance.** Gold does not get into the free-generation prompt; the actual tokens/stop reason, TRAIN/EXAM gained/lost and the UTF-8 terminal policy are kept. The ASCII whitelist is not extended to the whole vocabulary; the former budget remains. The late reconciliation 03714d8: the constraint must reach the greedy argmax and the stochastic choice; one mask or an overload that is not called does not close the ordinary consumer. A learned-BPE single-token roundtrip does not replace the validity of a multi-token UTF-8 prefix.

This clarification limits the conclusion and sets the check of the named boundary. It does not launch PRIMARY, does not raise the dose, does not rewrite the saved raw and does not permit a repeat of Train for the sake of the report. The execution and NEXT are taken from [the index](00-execution-index.md); the ordinary product consumer and the experimental host are qualified separately.
<!-- POST101-AUDIT-2026-11-02:END -->


<!-- POST88-AUDIT-2026-11-01:START -->
## Clarification after experiment 88 — The actual prefix of each reading

**Ground and the error that must not be repeated.** Teacher-forced and greedy streams may keep an identical prompt name with a different visible context; the audit must see the token IDs at each step.

**The checked requirement.** Keep the model-visible prefix and the generated/gold provenance for each token decision. The gold prefix is permitted only to scorer A; the B consumer receives its own prefix. One state is linked by the actual payload hashes, and the additional parity/scoring forward are part of the common ledger.

**The limit of the conclusion and of the execution.** A change of the way of reading is not equal to a new skill; acquisition is compared before/after on the same form of readout. It is forbidden to present 2 different scorers as 2 different trained models.

This addition has priority only in the named area. It does not increase the training budget, does not change PRIMARY/NEXT and does not assign a repeat of the completed experiment. The common accounting of all calls, the signature of the evaluated project instances and the correcting receipts: [contract 39, §11](../39-transfer-evidence-contract-2026-10-30.md#11-addition-after-p88--the-actual-budget-the-input-and-the-sensitivity). Evidence and the exact remainder: [113](../../fixes-based-on-experiments/113-post88-transfer-and-experiment-audit-2026-11-01.md), [114](../../fixes-based-on-experiments/114-post88-addressed-repair-plan-2026-11-01.md).
<!-- POST88-AUDIT-2026-11-01:END -->


<!-- AUDIT-2026-11-01:START -->
## Addition of the audit of 01.11.2026 — correctness under the gold prefix does not replace the own answer

**Addressed check `P102-PREFIX`.** A false confirmation: correct teacher-forced tokens or the substring 20 inside a foreign number are counted as an own explanation of postfix.

- Keep the actual prefix of each A/B step: B receives only the prompt and its own earlier IDs. The first divergence is checked on the common first prefix; later conditional scores with the gold prefix are not presented as the probability of the own rollout.
- The scorer separately checks the numeric stdout and the law of the old value of postfix; it admits another correct formulation, but not a substring match of 20 with 120. Empty/error/truncated output have separate outcomes and actual denominators.

**The limit of the conclusion.** One DPO update and two rows do not prove a generalization of the doc Student. The saved full outputs/IDs allow checking the report without a repeated native StepVector or a substitution of gold into the generation.

The clarification of the acceptance does not increase the budget and does not assign a new launch. Basis: [the audit of transfers and experiments of 01.11.2026](../../fixes-based-on-experiments/107-transfer-and-experiment-audit-2026-11-01.md).
<!-- AUDIT-2026-11-01:END -->

<!-- BEGIN PRIMARY-2026-10-27:P102 -->
## P102-PRIMARY-01 — teacher forcing and the own prefix of the trained doc Student

**Historical status of the original passport: DESIGNED / SHALL_IMPLEMENT; 27.10.2026; now only Markdown.** One subcase P102.1 is assigned in the domain C#: the explanation of postfix increment. This filled passport replaces the old prohibitions below «reference / does not assign a launch / OUT_OF_LEARNING_SCOPE / return the fields to the author» only for this PRIMARY. The other variants and the historical results are kept. The development and launch of a new host require a separate order to execute the program; the document does not issue such a permission.

**The native path and one factor.** `03.TransformerModel/LlmModel.cs::Forward` and `09.Inference/TextGenerator.cs::GenerateDetailed`. A: the score of each target under the gold prefix; B: a greedy rollout with the own prefix. An identical state for both readers at each stage S0-before/S1-after of the real DPO update, decoder temp 0/topK 0/topP 1/EOS=null; maxNewTokens 46 is fixed in advance, identical for both rows.

**TRAIN / EXAM / independent gold.** TRAIN is the full literal donor data.source.jsonl: C#12/.NET8 framing and snippet `int x=10; int y=x++; System.Console.Write(y);`; chosen=`It writes 10 because postfix increment assigns the old value to y.`. EXAM keeps the framing, but x=20; the independent gold is stdout20 and the return of the old value by the postfix increment. The candidate sentence replaces only 10→20. The gold prefix is permitted only to A; B receives one prompt.

**Model, tokenizer, start and restoration.** The exact S0 `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1`, bundle files and generation.json. V629, C2048, H512, L4, Q8, KV2, FF1408, q/v rank 8 alpha 16 dropout 0. Weights SHA256 `9da6b8ae5562481815f342b440e5adbee3942fd36a1c71aa68c37a2d9ff49496`; optimizer step 1000. The acquisition of one TRAIN row is proven. This trained S0 is the start of a new original AGC1 DPO step; the SFT optimizer1000 is not imported into the fresh DPO optimizer0. Policy/RNG the restored S0; the immutable reference is the original canonical B0 through AGC1 LoadModels, not S0. The native settings, the regular admission bridge and the update budget are pinned by program 36.

**The finite budget and consumer.** Mandatory: [DPO-NATIVE P102 from program 36](../36-diagnostic-learning-programmes.md): the original AGC1 single StepVector on the first postfix lesson from H512 S0, fresh DPO AdamW0→1, LR1e-5/decay.01, bootstrap0. Before and after: 2 full teacher-forced Forward and 2 own-prefix greedy generations≤46tokens each. In total 1 update, 2 Backward, ≤192 Forward (4 native policy/reference+4 teacher-forced+≤184 decode), 4 generations. S1 is common for both readers. Keep the training material, loss, step, adapter/moment delta and before/after logits, the actual generatedIDs, the first divergence, the whole text. No seed search; the gold prefix only for A. Deadline: build≤600s, runtime≤1200s, total≤1800s; the limit is a terminal partial, without raising the dose.

**Control, oracle and benefit.** The first response token has an identical prefix in A/B, therefore the argmax must match. Another lawful formulation is assessed by the stdout and the postfix law; a token mismatch is not equal to a semantic error. The teacher-forced loss/token accuracy separately from the complete own-answer correctness and the divergence depth. This is a readout of S0-before and S1-after of one real native DPO update; the preservation of the former skill and the own rollout are assessed separately. A useful measured improvement of any assigned axis is a success of this axis with the deteriorations next to it; a growth of accuracy is not obligatory. Do not count 0→0 as a confirmation of training/retention, an absence of observation as zero, or a change of the scorer as an improvement of the model. The training part requires an actual state transition and a separate non-empty skill before/after according to program 36; a successful diagnostic by itself does not close the acquisition or the retention.

**The assigned implementation of the experiment.** The native original AGC1 training step and a reader of two modes with before/after forward/generation receipts. A does not pass the gold prefix to B. Only the future `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/Experiment.csproj`, `Program.cs`, narrow native adapters under `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/src/` and `Run-Experiment.ps1`; do not change the production source/tests. The original snapshot for this design is `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; pin the actual source hashes and the A/B patch before the first model call. The historical A, if stated, is an explicit experimental ablation on common dependencies, not a substitution of the current code by an old application.

**H / R / entry / receipt.** H=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201`; R=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/results/attempt-0001`; entry=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/Run-Experiment.ps1`. All three runtime files are SHALL_IMPLEMENT; an existing build/readiness of the command is not claimed. The script first creates an exclusive claim, checks the existing terminal receipt, then builds its Release host, restores the assigned state, executes exactly this bounded A/B/control program, saves the raw/state identities and returns a terminal exit code. The command after the implementation:

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/Run-Experiment.ps1"
```

**Status of the result.** The historical record of the design stage: «For this new PRIMARY no result was obtained in this documentary pass». Now the result is recorded in its own Q row of the index; this is not a command to repeat PRIMARY and not a confirmation of the fitness of each saved file. The absence of a commit does not prove the absence of someone else's/alias run; before the execution compare the receipt by this ID and the assigned H; do not re-issue the paid attempt. The contract of execution and reporting is [34-P-experiment-execution-contract](../34-P-experiment-execution-contract.md): the executor's model by default, a Russian report in R, STOP/NEXT, waiting for the same handle, without autonomous retries/a new run ID. Minimum raw: before/arms/after/metrics/status and report.md; actual calls, state/optimizer/RNG or an explicit «not applicable», gold separately from the consumer.
<!-- END PRIMARY-2026-10-27:P102 -->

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

**Recipient of the change:** The same frozen Student Forward/likelihood and TextGenerator.GenerateDetailed; only the source of the prefix and then a separate decoding factor differ. A probability output under the gold prefix is not an own answer.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P102.1 — Teacher-forced against self-prefix

**A:** teacher-forced next-token scoring under the gold prefix. **B:** a greedy rollout under the own prefix of the same frozen checkpoint. This is a diagnostic comparison of evaluation modes, without updates. Gold is used only in A/evaluator; B does not receive it. Record the first wrong token, the divergence depth, the chosen-token probability and the complete semantic answer. Control: the first output token has an identical input prefix; edge: the task has several lawful formulations; a token mismatch is not automatically a semantic error.

<a id="s-2"></a>
### P102.2 — Greedy against one sampling factor

**A:** temperature0 greedy. **B:** temperature0.7 with topK0/topP1; the seed set is fixed before the gold read, the same maxNewTokens/stop contract/checkpoint. One decoding factor changes, the others match. Show the distribution of results and calls, not choose the best one post-hoc. Control: highly peaked logits; edge: a wordy answer violates the law despite a correct beginning. A luckier sampled answer is an observed decode benefit, not a proof of new training.

<a id="s-3"></a>
### P102.3 — A universal response prefix at the same Student

A: the ordinary CodeDocumentationStudentGeneration.Generate. B: the same checkpoint and owner prompt, but tokenizer.Encode('It writes ') is fed as preselected response IDs, then the ordinary autoregressive continuation. Do not pass the correct number/reason or a new user prompt. Check the separate segmentation of BPE and the budget: the prefix is part of the common response limit. B0/C50 are separate frozen rows of a two-factor diagnostic table, without new updates; compare the effect of the prefix in each and the C50−B0 conditional gain. Control: an empty prefix; edge: token boundary/EOS and a correct prefix with a wrong reason. This is the availability of a conditional behaviour, not automatically training. The prefix 'It writes ' prescribes content and is applicable only as an intervention chosen in advance. For a method that only returns a number and writes nothing, a negative case is needed: take into account the false statement about writing caused by the prefix. It is not universal for C# methods. Only the C# owner/template source is confirmed; another profile is CONDITIONAL until its own TRAIN-only framing set in advance.

## Direct sources

- [01-PRIORITIZED-DIFFERENCES.md:11](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/01-PRIORITIZED-DIFFERENCES.md:11>) — DIF06: a small logit delta with an unchanged argmax.
- [01-PRIORITIZED-DIFFERENCES.md:16](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/01-PRIORITIZED-DIFFERENCES.md:16>) — DIF11: pair-margin and free utility differ.
- [10-INFERENCE-STOP-TOKENS-AND-UNIT-TRANSFER.md:17](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/10-INFERENCE-STOP-TOKENS-AND-UNIT-TRANSFER.md:17>) — The valid greedy consumer without verifiedEOS.
- [27-RP01-DPO-COMMON-PREFIX-GENERATION-GAP-2026-10-16.md:37](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/27-RP01-DPO-COMMON-PREFIX-GENERATION-GAP-2026-10-16.md:37>) — The actual response-token prefix, B0/C50 and the full budget.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d01"></a>
## D01 — check profile: C# documentation

**Topic of the training (domain):** Documentation.

**Task / language / direction:** Explanation of the behaviour of a C# method.

**Input/gold:** q0: `Console.WriteLine(2+3*4);`, y0 explains 14; q1: `Console.WriteLine((2+3)*4);`, y1 explains 20. The other parts of the framing are identical; the explanations include the correct reason.

**Applicable subcases:** P102.1; P102.2; P102.3.

**This mechanism:** There is a supplied RP01 neural setup; the teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D01):** correctly explained branches/applicable branches, full explanations, invented exceptions; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d03"></a>
## D03 — check profile: SQL

**Topic of the training (domain):** Programming language.

**Task / language / direction:** SQL: the meaning of the query, NULL and the composition of the result.

**Input/gold:** q0: `WHERE x IS NULL`, y0 returns the row with NULL; q1: `WHERE x IS NOT NULL`, y1 excludes it. The same fixed set of rows and SQL dialect.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D03):** the correct set of rows with multiplicity, preserved NULL/join conditions, critical losses of rows; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d04"></a>
## D04 — check profile: EN→RU

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→RU.

**Input/gold:** q0 `The payment is approved` / q1 `The payment is not approved`; y0 «Платёж одобрен» (the payment is approved), y1 «Платёж не одобрен» (the payment is not approved).

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** There is a supplied RP01 neural setup; the teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D04):** preserved roles, negation, modality and entities; critical distortions; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d05"></a>
## D05 — check profile: RU→EN

**Topic of the training (domain):** Translation.

**Task / language / direction:** RU→EN.

**Input/gold:** q0 «Платёж одобрен» (the payment is approved) / q1 «Платёж не одобрен» (the payment is not approved); y0 `The payment is approved`, y1 `The payment is not approved`.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D05):** polarity, tense, roles, numbers; false acceptance and independent translation; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** The subject topic of the source documents is not established; in the conditional example, facts about the status of the project Cedar.

**Task / language / direction:** An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** q0 source Cedar approved / q1 Cedar cancelled with one date; y0 confirms the approval, y1 the cancellation with a link to the corresponding source. The topic is the facts of these documents, not GraphRAG.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D09):** claims supported by the source/all claims, the current version of the fact, critical unsupported claims, retrieval recall; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d10"></a>
## D10 — check profile: TypeScript/Angular, conditional

**Topic of the training (domain):** Programming language.

**Task / language / direction:** TypeScript/Angular: semantics of the operators and the life cycle, a conditional profile.

**Input/gold:** q0 `0 ?? 7` gives 0, q1 `0 || 7` gives 7; y0/y1 explain the corresponding operator. A real neural TS scorer is needed.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D10):** contract cases 0/empty/null, correctness of lifecycle and DOM effects, critical errors; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d11a"></a>
## D11a — check profile: HE→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** HE→EN, a conditional profile.

**Input/gold:** q0 `דנה פתחה את הדלת` / q1 `דנה לא פתחה את הדלת`; y0 `Dana opened the door`, y1 `Dana did not open the door`.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D11a):** polarity, subject, action, tense, losses of Hebrew Unicode and wrong-target-language; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d11b"></a>
## D11b — check profile: EN→HE, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→HE, a conditional profile.

**Input/gold:** q0 `Dana opened the door` / q1 `Dana did not open the door`; y0 `דנה פתחה את הדלת`, y1 `דנה לא פתחה את הדלת`.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D11b):** polarity, agreement by the given context, actual Hebrew target and Unicode integrity; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d12a"></a>
## D12a — check profile: ES→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** ES→EN, a conditional profile.

**Input/gold:** q0 `Ana abrió la puerta` / q1 `Ana no abrió la puerta`; y0 `Ana opened the door`, y1 `Ana did not open the door`.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D12a):** polarity, past tense, subject and the meaning of the diacritics; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d12b"></a>
## D12b — check profile: EN→ES, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→ES, a conditional profile.

**Input/gold:** q0 `Ana opened the door` / q1 `Ana did not open the door`; y0 `Ana abrió la puerta`, y1 `Ana no abrió la puerta`.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D12b):** polarity, tense, subject, target language, admissible grammatical variants; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

<a id="d13"></a>
## D13 — check profile: Figma→HTML/CSS, conditional

**Topic of the training (domain):** Interface development: structure and layout of elements.

**Task / language / direction:** Figma→HTML/CSS: structure and layout of elements, a conditional profile.

**Input/gold:** q0 mobile requires one column / q1 mobile requires two columns; y0/y1 are HTML/CSS representations of the corresponding layout, valid in advance. A text score does not prove the rendered geometry.

**Applicable subcases:** P102.1; P102.2.

**This mechanism:** CONDITIONAL: the same neural Student caller is required for this material; The teacher-forced A sees the reference prefix, the own B does not; this difference is not masked by one word accuracy.

**M(D13):** DOM order, constraint/layout errors in px, accessibility of the label, overflows per viewport, visual divergences; teacher-forced CE, the first divergence, complete semantic utility and variability; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the control and edge of the chosen subcase are applied to the given input; do not change gold between A/B.

## Branches not included

D14, D02, D06, D07, D08: A typed KNN/Unit without a neural token stream is not this recipient. The profiles with the same token caller have conditional recipes above; the presence of their subject in another component does not prove the applicability of this mechanism.

## Historical prompt and the originally planned evidence

This section keeps the original setup. Its commands do not assign a repeat of the recorded experiment. For the present assignment use the current entry of the card and its own Q row of [the index](00-execution-index.md); the scientific result, the repair of an artefact and the acceptance of a transfer are different kinds of work.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P102-teacher-forced-decoding.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.
>
> **Wait for the result in this task:** after ISSUED/WAITING the next step is a regular blocking/event wait of the original handle, after terminal exit and raw, then the report. Do not end the turn with the phrase "I am waiting / I will report later" and do not count a promise of a notification as a proven continuation. Do not create an additional background waiter/monitor, a polling loop, a summary script, a manifest or other work "while we wait", do not launch agents/the next experiment. Observe no-poll/no-sleep of the provider; discovery and a confirmed wait from contract 31, without invented tools. A proven external blocker is INCOMPLETE with the handle kept, without relaunch. STOP/NEXT from Luba are immediate.

> **Without an unnecessary choice on repeated training:** use a fit saved training result automatically. Do not propose to train the model anew because of a late validation/writing error; do not ask whether the user prefers to keep an already paid result. First check the current receipts: do not repeat already performed recovery and A/B. A minimal fitness check stays; an absence of the necessary state is recorded honestly. A mandatory check or RNG/optimizer restore missing in the code is an implementation defect, not a permission to remove the condition; use only the explicitly assigned compatible mode of the card.

«A self-sufficient entry: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1: AGENTS/CLAUDE and the full skill stack); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2: roles); C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md (applicability and failures). Only the ID/stage directly assigned by the user; a documentary order does not permit a launch. The full card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P102-teacher-forced-decoding.md is mandatory. The default model of the session, without an override. Only the assigned row of the single index and its ready host/data/commands; return what is missing to the author, do not design it and do not look for a replacement. A documentary order does not permit runtime. On «заканчивай и переходи» (finish and move on) immediately NEXT without formatting/review/retry/Git of the previous one; on «остановить всё» (stop everything) cease all work and keep raw/partial. The report at the assigned path in Russian; a useful measured effect is a success of its axis with the deteriorations next to it. Execute only the directly assigned row of the single index and its concrete recipe; this reference P card does not assign a launch by itself. Before the execution record P102, one specified subcase and one check profile (D section). Use only the named mechanism and its A/B; keep the original state/data/tokenizer hashes, an identical panel and the real raw outputs. First show the distinguishing condition, the negative control and the edge, then the subject result. Fill in M separately for this check profile, including the model total/trainable layers and the Unit/Flow levels before/after. Show any useful effect and the price. If caller/schema/gold is missing, name the concrete dependency. Do not substitute the reference for the result and do not extend the permitted program. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not obligatory. Show all other changes and deteriorations next to it; a local effect is recognised as a local success without mandatory repeated runs. Do not call a correction of the meter a physical speedup. Before the execution, show how the checked section is linked to training or to the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded. Enter the actual observations into the already assigned passport. Return a missing project, inputs, method or command to the author of the card; do not look for a replacement and do not change the experiment. When the order is for design only, prepare the card; when the order is for execution, continue without asking again about the ID, path or SHA. Name an unresolvable missing input exactly.».

The formula/model of the algorithm is a **simulation**; its time is not a native cost. Artificial inputs are admissible for a real component, but its measured state/output must be real. Training of memory and a neural update are reflected separately. The future package: raw cases and gold, state deltas, actual caller trace, measurements M and the list of gained/lost cases; at the time of the original design these artefacts had not been obtained yet; the current recorded result is stated in the Q row of the index, and the availability and fitness of the concrete files are checked separately.

