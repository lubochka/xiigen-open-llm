# The state before the work: the analysis of the fifty-third row of the queue of experiments (row identifier Q053, experiment P53-PRIMARY-01 / P5301)

Checker: a sub-agent Claude (Fable 5.1), the role is a check of a saved experiment, reading only.
Date and time of the record: 2026-11-10T06:11:14Z (the command `date -u`).
Working directory: `C:\Projects\llm_mvp_core`. Branch: `codex/dpo-implementation`.

## The head of the branch

The evidence: `git rev-parse HEAD` -> `3b9b6eb3ec37b016a94f0ce3e78de8d94fbfee50`; `git rev-parse --abbrev-ref HEAD` -> `codex/dpo-implementation`.

## The cleanness of the paths that I will read

Evidence: `git status --porcelain -- <all the paths below>` -> an empty output (not one changed and not one untracked line).
Evidence: `git show HEAD:<index>` | sha256sum -> `5627c2d5…3967d2`, it matches the working file; `git show HEAD:<card>` | sha256sum -> `ba9c5cd1…1e99e`, it matches the working file. That is, a comparison "by hand", bypassing `git diff`, which is blind for this file (the attributes `text: unset`, `diff: unset` are confirmed by `git check-attr -a`).
Evidence: `git hash-object` (without `-w`) of the six evidence files = `git ls-tree HEAD` of the same paths, all six pairs matched (see the section "The evidence" below).

Limitation: this proves that I began with an untouched working tree; it proves nothing about the content of the files.

## The list of the directories of attempts (a checked fact)

Evidence: `ls -la experiments-v2/RP01-MICRO/P5301/results/` -> exactly one subdirectory: `attempt-0001` (created 30 October 09:17, changed 09:27).
Evidence: `find experiments-v2 -type d -iname '*attempt*' -path '*P53*'` -> four directories:
- `experiments-v2/RP01-MICRO/P5301/results/attempt-0001`: the only attempt of the results of the experiment;
- `experiments-v2/_runners/P53-BATCH-ATOMICITY-attempt-0001`: the logs of the build/launch (the output log, the error log, the return code, the tip);
- `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001`: the logs of the TRANSFER (the correction) that follows from this experiment, the first attempt;
- `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0002`: the same, the second attempt (the passport of a re-measurement of 9 November).

The conclusion: there is one attempt of the experiment itself. The "second" and the "third" directory in `_runners/` are not repeated experiments but the logs of the subsequent transfer; their content is analysed in questions 4 and 10.

## A remark on the work order

The work order names the source `experiments-v2/RP01-MICRO/P5301/src/`. Evidence: `find experiments-v2/RP01-MICRO/P5301 -type f` -> there is no directory `src/`; the source is `experiments-v2/RP01-MICRO/P5301/Program.cs` (1044 line feeds), the project `Experiment.csproj`, the launch wrapper `Run-Experiment.ps1`, the claim `execution.claim`. This is a defect of the setup (a wrong path), not a defect of the executor of the experiment.

## The fingerprints of the files that I will read

Format: sha256 · bytes · line feeds (LF) · carriage returns (CR, counted by `tr -dc '\r' | wc -c`) · the last byte.

### The index and the card
- `5627c2d50889226cbb705abeaa8eb784bcce8e0c75d6e2341db6172a5e3967d2` · 1180669 · LF=946 · CR=0 · 0a — `docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`
- `ba9c5cd1033121a91c513db54a53709f470e64f3d198c2e7da6214105311e99e` · 121489 · LF=475 · CR=0 · 0a — `docs/plans/replanning-possible-diffs/experimets/cards/P53-batch-atomicity.md`

The count of the card: `wc -l` counts the bytes 0x0A and gives 475; the last byte of the file is 0x0A (`tail -c 1 | xxd -p` -> `0a`), so there are exactly 475 lines and the file ends with a line feed; `tr -dc '\r' | wc -c` -> 0 carriage returns. This agrees with the measurement of the parent (475 / ends with LF / CR = 0) and is obtained in the same way.

### The evidence of attempt-0001 (sha256 · bytes · LF · CR · git blob id = HEAD blob id)
- `9bddc87ef58b3f457500379b26f5244b1e6e4622db825e8d84837479561c4157` · 14111 · 418 · 0 · `cc50be7b…` — `after.json`
- `e0b8567a8d7e9627ab6c4b1b5ed27daa50d83f6b41b5e07d2808ebd460fca814` · 47921 · 1347 · 0 · `69e5ffad…` — `arms.json`
- `72d051967ce71d7f75b9f7b8ffcc6c3d6c258b79e611b8f5a208802d793b57a7` · 10284 · 303 · 0 · `bf6c4a12…` — `before.json`
- `8bf7c1bbeac9422889b1735985ba539334b55443be37baf248262b8d1e082a62` · 9217 · 223 · 0 · `4ebfb54c…` — `metrics.json`
- `424c650b89b6f5f5a6855f30412a88bc045cffd529abdbe1d1c00f6a81a3cf54` · 24768 · 159 · 0 · `db4f4bfc…` — `report.md`
- `73ada8277d850db973b0bbf1d775255dae965c1ea395bef4482d8a383ec0060c` · 305 · 12 · 0 · `a4fd947d…` — `status.json`

