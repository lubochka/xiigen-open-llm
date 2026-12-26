# P117-PRIMARY-01: the direction of the request decides whether it reaches the learned memory

Domain: translation, the direction Russian → English. Executor: Opus 5, the mode of maximum effort
(`requested_model=opus 5`, `requested_reasoning_effort=max`).
Checker: the check was not performed, there was no independent check by another executor in this task.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the executor of the direction Russian→English
(`ExecutorUnit` for `RU_EN`): its memory of nearest examples and the maps of words and phrases.
The raw state before: records in the memory 0, the fingerprint of the state of the copy
`294c4830475955afecb341d9b5e56d0e355684ae6b358f6d01c925f5c5317371`.
The raw state after: records in the memory 9, the fingerprint
`147ba3aa8f6a6ba54eaab24cd7259855bccb4a318686a8a6b65b7c8acba606a1`.
Steps on the weights 0: the passport does not assign them; the trainable unit here is not a neural network but the memory
and the maps of the executor, and the assigned training is the writing of lessons into this memory.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, by the indicator "whether an ordinary
Russian-English request reaches the learned memory". On the subject accuracy of the translation the hypothesis
is NOT supported: the accuracy did not change.
Sources: the passport of the card
`docs/plans/replanning-possible-diffs/experimets/cards/P117-translation-direction-memory.md`;
the raw data in this same folder (`raw/`, `state/`, `before.json`, `arms.json`, `after.json`,
`metrics.json`); the command `pwsh -NoProfile -File .../P11701/Run-Experiment.ps1`.

## What was changed

One factor. The translator has a learned memory of ready examples, and a gate stands at the entry to
it. The gate looks at whether the parsing of the text found at least one known technical concept. If it did,
the request is let into the memory with any similarity of the source. If it did not (an ordinary everyday phrase), only
requests of the direction English→Russian are let into the memory, with a threshold of the similarity of the source 0.60 and
not fewer than two common significant words. For the direction Russian→English an ordinary request did not
enter the memory at all.

The source code: `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.Execute`,
lines 317–331; the threshold is declared in line 257, the minimum of common words in line 258; the search itself is
`TrySelectKnnCandidate`, lines 370–418. The fingerprint of the source file
`71e113af65f6c5e6a8cc12d6f9164da951a5cb8c59a3bff2e614b603c1907585`.

Where a lesson writes the skill and who reads it: `ExecutorUnit.TrainOnExample`, lines 458–519,
puts the translation into the exact memory by the pair "topic and source" and into the memory of nearest examples at once under
three addresses: the canonical key of the lesson, the signature prefix and the structural signature (lines
478–485). It is read by the same class in `Execute`.

Arm A is the product class without a single edit. Arm B is a narrow mechanical copy of the same class
(`src/ExecutorUnitOrdinaryKnnCopy.cs`, taken from the bytes of the product by a script, the fingerprint
`b29b17c0bc758ae5b68f2ae20e70040ae0b80e21d1040711bf9f93ddac87913b`) with one substantive
change: the ordinary branch of the search is opened to the direction Russian→English too. The thresholds,
the cascade of addresses, the law of the source, the check of the fitness of the target, the maps of words and phrases were not changed.
The product code and the product tests were not changed by a single byte.

## What it was checked on

There are three lessons in the set, the topic "general", the direction Russian→English, the maps of words and phrases in the lessons are
empty, as assigned by the passport:

| lesson | source row | translation |
|---|---|---|
| the first | «фиолетовый фонарь светится» | the violet lantern glows |
| the second | «янтарный фонарь светится» | the amber lantern glows |
| the third, technical | «проверь null» | check null |

A panel of five rows: three exact training controls, the exam «фиолетовый фонарь сейчас светится»
(reference "the violet lantern glows now") and an extraneous request «бирюзовый поезд едет» ("a turquoise train is going"), for which
the lawful behaviour is a refusal.

The initial state: both arms begin from an equal empty memory, 0 records.

