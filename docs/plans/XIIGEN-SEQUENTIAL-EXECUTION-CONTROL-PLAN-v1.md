# XIIGen sequential execution-control plan v1

The document was created for one purpose: to remove the jumps between phases. From now on the project
is carried out only by one numeric list of phases. All old names like
QSG, DCM, CL, CU, CX, REVIEW, tail, repair or formatting may exist
only as sub-items inside the active numeric phase.

Date of fixing the control board: 2026-06-24.

## 1. Luba's current command and the boundary of authority

Luba's current command:

> I need a new plan that will be carried out exactly in order and in which
> it will be absolutely clear at the stage of execution where we are: which phase, only
> numbers may be used, what concretely this phase solves, and how many actions are left until
> completion, in human language. Which phases are left, which are completely
> finished; these jumps between phases are an absolute mess!!!

Luba's additional requirement for this version:

> done/in-progress/remaining: the numbering by substeps is important here: number of the phase.
> number of the step. status

What is permitted now: create this plan.

Current update of Phase 14 after p14-fix-11:

> Review p14-fix-10 evidence, fix confusing wording if needed, and update the
> active Phase 14 status if the evidence qualifies as Tier B DONE_WITH_SCOPE
> for 14.04.

Current update of Phase 14 after Luba's remark about the invisible desktop-run:

> I do not see anything happening on the computer; maybe it is necessary to explain
> in more detail how to start programs through owning the screen???

Current update of Phase 14 after the p14-fix-13 real desktop screen-control run:

> Execute Phase 14.13 real desktop screen-control proof for XIIGen extension
> hosts on this computer ... It must try real visible applications for Claude,
> Cursor, and Codex; if a host cannot be controlled, record exact blocker and
> do not mark that host full-ready.

The historical result of p14-fix-13, superseded by p14-fix-14, is recorded in
`artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-13-real-desktop-screen-control-20260624T041937Z/`.
Cursor got a fresh real app marker screenshot, Claude got a fresh real app
marker screenshot in input without prompt submission, but both hosts stay
extension-blocked for full host runtime. Codex got real Codex app/plugin
surface screenshots and a local installed-plugin core-boundary trace, but an accepted
Codex visible marker was not obtained in this run. This is only the historical/superseded
status of p14-fix-13; it is not the active current pointer after p14-fix-14.

Current update of Phase 14 after the p14-fix-14 Codex-only visible marker run:

The result of p14-fix-14 is recorded in
`artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-14-codex-visible-marker-20260624T044217Z/`.
Codex was activated as the real window
`C:\Program Files\WindowsApps\OpenAI.Codex_26.616.6631.0_x64__2p2nqsd0c76g0\app\Codex.exe`.
Commit/review-safe screenshot `review-safe/codex-command-palette-visible-marker-review-safe.png`
is the preferred pushed evidence copy; raw screenshot
`raw/codex/codex-command-palette-visible-marker-lowlevel-paste.png`
remains local/raw source evidence.
Raw source screenshot `raw/codex/codex-command-palette-visible-marker-lowlevel-paste.png`
shows the Codex desktop chrome, the Codex command/search palette and the fresh marker
`P14-REAL-CODEX-20260624T044217Z`. Same-run installed-plugin/core trace
`traces/codex/trace.json` uses the same marker as `correlation_id`.
Codex status for 14.13: `DONE_REAL_APP_SCREENSHOT_AND_EXTENSION_TRACE`.
Scope limitation: this proves Codex app/plugin visible marker plus
installed-plugin/core boundary only; this does not prove full Codex chat UI
readiness, token savings, semantic quality improvement, learnability, training
or checkpoint mutation.

The active status of 14.13 after p14-fix-14:
`DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`.

The active counter of the plan after p14-fix-14: 115/115 substeps
DONE-with-scope; 0 IN_PROGRESS; 0 NEEDS_FIX; 0 REMAINING. This is not product
readiness, not full extension readiness and not full chat UI readiness.

For the current status-consistency repair it is permitted only to correct wording/counts
in this plan. It is not permitted to start a new UI test, to claim product readiness,
to claim packaged Claude Desktop/chat-tab readiness, to claim full Codex chat UI
readiness, to edit unrelated files or to perform git stage/commit/push.

What is not permitted now:

- do not edit code;
- do not continue commit/push of phase 03;
- do not start phase 04;
- do not run `git add`, `git commit`, `git push`;
- do not claim readiness of the project;
- do not use external AI, external models, browser/host runs or
  unrelated tools without a separate explicit permission by Luba.

The role of the parent session after the plan is accepted: only orchestration, review and commit
of accepted changes. Execution and review are performed by bounded sub-agents.

## 2. The honest state now

The old Phase 14.12 final boundary stays accepted only as a scoped boundary on
the evidence already recorded. After p14-fix-13 and p14-fix-14 the separate step 14.13
is now closed in an honest scoped status:
`DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`.

The counter of the current plan after p14-fix-14: 115 substeps; 115 DONE-with-scope;
0 IN_PROGRESS; 0 NEEDS_FIX; 0 REMAINING. Inside 14.13 there is no longer a remaining
work item; only limitations/non-claims for future product work stay.

Host evidence for 14.13:

- Claude: `DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED`. There is a real
  Claude app marker screenshot from p14-fix-13; external prompt was not
  submitted; a XIIGen extension/runtime trace from Claude UI is not proven.
  Commit/review-safe screenshot:
  `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-13-real-desktop-screen-control-20260624T041937Z/review-safe/claude-window-real-marker-review-safe.png`;
  raw screenshot remains local/raw evidence.
- Cursor: `DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED`. There is a real
  Cursor app marker screenshot from p14-fix-13; XIIGen extension/runtime
  invocation from Cursor UI in p14-fix-13 is not proven.
  Commit/review-safe screenshot:
  `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-13-real-desktop-screen-control-20260624T041937Z/review-safe/cursor-window-real-marker-review-safe.png`;
  raw screenshot remains local/raw evidence.
- Codex: `DONE_REAL_APP_SCREENSHOT_AND_EXTENSION_TRACE`. There is a real Codex
  Desktop/plugin surface screenshot with marker `P14-REAL-CODEX-20260624T044217Z`
  from p14-fix-14 plus same-marker installed-plugin/core trace; trace has
  `host_runtime_claimed=false`.
  Commit/review-safe screenshot:
  `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-14-codex-visible-marker-20260624T044217Z/review-safe/codex-command-palette-visible-marker-review-safe.png`;
  raw screenshot remains local/raw evidence.

This is not absolute product-readiness and not a marketing-ready claim. Not proven:
packaged Claude Desktop/chat-tab readiness, Cursor extension/runtime invocation
from the p14-fix-13 UI, full Codex chat UI readiness, full extension readiness,
token savings, semantic quality improvement, learnability/training,
checkpoint mutation/promotion and locator update beyond the recorded evidence.

Phase 04 `PromptToTask universal task contract` counts as DONE:
PromptToTask universal contract slice passed review, parent commit/push boundary
completed, the changes pushed through commit `0f1279047`, branch synced. This
control board records phase 04 as closed and moves the status-pointer to
phase 05 without a start of implementation.

Phase 05 `OrchestrationReasoning full trained planner` counts as DONE:
OrchestrationReasoning trained planner slice passed review, parent commit/push
boundary completed, the changes pushed through commit `e768fc254`, branch synced.
This control board recorded phase 05 as closed; the following phase 06
is closed by a separate boundary below.

Phase 06 `SkillSelection full trained selector` counts as DONE:
SkillSelection trained selector slice passed review, parent commit/push boundary
completed, the changes pushed through commit `5e9dbaaa9`, branch synced. This
control board records phase 06 as closed and moves the status-pointer to
phase 07 without a start of implementation.

Phase 07 `ResultGap, missing-pattern and correction DPO` counts as DONE:
ResultGap/missing-pattern/correction DPO slice passed review, writer-level tests
PASS, parent commit/push boundary completed, the changes pushed through commit
`5adc48c50`, branch synced. Result gaps and user corrections now create
safe/quarantined DPO candidates; generic bad outputs are quarantined and do not count as
train-ready. This control board records phase 07 as closed and moves the
status-pointer to phase 08 without a start of implementation.

Phase 08 `Common/user two-leg learning lifecycle` counts as DONE:
the Common/global and personal/adaptive legs are separated; a representative SkillSelection
user lifecycle proves backup/export/import/restore/share approval,
continue-training and rollback without absolute-path leakage. Evidence: commit
`56146a268`, 3 reviews PASS, Phase08 tests PASS. Non-claim: executable
lifecycle proof is SkillSelection-only; PromptToTask,
OrchestrationReasoning and ResultGap/correction stay required but were not
executed in Phase 08. This control board records phase 08 as closed and
moves the status-pointer to phase 09 without a start of implementation.

