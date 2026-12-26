# Current small transfers after Q60, Q11/A and S1

Date: 16 November 2026. Checked product slice: `2636cbf7d100bad9f03274454c85ad93cc861585`. Continuation of the former six-week audit; [facts and primary results](22-completed-transfers-and-next-consumers.md). There are no new work IDs and no repeated scientific experiments.

## Keep what is done and move on

| Finished part | Code and saved execution | What not to assign any more |
|---|---|---|
| Q60 source-marker | `b2010765f28b`: the ready whole-word matcher inside Any; final 3/3 | A repeat of the marker edit, of its three pairs and of a new proof of P56/N60 |
| Q11/A | `4575e48709dc`: the real gate policy and absent/valid/invalid; final 2/2 | A repeat of A and of the two negative checks |
| S1 / NEW-16.04 | `2636cbf7d100`: accumulated HasStructuredTraining; final 1/1 | A repeat of the flag edit and of the one-lesson scenario |

The three recipients of Q11, the server metadata, the recipients' own metrics/evidence and the shared restore/confidence already exist. The saved final 1/1 and 12/12 of the previous stage are not reopened. The Q01 CAS/candidate store, Q22, the static Wiki targets and the early numerical fixes are kept. The former result 0/24 of the early gradient fixes is not called a growth of quality.

<a id="next-step"></a>
## The nearest transfer: the concept branch of card 11

In `27.TranslationDomain/TranslationTrainedUnits.cs`, `QualityVerifierUnit`:

1. `TryParseIssue` extracts the named roles after `for concept` / `in context`; the enum order does not define the roles.
2. `Verify` applies `(src, ctx)` when both concepts are present.
3. The same branch asks the ready `ContainsRequiredTermAsWholeWords`; a substring is still left there. The Signature/marker transfers are not repeated, the `Any` of alternatives is kept.

**Sufficient check:** one real FAIL lesson through `TrainOnExample`; reconcile Src/Ctx in the state, taking the reversed enum order. Two former reads without the required word: src without ctx passes, src with ctx is rejected. One more read of the same state contains the required letters only inside a longer word and is also rejected with src+ctx. **One lesson / three reads, without a new fit.** The canonical keys differ from the key of the lesson and do not coincide with the marker/signature branch; one new PairId does not isolate the reader. The two context reads are not replaced with substring candidates.

