# Card coverage and editorial acceptance after P128

Date: 3 November 2026. Verified source pins: core `f8784df037b59cf878889eef4d0956f5d0c985e7`, planning `5df24354aa803f7ed5dd3bac48146466e2feb189`; c5e7113 adds only the handover. Ground: [audit 145](codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), execution: [plan 146](codex-146-post128-addressed-repair-plan-2026-11-03.md).

## Reconciliation before publication

On top of the original audit, core `b4af9eef70f52020e3b10558fe86287dfb054023` and planning `95f992c1b2add07e25e9858b57e7c9c0a0d12594` were read. The new registry/handover records and the QA navigation of planningREADME were kept. BOM/hash is now marked as corrected on the basis of the b4 source with the reported 36/36 targeted Release acceptance; the remaining CAS/lateEvaluate/ordinary-store/fresh-process are not closed. The seven preparation files of P129 were not changed and not accepted as an executed result. The main scientific sourcepin and the new delta are named separately.

## The scope of precisely this change

**18 core experiment cards + 10 related planning documents = 28 addressed card corrections.** These files already had the strengthening of the previous audit; here only their current top block was replaced. The former 36 corrections of audit 142 are not counted again. The lower historical passports/results/budgets are kept; a new scientific attestation of all 131 experiments is not claimed.

In addition the navigation, the common documents 02/03/11 and QA46 were updated. Dated corrections were added to the published native receipt and to SESSION-HANDOVER without deleting the original text. Three documents 145–147, a planning summary and a directory of reproducible evidence were created. Product C#/PowerShell, the old raw/weights/gold and the scientific budgets were not changed; two new Python files only check the saved inputs and write derived JSON of this audit.

## Core: the current entry and the concrete remainder

