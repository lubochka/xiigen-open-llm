# 00. The state before the work: the analysis of row Q054 (the experiment "phrase assembly and lost positions", P54-PRIMARY-01, subcase P54.1)

The date of the analysis: 10 November 2026. The role: an executor-checker (not an architect). Reading only; no build, no tests, no launch of the experiment, no call of a model. There are no Git write commands.

## The branch tip at the start

- `git rev-parse HEAD` → `bca8ef846fcaa2e8c6f841ed3a35c097e6f49fad`
- `git rev-parse --abbrev-ref HEAD` → `codex/dpo-implementation`
- `git status --porcelain` → empty (the working tree is clean).

## What I am going to check (the seven tasks of the work order)

1. The uniqueness and the authenticity of the attempt: the number of the directories of attempts, the prohibition of a repeat in the wrapper, the Git history of the evidence, the chronology claim → build → run → commit, a separate carrier of the return code.
2. An independent recount of all the numbers of the receipt, the summaries and the report from the raw data `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`.
3. The references of the report to the code: by the snapshot on which the experiment rested, and by the live tip.
4. The integrity of the bytes of the six evidence files, a comparison with the register of the reconciliation of what is published, the hash of the repository object by my own arithmetic.
5. The limits of the claim: observed / proven for the unit / generalisation / not measured / what the report denies / a check that there was no tailoring.
6. Whether a transfer is needed, whether it is already done, by which commits, which checks exist (without a launch).
7. The direct answer to the parent: "as it is", "an edit of the documents" or "a repeated experiment"; the tables of the defects of the report and of the setup.

## The fingerprints and the sizes of the files that I will read (before the work)

Counted in Python: the size in bytes, the SHA-256 of the content, the hash of the Git repository object as the SHA-1 of the string `blob <size>\0<content>` (my arithmetic, without a call to Git), the number of the bytes CR (`\r`) and LF (`\n`).

| File | Bytes | SHA-256 | Hash of the Git object (my arithmetic) | CR | LF |
|---|---:|---|---|---:|---:|
| docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md | 1 186 866 | 7bae6c72db207f98a7a2f5373666438d32eb3f39ca267a707760ba6c5d6a52c0 | b06d839717cbec5ce0209bbfdffd534bd17b1a5e | 0 | 946 |
| docs/plans/replanning-possible-diffs/experimets/cards/P54-phrase-composition.md | 157 104 | 4b37e7905cf09357aa5b788950e3b9ac12f9c4d8f1e31e32d6039acd78bfd347 | ab7a4d572aeca87b1c26bfe77d7fc6d486cab163 | 0 | 595 |
| experiments-v2/RP01-MICRO/P5401/Program.cs | 84 428 | 2ad6995d976929390fc90ff66232f5d06fb38801010267dddceb47c910e1fd82 | 85e34e99f3e2a3840c34ddd7ffb92ee5fd353ae1 | 0 | 1428 |
| experiments-v2/RP01-MICRO/P5401/Experiment.csproj | 2 930 | f724ccf43b2c41781abd850f9fe0d16be8910ab48d7e7b16413e1c0829912ab6 | f161d8387bf9028262b2fd626439f7830a253ebf | 0 | 47 |
| experiments-v2/RP01-MICRO/P5401/Run-Experiment.ps1 | 19 182 | 6290d526a14bd9a05ebdd4d34aef9227234a2fa020eae67b86790eb7f19c48fd | df791a7fae869025ec98c86397733ddd6d64f13b | 0 | 282 |
| experiments-v2/RP01-MICRO/P5401/execution.claim | 347 | 31ce8dba7100e00c36d3b48fa29d0f7d1b3fa4909c2b6f4667b7e26323b2ccc4 | dfbf28fe63c3f9c59430c1b9cede2e9645e4e807 | 0 | 7 |
| …/results/attempt-0001/status.json | 373 | 09ba1909e3d6a36f000ac789edec0ac64c64b40595afb73e998bdbe92efce3cb | 3ecca3a871498bd15f2dcdf767c77db823decbc3 | 0 | 14 |
| …/results/attempt-0001/metrics.json | 9 030 | c0cf7852c68b54d77834bc9d73d5b81e2edd1243f30dbf6571a7ba186e51d674 | 3e157fad9569b55b222a507271349401baba0904 | 0 | 213 |
| …/results/attempt-0001/arms.json | 16 526 | f65f13806f21e16696a0908845bd490655f14012dffbc99788dacc47d2822665 | 767c4c14ca65bd814539c01e62e94bdc6418f8c1 | 0 | 463 |
| …/results/attempt-0001/before.json | 8 560 | 720285226e6dac791f4fa437d789ebc22ed4b38627635838b6565c30147bb670 | 367bbf70683d53f63fddc142d13e1f6bf62a5a7f | 0 | 216 |
| …/results/attempt-0001/after.json | 10 383 | ac59882b0ea02d10cb8aeca7f3b5b9973dc2872f8b30188383c72b8ffece1099 | c33b844e9fb82556a8f58290aee0da73387f8dae | 0 | 209 |
| …/results/attempt-0001/report.md | 24 562 | 425d863ee7127ce177a5279bc505f9fca91254df7ff6342185a89512eb6dd100 | a3fcff4dd7756585123d9013747db857f7100452 | 0 | 157 |
| experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json | 50 579 | 1611672256da309c2bf4ef58cb5e704e2d521aaf6526cf0f73784cb33cb0d31d | 82221a8c2b6f59b26341e7a98f8101aa57919925 | 0 | 1119 |

