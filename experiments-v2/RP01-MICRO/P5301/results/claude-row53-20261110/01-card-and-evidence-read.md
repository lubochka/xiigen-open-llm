# Questions 1 and 2 and the list of the directories of attempts: the experiment P53-PRIMARY-01 (queue row Q053)

Checker: Claude (Fable 5.1), reading only. The head of the branch during the analysis: `3b9b6eb3ec37b016a94f0ce3e78de8d94fbfee50`.
The code snapshot on which the experiment was launched: `2afbfd7d43c0c5048c0e1454ff26593cb7bdfd4f` (the file `_runners/P53-BATCH-ATOMICITY-attempt-0001/head-attempt-01.txt`).

## The list of the directories of attempts: a checked fact

There is **exactly one** attempt of the experiment itself.

Evidence: `ls -la experiments-v2/RP01-MICRO/P5301/results/` -> the only subdirectory `attempt-0001` (created 30 October 09:17, changed 09:27 local time).
Evidence: `find experiments-v2 -type d -iname '*attempt*' -path '*P53*'` -> four directories:

| Directory | What it is | An attempt of the experiment? |
|---|---|---|
| `experiments-v2/RP01-MICRO/P5301/results/attempt-0001` | the results of the experiment: `before.json`, `arms.json`, `after.json`, `metrics.json`, `report.md`, `status.json` | yes, the only one |
| `experiments-v2/_runners/P53-BATCH-ATOMICITY-attempt-0001` | the launch logs of the same attempt: the build, the output, the errors (empty), the exit code `0`, the head `2afbfd7d…` | no: the logs of the same attempt |
| `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001` | the logs of the TRANSFER (the correction of the product) of 31 October: the test runs before/after the edit, the receipts | no: the transfer |
| `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0002` | a re-measurement of the tests of the transfer of 9 November, saved as a separate attempt by a side effect of another work order (the passport `passport-remeasure-2026-11-09.md`) | no: a re-measurement of the transfer |

Evidence that there was no second attempt of the experiment and could not have been one without a trace: the wrapper `Run-Experiment.ps1` lines 96–113: when `status.json` exists with a code other than 8, it exits with code 4 («приёмный документ этой попытки уже существует» ("the acceptance document of this attempt already exists")); lines 85–94: the attempt number of the logs grows as long as `build-attempt-NN.log` exists; in `_runners/P53-BATCH-ATOMICITY-attempt-0001` there is only `*-attempt-01.*`, there is no file `restarts.log` (`find` did not show it).
Evidence that the evidence files did not change after the first publication: `git log d190722004b..HEAD -- experiments-v2/RP01-MICRO/P5301/results/attempt-0001 | wc -l` -> 0 commits; all six blob-ids of the working tree equal `git ls-tree HEAD`.

Limitation: that the attempt is the only one is proven from the repository and from the logs in the repository; I cannot exclude an unrecorded launch outside the repository, but there are no traces of one.

## Question 1. What the experiment asked

**The hypothesis** (the card, line 110): "P53.1: an erroneous batch does not leave a partially applied lesson". In plain words: if a training batch of several rows fails on one row, lessons from the rows already processed must not remain in the live memory of the translator.

**The factor** is one: *when* the batch gets into the live state (the report, line 13; the card, line 117).
- Arm A is the product loop without edits: `TranslationMachine.TrainStructuredBatchAsync` hands every row to the trainer of the unit at once, into the live state.
- Arm B is the experimental transaction only inside the test bench: to take a copy of the live state (`ExportCheckpoint`), to apply the whole batch in the copy (`new TranslationMachine()` + `ImportCheckpoint` + `TrainStructuredBatchAsync`), on success to carry the prepared state over into the live one as a whole, on an error to throw the copy away.

**The arms and the branches** (the card, lines 117–119; `Program.cs` 307–371):
the planned ones: A×corrupted, B×corrupted, A×sound, B×sound; beyond the plan, declared: OFF×corrupted and OFF×sound (the same wrapper with the factor switched off, the control of the fidelity of the copy), the probe of the sensitivity of the detector (one lawful lesson into a fresh copy); the panels of the cold and of the initial state.

**The data** (`Program.cs` 153–173; `before.json`, `arms.json`): the setup lesson `keep -> сохрани`; the corrupted batch = the lawful row `P53-t02: open file -> открой файл` + its copy `t-invalid` with the broken JSON of the correct answer `{`; the sound batch = `P53-t02` + `P53-t03: close file -> закрой файл`; the exam panel is three calls to the ordinary consumer: `keep`, `open file`, `close file`. The direction is EN→RU, the topic is general, the unit is `executor-en_ru`.

**What counts as a confirmation** (the card, line 121): after the corrupted batch in B `keep` is preserved and `open` stays as before; after the sound batch in B `open`/`close` are read; the maps of the memory, the history and the identifiers are to be compared as a whole and not only the answer; a rollback of the answer alone without a rollback of the learned state is insufficient; the check comes right after the intervention, before any restoration.

