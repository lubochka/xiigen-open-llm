# Translation and training pairs: a small addition 50–51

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

**Only a design; nothing was launched.** These materials appeared during the revision of the catalogue. They do not turn the old results E25/E26/E09/E43 into our measurements. For the neural RP01 [D](04-documentation-neural.md) remains; the POS checks below train the memory of another component.

Sources: [N50: POS](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/50-EXTERNAL-DOMAINS-E25-NOVEL-POS-SEAMS-2026-10-19.md>), [the small proposals N50](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/50-EXTERNAL-DOMAINS-CAUSAL-MICRO-EXPERIMENTS-2026-10-19.md>), [N50: pairs](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/50-NEW-EXTERNAL-DOMAINS-PAIR-IDENTITY-AND-INVERTED-PREFERENCES-2026-10-19.md>), [N51: parity and E26](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/51-GOLD-BRANCH-EXPERIMENT-CODE-PARITY-AND-E26-DETERMINISTIC-LOOKUP-2026-10-19.md>). Two different documents use N50-01/02/03: below the topic is always indicated, so as not to merge different findings.

## POS-1. Can the learner distinguish the VSO order from a command?

**A native component exists; its connection to the ordinary translation Unit is not established.** [PatternClassifier.Train:39–43](C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs:39) performs `_train.Clear(); _train.AddRange(examples)`. [Predict:46–54](C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs:46) reads this memory; an empty memory calls `PredictByRules`. The present [TranslationSemanticTokenizer:351](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:351) uses its own rule. Therefore the result of the component is **a label of the structure**, and not a quality of a full translation.

N50-POS-01. In A the training is switched off, B gets exactly one `Train` with two rows. In both objects `k=1`, one order of lessons and the same `Predict`. We do not use the default k=3 here: it includes both records and creates a voting with a tie. The only intervention is the acquisition of two neighbours, and not a simultaneous replacement of the rule.

POS is an explicit training input, not a claim about the quality of a labelling of raw text: DET=0, PRON=3, NOUN=7, VERB=8, ADJ=9, ADV=10. TRAIN: `[8,3,7] → VSO(2)`; `[8,7] → IMPERATIVE_V(3)`. EXAM and the structural truth accepted in advance:

| A new POS sequence | Expectation |
|---|---|
| `[8,3,9,7]` | VSO |
| `[8,0,7]` | IMPERATIVE_V |
| `[8,3,7,10]` | VSO |
| `[8,9,7]` | IMPERATIVE_V |

Budget: **1 Train, 2 records, 0 optimizer updates, 16 Predict observations** over four states. If empty original objects and an unchanged A are confirmed, **8 real Predict** are sufficient: four before and four after B. Keep the distances and the own label: a tie may leave a zero signal. A comparison of the learned Predict with the fixed Unit is a separate diagnostics of delivery: 4 cases × 2 recipients = 8 classifications, 0 new lessons. It does not replace the experiment of acquiring memory and does not prove an improvement of translation.

## POS-0. Is it safe to carry over the numbers of classes?

**OUT_OF_LEARNING_SCOPE: an independent ordinal comparator is excluded; allowed calls 0.** The eight transformations below are a kept reference budget, not a training experiment awaiting only an approval. There is no shown influence of a migration on the continuation of real training. Do not add lessons to mask this absence.

In [donor/current PatternClassifier:13–20](C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs:13) there are eight labels; in [Unit contracts:24–39](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:24) seven. The control is an unjustified ordinal cast; the change is **an explicit table by meaning**, without training. Four cases: SVO(0)→SVO, QUESTION_SV(5)→unsupported, QUESTION_VS(6)→unsupported, TOPIC_OV(7)→unsupported. Do not rename the last three into SVO_INF/UNKNOWN. **8 transformations, 0 lessons/updates**. A migrator of this checkpoint is not established yet; this is a design of a contract, and not a claim about a real error of migration. For a future migration the table and the unsupported policy are fixed before loading.

## POS-2. Does the distance distinguish short and repeating structures?

**OUT_OF_LEARNING_SCOPE for two independent distance-only checks; allowed calls 0.** The formulas and the concrete pairs below are kept as a source finding and an analytical control. A real training question is possible only at one chosen change of the distance in an established learner, really distinguishing lessons and its own predictions; this section does not set such a ready separate passport yet. POS-1 does not turn automatically into this experiment.

N50-POS-02 belongs to [SequenceDistance:78–86](C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs:78): the set of bigrams and `union == 0 ? 0`. These are two **separate** checks of the mathematics, not two changes of one experiment.

