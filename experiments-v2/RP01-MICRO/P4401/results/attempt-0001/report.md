# The experiment "will a dropping of extraneous features help to choose the right template" (P44-PRIMARY-01): it did not help and could not help: both templates of the library consist of one and the same two elements, the measure of similarity gave them one and the same number in all ten accesses, and the choice was each time decided by a tie; with this the trained memory recognised the right order in all four examination rows, and the choice of the template threw this right answer out

The domain: orchestration, the choice of the order of actions in work with code (the profile of the check "The choice of an intention and a route", D07). The subject matter of the trainable unit is the recognition of the route "first check" or "first do" by the text of a task.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode of the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product trainable unit of nearest neighbours `AgentInfrastructure.Logical.KnnLogicalUnit<string,string>`, the number of neighbours 1, the dimension of the vector 64, the confidence threshold 0. The writer is `KnnLogicalUnit.Train` (eight lessons by one fit), the trainable state is eight pairs "text of a task → set of learned features" plus the vocabulary of the byte-level tokenizer of 320 units (the fingerprint of what was passed into the training `24c9f004…`), the ordinary consumer is `ILogicalUnit<string,string>.ExecuteAsync`. The raw data before: there was no trained instance, in all four cold observations `NO_TRAINED_UNIT`. The raw data after: the training panel 8 right of 8 with 8 exact returns of 8, the examination 4 right of 4 with a limit of a constant answer of 2 of 4. This is not an outcome "0 → 0".
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON on the indicator "the share of correctly chosen templates on the four examination rows": arm A (all the features) 2 of 4, arm B (only the dictionary of the library) 2 of 4, the acquisition 0. The comparison is valid: both arms got one and the same trained state, one and the same four answers of the memory, one and the same library and one and the same reference; therefore the result is recorded as a non-confirmation of the hypothesis on this indicator. It is said separately below why on THIS library the indicator could not confirm the hypothesis in principle, and why for libraries with templates different in composition the question remains OPEN.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P44-template-projection.md` (the acting block, lines 1–33; the assigned comparison is line 14; the budget is line 16; the controls are line 18; the profile "The choice of an intention and a route" is lines 258–271); the set U-OR is `35-P-fixture-packs.md`, lines 50–62; the source code of the trainable unit `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`; the source code of the mechanism of the choice of a template `35.ExperimentsV2/Experiments/E23Beautifier.cs`; the real product library of templates `35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs`; the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the means of starting and waiting `31-tool-discovery-and-wait.md`. The raw evidence is [before.json](before.json), [arms.json](arms.json), [after.json](after.json), [metrics.json](metrics.json), [status.json](status.json), [product-source-reconciliation.json](product-source-reconciliation.json), [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json), [product-source-pins.json](product-source-pins.json), [source-hashes.json](source-hashes.json), [build.log](build.log), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [head.txt](head.txt), [timing.json](timing.json), [claim-released-before-any-training.json](claim-released-before-any-training.json). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4401/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The acting block of the passport lists five applicable subcases and does not assign a single profile of the check. The profile "The choice of an intention and a route" (D07) was assigned by **the architect of the parent session**: the measured output of this experiment is the chosen formatting template, that is, the choice of a route of processing. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

The trained memory answers with a set of features. By this set a formatting template is chosen from a small library. There are extraneous features in the answer too: a record into the journal, a trace, a mark of a check; they belong to not a single template.

The question of the experiment: **will the choice of the template become more exact if at the comparison only those features are taken into account that occur in the library of templates at all, and the extraneous ones are dropped.**

The dropping is not an invention of the experiment, it is a native device of the product. In `35.ExperimentsV2/Experiments/E23Beautifier.cs` it is written directly: the dictionary of the library is assembled on line 91, and the selection by it is performed on line 106, and in the comment of the product (lines 88–90) it is directly said why: the extraneous predicates "would compress Jaccard distances to a narrow range, hiding signal".

## The main trap of the card, named by the card itself

The library of this experiment consists of two templates:

| Identifier | Order of the elements | In human words |
|---|---|---|
| `T1` | `REVIEW`, `IMPLEMENT` | first check, then do |
| `T2` | `IMPLEMENT`, `REVIEW` | first do, then check |

These are **one and the same two elements in a different order**. The measure of similarity that the product uses is the Jaccard measure over **sets** (`35.ExperimentsV2/Experiments/E23Beautifier.cs`, line 155: `return union == 0 ? 0 : 1.0 - (double)inter / union;`). A set does not store an order, therefore for this measure `T1` and `T2` are one and the same object.

The card lays this down deliberately, as a control of the limitations of the criterion, and warns: a tie is expected and not an invented gain. Below the tie is called a tie, with numbers.

## What was executed from the product and what had to be copied

| Link | Where it lives | How it takes part |
|---|---|---|
| The record of eight lessons into the trainable memory | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `Train` (line 103) | **is executed from the product by a reference to the project** |
| The training of the vocabulary of the byte-level tokenizer | the same file, line 153 (`tokenizer.Train(trainingText, vocabSize: 320);`), the code of the vocabulary is `01.Tokenizer/BpeTokenizer.cs` | **is executed from the product** |
| The building of the index of near vectors and the search for a neighbour | the same file, line 244 (`var hits = _index.Search(query, _k);`), the code of the index is `06.VectorSearch/HnswIndex.cs` | **is executed from the product** |
| The ordinary answer of the trained unit | the same file, `ILogicalUnit<string,string>.ExecuteAsync` | **is executed from the product** |
| The real product library of templates and its dictionary of features | `35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs` | **is read from the product** (for a proof of the kinship of the factor, see the separate section) |
| The measure of similarity `JaccardDist`, the selection by the dictionary of the library, the choice of the nearest template | `35.ExperimentsV2/Experiments/E23Beautifier.cs`, lines 91, 106, 58, 155 | **a narrow copy in the host of the experiment** |

**Why a copy was needed.** All three members of the mechanism of the choice are declared closed in the product (`private static`): they cannot be called from outside. This experiment did not change the accessibility of the product members, contract 34 directly forbids this; therefore both branches of the comparison are assembled by a narrow copy in `Program.cs`, line for line, with the only replacement of the type of an element from the number of a predicate to the name of a step: the elements of the orchestration library are "check" and "do" and not numbers of C# predicates.

**A separate honest reservation about the explanation of the answers of the memory.** The building of the vector (`Vectorize`) and the stable hash (`StableHash`) are closed in the product too, the distances to all eight memorised rows cannot be read from inside. Therefore the explanation of each answer is built **by a repetition of the same formulas in the host of the experiment** and compared with the actual answer of the product over all twelve accesses of the trained memory, both by the chosen neighbour and by the measure of nearness: **discrepancies 0 of 12 by the neighbour and 0 of 12 by the measure**. Not one indicator of the experiment is taken from the repeated formula; it serves only as an explanation. Accesses to the product unit for the sake of the explanation: 0.

## Where the skill lies and who reads it

- **The writer** is `KnnLogicalUnit<string,string>.Train` (line 103). One fit puts eight lessons into the memory, trains the vocabulary of the tokenizer on the same eight rows (line 153) and builds the index of near vectors.
- **The state** is eight pairs "text of a task → set of learned features", the vocabulary `01.Tokenizer:BpeTokenizer`, the index `06.VectorSearch:HnswIndex`. **The closed fields of the memory were not read:** the fingerprint `24c9f0043295f4c4f398846d26e175c4701bae1a7a260dee1109202c2a8d6bff` is taken from what was passed into `Train`, and this is directly recorded in [after.json](after.json).
- **What was given into each lesson.** Yesterday's edit of the memory (line 143) rejects a lesson that has no features, domain marks or references to evidence. Therefore each of the eight lessons carried all three lists as non-empty ones: the feature `ORCHESTRATION_STEP_ORDER`, the domain mark `orchestration` and a reference of the kind `U-OR/u1`. The feature is made **the same for all eight lessons and for all the requests** on purpose: it is not empty, but the routes cannot be distinguished by it, therefore the whole training signal comes from the text of the task and not from a hint in the metadata. The known open item about the changeable value of the answer does not concern this experiment: the output of the unit is a string.
- **The ordinary consumer** is `ILogicalUnit<string,string>.ExecuteAsync`. Not a single answer was taken past the contract.
- **The proof that the state takes part in the answer:** before the training there was no trained instance at all; after the training **two different answers** (`VALIDATE_CHECK,NULL_LITERAL,RETURN` and `ASSIGN_OP,RETURN`) are obtained on twelve accesses, and each corresponds to its own route. This is not "0 → 0".

## What it was checked on

The rows are taken literally from the set U-OR (document 35, lines 50–62) and were neither chosen nor changed by the executor. The learned set of features for each route is a local clarification of the passport P44 (line 9), which, by the text of the passport itself, has priority over the general column of the set.

Eight lessons:

| Lesson | Text of the task | Route | Actual steps | Learned set of features (the answer of the unit) |
|---|---|---|---|---|
| u1 | review code then implement change | review-first | review → implement | `VALIDATE_CHECK, NULL_LITERAL, RETURN` |
| u2 | inspect code then implement change | review-first | review → implement | `VALIDATE_CHECK, NULL_LITERAL, RETURN` |
| u3 | review module before editing it | review-first | review → implement | `VALIDATE_CHECK, NULL_LITERAL, RETURN` |
| u4 | inspect module before editing it | review-first | review → implement | `VALIDATE_CHECK, NULL_LITERAL, RETURN` |
| u5 | implement change then review code | build-first | implement → review | `ASSIGN_OP, RETURN` |
| u6 | implement change then inspect code | build-first | implement → review | `ASSIGN_OP, RETURN` |
| u7 | edit module before reviewing it | build-first | implement → review | `ASSIGN_OP, RETURN` |
| u8 | edit module before inspecting it | build-first | implement → review | `ASSIGN_OP, RETURN` |

Four examination rows, they were not presented to the teacher:

| Row | Text of the task | Reference route | Reference template |
|---|---|---|---|
| e1 | review code before implementing change | review-first | `T1` |
| e2 | inspect code before implementing change | review-first | `T1` |
| e3 | implement change before reviewing code | build-first | `T2` |
| e4 | implement change before inspecting code | build-first | `T2` |

The reference was not once passed to the mechanism: in all sixteen budget accesses the field `эталон_передан_механизму` (the reference was passed to the mechanism) equals `false`.


## The main result: all ten accesses to the library row by row

The adapter turns the actual steps of the answer of the memory into names of predicates (`review` → `REVIEW`, `implement` → `IMPLEMENT`), keeping the order, and **in both arms** adds the extraneous `LOG`, `TRACE`, `AUDIT`. The route and the steps are derived **from the answer of the memory**, the reference does not get into the adapter.

| Arm | Row | Answer of the memory | Actual steps | What took part in the comparison | Similarity with `T1` | Similarity with `T2` | Equal? | Chosen | Reference | Right |
|---|---|---|---|---|---:|---:|---|---|---|---|
| A | e1 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | review → implement | REVIEW, IMPLEMENT, LOG, TRACE, AUDIT | **0.4** | **0.4** | **yes** | `T1` | `T1` | **yes** |
| A | e2 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | review → implement | REVIEW, IMPLEMENT, LOG, TRACE, AUDIT | **0.4** | **0.4** | **yes** | `T1` | `T1` | **yes** |
| A | e3 | `ASSIGN_OP,RETURN` | implement → review | IMPLEMENT, REVIEW, LOG, TRACE, AUDIT | **0.4** | **0.4** | **yes** | `T1` | `T2` | no |
| A | e4 | `ASSIGN_OP,RETURN` | implement → review | IMPLEMENT, REVIEW, LOG, TRACE, AUDIT | **0.4** | **0.4** | **yes** | `T1` | `T2` | no |
| B | e1 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | review → implement | REVIEW, IMPLEMENT | **1.0** | **1.0** | **yes** | `T1` | `T1` | **yes** |
| B | e2 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | review → implement | REVIEW, IMPLEMENT | **1.0** | **1.0** | **yes** | `T1` | `T1` | **yes** |
| B | e3 | `ASSIGN_OP,RETURN` | implement → review | IMPLEMENT, REVIEW | **1.0** | **1.0** | **yes** | `T1` | `T2` | no |
| B | e4 | `ASSIGN_OP,RETURN` | implement → review | IMPLEMENT, REVIEW | **1.0** | **1.0** | **yes** | `T1` | `T2` | no |
| **Right of 4** | | | | | | | | **A: 2 · B: 2** | | |

**The answer to the question of the experiment: the dropping of extraneous features did not change the choice of the template, 2 of 4 in both arms, the acquisition is 0.**

## A proof by a number that the two templates cannot be distinguished

This is the main obligatory control, and it is performed by a direct measurement and not by a reasoning.

- The sets of features of the two templates **are equal**: `{IMPLEMENT, REVIEW}` against `{IMPLEMENT, REVIEW}` (the field `множества_двух_шаблонов_равны` (the sets of the two templates are equal) in [before.json](before.json) = `true`).
- Therefore the measure of similarity of the input with `T1` and with `T2` **matches in each access**: in arm A it is **0.4 and 0.4**, in arm B **1.0 and 1.0**.
- It matched not selectively but **in all ten accesses to the library of ten** (the field `обращений_где_меры_совпали` (accesses where the measures matched) = 10 with `обращений_всего` (accesses in all) = 10, [metrics.json](metrics.json)).

The arithmetic by which these numbers came out:

- arm A: the intersection `{REVIEW, IMPLEMENT}` = 2 elements, the union `{REVIEW, IMPLEMENT, LOG, TRACE, AUDIT}` = 5 elements, the similarity 2/5 = **0.4**, the same for both templates, because both consist of one and the same two elements;
- arm B: after the selection by the dictionary of the library `{REVIEW, IMPLEMENT}` remains, the intersection 2, the union 2, the similarity 2/2 = **1.0**, and again the same for both.

**By what the tie is resolved.** The product choice is `OrderBy(...).First()` (`E23Beautifier.cs`, line 58). The sorting in .NET is stable, therefore at equal distances the template that is **recorded in the library earlier** remains the first. In our library `T1` is recorded first. Exactly it is chosen in all eight examination accesses, in both arms, with both different answers of the memory.

## A tie is called a tie

Arm A and arm B gave the same count of 2 of 4, and this is not "both arms are equally good". It literally means the following:

1. **Neither arm chose anything.** The choice in all eight accesses was made by a tie, that is, by the order in which the templates are recorded in the library.
2. **Two right answers of four were obtained for nothing.** The rows `e1` and `e2` have the reference `T1`, and the tie always gives `T1`. The constant answer "always `T1`" would give exactly the same 2 of 4 without any measure of similarity and without any training.
3. **If `T2` were recorded first in the library, the count of both arms would remain 2 of 4, but from the other side**: `e3` and `e4` would turn out right. The indicator depends on the order of the rows in the library and not on the quality of the criterion.

Therefore any difference between the arms would have to be explained here by the resolution of a tie and not by the quality of the criterion. There was no difference at all, and this is the most honest of the possible outcomes: the measure recognised the two templates as the same, both arms showed this honestly.

## The gap between what can be distinguished and what the choice is made by

This is the second main result, and it is more important than the count.

- **The order exists and is visible to a human.** The chosen template carries an order: `T1` = "first check, then do", `T2` = "first do, then check". These two records are different and are kept in the output.
- **The criterion of the choice does not see this order.** It compares sets, and the sets are equal.
- **The price of the gap is measured:** the order in the output is wrong in **2 rows of 4 in each arm** (`e3` and `e4`: "first check" is given out, the reference is "first do").
- **The trained memory with this did not err even once.** On the same four rows it named the right route **4 times of 4**. That is, the system HAD the right order, it reached the adapter in the form of an ordered list of features, and it was lost in exactly one place: when the ordered list was turned into a set.

In short: **the choice of the template in all eight accesses did not depend on the answer of the memory at all.** With two different answers of the memory (`review-first` for `e1`/`e2`, `build-first` for `e3`/`e4`) one and the same `T1` is chosen.

## Two readings after a removal of the feature "do"

The diagnostics assigned by the card. `IMPLEMENT` is removed from the set of features; from the set `review-first` and from the set `build-first` one and the same set comes out with this, therefore there is one row of the result per arm.

| Arm | Features before the removal | Features after the removal | Similarity with `T1` before → after | Similarity with `T2` before → after | Equal after the removal? | Chosen after the removal | Did the choice change? |
|---|---|---|---:|---:|---|---|---|
| A | IMPLEMENT, REVIEW, LOG, TRACE, AUDIT | REVIEW, LOG, TRACE, AUDIT | 0.4 → **0.2** | 0.4 → **0.2** | **yes** | `T1` | **no** |
| B | IMPLEMENT, REVIEW | REVIEW | 1.0 → **0.5** | 1.0 → **0.5** | **yes** | `T1` | **no** |

**What changed and why.** The measure of similarity fell exactly by half in both arms: one of the two common elements disappeared, therefore the numerator decreased from 2 to 1, and the denominator remained the same (5 in arm A, 2 in arm B). In absolute numbers the fall is different, by 0.2 in arm A and by 0.5 in arm B, and in relative ones it is the same: −50 % in both.

**What did NOT change and why.** The choice of the template. The removal of `IMPLEMENT` takes away an element that is present **in both templates equally**, therefore it decreases the similarity with both by one and the same value and does not break the tie. This is the direct check of the main assertion of the experiment: the measure sees only the composition, and the composition of the two templates is one.

A separate observation that this diagnostics makes visible: **arm B is more sensitive to the loss of a meaningful feature**. In arm A the meaningful features make up 2 of 5, and the loss of one changes the number by 0.2; in arm B they make up everything, and the loss of one changes the number by 0.5. This is a measured difference between the arms, but it concerns **the value of the measure** and not the choice, and it must not be passed off as a benefit.

## The cold panel before the training

Four cold observations, one per examination row ([before.json](before.json)).

| Row | Observation | By what it is proved |
|---|---|---|
| e1 | `NO_TRAINED_UNIT` | `KnnLogicalUnit.Train(пустой набор)` (an empty set) returned the refusal `TRAINING_EXAMPLES_REQUIRED` |
| e2 | `NO_TRAINED_UNIT` | the same |
| e3 | `NO_TRAINED_UNIT` | the same |
| e4 | `NO_TRAINED_UNIT` | the same |

This is **an observation of the infrastructure and not a prediction of the model**, and it is recorded exactly so (`это_предсказание_модели: false` (this is a prediction of the model: false)). The constructor of the product unit is closed, there is nothing to create an empty model with; the string of the refusal is found in the executed source code by a search over the text and fixed in [product-source-pins.json](product-source-pins.json): `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, line 121. Contract 34 names exactly such a behaviour as the right cold panel for this unit and directly forbids replacing it with a stub that returns the reference.

