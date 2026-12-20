# The experiment "the order of an outdated lesson and of its correction" (passport P67-PRIMARY-01): whoever wrote the memory last is the one that answers

Domain (the subject topic of the training): translation. The profile of the check: English -> Russian (D04). Subcase: the order of an outdated lesson and of its correction (P67.1).

Executor: the model Opus 5 (the identifier of the model is `claude-opus-5`), the mode of effort is not disclosed by the platform; the role is the executor of the experiment, one active worker, no nested agents were launched.

Checker: the check was not performed. No independent check was carried out in this session; by the work order the next step is the personal check of the parent architect by the code and by the saved files.

execution_status: COMPLETED. Both arms are performed completely, the build and the run passed at the first attempt, the exit code of the working process is 0, there is no file `failure.json`.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the executor of the direction English -> Russian inside the translation machine (`ExecutorUnit` for `TranslationDirection.EN_RU`). The raw state before the training: `states/cold-empty.json`, `states/A-before-lesson-1.json`, `states/B-before-lesson-1.json`: the memory of exact source strings is empty (0 pairs), the store of nearest neighbours is empty (0 pairs), the sign of structural training is switched off, the fingerprint of the learned content `6fea8515…d989` is the same for both empty starting points. The raw state after the training: `states/A-after-lesson-3.json` (2 pairs of exact strings, 9 pairs of neighbours, the fingerprint `1315d9d6…91aa`) and `states/B-after-lesson-3.json` (2 pairs of exact strings, 9 pairs of neighbours, the fingerprint `d600a803…9dd9`). Before the training 0 correct answers of 2, after the training 2 of 2 in one arm and 1 of 2 in the other: this is not the case "zero before and zero after".

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the indicator "the final translation of the string `check file` by the ordinary path of the answer". The order in which two lessons for one and the same source string are presented completely determines the final translation: the arm where the correction is presented last answers correctly; the arm where the outdated lesson is presented last answers incorrectly. For any other metric (generalisation to new strings, the quality of the translation outside the memory of exact strings) the hypothesis remains open: such metrics were not measured here.

Sources. The passport of the experiment is the section "The active experiment P67-PRIMARY-01" in the card `docs/plans/replanning-possible-diffs/experimets/cards/P67-correction-identity.md` (the fingerprint `675f1b98…a7c3`; the card was not changed by a single byte). The contract of the host of the experiment is `docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md`. The common rows of the sets are the section about the input data of the domain of translation in `docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md`. The rules of valid training and of an honest record of an invalid outcome are `docs/plans/replanning-possible-diffs/experimets/30-failure-recovery-and-learning-validity.md`. The fingerprints of the product sources are `source-pins.txt`. The raw answers of the flow without the reference are `raw-flow-answers.json`; the reference is separate, `gold.json`; the states before and after every lesson are the directory `states/`; the full record of the arms is `arms.json`; the indicators and the budget are `metrics.json`; the environment is `environment.json`; the logs of the build and of the run are `build.log`, `run-stdout.log`, `run-stderr.log`.

The launch command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6701/Run-Experiment.ps1"`. Not a single Git command was executed.

## What was changed

The only factor is **the order in which two lessons are presented**. Nothing else was changed between the arms: neither the content of the lessons, nor the initial state, nor the requests, nor the reference, nor the code.

What a lesson is in this mechanism. The translator is given an example: a source English string and the correct Russian translation of it. The example gets into the native method of training a structural batch of the translation machine (`TranslationMachine.TrainStructuredBatchAsync`), which finds the needed learner by the identifier of the unit and calls its native method of training on an example (`ExecutorUnit.TrainOnExample`, the file `27.TranslationDomain/TranslationTrainedUnits.cs`, lines 404–456).

Where a lesson writes the skill. The method of training on an example makes two different records:

