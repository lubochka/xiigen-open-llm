# Russian status and execution log template

This template is for future statuses in the chat and for execution logs. It makes the
visible report understandable to a human and does not allow hiding the meaning behind internal
labels. The template itself does not prove the behaviour of the product or final readiness.
(EN: This template is for future chat/status reports. It makes the status understandable to a human and does not allow meaning to be hidden behind opaque labels. The template itself does not prove product behavior or final readiness.)

A filled-in template does not prove readability yet. For examples of a work
order, explanations in diagrams, code blocks and tables, and for large
rewrites the central two-layer contract applies,
`docs/skills/output-readability-gate-SKILL.md`: first the human meaning and a
checkable fragment, then the technical fields as evidence.

## HUMAN_HEARTBEAT_STATUS_GATE

For long-running agents/tools, every visible update starts with a simple human sentence: what is running, what is known, what is not accepted yet, and what happens next. Never start progress with only `claim_scope`, `evidence_scope`, or other machine fields.

`ROUTINE_PROGRESS_COMPACT_EVIDENCE_GATE`: ordinary commentary heartbeat/progress
updates must be a short human paragraph or compact human board first. They may
omit the full claim/evidence schema. If evidence fields are useful in routine
commentary, keep them to one short `Evidence:` sentence or at most two short
support lines. Full claim/evidence schema belongs to worker return packets,
acceptance/rejection reviews, final summaries, and direct audit/evidence
answers. A report that formally starts with `Phase...` but then dumps a long raw
claim/evidence block is still `STATUS_FORMAT_HUMAN_GATE_FAILED` when the visible
message is not skimmable.

For progress on code, product or training the first sentence says in the operator's language:
why the product needs this, what already exists or has changed now, what is being
checked, and which useful action is next. Do not begin with a list of everything
that is absent. Use counters only when meaningful product
steps are known. An honest boundary is needed, but a compact one: real blockers are visible, the report does not
turn into a wall of negations.

## PRODUCT_LEVEL_HUMAN_ACCEPTANCE_REPORT

Use this block for pieces of code, product status, acceptance of work, a
report about commit/push or an artifact next to training. For an ordinary short
heartbeat the whole block is not required.

```text
What the user can do now:
<the behaviour of the product and one example of an input/output or a scenario>

How the algorithm works without code:
<the domain goal, the steps in order, where the logic runs>

What this does NOT mix up with training:
<what is a check, a saving and a reopening; what changes the trained state; whether there was a real launch of training with metrics>

Expected / actually checked:
<the expected behaviour; the actual successful, erroneous/negative and saving cases; what the tests did not prove>

Architecture/flow, if they changed:
<a link to the live UML/diagram/simulation of branches or "did not change">

What remains before the first launch of training:
<the smallest remaining steps from the current code/plan>

What remains separately before readiness for measurement and reuse:
<metrics, a checking set, reopening/reuse, export/import/rollback, if they are still needed>

Published now / not published yet:
<what is already in the published state, what is only local or waits for commit/push>
```

A bad example commit/status: `reopen-from-saved-DPO; task identity;
repository-owned grouping; 18 fake-case checks; sealed checkpoint publication;
next slice`. It fails if it does not explain the behaviour before/after, why the
product needs this, how the algorithm works, what was really checked, and whether
the checkpoint is training or only a check of saving and
reopening.

A good hypothetical example for this product, which must not be passed off as an already
checked fact without proof: "The previous weights of the task parsing model
were loaded. The checker model found an error on a separate task. The permitted
open Chinese model received the old DPO pairs only as examples of a good
and a bad answer, without the held-out exam tasks/answers, and proposed
a corrected new DPO pair from the best and the worst plan; the answer of the paid model
stays only an external anchor of quality, not a side of the DPO pair and not a training
row. The new pair is saved with its history before training. The existing weights were trained further only with the new pair
and not retrained anew on the whole base. The checker model evaluated
the quality on separate tasks again. Expected: the error goes away without a deterioration on
the control tasks. Actual: <the result of the evaluation>. If the quality is worse, the
next action is a full technical rollback to the state before the last pair and a new
corrected pair. If there was no such evaluation, the report must say: training and
quality have not been checked yet. Technical checks can confirm storage,
loading and technical rollback but do not by themselves prove the quality of the model."

