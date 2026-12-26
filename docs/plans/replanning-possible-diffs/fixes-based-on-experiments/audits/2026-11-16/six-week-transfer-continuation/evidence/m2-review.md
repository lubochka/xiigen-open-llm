# Independent review of M2: the small plan and the Wiki clarification

## The result

**REVIEW_ACCEPT / PASS in the stated scope of the documentary M2.** No mandatory corrections were found in the checked versions of 04 and 05. This is an acceptance of the accuracy of the task and its limits, not an acceptance of the product, which has not been changed yet.

Checker: `/root/audit_instructions_history`. Date: 16 November 2026. The checker is not the author of 04 and 05. Ground: the current pinned core source `2227b2c99215c0b198101f8387eb216acafa6ce4`, the full saved commit `05e05f2bb6698e5b70fa896639716235243d1e9a`, the sources and the previous checks of the M1 boundaries. The documents were read completely. For repeated conclusions of M1 the already performed check was used, without repeating ML experiments.

## Checked boundaries of 04

| Subject | Checked result |
|---|---|
| Metadata of the Q11 result | The plan corrects the real wrapper: it keeps the recipient's own metrics and EvidenceIds, then applies the server route keys. A missing FlowResult is not replaced with invented addresses. The priority of server keys is not declared a new choice of recipient. |
| State version | `TranslationMachine.StateVersionMetricKey` in the current source has the exact value **`state_version`** (line 22). The plan has no wrong `translation_state_version`. Direction/topic/version relate to the translator's own result. |
| Receipt boundary | The delivered TaskInput is separated from the UserPrompt of the selector. The plan does not declare the direct accepted `TranslationOrdinaryConfirmationApplication` broken; keeping fields in the wrapper is not presented as ready feedback. |
| Consumer of the Q60 marker memory | `TrainOnExample` really exists. The branch `translated quality marker` fills `_requiredTermsBySourceMarker`; its reader uses `Any(required => candidateText.Contains(...))`. The plan replaces only the inner predicate with the ready `ContainsRequiredTermAsWholeWords`, **keeping Any**, that is, the alternativeness of calmly/serenely. |
| Status of the new reads | The proposed uncalmly is explicitly marked as an input that has not been observed yet. The two accepted narrow reads of Q60 are kept, are not replaced by the general historical 4/4 and are not turned into a check of the translator's generalization. |
| Wiki admission | The static `ProjectWikiRequestRouterUnit` and the trainable `ProjectWikiRequestRoutingUnit` are named separately. The new entry for an accepted decision is absent in the source and is described as future. The actual loaded admission state and the former root/registry/continuation guards are required; the second semantic `_router.Route(prompt)` does not return. |
| Common selector | The three available recipients, the three separate single-topic checks and one future joint selector are distinguished. The three-lesson common composition is not declared existing or accepted. First a suitable state is reused; only if it is absent is one small fit of the three former lessons allowed. |
| Old unfinished transfers | Q12, Q20, 115/P120 and 121/P123 are named inherited items of the previous plan. Neither a new defect nor a new proof of their algorithms is attributed to this M2. The accepted Q22/R11 and the early gradient repairs are kept. |

The budgets and the stop agree with the user's task: 0 Train for correcting the fields; one additional read in the existing small Q60 fit; one deferred entry through the actual Wiki binding and zero trainer calls on the non-admitted state; familiar requests before/after restore. Large A/B, the old campaigns 25/50, a bit-for-bit comparison of weights, a coverage percentage and a new generalization matrix are not assigned. The mandatory build after a future change of the product is not declared done in advance. Positive Wiki training depends on an already suitable admitted state, which must not be replaced by a fresh empty side probe.

## Checked facts of 05

1. The full commit `05e05f2…` contains eight files. The only changed product `.cs` is `LogicalOrchestratorAssistant.cs`: four added lines, two predicate branches and two comments. Besides it, a test was changed and five TRX and a report were added. The commit did not change `ProjectWikiRequestRoutingTrainableModel.cs`. The comment of the commit itself also explicitly limits the correction to the choice of the training scenario, not the quality or the admission of the trainable model.
2. The current `LogicalOrchestratorAssistant.IsProjectWikiTrainingRoute` contains SystemBoundaryMapperTraining and CrossStackBusinessFlowGraphTraining. This is **11→13 training kinds in the predicate**, not an extension of the learned label space. The ordinary old entry without an explicit scenario and without a learned-dispatch composition calls the static router, then this predicate. `ProjectWikiTrainingOrchestrator` has both real calls of RunOneBatchAsync. The accepted static repair is not assigned again.
3. The current `ProjectWikiRequestRoutingTrainableModel.Labels` contains **15** names and contains neither of the two new targets. `Train` uses `LabelIndex`; an unknown value goes to the last index, the current NotProjectWiki. `DecideOrDefer` decodes neither of the two new targets. `FromSnapshot` does not reconcile snapshot.Labels, and `NormalizeVector` fits the array by length. `ToSnapshot` keeps the current 15 names. Therefore the remaining addressed migration 15→17 is correctly not closed by the static correction.
4. Card 14 at the pinned source still contains the outdated paragraph about the absence of two kinds in the assistant, although its description of the 15 trainable outputs, the held admission and the separate named-coordinate migration stays valid. It is proposed to correct only this actual gap. The document does not lift the gate, does not recognize the old snapshot as automatically admitted and does not assign new training for the documentary clarification.
5. The three bindings of Q11 and the fifteen learned labels of Wiki are different levels of choice. The numbers are mixed neither in 04 nor in 05.

## The checked versions

| Document | SHA256 |
|---|---|
| `04-minimal-repair-plan.md` | `f4b499ead1ed573f8e640205e0ae72e9120d4c6ebdcaa7ff66eb6f7d98097f2f` |
| `05-wiki-taxonomy-clarification.md` | `b42aa8b5d2513c75baed27d550820b382d48f31788ef6e0797cc5ccd4e5e9019` |

Additional local sources of the check: `agent_work/runtime/wiki-05e-commit.json` (SHA256 `5c3f67a35cad18bee6b7f570fa38a26b76de4b4f6f9d2e7b809029e83a7332e7`) and `repos/core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs` (SHA256 of the cache `0fdf805d33cc06b631054ff8cb39a76a4cb40c0b829530dc5d0bfbccfa97b57a`). The local SHA256 identifies the cache that was read, not a Git blob ID.

The sources and reports were not changed by this review. Product tests, training and other native runs were not done. There were no deleted records.