Phase 09 `Claude full extension live proof` counts as DONE:
Claude package/entrypoint wiring is proven; the handler-level request path to the core
works; the visible success/error path is recorded; debug off/on traces are verified;
the same-run correlation id confirms core handling in the same runtime session.
Evidence: Claude commits `cc953ef`, `e4eaac7`; core evidence commit
`97bf9348e`; review 1/2 after fix PASS, review 2/2 PASS, targeted format review
PASS. Non-claim: this is a handler-level Claude proof, not the full Claude Desktop UI and
not Cursor/Codex/all-host readiness. This control board records phase 09 as
closed and moves the status-pointer to phase 10 without a start of implementation.

Phase 10 `Cursor full extension live proof` counts as DONE:
Cursor package/entrypoint command wiring is proven; the bounded Extension Host command
path to the core works; the visible success/error path is recorded; debug off/on traces
are verified; the same-run correlation id confirms core handling in the same
runtime session. Evidence: Cursor commit `c92cf73`; core evidence commit
`5de1f3e69`; review 1/2 PASS, review 2/2 PASS, targeted format review PASS.
Non-claim: this is a bounded Cursor Extension Host command proof, not a full manual
Cursor UI screenshot and not all-host readiness. This control board records
phase 10 as closed and moves the status-pointer to phase 11 without a start of
implementation.

Phase 11 `Codex full extension live proof` counts as DONE:
installed Codex plugin skill surface loaded; `src/codex-entrypoint.js` ran
through node; debug off/on reached `llm_mvp_core`; controlled
`invalid_request` error path visible; same-run correlation id recorded; two
reviews PASS. Evidence: `87e125e1d phase 11: add codex plugin proof evidence`;
`2d631cb5b governance: require fail-fast commit prechecks`. Non-claim: Phase 11
did not prove token savings, quality improvement, learnability, training,
checkpoint mutation, full Codex chat UI or all-host readiness. This control
board records phase 11 as closed and moves the status-pointer to phase 12 without
a start of implementation.

## 3. We are here now

There is exactly one active phase:

Phase 12/14: DONE / finished. Cross-host token and quality comparison.

What phase 12 solved: it checked the cross-host token and quality comparison through
adapter/core traces and evidence on the model checkpoint, without turning the token delta into
a statement of full readiness of the product.

Steps 12.01-12.10: DONE / finished.

What Phase 12 proved: 9/9 adaptive responses have
`orchestration_reasoning_status=orchestration_plan_produced`; 9/9 internal
learned status; 0 fallback matches; 9/9 structured plan evidence; 9/9 adaptive
rubric pass; 9/9 token reduction accepted; targeted tests PASS, 35/35 for
`OrchestrationReasoningStateLoadingTests` and
`XiigenExtensionApiContractsTests`.

Evidence commits Phase 12: `f1697513b phase 12: record blocked token quality
evidence`; `1b9eee8a7 phase 12: produce universal orchestration evidence`.

Phase 13/14: DONE / finished. QA automation, documentation, and no-overclaim
evidence.

Steps 13.01-13.08: DONE / finished.

What phase 13 solved: it made the dashboard/API/smoke evidence automated,
human-readable and safely limited, so that it cannot be passed off as
final readiness.

Evidence commit Phase 13: `31471d277 phase 13: add qa docs no-overclaim
evidence`.

Parent verification Phase 13 PASS: `tools/phase13-qa-docs-no-overclaim.ps1
-Json`; `dotnet test Tests/LlmFromScratch.Tests.csproj --filter
"ApiDashboard|XiigenExtensionApi" --no-restore --nologo` PASS, 83/83; `dotnet
test Tests.ApiDashboardWpf/Tests.ApiDashboardWpf.csproj --no-restore --nologo`
PASS, 9/9; no-overclaim self-check rejected the positive forbidden line and
allowed the negative wording; generated artifacts were fixed to UTF-8 no BOM,
LF-only, no trailing whitespace.

Phase 14/14: DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED. The ten final
reviews, the 14.12 scoped boundary and the 14.13 real desktop screen-control evidence
are closed in the recorded scope. This is not full product readiness and not full extension
readiness.

Step 14.13/14.13: DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED / real desktop
screen-control proof collected with explicit host limitations.
The old step 14.12/14.12 stays DONE only as a scoped final boundary. Boundary
packet:
`artifacts/extension-runtime-token-quality-learnability/phase-14-final-boundary/p14-final-boundary-20260624-070127/phase14-final-boundary-report.md`
and the machine-readable sibling
`artifacts/extension-runtime-token-quality-learnability/phase-14-final-boundary/p14-final-boundary-20260624-070127/phase14-final-boundary-report.json`.

What phase 14 has solved now: it collected the final readiness package, performed 12
final review/status rows, closed the lifecycle/DPO rows 14.08 and 14.09 through
P14-FIX-03, accepted 14.02 as DONE with scope, accepted 14.04 only as
`DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK`, and then 14.12 confirmed that all
rows 14.01-14.12 are supported by recorded evidence and that the limitations stay
visible. After Luba's remark 14.13 was added: p14-fix-13 collected real
visible app screenshots for Cursor and Claude, and p14-fix-14 closed the Codex real app
marker screenshot plus installed-plugin/core trace. A JSON-only report or
a adapter/core smoke by themselves do not close 14.13.

General counters of the plan: 115 substeps in total; after p14-fix-14 finished 115/115
DONE-with-scope. In progress 0/115; blocked by review / needs fix 0/115;
remaining 0/115.

Host rows after p14-fix-14:

- Claude: `DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED`. There is a screenshot
  of the real Claude app window/input with marker from p14-fix-13; an external prompt
  was not sent; a XIIGen extension/runtime trace from Claude UI is not proven.
  Preferred commit/review-safe screenshot:
  `review-safe/claude-window-real-marker-review-safe.png`; raw screenshot remains
  local/raw evidence.
- Cursor: `DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED`. There is a screenshot
  of the real Cursor window with marker from p14-fix-13; a XIIGen extension/runtime
  invocation from Cursor UI in p14-fix-13 is not proven.
  Preferred commit/review-safe screenshot:
  `review-safe/cursor-window-real-marker-review-safe.png`; raw screenshot remains
  local/raw evidence.
- Codex: `DONE_REAL_APP_SCREENSHOT_AND_EXTENSION_TRACE` after p14-fix-14. There is
  a screenshot of the real Codex desktop/app/plugin surface. Preferred
  commit/review-safe screenshot:
  `review-safe/codex-command-palette-visible-marker-review-safe.png`; raw
  `raw/codex/codex-command-palette-visible-marker-lowlevel-paste.png` remains
  local/raw evidence. Fresh
  marker `P14-REAL-CODEX-20260624T044217Z` plus same-run installed-plugin/core
  trace `traces/codex/trace.json`. Scope limitation: not full Codex chat UI
  readiness and not product readiness; trace says `host_runtime_claimed=false`.

The current step 14.04 is closed only in this accepted scope. It proves
a test-only visible hook surface plus a same-run trace and not packaged Claude
Desktop/chat-tab readiness, not full Codex chat UI readiness and not final product
readiness. The old product-hook packet `fb01d6d87` and the adapter/core traces stay
supporting only: a adapter/component/core smoke by itself does not prove a visible
UI/session surface.

Phase 14 accepts these evidence tiers for extension UI proof:

- Tier A: isolated real program UI session with screenshot/render capture plus
  same-run trace correlation. This is the strongest UI proof.
- Tier B: authorized current visible real program UI session, visible screen
  control run, or sub-agent visible runtime surface with screenshot/render
  capture plus same-run trace correlation. This is accepted as DONE_WITH_SCOPE
  when privacy/redaction, the exact visible-control attempt and the limitations are recorded
  explicitly.
- Tier C: adapter/component/core smoke only. This is useful supporting evidence,
  but it never closes full UI proof by itself. Adapter/core-only
  smoke remains Tier C supporting evidence and is never full UI proof by itself.

For 14.04 the closing proof can no longer be the same adapter/core smoke or
a redacted app-frame screenshot without a visible fresh marker. A
real-program screenshot proof is enough if it shows a visible Claude/Codex runtime
result or a visible marker/result surface, same-run `llm_mvp_core`
request/response/trace correlation, the absence of a leak of other people's private data and
honest no-overclaim limitations.

#### Phase 14 screen-control runbook for real desktop app proof

Every future real UI test sub-agent must perform these steps for every host:

1. `14.13.Claude`: start or activate the real installed application
   Claude Desktop/app on the current Windows desktop. If only another
   Claude surface is installed, for example Claude Code UI, it is recorded as a scoped surface
   and does not close packaged Claude Desktop/app readiness.
2. `14.13.Cursor`: start or activate the real installed application
   Cursor, open the real Cursor window or Extension Host window where the result
   of the extension/runtime run is visible.
3. `14.13.Codex`: start or activate the real installed Codex
   desktop/app window or the Codex plugin surface in the Codex desktop UI. A Node adapter,
   a CLI-only smoke or a plugin package load without a visible Codex app window does not
   close this host.
4. Use a visible window in the current desktop session. A hidden, background,
   minimized, headless, off-screen, test-only helper window or a screenshot from
   a synthetic harness does not close real UI readiness.
