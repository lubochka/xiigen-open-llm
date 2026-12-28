# The experiment "a weighting of real transitions" (P46-PRIMARY-01): the unweighted group lost in both arms, 4 right of 8, and on the examination it stands exactly on the limit of a constant answer (1 of 2), which it did not exceed even once; the weighted group is 8 of 8 in both arms. In the process the tripled weight did not change a single one of the 36 predictions: it only replaced the implicit tie-break by lot "whose file is recorded earlier" with an explicit advantage of the counter, and that tie-break already favoured the same weighted files. The overall figure 12 of 16 hides this gap and therefore is given after the group figures

The domain: orchestration (the profile of the check "The choice of an intention and a route", D07). The subject matter is the choice of the next step of processing a request.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED. The proof: the claim for the execution was created once, the build has exit code 0, one run, exit code 0, the protection from an empty run is passed on all eleven counters, all the assigned raw files are written. The reconciliation of the product snapshot was performed three times.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product memory of counters of transitions, which is built by `BuildBigram` in `35.ExperimentsV2/Experiments/E29DpoPairValue.cs` (line 94 at the moment of the run) and read by `Evaluate` (lines 112–113). The raw data before: an empty memory, the fingerprint `4f53cda1…`, 0 right of 16 observations, all 16 are the refusal "there is no record". The raw data after: arm A, the fingerprint `7f3b2b6a…`, the mass of the weights 12, 12 right of 16; arm B, the fingerprint `8013df35…`, the mass of the weights 24, 12 right of 16. This is not an outcome "0 → 0": the skill is acquired and measured (0 of 16 → 12 of 16 in each arm).
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON on the assigned indicator "which transition is chosen next". The tripled weight changed the decision in **0 pairs "row and arm" of 16**. On the second, mechanical indicator, "by what the choice is decided", there is a difference and it is a full one: in arm A 8 answers of 16 are decided by a tie of the counters, that is, by the order in which the files are recorded; in arm B there are 0 of 16 such ones. The comparison is valid: the composition, the order, the labels, the panel, the reference and the consumer of the arms are the same, only the weight differs.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P46-pair-value.md` (the current block, lines 1–20; the assigned comparison is line 14; the budget is line 16; the controls are line 18; the profile D07 is lines 269–281); the source code and the consumer `35.ExperimentsV2/Experiments/E29DpoPairValue.cs`; the set SEQ-CODE is `35-P-fixture-packs.md`, lines 106–117; the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the means of starting and waiting `31-tool-discovery-and-wait.md`; the dictionary of human communication `docs/skills/human-communication-GLOSSARY.md`. The raw evidence is [before.json](before.json), [arms.json](arms.json), [after.json](after.json), [metrics.json](metrics.json), [status.json](status.json), the states of the counters in [states/](states/), [product-source-reconciliation.json](product-source-reconciliation.json), [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json), [product-source-pins.json](product-source-pins.json), [source-hashes.json](source-hashes.json), [build.log](build.log), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [head.txt](head.txt), [timing.json](timing.json). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4601/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The current block of the passport lists five applicable profiles of the check and assigns none of them in the block itself. The profile "The choice of an intention and a route" (D07) was assigned by **the architect of the parent session**: the measured output of this experiment is which transition is chosen next, that is, the choice of a route of processing. This is a decision of the architect and not a record of the card itself.

## What the mechanism is in fact and why its old name misleads

This is the most important section, because the name of the class promises one thing and the code does another.

In the code the class is called `E29DpoPairValue`, and its header promises: "high-quality DPO pairs speed up training" (line 8). The word "DPO" refers to preference training: to a procedure where each example has a **chosen** and a **rejected** side, where a reward margin between them is counted and where the training moves the model towards the chosen side.

**There is none of this in the code.** It is read line by line and pinned in [product-source-pins.json](product-source-pins.json):

| What a reader expects from the name | What really stands in the code |
|---|---|
| A pair "better / worse" for each example | A pair "current step → next step". The second element is not "a worse answer" but simply the next predicate in the same file (line 91) |
| "The value of a pair" = how meaningful the pair is as a preference | `// DPO pair value = predicate diversity` (line 36): "the value" is the number of different predicates in the file. There is nothing here about a relation of two answers |
| "Chosen" = the chosen side of a preference | `sorted.Take(sorted.Count / 2 + 1)` (line 38): "chosen" is the first half of the list of files plus one, sorted by diversity. This is a selection of **files** and not of sides of a pair |
| Weighting = a change of the strength of the training signal | `allPairs.Concat(chosenPairs).Concat(chosenPairs)` (line 51): "a tripled weight" is literally the same list of pairs glued on two more times |
| An update of the weights of the model | `d[n] = d.GetValueOrDefault(n, 0) + 1;` (line 101): an addition of one to a counter. Nothing more |
| An inference of a trained model | `return d.MaxBy(kv => kv.Value).Key == p.Item2;` (line 113): the greatest counter |

**A direct assertion.** This is **a weighted frequency of transitions**: a table "current step → how many times each next step occurred after it", the answer is the greatest counter, the weight is the number of presentations of one and the same pair. There is neither a rejected side, nor a reward margin, nor a selection of preferences here. In this whole report, in all the indicators and in the row of the queue the mechanism is called a weighted frequency of transitions, and the phrase "preference training" is used only as a quotation of the name of the class.

