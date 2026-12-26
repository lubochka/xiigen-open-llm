# M1. History and coverage of the transfer audit

## What was checked on the current slice

At `23a29f0e6162d064a37116336be379e2f4be47cb` all 12 pages of the GitHub commit API in the given window were obtained: 11 contain **1 075 unique commits**, the last one is empty. Of them 23 have several parents. The commits of the audit itself are not included in the original set.

| Period by Asia/Jerusalem | Commits |
|---|---:|
| 19–25 October | 252 |
| 26 October — 1 November | 285 |
| 2–8 November | 234 |
| 9–15 November | 295 |
| 16 November up to the original SHA | 9 |
| **Total** | **1 075** |

[Full list of SHAs, dates and parents](evidence/history-window.json).

The list from the [previous audit](../../2026-11-15/evidence/four-week-01-history.jsonl) contains 1 046 SHAs. **All 1 046 are present in the present history; 29 were added**. For these 29 all pages of the lists of changed files and their available patches were obtained again; two large commits needed a second page. This is a checked delta to the previous broad analysis, not a claim that all old patches were reread.

[All files of the 29 new commits](evidence/latest-29-commit-files.json).

## What the number 124 means

The present single table [01-registry](../../../01-registry.md#all-work-status) really has 124 rows and 124 unique work IDs. The [machine-readable inventory](evidence/transfer-inventory.json) keeps the exact statuses, the next actions and the source links of each row.

| Exact status group of the registry | Rows | How to use |
|---|---:|---|
| "Closed in the named scope" | 64 | Keep the accepted scope; do not assign the transfer again on the basis of an old report |
| "The common mode is held" | 24 | First name the remaining problem of the specific consumer; do not resume the original experiment automatically |
| "A separate training check" | 8 | Do not replace the queue of restoring the product logic with them |
| "Diagnostics and reading of the results" | 10 | Do not count them as a repair of the training algorithm on the mere presence of a report |
| Other exact statuses | 18 | Here are accepted connections, limited parts, dependencies and decisions about the mode; they are analysed in a targeted way |

This is an **inventory of declared states**, not a new native acceptance of 124 works. And even the 64 closed rows include instruments and diagnostics: their number must not be called the number of restored model abilities.

## Already corrected in the latest changes

- Q12: one ledger of outputs is wired through the assembly of the training session and the restoration, `9df7d6da5bd1`. The remainder concerning the original restored recipient is considered separately.
- Q11: the first passing of the learned choice to a real separate recipient appeared in `23a29f0e6162`. The old order "first create the whole connection" no longer matches the code.
- In `05e05f2bb669` two Wiki directions are corrected; in `3fa3c63a0ce6` the creation of the negative translation example is corrected; in `f531456a8269` the stop before an extra lesson when the share is reached is restored.
- Part of the new commits removes the requirements to reproduce the student's old error in the checks of R08, R10, Q31, R26 and other paths. These are corrections of the test criterion; they must not be counted as new training or a new quality gain.

## A specific desynchronization of documents

The entry `possibleDifs/README.md` on planning `20a1e7b9…` still proposes Q12 → Q22 and calls R11 unfinished, although core already contains later accepted parts. The links of the first paragraphs lead to `C:/Projects/…`. This navigation will be corrected after the current limits are checked: one product queue will stay in core, planning will refer to it, and the old text will be kept as dated history.

## Next publication

M2 will keep the addressed gaps and the minimal corrections for Q11, Q12, Q20, the negation of P120 and the geometry of P123, as well as the reconciliation of the primary numbers. Then M3 will enter these clarifications into the existing cards. No native training was done in M1.

[Checkable coverage numbers](evidence/scope-verification.json) · [First checkpoint](00-progress.md).