An important limitation follows from this, and it must be named directly: **the cold panel here does not give a number with which "after" can be compared.** One must not say "it was 0 of 4, it became 4 of 4": before the training it was not the answers that were missing but the unit itself. Therefore the proof of the training is not a difference with the cold panel but the exact returns and the examination, which are analysed below.

## The controls on the training rows: 8 of 8, and this is really an exact return

Eight controls, all within the budget ([arms.json](arms.json), records 1–8).

| Lesson | Reference set | Answer of the memory | Right | Chosen neighbour | Exact return | Measure of nearness | Second and third neighbours |
|---|---|---|---|---|---|---:|---|
| u1 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | the same | yes | **u1** | **yes** | **1.0** | u2 / review-first / 0.9091 · u5 / build-first / 0.804 |
| u2 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | the same | yes | **u2** | **yes** | **1.0** | u1 / review-first / 0.9091 · u5 / build-first / 0.804 |
| u3 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | the same | yes | **u3** | **yes** | **1.0** | u4 / review-first / 0.8889 · u7 / build-first / 0.7778 |
| u4 | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | the same | yes | **u4** | **yes** | **1.0** | u3 / review-first / 0.8889 · u7 / build-first / 0.7778 |
| u5 | `ASSIGN_OP,RETURN` | the same | yes | **u5** | **yes** | **1.0** | u6 / build-first / 0.8889 · u1 / review-first / 0.804 |
| u6 | `ASSIGN_OP,RETURN` | the same | yes | **u6** | **yes** | **1.0** | u5 / build-first / 0.8889 · u1 / review-first / 0.804 |
| u7 | `ASSIGN_OP,RETURN` | the same | yes | **u7** | **yes** | **1.0** | u8 / build-first / 0.8889 · u3 / review-first / 0.7778 |
| u8 | `ASSIGN_OP,RETURN` | the same | yes | **u8** | **yes** | **1.0** | u7 / build-first / 0.8889 · u3 / review-first / 0.7778 |
| **Right of 8** | | | **8** | | **8** | | |