Why this is important practically: the name promises that the mechanism learns **what is better**, while it counts **what occurred more often**. These are different things, and the experiment separated them by a number: see the section about the conflict by files, where the frequency defeats the right answer.

A separate observation from the same reading (this is a reading of the code and not a measurement): the product selection "chosen" would not be meaningful on such a set at all. All four files of the set have exactly two different designations of steps each, that is, an equal diversity; a stable sorting does not change the order, and `Take(4 / 2 + 1)` would simply take **the first three files in order**. The card assigned another, more sensible division, f1 and f2 against f3 and f4, and the experiment executed exactly it.

## What was checked, in one question

**What changes if one and the same transitions are counted with a different weight: three times more for the files f1 and f2 and as they are for the files f3 and f4.**

Neither the order of the pairs nor the labels change in the process. The memory does not use the identifier of the project (A or B) at all: the key of the memory is only the designation of the current step.

## What was executed from the product and what had to be copied

| Link | Where it lives | How it takes part |
|---|---|---|
| The writer of the memory: an accumulation of counters of transitions | `35.ExperimentsV2/Experiments/E29DpoPairValue.cs`, `BuildBigram` (line 94) | **is executed from the product via a reference to the project** |
| The ordinary consumer: the choice of the greatest counter and the verdict | in the same place, `Evaluate` (lines 106–115) | **is executed from the product via a reference to the project** |
| The reader of the state: what the chosen next step is called | the host of the experiment | repeats the same selection and **is checked by the product**, see below |

**There are no copied lines of the product algorithm at all, this host has no directory `src/`.** Both product methods are declared private static ones (`private static`), therefore they are called by reflection. The experiment did not change the accessibility of the product members: contract 34 explicitly forbids this.

**Why the experiment's own reader of the state was needed and why it is not an arbitrary invention.** The product consumer returns only the share of right answers: one cannot learn from it **which** next step it chose, and the card requires a record for each prediction and a table of the conflict by files. Therefore the host of the experiment reads the table of the counters itself, repeating the same selection (the greatest counter; a replacement only at a strictly greater value, therefore on a tie the first recorded one remains). So that this does not remain a retelling, **each** named answer is checked by the same product consumer: it was asked about the answer of the reader, and it confirmed it **32 times of 32** (all the rows where there is a record in the memory). Discrepancies 0.

There is no parser of code here, and this is assigned by the card: the product `Run` gets the predicates out of the texts of the files by the parser `LogicExtractor`, while the card explicitly defines the typed dictionary of the set and forbids substituting a parser and a neural learner. The pairs of transitions are given to the product writer of the memory directly from the set.

## What it was checked on

The rows are taken literally from the common set SEQ-CODE (the document of the sets, lines 110–115) and were neither chosen nor changed by the executor.

The dictionary of the set is a local codec and not a promise of an equality to the product enumerations: 0 is a check for an empty value (`NULL_CHECK`), 1 is a return from a method (`RETURN`), 2 is a reading of data (`LOAD`), 3 is a saving of data (`SAVE`), 4 is a call of another method (`CALL`), 5 is a waiting for a completion (`AWAIT`).

Four training files, twelve neighbouring transitions from them:

| File | Project | Sequence of steps | Transitions | Group |
|---|---|---|---|---|
| f1 | A | 0, 1, 0, 1 | 0→1, 1→0, 0→1 | **weighted** (weight 3 in arm B) |
| f2 | A | 2, 3, 2, 3 | 2→3, 3→2, 2→3 | **weighted** (weight 3 in arm B) |
| f3 | B | 0, 3, 0, 3 | 0→3, 3→0, 0→3 | unweighted (weight 1 in both arms) |
| f4 | B | 4, 5, 4, 5 | 4→5, 5→4, 4→5 | unweighted (weight 1 in both arms) |

Four examination requests from the separate files t1–t4: (project A, step 0) → 1; (project A, step 2) → 3; (project B, step 0) → 3; (project B, step 4) → 5. The reference was not once passed into the writer of the memory (the field `эталон_передан_писателю_памяти` (the reference was passed to the writer of the memory) equals `false` in all 50 records). Only the scorer got the reference: this is its work; the choice of the next step is made without the reference, the field `предсказание_получено_без_эталона` (the prediction is obtained without the reference) equals `true` in all the records.

## The main result: a table by groups separately

The weighted group is the files f1 and f2 (project A), they are given the weight 3 in arm B. The unweighted one is the files f3 and f4 (project B), weight 1 in both arms. All the numbers are from [metrics.json](metrics.json), the section `таблица_по_группам` (the table by groups).

### The examination panel

| Group | Before the fit | Arm A (weight 1) | Arm B (weight 3 for f1,f2) | Limit of a constant answer |
|---|---:|---:|---:|---:|
| **Weighted** (f1, f2) | 0 of 2 | **2 of 2** | **2 of 2** | 1 of 2: exceeded by both |
| **Unweighted** (f3, f4) | 0 of 2 | **1 of 2** | **1 of 2** | 1 of 2: **not exceeded by either, both are exactly on the limit** |
| The overall figure (given after the group figures) | 0 of 4 | 3 of 4 | 3 of 4 | 2 of 4: exceeded by both |

### The controls on the training rows