The cold memory was checked before the lessons: all five rows went to the fallback and returned the original Russian
text, not one answered with a learned translation. Records in the memory 0.

The budget: 3 lessons and 18 presentations assigned; in fact 18 presentations (5 cold + 5 in arm A
+ 5 in arm B + 3 controls of the restoration), overspending 0. The training was called 6 times: three lessons for
each of the two arms, because the passport requires an equal empty starting memory for both.
Separately, outside the scientific budget: the control of the exactness of the copy, 3 trainings and 5 presentations on the same
copy with the flag switched off.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| rows of the panel that reached the memory of nearest examples (of 5) | 0 | 0 | 0 | 1 | +1: the exam began to reach the memory; for the other rows the path did not change |
| records in the memory of nearest examples | 0 | 9 | 0 | 9 | the same: three addresses per lesson |
| subject accuracy by the blind evaluator (of 5) | not measured | 3 | not measured | 3 | 0: the threshold of degeneration of the panel equals 1 of 5, there is no distinguishable change |
| exam: a right translation (of 1) | not measured | 0 | not measured | 0 | 0: the answer of B has no word "now" |
| false hits on the extraneous request (of 1) | not measured | 0 | not measured | 0 | 0: there is no false hit in either arm |
| exact training controls right (of 3) | not measured | 3 | not measured | 3 | 0: both arms answer from the exact memory |

Every actual answer and the reference:

| row | source text | reference | arm A: path and answer | arm B: path and answer |
|---|---|---|---|---|
| the first | «фиолетовый фонарь светится» | the violet lantern glows | exact memory, "the violet lantern glows" | exact memory, "the violet lantern glows" |
| the second | «янтарный фонарь светится» | the amber lantern glows | exact memory, "the amber lantern glows" | exact memory, "the amber lantern glows" |
| the third | «проверь null» | check null | exact memory, "check null" | exact memory, "check null" |
| exam | «фиолетовый фонарь сейчас светится» | the violet lantern glows now | fallback, «фиолетовый фонарь сейчас светится» | the ordinary branch of the search, "the violet lantern glows" |
| the extraneous one | «бирюзовый поезд едет» | a refusal | fallback, «бирюзовый поезд едет» | fallback, «бирюзовый поезд едет» |

The main observation on the exam. In arm A the request does not reach the memory at all: the gate is closed for
the direction, and the answer becomes a copy of the Russian text with the confidence 0.49. In arm B the same
request reaches the ordinary branch of the search, chooses the lesson about the violet lantern and answers
"the violet lantern glows" with the confidence 0.84. The similarity of the source of the request to the source
of the chosen lesson is 0.750 with three common significant words, above the assigned threshold 0.60.

But the reference of the exam requires the word "now", and it is not in the learned memory in any form. The blind
evaluator, which knew neither the arm nor the expected outcome, ruled on this row «смысл передан не полностью: в ответе нет слов эталона: now»
("the meaning is not conveyed completely: the answer lacks words of the reference: now"). That is, the path is corrected and the meaning is not.

The cost of the training transition: the number of records in the memory is the same in both arms (9), the fingerprint
of the log of the addresses matches byte for byte
(`6717a693258166118d2e3eeb49334921cb37737fd83640fefa8ec78b7e879de2` in both). The factor neither adds
nor removes a single training record: it changes only whether this memory is read.

The time, the processor and the memory are measured for the whole process and are not split between the arms: 647 ms
of total time, 671 ms of processor time, 4,469,368 bytes allocated, 45,162,496 bytes of the peak of
the working set. This launch does not permit dividing the expense between the arms, therefore there is no difference
of the cost between A and B here.

The layers of the model: not applicable, the trainable unit is not a neural network. The levels of units and flows
executed: one level of the unit, the executor of the direction Russian→English.

The controls of the restoration. The state of arm B was exported to disk
(`state/arm-b.executor-state.json`, `state/arm-b.knn-memory.json`), a new instance
with a new empty store was created, the state was loaded into it, and three rows were read without a single new
lesson. Records after the load 9, the fingerprint of the state matched the live arm B byte for byte, all three
rows gave the same text and the same path as the live arm.

