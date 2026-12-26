# Check of the ordinary transfer path — continuation of 16 November 2026


## Limit and sources

The source `lubochka/llm_mvp_core@2227b2c99215c0b198101f8387eb216acafa6ce4`, the new delta after `42b71b008a44e0ba52eba1bebcb087f672812b8b`, the ordinary chains of Q11 and their junction with the translation correction were checked. The new delta contains `8148f031a9de8e972db58e32e15ea2b6cb97cf7f` and merge `2227b2c...`. The saved TRX were read as XML; there are no new C# runs/trainings. This is a source-level audit, not a new product acceptance.

Skills read: `docs/skills/learning-path-audit-SKILL.md`, `code-examination-SKILL.md`, `mental-debug-SKILL.md`, `integration-testing-SKILL.md`. Applied: the check of the real signal after the answer, the chain caller→recipient→consumer, the preservation of data at boundaries, the real participants of the future small check. Applicable sections of AGENTS: implementation-claim gate (1053+), OP73 audit route (8526+), OP77 current-tree recheck (8651+). The user's current request for minimal checks defines the scope; the general skill does not inflate it into the full suite.

## What is already accepted and need not be repeated

Wiki is already connected as the third real recipient. `LearnedDomainOrchestratorRecipient.Create` accepts a ready `ILogicalOrchestrator`; the test assembles exactly `ProjectLocalWikiOrchestrator` from real parts (`Tests/ExperimentBasedPromptDomainE2ETests.cs:1513–1547`). The catalog contains three bindings (`LearnedDomainTargetCatalog.cs:116–137`). The former next task "connect Wiki" is now outdated and must become "keep Wiki-answering, add the training path only through the current admission, then HTTP/restore".

Saved results of attempt 0003 that were read:

| File in `artifacts/fbe/FIX-E2E/attempt-0003/tests/` | total / executed / passed | failed |
|---|---:|---:|
| `wiki-recipient.trx` | 7 / 7 / 7 | 0 |
| `neighbour-assistant.trx` | 22 / 22 / 22 | 0 |
| `neighbour-wiki-domain.trx` | 89 / 89 / 89 | 0 |
| `neighbour-translation.trx` | 101 / 101 / 101 | 0 |

These numbers are a rereading of the saved execution. They do not denote new runs in the current audit. The saved record `наблюдение-двух-чтений.md:26–33,65–76` (observation of two readings) shows 776 records of the original evidence-index, the real answer text and `PROJECT_WIKI_ANSWER_READY`. The literal body contains links `workleft:...` to the extracted records.

## RUNTIME-01 — when an answer is delivered, information needed by the next training step is lost

**Classification:** a new defect of the result transfer, confirmed against the current source. The subject text arrives; the significant fields of the recipient's answer are discarded. No new training is required to establish the defect.

**The exact chain:**

1. `42.ProjectWikiDomain/ProjectLocalWikiOrchestrator.cs:166–184` returns `LogicalFlowResult` with `answerValue.EvidenceIds`, metrics, verdict; this is the evidence of the answer's sources.
2. `27.TranslationDomain/TranslationRoutingFlow.cs:104–125` returns `direction`, `topic_domain`, `adapter_id`, the languages, the confidence and the adapter's evidence ID. `TranslationMachine.cs:2153–2165` adds the number of the actually read published version (`StateVersionMetricKey`).
3. `15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs:429–447` creates a new dictionary of eight route fields without copying the recipient's metrics. `:467–475` returns it with `EvidenceIds=[]`.
4. `LogicalOrchestratorAssistant.cs:748–756` passes exactly the new dictionary and an empty list into the public assistant answer; `:1229–1251` correctly copies the already impoverished fields. Thus the loss happened in dispatch, not in the assistant mapping.
5. `27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs:129–199`, `TranslationIssuedAnswerReceipt.FromOrdinaryIssuance`, extracts the lesson address and the version from the output answer's own metrics. If `direction`, `topic_domain` or the version is missing, it returns an explicit refusal. After dispatch these three values are absent. A wrapper with text alone cannot serve as a full input for this receipt.