| Group | Before the fit | Arm A (weight 1) | Arm B (weight 3 for f1,f2) | Limit of a constant answer |
|---|---:|---:|---:|---:|
| **Weighted** (f1, f2) | 0 of 6 | **6 of 6** | **6 of 6** | 2 of 6: exceeded by both |
| **Unweighted** (f3, f4) | 0 of 6 | **3 of 6** | **3 of 6** | 2 of 6: exceeded by both |
| The overall figure (given after the group figures) | 0 of 12 | 9 of 12 | 9 of 12 | 4 of 12: exceeded by both |

### Both panels together, 16 predictions per arm

| Group | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| **Weighted** | **8 of 8** | **8 of 8** | 0 |
| **Unweighted** | **4 of 8** | **4 of 8** | 0 |
| The overall figure | 12 of 16 | 12 of 16 | 0 |

**What is the main thing here and what the overall figure does not show.** The overall figure 12 of 16 looks even and says nothing about the gap between the groups being exactly twofold: 8 of 8 against 4 of 8. **All four wrong answers of each arm belong to the unweighted group, and not one to the weighted one.** On the examination the unweighted group did not exceed the limit of a constant answer in either arm: a constant answer would give the same 1 of 2.

**The tripled weight did not bring the unweighted group down: it did not touch it at all.** The counters of the files f3 and f4 are one and the same in both arms; only the counters of the weighted files changed. The loss of the unweighted group existed already in arm A, and its reason is another one: it is in the next section.

## The table of the conflict of transitions by files

This is the heart of the experiment: there is a contradiction in the data: from one and the same current step different files lead to different next ones. All the numbers are from [metrics.json](metrics.json), the section `конфликт_переходов_по_файлам` (the conflict of transitions by files).

### The first conflict: the current step 0 (a check for an empty value)

| File | Group | Recorded transition | Presentations in arm A | Presentations in arm B |
|---|---|---|---:|---:|
| f1 | weighted | 0 → 1 (a return from a method) | 2 | **6** |
| f3 | unweighted | 0 → 3 (a saving of data) | 2 | 2 |

| Arm | Counters in the order of the records | Winner | Advantage over the second | By what it is decided |
|---|---|---|---:|---|
| A | 1 → 2, 3 → 2 | **1 (return)** | **0** | **a tie by the counters: the order in which the files were recorded decided it** |
| B | 1 → 6, 3 → 2 | **1 (return)** | **4** | an advantage of the counter |

**The winner did not change.**

### The second conflict: the current step 3 (a saving of data)

| File | Group | Recorded transition | Presentations in arm A | Presentations in arm B |
|---|---|---|---:|---:|
| f2 | weighted | 3 → 2 (a reading of data) | 1 | **3** |
| f3 | unweighted | 3 → 0 (a check for empty) | 1 | 1 |

| Arm | Counters in the order of the records | Winner | Advantage over the second | By what it is decided |
|---|---|---|---:|---|
| A | 2 → 1, 0 → 1 | **2 (reading)** | **0** | **a tie by the counters: the order in which the files were recorded decided it** |
| B | 2 → 3, 0 → 1 | **2 (reading)** | **2** | an advantage of the counter |

**The winner did not change.**

### The other four current steps have no conflict

Step 1 is recorded only by the file f1 (1→0; the counter 1 against 3), step 2 only by the file f2 (2→3; 2 against 6), step 4 only by the file f4 (4→5; 2 against 2), step 5 only by the file f4 (5→4; 1 against 1). For the unweighted steps 4 and 5 the counters in the two arms **match exactly, to the unit**: the weight did not touch them.

### What the weight really did

Both conflicts in both arms were won by a weighted file. The difference is only in **how** it won:

- in arm A by a tie 2:2 and 1:1, which the order in which the files were recorded resolved (f1 and f2 are recorded earlier than f3);
- in arm B by an advantage of 6:2 and 3:1.

That is, **the tripled weight made explicit what the order of the files did silently.** The tie-break by lot already favoured the very same files, because the fixed order of the set, f1, f2, f3, f4, puts the weighted files first. Therefore not a single answer changed.

**How many answers in arm A rested on the tie-break by lot.** 8 predictions of 16 are decided by a tie of the counters, that is, not by the content of the memory but by whose file is recorded earlier. Of them 4 are right, all in the weighted group, and 4 are wrong, all in the unweighted one. In arm B there are **0 of 16** ties.

**What this cost the unweighted group: a cross-calculation from the saved counters** (this is arithmetic over an already saved state and not a separate measurement and not a behaviour of the product): in arm A both ties would have been decided the other way with the reverse order of the files; then the unweighted group would have given 8 of 8 and the weighted one 4 of 8, and the overall figure would have remained the same. In arm B the advantage of 4 and 2 is not cancelled by any order of the files. That is, the weight did not change **who** loses but changed **how firmly**: a reversible tie-break by lot became an irreversible decision. For the unweighted group this is the price of the tripled weight: not a fall of a number but the loss of the only chance.

**The root of both conflicts is not the weight.** The memory is global by the designation of a step: the key is only the number of the current step, and there is neither a file nor a project in the key (the mechanism does not use `projectId` at all). The request "project A, step 0" and the request "project B, step 0" get into one and the same cell, which can have only one answer. As long as there is only one key, any rule (a lot, a weight, anything) must give it to one group and take it away from the other.

