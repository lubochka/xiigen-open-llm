# Continuation: admission, the saved decision and access to the trained state

Date: 16 November 2026. Window: **5 October to 16 November**. Sources: core `12ba8f35b8320a9a6ba2f348189da60c419d3317`; planning `496665169cfd5aa5957ed641a15826059f8a4aa3`.

This is a continuation of [the previous six-week audit](11-followup-publication-receipt.md). The new delta after its publication is [three commits](12-latest-product-delta.md). The former proven experiments and accepted corrections are used as the base. Native builds, tests and training in the current pass: **0**; below, the conclusions from the sources and the re-read saved executions are stated separately.

## What changed in the conclusion

The narrow Wiki entry already exists, but transferring the decision object is not enough: the recipient must keep **the meaning of its admission**, and a wrong hand-over must not silently switch to another source of the route. These are two new addressed remarks on the new boundary of Q11. In addition, the known NEW-16.04 in the public Translation API was clarified: a standard held-out-only batch without new lessons can hide an already trained memory from the next evaluation. This is a confirmation of the former mechanism on the present code with a more exact supported input, not a defect found for the first time.

| ID | Conclusion | Area and priority |
|---|---|---|
| C2 | `Selected` of the common DTO is taken for training admission | The new public in-process Wiki entry; correct it when its ordinary producer is connected |
| C3 | A present wrong retained decision turns into absence and starts the static choice | The new Q11 adapter; one small repair of branching |
| S1 / NEW-16.04 | The known reset of the training flag persists on a valid held-out-only input as well | A supported input of the public Translation APIs; a clarification of the former remainder below Q60/Q11, not a failure of the present Tatoeba CLI |
| D1 | The active registry section again assigns the metadata repair that is already done | The current entry point for the executor; correct it now in the cards |

These IDs are labels of findings inside the report, **not new work IDs and not a new queue of experiments**.

<a id="retained-admission"></a>
## C2. The chosen route does not yet certify that the training admission was passed

**Now.** `ProjectWikiRequestRoutingDecision` is a common record for two producers. It has the default status `Selected`; `CanStartTargetRunner` means only equality to this status. `GateEvidence` may be missing. The old static `ProjectWikiRequestRouterUnit.Route` returns such an object without evidence of the learned gate. For example, the standard request `train system boundary mapper using project evidence` chooses the real training branch.

The new `RunRoutedAsync` keeps the former root/registry/continuation guards, but its separate admission check consists of `if (!decision.CanStartTargetRunner)`. Therefore a real object of the static producer with `Selected` and without a gate passes this guard and reaches the common training dispatch.

