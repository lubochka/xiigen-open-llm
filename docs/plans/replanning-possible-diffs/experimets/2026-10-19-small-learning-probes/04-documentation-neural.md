# D — two neural lessons and own new answers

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


**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of a measurer is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

## A passport for Luba's personal check — D-review-2026-10-19-v1

**The common block was lifted on 20.10.2026.** The six fields below are tasks of the preparation of the executor. The data, the initial state, one factor and the way of the call are set by the card assigned by the single index. If a concrete recipe is still missing, this is the remaining work of the author of the card; the executor does not look for a replacement over the whole repository. At an assignment to execute the programme, the preparation and the launch go within its limits without a new personal agreement of each field. This document pass does not execute new experiments.

### The original assignment, verbatim (translated from Russian)

> Ok, please review the latest updates of the helpers and build experiments from them, as simple and small as possible, for each domain. The task is to speed up the checking process and to narrow the learning mechanism down to very simple small examples, so as to check that the indicators improve quite quickly. The reporting must be in human language, but must show exactly which part of the learning mechanism we change and how we will test.

> Were the experiments not built by the formula: what was — a run over a small set, a change as the experiment, a measurement of how it became with the same set?

> well, if so, then I do not have much choice: you must put the original prompt, the skills, the initial data, the model name and the expected result into the body of the experiment, and I will have to check you before the work starts.

Our operationalization, not a verbatim quotation: A trains the present mechanism on two lessons; B trains the same mechanism with one chosen change on the same lessons. The initial Student, the frozen reference, the tokenizer, the order and the exam are identical. For both we show the state and the answers before/after. **The fix itself is not chosen yet — see B1 below.** The old control "no update / two updates" checks the presence of assimilation, but does not compare two learning algorithms and is not proposed as the first repair.

### Who executes, who learns, which state we take

The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct specification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. In the current document phase the runtime is not launched. The data are labelled simulation; the name of the executor is not the origin of the lessons.

The Student is the project **`TransformerModel.LlmModel`, rp01-csharp-small/v1**, the subject topic C# documentation. The namespace is read in [LlmModel.cs:22](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:22). The checked text [generation-v1.json](C:/Projects/llm_mvp_core/config/code-documentation/generation-v1.json) sets vocab629, context2048, hidden512, 4 layers, 8 attention heads/2 KV heads, FFN1408; LoRA rank8, alpha16, dropout0, the target q_proj/v_proj. These are parameters of the file, not a measured ability of the model. Layer/tensor counters are not used to guess the architecture.

| Initial part | Exact source / established identity | What is not confirmed yet |
|---|---|---|
| Config | `C:/Projects/llm_mvp_core/config/code-documentation/generation-v1.json`; SHA256 `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40` | The file is read and the hash computed; a native load was not executed here |
| Tokenizer | `C:/Projects/llm_mvp_core/config/code-documentation/tokenizer.json`; SHA256 `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066` | The hash of the file coincides with the config; the tokenizer was not launched, the length of our prompts in tokens is not measured yet |
| Saved base B0 | [Program.cs:315–332](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:315): saved Step1, root without a parent, `InitialBaselineNoUpdate`; 55 full entries, 39 base and 16 LoRA tensors | The exact allowed path manifest/weights and a fresh hash of these bytes are **NEEDS_INPUT (B4)**. Source pins: weights `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`, manifest `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`; this is a reading of constants, not a new check of the weights file |
| Frozen reference | A second independent `Load()` of the same B0 in Program.cs:328–331; the parameters stay frozen | The exact path/identity is taken from B4; it cannot be replaced by a random or an already trained policy |
| Optimizer | One `DpoTrainer.CreateForProjectLora` per arm, [Experiment.cs:160–167](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:160); the actual settings are taken from the trainer | The initial C# settings, m/v/step, the absence or the exact path of the original state and its hash are **NEEDS_INPUT (B5)**. Do not carry the ENRU constants over to C# |
| RNG | Config: baseInitializationSeed/rootInitializationSeed20261014, streams rp01-policy/rp01-reference; trainer Capture/RestoreRandomState | The initial cursors and the identity of the snapshot are **NEEDS_INPUT (B5)**. A seed does not replace a snapshot of the current RNG |

