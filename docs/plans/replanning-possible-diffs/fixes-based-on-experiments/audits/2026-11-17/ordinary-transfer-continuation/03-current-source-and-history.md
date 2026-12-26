# The current slice and the continuation of the transfer audit

Date: 17 November 2026, Asia/Jerusalem. Window: **6 October — 17 November**, up to the pinned product commit.

## What was established at the first stage

- Core: `7cdc8a730b756f3db6abfbdfb8778e6ae6e91524`, the branch `codex/dpo-implementation`.
- Planning: `5ca6e3a67dc2e5a30a4acd49664c3b41d383c58c`, branch `llm_plan3`.
- The former M2 is confirmed in both branches; the [missing receipt](02-card-changes-and-publication.md) has been restored.
- After d990 four commits were published: three documentary stages and the product commit 7cdc. GitHub compare: ahead 4, behind 0.
- Six-week inventory: **1 281 unique commits**. Calculation: the former 1 251 + the former delta 32 + the current delta 4 − 6 commits of 5 October. Start of the window in UTC: 2026-10-05T21:00:00Z. The number refers to the history, not to an independent acceptance of each diff.

The [machine reconciliation](evidence/current-head-reconciliation.json) records the source inventories and the four new SHAs. For the old segment the full [six-week list](../../2026-11-16/six-week-transfer-continuation/evidence/six-week-history.json) was reused, for the intermediate one the [M0 reconciliation](evidence/history-reconciliation.json).

## Fresh product delta: what not to assign again

7cdc added asynchronous retrieval of the retained decision into the ordinary string entry of the assistant when the server passed `ProjectWikiRequestRoutingUnit`. This is another real way to carry the chain that is already required, not a requirement that the class `ProjectWikiOrdinaryTrainingCaller` must be called.

A preliminary reading shows the remaining question: whether the dependency is filled in the public factory/loader and in the ordinary startup. The saved [independent repeated review](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/artifacts/ordinary-wiki-assistant-retained-decision/review-independent/s99-recheck-verdict.md) itself limits the acceptance: on the final source there are four executed cases, the guard branches were analysed from the code; a production loader is absent. This is a historical result of the product executor, not a new run of the present audit.

## Work of the current continuation

1. Check the fresh chain of the ordinary request, the training recipient and the saved decision; remove what is done from the current task.
2. Trace the transitions not yet closed from the proven state to the real consumer, comparing the code with the source hypotheses and the DPO strategy.
3. Check the accuracy of the selected saved results without retraining; correct the concrete setups of neighbouring cards.
4. Publish the findings, the current cards and the planning summary as separate small commits, checking the state of the remote branches.

New perspective: **what exactly is passed between the trained unit and the next owner of the decision**. We are interested in a lost function, entry, recipient or selected state, not in the presence of one more helper or in a growth of the number of tests.

## Applied constraints and skills

Loaded: the current AGENTS/CLAUDE, the skills of architecture, intent-to-plan, phase-planning, plan-review, code-examination/generated-code-review, prompt-patch-authoring, learning-path-audit, QA/test-integrity, integration-testing, systematic-debugging/test-failure-triage and human communication. The user's clarification about a minimal transfer defines the scope: saved proof is not replayed, broad campaigns and new corpora are not assigned. One delegated specialist is used at a time.

The environment has Python and the GitHub API; `dotnet` and `pwsh` are absent. Native builds, model calls and training of the current audit: **0**. Documents and static checks are not called runtime acceptance.

## Scope of the publication

The first stage is a **DRAFT of the documentary audit** with a verified historical and current slice; the substantive check continues. The current main `f84c67418de8e58a07dc9dc640ee6632a9411a5b` is an ancestor of the core pin (compare: behind 0, merge base equals main); this work does not perform a merge into main. The publication keeps a separate commit on top of the verified branch, with a check of the expected SHA, without force.
