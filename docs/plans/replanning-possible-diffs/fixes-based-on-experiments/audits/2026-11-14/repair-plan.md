# Plan for correcting the transfers after the check of 14 November

**Continuation of 15 November.** The edit of the repeated reading of Q31 from section 3 is published in `ed4fef31197`. The current product remainders of Q12 and Q22 are analysed on actual answers. [Current plan](../2026-11-15/repair-plan.md) · [Which tests reach the unit](../2026-11-15/learned-behavior-audit.md).

**Q12 is proposed as the first product remainder, Q22 as the next one.** Both have lost the link between the shown answer and the place where the lesson will land. The starting point is Luba's corrected list. It has R28 → 124/Q06 → Q35 → Q34 → Q32. These work items are executed at the slice `598a4f90e09`. The order Q12 → Q22 is a continuation from the registry for the delivery of corrections. It should not be attributed to Luba's file itself. The training step of Q31 is also recorded; its test harness was checked in a separate parallel work. [Owner's list](<C:/Users/usr01/Downloads/latest audit of cards.md>) · [Registry](../../01-registry.md#executor-next) · [Evidence](transfer-audit.md).

Before a transfer, open the corresponding item of the list, its confirmed experiment and the ordinary product call. Use the already prepared minimal set. After the change, run one distinguishing scenario, record the answer before and after, and move to the next card. For continuous text reconcile the meaning; for the address of a lesson, reconcile the actual recipient. None of the numbers of the general audit defines the number of tests the executor needs.

<a id="q12"></a>
## 1. Q12 — deliver the lesson by the receipt of the shown answer

**Where to change.** `GeneratedCapabilityFlow.ExecuteAsync` today hands `RunId + FlowId` to the journal, and `KnnAnsweredDeliveryLedger.RecordDelivery` writes over the former value. On a successful output, pass to the calling side the identifier of exactly this output. In the journal keep its immutable link with the selected unit, version, original query and answer. The raw answer of the unit is needed by the trainer; the text returned to the user is needed for the confirmation. Carry the same receipt through `ApplyConfirmedCorrectionAsync`. Connect the native writer of the updated unit at the regular owner of the flow; use the already published wiring of the factories as it is. The writer must get the original training example from the owner's material; the `_query` field in the test writer does not solve this task in the product. [Journal](../../../../../../18.CapabilityTraining/KnnAnsweredDeliveryLedger.cs) · [Flow](../../../../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs) · [Connection in the restoration](../../../../../../18.CapabilityTraining/TeachingRegistryPersistence.cs).

**Minimal acceptance.** Two recipients with ready answers `review` and `archive`. Two outputs in one launch of one flow, then one confirmation of the **first**. In the existing delivery scenario keep both identifiers, the address of the actual lesson and the answers of both recipients after it. One correction at U1 and the former answer of U2 through the ordinary confirmation point are enough. Today, on a search after the second output, U2 is available. Track the open question of long-term storage and repeated delivery separately, unless it is required for the chosen path. Next comes Q22. [Strengthened card](../../74-knn-domain-constructor-transfer.md#q12-delivery) · [Counterexample](evidence/delivery-probe.log).

<a id="q22"></a>
## 2. Q22 — take the topic and the direction from the shown output

**Where to change.** At the ordinary confirmation point, pass to `TranslationCorrectionDeliveryFromOrdinaryFlow.DeliverAsync` the address taken at the output and the result of the check of the same query. Before `TrainStructuredBatchAsync`, match the recipient, topic and direction. On a mismatch return a concrete reason before the write. Use the already supplied receiver of the translation build and the adapter. Check the reason in the test: Anna's issued answer has a negation, and the object differs. [Adapter](../../../../../../15.OrchestratorModel/Logical/TranslationCorrectionDeliveryFromOrdinaryFlow.cs) · [Receiver](../../../../../../27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs).

**Minimal acceptance.** Use the ready e5 harness with eight original lessons. A control that substitutes only the topic gets a refusal before training, and the original translation is kept. One allowed correction within its own topic changes the object from the door to the window. This is enough for a targeted transfer. Account for the evaluation of generalisation, preservation after a restart and the extended protocol of repetitions under a separate assignment. [Strengthened card](../../106-feedback-and-transition-memory-plan-2026-10-30.md#q22-delivery) · [Both current outcomes](evidence/delivery-probe.log).

<a id="q31"></a>
## 3. Separately for the QA executor — the write of Q31 and Q12

At the checked commit Q31 opens the published `attempt-0001` with a refusal policy; Q12 writes directly into the old Markdown. The parallel executor already got two green TRX of the repeated reading of Q31. Both outcomes and the child path of the receipt were reconciled. The remainder of Q31 is to bind this to the final version at publication; repeated work on the same branch is not required now. Q12 still has the direct writer. If a repetition must only re-read the saved observation, allow regular reading without launching the model and without writing into the former observation. For a new training observation use the existing `ExperimentEvidenceSink` or `ExperimentAttemptScope` for a new directory, and close the attempt according to the actual outcome. In Q12 replace the direct writer in the same regular way. Leave the first attempt historical. To check the redirection, the existing technical harness without a model is enough. For the acceptance of the harness, one targeted launch of the corrected Fact with an explicitly named mode is enough. Do not assign another training step for the sake of confirming already read results. The saved 46/46 qualify the known right answer. An additional post-update pass for both sides is needed only for a separate claim about comparative preference. [Fresh refusal](evidence/q31-repeat.trx) · [Q31 card](../../42-frozen-broadcast-map.md#q31-next).

<a id="r04"></a>
## 4. R04 — distinguish the error at the E05.Run entry itself

The code for choosing the target cluster has already been transferred. In `HierarchicalLocalHistoryRunWiringTests` replace the weak condition with one expected result derived in advance for the existing deterministic input. Use the saved 86/99 and 73/99 to reconcile whether the expectation distinguishes them. The outcome of the named consumer test must get into the result. A new experiment and an additional training corpus are not required. [Card](../../53-hierarchical-local-history.md) · [What passed with the old algorithm](transfer-audit.md#r04).

<a id="owner"></a>
## 5. 119/116/120 and R19 — keep the boundary of the already accepted work

For the ordinary change of weights, the reconciliation of the live object, the correct addressing inside the lease and the mutual declaration of co-owners are accepted. If protection of the **first** call of a new lease is required, link the assignment of the project with the server recipient before the change, match the already prepared objects A and B, and confirm the refusal of B with an unchanged step. For 120, check the origin of the permission for the concrete overlay at the point of output. The question of the authority of the issuer from 117 stays a decision of the owner. These remainders do not require training the P121 arithmetic again. In R19 the range of shares is already accepted; the trusted origin of the evaluation inside the range has its own admission condition. [Owners' card](../../codex-143-post125-addressed-repair-plan-2026-11-03.md#project-recipient) · [R19 card](../../codex-124-post107-addressed-repair-plan-2026-11-02.md#r19-range).

<a id="p50"></a>
## 6. P50 — keep the scientific result and the exact scope of the technical control

Pin both observations in the card: before and after 2/4 → 4/4; there is no strict growth across all four transitions. When the write of `before.json` was really switched off, the process returned 6. For a claim that the common acceptance check works, this evidence and the code of the common pass over the list are enough. If a claim about each of the six refusals is needed, check the missing cases at the writer level without new training. Account for the status of the scientific conclusion `OPEN` and the external process code separately. [Corrected P50 card](../../../experimets/cards/P50-graph-dependencies.md).

## Which requirements were carried over into neighbouring cards

| Card | What the executor will now be able to distinguish |
|---|---|
| [R25/R26](../../111-post-p55-transfer-plan-2026-11-01.md#r25-r26) | The saved topic, the source of the confirmation and the issued translation show which lesson the translator got. For negation the original pair of phrases with opposite meaning is enough. |
| [R29/R31](../../97-learned-knn-state-integrity-transfer-plan-2026-10-29.md#r29-r31) | A familiar lesson is read from the open index. A different input size gives a named refusal. After refit the former version must differ at least on the new u9. |
| [R11](../../12-bpe-no-match-copy.md#r11-next) | Both original quantities belong to one Train and the same setting of repetition accounting. The measurement is closed. |
| [Common contract](../../03-test-and-execution-contract.md#minimal-transfer) | Reading the documents ends with the choice of a concrete change; the current acceptance in one ordinary call is enough to move to the next transfer. |
