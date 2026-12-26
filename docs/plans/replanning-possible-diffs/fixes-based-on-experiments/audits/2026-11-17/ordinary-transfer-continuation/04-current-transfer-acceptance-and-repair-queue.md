# M4. Current execution of transfers and small corrections

Date: 17 November 2026, Asia/Jerusalem. Core sources: `7cdc8a730b756f3db6abfbdfb8778e6ae6e91524`; planning: `5ca6e3a67dc2e5a30a4acd49664c3b41d383c58c`. History window: **6 October — 17 November 2026**. This is a continuation of the published audit; it replaces the outdated assignment of Q11/C1 in the [previous M1](01-findings-and-minimal-repair-plan.md), keeping the other addressed decisions and proven effects.

## 1. Result

**Algorithmic parts must not be reassigned only because the ordinary product entry is not connected yet.** The last commit `7cdc8a7` completed the internal passing of the Wiki routing decision in the string entry of the assistant. The next work is to load the ready model on the product side and fill the existing dependency in the real composition. A separate work, C2, is to bring up the learned-domain composition from the real `Program`.

For the other selected transfers, concrete unfinished parts remain: concept parser/reader, the Bigram choice, the geometric memory in the machine Flow, the continuation of the original owner and the current revision of the target. They do not require a repeated proof of the primary experiments.

**New perspective of the check:** trace how the proven behaviour becomes available to an ordinary request: who creates and loads the memory; which constructor/factory actually receives it; whether the Flow is replaced; when the service captures the instance; which result and which TaskInput belong to the actual recipient. A successful unit test with manual injection proves its own chain, but by itself does not execute the missing product call site.

## 2. History and honest scope

The previous M0/M1/M2 are published; M2 core is `0027a452a57749bf0b99f240bb768bcdf9488d66`, planning is `5ca6e3a67dc2e5a30a4acd49664c3b41d383c58c`. The missing M2 receipt was restored in [02](02-card-changes-and-publication.md). The current M3 was published in `d154ebeea34b60099410b82ddd93a99b75f67f62`.

Up to the source pin of this pass, **1 281 unique history changes** in the six-week window are counted: the former inventory 1 251 + 32 late ones + 4 after d990 − 6 that fell out of the window. This is **an inventory of commits, not an independent deep reading of 1 281 diffs**. The four last commits include three documentary publications and one product slice. In this delta exactly two C# files changed: the assistant and the Wiki tests. Former conclusions on other transfers were reconciled in a targeted way, not declared executed anew.

[Slice/full arithmetic](03-current-source-and-history.md) · [Receipt of the sources](evidence/current-transfer-review.json) · [Previous completed parts](../../2026-11-16/six-week-transfer-continuation/22-completed-transfers-and-next-consumers.md).

## 3. Q11/C1: the delivery code is accepted; filling the dependency is the next step

<a id="q11-c1"></a>

### What already works

`LogicalOrchestratorAssistant.RunAsync(string, ...)` in the Wiki training scenario calls the real `ProjectWikiRequestRoutingUnit` with the source `userRequest`. It saves exactly `admission.Value.Output` under the former `RetainedRoutingDecisionMetadataKey` and passes the request to the adapter. The adapter goes into `RunRoutedAsync`; the semantic decision is not built again by the static router.

Calling the concrete class `ProjectWikiOrdinaryTrainingCaller` is no longer a required edit: its equivalent logic is already delivered into the ordinary method. The snapshot does not have to be duplicated in each request: the real routing unit itself holds `_model` and uses it when the input snapshot is absent.