All thirteen files exist. The number of lines of every file equals the number of LF (every file ends with a line feed): the card is 595 lines, the source of the experiment is 1428 lines, the wrapper is 282 lines, which matches the numbers in the work order.

In addition the logs of the run in `experiments-v2/_runners/P54-PHRASE-COMPOSITION-attempt-0001/` are read (five files; the fingerprints are in file 04).

## The code snapshots that I turned to (only by a reading with `git show <snapshot>:<path>`)

- `aab5e5143f2516b92b42ce82606759bb6b4ef0b2`: the tip at the moment of the run (the file `head-attempt-01.txt` of the logs of the run; the parent of the publication commit `70a1c2531132`).
- `d190722004b0bc45e4ef343e3824d84e343c0374`: the tip of the first reading of the product sources by the executor (`Run-Experiment.ps1`, line 52).
- `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`: the snapshot from the passport of the card (the card, line 66).
- `70a1c2531132e47a6d0f3d6ce5b4b25ec58cefd3`: the commit of the publication of the evidence.
- `b46d1af4c900e7dc1fb802165dc1d7808cce7648`: the commit of the transfer into the product (found by the card, line 17).
- `HEAD` = `bca8ef846fca…`: the live tip.

## The check of the measuring instruments (the rule "check the instrument and not only the file")

- The hash of the repository object counted by my arithmetic is compared for all six evidence files with `git rev-parse HEAD:<path>` and `git rev-parse 70a1c253…:<path>`: all six matched (see file 04). So the formula `sha1("blob <n>\0" + байты)` (plus the bytes) in my script is right.
- The number of CR is counted by bytes (`bytes.count(b"\r")`) and not through `grep -c`, which counts lines in this shell. The control case: `b"a\r\nb\r\n".count(b"\r")` = 2 (checked in the closing step, file 09).
- The index of the queue has the attributes `text: unset` and `diff: unset` (`git check-attr -a`), therefore I compared it with the repository not through `git diff` but by a comparison of the fingerprint of the working file with `git rev-parse HEAD:<path>` (it matched: `b06d8397…`).

## The directory of the record

`experiments-v2/RP01-MICRO/P5401/results/claude-row54-20261110/`: exactly seven files of the analysis. I create and change nothing else.

## The state AFTER the work (added at the end)

An honest reservation about the order: the fingerprints above were taken by the very first action of the analysis, before any reading, but the file itself is physically written together with the other six and not before them: this is a deviation from the request of the parent to write it first.

- `git rev-parse HEAD` at the end → `847bfc08e7df9245f3f49cd8c5585e51edcb725a`. **The tip moved** during the work: the old `bca8ef846fca…` is an ancestor of the new one (`git merge-base --is-ancestor`). Between them there are three commits (`a283881e66c`, `6283fe325f5`, `847bfc08e7d`, all on 10 November 08:50–08:58+02:00) that changed exactly one file, `docs/plans/replanning-possible-diffs/claude-transfer-benefit-filter-2026-11-10.md` (+131 lines). Not one of them touched the directory of the experiment, the card, the index, the register of the reconciliation or the product.
- Repeated fingerprints: all 13 files of the table above and 5 logs of the run: **18 of 18 without changes** (the SHA-256 equal those taken before the work). On the new tip the hashes of the objects of the six evidence files, the index, the card, `Program.cs`, `Run-Experiment.ps1` and the register of the reconciliation equal those that were on the old one; row 254 of the index is the same (471 characters); `TranslationTrainedUnits.cs` on the new tip has the same fingerprint `bcc71dfc8ad2…`, the branch of the planner is on the same lines (1013, 1043, 1050, 1122); `TranslationPhraseCompositionPlanner.cs` is the same (`bfad2346ff28…`); the commit of the transfer `b46d1af4` is an ancestor of the new tip. **The conclusions of the analysis hold on both tips.**
- `git status --porcelain` at the end: `M Tests/ExperimentFixes/TranslationPhraseCoverageLearningTests.cs` is an edit of another executor (the transfer `FIX-P54-PHRASE-COVERAGE`), not mine: in the repository the file has the fingerprint `1f72c02657fa…` on both tips, in the working tree it is now `8513e50613d9…`; `?? artifacts/fbe/FIX-P54-PHRASE-COVERAGE/` is an untracked directory of the same executor, I did not look into it (the names of its files reached me only in the output of `git status` and are not used as evidence); `?? experiments-v2/RP01-MICRO/P5401/results/claude-row54-20261110/` is my directory, all the files have LF line feeds, without CR.
- In my directory there are eight files: `00-pre-work-state.md`, `01-card-and-evidence-read.md`, `02-numeric-recheck.md`, `03-code-reference-check.md`, `04-byte-integrity.md`, `05-claim-boundaries.md`, `06-transfer-candidate.md`, `09-findings.md`. The work order lists by name exactly these eight names (the numbering 00–06 and 09), while calling the list "exactly seven files": in the work order the count and the list differ by one; I wrote all eight named ones and nothing beyond the list.
- Outside my own directory I did not change a single byte: the only change of the working tree besides my directory is the file of the checks and the directory `artifacts/fbe/…`, both belong to the parallel executor, of which the work order warned in advance.
- The check of the CR instrument: `b"a\r\nb\r\n".count(b"\r")` = 2: the counter counts exactly the CR bytes and not lines.
