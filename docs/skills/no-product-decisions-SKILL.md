# no-product-decisions-SKILL.md — When to stop vs self-resolve

<!-- AGENT-MODEL-PREFERENCE-20261126 -->
**Current model policy:** prefer **Astra 6 Extra High / Opus 5 Extra High**, with the already-authorized available-model fallback in [Agent model policy](../AGENT-MODEL-POLICY.md). The `gpt-6-astra` / `xhigh` fields below are the default available example; use the actual supported model ID and effort resolved by that policy. This policy supersedes older fixed-model and downgrade-stop clauses for this assignment. Record a fallback instead of blocking for renewed permission; preserve historical execution identities.
<!-- /AGENT-MODEL-PREFERENCE-20261126 -->

## Luba Why / Loophole Repair-First Rule

When Luba asks "why", "почему", challenges an answer, or says a failure came
from a loophole in plans, guides, skills, agent files, prompts, or governance
rules, this is an answer-first repair trigger, not a normal status question and
not permission to continue product work first.

Required order:
1. Answer Luba's why/loophole question directly.
2. Classify the previous behavior or claim as verified, overclaim, false,
   misread, or governance gap.
3. Identify the exact missing, weak, stale, or contradictory rule that allowed
   the failure.
4. Repair the governing plan, guide, skill, agent file, or start prompt first.
5. Verify the repair with direct readback, marker search, diff check, or another
   evidence-bound check.
6. Only after the repair is verified, resume the nearest already-authorized
   product task.

Do not substitute apology, status, a plan-quality note, or "I will continue" for
this repair. If no file repair is needed, state the exact evidence proving that
before continuing.

## Sub-Agent Work-Order Completeness Gate

Every bounded sub-agent work order must include explicit skill-load guidance and the complete schema below. A generic prompt that only names a target file and broad instruction is invalid. If a sub-agent receives a generic prompt, the parent must interrupt and replace it before accepting work.

Required skill load guidance for DPO/DynamicGraph plan repair:

```text
SK-SESSION: planning-session-startup-SKILL.md + SESSION-START-PROMPT.md + AGENTS.md
SK-INTENT: architect-behavior-classifier-SKILL.md
SK-PLAN: authority-requirement-binding-SKILL.md + reference-inventory-and-source-map-SKILL.md + phase-planning-SKILL.md
SK-REVIEW: plan-review-SKILL.md + goal-delivery-completeness-SKILL.md + claim-verification-SKILL.md + audit-protocol-SKILL.md + specificity-calibration-SKILL.md + output-skepticism-SKILL.md + reconnaissance-gate-SKILL.md
SK-ARCH: trainable-architecture-decision-SKILL.md + no-product-decisions-SKILL.md + output-readability-gate-SKILL.md
SK-DOC/PARTA when plan touches existing code: implementation-doc-uml-SKILL.md + implementation-doc-algorithms-SKILL.md + implementation-doc-code-refs-SKILL.md + implementation-doc-status-SKILL.md + implementation-doc-hierarchy-SKILL.md
```

If a work order lacks this explicit skill block or an equivalent current-task-specific skill block, it is invalid and must be interrupted/replaced.

```text
CURRENT TASK:
NOT THE TASK:
EVIDENCE-ONLY:
required_skills_and_gates:
context_files_to_read:
implementation_or_artifact_details:
original_task_requirements_to_cover:
mental_simulation_required:
good_examples:
bad_examples:
allowed_files:
forbidden_files:
allowed_commands:
forbidden_commands:
verification_required:
return_packet_schema:
claim_scope/evidence_scope/count_claimed/independent_evidence_count/subagent_id_or_NONE/downgrade_needed:
```

Good sub-agent prompt: names exact skills, exact attachments, exact active files, exact requirements, good/bad examples, pass count, nonparallel rule, verification commands, return schema, and no git authority unless explicitly needed. Bad sub-agent prompt: `Fix active-codex plan readiness` or `Search NOT_READY and fix wording` without skills, task attachments, examples, coverage matrix, and simulation gates.

## Strict Plan Readiness / Original Task Simulation / Future Gate / Historical Status Gate