The existing concept checkpoint fixture with `Pass=true` does not create a rule: correct its original lesson in a targeted way, without a new roundtrip suite. The former ordinary read keeps its scope. Stop when the roles and all three conditions work in this minimal scenario, then the next card. [The exact order](../../../11-translation-verifier-admission.md#concept-rule-continuation).

If Q11 is already assigned to an executor, that executor continues C inside Q11; the executor's work is not interrupted for the sake of reordering the registry.

<a id="q11"></a>
## Q11/C: connect the ready decision to two ordinary entries

### C1. Training caller → real decision → ready adapter

**Now:** `LogicalOrchestratorAssistant.PrepareRunRequest` writes static pre-route diagnostics. `ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey` is supported, but the ordinary caller does not create it. `RunRoutedAsync` and gate A are already corrected.

**Minimal transfer:** in the ordinary training composition `15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs` / `42.ProjectWikiDomain/ProjectWikiTrainingFlowAdapter.cs`, call `ProjectWikiRequestRoutingUnit.ExecuteAsync` with the server-loaded `ProjectWikiRequestRoutingTrainableModel`. Pass the decision from the result of this unit under the existing retained key without repeated routing or rebuilding GateEvidence. Keep the current A thresholds, the deferred reason, root/registry/continuation. Do not put the training producer into a serving-only host.

**Check:** move the existing deferred case to this caller; observe the decision of the real unit and the former refusal before the trainer. **New lessons: 0.** Do not substitute a positive admission and do not repeat A.

**Stop:** the ordinary caller keeps the real decision; the absence of an accepted Wiki snapshot stays an honest refusal. Positive Wiki training goes only through its real existing gate.

### C2. An ordinary learned answer from a ready state

**The exact current path:** `50.ProductHost/Program.cs` → `CapabilityServingAspNetEndpointMapper` (`/api/v1/capabilities/execute`) → `CapabilityServingCompositionRoot` → `TeachingSessionBuilder.OpenReadOnlyServing` → `session.Assistant.RunAsync(string, scenarioId, ...)`. The entry accepts an explicit ScenarioId; the boundary is limited to persisted generated capabilities and no-training. This path must not be renamed into learned-topic dispatch or extended with training effects.

**Proposed places of the minimal connection (files that do not exist yet):** `50.ProductHost/LearnedDomainServing/LearnedDomainServingCompositionRoot.cs` and `50.ProductHost/LearnedDomainServing/LearnedDomainAspNetEndpointMapper.cs`, registration in the existing `Program.cs`. This is a thin additional answer entry; the generated-capability composition, its schema and `/execute` stay under their own contract. The new server composition receives trusted references to the existing selector/recipient checkpoints, loads them with their native APIs from the already checked preparation B, takes the ready `LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection` and calls the existing `LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch`. The payload is the existing `LearnedPromptDomainRequest` (UserPrompt and TaskInput); the caller does not pass ScenarioId, checkpoint, target or a ready admission decision. The mapper calls the already existing typed `RunAsync`.

The host has no new learner, no topic choice by words, no second selector memory, no new model format and no copy of domain logic. The server-owned configuration is responsible only for choosing the admitted files and binding them. The missing `25.ModelServer/Http/LearnedPromptDomainEndpoint.cs` is not counted as a ready API.

**Minimal observation:** one familiar request through the real new learned entry after loading. The recipient answers from its native state. Keep `FlowResult` of the same call and compare `RecipientVerdictMetricKey` in the already existing read; do not requalify confidence/19 metrics. **Additional requests for the sake of the verdict: 0.** The training refusal of C1 is a separate boundary; one HTTP answer does not replace it.

**State:** reuse one common selector and the three real recipients from B. If there is no compatible fixture, only the former minimal selector preparation: three former lessons / three calls of one lesson each. Do not repeat it for C1/C2, for each topic or for each layer. Keep all former trusted checks of the loaded state/catalog/recipient binding; do not accept a client path instead of the server-owned owner.

**Stop:** the restored ordinary learned entry chooses the recipient and delivers a familiar answer with its fields; C1 keeps deferred before the trainer. This is delivery of a saved capability, not generalization, not execution of the plan text and not a full product-ready status.

### B. The saved acceptance stays accepted in its area

`SharedComposition_ThreeTopicsAnswerThroughOneMemoryAndSurviveRestore`: the accepted one-selector/three-recipient loads and confidence. The test helper is not equal to the ordinary server composition, but a repeat of its fit does not follow from this. The same-call verdict is included in C2 without a new series of checks.

## Known later remainders

| Owner | Small edit | Sufficient observation |
|---|---|---|
| Q01 / R128-01, opt-in cache | Evict the entry before a mutation; return it after a successful Save | One small batch, one refused write, a repeated entry; do not reopen CAS |
| Q12 / 74 | Continue the original restored owner and its trained state | One correction and a preserved neighbour; no new generic KNN instead of the owner |
| Q20 / 15 | The active revision of the target for accumulating features and issuing the body | A→B1 and one compatible B2 |
| 115 / P120 | Connect the ready negation policy to the ordinary tokenizer | The former small corpus, two negations and a preserved transition |
| 121 / P123 | Real geometry from the service and the trained critic consumer | A ready state or four former lessons; two familiar opposite scenes |
| [Q63 / FIX-WT / 14](../../../14-wiki-routing-taxonomy.md) | Learned Labels 15→17, the named migration and the correction of the known negative control | Approved work under the WT conditions; do not bypass the real snapshot gate. The static transition is already accepted. Q04/FIX-MC/21 is another owner: SFT continuation and the measured price |

<a id="s1"></a>
## S1 / NEW-16.04: done, only the limit of the proof is left

`2636cbf7d100` corrected the accumulated HasStructuredTraining. The saved familiar read 1.0 is the measurer's access, not a new translation accuracy. Builder `heldOut:true` → machine and a load after exactly this sequence were not run separately; the flag is exported/imported according to the code. These restrictions do not create a new training order or suite. Tatoeba uses `heldOut:false`.

## Check and publication

Documentary stage: an independent reading of the changed requirements, the consistency of the active entries/bodies of the cards, links, the preservation of 124 work IDs and a remote readback. Product executor: a build of the affected project and a corresponding small scenario. A native PASS is not derived from source reasoning or an old TRX.

Accepted experiments are reused; broad coverage, a repeat of PRIMARY, new corpora and bit-for-bit comparisons of weights are not assigned. The audit results are published in small commit/push. After a sufficient distinguishing observation, move on to the next existing task.
