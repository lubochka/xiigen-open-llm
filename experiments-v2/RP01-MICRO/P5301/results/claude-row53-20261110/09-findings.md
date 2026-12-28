# The result of the analysis of row Q053 (experiment P53-PRIMARY-01, subcase P53.1 "an indivisible batch"): for the parent architect

Checker: Claude (Fable 5.1), reading only. The tip during the analysis: `3b9b6eb3ec37b016a94f0ce3e78de8d94fbfee50`, the branch `codex/dpo-implementation`. The files of the analysis are in this directory `00`–`06`, `09`.

## A short conclusion

The experiment is real, the evidence is intact, the numbers agree, the conclusion of the report is right for its code snapshot: **on the snapshot `2afbfd7d…` a product batch was not indivisible** (the failed second row left the first one in the live memory, the version and the history kept silent), while the experimental transaction left nothing. There is **one** attempt of the experiment (checked). The main thing that the index row does not say: **the transfer is already in the product** in two layers: the readability pass `BATCH_ROW_UNREADABLE` (31 October) and a private copy with a single publication (2 November and later), with 15 tests. The second thing that the row does not say: of the three subcases of the heading one is measured.

## What holds firmly

- The uniqueness of the attempt: `results/` contains only `attempt-0001`; the wrapper forbids a repeat over a finished receipt (`Run-Experiment.ps1:96–113`); 0 commits after `d190722004b` touched the evidence.
- The return code 0 has a carrier of another process (`run-exitcode-attempt-01.txt` = `0`), the chronology claim → build 4 min 07 s → run 3 s → commit 15 min later agrees.
- 32 of 32 recounted numbers matched to the last digit (file `02`); there is no rigging in favour of a success.
- The main scientific fact is independently repeated by another host (xUnit, 31 October): the same signature of the leak +1/+3/+1 with a silent version (`01-before-fix/arm-B-receipt.json`).
- The code snapshot is pinned by six fingerprints and the tip; all six equal `git show` on the snapshot; the quotation of the loop in the report matches the snapshot word for word.
- Integrity: all the fields of the register for `status.json` agreed, the blob is counted by arithmetic; the reference of the card to the published `report.md` is correct byte for byte.
- The report honestly drew the limits (lines 149–159), including "the quality of the translation is not proven" and "there was no independent check".

## The defects in a table

Weight: high = changes the meaning of the row for the reader of the index; medium = misleads but can be corrected by an edit of the text; low = cosmetics or convenience.

### (a) Defects of the report and of the summary by the executor of the experiment

| No. | Weight | Defect | Evidence |
|---:|---|---|---|
| A1 | medium | "The fact: 14 training attempts": the number is derived from the readability of the rows and not measured; in `status.json` (`train_attempts`) and in the report the word "derived" is lost, although in `arms.json` the field is honestly named `TrainOnExampleAttemptedDerived` | `Program.cs:649–651`; report line 48 |
| A2 | low | The receipt `status.json` does not carry the verdict on the hypothesis: `COMPLETED / 0 / problems []` reads as "no problems found", whereas a product defect is found; the verdict is only in `report.md` line 8. The guards are not tied to arm A by design: this is a property of the construction that the receipt does not explain | `Program.cs:602–615`, the list `problems.Add` (13 places, not one on `armAInvalid`) |
| A3 | low | `report.md` does not print the tip and the fingerprints of the code snapshot; they are only in the wrapper and `head-attempt-01.txt` | report line 9; `Run-Experiment.ps1:52–62` |
| A4 | low | Two different time intervals in one receipt: `elapsed_ms=2975` (the stopwatch is stopped before the writing of the JSON) and `finished−started=3195 ms`, without an explanation | `Program.cs:412, 579, 610–611` |
| A5 | low | "53.9 KB" without an indication that the kilobytes are decimal (52.6 binary ones); `ImportRoundTripIdentical=true` is degenerate in the branches without a transaction and can mislead the reader of `arms.json` | report line 134; `Program.cs:686` |

### (b) Defects of the setup: of the card, the index and the work order (not the fault of the executor of the experiment)

