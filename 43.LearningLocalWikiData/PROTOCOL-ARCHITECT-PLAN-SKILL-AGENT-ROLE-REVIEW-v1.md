# The protocol of an architect's check of a plan, skills, agent files and role changes

Status: a reference protocol for another architect.
Date: 2026-05-25.
Mode: an architect's control, not an execution report and not a training report.

This document is needed so that the next architect can check not only the
plan itself but also the whole orchestration around it: which skills must be loaded,
which agent rules govern the executor, how the roles change, where to look for
answers, how soft stops are forbidden, and how to return to execution after a
repair of the protocol.

This document does not permit declaring the project finished.
This document does not permit launching new batches by itself.
This document is not a stop gate.

## 1. The main goal being checked

The architect checks that the plan and the rules hold one goal:

```text
XIIGen must be able to create, train, export, import,
validate, update and use the whole set of trainable units for a
project-local wiki over a single Angular + .NET + SQL stored procedures system,
and the Visual Studio and VS Code plugins must be able to launch this orchestration through a
user entrypoint on real projects and on the tasks of the prompt suite.
```

Any plan, skill, agent rule or report that checks a smaller goal
must be corrected before execution.

## 2. When to apply this protocol

Apply obligatorily:

1. Before accepting a new multi-step plan.
2. Before a transition from architecture to execution.
3. After every executor slice, even if the slice made a commit and a push.
4. When the executor said `done`, `готово` ("ready"), `complete`, `next step`, `can continue`,
   `waiting for approval`, `blocked`, or gave a final report.
5. When Luba disputed the completion, the format of the report, the role, the branch, the tests, branch, commit,
   push, scope, plugin-readiness, model export/import, or the coverage of prompts.
6. When a gap is found in the plan, a skill, `AGENTS.md`, `CLAUDE.md`, state or matrix.

## 3. The sources of truth and the order of reading

The architect reads in this order:

1. The last direct instruction of Luba in the current conversation.
2. `C:/Projects/llm_mvp_core/AGENTS.md`.
3. `C:/Projects/llm_mvp_core/CLAUDE.md`.
4. The active plan.
5. The active state file of the plan.
6. The active completion coverage matrix.
7. `C:/Projects/llm_mvp_core/docs/HOW-TO-USE-SKILLS.md`.
8. The named skills listed in the plan.
9. The history of the session, if Luba gave a transcript.
10. Runtime reports, registry, manifests, plugin evidence and git status.

If a source lower in the list contradicts a source higher in the list, the lower
source is repaired. The executor does not choose a convenient source itself.

## 4. The obligatory cycle of roles

The roles are an internal cycle of work. They are not reasons to stop
before Luba.

```text
PLAN_AUTHOR_INTERNAL
  -> PLAN_REVIEW_INTERNAL
  -> ARCHITECT_INTERNAL
  -> EXECUTOR_INTERNAL
  -> REVIEW_INTERNAL
  -> ARCHITECT_INTERNAL_REPAIR
  -> EXECUTOR_INTERNAL_CONTINUE
```

If `REVIEW_INTERNAL` finds a gap, the executor does not report a final `done`.
It goes over to `ARCHITECT_INTERNAL_REPAIR`, repairs the plan, skills, agent files,
state or matrix, then returns to `EXECUTOR_INTERNAL_CONTINUE`.

A stop before Luba is permitted only if:

```text
goal_reached == true
AND completion matrix has zero failed rows
AND state.stop_allowed == true
AND persisted architect finish review verdict == ARCHITECT_VERDICT_ALLOW_FINAL
AND active state architect_finish_review_verdict == ARCHITECT_VERDICT_ALLOW_FINAL
AND executor_subagent_packet exists and was checked by ARCHITECT_INTERNAL
AND git boundary satisfied or explicitly impossible
```

or if there is a real blocker:

```text
next safe action cannot be determined from Luba instruction, AGENTS.md,
CLAUDE.md, active plan, state, matrix, skills, documents, reports, or repo.
```