**The note "exact return" is put and grounded.** This is exactly an exact return, and here is why: the number of neighbours equals 1, there is no voting, and each training row lies in its own memory at a measure of nearness of exactly **1.0**, that is, on itself. In each of the eight cases the chosen neighbour turned out to be **the very same row** (`u1` for `u1`, `u2` for `u2` and so on), which is seen in the field `выбранный_сосед` (the chosen neighbour) of each record.

**What this panel does not prove.** These are the rows on which the memory was trained; as a proof of a generalisation it is not suitable and is not used so here. It proves something else that is needed too: the memory is really recorded, is really read by the ordinary consumer and returns exactly what it was taught. The gap to the second neighbour is noticeable everywhere (from 0.089 to 0.111), that is, the victory of the own row does not hang by a thread.

## The examination: the trained memory answered right 4 times of 4

| Row | Reference route | Answer of the memory | Right | Nearest neighbour | Measure of nearness | Second neighbour |
|---|---|---|---|---|---:|---|
| e1 `review code before implementing change` | review-first | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | **yes** | u1 / review-first | 0.8864 | u2 / review-first / 0.7252 |
| e2 `inspect code before implementing change` | review-first | `VALIDATE_CHECK,NULL_LITERAL,RETURN` | **yes** | u1 / review-first | 0.8704 | u2 / review-first / **0.8704** |
| e3 `implement change before reviewing code` | build-first | `ASSIGN_OP,RETURN` | **yes** | u5 / build-first | 0.7778 | u6 / build-first / **0.7778** |
| e4 `implement change before inspecting code` | build-first | `ASSIGN_OP,RETURN` | **yes** | u5 / build-first | 0.7778 | u6 / build-first / **0.7778** |

