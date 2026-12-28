# P17B: runtime selector evidence for SkillSelection

## Verdict

`PASS_EXACT_RUNTIME_GAP_READY_FOR_PARENT_REVIEW`.

P17B created a test-only native-bound checkpoint copy inside the P17B artifact folder and loaded it through the real `SkillSelectionMachine.LoadCheckpointAsync`. Then `DecideFromTrainedState` was called on the P16E2/P16B source-disjoint eval/holdout rows.

## Results

- Positive runtime rows: 6 passed, 4 failed.
- Diagnostics-only candidate-position rows: 2 gap; they are not counted as selector quality.
- Control rows: 36; shortcut leaks: 0.

## What this proves

This proves that the native-bound P16D2 material can be run through the real production methods `LoadCheckpointAsync` and `DecideFromTrainedState` from a focused test.
But this is not a full runtime-positive pass: part of the non-diagnostics rows stays a runtime coverage gap.

## What this does not prove

This is not semantic quality, not full API readiness, not final model readiness and not host/dashboard readiness. `ImportAsync` was not run in P17B; if the parent wants lifecycle import evidence specifically for the SkillSelection native-bound copy, this is a separate bounded gate.