If there is a next action in the plan, state, matrix or report, the blocker is absent.

## 5. A check of the role PLAN_AUTHOR_INTERNAL

A plan is considered fit only if it contains all points:

1. The main goal is written in human language and matches Section 1 of this protocol.
2. It is stated that the Angular client, the .NET server and SQL stored procedures are checked as
   one business system.
3. It is stated that trainable units live in the project, while validation projects are
   only a validation target.
4. The trainable units, import/export, locator, manifest, checkpoints and upgrade path are given.
5. The branch is given: use the current branch, do not change the branch without a direct command.
6. It is stated which checks are permitted and which are forbidden.
7. It is stated that `dotnet test` is not launched for documentation/governance phases without a
   direct Gate B or a direct command of Luba.
8. It is stated that time, session length, context compaction, commit, push, report, partial
   progress and a passed child gate are not a stop boundary.
9. State updates after every slice are given.
10. The completion coverage matrix is given.
11. The score rules are given.
12. The Document RAG lookup order is given.
13. The exact plugin scenarios for Visual Studio and Visual Studio Code are given.
14. A check of all prompt tasks from the prompt suite is given and not only of the classes of tasks.
15. The transition of roles without a user-facing stop is given.
16. It is stated how the architect repairs the loopholes found and returns the executor to the plan.

If at least one point is absent, the plan does not go into execution.

## 6. A check of the role PLAN_REVIEW_INTERNAL

A review does not check the beauty of the plan. A review looks for loopholes.

The obligatory questions:

1. Can the executor honestly say `done` if only one file is performed?
2. Can the executor stop after commit/push?
3. Can the executor stop after a report?
4. Can the executor stop after a child gate when the parent goal is not closed?
5. Can the executor call `blocker` something for which there is a next action?
6. Can the executor replace runtime evidence by a static build/readiness report?
7. Can the executor check only a prompt class and not every prompt?
8. Can the executor check only an internal helper and not the plugin user-facing entrypoint?
9. Can the executor decide that embedded model weights are not needed without import/export proof?
10. Can the executor change the branch because the plan mentions `main`?
11. Can the executor launch full tests because a skill is used to it?
12. Can the executor stay the executor when Luba explicitly asks for the architect?
13. Can a review be a final stop instead of a repair and a return to the executor?
14. Can a documentation update be forgotten after a code change?
15. Can the state stay stale after a change of the plan, report, matrix or commit?

If the answer to any question is `yes`, this is a governance gap and not an execution blocker.
The architect repairs the governance and returns the process to execution.

## 7. A check of the role ARCHITECT_INTERNAL

The architect does not write production code while an architectural gap is open.

The architect has to:

1. Classify the gap: plan hole, skill hole, agent hole, state hole, matrix hole,
   report hole, evidence hole, role-loop hole, branch hole, test-policy hole.
2. Find the governing file that permitted the error.
3. Correct the governing file and not only the current report.
4. Update the state.
5. Update the completion matrix.
6. Record the score impact.
7. Formulate the next executor action from the plan.
8. Return the process to `EXECUTOR_INTERNAL_CONTINUE` if there is no real blocker.

The architect has no right to finish their work with the words `now it can be continued`
when `goal_reached=false` and `next_action` is not empty.

## 8. A check of the role EXECUTOR_INTERNAL

The executor has the right to do only the next action that is derived from:

1. Luba current instruction.
2. Active plan.
3. Active state `next_action`.
4. First failed row in completion matrix.
5. Report with explicit remediation.

The executor has no right to:

1. Invent a new goal.
2. Change the branch.
3. Launch broad tests without Gate B.
4. Consider commit/push an end.
5. Consider `report written` an end.
6. Consider a partial implementation an end.
7. Replace a trainable unit by a static helper.
8. Replace a check of the plugin runtime/user entrypoint by a build-only check.
9. Replace prompt-by-prompt validation by class-level validation.
10. Stop after a review if there is a next action.

After every executor slice `REVIEW_INTERNAL` is obligatorily switched on.