[Assistant:696–772](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L696-L772) · [Model owner:660–688](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L660-L688) · [Adapter:58–91](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/42.ProjectWikiDomain/ProjectWikiTrainingFlowAdapter.cs#L58-L91).

### What must be transferred into the product

The dependency `projectWikiRequestRoutingUnit` is filled only through an internal overload; the current public factories do not pass it. The new test assembles the unit from a fixture by itself and injects it by itself. Therefore the **internal wiring** is finished, but not the **server loading/assembly**. `CreateWithLearnedDomainDispatch` serves another composition, the serving one; there is no requirement to turn it automatically into a training entry.

[Factories:162–221](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L162-L221) · [Serving factory:593–614](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L593-L614) · [Manual injection in the test:1999–2008](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/Tests/ProjectWikiDomainTests.cs#L1999-L2008).

**Minimal edit.** In the existing training composition, name the actual owner of the saved routing model, load it with its native API, build the real unit and pass it to the existing builder. A concrete product call of the factory and the ordinary method that it uses are needed. An additional factory called only by a test will leave the same gap. Do not extend the public `CreateDefault` with an ad hoc nullable argument that bypasses the accepted surface contract. A new named composition entry is admissible only if the selected ordinary caller uses it.

**Sufficient check.** Through this composition, repeat one already existing request `train system boundary mapper using project evidence` from the former deferred snapshot. Observe `route_decision_source=retained_request_routing_decision`, the saved `GateEvidence.EvaluationId`, the deferred outcome and **0 training rows**. New lessons and a full campaign of 95 cases are not needed.

**Boundary of meaning.** This line selects the training operation. The trainer receives `artifactRoot/batchId/serverBaseUrl`, not an arbitrary new chosen/rejected from `userRequest`. The deferred case confirms admission/refusal before training, not a positive result of Wiki training. [DispatchTrainingByDecisionAsync](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs#L419-L485).

## 4. Q11/C2 and the accompanying test contract

<a id="q11-c2"></a>

`Program.Main` prepares the generated-specific replay composition before the host; `CreateHostCore` unconditionally requires the capability configuration and the teaching registry. Therefore a mapper for learned-domain cannot be considered sufficient: startup will require the state of another composition before that.

**The small decision is already chosen by the former plan:** a server-owned profile at the entry of `Program`, before the generated-specific preparation. The default generated-capability endpoint keeps its contract. The learned-domain branch loads the native selector/catalog/three real recipients, builds the ready `CreateWithLearnedDomainDispatch` and calls the typed `RunAsync(LearnedPromptDomainRequest, ct)`. The name `--serving-profile learned-domain` is a proposal, not an existing command. Serving does not train; a native load error does not select another profile. The request does not set checkpoint, binding or ScenarioId.

**Acceptance:** one familiar HTTP request after the real startup from the ready state. In the same response the actual recipient, the delivered TaskInput and its own verdict are observed; there are no additional model calls for the sake of metrics. The ready shared state is reused. If it really does not exist, only the former minimal preparation, once per composition, is admissible.

[Program:24–54](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/50.ProductHost/Program.cs#L24-L54) · [Host:89–142](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/50.ProductHost/Program.cs#L89-L142) · [Generated state resolver](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/50.ProductHost/CapabilityServing/CapabilityServingHostConfiguration.cs#L18-L70).

**One known test conflict.** `LogicalOrchestratorAssistant_FactorySelectedTargetSurfaceIsExact` expects seven private constructor types; now there are nine: the accepted learned dispatch and Wiki routing unit. This is a source/test incompatibility, already noted by the product report and partly arising before `7cdc`; we do not call it a new runtime failure. Update only the private expectation, keep the public surface assertions and run this one test after building the affected projects. The old PASS from `DynamicGraphL4TopologyConsumerTests` is a different test; it does not check this expectation.

[Test:534–565](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/Tests/DynamicGraphFactorySelectedTargetExecutionCompositionTests.cs#L534-L565) · [Actual ctor:106–119](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs#L106-L119).

## 5. Other transfers: the address of the edit and a sufficient small result

<a id="repair-queue"></a>

The order **does not change**: [executor-next](../../../01-registry.md#executor-next). All 124 work items are approved; below, parts of the execution are clarified, and no new list of approvals is created.

| Work | Transfer error / required part | Minimal result |
|---|---|---|
| Q60, card 11 | `TryParseIssue` assigns src/ctx by enum order; the reader ignores ctx and searches for a substring. Correct the named roles and the reading of both concepts with the already ready whole-word helper | **1 real FAIL lesson / 3 readings**: src without ctx, src+ctx, substring-only. Reconcile the roles in the state; canonical keys bypass signature/marker so that they do not hide the branch |
| 115 / P120 | The opt-in tokenizer is ready. The common `NgramPredictor` selects unigram on a small stream. One ordinary compiler owner must hold the common vocabulary, the file-local support and a direct `BigramModelV2` | **4 former files / at most 1 fit / 3 readings**: not→empty, no→items, save→file. Do not top up the data to threshold 3; the APIs in the plan are proposed for now |
| 121 / P123 | The DTO/Flow diagnostics are ready. A machine snapshot can create another Flow; the service captures the orchestrator at creation. Deliver the geometry and the trained critic into the actually selected machine composition | **4 former lessons / 1 fit / 2 service readings** e1/e3→Block/Pass. The service after the memory is installed. Ready machine in memory; a geometry checkpoint is not claimed by this |
| Q12, card 74 | The ledger train/restore is already connected. Continue the original owner of its own type and corpus; a generic KNN does not replace the restored transformer | **1 correction + the saved neighbour**, from the ready state. RunId/handle next to deliveryId; reload only if the persistence changes |
| Q20, card 15 | `Math.Max` for compatible paraphrases is accepted. The old A still interferes with B2 and can be selected by the reader. One active revision must govern the writer and the issued body | The former **A→B1→B2**, one B2 from a ready start; keep the concurrent route. PairId does not serve as the clock of the revision |
| Q01, former owner | The accepted CAS/cancel/store are kept. A separate work is the consistency of the opt-in cache after a mutation and a refused Save | Only the existing addressed cache scenario; do not repeat 29/29 as a condition of another transfer |
| Q22, card 106 | The owner check of the confirmation already exists. Take the line being corrected and the address of the change from the receipt of the original output, not from a text-match heuristic | The existing small check of its own output and of the address is kept; real echo answers must not be rejected only for being equal to the source |

Q60 is confirmed by the current source [reader:1442–1452](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/27.TranslationDomain/TranslationTrainedUnits.cs#L1442-L1452), [parser:1685–1718](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/27.TranslationDomain/TranslationTrainedUnits.cs#L1685-L1718). The other addresses and former results: [P120/P123](01-findings-and-minimal-repair-plan.md), [Q12](../../../74-knn-domain-constructor-transfer.md#audit-20261116-next), [Q20](../../../15-prompt-flow-retention.md#q20-current-boundary), [Q01](../../../codex-146-post128-addressed-repair-plan-2026-11-03.md#q01-cache-continuation), [Q22](../../../106-feedback-and-transition-memory-plan-2026-10-30.md). They are not presented as new findings of the current commit.

Q63 (learned taxonomy 15→17) and Q04 (SFT) remain separate works. The static Wiki targets are already accepted. Their technical conditions are neither cancelled nor extended in this pass.

## 6. Accuracy of the experiments and saved runs

| Source | What the saved data prove | Limitation |
|---|---|---|
| P120 `metrics.json` + Program + product Evaluate | Useful file-local transitions **2→4**; not/no preserved. Literal accuracy **2/4→3/4**; the historical gold item differs from the actual items | PPL on different vocabulary6/8 and streams9/11 is not a comparison of one unchanged task. A counts JSON by itself is not a qualified native checkpoint |
| P120 cost | Raw reports **18** direct Predict calls. `Evaluate` additionally calls Predict over 8 and 10 positions: **36 with cap20** | The accounting error was already found by the former audit; we do not rewrite raw. We do not assign a new A/B or budget proof |
| P123 attempt2 | A **2/4**, B **4/4**; inverted labels C **0/4** relative to the source gold. One S0 in A/B, SC only in control C | e1–e4 keep the relative features of the training scenes; this is proof that the geometry is delivered to the memory, not a generalization to new layouts |
| Wiki caller d990 | Historical targeted **2/2 are part of 94/94** of the class | This is not 96 independent cases and not a startup connection |
| Assistant 7cdc | Saved final raw logs: **1+2+1=4** checks on the last source | The old 95/39/16 refer to an earlier source before exception handling. The four cases do not include the exact-private-constructor test |
| Early numerical fixes | The mechanics of the parameter update were restored | Historical task answers **0/24→0/24** did not become a proven growth of quality |

The primary files were reread without running the experiments: [P120 metrics](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/experiments-v2/RP01-MICRO/P12001/results/attempt-0001/metrics.json), [Program:500–537](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/experiments-v2/RP01-MICRO/P12001/Program.cs#L500-L537), [Evaluate:167–188](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/12.SemanticCompiler/Prediction/NgramPredictor.cs#L167-L188), [P123 arms](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/experiments-v2/RP01-MICRO/P12301/results/attempt-0002/07-arm-summaries.json), [P123 scene construction](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/experiments-v2/RP01-MICRO/P12301/Program.cs#L300-L333).

Assistant: [s11](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/artifacts/ordinary-wiki-assistant-retained-decision/review-independent/s11-newcase.log), [s12](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/artifacts/ordinary-wiki-assistant-retained-decision/review-independent/s12-accepted-two.log), [s13](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/artifacts/ordinary-wiki-assistant-retained-decision/review-independent/s13-surface-lock.log), [limits of the slice itself](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/artifacts/ordinary-wiki-assistant-retained-decision/15-itog-slaisa.md).

## 7. DPO: the exact material is traced; the unconfirmed defect is withdrawn

An additional hypothesis was checked: could `BuildTrainingRecord` receive another chosen/rejected from an artifact and assign to it the provenance of a seed row. **For the ordinary runner the defect is not confirmed.** Before the handoff, `ValidateTrainingDataArtifactMatchesCorpus` links each pair to the canonical seed projection by ID; `SameTrainReadyPair` compares exactly the Prompt, ASide/Input, Chosen, Rejected and the other fields. A mismatch returns `TRAINING_DATA_ARTIFACT_CONTENT_MISMATCH` before admission/training.

The public builder itself accepts **already checked** material and does not perform this independent check. Its replacement unit test pins trust in the caller, not a proven provenance of an arbitrary replaced text. A new product caller that bypasses the validator is not established here. **No code changes, no new tests and no training are assigned because of this suspicion.**

[Order of the production runner:654–685](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs#L654-L685) · [Link of the row:3720–3756](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs#L3720-L3756) · [Exact comparison:3895–3915](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs#L3895-L3915) · [Boundary of the builder test](https://github.com/lubochka/llm_mvp_core/blob/7cdc8a730b756f3db6abfbdfb8778e6ae6e91524/Tests/TranslationHandoffPerSideAuthorshipTests.cs#L40-L82).

The current project strategy applies: an admitted external open Chinese teacher writes both final sides, a separate CODEX judge evaluates the unchanged pair; the provenance of the material, the actual optimizer recipient and the usefulness of training are different claims. The legacy self-authored seed path is not presented as an execution of the external teacher loop. The correction of 14 October explicitly limited the old July `TP1_LOCAL_EVAL_ONLY/G_DPO_FINAL/DPO_LAST`; they have not been turned into a new general ban. The real admissions are kept. There were no external teacher/judge calls and no new evaluation of rights in this audit.

[Current requirements](https://github.com/lubochka/xiigen-planning/blob/5ca6e3a67dc2e5a30a4acd49664c3b41d383c58c/llm%20mvp/design%20to%20code%20session/replanning/AGENTS.md#L29-L31) · [Correction of the legal plan](https://github.com/lubochka/xiigen-planning/blob/5ca6e3a67dc2e5a30a4acd49664c3b41d383c58c/llm%20mvp/dpo%20legal%20build/active-codex-execution-plan-08-legal-teacher-gate.md#L1-L3).

## 8. How to strengthen the cards without increasing the scope of the check

In the active task of each affected card, **the memory, its product owner, the selected reader and the ordinary call site** must be named concretely. For the current Q11/115/121, the moment when the composition is created is additionally important. It is enough to correct these lines in the existing card; a new manifest or a general test campaign is not required.

- **Q11:** withdraw the completed internal passing; name the real loader/caller. Do not raise the four saved cases to a full suite.
- **115:** name the direct Bigram; a successful Train of the facade without selecting this memory does not complete the transfer.
- **121:** name the snapshot factory and the service after fit; a passed DTO or changed diagnostic evidence does not replace the decision of the critic.
- **74/106:** the source TaskInput, the output and the actual owner define the correction. A new wrapper must not reselect a convenient owner.
- **15:** check both the admission of a new lesson and the answer body of the current revision on the same small readings.

An example of sufficient execution: the former deferred Wiki case, through the real composition, gets the former EvaluationId and refuses before the trainer. An example of a false completion: the test injected the unit directly, while the ordinary product continues to create the assistant with an empty dependency.

## 9. Publication and the limit of what was executed

This M4 saves the findings and the minimal queue in a separate commit. The next stage changes the active cards and planning, then records the independent review and the readback of the publication.

This audit has **0 new native runs, 0 new training, 0 external model calls and 0 product corrections**. The environment has no `dotnet`/`pwsh`; what was performed is the reading of sources, the analysis of former results, an arithmetic reconciliation and an independent addressed review. Checks of future product changes are listed as tasks, not as a PASS that happened. The build of the affected project and one assigned distinguishing scenario are performed at implementation; after a successful small step, commit/push and the next card.
