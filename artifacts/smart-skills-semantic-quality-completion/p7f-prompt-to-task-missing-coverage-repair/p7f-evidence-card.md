# P7F evidence card

## Scope
P7F creates a separate PromptToTask checkpoint candidate from P7D plus two new train-only rows. The final model/checkpoint assets were not changed.

## Safety
- Training on P7 eval/holdout: false.
- Exact reserved signal mapping: false.
- Semantic quality claimed: false.
- Final model overwrite: false.

## Review boundary
The parent must check the rows, the source ledger, the candidate checkpoint and the focused test evidence before any commit/push or continuation of the P7 rerun.