## 9. A check of the role REVIEW_INTERNAL

A review compares the claim scope with the evidence scope.

If the claim says:

```text
plugin orchestration works
```

the evidence must show:

```text
Visual Studio user-facing command or tool-window invocation
AND Visual Studio Code user-facing command, panel, or chat invocation
AND per-prompt expected result
AND repo context
AND trainable unit path
AND import/export or locator proof
```

If the claim says:

```text
all prompts covered
```

the evidence must show every prompt item from the source prompt suite and not only
prompt class.

If the claim says:

```text
model is part of project
```

the evidence must show the manifest, checkpoint reference, import path, export path,
locator entry, project registry row, and no embedded weights inside plugins.

If the evidence is absent, the value written is `UNKNOWN` and not `PASS`.

## 10. The register of loopholes from the session

Every loophole below must have a detector, a repair and an evidence row in the plan or the matrix.

| Loophole | Symptom | Detector | Obligatory repair |
|---|---|---|---|
| Premature stop | the executor stopped before the goal | `goal_reached=false` and `next_action` is not empty | state + AGENTS/CLAUDE/plan repair, score penalty, architect-owned bounded work order |
| False positive done | `done/готово` ("ready") without a full matrix | matrix has failed row | completion claim forbidden; reopen review |
| Wrong report format | a report without CPU/RAM/accuracy/time or wrong scope | report lacks numeric/evidence fields | runner/reporting protocol repair |
| Low accuracy stop | training stopped under threshold | accuracy below target and next batch known | continue training or source data |
| Local wiki/content confusion | wiki data treated as model capability | unit not exportable/importable | trainable-unit pattern repair |
| Artifacts outside project | accepted batch only in scratch folder | no project registry row | move metadata to project asset registry |
| No import/export | trained unit cannot be loaded elsewhere | no manifest/locator/checkpoint reference | add manifest, locator, repository reference |
| Unrequested tests | full test run during docs/governance | command history has broad test without Gate B | test policy repair; score penalty |
| Time limit stop | 120 seconds/session length used as reason | report says timeout or compaction as stop | time is metric only; continue/resume |
| Branch drift | executor switched branch | git branch differs without Luba command | record violation; return to requested/current branch only by explicit command |
| Commit/push gap | changes not committed/pushed when phase requires | git status not clean or no pushed commit | commit/push as checkpoint, not final stop |
| Executor instead of architect | code edit started while architecture gap open | Luba asked architect or plan review | stop code path, enter architect repair |
| Role transition stop | ARCHITECT -> EXECUTOR -> REVIEW became final stop | review found gap or next action exists | repair then continue executor |
| Soft stop | `I can continue`, `next step is`, `waiting` | phrase appears while next action known | -1000 score, repair protocol, continue |
| Custom final verdict | final review uses any verdict except `ARCHITECT_VERDICT_ALLOW_FINAL` | verdict contains PASSED/READY/COMPLETE but is not exact canonical value | final forbidden; patch review/state; rerun architect finish review |
| Missing architect/work-order evidence packet | architect final review accepts executor self-report or metrics only | no persisted architect evidence or bounded work-order packet checked by architect | collect architect evidence or issue bounded work order, persist packet, rerun review |
| Blocker misuse | `blocker` with known next action | state/matrix/report names action | blocker forbidden; continue |
| Static smart logic | helper chooses meaning/routing/unit | static class makes semantic decision | replace with trainable/exportable unit |
| Plugin readiness only | plugin build/readiness used as runtime proof | no user-facing invocation | add VS/VS Code user entrypoint probes |
| Prompt class only | prompt categories pass, individual prompts unknown | no row per prompt | create prompt-by-prompt expected results |
| Internal helper only | test calls helper directly | no plugin command/tool-window/chat | add host invocation harness |
| Stale state | state says done or old next_action | state conflicts with matrix | update state before any claim |
| Skills override AGENTS | skill STOP/test/branch wording wins | skill conflicts with OP rules | mark skill wording internal only |
| No review/repair loop | review found gap then process stopped | no ARCHITECT_INTERNAL_REPAIR state | patch loop and continue |
| User language drift | terse codes/schema instead of human answer | report unreadable to Luba | rewrite in Luba's language |