5. Bring the real application to the foreground. Permitted ways:
   Windows Start menu/app launcher, `Start-Process` only for a visible launch,
   existing process activation, UIAutomation/WinAppDriver/manual screen-control
   tool, or PowerShell foreground activation through the OS window handle. If
   the automation tool is not available, the agent must record the exact blocker.
6. Enter or display a unique run marker in the window of the application itself or in
   the human-readable result surface inside this window:
   `P14-REAL-<HOST>-<UTC_TIMESTAMP>`. The marker must be visible on the screenshot
   together with an understandable output/result text.
7. Perform the minimal same-run input/output path through the host surface when
   it is available: prompt/command/panel action -> visible result -> trace. Save
   input, output, token/quality trace and correlation id if host/runtime gives
   them. The trace is useful, but trace alone is insufficient.
8. Make a screenshot of the actual application window or whole desktop containing
   the real app window. The screenshot path must be recorded next to a short
   human-readable observation: which application is visible, which marker/output
   is visible, which host status this closes or does not close.
9. If the host cannot be controlled through UI automation, record the exact
   blocker, a screenshot of the current blocker/surface if it is safe, and continue with
   the other hosts. Full readiness must not be closed for a blocked host.

#### Phase 14 rejection criteria for real UI proof

- JSON-only evidence rejected: JSON/trace/report without a screenshot of the real window
  of the application does not close real UI readiness.
- Adapter/core smoke only rejected for full UI readiness: adapter smoke,
  component smoke, node entrypoint, package load or core trace stay only
  supporting evidence.
- Test-only hook accepted only as scoped fallback, not full app readiness:
  a test-only visible hook may stay `DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK`
  but does not become `DONE_REAL_APP_SCREENSHOT`.
- Screenshot of unrelated helper window rejected: helper, terminal, harness,
  browser/devtools or a redacted blank frame do not replace the window Claude/Cursor/Codex.
- Screenshot without visible marker/output rejected: the screenshot must show
  a fresh marker and a human-readable result/output.
- Process/window-list without screenshot rejected: a list of processes, window
  handles or foreground logs without a screenshot do not prove a visible UI event.

#### Phase 14 human-readable status model

| phase.step | what it solves | status | evidence needed | evidence present | remaining work |
|---|---|---|---|---|---|
| 14.02.Claude | Checks the Claude host/runtime surface | DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED for 14.13; older 14.02 host/runtime remains DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK | Claude Desktop/app window foreground screenshot with `P14-REAL-CLAUDE-<UTC_TIMESTAMP>`, visible output if safely available, screenshot path, observation, same-run trace if available | p14-fix-13 real Claude app/input marker screenshot; no external prompt submitted | No remaining 14.13 screenshot work; no XIIGen extension/runtime trace from Claude UI proven |
| 14.03.Cursor | Checks the Cursor host/runtime surface | DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED for 14.13; older Cursor extension evidence remains DONE | Real Cursor window screenshot with marker/output plus same-run trace when available | p14-fix-13 real Cursor app marker screenshot; older p14-fix-09 Cursor visible marker evidence remains recorded | No remaining 14.13 screenshot work; no XIIGen extension/runtime invocation from Cursor UI proven in p14-fix-13 |
| 14.04.ScopedUI | Keeps the old accepted scoped evidence without overclaim | DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK | Marker/result screenshot plus same-run trace, explicitly scoped as fallback | Claude/Codex test-only hook screenshots plus traces; Cursor real screenshot | Do not use this row as full desktop readiness |
| 14.13.RealAppUI | Closes Luba's request: whether the real application is visible on the computer | DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED | Real foreground app screenshots for Claude, Cursor and Codex, each with fresh marker/output or honest scoped limitation, screenshot path, observation, same-run trace when available | p14-fix-13 evidence folder: `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-13-real-desktop-screen-control-20260624T041937Z/`; commit/review-safe Cursor screenshot `review-safe/cursor-window-real-marker-review-safe.png` (raw `raw/cursor/window-cursor-real-marker.png` remains local/raw evidence); commit/review-safe Claude screenshot `review-safe/claude-window-real-marker-review-safe.png` (raw `raw/claude/window-claude-real-marker-direct-keys.png` remains local/raw evidence); p14-fix-14 Codex evidence folder: `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-14-codex-visible-marker-20260624T044217Z/`; commit/review-safe Codex screenshot `review-safe/codex-command-palette-visible-marker-review-safe.png` shows marker `P14-REAL-CODEX-20260624T044217Z` (raw `raw/codex/codex-command-palette-visible-marker-lowlevel-paste.png` remains local/raw evidence); Codex trace `traces/codex/trace.json` uses the same marker and says `host_runtime_claimed=false` | 0 remaining inside 14.13; limitations remain non-claims: Claude/Cursor screenshots only, Codex not full chat UI readiness, no product readiness |

Evidence index for p14-fix-09:

- Report: `C:\Projects\llm_mvp_core\artifacts\extension-runtime-token-quality-learnability\phase-14-fixes\real-program-ui-proof\p14-fix-09-real-program-visible-result-20260624-060843\phase14-real-program-visible-result-proof.md`.
- Machine report: `C:\Projects\llm_mvp_core\artifacts\extension-runtime-token-quality-learnability\phase-14-fixes\real-program-ui-proof\p14-fix-09-real-program-visible-result-20260624-060843\phase14-real-program-visible-result-proof.json`.
- Cursor accepted screenshot: `raw/cursor/window-cursor-visible-marker.png`.
- Cursor desktop screenshot: `raw/cursor/desktop-after-cursor-foreground.png`.
- Claude no-marker screenshots: `raw/claude/private-window-claude-no-marker-attempt.png`,
  `raw/claude/review-safe-window-claude-redacted.png`.
- Codex no-marker screenshots: `raw/codex/private-window-codex-visible-marker-attempt.png`,
  `raw/codex/private-window-codex-after-ctrl-end.png`,
  `raw/codex/private-window-codex-after-click-wheel.png`,
  `raw/codex/review-safe-window-codex-redacted.png`,
  `raw/codex/review-safe-window-codex-after-ctrl-end-redacted.png`,
  `raw/codex/review-safe-window-codex-after-click-wheel-redacted.png`.

Status after the final boundary:

- 14.12: a separate final review/status boundary packet is created and confirms
  that 14.04 is accepted only with scope and all final rows 14.01-14.12 are closed.
- After 14.12 it is still forbidden to claim packaged Claude Desktop/chat-tab readiness,
  full Codex chat UI readiness, token savings, semantic quality improvement,
  learnability/training success, checkpoint promotion or locator update beyond
  the evidence already recorded.

What we do not claim after the Phase 14 review: this is not the final readiness of the product, not
packaged Claude extension host/chat-tab readiness, not full Codex chat/UI
readiness, not full semantic quality, not full learnability/training success,
not checkpoint promotion and not a locator update. P14-FIX-03 proves a staged
full-machine lifecycle for PromptToTask/SkillSelection and closes 14.08/14.09;
the Claude UI proof closes only the visible Claude Code UI -> same-run core
correlation boundary; these proofs create only a scoped final boundary and not an
absolute product-readiness claim.

No correction of tail, formatting, DCM, governance wording or state wording
creates a new phase. It is a part of substep `03.13` inside phase 03.

## 4. The main numeric list of phases

All numbers below must be computed from the tables of substeps in section 5. Phase-level
counts are not an independent source of truth.

| Phase | Human name | Phase status | Substeps in total | DONE | Not closed |
|---|---|---:|---:|---:|---:|
| 01 | Control board and ban on jumps | DONE | 3 | 3 | 0 |
| 02 | Honest recording of the current evidence | DONE | 4 | 4 | 0 |
| 03 | OrchestrationReasoning generalization repair | DONE | 15 | 15 | 0 |
| 04 | PromptToTask universal task contract | DONE | 8 | 8 | 0 |
| 05 | OrchestrationReasoning full trained planner | DONE | 9 | 9 | 0 |
| 06 | SkillSelection full trained selector | DONE | 8 | 8 | 0 |
| 07 | ResultGap, missing-pattern and correction DPO | DONE | 7 | 7 | 0 |
| 08 | Common/user two-leg learning lifecycle | DONE | 9 | 9 | 0 |
| 09 | Claude full extension live proof | DONE | 7 | 7 | 0 |
| 10 | Cursor full extension live proof | DONE | 7 | 7 | 0 |
| 11 | Codex full extension live proof | DONE | 7 | 7 | 0 |
| 12 | Cross-host token and quality comparison | DONE | 10 | 10 | 0 |
| 13 | QA automation, docs and no-overclaim | DONE | 8 | 8 | 0 |
| 14 | Ten final reviews and real desktop UI proof | DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED | 13 | 13 | 0 |

The total counter now:

- phases in total: 14;
- DONE-with-scope: 14;
- REMAINING: 0;
- BLOCKED_BY_REVIEW: 0;
- NOT_STARTED: 0;
- IN_PROGRESS: 0;
- substeps in total: 115;
- substeps DONE-with-scope: 115;
- substeps BLOCKED_BY_REVIEW: 0;
- substeps IN_PROGRESS: 0;
- substeps REMAINING: 0;
- not closed in total: 0;
- current position: phase 14/14
  DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED.

