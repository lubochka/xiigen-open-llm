# Questions 3–6: the recount of the numbers, the second carrier, tailoring and the limit, generalisation

The sources of the recount: `before.json`, `arms.json`, `after.json` (the raw ones), against `metrics.json`, `status.json`, `report.md`, `run-stdout-attempt-01.log` (the headline ones). The arithmetic is Python on the parsed JSON (`sum(len(c['Added']))` by containers, a count of the flags `ExactCorrect` and a comparison of the text of the answer with the reference without regard to case) and a manual check of the differences.

## Question 3. The numbers

| No. | Headline number (where) | My arithmetic from the raw data | Agreed |
|---:|---|---|---|
| 1 | the cold state: 0 exact of 3 (report 95, stdout) | `before.json` `холодное_состояние.answers` (the cold state): three `ExactCorrect=false` -> 0 | yes |
| 2 | the initial state: 1 of 3 (report 95, metrics) | `before.json` `начальное_состояние_ответы` (the answers of the initial state): r1 true, r2/r3 false -> 1 | yes |
| 3 | after the setup lesson 6 records are added (report 7) | the containers: knn 3 + exact 1 + history 1 + identifiers 1 = 6; `TotalAdded=6` | yes |
| 4 | the trainer reported 1 row; 1 in the memory (metrics, the controls) | `before.json` `сообщено_строк_обучено=1` (trained rows reported), `наблюдается_записей_в_памяти=1` (records observed in the memory) | yes |
| 5 | the clone matched the initial state (report 36) | `клон_отпечаток` (the fingerprint of the clone) = `состояние_после.Sha256` (the state after) = `4dcf3678ef80…187ed` (64 characters are equal) | yes |
| 6 | A corrupted: 5 added (report 65) | knn +3, exact +1, identifiers +1 = 5; `TotalAdded=5` | yes |
| 7 | A: the associative memory 3 -> 6 (report 66) | `after.json` the container knn Before 3 After 6, the three added rows match the text of the report | yes |
| 8 | A: the exact memory 1 -> 2 (report 67) | Before 1 After 2, `open file -> открой файл` is added | yes |
| 9 | A: identifiers 1 -> 2 (report 68) | Before 1 After 2, `P53-t02 \| executor-en_ru \| p53-invalid \| p53-simulation-v1` is added | yes (the report has the separators `/` instead of `\|`: cosmetics) |
| 10 | A: the version `0.1.1` and the history without changes (report 69) | `arms.json` `A-ИСПОРЧЕННАЯ` (A corrupted) `StateAfter.Version=0.1.1`, the history 1 record, `ChangedScalars=[]` | yes |
| 11 | A: 1 of 2 lesson rows applied (report 70) | `ObservedRowsAppliedToLive=1`; `TryReadTarget` excludes `t-invalid`, so there is one target, «открой файл» ("open the file"): after, it is in the memory, before, it is not -> 1 | yes |
| 12 | A: 2 exact of 3 (report 71) | the flags r1,r2 true -> 2; by the text also 2 | yes |
| 13 | B corrupted: 0 added, the state did not change (report 64–65) | `TotalAdded=0`, `Changed=false`, `ShaBefore==ShaAfter` | yes |
| 14 | B: 1 exact of 3 | the flags -> 1; by the text 1 | yes |
| 15 | A and B sound: 3 of 3 (report 87) | the flags 3 and 3; by the text 3 and 3 | yes |
| 16 | sound: 11 and 11 added (report 91) | knn +6, exact +2, history +1, identifiers +2 = 11; in both arms `TotalAdded=11` | yes |
| 17 | the fingerprints of A/B sound equal `7c39db04a71d` (report 90, 93) | the full 64-character `Sha256` are equal | yes |
| 18 | the fidelity of the copy: OFF corrupted = A corrupted, OFF sound = A sound (report 107–108) | `after.json` `контроль_верности_копии` (the control of the fidelity of the copy): the four fingerprints are equal in pairs; the triples of the answers (text, adapter, verdict) match | yes |
| 19 | sensitivity: 6 records (report 109) | knn +3, exact +1, history +1, identifiers +1 = 6; `TotalAdded=6` | yes |
| 20 | the limit of a constant answer 1 of 3 (report 97, stdout) | the references `сохрани`, `открой файл`, `закрой файл` ("keep", "open the file", "close the file") are pairwise different, plus the empty answer; any constant answer matches one row at most -> 1 | yes |
| 21 | calls of the flow 24 (status, metrics, stdout) | 3 (cold) + 3 (initial) + 6 branches × 3 = 24; the counter is instrumental (`Program.cs:806`) | yes |
| 22 | training attempts 14 (status, metrics, stdout) | 1 + (1+1)+(1+1) + 2+2 + (1+1)+2 + 1 = 14; the number is a derived one (see question 2) | yes |
| 23 | the plan 9 / 18; the excess +5 / +6 (metrics, report 48) | 14−9 = 5; 24−18 = 6 | yes |
| 24 | bytes allocated, corrupted: B−A = +464 (report 119) | 650 320 − 649 856 = 464 | yes |
| 25 | bytes allocated, sound: B−A = +53 872 (report 120) | 535 136 − 481 264 = 53 872; "53.9 KB" is decimal kilobytes (52.6 in binary ones) | yes, the unit is not specified |
| 26 | training time, ms: −1 and +2 (report 121–122) | 13−14 = −1; 6−4 = +2 | yes |
| 27 | the whole run 2 975 ms (report 123) | `metrics.json` `всего_мс=2975` (ms in all) = `status.json` `elapsed_ms`; by the time marks `finished−started` = 3194.8 ms, another interval, it includes the writing of the JSON (explained in question 2) | yes by the field; a reservation |
| 28 | the peak of the working set 45 MB (report 124) | `metrics.json` `пик_рабочего_набора_мб=45` (the peak of the working set in MB) | yes |
| 29 | the trainer reported `null` rows in both corrupted arms (report 81) | `arms.json` `ReportedRowsTrained=null` in `A-` and `B-ИСПОРЧЕННАЯ` (A and B corrupted), 2 in the sound ones | yes |
| 30 | the kind of the refusal `JsonException`, the row `t-invalid`, 2 assigned, 1 accepted (report 81) | `FailureKind=JsonException`, `FailedRowExampleId=t-invalid`, `LessonsAssigned=2`, `TrainOnExampleCompletedDerived=1` in A and B | yes |
| 31 | acquired/lost by branches (report 132) | `Gained`: A corrupted [r2], B corrupted [], A sound [r2, r3], B sound [r2, r3]; `Lost` is [] everywhere | yes |
| 32 | the nine lines of `run-stdout-attempt-01.log` | 0/3, 1/3, A True 5 1, B False 0 0, 3/3, 3/3, the limit 1/3, 14/24, code 0: everything matches `metrics.json`/`status.json` | yes |