## 11. Required plan governance block template

Every multi-step plan and child plan must contain this block in its own words:

```text
main_focus_goal:
  The exact user-facing outcome this plan must deliver.

branch_rule:
  Use current branch. Do not switch branch without Luba's explicit current command.

allowed_verification:
  List exact commands or artifact checks allowed in this phase.

forbidden_verification:
  No full dotnet test for docs/governance/registry phases unless Gate B or Luba asks.

role_loop:
  PLAN_AUTHOR_INTERNAL -> PLAN_REVIEW_INTERNAL -> ARCHITECT_INTERNAL ->
  EXECUTOR_INTERNAL -> REVIEW_INTERNAL -> ARCHITECT_INTERNAL_REPAIR ->
  EXECUTOR_INTERNAL_CONTINUE.

skills_by_lifecycle_stage:
  plan creation, plan review, execution, code review, documentation sync,
  completion verification, loophole repair.

document_rag_lookup_order:
  Where to look before asking Luba.

anti_loophole_register:
  Explicit list of forbidden soft stops and false completion paths.

state_update_points:
  Before execution, after every slice, after review, after repair, after commit/push.

completion_matrix_rows:
  Each literal user expectation mapped to evidence and pass/fail.

score_rules:
  +1 for real progress without stopping, -100 premature incomplete stop,
  -1000 severe violation or soft stop.

commit_push_boundary:
  Commit/push is required when phase gate is met but is not a stop gate.

repair_returns_to_executor:
  After governance repair, continue the plan from state.next_action.
```

If a plan lacks this block, execution cannot start.

## 12. Required state fields

The active state must include:

```json
{
  "main_focus_goal": "",
  "goal_reached": false,
  "stop_allowed": false,
  "gate_status": "IN_PROGRESS_NEXT_STEP_KNOWN",
  "next_action": "",
  "next_action_plan_source": "",
  "actionable_gaps": [],
  "current_internal_role_state": "",
  "last_role_transition_reason": "",
  "return_to_executor_required": true,
  "architect_finish_review_verdict": "",
  "executor_subagent_packet_ref": "",
  "executor_subagent_packet_checked_by_architect": false,
  "post_push_architect_recheck_passed": false,
  "loaded_skills": [],
  "plan_completion_hole_register": [],
  "completion_matrix_path": "",
  "score_audit_latest": {
    "current_score": 0,
    "last_delta": 0,
    "last_delta_reason": ""
  },
  "premature_stop_review": {
    "required_if_stop_attempted_before_goal": true,
    "loophole_found": "",
    "governing_files_to_patch": []
  },
  "commit_push_boundary": {
    "commit_required_for_phase": true,
    "push_required_for_phase": true,
    "commit_is_stop_gate": false,
    "push_is_stop_gate": false
  }
}
```

If state says `stop_allowed=true` while matrix has failed rows, state is wrong.

## 13. Required completion matrix governance rows

The completion matrix must include rows for:

1. Main focus goal.
2. Branch rule.
3. Verification policy.
4. Role loop.
5. Skill orchestration.
6. Document RAG lookup order.
7. State invariant.
8. Score rules.
9. Soft stop ban.
10. Blocker definition.
11. Commit/push boundary.
12. Documentation sync.
13. Trainable unit import/export.
14. Plugin user-facing invocation.
15. Prompt-by-prompt coverage.
16. Advanced wiki questions.
17. Runtime CPU/RAM/time/accuracy metrics.
18. Child plan governance inheritance.
19. Review/architect repair returns to architect-owned bounded work order.
20. Final evidence scope equals final claim scope.

## 14. Skill audit protocol

Architect must search loaded skills for:

```text
STOP
hard stop
wait for answer
approval
must be on main
run dotnet test
done
complete
```