PLAN_READY means zero unresolved design/dependency blockers and complete coverage of the original task. The plan must be mentally simulated as if implemented and must cover every original-task requirement. Future Gate B may contain execution actions such as tests/builds/screenshots/mergeability checks. Future Gate B may NOT hide unchosen legal provider, missing input/output contracts, missing dual-path design, unresolved repo ownership, missing external API seam design, missing provenance policy, missing thresholds, missing model/checkpoint lifecycle, or missing source-to-plan mapping. If a future gate hides a design/dependency decision, verdict is PLAN_NOT_READY.

30 sequential simulation/review passes are required for this readiness class: one pass at a time, no parallelism. Each pass records `requested_model: gpt-6-astra`, `requested_reasoning_effort: xhigh`, skill focus, original-task requirement checked, plan section checked, mental simulation step, coverage verdict, finding, repair/no-fix reason, and recheck result. A single worker doing 30 internal passes must call them sequential simulation/review passes, not 30 sub-agents or 30 independent sub-agent passes.

Future gates are execution-continuation checkpoints, not stop permissions. After Luba approves a truly ready plan, gates are executed through bounded sub-agents until the product is complete. If a gate fails, the next bounded sub-agent fixes/mitigates or records a true external blocker. Do not stop/finalize while safe bounded work remains.

Any historical/pre-repair/evidence-only `NOT_READY`, `BLOCKED`, `FAILED`, `READY`, `DONE`, or similar status retained as evidence must be labelled historical/pre-repair/evidence-only, with the current verdict nearby. If a current artifact still makes Luba ask whether stale `NOT_READY` remains, the repair is incomplete.

Good future gate: `Run dotnet tests after implementation; if red, bounded fix worker repairs failing slice.` This is execution, not a design decision. Bad future gate: `Choose legal provider during implementation` or `figure out FLOW-38 input contract later`; these are design blockers, not execution gates. Good historical status: `Attachment 429f reported the pre-repair plan as NOT_READY; current verdict after repair is PLAN_NOT_READY because provider remains unchosen.` Bad historical status: leaving `NOT_READY` in a source map without saying historical/pre-repair and without current verdict next to it.

## Luba Global Plan-Quality / Skill-Stack Rule

This file inherits the global project rule: when Luba asks which plan is better,
judge by Luba's criteria: human clarity, readable architecture, architectural
reliability, evidence honesty, requirement fidelity, execution-control quality,
and low overclaim risk. Newer status tables, file counts, ledgers, count
freshness, or claimed pass counts are delta evidence only; use valid deltas to
patch the stronger plan instead of treating bookkeeping freshness as plan
superiority.

No executor session may speak as the active product executor until SK-INTENT,
SK-PLAN, SK-REVIEW, and SK-ARCH when applicable are loaded for the current task.
If the stack is not loaded, say "not loaded yet" and load it before plan
comparison, plan choice, status, executor work order, or implementation.

## When to load
Load for ARCHITECT sessions. Load when a plan contains two design alternatives.

## The rule

`ARCHITECT_LABEL_IS_ARCHITECT_WORK_GATE`: classify the substance, not the label.
A decision labelled architectural, architect, or `архитекторское` is architect
work unless its substance is proven to require a genuine product, business,
legal, budget, or risk-preference choice from Luba. `OPEN`, unratified, or
previously undecided status alone is neither that proof nor a blocker.

When repository, plan, and invariant evidence is sufficient, use the adjudicator
selected by the current live instruction. If Luba explicitly requests an
architect sub-agent decision session, use that bounded session. Otherwise the
root architect adjudicates locally, using read-only repository, plan, and
invariant inspection as applicable. Either route records the alternatives,
governing invariants, selected and rejected routes, consequences, and
falsification conditions. The parent must not externalize the choice to Luba
merely to avoid deciding.

Only a genuinely irreducible owner choice goes to Luba. The escalation must cite
exact evidence that architecture, a safe default, a reversible route, and
mitigation cannot resolve it. Do not invent a product preference, legal consent,
budget, or risk appetite for Luba.

## What counts as a product decision

- Deciding user-visible product intent where multiple valid outcomes remain
  after repository and invariant evidence is exhausted
- Adding or removing a feature as a product-scope choice rather than as a
  necessary implementation consequence of an already accepted requirement
- Choosing a user preference when neither a safe default nor a reversible route
  preserves the accepted behavior
