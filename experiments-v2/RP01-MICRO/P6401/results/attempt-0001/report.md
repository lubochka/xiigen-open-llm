# P64-PRIMARY-01: a check of the fitness of a translation inside a level of the memory returned the correct answer where the product order silently refused

Domain: Translation (the profile of the check D04, English → Russian). Executor: Opus 5 (`claude-opus-5`), the default mode of the session without an override; the level of reasoning effort is not disclosed by the platform.
Checker: the check was not performed (an independent sequential checker did not read this report).
execution_status: COMPLETED (the build 0 errors and 0 warnings, the working process ended with code 0, all the self-checks are passed: `status.json`, the field `self_check_failures` is empty).
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the translator unit of the direction English→Russian (`ExecutorUnit`, the identifier of the unit `executor-en_ru`) and its memory of learned pairs (`TranslationKnnStore`). The raw "before": `before.json`: 0 pairs in the memory, the fingerprint of the learned state `21670f585ac5331e…`, an ordinary pass answers `[EN_RU:BOOTSTRAP] check ledger` and `[EN_RU:BOOTSTRAP] open file`, 0 correct translations of 2, 0 component answers of 4. The raw "after": `after.json`: 12 pairs in the memory, the fingerprint `714809c841cc2ad4…`, 4 rows trained, the promoted unit `executor-en_ru`, an ordinary pass gives 2 correct translations of 2. This is not 0 → 0.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for a component reading of the trained memory by the assigned controlled keys. For an ordinary pass the hypothesis is not checked at all: the cascade was not reached there (see "The limit of the conclusion").
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P64-tier-postfilter.md` (the block "The current experiment P64-PRIMARY-01", subcase P64.1, profile D04); the contract of the construction of the host `34-P-experiment-execution-contract.md`; the common rows of the sets `35-P-fixture-packs.md`; the raw files of this attempt `fixture-keys.json`, `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `state-S0-full-machine-checkpoint.json`, `source-pins.txt`, `build.log`, `run-stdout.log`, `run-stderr.log`, `execution.claim`; the command `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6401/Run-Experiment.ps1"`. The completed records of the training are accounted for separately from the errors of saving (there were no errors of saving); there is no arm that was not performed; what was not measured is named by words and not by a zero.

## What was changed

One factor: the order of two already existing actions and not a new logic.

The translator keeps the learned lessons in a memory of pairs "source text → translation". The key is the signature of the parse of the sentence, and there are three signatures, from the exact to the general one: the full, the prefix, the structural. The search goes as a cascade: the first level where anything lies at all is taken, and its candidates are handed upwards. The check "is such a target fit at all" (for English→Russian the target must be in Cyrillic, without Latin letters, and must not be a copy of the source text) is made already by the calling side, **after** the cascade.

- The source method of the cascade is `FindNearestCascade` in the class of the memory of learned pairs (`TranslationKnnStore`), the file `27.TranslationDomain/TranslationUnitContracts.cs`, lines 246–266; the reading of one level with the law of the compatibility of the sources is the neighbouring `FindExactWithSourceGuard`, lines 268–293.
- The consumer that applies the check of the fitness of the target is `TrySelectKnnCandidate` of the translator unit, the file `27.TranslationDomain/TranslationTrainedUnits.cs`, lines 333–364; the check itself is `IsTargetCompatibleForDirection`, lines 924–940.
- The writer of a lesson is `TrainOnExample`, the same file, lines 404–456; along the way it also puts every target under the prefix and the structural signature of the source text (lines 420–422).

**Arm A (as it is now in the product):** one call of the product cascade; it stops at the first non-empty level; the check of the fitness of the target is applied to what it has already returned.
**Arm B (the only edit of the experimental reader):** the same checks, the law of the compatibility of the sources and the fitness of the target, are applied **inside** a level; the move to the next level happens only when not one admissible candidate is left at the current one.

The same in both arms: the number of neighbours (5), the order of the candidates inside a level, the thresholds of the similarity of the source (0.35 at the broad and structural levels, 0.25 at the prefix one), the law of the compatibility of the sources, the tokenizer, the lessons, the trained state and the check of the fitness of the target itself.

The product code was not changed by a single byte. The cascade and the law of the compatibility of the sources that were called are the product ones: the reading of one level is done by the same product method `FindNearestCascade`, whose neighbouring positions receive a key that is certainly absent (a self-check confirmed that such keys give an empty answer). Only one private predicate is rewritten in the host of the experiment, the check of the fitness of the target for the direction English→Russian (a transcription of lines 924–940 together with the helpers `ContainsCyrillic`, `ContainsLatinLetter`, `LooksLikeCopiedSource`, `NormalizeMapKey`). The transcription is one and the same in both arms, therefore exactly one factor is compared: the moment when it is applied.