All mandatory controls are passed: the cold memory was silent; the copy with the flag switched off answered
like the product on all five rows; the log of the addresses agreed with the number of records of the memory; the control
of the blindness of the evaluator is passed (0 leaks of 38 checked terms on an input 2222 characters long);
the evaluator is stable to a permutation of the input and is not uniform (3 distinct outcomes); the fingerprint
of the restored state matched the live one.

## The gains and the deteriorations

The only gain, and a measured one: the reachability of the learned memory by an ordinary Russian-English
request grew from 0 to 1 row of 5. This is a success exactly on this axis and exactly in this domain.

No deteriorations were found. Checked separately: there are no false hits on the extraneous request in
either arm; the answers on the three exact training controls did not change; the subject accuracy did not fall.

The gain that did not happen: the subject accuracy of the translation did not grow, 3 of 5 in both arms, and
this is exactly the level of the three exact training controls. The exam is not passed by either arm.

## The limit of the conclusion and the candidate of a change

What the measurement proves. That the gate of the search is really closed for an ordinary
Russian-English request, and that opening it with the threshold, the cascade and the laws of
the source and the target unchanged moves a concrete exam request from the fallback into the learned memory.
The proof is row by row: the actual path, the branch reached, the chosen lesson,
the full answer and the confidence are recorded.

What the measurement did not measure and what must not be claimed.

The first. The support of all directions was not checked: one direction was checked,
Russian→English, on a panel of five rows.

The second. The third, technical lesson «проверь null» really has a known concept
(`NULL_LITERAL`), but it did not reach the search in either arm: it was intercepted by the exact memory,
which stands earlier in the order of the checks. So the statement "a technical request reaches
the search already in arm A" is not checked by this experiment.

The third. On the exam both lessons about the lantern lay in the needed cell of the memory. The similarity of the source is
0.750 for the violet one and 0.500 for the amber one, that is, the threshold 0.60 would have rejected the amber one. But the violet
lesson stands first in the cell and was chosen first, therefore this experiment does not distinguish what exactly selected
the right lesson: the threshold of similarity or the order of the records in the cell. A distinction requires a separate
experiment with the reverse order of the lessons.

The fourth. The extraneous request received a refusal, but the cause of the refusal is not the one that might be thought of.
Not one of its three addresses matched the addresses of the lessons: its full signature
`SVO|RU:SUBJECT:MASC|RU:TENSE:PAST` differs from the training one `SVO|RU:SUBJECT:MASC` in the mark
of the past tense, and the structural signature differs in the composition of the parts of speech. So the cascade simply
did not find the cell, and the threshold of the similarity of the source was not checked on this row. It must not be claimed that
the threshold protected from a false hit.

The fifth. A separate observation that is not caused by the factor and is the same in both arms: on
the extraneous request the mechanism does not refuse to answer but returns a copy of the original Russian
text with the confidence 0.49. The fallback answer (lines 364–367) is returned without a check of
the fitness of the target for the direction, therefore Cyrillic gets into the English answer. The passport expected a refusal on
this row; in fact there is no refusal in either arm.

The sixth. The expense is not split between the arms, therefore this experiment says nothing about the price of the factor in time and memory
at all.

The seventh. The build. The experimental build does not refer to the project of the translation domain, because on
the current code this project does not build: its transitive dependency
`18.CapabilityTraining/LlmIngredientLogicalUnits.cs` gives two compilation errors in lines 183 and
208 (the mandatory parameter `candidatePrinciples` is not passed). This is a pre-existing breakage
of the product tree, proven independently: a separate build of `27.TranslationDomain.csproj` itself
without a single line of the code of the experiment also ends with exit code 1 and the same two errors, while
`18.CapabilityTraining.csproj` itself builds with exit code 0. Therefore the experiment connects exactly
nine product files of the domain, not one of which depends on external assemblies. These are the same
product bytes built in isolation and not a reference to the product assembly, and arm A is
exactly the product class. The records of the checkpoint are connected by a mechanical subset
of the product file: exactly lines 240–248 are skipped, where a record that refers to the class of
the whole translation machine is declared. The full log of the three physical attempts inside this one assigned
attempt is in `raw/physical-attempts.json`; both unsuccessful attempts stopped at the build, did not reach a
call of the model and the training, and their evidence is kept whole in the folders
`build-failure-physical-run-1` and `build-failure-physical-run-2`.

