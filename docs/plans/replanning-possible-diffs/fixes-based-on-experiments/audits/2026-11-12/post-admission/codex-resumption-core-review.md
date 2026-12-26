# Continuation of the audit after the interruption: the check of F03 at 6b52307d

Date: 12 November 2026 (Asia/Jerusalem). Reviewer: Codex, `latest_core_review`.
Checked branch: `codex/dpo-implementation`.
Original package: `9dc7f71c775506ec7eb0d5186afec82ddada0444`.
Fresh pinned slice: `6b52307dc26f982dde161ee1d6f470eec1c84de4`.

**Conclusion: the gap in the regression run of the eight additional classes is closed by the saved results 51/51 and a separate control 3/3. There is no need to repeat this run as one not yet performed. F03 as a whole stays open: the early claim on the ordinary path, the closing of the owner, the write boundaries and the link with the external launcher are not yet completed.**

## Scope and method

Between the original package and the fresh slice there are four commits. Of the C# code only `ExperimentEvidenceSink.cs` and `ExperimentAttemptOwnershipTests.cs` were changed; attempts 0002–0004 and documents were added. The current sources of the essential branches and the saved results were read. The fully read `code-examination-SKILL.md` and `systematic-debugging-SKILL.md` were applied.

In this check **.NET, PowerShell, model training and product tests were not run**. The eight published TRX files were parsed by a Python XML parser. Only `UnitTestResult` elements were counted; their outcomes were matched against `Counters`, test identities and class definitions. This is a repeated check of the saved evidence, not a new native run and not a new training result.

## 1. What is confirmed in the published TRX