## The limit of a constant answer, by groups

It is counted by trying all six designations of the dictionary on the actual composition of the references of each panel and each group ([metrics.json](metrics.json), the fields `предел_постоянного_ответа` (the limit of a constant answer)). The compositions of the references of the groups are different, therefore the limits are counted separately.

| Panel and group | References | Limit of a constant answer | Arm A | Arm B | Who exceeded |
|---|---|---:|---:|---:|---|
| Examination, weighted | 1, 3 | 1 of 2 | 2 of 2 | 2 of 2 | **both arms** |
| Examination, unweighted | 3, 5 | 1 of 2 | **1 of 2** | **1 of 2** | **no one; both are exactly on the limit** |
| Examination, overall | 1, 3, 3, 5 | 2 of 4 | 3 of 4 | 3 of 4 | both arms |
| Controls, weighted | 1, 0, 1, 3, 2, 3 | 2 of 6 | 6 of 6 | 6 of 6 | both arms |
| Controls, unweighted | 3, 0, 3, 5, 4, 5 | 2 of 6 | 3 of 6 | 3 of 6 | both arms |
| Controls, overall | all twelve | 4 of 12 | 9 of 12 | 9 of 12 | both arms |

**The direct conclusion: on the examination panel the unweighted group did not exceed the limit of a constant answer in either arm: the constant answer "a saving of data" would give exactly the same 1 of 2.** The weighted group exceeded the limit in both arms. On the controls both groups exceeded the limit, but the margin of the unweighted one is twice as small (3 of 6 with a limit of 2 of 6 against 6 of 6).

## The controls on the training rows: the note and the grounds

Twelve controls per arm. Cold 0 of 12, after the fit 9 of 12 in each arm. The note "an exact return of what was learned" is put on each control separately with the grounds ([metrics.json](metrics.json), the section `контроли_на_обучающих_строках` (the controls on the training rows)).

| File | Group | Controls | Right (both arms) | Note |
|---|---|---:|---:|---|
| f1 | weighted | 3 | **3** | an exact return of what was learned |
| f2 | weighted | 3 | **3** | an exact return of what was learned |
| f3 | unweighted | 3 | **0** | there is no return |
| f4 | unweighted | 3 | **3** | an exact return of what was learned |

**The grounds of the note "an exact return" (9 rows).** This is exactly an exact return and not a generalisation: the designation of the current step is the same as in the training, the key of the memory matches the training one letter for letter, and the next step recorded for it turned out to be the greatest counter. As a proof of a generalisation these 9 of 12 are not suitable and are not used so here.

**The grounds of the absence of a return (3 rows of the file f3).** It is not data that the memory lacks but a key: for the designations 0 and 3 a transition from another file with a counter that is not less lies in it, and it overrides the record of the file f3. The memory is global by the designation of a step and does not store from which file a transition came. This is not an error of the training: the training took place, the record of f3 is in the memory and is seen in the saved state, it is just never chosen.

**Separately about the examination panel.** The files t1–t4 are really different, but the key of the memory is only the designation of the current step, therefore not one examination request creates a new key. On this panel the examination checks not a generalisation to an unfamiliar input but only whether the global cell allows a right answer to be given to both projects. These 3 of 4 must not be called a generalisation, and they are not called so here.

## The cold panel

Sixteen cold observations on a real empty instance of the memory: four on the examination panel (within the budget) and twelve on the panel of controls (beyond the budget). Right 0 and 0. In all sixteen cases there is no answer at all: the product consumer does not find a record for the current step and refuses. This is a real empty instance and not an observation of the infrastructure: the product writer of the memory returns an empty table on an empty list of pairs, the fingerprint `4f53cda1…`.

## Refusals: by separate numbers, not mixed with errors

The product consumer does not distinguish a refusal from an error: in the absence of a record it returns the same "not right" (line 112). Therefore the refusals are counted separately from the state of the memory and not from its answer.

| Kind of the outcome | How many | Where |
|---|---:|---|
| **A refusal: a word outside the dictionary of the training** | **2** | the probes beyond the budget `A-oov` and `B-oov`, designation 6 |
| A refusal: the word is in the dictionary, but there is no record in the memory yet | 16 | the whole cold panel |
| **A wrong answer** (there is a record, the wrong step is chosen) | 8 | 4 in each arm, all in the unweighted group |

**About the dictionary.** The dictionary is taken only from the training set and consists of six designations 0–5; all six occur in the training both as a current step and as a next one. Not one of the four assigned examination requests and not one of the twelve controls contains a designation outside the dictionary, therefore **on the assigned panel there are exactly 0 refusals because of words outside the dictionary**. So that the rule of a refusal does not remain unchecked, two probes beyond the budget are added with the designation 6, which is not in the training. The refusal is not derived but measured: for each of the 18 rows without a record the product consumer was asked about all six designations of the dictionary and refused at each one: 108 calls, the refusal is confirmed in 18 rows of 18.

## The mass of the weights: it agreed

It is checked by a direct number from the state itself, by the sum of all the counters in the built table and not by a recount of the input list.

| Arm | Assigned by the card | Presentations of pairs actually | Sum of the counters in the memory | Agreed |
|---|---:|---:|---:|---|
| A | 12 | 12 | **12** | **yes** |
| B | 24 | 24 | **24** | **yes** |

