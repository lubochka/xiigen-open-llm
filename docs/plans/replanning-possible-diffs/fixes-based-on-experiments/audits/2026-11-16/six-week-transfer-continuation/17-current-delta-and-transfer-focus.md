# Continuation of the six-week audit: what changed after the last report

Date: 16 November 2026. The window is kept: **5 October to 16 November 2026**, local dates Asia/Jerusalem. This is an intermediate saved result of the audit, not a new acceptance of training.

## Conclusion of the first stage

After the previous report a fuller check of passing Wiki's own measures through the common composition was published. **The product logic did not change in the new delta.** The next useful action is the transfer of the remaining logic to the ordinary recipients; there is no need to create the three recipients, the routed entry or the restore scenario again.

The current pass adds the angle of compatibility of already transferred mechanisms: whether the next ordinary reader uses the same representation of a lesson; whether the working trained state is kept between calls. The proven experiments serve as starting results. New scientific experiments, a bit-for-bit comparison of weights and an increase of coverage for the sake of a percentage are not assigned.

## Pinned sources

| Role | Repository and SHA |
|---|---|
| Last published core audit | `lubochka/llm_mvp_core@9d53ead05afe2376c068bd772cd260d859fef752` |
| Current core under check | `lubochka/llm_mvp_core@c9a5723377d55c1dd49c17738b0a4dd06a61437d` |
| Planning at the start | `lubochka/xiigen-planning@01459fc3a13ee2d4b4bade2fb401ab0415b7ab87` |

[The core comparison](https://github.com/lubochka/llm_mvp_core/compare/9d53ead05afe2376c068bd772cd260d859fef752...c9a5723377d55c1dd49c17738b0a4dd06a61437d) contains **3 new commits and 43 changed files**. Of these, three are a test and two fixtures, the other 40 are saved results/journals. The merge is counted as an element of history, not as a separate transferred capability.

| Commit | Change | What we keep |
|---|---|---|
| [3b6029f076ba](https://github.com/lubochka/llm_mvp_core/commit/3b6029f076ba50fdb04a72f76afa01da8ee17d04) | Draft of the extension of the Wiki observation | Historical intermediate result |
| [eba0fecd8b25](https://github.com/lubochka/llm_mvp_core/commit/eba0fecd8b25803c47a028a14005642aab19ba3a) | Merge of the audit published in parallel | The previous conclusions and documents are not lost |
| [c9a5723377d5](https://github.com/lubochka/llm_mvp_core/commit/c9a5723377d55c1dd49c17738b0a4dd06a61437d) | In the Wiki test, a computed comparison list instead of eight literal keys | Confidence is already covered; the repeated requirement to add it is withdrawn |

The exact place is [ExperimentBasedPromptDomainE2ETests.cs](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/Tests/ExperimentBasedPromptDomainE2ETests.cs): `WikiVolatileMetrics`, `AssertWikiOwnMetricsCarried`, `SharedComposition_ThreeTopicsAnswerThroughOneMemoryAndSurviveRestore`. The check computes Wiki's own measures minus the container ones and the three declared volatile ones. This is a check of the delivery of the result in the existing fixture; it does not add an ordinary host composition and does not prove a new quality of the model.

The last commit reports the accepted addressed 1/1 and the class 12/12. Their primary saved XML will be analysed separately. Before this step the commit message is not passed off as an independent check of the counters. Already published checks are not run again only for the sake of a new report.

## What is not reopened

- Q11: the three real recipients, the protection of the container metadata, the transfer of evidence/metrics and `RunRoutedAsync` stay done parts. The shared-restore fixture already exists.
- Q01: the CAS/candidate store is kept; the opt-in cache after a failed Save is a separate known remainder.
- Q60: the ready whole-word matcher and the acceptable alternatives are kept; the problem of the ordinary source-marker reader was found earlier and is not declared new here.
- Concept writer/reader, C2/C3 admission, S1/NEW-16.04, Q12/Q20, P120/P123 and learned Wiki Labels 15→17 keep their former boundaries. The re-reading itself does not make them new findings.
- The accepted early gradient fixes are kept, including the honest separation of the restoration of the mechanics from the former quality 0/24.

Ground: [previous findings 13](13-consumer-admission-and-state-findings.md), [plan 14](14-next-small-transfers.md), [receipt 16](16-current-publication-receipt.md), [six-week history 01](01-history-and-preserved-transfers.md).

## The next small stages

1. **M0, the current reconciliation:** publish this result now, do not wait for the end of the audit.
2. **M1, new addressed conclusions:** check the concrete ordinary paths; for each gap name the existing mechanism, the exact edit and one distinguishing observation. Keep the primary results without repeating the experiments.
3. **M2, current cards and planning:** correct the active tasks in place, remove what is already done, keep all 124 work IDs and their order. Publish on completion of a small connected set.
4. **M3, check of the result:** an independent reading, the consistency of links and the queue of the next action, a check of the published refs and files.

The nearest unclosed Q60 stays as before, unless the current executor is already working on Q11. The new conclusions clarify the existing cards; they do not create a second queue or a new mandatory set of research.

## How the reconciliation was done

The attachments were read as previous results. The GitHub ref, commit, compare, test and current cards were read at the stated SHAs. The working tree was obtained through the permitted GitHub connector: direct Git in this environment has no authentication. Publications are done by an ordinary child commit with the expected current head, without force and without rewriting the history of others.

For core it was checked that `main@f84c67418de8e58a07dc9dc640ee6632a9411a5b` is an ancestor of the current slice; the compare has `behind_by=0`. In planning, `main@fa9913074be0578a58b7e81f28ae66f6052a2951` has no common ancestor with the requested `llm_plan3`; this is a property of the existing different histories, not a new transfer error. Only the `llm_plan3` explicitly named by the user is changed; unrelated branches are not merged.

The current sections of the skills of architecture, planning/review, `code-examination`, `learning-path-audit`, `prompt-patch-authoring`, QA/test integrity, systematic debugging and human explanation from `docs/skills` were applied. The universal requirements for broad tests and the S04 tasks of others do not extend the direct request about the minimal transfer.

**The limit of the result:** M0 is a saved conclusion about the delta. Product sources, training, weights and tests were not changed by this stage. The check of the environment did not find `dotnet` and `pwsh`; there are no new native builds, tests or training in M0.
