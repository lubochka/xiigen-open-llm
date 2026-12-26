# Which checks of transfers are really needed

**Correction about the composition of the reading.** In the first cycle the later sent list of 108 files was missing. The second report kept the technical manifest and reconciled the selected sections with the 16 topics. These records do not prove that every original passed a content check in full on every topic. For a separate submission use the actual paths and lines of its message. [File-by-file log with separate lists of every message](<C:/Users/usr01/Documents/xiigen/llm mvp/audit-full-inventory-log>) · [Former thematic excerpts](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md>).

Slice `b7289c6799f`, 19 October — 15 November 2026. First continue the assigned transfer. If its acceptance requires a wrong answer of the student, remove this expectation and keep the check of the operation itself. In R26 this is already done. In R08 and R10 the mandatory error of T2 is still in force. In R04 the check of the ordinary call admits both addresses of the reader. [Plan and limits of the repair](repair-plan.md).

## History and documents

The four weeks have 252, 285, 234 and 278 commits, 1 049 in total. The nine sent lists contain 35 entries each, 315 occurrences in total. After a byte-by-byte comparison five distinct lists with 175 rows remain, which point to 105 different commits. In 13 of them both product C# files and tests changed, in 3 only product files among these two categories, in 20 only test files, in 69 neither. This is a count by paths. The history of the files named below covers 85 distinct commits of the period. The detailed reconciliation of the algorithm, the result and the check concerns the 16 cases given. The two SHA samples may overlap. [Rows of the sent lists](evidence/eight-pass-attachment-commits.jsonl) · [Files and history of each analysis](evidence/sixteen-transfer-source-reads.json).

During the final reconciliation `e3125f109c1` appeared. On it the log of the period contains 1 050 commits, the last week 279. The changed test of Q40 now explicitly rejects a non-finite coordinate. In the five saved TRX there is one check per variant: success on the NaN substitution before the edit, three failures after the edit (expected side, actual side, finite numeric difference), success after the restoration. This is a separate check of a later commit. [Changed test](../../../../../../Tests/FileActionPreparationLearningTests.cs) · [Five archives](../../../../../../artifacts/fbe/Q40-COORDINATE-FINITENESS/attempt-0001/runs).

In each analysis 50–54 text files were read again to the end, counting the repeated shared documents. Among them are the local and the canonical AGENTS.md, CLAUDE.md, the project skills, the owner's corrected list, the card, the primary results, the sources and all nine lists. Both PNGs were decoded again. The full texts are saved in separate search indexes for each analysis. The specific methods, assertions and observations below are compared in detail. A technical reading of a whole file is not evidence of a content check of each of its lines.

The early version of the task for 4 passes was initially missed. The main sets had the versions for 8 and 16. After reconciling the chat history, both the early file and the documents from the links in the corrected list were reopened for each topic. The first picture matched bad state of worktrees2.png byte for byte, the second matched bad state of worktrees.png. They show August folders. They say nothing about the code of the November acceptance. [Composition and time of the reading](evidence/sixteen-transfer-source-reads.json).

The local library possibleDifs had 1 820 files at the time of the manifest, 1 069 of them Markdown. A full-text search was run over 1 067; two documents about learning sets were excluded. In a separate analysis the whole text of 20 documents was read; for the remaining thematic links the viewed sections are given. In R03 the old advice to add an already existing counter is withdrawn. In P127 the figures of one attempt were moved into another, and a training row was labelled as an exam row. [Map for 16 topics, eight discrepancies and 20 read documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-planning-document-review.md>).

The registry, the decision on doubtful works, the restriction of the common switch-on, the passport and the experiment report answer different questions. In the owner's list R03/B14 points to the removal of an error in the instrument of P50. Row R03/FIX-KR of this audit concerns the router KR01. When carrying a decision from one document into another, reconcile the stable identifier, the call and the date. [Analysis of the planning documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-planning-document-review.md>) · [Primary documents of the experiments](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-transfer-primary-documents.md>) · [Independent reconciliation of R06, R07, R08 and R10](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-transfer-donor-review-16.md>).

## Results by transfer

<a id="case-r01"></a>
### 1. R01. What stayed in memory after an empty batch

How to tell an empty new batch from meaningful retraining?

In KHE, T1 has four usable pairs for five methods. T2 has not a single pair for four methods. In A the repeated Train emptied the memory (4 → 0); in B the call was skipped (4 → 4). After T1 all four answers of the donor had one class, Loop. The facade selects the pairs before the decision about Train. In the regular test two admissible batches give the same TrainingSize = 4, but on a readable input the replacement of the lessons changes Loop to Guard. The four original C# requests get into Generic at the facade.