**Why this hinders the restoration of training:** the useful acquired behaviour of the recipient is visible in the answer string, but the information that links the answer to the recipient's own state and sources disappears before the next correction/check. In the further connection of Q22/Q12 the direction, topic or version must not be restored from free user metadata: the valid answer of the product has already formed them.

**Minimal repair:** in the existing `BuildFlowResult` move the recipient's own evidence IDs and the needed metrics into the result. The route `learned_domain_*` stay server-side; on a collision the wrapper sets their value. For the recipient's metrics choose one explicit policy: either move the dictionary and write the server keys on top, or nest the original `FlowResult` in a typed way and read the receipt from it. The second variant is larger; for the nearest transfer the first is enough, if the existing names `direction`, `topic_domain`, `TranslationMachine.StateVersionMetricKey` are kept and the route priority is documented. Do not create a new ledger or a new machine.

When connecting the confirmation, use **TaskInput** as the original translation query, not the selector's UserPrompt: dispatch already distinguishes these texts (`:374–379` and the metric `DeliveredTaskInputMetricKey`). This is a condition of the future integration, not a claim about an already spoiled lesson.

**Minimal completion:** on the saved states one familiar Wiki request and one familiar translation. For Wiki check that the recipient's own non-empty evidence set reaches the assistant; for translation, that direction/topic/state-version are kept and that the existing receipt is built from the real result. This is 0 Train, 0 new quality experiments. Observing the fields is a deterministic transport check, not a requirement of an exact repetition of ML metrics. The already existing positive readings may be supplemented with these assertions, without additional training.

**Limit of the claim:** the found loss of metrics is confirmed by the code. The current library point `TranslationOrdinaryConfirmationApplication` outputs the answer on its own and creates the receipt; its existing direct path is not declared broken. Dispatch has no `deliveryId` of the recipient, therefore one must not write "dispatch deletes deliveryId". The exact defect is the deletion of direction/topic/state-version and evidence, not the deletion of a delivery identifier that has not been created yet.

## RUNTIME-02 — the exact boundary between the new Wiki transfer and the remaining training part

**Classification:** a limitation of the already accepted transfer and a clarification of the next task; not a repeated declaration that Wiki is missing.

The accepted recipient is `ProjectLocalWikiOrchestrator`; its `RunAsync:107–186` builds a Wiki question, calls `AskWithTraceAsync` and outputs the answer. There is no training call in this chain. In the test even the text `TaskInput="Train system boundary mapper on API project evidence."` is served as a question to the evidence-index. This is honestly described by the fresh provenance/acceptance and is not a positive training run.

`ReadWikiTrainingAdmissionAsync` in the test (`:1568–1584`) creates **a different new** `ProjectWikiRequestRoutingUnit()` without a snapshot each time. Its `NoRoute` before/after confirms the behaviour of an empty unit; this is not an observation of the recipient's common state and not a check that the training gate is built into the called answerer. Since the answerer cannot run training, no bypass of the gate is established by this acceptance case.

The next narrow training transfer must direct the accepted decision **into the existing** `ProjectWikiTrainingOrchestrator`, keeping its checks root/registry/continuation. Now this orchestrator uses `ProjectWikiRequestRouterUnit`, the old static router. This is a **different class** from the trainable admitting `ProjectWikiRequestRoutingUnit` from the side-probe. A new entry for an already accepted decision is not implemented yet: it must explicitly link the real instance/loaded state of the trainable admitting unit with the training composition. In `LogicalOrchestratorAssistant.PrepareRunRequest:794–806` the old static Wiki pre-route is deliberately not used in the learned composition; it must not be brought back for the sake of a green result. `ProjectWikiTrainingFlowAdapter.ExecuteAsync:40–54` and `ProjectWikiTrainingOrchestrator.RunCoreAsync:170+` already exist; they need not be created again. The new entry must keep one meaning choice and must not replay `_router.Route(prompt)`.

