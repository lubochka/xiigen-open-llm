# Coverage of the repair after the local merge

**2 November 2026.** The main documents: [audit 126](codex-126-postmerge-transfer-and-experiment-audit-2026-11-02.md), [plan 127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md), [executor checks 42](../experimets/codex-42-postmerge-executor-checks-2026-11-02.md).

## Different kinds of work and the limit of the claim

| Kind of work | Volume | What it confirms |
|---|---:|---|
|A structural pass over the main catalogues|432 files|A check for the presence of conflict lines and of the composition of the scoped tree; not a full scientific attestation of 432 texts|
|The initial reconciliation of conflicts 3cd|179 files/795 marker lines|130 experiment cards, 36 fixes and 13 root/contract/report files; by 735 a considerable part was already corrected by another commit, and the agreement with it is taken into account below|
|The new addressed strengthening of experiments|32 cards|9 previously recorded experiments, including the remainder of P104, and all 23 positions of the initial queue Q108–Q130; after the publication of P108 these are 10 recorded and 22 future positions|
|Strengthening of the transfer and of the core contracts|7 files|The test contract, verifier, memory, publication, bundle, 118 and 124|
|Addressed strengthening of planning|8 cards|Search, semantic, restore, inference, provenance, dispatch, key drift, router acceptance|
|Navigation of core|8 files|One current slice 126/127; the past NEXT entries are signed as historical|

These sets overlap. 179+32+7 must not be passed off as the number of unique changed files or of executed experiments. The per-file composition and the final hashes are in the publication manifest of the evidence package.

## Experiment cards

In each row the new section contains a concrete wrong behaviour and a positive/negative criterion. The agreed source text after the reconciliation with 735 is restored by an exact removal of the single new insertion; the old before/after hashes of stage 3cd are kept separately. Training budgets and raw are not edited.

| Card | New addressed requirement |
|---|---|
|[P53-batch-atomicity.md](../experimets/cards/P53-batch-atomicity.md)|M04 — The refusal of a late row and the visibility of the published version|
|[P66-heldout-contrast.md](../experimets/cards/P66-heldout-contrast.md)|M05 — the admission, the visit of the search and the actual work|
|[P76-utf8-boundary.md](../experimets/cards/P76-utf8-boundary.md)|M02 — a lawful prefix and a finished answer|
|[P99-unknown-token-id.md](../experimets/cards/P99-unknown-token-id.md)|M02 — the range of IDs separately from the boundary of a character|
|[P101-learning-budget.md](../experimets/cards/P101-learning-budget.md)|M02 — a one-token harness does not set the whole alphabet|
|[P102-teacher-forced-decoding.md](../experimets/cards/P102-teacher-forced-decoding.md)|M02/M04 — an identical unit of comparison and a real acceptance|
|[P106-corrected-semantic-target.md](../experimets/cards/P106-corrected-semantic-target.md)|M03 — after the loading exactly the target machine answers|
|[P107-lawful-neighbor-aggregation.md](../experimets/cards/P107-lawful-neighbor-aggregation.md)|M05 — the visited candidates separately from the final winner|
|[P108-metadata-carrier.md](../experimets/cards/P108-metadata-carrier.md)|M03/M04 — the runtime carrier reaches the same trained reader|
|[P109-gold-validity.md](../experimets/cards/P109-gold-validity.md)|M04 — the correct reference does not depend on the name of the corruption|
|[P110-numeric-matrix-cost.md](../experimets/cards/P110-numeric-matrix-cost.md)|M05 — real computations instead of the size of the panel|
|[P111-reward-credit.md](../experimets/cards/P111-reward-credit.md)|M03/M04 — the correction updates the assigned recipient|
|[P112-family-disjoint-evaluation.md](../experimets/cards/P112-family-disjoint-evaluation.md)|M03/M05 — the split is confirmed by the actual training rows|
|[P113-feature-energy.md](../experimets/cards/P113-feature-energy.md)|M02/M05 — the original energy separately from the two assigned L2 policies|
|[P114-zero-weight-pair.md](../experimets/cards/P114-zero-weight-pair.md)|M04/M05 — the zero weight and the actual contribution of the pair|
|[P115-bm25-statistics-cache.md](../experimets/cards/P115-bm25-statistics-cache.md)|M03/M05 — the cache belongs to the actually trained version of the corpus|
|[P116-e43-file-boundary.md](../experimets/cards/P116-e43-file-boundary.md)|M03/M05 — the consumed pairs keep the boundaries of the original files|
|[P117-translation-direction-memory.md](../experimets/cards/P117-translation-direction-memory.md)|M03/M04 — the assigned reload keeps the direction and the source|
|[P118-projectwiki-content.md](../experimets/cards/P118-projectwiki-content.md)|M03/M04 — the actual plan body is linked with the assigned machine and mode|
|[P119-learning-dynamics.md](../experimets/cards/P119-learning-dynamics.md)|M03/M05 — one continued trajectory and the full cost|
|[P120-semantic-compression-laws.md](../experimets/cards/P120-semantic-compression-laws.md)|M03/M05 — not/no reach the count memory and Predict|
|[P121-project-adapter-selection.md](../experimets/cards/P121-project-adapter-selection.md)|M03/M05 — the assigned project and the actual recipient of the update|
|[P122-root-channel-unicode-digits-operators.md](../experimets/cards/P122-root-channel-unicode-digits-operators.md)|M02/M05 — the root and the really consumed signal differ|
|[P123-design-conversion-critic-evidence.md](../experimets/cards/P123-design-conversion-critic-evidence.md)|M03/M04 — the critic consumes the actual geometry of the assigned prototype|
|[P124-p3-fixed-discriminator-contract.md](../experimets/cards/P124-p3-fixed-discriminator-contract.md)|M03/M04 — the feedback changes the current memory and keeps the old law|
|[P25-cold-restore.md](../experimets/cards/P25-cold-restore.md)|M03 — a separate trained repeat reads the restored target|
|[SAVED-STATE-PANEL-0407-01.md](../experimets/cards/SAVED-STATE-PANEL-0407-01.md)|M03 — the frozen panel and the right instance|
|[KNN-ORDER-PERMUTATION-01.md](../experimets/cards/KNN-ORDER-PERMUTATION-01.md)|M03/M05 — the learned order reaches the assigned graph|
|[PHRASE-COVERAGE-CAP-01.md](../experimets/cards/PHRASE-COVERAGE-CAP-01.md)|M03/M05 — the real traversal of the phrase cap and the chosen spans|
|[HELDOUT-ADMISSION-ATOMICITY-01.md](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md)|M03/M04 — the failure state is checked before the correction, the factor stays preflight|
|[METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md](../experimets/cards/METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md)|M03/M05 — the extracted target reaches the direct native Predict|
|[P104-law-eligibility.md](../experimets/cards/P104-law-eligibility.md)|S01 — the identity of a row and the winner in the saved set|