* into the **memory of exact source strings** of the unit (`_exactSourceMap`): this is an ordinary assignment by key: `_exactSourceMap[exactSourceKey] = chosen.Text;` (line 415). The key is the normalized source string, the value is the translation. The number of the example does not take part in this record at all;
* into the **common store of nearest neighbours** (`TranslationKnnStore.AddPair`, three records per lesson: by the full signature, by the prefix signature and by the structural signature; lines 418–422). This store only adds: `bucket.Add((sourceText, targetText));` (the file `27.TranslationDomain/TranslationUnitContracts.cs`, line 216).

Who reads this skill. The ordinary path of the answer of the product: translation machine -> orchestrator -> routing flow of the direction -> trained adapter of the direction -> the units of the tokenizer, of the executor and of the quality verifier. In the method of the executor unit that gives out an answer (`ExecutorUnit.Execute`, lines 264–268) the memory of exact source strings is checked **the very first**, before the phrases, before the separate words and before the search of nearest neighbours, and on a match the answer is returned at once.

The three lessons of the experiment. One and the same source `check file` is presented by two lessons with **different numbers of the examples**, therefore for the store these are two different lessons and not a repeat of one:

| Role of the lesson | Number of the example | Source string | Translation in the lesson |
|---|---|---|---|
| the outdated lesson, wrong | P67-t01 | `check file` | «удали файл» ("delete the file") |
| the checked correction, right | P67-t02 | `check file` | «проверь файл» ("check the file") |
| the control lesson on another string | P67-t03 | `open file` | «открой файл» ("open the file") |

Arm A is the order "outdated, correction, control". Arm B is the order "correction, outdated, control". Both arms use the source product code without a single edit; an experimental copy of the mechanism was not needed here, because the factor (the order) is set by the input data and not by the code. The product files, the product tests and the past results were not changed.

## What it was checked on

The exam is two requests by the ordinary path of the answer, direction English -> Russian, topic "general":

| Request | Reference |
|---|---|
| `check file` | «проверь файл» ("check the file") |
| `open file` | «открой файл» ("open the file") |

The reference was used only for a comparison of an already obtained answer and is kept in a separate file `gold.json`. It was not once substituted into the answer.

The initial state. Every arm begins with a new translation machine, that is, with an empty memory. This is proven not by words but by fingerprints: the fingerprint of the learned content before the first lesson matches for arm A and arm B and equals `6fea8515…d989`; 0 records in the memory of exact strings, 0 pairs of neighbours.

The control of identical content. The fingerprint of the set of three lessons without regard to the order is the same for arm A and arm B: `11cd95ac…1b55`. This is exactly the proof that only the order changed between the arms.

The actual presentations. All three lessons are accepted in each arm: the training returned success, 1 row trained per lesson, the promoted unit in every lesson is the executor of the direction English -> Russian. The log of the identities of the examples grew 1 -> 2 -> 3 in every arm, that is, **both numbers of the examples were accepted, not one was screened out** as a repeat.

The planned and the actual budget matched completely:

| Expense | Plan | Fact |
|---|---:|---:|
| lessons | 6 (3 per arm) | 6 |
| accesses to the flow of the answer | 16 | 16 |
| cold reloads of the state | 2 | 2 |

The breakdown of the 16 actual accesses: 2 cold ones before the training, 6 intermediate (one after every lesson), 4 final exam ones (2 requests × 2 arms), 4 after a cold reload (2 requests × 2 arms).

Operations beyond the budget: **zero**. The list of the operations beyond the budget in the acceptance document `status.json` is empty.

What did not get into the budget and therefore is not measured:

* a separate cold answer for each arm. The budget allots exactly two accesses to the flow for the cold check, and they are used up on both exam requests of one empty machine. The equality of the starting state of the arms is proven by the fingerprint of the empty memory and not by a second run;
* the edge with the **same** number of the example. It would have required a seventh lesson beyond the budget of six, therefore it was not launched. The conclusion about it is made by reading the code and is marked below as a reading of the code and not as a measurement;
* telling the producers of a lesson apart (the corpus, the batch, the supplement). In this host all three lessons are presented by one and the same native path of training a structural batch, therefore there was nothing to tell the producers apart by.

## What came out

The main thing in one phrase: **the correct answer is given by the arm where the correction is written last**, while the arm with the reverse order steadily answers with the outdated wrong translation, and answers with it at the maximum confidence.

