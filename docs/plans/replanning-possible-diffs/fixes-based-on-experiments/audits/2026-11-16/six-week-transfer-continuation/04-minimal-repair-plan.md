# Minimal plan: restore the lost transitions and go on

> **Update after slice `98c4239e4a0c`:** the Q11 metadata and recipient metrics/evidence assigned below are already corrected and accepted; this file keeps the original plan at `2227b2c99215`. For the next task use the [current small plan](09-current-minimal-repair-plan.md), for the performed part the [reconciliation of Q11](07-current-head-followup.md). A repetition of the dispatcher repair is not assigned.

**Purpose:** execution of individual transfers after the audit of 5 October — 16 November 2026. This is a plan of product corrections; the publication of this file does not mean that the product code is already corrected.

Original core: `2227b2c99215c0b198101f8387eb216acafa6ce4`. [New result gaps](02-runtime-transfer-findings.md) · [Verifier consumer](03-verifier-consumer-findings.md) · [Early transfers that are kept](01-history-and-preserved-transfers.md).

## What changes in the order of work

The nearest product step remains **Q11**, but its exact task is now broader than the metadata found earlier: finish both directions of data passing in the existing dispatcher. Three real recipients — orchestration, the translator and Wiki-answering — are already connected. The repeated creation of the third recipient is withdrawn.

For Q60 the accepted narrow guard and the two observations are kept. When moving to its remaining branch, the ready whole-word check is transferred. The general historical N60 is not reopened as a mandatory experiment. The new items below belong to existing work IDs; the list of 124 works does not turn into a new registry of 129.

## How to understand sufficient completion

| Part | Already accepted | Small change | Sufficient check and stop |
|---|---|---|---|
| Q11, data boundary | Three recipients and the learned choice | Protect the server fields; keep the information of the recipient's answer | One conflicting key + familiar Wiki/translation readings. **0 Train**. After the needed fields are kept, the stage is complete |
| Q60 / marker-reader | Guard against identical negative/right text; two admissible alternatives | Inside the existing `Any` call the ready whole-word matcher | One existing fit of **3 pairs**, two former readings and one distinguishing candidate; a separate new fit is not needed |
| Q11, Wiki-training | Real Wiki-answering; existing training pipelines | Pass the accepted decision into the training composition through its current admission | On a non-admitted state one deferred request and **0 trainer calls**; a positive run is not invented |
| Q11, common composition / restore | Three separate delivery checks | Assemble and restore one selector and three recipients | One familiar request of each topic from one state; then the same three after restore. **0 Train** if there is a saved composition; otherwise one allowed fit of the three former lessons |
| Q12 | Common ledger of outputs | Bring the address and the original owner's own state to the correction | One correction, a corrected familiar answer and one preserved neighbour |
| Q20 | Accumulation of compatible paraphrases | One current revision of the target for writing features and reading the body | One new compatible B2 after the correction A→B1 and addressed readings; without a campaign of 25/50 repeats |
| 115 / P120 | API for keeping negations | Connect the existing policy to the ordinary sequence preparation of its own project | A small published corpus, two negations and one preserved transition; without a new PPL A/B |
| 121 / P123 | Passing of the geometric diagnostics | Real scene → common encoder → existing trainable memory of the critic | A ready state; in its absence 4 published lessons of one fit and 2 familiar opposite scenes |

This is the limit of the **additional** transfer check, not a ban on running the mandatory build of the affected project. Extending the check is allowed on a specific new discrepancy; the coverage percentage, bitwise equality of the model and the historical price of the full experiment are not the goal.

<a id="q11-boundary"></a>
## 1. Q11: keep the whole needed result at the existing boundary

**Problem.** `LearnedPromptDomainDispatchFlow.BuildFlowResult` keeps the text, but creates a new dictionary of route fields and returns empty `EvidenceIds`. The translator has already formed `direction`, `topic_domain` and `state_version`; the current correction receipt reads them from the actual output. Wiki has already formed the links to the sources. The wrapper discards all of this. The pass `TaskMetadata` found earlier also allows the five server labels to be overwritten.

**Change.** In `15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs`:

1. First carry over the admissible task metadata, then write the server flow/binding/domain/pair/checkpoint, or explicitly exclude exactly these reserved keys. The chosen recipient object stays the same.
2. In `BuildFlowResult` start the dictionary with `recipientResult.FlowResult`'s own metrics, then add the route fields. When a route key coincides, the server wins. Do not rename `direction`, `topic_domain` and the version key: the current receipt already reads them.
3. Pass `recipientResult.FlowResult.EvidenceIds` as the result's own set. If the recipient has no `FlowResult`, do not invent evidence and addressing values. The other former fields and warnings are kept.
4. Keep the distinction between successful delivery and the recipient's subject verdict. The route confidence does not become a score of translation quality.

**Why this repair was chosen.** Nesting a new full envelope would require a new public contract and changes in several readers. Here it is enough to keep the already existing fields in the already existing contract. A new machine, ledger, model and training are not needed.

**Completion.** Supplement the existing familiar readings `Tests/ExperimentBasedPromptDomainE2ETests.cs`: Wiki's own non-empty evidence reaches the assistant; the translator's direction/topic/version are available; a server field is not replaced by a conflicting task key. Where the existing receipt is created, it gets the actually output translation and the **delivered `TaskInput`**, not the external `UserPrompt` of the topic choice. Checking the information does not require a second training or a comparison of all weights.

**Limit.** The direct path `TranslationOrdinaryConfirmationApplication` is not declared broken. What is removed here is the loss of data for its later connection through Q11; the presence of metrics by itself does not yet create automatic feedback.

<a id="marker-reader"></a>
## 2. Q60: bring the ready matcher to the ordinary marker memory

**Problem.** The ordinary `TranslationStructuredBatchBuilder` writes a lesson with `translated quality marker`. `TrainOnExample` puts it into `_requiredTermsBySourceMarker`, not into the already corrected `_requiredTermsBySignature`. The reading of the marker memory stays substring-based.

**Change.** In `27.TranslationDomain/TranslationTrainedUnits.cs`, the source-marker branch `QualityVerifierUnit.Verify`, replace the predicate `candidateText.Contains(required, ...)` by the existing `ContainsRequiredTermAsWholeWords(candidateText, required)`. Keep **`Any`**: the learned `calmly` and `serenely` are alternatives. Switching to `All` would be a new error. The signature matcher, the concept branch, the tokenizer, the threshold values and the builder are not changed by this transfer.

**Reuse of the state.** The existing Q60 trains the real `TranslationMachine` on three pairs. Add the additional reading to the same scenario, keeping its two present results: the absence of the needed word is rejected, `serenely` is accepted. A third candidate with the letters only inside another word, for example `She uncalmly closed the window.`, must fail to satisfy the whole word. This is a proposed contract input; its runtime result was not observed in this audit.

**Limit.** This step restores the lexical contract of the trained verifier. It does not prove the generalisation of the translator, does not add an understanding of negation and does not require repeating P56/N60. The old P56 keeps its signature scope. The saved data, the chosen and rejected sides, the rights and the origin of the lessons do not change.

<a id="wiki-training"></a>
## 3. Wiki: check the admission in the composition that really runs training

**Already exists.** The third recipient `ProjectLocalWikiOrchestrator` answers from the evidence-index; this is a useful performed part. `ProjectWikiTrainingFlowAdapter` and `ProjectWikiTrainingOrchestrator` also exist as a separate training side. Do not create them again.

**What is still required.** In the current acceptance test `ReadWikiTrainingAdmissionAsync` creates a separate empty `ProjectWikiRequestRoutingUnit` each time. The refusal of this object does not prove that the same gate is built into the called answerer. No bypass of the training gate is proven by this answer either: the answerer does not run the trainer at all.

The existing training orchestrator has a different class, the static `ProjectWikiRequestRouterUnit`. The trainable `ProjectWikiRequestRoutingUnit` and the static `ProjectWikiRequestRouterUnit` are not interchangeable. In the new entry for an already accepted decision, link the **valid loaded admission instance** with the chosen training composition; keep the root/registry/continuation checks; do not bring back a second meaning decision `_router.Route(prompt)`. The historically proposed `RunRoutedAsync` is not an existing API yet.

**Minimal check.** One non-admitted request through the actual binding must give deferred and must not call the trainer. The positive training part is performed only with an already usable admitted state, within the small batch of its owner. Someone else's state or a fresh empty state in a side-probe does not replace reading the composition's own gate. At the same time the successful Wiki-answering stays accepted.