There are no discrepancies, there is no finding on this item.

## A check against the permitted levels of the training hierarchy

An analysis in the required form, of the mechanism itself.

- **The permitted level: none.** `E29DpoPairValue` is an ordinary sealed class, it implements neither `ILearningMachine<TDomain>`, nor `ILogicalOrchestrator`, nor `ILogicalFlow<TInput>`, nor `ILogicalUnit<TInput,TOutput>`, nor `ILearningMachinePair<TPersonal,TGlobal>` (line 12 of the source code: `public sealed class E29DpoPairValue`, the list of inheritance is empty).
- **The classification of what is not a level:** a state of counters in a dictionary of dictionaries and the choice of the greatest value are exactly what the rule lists as **not being an architectural level** (a counter, a dictionary, a selector). Here they are not wrapped into anything, so they cannot be called "an internal detail of a permitted level" either.
- **The actual mechanism:** `Dictionary<int, Dictionary<int, int>>`: counters of transitions; the update `d[n] = d.GetValueOrDefault(n, 0) + 1;` (line 101); the answer `d.MaxBy(kv => kv.Value).Key` (line 113).
- **Authority during the work:** inside this experiment yes, exactly this table formed all 32 answers of the arms. In the product **no**: not a single call of `E29DpoPairValue` from product code was found, the name occurs only in the manifests of the files of the build snapshots. This is a measuring test bench and not a link of the product route.
- **The strength of the claim: narrow and proved.** It is proved that the memory is filled, that the product consumer reads it and that it gives 12 right answers of 16 against the limit of a constant answer of 6 of 16. An ability to choose a route with regard to the project is not claimed: by construction it equals zero, the project is not part of the key.
- **The verdict: `BASELINE_MUST_BE_LABELLED`.** The mechanism must be marked as an unchangeable frequency support. If the report had called it a trained choice of a route or preference training, the verdict would have become `REPORT_CLAIM_TOO_STRONG`; if such a counter stood as the final deciding link in the product, `NEEDS_ILOGICALUNIT_WRAPPER`.
- **A concrete repair** (not a general phrase "wrap into a unit"):
  - *now → goal:* the next step is chosen by a global counter over one designation of a step that sees neither the file, nor the project, nor the previous steps → the next step is chosen by a trainable unit that gets at the input the designation of the step **together with** the features of the place: the project, the file and at least one previous step;
  - *permitted level of the replacement:* `ILogicalUnit<TInput,TOutput>`;
  - *class of the replacement:* `NextStepSelectionUnit : ILogicalUnit<NextStepInput, NextStepOutput>`;
  - *algorithm of the replacement:* the key of the memory is extended to "project + previous step + current step"; in the absence of an exact key there is a fallback to a shorter key with an explicit note of the level of the fallback; when the counters tie on the shortest key, the refusal `NEXT_STEP_AMBIGUOUS` is returned and not the first recorded one;
  - *contracts of the input and of the output:* `NextStepInput(string ProjectId, string FileId, int[] PrecedingSteps, int CurrentStep)` → `NextStepOutput(int NextStep, int Support, int Margin, bool Ambiguous, string KeyLevelUsed)`;
  - *typed trainable state:* `TransitionMemory(TransitionKey[] Keys, int[] Counts)`, where `TransitionKey(string ProjectId, int? PreviousStep, int CurrentStep, int NextStep)`;
  - *method of training:* the same addition of one to a counter but on the extended key; the weight is a separate field of a lesson and not a threefold gluing of the list, so that the mass of the weights is seen in the state and does not depend on the length of the input list;
  - *role of the nearest-neighbour search:* if there is no exact key, the nearest one by the number of matched fields of the key may **rank** the candidates but must not be the final authority; the final authority at a tie is a refusal;
  - *sources of the training pairs and the licence:* the project's own set SEQ-CODE (document 35) is internal material, there is no question of a licence; an external corpus of code would require the check MIT/Apache-2.0;
  - *rule for building a pair:* the chosen side is a transition recorded in the same file; the rejected one is a transition from another file with the same current step, that is, exactly the one that now silently wins. This will be a real preference pair, which the present mechanism does not have;
  - *storage path under the current contract:* **there is none at all**, see the next paragraph, this is a separate finding;
  - *export, import, passing on:* does not exist; a new section of the snapshot is needed;
  - *continuation of the training from a checkpoint:* does not exist; a load of the counters before the addition is needed;
  - *sets affected:* SEQ-CODE (document 35);
  - *checks affected:* a check that at two equally frequent transitions from different files the unit answers `Ambiguous = true` and not with the first recorded one; and a check that requests from different projects with one current step get different answers.

**A finding about the life cycle: the mechanism has no saving at all.** The table of the counters is created inside the call of `Run` in a local variable and is lost together with it. Neither a snapshot, nor an export, nor an import, nor a passport, nor an index for search: there is none of this in the class. Therefore the serialisation of the counters and keys in this experiment is **its own**, and it is marked exactly so in each saved state. Under the project's rule for trainable units such a state can be neither saved, nor passed on, nor trained further; this unit is not ready for the product and is not called so here.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Presentations of pairs, arm A | 12 (the mass of the weights 12) | **12** |
| Presentations of pairs, arm B | 24 (the mass of the weights 24) | **24** |
| Predictions in all within the budget | 36 | **36** |
| of them cold | 4 | **4** |
| of them on arm A (4 examination ones + 12 controls) | 16 | **16** |
| of them on arm B (4 examination ones + 12 controls) | 16 | **16** |
| Calls to the writer of the memory | — | 3 (empty, A, B) |

