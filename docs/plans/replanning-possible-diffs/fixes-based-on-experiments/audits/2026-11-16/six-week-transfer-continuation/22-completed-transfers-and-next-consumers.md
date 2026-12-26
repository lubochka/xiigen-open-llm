# Done transfers and the exact next consumer

Date: 16 November 2026. Six-week window: **5 October to 16 November**. Checked code: `2636cbf7d100bad9f03274454c85ad93cc861585`. Continuation after core `48cc3e6be916` / planning `a987b85bb63e`.

## Practical result

**The three former small corrections are done in the product:** Q60/source-marker, Q11/A and S1/NEW-16.04. They must be removed from the active order. The concept branch of the verifier and Q11/C stay; these remainders are clarified below down to concrete methods and a sufficient small observation.

An additional angle of the audit is what exactly the ordinary caller gets after the correction. The current HTTP host accepts an explicit scenario and only serves the saved state; it is not yet an entry of the learned topic choice. In the concept branch, keeping the roles and the context does not by itself transfer the already ready whole-word matcher.

This is an addressed continuation of the audit and a correction of the tasks. A new scientific hypothesis, a general improvement of accuracy and readiness of the whole product are not claimed.

## 1. Fresh history

After the last finished publication: **3 commits / 61 files**: 5 product sources, 3 test sources, 3 documents, 50 files of saved execution. Between the former source pin `c9a5723377d5` and the current one there are 7 commits: 4 publications of the last audit and these 3 corrections. The inherited inventory is **1 272 + 7 = 1 279 unique commits**, before the publications of the current continuation. The GitHub compare confirms a direct continuation, behind=0. The old 1 272 diffs were not re-certified. [Machine-readable reconciliation](evidence/post-fix-history.json) · [The starting delta](evidence/post-fix-source-inventory.json).