`HYBRID_STATUS_PACKET_DUMP_FORBIDDEN`: a formal human board plus a long raw
claim/evidence packet is unreadable hybrid status, not readable progress. Reject
`Phase/Step/Status` text followed by `claim_scope`, `evidence_scope`,
`count_claimed`, `independent_evidence_count`, `subagent_id_or_NONE`, or
`downgrade_needed` as the main body; reject phase/status prose followed by a raw
worker packet or machine inventory. The parent must summarize the worker packet
in one or two human sentences or a compact board first. Routine progress may add
only one short `Evidence:` sentence or 1-2 compact support lines; full schemas
belong only in worker return packets, acceptance/rejection reviews, final
summaries, or explicit audit/evidence answers.
formal human opening plus raw claim/evidence/inventory/subagent packet dump is
`STATUS_FORMAT_HUMAN_GATE_FAILED` when the raw packet is the main visible
content or longer than 1-2 compact evidence lines.

Parent must translate worker machine fields into human language before showing
them to Luba. Do not quote raw `claim_scope/evidence_scope` blocks as the main
status. For spawned workers, `subagent_id_or_NONE: NONE` is a format defect; the
worker must use `UNKNOWN_IN_SUBAGENT` when it cannot see its id, and the parent
must reconcile the actual platform id before accepting the packet.
`POST_GOVERNANCE_PATCH_RESUME_PRODUCT_EXECUTION`: after a governance human-gate
patch, active product execution must resume through the next authorized product
worker or recovery route; governance repair is not completion.
`PRODUCT_CODE_CONTINUATION_ONLY`: after governance/skill/rule/agent-file repair
for a live product/code/QA task, the visible status must name the next
product/code/QA execution worker or narrowed recovery worker for the concrete
`audit_union_row_id` or `next_product_code_slice`. Another governance worker,
read-only scan, status package, `NO_PATCH`, rule readback, or packet-formatting
repair is not product/code continuation.
`PRODUCT_WORKER_NO_PACKET_ZERO_ACCEPTED_REQUIRES_RECOVERY`: `shutdown`,
`not_found`, interrupted, no packet, or 0 accepted product evidence from the
product/code worker is zero accepted product work and must be shown as a
recovery queue, not as a final blocker.

A wait timeout must be reported as: agent still running / no result accepted yet / next heartbeat or recovery step.

`not_found`, `interrupted`, or `shutdown` must be reported as: 0 accepted result / recovery worker or narrowed work order, not as Luba's blocker.

If Luba asks whether she must debug agents, answer no: the parent owns orchestration recovery.

Keep updates short but not silent.

### NO_FALSE_STOP_AFTER_GOVERNANCE_REPAIR

`false_stop_rule_presence_not_enforcement`: `rule presence is not enforcement`.
After any governance/skill/guide/agent-file repair or `NO_PATCH`, a visible
status/final is invalid while product/code/QA work remains unless it names the
next product slice worker/recovery worker or a true external blocker.
`NO_PATCH from a governance worker is not product progress`.
`governance repair is not product continuation evidence`.
`status/final after governance repair must name the next product slice worker or true external blocker`.
Shutdown, `not_found`, interrupted, no packet, or 0 accepted product evidence
must be explained as recovery for the next product slice, not as a stop.

### PRE_FINAL_CONTINUATION_ENFORCEMENT_STATUS

`pre_final_continuation_enforcement_required`: before visible status/final/hold/no-safe-work/completion, show the continuation check in human language: active task open, next bounded product/review/governance action, pending packet verification, required passes remaining, next worker started or waited this turn, and true external blocker certificate.
`parent_must_run_pre_final_check_before_status_final`.
`final_packet_forbidden_when_next_bounded_action_exists`.
`governance_repair_acceptance_requires_next_worker_started_or_true_blocker`.
`after_governance_repair_spawn_or_wait_next_product_review_worker`: after a governance repair, continue the current explicitly ordered bounded result; do not hard-code an old phase such as a past review pass number into the universal template.
`NO_PATCH_requires_product_continuation_check`.
`rule_text_present_but_not_enforced_is_failure`.
`subagent_wait_heartbeat_required_before_wait`.
`one_active_agent_does_not_mean_wait_silently`.

