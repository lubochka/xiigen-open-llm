# Agent model naming migration — 26 November 2026

Source branch: `codex/dpo-implementation`; inspected base: `339602c89a8305b53dea5f8a552ec725d2078c39`.

## Applied policy

Replace active legacy GPT-5.5 Extra High assignments with Astra 6 Extra High / Opus 5 Extra High, resolved through the execution host's advertised capabilities. Use the already-authorized available-model fallback when necessary. See [Agent model policy](AGENT-MODEL-POLICY.md).

The current ChatGPT collaboration tool advertises `gpt-6-astra`/`xhigh` and `gpt-6.2-astra`/`xhigh`; it does not advertise Opus. Opus 5 remains conditional on its own host. Requested identity and observed runtime identity must be reported separately.

## Changed existing files (37)

- `AGENTS.md`
- `docs/skills/ai-model-selection-SKILL.md`
- `docs/skills/agent-output-format-SKILL.md`
- `CLAUDE.md`
- `docs/skills/architect-behavior-classifier-SKILL.md`
- `docs/skills/audit-protocol-SKILL.md`
- `docs/skills/authority-requirement-binding-SKILL.md`
- `docs/skills/claim-verification-SKILL.md`
- `docs/skills/codex-planning-quality-GUIDE.md`
- `docs/skills/goal-delivery-completeness-SKILL.md`
- `docs/skills/human-readable-architecture-audit-SKILL.md`
- `docs/skills/implementation-integrity-SKILL.md`
- `docs/skills/multi-reviewer-design-SKILL.md`
- `docs/skills/output-skepticism-SKILL.md`
- `docs/skills/phase-completion-packager-SKILL.md`
- `docs/skills/output-readability-gate-SKILL.md`
- `docs/skills/no-product-decisions-SKILL.md`
- `docs/skills/phase-planning-SKILL.md`
- `docs/skills/plan-review-SKILL.md`
- `docs/skills/reconnaissance-gate-SKILL.md`
- `docs/skills/reference-inventory-and-source-map-SKILL.md`
- `docs/skills/planning-session-startup-SKILL.md`
- `docs/skills/skill-injection-SKILL.md`
- `docs/skills/specificity-calibration-SKILL.md`
- `docs/skills/test-integrity-SKILL.md`
- `docs/skills/trainable-architecture-decision-SKILL.md`
- `docs/skills/translation-domain-mindset-reset-SKILL.md`
- `docs/skills/translation-domain-reality-check-SKILL.md`
- `docs/skills/verification-before-completion-SKILL.md`
- `docs/HOW-TO-USE-SKILLS.md`
- `docs/SESSION-START-PROMPT.md`
- `.skills/planning--plan-review-SKILL-v2.1.0.md`
- `docs/plans/ORCHESTRATION-MACHINE-TRAINING-PLAN-v17.md`
- `docs/plans/TRANSLATION-MACHINE-CHECKPOINT-REPAIR-PLAN-v1.md`
- `docs/plans/TRANSLATION-CHECKPOINT-WRITER-GUARD-HOWTO.md`
- `docs/plans/TRANSLATION-DOMAIN-TRAINING-GUIDE-v1.md`
- `docs/plans/claude-DCM-DESIGN-CONVERSION-SERVER-PLAN-v1.md`

The naming update also supplies a policy link and explicit precedence over legacy fixed-model/downgrade-stop clauses in each affected file. The premium model tier in ai-model-selection now follows the preference/fallback policy instead of fixing an old Opus version.

## Search coverage

- 198 root governance and docs/skills files.
- 81 top-level docs, guides, project documentation and the additional .skills plan-review file.
- 239 top-level plan/state files and replanning documents.
- 509 transfer cards, experiment contracts/cards and executor prompts.
- An independent nested scan checked 442 Luna source/task/dispatch/script files, assistant configuration and 56 product/config/tools tree inventories. It found one additional active old-model directive in .skills (included above), and three explicitly historical/negated mentions in Luna instructions.
- Large historical evidence/result trees, binary archives and generated learning data were not bulk rewritten. A recursive tree read for 43.LearningLocalWikiData was unavailable; no exhaustive claim about that subtree is made.

This is an instruction-surface migration, not a model invocation or model-quality evaluation.

## Preserved legacy mentions in the scanned files

Branch names, old reviewer receipts, dated work-order metadata and historical incidents retain their original identities. The existing special Astra/ultra product-teaching and Luna engineering role assignments are separate from the stale GPT-5.5 default and remain unchanged.

| Path | Remaining matching lines | Classification |
|---|---:|---|
| `AGENTS.md` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `CLAUDE.md` | 3 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/skills/generated-code-review-SKILL.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/skills/implementation-integrity-SKILL.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/skills/planning-session-startup-SKILL.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/skills/translation-domain-mindset-reset-SKILL.md` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/skills/translation-domain-reality-check-SKILL.md` | 5 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/TRANSLATION-MINDSET-FAQ-v1.md` | 3 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/projects/43-smart-skills-domain.md` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/DESIGN-CONVERSION-MERGE-HANDOFF-v1.md` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/DESIGN-CONVERSION-SERVER-ILEARNINGMACHINE-PLAN-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/DCM-DESIGN-CONVERSION-SERVER-PLAN-v1-codex.md` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/EXTENSION-REALITY-MAP-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/EXTENSION-IMPLEMENTATION-PLAN-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/EXTENSION-RUNTIME-TOKEN-QUALITY-LEARNABILITY-PLAN-v1.md` | 10 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/NEW-DOMAIN-DEVELOPMENT-GUIDE-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/PROJECT-DOCUMENTATION-UPDATE-PLAN-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-43-GUARDED-EN-RU-KNN-FALLBACK.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-42-EN-RU-FUNCTION-MAP-PHRASE-FIRST.json` | 4 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-41-EN-RU-CHECKPOINT-SANITIZER.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-40-EN-RU-LEXICON-KNN-QUALITY.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-44-20260530.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/PROJECT-DOCUMENTATION-UPDATE-STATE.json` | 5 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PHASE-39-EN-RU-SCRIPT-AWARE-COMPOSITION.json` | 2 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/API-DASHBOARD-STATE.json` | 11 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/STATE-PARALLEL-DOMAIN-TRAINING.json` | 29 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-EXECUTION-STATE.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/SMART-SKILLS-SEMANTIC-QUALITY-UPLIFT-STATE.json` | 5 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/SMART-SKILLS-SEMANTIC-QUALITY-COMPLETION-PLAN-v1-STATE.json` | 68 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v3.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v3-STATE.json` | 3 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v4-STATE.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v2-STATE.json` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v2.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/replanning-possible-diffs/04-hypotheses-and-source-coverage.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/claude-ILEARNINGDYNAMICGRAPH-DPO-PLAN-v1.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |
| `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md` | 1 | Historical identity, branch/reference, recorded prior work order, or explicitly negated historical assignment |

Additional historical/negated Luna mentions: `.kiro/xiigen-slices/luna/START-PROMPT.md`, `.kiro/xiigen-slices/luna/s03/OPERATING-POLICY.md`, `.kiro/xiigen-slices/luna/s03/SKILLS.md`.

## Verification

All 37 changed existing files were checked for removal of the active old literal, preservation of existing URLs and branch-name references, and presence of the new policy. No product code, model weights, training data, runtime receipts or tests were changed. No build or training run is required for these documentation edits.
