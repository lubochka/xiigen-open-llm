# 43.SmartSkillsDomain Semantic-Quality Authorization Boundary

Status: P46 documentation slice after P43/P44/P45.

This document explains why the current P43-P45 artifacts do not launch training/eval and do not prove semantic quality but create an understandable boundary for a future authorization.

## 1. Briefly for Luba

Now the system is in an honest state:

- the fixture/dashboard/guard layers can show and check evidence;
- the readiness ledger can explain which gaps are closed, which are partially closed and which are open;
- the authorization dossier can name the exact dataset/checkpoint/approval fields needed before training/eval;
- the dry-run manifest can prove the opposite: without an approval and preflight gates training/eval must not be launched.

This is not a "ready trained model". This is a protective layer before training, so that the model cannot pass candidate rows, a dashboard smoke or a JSON report off as semantic quality.

## 2. UML: the authorization flow

```mermaid
flowchart TD
    P27["P27 SkillSelection repair candidates<br/>8 candidate rows"] --> P44["P44 authorization/readiness dossier"]
    P31["P31 materialized candidate rows<br/>12 candidate rows + 6 QA scenarios"] --> P44
    P36["P36 eval fixture rows<br/>36 held-out fixtures"] --> P44
    P41["P41 source-disjoint guard<br/>can_proceed_to_eval_runner=false"] --> P44
    P43["P43 readiness gap ledger<br/>P37-GAP-05 partial, P37-GAP-07 open"] --> P44
    P44 --> P45["P45 authorization manifest dry-run"]
    P45 --> Deny["Dry-run result:<br/>can_start_training=false<br/>can_start_eval=false<br/>can_mutate_checkpoint=false"]
    Deny --> Future["Future approved training/eval work order<br/>requires fresh exact approval quote"]

    note1["No training/eval/checkpoint mutation happens in P43-P45"]
    P44 -.-> note1
    P45 -.-> note1
```

### Simulations over the connections

| Connection | Example input | Expected result | What it does NOT prove |
|---|---|---|---|
| P27 -> P44 | `p27-dataset-card.json`, 8 rows. | P44 records them as candidate dataset only. | Does not permit training. |
| P31 -> P44 | `p31-materialized-dpo-candidates.jsonl`, 12 rows. | P44 records the row count and the role candidate material only. | Does not turn the rows into an accepted training set. |
| P36 -> P44 | `p36-eval-fixtures.jsonl`, 36 rows. | P44 records held-out fixture material. | Does not launch eval. |
| P41 -> P44 | The guard says `can_proceed_to_eval_runner=false`. | P44 keeps the ban on the eval runner. | Is not an eval metric. |
| P43 -> P44 | The gap ledger says P37-GAP-07 still open. | P44 requires an authorization dossier. | Does not close the training authorization. |
| P44 -> P45 | The dossier requires exact approval/dataset/checkpoint/rollback. | P45 creates a manifest shape and a dry-run validation. | Does not launch a mutation. |
| P45 -> Deny | `exact_luba_approval_quote=NONE`. | The dry-run returns `can_start_training=false`, `can_start_eval=false`, `can_mutate_checkpoint=false`. | Does not prove semantic quality. |

## 3. No-code algorithm

### 3.1. P44: assemble the dossier before training/eval

1. Take the candidate/evidence artifacts P27, P31, P36, P41 and P43.
2. Give the role of each: candidate dataset, QA scenario, eval fixture, guard evidence or readiness ledger.
3. Check that none of them is an authorization by itself.
4. Record the obligatory fields of a future permission:
   - fresh exact approval quote;
   - exact candidate dataset path + checksum;
   - exact held-out dataset path + checksum;
   - source/license ledger;
   - target checkpoint locator;
   - rollback checkpoint locator;
   - metrics and ablation plan.
5. Leave `training_authorized_now=false` and `eval_authorized_now=false`.

### 3.2. P45: check the manifest shape without a launch

1. Compute SHA256 for the candidate rows, the dataset card, dashboard scenarios, eval fixtures, the source-disjoint guard and the P44 dossier.
2. Create a manifest with these exact paths and hashes.
3. Check that the approval is absent: `exact_luba_approval_quote=NONE`.
4. Check that all execution flags are false.
5. Return a dry-run denial:
   - `can_start_training=false`;
   - `can_start_eval=false`;
   - `can_mutate_checkpoint=false`.
6. Save a validation report that explains why the launch is forbidden.

## 4. Where this lies

| Artifact | Purpose |
|---|---|
| `artifacts/smart-skills-semantic-quality-completion/p43-readiness-gap-closure/p43-readiness-gap-closure-report.md` | A human-readable ledger over the P37 gaps. |
| `artifacts/smart-skills-semantic-quality-completion/p44-non-training-authorization-readiness/p44-authorization-readiness-dossier.md` | A human-readable dossier: what is needed before training/eval. |
| `artifacts/smart-skills-semantic-quality-completion/p44-non-training-authorization-readiness/p44-authorization-readiness-dossier.json` | A machine-readable version of the P44 dossier. |
| `artifacts/smart-skills-semantic-quality-completion/p45-authorization-manifest-dry-run/p45-authorization-manifest.json` | A manifest shape with exact paths/checksums but without an approval. |
| `artifacts/smart-skills-semantic-quality-completion/p45-authorization-manifest-dry-run/p45-dry-run-validation-report.json` | Dry-run denial report. |

