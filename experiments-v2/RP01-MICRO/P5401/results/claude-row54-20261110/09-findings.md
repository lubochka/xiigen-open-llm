# 09. The conclusions of the analysis of row Q054 (the experiment "phrase assembly and lost positions", P54-PRIMARY-01, subcase P54.1)

## A short conclusion

The experiment is real, the attempt is the only one, the evidence did not change after the publication, the numbers agree on an independent recount (203 of 205; neither divergence changes the meaning), the references to the code are confirmed against the snapshot of the run. The transfer for this row has already been in the product since 1 November 2026 (the commit `b46d1af4c900`), but with a different algorithm and with an open qualification. The index row is silent about this and does not say that only one subcase of seven is measured.

**The direct answer to task 7: "an edit of the documents".** A repeated experiment is not needed: the evidence is intact and sufficient for the narrow claim that it holds. The row must not be accepted "as it is": it keeps silent about two things that change its meaning for the reader (the transfer is already done; one subcase of seven is measured).

## What holds firmly

1. **The uniqueness of the attempt**: one directory `attempt-0001`, one commit `70a1c2531132` over all the evidence, the logs are only `attempt-01`, there is no `restarts.log`; the wrapper stops a repeat over a finished receipt with code 4 (`Run-Experiment.ps1:110–113`), a second pass is possible only when the raw files of the first one are saved (`:114–122`). File 01.
2. **The chronology** claim (07:57:37Z) → the tip is recorded (07:57:46Z) → restoration (07:58:25Z) → build (08:00:46Z, the log "0 Error(s)", 2 min 56 s) → measurement (08:00:49–08:00:52Z) → report (08:05:21Z) → commit (08:13:42Z) is monotonic. File 01.
3. **The return code 0** has a carrier that is separate from the receipt: `run-exitcode-attempt-01.txt`, written by the wrapper from the code of the process (`Run-Experiment.ps1:230–232`). File 01.
4. **The numbers**: 205 checks, 203 matched to the last digit; the counters of the calls are real counters, derived from the number of rows of the raw data; correctness is a strict equality of strings; there is no rigging in favour of a success. File 02.
5. **The references to the code**: 17 references are confirmed against the snapshot `aab5e514` (the file fingerprint `007814230cef…`, it is pinned in `Run-Experiment.ps1:57` and matches on the snapshot of the card `6e58d068`); the order of the routes "the exact memory → the assembly of a phrase → the dictionary of words → the associative memory" is preserved on the live tip too. File 03.
6. **The bytes**: the six evidence files are byte for byte equal to the published ones; my arithmetic of the object hash is confirmed by `git rev-parse` in all six cases; the receipt matches the register of the reconciliation in all seven fields. File 04.
7. **No tailoring**: the three built-in sensitivity probes (removing the one-word mapping, substituting the value, an empty memory) fell; the control of the fidelity of the copy is 6 of 6. File 05.
8. **The report is honest about the limits**: the seven items of "what it does not prove" agree with the raw data. File 05.

## The defects of the REPORT of the executor of the experiment (the addressee is the author of the report `report.md`)

| No. | Weight | Defect | Evidence |
|---:|---|---|---|
| R-1 | medium | The report does not name the code snapshot (a commit, an object hash or a file fingerprint) to which its line numbers 798–857, 404, 756, 264, 824–845 belong. On the live tip the same places are on lines 1013–1106, 591, 971, 391, 1071–1092; a reader who follows the report today will get to the wrong place. The anchor is only in `Run-Experiment.ps1:51–62` and in `head-attempt-01.txt`, about which the report says only "the logs" | `report.md:15, 151`; `git show aab5e514:27.TranslationDomain/TranslationTrainedUnits.cs` against `HEAD` (file 03) |
| R-2 | medium | The report attributes "the confidence 0.99" to the falsely accepted answer without naming the layer that set it: the unit on the route `…-ordinary-source-knn` sets 0.84 (the snapshot, line 291), while 0.99 is the value of the flow through which the consumer went (`Program.cs:1175–1197`). The commit of the transfer `b46d1af4` named this gate "the second deciding address"; the report did not separate it from the defect of the split | `report.md:86–87, 89`; `arms.json` → `плечо_A…r1.Confidence = 0.99` (arm A); the snapshot `:291–292` |
| R-3 | low | The quotation of the code is presented as verbatim, but two lines of the product (`matchedPhraseSpans++;` and `matchedPhraseTokens += …`, snapshot 831–832) are omitted in it without an omission mark; the meaning of the greedy step is not distorted | `report.md:19–28` against the snapshot `:826–835` (file 03, No. 6) |
| R-4 | low | The receipt has two different durations of one run: `elapsed_ms` 2258 (the stopwatch) against 2429.8 ms by the timestamps `started_utc`/`finished_utc` taken in the same lines of the program (`Program.cs:199–200, 747–749`); the report and `metrics.json` repeat only 2258; the reason is not established | `status.json`; file 02, divergence No. 1 |
| R-5 | low | The report does not mention that the product's own measure of how well it is trained showed nothing ("accuracy 0.0000 -> 0.0000" with `HeldOut=false` on all the lessons), and that the only evidence of generalisation is one held-out row of the experiment's own panel | `before.json` → `TrainingHistory`, `партия.Examples[*].HeldOut` (the batch); `report.md:7–8` |