* **Empty bigrams.** Only the fallback at an empty union changes: equal sequences give 0, different ones 1. Four pairs and the fixed truth: `[8]/[7]→1`, `[8]/[8]→0`, `[7]/[7]→0`, `[8]/[]→1`. 4 calls in each arm, 8 in total, 0 training. This is a chosen contract of distinguishability, not a language accuracy.
* **Multiplicity.** set-Jaccard changes to multiset-Jaccard at non-empty bigrams; the fallback is unchanged. Pairs: `[7,8,7]/[7,8,7,8,7]→0.5`; the first sequence with itself→0; `[8,7,8]/[8,7,8,7,8]→0.5`; this last pair in the reverse order→0.5. 8 calls, 0 training; the last case checks the symmetry, and not an independent generalization.

The method is private: a limited future access to **this native method** is needed, not a new Python implementation instead of it. For the quality of the learner one may then separately choose one factor and POS-1, but its four cases do not have to show singleton/multiplicity. An improvement of translation must not be declared by eight distances.

## POS-3. Does the next lesson not delete the former knowledge?

N50-POS-03. A repeated `Train(newBatch)` replaces the memory; this is a regular batch fit, and not by itself a Git regression. Here **2 old + 2 new lessons** are needed, because two states of knowledge cannot be checked with only one package. Old: POS-1. New: `[3,7,8]→SOV(1)` and `[3,8,7]→SVO(0)`. A calls the second Train only with the new ones; B with the merged four, the order old→new. The factor is the preservation of the accumulated corpus; the computational price differs openly.

Before/after the second load four queries: `[8,3,7,10]→VSO`, `[8,9,7]→IMPERATIVE_V`, `[3,9,7,8]→SOV`, `[3,8,9,7]→SVO`. Both k=1. **4 Train in total**: one initial load and one next load in A/B each; 10 presentations of rows (2+2 in A, 2+4 in B), 16 Predict, 0 optimizer updates. Separately show the retention of two old and the acquisition of two new labels. If the real caller always passes the whole corpus, this risk is inapplicable to it. Replay is not a mandatory stage of the other experiments.

## PAIR-1/2. Are the preference pairs real lessons?

N50-pairs: exact/semantic ties and possible reversed labels. [The main D](04-documentation-neural.md) already contains two opposite operations and four golds independent by the code. Use this material, and not scale up others' 270/219/3000 rows.

**Admission — 0 updates.** Two input lessons: a correct D pair and its variant with `chosen == rejected`. Two calls of the existing Inspect on single sets; for the current RP01 an admission of the first and a refusal of the second **before training** are expected. The parent read of the primary Inspect: lines 57–75 reject ties and duplicates; a set is accepted in full or rejected. The numbers raw/admitted/trained are written separately from the actual pass, and not promised as an already ready audit API. A semantic tie requires an independent meaning, not only an equality of strings. The Generic/donor loader is another conditional path.

**The labelling is a separate future D contrast.** In TRAIN deliberately swap chosen/rejected only at the second lesson of D; B fixes exactly it by the arithmetic of the code. A/B get the same source and two texts; only the assignment of the preference changes. EXAM: D1–D4 with an unchanged truth. **4 StepVector/4 updates, 16 generations, 16 pair evaluations = 32 candidate-score computations**. A tiny RP01 caller is still absent. A suspicion by the length of rejected is not a permission to flip a label; without an independent gold the experiment is invalid. Report a no-effect or a worsening of the own explanations directly, even if the margin grew.

## The other clarifications without a duplication of experiments

