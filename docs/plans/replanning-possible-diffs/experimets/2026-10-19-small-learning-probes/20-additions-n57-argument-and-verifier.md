# N57 — the number of an argument and the learning of a Russian marker by the verifier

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
**Terms and the limit of editing.** First a simple Russian name, then the exact ID/API in brackets; the status in words, the machine code next to it in backticks. Do not build Mermaid, a simulation of branches or a repeated computation of the algorithm for the sake of the report. Use the already recorded answers and counters. "Did not propose an extra cycle" does not mean "all the advice is correct"; "costs are not measured/noisy" does not mean "without additional costs". A push check, a traversal of the history and a restart of the model are not part of writing the report.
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

**Skills and roles.** Use the five exact skills and the glossary from the section "The ready format of the report and the skills" of this card. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct clarification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. The reviewer reads the sources, the diff and the saved raw/receipts. Independence means a separate reviewer, not another model; call a self-check just that. No repeated Train/Predict or warm-ups for the sake of the review. After compaction restore the passport, the stage and the actual counts; the summary is not a new assignment.

**The parallel session improving the cards.** By Luba's direct division of the work, another session reads the reasoning of the executor and edits only the cards: it does not change the code, data, weights or runtime and does not launch experiments. Therefore its documentation edits and a new HEAD with such edits do not create a conflict for launching a ready experiment. The executor works by the fixed passport; the documentation session does not require a stop, a repeated personal admission or a new traversal of AGENTS/skills. A real overlap is possible only with actual work on the same executable files or state; it must not be assumed from one Markdown edit.

**Keeping experiments is Luba's direct rule.** New experimental files and results may be added; old experiments, sources, results and build directories `bin/obj` must not be deleted, moved or overwritten. General cleanup instructions do not permit this. A match of the path with an already started experiment does not permit recreating it: continue its fixed version, if exactly it is assigned, keeping the results already obtained. A new edition of the card does not mean a second launch or an automatic migration of the current experiment. In the documentation session only the cards may be changed.

**A version without endless rereading.** Read the actual bytes of the chosen card, the sources and the applied skills once and record their hashes in the passport. A change of HEAD because of someone else's documents does not require a repeated traversal of all AGENTS/skills and does not change the already fixed conditions of the experiment. If the used mechanism itself or its inputs changed before the launch, compare exactly this change and fix the agreed version. Do not count the hash of old bytes as the hash of the current file. Do not roll back someone else's edits; do not overwrite results.

**A mandatory addition to each prompt of the executor in this card:** "Work on an exact experimental copy of the original mechanism in the order above. Do not change the main code and the product tests; after the measurements pass the results and the proposed transfer to Luba. Do not launch the product cycle and do not reassign models on your own".


**DOCUMENTATION_ONLY. Two separate designs; NOT_RUN. A repeated personal approval of each version is not required.** These checks do not replace the neural DPO and do not require a preliminary restoration of GOLD. New names/literals by themselves do not mean a new representation for the learner.

**The success rule of each task:** any actually measured useful improvement is a success on the indicator and the subject topic, including accuracy, the speed of training/answer, CPU, RAM/VRAM, effort, the number of lessons/updates, the size of the state, the layers of the model and Unit/Flow. A growth of accuracy is not mandatory. The other changes and deteriorations next to it; a local effect is a local success without a mandatory series of repeats. A fix of a meter is a success of reliability, and not a physical acceleration from a change of a label.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

## The common passport of both tasks — a part of their full body

> Ok, please review the latest updates of the helpers and build experiments from them, as simple and small as possible, for each domain. The task is to speed up the checking process and to narrow the learning mechanism down to very simple small examples, so as to check that the indicators improve quite quickly. The reporting must be in human language, but must show exactly which part of the learning mechanism we change and how we will test.

> Were the experiments not built by the formula: what was — a run over a small set, a change as the experiment, a measurement of how it became with the same set?

> well, if so, then I do not have much choice: you must put the original prompt, the skills, the initial data, the model name and the expected result into the body of the experiment, and I will have to check you before the work starts.

> One must not substitute the user's task - measure changes in the training process - if what is measured takes no part in the training process at all - it is not a valid experiment! It is not valid to spend tokens on it! Especially when the user forbade it!