Where a lesson writes the skill and who reads it: the product path `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample` writes pairs into the memory; the trained state is taken once by the product `ExportCheckpoint` and cloned into both readers and into both machines of the ordinary pass. The reference was not substituted into the answer: the readers received only the source text, the keys of the levels and the restored trained memory.

## What it was checked on

**The lessons (4, English → Russian), went through real training once:**

| Lesson | Source text | Target | Signature | Role |
|---|---|---|---|---|
| P6401-t01 | `check ledger` | `check ledger` | `P64_FULL` | a deliberately corrupted input: the target remained in English |
| P6401-t02 | `check ledger` | `inspect ledger` | `P64_FULL` | the same, another identifier of the lesson |
| P6401-t03 | `check ledger` | `проверь ведомость` ("check the ledger") | `P64_PREFIX` | a lawful lesson, it lies one level lower |
| P6401-t04 | `open file` | `открой файл` ("open the file") | the native signature `SVO` | a control lawful lesson |

**The check of a collision of the keys was performed before the comparison** (`fixture-keys.json`, the verdict `NO_COLLISION`): the native signatures of both source texts (the full `SVO`, the prefix `SVO`, the structural `SVO|NOUN|NOUN`) equal neither `P64_FULL` nor `P64_PREFIX`.

**The contamination was not prevented:** the native admission accepted both records with the wrong language. In the memory after the training they lie under six keys (`after.json`, the field `wrongLanguageStored`, 6 records). Therefore the outcome `NO_CONTAMINATION` did not occur and the comparison took place.

**The state of the memory after the training is 12 pairs** (`after.json`, the full list). The key thing for the experiment: the box `P64_FULL` = 2 pairs (`check ledger`, `inspect ledger`), the box `P64_PREFIX` = 1 pair (`проверь ведомость`), the native boxes `SVO` and `SVO|NOUN|NOUN` contain all the targets mixed together: this is a consequence of what the writer records along the way (lines 420–422), and these records are kept and not deleted.

**The component panel (2 readings per reader):**

| Row | Source text | Keys of the levels | Reference |
|---|---|---|---|
| p64-c01 | `check ledger` | the full `P64_FULL`, the prefix `P64_PREFIX`, the native structural `SVO|NOUN|NOUN` | `проверь ведомость` ("check the ledger"; the distinguishing condition) |
| p64-c02 | `open file` | all three are native | `открой файл` ("open the file"; the control of the training) |

**The initial state:** an empty memory. A cold ordinary pass is `[EN_RU:BOOTSTRAP] …`, the adapter `bootstrap-en_ru`, the verdict `TRANSLATION_LOW_CONFIDENCE`, 0 correct of 2. The cold component readings are a refusal in all four cases, 0 candidates at all three levels.

**The budget.** Planned under the passport: 4 lessons; 6 ordinary passes (2 cold + 2 arm A + 2 arm B); 4 component readings (2 per reader); 2 repeated readings of arm B after a reload; 12 observations in all. Actual: 4 lessons, 6 ordinary passes, 6 component readings within the budget (4 main + 2 repeated): exactly 12 observations in the budget.

The operations beyond the budget, as a list and not dissolved in the main result:

1. **4 cold component readings** (2 requests × 2 readers) on an empty memory. They are needed so that the state "before" of the named consumer is measured and not declared.
2. **4 component readings of the control and of the edge** (the control "one lawful record in the full box" and the edge "all the levels are inadmissible", 2 readers each). They are assigned by the section of the card "Controls and criteria", but were not part of the numerical budget of the passport.
3. **22 diagnostic calls of the product cascade**: an inventory of the levels for the trace (which level actually answered and how many candidates are on the others), a self-check of the stub keys and a comparison of arm A with a direct product call. They add no new lessons and no new calls to the training.