| No. | Weight | Defect | Evidence |
|---:|---|---|---|
| B1 | high | The index row 253 is headed with three subcases ("Atomic batch, an unknown Unit and readiness after a no-op"), while the receipt covers one (P53.1); P53.2 was not launched, P53.3 is taken out of the scope by the card. The card says this (line 84), the index row does not | index row 253; card 84, 108, 321; `arms.json`: two batches, with no unknown units and no empty batches |
| B2 | high | The index row says "does not re-attest the transfer" but does not record that the transfer is **already done**: `4d758bef9bac` (31.10, the readability pass, the tests red→green) and `a28bc355146` + the subsequent ones (02.11, a private copy and a single publication, 12 tests). The card mentions only the first commit (line 72) and still says "C03b remains PARTIAL": outdated after 2 November | index 253; card 72; live `TranslationMachine.cs` 457–462, 495–512, 549–563, 609–618, 770–805; `git log` |
| B3 | medium | The work order names the source `P5301/src/`: there is no such directory; the source is `P5301/Program.cs` | `find experiments-v2/RP01-MICRO/P5301 -type f` |
| B4 | medium | The card describes arm B in two different ways: "a full validation of the batch before an atomic commit" (line 309, subcase P53.1) and "apply the whole batch in an independent clone S0, on success import" (line 117, PRIMARY). The executor performed PRIMARY; the first wording remained as a second live canon | card 117, 309 |
| B5 | low | The planned budget of the card (9 attempts / 18 calls) structurally does not include the obligatory controls of the fidelity of the copy and the sensitivity probe, therefore the excess (+5/+6) is built into the setup; the executor declared it with a breakdown | card 119; `metrics.json` «бюджет» (the budget) |
| B6 | low | The register of the reconciliation covers only `status.json`; the integrity of the other five evidence files is not recorded by the register (I compared it with the tree of the tip: they are equal) | `registry-reconciliation.json` rows[5] |

The count of the defects: high 2 (both are the setup), medium 3 (1 report, 2 setup), low 6 (4 report, 2 setup). In total the report 5, the setup 6.

## What is proven and what is not (briefly; in full in file `05`)

Proven: on the snapshot `2afbfd7d` a batch with an unreadable second row leaves the first one in the live memory (+5 records) with a silent version/history; the transaction leaves 0; the sound batch is identical in both arms; the controls of the fidelity of the copy, of the sensitivity and the limit (1 of 3) are passed.
Not proven: indivisibility under other kinds of failure and on large batches (by this experiment), the quality of the translation (the panel = training rows), the subcases P53.2/P53.3, the fitness of arm B as a product solution, that the tests of layer 2 are green on the current tip (I did not launch them).
Not measured: the expense per arm, repeatability, the number of actual calls of the trainer.

## A proposal on the transfer

No new transfer is needed for P53.1: it is in the product in two layers (file `06`). I propose to write into the index row the commits `4d758bef9bac` and `a28bc355146` and the number of the tests (3 + 6 + 6). The remaining observations from the live code for separate rows: (r1) an unknown unit is still silently skipped and counted in `RowsTrained` (`TranslationMachine.cs:547, :589`); (r2) a batch without a single applied lesson still publishes a version and a history (`:614, :617`). This is a reading of the code, not a measurement.

## The direct answer to question 11

**The row requires an edit of the documents.** Not a repeated experiment: the result is reproduced independently and the defect is already corrected in the product; not "as it is": the heading is wider than what was measured (B1), and the state of the transfer is not recorded (B2). The minimal edit is a note in the index row 253: only P53.1 is measured; the hypothesis for the product was not confirmed on the snapshot `2afbfd7d`; the transfer is done by the commits `4d758bef9bac` and `a28bc355146`; "14 attempts" is a derived number. Correct the path `src/` in the template of the work order.

## The proposed verdict

**ACCEPT the result of the experiment as a scientific observation of subcase P53.1 with an edit of the index row and of the card** (items B1, B2; preferably B4). The receipt, the evidence and the report of the executor require no additional work; it is enough to mark the defects A1–A5 of the report in the note, the evidence must not be rewritten.