| Finding | The smallest check / boundary |
|---|---|
| N50 overlap and random metadata | The similarity chosen/rejected inside a pair: four fixed pairs: identical strings; the same pair under another ID; a paraphrase; opposite operators. A reads the metadata overlap_ratio, B counts the token-set Jaccard: the number of common IDs / the number of IDs in the union; the tokenizer and the SHA are identical, an empty union is set in advance as 1. 8 computations, 0 updates. The first two have gold=1 and are equal to each other; for the paraphrase/operators the numeric gold is fixed by an independent count of the same tokens before the call of the candidate. Token overlap is not a semantic correctness |
| Separately P112: TRAIN/EXAM leakage | Match four EXAM of D with two TRAIN: 8 comparisons of records, 0 updates. This check is not the finding N50 overlap_ratio |
| N50 historical material/schema loader | Two materials: a current admissible one and a historical one with a differing schema; 2 load/admission attempts, 0 updates. First establish the exact historical loader by the source. Do not bypass a refusal of the current protected RP01 with a legacy mode |
| N51 E26 BuildDefault | [T](03-translation.md) starts from an empty memory and uses explicit TRAIN AddEntry. The ready BuildDefault is a separate control of delivery: four T EXAM, 4 choices, 0 new lessons. Its success is not training |
| N50/N51 a text reconciliation of the listed donor/current files | A comparison of texts is 0 native calls. A coincidence after the license does not mean a coincidence of the caller, the panel or the state. A future reproduction is a runtime experiment with a separate authorization, not a "read-only launch" |
| E09 denominator/codec and E43 fresh bigram | [C](02-programming.md), [07: syntax](07-conditional-probes.md#syntax) and [07: replay](07-conditional-probes.md#replay). An identical EXAM/recipient; bigram counts are not LoRA |

## A future prompt and a human report

> The mandatory part of this prompt: find launch/wait/status yourself in the catalogue of tools, read their schemas and skills/references of contract 31; issue the entry once and keep the handle. Wait for a live silent/running operation with the regular bounded wait/resume of the same ID until a terminal exit/deadline; two fast empty statuses require switching to wait, and not stopping the normal waiting. If wait is broken, use the independent H/R/claim/exit and PID+start. A Yield/timeout of a call is not equal to an exit of the process. Do not ask whether to continue waiting, do not shift the launch onto Luba, do not issue the entry again and do not choose results-NN. The absence of a log does not prove the absence of a launch. Check the real training of the assigned mechanism and the suitability of before; 0→0, an absence of training and an incomplete A/B leave the training goal OPEN, one report does not complete it. A late failure does not zero the updates; the unknown is null. The corrected recipe is assigned by the author, without a search by the executor and without steps until PASS. Keep the raw data; count any useful gain as a success of its metric only at a valid training comparison, with the regressions next to it. Luba's STOP/NEXT take effect immediately. The full rules: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md. Tool/wait reference: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md.

The fixed texts of four overlap pairs: (1) `Returns x-y` / `Returns x-y`; (2) the same two strings under another PairId; (3) `Returns x minus y` / `Subtracts y from x`; (4) `Returns x-y` / `Returns y-x`. The first two are identity; the third a semantically identical paraphrase; the fourth different operations. These meaning labels are not replaced by the number of common tokens.

Jaccard is a metric of the new experiment chosen in advance: if the historical overlap_ratio had another formula, a numeric inequality by itself does not prove a defect; the randomness of metadata is checked on identical pairs and on the dependence on the content of the tokens.

## Exact small profiles Angular, MongoDB and Elastic

These are proposed tasks of documentation and explanation of code/a query, **not a conducted execution**. For C# D remains, for SQL the profile 02. For the three profiles below the exact material is already set; what remains conditional is the connection of a native learner and an answering Student to this input. A browser or a database engine may separately confirm the gold, but not answer instead of the Student.

The common literal prefix for TRAIN and EXAM: `Explain the result in one short English sentence. State the button state or matching document IDs, then the reason. Input: `. After it **the whole** indicated template/query, the values of the variables, the documents and the mapping are passed. Gold and rejected are not part of the prompt; they are separate TRAIN targets or a closed assessment truth. The material below is created as a specification of this plan; an origin from the historical corpus is not attributed to it.

### Angular: the value of disabled

TRAIN uses the template `<button [disabled]="blocked">Save</button>`.

| Lesson: input values | Chosen | Rejected |
|---|---|---|
| `blocked=true` | `The Save button is disabled because blocked is true.` | `The Save button is enabled because blocked is true.` |
| `blocked=false` | `The Save button is enabled because blocked is false.` | `The Save button is disabled because blocked is false.` |

| EXAM: the full template and the values | The result right in advance |
|---|---|
| `<button [disabled]="busy">Send</button>`; `busy=true` | Send disabled: busy is true |
| The same Send template; `busy=false` | Send enabled: busy is false |
| `<button [disabled]="formLocked">Submit</button>`; `formLocked=true` | Submit disabled: formLocked is true |
| The same Submit template; `formLocked=false` | Submit enabled: formLocked is false |

This is a narrow understanding of boolean property binding, not a check of a browser render and not a general knowledge of Angular. Each query contains the expanded template; "the same" is an abbreviation of the plan table only.

### MongoDB: strict comparisons gt and lt

The TRAIN documents in each prompt: `[{"_id":1,"n":1},{"_id":2,"n":3}]`.

| Lesson: query | Chosen | Rejected |
|---|---|---|
| `find({n:{$gt:2}})` | `The matching IDs are [2] because only 3 is greater than 2.` | `The matching IDs are [1] because only 1 is greater than 2.` |
| `find({n:{$lt:2}})` | `The matching IDs are [1] because only 1 is less than 2.` | `The matching IDs are [2] because only 3 is less than 2.` |

| EXAM: documents and query | The result right in advance |
|---|---|
| `[{"_id":3,"n":2},{"_id":4,"n":4}]`; `find({n:{$gt:3}})` | `[4]`: 4 > 3 |
| The same documents; `find({n:{$lt:3}})` | `[3]`: 2 < 3 |
| `[{"_id":5,"n":2},{"_id":6,"n":5}]`; `find({n:{$gt:2}})` | `[6]`: 5 > 2; the equal 2 is excluded |
| The same documents; `find({n:{$lt:2}})` | `[]`: not one value is less than 2 |

### Elastic: an exact match of keyword

TRAIN mapping: `{"properties":{"status":{"type":"keyword"}}}`; documents: ID 1 — `{"status":"open"}`, ID 2 — `{"status":"closed"}`. The mapping and both documents are present in each prompt.

| Lesson: query | Chosen | Rejected |
|---|---|---|
| `{"query":{"term":{"status":"open"}}}` | `The matching IDs are [1] because status exactly matches open.` | `The matching IDs are [2] because status exactly matches open.` |
| `{"query":{"term":{"status":"closed"}}}` | `The matching IDs are [2] because status exactly matches closed.` | `The matching IDs are [1] because status exactly matches closed.` |

| EXAM: mapping, documents and query | The result right in advance |
|---|---|
| `phase:keyword`; ID 3 `phase=draft`, ID 4 `phase=done`; `{"query":{"term":{"phase":"draft"}}}` | `[3]`: an exact match of draft |
| The same mapping and documents; `{"query":{"term":{"phase":"done"}}}` | `[4]`: an exact match of done |
| `state:keyword`; ID 5 `state=pending`, ID 6 `state=ready`; `{"query":{"term":{"state":"pending"}}}` | `[5]`: an exact match of pending |
| The same mapping and documents; `{"query":{"term":{"state":"ready"}}}` | `[6]`: an exact match of ready |

In EXAM the mapping is expanded into the same JSON format properties/type as in TRAIN. The keyword fields are set explicitly; the text analyzer, fuzzy search and the order of the output are not examined.

### One chosen profile: how to distinguish the labelling from training

**First a question of design:** an independent check of these two TRAIN and four golds confirms the labelling, but has 0 learner updates and is not a result of training. This is not a mandatory runtime gate of six engine calls: the truth follows from the set contracts; an external oracle is a separate means of checking it.

**A future training experiment:** choose only one profile. The candidate chain is the same DpoTrainer.StepVector → LoRA/optimizer → the saved Student → its own GenerateDetailed from D. While there is no confirmed two-pair caller that keeps the whole profile input and calls this Student, the experiment is conditional. Do not replace it with an interpreter of the query or a table of gold. Base/reference/tokenizer, the order of the two lessons, seed, decoder and the four EXAM are identical; the short limit MaxNewTokens=64 from D is fixed before the launch.

The first variant is a D-control: A without updates, B gets two lessons. **2 StepVector/2 updates; 16 logical observations**, or **8 real generations** at a proven common initial answer and an unchanged A. If the PAIR contrast of fixing one swapped TRAIN label is chosen, both arms learn: **4 StepVector/4 updates, 16 generations**. This is another, separate experiment; do not launch both variants or all three profiles automatically. At an additional pair scoring: respectively 8 pair evaluations/16 candidate computations at an admissible reuse or 16/32 in an ordinary A/B; these are separate calls, not additional generations.

Compare the own states of the button/sets of IDs and the explanations; do not count an erroneous explanation by one coinciding ID. Show all four tasks before/after, the time of training and of the answer, the peak RAM/size of the state, the effort, updates, parameters/layers of the model and Unit/Flow separately. An improvement of a resource is useful with an explicit trade-off; a growth of the margin at a wrong answer is not quality. Zero learner calls is invalid; 0→0 right answers is an absence of a quality signal, and not a restoration of training.

The prompt: "Within the assigned programme choose one POS or PAIR sub-case. Keep the indicated lessons, four tasks, the native recipient and the only intervention. Show before/after of both arms, the actual calls, the memory of the state, the time of training/answers, the peak RAM, the effort, the number of trainable parameters and layers; indicate the levels Unit/Flow separately. For a component without a model write “neural layers are inapplicable”. Do not call a helper proxy instead of the native learner. If the branch is not reached, stop exactly this experiment as invalid. Do not launch the other cards as gates. Any actually measured useful improvement is a success on that indicator and domain; a growth of accuracy is not required, show the other changes and losses next to it. A local effect does not require mandatory repeats. Act within the direct assignment for the experimental programme; a repeated permission for each version is not required. Before the execution show the link of the checked section with training or with the use of its result, including the preparation of the inputs and the restoration. Indicate the exact file/method of the original code, the call chain, the fault and the way to fix it. For new training measure the real updates; for a dependent section one provably trained state and identical inputs before/after the fix without an extra Train are admissible. Only a check fully unrelated to this chain is excluded.".

**GOOD, an invented example of the format, not a measurement:** "After two lessons the classifier began to answer one additional POS task correctly. The full translation was not checked. The memory grew by two records; this small experiment did not distinguish a difference of time". **BAD:** "E25 is restored, the translation is improved", when only the enum table, the preset BuildDefault or a pair of distances were checked. A measured reduction of the cost is also useful at an explicit showing of the quality and the trade-off; it is not called new training if the updates equal zero.