**A good example.** To keep Loop after a rejected batch and to read Guard after an admissible replacement on the same addressable input. **A bad example.** To count the size 4 as a proof of the replacement of the memory, or four equal Loop as a distinction of classes.

From the history of these files: `c8b0d8a029c`, `73a86de4658`, `71ca436a236`. [Memory check](<C:/Projects/llm_mvp_core/Tests/MethodKnnAdmissionLearningTests.cs:82>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/KHE/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/KHE/results/report.md>). Working path and checks: [SemanticCompilerFacade.cs](<../../../../../../12.SemanticCompiler/SemanticCompilerFacade.cs>) · [MethodKnn.cs](<../../../../../../12.SemanticCompiler/Prediction/MethodKnn.cs>) · [MethodKnnAdmissionLearningTests.cs](<../../../../../../Tests/MethodKnnAdmissionLearningTests.cs>). [Executor card](<../../26-method-knn-training-admission.md>).

<a id="case-r02"></a>
### 2. R02. The body of the plan after the choice of route

At which call is the decision about the body made, and what exactly reached the result?

In IDENTITY-M1-01, on one trained memory, the answers changed from 2/3 to 3/3. In IQ1 route A was chosen, while the global nearest example gave the body of B. The acceptance compares the body of the returned plan. The control substitutes the body of the same route while the FlowRef is preserved. The execution of the steps of the plan was not observed here.

**A good example.** To keep the check of the actual body A and the case with an old body under the same FlowRef. **A bad example.** To accept one coinciding FlowRef as the right body or as executed steps.

From the history of these files: `090d72ec59e`, `e2b844f5068`, `61410c7dfa0`. [Substitution of the body with the route kept](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/LearnedRouteBodyDeliveryTests.cs:263>).