<a id="single-composition"></a>
## 4. Common selector, HTTP and restoration

A catalog of three records is a server ability to call three recipients. The present choice checks use three separate single-topic selector snapshots. These two facts do not mean one already restored three-topic trained selector.

At the next assigned stage use one selector in which the three already accepted lessons are represented, and one composition of three recipients. An existing state, if present, is reused. If there is none, one fit of these three lessons is the minimal creation of the composition, not a repetition of the effectiveness study. Do not extend the set with new wordings only for the sake of the transfer.

Connect the existing learned-dispatch factory to the ordinary chosen host entry; in the regular restore, restore exactly its composition. The three familiar requests must choose their bindings from one state before and after the restoration, without a hidden `Train` during reading. The training admission of Wiki is kept separate from the ability to answer.

Choose the exact host according to the already accepted execution place of [card 20](../../../20-prompt-domain-e2e.md), and do not add all hosts of the repository at once. A limited search in ModelServer, ProductHost and the live-local tools does not replace a repository-wide proof that the integration is absent.

## 5. Transfers from the previous audit that stay in their cards

The last product delta after `42b71b0…` touched the Wiki connection and its evidence. It did not correct Q12, Q20, 115 or 121. Their [previous addressed plan](../four-week-transfer-review/03-repair-plan.md) is reused with the small budget from the table above.

- **[Q12 / 74](../../../74-knn-domain-constructor-transfer.md):** first the full address of the ordinary output, then the owner's own materials and the continuation of the original owner. Keep the type, the identity and the source model/tokenizer; a new instance and a new version are allowed. Do not replace the transformer-backed owner with an ordinary generic KNN for the sake of a green result.
- **[Q20 / 15](../../../15-prompt-flow-retention.md):** the features and the issued body must refer to one current corrected target. The old target A does not define the compatibility of the new B2 after the correction to B1.
- **[115 / P120](../../../01-registry.md#work-p120-negation):** the ready API needs the ordinary training caller of its own project. The name of an identical function in another project does not mean that this sequence preparation is connected.
- **[121 / P123](../../../01-registry.md):** the geometry diagnostics stays accepted; the next result is to pass real features to the common model and to read its decision through the ordinary service.
- **Q22 and R11:** accepted parts do not return to the start of the queue. A new loss of the Q11 metrics does not cancel the direct accepted path of Q22.

## 6. What to transfer into other cards so that the error does not repeat

For a new task a concrete short description is enough:

> **Accepted:** which result already exists and in which branch. **Transfer:** from where the ordinary learner writes, which state it changes and who then reads it. **Keep:** 1–3 fields of the result or properties of the state without which the next step stops working. **Finish:** a minimal read on the state that already exists and the exact moment of moving on to the next card.

For a result through a wrapper this is evidence/address/state-version. For a helper it is the real writer and the branch of memory. For a gate, it is the same instance/loaded state that the executed composition uses. For a numerical improvement, it is the active parameter and the actual objective/profile. This is a clarification of the content of the task, not a new mandatory form of dozens of fields.

The early corrections of embedding, bias and fractional DPO are kept. The zero 0/24 do not cancel the restored gradient, and a change of the gradient does not turn into a proven translation. Inactive bias and the legacy fractional profile must not be made the mandatory price of another ordinary mode.

## Diagram of the boundary that the nearest step corrects

```mermaid
flowchart TD
    S["Learned topic choice"] --> D["Existing dispatcher"]
    D --> W["Wiki: answer and sources"]
    D --> T["Translation: answer and state address"]
    W --> R["Common result without loss of fields"]
    T --> R
    R --> C["Answer links for the user"]
    R --> F["Receipt for addressed correction"]
```

The topic choice stays trained. The transfer of fields and the server priority of keys are the deterministic part of the contract. The correction uses the issued TaskInput and the result's own address; the diagram does not introduce a new scientific mechanism.

## Execution status of this plan

The audit and the card edits are checked by reading the current source, the links and the saved primary results. The product items above have not yet been executed by this session. Native runs in the audit: **0**; the absence of `dotnet` and `pwsh` is recorded in the source slice. After a real change of the product, a build of the affected project and a corresponding short check are required, not a claim of PASS on the basis of an old TRX.