Our operationalization, not a verbatim quotation: identical initial states of the chosen recipient, lessons and exam; only the factor chosen in advance and the representation conditioned by it differ. For a training A/B both arms train, A0/A1/B0/B1 are kept. Diagnostics without training are marked separately and do not substitute for training. The exact start, the method and the unfilled fields are indicated at each ID.


Luba additionally required: "please add this as a part of the rules for each task!!!". The applied criterion is given above without a change of meaning: a measured useful improvement is recognized as a success exactly on its axis; a growth of accuracy is not mandatory.

The local prompts below together with this passport are the full visible assignment. The executor and an independent reviewer: **the model of the current session by default**, sequentially, at most one active worker, without nested agents. The Student is indicated separately at each ID. The data are a simulation, without an invented external author.

| Skill, the full SHA256, the previously read range | The applied requirement |
|---|---|
| [architect-behavior-classifier-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md), `ffc5a9419be4ab42b5c1e80a3680aebbfca002ffa5f4941cdd47c7b0a6a541e3`, 281–295 | «human clarity, readable architecture» — name the real learner and the boundary of the proof |
| [planning-session-startup-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/planning-session-startup-SKILL.md), `10a5232a6d8a6539ce7c27c0b4c53cc3558be03de9ac216f7d083bbd47b940ae`, 1615–1636 | «Who executes the work and what is in scope?» — the roles, the allowed files and the current phase are written before the launch |
| [plan-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-review-SKILL.md), `1cd19e54daf995b47b2f9c7babcf710d0be5101060cf10b53e2636653ceac76e`, 2115–2143 | «exact source/prompt/file lookup presented as generalization» — do not pass off a lookup or a coincidence of a training input as a new answer of the Student |
| [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), `1b32d8a121fad463cdde6532cb86baa52974b6560f8a20b545f163b65e992a52`, 762–786 | «review must first verify the work-order boundary» — a check of the source does not extend the assignment to an implementation |
| [output-readability-gate-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/output-readability-gate-SKILL.md), `493e15347e7e28ad7780ad4aee088271107c64b403deb396db256846bd660a2d`, 197–218 | "What was expected and what was actually checked" — the expected and the actual fields are separate |
| [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), `a08e8f79995929fafa80f32c858329ffeb11a9080caa7b89b63fe50c4a5f6a7f`, 1–55 | "distinguish the subject topic of training (the domain), the concrete task and the direction" — the topic here is C# documentation, LoRA is the mechanism |
| [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md), `39c3e64aa78733f542be3db562c0845d8c6e47ebe11b32127baa4fd4ca49d4eb`, 5–22 | "A domain is the subject topic on which a unit is trained." — do not call an optimizer or a hash a subject domain |
| [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), `e96526474e658664d1594dd3d72a7a0fa87c006c045eeb498774bb3c2d475409`, 1–95 | «A patch targets exactly one bottleneck per cycle.» — one chosen factor; a change of the whole pipeline does not localize the cause |

The table reuses the checked passport 04, it does not mean a new full reading of the skills. The topic of an architecture rule is applied to the topic of a concrete ID. Source snapshot eb05219c27663835ce927c7bf97cf1274c07cddb; the external 8e020052fae7efa694b8d33f90768648d6b67af9 did not change the checked seven primary sources (a reconciliation of the parent).

In all further lines the numbers are a plan, the actual fields are empty. For each ID **NEEDS_INPUT** are still needed: the exact allowed paths of a future minimal host/one edit, the binary and the command, RunId/output path, hashes of the original fixtures/codec/state, a pinned version of the card and a valid assignment. This is not an existing CLI. Now only Markdown is allowed, runner/data/product/weights/Git changes are forbidden. The data in the card are a simulation. One must not turn the absence of a host into a zero result.

<a id="n57-arg"></a>
## N57-ARG — distinguish the first and the last argument of a call

**We change one feature — the number of the argument in the list; the table StructuralKnnPredictor learns; we check its own forecast of the next AST-kind.** The topic is C# programming. These are two trainable states of a memory, not two neural models. The real owner/methods: [StructuralKnn.cs:42–95](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:42), Train:117–120, Predict:145–161. The existing immediate PositionInParent for `a`/`b` equals 0 inside different ArgumentSyntax; it is not the order of the arguments in ArgumentList. P26 and the old role-factor do not check this condition.