If governance was repaired or `NO_PATCH` returned and product/review work remains, status must say the next worker was started, waited, or reviewed, or name exact true external blocker proof. Otherwise classify the old answer as `premature_final_after_governance_repair` and continue the next bounded product/review slice.

## POST_GOVERNANCE_PRODUCT_SLICE_STATUS_GATE

After governance, skill, guide, prompt, or agent-file repair, the visible human
status must say what product slice is currently running next. Governance repair
is not completion. `rule presence is not enforcement`, and `NO_PATCH from a
governance worker is not product progress`.

`governance repair is not product continuation evidence`: a governance/skill/
guide/agent-file repair, verification, or no-change result does not satisfy the
next product/code/QA execution slice.

If product/code/QA work remains, the visible human status must answer these
meanings in Russian or the operator's language before any final/status
boundary: which product/code/QA slice continues next; who is running or
recovering it; whether that work is running, accepted, under recovery, reviewed,
or rejected; and how many product packets have actually been accepted. Internal
packets may map those meanings to `next_product_code_slice`,
`current_worker_or_recovery_worker_id`,
`current_worker_or_recovery_worker_status`, and
`accepted_product_packet_count` after the human explanation.

If the parent says the rule already exists or reports `NO_PATCH` and stops
without starting/reviewing the next product/code/QA worker or narrowed recovery
worker, classify `false_stop_rule_presence_not_enforcement`. A product-worker
`shutdown`, `not_found`, interrupted, no packet, or 0 accepted evidence is a
recovery queue, not a true external blocker.
`status/final after governance repair must name the next product slice worker or true external blocker`: when product/code/QA execution remains, status/final after governance repair must name the active product slice and worker/recovery worker, or record a true external blocker; `shutdown`, `not_found`, no packet, interrupted, and 0 accepted evidence are recovery queues, not true external blockers.

## VISIBLE_RUSSIAN_MUST_BE_READABLE_GATE

Visible operator-language text in this template and in operator-language progress/status output must be readable (Russian for the original author). Do not emit mojibake, broken encoding, or machine-looking text where the user needs a human status.

## STATUS_FORMAT_HUMAN_GATE_ALWAYS_REQUIRED

Every progress/status/review/final/worker packet visible to Luba must pass this
human gate before any machine block, raw packet, JSON, ledger row, STATE path,
validator label, or other opaque status. `STATUS_FORMAT_CHALLENGE_REPAIR` is a
special case of the same gate: when Luba challenges the status format, including
`Формат статуса работы не соответствует требованиям` or the misspelled `Формат статуса работы не соответсвует требованиям`
(both: the format of the work status does not meet the requirements), `не читабельно` (not readable), `нечитабельно` (unreadable),
or `format lost`, answer first, classify `status_format_governance_gap` or
`STATUS_FORMAT_HUMAN_GATE_FAILED`, patch or verify the governing rule, and only
then continue execution. A returned sub-agent packet is not user-visible status
until the parent translates it into this canonical operator-language status block. The canonical template below is shown as an example in the operator's language (original author's Russian):

```text
Phase X of Y: <human name>. Phase purpose: <what this phase solves for the project/user>.
Step X.Y of X.N: <human name>. Step purpose: <what this step proves/repairs>.
Status: <a simple explanation in the operator's language; an internal code such as DONE/NEEDS_FIX can be added after the meaning>.
Total: <the total number of phases/steps/work to which the status refers>.
Done: <what is really finished, with the evidence boundary>.
In progress: <what is being done now and by whom/what>.
Remaining:
1. <a remaining step and its meaning>.
2. <a remaining step and its meaning>.
Review found: <what the check found, or "not checked yet">.
What was fixed: <what was changed, or "nothing fixed yet">.
Next action: <the next bounded action or "none": the human name of every step, the number of the work item only in parentheses after the name; a list of bare numbers is forbidden>.
If work still remains: this is an interim status and not a stop; the next bounded step is named above.
Evidence: <optional one short support sentence or 1-2 compact evidence lines for routine progress>.
```