## My own errors in the course of the work

1. Two Python scripts failed on the encoding of the console (cp1252), twice, because the isolation flag `-I` ignores `PYTHONIOENCODING`; corrected by `sys.stdout.reconfigure(encoding='utf-8')`. It did not affect the data, it cost two extra calls.
2. The first search pattern for the names of the tests found nothing (it required only letters in the name and a space before the bracket); corrected by a search on `[Fact]`/`[Theory]` with context.
3. The reading of the card by the tool was cut off at line 322; I read 323–476 by a separate request; there are no gaps (475 lines, the last one, 476, is empty in the numbering of the tool).
4. At first I took the directories `_runners/FIX-P53-*` for possible attempts of the experiment; from the content and the passport I established that these are the logs of the transfer and of the re-measurement.

## The limits of the analysis

- Reading only: no build, no tests, no launch of the experiment; the tests of the transfer were not run on the current tip.
- The live code is read to the extent of `TrainStructuredBatchAsync`, the readability pass, the publication and the names of the tests; a line-by-line audit of the whole `TranslationMachine.cs` (2189 lines) was not made.
- The internals of `ExecutorUnit.TrainOnExample` are compared at the place where the JSON is parsed, not line by line.
- The expense (ms, bytes) is taken as a single observation, causality was not established, as in the report too.

## An addition after the files were written: the branch tip moved during the analysis

Evidence: `git rev-parse HEAD` at the end of the work -> `2ab41889ebf1ae69f3e03bf29ccf9cae87b02b90` (at the beginning it was `3b9b6eb3ec37b016a94f0ce3e78de8d94fbfee50`). `git log 3b9b6eb3..HEAD` -> two commits of the parent of 10 November 08:13 and 08:15 (+02:00) for a neighbouring row of the transfers: `artifacts/fbe/FIX-R21/…`, one test file, `fixes-based-on-experiments/01-registry.md`; 17 files. `git diff --stat 3b9b6eb3 HEAD -- 27.TranslationDomain/` -> empty. A repeated `sha256sum` of the ten files that were read (the index, the card, the six evidence files, `Program.cs`, the register of the reconciliation) -> all equal those recorded in `00-pre-work-state.md`. The conclusions of the analysis hold on both tips. This is not my action: I launched no git write commands.

## The package of the return

- The files written (all in `experiments-v2/RP01-MICRO/P5301/results/claude-row53-20261110/`): `00-pre-work-state.md`, `01-card-and-evidence-read.md`, `02-numeric-recheck.md`, `03-code-reference-check.md`, `04-byte-integrity.md`, `05-claim-boundaries.md`, `06-transfer-candidate.md`, `09-findings.md`.
- Directories of attempts of the experiment found: **1** (`attempt-0001`); plus 3 directories of logs in `_runners/` (1 is the logs of the same attempt, 2 are the transfer and its re-measurement).
- The proposed verdict: accept the result of P53.1 with an edit of the documents.
- The defects by weight: high 2, medium 3, low 6; by type: the report 5, the setup 6.
- The direct answer: **an edit of the documents**.
- What I did NOT check: whether the tests of the transfer are green on the current tip; the whole live `TranslationMachine.cs` and `ExecutorUnit` line by line; unrecorded launches outside the repository; the content of `bin/obj` (they are not tracked).
- The commands launched: `git rev-parse`, `git status --porcelain`, `git show`, `git log`, `git diff --stat`, `git cat-file -t`, `git ls-tree`, `git hash-object` (without `-w`), `git check-attr`, `git merge-base --is-ancestor`, `git ls-files`; `ls`, `find`, `stat`, `sha256sum`, `wc`, `tr`, `tail`, `head`, `sed -n`, `grep`, `awk`, `xxd`, `cat`, `date`; `python -I` (the parsing of JSON, arithmetic, sha1/sha256).
- Git write commands: **none**.
- Did I change anything outside my own directory: **no**.
- Errors along the way: four, listed above; all without an influence on the conclusions.