Sources: [raw-answers.json](<../../../experimets/results/2026-10-20/IDENTITY-M1-01/A/raw-answers.json>) · [raw-answers.json](<../../../experimets/results/2026-10-20/IDENTITY-M1-01/B/raw-answers.json>) · [report.md](<../../../experimets/results/2026-10-20/IDENTITY-M1-01/report.md>) · [`приёмка-архитектора.md`](<../../../../../../artifacts/fbe/FIX-IM/attempt-0001/приёмка-архитектора.md>) (the architect's acceptance). Working path and checks: [OrchestrationPlanMachine.cs](<../../../../../../42.ProjectWikiDomain/OrchestrationPlanMachine.cs>) · [OrchestrationKnnStore.cs](<../../../../../../42.ProjectWikiDomain/OrchestrationKnnStore.cs>) · [IdentityRouteBodyLearningTests.cs](<../../../../../../Tests/IdentityRouteBodyLearningTests.cs>) · [LearnedRouteBodyDeliveryTests.cs](<../../../../../../Tests/ExperimentFixes/LearnedRouteBodyDeliveryTests.cs>). [Executor card](<../../48-learned-route-body-identity.md>).

<a id="case-r03"></a>
### 3. R03. The saved key and the boundaries of a match

What does the normalization give if the key occurs inside another word?

In KR01 after two lessons the normalization changed the choice on two of four requests (2/4 → 4/4) with the same profiles. The regular trainer saves csharp and dotnet. In RouterLearnedKeyReadingTests the example abc#xyz foo.network requires the route code. The second test separately checks that one fragment gave a score below the threshold, while two chose code. The substring search also works beyond the boundaries of the language name.

**A good example.** To read the keys recorded by the real trainer and to check the choice by C# and .NET in an ordinary request. **A bad example.** To record a triggering on abc#xyz foo.network in favour of the normalization. If a separate task to change the word boundaries is set, revise both expectations.

From the history of these files: `ebaf7760a36`, `a88c019acce`, `52d654fff81`, `330f9dce9ad`. [Match inside a word](<C:/Projects/llm_mvp_core/Tests/RouterLearnedKeyReadingTests.cs:141>) · [Score threshold](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/RouterLearnedKeyRouteTests.cs:249>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/KR01/A/Program.cs>) · [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/KR01/B/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/KR01/results/report.md>). Working path and checks: [BaselineKeywordCandidateGenerator.cs](<../../../../../../26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs>) · [RoutingProfileTrainer.cs](<../../../../../../26.TrainableRouter/Training/RoutingProfileTrainer.cs>) · [RouterLearnedKeyReadingTests.cs](<../../../../../../Tests/RouterLearnedKeyReadingTests.cs>) · [RouterLearnedKeyRouteTests.cs](<../../../../../../Tests/ExperimentFixes/RouterLearnedKeyRouteTests.cs>). [Executor card](<../../49-router-learned-key-normalization.md>).

<a id="case-r04"></a>
### 4. R04. The local history of the target cluster

Can a green call of Run distinguish the address of the last target?

Under a permutation of the local numbers HCL01 keeps the result 10/16 for A, although the answers on all 12 inter-cluster requests change. B gets 16/16 in both orders. In E05.Run, out of 500 tokens there are 400 training ones and 99 checked transitions. The test accepts any integer number of right transitions 0…99 for the improved branch. The archived 73/99 and 86/99 satisfy it at the same time.

**A good example.** Check on one distinguishing transition that E05 passed the last local token of exactly the chosen cluster. **A bad example.** Set a pass threshold of 86/99 or consider a successful call of Run a proof of the right address.

From the history of these files: `38c05f2e9a0`, `f5c5049337b` (E05), `e87081ebf21` (the Run test). [What Run admits](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/HierarchicalLocalHistoryRunWiringTests.cs:125>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/HCL01/Program.cs>) · [metrics.json](<../../../../../../experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/metrics.json>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/report.md>). Working path and checks: [E05HierarchicalPrediction.cs](<../../../../../../34.Experiments/Experiments/E05HierarchicalPrediction.cs>) · [E05LocalHierarchy.cs](<../../../../../../34.Experiments/Experiments/E05LocalHierarchy.cs>) · [HierarchicalLocalHistoryRunWiringTests.cs](<../../../../../../Tests/ExperimentFixes/HierarchicalLocalHistoryRunWiringTests.cs>) · [HierarchicalLocalHistoryLearningTests.cs](<../../../../../../Tests/ExperimentFixes/HierarchicalLocalHistoryLearningTests.cs>). [Executor card](<../../53-hierarchical-local-history.md>).

<a id="case-q34"></a>
### 5. Q34. Where the SiLU denominator is stored

In which mode is the denominator created, and does the price of the buffer belong to the training step?

SILU01 measured the training mode. In a separate product measurement 21 positions × 176 values × 4 bytes give 14 784 bytes of data. The measured difference of allocations in the forward pass of the block equals 14 808 bytes. TensorOps saves the denominator with cacheBackwardDenominator and RequiresGrad. SwiGLU has the former path without a request for saving. The one presented T1 gave the first token 43 before and after the step 400 → 401.

**A good example.** To name the flags of the training branch and attribute the additional bytes precisely to the forward pass of the block. **A bad example.** To ascribe 14 808 bytes to the whole training step or to derive an update of every array from the change of the common fingerprint.

From the history of these files: `fbf250a43d2`, `1a66159f9d0`. [Condition for saving the denominator](<C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1490>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/SILU01/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md>) · [04-observed-single-step.json](<../../../../../../artifacts/fbe/Q34-SILU-DENOMINATOR/attempt-0001/04-observed-single-step.json>). Working path and checks: [TensorOps.cs](<../../../../../../00.TensorCore/Core/TensorOps.cs>) · [SwiGLUFeedForward.cs](<../../../../../../03.TransformerModel/Layers/SwiGLUFeedForward.cs>) · [Program.cs](<../../../../../../artifacts/fbe/Q34-SILU-DENOMINATOR/attempt-0001/runner/Program.cs>). [Executor card](<../../47-silu-sigmoid-reuse.md>).

<a id="case-q35"></a>
### 6. Q35. The exponential of a row in the loss function

How to separate the number of exponentials from the accuracy of a familiar answer?

In SEXP01 the number of calls of the exponential dropped from 71 680 to 35 840. This is a count from the experiment. A one-off time measurement must not be carried over to any vocabulary size. Trainer allocates a working array of the vocabulary size once per call and overwrites it for each next row. The 2/20 recorded for One.cs before and after step 1000 → 1001 do not identify the coinciding positions.

**A good example.** Point to the place where the exponential is written and where the same value is read when the gradient of this row is computed. **A bad example.** Require exactly 2/20 or a match of all logits for the acceptance of the reuse of the exponential.

From the history of these files: `8734c4e7de7`, `d114b9eaf27`, `eeacc115622`. [Writing and use of the exponentials](<C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:400>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/SEXP01/host/Program.cs>) · [result.json](<../../../../../../experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/result.json>) · [05-observed-single-step.json](<../../../../../../artifacts/fbe/Q35-SEXP-SINGLE-EXP/attempt-0001/05-observed-single-step.json>). Working path and checks: [Trainer.cs](<../../../../../../04.TrainingLoop/Trainer.cs>) · [Program.cs](<../../../../../../artifacts/fbe/Q35-SEXP-SINGLE-EXP/attempt-0001/runner/Program.cs>). [Executor card](<../../../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md>).

<a id="case-q23"></a>
### 7. Q23. The skill that the consumer received

Who selected the skill, who loaded the body and who executed it?

P3201 got 6/12 → 12/12 on eight familiar and four exam rows. In the donor the skill calls were executed on the four exam rows of each arm. In the product check the trained memory may name a skill with an available body that the consumer's filter excluded. Then LoadBodyForAppliedRoute returns null. The test reads the harness's FrozenSkillBody. The orchestrator publishes the actual choice.

**Good example.** When a skill is excluded, check the absence of the body according to the actual choice of the consumer. **Bad example.** Load the existing body directly from the answer of the memory and count the steps of this skill as executed in the product.

From the history of these files: `4e5732f12ce`, `4216115b4ff`, `53bc3080124`. [Reading the body according to the final choice](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/LearnedSkillSelectionTests.cs:442>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P3201/Program.cs>) · [metrics.json](<../../../../../../experiments-v2/RP01-MICRO/P3201/results/attempt-0001/metrics.json>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/P3201/results/attempt-0001/report.md>). Working path and checks: [AdaptiveLogicalOrchestrator.cs](<../../../../../../21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs>) · [SkillRetriever.cs](<../../../../../../22.AgentAlgorithms/Skills/SkillRetriever.cs>) · [LearnedSkillSelectionTests.cs](<../../../../../../Tests/ExperimentFixes/LearnedSkillSelectionTests.cs>). [Executor card](<../../99-new-learning-consumer-transfer-addenda-2026-10-29.md>).

<a id="case-r26"></a>
### 8. R26. How the admission of one's own pair and of a foreign pair is checked

Which assertions pin a free answer instead of the admission of the pair?

P6501 compared the selection of a similar pair and the admission of a confirmed meaning contrast. The direction, the source text and the chosen translation are part of the identity of the confirmation. In b7289c6799f the test keeps 1/0 by the admission and the positive familiar answer. On the negative command that was not presented, the ID and the source string of the observation are checked. The free output is recorded in the protocol. The archived TRX contain 19/19, 7 and 2 failures under two separate deliberate corruptions, then 19/19.

**A good example.** To accept 1/0, the name and the text of the request that was read, and the restoration of the familiar lesson. **A bad example.** To assign to the negative command an obligatory error, a refusal or a concrete branch of the output. Such an expectation is already withdrawn.

From the history of these files: `7199ca1dcd3`, `d3df5e25723` (confirmation of the contrast in the product), `53bc3080124`, `b7289c6799f`. [What is checked on the negative command](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/TranslationBatch029BothPolaritiesReadoutTests.cs:273>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P6501/Program.cs>) · [metrics.json](<../../../../../../experiments-v2/RP01-MICRO/P6501/results/attempt-0001/metrics.json>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/P6501/results/attempt-0001/report.md>) · [`наблюдение-непредъявленная-команда.md`](<../../../../../../artifacts/fbe/R26-BOTH-POLARITIES-READOUT/attempt-0001/наблюдение-непредъявленная-команда.md>) (observation of the non-presented command) · [`пробы-порчей.md`](<../../../../../../artifacts/fbe/R26-BOTH-POLARITIES-READOUT/attempt-0001/пробы-порчей.md>) (probes by corruption). Working path and checks: [TranslationBatch029Runner.cs](<../../../../../../27.TranslationDomain/TranslationBatch029Runner.cs>) · [VerifiedTranslationContrast.cs](<../../../../../../27.TranslationDomain/VerifiedTranslationContrast.cs>) · [TranslationBatch029BothPolaritiesReadoutTests.cs](<../../../../../../Tests/ExperimentFixes/TranslationBatch029BothPolaritiesReadoutTests.cs>) · [TranslationVerifiedContrastAdmissionLearningTests.cs](<../../../../../../Tests/ExperimentFixes/TranslationVerifiedContrastAdmissionLearningTests.cs>). [Executor card](<../../111-post-p55-transfer-plan-2026-11-01.md>).

<a id="case-p131"></a>
### 9. P131. What was presented to the translator

Was it trained to recognize a meaning error, and how did the score 0.99 come about?

S0 has eight affirmative fragments. In B four whole negative commands are assigned their own translations; in C the same commands are cyclically assigned the translations of other commands. Both memories reproduced what was presented. The rejected answer in all lessons is one stub. On two held-out commands the phrase memory returned affirmative translations. The score of the candidate 0.86 and the final 0.99 are visible. The observation does not separate the influence of the lessons and of the order of the branches. Such a lesson does not present a rule for recognising an omitted negation or a substituted object.

**Good example.** Record the actual input, chosen and rejected, and separately the observation on a request that was not presented. Assess the recognition of errors of meaning on real labelled sets. **Bad example.** Call 0.99 an accuracy, point to the order of the branches as guilty or assign a threshold on two commands.

From the history of these files: `b2778359374`. [Fields from which the lesson is taken](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:597>) · [Final score](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationDirectionAdapters.cs:134>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P13101/Program.cs>) · [negative-B.json](<../../../../../../experiments-v2/RP01-MICRO/P13101/data/negative-B.json>) · [negative-C.json](<../../../../../../experiments-v2/RP01-MICRO/P13101/data/negative-C.json>) · [acceptance-note.md](<../../../../../../experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/acceptance-note.md>) · [three-week-p131-restored.json](<evidence/three-week-p131-restored.json>). Working path and checks: [TranslationTrainedUnits.cs](<../../../../../../27.TranslationDomain/TranslationTrainedUnits.cs>) · [TranslationDirectionAdapters.cs](<../../../../../../27.TranslationDomain/TranslationDirectionAdapters.cs>) · [TranslationSourcePolarityLearningTests.cs](<../../../../../../Tests/ExperimentFixes/TranslationSourcePolarityLearningTests.cs>). [Executor card](<../../109-p53-p55-transfer-plan-2026-10-30.md>).

<a id="case-r37"></a>
### 10. R37. Convergence and exhaustion of the budget

When is merely the last step reached, and when did convergence really shorten the training?

In P7801 the interval 1 stopped the training at step 3 of 5. With the interval 5 the whole budget was paid and one observation took place. The experiment showed a saving of two steps, not a growth of accuracy. In the product control of the project conversion the interval 25 with the budget 5 gives zero observations. The number of paid steps matches the arm of the donor, the mechanism of the exit is different. The first point sets the base, then two consecutive small differences are needed. With such settings 3 × the interval is the earliest possible step of the stop. Whether there will be a stop at this step, and whether even one step can be saved, depends on the losses and the budget.

**A good example.** To name the interval, the performed steps, the points where the losses are read and the reason of the exit of the ordinary caller. **A bad example.** To consider any 5/5 a confirmation of convergence, or to prescribe to all new lessons a stop exactly at the third observation.

From the history of these files: `7199ca1dcd3`, `d6df674d6fe`, `550a74998b0`. [Stop condition](<C:/Projects/llm_mvp_core/11.DPO/DpoConvergenceMonitor.cs:44>) · [Observations of the caller](<C:/Projects/llm_mvp_core/Tests/DpoConvergenceStopAtOrdinaryCallersTests.cs:292>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P7801/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/P7801/results/attempt-0001/report.md>) · [morning-q23-r37.trx](<evidence/morning-q23-r37.trx>). Working path and checks: [DpoConvergenceMonitor.cs](<../../../../../../11.DPO/DpoConvergenceMonitor.cs>) · [LlmIngredientLogicalUnits.cs](<../../../../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs>) · [DesignConversionDpoTrainingHandoff.cs](<../../../../../../25.ModelServer/DesignConversion/DesignConversionDpoTrainingHandoff.cs>) · [CapabilityTrainingDpoConvergenceReachabilityTests.cs](<../../../../../../Tests/CapabilityTrainingDpoConvergenceReachabilityTests.cs>) · [DesignConversionDpoConvergenceReachabilityTests.cs](<../../../../../../Tests/DesignConversionDpoConvergenceReachabilityTests.cs>) · [DpoConvergenceStopAtOrdinaryCallersTests.cs](<../../../../../../Tests/DpoConvergenceStopAtOrdinaryCallersTests.cs>). [Executor card](<../../112-convergence-two-diseases-second-consumer-2026-11-01.md>).

<a id="case-q22"></a>
### 11. Q22. The owner of the translation confirmation

What certifies the recipient when the attributes of two machines coincide?

In P4201 after the two corrections e5/e7 there were 10 exact matches instead of 8, and 30 neighbour records instead of 24. Both newly read commands had already been presented as corrections. The handler remembers the instance and checks ReferenceEquals before DeliverAsync. On two machines with the same topic and version the substitution was rejected, then the owner receives its lesson. The boundary of the handler is proven.

**Good example.** Confirm the output first at another instance, then at the original one, and read the changed familiar row of the owner. **Bad example.** Take a matching topic and version for the owner, or call e5/e7 a held-out exam.

From the history of these files: `e0aece0f35c`, `dbbe30700e`, `11868340117`. [Reconciliation of the owner before delivery](<C:/Projects/llm_mvp_core/15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs:377>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P4201/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md>) · [04-observed-receiver-mismatch.md](<../../../../../../artifacts/fbe/Q22-CORRECTION-DELIVERY/attempt-0003/04-observed-receiver-mismatch.md>). Working path and checks: [TranslationOrdinaryConfirmationApplication.cs](<../../../../../../15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs>) · [TranslationCorrectionLearningAdapter.cs](<../../../../../../27.TranslationDomain/TranslationCorrectionLearningAdapter.cs>) · [Q22TranslationConfirmationApplicationTests.cs](<../../../../../../Tests/ExperimentFixes/Q22TranslationConfirmationApplicationTests.cs>). [Executor card](<../../106-feedback-and-transition-memory-plan-2026-10-30.md>).

<a id="case-q12"></a>
### 12. Q12. How to find the owner of a past output

Which address can an ordinary caller get, and who enters the lessons into the restored session?

P11101 compares the delivery to the owner on the basis of the saved output with the delivery to the default recipient. KDP01 describes the neighbouring mechanism of domain ranking. In 9df7d6da5bd the new and the restored session get a common ledger. Of two outputs of one run the first is confirmed. The original lessons in the test were registered by the caller, which knows the runId. The ordinary assistant really registered ...#delivery-5 (recorded=True). It creates the runId inside and does not return it to the caller. The confirmation needs the runId and the deliveryId, therefore this output cannot be confirmed from outside through this interface.

**A good example.** Show two outputs and, after a confirmation of the first, read the changed U1 and the former U2. **A bad example.** Count a separate constructor of the dispatcher as a connection of the session, or a manual filling of the lessons as their automatic restoration.

From the history of these files: `0f0ec7c5106`, `37543c03c2`, `9fca177e94f`, `9df7d6da5bd`. [Observation of the ordinary assistant](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs:853>) · [Which identifiers the confirmation requires](<C:/Projects/llm_mvp_core/18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs:637>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/P11101/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/P11101/results/attempt-0001/report.md>) · [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/KDP01/Program.cs>) · [report.md](<../../../../../../experiments-v2/RP01-MICRO/KDP01/results/attempt-01/report.md>) · [`наблюдение-двух-выдач.md`](<../../../../../../artifacts/fbe/Q12-ADDRESSED-DELIVERY/attempt-0005/наблюдение-двух-выдач.md>) (observation of two outputs). Working path and checks: [TeachingSessionBuilder.cs](<../../../../../../15.OrchestratorModel/Logical/TeachingSessionBuilder.cs>) · [KnnAnsweredDeliveryCorrectionApplication.cs](<../../../../../../18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs>) · [TeachingRegistryPersistence.cs](<../../../../../../18.CapabilityTraining/TeachingRegistryPersistence.cs>) · [Q12ApplicationDeliveryWiringTests.cs](<../../../../../../Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs>). [Executor card](<../../74-knn-domain-constructor-transfer.md>).

<a id="case-r06"></a>
### 13. R06. The object of comparison at restoration

Which copies are compared at restoration, and in which test was a call of the reference actually saved?

N61-REF-CACHE had four cache accesses, two misses, two hits and two writes. The difference between the phases does not give a general price of each hit. TryRestoreContinuationState receives a fixed copy of the optimizer and three variants of the RNG snapshot (the original one, a different cursor, a different step). The counters of the cache do not change in these comparisons. In a separate regular test the repeated StepVector gave 0 calls of the reference versus 4 in the control with 4 calls of the policy on both sides.

**A good example.** Assign the price of the check of the RNG cursor to the restoration, measure the saving of the calls of the reference with a counter at the repeated StepVector. **A bad example.** Describe the three RNG variants as three copies of the cache or ascribe an acceleration of training to the comparisons of snapshots.

From the history of these files: `43e2337d68d`, `0cf3634ce03`, `8056157ed88`, `16575970b79`. [Repeated StepVector](<C:/Projects/llm_mvp_core/Tests/DpoReferenceScoreCacheTests.cs:77>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/N61-REF-CACHE/Program.cs>) · [arm-result.json](<../../../../../../experiments-v2/RP01-MICRO/N61-REF-CACHE/results/A/arm-result.json>) · [arm-result.json](<../../../../../../experiments-v2/RP01-MICRO/N61-REF-CACHE/results/B/arm-result.json>) · [Sources.DPO.props](<../../../../../../experiments-v2/RP01-MICRO/N61-REF-CACHE/Sources.DPO.props>). Working path and checks: [DpoTrainer.cs](<../../../../../../11.DPO/DpoTrainer.cs>) · [DpoReferenceScoreCache.cs](<../../../../../../11.DPO/DpoReferenceScoreCache.cs>) · [DpoReferenceScoreCacheTests.cs](<../../../../../../Tests/DpoReferenceScoreCacheTests.cs>) · [DpoReferenceCacheSavedCopyComparisonCostTests.cs](<../../../../../../Tests/ExperimentFixes/DpoReferenceCacheSavedCopyComparisonCostTests.cs>) · [N61RefCacheBridge.cs](<../../../../../../35.ExperimentsV2/Experiments/Rp01Micro/N61RefCache/Common/ContinuousLearning/N61RefCacheBridge.cs>). [Executor card](<../../13-dpo-reference-cache.md>).

<a id="case-r07"></a>
### 14. R07. The visible attention triangle

Where is the causal triangle really used, and what does loading check?

In CS01 over four steps the number of dot products dropped from 7 056 to 3 696 with identical allocations of 13 642 776 bytes. 3 360 products were saved. The full square block calls CausalScores with the limit Math.Min(row + 1, bCols). The rectangular block with past keys has a separate path. The November acceptance confirms the restoration of the state of step 400.

**A good example.** Check the boundary of the visible positions and the values at them in the square block. Use the saved step for the claim about restoration. **A bad example.** Count the restoration of step 400 as a repetition of the four training steps, or extend the measurement to the rectangular cache.

From the history of these files: `f4d6627aa3f`, `91154df3311`, `de0fcb1ce1a`. [The causal part of the product](<C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:759>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/CS01/Program.cs>) · [result.json](<../../../../../../experiments-v2/RP01-MICRO/CS01/a001/results/A/result.json>) · [result.json](<../../../../../../experiments-v2/RP01-MICRO/CS01/a001/results/B/result.json>). Working path and checks: [CausalSelfAttention.cs](<../../../../../../03.TransformerModel/Layers/CausalSelfAttention.cs>) · [TensorOps.cs](<../../../../../../00.TensorCore/Core/TensorOps.cs>) · [SimdOps.cs](<../../../../../../00.TensorCore/Core/SimdOps.cs>) · [CausalScoreTriangleTests.cs](<../../../../../../Tests/CausalScoreTriangleTests.cs>) · [CausalScoreTrainedStateRestoreTests.cs](<../../../../../../Tests/ExperimentFixes/CausalScoreTrainedStateRestoreTests.cs>). [Executor card](<../../../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md>).

<a id="case-r08"></a>
### 15. R08. The sum along the last axis

In which direction is the reduction performed, and what is compared after the adapters are restored?

RD01 measured 13 640 016 → 12 984 816 bytes over four training steps (−655 200). On the small panel both rows could have the same sign. RmsNorm calls Mean. The fast branch of SumAlongAxis traverses the last axis from left to right. RmsRowReductionLearningTests requires the bits of the losses (383–385), a wrong T2 and the share 1/2 (484–489). The same error is pinned indirectly. Lines 349 and 358 reconcile the initial state before training. For a check of snapshot restoration such a comparison is allowed. It is line 413 that passes after to AssertMatchesRecorded and pins the old answer after the update. Through AssertSameReadout (535, 545–560) the token, Exact, the ranks, the logits and the NLL are compared, among others. Even after the explicit Assert.False calls are removed, an improved T2 will break the reconciliation with the archive.

**A good example.** Keep the comparison of numbers on different rows and on the needed axis. If the card needs a confirmation of the training wiring, the result of one already existing step is enough. **A bad example.** To assign as obligatory the error of T2, the share 1/2 or a bitwise copy of the trajectory of losses. Keep the former values as results of that run.

From the history of these files: `b1a756d25c1`, `416a64d7e0e`, `010afe17cb2`. [Reconciliation of the whole panel](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/RmsRowReductionLearningTests.cs:413>) · [Explicit expectation of a wrong T2](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/RmsRowReductionLearningTests.cs:484>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/RD01/a001/Program.cs>) · [code-sign.json](<../../../../../../experiments-v2/RP01-MICRO/RD01/a001/results/A/code-sign.json>) · [code-sign.json](<../../../../../../experiments-v2/RP01-MICRO/RD01/a001/results/B/code-sign.json>). Working path and checks: [RmsNorm.cs](<../../../../../../03.TransformerModel/Layers/RmsNorm.cs>) · [TensorOps.cs](<../../../../../../00.TensorCore/Core/TensorOps.cs>) · [LastAxisRowReduceTests.cs](<../../../../../../Tests/LastAxisRowReduceTests.cs>) · [RmsRowReductionLearningTests.cs](<../../../../../../Tests/ExperimentFixes/RmsRowReductionLearningTests.cs>) · [RmsRowReductionContractTests.cs](<../../../../../../Tests/ExperimentFixes/RmsRowReductionContractTests.cs>) · [RmsRowStateFixture.cs](<../../../../../../Tests/ExperimentFixes/RmsRowStateFixture.cs>). [Executor card](<../../44-rms-row-reduce.md>).

<a id="case-r10"></a>
### 16. R10. The permutation of axes in attention

Which permutations use the specialised branch, and where are the four adapters measured separately?

AT01 measured rank 4 and the axes 1↔2. Over four steps 1 182 720 bytes less were allocated. In the same measurement the time grew from 119.3876 to 123.6514 ms. The first transfer changed the common path. The next commit narrowed the optimization to the measured shape and kept the fallback path. In AttentionTransposeStrideTransferTests lines 366–369 require the error of T2. The comparison of the allocations of the two copying implementations in this test has its own measurement window.

**A good example.** Check the correspondence of the source and output indices at 1↔2 and the result of the ordinary path on another permutation. **A bad example.** Require the former error of T2 and exactly one right answer of two, or promise a speed-up of the whole training on the basis of a local memory saving.

From the history of these files: `2245937c6c9`, `046e0ded876`, `4a7839d4c0b`, `1448dfc2499`. [Wrong T2 and the fixed share](<C:/Projects/llm_mvp_core/Tests/ExperimentFixes/AttentionTransposeStrideTransferTests.cs:366>).

Sources: [Program.cs](<../../../../../../experiments-v2/RP01-MICRO/AT01/a001/Program.cs>) · [code-sign.json](<../../../../../../experiments-v2/RP01-MICRO/AT01/a001/results/A/code-sign.json>) · [code-sign.json](<../../../../../../experiments-v2/RP01-MICRO/AT01/a001/results/B/code-sign.json>). Working path and checks: [CausalSelfAttention.cs](<../../../../../../03.TransformerModel/Layers/CausalSelfAttention.cs>) · [TensorOps.cs](<../../../../../../00.TensorCore/Core/TensorOps.cs>) · [AttentionTransposeStrideTests.cs](<../../../../../../Tests/AttentionTransposeStrideTests.cs>) · [AttentionTransposeStrideTransferTests.cs](<../../../../../../Tests/ExperimentFixes/AttentionTransposeStrideTransferTests.cs>). [Executor card](<../../45-attention-transpose-strides.md>).

## Ground for the statuses

In addition, 36 different test files from the list of commits in the attachments were checked for the construction Assert.False over the flag Exact/Correct. Matches were found in three files. In R07 this is a field of the former archived panel before training, which is compared with the panel of the trained donor. In R08 and R10 it is also the current answer after a new training step. A search for Assert.False alone would have missed the indirect pinning in R08 through the comparison of the whole panel. [R07](#case-r07) · [R08](#case-r08) · [R10](#case-r10).

The TRX results for R26 were read from four archived files. The code and the training materials were not changed in this check. No new test runs, builds, training or time measurements were made. Further evaluation of the recognition of translation errors belongs to the real labelled sets. [Archive folder of R26](<../../../../../../artifacts/fbe/R26-BOTH-POLARITIES-READOUT/attempt-0001>).