If `remaining_count > 0`, the visible status must express in Russian/operator
language that this is interim status, not a stop, and name the next bounded
action. The English anchor `final/status/report/commit-push/status-board is not
a stop while authorized work remains` may appear only as an internal/reference
anchor after the human sentence. The canonical block above is the user-visible
status; supporting JSON, tables, ledgers, file paths, or claim fields may follow
only as evidence.
For ordinary commentary progress, the support tail is capped at one `Evidence:`
sentence or 1-2 short lines. Use the full claim/evidence schema only for worker
return packets, acceptance/rejection reviews, final summaries, and explicit
audit/evidence answers.

Reject the visible packet as `STATUS_FORMAT_HUMAN_GATE_FAILED` when it is a
machine-only packet, raw `claim_scope` block without the operator-language phase/step/
status board, bare label such as `NEEDS_FIX`, `packet accepted`, `QSG`,
`boundary pass`, a STATE/JSON path, an informal partial board, or a formal
`Phase...` opening followed by a long raw evidence dump that makes the message
unskimmable.

Bad: `Phase 9... Status: REVIEWING... claim_scope: ... evidence_scope: ...
count_claimed: ... subagent_id_or_NONE: ... downgrade_needed: ...`.
A good short progress report: one paragraph or a board in the operator's language, then one
short line `Evidence:` if necessary.

## Status board template

```text
Total:
<the whole result that still has to be closed, in human language>

Done:
<what was really created/checked in this phase, with exact references to the artifacts>

Now:
<the current boundary of evidence, closed/open claims, counters and what is not closed>

Remaining:
<the next bounded work order and what it has no right to claim>

(English rendering from DTC:)

Total:
<all the work that still needs to be closed, in human language>

Done:
<what was actually created/verified in this phase, with exact artifact refs>

Now:
<current evidence boundary, claim locks, count status, what is not closed>

Remaining:
<next bounded work order and what it is not allowed to claim>
```

## Current count examples

```text
Total: six directions have to be closed by evidence: a live launch in the
hosts, a comparison of token spending on nine pairs, an evaluation of quality on nine
rows, a check of learnability and of the model life cycle on nine rows,
a check of the documentation and ten final checks.
Done: the preparation of the documentation update is published; the documentation
edit covered the permitted sections; the check of the documentation concerns only the
documents.
Now: the live UI/chat path is not closed yet; for tokens, quality, learnability and the
life cycle 0 of 9 are accepted; 0 of 10 final checks are accepted; the claims
about readiness stay closed.
Remaining: launch the next independent track of evidence on the runtime,
tokens, quality or learnability; final readiness must not be claimed without
real evidence.

(English rendering from DTC:)

Total: close six evidence tracks: live host run, token comparison on nine pairs,
quality scoring on nine rows, learnability/model lifecycle on nine rows,
documentation review, and ten final reviews.
Done: documentation-update preparation is published; the documentation edit
covered the allowed sections; documentation QA proves documents only.
Now: the live UI/chat path is not closed; token, quality, learnability and
lifecycle tracks have 0 of 9 accepted rows; final reviews have 0 of 10 accepted
records; readiness claims remain closed.
Remaining: run the next independent runtime, token, quality, or learnability
evidence track; do not claim final readiness without real evidence.
```

## Claim lock table

| Claim | Current value | Human explanation |
|---|---|---|
| token savings claimed | false | Token pairs are 0/9 now. |
| quality improvement claimed | false | Quality rows ready for actual scoring are 0/9. |
| full semantic quality claimed | false | Scoring and controls are not complete. |
| learnability claimed | false | Trainable DPO rows 0/9 and lifecycle rows 0/9. |
| full runtime readiness claimed | false | Full UI/chat readiness is not closed. |
| common model readiness claimed | false | Common source/material/lifecycle proof is not present. |
| target promotion claimed | false | No target mutation/promotion happened in docs-edit. |
| locator update claimed | false | No locator update happened in docs-edit. |
| final readiness claimed | false | Final reviews counted 0/10. |

