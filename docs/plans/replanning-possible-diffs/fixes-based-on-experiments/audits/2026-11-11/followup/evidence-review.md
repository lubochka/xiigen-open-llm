# Independent check of the evidence block B05–B09

Date: 11 November 2026. Checker: `/root/skills_scope`.
The slice of the sources: `lubochka/llm_mvp_core@55cfd9d00bbebdeae04da7c505b84d0b1cb9b747`.

**Result:** the main claims of B05–B09 are confirmed within the named limits. A repeated parse of the saved journals confirms 501 red lines and 94 skips, and a direct parse of the three historical TRX files confirms the move of 21 checks from red to green with 15 remaining red. The numbers are not a new run of the current product. In addition, a substantial limit of the existing summarizer was found: the absence of the named TRX allows taking the numbers from the journal and keeping the state `COMPLETED_*`.

Production code, tests and the original evidence were not changed. Commit/push, training, new Predict/Flow/Load, a .NET/PowerShell run and process management were not performed. Everything written here is an audit and a draft of a future addressed repair.

## Reproducibility of my check

- [The portable recount script](recompute_evidence_followup_portable.py) was read before execution; it uses only the Python standard library, reads the saved files and writes one new JSON. It has no subprocess, network or model calls. It takes the mandatory `--core`/`--output`; all 50 expected blob SHAs are built in, and local fetch logs/tree manifests are not needed.
- [The full recount with fingerprints](evidence-review-portable-recomputed.json) contains 50 inputs: size, SHA256, Git blob SHA1, match with the pinned source. The SHA256 of all 50 inputs were re-checked after reading; no changes were found. The portable version gave the same evidence fields as the original scratch recount; only the hash of the script itself differs.
- The three guard TRX files were obtained in full and checked against the Git blob SHA1. The main `full-suite.trx`, 22 273 912 bytes, blob `b991fcbcc58e067bd45555a74b95604726987da9`, **was not obtained**: two attempts of `fetch_blob` ended with `Transport closed`. The empty response was not treated as an empty file. The main result is confirmed by console lines and compared with the author's derived JSON, not by an independent parse of this TRX.
- The 31 text files of ROW124, 2 659 109 bytes, were obtained in full; all blob SHA1 matched. The binary LFS objects, the repository history and the current restoration were not scanned.
- In my first intermediate parse of the empty TSV files, the line `# empty` was counted as a record. The parser was corrected before the report: comments are excluded, both lists contain 0 records. This is an error of my recount, not a new error of ROW124.

Repeat: `python path/to/recompute_evidence_followup_portable.py --core /path/to/llm_mvp_core --output /path/to/new-evidence-review.json`. The command recounts the already downloaded inputs; it does not download the repository and does not reproduce native execution. The output is created through an exclusive `open("x")`; a repeat with an existing output was checked and gave exit 2 without overwriting. Python `-O` is rejected so that the mandatory assertions cannot be disabled. The original script from the received package was read but not run and not changed; the new recount does not replace its old source pin. The original scratch result is also preserved, not overwritten by the portable version.

SHA256 of the portable script: `69b5880526fd2cdf294312801035d83f95dcbbf91891f9c2910ca891101969b3`; JSON: `64816495e77c3918a9f510db25016e90edbb44a2ee9d2b1a54d83ecd3059e72a`.

## B05 — an unpublished attempt does not yet mean a free one

**Status: confirmed by the source. Tag: BLOCKING for a new claim about the safety of attempt ownership.** This is not a ban on continuing the documentary audit.

