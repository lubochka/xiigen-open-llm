# Phase 04: PromptToTask universal task contract

Decision: PHASE_04_SLICE_READY_FOR_REVIEW

Status: Phase 04/14, step 04.06/04.08, status READY_FOR_REVIEW

## Counters

- Substeps 04.02-04.06 in total: 5
- Done: 5
- Remaining: 0
- Failed: 0
- Positive scenarios: 5
- Negative authority scenarios: 5
- Failed eval rows: 0

## What is proven

- PromptToTask builds a structured task contract from the current raw prompt on source-disjoint positive scenarios.
- QUOTE/attachment/prior assistant/state next_action/old approval stay evidence-only without a current unquoted reactivation.
- Source id, family id, pair id and prompt id do not change the decision in the leakage ablation.
- The common checkpoint was loaded and did not mutate.

## What is not proven

- Full semantic quality was not claimed.
- The user adaptive model was not trained in this slice.
- Claude/Cursor/Codex host UI/runtime readiness was not checked.

## Baseline boundary

A transparent nearest-signal baseline inside PromptToTaskTaskPatternUnit was used. It is marked as baseline/internal and is not a semantic quality claim.