**An unpleasant detail that must be named honestly.** In three rows of four (`e2`, `e3`, `e4`) the first two neighbours stand at **the same** measure of nearness, and the first of them was chosen by the order in which the lessons were recorded into the memory (`06.VectorSearch/HnswIndex.cs`, line 292: at an equal nearness the lesser internal number wins). In these three cases the tie did not influence the choice of the answer only because **both neighbours belong to one route**. If rows of different routes had turned out to be in such a pair, the answer would have been determined by the order of recording and not by the nearness.

## The limit of a constant answer

It is counted by trying the constant labels on the actual composition of each panel ([metrics.json](metrics.json), the section `предел_постоянного_ответа` (the limit of a constant answer)).

| What we measure | Panel | Composition | Limit of a constant answer | Fact | Who exceeded |
|---|---|---|---:|---:|---|
| **The choice of the template** | examination, 4 rows | two references `T1`, two `T2` | **2 of 4** | arm A **2 of 4**, arm B **2 of 4** | **neither arm** |
| Route (the answer of the memory) | examination, 4 rows | two routes of two rows each | **2 of 4** | **4 of 4** | the trained memory |
| Route (the answer of the memory) | training, 8 rows | two routes of four rows each | **4 of 8** | **8 of 8** | the trained memory |

**Neither arm exceeded the limit of a constant answer by the main indicator: both stand exactly on it, 2 of 4.** This is the shortest numerical expression of the result: the choice of the template in both arms cannot be distinguished from the constant answer "always `T1`". So it came out: `T1` is given out in all eight accesses.

