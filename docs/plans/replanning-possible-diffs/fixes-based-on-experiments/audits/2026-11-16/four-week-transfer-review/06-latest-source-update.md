# M3. Late product delta: the translator is already connected

Commit `f2080334eb6351e681747f49d1c1a0656193e714` ("The learned choice of the topic reaches the real translator"), included in the checked remote merge HEAD `df62fa7f3e6ffb8da310b4737eac61aaaf9d84ea`, was checked. The changed sources, the new checks, the provenance and the saved acceptance were read. The original audit at 23a29f0e6162 is kept; the current cards and the plan are updated on the basis of this separate delta. There are no new native runs or training in this check; the publication concerns the documentary changes of M3.

## Verdict: the narrow bridge and the real translator are already connected

**The transfer of the second recipient is accepted and confirmed by the code. The translator/a new bridge must not be assigned again.** The former M2 conclusion about the restriction `ILearningMachine<OrchestrationPlanDomain>` was true for `23a29f0e6162`, but at the new head it is already outdated.

| Boundary | What changed and where it is visible |
|---|---|
| Recipient contract | `00.Core/Logical/LearnedPromptDomainContracts.cs` adds `ILearnedDomainRecipient.GetOrchestratorAsync`. `LearnedDomainRecipientRegistration` now accepts this contract, not a machine of the orchestration domain only. |
| Real machine | `15.OrchestratorModel/Logical/LearnedDomainMachineRecipient.cs:22–57`: the generic adapter is built from `ILearningMachine<TDomain>` and passes the call to its `GetOrchestratorAsync`; it creates no answer or choice of its own. The public interface by itself does not forbid a third-party implementation, but the checked composition uses the real machine. This limitation is also honestly named in the acceptance. |
| Catalog | `LearnedDomainTargetCatalog.cs`: a separate `CreateOrchestrationAndTranslationConnection` contains orchestration and `TOPIC-TRANSLATION → translation / fbe-translation-v1`. The first factory is kept. The choice is still by a ready FlowRef. |
| Entry and execution | `Tests/ExperimentBasedPromptDomainE2ETests.cs:412–537`: the real `TranslationMachine`, the adapter, two registrations, `CreateWithLearnedDomainDispatch`, `RunAsync(LearnedPromptDomainRequest)`. The real TaskInput and source/target language/topic are passed. The answer is compared directly with the actual `FinalHumanResult`; before the comparison non-emptiness and the absence of the bootstrap fallback are checked. |
| Absence of a call to the other machine | The same file `:556–636`: both machines are in the composition; the actual flow is `translation-routing-flow`, the translator's binding, its GetOrchestrator/Run one each, zero orchestration calls. The wrappers at `:1206–1275` really delegate to the real machine. |
| Preparation and reuse | `:886–935` uses the existing translation checkpoint, checking the actual answer; if needed it builds a structural batch, calls `TrainStructuredBatchAsync`, Save and a fresh Load. The provenance names one selector lesson E2E-T1 and two existing train-ready RU_EN rows `product-b001-001/002`, mode ExactPair. This is not a new repeated fit in our audit. |

The familiar answer read: `Hey! I'm new here, what do you do? 😊`. The acceptance is limited to the exact use of the learned translation and to the delivery; quality on new tasks was not measured. The selector of this harness contains one translation lesson; the presence of two catalog rows should not be renamed into a general acceptance of a multi-topic trained memory.

## The saved acceptance

Source: `artifacts/fbe/FIX-E2E/attempt-0002/приёмка-архитектора.md` (the architect's acceptance), verdict **ACCEPTED**. The outcome rows were read independently from the XML, not only the final text:

| File in `attempt-0002/tests` | Total / Passed / Failed | Scope |
|---|---:|---|
| `run-05-clean-final.trx` | 4 / 4 / 0 | Two former cases and two new translation cases. |
| `run-06-assistant-family.trx` | 22 / 22 / 0 | The saved assistant filter. |
| `run-07-translation-machine-family.trx` | 105 / 105 / 0 | The saved translation machine filter. |
| `run-03-mutation-B-domain-tag-check-removed.trx` | 4 / 4 / 0 | The removal of the domain-match check was not detected. In the acceptance this control is explicitly NOT counted. This is a coverage gap of this reconciliation, not a detected breakage of the reconciliation itself. |

The acceptance also names the documentation debt of the interfaces and the recording of old observations by the tests of the first connection. These are limited accompanying remainders, not a reason to run the scientific experiments or all the listed filters again. Saving/fresh loading of the translator are confirmed in the harness; the restoration of the **full composition** remains a separate later work.

## Metadata: our finding stays current

In f208 `LearnedPromptDomainDispatchFlow.cs` the registration type was changed; the order of the metadata was not corrected. The current lines **354–370** first write the server-owned FlowRef/binding/domain/pair/checkpoint, then `TaskMetadata` unconditionally overwrites the same keys. This is still an overwriting of downstream labels; the actual recipient has already been chosen by the catalog before that.

Minimal separate repair: reserve the fields or write them last. One conflicting key and a reading of the actually delivered dictionary; Train is not needed. The separate uncounted domain-tag mutation from the new acceptance is not proof of a correction of this overwrite and must not be mixed with it.

## The next recipient is Wiki; the limit of the plan is plausible

f208 does not change `42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs`. In `RunCoreAsync:185–203` the artifact-root check remains and, when a learningDataRoot is passed, the registry/continuation checks; then `:205` executes `_router.Route(prompt)` again, and `:210+` directs the existing decision into a specific `RunOneBatchAsync` pipeline.

Therefore the next narrow entry must accept the already chosen decision, keep the applicable admission checks with a valid learningDataRoot/assets and call the existing pipeline without a second meaning choice. This is a **proposed change**, not a claim about an existing `RunRoutedAsync`. One familiar actual result plus the existing refusal on non-admission is a sufficient small limit. For a training Wiki entry only its own minimal batch of the chosen pipeline is allowed; prescribing zero Train for any Wiki call is wrong. The ready admitted states and materials are reused. HTTP and the restoration of the ready composition come separately after that.


## Sources and current tasks

[Contract](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/00.Core/Logical/LearnedPromptDomainContracts.cs) · [Adapter](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/15.OrchestratorModel/Logical/LearnedDomainMachineRecipient.cs) · [Catalog](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/15.OrchestratorModel/Logical/LearnedDomainTargetCatalog.cs) · [Dispatch](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs) · [Saved checks](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/Tests/ExperimentBasedPromptDomainE2ETests.cs) · [Acceptance of the second part](https://github.com/lubochka/llm_mvp_core/blob/f2080334eb6351e681747f49d1c1a0656193e714/artifacts/fbe/FIX-E2E/attempt-0002/%D0%BF%D1%80%D0%B8%D1%91%D0%BC%D0%BA%D0%B0-%D0%B0%D1%80%D1%85%D0%B8%D1%82%D0%B5%D0%BA%D1%82%D0%BE%D1%80%D0%B0.md)

[Current plan](03-repair-plan.md#q11-plan) · [Card 20](../../../20-prompt-domain-e2e.md#audit-20261116-next) · [Files of the fresh delta and the preservation of parallel edits](evidence/late-q11-source-update.json).