**The acceptance lines** (the card, the audit block of 30 October, lines 98–100):
- the positive one: a full correct batch changes the assigned answer and the readiness once;
- the negative one: an unknown unit / late invalid / no-op batch does not leave a partial lesson; an implementation "reject everything" fails the valid control.

**Whether they are fulfilled**, according to the saved evidence:

| Acceptance line | Arm A (the product) | Arm B (the transaction) | Evidence |
|---|---|---|---|
| The positive one: a sound batch changes the answers and the readiness once | yes: 3 of 3, the version `0.1.1 -> 0.1.2`, the history +1 | yes: the same, the fingerprint of the state equals A (`7c39db04a71d…`) | `arms.json` the branches `A-ИСПРАВНАЯ`/`B-ИСПРАВНАЯ` (A sound/B sound): `ExactCorrect=3`, `ChangedScalars=["версия: 0.1.1 -> 0.1.2"]` (the version), `TotalAdded=11` |
| The negative one, the part "late invalid": the corrupted batch does not leave a partial lesson | **violated**: 5 records added, 1 row of 2 applied, the answer to `open file` is already «открой файл» ("open the file") | fulfilled: 0 added, the fingerprint did not change | `after.json` `плечо_A` (arm A) `добавлено_записей_всего=5` (records added in all), `плечо_B` (arm B) `0`; `metrics.json` «остаток_испорченной_партии_в_живой_памяти» (what the corrupted batch left in the live memory) |
| The negative one, the parts "unknown unit" and "no-op batch" | not measured | not measured | in `arms.json` there are only two batches: `p53-invalid`, `p53-valid`; there are no rows with an unknown UnitId and no empty batches |
| "Reject everything" fails the valid control | — | excluded: B on the sound batch 3 of 3 | `arms.json` `B-ИСПРАВНАЯ` (B sound) `ExactCorrect=3`, `Gained` two rows |

The conclusion on the hypothesis is as recorded in the report (line 8): for the product arm it was **not confirmed** (the batch is not indivisible), for the experimental transaction it was confirmed on the indicator "records added to the live memory = 0".

### The three names in the topic of the row, one by one

1. **An indivisible batch** (atomic batch, subcase P53.1). For the product: a batch of several lessons is either applied as a whole or not applied at all; a refusal on a late row must not leave early lessons in the memory, and the version and the history must not be silent about it. This subcase is **performed**. Found: on the snapshot `2afbfd7d…` a batch in the product is not indivisible, and the trace is silent (the version/history without changes: `after.json` `плечо_A` (arm A), the container «история обучения» (the training history) 1→1, `изменённые_скалярные_поля=[]` (the changed scalar fields)).
   Limitation: one kind of refusal is checked: unreadable JSON of the correct answer of the second row.
2. **An unknown unit** (unknown UnitId, subcase P53.2). For the product: a row addressed to a unit without a registered trainer is silently skipped, but the batch is considered applied and the number of trained rows is reported as the full one, a false report "trained". By this experiment it was **not performed** (the card, line 108: the other subcases "are not considered performed by this PRIMARY"). A reading of the live code without a launch: `TranslationMachine.cs:547` `if (!stagedTrainers.TryGetValue(example.UnitId, out var trainer)) continue;` and `:589` `RowsTrained: batch.Examples.Count(example => !example.HeldOut)`: the skip is kept, the counter of rows counts the skipped ones too. This is an observation from the code, not a measurement.
3. **Readiness after an empty action** (readiness after no-op, subcase P53.3). For the product: the readiness flag/the promotion must not rise from a batch that really trained nothing. The card declared it **outside the training scope** (line 321: OUT_OF_LEARNING_SCOPE, 0 allowed calls), and it was **not performed**. A reading of the live code without a launch: `:615` `HasStructuredTraining = trainedUnits.Count > 0` protects the flag, but the version (`:614 NextPatchVersion`) and the history (`:617`) are published all the same for a batch in which all the rows are skipped. This is an observation from the code, not a measurement.

The outcome for the topic of the row: the heading of the index row names three subcases, the receipt and the evidence cover one (P53.1). The card says this directly (line 84: "This is the result of subcase P53.1, not a production fix of all the unknown-unit/no-op cases"); the index row does not.

## Question 2. The return code 0 and the empty list of problems