## Execution log fields

This table is a technical reference after the human status and not the main
visible report.

| Field | Fill with |
|---|---|
| Current phase | Work order id and plain explanation. |
| Current sub-agent | Sub-agent id or "bounded docs-edit sub-agent". |
| Changed files | Exact paths only. |
| Evidence artifacts | Exact artifact folder and files. |
| Allowed verification | Exact checks; do not list forbidden commands as run. |
| Forbidden actions preserved | Runtime/eval/training/DPO/checkpoint/model/external AI/git add/commit/push when applicable. |
| Claim locks | Explicit false/true table with human explanation. |
| Next bounded work order | Exact id and scope. |

## Next bounded work order template

Use an exact work order id and scope. The next work order must say what it may prove and what it may not prove.

## Example phase note

```text
Current phase: the check of the documentation after the edits. It checks the updated
documents, creates evidence of the check and can correct wordings
only in permitted documents. It does not launch the product, an evaluation of quality,
training or model commands. The technical name of the phase:
DOCS-QA-DOCUMENTATION-UPDATE-REVIEW-01_NO_FINAL_READINESS.

Current executor: a bounded checker of the documentation.

Changed files: <the exact list of files>.

The next bounded work order: a check of the missing live evidence through a
runtime/host scenario or a more exact recovery task named in the
current state. The technical name can be
RUNTIME-CLAUDE-CURSOR-CODEX-LIVE-EVIDENCE-PLAN-OR-REPAIR-01.
```

## How to avoid opaque labels

Bad:

```text
STATUS: PASS.
```

Good:

```text
The check passed only for the coverage of the documentation: the JSON files are readable,
the permitted changed files pass the whitespace check of the diff, and the search for
overclaims found no positive claim of readiness. This does not
prove the runtime, the saving of tokens, an improvement of quality, training or
final readiness.
```

## An internal number never stands alone (`NO_BARE_IDENTIFIER_RULE`, 23.08.26)

A rule for any status, heartbeat, commit message and "Next
action" line from the executor, the reviewer and the parent architect: any internal
number or code (a work item W-NNN, a gap G-NN, a decision D-NN, a scenario S-NN,
an item №NN, a phase P0..P6, a gate QSG, a hash, a full test name FQN, a results file
TRX, a class name) is permitted ONLY in parentheses right after the full human
name and purpose, every time and not only at the first mention. A bare number, a
list of numbers, an arrow chain of numbers and a line "References: …" are forbidden;
instead of the line "References" one writes "Where this is recorded: <human name>
(number N in the file <file name>, section …)". Before sending, do the "test of an
unfamiliar reader" (a person who knows none of the numbers understands every
sentence) and an automatic check by grep for
`\bW-[0-9]+\b|\bG-[0-9]+\b|\bD-[0-9]+\b|\bS-[0-9]+\b|\bQSG[0-9]*\b`: every
match is in parentheses after a human name, otherwise the report
is rewritten. A violation = `bare_identifier_to_owner` (-500; a repeat after
Luba's remark is -1000).
(EN: An internal identifier never stands alone in owner-facing text — human
name first, number in parentheses after it, every time; bare ids, id lists,
id chains and "References:" lines are violations for executor, reviewer and
parent alike; the "References" line is replaced by "Where this is recorded:
<human name> (number N in file <file name>, section …)".)

Bad (a quote of 23.08.26 given by Luba, translated from Russian):

```text
References: W-203, W-169.
W-203 full run on HEAD → re-review of 2 suspicious commits (W-169) → W-197/W-200/W-201 hygiene.
```

Good:

```text
Next, the executor: (1) runs all tests of the project on the published code to see the real breakages (work item 203); (2) checks again two commits where the expectations of tests may have been adjusted to the code instead of repairing the code (row 169); (3) clears garbage from the working folder: stops tracking the folder of test results, cleans the temporary folder of tests, deletes the temporary working copy (rows 197, 200, 201).
Where this is recorded: the plan of the remaining work, the section of code changes (rows 169, 197, 200, 201, 203 in the file 23.08.26WorkLeft-01-code-changes.md).
```