All paths in this table are relative to [AUDIT-F03-ATTEMPT-OWNERSHIP at the pinned slice](https://github.com/lubochka/llm_mvp_core/tree/6b52307dc26f982dde161ee1d6f470eec1c84de4/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP).

| Results file | Read total | Scope |
|---|---|---|
| `attempt-0002/results/run-F-final-green-after-mutations-reverted.trx` | 86 passed, 0 failed | 14 classes; this is not the whole project |
| `attempt-0003/results/run-01-green-oracle-fixed.trx` | 10 passed | Ownership tests |
| `attempt-0003/results/run-02-green-with-source-env-set.trx` | 1 passed | Check of the marker with a given source |
| `attempt-0003/results/mutation-a-source-field-removed-red.trx` | 9 passed, 1 failed | The only failure is `OwnerMarkerBindsTheRunToItsAddressAndCircumstancesInEveryBindingField` |
| `attempt-0003/results/mutation-b-old-oracle-red.trx` | 0 passed, 1 failed | The same check with the old oracle |
| `attempt-0003/results/run-03-final-green-after-revert.trx` | 14 passed | 10 ownership + 4 sink |
| `attempt-0004/results/run-01-eight-unverified-callers.trx` | 51 passed, 0 failed | Eight selected classes |
| `attempt-0004/results/run-02-supplementary-control-class.trx` | 3 passed, 0 failed | A separate rollback-control class |

In all eight files the counters matched the individual results; there are no repeated testId values within a file. For the main run of attempt-0004 the exact set of 51 names was additionally compared with `logs/list-01-eight-classes.log`: there are no missing, extra or repeated names. `logs/build-01-release.exitcode`, `logs/run-01-eight-unverified-callers.exitcode` and `logs/run-02-supplementary-control-class.exitcode` contain 0.

Eight classes of attempt-0004:

| Class | Results | Passed |
|---|---:|---:|
| `ProbeNeuralNetworkGradientTests` | 8 | 8 |
| `TranslationBatchJsonLearningTests` | 3 | 3 |
| `TranslationBatchTypeMismatchRollbackTests` | 3 | 3 |
| `TranslationExactTopicMemoryTests` | 8 | 8 |
| `TranslationLateCorrectionAnnotationConsistencyTests` | 13 | 13 |
| `TranslationRequiredWholeTermLearningTests` | 3 | 3 |
| `TranslationSourcePolarityLearningTests` | 3 | 3 |
| `TranslationWordRoleConsistencyTests` | 10 | 10 |
| **In all** | **51** | **51** |

Separately, `TranslationBatchTypeMismatchRollbackControlTests` gave 3/3. This is an important clarification: the main class in the same file does not call the sink itself; the call belongs to the control class. A filter by file name or by one class does not prove the execution of all callers. The additional run closes this concrete gap.

The record of attempt-0004 names the source slice `ce245ae2d3a5f54011732277550d47460a3e17d8`; later changes up to the checked head do not change these C# sources. However, 86 and 51+3 are not a single full run on one fresh build: their scopes and attempts are kept separate.

## 2. Which former remarks now need to be narrowed

### The marker fields and the source oracle

The current [ownership test](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/Tests/ExperimentFixes/ExperimentAttemptOwnershipTests.cs), method `OwnerMarkerBindsTheRunToItsAddressAndCircumstancesInEveryBindingField`, checks 11 fields. Source is compared with the environment, and when the value is empty, with the relative path. The wrong former oracle is corrected; a targeted mutation of the old expectation really turns exactly this test red.

The boundary stays at build intent / test project / filter: the saved record of attempt-0003 explicitly limits their check to the fallback branch; a separate proof that the set values of all these variables are read was not obtained. The existence of the fields is not identical to a link with the actual build/child process.

### Permission refusal in the single-shot write

The current [sink](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/Tests/ExperimentFixes/ExperimentEvidenceSink.cs) catches `UnauthorizedAccessException` inside `WriteSingleShotBytes` and cleans up its own temporary file (566–578). The claim «this handling branch does not exist at all» is now wrong.

At the same time the directory is created on line 523 before try; `WriteOwnerStatus` and `AppendJournalLine` also do not wrap a permission denial. The saved records say directly that the permission branch is not confirmed by execution. Implementation and proven execution of this branch are different statuses.

### Proof that the mutations were reverted

The former claim that the build hashes of attempt-0002 are equal was withdrawn by the author as not confirmed by the saved files. It was rightly not replaced by a new hash retroactively. Attempt-0003 contains a separate new record of its own measurements. This review independently parsed its TRX, but did not perform a new build and does not confirm the reproducibility of the binary hash in another environment.

## 3. Remainders that survived in the current code

### The claim in P58 still happens after training

Source: [P5801CorrectiveLessonCounterExampleArmsTests.cs](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs), blob `a0e4f9156e4b852c37fbf44a8c30df99577b0a1a`.

- `Lazy<ExperimentEvidenceSink>` is declared in 145–146.
- `Evidence.Value` is first needed inside the write, line 160.
- The main Fact performs the cold read at 593 and the setup Train at 612.
- The first write of `setup-probe.json` comes at 619.

Consequently, a correct claim inside the factory does not mean a claim before the model on the ordinary path. The saved green regression of the class does not check the refusal of the losing attempt before the first setup/Train. The next repair must assign an early entry/fixture claim and a separate distinguishing control in which the loser makes not a single model call.

### Completion does not forbid further writes of the owner

In the [sink](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/Tests/ExperimentFixes/ExperimentEvidenceSink.cs), lines 484–487, `CompleteAttempt` only writes a single-shot completion file. In `WriteSingleShotBytes`, `ResolvePath`, the status and the journal there is no check of the closed state. The former counterexample «CompleteAttempt → a new raw name» stays current according to the source.

### Access to the path and the root bypasses the single-shot write

`ResolvePath` (392–404) returns the path without reserving the name; `EnsureWriteRootDirectory` (411–420) hands out the root. The caller's serializer can overwrite an existing file regardless of `File.Move` in `WriteSingleShotBytes`. The acceptance 51+3 confirms that the concrete current scenarios work, but does not introduce a single immutable contract for these channels.

### Path comparison still does not take the specifics of the file system into account

At 636–644 the normalised candidate is compared with the boundary through `StringComparison.OrdinalIgnoreCase`. The former remainder with neighbouring `attempt` and `ATTEMPT` on a case-sensitive FS is not corrected. In this review its source condition is confirmed; a new native/filesystem counterexample was not run.

### The link with the launcher and the external result is not added

Code changes after 9dc7f71c did not touch [ExperimentLauncher.psm1](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/scripts/experiment-launcher/ExperimentLauncher.psm1), blob `c56dffe17a587772783d64992745fe9c0c05611e`. The launcher already has its own claim and waiting for the process; this must not be recorded as a missing mechanism. A common owner of stdout/stderr/TRX and the C# writer is not yet connected.

The ownership competition in the current test uses `Barrier` and eight `Thread` instances (200–208), not two OS processes. The success of this test does not close the inter-process acceptance.

### A missing TRX is still masked by the journal

In [summarize-test-batches.ps1](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/tools/test-batches/summarize-test-batches.ps1), blob `fc59159efb3fec3da02961f6c1dadfe0576ac2e7`, lines 536–541 take counts from the journal when the TRX counts are null; lines 548–557 consider a completed package closed and readable by state. The former missing-TRX finding remains. This is a conclusion from reading the current branch, not a new PowerShell run.

## 4. The documents of the next step lag behind the published execution

At this head the [board](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md) ends with a queue (784–796) in which «A run of the eight callers not yet run» still stands first. The text has no link to attempt-0004 or to the new result 51/51. The acceptance is in the message of the commit 6b52307d itself and in the saved raw.

The current `post-admission/codex-repair-plan.md` also assigns this already executed run first in its last paragraph. A dated correction needs to be added to the current navigation and the board, preserving the old records as history:

1. Run of the eight additional classes: done, 51/51; the control rollback class separately 3/3.
2. Next subject step: the early claim before setup/Train and the explicit completion of ordinary callers, with the full dose of the selected tests.
3. The remaining parts of R01/F03 and R02 stay open along the listed boundaries.

Do not call the whole F03 closed and do not replace the required lifecycle check with a common green number. New training for the sake of correcting the navigation text is not required.

## 5. Key pins for re-reading

| Source | Git blob SHA |
|---|---|
| `Tests/ExperimentFixes/ExperimentEvidenceSink.cs` | `26378fecfd01abafc7ae409fe37a86887e85a9ac` |
| `Tests/ExperimentFixes/ExperimentAttemptOwnershipTests.cs` | `cd4cc3aa7228c7b7c26d7c5d93706e1b58450cfb` |
| `Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs` | `a0e4f9156e4b852c37fbf44a8c30df99577b0a1a` |
| `attempt-0004/results/run-01-eight-unverified-callers.trx` | `010217ba599c9d81c474ffc91da8bfc5cebbdbad` |
| `attempt-0004/results/run-02-supplementary-control-class.trx` | `f45fa1253e5ff2e209c874cec4a7fd0943405493` |

This is a limited review of the continuation of F03 and of the freshness of the next step. The whole project, all production consumers and the full library of experiments were not audited anew; the former proven A07/experiment results are not cancelled by this review.