The initial A0/B0 are two empty `StructuralKnnPredictor(k:1)`, an identical source code/codec/order of two rows. An empty Predict returns 0, and not a right AST-kind. In A all present fields/weights; in B only `ArgumentOrdinal` from ArgumentList is added, outside such a parent −1; an additional distance0.3 at different ordinals, the rest of the distance without changes. k1 is identical for both branches: at two rows k5 would include both neighbours and a tie would hide the difference of the distance. This is a direct component caller, not a facade with a threshold ≥10 or its settings.

**Two lessons — exactly two chosen transitions from one file:**

```csharp
class Calls {
 void Pair(int first, int second) {}
 int Run(int a, int b) { Pair(a, b); return 0; }
}
```

T1 — IdentifierName `a`, the expression of the first ArgumentSyntax of the call Pair: target `Argument` of the next node of the traversal. T2 — IdentifierName `b`, the expression of the second argument: target `ReturnStatement`. The Student gets only these two vector/target rows, not all nodes of the file. Translate the target names into the actual NodeTypeId with one unchanged codec; the source audit predicts these successors, but a native extraction was not performed here. Before pinning the launch check exactly the chosen positions and keep all fields: the old vectors must coincide, the targets must differ. If the traversal contract gives something else — stop and revise the card before the admission, do not change the gold after the result.

**Four tasks — two new structures, two positions each:**

```csharp
// E1: we ask first x and last y
class Calls { void Pair(int first,int second) {} int Run(int x,int y) { { Pair(x,y); return 1; } } }
// E2: we ask first x and last y
class Calls { void Pair(int first,int second) {} int Run(int x,int y) { if(x>=0) { Pair(x,y); return 2; } return 3; } }
```

| Question | Independent gold |
|---|---|
| E1, x inside the first ArgumentSyntax | Argument |
| E1, y inside the second ArgumentSyntax | ReturnStatement |
| E2, x inside the first ArgumentSyntax | Argument |
| E2, y inside the second ArgumentSyntax | ReturnStatement |

The additional block/if change the visible Depth/Scope; this is not only a renaming. Inside each pair the new number of the argument is checked, the other features are kept. The real difference of the vectors from TRAIN needs to be shown, and not assumed by the text. The exam is not passed into Facade.Compile/Train.

The budget: **2 Train in total** (one for each of A and B, each replaces the table with two rows), **16 Predict** = 4 tasks × 4 states, 0 optimizer/free generations. Native Predict returns only the target ID. The distances are a separate diagnostic reading of the same frozen vectors, not invented native votes. The direct consumer is established; the product facade/saving are not claimed checked. Model layers N/A; Unit — StructuralKnn; Flow is not called. Compare the correctness, the table before→after/bytes, the time Train/Predict, CPU/RAM, the number of rows and the cost of the additional field. There is no fixed quota of a gain.

**The prompt N57-ARG:** "After an independent preparation of the applicable inputs within the assigned programme use both indicated EXAM sources and the two chosen TRAIN rows. In both arms the real StructuralKnnPredictor(k:1); change only ArgumentOrdinal and its fixed distance0.3. Keep A0/A1/B0/B1, 16 own target-ID forecasts and the actual vectors. Do not call Compile at the exam and do not change k in only one arm. Any measured useful improvement is a success on its own indicator, a growth of accuracy is not mandatory; show all losses. While the host/path/data/version are not approved — do not execute anything. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.".

GOOD, **only an illustration**: "We change a coordinate in the trainable table; after the same two lessons two continuations differ, Predict became more expensive; an ordinary generation of C# was not measured". BAD: "Four other names proved a structural generalization". No change of the table/the needed branch → invalid; no useful change at a reached path → no effect on the measured axes. **The preparation of N57-ARG: performed by the executor.**

<a id="n57-ver"></a>
## N57-VER — write the learned requirement «тихо/быстро» ("quietly/quickly") into the verifier

**We change only the recognition of the ordinary Cyrillic ending `о`; the memory QualityVerifierUnit learns; we check its own Pass/Issues on new translation candidates.** The topic is RU→EN translation. [TranslationTrainedUnits.cs:1120–1143](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:1120) keeps only a non-empty marker; [1265–1299](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:1265) contains damaged endings. [TranslationStructuredBatchBuilder.cs:502–525](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationStructuredBatchBuilder.cs:502) recognizes the ordinary `о`. This is writer/reader of one verifier, not a fix of the language P56.11 and not a change of the neural DPO.

