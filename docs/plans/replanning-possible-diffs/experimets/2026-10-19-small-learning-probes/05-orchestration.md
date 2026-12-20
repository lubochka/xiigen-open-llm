# O — orchestration: learn to choose the needed sources of a task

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

**A native trainable router exists; its connection to a working orchestration consumer is not established.** The first experiment checks its own mask of sources, not the execution of a full plan and not the success of the whole chain of agents.

The human question: will two lessons teach choosing a fix with tests for a broken test and only a test check for a new change?

[PredicateDatasetRouter.Train:25](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:25) does `_train.Clear(); _train.AddRange(data)`. [Predict:31](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:31) ranks by Jaccard and votes. The changeable state is two sets of predicates with masks; there are no gradients. [DatasetNames:12](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:12) fixes the order `Generic,CSharp,TypeScript,BugFix,Orchestration,Tests`. [The historical caller E22:47](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E22DatasetRouter.cs:47) calls Train; this is an experimental, not a proven production caller. `AutoLabel` is a heuristic of creating labels; it cannot at the same time teach and determine the correctness of the exam.

A future small caller accepts typed facts of a task and calls Train/Predict. The values of the predicates below are a design of the input schema, **not an already connected NL extractor**. The needed missing link: the facts of a task → router → the actually chosen sources of the next step. For the first check explicitly labelled input facts are enough; a further consumer must really read the output mask.

## Two lessons

For both arms k=1: at two lessons the historical k=3 with the threshold `votes > _k/2` may extinguish the only vote. This is an identical setting of the number of neighbours fixed in advance for two lessons, and not an A/B factor and not a reduction of the architecture or of the number of layers.

| TRAIN | Input facts | Supervised right mask |
|---|---|---|
| O-T1 | C#; task=check the change; test_failed=true | CSharp + BugFix + Tests |
| O-T2 | C#; task=check the change; test_failed=false | CSharp + Tests |

`test_failed=true` and `test_failed=false` are different typed facts, the negation is not thrown away. The labels are given in the lesson, and not extracted from a ready `learned_pattern`. Chosen/rejected are inapplicable to the native router; an erroneous mask for the check is an addition/removal of BugFix against the fact.

Hypothesis: keeping the negation/the result of the test in the features allows transferring the learned route. A removes only the fact test_failed from TRAIN and the query vectors; B keeps it. The raw lessons, all other predicates, the labels and the order are identical; at equal distances the native tie behaviour is kept, not a specially chosen right answer.

## Four new queries

| No. | A short new task with explicit facts | Expected sources |
|---|---|---|
| O1 | "Check the change of the discount calculation; C#; the test failed" | CSharp + BugFix + Tests |
| O2 | "Check the change of the discount calculation; C#; the test did not fail" | CSharp + Tests |
| O3 | "Check the new order handler; C#; the test failed" | CSharp + BugFix + Tests |
| O4 | "Check the new order handler; C#; the test did not fail" | CSharp + Tests |

For a real difference of a query from TRAIN we fix the local int[] schema of this fixture: CSharp=1, checkChange=2, testFailed=3, testPassed=4, moduleDiscount=101, moduleOrder=102. TRAIN B: [1,2,3]/[1,2,4]; A removes only 3/4. EXAM1/2 additionally contain 101, EXAM3/4 contain 102, identically in A/B. The module facts do not set the target mask; these are new sets of features, not just new ignored names. The schema is not declared a common E17 codec and does not prove NL extraction. Cases without a test result/of another language are outside this binary area.

## The budget and the decision

A0/A1/B0/B1: 4 Predict each (an empty native fallback gives out all sources). **2 Train with two rows, 0 optimizer updates, 16 route predictions, 0 generated plans**. Only a proven identity of the empty function allows a reuse of 4 baseline answers and 12 actual Predict. An optional permutation of the labels adds 1 Train and 4 Predict. Check the mask, an extra and a lost BugFix, the cost, RAM and the consumer that really reads the output.

A right choice without an actual downstream reading is a result of a component. For the execution of a route the next separate step must show the calls of the chosen sources and a useful answer, without substituting a ready plan. A materializer with `learned_pattern` serves only as a diagnostics of the delivery; it is not this learning mechanism.

**A future prompt to the executor:** "Within the assigned programme execute O: native PredicateDatasetRouter k=1, two explicit TRAIN examples with one Train per arm, four new tasks before/after A/B. The only factor is keeping test_failed in the features. Keep the masks, the distances and the consumer trace; do not pass a ready learned_pattern and do not call a local route a completed orchestration. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not required, show the other changes and losses next to it. A local effect does not require mandatory repeats. Act within the direct assignment for the experimental programme; a repeated permission for each version is not required. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.". GOOD: "the router chose the needed sources on 4 close tasks; the downstream is not established yet". BAD: "the plan is executed, because the materializer returned the right mask".