### The source of the experiment
- `421ecfc6ac6aea1d8645cbc1b0841bbea2388fd7e0a89b0a0f5ec50083561a6e` · 64637 · 1044 · 0 — `experiments-v2/RP01-MICRO/P5301/Program.cs`
- `5163f4b37ae06be8102dd764336ad7d6f4c4ff83acad0129e2e34d248a953f65` · 2663 · 43 · 0 — `experiments-v2/RP01-MICRO/P5301/Experiment.csproj`
- `1804b41baec24ec5776aa25e410d3766aec23186ad159afba126f44e50bf7702` · 19271 · 285 · 0 — `experiments-v2/RP01-MICRO/P5301/Run-Experiment.ps1`
- `13f49e25be14bcdc9b049e77f02a6d8125a763ead4506b10454308420fd3d4c4` · 344 · 7 · 0 — `experiments-v2/RP01-MICRO/P5301/execution.claim`

The directories `bin/` and `obj/` are present on the disk but are not tracked (`git ls-files` -> 0 paths); they are not evidence, I will not read them.

### The register of the reconciliation of the fingerprints
- `1611672256da309c2bf4ef58cb5e704e2d521aaf6526cf0f73784cb33cb0d31d` · 50579 · 1119 · 0 — `experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json`

### The launch logs of the experiment (the directory `_runners/P53-BATCH-ATOMICITY-attempt-0001`)
- `9f0bf2cc…157da9` · 33747 · 128 · 0 — `build-attempt-01.log`
- `dbbe0df7…316c3f` · 41 · 1 · 0 — `head-attempt-01.txt`
- `9a271f2a…3ab86aa` · 2 · 1 · 0 — `run-exitcode-attempt-01.txt`
- `e3b0c442…7852b855` · 0 · 0 · 0: `run-stderr-attempt-01.log` (an empty file; the sha256 of an empty string)
- `649d36ac…6532d78` · 704 · 9 · 0 — `run-stdout-attempt-01.log`

### The logs of the transfer (the directories `_runners/FIX-P53-BATCH-JSON-attempt-0001` and `-0002`)
- `f1b2f662…c3d9c04` · 3 · 1 · 1 — `…-0001/01-new-tests-BEFORE-FIX-red.exitcode.txt`
- `8d07f672…a92aa2f` · 324247 · 1331 · 1331 — `…-0001/01-new-tests-BEFORE-FIX-red.log`
- `f1b2f662…c3d9c04` · 3 · 1 · 1 — `…-0001/02-existing-suites-BEFORE-FIX.exitcode.txt`
- `e61bcdb2…8ed06f1` · 143307 · 1352 · 1352 — `…-0001/02-existing-suites-BEFORE-FIX.log`
- `13bf7b30…1530354` · 3 · 1 · 1 — `…-0001/03-new-tests-AFTER-FIX-green.exitcode.txt`
- `0adde1cf…c807b` · 805143 · 1467 · 1467 — `…-0001/03-new-tests-AFTER-FIX-green.log`
- `f1b2f662…c3d9c04` · 3 · 1 · 1 — `…-0001/04-existing-suites-AFTER-FIX.exitcode.txt`
- `67ad265a…75cd5a` · 143362 · 1352 · 1352 — `…-0001/04-existing-suites-AFTER-FIX.log`
- `66c3a2b8…babf494` · 11086 · 170 · 0 — `…-0001/Run-TranslationBatchJsonTests.ps1`
- `6930c093…ace6536` · 7826 · 202 · 0 — `…-0001/receipts/01-before-fix/arm-A-receipt.json`
- `521ef691…c161d1c` · 8607 · 216 · 0 — `…-0001/receipts/01-before-fix/arm-B-receipt.json`
- `c43aae9d…c34047a` · 7823 · 202 · 0 — `…-0001/receipts/03-after-fix/arm-A-receipt.json`
- `64c29cb4…0bb90a55` · 13061 · 335 · 0 — `…-0001/receipts/03-after-fix/arm-B-receipt.json`
- `d26e021a…4aa4be16` · 7812 · 202 · 0 — `…-0001/receipts/arm-A-receipt.json`
- `758c262e…541ee0ee9` · 13071 · 335 · 0 — `…-0001/receipts/arm-B-receipt.json`
- `d8121aa7…916f61e1` · 4589 · 187 · 187 — `…-0001/receipts/candidate-checkpoint.json`
- `509d76bc…304ac12` · 5380 · 54 · 0 — `…-0002/passport-remeasure-2026-11-09.md`
- `01fdcb12…703c1824` · 7802 · 202 · 0 — `…-0002/receipts/arm-A-receipt.json`
- `4a4f759d…fc3a6ec5` · 13082 · 335 · 0 — `…-0002/receipts/arm-B-receipt.json`
- `905782b9…3e07df0` · 4585 · 187 · 187 — `…-0002/receipts/candidate-checkpoint.json`

The full sha256 of the logs of the transfer are given in a shortened form (the first 8 and the last 7 characters); the full values were obtained by the command `sha256sum` in one run and, if needed, are reproduced by the same command.

## What I did not do
- I launched nothing (neither a build, nor tests, nor the experiment).
- Not one git write command.
- I changed nothing outside the directory `experiments-v2/RP01-MICRO/P5301/results/claude-row53-20261110/`.