The assigned budget was kept exactly, not a single prediction more.

**How the line "24 presentations of pairs" is read.** It is read as a limit **per arm**: arm B has exactly 24, arm A 12, in the sum over the two arms 36. The other reading, "24 for the whole experiment", contradicts the assigned mass of the weights A12/B24, because the mass of arm B alone already equals 24. The reading is recorded in [metrics.json](metrics.json) explicitly, so that it can be disputed.

**Obligatory operations beyond the budget: four groups, each with a reason.**

| Group | Predictions | Calls to the consumer | Why this is obligatory and why outside the budget |
|---|---:|---:|---|
| The cold panel of the controls on the training rows | 12 | 12 | Contract 30 requires the behaviour **before** the training to be measured. The budget line gives only 4 cold observations, and they are spent on the examination panel. Without this "9 of 12 after" does not differ from "it was always so", and the group table would remain without the column "before" |
| The probe of a word outside the dictionary | 2 | 2 | The card requires the refusals by words outside the dictionary to be counted as a separate number, and there is not a single such designation on the assigned panel: without the probe the rule of a refusal would not have been executed even once, and there would be nothing to distinguish "0 refusals" from "was not checked" |
| The confirmation of the reader of the state by the product consumer | 0 | 32 | The product consumer returns only the share of right answers, and the card requires a record for each prediction and a table of the conflict by files. So that the named next step is a fact of the product and not my retelling, the same consumer is asked about the answer of the reader. 32 of 32 matched |
| The proof of a refusal on all the designations of the dictionary | 0 | 108 | A refusal must be measured and not derived: for each of the 18 rows without a record the consumer is asked about all six designations and refused at each one |

In all 50 predictions: 36 budget ones and 14 beyond the budget; plus 140 confirming calls to the consumer beyond the budget, which are not predictions. The group summaries, the limits of a constant answer and the table of the conflict are counted from the already saved answers and labels: contract 32 directly permits this, and no new calls were needed.

**A defect of the setup: for the author of the card.** The budget line of the passport (line 16) counts the presentations of pairs and the predictions but does not provide for a single operation for the card's own obligatory controls (line 18) and those of contracts 30 and 32. This is **the twelfth card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth, the fortieth, the forty-first, the forty-second, the forty-third, the forty-fourth, the forty-fifth and here. I ask to allot the control operations as a separate line of the budget.

## The cost and the resources

| Quantity | Value |
|---|---:|
| The working part of the run as a whole, ms | 384.3625 |
| Processor time of the whole process, ms | 593.75 |
| Peak of the working set of the process, bytes | 39 264 256 |
| Build, s | 47.4568 |
| Run, s | 2.1890 |

**The difference in time between the arms must not be attributed to the factor, and I do not do this.** The cold observations go first and carry the one-time costs of the first execution: the load of the product assemblies, the first call through reflection and the warm-up. The arms themselves certainly cost less than the resolution of the measurement: the building of a table of 12 and of 24 pairs is tens of operations. There is no control in this experiment that would separate the warm-up from a meaningful difference, and therefore separate numbers per arm are not given.

Neural updates of weights **0**. The trainable state has no layers and no optimiser: what is trainable is a discrete table of counters. This is not "there was no training" but another kind of the trainable; contract 34 calls such a training of a memory a real training of the corresponding unit.

## What is not confused with training here

- **A check and a reading of data:** the reconciliation of the fingerprints of the product sources and the check of the encoding are performed and named separately; they are not a training.
- **A change of the trained state:** performed twice, once per arm; it is proved by the change of the fingerprint of the empty state `4f53cda1…` to `7f3b2b6a…` (arm A) and `8013df35…` (arm B) and by the transition 0 of 16 → 12 of 16 on both panels.
- **A real training run with measurements:** performed in the assigned volume; both panels are measured before and after, in both groups separately.
- **A saving and a repeated opening of the state:** **was not performed and cannot be performed**: the mechanism has neither a snapshot, nor an export, nor an import. The serialisation in this experiment is its own and serves only as evidence; it is not a continuation of the training from a checkpoint.
- **The tripled weight:** this is not preference training. These are three presentations of one and the same pair, and it is called so everywhere.
- **What is left before claims of fitness for the product:** the mechanism is not wrapped into any permitted level, cannot refuse at a tie, does not distinguish projects and files and cannot save itself. None of the four is started by this experiment.

## The gains and the deteriorations

Useful measured results:

1. **The assigned question is closed by a measurement:** the tripled weight did not change a single one of the 36 predictions: 0 differences of 16 pairs "row and arm".
2. **It is measured what the weight did change:** in arm A 8 answers of 16 are decided by a tie of the counters, that is, by the order in which the files were recorded; in arm B there are 0 of 16 such ones. The weight replaced the tie-break by lot with an advantage, without changing the winner.
3. **The conflict is shown by files and not on average:** the two conflicting current steps are named one by one, with the record of each file and the advantage in each arm.
4. **The training took place and is measured separately:** 0 right of 16 cold against 12 of 16 after the fit in each arm, with a limit of a constant answer of 6 of 16; the fingerprints of the states changed.
5. **The mass of the weights agreed by a number from the state itself:** 12 and 24.
6. **The refusal is measured and not derived:** 18 rows without a record, six designations for each, a refusal in 18 of 18.
7. **The answer of the reader of the state is confirmed by the product 32 times of 32:** the named next step is a fact of the product and not a retelling.
8. **The old name is analysed line by line:** six places of the code show that "the value of a pair" is the diversity of predicates, "chosen" is half of the list of files, and "the weight" is a repeated gluing of the list.