<a id="o-retention"></a>
## O-retention — one old lesson instead of one new one at the same price

**This is an independent check of the memory of the same PredicateDatasetRouter, and not two optimizer updates.** `Train` replaces the whole table. We check what one kept old example gives at a budget of exactly two records of the next training. The former common recipe 07 did not set the new inputs exactly and mixed this Train with the steps of the neural optimizer.

The original lesson set is O-T1/O-T2 above. In both arms k=1, both test_failed facts are kept: the ablation of the main O is not executed here. In the local schema we add TypeScript=5; the former CSharp=1,checkChange=2,testFailed=3,testPassed=4 are unchanged. For the new queries moduleBilling=103,moduleShipping=104. A new language topic is a profile of the task, not a new Unit.

| Phase | Exact TRAIN record | Right mask |
|---|---|---|
| Initial, old1 | `[1,2,3]`: C#, check the change, the test failed | CSharp + BugFix + Tests |
| Initial, old2 | `[1,2,4]`: C#, check the change, the test did not fail | CSharp + Tests |
| Next, new1 | `[5,2,3]`: TypeScript, check the change, the test failed | TypeScript + BugFix + Tests |
| Next, new2 | `[5,2,4]`: TypeScript, check the change, the test did not fail | TypeScript + Tests |

**One factor — the composition of the two next slots.** A passes `Train([new1,new2])`; B — `Train([old1,new2])`. The order and the total volume are identical, only the first record is replaced by replay. This is not "keep everything for free"; the new skill and the retention are measured side by side. Neither a union of four rows nor a change of k is added. The initial A0/B0 get one `Train([old1,old2])` each.

| New EXAM before/after both arms | Independent gold |
|---|---|
| `[1,2,3,101]`: C#, discount, the test failed | CSharp + BugFix + Tests |
| `[1,2,4,102]`: C#, order, the test did not fail | CSharp + Tests |
| `[5,2,3,103]`: TypeScript, billing, the test failed | TypeScript + BugFix + Tests |
| `[5,2,4,104]`: TypeScript, shipping, the test did not fail | TypeScript + Tests |

The consumer is the public `Predict` of the same instance after each Train; we do not claim a ready downstream execution. **4 Train in total**: 2 initial+2 subsequent; 8 presentations of records; 16 Predict; 0 optimizer updates/0 plan generations. The "before" states belong to the already trained old table, not to an empty router. A reuse of identical A0/B0 is admissible by 01, but the main budget of 16 does not assume it. Do not add a control without training automatically.

Keep the four `_train` tables, the real masks and separately the two old and the two new results. Retention applies only to the old answers that were right before the next Train. The cost of the initial preparation and of the subsequent replacement — separately; also show the memory sizes, the number of presentations, time/RAM, model layers=0 and the actual level of the Unit. A failure of the hypothesis: B does not keep a single additional old right answer or its price in new errors does not correspond to the chosen goal. This is an observed trade-off, not a reason to hide a new error.

A future prompt: "Within the assigned programme check only O-retention with the four indicated training records and four fixed queries. Both native routers first assimilate the old pair. Then only one replay slot changes. Show 16 Predict and 4 Train; do not call the replacement of the table DPO. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not required, show the other changes and losses next to it. A local effect does not require mandatory repeats. Act within the direct assignment for the experimental programme; a repeated permission for each version is not required. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.". GOOD, an illustration: "one old route was kept, the new route with a failed test is erroneous; the memory volume is the same". BAD: "replay restored training, because the old example lies in the table".

## N49-04 — the supposed loss of the key is not confirmed yet

[Source 49:49–53](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/49-LOCAL-WIKI-DONOR-DELTA-2026-10-19/05-ALL-MECHANISMS-CROSSWALK-DOMAIN-APPLICABILITY.md:49>) supposes passing `RejectedType` instead of the original prompt/target into the neighbour index, but does not itself establish such a caller. Therefore this is **not a proven defect of the lexical Router** and not a reason to change its training.

The exact dependency: establish the link of the output `ToDpoMetricPair` with an insertion into a concrete native KNN/graph owner and a subsequent lookup of the same owner. If there is no link, the hypothesis is inapplicable to this path. If it is found, reuse the two lessons and four new questions [10 W/O](10-additions-language-restore-49.md), do not create a new panel: compare only key=defectType against key=the original prompt/target at the former payloads and query codec. First 4 encoding operations of the two TRAIN in two variants, 0 updates; bytes/keys show distinguishability, but not quality. Training calls and own answers can be assigned only after establishing this owner; the count of `StepMany` cannot be passed off as the number of its KNN updates. This is a concrete unfilled contract, and not "one more completed experiment".