## 5. Details of the phases and substeps

Rule of the status of a substep: every substep has only one of four statuses:
`DONE`, `IN_PROGRESS`, `REMAINING`, `BLOCKED_BY_REVIEW`.

### Phase 01 - Control board and ban on jumps

- What it solves: makes one human order of execution so that phase names
  do not jump between old label systems.
- Phase status: DONE.
- Substeps in total: 3.
- Substeps DONE: 3.
- Substeps not closed: 0.
- Sub-agent role required: plan-control reviewer after the document is created.
- Review count required before commit: 1 review, if this file is
  committed later.
- Commit/push boundary: parent-only, only after acceptance by Luba and review.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 01.01 | DONE | Create a single control-plan artifact | There is one readable file and not scattered label phases | This file exists in `docs/plans/` |
| 01.02 | DONE | Fix the master list 01-14 | There is one order of phases from the start to the finish | Section 4 contains 14 phases |
| 01.03 | DONE | Introduce no-jump/status rules | Future updates must show the phase, the substep and the status | Sections 6-7 contain the no-jump rule and the template |

### Phase 02 - Honest recording of the current evidence

- What it solves: does not let the old state/report words `READY`, `PASS`,
  `COMMIT_READY` or `FIXED_COMMIT_READY` become project readiness.
- Phase status: DONE.
- Substeps in total: 4.
- Substeps DONE: 4.
- Substeps not closed: 0.
- Sub-agent role required: an evidence-reader or state-review sub-agent for
  a future check, without write/git authority.
- Review count required before commit: 1 review.
- Commit/push boundary: parent-only if only the plan/state wording changes.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 02.01 | DONE | Record the last known evidence leaf | It is visible where the current-position evidence was taken from | Section 2 contains the path to the evidence leaf |
| 02.02 | DONE | Record the honest state of the project | No false readiness claim arises | Section 2 says the current scoped status and the explicit non-claims |
| 02.03 | DONE | Record that phase 03 is not committed | `FIXED_COMMIT_READY` does not equal DONE | Section 2 separates the sub-agent slice from the boundary |
| 02.04 | DONE | Mark the dirty/DCM tail as evidence, not completion | The tail does not become a new phase and does not close a phase | Sections 2-3 call dirty/DCM current evidence |

### Phase 03 - OrchestrationReasoning generalization repair

- What it solves: closes the current uncommitted repair phase on
  `OrchestrationReasoning` generalization, without allowing a jump into phase 04.
- Phase status: DONE.
- Substeps in total: 15.
- Substeps DONE: 15.
- Substeps BLOCKED_BY_REVIEW: 0.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: a review sub-agent for checking packet/evidence and,
  if needed, a repair sub-agent only for the tail inside phase 03.
- Review count required before commit: at least 2 reviews: bounded review
  sub-agent + parent acceptance review.
- Commit/push boundary: only the parent after review. Sub-agent git authority:
  forbidden.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 03.01 | DONE | Fix the work-order boundary of repair 03 | The repair belongs to phase 03, not to phase 04 | `state-entry.json` in the phase 03 evidence leaf |
| 03.02 | DONE | Create the manifest of the phase 03 evidence | There is a list of the artifact files of the repair slice | `manifest.json` |
| 03.03 | DONE | Record the expanded-v1 generalization run | The generalization repair slice gave runtime/eval output | `expanded-v1-generalization.stdout.log` |
| 03.04 | DONE | Record the eval summary/results | The results of the repair slice can be checked | `expanded-v1-generalization-eval-summary.json` and `.jsonl` |
| 03.05 | DONE | Record leakage/ablation evidence | The repair does not close quality without ablation evidence | `leakage-ablation-report.json` |
| 03.06 | DONE | Record model lifecycle evidence | Lifecycle evidence exists but does not equal final readiness | `model-lifecycle-evidence.json` |
| 03.07 | DONE | Record dashboard QA addition evidence | Dashboard QA does not replace host readiness | `dashboard-qa-addition-result.json` |
| 03.08 | DONE | Record the test command summary | It is visible which checks were performed in the slice | `test-command-summary.md/json` |
| 03.09 | DONE | Record code review notes | There are review notes for the slice evidence | `code-review-notes.md/json` |
| 03.10 | DONE | Record the completion report | The slice is completed only up to the commit-ready boundary | `completion-report.json` and `completion-report-ru.md` |
| 03.11 | DONE | Record the leaf-local state entry | The central state was not changed and git was not used | `state-entry.json`, `git_used=false` |
| 03.12 | DONE | Record the selected next work order | The next step is the parent review, not phase 04 | `selected-next-work-order.md/json`, `phase_04_started=false` |
| 03.13 | DONE | Parent review dirty files, DCM tail, reports and evidence | Decides whether the phase 03 slice is accepted and whether no unclosed tail is left | Integration review accepted dirty set and commit order |
| 03.14 | DONE | Parent-only phase 03 commit/push boundary | Commits only the accepted phase 03 scope; sub-agent git forbidden | Parent commit/push boundary completed; pushed through commit `54d87202e`; branch synced |
| 03.15 | DONE | Human status board update after boundary | Phase 03 becomes DONE only after accepted boundary | This status board update records phase 03 as DONE |

### Phase 04 - PromptToTask universal task contract

- What it solves: the user prompt is translated into a universal
  structured task and not into an ad hoc text or a tie to a concrete
  old plan.
- Phase status: DONE.
- Substeps in total: 8.
- Substeps DONE: 8.
- Substeps IN_PROGRESS: 0.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: implementation sub-agent, test sub-agent, review
  sub-agent.
- Review count required before commit: at least 2 reviews.
- Commit/push boundary: parent-only after PASS of the tests and the review; completed in
  commit `0f1279047`, branch synced.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 04.01 | DONE | Issue the bounded work order of phase 04 | There is an exact scope without old transcript-authority; implementation not started | Work order with phase `04` and no git authority |
| 04.02 | DONE | Collect the prompt/held-out scenario matrix | PromptToTask is checked on source-disjoint inputs | Prompt matrix and held-out split artifact |
| 04.03 | DONE | Implement or repair the task contract path | The prompt turns into a structured task | Code/evidence packet for PromptToTask contract |
| 04.04 | DONE | Check negative/authority cases | Old plans/attachments do not become task authority | Negative test report |
| 04.05 | DONE | Run focused runner/tests | The behaviour is reproducible locally | Test summary with zero phase-induced failures |
| 04.06 | DONE | Conduct the source-disjoint evaluation | There is no leakage on prompt/task data | Eval report |
| 04.07 | DONE | Conduct the bounded review | The review accepts PromptToTask behavior and evidence | Review packet PASS |
| 04.08 | DONE | Parent commit/status boundary | Phase 04 is closed only after accepted commit/status | Parent commit/push evidence completed in commit `0f1279047`, branch synced |

### Phase 05 - OrchestrationReasoning full trained planner

- What it solves: task -> orchestration plan must go through a trainable
  reasoning state and not through filename/BM25/static lookup.
- Phase status: DONE; the phase 05 review and the parent commit/push boundary are closed in
  commit `e768fc254`, branch synced.
- Substeps in total: 9.
- Substeps DONE: 9.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: model/data implementation sub-agent, eval sub-agent,
  no-hidden-determinism review sub-agent.
- Review count required before commit: at least 3 reviews.
- Commit/push boundary: parent-only after model/eval/review acceptance;
  completed in commit `e768fc254`, branch synced.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 05.01 | DONE | Issue the bounded work order of phase 05 | Planner work does not start from a phase jump | Work order with phase `05` |
| 05.02 | DONE | Prepare the guide-state data/provenance | The training material has a source/provenance boundary | Dataset/provenance artifact |
| 05.03 | DONE | Implement the trained planner path | Task -> plan goes through trained state | Implementation/evidence packet |
| 05.04 | DONE | Create checkpoint/manifest | The planner state is saved as an asset | Checkpoint and manifest |
| 05.05 | DONE | Check fresh-load | The state is loaded without a retrain | Fresh-load report |
| 05.06 | DONE | Check continue-training | The continuation goes from the existing checkpoint | Continue-training report |
| 05.07 | DONE | Conduct the held-out scenario eval | The planner generalizes beyond the train data | Held-out eval report |
| 05.08 | DONE | Conduct the ablation/no-hidden-determinism review | Lookup/BM25/static routing does not replace reasoning | Review packet PASS |
| 05.09 | DONE | Parent commit/status boundary | Phase 05 is closed after accepted review | Parent commit/push completed in commit `e768fc254`, branch synced |

### Phase 06 - SkillSelection full trained selector

- What it solves: task + orchestration plan -> skills must select the needed
  skills from trained state and not from the position of the candidate, a keyword or
  a static table.