### The applied instructions and skills — inside the card

Below are the SHA256 of **the full files**, but the meaning reading was addressed, in the indicated ranges. This is not a claim of a full reload. The volume of work is determined by Luba's current direct assignment; the old common manual admission of each version was cancelled on 20.10.2026. A skill and another's recommendation do not extend the assigned programme.

| Instruction file | SHA256 | Actually read |
|---|---|---|
| [K/AGENTS.md](C:/Projects/llm_mvp_core/AGENTS.md) | `6820bc8fa8ba9b0ae925e3829eeb3237a2416228111b9a3f7e6af7a7fb153eeb` | 1–42 in this document pass |
| [K/CLAUDE.md](C:/Projects/llm_mvp_core/CLAUDE.md) | `01245f0cf08bfede6fd1f303f5d2b5c28fa09194c10d68e3e8dd07a4ecfd23fa` | 1–42 in this pass |
| [P/AGENTS.md](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/AGENTS.md>) | `260718a01087d03d00080a39c15e7080f849d6b6708162a627c540f998d3ebec` | 1–28 in the preceding preparation; the hash is reread now; the direct current user instructions are also given in the message |
| [P/replanning/AGENTS.md](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/AGENTS.md>) | `f7d6db96db7f22017cb8b2f72a7c47f214163fa6ff0d8b1285cc23d66795e69c` | 1–28 in the preceding preparation; the hash is reread now |

| Skill, SHA256 and addressed reading | A short quotation and the application |
|---|---|
| [architect-behavior-classifier-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md), `ffc5a9419be4ab42b5c1e80a3680aebbfca002ffa5f4941cdd47c7b0a6a541e3`, 281–295 | «human clarity, readable architecture» — name the real learner and the boundary of the proof |
| [planning-session-startup-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/planning-session-startup-SKILL.md), `10a5232a6d8a6539ce7c27c0b4c53cc3558be03de9ac216f7d083bbd47b940ae`, 1615–1636 | «Who executes the work and what is in scope?» — the roles, the allowed files and the current phase are written before the launch |
| [plan-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-review-SKILL.md), `1cd19e54daf995b47b2f9c7babcf710d0be5101060cf10b53e2636653ceac76e`, 2115–2143 | «exact source/prompt/file lookup presented as generalization» — do not pass off a lookup or a coincidence of a training input as a new answer of the Student |
| [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), `1b32d8a121fad463cdde6532cb86baa52974b6560f8a20b545f163b65e992a52`, 762–786 | «review must first verify the work-order boundary» — a check of the source does not extend the assignment to an implementation |
| [output-readability-gate-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/output-readability-gate-SKILL.md), `493e15347e7e28ad7780ad4aee088271107c64b403deb396db256846bd660a2d`, 197–218 | "What was expected and what was actually checked" — the expected and the actual fields are separate |
| [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), `a08e8f79995929fafa80f32c858329ffeb11a9080caa7b89b63fe50c4a5f6a7f`, 1–55 | "distinguish the subject topic of training (the domain), the concrete task and the direction" — the topic here is C# documentation, LoRA is the mechanism |
| [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md), `39c3e64aa78733f542be3db562c0845d8c6e47ebe11b32127baa4fd4ca49d4eb`, 5–22 | "A domain is the subject topic on which a unit is trained." — do not call an optimizer or a hash a subject domain |
| [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), `e96526474e658664d1594dd3d72a7a0fa87c006c045eeb498774bb3c2d475409`, 1–95 | «A patch targets exactly one bottleneck per cycle.» — one chosen factor; a change of the whole pipeline does not localize the cause |

### What prevents the handover for execution

