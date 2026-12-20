# Choose one small question, and not launch the whole catalogue

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](../31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Without actual training the task is not done.** Before the execution the recipe must contain the exact original file/method, learner→changed state→consumer, TRAIN/EXAM, the assigned before and the final budget of a sufficient training set. For retention/restore require a shown skill before the intervention; for acquisition a cold start with a check of the acquired behaviour is admissible. Updates, loss, hash and a random correct token by themselves do not prove a skill; partial token learning must not be declared a whole answer/rule. Unit/BPE must really train the memory/rules and read the obtained state. Restore/consumer admits a provably trained artifact without retraining for the sake of a counter.

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](../30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
<!-- END mandatory-learning-and-recovery-2026-10-21 -->

**Execution queue:** [the single index](../cards/00-execution-index.md). The number of this document is the number of a reference section, not a launch priority. The concrete next experiment is already assigned by a line of the index.

## Immediate completion on Luba's instruction

**Mandatory for each subcase and each prompt to the executor of this card.** Luba's direct current instruction has priority over the requirements below to complete the report, the review or the whole cycle.

- **"Finish this experiment and go to the next one" means an immediate transition to the already assigned next task in the permitted phase.** It is forbidden first to finish writing the past report, register, passport or commands; to compute hashes; to check Git, the publication, skills or results; to perform one more review, a repeated launch or "the last useful check". It is forbidden to declare completion four times and continue the former work.
- If the next task is already named, do not choose another one and do not traverse the catalogue in search of a more ready one. If "next" is said or an ordinal number is named, take it from the single index `cards/00-execution-index.md`; do not look for N-KU-02 by analogy with N-KU-01 and do not ask a question about the choice. After the end of the assigned queue, report this briefly without resuming the past experiment. An assignment to edit cards or to describe an experiment does not by itself permit launching training.
- **"Stop everything" means stopping the work completely.** For one's own still running process only the necessary stopping action is admissible. Do not substitute a stop of the whole program for a transition command; do not substitute the next launch for a full stop command.
- Leave unfinished files and already written data as they are. Their presence does not permit continuing against the instruction. Do not delete raw/receipts and do not arrange a closing check; a short status is given only on already known facts, without new tools.
- The executor of an experiment does not take on the correction of cards: this is a separate assignment of the documentation session. Stopping one executor does not cancel a separate assignment of another session unless Luba stopped it too.

## How to execute this experiment: resolving conflicts of instructions

## The ready format of the report and the skills: without searching for a sample

**When the formatting is finished.** One Russian report.md following this skeleton is enough: up to 350 words of explanations plus a table of actual metrics/answers and links to raw. If the registration of a candidate is assigned, one record of up to 120 words with a link to the report, without its full repetition. Read what was written once, correct only an actual error, a broken link or the encoding. Do not do cycles of stylistic improvement, Mermaid/SVG/render, research of Git or a new check of the algorithm. Do not compute or compare a hash for the sake of the report. Leave the already existing technical receipts as they are; after editing the text the phrase "the report was refined, the data and the experiment did not change" is enough. Do not delete old raw or receipts for the sake of simplifying the report. Record the state "independent review not performed" honestly; it does not require looking for another model or keeping the formatting open. After these files the formatting task is completed; the next work is only the already assigned next experiment, without a new search for a format.

**The language is Russian. The format is ordinary Markdown.** The final file is `report.md` in the exact results directory of the chosen subcase named in this card; the original JSON/logs remain next to it. Do not look for other reports, a new register or a template. Use the five already loaded skills from `C:/Projects/llm_mvp_core/docs/skills/`: `architect-behavior-classifier-SKILL.md` (the boundary of the mechanism), `planning-session-startup-SKILL.md` (the scope of the assignment), `plan-review-SKILL.md` (one factor and identical conditions), `generated-code-review-SKILL.md` (diff of the copies), `output-readability-gate-SKILL.md` (an understandable result). The terms are from `human-communication-GLOSSARY.md` in the same folder. If these files were already read in this session and did not change, a repeated full traversal before writing the report is not needed. Do not look for another skill/workflow for the report.

Copy the following skeleton and fill it only with actual data. Write empty measurements as "not measured", a failure as "stage not completed", not as 0.

```markdown
# <ID>: <what changed in training, in simple words>
Domain: <subject topic>. Executor: <actual model and mode>.
Reviewer: <actual model or "was not performed">.
Status: <completed / partial / technical error>. Sources: <passport, raw, commands>.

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
**Terms and the limit of editing.** First a simple Russian name, then the exact ID/API in brackets; the status in words, the machine code next to it in backticks. Do not build Mermaid, a simulation of branches or a repeated computation of the algorithm for the sake of the report. Use the already recorded answers and counters. "Did not propose an extra cycle" does not mean "the whole advice is correct"; "costs are not measured/noisy" does not mean "without additional costs". A push check, a traversal of the history and a restart of the model are not part of writing the report.
**Bad:** "All tests are green, training is fixed"; "accuracy did not grow, so the memory saving does not count"; "the memory became 9 MB" without stating what was measured.


**A relaxation for experimental code is Luba's direct refinement.** A small experimental host may use `throw`, `try/catch`, `void`, simple DTOs and its own log format. Do not rework the API of the copied algorithm for the sake of the product `OperationResult`, mandatory comments, the full code-slice workflow or the publication requirements. For an error it is enough to keep its text, the stage, the actual counters and a non-zero exit code; do not turn a failure into zero accuracy and do not swallow it. This relaxation refers to the shell of the experiment; it does not permit changing the data, the factor, the budget or the studied algorithm between A/B. The full product requirements apply later if Luba assigns the transfer of the result.

**Luba's direct refinement, 20.10.2026:** first check the change on an experimental copy of the same code and pass the results to the user; the transfer into the main code happens only by her separate decision. An assignment to design means an edit of the card; a direct assignment to launch means the execution of the experiment in the order below.

1. Execute the assigned subcase and subject topic by the concrete passport below. The lessons, EXAM, the initial state, one factor, the budget, the exact paths, dependencies and commands are set by the author of the card; the executor only materializes the given data and recipe. The executor is not assigned to choose another host, look for inputs, invent a correction or resolve a conflict of rules. There is no general `PENDING` and no repeated personal permission for each ID/SHA. If the available technical recipe is not filled in yet, this is `PREPARABLE`, an addressed shortcoming of the author of the card, not a ban on training and not a question for a new permission from Luba.

**After the completion of the two arms.** A continuation from a saved snapshot does not permit operations the user did not assign: additional warmup, equivalence, cosine, B→A or reviewer rerun. Record the already performed extra calls separately and do not perform the remaining unauthorized additions. Do not traverse the worktree, do not explore `.claire`/`.clone`, do not repair someone else's terminals, skills or agent memory for the sake of the hygiene of the experiment. An editorial edit of report.md does not require a new A/B or a hash computation: keep the old receipts, add one phrase "the text was refined, the data and the experiment did not change". Do not create new tables of checksums for the sake of the report. For the reviewer use the default model available in the session; another worker means an independent check, a self-check does not. Do not link the saving of results with a permission for commit/push or a transfer into the product.
2. Read the sources in `C:/Projects/llm_mvp_core` without changing them. The place of the code is assigned: `C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/<ID>/`; the small executable host: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/<ID>/Runner.csproj` and the neighbouring `Program.cs`. `<ID>` is the literal name of the chosen subcase and domain from this card; in its concrete passport the paths are written in full. Do not look for another project or dispatcher. The host compiles only the listed copies and Program.cs, it does not reference the whole `ExperimentsV2.csproj`. This is a copy of the necessary sources, not of the whole repository and not a new worktree. If the concrete passport below sets another exact host file, use exactly it, without a third variant.
3. A is the original implementation, B is its copy with one change. Keep the original commit, paths/methods, the hash of the copied files and the A/B diff. Common dependencies and initial states are identical; the actual learner is executed in the experimental project. Do not replace its computation with an expected answer or a manual imitation. The links below to the original are the origin of the code and the future address of the transfer, not a permission to edit production.
4. Perform identical lessons and control tasks before/after in A and B. For a section dependent on training a common saved trained state is admissible. Build only the exact host from the passport, then call its DLL by the command given there; do not load the assembly through PowerShell reflection and do not launch the common dispatcher. Do not add warmup, repeats, a check of the facade or new lessons beyond the counters of the card. For a very short measurement state the noise/limit of resolution rather than introducing 20+200 runs. An A/B difference does not permit an additional order B→A, a new diagnostic directory or a repeat by the reviewer. Keep the observed difference; without a separate control do not declare JIT, the launch order or "noise" a proven cause. Keep the operations already performed beyond the budget and list them separately; do not include them silently in the main result. Do not repair product tests, do not launch the full CI, the old Main500 or another S-slice for the sake of this experiment.
5. Record the real answers, training, time, memory, effort, model layers and levels Unit/Flow; mark the unmeasured explicitly. Any useful measured improvement is a success on the indicator and domain, without a mandatory accuracy growth; state the deteriorations next to it. Report and raw outputs: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/<дата>/<ID>/` (`<дата>` is the date). Show Luba the result and the exact candidate for the transfer. Even a successful experiment does not permit changing the main code, its tests, doing commit/push or deploying the full chain of introduction.

**Which old instructions do not apply here.** `AGENTS.md`/`CLAUDE.md`, the sections `GOLDEN RULE`, `EXECUTION_INTEGRITY_PUBLICATION_GATE` and `G-route/G-loop`, describe the product cycle; they do not turn this experiment into an introduction, a mandatory push or an endless next slice. `.kiro/skills/xiigen-code-slice/SKILL.md` sends to `.kiro/xiigen-slices/00-START.md` and someone else's active brief: do not use this transition for this card. The requirements below to change the original, to forbid an exact experimental copy or to wait for a personal admission of each version are replaced by this direct refinement of the user. Do not edit AGENTS, CLAUDE, skills and steering within the card.

**Skills and roles.** Use the five exact skills and the glossary from the section "The ready format of the report and the skills" of this card. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct specification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. The reviewer reads the sources, the diff and the saved raw/receipts. Independence means a separate reviewer, not another model; call a self-check just that. No repeated Train/Predict or warm-ups for the sake of the review. After compaction restore the passport, the stage and the actual counts; the summary is not a new assignment.

**The parallel session improving the cards.** By Luba's direct division of the work, another session reads the reasoning of the executor and edits only the cards: it does not change the code, data, weights or runtime and does not launch experiments. Therefore its documentation edits and a new HEAD with such edits do not create a conflict for launching a ready experiment. The executor works by the fixed passport; the documentation session does not require a stop, a repeated personal admission or a new traversal of AGENTS/skills. A real overlap is possible only with actual work on the same executable files or state; it must not be assumed from one Markdown edit.

**Keeping experiments is Luba's direct rule.** New experimental files and results may be added; old experiments, sources, results and build directories `bin/obj` must not be deleted, moved or overwritten. General cleanup instructions do not permit this. A match of the path with an already started experiment does not permit recreating it: continue its fixed version, if exactly it is assigned, keeping the results already obtained. A new edition of the card does not mean a second launch or an automatic migration of the current experiment. In the documentation session only the cards may be changed.

**A version without endless rereading.** Read the actual bytes of the chosen card, the sources and the applied skills once and record their hashes in the passport. A change of HEAD because of someone else's documents does not require a repeated traversal of all AGENTS/skills and does not change the already fixed conditions of the experiment. If the used mechanism itself or its inputs changed before the launch, compare exactly this change and fix the agreed version. Do not count the hash of old bytes as the hash of the current file. Do not roll back someone else's edits; do not overwrite results.

**A mandatory addition to each prompt of the executor in this card:** "Work on an exact experimental copy of the original mechanism in the order above. Do not change the main code and the product tests; after the measurements pass the results and the proposed transfer to Luba. Do not launch the product cycle and do not reassign models on your own".


**Execution passport.** The assigned subcase, the subject data, the initial state, the factor, native writer/update/reader, exact host/dependencies/commands and the budget are set by the author of the card. The executor materializes this recipe and does not choose it anew. PREPARABLE means an available unfinished recipe of the author, NEEDS_INPUT an exactly named unavailable input; there is no general ban. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct specification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit.

**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of a measurer is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

**All recipes are designs.** For one launch one chooses one sub-case from 06: it sets the only intervention. The other mechanisms and the subject panel are frozen. A diagnostics with 0 update does not have to precede a training experiment. A native path that is not established yet is directly called conditional.

Panels with exact two lessons and four new tasks: [C# AST and SQL](02-programming.md), [the translation of the meaning of a word and composition](03-translation.md), [a neural explanation of code](04-documentation-neural.md), [routing and retention](05-orchestration.md). We change one chosen mechanism; the component indicated in the card learns; we check exactly its own answer. In each new task the gold is known before the candidate; identical representations of different texts do not count as independent cases. For two states of each arm the main budget is 16 observations; a possible reuse of the baseline and the resource rules are in 01. The zero diagnostics below do not get artificial lessons for the sake of a single template.

<a id="neural"></a>
## The neural learner: we change one screw at the same lessons

The profile D or the alternative EN→RU from 10 L. One of P01/P02/P04–07/P10–12/P78/P81/P89/P101/P105/P119, **not the whole group at once**: rank; alpha; dropout; the area of the trainable projections; LR; beta; the normalization of the response score; an admissible warm start; the stop rule. The exact mutually exclusive values of the corresponding sub-case are kept in the original P.n by 06; the parameters that are not the factor do not change.

The real learner: DpoTrainer.StepVector → LoRA/AdamW; the real answer is the saved Student through GenerateDetailed. For an ordinary two-arm factor **4 single-pair calls/4 updates, 16 EXAM generations, 16 pair evaluations = 32 candidate computations**. TRAIN scores/generations are not included. A bounded caller D is needed; the main500 mode does not fit. The profile stop-window1/5 does not show itself in 2 steps: only for this question a fixed maximum of 5 per arm is admissible, up to 10 calls/updates, the actual and the saved steps are shown. This is a change of the stopping policy, and not an equal actual budget of training.

The warm-up is a separate contrast. For "SFT present/absent" only B gets 2 supervised steps, then both arms get 2 DPO steps each: in total **2 SFT calls + 4 DPO calls**. This is a different total price, and not a compute-matched comparison. **4 SFT calls + 4 DPO calls** are needed only when comparing two variants of the first stage, with 2 supervised steps in each arm. For an equal price the stage is replaced, and this hypothesis is named separately. A random base, the C50 carry and fresh adapters are different starts.

One simple contradiction D1/D2 is more useful than 500 repeats of one meaning. A positive margin at a wrong generation is a score effect; speed/RAM at the same answers are also useful. The native branch is not called — invalid, not "no effect".

<a id="math"></a>
## The derivative and the state of the optimizer: first name the real branch

P10–13/P86/P87/P114 and 09 N3. For a numeric question lessons are not needed: one fixed tiny tensor, the chosen parameter, 4 unchanged inputs, one implementation A/B. Take 8 forward scores and 8 corresponding backward computations **without an optimizer step**; finite-difference endpoints, if needed, separately 16 forward. These are not 16 training steps. For a zero-weight pair the zero pair is compared with its absence at the same transaction; for NaN/Inf a refusal before a mutation. Changing clipping, dtype and LR at the same time is forbidden.

**The P86/N38 fractional mask is already fixed in the current source:** DpoTrainer1083–1088 sums the mask; 1093 sets `targetScale=scale*maskVal`; 1116 uses this scale. Forward1063–1068 is also weighted. This is a fresh reading of the parent, not a launch. Do not order a repeated repair. Keep the binary and the fractional mask control situations separately. For the exact RP01 binary this historical fractional problem is inapplicable.

Mixed exact/legacy: RP01 must reject unfitting material before an update; the generic StepMany is admissible only at its real contract. **2 admission attempts, 0 updates** for one admissible and one mixed pair. Do not switch off the guard for the sake of a numeric effect. A training follow-up chooses D and changes only the confirmed erroneous operation; if the current one is already fixed, a separate basis of a historical comparison is required.

<a id="decoder"></a>
## A right answer got spoiled at the stop or at decoding

P08/P09/P75/P76/P99/P100/P102: these are above all **0-update diagnostics**. One frozen candidate and 4 EXAM of D or the neural ENRU; 8 raw generations at an A/B of only one decoder option. This is not new training. Keep the token IDs, the raw bytes, the stop and the own text. For the cache separately 4 fixed prefixes: `a`, `ab`, `abc`, `abcd`; full/cached8 forward, 0 update. Compare the logits at identical absolute positions; do not change the sampling at the same time.

For the codec/UTF8 fixture: `Я` bytes D0 AF; an incomplete D0; `א` bytes D7 90; `A FF B` with an inner error. 8 decode calls; a correct whole scalar is kept, an unfinished tail is recognized separately, an inner error is not masked. Unknown ID: two admissible and two outside the vocabulary, 8 decode calls, 0 generations. Do not equate a literal U+FFFD automatically with an error of the byte stream.

EOS is not a ready fix "take the last ID": in BpeTokenizer EOS=the last ordinary merge. A consistent special boundary contract and the compatibility model/tokenizer/labels are required. Until it exists, a comparison of 4 stops is a diagnostics, not a permission to retrain the tokenizer under the old weights.

Sampler: 4 conditions in advance — tied logits[1,1,0], K=1; the same with K≥V; logits[3,2,1], K=2 and P=0.6; a masked last token with a kept native float32 mass. 8 calls with identical admissible RNG draws in A/B; only the chosen tie/intersection/residual contract is checked. A reachable float32 tail and a real RNG representability are mandatory. The greedy bypass does not call the stochastic tail: this is N/A for the current greedy RP01, and not an explanation of its errors.

<a id="tokenizer"></a>
## One and the same token ID must mean one and the same

P17/P18.4/P23.1/P98/N39. For the memory use the two TRAIN of T and 4 extended POS-query T with raw text; the native KnnLogicalUnit.Train103 trains BPE139 and builds vector/index153; ExecuteAsync202 reads them. One factor — a frozen tokenizer against a consistent refit of **the whole** corpus. Keep the changed IDs and the native output. 2 Train/16 Execute; old coordinates with a new tokenizer are not a correct "continuation".

For N39: two tokenizers of one size, of different content; 4 pairs as D1–D4. 8 validation attempts, 0 updates. The project-specific caller CodeDocumentationSimulationDpoExperiment120–125 already checks the expected tokenizer SHA; the generic DpoTrainer991–999 does not get it in the same way. Therefore the current controlled RP01 is not declared unprotected. Do not train the Student on knowingly alien IDs for the sake of PASS.

Encoder drift is an independent 0-update experiment: two already learned memory records, a stale index E0 against one rebuild E1, both arms with the query encoder E1, 4 queries ×2 = 8 retrieval calls. 2 memory/4 query embeddings; batching separately. The native builder/answer consumer must be established; similarity without a right answer is not a semantic gain.

<a id="memory"></a>
## A new difference must be kept in the trainable memory

P16/P18/P19/P21/P26/P27/P43/P51/P61/P108/P113/P122. One chosen feature: role, order, operator, context, case, metadata type; not all together. The raw lessons/exam from C/T/O or SQL, the changeable state is the native training table/vector index, the answer is Predict/Execute of the same instance. For KnnLogicalUnit the text/metadata and the output are updated by the native Train103→Vectorize266→Execute202. 2 Train, 16 answers; at a readonly state contrast 0 new Train, 8 Execute after restoring one and the same learned state.

A minimal meaning set for the order: TRAIN `validate→save`→«проверить, затем сохранить» ("check, then save"); `save→validate`→«сохранить, затем проверить» ("save, then check"). EXAM `validate invoice→save invoice`, the reverse order; similarly payment. The gold is the indicated order, not a heuristic from coinciding words. A typed order feature is admissible as an input of the fixture, but does not prove an automatic understanding of text.

Alias/duplicate/finite/atomicity are diagnostics of the ownership of the state: two natively learned examples, one subsequent operation with the same ExampleId **or** an external mutation **or** a wrong shape, 4 queries before/after. Two intervention attempts A/B and 16 readback outputs, 0 new training updates. A refusal before a mutation is a useful technical result. Do not merge these factors. Count the index training and the alias preparation separately from the check.

<a id="translation"></a>
## The translator must not lose a negation, a role or a mandatory word

P43–45/P51–67/P106/P117/P125. Each sub-case has its own one writer/key/guard/composer. Choose only the corresponding native Unit; a query of the ordinary TranslationMachine and a component selection are different results. A full structured writer→state→ordinary Translate is established by R125/source; AddEntry from T does not replace it.

The negation panel: TRAIN `I can save.`→«Я могу сохранить.» ("I can save."); `I cannot save.`→«Я не могу сохранить.» ("I cannot save."). EXAM `You can save.`→«Ты можешь сохранить.» ("You can save."); `You cannot save.`→«Ты не можешь сохранить.» ("You cannot save."); `We can save.`→«Мы можем сохранить.» ("We can save."); `We cannot save.`→«Мы не можем сохранить.» ("We cannot save."). This requires morphology; if the chosen consumer only chooses the meaning of a word, these full sentences are inapplicable to it. For its local question use T. The native writer must assimilate TRAIN, and not get EXAM phrase maps.

The topic variant: a TRAIN of an identical `driver`: computing→«драйвер» ("driver", a program), transport→«водитель» ("driver", a person); EXAM `install driver`, `update driver`, `hire driver`, `new driver arrived` with an explicit typed topic computing/computing/transport/transport. The truth is by context; a raw word map with one value cannot store alternatives yet. Name the missing richer-state seam before the experiment.

For a fix of the tokenizer labels/negatives the gold comes from TRAIN, and not from an old answer of this same tokenizer. For the composition unknown word/overlap/ordinal first 4 frozen inputs and 8 native composer calls, 0 training; then a separate training experiment, if writer/consumer is established. For HE/ES/RU→EN do not use the ENRU gold: the exact former profile texts are in the P/D sections by 06, the native path is conditional until confirmation.

<a id="retrieval"></a>
## We added an unrelated lesson — why did the old answer change?

P20/P23/P24/P30/P35/P60/P107/P115. Two TRAIN of O or topic-driver; 4 EXAM from the same panel. The native index stores these outputs. One variant: pool-relative BM25 against a fixed calibration; another: a repeated corpus scan against a cache; the third: alias dedup; the fourth: ranking at shortlist≤k; the fifth: first-hit against a lawful voting. Choose **one**.

For pool/IDF take one additional irrelevant record «расписание поезда→timetable» ("train schedule→timetable") identically in A/B; it does not get an EXAM gold. Introduce it after the original state of both arms. 2 corpus-update/build calls, 16 retrieval outputs; the state size and the number of distinguishable training items separately from the alias slots. The price of the preparation is measured. This is a third record with a concrete reason, not an unnoticed extension of TRAIN. k=1 is admissible in the main O, but the k-threshold question needs exactly a fixed k and n=k−1/k/k+1; 4 cardinality cases, 8 Predict, 0 new lessons.

BM25 cache: 0 lessons, 4 queries×2 =8 native retrieval calls on one corpus; show the equality answers/scores and the actual tokenization/scan counts. This is a resource success at a kept function, even if accuracy did not grow. The E34 calibration is only 2 DEV labels, 4 EXAM, 1 calibration+8 rankings; the current loader of learned coefficients is not established. Do not carry the old alpha over into another formula.

<a id="replay"></a>
## The second lesson must not erase the first one, and replay must not get an extra budget

P15/P24/P36/P48/P59/P65/P67/P74/P116. For retention two old distinguishing lessons with own right answers and two new ones are needed; fewer will not distinguish a loss and an unlearned baseline. **The exact small panel and the native count are now in [O-retention](05-orchestration.md#o-retention)**: C#/TypeScript, test_failed, four fully set query vectors and right masks. The only factor is a replacement of one new training slot with an old one at the same two records. These are 4 native Train calls taking into account the original preparation, 16 Predict, **0 optimizer updates**. The previous wording erroneously called this replacement of memory steps of the optimizer.

If exactly the neural P15 profile is chosen, the learner remains DpoTrainer: only then do two subsequent single-pair steps per arm give 4 updates; the initial training of the old pair is counted separately. This count must not be carried over into E22, E25 or E43. The native E43 builds a bigram state, E25 trains its own PatternClassifier, and not a tiny LoRA. If an old answer was wrong before the continuation, retention is not claimed for it. Replay is a check of the composition of the training budget with a possible price in new errors, not a free preservation of everything.

E43/file boundary: two files `A B` and `C D`; the lawful TRAIN transitions A→B, C→D; the boundary B→C is unlawful. Four queries A,C,B,D: expected B,D,refusal,refusal. 2 native BuildBigram, 8 predictions, 0 neural updates. Fix in advance a closed world in which an unknown successor requires a refusal. Do not declare the count-bigram neural DPO. For E44/E45 first the pairs are fixed, then the weight or the order changes; a shuffle of raw tokens before the target formation is another, invalid comparative material.

<a id="syntax"></a>
## The C# features must describe that node and that class

P26/P27/P72/P79/P82–85/P91 and 09 C1–C3. The main panel is C; the additional FileAction/MethodKnn panels have two lessons and four text observations in 09. In 09 C1/C3a these are familiar representations, and not new AST vectors; count the unique inputs separately. One factor: role, sibling, expression-body, lambda-family, same-class boundary or label codec. 2 native Train, 16 predictions. The Parse/AST truth is not taken from the learner; teacher fixtures are not a target leakage, if the EXAM labels did not get into Train. The new [N57-ARG](20-additions-n57-argument-and-verifier.md) checks the number of ArgumentSyntax in ArgumentList — the former parent/sibling/position-cap do not replace this factor. [N57-VER](20-additions-n57-argument-and-verifier.md) separately checks the assimilation of a Cyrillic marker, not the P56.11 language selection.

At the next-node task Compile(EXAM) is not a safe way of a query: it adds the source into the neighbouring grammar, although StructuralKnn is not retrained through Remember. A frozen direct predictor separates this from the downstream facade. At separate leakage/codec checks 0 lessons, 8 extraction/predict operations; the score must not be improved by additionally training the grammar with the exam suffix. Same-source and family-disjoint assess different degrees of transfer; the second is an extension, not a mandatory condition of a small positive signal.

<a id="pretrain"></a>
## Pretraining gets right boundaries and different material

P68 and N34: [DatasetBuilder:20](C:/Projects/llm_mvp_core/02.DatasetPipeline/DatasetBuilder.cs:20) uses EOF=1; [DataLoader:55](C:/Projects/llm_mvp_core/02.DatasetPipeline/DataLoader.cs:55) moves the window by 1; 60–76 already contain a bounded search and InvalidDataException, not an endless loop. [BpeTokenizer:38](C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:38) calls the last merge EOS. A single boundary contract is needed, and not a replacement of 1 with this EOS.

Two short documents: `Return first minus second. End.` and `Return second minus first. End.`. The diagnostic 4 windows are the first/last ones of each file; the gold: source ID, positions, the absence of a transition across a document and the distinct token exposure. One factor: stride1/sequenceLen, or boundary encoding, or the order of the files. 2 builds/8 window reads, 0 trainer calls. Separately for a short shard an explicit refusal is expected; old shards at a rebuild are a question of the state of the catalogue, not additional training.

uint16 saturation: four IDs65534,65535,65536,65537 and a roundtrip in A/B, 8 codec calls, 0 updates. This is a high-vocabulary diagnostics; for the vocab629 RP01 it is N/A.

A training follow-up on the stride is possible only at an established native next-token Trainer and compatible material: identical 2 updates per arm/4 in total, 4 EXAM D/16 own generations. Show the exposure of distinct tokens: stride1 by itself is not an error. The influence of merged documents on the next answer is not proven by one byte diff.

<a id="rag"></a>
## The found evidence must reach the answer

**OUT_OF_LEARNING_SCOPE for the RAG packing/retrieval described below without training; allowed calls 0.** This is a source finding and a possible control inside a separately established training path. One personal signature does not turn a serving-only variant into an experiment of the training process.

P69/P70/P118. We change the delivery of the evidence, training is not performed here. [D-context](04-documentation-neural.md#d-context) now sets four exact questions, all three SearchResult of each input, the lines with the right facts and one factor break→continue. The native owner is [HybridRetriever.BuildContext:87–106](C:/Projects/llm_mvp_core/08.GraphRag/HybridRetriever.cs:87). The main budget is 8 calls of this operation, 0 lessons/updates. Access to the private method or a reproducible Retrieve with the same results remains an explicitly named future connection point. The former abstract "four links of the graph" do not count as a ready fixture.

If there is a confirmed answering consumer, separately add 8 of its own answers on the actual ContextText. Without it the conclusion is limited to the delivery of evidence. Do not change embedder/ranking at the same time and do not count the nested BuildContext as one more Retrieve. The other independent factors of P69 keep their exact conditions; this recipe does not cover them with one successful packing.

The other P69.n are separate 4-case contrasts prefix/name/signature/seedless/fallback. Do not pass off empty seeds as found evidence; show the fallback identity. Ranking, packing and the meaningful training of Wiki W from 10 are different experiments.

<a id="state"></a>
## The same state was restored and the same recipient was called

P18/P19/P21/P22/P25/P53/P59/P67/P105/P121, 09 S1/10 S. 0 new lessons; one real small trained snapshot, 4 identical queries before/after each arm, 16 outputs; 2 load attempts A/B. Only one axis: cache key; mutable alias; label codec; RNG continuation; import depth. The runtime byte identity is more important than the name of the file. The preparation of such a snapshot, if it does not exist, is separate and takes the native Train into account; expected answers must not be made instead of a learned state.

Legacy4→6 directions: A=old load, B=current load, C=current+a supported migration. **3 load attempts**, 0 lessons; 4 old directions EN_RU/RU_EN/EN_HE/HE_EN on A/C give 8 outputs at a successful load; 2 new ES queries separately check the empty state, not a lost old skill. A migration is absent so far. Do not fix Manifest/schema errors by forging the provenance.

Readiness after a no-op: the same previously trained object, one empty/rejected batch operation A/B, 4 outputs before/after. 0 new learned updates; a registered RowsTrained is not equal to a native Train call. The snapshot and the report on the state must agree with the actual consumer.

<a id="teacher"></a>
## The lesson, the reference and the meter must not substitute for each other

P03/P14/P31/P42/P52/P57/P66/P71/P77/P80/P109/P112. Choose 4 frozen outputs, two right and two wrong by an independent contract; 8 scorer/admission operations A/B, 0 lessons. An ENRU example: «Мальчик видит девочку» ("The boy sees the girl") and the reverse meaning for `boy sees girl`; a right/erroneous negation for `I cannot save`. Only the chosen semantic gate/denominator/direction/Unicode unit changes. Compare old PPLs on different alphabets as different metrics, not as training.

Teacher-validity: the two TRAIN of D are checked for semantic chosen/rejected and origin separately. 2 validation calls per arm, 0 update. If a wrong pair was fixed, an independent D experiment may compare exactly this labelling; the teacher, the base and the rubric must not be changed at the same time. Historical percentages and a source-only proxy are not our new results. A simulation of teacher material is allowed as a specification; the execution of native training is not simulated.

<a id="history"></a>
## The historical learner: we keep the mathematics and remove only the mixing of conditions

P29/P31–34/P38–50/P71–74/P90/P91/P120/P124. The original native learner and the exact factor are indicated in P.n by 06. The small panels C/T/O are applied only at a compatible native input/target; do not replace the kNN matrix and do not carry ordinary text into the historical enum slots.

For the transition learner two real TRAIN A→B,C→D; 4 new context queries (A,context1), (A,context2), (C,context1), (C,context2) are admissible only if the predictor reads the context. If it accepts only A/C, these are 2 repeated representations, and not 4 new skills. A contextual native path is absent: note the limitation and do not invent a transfer.

E48 warm start: 2 native TrainStep per arm at fixed targets, 4 total; 4 actual new inputs of compatible learner/16 predictions. An imported native state is mandatory; a repeated pretraining from zero is not a checkpoint transfer. The E49/E50 closure without a real update is a 0-learning graph diagnostic on 4 motifs (a chain of 3 nodes, fork, diamond, cycle), 8 graph evaluations; the reference reachable dependencies are set by the graph edges. The early-stop delta is not a causal quality gain. A gold or an input-bearing consumer is absent: a conditional profile, not "the old PASS is reproduced".

<a id="flow"></a>
## The Unit→Flow link, feedback and rare profiles

P32/P38/P40–42/P88/P92–97/P111/P123/P124. The training topic is orchestration; Unit/Flow is not a new domain. The main available learner is O, the lexical Wiki Router10 O. For a learned edge/higher-order relation a concrete native owner is not established yet: P95/P97 contain a proposed table, not a ready runtime.

Two proposed lessons: "a temporary Validate error"→Retry; "a permanent Validate error"→Stop. 4 new tasks: invoice/payment ×temporary/permanent, truth Retry/Stop; Persist after an error is forbidden independently of the learned score. A future native update must change only the chosen link, the Units are frozen. Only at an established learner: 2 updates per arm/4 total and 16 actual routed decisions; otherwise 0 calls and the exact missing update/export/consumer contract.

Many→many, fanout, async quota/cancellation change here only the execution of a ready Flow: **OUT_OF_LEARNING_SCOPE, independent allowed calls 0**. Four original conditions (one branch, two independent ones, a cancelled one, a late result) and the former budget of 8 operations are kept as a reference control, and not an instruction for a launch. A real influence on the training process is not established in this recipe; two decorative lessons will not create it. A genuine acceleration of training at equal work would be a success in time, but such a caller is not shown here yet.

The Design Conversion/visual critic, TypeScript, HE/ES and other conditional D profiles are not closed by four C#/ENRU examples. In 06 an exact link to their former input/gold is kept. In the absence of a native learner/data the profile remains **unconfirmed**. The QA flags and the fixed BaseService discriminator may be diagnosed with 4case/8calls, but are not passed off as a trained visual critic or a language ability.

<a id="r06"></a>
## R06 — ENRU: reset only the first moment, keeping the knowledge

The real C50, m50/v50/step50, the original reference and the RNG are needed; an LFS pointer is insufficient. [TryRestoreContinuationState:574](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:574) is the point of a future supported state contrast. The control keeps m50, the change zeroes **only m50**; v/step/LoRA/reference/tokenizer/RNG are identical. A tiny ENRU caller of this RP01 mode is still absent.

TRAIN `Translate into Russian: Maria helps Peter.`→«Мария помогает Петру» ("Maria helps Pyotr"), rejected «Пётр помогает Марии» ("Pyotr helps Maria"); the second lesson is the other way round. EXAM with the same prefix: `Anna helps Ivan.`, `Ivan helps Anna.`, `Olga thanks Boris.`, `Boris thanks Olga.`; gold «Анна помогает Ивану» ("Anna helps Ivan"), «Иван помогает Анне» ("Ivan helps Anna"), «Ольга благодарит Бориса» ("Olga thanks Boris"), «Борис благодарит Ольгу» ("Boris thanks Olga"). Rejected swaps the roles; it is not part of the generation prompt.

4 StepVector/4 updates, 16 generations and 16 pair evaluations/32 candidate computations. A0/B0 have different moments, but an identical inference function; reuse4 of the baseline is admissible only after its confirmation, then 12 generations. TRAIN scoring is not mandatory. MaxNewTokens96, greedy; MaxAnswerChars160 is only a passed parameter. The LoRA fresh-factor experiment 10 L is not replaced by this reset. 0→0 is not a repair; the measured cost/stability is assessed separately.

## The prompt and an honest result for any recipe

> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.

The prompt: "Within the assigned programme choose one named P.n and one recipe of 07. Keep the exact raw TRAIN/EXAM/gold of the indicated subject profile. Name the native learner/state/consumer or a concrete missing seam. Change only the named factor; output the actual calls and A0/A1/B0/B1 or a 0-update diagnostics. Do not launch all items of the table and do not copy EXAM into memory. Separately show the answers, speed, RAM, effort, layers and Unit/Flow; do not invent what was not measured. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not required, show the other changes and losses next to it. A local effect does not require mandatory repeats. Act within the direct assignment for the experimental programme; a repeated permission for each version is not required. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.".

GOOD, an illustration: "After the correction the new meaning became available on 2/4 close queries; the former one answer got worse; the writer was called, the downstream consumer was checked". BAD: "the index grew, so the knowledge is assimilated". GOOD resource-wise: "the answers were kept, the scan calls went down; the time is indistinguishable so far". Not one of these examples is a measurement of this research.