## 5. Important code/evidence references

P45 added no production code. It rests on the existing artifact contracts:

```json
"training_authorized_now": false,
"eval_authorized_now": false,
"checkpoint_mutation_authorized_now": false,
"exact_luba_approval_quote": "NONE"
```

File: `artifacts/smart-skills-semantic-quality-completion/p45-authorization-manifest-dry-run/p45-authorization-manifest.json`

Why it matters: this is a direct machine-readable ban. Even if the manifest shape exists, it does not permit training/eval.

```json
"can_start_training": false,
"can_start_eval": false,
"can_mutate_checkpoint": false
```

File: `artifacts/smart-skills-semantic-quality-completion/p45-authorization-manifest-dry-run/p45-dry-run-validation-report.json`

Why it matters: the dry-run validator is not a "green light"; it specially returns a denial until the approval and the gates are present.

## 6. QA mapping

| Check | What it checks |
|---|---|
| JSON parse P44/P45 artifacts | The artifacts are machine-readable and can be loaded by a future runner/validator. |
| Review-cycle rows >= 8 | The scope, approval, dataset checksum, held-out checksum, source/license, checkpoint, dry-run denial and no-claim were checked. |
| UTF-8/mojibake scan | Human-readable P43/P44/P45 artifacts contain no marker corruption. |
| Forbidden positive claim scan | The artifacts do not write that semantic quality/model readiness/host runtime/training/eval/checkpoint are already proven. |
| `git diff --check` | No whitespace errors before the commit. |

## 7. An honest boundary

P43-P45 close only the accounting/preflight layer.

They do not close:

- semantic quality;
- trained-model readiness;
- Claude/Cursor/Codex host runtime;
- training run;
- eval run;
- checkpoint mutation;
- common model update.

The next phase can be only preflight/authorization work until there is a fresh explicit phrase of Luba that permits a training/eval/checkpoint mutation for an exact dataset/checkpoint.

## 8. Quality and DPO admission for extension line

This section was added for `DOCS-QA-DOCUMENTATION-UPDATE-APPLY-01`. It links the old authorization boundary with the current extension runtime/token/quality/learnability line. This is a documentation explanation and not an eval, training, DPO generation or a checkpoint/model mutation.

### Total / Done / Now / Remaining

| Field | Status |
|---|---|
| Total | Quality needs 9 row-specific scoring rows with complete baseline/adaptive pairs, adjudication refs, source-disjoint held-out refs and ablation/no-leakage/no-memorization controls. DPO/lifecycle needs 9 actual lifecycle rows. |
| Done | The docs/status/evidence-scope packets and this docs-only admission appendix are prepared. |
| Now | Full UI/chat readiness is not closed. Token complete pairs 0/9. Quality rows ready for actual scoring: 0/9. Trainable DPO rows: 0/9. Actual lifecycle rows: 0/9. Final readiness reviews 0/10. Claim locks false. |
| Remaining | Separate bounded work orders must gather the exact refs and pass the authorization before any scoring/training/continue-training/fresh-load/rollback; docs QA is not considered product readiness. |

### No-code algorithm: pair integrity before scoring

1. For every host/method pair find the exact baseline output ref and the exact adaptive output ref.
2. Check that the prompt hash, host, method, tokenizer/accounting version, debug setting and scenario id match.
3. Add reviewer/adjudication refs: who compared the outputs, by which rubric, where the notes are recorded.
4. Add source-disjoint held-out refs: the eval sources must not overlap with the training/candidate material.
5. Add ablation/no-leakage/no-memorization controls.
6. Only after this can the row go into a scoring work order.
7. If at least one point is absent, the row stays prep/gap evidence and opens no quality claim.

### DPO candidate vs actual training boundary

A DPO candidate can contain chosen/rejected/provenance refs, a source/license/privacy/redaction classification and a route decision. But a candidate row is not equal to training data until approved. Now trainable DPO rows are 0/9, therefore the learnability claim is closed.

Raw external AI/vendor output stays evidence-only/private/adaptive/quarantine until a separate source/license/privacy approval packet permits a concrete route. A saved checkpoint by itself is insufficient: the lifecycle requires backup/export/import/restore/load-without-retrain/continue-training/fresh-load/held-out/ablation/rollback evidence.

### Acceptance wording for future docs QA

A safe wording: "Quality/DPO admission boundary documented. Actual scoring rows 0/9 and trainable DPO rows 0/9 keep claims closed."

An unsafe wording: "DPO candidates or dashboard rows prove semantic quality/learnability." Such a phrase must be rejected as an overclaim.
