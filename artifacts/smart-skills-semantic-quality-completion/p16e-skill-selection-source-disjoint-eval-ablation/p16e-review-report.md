# P16E: source-disjoint eval and ablation for SkillSelection

## Brief conclusion

P16E checked the `SkillSelection` candidate from P16D only as an artifact-level schema. This is not a production runtime evaluation: production code was not changed, test code was not changed, training was not launched, the P16D checkpoint was not mutated.

Verdict: `PASS_CANDIDATE_WITH_GAPS_READY_FOR_PARENT_REVIEW`.

This means: the evidence package is ready for the parent review, but the candidate itself did not pass the positive source-disjoint check. It showed a useful boundary: no shortcut leaks were detected in the ablation, but the reserved eval/holdout rows are not chosen correctly.

## What was evaluated

Only the P16B rows with the split roles `eval_candidate` and `holdout_candidate` were used in the eval. They were not used as training input and were not added to the checkpoint.

Result over 12 rows:

- positive pass: 0;
- fail: 8;
- gap: 4.

The main gaps:

- `prompt_understanding` has no learned profile, because the only train-candidate row for this unit was `evidence_only` and was correctly excluded in P16D;
- `candidate_position_guard` cannot choose a skill, because `candidate_order_leakage_guard` is only diagnostics;
- part of the reserved rows expect skills that are not among the four materialized profiles.

## Ablation

72 ablation rows were checked over six control classes:

- remove prompt signals;
- remove task/context signals;
- candidate order permutation;
- remove diagnostics-only candidate order guard;
- source/id/title/path leakage attempt;
- exact prompt memorization attempt.

Shortcut leak count: 0.

This is a good sign only for the absence of an explicit shortcut leak in the schema-level evaluator. It does not prove semantic quality, because the positive eval behavior did not pass.

## Contamination proof

Eval/holdout row ids are absent from:

- `trained_pair_ids`;
- section `training_pair_ids`;
- profile `source_pair_ids`.

The P16D checkpoint was not changed and not overwritten.

## What stays weak

The next safe step depends on the parent review:

- either add train-only SkillSelection coverage for the missing units/skills and then repeat P16E;
- or accept this package as honest gap evidence and open a separate bounded repair phase.

P16F fresh-load/continue-training makes sense only after positive component eval/ablation evidence or after an explicit parent decision to accept the gap boundary.

## What is not claimed

P16E does not claim:

- semantic quality;
- SkillSelection readiness;
- full API readiness;
- trained-model readiness;
- dashboard readiness;
- host runtime readiness;
- final model readiness.