Any such wording is interpreted as internal only unless it matches Luba's current
instruction, `AGENTS.md`, `CLAUDE.md`, the active plan, and the active state.

If skill text conflicts with continuation, patch:

1. The active plan.
2. `docs/HOW-TO-USE-SKILLS.md`.
3. The specific skill file if needed.
4. State and matrix.

Then continue. Do not stop at the skill repair.

## 15. Agent and CLAUDE audit protocol

Architect must verify `AGENTS.md` and `CLAUDE.md` contain active rules for:

1. Luba current instruction outranks all.
2. No branch switch without explicit instruction.
3. No broad tests without Gate B.
4. Trainable units are project assets.
5. Continue while actionable gap exists.
6. Blocker means no safe next action.
7. Mandatory state.
8. Completion matrix.
9. Premature stop self-diagnosis and repair.
10. Score penalties.
11. Runtime evidence firewall.
12. Partial progress stop firewall.
13. Post-completion challenge.
14. Skills cannot override AGENTS/CLAUDE.
15. Review/architect repair loop.
16. Plan governance orchestration.

If one is absent, patch the files before continuing execution.

## 16. Report validation protocol

Every report is checked by claim scope.

Allowed result values:

```text
PASS
FAIL
UNKNOWN
NOT_APPLICABLE
IN_PROGRESS_NEXT_STEP_KNOWN
```

Forbidden:

```text
PASS by inference
PASS by readiness only
PASS by build only when runtime was required
PASS by class coverage when prompt-by-prompt was required
PASS by internal helper when plugin entrypoint was required
```

If CPU, RAM, elapsed time, accuracy, reward margin, loss, or held-out metric was
not emitted by the runner and persisted as artifact, the value is `UNKNOWN`.

`UNKNOWN` does not mean failure. It means no fake number.

## 17. Project wiki and plugin-specific checks

Architect must verify:

1. Angular + .NET + SQL stored procedures are treated as one linked business system.
2. Validation projects are validation targets only.
3. Generic model logic lives in `42.ProjectWikiDomain`, `43.LearningLocalWikiData`,
   `25.ModelServer`, and `15.OrchestratorModel`.
4. Plugins do not embed model weights.
5. Plugins can load or reference model manifests/checkpoints.
6. Visual Studio evidence uses command/tool-window or equivalent user-facing host path.
7. Visual Studio Code evidence uses command/panel/chat or equivalent user-facing host path.
8. Every prompt in `orchestrator prompts.txt` has expected orchestration output.
9. Prompt expected outputs include unit A-to-B structure, fanout, arbiter path,
   reprocessing path, and authority source.
10. Advanced wiki questions include entity impact, flow trace, stored procedure impact,
    Angular client impact, .NET server impact, and missing evidence abstention.

## 18. Stop permission gate

Before any final answer, architect must run this logic. Executor may prepare the
input packet, but executor may not grant final permission.

First, verify the finish-review authority fields:

```text
IF persisted architect finish review verdict != ARCHITECT_VERDICT_ALLOW_FINAL:
  stop_allowed = false
  next_action = architect repair or execution continuation
  final response forbidden

ELSE IF state.architect_finish_review_verdict != ARCHITECT_VERDICT_ALLOW_FINAL:
  stop_allowed = false
  next_action = reconcile state with architect review
  final response forbidden

ELSE IF architect evidence packet or bounded executor work-order packet is missing:
  stop_allowed = false
  next_action = run architect-only evidence collection or issue bounded work order and persist packet
  final response forbidden
```

Then run the ordinary stop logic:

```text
IF completion matrix has failed row:
  stop_allowed = false
  next_action = first failed row remediation
  continue

ELSE IF state.goal_reached != true:
  stop_allowed = false
  next_action = derive from plan/state
  continue

ELSE IF git boundary is required and not satisfied:
  stop_allowed = false
  next_action = commit/push or record explicit impossibility
  continue

ELSE:
  stop_allowed = true
  final report allowed
```

There is no separate stop permission for:

