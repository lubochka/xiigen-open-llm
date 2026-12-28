# P20 SkillSelection promotion blocker repair gate

This artifact does not promote the model into the runtime/common path. It records which proofs are needed in order to decide the question of promotion safely later. The right decision now: do not copy the P17E candidate into `models/skill-selection/skill-selection-v1`.

## What P19 already proved

P19 compared the current common SkillSelection model and the P17E production-export candidate.

P19 showed four important things:

1. The P17E candidate exists as a lifecycle/export artifact, but does not itself claim readiness.
2. The Runtime/common loader now looks at `models/skill-selection/skill-selection-v1/manifest.json` and `models/skill-selection/skill-selection-v1/skill-selection-v1-checkpoint.json`, not at the P17E artifact directory.
3. The candidate is smaller than the current common model: 19 trained pair ids against 900, 17 prompt keys against 75, 17711 bytes against 1309772 bytes.
4. The candidate manifest says `accuracyAtExport=0` and `semanticQualityClaimed=false`; the locator says `runtime_wired=false`, `common_model_path_updated=false`, `final_model_path_updated=false`.

In plain words: P17E proved that the export/import lifecycle works for a small candidate. It did not prove that this candidate is better than, or at least not worse than, the current common model.

## Why blind copying of the P17E candidate is forbidden

Blind copying of the P17E candidate into the common runtime path will overwrite the already existing common checkpoint. This is not safe, because the P17E candidate:

- is smaller in the volume of trained state;
- has zero export accuracy;
- does not itself claim semantic quality;
- is not connected to the runtime locator;
- has not passed compatibility/non-regression against the current common model;
- has no rollback/load proof;
- has not passed fresh-load through `XiigenExtensionApiService`.

Such copying would create the appearance of promotion, but would not prove quality. This is exactly the type of mistake that P19 was meant to stop.

## Repair path for each blocker

| Blocker | Current evidence | Required evidence | Exact artifact/test |
|---|---|---|---|
| `candidate_manifest_accuracy_zero` | P17E manifest: `accuracyAtExport=0` | A promotion candidate must have a positive eval report with non-zero metric fields and a comparison with existing common | future compatibility report + focused test row in this P20 checklist |
| `candidate_semantic_quality_false` | P17E manifest: `semanticQualityClaimed=false` | Semantic quality may be claimed only after source-disjoint eval, ablation, fresh-load, continue-training and API/firewall checks | future no-overclaim gate and manifest rewrite probe |
| `locator_artifact_only_not_runtime_wired` | P17E locator: `runtime_wired=false` | The locator rewrite must explicitly show candidate path, common path strategy, rollback path, and whether runtime uses the new path | future truthful locator rewrite artifact |
| `candidate_would_overwrite_larger_common_asset` | existing common checkpoint is much larger | Compatibility/non-regression must prove candidate does not regress current common behavior, or promotion must be side-by-side/versioned | future compatibility/non-regression test |
| `candidate_profile_coverage_smaller` | candidate has fewer trained ids and profile rows | Missing sections must be explained: either filled with training data or kept out of promotion | future coverage comparison report |
| missing rollback/load proof | P19 only says no promotion happened | Promotion must have backup of previous common path and load proof after rollback | future rollback/load proof test |
| missing fresh-load-through-runtime | Candidate was imported/exported, not loaded through runtime common loader | `XiigenExtensionApiService` must fresh-load the promoted path and return honest response boundaries | future runtime fresh-load probe |
| missing API/firewall rerun | P17F was before any promotion | After any promotion candidate rewrite, API/firewall must rerun to ensure no unsupported readiness claim leaks | future API/firewall rerun report |

## Gate checklist before any later promotion

1. Compatibility and non-regression: compare existing common model and candidate on the same source-disjoint scenarios.
2. Rollback and load proof: backup current common checkpoint, load candidate, rollback, and prove the old path loads again.
3. Fresh-load through `XiigenExtensionApiService`: runtime loader must read the promoted or versioned path from disk, not only a test artifact.
4. Truthful manifest and locator rewrite: manifest and locator must reflect exactly what is wired and what remains not-ready.
5. API/firewall rerun: unsupported claims must stay blocked; supported claims must have positive evidence.
6. No-overclaim: semantic quality, final readiness, full API readiness, host readiness, and dashboard readiness stay false unless their own gates prove them.
7. State and documentation sync: state, reports, and human docs must say the same scoped truth.

## What P20 proves

P20 proves only this:

- The P19 blockers were carried into an executable repair checklist.
- Every blocker has current evidence, required repair, forbidden shortcut, and required test/probe.
- P20 does not change the runtime/common model files.
- P20 does not claim SkillSelection readiness, semantic quality, final model readiness, full API readiness, dashboard readiness, or host runtime readiness.

## What P20 does not prove

P20 does not prove that the SkillSelection semantic quality is ready. P20 does not run training, does not mutate the checkpoint, does not promote the model, does not change `models/skill-selection/skill-selection-v1`, and does not perform runtime promotion.