| Field | State and the exact missing part |
|---|---|
| B1 — one factor of the fix | **NEEDS_INPUT**: a concrete change of the present algorithm, the exact owner/method and the justification. Update on/off does not fill this field |
| B2 — an available small path | **The preparation of the executor**: a small micro-paired dispatch/ValidOptions/admission for two pairs is required. Below a connection design is described, not an existing CLI command. In an assignment to execute the experiment its limited implementation is part of the preparation; in an assignment to design it remains a description. There is no separate personal admission by ID/SHA. |
| B3 — the exact bytes of the material | **NEEDS_INPUT**: the materialized two simulation rows and four evaluation rows, a hash-bound admission/identities. The texts and the gold below are fully set; runtime files are not created now |
| B4 — B0/reference | **NEEDS_INPUT**: concrete allowed paths and an independent reconciliation of the bytes with the indicated source pins |
| B5 — optimizer/RNG | **NEEDS_INPUT**: the exact original settings/state/cursors and a way of an identical start of both arms; the numeric hashes are unknown |
| B6 — an allowed write and the command | **NEEDS_INPUT**: the final manifest of allowed files, a private RunId, a new isolated output path and the real command after the implementation of B2. Now only README/01/03/04/08 Markdown of the current assignment is admissible |

There are **6** technical preparation fields; they are filled by the executor, and not by the user. The journal records the version of the document, the chosen recipe, the data and the acting assignment. This ensures reproducibility, but does not require a separate approval of the SHA. For new concrete one-factor recipes also use [N60](23-additions-n60-small-learning.md).

**The native DPO/LoRA and the C# generator exist; this exact RP01 runner accepts so far calibration1 or main500, and not two pairs.** Below a concrete future mode `micro-paired` for two lessons is set. Such a command does not exist now: a narrow connection and admission are needed, but the trainer itself and the four-task evaluator already exist. Do not weaken the regular modes and do not do two calibration resets.

The human question: after two opposite examples, will the Student explain better which argument is subtracted from which? This is a narrow check of a close transfer, not a "mastered programming language".

In both arms the neural Student learns and its LoRA matrices change from two lessons; we compare its own four new explanations. Between the arms only the agreed B1 must change. Until B1 is chosen, this is an exact preparation of data and measurements, and not a claimed repair hypothesis.

## The real learner and recipient

[CodeDocumentationSimulationDpoExperiment:159](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:159) creates `DpoTrainer.CreateForProjectLora`, [186](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:186) calls `StepVector`. [ValidOptions:224](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:224) limits to 1/500; ENRU additionally fixes batch10/50 updates. For other Units a small Train may be available: this is a limitation of the indicated path.

The attached LoRA matrices A/B and the AdamW m/v/step change; these are matrices, not the names of the experimental arms. The base, the frozen reference, the tokenizer, the original tensors and the decoder are fixed. The admission of the material already compares the tokenizer SHA of the model [120–125](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:120); N39 does not mean that exactly this caller lacks a check.

**The actual C# consumer:** [CodeDocumentationSimulationDpoEvaluation.Evaluate:15–19](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs:15) → materializer67–69 → `BindVerified`76 → `CodeDocumentationStudentGeneration.Generate`96. Check 53 admits from 1 to 100 evaluation rows; four tasks are admissible by this counter, but the capacity of the exact prompts is not measured yet. Checks 58–64 reconcile the candidate hash/full checkpoint. For A1 and B1 the corresponding saved trained candidates are read; for both initial states the checked B0. This is the own answer of the Student, not a dictionary and not a translation-only `SimulationDpoReadOnlyStudent.Generate`. The full checkpoint identity and compatibility remain B4; a random base is not promised a knowledge of C#/Russian.

## The minimal future link for two lessons

[RunOptions:25–28](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:25) already contains `ExpectedPairCount`, `BatchSize`, `MaximumUpdates`, `LoadModels`. For C# documentation a separate non-overlapping mode **micro-paired** is proposed: ExpectedPairCount=2, BatchSize=1, MaximumUpdates=2, one pass T1→T2, without an automatic wall-clock limit. The names of the mode/the future call are a design, not an existing CLI command.