```text
I wrote the protocol
I committed
I pushed
I found the next step
I need more time
The session is long
The context was compacted
The review is done
The architecture repair is done
```

Those are continuation points.

## 19. Architect review output

Architect review must output:

```text
verdict: PASS_TO_EXECUTION | REPAIR_REQUIRED_CONTINUE | REAL_BLOCKER
goal_alignment: yes/no with reason
holes_found: exact list
files_to_patch: exact list
state_update_required: yes/no
matrix_update_required: yes/no
score_delta: number and reason
next_internal_role: EXECUTOR_INTERNAL_CONTINUE unless REAL_BLOCKER
next_action: exact plan-derived action
```

`REPAIR_REQUIRED_CONTINUE` is not a stop. It means repair and continue.

## 20. Two-pass loop

The architect repeats these passes until no new governance hole appears:

1. Plan coverage pass.
2. Skill and agent conflict pass.
3. State and matrix invariant pass.
4. Role-transition simulation pass.
5. Evidence-scope pass.
6. Soft-stop and blocker-misuse pass.

If a pass finds a hole, patch the governing file, update state/matrix, and rerun
the pass. Do not hand the problem back to Luba unless it is a real blocker.

## 21. Reference verification commands

Allowed governance verification commands:

```powershell
git branch --show-current
git status --short
git diff --check
rg -n "OP-28|Plan governance|role loop|soft stop|stop_allowed" AGENTS.md CLAUDE.md docs/HOW-TO-USE-SKILLS.md
rg -n "PLAN_AUTHOR_INTERNAL|ARCHITECT_INTERNAL_REPAIR|EXECUTOR_INTERNAL_CONTINUE" 43.LearningLocalWikiData
```

Allowed JSON verification:

```powershell
Get-Content -Raw <state-or-report>.json | ConvertFrom-Json | Out-Null
```

Forbidden during this protocol unless a Gate B explicitly requires it:

```powershell
dotnet test
dotnet build
npm test
npm run build
```

## 22. Acceptance for this protocol

This protocol is accepted only if:

1. It exists in `43.LearningLocalWikiData`.
2. `AGENTS.md` references it.
3. `CLAUDE.md` references it.
4. `docs/HOW-TO-USE-SKILLS.md` references it.
5. State records the new protocol coverage hole as closed.
6. Completion matrix records the new protocol row as passed.
7. `git diff --check` passes.
8. JSON state and matrix parse.
9. The change is committed and pushed if git is available.

After acceptance, this protocol becomes the reference for future architects, but
it still does not complete the project-local wiki plan. The next executor action
continues from the active state and first failed completion matrix row.

## 22.1. Architect-owned execution review

This protocol must verify that executor never owns the session.

Allowed control chain:

```text
ARCHITECT_INTERNAL_SESSION_OWNER
  -> ARCHITECT_ISSUES_BOUNDED_WORK_ORDER
  -> EXECUTOR_INTERNAL_WORKER
  -> EXECUTOR_RETURNS_WORK_ORDER_RESULT
  -> ARCHITECT_INTERNAL_REVIEW
  -> ARCHITECT_DECIDES_NEXT_WORK_ORDER_OR_FINAL_VERDICT
```

Forbidden control chains:

```text
EXECUTOR_INTERNAL -> final response
EXECUTOR_INTERNAL -> self review -> done
EXECUTOR_INTERNAL -> vague next step -> pause
ARCHITECT_INTERNAL -> hidden JSON review only -> final response
ARCHITECT_INTERNAL -> product/runtime/training code edit without work order
```

Every plan, skill, agent file, and state file must make this visible:

1. Architect is the session owner for multi-step work.
2. Executor authority exists only inside one bounded work order.
3. Work order scope names files, commands, forbidden actions, expected artifacts,
   state updates, commit/push expectation, return condition, and evidence packet.
4. Executor authority expires after the work order result or any pause/final
   attempt.
5. Architect final review must be visible in the user-facing response when Luba
   asks for architect, review, coverage, loopholes, settings, or why work
   stopped.