**The outcome of question 3:** 32 numbers and equalities are checked; 32 matched to the last digit; there are 0 divergences in the headline numbers. Two reservations that are not divergences: (27) two different time intervals in one receipt (2975 against 3195 ms, the reason is clear from the code); (25) the unit "KB" without a specification.

**Numbers rigged in favour of a success:** not found. Two things that look "convenient" but are not a rigging:
- "3 of 3 exceeded the limit 1 of 3" is true arithmetically but trivial: the panel consists of the same rows as the lessons (see question 6), and the answers come from the exact memory (`AdapterId=executor-en_ru-exact-source`).
- `ImportRoundTripIdentical=true` in the branches A and OFF is a value that is degenerate by construction (`Program.cs:686` `!useTransaction || …`); the report does not make use of it (line 93 speaks only about B), but in `arms.json` the field can mislead.

The evidence for the whole table: the output of a Python script on `arms.json` (a recount of `TotalAdded`/`TotalRemoved` by containers, of `ExactCorrect` by the flags and by the text for the six branches: all "match"), a reading of `before.json` and `after.json` in full, the differences are computed by hand and checked.

## Question 4. The second carrier

The carriers of the headline numbers, in descending order of independence:

| Carrier | Independence from `metrics.json`/`status.json` | What it confirms |
|---|---|---|
| `_runners/P53-BATCH-ATOMICITY-attempt-0001/run-exitcode-attempt-01.txt` = `0` | **another process**: the PowerShell wrapper reads `$process.ExitCode` (`Run-Experiment.ps1:230`) | the return code 0 at the level of the operating system and not a self-report |
| `head-attempt-01.txt` = `2afbfd7d…`, `build-attempt-01.log` (0 errors, 48 warnings, 4 min 07 s) | another process (git, dotnet build) | the code snapshot and the fact of the build |
| `run-stdout-attempt-01.log` (9 lines) | the same process, another channel (the console, `Program.cs:617–626`) | all nine headline numbers match |
| `before.json`, `arms.json`, `after.json` | the same process, but these are raw data (states, answers, differences) from which the headline numbers are derived | the recount from them is question 3 |
| `FIX-P53-BATCH-JSON-attempt-0001/receipts/01-before-fix/arm-B-receipt.json` (31 October, 10:35Z, the xUnit test `TranslationBatchJsonLearningTests`) | **another host, another day, another program** | "The trace of the rejected batch": the version `0.1.1 -> 0.1.1`, the history 1 -> 1, the identifiers 1 -> 2, the pairs of the memory 3 -> 6, the exact source 1 -> 2: the same signature of the leak as in `A-ИСПОРЧЕННАЯ` (A corrupted) (+1, +3, +1; the version and the history are silent) |

