# P25 - side-by-side SkillSelection runtime holdout comparison

Verdict: COMMON_AND_CANDIDATE_TIE_ON_P24_ROWS_PROMOTION_STILL_BLOCKED.

## What was checked

P25 took only the four accepted rows from the P24 runtime holdout ledger and ran every row through one and the same runtime method `SkillSelectionMachine.DecideFromTrainedState`.

Two checkpoints were compared:

- common: `artifacts/smart-skills-semantic-quality-completion/p25-skillselection-runtime-holdout-comparison/isolated-model-inputs/common-checkpoint.json`
- candidate P17E production export: `artifacts/smart-skills-semantic-quality-completion/p25-skillselection-runtime-holdout-comparison/isolated-model-inputs/candidate-checkpoint.json`

The runtime input for the skill choice consisted of the redacted task summary, the list of available skill ids and the neutral host facts of P25. Exact prompt, source id, path, filename, pair id and candidate order were not used as authority.

## Results per row

- `P24-SS-HOLDOUT-E2E-MATRIX-001`: expected [e2e-test-matrix]; common [implementation-integrity, test-integrity, plan-review] pass=false; candidate [] pass=false.
- `P24-SS-HOLDOUT-NO-PRODUCT-DECISION-001`: expected [no-product-decisions]; common [claim-verification] pass=false; candidate [] pass=false.
- `P24-SS-HOLDOUT-OUTPUT-SKEPTICISM-001`: expected [output-skepticism]; common [verification-before-completion, plan-review] pass=false; candidate [] pass=false.
- `P24-SS-HOLDOUT-SELF-VERIFICATION-001`: expected [self-verification]; common [test-integrity] pass=false; candidate [] pass=false.

## Aggregate

- Rows in total: 4
- Common matched the expected skill: 0
- Candidate matched the expected skill: 0
- P25 threshold passed: false

## What this proves

This proves only the observed side-by-side result on the accepted P24 runtime holdout rows. The models were loaded into separate `SkillSelectionMachine` instances, and the common and candidate checkpoint/manifest files stayed byte-identical after the comparison.

## What this does NOT prove

P25 does not prove semantic quality, SkillSelection readiness, full API readiness, runtime promotion or the right to replace the common model. P25 did not run training, did not mutate the checkpoint, did not do a promotion and made no calls to an external AI or the network.
