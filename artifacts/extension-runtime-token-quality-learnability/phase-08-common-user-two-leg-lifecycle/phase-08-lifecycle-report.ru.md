# Phase 08: common/user two-leg learning lifecycle

## What the phase solves
The phase proves an executable common/user lifecycle only for SkillSelection. PromptToTask, OrchestrationReasoning and ResultGap/correction stay declared-not-yet-executed: their common/user legs are required and described, but a full lifecycle probe for them is not claimed.

## Substeps covered
- 08.02
- 08.03
- 08.04
- 08.05
- 08.06
- 08.07
- 08.08

## What is proven
- SkillSelection has an executable lifecycle proof: user-local manifest, portable backup/export, fresh-profile import, approved anonymized share, continue-training and rollback/hash isolation.
- PromptToTask, OrchestrationReasoning and ResultGap/correction stay required-but-not-yet-executed, so matrix.passed=false until separate executable probes.
- Backup/export/import artifacts use portable refs and a remap table instead of absolute user/common paths.
- The user-local manifest keeps personal state separate from common repo state and disables silent sync.
- Share/copy requires approval and anonymization and contains no silent sync.
- The common upgrade changes the common manifest, keeps the personal checkpoint hash and creates a rollback record for the checked SkillSelection path.

## Checks
- 08.02: PASS - The matrix contains PromptToTask, OrchestrationReasoning, SkillSelection and ResultGap/correction, but the executable lifecycle proof was performed only for SkillSelection; the other rows are explicitly left declared-required-but-not-yet-executed.
  Positive: SkillSelection row has covered_by_executable_probe after user-local manifest, portable export/import, approved share, continue-training and rollback/hash isolation.
  Negative: A matrix that marks PromptToTask, OrchestrationReasoning or ResultGap/correction as fully portable without an executable probe would fail this check.
- 08.03: PASS - Store manifest keeps personal checkpoint refs under the user root and outside the common repo root.
  Positive: User profile A has user-local checkpoint entries with Shareable=false.
  Negative: A user root inside common repo is rejected with PHASE08_USER_ROOT_INSIDE_COMMON_REPO.
- 08.04: PASS - Backup/export package copies the personal checkpoint and store manifest with hashes.
  Positive: Export package contains personal-adaptive-checkpoint.json and user-local-store-manifest.json.
  Negative: A missing checkpoint is rejected with PHASE08_EXPORT_CHECKPOINT_REQUIRED.
- 08.05: PASS - Fresh profile import copies the exported checkpoint and verifies the same hash without retraining.
  Positive: User profile B imports the checkpoint and keeps the exported hash.
  Negative: A package without personal checkpoint would fail PHASE08_IMPORT_CHECKPOINT_MISSING.
- 08.06: PASS - Share/copy creates only an anonymized manifest after explicit approval and disables silent sync.
  Positive: Approved share manifest contains role, file name, hash and size only.
  Negative: Unapproved share and silent-sync requests are rejected before any share manifest is accepted.
- 08.07: PASS - Continue-training loads the imported checkpoint, appends a new signal id, and does not mutate common state.
  Positive: MetricBefore=2 and MetricAfter=3 after adding phase08-signal-3.
  Negative: Missing checkpoint and attempted common mutation are rejected.
- 08.08: PASS - Common upgrade changes only the common manifest, preserves personal checkpoint hash, and rollback restores the previous common manifest.
  Positive: Personal checkpoint hash before and after common upgrade is identical.
  Negative: A common upgrade that attempts personal overwrite is rejected with PHASE08_PERSONAL_OVERWRITE_REJECTED.

## Dashboard/API QA boundary
In Phase 08 the dashboard/API project was not changed, because the allowed write scope does not include 43.SmartSkillsDomain.Dashboard. The proof stays domain-service + xUnit + evidence leaf; a separate dashboard scenario must later show these same lifecycle rows through UI/API without declaring a host runtime proof.

## What is not claimed
- Full semantic quality is not claimed.
- Full extension readiness for Claude, Cursor or Codex is not claimed.
- Token savings are not claimed.
- The final readiness of the project is not claimed.
- An executable lifecycle proof for PromptToTask, OrchestrationReasoning and ResultGap/correction is not claimed.
- A host live proof was not started, and phase 09 was not begun.