The source of the logic for an experimental copy: the dispatch in [tools/Rp01SimulationDpo/Program.cs:122–130](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:122), `ValidOptions:224–230` and a hash-bound admission of the two simulation rows. Do not change the original tools/Program.cs: a limited host is placed only in the experimental area indicated in a concrete card. Before training fix the TRAIN hash and two arms of one study declared in advance with independent issued/completed journals. A new RunId by itself does not bypass the marker domain+Mode+InputSha256; do not delete old markers. Do not weaken the regular calibration/main500 and ENRU guards. The simulation source is not masked as an external teacher.

Use the existing [LoadModels:315–332](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:315): the same checked saved B0 with an exact manifest/weights/Step1, independent policy/reference and a fresh readback. The Tokenizer/reference/base of both arms are identical; they are not retrained and the model is not reduced for the sake of speed. The owner of training remains one: `CreateForProjectLora` once at 160 → batches175 → `StepVector`186 → full fresh checkpoint/optimizer/RNG readback197–205. The exact mask, the mutation recipient, the serialization and the other checks are reused. **This is a missing connection of an existing path, not a proposal to write a second trainer.** The exact A/B and the count are below.

## Two lessons

The exact prefix before each TRAIN/EXAM code: `Explain in one short English sentence what the method returns. Describe argument order. Code: `. After one space the code from the table follows. Do not change this stimulus between training, scoring and the own generation.

| TRAIN | Source code | Chosen | Rejected |
|---|---|---|---|
| D-T1 | `int Delta(int first,int second){return first-second;}` | `Returns the first argument minus the second argument.` | `Returns the second argument minus the first argument.` |
| D-T2 | `int Delta(int first,int second){return second-first;}` | `Returns the second argument minus the first argument.` | `Returns the first argument minus the second argument.` |

## Four new tasks and an independent truth

| EXAM | Code | The right meaning; the rejected contrast |
|---|---|---|
| D1 | `int Gap(int a,int b){return a-b;}` | The first minus the second; the reverse order is erroneous |
| D2 | `int Gap(int a,int b){return b-a;}` | The second minus the first; the reverse order is erroneous |
| D3 | `int Diff(int left,int right)=>left-right;` | The first minus the second; the reverse order is erroneous |
| D4 | `int Diff(int left,int right)=>right-left;` | The second minus the first; the reverse order is erroneous |

The gold is determined by the operands before the result. For scoring the two exact TRAIN phrases in the right order are used; the own answer is assessed by meaning, paraphrases agreed in advance are admissible. Executing the code is only a possible oracle, not an answer of the Student.

## One factor and the smallest budget

**The main A/B design:** A gets T1→T2 through the present trainer; B gets T1→T2 with one future change B1. Both start from the same weights, reference, tokenizer and an identical optimizer/RNG state. Do not replace B1 by a new Student, a dictionary, another exam or by switching off training in A.

The planned budget after the permission and the removal of B1–B6: **2 launches of the training owner, one trainer per arm; 4 StepVector and the expected 4 optimizer updates** (confirm the actual calls by a trace). Four Evaluate calls, one for each A0/A1/B0/B1, give **16 generations and 16 pair-score evaluations = 32 candidate-score computations**. These are external operations; the internal policy/reference forward/backward and the autoregressive steps are not declared 32 and are counted separately, without double summation. Each of the two future Runs uses LoadModels, which creates policy/reference and a separate fresh readback; the exact number of low-level loads is recorded by the trace, not equated to the number of Runs. Training generations, repeats, additional profiles and ablations are not included in the budget.

The historical variant D "A without an update / B with two updates" is **a separate control of the ability to learn; the former common label NOT ADMITTED is cancelled**. This variant is not part of the chosen repair experiment. Its 2 updates and 8 generations at a proven common baseline cannot be substituted into the budget of the repair with two learning arms. In the current design all four states are recorded, no shortcut is built in.