Not a single additional lesson, warm-up, repeat of the training, second run, other set or other host was performed.
## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| The component panel: correct of all (2 rows) | 0 / 2 | 1 / 2 | 0 / 2 | **2 / 2** | B − A = +1 correct answer of 2. The whole gain is on the distinguishing row `check ledger` |
| The component panel: answered of all | 0 / 2 | 1 / 2 | 0 / 2 | **2 / 2** | A refused to answer where the correct lesson lay in the memory one level lower |
| The component panel: correct of the answered | not measured (there are no answers) | 1 / 1 | not measured (there are no answers) | 2 / 2 | Neither arm gave out a wrong answer: the difference is only "a refusal against a correct answer" |
| Inadmissible targets accepted (a wrong language) | 0 | 0 | 0 | 0 | B did not weaken the check: not one candidate with a wrong language is accepted in any reading |
| Levels visited on the row `check ledger` | — | 1 (`полный`) | — | 2 (`полный`, `префиксный`: the full and the prefix one) | This is exactly the factor: B pays with one extra call to a box and gets an answer |
| Levels visited on the control row `open file` | — | 1 (`полный`) | — | 1 (`полный`: the full one) | The control: on a normal row B does no extra work |
| The chosen lesson on `check ledger` | — | none (a refusal) | — | `P6401-t03` | B chose exactly the lawful lesson and not somebody else's |
| The chosen lesson on `open file` | — | `P6401-t04` | — | `P6401-t04` | The control of the training is preserved in both arms |
| The repeat of arm B after a reload of the state | — | — | — | 2 / 2, the same lessons and levels | The answer is reproduced from the restored memory and not from a live object |
| The ordinary pass: correct of 2 | 0 / 2 | 2 / 2 | 0 / 2 | 2 / 2 | The training took place; but there is no difference between the arms here and there could not be one |
| The ordinary pass: the cascade is reached | 0 / 2 | **0 / 2** | 0 / 2 | **0 / 2** | `KNN_NOT_REACHED`: the adapter `executor-en_ru-exact-source` answered |
| Pairs in the memory of learned pairs | 0 | 12 | 0 | 12 | One common trained state, the fingerprint matched in both arms (`statesEqualAcrossArms` = true) |

**The actual answers and the references, line by line.**

| Row | Arm | Actual answer | Reference | Correct |
|---|---|---|---|---|
| p64-c01 `check ledger` | A | **a refusal** (not one admissible candidate at the full level) | `проверь ведомость` ("check the ledger") | no |
| p64-c01 `check ledger` | B | `проверь ведомость` (the prefix level, the lesson P6401-t03) | `проверь ведомость` ("check the ledger") | yes |
| p64-c02 `open file` | A | `открой файл` (the full level, the lesson P6401-t04) | `открой файл` ("open the file") | yes |
| p64-c02 `open file` | B | `открой файл` (the full level, the lesson P6401-t04) | `открой файл` ("open the file") | yes |

**The reason for the rejection of every rejected candidate** (`arms.json`, the field `candidates`): on the row `check ledger` both candidates of the full level, `check ledger` (the lesson P6401-t01) and `inspect ledger` (the lesson P6401-t02), are rejected with one and the same reason "there is no Cyrillic in the target: the language of the target is not Russian". No other reasons for rejection occurred in the experiment: the law of the compatibility of the sources screened nobody out (the source text of all the candidates literally matches the request), the threshold of the similarity of the source screened out only somebody else's pairs `open file` at the request `check ledger` and the other way round.

**The control and the edge (beyond the budget).**

- The control "one lawful record in the full box": a box with a single lawful target is substituted for the full level. Both arms answered `проверь ведомость` ("check the ledger") at the **full** level; neither of them needed the prefix level. That is, B does not go lower without need.
- The edge "all the levels are inadmissible": a box with unfit targets only is substituted for all three levels. Both arms **refused**. B went through all three levels and still gave out no answer: it does not invent a translation when there are no admissible candidates.
- A remark on the reading of the numbers: in the summary `controlAndEdge` of the file `metrics.json` the field "correct of the answered" equals 2 and looks like 200 %. This is a peculiarity of the definition of the indicator: the two edge rows are counted as correct precisely for a refusal, while a refusal is not part of the number of the "answered". The substantial result is 4 correct outcomes of 4 with 2 answers and 2 refusals.

**The cost of a real training transition.** The training is one and common for both arms: 4 records of a lesson, 63.56 ms, the promoted unit `executor-en_ru`. The separate cost of arm A and arm B is **not measured** by the counters of the process: both arms worked inside one process, and these counters do not allow their time/memory to be separated. The only separately measured price of the factor is the number of calls to the boxes of the memory: on the distinguishing row A = 1, B = 2, B − A = **+1 call**; on the control row A = 1, B = 1, B − A = 0.

In separate lines, for the whole process of the host of the experiment (the cold stage, the training, both arms, the controls, the writing of the files):

| Quantity | Value |
|---|---|
| Working time of the host of the experiment | 1789.56 ms |
| Of it the training itself | 63.56 ms |
| Processor time | 1000 ms |
| Working set of the memory of the process | 44 859 392 bytes |
| Peak of the working set | 44 859 392 bytes |
| Managed memory allocated over the run | 3 831 992 bytes |
| Heap held after the run | not measured (no separate measurement was made) |
| Build time of the host of the experiment | 1 min 13 s, 0 warnings, 0 errors |

**The layers of the model, the levels Unit/Flow.** There is no neural model in this mechanism: there are no layers, no trainable layers, 0 neural updates; what is trained is a discrete memory of pairs, 4 records. The declared flow is `translation-routing-flow`, the declared unit is `executor-en_ru`. The depth of execution of an ordinary pass: orchestrator → routing flow → translator unit (3 levels); the adapter that actually answered in both arms is `executor-en_ru-exact-source`. The depth of a component reading is 1 level (the memory of learned pairs directly). The factor did not change the levels Unit/Flow.