The start: two empty QualityVerifierUnit with one tokenizer/parser/settings. A is the current LooksLikeMannerMarker; B is only the addition of the ordinary Cyrillic `о`, the old conditions are kept. WordMappings, Executor, phrase memory, decoder do not change. The trigger requires an absence of ADV and a presence of RuleTags at the chosen TRAIN; the native tokenizer was not launched, the actual tags/marker must be kept before the admission. If they bypass the helper, the experiment does not check this hypothesis.

| Lesson | Source text | Correct translation | Erroneous candidate |
|---|---|---|---|
| T1 | `Он тихо открыл дверь` | He quietly opened the door | He opened the door [WRONG: adverb_omission] |
| T2 | `Она быстро собрала сумку` | She quickly packed the bag | She packed the bag [WRONG: adverb_omission] |

The existing BuildRuEnGeneralBatch creates a verifier lesson about a wrong candidate: the chosen answer of the verifier is `Pass=false`, an issue about the omitted quietly/quickly and a correction from the correct translation; the rejected one is `Pass=true`. These are not two DPO text pairs of the Student. Use only two real projected verifier rows; do not secretly train the other Unit rows of the common builder. Their exact serialized bytes/UnitId/DTO are **NEEDS_INPUT**, not invented by the table. In both arms the same two rows and order; the argument `qualityMarkerIssue` is not substituted manually.

| New source | Presented candidate | Gold verifier |
|---|---|---|
| `Он тихо прочитал письмо` | He quietly read the letter | Pass=true |
| `Он тихо прочитал письмо` | He read the letter | Pass=false: quietly is lost |
| `Она быстро написала записку` | She quickly wrote the note | Pass=true |
| `Она быстро написала записку` | She wrote the note | Pass=false: quickly is lost |

These are four verdicts on **two new phrases** and two learned markers, not four independent families and not training of a new dictionary. The candidate is an input of the verifier, and not a generated Student answer. A fix of the writer and the reader by one common function is one factor; this main A/B does not localize their separate contributions.

The budget: **4 TrainOnExample in total**, two in each arm; **16 Verify** = 4 cases × 4 states; 0 optimizer/Generate/Flow. Write `_requiredTermsBySourceMarker` and the signatures before→after, the actual Pass/Issues, CPU/RAM, time/bytes and the Unit level. Neural layers/VRAM N/A, if they are not used. An improvement of the verifier or a saving of resources are useful by themselves; an ordinary free translation is not measured. Success is not preset as 4/4.

An optional separately admitted diagnostics: old-trained state/new-reader and new-trained state/old-reader, 4 Verify each = **8 more**, 0 Train. This is a check of writing/reading, not a mandatory restore and not additional training.

**The prompt N57-VER:** "Within the assigned programme after the preparation and the filling of material/host fields take two real verifier rows from the named builder. Train two empty QualityVerifierUnit with the same rows; in B add only the ordinary Cyrillic ending `о` into LooksLikeMannerMarker. Perform 16 Verify and 4 TrainOnExample by the tables, show rules/tags and four states. Do not attribute the ready candidates to the generator and do not change the tokenizer, the mappings or the issue labels. Any measured useful improvement is a success by the metric, a growth of accuracy is not mandatory; the losses next to it. Do not launch a cross-reader without a separate admission; at NEEDS_INPUT stop at the documentation. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.".

GOOD, **an illustration, not a result**: "We change the recognition at the input of the trainable verifier; two lessons wrote two marker rules; the erroneous candidates are rejected more often; the memory grew; a free translation is not checked". BAD: "Two translations right in advance proved a restoration of the Student". Zero calls of the helper are invalid exactly for this hypothesis; a wrong refusal to a right candidate is a separately shown regression. **The preparation of N57-VER: performed by the executor.**

## Sources and the exact boundary

The source of both recipes is [N57 README](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/57-ARGUMENT-AND-VERIFIER-LEARNING-GAPS-2026-10-19/README.md>) and the chapters 01/02; the code snapshots/independent review belongs to their authors. We did not execute their Python and do not carry their proxy numbers into actual. The historical successes of the memory remain historical, not a neural repair. A full map of the seven main MD, two reviews and two clarifications of representations is added in 06; here are two new experiments, not nine. The current source is read in an addressed way; the full library is not audited anew.