The exact planned settings of the evaluator for both branches and all states: temperature0, topK0, topP1, seed17, `MaxNewTokens=64`, the passed `MaxAnswerChars=160`. They differ from the regular defaults of the config and must be explicit arguments of the evaluation, without overwriting the config; 160 is not considered a proven actual cap. A maximum of **1024 new tokens** for 16 generations, not a forecast of the duration and not a timeout. [CodeDocumentationStudentGeneration](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationStudentGeneration.cs:40) uses owner-input-verbatim-no-prefix-v1: the given prefix is added exactly once into OwnerInput. The capacity must be confirmed by a future allowed preflight; the tokenizer was not called here. Record the own answers, the chosen/rejected scores and the margin separately: a growth of the margin at a drop of chosen does not prove an improvement of the answers.

Any measured useful improvement is **a success on its own indicator**, including the speed of training, CPU, RAM/VRAM, effort/the number of lessons or updates, the bytes of the state and layers/Unit/Flow. For acknowledging a resource success a growth of right answers is not required; the worsenings are shown next to it as the price. Two updates may be too short for a reliable comparison of costs — then write "indistinguishable". Loading/warmup, training, generation and saving are measured separately; the work, the lessons and the way of measuring are comparable. One cannot promise an ETA, introduce an automatic 30-second limit or increase the number of lessons after the result.

## Other subject profiles and separate next questions

EN→RU translation: take two actor/object TRAIN and four new sentences with a full gold from [10 L](10-additions-language-restore-49.md); replace the whole panel with them, keeping the budget of D. This is a real neural profile, not ContextualDictionary. The fresh factor A₀/2A₀ from 10 L is a **separate** comparison with 4 updates/16 generations, not part of the control D without training. The C50 m-only reset from 07 is yet another question.

The SQL profile is set in [02](02-programming.md). Its native trainable recipient and the contract for SQL pairs require a separate confirmation; the existing SQL reference matcher does not replace the learner.

### The full visible prompt for a future executor — conditional, not a dispatch

> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.

> Within the assigned programme choose a fitting one-factor recipe yourself and fill B1–B6 by the available data and code. Do not require from Luba the name of the card, the SHA, a ready command or a new permission for each version. Record the choice before the measurement. Name a real external block only with a proof of a concrete unsuccessful attempt; an unfilled passport is not one.
>
> Within the assigned experimental programme, after filling B1–B6 by a concrete recipe: the subject topic is C# documentation; the goal is to compare the real training of the present Student with the same training after one change B1. A repeated personal approval of the version is not required. Use the project LlmModel rp01-csharp-small/v1 and the exact identities from the passport. A and B get the identical two lessons D-T1/D-T2 in this order, batch1, one pass, two StepVector per arm. Do not replace A with a control without training. Reference/base/tokenizer are unchanged; the optimizer/RNG start is identical according to the filled B5. The data have the origin simulation.
>
> Apply only the assigned experimental copies and keep the real owner CreateForProjectLora/StepVector. A small host must be described in a concrete card together with the dependencies, the capability binding and the command; do not choose another project or a bypass of the guards instead of it. The implementation of this described host is part of the assignment to the executor for the experiment and does not require a separate personal admission of the SHA. Do not change the original calibration/main500/ENRU/admission. Do not create a substitute capability, do not substitute the assembly identity and do not reset the trainer between the lessons. If the host binding is not yet defined in a concrete recipe, the author of the card completes its document contract; this incompleteness does not block the other ready experiments.
>
> For the four tasks D1–D4 use the verbatim prefix and the code from the tables of this body; the gold and the rejected side are not part of OwnerInput. In A0/A1/B0/B1 call the real C# Evaluate→CodeDocumentationStudentGeneration with temperature0,topK0,topP1,seed17,MaxNewTokens64,MaxAnswerChars160. After training read the separate saved candidate of your arm. The plan is four Evaluate, 16 own answers, 16 pair evaluations/32 side scores; record the internal operations without double counting. Do not add training generations, new examples or a repeated launch beyond the indicated budget.
>
> Keep the raw answers and the exact identities before/after. Check the meaning of each answer by a rubric fixed in advance; show separately chosen/rejected/margin, the real LoRA updates, the frozen reference/base, loading/training/answer/saving, CPU/RAM/VRAM/bytes, the layers of the model and the really reached links Unit/Flow. Acknowledge any useful measured shift as a success on its indicator and describe it together with the losses. Zero right answers before and after means the absence of an accuracy gain, but does not cancel a measured resource success. Do not call Hash/loss an improvement of the own answer. Assess a fix of the meter as a success of reliability; do not declare a change of a label a physical acceleration. An unreachable learner, a mismatch of identities/admission, an EXAM leakage, an exceeding of the allowed number of actions or the absence of a required state mean invalid/blocked, and not zero accuracy. At such an event keep the available traces and stop; do not bypass the protection, do not repeat the experiment. Commits, push, an external teacher and other experiments are not part of this scope.