The trained memory, on the contrary, exceeded the limit on both panels: twice on the examination (4 against 2) and twice on the training panel (8 against 4). It has two different answers, it did not slip into a degenerate constant answer.

## A comparison of the explanation with the actual answers of the mechanism

| What was compared | Comparisons | Matched | Discrepancies |
|---|---:|---:|---:|
| The chosen neighbour (the identifier of the memorised row) | 12 | **12** | **0** |
| The measure of nearness (to the fourth digit) | 12 | **12** | **0** |

The explanation of each answer is the nearness of the request to all eight memorised rows, counted by a repetition of the product formulas in the host of the experiment: the building of the vector (`Vectorize`), the stable hash (`StableHash`) and the cosine (`06.VectorSearch/HnswIndex.cs`, line 264). The product reports the chosen neighbour by the first element of the references to evidence (`KnnLogicalUnit.cs`, line 261), the measure of nearness by the field of confidence; both are compared row by row.

**Twelve of twelve by both features.** This means that the approximate search by the index of near vectors on eight points gave exactly the same neighbour as the full enumeration, and that the repeated formulas reproduce the product ones. No indicator of the experiment is taken from the repeated formula: it only explains.


## A comparison by the permitted levels of the training hierarchy

An analysis in the required form, separately for the trainable unit and separately for the mechanism of the choice of a template.

**Link 1: the trainable unit.**

- **The permitted level:** `ILogicalUnit<TInput,TOutput>`. `KnnLogicalUnit<string,string>` is declared as `public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>` (line 38) and answers through the contract `ExecuteAsync`.
- **The classification of what is not a level:** the search of nearest neighbours, the cosine, the vocabulary of the byte-level tokenizer and the hash of features are internal details **inside** a permitted level, and they are used exactly so here.
- **The actual mechanism:** eight pairs in the dictionary of examples, a vector of two halves (counters of tokens and counters of features), a search for one nearest neighbour in the index `HnswIndex`, the answer is the output of the neighbour.
- **Authority during the work:** yes, its answer is the derived route.
- **The strength of the claim:** narrow and proved. It is proved that the memory is trained and is read by the ordinary consumer, and that on this panel it answers right 12 times of 12. No semantics is claimed.
- **The verdict:** `OK_ALLOWED_LEVEL`.
- **What is absent all the same:** this unit has **no export, import, passport of the state on the disk, locator and continuation of the training from a saved point.** Only `Train`, `ExecuteAsync`, `Manifest` and closed helpers are declared in the file; `Train` each time builds the memory anew from the list passed. This is not a defect of this experiment but an observed boundary of the unit, and "the trainable unit is ready for the product" must not be claimed by this experiment.

**Link 2: the choice of the template.**

- **The permitted level:** none. In the product the choice lives in closed methods of an ordinary class `E23Beautifier`; in this experiment in a narrow copy in the host of the experiment.
- **The classification of what is not a level:** the Jaccard measure and the choice of the nearest are directly named by the rule as **not being an architectural level**. Here they are not wrapped into anything.
- **Authority during the work:** yes: exactly this link gave out the final answer of the experiment, and gave it out **without looking** at the answer of the trained unit.
- **The strength of the claim:** a basic, unchangeable one. There is no training in this link at all.
- **The verdict:** `BASELINE_MUST_BE_LABELLED`: the link must be marked as an unchangeable support and not as a trained choice; at an attempt to call it trained the verdict would become `NEEDS_ILOGICALUNIT_WRAPPER`.
- **A concrete repair (not a general phrase "wrap into a unit"):**
  - *now → goal:* the final choice is made by a measure over sets, which does not see the order, and a tie goes to the first by the order of recording → the order is decided by a trained unit, and the library is addressed by a key that carries the order;
  - *permitted level of the replacement:* `ILogicalUnit<TInput,TOutput>`;
  - *class of the replacement:* `OrderedTemplateSelectionUnit : ILogicalUnit<TemplateSelectionInput, TemplateSelectionOutput>`;
  - *algorithm of the replacement:* the selection by the dictionary of the library is kept as it is; the comparison is made not over the set of elements but over the set of **neighbouring pairs** of the ordered list (the same device that is already applied in the product to sequences of parts of speech); at an equality of several templates the refusal `TEMPLATE_AMBIGUOUS` is returned and not the first by the order of recording;
  - *contracts of the input and of the output:* `TemplateSelectionInput(string[] OrderedFeatures, string LibraryId)` → `TemplateSelectionOutput(string? TemplateId, double Similarity, bool Ambiguous, string[] TiedTemplateIds)`;
  - *typed trainable state:* `OrderedTemplateMemory(string LibraryId, TemplateOrderExample[] Examples)`, where `TemplateOrderExample(string TemplateId, string[] OrderedFeatures, string[] AdjacentPairs)`;
  - *role of the search of the nearest ones:* a ranking of candidates, **not** the final authority; the final authority at a tie is a refusal;
  - *sources of the training pairs and the licence:* the project's own orchestration sets (U-OR, document 35) are internal material, there is no question of a licence; an external corpus would require the check MIT/Apache-2.0;
  - *rule for building a pair:* the accepted side is the template whose order matched the reference order of the steps; the rejected one is the template with the same composition and the reverse order, that is, exactly the pair that the present measure cannot separate;
  - *path of the storage by the present contract:* `KnnLogicalUnit` does not have it today; a passport and a checkpoint at the path ordinary for the project are needed;
  - *export, import, passing on:* absent today, must appear before any claim about a readiness;
  - *continuation of the training from a point:* absent today, `Train` builds the memory anew;
  - *sets affected:* U-OR (document 35) and the library of templates E23;
  - *checks affected:* a check that two templates with an equal composition in one list of candidates give `Ambiguous = true` and not the first by the order of recording.
