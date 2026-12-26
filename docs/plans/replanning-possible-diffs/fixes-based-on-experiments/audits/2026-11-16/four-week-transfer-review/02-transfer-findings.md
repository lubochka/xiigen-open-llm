# M2. What was transferred and where the trained logic does not yet reach the result

## Update before the publication of the cards

After the original slice `f2080334eb635` appeared: the restriction of the recipient type of Q11 is removed, the real translator is connected and accepted. A [separate reconciliation of the fresh delta](06-latest-source-update.md) keeps its exact scope. **The next step is metadata and Wiki**, as in the [updated plan](03-repair-plan.md#q11-plan). The analysis at `23a29f0e6162` is kept below; its item about the unconnected translator no longer assigns this work again.

## Result and limit of the audit

The main remainders lie at the boundaries of the ordinary call: the chosen recipient is limited to one type, the output correction does not yet continue the original restored model, the history of the old target hinders the accumulation of a new paraphrase, and two experimental mechanisms reached the API/diagnostics without a trained working consumer.

The original core `23a29f0e6162d064a37116336be379e2f4be47cb` and planning `20a1e7b9ca427ab137d6c1d0bb5ea72684b6e84c` were checked. [M1](01-history-and-coverage.md) contains the full history of the window: 1 075 commits of core, all 1 046 SHAs of the previous analysis and the 29 later changes with full file lists. Here five subject chains and their saved evidence are traced again. This is a delta to the previous broad audit and an addressed reading of the current code, not a repeated native certification of all 124 works.

New runs of .NET, training and A/B experiments: **0**. The environment has no `dotnet`. The saved TRX were read as results of the former execution; the JSON arithmetic was checked without building a model. The applicable project skills and the actual limits of their reading are recorded in the [skills registry](evidence/skills-reviewed.json).

## Summary for the decision

| Section | Useful result already kept | Confirmed remainder at the original SHA | Next small result |
|---|---|---|---|
| Q11 / card 20: learned topic → recipient | The first real separate orchestration machine is called; its actual answer is returned | The registration rigidly accepts only `ILearningMachine<OrchestrationPlanDomain>`; the next translator has a different type. Task metadata can overwrite the server labels | Protect the labels; then narrowly connect the existing translator |
| Q12 / cards 74, 131: correction of the shown answer | One ledger in the new and in the restored session, an addressed change of the prepared U1, the neighbour kept | runId is not returned to the outside; the test registers the lessons; the writer creates a generic KNN and does not continue the original transformer-backed owner | Full address of the output; then one correction of the original restored recipient |
| Q20 / card 15: route retention | Compatible paraphrases are merged through `Math.Max`; the old result 3/4 → 4/4 is kept | After A→B1 the old A hinders merging B2; the reader may choose the old body of the same FlowRef | A common current revision of the target for writing features and reading the body |
| Work 115 / P120: keeping not/no | An opt-in tokenizer exists; in the experiment the learned transitions went 2 → 4 | An ordinary learner caller of the new API is not presented; E15 uses a different tokenizer | Name the real training call and wire the already ready policy there |
| Work 121 / P123: geometry → critic | DTO, Flow→critic delivery and diagnostics are implemented; the original experiment 2/4 → 4/4 | Neither of the two ordinary service entries fills the geometry; the scaffold verdict is not computed by the trained memory | One common encoder TRAIN/query and the connection of a real KNN critic |
| Queue documents | All 124 work IDs exist and are counted | Q11 in the main row still describes the already created DTO/flow as missing; planning proposes the old Q12→Q22 and an unpublished core | Correct the current rows and links, keep the dated history |

Most of the remainders were honestly noted in the previous cards. This audit confirms them against the current source and shortens the execution to the first unfinished transition. **An additional localised error is the overwriting of server-owned metadata in Q11.** Its consequences are limited to the labels passed on: it is not established that this code leads to the choice of another owner's executor.

<a id="q11"></a>
## 1. Q11: keep the first wiring, continue with the real recipient

In the [typed contracts](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/00.Core/Logical/LearnedPromptDomainContracts.cs) the input is split into the wording of the choice, the actual task and its metadata. [OrchestrationPlanMachine.GeneratePlanAsync](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/42.ProjectWikiDomain/OrchestrationPlanMachine.cs) forms the handoff in the already existing learned branch. The [server catalog](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/15.OrchestratorModel/Logical/LearnedDomainTargetCatalog.cs) resolves the FlowRef into a binding; the [consumer](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs) checks the handoff and calls `GetOrchestratorAsync → RunAsync` of the separate machine. The result contains its `FinalHumanResult`.

In the saved `artifacts/fbe/FIX-E2E/attempt-0001/tests/run-05-clean-final.trx` there is 2/2, in `run-06-family.trx` 183/183. These are the former results of the first wiring. The [acceptance](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/artifacts/fbe/FIX-E2E/attempt-0001/%D0%BF%D1%80%D0%B8%D1%91%D0%BC%D0%BA%D0%B0-%D0%B0%D1%80%D1%85%D0%B8%D1%82%D0%B5%D0%BA%D1%82%D0%BE%D1%80%D0%B0.md) limits the result to a familiar task of the first topic. Creating the DTO, the catalog and the flow again from the old row of Q11 would be extra work.

The next boundary is visible right in the contract: `LearnedDomainRecipientRegistration.Recipient` has the type `ILearningMachine<OrchestrationPlanDomain>`. The real [TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/27.TranslationDomain/TranslationMachine.cs) implements `ILearningMachine<TranslationDomain>`, already provides `ILogicalOrchestrator` and reads `source_language`, `target_language`, `topic_domain`. What is needed is a narrow adapter of the existing orchestrator at the composition site, a second binding and the delivery of the actual text. Rewriting the translator or declaring it a different domain is not required.

In the same consumer the server FlowRef, binding, domain, pair and checkpoint are first written into `recipientMetadata`, then a loop over `TaskMetadata` unconditionally writes into the same keys. The minimal correction is to reserve these keys or to write the server fields last. One conflicting key checks exactly this boundary; no training is needed for it.

Wiki, HTTP and the restoration of the full composition remain the next separate parts of Q11. For Wiki the current admission checks of [ProjectWikiTrainingOrchestrator](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs) must be kept. The `RunRoutedAsync` proposed by the historical text does not exist at this SHA. The identifier `machine id + version` also does not guarantee that two saved memories with the same version are told apart; the first acceptance already admits this limitation. These parts do not cancel the first call already performed.

<a id="q12"></a>
## 2. Q12: the ledger is connected, the original restored model is not continued yet

[TeachingSessionBuilder](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/15.OrchestratorModel/Logical/TeachingSessionBuilder.cs) creates the correction application and passes one ledger both to the restoration and to `DefaultLogicalCapabilityTrainer`. This is the implemented benefit of `9df7d6da5bd1`.

For an ordinary output the [trainer](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs) records the real `request.RunId`, the deliveryId, the chosen unit, the question and the shown answer. The deliveryId is returned in metrics. But [LogicalAssistantRunResult](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs) does not return the runId created inside, while `ConfirmShownAnswerAsync` requires both identifiers. Therefore the first repair is to output the full server-owned address of the ordinary answer.

The next remainder is in [KnnAnsweredDeliveryCorrectionApplication](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs):

- the lesson store expects a manual `RegisterOwner`;
- `RetrainOwner` returns strictly `KnnLogicalUnit<string,TOutput>`;
- `TrainCorrectedOwner` receives `selectedUnit` but does not use it when building the new state.

In the [restored test](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs), after the restoration the domain label of the original unit is taken, then generic U1/U2 are trained and registered anew. The saved 110/110 prove that the ledger works in the restored flow with this harness. They do not prove the continuation of the original `TransformerEmbeddingKnnLogicalUnit`. The [recorded observation](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/artifacts/fbe/Q12-ADDRESSED-DELIVERY/attempt-0005/%D0%BD%D0%B0%D0%B1%D0%BB%D1%8E%D0%B4%D0%B5%D0%BD%D0%B8%D0%B5-%D0%B4%D0%B2%D1%83%D1%85-%D0%B2%D1%8B%D0%B4%D0%B0%D1%87.md) already honestly names this limit.

The continuation needs the chosen owner's own materials and its existing model/tokenizer, answer policy and catalog. [TeachingRegistryPersistence.Capture](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/18.CapabilityTraining/TeachingRegistryPersistence.cs) requires the exact transformer-backed type and explicitly refuses a non-empty catalog. A simple registration of lessons with the generic retrain kept does not complete this transfer. A separate transfer of the catalog should be done through the real save/load; removing the protective refusal does not by itself replace it.

The original P111 remains the ground for addressing: 1/2 → 2/2 right owners, updates of other owners 1 → 0. This is a useful result without a claim of growth in general accuracy or of a memory saving.

<a id="q20"></a>
## 3. Q20: the old target hinders the new revision of the lesson

[PromptFlowGroundingModel.Train](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/42.ProjectWikiDomain/PromptFlowGroundingModel.cs) collects **all** former pairs of the same FlowRef and checks the compatibility of the new pair with the whole history. Therefore after the correction A→B1 the old body A keeps forbidding the merging of the features of B2 with B1. The implemented `Math.Max` works for compatible paraphrases; the error concerns a change of target.

The reader `FindLearnedPair` is limited by the FlowRef but not by the current revision of its target. In [OrchestrationKnnStore](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/42.ProjectWikiDomain/OrchestrationKnnStore.cs) the old pair remains a candidate. So the feature dictionary and the body choice have to be corrected consistently. The current revision must not be determined by the lexicographic maximum of PairId: the current export sorts by ID, and the ID is not the order of arrival.

There is also the boundary of a direct component call: `Add` silently ignores a repeated PairId, while `PromptFlowGroundingModel.Train` continues updating the weights. With changed content under the same ID the pair memory and the weights may diverge. **The ordinary `OrchestrationPlanMachine.TrainOrchestrationBatchAsync` already skips known `_trainedPairIds` before this call**; the current batch is protected. When the component is changed, this deduplication should be kept and the action on the pair and on the weights made consistent inside the changed boundary. This is static prevention, not a newly observed defect of the ordinary batch.

The minimal scenario already exists in [card 15](../../../15-prompt-flow-retention.md#q20-current-boundary): the ready state after the correction plus one new compatible paraphrase. If there is no ready state, the four single-element records named there. Read B1 before/after, B2 after and the saved competing route. In the arithmetic check of max add a really shared token: the former two prompts did not overlap, therefore the sum and the maximum did not differ on them. The point is a gap in the operation's test, not a proven defect of `Math.Max`.

<a id="p120"></a>
## 4. P120: the opt-in API exists, its working consumer is not established yet

In [AstTokenizer](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/12.SemanticCompiler/Compression/AstTokenizer.cs) `TokenizeForPolaritySensitiveTraining` already exists; the ordinary `TokenizeNormalized` keeps the former policy. The [direct tests](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/Tests/ExperimentFixes/StopwordPolarityExceptionTests.cs) call the new helper. The mere presence of the API does not show that the real training receives the kept not/no.

The original [P12001 host](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/experiments-v2/RP01-MICRO/P12001/Program.cs) uses the tokenizer of project 35 and the real `BigramModelV2` of project 12. The current [E15](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs) also calls the pipeline of project 35. Therefore the new policy must not be considered connected to E15 because of a change of the helper with the same name in project 12. In the current transfer an ordinary product caller of the new method is not presented. The executor must name the real entry of the preparation of the training sequence; if the chosen composition does not have it, this is a specific missing wiring, not a reason to change any tokenizer because its name matches.

The [recount of the saved data](evidence/p120-saved-review.json) confirms:

| Indicator | A | B | Admissible conclusion |
|---|---:|---:|---|
| Answer from a learned transition | 2/4 | 4/4 | Keeping the negations gave two needed transitions |
| Literal gold | 2/4 | 3/4 | One row contains `item`, while the stream and the answer have `items` |
| Match with the stream | 2/4 | 4/4 | A measurement of the transition, not full language accuracy |
| Vocabulary / sequence length | 6 / 9 | 8 / 11 | Different tasks for each arm's own perplexity |
| Perplexity | 3.8459 | 4.7792 | +24.27% must not be called a regression of one common metric |

The counter included 18 direct Predict calls. `BigramModelV2.Evaluate` calls Predict on another 8+10 positions, so the physical total by code and saved lengths is **36 with the old cap of 20**. This is a derived recount, not new telemetry. The expense error does not erase the observed benefit; the historical cap and raw data are not rewritten. To complete the transfer, the connection and a small reading of the real learner are enough, without a new study of perplexity.

<a id="p123"></a>
## 5. P123: the geometry diagnostics have not yet become a trained critic

[DesignConversionRoutingFlow](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/44.DesignConversionDomain/DesignConversionRoutingFlow.cs) passes SceneGeometry, and in [DesignConversionTrainedUnits](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/44.DesignConversionDomain/DesignConversionTrainedUnits.cs) the geometry adds evidence and warnings. `BuildVerdictFromInputEvidence` still aggregates the former QA verdicts: the minimum score, the common passed and the ready defects. Its warning explicitly names an untrained scaffold.

Both ordinary calls of [DesignConversionInternalService](https://github.com/lubochka/llm_mvp_core/blob/23a29f0e6162d064a37116336be379e2f4be47cb/44.DesignConversionDomain/DesignConversionInternalService.cs), `EvaluateAsync` and `ApplyDpoPolicyRuntimePairAsync`, build the runtime input without SceneGeometry. Therefore the accepted DTO/diagnostic wiring should be kept, and then the data and the trained consumer connected.

The original P123 used relative dx/dy, size ratios and the depth difference. The current DTO does not express this set fully. A common encoder for lessons and requests is needed, without substituting coordinates and without training on a ready verdict. On the four saved exam scenes A=2/4, B=4/4; two errors were corrected, two right scenes were kept. This is a sufficient positive ground for a small connection. A conclusion about new scene families will need separate work, but it is not a condition for restoring the already proven logic.

<a id="measurements"></a>
## 6. Accuracy of the experiments: useful effect and scope of measurement

The [independent reconciliation of the primary results](04-primary-results-review.md) keeps the original results of P111, P123, P57, P97, MKSC and R11. The main distinctions for the executor:

- P57: both meters scored the 48 real outputs identically; the trained state gave 19/24 for both. Two synthetic controls corrected a false refusal of the meter, not the accuracy of the model.
- P97: the actual sink improved 5/10 → 10/10, with an exact reading of the learned order of 10/10 in both arms on two different task classes. This is a useful correction of the result's destination; equality with a simple rule does not cancel it.
- P111: addressing and the absence of a change to another owner are confirmed; a general quality gain was not measured.
- R11: the published current measurement 761 776 → 599 824 bytes means a 21.26% saving. The historical 71.14% is not a requirement for the new composition.
- P120: the wrong gold, the incomparable perplexity and the undercounted calls are reflected in the summary. The already proven transitions remain the ground of the transfer.

In the last 29 changes several tests that required keeping the student's old error, the NaN comparison of Q40, part of the wrong final criteria and the creation of a negative translation example with coinciding chosen/rejected are already corrected. These defects are not assigned again. When repairing neighbouring cards an independent meaning criterion is needed: an improved answer must pass if the checked mechanism is kept.

## Next step

The [plan of small corrections](03-repair-plan.md) splits the work into specific changes, ordinary callers and minimal readings. M3 updates the existing cards and the planning entry. This audit adds no new rows to the 124 works; the statuses of native implementation are not raised on the basis of a documentary edit.
