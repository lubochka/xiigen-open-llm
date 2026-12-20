# P51-PRIMARY-01: the topic of a request in the address of a learned exact answer of the translator

The domain: translation, the choice of the meaning of an ambiguous word by the topic of the request (the word `bank`, «банк» (a bank for money) or «берег» (a shore)). The executor: Claude Opus 5 (`claude-opus-5`), the mode of the current session by default, without a reassignment.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the executor of the direction "English → Russian" (`executor-en_ru`, the class `ExecutorUnit`), its exact memory `_exactSourceMap`; the raw data before/after are `before.json` (the fields `native_exact_map`, `copy_b_state`) and `after.json` (the fields `native_exact_map_after`, `copy_b_state_after`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC by the share of right answers on the assigned panel of four rows and by the reading of the exact component of the memory; the conclusion does not extend beyond this panel and this domain.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P51-translation-context.md`, the block `P51-PRIMARY-01`, lines 1–33; the contract of execution `experimets/34-P-experiment-execution-contract.md`; the common set `experimets/35-P-fixture-packs.md`, the section "Translation DTO"; the raw files `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`; the journals of the run `experiments-v2/_runners/P51-TRANSLATION-CONTEXT-attempt-0001` (the build, the output, the return code 0, the head of the branch). The records into the memory that were performed are stated separately from the errors; what was not measured is marked with the words "not measured".

## What was changed

One factor: **the address of a cell of the exact memory of the translator**.

Arm A is the product code without a single edit. A lesson is written into
`27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TrainOnExample`
(line 413): `_exactSourceMap[NormalizeMapKey(input.SourceText)] = chosen.Text`.
The same address is read by `ExecutorUnit.Execute` (lines 266–268). The topic of the request
(`TopicDomain`) reaches the executor, it is passed by
`TranslationDirectionAdapters.cs`, line 125, but it does not enter the address and is not used in `Execute`
at all. The whole training chain of arm A is a product one:
`TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample` →
changed state → ordinary consumer `GetOrchestratorAsync` → `RunAsync`.

Arm B is a narrow copy of the same executor inside the host of the experiment
(`experiments-v2/RP01-MICRO/P5101/Program.cs`, the class `ExperimentalExecutorUnit`).
It is copied literally; exactly three places are changed, marked in the code with the words
«ФАКТОР A/B» (THE FACTOR A/B): the key at the record of a lesson, the key at the reading and an explicit refusal "there is no match
by the topic" on the exact path. The new key is `тема + U+0001 + нормализованный источник` (the topic + U+0001 + the normalised source).
The paths of phrases, words, nearest neighbours, the reordering of words and the admission of a target by the direction
are not touched. The copy is put into the real route flow `TranslationRoutingFlow`
next to the real parser of words `SemanticTokenizerUnit` and the real checker
`QualityVerifierUnit`.

Beyond the budget **a control of the fidelity of the copy** was carried out: the same copy with the factor
switched off. Without it the difference A/B must not be attributed to one factor, because arm B
is executed on a copy. The result is `ИДЕНТИЧНО` (identical): all four answers, all four names
of the path of the answer and the size of the exact memory matched the product arm A, discrepancies 0.

## What it was checked on

The direction "English → Russian". The lessons (source, topic, translation), each one
is presented once in this order: (`bank`, finance, «банк» (a bank)), (`bank`, river, «берег» (a shore)),
(`file`, general, «файл» (a file)). The form of a lesson is exactly the common set 35: the input
`ExecutorInput(source,"en",topic)`, the right output `ExecutorOutput(target, 0.95, null, null)`,
the rejected one `[WRONG: missing translation]`, the signature = `Tokenize(source,"en").Signature`,
the source of the rows `p51-simulation-v1`, there are no held-out rows.

The examination is four rows: the same three plus (`bank`, unknown), where an honest refusal is considered
the right behaviour, and any concrete translation is counted as a false acceptance.

The initial state: there is no trained unit. In the product machine before the training the exact
memory is empty (0 records, the note `NO_TRAINED_UNIT`), both copies have all four
dictionaries and the memory of neighbours empty.

The budget. Planned: 6 lessons (2 trainings of 3 each); 18 accesses to the ordinary
consumer (4 cold + 4 A + 4 B + 3 controls each on the training rows per arm);
8 readings of the exact component (4 per arm). Actually spent exactly as
many: 6 / 18 / 8. The field `actual_total` in `metrics.json` equals 32, because it adds up
the lessons with the accesses; "26 in all" of the passport adds up only the accesses and the readings
(18 + 8), and this number matched exactly.

Beyond the budget, declared separately (the fields `over_budget_*` in `metrics.json`):
9 lessons, 16 accesses, 12 readings of the component. There are two reasons: (1) the control of the fidelity
of the copy: 3 lessons, 8 accesses, 4 readings; (2) a check of the sensitivity to a mutation,
directly prescribed by the work order of the executor: 6 lessons, 8 accesses, 8 readings.

## What came out

The limit of the strategy "always answer one and the same" on the examination panel is **1 right
answer of 4** (0.25); the best constant strategy here is "always refuse". On the three
training rows the limit of a constant answer is 1 of 3. A result equal to this limit
or lower is not a skill.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers of the ordinary consumer, examination of 4 rows | 1 | 2 | 1 | 4 | B is above A by 2 rows and above the limit of a constant answer by 3 |
| Share of right ones in the same place | 0.25 | 0.50 | 0.25 | 1.00 | the limit of a constant answer 0.25 |
| False acceptances (answered where a refusal is needed) | 0 | 1 | 0 | 0 | A began to answer confidently to an unfamiliar topic |
| Wrong answers | 0 | 1 | 0 | 0 | A confuses the financial meaning with the river one |
| Right on the training rows, of 3 | not measured | 2 | not measured | 3 | A does not remember its first lesson |
| Right readings of the exact component, of 4 | 0 (there are no records) | 2 | 0 (there are no records) | 4 | a separate level of the check, not a result of the whole flow |
| Different keys in the exact memory after 3 lessons | 0 | 2 | 0 | 3 | in A one lesson is overwritten |
| Records into the memory assigned / performed | — | 3 / 3 | — | 3 / 3 | the training took place in both arms |

Row by row all the actual answers and references:

| Row | Request, topic | Reference | Arm A: answer (path) | Arm B: answer (path) |
|---|---|---|---|---|
| E1 | bank, finance | «банк» (a bank) | «берег» (a shore) (`executor-en_ru-exact-source`): WRONG | «банк» (`executor-en_ru-exact-source`): right |
| E2 | bank, river | «берег» (a shore) | «берег» (`executor-en_ru-exact-source`): right | «берег» (`executor-en_ru-exact-source`): right |
| E3 | file, general | «файл» (a file) | «файл» (`executor-en_ru-exact-source`): right | «файл» (`executor-en_ru-exact-source`): right |
| E4 | bank, unknown | a refusal | «берег» (a shore) (`executor-en_ru-exact-source`): A FALSE ACCEPTANCE | `[EN_RU:BOOTSTRAP] bank` (`bootstrap-en_ru`): right |

The reading of the exact component of the memory (a separate level, not the whole flow):

| Row | Arm A: key → outcome | Arm B: key → outcome |
|---|---|---|
| E1 | `bank` → THERE IS «берег» (a shore) | `finance␁bank` → THERE IS «банк» (a bank) |
| E2 | `bank` → THERE IS «берег» (a shore) | `river␁bank` → THERE IS «берег» (a shore) |
| E3 | `file` → THERE IS «файл» (a file) | `general␁file` → THERE IS «файл» (a file) |
| E4 | `bank` → THERE IS «берег» (a shore) | `unknown␁bank` → THERE IS NO MATCH BY THE TOPIC |

The content of the exact memory after the training. Arm A: `bank → берег` (a shore), `file → файл` (a file):
only two records for three lessons, the first lesson is overwritten by the second, the number of overwritten keys is 1.
Arm B: `finance␁bank → банк` (a bank), `river␁bank → берег` (a shore), `general␁file → файл` (a file): three
records for three lessons, 0 overwritten. The obligatory observation of the passport is fulfilled: both topics
of the word `bank` in arm B are read separately.

The refusals are counted by kinds separately from the errors. "There is no record": 0 in both arms after
the training, 4 of 4 in the cold state. "There is no match by the topic": 1 in arm B, 0 in
arm A (there is no such outcome in A). "Outside the dictionary" (a blank of the kind
`[EN_RU:BOOTSTRAP] …` instead of a translation): 4 in the cold state, 1 in arm B, 0 in
arm A.

**The obligatory observation `file → файл`** (a file) passed in both arms, as the passport requires:
the addition of the topic to the address did not break an unambiguous word.

**The sensitivity to a mutation.** The labels of the topics of the two `bank` lessons are swapped
(the financial topic is given «берег» (a shore), the river one «банк» (a bank)), everything else was not changed, both arms
are trained anew from an empty state. The metric of arm B fell from 4 of 4 to **2 of 4** by
the answers and from 4 of 4 to **2 of 4** by the reading of the component. A concrete counterexample:
the row E1 (`bank`, finance) gives «банк» (a bank) in the sound run, and on the swapped lessons
gives «берег» (a shore): the answer followed the label and not the word. The metric of arm A remained
2 of 4, and this is expected: its address does not contain the topic, therefore a permutation of the topics is not
observable for it; inside this figure the answers did change (E1 became right, E2 wrong),
that is, A reacts to the content of the lessons but not to the topic. So the metric measures exactly
the addressing by the topic and not something extraneous.

The cost of the training transition. Arm A: 60.7 ms and 290 856 bytes allocated for three lessons.
Arm B: 12.7 ms and 275 208 bytes. B − A: −48.0 ms and −15 648 bytes. The numbers are not comparable
as "a speed-up": arm A goes through the full product machine with its parsing of a batch and
measurement of the accuracy, arm B through the same distribution of lessons without the machine, and the first call in A
bears the warm-up. The held memory of the heap after arm A is 670 472 bytes, after arm B
833 168. The peak of the working set of the process is 45 723 648 bytes, common for the whole run, it is not
divided by arms. The total time of the run is 2 382.9 ms. The processor time by arms is not measured.
The layers of a model are not applicable: a discrete memory of the unit is trained, there are no neural layers.
The levels of the hierarchy: a unit (the level `ILogicalUnit`, the class `ExecutorUnit`) and a flow
(`TranslationRoutingFlow`); an orchestrator is involved in arm A, in arm B the same
flow is called directly. The side records of a lesson into the memory of neighbours are 9 pairs for three lessons (three keys
per lesson), they are the same in both arms and not touched by the factor.

## The gains and the deteriorations

The gain. Arm B acquired 3 rows of 4 (E1, E2, E3: from the blank `[EN_RU:BOOTSTRAP] …`
to a right translation) and did not lose a single one. Arm A acquired 2 rows (E2, E3) and
**lost 1**: on the row E4 the cold state honestly did not answer, and after the training it began
to give out «берег» (a shore) confidently to an unfamiliar topic. This is a deterioration on the axis of the honesty of a refusal,
which the count of "right answers" alone would hide: in A the number of right ones grew from 1 to 2,
and at the same time a false acceptance appeared.

The second gain, visible only in the state: at three assigned and three performed
records arm A kept only 2 different keys. This is not an error of saving but a direct
consequence of the form of the address, and it is measured by a number and not supposed.

No deteriorations of arm B are discovered on this panel. This does not mean that there are none: the panel
consists of four rows and one pair of meanings of one word.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set of three lessons and a panel of four
rows the inclusion of the topic into the address of the exact memory of the executor of the translation gives a measured gain:
4 right answers against 2 of the product code with a limit of a constant answer of 1; 0 false
acceptances against 1; 3 different keys of the memory against 2 at three lessons; a separate honest
outcome "there is no match by the topic" instead of an arbitrary choice. The training really
took place: before the training there is no trained unit, after it there is, the fingerprint of the state of the copy
changed, 3 records assigned and 3 performed in both arms. The effect is attributed
to one factor, because the copy with the factor switched off matched the product arm
in all four answers and in the size of the memory.

**What the measurement does not prove.**
First, the honest refusal of arm B on the row E4 is seen at the level of the exact component;
at the level of the whole flow the answer "`[EN_RU:BOOTSTRAP] bank`" came out not only thanks to
the factor but because the existing protection of the path of nearest neighbours for the direction
"English → Russian" requires at least two common meaningful words, and there is one word in the
request. On a long source of many words the path of neighbours could give out an arbitrary one
of the two learned translations, and this experiment did not check such a case.
Second, the experiment does not check the recognition of a topic from an arbitrary text: the topic comes
as a ready field of the request. This is an addressing by a topic and not an understanding of a topic.
Third, the panel is small (4 rows, one ambiguous word, one pair of meanings, one
direction), therefore this is about a local measured success with limits and not about
a general quality of the translation.
Fourth, the difference in time and allocations between the arms is not a proved
speed-up: the arms pass a different number of product layers, there was no separate control
of the warm-up; the reason of the difference is not established.
Fifth, the behaviour at a transfer of the state through an export and a load was not checked:
the new key is longer and contains the separator `U+0001`, the compatibility of old snapshots is
a separate question.

**The exact source method and the proposed transfer** (the decision belongs to Luba; the main code
does not change automatically).

The file `27.TranslationDomain/TranslationTrainedUnits.cs`, the class `ExecutorUnit`:

1. To move the field `_exactSourceMap` (line 251) to the compound key
   "normalised topic + normalised source".
2. In `TrainOnExample` (lines 413–415) to assemble the key from `input.TopicDomain` and
   `NormalizeMapKey(input.SourceText)`; in parallel to keep a set of known
   normalised sources.
3. In `Execute` (lines 266–268) to read by the same compound key; at a miss,
   when the source is known to the memory under another topic, the exact path does not answer and
   passes the control further, having recorded the outcome "there is no match by the topic" in the name of the path
   of the answer (`AdapterId`) or in the diagnostics, so that the reserve path is visible and not hidden.
4. As a separate task, the compatibility with already saved snapshots
   (`ExecutorUnitCheckpoint.ExactSourceMap`): old records without a topic must either be
   read as the topic `general` or be marked with a version of the scheme. This experiment did not make such
   a check.
5. As a separate task, the same protection on the path of nearest neighbours: now an honest
   refusal on an unfamiliar topic rests not on the factor but on the threshold of common words.

No new starts were made for the sake of composing the report.
