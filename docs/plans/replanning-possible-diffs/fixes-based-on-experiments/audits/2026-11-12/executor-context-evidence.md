# Evidence for the correction of the executor context, 12 November

**The current documentary edit after the remark about the ban on transfers is a [separate check below](#current-doc-repair-20261112).** The saved 73/73 and the former full load of skills belong to the previous QA, not to a new execution of this edit.


The initial documentary check is based on two user attachments and core `bb1c647166aa738530275a8fbadb214a869aed27`. The [corrected instructions](executor-context-and-index-repair.md) supplement the existing R01–R11. The sections below, up to the repeated QA, describe the historical reading of saved results, not new runs. The later direct requirement of the user assigned a full rereading and a fresh QA; its result is counted separately.

## Saved TRX: exactly the results of the cases were read

Directory [attempt-0002/results](../../../../../../artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0002/results). Worker `/root/nov12_attempt_contract_review` parsed the XML and the scope of classes; the parent independently read eight XML files through XmlNamespaceManager, a sample of `/TestRun/Results/UnitTestResult` and `ResultSummary/Counters`.

| File | Total result rows | Passed | Failed |
|---|---:|---:|---:|
| run-A-experiment-classes.trx | 27 | 27 | 0 |
| run-B-translation-classes.trx | 36 | 36 | 0 |
| run-C-prompt-timing-sink-classes.trx | 13 | 13 | 0 |
| run-D-ownership-green-with-marker-test.trx | 10 | 10 | 0 |
| run-E-final-source-callers-and-ownership.trx | 86 | 86 | 0 |
| run-F-final-green-after-mutations-reverted.trx | 86 | 86 | 0 |
| mutation-marker-build-intent-removed-red.trx | 10 | 9 | 1 |
| mutation-refusal-text-not-separated-red.trx | 1 | 0 | 1 |

In the first mutation `ExperimentAttemptOwnershipTests.OwnerMarkerBindsTheRunToItsAddressAndCircumstancesInEveryBindingField` fails, in the second `SingleShotEvidenceFileIsNeitherOverwrittenNorLeftHalfVisible`. The full namespace is `LlmFromScratch.Tests.ExperimentFixes`. The final summary is not one more test. These results do not prove the real ACL branch, two OS processes or the full suite. The note in the executor's report about the DLL coincidence is not presented here as an independently established link between all sources and binary files.

## Sources and limits

| Section | Fact read | Requirement for the next assignment |
|---|---|---|
| [P58:145](../../../../../../Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs:145),160,593,612,619 | Lazy creates the sink at the first WriteEvidence; before that there are a cold read and the setup TrainBatch | The early owner is proven at the real entry, not only by the synthetic OwnThenTrain |
| [Sink:484](../../../../../../Tests/ExperimentFixes/ExperimentEvidenceSink.cs:484),392–420,439–474 | CompleteAttempt writes completion; the other channels do not check the closed state | One lifecycle of all writers; a ban after the seal, including the bypass path |
| [Sink:523](../../../../../../Tests/ExperimentFixes/ExperimentEvidenceSink.cs:523),566–579 | Directory.CreateDirectory before try; the file-write UnauthorizedAccess is wrapped | Separate the mkdir/file refusal; do not declare both runtime-checked on the basis of one catch |
| [Sink:644](../../../../../../Tests/ExperimentFixes/ExperimentEvidenceSink.cs:644) | OrdinalIgnoreCase is applied unconditionally | A control of supported case-sensitive FS and an explicit reparse/symlink policy |
| [Ownership tests:176](../../../../../../Tests/ExperimentFixes/ExperimentAttemptOwnershipTests.cs:176) | A race Thread/Barrier of one process | Two independent OS processes are a separate, not yet proven case |
| [DpoStepVectorTimingTests:298](../../../../../../Tests/DpoStepVectorTimingTests.cs:298),128–132 | NewRoot creates GUID subdirectories; the caller has direct writes | One invocation root with distinguishable case subdirs and a manifest of the saved evidence |

The paths/lines reflect the bb1 that was read, not eternal numbers. At the start there was someone else's unfinished `artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0002/review-2/`; its files are not a result of this session and are not used as an accepted review.

## Why the coverage is not equal to «all callers»

The worker took a source-reference inventory: 25 C# files = sink +2 helper-test files +22 others. Of the 22, two use only IsPublishedEvidenceDirectory; 20 call the factory. E/F have 12 ordinary classes; 8 factory callers are missing. The parent confirmed the existence of the eight addresses through rg, correcting an initially wrong assumption about the Tests directory without ExperimentFixes.

| Factory caller outside E/F | Source address |
|---|---|
| ProbeNeuralNetworkGradientTests | [616](../../../../../../Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs:616) |
| TranslationBatchJsonLearningTests | [643](../../../../../../Tests/ExperimentFixes/TranslationBatchJsonLearningTests.cs:643) |
| TranslationBatchTypeMismatchRollbackControlTests — a separate class in the file TranslationBatchTypeMismatchRollbackTests.cs | [763](../../../../../../Tests/ExperimentFixes/TranslationBatchTypeMismatchRollbackTests.cs:763) |
| TranslationExactTopicMemoryTests | [664](../../../../../../Tests/ExperimentFixes/TranslationExactTopicMemoryTests.cs:664) |
| TranslationLateCorrectionAnnotationConsistencyTests | [602](../../../../../../Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs:602) |
| TranslationRequiredWholeTermLearningTests | [662](../../../../../../Tests/ExperimentFixes/TranslationRequiredWholeTermLearningTests.cs:662) |
| TranslationSourcePolarityLearningTests | [1073](../../../../../../Tests/ExperimentFixes/TranslationSourcePolarityLearningTests.cs:1073) |
| TranslationWordRoleConsistencyTests | [742](../../../../../../Tests/ExperimentFixes/TranslationWordRoleConsistencyTests.cs:742) |

This is the limit of the chosen acceptance, not eight proven regressions. The future caller manifest must not be replaced by the old number 13, and a scientific repeat of all classes must not be assigned without analysis.

## Check of the new instructions

The same worker completely read the new document and the new blocks 03/90/120/46/P48/P49/P50/P52/P58. Found and corrected: mixing DRAFT with an accepted package; unstated units of the source-derived expenses main/class. Confirmed: the preservation of the allowed QA, the distinction of the actual terminal from the inner report, the Lazy/ACL limits. This is an addressed review, not a full new audit of the product.

**Historical non-fulfilment before the repeated QA:** the full personal reading of AGENTS/CLAUDE and of all mandatory skills was completed neither by the parent nor by the former worker. The parent then completely read local AGENTS, RTK, prompt-patch-authoring, test-failure-triage, systematic-debugging and human-communication-GLOSSARY; the other large instructions only partly. Machine reading and indexing are not a full reload. This is the former error, not the current status of the repeated QA below.

A later change of the parallel line: after the verdict «NEEDS MENDING» of the second review, the executor corrected the expected source, clarified 11 fields instead of 6 and withdrew the unconfirmed claim about DLL bb1. This is already published in `ce245ae2d3a` of class ACCEPT. The parent read the commit text, `ExperimentEvidenceSink.cs:785–786` (override through XIIGEN_EVIDENCE_SOURCE) and test:683–702 (override/fallback). The environment values were not read. The later results of attempt-0003 were not recomputed by this documentary session and are not presented as its new native PASS. CTX12-ENV was added to the context. The current board of the parallel author assigns a check of eight additional callers, then early capture and an explicit completion of the attempt; the index was brought into line with this queue. The name ACCEPT by itself does not prove the completion of the confirming review and does not close the whole F03.

Commit `ce245ae2d3a` also included 22 documents of this session through the shared Git index. Its text separately attributes these documents to another participant and does not declare them checked by the F03 executor. Later clarifications are published by our separate documentary edit. Our own temporary top note on the shared board was removed; all changes of the parallel author are kept. That author's code, protocol, review-2 and current board are not included in our separate documentary edit. `git add --all` does not mean authorship of all prepared files.

In the initial documentary phase, no new C# builds, tests, models, Save/Load or scientific experiments were run. This limit does not apply to the later assigned repeated QA. The old scientific raw is kept.

## Check of the documentary delta before publication

After reconciliation with `ce245ae2d3a`, 24 changed documents were checked: 22 in core and 2 in planning. In their links, 1517 distinct local addresses were found; no missing files, wrong checkable Markdown anchors, conflict markers or decoding errors were detected. `git diff HEAD --check` for our paths ended with code 0 in both repositories.

The comparison with bb1 confirmed: all 124 unique anchors `work-*` are kept in the former order; all 131 rows with Q numbers are unchanged. There is a single current `executor-next`. This is a check of the preservation of the registries, not a repeated subject acceptance of each work. Worker `/root/nov12_attempt_contract_review` additionally pointed to the old first step in the README and at the end of the plan R01–R11. In that slice, a run of the eight callers was assigned; after its publication in 6b523, the current queue was corrected to the remaining R01. The clarification Train=0 does not extend to the training preparation of these classes.

## Repeated check at the user's direct requirement

The parent `/root` personally completed the full reading of local AGENTS, the canonical `C:/Projects/llm_mvp_core/AGENTS.md` and `CLAUDE.md`, `C:/Users/usr01/.codex/RTK.md`, and also of the following files in `C:/Projects/llm_mvp_core/docs/skills/`. This is the list of the text actually read in the current repeated QA; truncated outputs were read to the end in separate ranges. It does not replace the build and does not claim a reading of all other files of the directory.

- Architecture and plan: `task-slice-golden-rule-SKILL.md`, `architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`.
- Code and checking: `generated-code-review-SKILL.md`, `code-examination-SKILL.md`, `code-execution-SKILL.md`, `integration-testing-SKILL.md`, `three-level-verification-SKILL.md`, `verification-before-completion-SKILL.md`.
- QA and debugging: `qa-session-type-SKILL.md`, `test-integrity-SKILL.md`, `test-failure-triage-SKILL.md`, `systematic-debugging-SKILL.md`, `debug-session-SKILL.md`, `bug-to-tests-SKILL.md`.
- Experiment setup: `experiment-design-SKILL.md`, `improvement-measurement-SKILL.md`.
- Order and communication: `prompt-patch-authoring-SKILL.md`, `output-readability-gate-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`, `conversation-intent-and-self-reflection-SKILL.md`.

The operational executor `/root/fresh_native_qa` receives the limits of the assignment from the parent; it does not attribute the parent's personal full rereading to itself. Its own reading of the QA skills and sources is reflected in the report of the attempt. The previous conclusion «reading not completed» was true for the previous phase and was corrected by action now, not by renaming the former partial reading.

**Check of the later result 6b523:** the parent parsed `attempt-0004/results/run-01-eight-unverified-callers.trx` and `run-02-supplementary-control-class.trx` directly from the XML. Obtained 51/51 and 3/3; failed/skipped/aborted0, Counters match UnitTestResult. All five saved exitcodes of the build/discovery/runs equal 0. This is a repeated reading of the published result, not our new run.

**Correction of the author's own error:** the file name `TranslationBatchTypeMismatchRollbackTests.cs` was used as the name of the calling class. In the source at 6b523, the main class is declared at line 368, the control class at line 561, and the factory call at line 763 belongs to the control class. The commit 6b523 itself acknowledges this defect of the initial filter and keeps the separate 3 checks. Therefore the caller map, CTX12-SCOPE, contract 03 and QA46 were updated; the current indexes no longer assign the completed 51+3.

**Repeated reading of the experiment numbers:** 25 historical JSON files matched by SHA256 with the [pinned inputs](post-admission/codex-post-admission-inputs.json). The parent recounted the rows of arms.json:

| Experiment | What improved | What stayed the same or deteriorated | The limit of the conclusion |
|---|---|---|---|
| P48, attempt-0003 | Three rows became correct | Three became wrong; overall accuracy 12/16→12/16, in total 6 answers changed | The equality of accuracy hides an exchange of errors; a universal gain is not proven |
| P49, attempt-0003 | Full panel: 6/16→11/16, that is 37.5%→68.75% (+31.25 percentage points). Project B: 6/8→7/8 (+12.5 points) | NEW_ONLY3/4→3/4, no increase | The winning c-f3-p2: Input3/Gold0 is already present in new TRAIN as Current3/Next0; this is not a new independent input |
| P50, attempt-0002 | Correct order of the ordinary consumer: 2/4 in arm_a_outcomes →4/4 in arm_b_outcomes (+50 percentage points) | Cycles 0 in both arms | The positive saved result remains; it does not check the behaviour of the executable process when a mandatory guard is violated |
| P52, attempt-0002 | Correct address: 1/4→3/4, that is 25%→75% (+50 percentage points) | Full answer 4/4→4/4, accuracy 100% in both arms | The address gain is useful; a gain in answer accuracy was not measured |
| P58, attempt-0002 | Usability of the actually wrong counterexample false→true between A/B | In all three arms the only correct row is e1, adapter exact-source; the others 0/7 | Local assimilation of the presented e1 is not generalization to the other rows |

These numbers were obtained by a repeated parse of the former data, without a new scientific run. Sources: `experiments-v2/RP01-MICRO/P4801/results/attempt-0003/arms.json`, the corresponding P4901/attempt-0003, P5001/attempt-0002, P5201/attempt-0002 and P5801/attempt-0002. Their SHA256 values are part of the named manifest. The source-derived expenses main/class are not called an actual runtime counter. New measurements of CPU, memory and disk are not claimed by this table.

## Fresh build and tests of the repeated QA

The [full report of the executor](../../../../../../artifacts/fbe/CODEX-NOV12-RECHECK/attempt-0001/codex-qa-report.md) contains the commands, the first failures, the exact sources and the limitations. The executor is `/root/fresh_native_qa`; the parent independently read the report, the XML, the completion journals, the PDB check and the two live lines of the correction.

- The first build really failed: two CS0246 at the descendants of `ExperimentAttemptScope`. The executor added one `using LlmFromScratch.Tests.ExperimentFixes;` each to `TranslationPhraseAdmissionAlignmentTests.cs:50` and `TranslationPhraseCoverageLearningTests.cs:45`. The pre-edit bytes and the proof that the rest of the content was not changed by this edit are kept.
- The fresh isolated Release build of the real Tests project and its references ended with exit0: **0 errors, 251 warnings**. Separate SDK outputs do not change the source csproj files. The only property of the local props is the name of the project output directory; 53 names are unique, including two SemanticCompiler.
- Discovery and one run ended with exit0. The parent re-parsed [selected.trx](../../../../../../artifacts/fbe/CODEX-NOV12-RECHECK/attempt-0001/results/selected/selected.trx): **73/73 Passed, 68 methods, 73 unique executionIds**; there are no skipped/unknown cases and no discrepancies with the required manifest. The XML and CLI counters agree. Five new ownership checks explain the increase of the original sample 68→73.
- All 53 DLLs and 53 PDBs stayed unchanged after the tests; 157 checked published files outside C# did not change either. The training fixtures of the selected regression tests were executed; this is not a new PRIMARY and not proof of improved training on new data.

**Substantial limitation of the sources:** 2926 of 2928 known inputs matched before/after; two files of the parallel line changed. The [PDB check](../../../../../../artifacts/fbe/CODEX-NOV12-RECHECK/attempt-0001/codex-pdb-source-proof.json) links the compiler SHA256 of two documents precisely with our DLL and the post-test snapshot. The parent read the reader's algorithm and independently reconciled the current bytes of DLL/PDB with the recorded SHA256. But then `ExperimentAttemptOwnershipTests.cs` and `ExperimentAttemptScope.cs` changed once more. The strict reader correctly ended with exit1 when compared with the later files; this refusal is not a failure of the 73 tests.

Therefore **73/73 for the concrete saved build** is proven, not the acceptance of the latest changing files or of the whole R01. The full bytes of exactly the two compiled sources were not saved separately; the package is not called a reproducible source checkout. Their final acceptance remains with the owner of R01 after the edits stop for the build/test window. The remaining 12 ordinary callers and the full suite were not run again here. Tests.dll SHA256: `d48e3f37e5177f73d7ff00f70a3e225197830c924b79e57978e211dab50f21d0`; TestRun: `83e5cf7d-3f2b-4f3c-9be5-0458275c762d`.

The worker additionally checked the top blocks of context/registry/README. The issue raised in its remark about the old «eight callers already assigned» was corrected: the paragraph is explicitly assigned to the history of ce245 and the completion of 6b523. This is one addressed review of documents, not 73 reviews and not a full repeat of the product audit.

The final check of 24 documents after these corrections: 1521 unique local link addresses, missing files 0, conflict markers 0; 124 work anchors, 131 Q rows and the single `executor-next` are kept. This is a check of documents, not one more test run.

The first attempt of the mandatory `git add --all` in core ended with a refusal because of an existing `.git/index.lock`. The later check showed 0 Git processes and a successful exclusive read of the empty lock file. The command to delete it was rejected by the automatic check with the reason `blocked by policy` before execution; the deletion was not bypassed with another tool. In planning, `git add --all` was done with exit0. These facts record the outcomes of concrete Git attempts and do not declare core published.

The publication of planning is complete: `735158c4f37c7d4853b111e2c80a5a30cacfa214` was pushed to `origin/llm_plan3`; `git ls-remote` confirmed the same SHA. In the available core copy, the former empty lock file from 11:56:21 UTC remained; its exclusive read succeeded again. A repeated delete command with checks for the absence of Git processes and for the file being unchanged was also rejected by the automatic check before execution. The core commit and its publication did not take place; the files and evidence are kept locally. This is a publication limitation, not a failure of the build or tests.

<!-- CURRENT-DOC-REPAIR-EVIDENCE-20261112 -->
<a id="current-doc-repair-20261112"></a>
## Current check of cards and indexes after the remark about the ban on transfers

The current phase is the correction of documents, cards and indexes with reading of the sources. Worker `/root/transfer_queue_repair` changed 22 live Markdown files of core, including this entry, and 2 planning entries. It did not change sources, tests, models or saved results; it did not run builds, tests, training or new experiments. The figures 73/73 from the previous section are not a new result of this documentary work.

The change of [03](../../03-test-and-execution-contract.md) read back: «The assignment of a transfer, a code repair or QA already includes the necessary builds, discovery, tests and the correction of a wrong test according to the independent contract». [90](../../90-review-and-publication.md) now explicitly forbids the reviewer to introduce a general ban on builds for the assigned executor. A shared busy output has an owner, handle/PID/start, paths, a terminal and a resumption condition; simultaneous commands do not by themselves annul both results. The [live context](executor-context-and-index-repair.md#resource-wait-20261112) pins the whole output graph, compiler-input/DLL identity and the stages of the skills. The addressed map there also lists the concrete changes of R01/R02/R03/R05/R09 and of the transfer/experiment cards.

The structural check of the [registry](../../01-registry.md#registry-count-20261112) performed by the worker: 124 rows, 124 unique addresses, each row has 5 columns. The main block contains 117 = 114 original + 3 later; the additions contain 7 more. The total is 124, with no missing rows and no duplicates. The historical split 114 is not declared the present acceptance. In 15 rows, the later limited acceptance takes priority over the early code estimate; KDP explicitly stays open with respect to the ordinary product call. This is not a fresh audit of 124 implementations.

Static check by the worker before this entry was added: 23 changed Markdown files, 60 local links from the new blocks, missing addresses and explicit anchors: 0; UTF-8, the absence of NUL/U+FFFD and of conflict markers are confirmed. `git diff --check` for these paths ended with exit0 in core and planning. Two extra empty lines at the end of QA46 and experimets/00-README were removed separately; the new explanations of ten subject cards were put into ordinary Russian without rewriting the historical sections.

The independent parent check was handed to the worker in a message from `/root`: in the selected 24 documents, 82 local paths from added/changed Markdown links were checked, missing: 0; repeated explicit anchors: 0; work addresses: 124 without duplicates. UTF-8 and the absence of NUL/BOM/U+FFFD are confirmed. This is a separate check of the documents by the parent, not a new runtime run, not 82 reviews and not a check of every old link in the whole directory.

**The reading limit of the current work.** The parent reported a full literal rereading of canonical AGENTS in the current work. CLAUDE and 24 skills went through an analysis of the full files and a selective personal reading; there was no full current personal rereading of the whole mandatory stack. The full load claimed in the former QA belongs to that work. The worker completely read the attachment, experiment-design, improvement-measurement and human-communication-GLOSSARY; the other large rules and skills it read in a targeted way. Indexing, hashes and lists of headings are not called full personal reading. The current mandatory reload is not declared done.

**Publication at this step.** According to the parent's current message, a new `git add --all` in core was refused because of `.git/index.lock` with the timestamp 13:07 UTC. The exclusive read passed; the guarded deletion of the exact file was rejected by the automatic check before execution (`blocked by policy`). No bypass was performed. This is a new attempt, separate from the historical file of 11:56:21 UTC above. The core edits stay local; origin `370fd451db26a26c166e43576d4c7ca89bd8605f` has not yet been merged with them. Planning was updated to `3f430ec707836e69ea5ea8f5f623757edf2be584`; the publication of the new planning edits is performed and confirmed by the parent separately. This document does not claim their publication in advance.