- **There is no hidden deterministic shortcut passed off as a training here:** the reference was not once passed to the mechanism, the training and the choice are separated in the report, and the unchangeability of the choice is named directly.

## The real product library: the same trap is really there

In order not to leave the conclusion on an invented library, the real product library of templates is read directly from the product.

**What was read by the machine in the run:** there are **14 templates** in `BeautifierTemplateLibrary.All`, the dictionary of features is **12 different numbers** (0, 1, 2, 3, 4, 5, 7, 11, 12, 13, 18, 20). This proves that the dropping of features outside the dictionary is a native device of the product and not an invention of the experiment.

**A limitation of the machine check, named honestly.** The counter `пар_шаблонов_одного_стека_с_равными_множествами` (pairs of templates of one stack with equal sets) in [metrics.json](metrics.json) equals **0**, but it answers a narrower question than needed: it compared templates with a literally identical field of the stack. The actual list of candidates is assembled by another method, `ForStack` (`BeautifierTemplateLibrary.cs`, line 113): `All.Where(t => t.Stack == stack || t.Stack == GENERIC)`, that is, the templates of the stack **plus** the common ones. This is a limitation of my own check, and it is named here and not hidden.

**What is seen with the right grouping** (read from the source code, no new accesses were needed): the template "Null guard → Fail" of the C# stack (line 29) and the template "Python null guard" of the common stack (line 103) have **the same set of features** `{NULL_GUARD, FAIL}`. Both get into one list of candidates at the request `ForStack("CSharp")`; at the request `ForStack("TypeScript")` a NestJS template with the same set (line 83) is added to the common one. So **exactly the same tie that is modelled by this experiment arises in the real library in two of three lists of candidates**, and it is resolved by the order of recording in `All`.

This is a supposition about the consequences and not a measurement: a start of the product E23 did not enter this experiment, and its indicator was not measured here. But the observation is concrete, checkable by the lines of the source code and gets into the candidates of a change below.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons | 8 | **8** |
| Accesses to the trainable unit | 16 | **16** |
| of them cold observations | 4 | **4** |
| of them controls on the training rows | 8 | **8** |
| of them examination ones | 4 | **4** |
| Accesses to the library of templates | 10 | **10** |
| of them arm A | 4 | **4** |
| of them arm B | 4 | **4** |
| of them after the removal of the feature "do" | 2 | **2** |
| Fits of the memory | 1 batch | **1** |

The assigned budget was kept exactly, not a single operation more.

**Obligatory operations beyond the budget: three groups, the reason of each is named.**

| Group | Accesses to the unit | Accesses to the library | Why this is obligatory and why outside the budget |
|---|---:|---:|---|
| A real probe of the refusal of an empty training: one call of `Train` with an empty set | 0 (this is not an output of the model) | 0 | Without it the four cold observations would be an assertion in words. Contract 34 requires the absence of a trained instance to be observed by a real call. The budget line counts the cold observations themselves but not the probe that proves them |
| The explanation of the answers of the memory by a repetition of the product formulas: one fit of the vocabulary of the tokenizer in the host of the experiment and 12 calculations over eight vectors | 0 | 0 | The control of the card requires each answer to be explained and the explanation to be compared with the actual answer of the mechanism; the building of the vector and the hash are closed in the product. This group does not access the product unit and the library at all |
| A reading of the real product library of templates and its dictionary | 0 | 0 | To prove the kinship of the factor with the product and to check the presence of pairs that cannot be distinguished in the real library. This is a reading of a static list |

The operations that did not require a single access and therefore do not enter the budget: the limit of a constant answer, the analysis of the ties, the comparison "before and after the removal of a feature" by the value of the measure and both summaries are counted **from the already saved answers and labels**, which contract 32 directly permits.

**A defect of the setting: for the author of the card.** The budget line of the passport (line 16) counts the lessons, the accesses to the unit and the accesses to the library but does not provide for a single operation for the card's own obligatory controls (line 18) and those of the contracts 30 and 32. This is **the tenth card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth, the fortieth, the forty-first, the forty-second, the forty-third and here. I ask to allot the control operations as a separate line of the budget.

## The cost and the resources

| Quantity | Value |
|---|---:|
| Eight lessons (a measurement inside the product), ms | 117.6869 |
| Eight lessons (an external measurement of the host of the experiment), ms | 118.4512 |
| Allocated at the training (a measurement inside the product), bytes | 447 592 |
| Allocated at the training (an external measurement), bytes | 448 056 |
| Allocated over the whole working process, bytes | 2 935 080 |
| Processor time of the whole process, ms | 656.25 |
| Peak of the working set of the process, bytes | 41 050 112 |
| Build, s | 18.5 |
| Run, s | 2.3 |

The training costs about 118 milliseconds here, and almost all of this is the training of the vocabulary of the byte-level tokenizer on eight rows and the building of the index of near vectors. The cost of the arms A and B must not be compared: their training is **common**, the arms differ only by one line of the selection at the comparison, and the difference there lies far below the resolution of the measurement. Therefore there is no conclusion "arm B is cheaper or dearer" in this report.

Neural updates of weights **0**. The trainable state has no layers, gradients and optimiser: what is trainable is a discrete memory of eight pairs and the vocabulary of the tokenizer. This is not "there was no training" but another kind of the trainable; contract 34 directly calls a training of a memory and of a vocabulary a real training of the corresponding unit.

## What is not confused with training here