**A sufficient small check of the next part:** observe exactly the routing unit that is part of the chosen training composition; on the present non-admitted snapshot one request gives deferred and 0 trainer calls. Do not require a new positive experiment while the current admission does not itself admit the saved state. Leave the positive Wiki-answering result accepted separately.

## RUNTIME-03 — a catalog of three bindings does not yet mean one three-topic memory

**Classification:** the exact limit of the current acceptance; the limitation was already noted in the past audit for two topics and is now traced to three.

In the fresh Wiki scenario `PrepareWikiSelectorAsync` reads a separate `topic-wiki-selector.checkpoint.json`; the test specifically requires the single pair `WikiSelectorPairId` (`Tests/...:711–732`). Translation uses another selector checkpoint, orchestration a third one. These are correct narrow checks of the delivery to each recipient. They do not measure the joint choice of three routes by one restored state.

For the final HTTP/restore stage name **one** selector with three already accepted lessons and one composition of three recipients. Read one familiar request of each topic from one state, and then the same composition after the regular restoration, without a hidden Train. There is no need to repeat the generalisation study. If a compatible saved state already exists, use it; if it really does not exist and the next stage allows it, one small fit of the three published lessons, without new data and without a broad set of checks.

## What is not declared a separate defect

- `BuildFlowResult` sets the summary `passed=true`, confidence `1.0` and verdict `LEARNED_DOMAIN_RECIPIENT_ANSWERED`. The comment explicitly defines this as delivery, and the recipient's own verdict is kept in `learned_domain_recipient_verdict`. In the chain examined no downstream was found that takes this delivery summary for ML quality. Therefore this is not a separate confirmed defect; in the cards it is enough to keep the explicit distinction between "delivered" and "answer accepted".
- `TaskMetadata` can overwrite the server information (`LearnedPromptDomainDispatchFlow.cs:354–370`); the former confirmed defect remains. It does not change the already chosen recipient object. Its small repair is sensibly combined with RUNTIME-01, since both edits are local to the handoff boundary.
- The checked records about three recipients do not mean a ready HTTP assembly and a full restoration. Searches in `25.ModelServer/Program.cs`, `50.ProductHost/CapabilityServing/CapabilityServingCompositionRoot.cs`, `tools/DynamicGraphCompositionLiveLocalServer/{Program,DynamicGraphCompositionSessionRegistry,DynamicGraphCompositionSessionPersistence}.cs` did not find `CreateWithLearnedDomainDispatch` or `LearnedPromptDomainRequest`. This is a limited search, not a claim that every host of the repository was fully examined.

## Proposed strengthening of the neighbouring cards

1. In Q11/20 add the preservation of the subject result: human text **and** the recipient's own evidence/addressing metrics, with the server route keys protected; the nearest part includes this together with the already assigned metadata fix.
2. In Q12/74 and Q22/106 add the condition original query = delivered TaskInput and the reading of owner/state from the recipient's actual receipt; do not restore the address from the selector's external text or from arbitrary metadata.
3. To the common card 03 add a short rule: for a transfer through a wrapper, name in advance the 1–3 result fields that the next training step needs, and read them on the already assigned familiar request. Do not create a separate coverage programme and do not compare the model state bitwise.
4. For the Wiki item explicitly name which gate and which **instance/loaded state** is part of the training composition; do not declare a side-probe of a new empty unit a check of the training route.

## Recommended nearest small execution commit

`LearnedPromptDomainDispatchFlow`: protect five server metadata fields and keep the recipient's own result data. Completion: one conflicting metadata key without training plus the existing Wiki/translation readings with a check of the kept fields. After that move on to the next card/the unfinished training part of Q11, without extending the ML suite.

This is an execution recommendation. The product code was not changed in this check.
