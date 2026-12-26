# Recovery after an interruption: preservation of the audit and a fresh acceptance of F03

Date: 12 November 2026, Asia/Jerusalem. Author: Codex. An interim save of the documentary audit; this file does not extend the product acceptance.

## What was restored

The final audit and the addressed plan are saved in core [9dc7f71c775506ec7eb0d5186afec82ddada0444](https://github.com/lubochka/llm_mvp_core/commit/9dc7f71c775506ec7eb0d5186afec82ddada0444). The step that remained the last one in the interrupted journal is in fact done: planning [dec35d32d5ec9becea323a203e8f7e4e1c9a6084](https://github.com/lubochka/xiigen-planning/commit/dec35d32d5ec9becea323a203e8f7e4e1c9a6084) already linked the report with the final 32 inputs, the v2 recount and the late F03. Starting the audit again or adding these links again is not required.

The fresh slice of this check: core [6b52307dc26f982dde161ee1d6f470eec1c84de4](https://github.com/lubochka/llm_mvp_core/commit/6b52307dc26f982dde161ee1d6f470eec1c84de4), planning [861d92c5ffcc46213a8c3895c5784549f0fb2d77](https://github.com/lubochka/xiigen-planning/commit/861d92c5ffcc46213a8c3895c5784549f0fb2d77). This slice does not relabel the former computations at f089/f95 as checks of the new product.

## A fresh check of the saved results

The parent independently parsed two XML files from F03 attempt-0004: only `TestRun/Results/UnitTestResult`, with `testId` resolved through definitions, a check of the uniqueness of `executionId` and a reconciliation of Counters. The UTF-8 bytes are reconciled with the Git blob SHA.

| Saved file | Blob SHA | Actually read |
|---|---|---|
| [Eight additional classes](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0004/results/run-01-eight-unverified-callers.trx) | `010217ba599c9d81c474ffc91da8bfc5cebbdbad` | 51 Passed, 0 Failed, 8 classes |
| [Additional rollback control](https://github.com/lubochka/llm_mvp_core/blob/6b52307dc26f982dde161ee1d6f470eec1c84de4/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0004/results/run-02-supplementary-control-class.trx) | `f45fa1253e5ff2e209c874cec4a7fd0943405493` | 3 Passed, 0 Failed, 1 class |

This is a new reading of earlier executed tests, not new C# runs. It closes the concrete remark «these eight classes have not been run yet». Such results do not prove that the bypassing caller-level writes happen only once, nor ownership before training.

The source of sink `26378fecfd01abafc7ae409fe37a86887e85a9ac` still shows: `CompleteAttempt` creates a completion file without forbidding later writes; `ResolvePath` hands the path to an external writer; containment always uses `OrdinalIgnoreCase`. The saved acceptance of the atomic claim and of the single-shot write methods is not cancelled.

## The concrete unfinished action

The current introductory blocks of the registry, README, plan and executor context, as well as the last queue on the board, still assign the eight classes. Planning repeats this pointer. They need to be reconciled with attempt-0004, preserving the dated history and the same queue R01 → R02 → R03.

The next executable remainder of R01 is the early claim and the explicit completion at the real callers; then a common owner of external journals/TRX, the remaining refused writes, a check of two processes and containment/bypassing writers. No new scientific training was performed in the course of the recovery, and this record does not assign it.

After the pointers are reconciled, a link to the final check of the documentation changes will be added here. The interim save was deliberately made before the whole update was completed.

## Completion of the recovery and reconciliation of the current documents

The interim slice was saved separately by commit [0502753f](https://github.com/lubochka/llm_mvp_core/commit/0502753fe6c30706ce6e01b7efbd48f538988774) and read back. This addition completes precisely the documentary audit after the interruption.

The cause of the repeated assignment is corrected: the new result was in the commit message and raw, but was not carried over into all current pointers. Six existing core documents are updated: registry, README, board, current executor context, the consolidated audit and the plan. The former acceptance records and dated grounds are preserved; in the current entry the early owner and the explicit completion are assigned, and the eight already checked classes are no longer called unchecked.

In planning the parallel change `735158c4` is taken into account: it already corrected the next step and added a record of the local QA `73/73`. This work is preserved. The portability of links to the published documents is clarified; the current planning link is pinned to the updated core index, and the historical sources keep their pins. The local QA `73/73`, for which a report has not yet been found in the published core, is not added to the independently confirmed results of this audit.

The [F03 review](codex-resumption-core-review.md) distinguishes the saved 86/86, 51/51 and 3/3; they are not declared one new acceptance. The [independent reconciliation of the experiments](codex-resumption-experiment-review.md) and the [new recount](codex-resumption-experiment-recount.json) confirm six re-read JSON files and the numerical counterexample of loss. The full former 32-input replay, 6 programs and 12 negative checks belong to the published package 9dc7f71c and were not repeated here in full.

### What is completed and what remains an implementation task

- The audit and the plan in the original checked area are published; the final planning linkage existed before the recovery.
- The fresh source/TRX checks are taken into account in the current entry; the understandable queue is preserved.
- The accepted A07, the narrow acceptance of F03 and the useful measured effects of the experiments are preserved.
- The remainders R01–R11 are described in the [addressed plan](codex-repair-plan.md). The next concrete repair is the claim before setup/Train and the explicit completion at the real callers. F03 is not closed as a whole.
- In this recovered part there are no new .NET/PowerShell runs, no training and no change to the product code.

The result of the document check is recorded in the [machine summary](codex-resumption-validation.json). The actual SHAs of the publications and the remote reconciliation are reported after the branches are successfully updated; the SHA of this publication itself, not yet created, is not invented in the documents.