**The direct answer:** the headline numbers do **not rest on one file**. The return code has a carrier of another process; the nine headline numbers are repeated in the console log; the raw data allow a recount; the main scientific fact (the leak of half of a batch with a silent version/history) is **independently reproduced** by another host on the next day in the logs of the transfer. Only the numbers of the expense (milliseconds, bytes, the peak) rest on one process, and the report itself calls them single observations without causality (line 157).
Limitation: the receipt of the transfer in the root of `FIX-…-attempt-0001/receipts/` was rewritten in place by the tests (1–3 November); the bytes of 31 October are preserved only in the subdirectories `01-before-fix/` and `03-after-fix/` (their sha256 equal the version of the commit `4d758bef9bac`; those in the root do not).

## Question 5. Tailoring and the limit

| Check | Is it there? | Where and what |
|---|---|---|
| The limit of a constant answer | **yes, it is named: 1 of 3**, the best constant answer is «сохрани» ("keep") | `metrics.json` «предел_постоянного_ответа» (the limit of a constant answer); `Program.cs:1001–1011`; stdout; report 97. The arithmetic is right (question 3, No. 20) |
| The control of the fidelity of the copy of the arm | yes | two OFF branches: the fingerprints and the answers equal the product arm (`after.json` `контроль_верности_копии`, the control of the fidelity of the copy) |
| The sensitivity of the detector | yes | one lawful lesson into a fresh copy: +6 records, seen in the maps and in the identifiers (`after.json` `чувствительность`, the sensitivity) |
| A permutation of the labels | no | for a panel of three exact rows it would have added nothing: an answer either equals the reference or does not; there is no classifier with labels here |
| The guard "the best arm is above the limit" | yes | `Program.cs:374–377` |

The conclusion: the limit is named and checked; "3 of 3" is above the limit "1 of 3", but this superiority is trivial (see question 6). There is no tailoring towards a success in the guards: the guards are not tied to arm A and could not have "pulled" the leak to zero.

## Question 6. Generalisation

The exam consists **of the same rows as the lessons**: the panel `keep` / `open file` / `close file` is the setup lesson, the first row of the batch and the second row of the sound batch (`Program.cs:168–173`, the `Kind` of every row says this directly). There are no held-out examples: `HeldOut=false` on all the training records (`arms.json`). The answers come from the exact memory of the source phrase (`AdapterId=executor-en_ru-exact-source`) and not from generalisation.

**The direct answer:** the quality of the translation is **neither proven nor claimed** by this experiment. The report says this itself (line 156: "The panel is three short rows, two of them learned word for word; this is a check of the integrity of the memory and not a check of translation quality"). For the goal of the experiment, the integrity of the state at a refusal, a panel of training rows is appropriate: it checks whether the leaked lesson became readable by the consumer (in A it did). The field `learning_validity: VALID_FOR_NAMED_UNIT` means only "the training of the unit really took place" (`Program.cs:504–506`: the fingerprint changed, 1 record, the address path is read) and not quality.

Evidence: `arms.json`: all `HeldOut=false`; `after.json` the answers: the adapter `executor-en_ru-exact-source` on every correct answer; `before.json` the cold state: all three through `bootstrap-en_ru`.
Limitation: "the result is recorded": yes; "the quality is proven": no, and this is not a defect of the executor but the limit of the setup of P53.1.