> Show where the factor participates in the training of the Student or determines the use of its result. Include the exact file/method of the original code and the way to fix it. Loading the data and reading the trained weights are admissible as dependent links; fictitious additional lessons are not needed for them. Any useful measured improvement is a success on its axis; a growth of accuracy is not required.

### The expected result and the empty actual fields

A checkable comparison is expected, and not a guaranteed growth of accuracy: two opposite tasks about the order of the arguments must differ in meaning. A quality success is an own more correct answer; a resource success is an actually measured reduction of costs, regardless of the presence of an accuracy gain. All other values and worsenings are shown openly. A zero signal, a worsening and an invalid experiment are admissible conclusions. A change of the weights by itself confirms only a change of the state.

| Task / expected meaning | A0 actual | A1 actual | B0 actual | B1 actual |
|---|---|---|---|---|
| D1 — the first minus the second | | | | |
| D2 — the second minus the first | | | | |
| D3 — the first minus the second | | | | |
| D4 — the second minus the first | | | | |

| Actual measurement | A: before → after | B: before → after |
|---|---|---|
| State hashes; reference/base; optimizer/RNG | | |
| Chosen / rejected / margin for each task | | |
| The time of loading, training, answer, saving — separately | | |
| Peak RAM; bytes of the state; the actual Run/StepVector/optimizer/Generate | | |
| Parameters and layers of the model: total / trainable, before → after | | |
| The really triggered Unit/Flow levels, before → after | | |
| Effort: lessons, manual actions, repeats; losses and limitations | | |

**GOOD — only an illustration of the form, NOT a measurement:** "We change exactly [the agreed B1] inside [owner]. In both arms the lessons got into DpoTrainer and changed LoRA; the answers were given by the C# Student from the corresponding saved candidates. Invented numbers: A0 1/4→A1 1/4; B0 1/4→B1 2/4. One new task improved, the other errors and all 16 raw answers are attached. Time/RAM are not measured in this example; the state hashes and the trace are also not presented here. The conclusion would be only about a local improvement of this panel, not about a restoration of the whole RP01". **BAD:** "The LoRA hash changed — training is restored" or "A without training lost to B, so the algorithm is fixed".

There are no actual results of this passport; empty cells do not mean zero. The full method is [01](01-method-and-report.md).

<a id="d-context"></a>
## D-context — a short proof must not get lost behind a long fragment

**A dependent section; the last queue after the direct training experiments.** The absence of a new update by itself does not forbid packing: it is admissible if it is concretely established how it delivers inputs into training or returns the result of a trained state. In this setup such a link is not proven yet; the artificially composed SearchResult below do not replace it. The author of the card must name the original writer/state/consumer and the origin of the checked inputs before handing the recipe over to the executor. Do not add formal lessons for the sake of the admission. The former unconditional OUT_OF_LEARNING_SCOPE is cancelled; a packing fully independent of training remains outside the training queue.