6. Persisted JSON is evidence only. It is not a role handoff and not a visible
   architect verdict.
7. Architect may edit governance directly but may not implement
   product/runtime/training code directly.

Detector:

```text
Any response, state, plan, or protocol lets executor choose finality, keep
session control after a slice, or replace visible architect review with a hidden
artifact.
```

Mandatory repair:

```text
1. Revoke executor authority.
2. Switch to ARCHITECT_INTERNAL_REPAIR.
3. Patch AGENTS.md, CLAUDE.md, protocol, plan, skill, or state where the loophole lives.
4. Record score_delta = -1000 for executor self-finalization or wrong-role finality.
5. Record the repaired hole in state and matrix.
6. Continue only by architect-owned bounded work order or architect final review.
```

Acceptance:

```text
session_owner_role == ARCHITECT_INTERNAL
executor_standing_authority == false
bounded_work_order_required == true
executor_final_response_forbidden == true
visible_architect_review_required == true
hidden_json_review_is_not_final == true
architect_product_code_execution_forbidden == true
```

## 23. HOLE-034 final repair summary stop

Detector:

```text
A user-facing final response reports that governance repair, commit, push, or diagnosis was completed while the active state has goal_reached=false, stop_allowed=false, or architect_finish_review_verdict != ARCHITECT_VERDICT_ALLOW_FINAL.
```

Why it is a loophole:

```text
The repair report becomes a soft stop even though the plan still has a next action. It converts architecture repair into a hidden stop gate.
```

Mandatory repair:

```text
1. Record HOLE-034 in state and completion matrix.
2. Apply -1000 score_delta for final_repair_summary_stop.
3. Patch AGENTS.md, CLAUDE.md, this protocol, and the active plan.
4. Keep ARCHITECT_INTERNAL as session owner.
5. Issue a bounded EXECUTOR_INTERNAL work order only if implementation is needed.
6. Persist the returned work-order result packet or architect-only evidence packet.
7. Update state.next_action from the packet or from the active plan if the packet is too vague.
8. Continue execution; do not send a final repair report unless exact ARCHITECT_VERDICT_ALLOW_FINAL is present after post-mutation review.
```

Acceptance:

```text
final_repair_summary_stop_forbidden == true
bounded_work_order_or_architect_evidence_after_repair_required == true
repair_checkpoint_not_final == true
state_goal_reached_false_blocks_final == true
```

## 24. HOLE-035 continuation without concrete next action

Detector:

```text
state.architect_finish_review_verdict == ARCHITECT_VERDICT_CONTINUE_EXECUTION
AND state.goal_reached == false
AND matrix.failed_count == 0
AND state.next_action does not name OP-30 final review or a concrete failed row/remediation.
```

Why it is a loophole:

```text
The executor is told to continue but has no concrete work item. This silently becomes a stop or vague status loop.
```

Mandatory repair:

```text
Either run canonical OP-30 final finish review immediately, or add a concrete failed matrix row and set state.next_action to that row's remediation. A generic continuation sentence is invalid.
```

Acceptance:

```text
continue_verdict_has_concrete_next_action == true
zero_failed_rows_routes_to_OP30_final_review == true
empty_or_generic_next_action_forbidden == true
```

## 25. HOLE-036 next-action source divergence

Detector:

```text
After a user challenge, state.next_action, last_plan_reminder.next_action, execution_attempt_latest.next_action, completion_matrix.next_action, first failed row, and latest report next_action fields do not converge.
```

Why it is a loophole:

```text
The executor can stop by choosing the most convenient next_action source and ignoring another source that still names work.
```

Mandatory repair:

```text
1. Reopen prior ALLOW_FINAL.
2. Set goal_reached=false and stop_allowed=false.
3. Record HOLE-036 in state and matrix.
4. Reconcile stale next_action fields to a single concrete next action.
5. Rerun OP-30 only after convergence, or continue the first concrete failed row.
```

Acceptance:

```text
next_action_sources_compared == true
next_action_sources_converged == true
stale_next_actions_invalidated == true
```
