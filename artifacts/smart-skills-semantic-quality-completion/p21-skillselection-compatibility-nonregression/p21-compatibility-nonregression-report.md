# P21 — SkillSelection compatibility / non-regression

P21 loaded the existing common checkpoint and the P17E candidate checkpoint into different SkillSelectionMachine instances and ran identical P16E-derived scenarios. Promotion is forbidden, because the P16E source is evidence/schema-only; a source-disjoint runtime eval for promotion is not proven.

## What was checked

P21 took two model files:

- common model: `models/skill-selection/skill-selection-v1/skill-selection-v1-checkpoint.json`
- P17E candidate: `artifacts/smart-skills-semantic-quality-completion/p17e-skillselection-lifecycle-import-export/production-export/skill-selection-checkpoint.json`

Both checkpoints were loaded into different `SkillSelectionMachine` instances. Then one and the same set of P16E-derived scenarios was sent into both instances through `DecideFromTrainedState`.

## Why promotion is still forbidden

The P16E scenarios are the best source already available for checking SkillSelection, but the P16E report itself says that this is schema/evidence-only material, not a production runtime evaluation. Therefore, even with comparison rows present, P21 cannot claim a source-disjoint runtime proof.

## Observations

- Scenario rows: 12
- Identical outputs common/candidate: 3
- Common matched the expected skill: 0
- Candidate matched the expected skill: 9

## The outcome

Compatibility pass: false.

Promotion allowed: false.

Semantic quality claimed: false.