- Phase status: DONE.
- Substeps in total: 8.
- Substeps DONE: 8.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: skill-selection implementation sub-agent, eval
  sub-agent, architecture review sub-agent.
- Review count required before commit: at least 3 reviews.
- Commit/push boundary: parent-only after the accepted review packet.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 06.01 | DONE | Issue the bounded work order of phase 06 | SkillSelection starts only after the previous DONE | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.02 | DONE | Fix the semantic unit coverage | All units are known before implementation | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.03 | DONE | Implement the trained selector path | Skills are selected by a trainable selector | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.04 | DONE | Create checkpoint/manifest | The selector state is saved as an asset | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.05 | DONE | Conduct the held-out skill-selection eval | The selector generalizes to new tasks | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.06 | DONE | Check import/export/fresh-load | The selector asset is transferable and loadable | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.07 | DONE | Conduct the architecture/no-hidden review | There is no hidden deterministic final authority | Accepted phase 06 evidence in commit `5e9dbaaa9` |
| 06.08 | DONE | Parent commit/status boundary | Phase 06 is closed after accepted review | Parent commit/push completed in commit `5e9dbaaa9`, branch synced; status board records phase 06 DONE |

### Phase 07 - ResultGap, missing-pattern and correction DPO

- What it solves: if the needed pattern/skill is absent or Luba corrects
  the result, the system creates a safe DPO/local adaptive signal and does not simply
  store chat text.
- Phase status: DONE.
- Substeps in total: 7.
- Substeps DONE: 7.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Evidence for DONE: commit `5adc48c50`, review PASS, writer-level tests PASS.
- What is closed: result gaps and user corrections now create safe/quarantined
  DPO candidates; generic bad outputs are quarantined and do not count as train-ready.
- Sub-agent role required: DPO authoring sub-agent, privacy/source review
  sub-agent, parent review.
- Review count required before commit: at least 2 reviews.
- Commit/push boundary: parent-only; external AI output must not be used
  as a training row without a separate permission.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 07.01 | DONE | Issue the bounded work order of phase 07 | DPO work has an exact allowed scope | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.02 | DONE | Implement the missing-pattern DPO writer | A missing pattern creates a trainable candidate, not chat-only | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.03 | DONE | Implement the user-correction DPO writer | A correction becomes a structured adaptive signal | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.04 | DONE | Check the provenance/privacy/source route | Raw private/vendor output does not become the target | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.05 | DONE | Check the near-miss taxonomy | Rejected rows teach a plausible failure, not a generic bad output | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.06 | DONE | Conduct the DPO review | DPO rows accepted or quarantined | Accepted phase 07 evidence in commit `5adc48c50`; review PASS; writer-level tests PASS |
| 07.07 | DONE | Parent commit/status boundary | Phase 07 is closed after accepted review | Parent commit/push completed in commit `5adc48c50`, branch synced; status board records phase 07 DONE |

### Phase 08 - Common/user two-leg learning lifecycle

- What it solves: every trainable sphere has a common/global leg in
  `llm_mvp_core` and a personal/adaptive leg on the side of the user; with the user leg one can do
  backup/export/import/restore/share and continue-train without silent common
  mutation.
- Phase status: DONE.
- Substeps in total: 9.
- Substeps DONE: 9.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Evidence for DONE: commit `56146a268`, 3 reviews PASS, Phase08 tests PASS.
- Non-claim: the executable lifecycle proof is SkillSelection-only;
  PromptToTask, OrchestrationReasoning and ResultGap/correction stay required
  but were not executed in Phase 08.
- Sub-agent role required: lifecycle implementation sub-agent, portability eval
  sub-agent, privacy review sub-agent.
- Review count required before commit: at least 3 reviews.
- Commit/push boundary: parent-only after accepted lifecycle evidence.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 08.01 | DONE | Issue the bounded work order of phase 08 | Lifecycle work starts with exact scope | Accepted phase 08 evidence in commit `56146a268`; 3 reviews PASS; Phase08 tests PASS |
| 08.02 | DONE | Compile the common/user two-leg matrix | Every trainable sphere has two legs | Accepted phase 08 evidence in commit `56146a268`; SkillSelection representative proof only |
| 08.03 | DONE | Fix the user-local store manifest | The personal leg is stored on the side of the user | Accepted phase 08 evidence in commit `56146a268`; no absolute-path leakage |
| 08.04 | DONE | Check the backup/export package | The user model allows backup/export | Accepted phase 08 evidence in commit `56146a268`; Phase08 tests PASS |
| 08.05 | DONE | Check the restore/import fresh profile | The user model can be restored without a retrain | Accepted phase 08 evidence in commit `56146a268`; Phase08 tests PASS |
| 08.06 | DONE | Check the approved share/copy | Share safe, anonymized, not silent sync | Accepted phase 08 evidence in commit `56146a268`; share requires approval |
| 08.07 | DONE | Check continue-training from checkpoint | Training continues from existing/imported state | Accepted phase 08 evidence in commit `56146a268`; Phase08 tests PASS |
| 08.08 | DONE | Check rollback/hash isolation | A common upgrade does not overwrite the personal leg | Accepted phase 08 evidence in commit `56146a268`; rollback proof without absolute-path leakage |
| 08.09 | DONE | Parent commit/status boundary | Phase 08 is closed after the accepted lifecycle packet | Parent commit/push completed in commit `56146a268`; 3 reviews PASS; status board records phase 08 DONE |

### Phase 09 - Claude full extension live proof

- What it solves: the Claude extension really works as a thin host adapter through
  the live host path and the core boundary: package/entrypoint wiring, handler-level
  request path to the core, visible success/error, debug off/on and same-run
  correlation id.
- Phase status: DONE.
- Substeps in total: 7.
- Substeps DONE: 7.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: Claude host implementation/probe sub-agent, runtime
  evidence review sub-agent.
- Review count required before commit: at least 2 reviews; review 1/2 after fix
  PASS, review 2/2 PASS, targeted format review PASS.
- Commit/push boundary: parent-only in host repo/core repo as applicable;
  Claude commits `cc953ef`, `e4eaac7`, core evidence commit `97bf9348e`.
- Non-claim: handler-level Claude proof only, not full Claude Desktop UI and not
  Cursor/Codex/all-host readiness.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 09.01 | DONE | Issue the bounded work order of phase 09 | Claude work does not borrow Cursor/Codex evidence | Accepted Claude-scoped phase 09 work; Claude commits `cc953ef`, `e4eaac7`; core evidence commit `97bf9348e` |
| 09.02 | DONE | Check the package/entrypoint wiring | Adapter thin and callable | Package/entrypoint wiring accepted in Claude commits `cc953ef`, `e4eaac7`; source/evidence review PASS |
| 09.03 | DONE | Run the live host request path | Claude request reaches core boundary | Handler-level request path to core accepted; core evidence commit `97bf9348e` |
| 09.04 | DONE | Check the visible answer/error path | User sees result and error behavior | Visible success/error evidence accepted in phase 09 proof packet |
| 09.05 | DONE | Check debug off/on traces | Debug has exact `xiigen <method>` input/output shape | Debug off/on evidence accepted in phase 09 proof packet |
| 09.06 | DONE | Review core boundary/correlation | Fresh correlation proves same-run core handling | Same-run correlation id accepted; review 1/2 after fix PASS, review 2/2 PASS |
| 09.07 | DONE | Parent commit/status boundary | Phase 09 is closed after the accepted Claude proof | Claude commits `cc953ef`, `e4eaac7`; core commit `97bf9348e`; targeted format review PASS; status board records Phase 09 DONE; non-claim: not full Claude Desktop UI |

### Phase 10 - Cursor full extension live proof

- What it solves: the Cursor extension really works as a thin host adapter through
  the Extension Host/UI/command path and the core boundary.
- Phase status: DONE.
- Substeps in total: 7.
- Substeps DONE: 7.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: Cursor host implementation/probe sub-agent, runtime
  evidence review sub-agent.
- Review count required before commit: at least 2 reviews; review 1/2 PASS,
  review 2/2 PASS, targeted format review PASS.
- Commit/push boundary: parent-only in host repo/core repo as applicable; Cursor
  commit `c92cf73`, core evidence commit `5de1f3e69`.
- Non-claim: bounded Cursor Extension Host command proof only, not full manual
  Cursor UI screenshot and not all-host readiness.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 10.01 | DONE | Issue the bounded work order of phase 10 | Cursor work does not borrow Claude/Codex evidence | Accepted Cursor-scoped phase 10 work; Cursor commit `c92cf73`; core evidence commit `5de1f3e69` |