## The defects of the SETUP (the addressee is the author of the card and of the index row; the work order of the checker contains no defects)

| No. | Weight | Defect | Evidence |
|---:|---|---|---|
| S-1 | high | The index row 254 is silent about the fact that the transfer for this row is already done in the product (`b46d1af4c900`, 1 November; a planner with a different algorithm; the qualification is open, the tests are declared, a run is not confirmed). The reader of the row considers the transfer an open question | `00-execution-index.md:254`; `git merge-base --is-ancestor b46d1af4 HEAD`; live code `TranslationTrainedUnits.cs:1043–1064`; card, line 17 (file 06) |
| S-2 | high | The heading of the row "Phrase assembly and lost positions" is the name of the whole card with seven subcases, while the status `RESULT_RECORDED` does not say that only subcase P54.1 is measured; the receipt and the card say this, the row does not | `status.json` → `subcase: P54.1`; card, line 66 ("the other subcases… are not considered performed by this PRIMARY"); row 254 |
| S-3 | medium | "All attempts/digests: reconciliation 116": in the register Q054 has one record, only `status.json` (the size, SHA-256, the object hash, three fields); `metrics.json`, `arms.json`, `before.json`, `after.json`, `report.md` and the five logs of the run have no fingerprints in the register | `registry-reconciliation.json:169–189`; file 04 |
| S-4 | low | The card does not contain a single line about the run that took place: the passport remains in `DESIGNED_NOT_RUN / SHALL_IMPLEMENT` with the date of 27 October (a design block, according to the decision of the parent in row 252 not a second live status), the block of the acceptance "does not establish the status" (line 44); the only admission of the fact of the experiment is an indirect one, in line 17; the paths of the receipt and of the report are not in the card | card, lines 17, 44, 66, 85 |
| S-5 | low | The budget of the passport (16 readings, line 77) does not include the obligatory controls that the report attributes to the work order (the control of the fidelity of the copy: 6 calls, the sensitivity probes: 4); the excess of +10 was predictable from the setup, but it is recorded as an excess | card, line 77; `report.md:52–60`; `metrics.json` → `бюджет` (the budget) |

Defects in total: **10**: high 2, medium 3, low 5; in the report 5, in the setup 5.

## The proposed verdict and the proposed record

**The proposed verdict for row 254: an edit of the documents.** To be added to the row (the draft of the text is in file 06): one subcase of seven is measured; there is one attempt, the snapshot and the separate carrier of the return code are named; the numbers are recounted; the transfer is already in the product through the commit `b46d1af4c900` with a different algorithm and an open qualification, the checks are declared (14 + the oracle), not launched; "reconciliation 116" covers only the receipt. Do not assign a repeated experiment. Do not open a new transfer.

## My errors in the course of the work