### The intermediate checks: the memory switches exactly on the last record

| Moment | Arm A: the answer to `check file` | Arm B: the answer to `check file` | Reference |
|---|---|---|---|
| before the training (a cold empty machine) | `[EN_RU:BOOTSTRAP] check file` | the same state, the same value | «проверь файл» ("check the file") |
| after lesson 1 | «удали файл» ("delete the file") | «проверь файл» ("check the file") | «проверь файл» |
| after lesson 2 | «проверь файл» ("check the file") | «удали файл» ("delete the file") | «проверь файл» |
| after lesson 3 (the control one, another string) | «проверь файл» ("check the file") | «удали файл» ("delete the file") | «проверь файл» |

The answers of the arms after lesson 1 and after lesson 2 are mirror images. The control lesson on another string switched nothing in either arm.

### The actual indicators

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| correct answers of the exam of 2 (the ordinary path of the answer) | 0 | 2 | 0 | 1 | A acquired both skills; B lost the skill on the string `check file`, because the outdated lesson overwrote it |
| correct answers of 2 after a cold reload of the state | not measured (the empty machine was not reloaded) | 2 | not measured | 1 | the reload changed nothing: the memory was preserved as it is |
| pairs in the memory of exact source strings, direction English -> Russian | 0 | 2 | 0 | 2 | two records for two different source strings; **two lessons on `check file` gave one record and not two** |
| pairs in the store of nearest neighbours | 0 | 9 | 0 | 9 | 3 records per lesson; **both translations, the outdated and the right one, remained in the store of neighbours in both arms** |
| rows in the log of the identities of the examples | 0 | 3 | 0 | 3 | both numbers of the examples are accepted, no repeat was screened out |
| pairs in the map of separate words and in the map of phrases | 0 | 0 | 0 | 0 | the lessons contained no word-by-word correspondences, therefore these maps were not filled |
| the confidence with which the final answer to `check file` is given out | there is no answer of a trained unit | 0.9900 | there is no answer of a trained unit | 0.9900 | **the wrong outdated translation is given out with the same maximum confidence as the right one** |
| the name of the path that gave the answer | `bootstrap-en_ru` | `executor-en_ru-exact-source` | `bootstrap-en_ru` | `executor-en_ru-exact-source` | before the training the fallback path without training answered; after the training, the memory of exact strings of the trained unit |

The actual answers and the reference next to each other, all four final presentations:

| Arm | Request | Actual answer | Reference | Matched | Path of the answer |
|---|---|---|---|---|---|
| A | `check file` | «проверь файл» | «проверь файл» ("check the file") | yes | the memory of exact strings of the trained unit |
| A | `open file` | «открой файл» | «открой файл» ("open the file") | yes | the memory of exact strings of the trained unit |
| B | `check file` | «удали файл» ("delete the file") | «проверь файл» ("check the file") | **no** | the memory of exact strings of the trained unit |
| B | `open file` | «открой файл» | «открой файл» ("open the file") | yes | the memory of exact strings of the trained unit |

The same four presentations after a cold reload of the state from the disk gave the same answers byte for byte. The fingerprint of the learned content after the reload matched the fingerprint before the saving in both arms: `1315d9d6…91aa` for arm A and `d600a803…9dd9` for arm B.

Who wrote the memory last:

* arm A: the checked correction (the number of the example is P67-t02), position 2 of 3, it wrote the translation «проверь файл» ("check the file");
* arm B: the outdated lesson (the number of the example is P67-t01), position 2 of 3, it wrote the translation «удали файл» ("delete the file").

### The cost of a real training transition

All three lessons of an arm plus the exam plus the reload:

| Indicator | A | B | B − A |
|---|---:|---:|---:|
| time of the training of three lessons, milliseconds | 373.258 | 91.659 | −281.599 |
| time of the exam of two requests, milliseconds | 0.125 | 0.094 | −0.031 |
| time of the whole arm, milliseconds | 487.732 | 128.287 | −359.445 |
| processor time of the whole arm, milliseconds | 93.750 | 15.625 | −78.125 |
| bytes allocated per arm | 604 432 | 598 392 | −6 040 |
| held in the managed memory after the arm, bytes | 1 289 528 | 1 296 480 | +6 952 |
| working set of the process after the arm, bytes | 44 965 888 | 44 720 128 | −245 760 |

