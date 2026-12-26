# Continuation of the transfer audit: 17 November 2026

## What is already established

The last stage of the previous audit is published in core: `a3ea7431982505f8bc65cb091897b7607ce69cdd`. In it nine current documents were changed and the repeated tasks Q60/source-marker, Q11/A and S1 were withdrawn. Planning stayed at `a987b85bb63ea52b13df733b6ab0609e29892bd0`; its synchronization was prepared in the last session, but not published.

After that one product transfer appeared: `d990f8af454df1312982a2c8d500d889d2f76be8` adds `ProjectWikiOrdinaryTrainingCaller`. It asks for the decision of the real admitting unit and passes it into the existing training flow. **The class already exists; its connection to the ordinary entry still remains.** A new executor must reuse the class, not write it a second time.

This is an execution audit and a clarification of the plan, requested by the user. The publication of documents does not mean the execution of the remaining product corrections.

## Window and reproducible coverage

- Window: **6 October to 17 November 2026**, start `2026-10-06T00:00:00+03:00`, end at the pinned commit `2026-11-17T02:05:45Z`; time zone Asia/Jerusalem.
- Core: `lubochka/llm_mvp_core@codex/dpo-implementation`, slice `d990f8af454df1312982a2c8d500d889d2f76be8`.
- Planning: `lubochka/xiigen-planning@llm_plan3`, slice `a987b85bb63ea52b13df733b6ab0609e29892bd0`.
- The former full sample of 1 251 SHAs at `2227b2c99215c0b198101f8387eb216acafa6ce4` was taken; the fresh GitHub compare adds 32 commits. The union has 1 283 unique SHAs. When the start of the window moved from 5 to 6 October, six commits were excluded; **the current window has 1 277 SHAs**.
- Of the 32 additions, 28 were already analysed by the preceding continuations. After the former product slice `2636cbf7d100` come three audit publications and one new product commit. These are not 32 new unchecked implementations.
- The number of commits is an inventory of history. The new detailed check concerns concrete transfer paths; a repeated analysis of all 1 277 diffs is not claimed here.
- [Reconciliation of the history and of the window shift](evidence/history-reconciliation.json). Source sample: [six-week-history.json](../../2026-11-16/six-week-transfer-continuation/evidence/six-week-history.json).

## The new Wiki caller: the done part and the remainder

In `42.ProjectWikiDomain/ProjectWikiOrdinaryTrainingCaller.cs`:

1. `ExecuteAsync` calls `ProjectWikiRequestRoutingUnit` through `ILogicalUnit`, passing the prompt and the loaded routing snapshot.
2. A refusal of the admitting unit is carried over through `MapError<LogicalFlowResult>()`.
3. The decision is written under the existing `ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey`.
4. The ordinary `ILogicalFlow<string>.ExecuteAsync` is called; the caller does not choose the topic a second time.

The saved XML were checked, not only the file names: `ordinary-caller-15-two-cases-narrowed.trx` contains **2 passed / 0 failed**, `ordinary-caller-16-whole-class-green.trx` contains **94 passed / 0 failed**. These are existing runs of the author of the transfer. No new native tests or training were run here.

The limit of these data: passing the decision and keeping the refusal are confirmed; positive training through the ordinary product entry is not proven by them. The product commit itself and the interface reference explicitly keep the remainder of the connection. This remainder will be addressed to the existing Q11/C1.

## What stays accepted

Q60/source-marker (`b2010765f28b`), Q11/A (`4575e48709dc`), S1 (`2636cbf7d100`), the three real recipients of Q11, server metadata, the recipient's own metrics/evidence and shared restore. Previous check: [22 — done transfers and remainders](../../2026-11-16/six-week-transfer-continuation/22-completed-transfers-and-next-consumers.md).

We do not transfer the acceptance of one branch to another: Q60 concept/src/ctx stays a separate known task; the common HTTP execute by ScenarioId is not an entry of the trained topic choice; the static Wiki labels do not close the learned taxonomy 15→17 (Q63/FIX-WT).

## Further small stages of this audit

1. **M0, this slice:** reconcile the history, the done part of the caller and the unfinished publication. Commit/push immediately.
2. **M1, subject conclusions and a minimal plan:** clarify the ordinary consumer of the new caller and the neighbouring transfers of ready logic. Use the primary saved results; for a known success do not assign a new scientific experiment.
3. **M2, current cards and planning:** make addressed changes in the existing tasks and summaries, keep all 124 work IDs and their order, check consistency and publish.
4. Record the actual commits and the readback of the publication.

## Method and limits

XIIGEN skills from the stated branch were applied: architecture/planning/plan-review, code-examination, prompt-patch-authoring, QA/test-integrity, integration-testing, systematic-debugging/test-failure-triage and human-readable-architecture-audit. Their general requirements for large test packages do not extend the user's live order: **a minimal transfer of proven logic, small training doses, without repeated proof and bit-for-bit comparison**.

The check of corrections in this audit is the reading of sources, primary results and addressed links. The environment does not contain `dotnet` and `pwsh`; native execution is not claimed. The implementation plan must use the already published state and one distinguishing ordinary call per concrete gap.

The core history includes the current main `f84c67418de8e58a07dc9dc640ee6632a9411a5b` (GitHub compare: behind 0). Planning/main has no common ancestor with the working `llm_plan3`; unrelated histories are not merged for the sake of a documentation audit. The publication is done into the branches named by the user with a check of the expected head.