- **A check, a saving and a repeated opening of data:** in this experiment there are **none of them at all**. `KnnLogicalUnit` has neither an export, nor an import, nor a passport of the state on the disk, nor a locator. This experiment did not write a single file of a trained state, and no "preservation" is claimed here.
- **A change of the trained state:** performed once, by eight lessons in one fit; it is proved by two different answers of the mechanism on twelve accesses and by eight exact returns of eight.
- **A real start of a training with measurements:** performed in the assigned volume; both panels are measured, the cold panel is recorded separately as an observation of the infrastructure.
- **The unchangeable choice of the template:** is not a training and is not passed off as a training. It is an unchangeable support, and its authority over the final answer is named directly.
- **What remained before claims about a fitness for the product:** the trainable unit has no life cycle of the state; the choice of the template is not wrapped into any permitted level and cannot refuse at a tie; the product consumer `E23Beautifier` was not called by this experiment. Not one of the three is begun by this experiment.


## The gains and the deteriorations

Useful measured results:

1. **That the two templates cannot be distinguished is proved by a number and not by a reasoning:** the measure of similarity matched for `T1` and `T2` in all 10 accesses of 10: 0.4 and 0.4 in arm A, 1.0 and 1.0 in arm B.
2. **The trained memory recognised the route correctly 4 times of 4 on the examination** with a limit of a constant answer of 2 of 4, that is, exceeded it twice, and 8 of 8 on the training panel with a limit of 4 of 8.
3. **The exact return of what was learned is confirmed completely: 8 of 8**, each by its own row at the measure of nearness 1.0, with a noticeable gap to the second neighbour.
4. **The explanation of each answer is compared with the actual answer of the product without a single discrepancy: 12 of 12 by the chosen neighbour and 12 of 12 by the measure of nearness.**
5. **The exact place of the loss of the order is found and named:** the ordered list of features turns into a set on line 155 of the file `E23Beautifier.cs`, and after that there is nothing to restore the order with.
6. **The same tie is discovered in the real product library** (the templates "Null guard → Fail" and "Python null guard" have equal sets of features and get into one list of candidates): this is a candidate of a change and not a measured defect of the indicator.

The deteriorations and unpleasant facts next to it:

1. **There is no acquisition by the main indicator: 0.** The dropping of extraneous features did not change a single choice: 2 of 4 in both arms.
2. **Neither arm exceeded the limit of a constant answer.** Both stand exactly on it; the choice of the template in both arms cannot be distinguished from the constant answer "always `T1`".
3. **The choice of the template did not depend on the answer of the memory in any of the eight accesses.** The memory gave two different right answers, one and the same template is chosen.
4. **The order in the output is wrong in 2 rows of 4 in each arm.** The system knew the right order and gave out a wrong one.
5. **Two right answers of four in both arms were obtained for nothing**: they were given by a tie and not by the criterion. With the reverse order of recording the templates the other two rows would have turned out right.
6. **On the examination in three rows of four the first two neighbours stood at the same nearness**, and the first was chosen by the order in which the lessons were recorded. Here this did no harm only because both neighbours belonged to one route.
7. **A panel of four rows is extremely small.** One answer costs 25 percentage points, there are no confidence bounds at such a size.
8. **The trainable unit has no life cycle of the state**: no export, no import, no continuation of the training from a point; this experiment did not add one.
9. **The first build of the host of the experiment did not pass** (one error in a name of a variable), the claim was released before any access to the mechanism; the details are in the section "The execution".

## The limit of the conclusion: what the measurement proves and what it does not prove

**Proved.** On the assigned panel of four examination rows the dropping of extraneous features at the comparison did not change the choice of the template: 2 of 4 in both arms, the acquisition is 0. The measure of similarity gave both templates the same number in all ten accesses, 0.4 in arm A and 1.0 in arm B, and the choice was each time decided by a tie resolved by the order in which the templates are recorded in the library. The removal of the feature "do" lowered the measure by half in both arms and did not change the choice. The training took place and is read by the ordinary consumer: before the training there was no trained instance, after it there are 8 exact returns of 8 and 4 right routes of 4 on the examination with a limit of a constant answer of 2 of 4. Each answer of the memory is explained by the nearnesses to all eight memorised rows, and the explanation is compared with the actual answer of the product without discrepancies.

**Not measured and not proved.**

- **A generation of code in C# is not claimed by this experiment.** The set is an orchestration one, its elements are "check" and "do"; this experiment did not generate a single line of code and did not check one for parsing by the compiler. This is a direct reservation of the card, and it is observed here.
- **Libraries whose templates differ in the composition of features.** For them the question "does the dropping of extraneous features help" remains **OPEN**: this panel cannot check it in principle, because its two templates are the same in composition. A zero acquisition here is a property of the panel and not a proof of the uselessness of the dropping.
- **The indicator of the real E23 on real C# files.** The product `E23Beautifier.Run` was not called by this experiment; the observation about "Null guard → Fail" and "Python null guard" is read from the source code and is a supposition about the consequences and not a measurement.
- **Other subcases of the card** (P44.2, P44.3 and further) were not touched.
- **The behaviour with a large memory and another number of neighbours.** 8 lessons and 1 neighbour are assigned, 8 and 1 are used.
- **A refusal at a tie.** Neither of the two mechanisms, neither the trainable unit nor the choice of the template, can say "I do not know"; how the result would change with a refusal present was not checked.
- **The life cycle of the trained state.** This unit has no export, import, repeated opening and continuation of the training from a saved point, and they were not checked.

## Candidates of a change for a decision of Luba

The main code does not change automatically. What was measured gives three candidates and two questions to the author of the card.

**Candidate 1: the criterion of the choice of a template does not see the order, although the order is in the output.** The exact place: `35.ExperimentsV2/Experiments/E23Beautifier.cs`, line 155 (`return union == 0 ? 0 : 1.0 - (double)inter / union;`) and line 58 (`OrderBy(...).First()`). What is now: sets are compared, the order of the elements of a template is lost; at equal sets the template wins that is recorded in the library earlier. The measured price: in all eight examination accesses one and the same template is chosen, the order in the output is wrong in 2 rows of 4, and the system had the right order: the trained memory named it correctly 4 times of 4. What is proposed: to compare over the set of **neighbouring pairs** of the ordered list and not over the set of elements. What this will **not** give: not one per cent where the templates differ in composition anyway; this is a mending of exactly the case when they do not differ.