[ExperimentEvidenceSink.cs, lines 137–180 and 252–283](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/ExperimentEvidenceSink.cs#L137-L283) returns `false` on a successful `git ls-files` and `trackedCount == 0`, after which `ForDeclaredDirectory` keeps the original directory. `WriteTextExactly` calls `File.WriteAllText`; the analogous binary method uses `File.WriteAllBytes`. Whether the disk is non-empty is checked only when Git is unavailable. Consequently, two assignments of one not yet tracked directory are permitted to write the same names. The protection of published files exists and is not denied.

The boundary of the moment of reservation was checked separately. In [P52, lines 137–150](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L137-L150) the sink is created lazily; `ColdPanel` and both `RunArm` are called at 379–385, the first write is at 447. In [P58, lines 590–619](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L590-L619) `TrainBatch` stands at 612, the first write at 619. Moving the check only inside the first `WriteEvidence` will not ensure a refusal before preparation and training.

The whole of [ExperimentEvidenceSinkTests.cs](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/ExperimentEvidenceSinkTests.cs) was read. Four checks cover the published directory/redirect, an explicit refusal, a new never-published directory and byte accuracy. They do not present an occupied unpublished attempt, a race of two owners, a repeat after a crash or a closed attempt.

**Repair:** assign exclusive ownership as a separate action before fixture/prep/Train; record a consistent identity of the attempt, of source/config and of the chosen runner/filter; pass the returned owner token to the later writers. A foreign non-empty directory, a foreign claim and a closed attempt give a refusal or a new root without deleting the former data. Internal repeated writes are allowed only to the owner of an unclosed attempt. `ResolvePath` must also keep the root boundary: now lines 196–207 return `Path.Combine` without an independent containment check. This is a boundary requirement, not a claim that an external attacking call was found.

**Minimal proof of the future repair:** two sequential and two concurrent owners of one path, a non-empty untracked path, a tracked path, a repeat after an unfinished attempt, a sealed attempt; the old hashes unchanged; refusal before the preparation/training counter. All this first on an artificial writer without a model. The number of test names does not replace a check of the listed branches.

This is above all a **non-fulfilment of an already existing contract**: `03-test-and-execution-contract.md`, section «Clarification of the audit: 9 November 2026», items 2–3 already require a unique root, exclusive creation and concurrency. The new clarification must close the moment of reservation and the notion of the owner, not present all former requirements as having been absent.

## B06 — the measurement receipt and the result of the external run

**Status: confirmed by the source; the former charge against P58 about literals is withdrawn. Tag: BLOCKING for whole-run acceptance.**

| Carrier | What is really visible in the pinned code | The limit of the conclusion |
|---|---|---|
| P48 | [Line 938](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs#L928-L939) prints the literal «2 из 2, код возврата 0» (2 of 2, exit code 0). The file has 7 `[Fact]`; the report is written at 670, the final assert at 677. | The local numerical verdict is already computed honestly. The build/discovery/whole-class figures in particular are not measured by this text. |
| P52 | [Lines 524–545](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L524-L545) write `COMPLETED`, `exit_code = 0`; [718](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L712-L736) prints «2 из 2» (2 of 2). There is a second independent `[Fact]` at 735. | Having two tests does not give one of them knowledge of the other's outcome and of the end of the process. |
| P49 | [699–728](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P4901FinitenessGovernedWarmStartTests.cs#L699-L728) save `COMPLETED`; the checks of the number of updates, of four hashes and of the negative controls continue in 921–970. | The completeness of obtaining the readings may be true; the completeness of the whole technical check is not yet known. It is not proven that the specific published run failed afterwards. |
| P58 | [ComposeStatusPayload, 925–958](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L925-L958) takes execution/exit/problems from the validator. The write is at 901–909, the last assert at 913; the class has 16 `[Fact]`. | The literals are already corrected; a negative check of the payload exists in 1583–1618. The measurement receipt is not the actual process exit or the result of the 16 tests. |

**The existing common runner was found, not declared missing.** [run-test-batches.ps1, 338–381](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/tools/test-batches/run-test-batches.ps1#L338-L381) distinguishes `INCOMPLETE`/`FINISHED`, reads the journal and returns the real code of the WSL child. Lines 447–482 keep a non-zero exit; a bounded stop may return 0 in the standard way while explicitly remaining incomplete. Therefore `exit 0` by itself does not mean full acceptance even here. The 312 KB shell runner was not read in full in this work order; readiness of the whole lifecycle is not claimed.

**An additional checked limit of B06:** [summarize-test-batches.ps1, 520–557](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/tools/test-batches/summarize-test-batches.ps1#L520-L557), when the named TRX is absent, does not get `$counts` and then takes them from the journal. `COMPLETED_*` does not increase the open count and is counted as readable. This proves that a summary from the journal alone is possible, but not that such a substitution happened in the former published run. Without an additional contract this summarizer must not be assigned as the final proof that the raw exists. The positive part already exists: lines 331–361 count NotExecuted from the physical TRX rows and warn about a wrong header.

**Repair:** keep the model/scientific measurement receipt independent. A single outer finalizer, after the end of the child and the collection of the needed results, publishes a run receipt with the actual exit, source/assembly/config/filter, start/end, hashes stdout/stderr/TRX, the expected set and the set actually executed. A negative scientific hypothesis can be a correct completed measurement; technical completeness and native acceptance are counted separately. Do not restore a missing/unreadable TRX numerically from the journal for the claim «checks passed»: show `NOT_PROVEN_RAW`, the source of the available numbers and the open remainder. Basic engineering cases: a late failed assert, a nonzero child, a crash, a timeout, a missing/damaged TRX, a missing required test, a correct bounded stop and a full successful set. The finalizer does not need a model for this check.

## B07 — 501 red lines do not mean the full current suite

**Status: the numbers are confirmed in the saved sources; a correction of the report already exists. Tag: INFORMATIONAL.** It is not passed off as a new unremoved defect of the product.

`artifacts/fbe/FULL-SUITE-20261110/attempt-0001/full-run.log` independently gives 501 `Failed` lines, 94 `Skipped` lines and the final line `Passed: 13751, Total: 14346`. The sum 13 751 + 501 + 94 = 14 346 is consistent. The multiset of the names of all 501 failures matched `counts-two-ways.json`; there are 167 distinct failing methods. There is a literal line `Test Run Aborted.`. `run-exit.txt` records `RUN_EXIT=1`.

The author's JSON contains `way_a_tally.NotExecuted = 94`, `way_b_counters.notExecuted = 0`, `two_methods_agree = false`. The raw XML origin of this header cannot be independently confirmed here without the main TRX; this is explicitly derived evidence. 342 failed rows belong to one class `CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests`. This is a grouping, not an established common cause of the 342 failures.

A sufficient wording: «in the unfinished historical run 501 failed, 13 751 passed and 94 skipped were registered; the full expected coverage and the current result are unknown». The lower bound refers to the registered failures of that run. The 21 repaired guard results must not be subtracted from it to declare a current 480. A new technical check must link discovery/required cases with the executed rows of the same build and reflect unavoidable skips and incomplete separately.

## B08 — the guard repair worked, 119 classes remain without an explicit family

**Status: confirmed by three raw TRX files and the current static matching. Tag: BLOCKING for a claim of full classification of the suite.**

| Historical file | Physical UnitTestResult | Passed | Failed |
|---|---:|---:|---:|
| `guard-mutation-reverse.trx` | 60 | 24 | 36 |
| `guard-after-fix.trx` | 60 | 45 | 15 |
| `guard-after-restore.trx` | 60 | 45 | 15 |

The name sets match without duplicates. Fix and restore have the same outcome for each name. Transitions: 21 Failed→Passed, 15 Failed→Failed, 24 Passed→Passed, 0 Passed→Failed. All 36 mutation messages contain `TargetFramework` and `.kiro`; after the fix these signs are absent, and all 15 remaining contain `new_test_class_without_strong_batch_signal`. 119 distinct classes were extracted from these messages; they exactly match the separate saved list.

`tools/test-batches/batches.tsv` contains 33 physical lines, 31 of them for the main DLL. Under the rules of [TestSuiteBatchManifest.cs, 1834–1862 and 1932–1941](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/TestSuiteBatchManifest.cs#L1834-L1862) none of the 119 classes has a suitable positive `FullyQualifiedName~` signal. This is a static check of positive terms, **not a new discovery and not an execution of the C# first-match scheduler**. 119 is not equal to the number of tests/methods/failures and does not mean that all these tests were never run at all.

**Repair:** concretely distribute the 119 classes into meaningful families, keep explicit positive prefixes, the DLL, the first-match order and the resource/platform limits. Do not add to the legacy weak baseline for the sake of a green guard. Reconcile the added assignments with an independent actual list of classes and check overlaps/remainder. In the future acceptance, separate the synthetic parser/mapping tests from `ActualRepositoryInventory`: the latter depends on the full working copy and is by itself not available from selectively downloaded sources.

## B09 — the fallback on an empty result does not distinguish the absence of a solution from its breakage

**Status: confirmed by the source; a conditional path. Tag: WRITE-TIME in the future addressed repair of the inventory.** This is not evidence that the current healthy root `.sln` has already gone into the fallback.

[TestSuiteBatchManifest.cs, 2007–2062](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/TestSuiteBatchManifest.cs#L2007-L2062) calls a recursive scan when `declaredProjects.Count == 0`. Such a zero arises not only when `.sln` is absent: an existing file may have no recognised `Project(` lines, or all its `.csproj` may be missing on disk. The comment «an empty list means that there is no solution» is broader than the code. Then the wide traversal sees nested projects again; the limitation of the standard solution path is not refuted.

**Repair:** return a structured result `solution absent / declared / invalid`, not only a list of existing projects. Allow recursive discovery only in an explicitly chosen synthetic-root mode without a solution. A solution that exists but is unusable is a diagnosable error with the source path/line and the missing target. Keep the synthetic positive cases without a solution. Minimal check: a healthy solution with a nested foreign copy, an explicit synthetic root without a solution, an existing malformed solution, all declared targets missing, a mixed valid/missing target. Neither foreign copies nor missing declared projects may silently change the scope of the inventory.

## ROW124 — the count of the evidence is checked, the binary operation was not repeated

**Status: the consistency of the published proof is confirmed; repetition of the transformation and restoration UNVERIFIED. Tag: INFORMATIONAL.**

From `artifacts/fbe/ROW124-CLASS-PROOF/attempt-0001/`, `pointer-pairs.tsv`, all 16 `batch-*-detail.tsv`, the summary and the bucket table were joined again. Result: 6 201 unique paths, 2 027 distinct object pairs, 6 201 recorded verdicts `PROVEN`, 622 840 stripped bytes. For each row, pre size, delta, removed bytes and result size matched. The batch sums and the 255 buckets matched the details; other classes/missing objects in the saved lists: 0. Among these 6 201 paths there are 0 under `training-artifacts/`.

The author's method of proof: transform the pre object, stripping `0x0D` only before `0x0A`, keep a lone `0x0D` and compare the SHA256 of the result with the present pointer oid. The proof refers to the pair of commits `68f0ce4949958b6d560b1630626fdfcc2af8f0dc` → `187b54b8844a3cdce7d6c931afe0aa7dca67d9a0`, not to the moving HEAD. 39 added paths are outside this proof. The README separately records 18 checks of the method and 7 objects checked with a second instrument; here the text of these receipts was re-checked, not the 7 objects themselves.

**The limit of usability of the proof:** the full 31-file text package has no source executable streaming-transform script, and the detail contains `PROVEN`, sizes and `result_bytes`, but not a computed output SHA256 for each unique pair. Therefore a new auditor can independently confirm the composition and arithmetic of the receipts, but cannot repeat from them the execution of each hash comparison without the source objects and the method. This is not a refutation of the former result. A separate future restoration needs an immutable method source/hash and a separate per-pair record of pre oid, expected oid, the actually computed oid, sizes/bytes removed; after the restoration, its own reconciliation of the final state. CR must not be inserted before every LF: the original operation is irreversible without the original, and a lone CR must be kept.

This audit did not perform a restoration; the fact that no restoration exists now is not proven either. The historical README says only that its work order did not perform a restoration.

## Short ready insertions into the common contracts and cards

These insertions are proposals to the parent for editing the documentation. I did not put them into the repository files. They clarify the current requirements, do not assign new scientific repetitions and do not change the saved measurements.

### `fixes-based-on-experiments/03-test-and-execution-contract.md`

> Clarification B05/B06, 11 November: carry out the already current contract of an exclusive root before fixture/preparation/Train, not at the first lazy `WriteEvidence`. A zero tracked count does not prove that the directory is free. The start of an attempt issues an owner token; later writes and the closing accept only this owner. The scientific measurement receipt is separate from the outer run receipt. The latter is created after the child exit and the check of the required discovery/actual results, and contains the actual exit and the hashes of the raw. With a missing/damaged TRX, journal counts are allowed only as an explicitly marked incomplete summary, not as proof of a native PASS. The mechanism is first checked with an artificial child/writer without a model: collision/concurrency/restart, late failure, crash/timeout, missing raw/required case, complete positive case.

### `fixes-based-on-experiments/04-evidence-and-novelty.md`

> Clarification B05–B07/ROW124, 11 November: distinguish publication, occupancy and ownership of an attempt. A historical input is immutable regardless of the Git tracked flag; a new output gets an owner identity and is separated from the input before the preparatory actions. In each record, state the level of proof: source inspection, independent raw parse, recount of a derived receipt, new native execution. 501/14346 refers to the aborted historical run; 6201/2027/622840 were independently reconciled here against the saved tables, without repeating the binary transform and without claiming a restoration. For a later binary proof, store the source/hash of the measuring tool and the actually computed hash for each unique pair, not only the result PROVEN.

### `experimets/cards/P48-weighting-curriculum.md`

> Technical acceptance B06: remove from the report created inside the test the literals build/discovery/«2 из 2» (2 of 2)/process exit. Keep the numerical verdict with its own scope. The actual composition of checks is determined by fresh discovery and the outer finalizer; the current source contains seven Facts, but this is not proof that seven were executed. A late failure and the absence of one mandatory case do not give a whole-run PASS. Do not repeat the scientific arms for the sake of correcting the reporting; check the mechanism with an artificial child.

### `experimets/cards/P52-semantic-annotation.md`

> Technical acceptance B05/B06: a reserved attempt before cold/setup/RunArm; do not count an existing untracked path as free. The internal status/report do not assert the outcome of the second independent Fact and the process exit. After the child, check both mandatory cases against the actual results; a late error, a crash or a missing result leave the run incomplete/failed. The scientific fields and the already measured limit of the constant answer must not be replaced by this technical check.

### `experimets/cards/P58-feedback-learning.md`

> Technical acceptance B05/B06: keep the already corrected `ComposeStatusPayload` from the validator and its negative control; do not bring back the old charge about literals. Owner/root is allocated before setup `TrainBatch`, not at `setup-probe.json`. The validator exit is the result of the measurement contract; the actual process exit and the completeness of the class of 16 current Facts are established by the outer finalizer. A negative/zero scientific result can be an honest completed measurement and does not replace proof of technical completeness.

### B08/B09 — the addressed item of the inventory repair plan and the common §03

> At the pinned `batches.tsv`, the 119 saved classes have no explicit positive signal; the 15 failed checks reflect this remainder, not 15 classes. Assign families/positive prefixes with the DLL and the first-match order, keep the resource/platform requirements, do not extend the weak baseline for a PASS. The scanner returns separate states of an absent, a correct and a damaged solution; the recursive fallback is available only for an explicit synthetic root without a solution. The future acceptance contains valid/foreign-copy, synthetic/no-solution, malformed, all-missing and mixed-target cases; the native current suite remains UNRUN until a separate proof.

P49 follows the same common outer finalizer contract; its separate scientific wording about overlap is checked by the parent and is not part of this work order.

## Check of the claim and of the sufficiency of the audit

- DRAFT `codex-followup-01-scope.md` was checked before the continuation: correct pinned SHAs, plan-only scope, no native PASS issued. The link `../../../claude-audit-board-2026-11-11.md` resolves correctly. The verdict was PASS only for the checkpoint of sources/scope.
- The original received package had no finished list of 13 findings, so the initial matching was not built. During this check a parallel publication of the former session appeared: core `d9fc526b61a11312baefef5b1246064552bc4c85` and planning `3fb0519e4a37e72bcf65b4dde85bab154d23511f`; the parent confirmed that the final 13 findings exist and is reconciling them with the board. I did not check this new final result here. The ground of this evidence work order is B05–B09 and the explicitly named additional limits; the final claim «the list of 13 is absent» was withdrawn before hand-over.
- Most mechanical requirements of B05 were already written in §03. After the audit they need to be linked with the actual writer/entrypoint and the negative branches; an additional general slogan will not correct the error. This is a specific correction of the former completeness of the review, not a revision of the existing successful raw results.
- A next, broader audit could find other writers that bypass the sink through a direct path/copying, symlink escape, lock recovery errors and a race at closing. Checked here: the sink and the four named callers, source fragments of two wrapper/summary, three guard TRX files and the limited ROW124 proof. A full sweep of all writers and of the shell lifecycle was not performed and is not claimed.
- No raw was edited. The new report carries relative paths, names of checks, numbers and fingerprints; a full check of the content of the historical raw for secrets was not performed in this work order. I do not propose a repeated publication of the raw journals.

`skill_load_status`: the current `audit-protocol`, `code-examination`, `experiment-design`, `test-integrity`, `test-failure-triage`, `human-readable-architecture-audit`, `human-communication-GLOSSARY` and contracts 45/46 were read in full. `AGENTS.md` was read partly by its applicable sections, I did not read it in full; I did not read `CLAUDE.md`. The main scoped instruction review is performed by the parent. The architecture and human-readable requirements were applied to this limited evidence work order; UI dual-path and the old 30/50-pass DPO protocol of another owner are not declared performed and do not replace its scope.

`subagent_id_or_NONE: /root/skills_scope`. Product repair and new acceptance **UNRUN**. The documentary work order is handed to the parent for the common plan and the addressed edits of the cards.

## Editorial note of the publication

The parent moved this review to the common followup directory and updated the relative links/the command to the portable version of the script. Numbers, source pin, limits and the author's conclusions are preserved. The portable script rejects a repeat with an existing output; the two original recounts gave the same evidence fields. No new product repairs were performed by this move.
