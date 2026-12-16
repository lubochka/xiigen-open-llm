# DesignConversion real-s3-v1 intake scaffold

## The contour of honesty

claim_scope: a scaffold for the future acceptance of a real-evidence bundle for DesignConversion S3. This is not product readiness, not a training run, not a held-out result, not an upload.

evidence_scope: only JSON Schema placeholders for a future source manifest, DPO rows, held-out measurements and a checkpoint manifest lie here. There are no real source assets, DPO rows, trained weights or held-out results in this scaffold.

count_claimed: 4 schema files and this README.

independent_evidence_count: 0 real evidence records.

subagent_id_or_NONE: NONE.

downgrade_needed: yes. The evidence supports only: ingestible schema scaffold exists.

real_trained_weights=not_proven

real_held_out_measurement=not_proven

real_dpo_or_visual_evidence=not_proven

promotion_upload=blocked

placeholder_not_real=true

## What can be added here

This directory is intended only for a small real-evidence intake bundle in `training-data/design-conversion/real-s3-v1/`.

The bundle has to be filled like this:

1. `source-manifest.schema.json` describes a future `source-manifest.json`: a real source design id or a redacted source ref, source kind, design tree hash/ref, screenshots, provenance, license/authority and the privacy guard.
2. `dpo-rows.schema.json` describes one future row of `dpo-rows.jsonl`: unit/domain/source/result metadata, chosen/rejected safe refs, teacher labels, the teaching point, curriculum tier and validation outcome.
3. `heldout-measurements.schema.json` describes a future `heldout-measurements.json`: real held-out metrics, an anti-leakage proof, an ablation proof, runtime/cost budgets and the measurement gate status.
4. `checkpoint-manifest.schema.json` describes a future `checkpoint-manifest.json`: checkpoint ref/hash, learned weights evidence, a fresh-load probe, a continue-training probe, train/held-out row counts and the upload status.

## What is absent now

- There is no real source bundle with a licence/authority and provenance.
- There are no real DPO/visual rows.
- There is no real held-out measurement.
- There are no real trained weights.
- There is no fresh-load evidence for real weights.
- There is no continue-training evidence for real weights.
- There is no promotion/upload.

## The rules of filling

- Do not add secrets, raw user ids, raw prompts or absolute paths outside this bundle.
- Use bundle-local refs, redacted refs and SHA-256 hashes.
- The source split must be source-disjoint: one source identity must not get into train and held-out at the same time.
- Any example or stub must have `placeholder_not_real=true` and must not pass the production measurement gate as real evidence.
- `promotion_upload=blocked` stays right until a real checkpoint, a real held-out measurement and all gate evidence are proven separately.
