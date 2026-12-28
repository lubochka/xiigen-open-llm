# P25 parent review - SkillSelection runtime comparison

Verdict: P25 is accepted as honest runtime comparison evidence with a negative result.

What was checked:

- the comparison was run only on four accepted P24 runtime holdout rows;
- the common checkpoint and the candidate P17E checkpoint were loaded into separate `SkillSelectionMachine` instances;
- both models were called through one and the same runtime method `SkillSelectionMachine.DecideFromTrainedState`;
- exact prompt, source id, path, filename, pair id and candidate order were not used as selection authority;
- the common/candidate manifests and checkpoints stayed byte-identical after the comparison;
- training, checkpoint mutation, promotion and common model replacement were not performed.

Result:

- the common checkpoint matched the expected skill: 0/4;
- the candidate P17E checkpoint matched the expected skill: 0/4;
- the P25 threshold was not passed;
- promotion stays blocked.

What this means:

P25 is useful exactly because it does not hide a bad result. The current SkillSelection checkpoints are not able to choose the new holdout skills from P24, therefore the next step must be a repair/training/eval slice, not promotion.

What this does not prove:

P25 does not prove semantic quality, SkillSelection readiness, full API readiness or the right to replace the common model.

The next action according to the plan:

P26 must analyse the failed P25 rows, build a bounded repair/training plan or a DPO repair batch for SkillSelection, then run a separate training/eval lifecycle only with permitted gates. Promotion stays forbidden until successful fresh-load, continue-training, ablation and source-disjoint runtime checks.