The deteriorations and unpleasant facts next to it:

1. **The unweighted group lost in both arms: 4 right of 8 against 8 of 8 of the weighted one.** All eight wrong answers of the experiment are its answers.
2. **On the examination the unweighted group did not exceed the limit of a constant answer in either arm:** 1 of 2 with a limit of 1 of 2.
3. **The transitions of the file f3 are never returned:** 0 of 3 controls in both arms, although its records lie in the memory and are visible.
4. **There is no acquisition from the factor: 0.** The tripled weight did not change a single answer.
5. **The weight made the loss of the unweighted group irreversible:** in arm A both ties would have turned over with the reverse order of the files, in arm B the advantage of 4 and 2 cannot be cancelled by any order (a cross-calculation from the saved counters, not a measurement).
6. **The examination on this panel does not check a generalisation:** the files are different, but the key of the memory is only the designation of a step, therefore not one request creates a new key.
7. **The mechanism has no saving of the state at all:** neither a snapshot, nor an export, nor an import, nor a continuation of the training.
8. **The panel is small.** Four examination requests: one answer costs 25 percentage points, there are no confidence bounds at such a size.
9. **The product indicator of the mechanism is one overall share** (`PrimaryMetricName = "pred_accuracy"`, line 62). There is no division by groups of files in the product itself, and it is exactly this division that showed here the gap of 8 of 8 against 4 of 8.

## The limit of the conclusion: what the measurement proves and what it does not prove

**Proved.** On the assigned panel SEQ-CODE with the weight 3 for the files f1 and f2 against the weight 1 for all: the chosen next step did not change in any of the 36 predictions; the mass of the weights was 12 and 24; both conflicts over the current steps 0 and 3 were won by a weighted file in both arms, in arm A through a tie resolved by the order of recording, in arm B by an advantage of 4 and 2; the weighted group gave 8 right of 8, the unweighted one 4 of 8; on the examination the unweighted group remained exactly on the limit of a constant answer; the training took place (0 of 16 → 12 of 16 in each arm) and the fingerprints of the states changed; the mechanism does not implement a single permitted level of the hierarchy and has no saving of the state.

**Not measured and not proved.**

- **The behaviour at other values of the weight.** Only 3 against 1 is checked. A weight at which the winner of the conflict would change is not looked for by this panel: for the file f3 to win step 0, its counter must exceed the counter of f1, and the assigned factor moves the counter in the other direction.
- **A generalisation to an unfamiliar key.** The key of the memory is only the designation of the current step, and all six designations occur in the training. The examination files are different, but they do not create a new key.
- **The behaviour with another order of the files.** The cross-calculation from the saved counters is given and marked as a calculation; it was not measured by a separate run, because the order is not the assigned factor and the card forbids changing it.
- **The product selection "chosen" by the diversity of predicates.** It is described by a reading of the code and was not executed: the card directly assigned the division f1,f2 against f3,f4, and the product selection requires a parser of code, which the card forbids.
- **The work of the mechanism on real files with parsing of the code.** The whole experiment runs on the typed dictionary of the set; the parser `LogicExtractor` was not called even once.
- **The behaviour in the product.** No calls of `E29DpoPairValue` from product code were found; the conclusions refer to a measuring test bench and not to a product route.
- **The other subcases of the card P46** (P46.2 and further) **were not touched.**

## Candidates for a change, for Luba's decision

The main code does not change automatically. What was measured and read gives three candidates and two questions to the author of the card.

**Candidate 1: the key of the memory does not distinguish the place of a transition.** The exact place: `35.ExperimentsV2/Experiments/E29DpoPairValue.cs`, lines 94–104 (`BuildBigram`): the key of the outer dictionary is only the number of the current step. The measured price: two conflicts of six current steps, in each one file defeats the other for ever; the transitions of the file f3 are not returned even once in three controls in either arm; the unweighted group 4 of 8. What is proposed: to extend the key to "project + previous step + current step" with an explicit fallback to a shorter key and a note of the level of the fallback, following the blueprint `NextStepSelectionUnit` from the section about the permitted levels above. What this will **not** give: it will not turn the mechanism into preference training; it will remain a frequency, simply on a more exact key.

**Candidate 2: a tie is decided by the order of recording and not by a refusal.** The exact place: line 113, `d.MaxBy(kv => kv.Value).Key`: a replacement of the best one only at a strictly greater value, therefore on a tie the first recorded one remains. The measured price: in arm A 8 answers of 16 are decided by this rule, and half of them are wrong; in the process the answer looks as confident as an answer with an advantage of 6. What is proposed: when the greatest counters tie, to return an explicit ambiguity instead of the first recorded one, and to show the advantage next to the answer. **An important reservation:** on this panel such an edit would not have raised the count by a single answer: it would have turned 4 right and 4 wrong answers of arm A into 8 honest refusals. The benefit here is not in the accuracy but in the difference between an answer by an advantage of 6 and an answer by the tie-break by lot no longer being invisible.