| Card | Owner | Addressed execution |
|---|---|---|
| [P25-cold-restore.md](../experimets/cards/P25-cold-restore.md#current-executor-task) | `P25-LEARNED-RESTORE-02 / Q125` | [146/r128-04](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-04) |
| [P105-frozen-reference.md](../experimets/cards/P105-frozen-reference.md#current-executor-task) | `P105` | [146/r128-02](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-02) |
| [P111-reward-credit.md](../experimets/cards/P111-reward-credit.md#current-executor-task) | `P111` | [146/r128-02](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-02) |
| [P112-family-disjoint-evaluation.md](../experimets/cards/P112-family-disjoint-evaluation.md#current-executor-task) | `P112` | [146/r128-03](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-03) |
| [P115-bm25-statistics-cache.md](../experimets/cards/P115-bm25-statistics-cache.md#current-executor-task) | `P115` | [146/r128-05](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-05) |
| [P117-translation-direction-memory.md](../experimets/cards/P117-translation-direction-memory.md#current-executor-task) | `P117` | [146/r128-04](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-04) |
| [P118-projectwiki-content.md](../experimets/cards/P118-projectwiki-content.md#current-executor-task) | `P118` | [146/r128-04](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-04) |
| [P119-learning-dynamics.md](../experimets/cards/P119-learning-dynamics.md#current-executor-task) | `P119` | [146/r128-05](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-05) |
| [P120-semantic-compression-laws.md](../experimets/cards/P120-semantic-compression-laws.md#current-executor-task) | `P120` | [146/r128-07](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-07) |
| [P121-project-adapter-selection.md](../experimets/cards/P121-project-adapter-selection.md#current-executor-task) | `P121 / T121-OWNER/BINDING/SHARING` | [146/r128-02](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-02) |
| [P122-root-channel-unicode-digits-operators.md](../experimets/cards/P122-root-channel-unicode-digits-operators.md#current-executor-task) | `P122` | [146/r128-07](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-07) |
| [P123-design-conversion-critic-evidence.md](../experimets/cards/P123-design-conversion-critic-evidence.md#current-executor-task) | `P123` | [146/r128-05](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-05) |
| [P124-p3-fixed-discriminator-contract.md](../experimets/cards/P124-p3-fixed-discriminator-contract.md#current-executor-task) | `P124` | [146/r128-04](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-04) |
| [SAVED-STATE-PANEL-0407-01.md](../experimets/cards/SAVED-STATE-PANEL-0407-01.md#current-executor-task) | `SAVED-STATE-PANEL-LEARNED-02 / Q126` | [146/r128-05](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-05) |
| [KNN-ORDER-PERMUTATION-01.md](../experimets/cards/KNN-ORDER-PERMUTATION-01.md#current-executor-task) | `KNN-ORDER-PERMUTATION-01 / Q127` | [146/r128-07](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-07) |
| [PHRASE-COVERAGE-CAP-01.md](../experimets/cards/PHRASE-COVERAGE-CAP-01.md#current-executor-task) | `PHRASE-COVERAGE-CAP-01 / Q128` | [146/r128-04](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-04) |
| [HELDOUT-ADMISSION-ATOMICITY-01.md](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md#current-executor-task) | `HELDOUT-ADMISSION-ATOMICITY-01 / Q129` | [146/r128-01](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-01) |
| [METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md](../experimets/cards/METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md#current-executor-task) | `METHOD-KNN-SCOPED-EXPRESSION-TARGET-01 / Q130` | [146/r128-03](codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-03) |

In each of the 18 files there is exactly one `current-executor-task`, one new top block and a full handed-over prompt with a concrete consumer, an honest example, an addressed deliberate corruption, the influence on the result and a limit of the expense. P127/P128 have RESULT_RECORDED; Q129/Q130 keep the original doses. The handover message about work on Q129 becomes neither a recorded result nor a new assignment. The old pin of an already active attempt remains its passport.

## Planning: related documents

| File | Related core owner |
|---|---|
| [03-DPO-PAIR-AND-GRADIENT.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/03-DPO-PAIR-AND-GRADIENT.md) | [P121-project-adapter-selection.md](../experimets/cards/P121-project-adapter-selection.md#current-executor-task) |
| [07-CONTINUAL-REPLAY.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/07-CONTINUAL-REPLAY.md) | [P112-family-disjoint-evaluation.md](../experimets/cards/P112-family-disjoint-evaluation.md#current-executor-task) |
| [10-TRANSLATION-UNIT-AND-RESTORE-EDGE-GAPS.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/10-TRANSLATION-UNIT-AND-RESTORE-EDGE-GAPS.md) | [P25-cold-restore.md](../experimets/cards/P25-cold-restore.md#current-executor-task) |
| [22-INDEPENDENT-KNN-STATE-IDENTITY-AND-CONFIDENCE-2026-10-16.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/22-INDEPENDENT-KNN-STATE-IDENTITY-AND-CONFIDENCE-2026-10-16.md) | [P117-translation-direction-memory.md](../experimets/cards/P117-translation-direction-memory.md#current-executor-task) |
| [27-MICRO-PROTOCOL-SEQUENCE-AND-NEGATION-LEARNING-2026-10-16.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/27-MICRO-PROTOCOL-SEQUENCE-AND-NEGATION-LEARNING-2026-10-16.md) | [KNN-ORDER-PERMUTATION-01.md](../experimets/cards/KNN-ORDER-PERMUTATION-01.md#current-executor-task) |
| [27-NEW-SEQUENCE-SPLIT-CONFOUNDING-AND-NEGATION-KNN-GAPS-2026-10-16.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/27-NEW-SEQUENCE-SPLIT-CONFOUNDING-AND-NEGATION-KNN-GAPS-2026-10-16.md) | [KNN-ORDER-PERMUTATION-01.md](../experimets/cards/KNN-ORDER-PERMUTATION-01.md#current-executor-task) |
| [39-NEW-DPO-EXACT-MATERIAL-SELF-HASH-VS-MODEL-TOKENIZER-IDENTITY-GAP-2026-10-16.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/39-NEW-DPO-EXACT-MATERIAL-SELF-HASH-VS-MODEL-TOKENIZER-IDENTITY-GAP-2026-10-16.md) | [P121-project-adapter-selection.md](../experimets/cards/P121-project-adapter-selection.md#current-executor-task) |
| [54-DESIGNTOCODE-CLEAN-CAUSAL-MICROEXPERIMENTS-2026-10-19.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/54-DESIGNTOCODE-CLEAN-CAUSAL-MICROEXPERIMENTS-2026-10-19.md) | [P123-design-conversion-critic-evidence.md](../experimets/cards/P123-design-conversion-critic-evidence.md#current-executor-task) |
| [59-02-EXPERIMENT-LEARNING-PATH-COVERAGE-AND-INTEGRITY-2026-10-19.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/59-02-EXPERIMENT-LEARNING-PATH-COVERAGE-AND-INTEGRITY-2026-10-19.md) | [PHRASE-COVERAGE-CAP-01.md](../experimets/cards/PHRASE-COVERAGE-CAP-01.md#current-executor-task) |
| [59-CAUSAL-LEARNING-PASSPORTS-AND-EXECUTOR-PROMPTS-2026-10-19.md](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/59-CAUSAL-LEARNING-PASSPORTS-AND-EXECUTOR-PROMPTS-2026-10-19.md) | [P119-learning-dynamics.md](../experimets/cards/P119-learning-dynamics.md#current-executor-task) |

## What was checked and what remains open

The check of the package is performed against the [machine receipt](../../../../experiments-v2/_audits/post128-2026-11-03/package-verification.json), the independent conclusion is [package-review.md](../../../../experiments-v2/_audits/post128-2026-11-03/package-review.md). It distinguishes the editorial result and the product acceptance:

- Outside the current card blocks the historical text is preserved; the native receipt and the handover were extended by an addition. The main 131 rows of the queue and their 128RESULT_RECORDED were not rewritten; the order of transfers remains Q01(+R17)→Q02→Q03→Q06.
- The new links were checked against the available Git trees of the two repositories and against this package's own new files, including anchors. The link check does not confirm the content of all targets and does not count as a scientific audit of all documents.
- The two derived recounts are repeated on the same saved inputs; the scripts check the source hashes of the experimental files. Every result is labelled saved/static; the number of new Train/model/native calls equals 0.
- The environment receipt contains the actually attempted build/discovery and the PowerShell availability with exit127. Therefore fresh C#/PowerShell tests were not run, the source defect is not declared closed and no new product PASS was issued.
- An independent review checks that the findings, the plan and the cards correspond to each other. The remarks about the mismatching names of evidence files and about the number of lineage controls were resolved: the independent six cases are kept separately from the four-case projection of recount.py.

During publication the branch is updated with the expected current SHA, without force; this work's own changed paths are laid onto the current tree, and the commits of others are preserved. The success of publication does not widen the source scope of the scientific conclusions. The state of publication and the verified remote commit are reported by the final answer; this document does not contain a self-referential future commit SHA.