| 10.02 | DONE | Check the package/entrypoint command wiring | Adapter thin and callable | Cursor package/entrypoint command wiring accepted in commit `c92cf73`; source/evidence review PASS |
| 10.03 | DONE | Run the bounded Extension Host command path | Cursor command reaches core boundary | Bounded Extension Host command path accepted; core evidence commit `5de1f3e69` |
| 10.04 | DONE | Check the visible answer/error path | User sees result and error behavior | Visible success/error evidence accepted in phase 10 proof packet |
| 10.05 | DONE | Check debug off/on traces | Debug has exact `xiigen <method>` input/output shape | Debug off/on evidence accepted in phase 10 proof packet |
| 10.06 | DONE | Review core boundary/correlation | Fresh correlation proves same-run core handling | Same-run correlation id accepted; review 1/2 PASS, review 2/2 PASS |
| 10.07 | DONE | Parent commit/status boundary | Phase 10 is closed after the accepted Cursor proof | Cursor commit `c92cf73`; core commit `5de1f3e69`; targeted format review PASS; status board records Phase 10 DONE; non-claim: not full manual Cursor UI screenshot or all-host readiness |

### Phase 11 - Codex full extension live proof

- What it solves: the Codex extension/plugin/chat/app path really works as a thin
  adapter through the core boundary and not only as a package/static/component proof.
- Phase status: DONE.
- Substeps in total: 7.
- Substeps DONE: 7.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: Codex host implementation/probe sub-agent, runtime
  evidence review sub-agent.
- Review count required before commit: at least 2 reviews; review 1/2 PASS,
  review 2/2 PASS.
- Commit/push boundary: parent-only in host repo/core repo as applicable;
  evidence commit `87e125e1d`, fail-fast governance repair commit `2d631cb5b`.
- Non-claim: installed Codex plugin skill surface/node entrypoint proof only,
  not token savings, quality improvement, learnability, training, checkpoint
  mutation, full Codex chat UI, or all-host readiness.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 11.01 | DONE | Issue the bounded work order of phase 11 | Codex work does not borrow Claude/Cursor evidence | Accepted Codex-scoped phase 11 work; evidence commit `87e125e1d`; fail-fast governance repair commit `2d631cb5b` |
| 11.02 | DONE | Check the package/entrypoint wiring | Adapter thin and callable | Installed Codex plugin skill surface loaded; source/evidence review PASS |
| 11.03 | DONE | Run the live Codex/plugin/chat path | Codex request reaches core boundary | `src/codex-entrypoint.js` ran through node and reached `llm_mvp_core` |
| 11.04 | DONE | Check the visible answer/error path | User sees result and error behavior | Controlled `invalid_request` error path visible |
| 11.05 | DONE | Check debug off/on traces | Debug has exact `xiigen <method>` input/output shape | Debug off/on reached `llm_mvp_core` |
| 11.06 | DONE | Review core boundary/correlation | Fresh correlation proves same-run core handling | Same-run correlation id accepted; review 1/2 PASS, review 2/2 PASS |
| 11.07 | DONE | Parent commit/status boundary | Phase 11 is closed after the accepted Codex proof | Evidence commit `87e125e1d phase 11: add codex plugin proof evidence`; governance commit `2d631cb5b governance: require fail-fast commit prechecks`; status board records Phase 11 DONE |

### Phase 12 - Cross-host token and quality comparison

- What it solves: compare before/after tokens and quality on same scenarios after
  host proofs, without replacing quality with a simple token delta.
- Phase status: DONE.
- Substeps in total: 10.
- Substeps DONE: 10.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: token eval sub-agent, quality eval sub-agent,
  independent review sub-agent.
- Review count required before commit: accepted Phase 12 evidence after
  ORCH-12 boundary.
- Commit/push boundary: closed by evidence commits `f1697513b` and
  `1b9eee8a7`.
- What is proven: 9/9 adaptive responses have
  `orchestration_reasoning_status=orchestration_plan_produced`; 9/9 internal
  learned status; 0 fallback matches; 9/9 structured plan evidence; 9/9
  adaptive rubric pass; 9/9 token reduction accepted; targeted tests PASS,
  35/35 for `OrchestrationReasoningStateLoadingTests` and
  `XiigenExtensionApiContractsTests`.
- Non-claim: Phase 12 does not prove final product readiness, full host UI
  readiness, full semantic quality, full learnability/training success,
  checkpoint promotion or locator update.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 12.01 | DONE | Issue the bounded work order of phase 12 | Token/quality work starts only after host/eval prerequisites | Phase 12 evidence accepted |
| 12.02 | DONE | Collect the cross-host scenario pair matrix | Baseline/adaptive are compared on same pairs | `f1697513b`; `1b9eee8a7` |
| 12.03 | DONE | Collect baseline token traces | There is a before-state | Phase 12 token quality evidence recorded |
| 12.04 | DONE | Collect adaptive token traces | There is an after-state | 9/9 adaptive responses have orchestration plan produced |
| 12.05 | DONE | Check accounting/variance | The token delta is mathematically comparable | 9/9 token reduction accepted |
| 12.06 | DONE | Fix the quality rubric | Quality is not replaced by the token delta | 9/9 adaptive rubric pass |
| 12.07 | DONE | Scoring baseline/adaptive quality | There is a before/after quality comparison | 9/9 structured plan evidence; 9/9 internal learned status |
| 12.08 | DONE | Held-out/ablation/no-leakage checks | The improvement is not memorization/leakage | 0 fallback matches |
| 12.09 | DONE | Independent token+quality review | Token success blocked if quality regresses | Targeted tests PASS, 35/35 |
| 12.10 | DONE | Parent commit/status boundary | Phase 12 is closed after the accepted comparison | Evidence commits `f1697513b phase 12: record blocked token quality evidence`; `1b9eee8a7 phase 12: produce universal orchestration evidence`; status `Phase 12 DONE` |

### Phase 13 - QA automation, docs and no-overclaim

- What it solves: automates the checks and the documentation, but does not let dashboard/API
  or smoke evidence pretend to be full extension readiness.
- Phase status: DONE.
- Substeps in total: 8.
- Substeps DONE: 8.
- Substeps IN_PROGRESS: 0.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Sub-agent role required: QA automation sub-agent, documentation sub-agent,
  no-overclaim review sub-agent.
- Review count required before commit: at least 3 reviews.
- Commit/push boundary: parent-only after docs/QA acceptance.

| Substep | Status | Human action | What it proves/solves | Evidence for DONE |
|---|---|---|---|---|
| 13.01 | DONE | Issue the bounded work order of phase 13 | QA/docs work has exact scope | The current bounded work order from Luba: `Continue please`; this work order is the evidence for 13.01 |
| 13.02 | DONE | Add host scenario QA automation | Host paths can be rechecked | `tools/phase13-qa-docs-no-overclaim.ps1`; `phase13-qa-docs-no-overclaim-report.*` |
| 13.03 | DONE | Scope dashboard/API evidence | Dashboard/API does not replace live host readiness | Phase 13 checks in script/report/docs separate dashboard/API evidence and live host readiness |
| 13.04 | DONE | Write extension/API/dashboard/debug docs | Human docs explain usage and verification | `docs/projects/43-smart-skills-domain-dashboard.md`; `docs/API-DASHBOARD-QA-HOWTO-ru.md`; `docs/XIIGEN-DEBUG-TRACE-HOWTO-ru.md` |
| 13.05 | DONE | Write local lifecycle docs | Backup/import/share/continue-training are clear to a human | `docs/EVIDENCE-SCOPES-HOWTO-ru.md` explains lifecycle scope entries and the Phase 13 no-overclaim gate |
| 13.06 | DONE | Fill in the no-overclaim matrix | Reports say what they do and do not prove | `phase13-qa-docs-no-overclaim-report.*` contains the no-overclaim scan |
| 13.07 | DONE | Conduct the docs/QA review | Docs and QA accepted without readiness overclaim | Phase 13 self-review checks are recorded in `phase13-qa-docs-no-overclaim-report.*` |
| 13.08 | DONE | Parent commit/status boundary | Phase 13 is closed after accepted docs/QA | Parent commit/push boundary closed in `31471d277 phase 13: add qa docs no-overclaim evidence`; parent verification PASS: QA/docs script PASS, API/dashboard tests PASS 83/83, WPF tests PASS 9/9, no-overclaim self-check PASS, generated artifacts UTF-8 no BOM/LF-only/no trailing whitespace |

### Phase 14 - Ten final reviews and real desktop UI proof

- What it solves: finally checks whether the execution plan can be closed on the recorded
  evidence scope, and separately requires a proof that Claude, Cursor and Codex
  were really started/activated as visible desktop applications on this
  computer.
- Phase status: DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED
  (14.01-14.12 are closed only-with-scope; 14.13 closed with scoped real app
  screenshot evidence; full product/extension/chat UI readiness is not claimed).
- Substeps in total: 13.
- Substeps DONE-with-scope: 13.
- Substeps BLOCKED_BY_REVIEW / NEEDS_FIX: 0.
- Substeps IN_PROGRESS: 0.
- Substeps REMAINING: 0.
- Substeps not closed: 0.
- Host status after p14-fix-14: Claude
  DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED; Cursor
  DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED; Codex
  DONE_REAL_APP_SCREENSHOT_AND_EXTENSION_TRACE.
- Remaining inside 14.13: none. Limitations remain as non-claims/future product
  work: Claude/Cursor screenshots do not prove XIIGen extension/runtime traces
  from those UIs; Codex trace is installed-plugin/core only with
  `host_runtime_claimed=false`; no full product readiness.