1. The very first script printed the full list of the ignored build files (`bin/`, `obj/`, about 130 paths): superfluous noise; it did not affect the conclusions.
2. A search with `git grep` over the product with the pattern "P54 " gave 75 KB of output, which the tool rejected; I repeated it with a narrow search. It did not affect the conclusions.
3. The first version of the recount script failed on `KnnEntries` (it expected dictionaries, the file has strings) and parsed `ChosenSpans` wrongly (strings of the form `[0..1] …` and not objects); all the results of the first version are thrown away, the second version gave the table of 205 rows. It did not affect the conclusions.
4. I put forward a false hypothesis about a truncation of the microseconds in the report (37 983 against 37 984); the report rounds correctly. I left the row in the table as my false alarm, I do not consider it a defect.
5. I did not read the whole card (595 lines) word for word: lines 1–99, 160–169, 245–261 word for word; the rest through an extraction of the headings and of the lines with key marks. All the sections that concern row Q054 (the audits, the acceptance, the passport, subcase P54.1, the limit of the check) are read word for word; defects of the setup in the sections that were not read word for word (other subcases, the profiles D04–D12b, the historical prompt) could have been missed. In my assessment this does not affect the conclusions on tasks 1–7, but it is a limitation and not a proven absence.
6. The limit of the work order is 30 minutes: I have no exact measurement; by my own assessment I kept within it, but I cannot claim this with evidence.

## The limits of the analysis (what I did not check)

- I did not launch the experiment, the build, the wrapper, the tests and the oracle; "14 checks" and "43 checks of the oracle" are declared numbers and not a green run.
- I did not compare `BuildGreedyPlan`/`BuildEnumeratedPlan` of the copy (`Program.cs:941–1134`) with the product line by line; their fidelity rests on the control of the fidelity of the copy in the experiment itself.
- I did not read contract 34 and contract 39/120, to which the report and the card refer; that the controls of the fidelity of the copy and of the sensitivity are "obligatory" is taken from the words of the report.
- I did not check the snapshot of the card `0b76ab950d8…` (line 247) and the original audit `06-P54-learned-reader-addendum.md` outside the repository.
- I did not look into `artifacts/fbe/FIX-P54-PHRASE-COVERAGE/`; I read the file of the checks of the transfer as an observation, it is being changed by another executor.
- I did not establish the reason for the divergence of the two durations in the receipt (171.8 ms).
- I checked the resolution of the relative path from `required-changes.md` to the report by counting the levels and not by executing it.

## The fingerprints after the work, the shift of the tip and the cleanness of the working tree

- The tip at the start is `bca8ef846fcaa2e8c6f841ed3a35c097e6f49fad`; at the end it is `847bfc08e7df9245f3f49cd8c5585e51edcb725a` (the old one is an ancestor of the new one). Three intermediate commits changed only `docs/plans/replanning-possible-diffs/claude-transfer-benefit-filter-2026-11-10.md` (+131 lines); the directory of the experiment, the card, the index (row 254 has the same 471 characters), the register of the reconciliation, `Program.cs`, `Run-Experiment.ps1`, the product `TranslationTrainedUnits.cs` (`bcc71dfc8ad2…`, the planner on lines 1043/1050, the scope at 1122) and `TranslationPhraseCompositionPlanner.cs` (`bfad2346ff28…`) are byte for byte the same on the new tip; `b46d1af4` is an ancestor of the new tip. **All the conclusions hold on both tips.** The only reservation: I took the quotation of line 50 of the filter of benefit (file 06) from the version of the old tip; the new commits added lines to this file, and number 50 could have shifted on the new tip.
- The repeated fingerprints of the 18 files that were read (13 from the table of file 00 and 5 logs of the run): 18 of 18 without changes.
- `git status --porcelain` at the end: `M Tests/ExperimentFixes/TranslationPhraseCoverageLearningTests.cs` (an edit by the parallel executor, in the repository the file did not change: `1f72c02657fa…` on both tips, in the working tree it is now `8513e50613d9…`), `?? artifacts/fbe/FIX-P54-PHRASE-COVERAGE/` (a directory of the same executor; I did not read it), `?? experiments-v2/RP01-MICRO/P5401/results/claude-row54-20261110/` (my directory). Outside my own directory I did not change a single byte.
- An addition to error No. 5 of the list above: the file `00-pre-work-state.md` was written not before the others but together with them, although its content (the "before" fingerprints) was taken by the first action; the parent asked to write it first: this is my deviation from the order, it does not affect the evidential force of the fingerprints (they were taken before the reading), but it weakens the external checkability of the order.