**We change the delivery of the context, nobody learns here.** This is an exact zero diagnostics P69.5/N28-H2, separate from DPO. [HybridRetriever.Retrieve:28–35](C:/Projects/llm_mvp_core/08.GraphRag/HybridRetriever.cs:28) passes the ranked Results into the private `BuildContext`; [lines 93–103](C:/Projects/llm_mvp_core/08.GraphRag/HybridRetriever.cs:93) format a snippet and do a break when exceeding 12000 characters. A keeps the break; B changes only it into skipping the current too large snippet. The order, the budget, the newline and all texts are identical.

For each of the four inputs one and the same order of three real `SearchResult` is set in advance: the first Type=`note`,Name=`header`,RawText=`Project facts.`; the second Type=`note`,Name=`long`, RawText is exactly 12001 characters `x`; the third Type=`fact`,Name=`answer`, RawText from the table. The NodeIds are unique inside a query; the scores 3,2,1 support this frozen order. These are inputs to packing, and not a substitute of learned retrieval. The threshold 12000 is an already existing native contract, not a new speed quota.

| New question | RawText of the third result and an independent gold |
|---|---|
| `Who calls Save?` | `Checkout calls Save.` → Checkout |
| `Which method validates the invoice?` | `ValidateInvoice validates the invoice.` → ValidateInvoice |
| `Which DTO does Submit accept?` | `Submit accepts OrderDto.` → OrderDto |
| `Which table does Persist write?` | `Persist writes InvoiceAudit.` → InvoiceAudit |

Do not pass the gold into a separate field of the generator: only the actual ContextText. The first snippet fits, the second does not fit at any newline, the third is small and fits after skipping the second. The checked contract is the presence of the exact third fact in ContextText at the former order of the remaining fragments. The native `used` counts only snippet.Length and does not include the AppendLine separators: 12000 is its threshold, and not a proven strict size of the whole output. This is a separate P69.8, we do not fix it in this A/B. The labels of all three Results by themselves do not prove a delivery of the text yet.

**The budget after establishing the indicated dependency: 0 lessons, 0 updates, 8 calls of the original BuildContext in an experimental copy** on four frozen lists in two variants. BuildContext is private: move the exact original method together with the necessary dependencies and make an identical narrow experimental access in A/B; do not extend the product API. The copy is allowed by the user; a manual imitation of packing or another tokenization is another mechanism. Do not replace these 8 calls with a full Retrieve and an additional search. This will become a check of a concrete dependent link only at a confirmed origin of the inputs and a caller; there is no such confirmation in the card now.

The ordinary answering consumer of ContextText still needs to be established. The former proposal of 8 answers of a frozen model is a separate variant beyond the packing budget, not an automatic continuation. Its absence of a new Train is not a ban: a concrete reader of the trained result is needed. A reference prompt: `Answer the question using only the supplied project facts. If the fact is absent, say unknown. Question: … Facts: …`. Without an established reader an improvement of the answers cannot be claimed. For the chosen packing profile only the delivery of the context and its cost are measured; additional 8 generations are not assigned.

**A prompt after filling the concrete dependency:** "Execute only D-context by the assigned passport: four lists, 8 calls of the original BuildContext in the copies, one replacement break→continue. Use the writer/state/consumer indicated by the author and the origin of the inputs; do not replace them with a manual illustration of a link with training. Do not change the product API, do not launch additional Train/Retrieve/Generate. Show ContextText, the cost and the losses; the answer of the Student is not measured here. Any useful measured improvement is a success on the indicator and domain without a mandatory accuracy gain; the worsenings next to it. A repeated personal agreement of ID/SHA is not required. If the needed trace in the passport is not filled, the author of the card completes the document recipe, and the executor does not invent another learner". GOOD: "a short fact reached ContextText; the quality of the answer is not measured". BAD: "RAG learned to answer, because the needed node is in Results".