**Where the return code is set** (`experiments-v2/RP01-MICRO/P5301/Program.cs`):
- lines 204–208: without an argument: `return 2`;
- lines 217–235: any exception at any stage: `status.json` with `execution_status="FAILED"`, `exit_code=8`, writing the stack trace, `return 8`;
- line 602: `var exitCode = problems.Count == 0 ? 0 : 9;`, the only place that gives 0;
- lines 603–615: `status.json` with this code and list; line 628: `return exitCode`.
The wrapper `Run-Experiment.ps1` lines 225–232: the exit code of the process is taken from `$process.ExitCode` and written to `run-exitcode-attempt-01.txt`; line 285: `exit $run_code`.
Evidence: `xxd run-exitcode-attempt-01.txt` -> `30 0a` ("0" and a line feed); `status.json` `exit_code: 0`; `run-stderr-attempt-01.log` is 0 bytes.

**Where the list of problems is filled.** It is declared in `Main` (line 213) and passed into `Run`. It is filled in 13 places, all of them are computed unconditionally (there is not one early `return` between them; an early exit is possible only by an exception, and that is code 8, not 0):

| Lines | What the guard checks |
|---|---|
| 275–276 | the training took place: the fingerprint after the setup lesson changed |
| 277–278 | the memory after the setup lesson is not empty |
| 279–280 | the trainer reported exactly 1 row |
| 281–283 | exactly 1 assigned record is observed in the memory |
| 286–288 | the address path: the ordinary consumer answers «сохрани» ("keep") to `keep` |
| 291–295 | the clone of the initial state matched by the fingerprint |
| 349–352 | the fidelity of the copy: the OFF branches matched the product arm in the fingerprint and the answers (two batches) |
| 370–371 | sensitivity: the detector saw a deliberately inserted lesson in the maps and in the set of identifiers |
| 376–377 | the best arm on the sound batch exceeded the limit of a constant answer |
| 386–391 | the criteria of the card for B after the corrupted batch: `keep` is preserved, `open` is unchanged, the state did not change |
| 394–402 | the criteria of the card for both arms after the sound batch: `open` and `close` are read |
| 405–406 | the round-trip transfer of the prepared state without losses |
| 409–410 | the panel contains 3 rows |

**The direct answer:** the empty list means "**there are guards and they did not fire**": 13 guards, each one is always evaluated. It does not mean "there are no guards".
But it matters what the guards **do not check**: not one guard is tied to arm A, the subject of the hypothesis. The leak of 5 records in A is only recorded (`arms.json`, `metrics.json`), and even 0 records in A would not have given a problem. So code 0 means "the controls and the criteria for B are passed" and not "the hypothesis was confirmed". The receipt `status.json` carries no field with the verdict on the hypothesis; the verdict is only in `report.md` (line 8) and indirectly in `metrics.json`.
Evidence: `grep -n 'problems.Add' Program.cs` gives exactly the listed places; not one of them refers to `armAInvalid`.

**Plausibility: code 0 with 2975 ms and 14 training attempts.** Yes, it is plausible.
- The trainable unit is a discrete memory (dictionaries and an associative memory), there are no neural weights (the report, line 126; `Snapshot()` in `Program.cs` 868–901 reads only dictionaries and the history). The setup lesson is 137 ms with the warm-up (`before.json` `время_мс` (the time in ms)), the branches are 4…20 ms of training and 0…18 ms of answers (`metrics.json` «ресурсы» (the resources)). 24 calls of the flow are a search in the exact memory.
- The chronology agrees: the claim `execution.claim` `started_utc=2026-10-30T07:17:18.477Z`; the head `2afbfd7d…` is dated 09:17:18 +02:00 = 07:17:18Z; the build `build-attempt-01.log` "Time Elapsed 00:04:06.94" -> around 07:21:25Z; `status.json` `started_utc=07:21:40.03Z`, `finished_utc=07:21:43.23Z`; the commit of the evidence `d190722004b` is 09:36:29 +02:00 = 07:36:29Z. All the time marks are monotonic.
- One reservation inside the receipt: `finished_utc − started_utc` = 3194.8 ms, while `elapsed_ms` = 2975. The difference of 220 ms is explained by the code: the stopwatch is stopped on line 412 before the four JSON files are written (lines 416–600), while `finished_utc` is taken on line 610 after the writing. This is not a rigging but two different intervals; the report quotes `elapsed_ms`.
- "14 training attempts" is a **derived** number, not a measured one: `Program.cs` 649–651 `attemptedDerived = completedDerived < assigned ? completedDerived + 1 : assigned`, where `completedDerived` is the number of readable rows before the first unreadable one. In `arms.json` the field is honestly named `TrainOnExampleAttemptedDerived`; in `status.json` (`train_attempts`) and in the report (line 48: "Actual: 14 attempts") the word "derived" is lost. The derivation agrees with the observation (exactly 1 row is applied, the failed row is `t-invalid`), but the experiment has no instrumental counter of the calls of `TrainOnExample`. The calls of the flow (24), on the contrary, are counted instrumentally (`_flowCalls += 1`, line 806).

Limitation: I launched neither the build nor the experiment; the plausibility is assessed from the logs, the code and the chronology.
