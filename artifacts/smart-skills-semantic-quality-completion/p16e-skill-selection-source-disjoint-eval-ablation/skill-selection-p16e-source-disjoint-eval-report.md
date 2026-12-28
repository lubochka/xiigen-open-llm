# P16E: source-disjoint eval report

## The result

12 reserved rows were evaluated: 6 `eval_candidate` and 6 `holdout_candidate`.

Result:

- pass: 0;
- fail: 8;
- gap: 4.

The evaluation was performed through a schema-level evaluator over the P16D checkpoint sections. This is not the production runtime.

## Why there is no positive pass

P16D contains only four learned profiles:

- `task_understanding` -> `code_review`;
- `prompt_context` -> `documentation_sync`;
- `intermediate_checks` -> `verification_before_completion`;
- `skill_selection` -> `code_review`.

The reserved rows require a wider set of skills: `claim_verification`, `planning`, `planning_dpo_authoring`, `trainable_architecture_decision`, `output_readability_gate`, `test_integrity` and others. These skills are not covered by the P16D profiles.

## Gap rows

Four rows got a gap:

- two `candidate_position_guard` rows: the guard has no right to choose a skill;
- two `prompt_understanding` rows: the section is empty, because the evidence-only train row was excluded.

## Fail rows

Eight rows got a fail: the schema evaluator found an overlap with existing profiles or did not find the needed profile, but the predicted skill did not match the expected chosen one. This means insufficient train-only coverage, not a semantic-quality failure of the whole system.

## The conclusion

The P16E source-disjoint eval does not give positive SkillSelection evidence. A repair with additional train-only rows/material is needed, or a separate parent decision about the next bounded gap phase.