## Transfer contracts

| Document | New requirement |
|---|---|
|[03-test-and-execution-contract.md](03-test-and-execution-contract.md)|After the merge: the test contract and the result of the execution|
|[11-translation-verifier-admission.md](11-translation-verifier-admission.md)|After the merge: the migration of the key does not lose mandatory words|
|[19-translation-memory-coverage.md](19-translation-memory-coverage.md)|After the merge: the found memory and the restored consumer|
|[90-review-and-publication.md](90-review-and-publication.md)|After the merge: the published result of the merge is checked|
|[101-persistent-state-bundle-contract-2026-10-30.md](101-persistent-state-bundle-contract-2026-10-30.md)|After a merge: the reading of the bundle is not replaced with new training|
|[118-post101-addressed-repair-plan-2026-11-02.md](118-post101-addressed-repair-plan-2026-11-02.md)|Clarification of A101-R2: full Unicode instead of a singleton filter|
|[codex-124-post107-addressed-repair-plan-2026-11-02.md](codex-124-post107-addressed-repair-plan-2026-11-02.md)|The current addressed remainder after the local merge|

## Link to planning

In the [new source audit of planning](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/codex-2026-11-02-POSTMERGE-TRANSFER-AND-EXPERIMENT-AUDIT.md) 04/05/06/10/12/17/28/30 are agreed. They contain addressed requirements of the same M02–M05 logic. Two unavailable local README links are replaced with the really published documents of 120. The historical POST107 is not rewritten as a new run.

## How the preservation was checked

An independent review checked all 179 merge decisions against the source and the resolved hashes, both arrays of useful text, code fences, the tables of 130 cards and the special 101/103/109/40/PHRASE decisions. The final P103 blob is exactly equal to the corrected f3 report. An error of one transport LF in the local source copy was found by the independent check and corrected before acceptance; the source blob matched GitHub again.

The later new insertions have separate before/after hashes and the exact text in core-hardening/navigation-changes. After 735 arrived, all 184 changed Markdown files were reconciled with the exact Git blobs and included in the reconciliation; the bodies of the new insertions are checked already against the agreed current base. The previous before/after are kept as pre_reconciliation; a separate concurrent-reconciliation.json describes each choice. The new documents 126/127/128/42 are checked separately. An edit of Markdown and a success of the Python recomputation do not declare the product native gate green.

The application of the skills: architectural decisions and the owners of 127, self-validation of the producer→state→consumer chain, distinguishing negative cases, an audit of the actual test contracts, PM-C01–09 with a wrong/right example, explanations in Russian. The number of files or of written checks is not turned into a number of independent reviewer passes.

## Check of applicability and of parallel changes

The independent review of the first draft found 18 new insertions that carried over a mechanism from elsewhere because of the card's title. All 18 were corrected before publication: the actual recipient/factor/calls/budget are taken from the PRIMARY itself. P122 stays ASCII NormalizeRoots with 2 updates/8 Generate; P120 is not/no in BigramModelV2; P121 is the chosen DPO recipient; Q129 is the syntax-preflight A/B with an expected partial change of A. Other product checks stay with their M04 and do not become additional PRIMARY calls. The history of the corrections and the limits of the role of the reviewer, who then edited these 18 insertions, are disclosed in hardening-review-revisions and in the review reports. PM-C09 forbids repeating this error.

From 735 the 126 clarifications of the full reading of skills, the new finalizer/semantic controls and the current reservations of Q103–107 are kept. Separately agreed are the owner PHRASE109, the single goal of 102, PARTIAL103 and the historical NEXT entries. The new row P104 reflects the actually executed part of S01 and the concrete remainders; its primary data are not rewritten. The numbers 179/801 of another context report do not contradict our 179/795: that scope includes 9 marker lines of prompts/P-SERIES, ours includes 3 lines of the P103 report; the sets are different. The final publication manifest counts only the actual difference from 735.

**The late slice 066725d8:** after the first reconciliation 7 more addressed Markdown edits are kept (the separation of the meta-finalizer and of the actual Verify calls), and the new P108 is checked by a separate source recomputation. Q108 is recorded with limits, the current count is 108/22 and NEXT 109; the old 107/23 stay historical. The final hashes take both stages into account, and their separate receipts are not passed off as a check of later bytes.
