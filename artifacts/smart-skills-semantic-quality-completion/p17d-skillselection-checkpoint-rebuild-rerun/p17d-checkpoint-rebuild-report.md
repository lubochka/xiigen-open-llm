# P17D: runtime selector evidence for SkillSelection

## Verdict

`PASS_EXACT_RUNTIME_GAP_READY_FOR_PARENT_REVIEW`.

P17D assembled a runtime-loadable checkpoint candidate inside the P17D artifact folder from the P17B native-bound checkpoint and the parent-accepted P17C adaptive material. Then the candidate was loaded through the real `SkillSelectionMachine.LoadCheckpointAsync`, and `DecideFromTrainedState` was called on the P16E2/P16B source-disjoint eval/holdout rows.

## Results

- Positive runtime rows: 8 passed, 2 failed.
- Diagnostics-only candidate-position rows: 2 gap; they are not counted as selector quality.
- Control rows: 36; shortcut leaks: 0.

## What this proves

This proves that the P17D checkpoint candidate can be run through the real production methods `LoadCheckpointAsync` and `DecideFromTrainedState` from a focused test.
But this is not a full runtime-positive pass: part of the non-diagnostics rows stays a runtime coverage gap.

## What this does not prove

This is not semantic quality, not SkillSelection readiness, not full API readiness, not final model readiness and not host/dashboard readiness. `ImportAsync` was not run in P17D; if the parent wants lifecycle import evidence specifically for SkillSelection, this is a separate bounded gate.
