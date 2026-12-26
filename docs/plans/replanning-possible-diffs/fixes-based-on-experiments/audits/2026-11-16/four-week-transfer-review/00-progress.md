# Audit of the transfers for 19 October — 16 November 2026

## The recorded task

Check the execution of the transfers of proven experimental mechanisms into the main training code over the last four weeks, draw up an addressed repair plan and strengthen the existing cards according to the errors found. The priority is the current path of training and of using the result. Accepted experiments are not proven again; bitwise comparisons of states, the full test suite and new research campaigns are not assigned.

Start of the window: 19 October 2026, 00:00 Asia/Jerusalem (18 October, 21:00 UTC). End: the published slice read on 16 November. Changes after this slice are not automatically part of the conclusions.

## Sources at the start

| Source | Branch | SHA read |
|---|---|---|
| Main code and transfer cards | `lubochka/llm_mvp_core:codex/dpo-implementation` | `23a29f0e6162d064a37116336be379e2f4be47cb` |
| Original experiments and planning | `lubochka/xiigen-planning:llm_plan3` | `20a1e7b9ca427ab137d6c1d0bb5ea72684b6e84c` |

Direct GitHub listing at these SHAs: 173 top-level entries in the transfers folder (including three subfolders), 600 top-level entries of `possibleDifs`. These numbers describe the file inventory, **not the number of performed or checked transfers**.

The existing [four-week audit of 15 November](../../2026-11-15/four-week-transfer-audit.md) and the [repair plan](../../2026-11-15/repair-plan.md) are used as input pointers. Their claims about current blockers will be reconciled with the later corrections; historical conclusions do not turn into new defects on the basis of a single rereading.

## Small stages and publications

| Stage | Result | State |
|---|---|---|
| M0 | Record the task, the limits, the sources and the order of saving | Published `7e77483065cf` |
| M1 | Full list of the window's commits and of the current works; separate completed transfers from remaining connections | Published `b06db93c7f22` |
| M2 | Checked chains "accepted experiment → main mechanism → ordinary caller → saved/consumed result"; specific remaining corrections | Published `09d9b7a82093`; independent documentary check PASS |
| M3 | Strengthened existing cards, compact tasks for the next executor and the final reconciliation of publications | Published core `815465422e6b` and planning `c5e5eb811322`; the remote files are checked |

After each stage, a separate subject commit and publication to the named branch, with reading back the remote result. The work is not postponed until a single final save.

## Rule of minimal acceptance

For a remaining transfer, first use the already published results and the existing state. A new check is allowed only for a specific unestablished property: one lesson/one step or two addressed readings sufficient to distinguish the right recipient from the wrong one. Historical improvement, new execution and current integration are labelled separately.

A transferred helper or a test of the experimental copy does not certify the ordinary caller. At the same time the absence of a general quality evaluation does not cancel the narrow benefit already measured: addressing, preservation, reduction of extra work.

## Actual limitations of this environment

The sources are read and the changes are published through the GitHub connection. The direct `git ls-remote` did not get CLI authentication. The command `dotnet --version` returned `command not found` in the current environment; native builds and training are not claimed by this checkpoint. Further checks of saved data and sources will be named after the actions actually performed.

## Progress

- M0: the remote references of both branches, the folder indexes, the current registry, README and the previous reports were read.
- A continuation of Q11 of 16 November was found: the first wiring of a separate recipient is already published; it must not be assigned again as a whole.
- M1: the whole history of the window was obtained (1 075 SHAs of core), the delta of 29 commits was checked; 124 unique registry rows were recorded. The inventory statuses are not declared a new runtime acceptance.
- M2: [analysis of the current transfers](02-transfer-findings.md), [small repair plan](03-repair-plan.md), [primary results](04-primary-results-review.md). The independent review clarified the limits of P97, Q20 and Q12; the corrections are entered.
- For planning 329 scoped commit records were obtained; [folder history](evidence/planning-history-window.json). None of the 329 patches was re-certified.
- The product code, the original experimental raw data and the accepted results were not changed by this stage.


- M3: [map of specific edits](05-card-changes.md): 12 existing core files, 3 existing planning files and 1 new planning entry. The independent check of the new blocks and of 7 registry replacements: PASS; the primary independent check resolved 50 relative links; after the late delta 53 current links were checked, and 124 work IDs are kept. Native corrections are not claimed in this documentary stage.

- Late delta before M3: the product `f2080334eb635` connected the real translator; merge `df62fa7f3e6f` includes it and M2. The branch update did not complete at first; after reading the new HEAD the documentary changes were rebuilt on top of it. Parallel notes in card 20 and in the registry are kept. The next Q11 is now metadata → Wiki → HTTP/restore; [sources and limits](06-latest-source-update.md). The original count of 1 075 refers to the former pinned slice; the new commit is counted separately.

## Completion and published results

**The audit, the addressed plan and the card corrections are completed.** The [current plan](03-repair-plan.md) takes into account the already connected translator; Q11 starts with metadata and Wiki. The [map of changes](05-card-changes.md) lists 12 existing core cards/navigation files and 3 planning documents. The [planning entry](https://github.com/lubochka/xiigen-planning/blob/c5e5eb8113226067d2e93df0da5379bdc90f9c28/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-16-four-week-transfer-audit.md) is published.

| Stage | Published commit | Check |
|---|---|---|
| M0 — limits of the task | [7e77483065cf](https://github.com/lubochka/llm_mvp_core/commit/7e77483065cf8a375801c7d9af367b16ea378c42) | The remote branch was read |
| M1 — history and inventory | [b06db93c7f22](https://github.com/lubochka/llm_mvp_core/commit/b06db93c7f2274b89aa3feafc21d0428a77dfba2) | Coverage, number of works and links checked |
| M2 — gaps, primary results and plan | [09d9b7a82093](https://github.com/lubochka/llm_mvp_core/commit/09d9b7a820938b960da33d95e207856df09cc29d) | Independent review and remote publication |
| M3 — current core cards | [815465422e6b](https://github.com/lubochka/llm_mvp_core/commit/815465422e6bc083389455a886807276f969c3d3) | 20 files of the commit reconciled with the expected content; the late f208 is kept |
| M3 — planning | [c5e5eb811322](https://github.com/lubochka/xiigen-planning/commit/c5e5eb8113226067d2e93df0da5379bdc90f9c28) | 4 files of the commit reconciled; the remote branch was read |

[Detailed receipt of the publications](evidence/publication-receipt.json) · [Final documentary check](evidence/final-document-verification.json). The closing commit keeps this log and the receipts.

The product implementation of the later items remains a plan: this audit changed documents. New native runs and training: 0; the saved TRX and raw data were used within their valid scope. A repeated proof of the accepted experiments, a large training dose and bitwise comparisons of the model are not assigned.