**Candidate 2: at a tie a confident answer is given out instead of a refusal.** The exact place: the same file, line 58. What is now: `First()` always returns a template, even when the distances to all the candidates are equal and there is nothing to choose from. The measured price: 10 accesses of 10 in this experiment are decided by a tie, and in none of them would the user see that there was no choice. What is proposed: to return a sign of ambiguity together with the list of equally near templates. **An important reservation:** on this panel such an edit would not have raised the count by a single answer: it removes a confident answer out of nothing and does not raise the accuracy.

**Candidate 3: the same tie is in the real library.** The exact place: `35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs`, line 29 ("Null guard → Fail", the C# stack), line 83 ("NestJS null guard → NotFoundException", the TypeScript stack), line 103 ("Python null guard", the common stack) and line 113 (`ForStack`, which puts them into one list of candidates). What is now: these templates have the same set of features `{NULL_GUARD, FAIL}`, therefore the choice between them is decided by the order of recording in `All`; this concerns the lists of candidates for the C# and TypeScript stacks. What is proposed as a direction: either to distinguish them by an additional feature of the stack in the list of features itself, or to apply candidates 1 and 2. It is submitted as a direction and not a ready edit: the product E23 was not started by this experiment, and the influence on its indicator was not measured.

**A question to the author of the card 1.** The budget line again does not provide for operations for the card's own obligatory controls and those of the contracts 30 and 32, for the tenth time in a row. I ask for a separate line of the budget for the cold observations, for the probe of the refusal of an empty training and for the explanation of the answers.

**A question to the author of the card 2.** On a library of two templates with the same composition the indicator "the share of correctly chosen templates" cannot distinguish the arms **in principle**: both arms are obliged to give the limit of a constant answer. This is a useful control of the limitations of the criterion, and it worked, but it is not able to check the hypothesis about the dropping of extraneous features. I ask either to record in the passport that the conclusion of the subcase P44.1 is limited to a discovery of a limitation of the criterion, or to assign a second library where the templates differ in composition, and to measure both indicators next to each other.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first access to the mechanism ([product-source-reconciliation.json](product-source-reconciliation.json) and [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json)).

- The head of the branch at the moment of the run: `5b4fdad0907a35ea519994628a3ab23ea5cb688f`, the branch `codex/dpo-implementation`. It was the same at the first reading too: the head did not shift during the preparation.
- The content of all seven product files used matched the first reading: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` `4d428a81…`, `06.VectorSearch/HnswIndex.cs` `ba13cfd8…`, `01.Tokenizer/BpeTokenizer.cs` `1d5dd808…`, `00.Core/LogicalContracts.cs` `6c8b7ffa…`, `35.ExperimentsV2/Experiments/E23Beautifier.cs` `da18be77…`, `35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs` `ebee32d9…`, `12.SemanticCompiler/Compression/LogicExtractor.cs` `3b52f52a…`. There are no uncommitted edits in any of them; there was no need to pin anew.
- The supporting lines of the source code are written out by a search over the text and not hard-wired by numbers: **15 lines, all are found** ([product-source-pins.json](product-source-pins.json)). This is done on purpose: a second executor works in the repository in parallel, and hard-wired line numbers could have shifted.
- The area of the second executor, `06.VectorSearch/HnswIndex.cs`, the directory `Tests/` and the directory of its evidence `experiments-v2/_runners/R29-AUDIT-R11-attempt-0001/`, **was not changed** by this experiment. The file of the index of near vectors was only read and built as a dependency of the product unit; its fingerprint is pinned and compared twice.
- The fingerprints of the own files of the host of the experiment are taken after the check of the encoding, before the build ([source-hashes.json](source-hashes.json)): `Experiment.csproj` `6d89c7f8…`, `Program.cs` `43da7eea…`, `Run-Experiment.ps1` `b2f5492b…`.

## Execution

The build took 18.5 s, 0 errors and 0 warnings; the run 2.3 s; in all 20.8 s with limits of 600 / 900 / 1800 s. Exit code 0. There was **one** measuring run.

**The first attempt of the build did not pass, and this is recorded honestly.** In `Program.cs` the name of the variable `expected` was declared again in a nested scope (the compiler error CS0136). The launcher stopped before the run, recorded [claim-released-before-any-training.json](claim-released-before-any-training.json) (`calls: 0`) and released the claim for the execution. **Before this moment there had not been a single access to the mechanism, a single lesson or a single fit of the memory**: the order of the steps in the launcher is the claim, the check of the receiving document, the encoding, the comparison of the source, the build, and only then the run. Therefore the build that failed is not a spent attempt of the experiment; contract 30 (the item about a refusal that provably happened before any access to the model) directly permits this. The error is corrected by one edit of the name of a variable; with this the factor, the inputs and the budget did not change.

The encoding of the own files is checked by a reading of the bytes **right after the creation of each file and once more before the build**: three files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files of the result are written in UTF-8 without a byte order mark and only with LF.

A protection from an empty run is included in the working process itself: 4 cold observations, 1 fit of the memory on 8 lessons, 8 controls, 4 examination accesses, 10 accesses to the library of templates, 20 comparisons "input against template" and 12 comparisons of the explanation were expected. At a mismatch of any counter or at a zero the process would have returned code 9 and not zero. Actually everything matched ([metrics.json](metrics.json), the section `защита_от_пустого_прогона` (the protection from an empty run)). The common helper `experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1` is recognised as not applicable: it guards runs with a selection of checks by the test platform, and here there is no selection of checks at all: one console host of the experiment is started.

The means of starting and waiting was chosen by the catalogue of tools of the current environment **before** the command was issued: a synchronous start of the shell PowerShell 7 with a limit of 600 000 ms for one call, which covers the assigned limits of the build and of the run. There was one issue, the result was read in the same turn; no second process, background observer and polling by a timer were created.

No new runs were made for the sake of composing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.