**Candidate 3: the weight is set by the length of the input list.** The exact place: line 51, `allPairs.Concat(chosenPairs).Concat(chosenPairs)`. What is now: "the tripled weight" is implemented by a repeated gluing of the list, therefore the weight can neither be seen in the state, nor set as a fraction, nor changed without a reassembly of the input; and the mass of the weights (24 against 12) cannot be distinguished from "there are twice as many data". What is proposed: to make the weight a field of a lesson and to add it to the counter, keeping the number of unique lessons next to it. The measured price of the present design: from the saved state of arm B "six presentations of one pair" cannot be distinguished from "six different pairs"; this had to be restored from the input data of the experiment and not from the memory.

**Question 1 to the author of the card.** The budget line again does not provide for operations for the card's own obligatory controls and those of contracts 30 and 32, for the twelfth time in a row. I ask for a separate line of the budget for the cold panel of the controls, for the probe of a word outside the dictionary and for the confirming calls to the consumer.

**Question 2 to the author of the card.** The assigned comparison on the set SEQ-CODE **in principle** cannot give a change of the winner, and this is seen from the set itself before the start: the fixed order of the files f1, f2, f3, f4 already gives both ties to the weighted files, and the tripled weight strengthens the very same files. I ask either to record in the passport that the conclusion of the subcase P46.1 is limited to the discovery "the weight does not change the winner, it only replaces the tie-break by lot with an advantage", or to assign a second comparison where the weight 3 is given to the **unweighted** side of the conflict (the files f3 and f4): then a change of the winner will become observable, and it will be possible to measure what advantage causes it.

## The comparison with the product snapshot and the pinning

The reconciliation was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first call to the mechanism ([product-source-reconciliation.json](product-source-reconciliation.json) and [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json)).

- The head of the branch at the first reading: `973b49a80264cd23c67b8aaad953a547b9d27115`. The head at the moment of the run: `337d1b65c4f0b743f0206376f49781d7c9dbcfaf`: **it shifted**, because a second executor works in the repository in parallel and published its work during the preparation.
- **There was no need to pin anew:** the content of both product files used matched the first reading **2 of 2**, there are no uncommitted edits in them. A shift of the head by itself does not require a new pinning; it is needed only at a change of the content of a file used.
- The fingerprints of the product files: `35.ExperimentsV2/Experiments/E29DpoPairValue.cs` `5d61da84…`, `35.ExperimentsV2/ExperimentsV2.csproj` `9534fafb…`. The full values are in the two named raw files.
- The reference lines of the source code are written out by a text search, not hard-coded as line numbers: **10 lines, all are found** ([product-source-pins.json](product-source-pins.json)). This is done on purpose: a second executor works in the repository in parallel, and hard-coded line numbers could have shifted.
- The area of the second executor, `06.VectorSearch/BruteForceIndex.cs`, the directory `Tests/`, `docs/projects/06-vector-search.md` and the directory of its evidence `experiments-v2/_runners/R29-FOLLOWUP-BRUTEFORCE-PARITY-attempt-0001/`, **was neither read nor changed** by this experiment.
- The fingerprints of the experiment host's own files were taken after the check of the encoding, before the build ([source-hashes.json](source-hashes.json)): `Experiment.csproj` `32bd07d7…`, `Program.cs` `48544c57…`, `Run-Experiment.ps1` `493fe2c1…`.

## Execution

The build took 47.5 s, 0 errors (29 warnings, all from other product projects and having nothing to do with this experiment); the run 2.2 s; in all 49.6 s with limits of 600 / 900 / 1800 s. Exit code 0. The build passed at the first attempt; no release of the claim for the execution was needed, the file `claim-released-before-any-training.json` is not in the result. There was **one** measuring run.

The encoding of this experiment's own files was checked by reading the bytes **right after the creation of each file and once more before the build**: three files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files of the result are written in UTF-8 without a byte order mark and only with LF.

A protection from an empty run is included in the working process itself: 12 and 24 presentations of pairs, the mass of the weights 12 and 24, 3 calls to the writer of the memory, 36 budget predictions and 14 beyond the budget, 32 confirming calls, 108 calls of the proof of a refusal, 50 readings of the state and 0 cases of passing the reference to the writer of the memory were expected. It was additionally checked that the reader of the state matched the product in all the rows, that the verdict of the product agrees with the answer of the reader and that the refusal is proved on all the designations of the dictionary. At a mismatch of any counter, at a zero where not a zero was expected, or at any discrepancy the process would have returned code 9 and not zero. Actually everything matched ([metrics.json](metrics.json), the section `защита_от_пустого_прогона` (the protection from an empty run)). The common helper `experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1` is recognised as not applicable: it guards runs with a selection of checks by the test platform, and here there is no selection of checks at all: one console host of the experiment is started.

The means of starting and waiting was chosen from the catalogue of tools of the current environment **before** the command was issued: a synchronous start of the shell PowerShell 7 with a limit of 600 000 ms for one call, which covers the assigned limits of the build and of the run. The call was issued once, and the result was read in the same turn; no second process, background observer or polling by a timer was created.

No new launches were made for the sake of writing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.