Sources: [DTO, lines 522–533](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiDomainModels.cs#L522-L533), [static producer, 61–88](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiRequestRouterUnit.cs#L61-L88), [routed consumer, 128–214](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs#L128-L214), [dispatch, 351–393](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs#L351-L393).

**Why this is an incomplete transfer.** The new method deliberately accepts an already made decision; it must not choose the topic again. But one and the same type is created both by the admitted learned producer and by the static producer without admission. The comment of the new entry and the current card promise that one routing decision does not create a right to training. The current boundary does not check this difference. The independent review considered the variant of a trusted caller: it is acceptable only with a real pinned binding, which the new common DTO does not provide by itself.

**Minimal correction.** Keep `RunRoutedAsync`, the common preconditions and dispatch. Extract the existing check `DescribeEvaluationGateRefusal` from `ProjectWikiRequestRoutingTrainableModel` for shared use and apply it to the retained decision before dispatch. It already rejects missing evidence, unmeasured/inadmissible shares and untrusted thresholds. If the method is declared a full check of the accepted decision, also keep the present checks `Confidence` and `TopTwoMargin`. Do not create a second policy and do not replace it with only `GateEvidence != null` or `HeldOutGatePassed`.

The ordinary caller must take the decision from the real loaded admitting unit. A check of the DTO fields does not prove the origin of the model and does not replace this connection. Changing `CanStartTargetRunner` globally for the old static path is not required.

Ready policy: [DecideOrDefer, 223–271](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L223-L271) and [DescribeEvaluationGateRefusal, 373–451](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L373-L451).

**Sufficient check.** Keep the existing deferred case; add one input with a real static decision without a gate. It must stop before the training branch. New training rows and a positive trainer run are not needed for this.

**The limit of the proof.** The reachability of dispatch was established from the source of the public in-process API. An unwanted start of training or such an HTTP request was not observed. The saved negative test is correct for its input. The executed `64cbf5c29ba8` is not cancelled.

<a id="invalid-retained-input"></a>
## C3. A wrong saved decision silently changes the source of the route

**Now.** `ReadRetainedRoutingDecision` returns `null` both when the key is missing and when a value of a wrong type is present. `ExecuteAsync` in both cases calls the former `RunAsync`, which chooses the route anew with the static `_router.Route(prompt)`.

This is a consciously described fallback, not a typo. But the two inputs have different meanings: a missing key keeps the legacy contract; a present key says that the caller intended to pass an already made decision. With a wrong value this meaning is lost.

Sources: [ExecuteAsync, 57–77](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiTrainingFlowAdapter.cs#L57-L77), [reader, 410–419](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiTrainingFlowAdapter.cs#L410-L419), [legacy route, 283–299](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs#L283-L299).

**Minimal correction in the adapter:**

| Input | Action |
|---|---|
| Key missing | The existing legacy path |
| Key present, value of the right type | Passing the same object to `RunRoutedAsync` |
| Key present, value `null` or of a wrong type | A named refusal before router/trainer |

Together with the code, clarify the comment of the helper and the corresponding item of `docs/COMPONENT-INTERFACES.md`: now they describe the wrong fallback as allowed. A new serializer, an additional model and a universal schema are not needed.

**Sufficient check.** One call with a present key of a wrong type next to the existing typed/deferred case. The legacy absence already has its own saved checks. No training.

**Limit.** This is the behaviour of the current public adapter. A case of type loss in JSON passing is possible, but an existing HTTP error of this kind was not established by this audit.

<a id="heldout-state"></a>
## S1. A batch without new lessons hides the earlier trained memory from evaluation

**Origin.** The mechanism was already described on 16 October as [NEW-16.04](https://github.com/lubochka/xiigen-planning/blob/496665169cfd5aa5957ed641a15826059f8a4aa3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/16-INDEPENDENT-NEW-GAPS-KNN-CORRECTIONS-AND-UNIT-TRUTH-2026-10-16.md#L43-L45) on an unknown-only batch; the old report also calls it inherited, not a new regression of RP01. Its status is source-verified, without a measured RP01 causal impact. The present clarification shows the same remainder on a standard nonempty held-out-only batch and gives a minimal repair of the current versioned API. The old source is not declared a native check, and S1 does not create a separate work ID. This reservation was added after the independent reconciliation of M1 with planning.

**Now.** `BuildGeneralBatch(..., heldOut: true)` is the supported way to create a nonempty batch. `TrainStructuredBatchAsync` processes only `!HeldOut`; for such a batch `trainedUnits` is empty. The trained maps are kept during staging, but the new version gets:

```csharp
HasStructuredTraining = trainedUnits.Count > 0
```

The next `EvaluateAtVersionAsync` reads this flag. With `false` it does not call `TranslateForEvaluationAsync` and returns a zero measure with `held_out_accuracy_measured=false` and `PassesGate=false`. Such a flag is then saved and restored together with the checkpoint.

Sources: [builder, 59–75](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationStructuredBatchBuilder.cs#L59-L75), [training/publish, 542–618](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationMachine.cs#L542-L618), [evaluation, 1091–1109](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationMachine.cs#L1091-L1109), [output of the measurer, 1148–1164](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationMachine.cs#L1148-L1164), [export](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationMachine.cs#L1282-L1294), [import](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TranslationMachine.cs#L1370-L1379).

**What is lost.** The lessons themselves are not deleted. What is lost is the accumulated fact that allows the ordinary measurer to read the trained memory. The number of training rows of the last batch wrongly replaces the state of the whole machine.

**Minimal edit:**

```csharp
HasStructuredTraining = current.HasStructuredTraining || trainedUnits.Count > 0
```

The initial untrained machine with an empty training part stays untrained. An earlier trained one keeps its flag. Maps, data, thresholds and the CAS policy do not change.

**Sufficient check.** Extend the existing `EvaluateAsync_HeldOutAccuracyPassesDomainGateWithoutRewardMargin` after its one lesson: one held-out-only batch and a repeat of the same evaluation. There are no new training rows; the actual read and the "measured" flag are kept. If export is checked, it is enough to read this flag from the existing checkpoint; a separate restore campaign is not needed.

**Area and priority.** This is a defect of an admissible composition of public APIs. The current `TatoebaPilotLoopRunner.TrainRowsAsync` uses `heldOut:false`; its behaviour and the former results are not refuted by this conclusion. S1 does not push Q60/Q11 out of the nearest queue. [The ordinary Tatoeba caller](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/27.TranslationDomain/TatoebaPilotLoopRunner.cs#L765-L793).

<a id="stale-next"></a>
## D1. A correct top status sits next to an old current order

At the checked slice the top of the registry already keeps the metadata/evidence corrections of Q11, but the section **"What to take now"** still says to start exactly with the server metadata and the recipient's own response data. In card 20 the introductory block also says that the narrow routed entry is still missing.

This is a concrete reason for re-assigning done work. Correct the current paragraphs themselves and the Q11 row, rather than adding one more status that contradicts them. Historical blocks with former source pins keep their data.

Sources: [registry, 40–46](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#L40-L46), [card 20, 7–19](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/20-prompt-domain-e2e.md#L7-L19).

<a id="saved-results"></a>
## Check of the saved executions and their accuracy

Nine TRX were read as XML; the counters were reconciled with the results of the concrete test cases. [Machine-readable analysis](evidence/current-native-result-boundaries.json).

| Material | Saved execution | Conclusion |
|---|---|---|
| attempt-0006 | 0/1 | Red control of the deferred input: the former generic non-training verdict was obtained |
| attempt-0007 | 1/1 | The corrected deferred case |
| attempt-0008 | 2/2 | The former Wiki-question and adaptive training inputs |
| attempt-0009 / 0010 / 0011 | 1/1 each | Repeats of the same deferred case; not three new capabilities |
| attempt-0012, RED-CONTROL | 0/1 | With an empty memory the restored plan was not obtained |
| attempt-0012, shared | 1/1 | One selector and three real recipients before/after loading |
| attempt-0012, whole class | 12/12 | One new shared case and eleven former ones |

The selector preparation is **three calls of one former lesson each**, when there is no compatible saved state. These are familiar requests; the added trailing word does not turn them into a scientific exam of generalization. The results belong to the former runs of 16 November, not to this audit.

### What to clarify minimally in the shared restore

The new commit honestly leaves it DRAFT. Eight of 19 Wiki metrics are checked, but `confidence` is skipped, which takes part in choosing `PROJECT_WIKI_ANSWER_READY` / `PROJECT_WIKI_ANSWER_REVIEW_REQUIRED`. The runtime already copies all of the recipient's own metrics; a defect of losing them was **not established** here.

It is enough to check `confidence` and **the recipient's subject verdict** through `RecipientVerdictMetricKey` in the existing case. The top verdict of the wrapper means delivery. It is better to keep the real `FlowResult` in the existing counting wrapper and compare the delivered fields **of the same call**. Additional model calls, training and equality of all 19 diagnostic numbers are not required.

Sources: [the set of checked fields](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/Tests/ExperimentBasedPromptDomainE2ETests.cs#L1676-L1687), [the producer of metrics and verdict](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/42.ProjectWikiDomain/ProjectLocalWikiOrchestrator.cs#L128-L151), [copying of the result](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs#L516-L552).

The common composition is for now assembled in the test helper `BuildSharedComposition` with `E2ENullSessionStorage`. Real checkpoint loads in the test are useful, but the ordinary host lifecycle/HTTP entry is not implemented by this. Use the existing ready composition and move its creation/loading into the actual caller; do not build the three single-topic fixtures anew. [Helper](https://github.com/lubochka/llm_mvp_core/blob/12ba8f35b8320a9a6ba2f348189da60c419d3317/Tests/ExperimentBasedPromptDomainE2ETests.cs#L2163-L2210).

## Adjacent checks that did not enlarge the queue

- Method KNN: the facade keeps the explicitly passed instance `k=1`, and target-scope training goes into the same instance; the default `k=5` is another profile. An error of restoring `k` was not established; these classes have no checkpoint API.
- Tatoeba resume checks the path, the sizes of train/test, the cursor and the accepted IDs. There is no new repair "parameters are not checked at all".
- Metadata import and the full checkpoint of TranslationMachine are already separated; the former finding Q49 does not repeat.
- Assumptions about a manually incorrect annotation version and about new language profiles without a proven transfer are not included.

[Scope and applied skills](evidence/consumer-review-scope.json). The next concrete step and the small doses are in [plan 14](14-next-small-transfers.md).