| Commit | Logic actually transferred | Exact limit |
|---|---|---|
| [`b2010765f28b`](https://github.com/lubochka/llm_mvp_core/commit/b2010765f28b2231253703259276e053558eac1f) | The source-marker reader calls the ready whole-word matcher inside the former `Any` | The alternatives are kept; the concept reader was not changed |
| [`4575e48709dc`](https://github.com/lubochka/llm_mvp_core/commit/4575e48709dc8a708ef3b9469243736028f5705f) | The new Wiki consumer uses the existing admission policy; the adapter distinguishes absent / valid / invalid | Negative in-process boundaries; the ordinary learned producer and host still require a link |
| [`2636cbf7d100`](https://github.com/lubochka/llm_mvp_core/commit/2636cbf7d100bad9f03274454c85ad93cc861585) | The accumulated fact of training is kept after a batch without new lessons | Access to the earlier trained memory; translation quality was not re-measured |

## 2. What the code and the saved results confirm

### Q60: the source-marker transfer is finished

[QualityVerifierUnit.Verify](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationTrainedUnits.cs#L1424-L1437) uses:

```csharp
markerRequiredTerms.Any(required =>
    ContainsRequiredTermAsWholeWords(candidateText, required));
```

This keeps "any allowed alternative is enough". [The addressed check](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/Tests/ExperimentFixes/Q60TranslationVerifierAdmissionTests.cs#L126-L217) trains through the real builder/machine and reads the trained verifier. The refusal when the word is omitted and the admission of `serenely` are kept; `uncalmly` is now rejected.

**Remove from the order:** the replacement of the marker predicate and the repeat of the preparation of the three pairs. **Keep:** the accepted guard builder, the alternatives and the historical boundary of N60. This result is not presented as a separate HTTP/full-adapter run or as a concept repair.

### Q11/A: the admission and the three states of the input are implemented

[RunRoutedAsync](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs#L130-L282) leaves the former refusal by status and, before the common dispatch, calls [DescribeEvaluationGateRefusal](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L397-L475). The policy is reused; its thresholds are not replaced by a check of a single flag. [The adapter](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/42.ProjectWikiDomain/ProjectWikiTrainingFlowAdapter.cs#L423-L535) distinguishes a missing key, a correct typed object and a passed wrong/null value.

[The saved negative test](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/Tests/ProjectWikiDomainTests.cs#L1574-L1732) has an exact boundary: the real static router is checked separately, and a constructed `Selected` without a gate is passed into the routed entry. It must not be written as if exactly `staticRoute.Value` was passed. Zero artifacts mean that the trainer was not reached for the chosen SystemBoundaryMapper: [its writing of artifacts precedes TrainAndEvaluateAsync](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/42.ProjectWikiDomain/SystemBoundaryMapperTrainingPipeline.cs#L44-L58). This counter does not prove all other training branches.

**Remove from the order:** the repeat of A and the two new negative tests. **Keep in C:** obtaining the decision from the real loaded admitting unit and the passing of this decision by the ordinary caller. The positive training dispatch and the HTTP admission are not proven by these two negative cases.

### S1: a batch that is empty of training keeps the accumulated state

[The builder of the new version](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationMachine.cs#L613-L644) now writes:

```csharp
HasStructuredTraining = current.HasStructuredTraining || trainedUnits.Count > 0
```

The same captured base version from which the batch was prepared is read. [The check](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/Tests/TranslationDomainTests.cs#L154-L236) uses one former lesson, then a held-out-only row with `RowsTrained=0` and a familiar `EvaluateAsync`. The value 1.0 means the returned access of the measurer to a familiar trained answer. This is not a new evaluation of the translator's quality.

**Remove from the order:** the S1 edit. Export/import of the flag are traced in the code; save/load after exactly this sequence and builder `heldOut:true` → machine did not get a separate native execution. These honest limits do not assign new training or a roundtrip suite.

### Primary execution files

**14 TRX** were analysed, and the individual results agree with the counters. These are former executions from three commits, **not runs of this audit**.

| Area | Distinguishing red result | Final addressed result | Saved neighbouring results |
|---|---:|---:|---|
| Q60 | 2/3; the substring-only candidate was wrongly accepted | 3/3 | 101/101; a separate negative control 1/1 |
| Q11/A | 0/2; expected 0 artifacts, got 11/13 | 2/2 | Wiki 92/92; orchestration flow 3/3 |
| S1 | 0/1; expected the familiar measurement 1, got 0 | 1/1 | trio 3/3; translation 102/102; independent saved sets 125/125 and 102/102 |

Overlapping classes are not added up into a number of unique capabilities. Native build/test/training in this environment: **0**; `dotnet` and `pwsh` are absent. [Full analysis of the results](evidence/post-fix-saved-results.json) · [Independent reading of the sources](evidence/post-fix-source-review.json).

## 3. The concept remainder: bring one ready mechanism to the third reader

This is **a known neighbouring transfer with an incomplete task**, not a new scientific finding. The previous [card 11](../../../11-translation-verifier-admission.md#concept-rule-continuation) named the roles and the context. [The live reader](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationTrainedUnits.cs#L1440-L1449) meanwhile still uses a substring, and [the comment of the ready helper](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationTrainedUnits.cs#L1611-L1617) explicitly leaves the concept branch to a separate transfer.

Now `TryParseIssue` assigns roles by the enum order; `Verify` asks only for `src` and admits a part of a longer word. It must become:

1. [TryParseIssue](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationTrainedUnits.cs#L1684-L1715) extracts `src` after `for concept` and `ctx` after `in context`.
2. The rule applies when **both** concepts are present.
3. The term is checked by the ready `ContainsRequiredTermAsWholeWords`.

One real FAIL lesson and a reconciliation of the saved roles stay a sufficient preparation. Keep the two former reads without the required word: src without ctx does not activate the rule; src with ctx activates it. Add **one** read of the same state with both concepts and the required letters only inside a longer word: a refusal is expected. In total one lesson / three reads, without a new fit. Do not replace the two context cases with substring candidates: otherwise one defect can hide another. The keys must differ from the canonical key of the lesson and must not be intercepted by marker/signature branches.

## 4. Q11/C: two different links, a concrete ordinary host

| Boundary | What exists now | What is transferred |
|---|---|---|
| Training caller | [PrepareRunRequest](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L792-L839) writes diagnostic pre-route fields; it does not create the retained key | The real loaded request-routing unit passes its typed decision into the existing adapter. The deferred refusal before the trainer is kept |
| Serving of the saved state | [Program](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/50.ProductHost/Program.cs#L97-L105) restores the composition; [the mapper](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/50.ProductHost/CapabilityServing/CapabilityServingAspNetEndpointMapper.cs#L55-L96) accepts UserRequest + ScenarioId at `/api/v1/capabilities/execute` | Add a separate learned entry in the same host: the server composition selector/catalog/recipients and the existing typed assistant overload for UserPrompt + TaskInput |
| Topic choice and loading | [CreateWithLearnedDomainDispatch](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L566-L587) and the typed overload already exist; [BuildSharedComposition](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/Tests/ExperimentBasedPromptDomainE2ETests.cs#L2225-L2274) is for now a test helper | Reuse this set of real loads and state owners in the ordinary composition; do not set up a second selector or a parallel fixture |

In the existing host, [OpenReadOnlyServing](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/50.ProductHost/CapabilityServing/CapabilityServingCompositionRoot.cs#L258-L273) and the [string/scenario call](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/50.ProductHost/CapabilityServing/CapabilityServingCompositionRoot.cs#L429-L443) keep the explicit choice of the scenario. Therefore the success of the current `/execute` does not by itself confirm a learned choice. Separate, not yet existing `LearnedDomainServingCompositionRoot.cs` and `LearnedDomainAspNetEndpointMapper.cs` in `50.ProductHost/LearnedDomainServing` are proposed, with registration in the existing Program. The current generated-capability composition, schema and `/execute` keep their contract; their assistant is not replaced. The new entry also only reads the saved state; the training caller is connected separately in 15/42. The missing `25.ModelServer/Http/LearnedPromptDomainEndpoint.cs` is not presented as an existing API.

The already assigned deferred case through the real training caller and one familiar answer through the new ordinary learned entry from a ready state are enough. Observe the same-call recipient verdict in this same answer. Preparation only if there is no compatible fixture: three former selector lessons, three calls of one lesson each. A repeat of A/B/confidence and a common exam are not needed. [The current small plan](14-next-small-transfers.md#q11).

## 5. Protecting the next cards from repeating the error

**WRITE-TIME, outdated active tasks:** the registry, README, cards 11/19/20 and the small plan still assign the accepted Q60/A/S1. In 02 the shared restore is called DRAFT until an additional verdict, and 03 again requires confidence, which the last audit already withdrew. What is corrected is the current order, its row and the entry; historical receipts stay history.

**WRITE-TIME, an incomplete address of the next transfer:** the concept order gets the remaining matcher; Q11/C gets the exact host and the distinction of training/answer. The work stays with the former Q60/Q11.

**INFORMATIONAL, the checked boundary of a neighbouring consumer:** the common TranslationKnnStore did not get a topic/direction namespace from the exact-memory correction. [The current common store](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationUnitContracts.cs#L198-L235) and [the runtime of six executors](https://github.com/lubochka/llm_mvp_core/blob/2636cbf7d100bad9f03274454c85ad93cc861585/27.TranslationDomain/TranslationMachine.cs#L1998-L2005) keep the known area of [the historical analysis 53](../../../../53-translation-composition-and-direction-consumers.md#5-a-common-memory-and-a-weak-discrimination-of-the-target-language). This is an already described mechanism; no new work and no new experiment are created from it. The accepted exact-memory repair is kept within its limits.

## 6. Coverage and limits

5 fresh product changes, the corresponding tests/results and the addressed producers/readers/host around them were read again. The historical proofs are used as the starting base. The additional reading covered confidence/statuses, the checkpoint flag, the preservation of caller intent, context/word boundaries and the common fallback. The target label is not passed as an input into the planned learned request; a skipping of source/path boundaries in other models is not excluded by this.

A broader audit could require a separate examination of the common KNN by languages/topics, of other model hosts, of optimizer continuation and of all resource holds. They were not checked anew here before product acceptance. Q12/Q20/P120/P123, Q63/FIX-WT and Q04/FIX-MC stay under their former conditions; the early gradient 0/24 does not become a growth of quality.

Neither a new corpus, nor retraining of accepted models, nor coverage percentages, nor bit-for-bit identity of nondeterministic weights are conditions of this stage.