In separate lines for the process as a whole:

| Indicator of the process | Value |
|---|---:|
| peak of the working set of the process, bytes | 45 371 392 |
| peak of the paged memory of the process, bytes | 16 539 648 |
| processor time of the whole process, milliseconds | 984.375 |

The limit of the resolution of the instrument. The processor time on this system goes in steps that are multiples of 15.625 milliseconds: 93.750 is six steps of the counter, 15.625 is one step. Therefore the difference of the processor time between the arms must not be read as an exact quantity, only as "one arm is noticeably cheaper than the other". Arm A is executed first, therefore part of the difference in time and memory is explained by the warm-up of the runtime and by the first compilation of the code. There is no separate control of the warm-up in the budget, **the reason of the difference in the resources is not established** and it is not declared to be the warm-up either.

### The layers of the model and the levels of units and flows

| Characteristic | Value |
|---|---|
| layers of the model in all | not applicable: there is no neural network in this mechanism |
| trainable layers of the model | not applicable: what is trained is the discrete memory of a unit and not weights |
| neural updates | 0, and this is not a sign of an absence of training: the memory and the rules of the unit are trained |
| levels of units and flows passed | 4 |
| which levels exactly | level 5 is the trainable translation machine; level 4 is the orchestrator; level 3 is the routing flow of the direction; level 2 is the units of the tokenizer, of the executor and of the quality verifier |
| a change of the levels between the arms | the levels did not change: only the order of the lessons changed |
| the effort of preparing the state | no preparation was needed: both arms learn from zero from an empty memory, no saved state was used for the start |

### The checks and the edges that passed

| Check | Result |
|---|---|
| the content of the lessons in the arms is the same (the fingerprint of the set without regard to the order) | passed: `11cd95ac…1b55` in both arms |
| the starting memory of the arms is the same and empty | passed: `6fea8515…d989` in both arms, 0 pairs |
| the control lesson on another string is preserved in arm A | passed: «открой файл» ("open the file") matched the reference |
| the control lesson on another string is preserved in arm B | passed: «открой файл» ("open the file") matched the reference, that is, the overwriting touched only the disputed string |
| the cold reload preserved the learned memory, arm A | passed: the fingerprint of the content matched |
| the cold reload preserved the learned memory, arm B | passed: the fingerprint of the content matched |
| the answer came from the trained memory and not from the fallback path | passed: the name of the path is `executor-en_ru-exact-source` after the training against `bootstrap-en_ru` before the training |

## The gains and the deteriorations

The measured useful gain, arm A: the correct answers of the exam became 2 of 2 against 0 of 2 before the training. The correction that was presented last really corrected the answer of the ordinary path: this is a **positive result of the memory** and not a defect. The card directly forbids declaring "the last writer wins" a defect automatically, and the measurement confirms this: when the right lesson writes last, the product answers right.

The measured deterioration, arm B: 1 correct answer of 2 against 2 of 2 in arm A. The skill already acquired after the first lesson (after lesson 1 arm B answered correctly) was lost after the second lesson. This is a validly measured regression and not a malfunction: the training took place, the memory changed, and it changed for the worse, because the outdated lesson came last.

The deterioration that is common for both arms and does not depend on the order: **two different lessons on one source string leave one record in the memory of exact strings and not two**. The lesson that lost disappears from this memory without a trace: neither a mark, nor a history, nor a sign of a conflict. From outside it is impossible to tell "this string was learned once" from "there was a dispute of two lessons on this string, and one lost".

The deterioration in confidence: the wrong outdated translation in arm B is given out with the confidence 0.9900, exactly the same as the right translation in arm A. The quality verifier did not object, because in this experiment nothing was trained in it and it has no rules. That is, by itself the indicator of confidence on this path **does not tell a fresh checked translation from an overwritten outdated one**.