- p14-fix-09 evidence index: `artifacts/extension-runtime-token-quality-learnability/phase-14-fixes/real-program-ui-proof/p14-fix-09-real-program-visible-result-20260624-060843/phase14-real-program-visible-result-proof.md`;
  key screenshot names: `raw/cursor/window-cursor-visible-marker.png`,
  `raw/claude/review-safe-window-claude-redacted.png`,
  `raw/codex/review-safe-window-codex-redacted.png`,
  `raw/codex/review-safe-window-codex-after-ctrl-end-redacted.png`,
  `raw/codex/review-safe-window-codex-after-click-wheel-redacted.png`.
- Requirement for the performers of the review: 10 final review sub-agents or 10
  isolated final review passes, plus the final acceptance by the parent.
- Requirement for the number of reviews before commit: 10 final reviews.
- Boundary of commit/push: outside the current 14.12 boundary. In this step git
  stage/commit/push are not permitted.

| Substep | Status | Human action | What it proves/solves | Proof for DONE |
|---|---|---|---|---|
| 14.01 | DONE | Collect the final readiness package | The final reviews look at one full package | `artifacts/extension-runtime-token-quality-learnability/phase-14-final-reviews/final-readiness-packet.json`; `phase14-final-review-report.json` |
| 14.02 | DONE | Final review 1: Claude | Claude readiness is really closed in the accepted scope | DONE_WITH_SCOPE after UI-evidence-02: `phase14-claude-ui-live-proof.json` proves visible Claude Code UI prompt submission -> same-run `llm_mvp_core` request/response/trace correlation; packaged Claude extension host/chat-tab readiness is not proven and not claimed |
| 14.03 | DONE | Final review 2: Cursor | Cursor readiness is really closed | PASS: FR-02 Cursor Extension Host plus panel/runtime proof passed without fallback |
| 14.04 | DONE | Final review 3: real-program visible UI proof | Checks the old Claude/Cursor/Codex visible host/runtime proof without overclaim | DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK after p14-fix-11 re-review of p14-fix-10: Claude screenshot `raw/claude/review-safe-window-claude-test-only-visible-marker-hook.png` shows `P14-FIX-10-CLAUDE-20260624T033241Z` plus visible result marker and same-run `raw/claude/trace.json`; Cursor remains DONE_WITH_SCOPE_FROM_P14_FIX_09 from `raw/cursor/window-cursor-visible-marker.png` plus same-run trace; Codex screenshot `raw/codex/review-safe-window-codex-test-only-visible-marker-hook.png` shows `P14-FIX-10-CODEX-20260624T033241Z` plus visible result marker and same-run `raw/codex/trace.json`. Historical p14-fix-10 Codex marker gap is superseded for 14.13 by p14-fix-14; full Codex chat UI readiness and product readiness are not claimed. |
| 14.05 | DONE | Final review 4: cross-host behavior | Prompt -> task -> plan -> skills works across hosts | PASS: FR-04, FR-05, FR-06 |
| 14.06 | DONE | Final review 5: token | Token before/after is proven honestly | PASS: FR-05 Phase 12 token evidence |
| 14.07 | DONE | Final review 6: quality | Quality before/after does not regress | PASS: FR-05 Phase 12 quality no-regression evidence |
| 14.08 | DONE | Final review 7: learnability/DPO | DPO/local learning are really proven | PASS after P14-FIX-03: `phase14-lifecycle-proof.json` proves the staged full-machine lifecycle for PromptToTask and SkillSelection; FR-08 DPO construction stays PASS |
| 14.09 | DONE | Final review 8: lifecycle/rollback | Backup/export/import/share/continue/rollback are closed | PASS after P14-FIX-03: PromptToTask and SkillSelection passed checkpoint+manifest load, backup/export/import/share, continue-training, fresh-load, held-out/ablation/no-leakage, rollback and no common locator mutation |
| 14.10 | DONE | Final review 9: core boundary/no-hidden | Logic in the core, adapters thin, no hidden deterministic authority | PASS: FR-04, FR-05, FR-06, FR-11 |
| 14.11 | DONE | Final review 10: docs/QA/no-overclaim | Documentation and claims are honest | PASS: FR-09, FR-10, FR-12 |
| 14.12 | DONE | Parent final report/status boundary | Closes the old boundary only scoped to recorded evidence and limitations | `artifacts/extension-runtime-token-quality-learnability/phase-14-final-boundary/p14-final-boundary-20260624-070127/phase14-final-boundary-report.md`; JSON sibling; final verdict `DONE_WITH_SCOPE / FINAL_BOUNDARY_COMPLETE` only for recorded scoped evidence; does not prove packaged Claude Desktop/chat-tab readiness or full Codex chat UI readiness |
| 14.13 | DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED | Real desktop screen-control proof for Claude, Cursor and Codex | Checks that a human can see the real applications on the current computer | p14-fix-13 collected Cursor real app marker screenshot and Claude real app marker screenshot; preferred commit/review-safe copies are `review-safe/cursor-window-real-marker-review-safe.png` and `review-safe/claude-window-real-marker-review-safe.png`, while raw screenshots remain local/raw evidence; both hosts remain `DONE_REAL_APP_SCREENSHOT_ONLY_EXTENSION_BLOCKED`; p14-fix-14 collected accepted Codex Desktop command/search palette screenshot, with preferred commit/review-safe copy `review-safe/codex-command-palette-visible-marker-review-safe.png` and raw `raw/codex/codex-command-palette-visible-marker-lowlevel-paste.png` retained as local/raw evidence; marker `P14-REAL-CODEX-20260624T044217Z` plus same-run installed-plugin/core trace `traces/codex/trace.json`; Codex is `DONE_REAL_APP_SCREENSHOT_AND_EXTENSION_TRACE`; this does not claim full Codex chat UI readiness or product readiness |

## 6. No-jump rule

1. At every moment there is exactly one active phase.
2. The next phase does not start until the current one has the status DONE.
3. `COMMIT_READY`, `FIXED_COMMIT_READY`, a passed test, a smoke, a JSON report or
   a sub-agent packet do not equal DONE if the review/commit boundary is still open.
4. A phase cannot be called DONE if even one of its substeps is not DONE.
5. A phase cannot be called DONE if there is a required commit/push boundary but
   the commit/push evidence does not exist yet.
6. Tail, DCM tail, formatting, state wording, governance wording, report
   wording and cleanup do not become a new phase. They go into the current numeric
   phase as numbered substeps or repair substeps.
7. The old label systems QSG/DCM/CL/CU/CX/REVIEW may be written only in parentheses
   after the number of the phase: for example, `Phase 03, substep DCM tail`.
8. The parent does not do content/code/governance implementation directly if
   the execution requires sub-agents. Parent orchestrates, reviews and commits
   accepted changes.
9. Any future status update must begin with the human counter:
   `Phase N/14, step NN.MM/NN.Total, status ...`.
   The line `Phase N/14, step NN.MM/NN.Total, status X` without a human
   explanation of the phase, the step, the finding, the correction and the remainder is forbidden for
   messages to Luba.

## 7. Template of the human status for future messages

This template is mandatory for every progress update, status update,
review/status packet, near-final and final message to Luba. The machine pointer
`phase.step.status` is kept for no-jump control, but it does not replace
the human explanation.

```text
Phase N/14: <human name of the phase>
What the phase solves: <one simple Russian sentence>
Step NN.MM/NN.Total: <human name of the step>
What the step solves: <one simple Russian sentence>
Now: <human translation of the status; the technical status may be given in parentheses>
What was found: <what the check saw, or "not checked yet">
What was corrected: <what changed, or "nothing has been changed yet">
What is left: <the remaining work and the boundary in simple words>
Counters of the phase: done <X>/<Y>, left <Y-X>/<Y>
Counters of the whole plan: done <A>/<B>, left <B-A>/<B>
```

Mandatory translation of the statuses:

```text
DONE / done = finished: the result is accepted and the boundary is closed.
IN_PROGRESS / in-progress = in work: this step is being carried out now.
NEEDS_FIX / review-block = an edit is needed: the check found a concrete gap.
REMAINING / remaining = not started yet: the step stands in the queue.
BLOCKED / blocked = blocked: an external answer or an unavailable resource is needed.
```

Technical labels like `generic_bad_output`, `writer-level path`, `QSG-28`,
`STATE goal_reached=true`, `PASS`, `DONE` or `IN_PROGRESS_NEXT_STEP_KNOWN`
may be shown only together with a translation in the same line or in a neighbouring
sentence: what this means in human words, what the review found, what the fix did and
what is left. A message that says only `Phase N/14, step NN.MM/NN.Total,
status X` does not pass the human-readable gate.

An example for the current position after p14-fix-14:

```text
Phase 13/14: DONE / finished. QA automation, documentation, and no-overclaim evidence.
What phase 13 solved: it made the dashboard/API/smoke evidence automated, human-readable and safely limited.
Steps 13.01-13.08: DONE / finished.
Now: the Phase 14 final-review gate performed 12 isolated review/status rows; P14-FIX-03 closed the lifecycle rows 14.08/14.09, UI-evidence-02 closed 14.02 Claude with scope, p14-fix-09 closed the Cursor visible marker with scope, p14-fix-11 accepted p14-fix-10 as DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK for 14.04, the 14.12 final boundary recorded the old scoped matrix, p14-fix-13 collected real Cursor/Claude app screenshots, and p14-fix-14 collected a Codex app/plugin screenshot plus installed-plugin/core trace.
Phase 14/14: DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED.
Step 14.13/14.13: DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED / real desktop screen-control proof collected with host limitations.
What phase 14 solved: the old readiness package is collected in scoped evidence; 115 substeps in total, 115/115 DONE-with-scope, 0/115 in progress, 0/115 NEEDS_FIX, 0/115 REMAINING.
What 14.13 closes: Claude real app marker screenshot only, Cursor real app marker screenshot only, Codex real app/plugin marker screenshot plus same-marker installed-plugin/core trace with `host_runtime_claimed=false`.
What Phase 14 did NOT prove: product readiness, full extension readiness, full Codex chat/UI readiness, Claude/Cursor XIIGen runtime trace from those UIs, semantic quality improvement, token savings, learnability/training, checkpoint promotion and locator update.
Counters of the whole plan: finished 115/115 DONE-with-scope, blocked by review / needs fix 0/115, left 0/115.
```

## 8. Map of Luba's 16 requirements to the phases

| Requirement | Human wording | Which phases close it |
|---|---|---|
| R01 | The Claude full extension works in a real host/runtime path | 09, 13, 14 |
| R02 | The Cursor full extension works in a real host/runtime path | 10, 13, 14 |
| R03 | The Codex full extension works in a real host/runtime path | 11, 13, 14 |
| R04 | Universal prompt -> task works as a trainable task contract | 04, 12, 14 |
| R05 | Task -> orchestration plan works through OrchestrationReasoning | 03, 05, 12, 14 |
| R06 | Task -> skills works through SkillSelection | 06, 12, 14 |
| R07 | A missing pattern/result gap creates a DPO/adaptive signal | 07, 08, 14 |
| R08 | A user correction creates a safe DPO/adaptive signal | 07, 08, 14 |
| R09 | The Common/global leg lives in `llm_mvp_core` | 08, 12, 14 |
| R10 | The User/personal adaptive leg lives on the side of the user and is not overwritten by a common update | 08, 14 |
| R11 | Backup/export/import/restore/share of the user model are proven | 08, 13, 14 |
| R12 | Continue-training from existing/imported checkpoint is proven | 08, 12, 14 |
| R13 | The token before/after comparison is proven and tied to the quality gate | 12, 14 |
| R14 | Quality before/after is proven on rubric, held-out, ablation/no-leakage | 12, 14 |
| R15 | QA automation, docs, no-overclaim and no-hidden-determinism are closed | 05, 06, 12, 13, 14 |
| R16 | The finish is confirmed by 10 review passes and a human-readable final readiness matrix | 14 |

## 9. Definition of the final DONE_WITH_SCOPE of the project

The execution plan counts as `DONE_WITH_SCOPE / FINAL_BOUNDARY_COMPLETE` for
recorded scoped evidence only when everything below is proven by packet-backed evidence,
the 10 final review passes give PASS, and the final boundary explicitly leaves the scope
limitations visible. After p14-fix-14 the additional 14.13 screen-control
target counts as closed as
`DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`, because for Claude, Cursor and
Codex there is real app screenshot evidence and the limitations are recorded explicitly:

1. There are three extension/host slices: Cursor, Claude, Codex, and the Claude/Codex
   visible proof can be accepted only in an explicitly recorded scope.
2. Every extension is a thin adapter, and the logic stays in `llm_mvp_core`.
3. Universal prompt -> task works.
4. Task -> orchestration plan works.
5. Task -> skills works.
6. The Common/global leg exists for the trainable spheres.
7. The User/personal adaptive leg exists and is isolated.
8. DPO/local learning works for missing patterns and user corrections.
9. Backup/export/import/restore/share are proven.
10. Continue-training from existing/imported checkpoint is proven.
11. Token before/after comparison is proven.
12. Quality before/after comparison is proven without regression.
13. QA automation covers the real host/scenario paths.
14. No-hidden-determinism and no-overclaim review are closed.
15. The final readiness matrix explicitly shows PASS or accepted scoped PASS for
    every row.
16. 10 final reviews are performed, and not one review left a FAIL or
    IN_PROGRESS row.
17. For the 14.13 real-app screenshot collection there are real foreground
    screenshots of the Claude Desktop/app, Cursor and Codex desktop/app/plugin surface on
    the current computer. Claude and Cursor are closed only as screenshots without
    XIIGen runtime traces from those UIs. Codex is closed as screenshot plus
    same-marker installed-plugin/core trace with `host_runtime_claimed=false`.

Absolute product-readiness words that are forbidden even after scoped closure:

- READY;
- project ready;
- full extension readiness achieved.

The permitted final wording after the 14.12 boundary and p14-fix-14:

`DONE_WITH_SCOPE / FINAL_BOUNDARY_COMPLETE + DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`

It means only: the execution plan is closed on recorded evidence and limitations.
It does not mean packaged Claude Desktop/chat-tab readiness, Cursor UI runtime
invocation, full Codex chat UI readiness, full extension readiness, full semantic
quality, token-savings marketing, training success, checkpoint promotion or
locator update.

The current wording of the status for 14.13:

`DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`

## 10. The rule of sub-agent execution

Every implementation/review phase after this plan requires a bounded sub-agent
work order. The work order must contain:

- the number of the phase;
- the number of the substep in the format `NN.MM`;
- allowed write scope;
- artifact type;
- exact Luba authority quote;
- allowed verification;
- forbidden broad verification;
- no git authority for artifact/code/content sub-agent;
- `parent_will_perform_commit_push_after_review=true`;
- max active time;
- direct Luba questions answered first;
- old transcripts/state/packets are evidence only.

For a future real-app/UI work order, if Luba separately asks to extend
the proof beyond the closed 14.13 status scope, the work order must
contain the Phase 14 screen-control runbook from this file: which real
applications to start or activate, how to bring the Claude Desktop/app, Cursor and
Codex desktop/app/plugin surface to the foreground, which fresh marker to show,
in what way to make a screenshot of the actual application window or whole desktop,
where to save the screenshot path, which input/output/tokens/quality traces
to save when available, and how to record the exact blocker. Real UI test agent must
be given desktop/screen-control steps and must not silently replace them with
test-only hooks, JSON-only evidence, adapter/core smoke, process/window-list or
unrelated helper window screenshots.

The sub-agent does not stage, does not commit, does not push. Commit/push is done by the parent only after the
accepted review boundary.

## 11. The rule of external AI and tools

External AI, external models, external host calls, browser automation, paid API,
image generation, web search, unrelated tools and any tool families outside the
approved work order are forbidden without Luba's explicit current-turn permission.

Local reading of repo files for plan evidence is not a permission for
runtime/test/training/git/tool expansion.

## 12. How this plan prevents jumps

A jump counts as an error if the agent:

- speaks about phase 04 while phase 03 is not DONE;
- moves tail/DCM/formatting out into a separate top-level phase;
- calls `FIXED_COMMIT_READY` the completion of a phase;
- omits the substep counter;
- omits the substep id `NN.MM`;
- hides the review/commit boundary;
- says `finished` when exact remaining substeps are left;
- calls a phase DONE when not all its substeps are DONE;
- calls a phase DONE when a commit/push boundary is required but there is no evidence;
- uses an old line of a state file as Luba's current command.

Antidote: in every status the agent must name:

1. `Phase N/14`;
2. `step NN.MM/NN.Total`;
3. `what this phase solves`;
4. `how many substeps are left in this phase and their statuses`;
5. `which phases are still NOT_STARTED`;
6. `which boundary closes DONE`.

## 13. Status after p14-fix-14

After the 14.12 final boundary and p14-fix-14 the status-pointer is not full product
readiness. Substeps 14.01-14.12 stay DONE only-with-scope, including 14.04
`DONE_WITH_SCOPE_TEST_ONLY_VISIBLE_HOOK` and 14.12 `FINAL_BOUNDARY_COMPLETE`.
Substep 14.13 is closed as
`DONE_WITH_SCOPE_REAL_APP_SCREENSHOTS_COLLECTED`.

The current concrete status path:

1. Inside this plan 0 execution substeps are left. The general counter: 115/115
   DONE-with-scope, 0 NEEDS_FIX, 0 REMAINING.
2. 14.13 is closed only in the evidence scope: Claude/Cursor screenshots only,
   Codex screenshot plus installed-plugin/core trace. This is not full product,
   extension or chat UI readiness.
3. This plan repair by itself does not start UI tests, code edits, training,
   checkpoint promotion or locator update.
4. Git stage/commit/push stay outside the current permitted step until Luba
   gives a separate explicit permission.
