# Audit continuation: a new product delta after the published report

Date: 16 November 2026. Task window: 5 October to 16 November 2026.

**Status of this stage: an intermediate reconciliation, not an acceptance of the whole Q11.**
The previous package is fully published; its findings and results are kept. This pass starts from the actual new delta and then checks the transfer of the trained state into the ordinary consumer.

## Pinned sources

| Purpose | Repository / commit |
|---|---|
| Previous core publication | `lubochka/llm_mvp_core@297c448e4a84e0638d1c365abc25b36db0758cb0` |
| New product slice under check | `lubochka/llm_mvp_core@12ba8f35b8320a9a6ba2f348189da60c419d3317` |
| Planning at the start | `lubochka/xiigen-planning@496665169cfd5aa5957ed641a15826059f8a4aa3` |

GitHub compare from the previous publication to the new slice: **3 new commits, 27 affected files**. Two commits contain work, one is a merge. This is a separate delta to the former six-week inventory, not a repeated independent acceptance of all former patches.

The former 1 258 commits related to the product slice `98c4239e4a0c`, not to the final publication `297c448e4a84`. Therefore one must not mechanically add just the three new commits to this number. For the current task it is enough to keep the former inventory and to name the delta after the publication explicitly.

## What appeared after the previous report

| Commit | Actual work | The limit of the conclusion |
|---|---|---|
| [64cbf5c29ba8](https://github.com/lubochka/llm_mvp_core/commit/64cbf5c29ba8958978867a72caef6c61ee535297) | An entry with an already accepted typed decision was added to `ProjectWikiTrainingOrchestrator`; the adapter can pass it on. The scenario deferred → 0 trainer calls is kept | The narrow entry is no longer assigned as a missing implementation. The link with the ordinary caller and the origin of its decision are checked separately |
| [01b4bd079e56](https://github.com/lubochka/llm_mvp_core/commit/01b4bd079e5665116d59fd3c0f91c4c1db4cf1cd) | Merge of the branch | Not a new capability by itself |
| [12ba8f35b832](https://github.com/lubochka/llm_mvp_core/commit/12ba8f35b8320a9a6ba2f348189da60c419d3317) | A common three-topic fixture, a restore check and the saved journals/TRX were added | Tests and materials changed; no new ordinary runtime/HTTP composition was added by this commit. The author explicitly left the result DRAFT, not accepted |

The draft of the common composition already has one minimal memory preparation on the three former lessons (three training calls of one lesson each) and reads of the three topics before/after restore. Repeating the scientific experiment or building a new large set is not required. The author's remark about checking the output measures must be analysed according to their role in the behaviour: first of all verdict, confidence, answer and evidence. Full exact equality of all diagnostic numbers does not become a new condition of the transfer.

The saved results and their exact counters will be reconciled with the XML, not only with the commit message. At this control point they are not presented as new runs of the audit.

## What is not declared a new finding

The findings of [08](08-state-and-context-transfer-findings.md) and the queue of [09](09-current-minimal-repair-plan.md) are kept: the source-marker whole-word reader of Q60 with `Any(calmly, serenely)`; concept writer/reader; the opt-in Tatoeba cache; the remainders Q12, Q20, P120, P123 and the learned Wiki taxonomy. The done Q11 metadata/evidence/metrics corrections and the three real recipients are not assigned again.

## Small stages of this continuation

1. **M0, this reconciliation:** pin the starting points and the new delta, publish the commit.
2. **M1, addressed conclusions:** trace the current caller → writer → saved state → reader; check the saved results without retraining; publish the conclusions and the minimal repair.
3. **M2, current cards:** change only the affected tasks and the nearest entry point for the executor, keep the work IDs and historical results; synchronize planning and publish.
4. **M3, completion:** an independent review of the content conclusions, a check of links/structure/deleted files, the publication receipt.

The checks are limited to the concrete boundary of the transfer. If a training step is needed for its check, use the former minimal fixture or one corresponding lesson. If the defect lies in passing/loading, a ready trained state and one distinguishing read are enough; no new fit is assigned.

## Restrictions of the environment and of the sources

In the current host `dotnet` and `pwsh` are absent; new native builds, tests and training in this stage: **0**. The sources are taken from the pinned GitHub slice; local copies read earlier are reused only after their Git blob SHA matches. This is a check of the identity of the sources, not a bit-for-bit comparison of ML models.

The user's direct instruction about small checks and intermediate commit/push defines the scope. General requirements of full ML/flow coverage from old instructions do not extend the current audit.
