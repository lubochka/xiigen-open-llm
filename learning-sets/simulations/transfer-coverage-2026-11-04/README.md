# Simulations for checking transfers — a preparation and not a trained result

Status: **SIMULATION_NOT_PRODUCTION / DESIGN_ONLY**. There are no new training pairs or checkpoint here yet. The original batches in the neighbouring directories are kept.

The owner of the assignment — [plan 158](../../../docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-158-learning-sets-transfer-coverage-2026-11-04.md); the preparation — [instruction 31](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/31-TRANSFER-VALIDATION-SIMULATIONS.md).

The future structure: `<profile>/v1/{selection.json,train.jsonl,dev.jsonl,exam.jsonl,review.json,projection.json}`. A change of an existing batch creates a new version with the origin and does not overwrite the source. The generator does not declare its self-check an independent review; the presence of files gives no rights to a production import. The training start is stored separately by 158 and appears only after a really performed qualification.