The expenses. Arm B is cheaper than arm A in time (128.287 against 487.732 milliseconds) and in processor time (15.625 against 93.750 milliseconds), in allocated bytes it is practically the same (598 392 against 604 432: the difference is 6 040 bytes, approximately one percent). This is an observation and not a gain of the factor: arm A went first and paid for the warm-up. This difference must not be passed off as a physical speed-up from the order of the lessons.

An expectation is not a result: both arms are actually performed, the numbers above are obtained from the saved raw files and not derived from the code.

## The limit of the conclusion and the candidate of a change

What the measurement proves. For the memory of exact source strings of the trainable executor unit of the direction English -> Russian the order in which two lessons with different numbers of the examples and one source string are presented **completely determines** the final answer of the ordinary path: the record made last wins. There is no check of the identity of a lesson by the number of the example on this path; the number of the example affects only the log of identities and affects neither the record nor the output. The memory survives the saving to the disk and a cold reload without changes.

What the measurement did not measure and does not prove:

* **generalisation**. The correct answer comes from a match of the whole source string. This is a learned memory of the unit, but it is not generalisation: this experiment checked nothing on a paraphrased or new string. The signature of all three lessons turned out to be the same and to carry little information (`SVO`), therefore this signature could not have told the strings apart;
* **the quality of the translation in general**. The exam is two strings, both from the lessons. This is a check of the memory and not of a skill of translating;
* **the path of the nearest neighbours**. It was not reached even once: the memory of exact strings fired first in all 12 accesses after the training. The behaviour of the search of neighbours is **not measured** in this experiment;
* **the edge with the same number of the example**. It was not launched, the budget of six lessons was not exceeded. The reading of the code says that there will be no screening out before the store: the native method of training a structural batch calls the training on an example unconditionally for every row that is not held out (the file `27.TranslationDomain/TranslationMachine.cs`, lines 107–122), while a repeat is checked only before a row is added to the log of identities (lines 114–121) and not before the training. This is **a reading of the code and not a measurement**;
* **telling the producers of a lesson apart** (the corpus, the batch, the supplement). It was not measured, see the section about the budget;
* **the reason of the difference in the resources** between the arms. It is not established, there was no control of the warm-up.

A separate observation that is important for a future decision but is **not measured in this experiment**. In one and the same unit live two memories with **opposite** rules of resolving a conflict for one and the same pair of lessons:

* the memory of exact source strings is an ordinary assignment by key, the **last** record wins (the file `27.TranslationDomain/TranslationTrainedUnits.cs`, line 415);
* the store of nearest neighbours only adds to the end of a list (the file `27.TranslationDomain/TranslationUnitContracts.cs`, line 216), while the output takes the first suitable pairs from the list in the order of insertion (lines 274–292 of the same file). So the **first** record wins there.

The saved states confirm this directly: in arm A the list of neighbours by the signature `SVO` begins with «удали файл» ("delete the file"), and in arm B with «проверь файл» ("check the file"), that is, the order of the list is the reverse of the priority of the memory of exact strings. If the answer had gone by the path of the neighbours, arm A would have answered with the outdated translation and arm B with the right one. This is a prediction from the code and from the order in the saved state; **in this experiment the path of the neighbours was not executed, and this is not confirmed by a measurement**.

The exact source method and the proposed candidate for a change are recorded in a separate file next to this one: `кандидат-переноса.md` (the candidate of the transfer) in this same directory of results.

Why the candidate is recorded in a separate file and not in the common register of changes. The file `docs/plans/replanning-possible-diffs/required-changes.md` right now contains uncommitted work of a parallel session, and a record there would have published somebody else's unfinished work. This is a recorded documentation debt and not a skipped step: the candidate is saved in full, with references to the lines of the code and to the raw files, and can be moved into the common register by the parent after a check.

The main code is not changed automatically. The product sources, the product tests, the past results and the card of the experiment were not changed by this experiment; no Git commands were executed; no new launches were made for the sake of writing the report.
