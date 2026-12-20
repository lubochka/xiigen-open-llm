# The experiment "who recognises better the structure of a sentence by the parts of speech" (P43-PRIMARY-01): on an examination with an unfamiliar part of speech the unchangeable rule gave 3 of 4, and the trained memory of eight examples 2 of 4; the memory really generalised two structures of four, and on the two remaining ones its answer was decided not by the nearness but by the order in which the rows are stored

The domain: natural language, grammar and morphology (the profile of the check "Parts of speech, morphology and relations", D06). The subject matter of the trainable unit is the recognition of the structure of a sentence by a ready sequence of parts of speech.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode of the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product classifier of the structure `SemanticCompiler.PatternClassifier` with the number of neighbours 3. The writer is `PatternClassifier.Train`, the trainable state is eight pairs "sequence of parts of speech → structure" (the fingerprint `f8548c03…`), the ordinary consumer is `PatternClassifier.Predict`. The raw data before: the rule on the examination 3 right of 4, the rule on the training panel 6 of 8. The raw data after: the memory on the examination 2 of 4, the memory on the training panel 7 of 8; two of the four examination answers changed after the training. This is not an outcome "0 → 0".
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON on the indicator "the share of correctly recognised structures on the four examination rows with an unfamiliar part of speech": the rule 3 of 4, the trained memory 2 of 4. The comparison is valid: both arms got one and the same four rows, one and the same numbers of parts of speech and one and the same reference; therefore the result is recorded as a non-confirmation of the hypothesis on this indicator and not as a failure.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P43-contextual-pos.md` (the acting block, lines 1–33; the assigned comparison is line 14; the budget is line 16; the controls are line 18; the profile "Parts of speech, morphology and relations" is lines 402–414; the subcase is line 264); the source code of the mechanism `12.SemanticCompiler/Translation/PatternClassifier.cs`; the former runner of the same mechanism `35.ExperimentsV2/Experiments/E25PatternClassifier.cs` (read, was not executed by a run); the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the means of starting and waiting `31-tool-discovery-and-wait.md`. The raw evidence is [before.json](before.json), [arms.json](arms.json), [after.json](after.json), [metrics.json](metrics.json), [status.json](status.json), [product-source-reconciliation.json](product-source-reconciliation.json), [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json), [product-source-pins.json](product-source-pins.json), [source-hashes.json](source-hashes.json), [build.log](build.log), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [head.txt](head.txt), [timing.json](timing.json). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The acting block of the passport lists eight applicable profiles of the check and assigns none of them. The profile "Parts of speech, morphology and relations" (D06) was assigned by **the architect of the parent session**: the subject of the experiment is the structure of a sentence derived from a sequence of parts of speech, and section D06 directly names "the labelling of parts of speech, morphological features and relations" as its topic. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

A row of numbers of parts of speech is put in correspondence with a sentence: pronoun 3, preposition 1, noun 7, verb 8, adjective 9. By this row the structure must be recognised: subject, predicate, object (`SVO`), predicate at the end (`SOV`), predicate in front (`VSO`) or the imperative mood (`IMPERATIVE_V`).

Today an unchangeable rule does this: it looks at where the first verb stands and whether there is a subject before it. The question of the experiment: **will a trainable memory of eight examples, which compares the request with the memorised rows and lets the three nearest vote, recognise the structure better.**

## In what this experiment differs from the ten previous ones in this queue

In the previous experiments of the queue the examination rows literally matched the training ones, and any right answer was an exact return of what was learned. **Here it is not so.** An adjective is inserted into each examination row, a part of speech with the number 9, which is **not present even once** in the training rows (checked by a count in the run: adjectives in the training 0, in the examination 4).

Therefore the examination here physically cannot be a return of a row learned by heart, and a generalisation is really measured. Below it is named by a number and in words, and the routine reservation "a generalisation was not measured" is not used in this report, because it would be a lie.

## What was executed from the product and what had to be copied

| Link | Where it lives | How it takes part |
|---|---|---|
| The record of a lesson into the trainable memory | `12.SemanticCompiler/Translation/PatternClassifier.cs`, the method `Train` (line 39) | **is executed from the product by a reference to the project** |
| The ordinary answer by the trained memory | the same file, the method `Predict` (lines 56–68) | **is executed from the product** |
| The unchangeable rule | the same file, the method `PredictByRules` (line 71) | **is executed from the product** |
| The names of the structures | the same file, `PatternNames` (line 22) | **is executed from the product** |

**Copied lines of product code: 0.** No narrow copy was needed: all the necessary members are declared public. This experiment did not change the accessibility of the product members; the product code, the product tests and the former results were not touched. This host of the experiment has no directory `src/`.

**A separate honest reservation about the votes of the neighbours.** The distance between the rows is counted by the closed method `SequenceDistance` (line 93), its result cannot be read from inside. Therefore the explanation of the answer, the distances to all eight memorised rows and the votes of the three nearest, is built **by a repetition of the same formula in the host of the experiment** and compared with the actual answer of the product over all twelve accesses of the trained memory: **mismatches 0**. Not one indicator of the experiment is taken from the repeated formula; it serves only as an explanation. Accesses to the product for the sake of the explanation: 0.

## Where the skill lies and who reads it

- **The writer** is `PatternClassifier.Train` (line 39). The training in the source code is two lines: to clear the memory and to put into it exactly what was passed (`_train.AddRange(examples);`, line 42). There is no selection, there are no weights and no gradient.
- **The state** is a list of eight pairs "row of parts of speech → structure", the fingerprint `f8548c0377bd0509b6ae3d522f3a38d1a11eedd019b63a07be61d3e36a077055`. **The closed field `_train` was not read**: the fingerprint is taken from what was passed into the training, and this is directly recorded in [after.json](after.json).
- **The ordinary consumer** is the same `Predict`. With an empty memory it itself passes the request to the rule: `if (_train.Count == 0) return PredictByRules(posSequence);` (line 58). Therefore **the cold access to `Predict` is arm A**, it is also the control of the untrained reserve path assigned by the card; it was not counted again as a separate arm.
- **The proof that the state takes part in the answer:** on the same four examination rows **two answers of four changed** after the training (`e3`: `IMPERATIVE_V` → `SVO`; `e4`: `IMPERATIVE_V` → `SVO`). This is not "0 → 0".
## What it was checked on

The rows are taken literally from the passport (line 9) and were neither chosen nor changed by the executor. The numbers of the parts of speech are native to this classifier (lines 28–32 of the source code): no conversion from a foreign list of parts of speech was made.

The training rows, eight lessons:

| Lesson | Row of parts of speech | In human words | Reference structure |
|---|---|---|---|
| t1 | `3,8,7` | pronoun, verb, noun | `SVO` |
| t2 | `7,8,7,1,7` | noun, verb, noun, preposition, noun | `SVO` |
| t3 | `3,7,8` | pronoun, noun, verb | `SOV` |
| t4 | `7,7,1,7,8` | noun, noun, preposition, noun, verb | `SOV` |
| t5 | `8,3,7` | verb, pronoun, noun | `VSO` |
| t6 | `8,7,7,1,7` | verb, noun, noun, preposition, noun | `VSO` |
| t7 | `8,7` | verb, noun | `IMPERATIVE_V` |
| t8 | `8,7,1,7` | verb, noun, preposition, noun | `IMPERATIVE_V` |

The examination rows, one for each structure; the adjective is singled out:

| Row | Row of parts of speech | In human words | Reference structure |
|---|---|---|---|
| e1 | `3,8,9,7` | pronoun, verb, **adjective**, noun | `SVO` |
| e2 | `3,9,7,8` | pronoun, **adjective**, noun, verb | `SOV` |
| e3 | `8,3,9,7` | verb, pronoun, **adjective**, noun | `VSO` |
| e4 | `8,9,7` | verb, **adjective**, noun | `IMPERATIVE_V` |

An additional arm with shuffled labels **was not trained**: the card directly forbids this (line 14), and in the indicators it is recorded `дополнительное_плечо_с_перемешанными_метками_обучалось: false` (the additional arm with shuffled labels was trained: false).

## The main result: each examination row with the votes of the three neighbours

All the numbers are from [arms.json](arms.json), records 1–4 (arm A) and 13–16 (arm B).

| Row | Reference | Answer of the rule (A) | Answer of the memory (B) | Votes of the three neighbours of the memory: row / its structure / distance |
|---|---|---|---|---|
| e1 `3,8,9,7` | `SVO` | **`SVO`: right** | **`SVO`: right** | t1 / `SVO` / **0,75** · t2 / `SVO` / 1,00 · t3 / `SOV` / 1.00 → votes `SVO` 2, `SOV` 1 |
| e2 `3,9,7,8` | `SOV` | **`SOV`: right** | **`SOV`: right** | t3 / `SOV` / **0,75** · t2 / `SVO` / 0,833 · t4 / `SOV` / 0.833 → votes `SOV` 2, `SVO` 1 |
| e3 `8,3,9,7` | `VSO` | `IMPERATIVE_V`: an error | `SVO`: an error | t5 / `VSO` / **0,75** · t1 / `SVO` / 1,00 · t2 / `SVO` / 1.00 → votes `SVO` 2, `VSO` 1 |
| e4 `8,9,7` | `IMPERATIVE_V` | **`IMPERATIVE_V`: right** | `SVO`: an error | t1 / `SVO` / 1,00 · t2 / `SVO` / 1,00 · t3 / `SOV` / 1.00 → votes `SVO` 2, `SOV` 1 |
| **Right of 4** | — | **3** | **2** | — |

**The answer to the question of the experiment: on this panel the unchangeable rule recognises the structure better, 3 of 4 against 2 of 4.**

## Why the memory erred exactly there: this is seen from the votes

The distance is counted by **pairs of neighbouring parts of speech**. The inserted adjective breaks the old pair and creates two new ones that are not in the memory.

- **e3 `8,3,9,7`.** The nearest neighbour is the right one: t5 (`8,3,7`, the structure `VSO`) at the distance 0.75, the pair "verb → pronoun" survived. But it is **alone**, and the other seven rows of the memory lie at a distance of exactly 1.00. A stable sorting puts second and third those that were recorded earlier: these are t1 and t2, both `SVO`. Two votes against one, and the right nearest neighbour loses the vote.
- **e4 `8,9,7`.** Both pairs of the request ("verb → adjective" and "adjective → noun") are absent from the memory. **All eight distances equal 1.00** (the field `все_расстояния_одинаковы: true` (all the distances are the same: true)). The mechanism has not a grain of information about a similarity here, and the answer is entirely determined by **the order in which the rows are stored**: t1, t2, t3 lie first. This is not an error of recognition; this is an absence of recognition given out as a confident answer.

It must be named directly: **in e4 the trained memory answered not by nearness but by the order in which the lessons were recorded.** This mechanism has no field of a refusal: even at a zero similarity it is obliged to name some structure.

## The generalisation: by a number and in words

**By a number.** There are 4 examination rows with an unfamiliar part of speech. Correctly recognised by the trained memory: **2 of 4** (`e1` and `e2`). By the unchangeable rule: 3 of 4, but the rule learned nothing, and the notion of a generalisation is not applicable to it: it works the same on any row.

How unfamiliar these rows really are ([metrics.json](metrics.json), the section «обобщение» (generalisation)):

| Row | Pairs of parts of speech | Of them not met in the training | Greatest similarity with any training row | The memory recognised the structure |
|---|---:|---:|---:|---|
| e1 | 3 | 2 (67 %) | 0.25 | **yes** |
| e2 | 3 | 2 (67 %) | 0.25 | **yes** |
| e3 | 3 | 2 (67 %) | 0.25 | no |
| e4 | 2 | 2 (**100 %**) | **0.00** | no |

**In words: what exactly is a generalisation here.** Two right answers are obtained on rows that are not in the memory and that match the nearest lesson only by a quarter: the mechanism sees two thirds of their pairs of parts of speech for the first time. This is **not** an exact return of what was learned and **not** a match of the input with a training row. The memory recognised a familiar structure by one surviving structural feature: by the preserved pair "pronoun → verb" in `e1` and "noun → verb" in `e2`.

**In words: what this generalisation is not.** The contract about the composition of the data (document 32, the section "The controls are set by the author before looking at the result") directly calls rows generated from the same template close paraphrases and not separate families. Here it is exactly this case: all four examination rows are obtained by inserting one element inside the very same family of structures on which the memory was trained. Therefore the honest name of what was measured is **the robustness of the recognition of the same family of a structure to an insertion of an unfamiliar part of speech**. This is not a transfer to a new family of structures, not a check on another language and not a split with separate families.

**In words: what the generalisation showed.** It showed the boundary of the mechanism itself and not only its accuracy. The recognition holds exactly until at least one pair of parts of speech survives the insertion. As soon as the insertion breaks the only bearing pair (`e4`: the pair "verb → noun", on which both lessons of the imperative mood rested, disappeared), the similarity falls to zero and the answer stops depending on the request at all. The rule is more robust in this place, because it looks at the **position** of the verb and not at its neighbourhood, and an insertion of an adjective does not change the position.
## The controls on the training rows: 7 of 8, and this is not an exact return

Eight controls, all within the budget ([arms.json](arms.json), records 5–12).

| Lesson | Reference | Answer of the memory | Votes of the three neighbours |
|---|---|---|---|
| t1 `3,8,7` | `SVO` | **`IMPERATIVE_V`: an error** | t1 / `SVO` / 0,00 · t7 / `IMPERATIVE_V` / 0,50 · t8 / `IMPERATIVE_V` / 0,75 → `IMPERATIVE_V` 2, `SVO` 1 |
| t2 `7,8,7,1,7` | `SVO` | `SVO`: right | t2 / `SVO` / 0,00 · t8 / `IMPERATIVE_V` / 0,25 · t4 / `SOV` / 0.40 → a tie 1-1-1 |
| t3 `3,7,8` | `SOV` | `SOV`: right | t3 / `SOV` / 0,00 · t5 / `VSO` / 0,667 · t2 / `SVO` / 0.80 → a tie 1-1-1 |
| t4 `7,7,1,7,8` | `SOV` | `SOV`: right | t4 / `SOV` / 0,00 · t2 / `SVO` / 0,40 · t6 / `VSO` / 0.40 → a tie 1-1-1 |
| t5 `8,3,7` | `VSO` | `VSO`: right | t5 / `VSO` / 0,00 · t3 / `SOV` / 0,667 · t1 / `SVO` / 1.00 → a tie 1-1-1 |
| t6 `8,7,7,1,7` | `VSO` | `VSO`: right | t6 / `VSO` / 0,00 · t8 / `IMPERATIVE_V` / 0,25 · t2 / `SVO` / 0.40 → a tie 1-1-1 |
| t7 `8,7` | `IMPERATIVE_V` | `IMPERATIVE_V`: right | t7 / `IMPERATIVE_V` / 0.00 · t1 / `SVO` / 0,50 · t8 / `IMPERATIVE_V` / 0,667 → `IMPERATIVE_V` 2, `SVO` 1 |
| t8 `8,7,1,7` | `IMPERATIVE_V` | `IMPERATIVE_V`: right | t8 / `IMPERATIVE_V` / 0.00 · t2 / `SVO` / 0,25 · t6 / `VSO` / 0.25 → a tie 1-1-1 |
| **Right of 8** | — | **7** | — |

**By its design this is a panel of the exact return of what was learned, but actually no exact return came out, and this must be said directly.** Each of the eight rows lies in the memory at the distance 0.00, that is, the request always has its own right label. However, **three** vote, and on `t1` two neighbours of the imperative mood outweighed the row's own label. The mechanism erred on a row that it had itself memorised: **7 of 8 and not 8 of 8.**

**The second unpleasant detail of the same table.** In six controls of eight (`t2`, `t3`, `t4`, `t5`, `t6`, `t8`) the votes divided 1-1-1, and the answer is chosen **by the order of appearance of the groups**, that is, by the row itself at zero distance standing first. There was a real majority only twice: on `t7` (right) and on `t1` (wrong). So "7 of 8" rests mainly on the resolution of a tie by the order of storing and not on an agreement of the neighbours.

**This note refers only to the training panel and does not carry over to the examination.** On the examination not one row lies in the memory, the distance 0.00 does not occur there even once, and the two right answers are obtained by a real majority of 2 to 1.

## The errors by each category separately

The examination panel, one row per category:

| Category (structure) | Rows | Right, rule | Errors, rule | Answer of the rule | Right, memory | Errors, memory | Answer of the memory |
|---|---:|---:|---:|---|---:|---:|---|
| `SVO`: subject, predicate, object | 1 | 1 | 0 | `SVO` | 1 | 0 | `SVO` |
| `SOV`: predicate at the end | 1 | 1 | 0 | `SOV` | 1 | 0 | `SOV` |
| `VSO`: predicate in front | 1 | **0** | **1** | `IMPERATIVE_V` | **0** | **1** | `SVO` |
| `IMPERATIVE_V`: the imperative mood | 1 | 1 | 0 | `IMPERATIVE_V` | **0** | **1** | `SVO` |

The training panel, two rows per category:

| Category | Rows | Right, rule | Right, memory | Answers of the memory row by row |
|---|---:|---:|---:|---|
| `SVO` | 2 | 2 | **1** | t1 → `IMPERATIVE_V`, t2 → `SVO` |
| `SOV` | 2 | 2 | 2 | t3 → `SOV`, t4 → `SOV` |
| `VSO` | 2 | **0** | **2** | t5 → `VSO`, t6 → `VSO` |
| `IMPERATIVE_V` | 2 | 2 | 2 | t7 → `IMPERATIVE_V`, t8 → `IMPERATIVE_V` |

From here the real weakness of the rule is seen: **on the training panel it did not recognise a single row with the predicate in front, 0 of 2**, calling both the imperative mood. The memory recognised both correctly there. It is exactly at the expense of this category that the memory outruns the rule on the training panel: 7 of 8 against 6 of 8.

## A separate table of confusion: the predicate in front against the imperative mood

Both categories begin with a verb, they are the easiest to confuse. The table is given, as ordered, even where there are no errors.

| Arm | Reference | Rows | Answer is the same | Answer is the neighbouring verb category | Answer is not a verb category | Row by row |
|---|---|---:|---:|---:|---:|---|
| A: the rule | `VSO` | 1 | 0 | **1** | 0 | e3: `VSO` → `IMPERATIVE_V` |
| A: the rule | `IMPERATIVE_V` | 1 | **1** | 0 | 0 | e4: `IMPERATIVE_V` → `IMPERATIVE_V` |
| B: the memory | `VSO` | 1 | 0 | 0 | **1** | e3: `VSO` → `SVO` |
| B: the memory | `IMPERATIVE_V` | 1 | 0 | 0 | **1** | e4: `IMPERATIVE_V` → `SVO` |

**The two categories are confused differently, and this is more important than the total count.**

The rule has a confusion **inside the verb pair, and it is explained by a line of the code**: `if (startsWithVerb && !hasSubjectBefore) return IMPERATIVE_V;` (line 84) is checked earlier than `if (startsWithVerb && hasSubjectBefore)  return VSO;` (line 86). In the row `8,3,9,7` the subject (the pronoun) stands **after** the verb, therefore "a subject before the verb" is false, and the rule goes off to the imperative mood. The error of the rule is a single one and goes to a neighbouring, related category.

In the memory both verb rows went **outside the verb pair**, into `SVO`. This is worse in meaning: the rule confused two close things, the memory lost the feature "the sentence begins with a verb" entirely. The reason is one for both: the inserted adjective broke the pair "verb → noun", on which all the verb lessons rested.

## The limit of a constant answer

It is counted by trying all eight possible constant labels on the actual composition of each panel ([metrics.json](metrics.json), the section «предел_постоянного_ответа» (the limit of a constant answer)).

| Panel | Composition | Limit of a constant answer | Rule | Memory | Who exceeded |
|---|---|---:|---:|---:|---|
| Examination, 4 rows | all four references are different | **1 of 4** | **3 of 4** | **2 of 4** | **both arms** |
| Training, 8 rows | two rows for each of the four structures | **2 of 8** | **6 of 8** | **7 of 8** | **both arms** |

**Both arms exceeded the limit on both panels.** On the examination the rule exceeded it three times (3 against 1), the memory twice (2 against 1). The rule has three different answers on the examination (`SVO`, `SOV`, `IMPERATIVE_V`), the memory two (`SVO`, `SOV`), that is, neither arm degenerated into a constant answer. But a reservation is needed: a panel of four rows is so small that exceeding the limit twice is only one extra right answer.
## A comparison by the permitted levels of the training hierarchy

A comparison by the five permitted levels (`ILearningMachine<TDomain>`, `ILogicalOrchestrator`, `ILogicalFlow<TInput>`, `ILogicalUnit<TInput,TOutput>`, `ILearningMachinePair<TPersonal,TGlobal>`):

- **The permitted level: none.** `SemanticCompiler.PatternClassifier` is an ordinary sealed class (`public sealed class PatternClassifier`, line 11). It does not declare any of the five permitted contracts, has no typed trainable state, passport, export, import, locator and continuation of the training from a saved point.
- **The classification by the rule "The permitted pattern of a trainable architecture": an internal detail.** A search of nearest neighbours with the Jaccard distance, a voting and a dictionary of memorised rows are named in the rule in plain text as **not being an architectural level**. Here they are not wrapped into any level at all, that is, they stand by themselves.
- **The actual mechanism:** a list of eight pairs in the closed field `_train` (line 34), a stable sorting by the distance (line 63), the three nearest, a grouping by the structure (line 65) and the choice of the most numerous group (line 66).
- **Authority during the work:** in the experiment this classifier has it: exactly its answer was measured. This experiment **did not check** its authority in the product route of the translation: the runner `35.ExperimentsV2/Experiments/E25PatternClassifier.cs` is read but was not executed by a run, and the experiment did not call a single product consumer `PatternClassifier`.
- **The strength of the claim: a basic and narrow one.** It is proved that the memory is really trained and is really read by the ordinary answer. It is not claimed that this is a trained unit in the sense of the permitted hierarchy, and no semantics is claimed.
- **The verdict by the form of the rule:** `NEEDS_ILOGICALUNIT_WRAPPER`. Below, in the candidates of a change, the replacing level, the typed state and the life cycle are named; there is no general phrase "wrap into a unit" in the report.
- **There is no hidden deterministic shortcut passed off as a training here:** the reference was not once passed to the mechanism (the field `эталон_передан_механизму` (the reference was passed to the mechanism) = `false` in all sixteen budget accesses), the answers were counted by the product code, and the repeated formula served only as an explanation and was compared with it without discrepancies.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons | 8 | **8** |
| Predictions in all | 16 | **16** |
| of them cold ones by the rule (arm A) | 4 | **4** |
| of them controls on the training rows | 8 | **8** |
| of them examination ones of arm B | 4 | **4** |
| Calls of the training | 1 batch | **1** |

The assigned budget was kept exactly, not a single operation more. The cold prediction by the rule is counted as arm A and **was not counted again** (the field `повторный_подсчёт_холодного_правила_как_отдельного_плеча: false` (a repeated count of the cold rule as a separate arm: false)).

**Obligatory operations beyond the budget: one group, the reason is named.**

| Group | Accesses to the mechanism | Why this is obligatory and why outside the budget |
|---|---:|---|
| Cold observations of the rule on the training panel: eight calls of `PredictByRules` | 8 | Contract 30 requires the behaviour **before** the training to be measured on the same panel. Without them there is nothing to compare the memory's "7 of 8" with, and the main thing could not be seen: that its whole advantage over the rule falls on one category, the predicate in front. The budget line of the passport does not provide for cold observations on the training panel |

The operations that did not require a single access to the mechanism and therefore do not enter the budget: the limit of a constant answer, the errors by categories, both tables of confusion and the measure of the generalisation are counted **from the already saved answers and labels**, which the contract about the composition of the data (document 32) directly permits. The explanation of the votes of the neighbours is counted by a repetition of the formula in the host of the experiment: 0 accesses to the product.

**A defect of the setting: for the author of the card.** The budget line of the passport (line 16) counts only the lessons and the predictions and does not provide for a single operation for the card's own obligatory controls (line 18) and those of the contracts 30 and 32. This is **the ninth card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth, the fortieth, the forty-first, the forty-second and here. I ask to allot the control operations as a separate line of the budget.

## The cost and the resources

| Quantity | Value |
|---|---:|
| Eight lessons, ms | 0.8249 |
| The working part of the run as a whole, ms | 534.0224 |
| Processor time of the whole process, ms | 546 |
| Peak of the working set of the process, bytes | 39 321 600 |
| Build, s | 25.9385 |
| Run, s | 2.2753 |

The training costs less than a millisecond here, because it is a copying of eight pairs into a list. This time must not be compared with the cost of the rule: the rule has no training at all, therefore "B is dearer than A by 0.8 ms" would be a comparison with emptiness, and there is no such conclusion here.

Neural updates of weights **0**. The trainable state has no layers, gradients and optimiser: what is trainable is a discrete memory of eight pairs. This is not "there was no training" but another kind of the trainable; contract 34 calls a training of a memory a real training of the corresponding unit.

## What is not confused with training here

- **A check, a saving and a repeated opening of data:** in this experiment there are **none of them at all**. The classifier cannot save its state to the disk and load it back: it has neither a passport, nor a snapshot, nor a locator. This experiment did not write a single file of a trained state, and no "preservation" is claimed here.
- **A change of the trained state:** performed once, by eight lessons in one batch; it is proved by two of the four examination answers having changed after this.
- **A real start of a training with measurements:** performed in the assigned volume; both panels are measured before and after.
- **What remained before claims about a fitness for the product:** the classifier is not wrapped into any permitted level of a trainable architecture; there is nowhere to store the state and nothing to transfer it with; a product consumer of its answer was not called by this experiment. Not one of the three is begun by this experiment.

## The gains and the deteriorations

The useful measured improvements:

1. **On the training panel the trained memory surpassed the rule: 7 of 8 against 6 of 8** with a limit of a constant answer of 2 of 8. The whole advantage falls on the category "the predicate in front", where the rule gives 0 of 2 and the memory 2 of 2.
2. **The generalisation is measured and turned out to be non-zero: 2 of 4** examination rows with an unfamiliar part of speech are recognised correctly, and by a real majority of votes of 2 to 1, with a greatest similarity with any lesson of only 0.25.
3. **The limit of a constant answer is surpassed by both arms on both panels**, that is, neither degenerated into a constant label.
4. **A concrete weakness of the rule is found and explained by the votes:** the check of the imperative mood stands earlier than the check of the predicate in front, therefore a row where the subject goes after the verb goes off into the wrong category.
5. **A concrete weakness of the memory is found and explained by the distances:** at a break of the only bearing pair of parts of speech the similarity falls to zero, and the answer is determined by the order of storing.

The deteriorations and unpleasant facts next to it:

1. **On the assigned examination panel the trained memory is worse than the rule: 2 of 4 against 3 of 4.** The hypothesis of the card was not confirmed on this indicator.
2. **No exact return of what was learned came out even on the training panel: 7 of 8.** The voting of three neighbours outweighed the own label of the row `t1`, which lies in the memory at zero distance.
3. **Six controls of eight are decided by a tie 1-1-1**, sorted out by the order of appearance of the groups and not by an agreement of the neighbours. There was a real majority only twice.
4. **One examination answer of the memory (`e4`) does not depend on the request at all:** all eight distances equal 1.00, the answer was given by the order in which the lessons are stored. The mechanism cannot refuse: it has no field "I do not know".
5. **The memory loses the verb category entirely.** The rule confused the predicate in front with the imperative mood, two close categories; the memory sent both verb rows into `SVO`.
6. **An examination panel of four rows is extremely small.** One answer costs 25 percentage points; there are no confidence bounds at such a size, and the advantage of the rule "3 against 2" is exactly one answer.
7. **The archive numbers 11 of 32 and 28 of 32 are neither reproduced nor refuted by this experiment.** There were 128 training rows of eight structures there, here eight rows of four structures. A small memory is another mode of work of the same mechanism.
8. **The mechanism has no permitted level of a trainable architecture**, and this experiment did not add one.
## The limit of the conclusion: what the measurement proves and what it does not prove

**Proved.** On the assigned panel of four examination rows, each of which has a part of speech absent from the training, the unchangeable rule recognises the structure correctly in 3 cases of 4, and the product trainable memory with three neighbours after eight lessons in 2 of 4. On the training panel of eight rows the relation is the reverse: the rule 6 of 8, the memory 7 of 8. The training took place and takes part in the answer: two of the four examination answers changed after the training. The limit of a constant answer (1 of 4 on the examination, 2 of 8 on the training panel) is surpassed by both arms. Each answer of the trained memory is explained by the distances to all eight memorised rows and by the votes of the three nearest, and this explanation is compared with the actual answer of the product without a single discrepancy.

**A generalisation was measured, and here is what exactly was measured.** Measured is the robustness of the recognition of the same family of a structure to an insertion of an unfamiliar part of speech: 2 rows of 4. Measured is the degree of unfamiliarity: 67 % of the pairs of parts of speech are met for the first time in three rows and 100 % in the fourth; the greatest similarity with any lesson is 0.25 and 0.00 respectively.

**Not measured and not proved.**

- **A transfer to a new family of structures.** All four examination rows are obtained by an insertion inside the same families on which the memory was trained. There is no split separate by families in this panel, and the contract about the composition of the data directly forbids calling such rows a family-disjoint examination.
- **The behaviour on other languages and on real sentences.** The parts of speech are given as ready numbers. Neither the labelling of parts of speech nor the quality of a translation was measured by this experiment; the other subcases of the card (P43.1–P43.8, P43.10) were not touched.
- **The behaviour with a large memory.** Eight lessons are not the 128 lessons of the archive. The curve of the quality from the size of the training was not taken.
- **The other four structures.** The classifier knows eight structures; four take part in this set. `IMPERATIVE_VS`, `QUESTION_SV`, `QUESTION_VS` and `TOPIC_OV` were not trained and not checked even once.
- **Other values of the number of neighbours.** 3 is assigned and 3 is used. What would be with 1 neighbour was not checked, although the analysis of the ties directly shows that this is a deciding parameter.
- **The product route.** Not one product consumer `PatternClassifier` was called by the experiment; the former runner is read but was not executed.
- **An additional arm with shuffled labels** was not trained: the card forbids this.

## Candidates of a change for a decision of Luba

The main code does not change automatically. What was measured gives three candidates and two questions to the author of the card.

**Candidate 1: the answer has no refusal, although there may be no similarity at all.** The exact place: `12.SemanticCompiler/Translation/PatternClassifier.cs`, the method `Predict` (lines 56–68). What is now: at any request a number of a structure is returned, even when the distance to all the memorised rows equals 1.00, that is, there is not a single common pair of parts of speech. The measured price: the row `e4` got the confident answer `SVO`, determined exclusively by the order in which the lessons were recorded. What is proposed: to return the sign "there is no similarity" or to pass such a request to the rule, as is already done with an empty memory (line 58). What this will **not** give: not one per cent of accuracy on rows where there is a similarity; this is a protection from a confident answer out of nothing.

**Candidate 2: a tie in the voting is resolved by the order of storing and not by the nearness.** The exact place: the same file, `.OrderByDescending(g => g.Count())` (line 66). What is now: with an equal number of votes the group wins whose representative occurred earlier in the sorted list, that is, actually the order in which the lessons were recorded. The measured price: six controls of eight on the training panel are decided exactly so, and one examination answer too. What is proposed: at an equality of votes to take into account the sum or the minimum of the distances inside the group. **An important reservation:** on this panel such an edit would not have corrected either of the two examination errors: in `e3` and `e4` the votes were 2 to 1 and not a tie. It removes an arbitrariness and does not raise the accuracy measured here.

**Candidate 3: the trainable memory has not a single permitted level and no life cycle.** The exact place: the declaration of the class (line 11) and the closed field `_train` (line 34). What is now: the trained state lives only in the memory of the process; there is nothing to save, export, import, find by a locator and continue the training from a saved point with. What is proposed as a direction: the replacing level is `ILogicalUnit<int[], int>` with a name of the kind `SentencePatternUnit`; the typed state is a record "row of parts of speech → structure" with the version of the list of parts of speech; the input and the output are a row of numbers of parts of speech and a number of a structure with a sign of a refusal; the search of the nearest ones remains an internal detail of this unit and not an authority; the storage is the path of a snapshot with a passport, ordinary for the project; the continuation of the training is a loading of the existing pairs before the new ones. It is submitted as a direction and not a ready edit: the list of parts of speech has its own compatibility of versions, and this is a product decision and not an edit of one line.

**A question to the author of the card 1.** The budget line again does not provide for operations for the card's own obligatory controls and those of the contracts 30 and 32, for the ninth time in a row. I ask for a separate line of the budget for the cold observations and for the controls.

**A question to the author of the card 2.** A panel of four examination rows, one per category, does not allow a real advantage to be distinguished from one lucky answer: the difference "3 against 2" is one answer. I ask either to widen the panel to several rows per category or to record explicitly in the passport that the conclusion of this subcase is limited to a discovery of the mechanism and is not a measurement of an advantage.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first access to the mechanism.

- The head of the branch at the moment of the run: `e0aece0f35c6bfd1ce59a76482875059ee2c5742`, the branch `codex/dpo-implementation`. It was the same at the first reading too: the head did not shift during the preparation.
- The content of the product file used matched the first reading: `12.SemanticCompiler/Translation/PatternClassifier.cs`, the fingerprint `7ea17669199561586a58bd946df9e16b0e8e55f52ce6ddba321439f5765461f0`; there are no uncommitted edits in it. There was no need to pin anew.
- The supporting lines of the source code are written out by a search over the text and not hard-wired by numbers: 11 lines, all are found ([product-source-pins.json](product-source-pins.json)). This is done on purpose: a second executor works in the repository in parallel, and hard-wired line numbers could have shifted.
- The area of the second executor, `06.VectorSearch/HnswIndex.cs`, the directory `Tests/` and the directory of its evidence, was not opened for writing and not changed by this experiment.
- The fingerprints of the own files of the host of the experiment are taken after the check of the encoding, before the build ([source-hashes.json](source-hashes.json)): `Experiment.csproj` `c6c1d275…`, `Program.cs` `229b1225…`, `Run-Experiment.ps1` `f9b63bf3…`. Copied lines of product code **0**.

## Execution

The build took 25.9 s, 0 errors and 0 warnings; the run 2.3 s; in all 28.2 s with limits of 600 / 900 / 1800 s. Exit code 0. The build passed at the first attempt; no release of the claim for the execution was needed, the file `claim-released-before-any-training.json` is not in the result. There was **one** measuring run.

The encoding of the own files is checked by a reading of the bytes **right after the creation of each file and once more before the build**: three files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files of the result are written in UTF-8 without a byte order mark and only with LF.

A protection from an empty run is included in the working process itself: 4 cold accesses by the rule, 1 call of the training with 8 lessons, 8 controls, 4 examination accesses, 8 accesses to the rule beyond the budget and 0 discrepancies of the repeated formula with the answer of the product were expected. At a mismatch of any counter, at zero accesses or at even one discrepancy the process would have returned code 9 and not zero. Actually everything matched ([metrics.json](metrics.json), the section `защита_от_пустого_прогона` (the protection from an empty run)). The common helper `experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1` is read and recognised as not applicable: it guards runs with a selection of checks by the test platform, and here there is no selection of checks at all: one console host of the experiment is started.

The means of starting and waiting was chosen by the catalogue of tools of the current environment **before** the command was issued: a synchronous start of the shell PowerShell 7 with a limit of 600 000 ms for one call, which covers the assigned limits of the experiment. There was one issue, the result was read in the same turn; no second process, background observer and polling by a timer were created.

No new runs were made for the sake of composing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.