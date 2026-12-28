# P7F parent review

Verdict: **accepted for phase commit as a repair candidate, not as the final P7 pass**.

What was checked:

- The checkpoint candidate has 7 learned patterns.
- The new P7F rows are train-only repair material, not eval/holdout rows.
- The checkpoint signals contain no row id, source id, file path, eval/holdout markers or exact prompt authority.
- The two combinations that failed in P7E were not copied as an exact learned signal set.
- The focused test passed: `PromptToTaskP7FMissingCoverageRepairTests`, 1 passed / 0 failed.
- `git diff --check` passed on the P7F artifacts, the focused test and the state.
- The true-claim scan did not find `semantic quality`, `P7 pass`, `API ready` or `final model ready` as positive claims.

Why this is accepted:

P7F corrects a concrete hole of P7E: PromptToTask lacked general train-only material for behaviour similar to `P5H-DPO-PTT-002` and `P5H-DPO-PTT-005`. The sub-agent added two independent rows from local sources, cleaned them down to universal rules of task formulation and missing context, then assembled a separate checkpoint candidate for P7F.

What this does **not** prove:

- This is not the final model.
- This is not a general semantic quality pass.
- This is not a proof of API/extensions readiness.
- This is not a permission to overwrite the common/final checkpoint.

Next step after commit/push:

`P7G` must formally replay the source-disjoint eval + ablation confirmation, now against the P7F candidate checkpoint. Only this separate step may decide whether the PromptToTask P7 hole is closed, and even it must not claim readiness for the whole API.