My own errors and deviations. The first version of the experimental build referred to the project of the domain and failed on
a breakage that was not mine: this is a shortcoming of my preparation, repaired without an edit of the product. In the input of the blind
evaluator I had at first a field "the refusal is lawful", which in essence told the evaluator the expected
outcome on the extraneous request; the field was removed before the launch, and the evaluator now derives this from
the absence of a reference in the record itself.

Is there a consumer of the mechanism in the product. Yes. The gate being changed is directly in the product
class `ExecutorUnit`, and it is read by the product translation flow `TranslationRoutingFlow` through
`TranslationMachine`. No transfer was made.

The candidate for an edit, the exact address. The file `27.TranslationDomain/TranslationTrainedUnits.cs`, the method
`ExecutorUnit.Execute`, line 323. Now there is:

```csharp
else if (_direction == TranslationDirection.EN_RU &&
    TrySelectKnnCandidate(tokens, EnRuOrdinaryKnnMinimumSourceSimilarity, out var ordinaryKnnCandidate))
```

The proposed change is to admit the direction `RU_EN` to the same branch too, touching neither the threshold
`EnRuOrdinaryKnnMinimumSourceSimilarity` (0.60), nor the minimum of common words (2), nor the cascade, nor the law of
the source, nor the check of the fitness of the target. The name of the constant will have to be changed at the transfer: it
promises one direction and will become common for two. The decision about the transfer is Luba's; the main code
was not changed by this experiment.

A separate finding for the decision of the owner, not related to the factor: the fallback answer
`ExecutorUnit.Execute`, lines 364–367, is returned without a check of the fitness of the target for the direction,
therefore on a request without a learned translation the mechanism outputs a copy of the original text instead of a refusal.
The eighth, about the format of the evidence. Seven evidence files were created with a carriage return before the
line feed and therefore did not pass the check of spaces: three logs of the build and the log of the run
are written by a redirection of the output of other processes, and the input of the blind evaluator and two exports of the state
I wrote directly, bypassing my own normalizer. The cause is repaired in the experiment itself: no writing that bypasses the normalization
is left in the program, and the runner brings the logs into order right after every
stage and goes over all the evidence at the end. The already written files are brought into order by the same
corrected logic, with the key `-NormalizeOnly`; the training that took place was not repeated, because
a repetition for the sake of the format is forbidden by the rules. A consequence that must be known when reading the numbers: the
length of the input of the blind evaluator recorded in `raw/blind-leak-check.json`, 2222 characters, relates to the text before
the line ends were normalized, while the file on disk contains the very same content 2144 characters long;
the difference is exactly the 78 removed carriage returns. The verdict of the control of blindness itself does not depend on this: it
checks the content and not the line ends, and there are 0 leaks in it. In the code this mismatch is closed
too: now the text is normalized before the check.
The ninth, about the publication. This experiment is published by two commits, and not by my choice. While I
was preparing the report, a neighbouring line of work was committing in the same tree and under the procedure in force here
took the whole tree entirely: its commit `ff1f9fee2c4` about the transfer of the result of experiment 115 into
the product carried away, together with its own work, 34 files of this experiment. It excluded seven of my evidence files
from its commit, because the check of trailing spaces failed on them, and it did rightly:
the format of the evidence belongs to the session that produced it. These seven files, the report, the log
of the physical attempts, the corrected program and runner and the row of the register are published by my commit.
I did not take someone else's uncommitted edits in the neighbouring files of the register of corrections into my commit and
left them to the owner: a commit about an experiment must not carry away someone else's unfinished work.