## The gains and the deteriorations

**The gain (measured).** At a component reading of the trained memory by the assigned keys arm B gave 2 correct answers of 2 against 1 of 2 for arm A: +1 correct answer, +1 answered row, −1 refusal. The correct answer came from the lawful lesson P6401-t03 and not from somebody else's. This is a success on the axis "share of answered and correct rows" in the topic "translation, English→Russian", with an unchanged accuracy on the control row.

**The gain in reliability.** The repeat of arm B after a reload of the state from the snapshot gave the same answers, the same lessons and the same levels: the gain holds on the restored memory and not on a live object.

**The deteriorations and the price, right next to the gain.**

- B makes an extra call to a box of the memory when all the candidates at the current level are unfit: on the distinguishing row +1 call (2 against 1). On a normal row there is no extra work. On the artificial edge "all the levels are unfit" B went through all three levels against one for A, that is, the worst case for B is three calls instead of one.
- The risk of weakening the check was not confirmed, but it is not broadly refuted either: 0 inadmissible targets are accepted in both arms in all 14 component readings of this attempt.
- No regressions are found on the control row, on the choice of a lesson and on the state of the memory.
- Not one quantity of time or memory is separated between the arms, therefore "B is cheaper/more expensive in time" must not be asserted.

**What is not an expectation.** The ordinary pass grew from 0 to 2 correct translations of 2: this is a result of the training and not of the factor, both arms gave one and the same here.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On a trained memory read by the assigned component reader by controlled keys of the levels, the product order "cascade → filter" really closes the path: a correct candidate that lies one level lower is unreachable if all the targets at the first non-empty level are unfit. Moving the same check inside a level restores the correct answer, preserves the control row, accepts no inadmissible targets and refuses when there are no admissible candidates anywhere.

**What the measurement did NOT measure: this is more important than the gain.**

1. **The ordinary pass did not check the hypothesis at all.** In both arms and on both rows the answer was given out by an earlier branch, the exact match of the source sentence (the adapter `executor-en_ru-exact-source`); the cascade of the levels is not reached (`KNN_NOT_REACHED` in 4 cases of 4 after the training). The reason is visible in the code of the writer: `TrainOnExample` in line 415 puts the target also into the map of exact source sentences, and `Execute` checks this map first (line 267). Therefore the requirement of the passport "to show separately that an exact/phrase/word-by-word match did not intercept the request" is fulfilled with the **reverse** result: the exact match intercepted the request in 100 % of the ordinary passes. The success of the ordinary pass is not considered here a proof of the cascade.
2. **The contrast exists only on controlled keys.** The native signatures of both source texts matched: the full `SVO`, the prefix `SVO`, the structural `SVO|NOUN|NOUN`. That is, for this tokenizer on such short phrases the full and the prefix level are one and the same box. The measured inventory of the levels shows: the structural box `SVO|NOUN|NOUN` at the request `check ledger` gives 3 candidates, including the correct one: all three targets of one source text lie together. On purely native keys arm A would have found the correct target in the same box and there would have been no refusal. Hence the limit: the experiment proves the order of the check in the memory, but it does **not** prove that in product operation this refusal happens often.
3. **The scale.** 4 lessons, 2 main rows of the panel, one direction, one domain, one run. There is no estimate of frequency, stability and statistical significance here.
4. **The cost.** There are no separate time and memory per arm; the reason of the difference in time was not established, the noise was not controlled.
5. **A minor detail of the tracing, so that it is not taken for a difference in behaviour.** On the control row, in the trace of arm A the second identical candidate is marked "not considered" (the product consumer leaves at the first admissible one), while in the trace of arm B both candidates of the level are marked admissible, because reader B records the whole level before leaving. In this case the chosen answer, the level and the lesson are the same. This is a peculiarity of the recording of the trace and not the factor.

**The exact source method and the proposed edit.** The source method is `TranslationKnnStore.FindNearestCascade`, the file `27.TranslationDomain/TranslationUnitContracts.cs`, lines 246–266; its consumer is `ExecutorUnit.TrySelectKnnCandidate`, the file `27.TranslationDomain/TranslationTrainedUnits.cs`, lines 333–364. The proposed change: the cascade accepts a predicate of the fitness of a candidate and applies it inside every level, and it moves to the next level only when not one candidate is left at the current level after the filter; the consumer passes there the very same check `IsTargetCompatibleForDirection` that it now applies after the cascade. Not to be touched: the number of neighbours, the order of the candidates inside a level, the thresholds of the similarity of the source and the law of the compatibility of the sources. The details and the limit are in the file `кандидат-переноса.md` (the candidate of the transfer) next to this report. The main code is not changed automatically: the transfer is a separate decision for Luba.

No new runs were made for the sake of writing this report; all the numbers are taken from the raw files already written.