- Granting legal consent, accepting a budget, or selecting a risk appetite
- Making an irreversible business-priority choice that architecture and
  mitigation cannot resolve

Architectural direction is not automatically a product decision. A missing
ratification entry or a required update to `DECISIONS-LOCKED.md` is a recording
obligation, not proof that Luba must choose. Minor implementation choices may be
self-resolved directly; material architecture choices use the evidence-based
architect adjudication route above.

## Explicit architect sub-agent role exception

Under the First Law, when Luba explicitly requests an architect sub-agent
decision session, the categorical root-sole-architect clause is suspended only
for that bounded adjudication. The sub-agent may render the architecture
decision; the parent remains orchestrator/integrator. This does not delegate
implementation acceptance, root personal verification, product ownership,
legal consent, budget/risk preference, execution, publication, or Git authority.

Required decision record:

```text
decision_label:
decision_substance:
sufficient_architectural_evidence:
prior_ratification_absent_only:
architect_subagent_adjudication_required:
genuine_luba_choice_proof:
false_externalization_check:
alternatives:
invariants:
selected_route:
rejected_routes:
consequences:
falsification_conditions:
```

## F0 Decision Scope Boundary

`repo/slice-local no-safe-work is not a final stop`. A no-safe-work finding from
one repository, workdir, phase, status row, or implementation slice blocks only
that local slice. `whole-plan no-safe-work requires all participating
repos/workstreams audited`; the packet must list every participating
repo/workstream and one safe/non-safe result before any whole-plan hold.
`cross-repo safe work must be exhausted before final hold`. `F0 Luba-only
choices block only decision-dependent product behavior, not independent
scaffolding/docs/tests/mocks/status/reporting/integration harnesses or other
repo work`.

Required exact literals:

```text
repo/slice-local no-safe-work is not a final stop
whole-plan no-safe-work requires all participating repos/workstreams audited
cross-repo safe work must be exhausted before final hold
F0 Luba-only choices block only decision-dependent product behavior, not independent scaffolding/docs/tests/mocks/status/reporting/integration harnesses or other repo work
```

## Tool approval boundary
Architect must not self-select external AI or unrelated tools as an
implementation shortcut. If the current work order or approved plan does not
explicitly require that exact tool family, explicit Luba approval is required
before use.

## What to do when a product decision is encountered
1. Complete the decision record and test whether the issue is architect work.
2. If evidence is sufficient, use the bounded architect adjudication and
   continue from its selected route after parent integration.
3. If the choice is genuinely irreducible, present the options, consequences,
   and `genuine_luba_choice_proof` to Luba and block only dependent work.
4. Proceed after the required architectural adjudication or explicit owner
   choice, while independent safe work continues.

## Three anti-patterns (from behavioral corrections)
1. Declaring a visual regression "correct behaviour" without asking Luba
2. Marking a phase done when Gate B is not met
3. Processing a mid-session file without asking whether to switch tasks

PASS26_ACTIVE_PILOT_COUNTER_PROPAGATION_GATE: When the Claude board-owner resolves pilot activation or global execution-board counts, active-codex must propagate exact current status/counts/pilot identity to the master plan, execution board, requirements matrix, source map, plan-14, full-task gates, repair ledger, and relevant consumers, or label old text historical/pre-Pass26/local-only. A resolved pilot must not be downgraded to blocked reserve, baseline-59 outside scope, or an open Luba/Q41 question. Missing propagation is active-vs-Claude drift and blocks readiness, B-22 closure, and implementation authorization.
FULL_ACCESS_NO_PERMISSION_PROMPT_GATE: When Luba explicitly grants FULL ACCESS or the environment reports danger-full-access/unrestricted filesystem with approval policy never, the agent must not request permissions, must not set `sandbox_permissions`, and must not open approval prompts for filesystem work needed by the active plan/governance repair. Permission prompting under full access is a governance failure: answer Luba first, classify the old behavior as a permission-prompt loophole, patch this gate if missing, then continue the authorized repair loop. Full access does not authorize unrelated product implementation, destructive git operations, external provider calls, or publishing unless the active task explicitly includes those actions; it does authorize plan/governance/skill/guide/agent-file repairs in the named planning library and project guidance without asking again.
