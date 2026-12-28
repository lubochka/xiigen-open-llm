# P5K parent review: PromptToTask ablation harness

## Verdict

`PASS_RUNTIME_HARNESS_NOT_SEMANTIC_QUALITY`

P5K is accepted as a runtime harness slice: 36 probe rows from P5I were turned into redacted `PromptToTaskRequest` and called the existing `PromptToTaskMachine.Translate(PromptToTaskRequest)`. All 36 current answers honestly remained `not_ready`, because the trained state is not loaded. This is not a semantic-quality PASS/FAIL and not training evidence.

## Review cycles

1. **Readability/code review: FAIL -> fixed.** The initial version contained mojibake in code strings, tests and artifacts. The sub-agent corrected source/artifacts, after which the code/artifact scans passed.
2. **Focused runtime test review: PASS.** `dotnet test Tests\LlmFromScratch.Tests.csproj --filter "FullyQualifiedName~PromptToTaskAblationHarnessTests" --logger "console;verbosity=minimal"` passed: 5 passed, 0 failed.
3. **Runtime evidence review: PASS.** JSONL contains 36 rows: `not_ready=36`, `semantic_quality_claimed=true=0`, `training_ready=true=0`, `no_training_run=false=0`, `no_eval_run=false=0`, `no_checkpoint_or_model_changed=false=0`.
4. **Scope/state/doc review: PASS after repair.** Parent review found old mojibake in the state file. The sub-agent corrected only `SMART-SKILLS-SEMANTIC-QUALITY-COMPLETION-PLAN-v1-STATE.json`; JSON parse, state mojibake scan and safety flags passed. The documentation was updated in `docs/projects/43-smart-skills-domain.md`.

## Accepted scope

- Accepted: focused P5K harness, tests, runtime evidence artifacts, state update, documentation note.
- Not accepted as done: semantic quality, source-disjoint eval PASS, ablation PASS, training, checkpoint rewrite, export/import, fresh-load, continue-training, full API claim.

## Evidence

- Code: `43.SmartSkillsDomain/PromptToTaskAblationHarness.cs`
- Tests: `Tests/PromptToTaskAblationHarnessTests.cs`
- Runtime results: `prompt-to-task-ablation-runtime-results.jsonl`
- Runtime report: `prompt-to-task-ablation-runtime-report.md`
- Evidence card: `p5k-evidence-card.md`
- Self-check: `p5k-self-check.json`

## Next action

Commit and push P5K. After that, derive the next phase from the active plan/state and continue through one bounded subagent work order. No training/eval/checkpoint rewrite starts from this P5K evidence alone.
