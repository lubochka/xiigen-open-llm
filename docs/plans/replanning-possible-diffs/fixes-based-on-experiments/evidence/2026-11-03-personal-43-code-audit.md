# Personal check of 43 previously undetermined transfers

Check of 3 November 2026: **37 not implemented, 6 partly implemented; there are no undetermined rows**. These are 43 assignments from the former catalogue of 60, not 43 claims that any algorithms are absent. For example, the native POS learner exists, but the new coverage assigned to it is done only partly.

The parent personally read the named implementations, the related calls and the existing tests; the requirements were matched against the subject sections of the cards. `git blame` was checked for each of the 43 reference rows. The commit below is the origin of the code that was read, **not a commit of a successful transfer**. The final accounted slice is `918765f8ad4e486fab9629b9abb43b0e4c1f6651`. During the reading, external executors changed CapabilityTraining and the Wiki gate; these changes were reread separately. They did not add the missing mechanisms of these 43 rows. After a shift of the Wiki lines, the FIX-WK link was clarified so that it points to the current Featurize. This is a reconciliation of the named slice, not a promise that the working folder stays unchanged.

Builds, tests, inference and training were not run here: the permitted phase is reading and documentation. The state of the code is determined; a confirmation of the work along the full acceptance scenario separately remains necessary. The names of future files were checked together with the actual behaviour of the existing methods, therefore the absence of a renamed class was not used by itself as proof.

## FIX-MC

**Code: not implemented.** SFT continues training with a new AdamW when a session is created; there is no separate SupervisedOnly continuation/publication.

Proof: [14.ContinuousLearning/Training/IncrementalTrainingSession.cs:407](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainingSession.cs:407); origin of the line: `254cf5ecb549`.

**Remainder:** Create the separate SFT continuation described in 21: lesson admission, keyed moments/RNG, transaction and v3 publication. The presence of a portable AdamW does not by itself implement this chain.

## FIX-IL

**Code: partly.** The admission 2…ContextLen+1 already works both in IncrementalTrainer and in Trainer. The separate SFT entry and the SupervisedContextAdmission from the card are not done.

Proof: [14.ContinuousLearning/Training/IncrementalTrainer.cs:402](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:402); origin of the line: `01b06b6c0334`.

**Remainder:** Keep the existing length boundary; after MC, connect it to the SFT-only path and add addressed training coverage. Do not repeat the check that is already corrected.

## FIX-SC

**Code: not implemented.** The exact pair keeps the full prompt+response, ContextLen is checked before the ordinary full Forward; the shifted-input profile is absent.

Proof: [11.DPO/DpoTrainer.cs:1192](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1192); origin of the line: `1640de60c1ae`.

**Remainder:** Add a consistent input[0..T-2]/target[1..T-1], the admission T=C+1, an execution version and the identity of cache/restore according to 57. The existing next-token index is not this transfer yet.

## FIX-SEP

**Code: not implemented.** SFT encodes Prompt+LF+Response; there is no common SupervisedTextSequence and no corresponding saved-state response reader.

Proof: [14.ContinuousLearning/Training/IncrementalTrainer.cs:402](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:402); origin of the line: `01b06b6c0334`.

**Remainder:** Extract a single SFT format and connect it to the reader/the stop diagnostics; keep exact-DPO without a separator. Check according to 62: saved start, 6Forward,0updates.

## FIX-FSR

**Code: not implemented.** ActionLabelGenerator considers any member access a ground for a null-check and does not determine a static receiver with the semantic model.

Proof: [12.SemanticCompiler/Prediction/FileActionKnn.cs:32](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/FileActionKnn.cs:32); origin of the line: `b10027649079`.

**Remainder:** Distinguish static IFieldSymbol from an instance receiver in the label generator; check through TrainFileActionKnn and Compile with full accounting of nested fits.

## FIX-PD

**Code: not implemented.** Both sides are aligned to max length, and DpoTrainer passes all padded IDs into model.Forward.

Proof: [11.DPO/DpoTrainer.cs:1206](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1206); origin of the line: `d81a2f29a6f3`.

**Remainder:** Add an internal execution representation by valid length, keeping the original exact material/digest and the full target. Compare on its own DPO start; do not import SFT moments.

## FIX-TS

**Code: not implemented.** PrepareExecution calls BuildBatch in a loop; each exact CreateBatch itself does Save/Load of the tokenizer.

Proof: [11.DPO/Models/DpoExactPairMaterial.cs:69](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs:69); origin of the line: `d81a2f29a6f3`.

**Remainder:** One private immutable snapshot per PrepareExecution call with the provided observer fallback; not a singleton and not a cache between calls.

## FIX-FBC

**Code: not implemented.** RequireValid still compares the base through Select(SingleToInt32Bits).SequenceEqual; the checks before/after the optimizer are present.

Proof: [11.DPO/DpoTrainer.cs:266](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:266); origin of the line: `1640de60c1ae`.

**Remainder:** Replace only the mechanism of the full bitwise comparison; keep every point of RequireValid and the negative checks of base mutation.

## FIX-OSR

**Code: not implemented.** For the RNG snapshot, ExportOptimizerState().Step is still read, which exports the moments.

Proof: [11.DPO/DpoTrainer.cs:1441](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1441); origin of the line: `5bd518548d73`.

**Remainder:** Add reading of step without exporting the moments; the general transfer for now requires a choice about the memory peak of +6.35446%, or a separate qualification of a limited profile.

## FIX-BWS

**Code: not implemented.** new float[v] is located inside the row loop of BackwardLogProbs.

Proof: [11.DPO/DpoTrainer.cs:1302](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1302); origin of the line: `fa152bc018c4`.

**Remainder:** One scratch per call with a full overwrite of each row; the general admission depends on the decision about the peak of +15.91324%.

## FIX-IGC

**Code: not implemented.** Backward(initialGradient) does ToArray, and then TensorStorage copies the array a second time.

Proof: [00.TensorCore/Core/Tensor.cs:99](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:99); origin of the line: `195840c0c4f0`.

**Remainder:** Remove the outer copy, keeping the owned storage; check that there is no alias and that the actual DPO backward/state is unchanged.

## FIX-LFT

**Code: not implemented.** Linear.Forward transposes Weight every time; a frozen transpose scope is absent.

Proof: [00.TensorCore/Layers/Linear.cs:49](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Linear.cs:49); origin of the line: `fd5a5a954121`.

**Remainder:** Introduce a limited SFT scope for immutable frozen weights; invalidate it explicitly after a change/restore, without a general long-lived cache.

## FIX-AGC

**Code: not implemented.** AccumulateGrad for the first contribution does ToArray before the TensorStorage that already copies.

Proof: [00.TensorCore/Core/TensorOps.cs:1146](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1146); origin of the line: `ff3edc7428fa`.

**Remainder:** Leave one protective copy; keep the accumulation of later contributions and the memory ownership.

## FIX-FBM

**Code: not implemented.** MultiplyBroadcast allocates mappedBIndices before checking RequiresGrad, including for a fully frozen operation.

Proof: [00.TensorCore/Core/TensorOps.cs:169](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:169); origin of the line: `8a8cad4a2302`.

**Remainder:** Create the map only when there is a gradient path; keep both backward branches and the forward values.

## FIX-AC

**Code: not implemented.** Softmax first copies all x into resultData and only then overwrites the result exp/normalization.

Proof: [00.TensorCore/Core/TensorOps.cs:952](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:952); origin of the line: `fd5a5a954121`.

**Remainder:** In the qualified last-axis path, read x directly and write the output once; keep the generic fallback, the float order and the gradient.

## FIX-RPE

**Code: not implemented.** Each CausalSelfAttention.Forward calls GetFrequencies anew; inside, frequency/position/outer/cos/sin are built anew.

Proof: [03.TransformerModel/Layers/CausalSelfAttention.cs:148](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:148); origin of the line: `fd5a5a954121`.

**Remainder:** Add a training-only reuse with an explicit lifetime and the identity of dim/theta/length/offset; do not change inference and the offset contract.

## FIX-SSR

**Code: not implemented.** Silu computes the sigmoid in forward and again in backward; there is no training opt-in.

Proof: [00.TensorCore/Core/TensorOps.cs:1363](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1363); origin of the line: `8a8cad4a2302`.

**Remainder:** Keep the sigmoid in an explicitly chosen training mode; do not use RequiresGrad as the only mode switch.

## FIX-SEXP

**Code: not implemented.** BackwardLoss computes MathF.Exp twice for each token: in the denominator and in the softmax.

Proof: [04.TrainingLoop/Trainer.cs:422](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:422); origin of the line: `41dccce8edea`.

**Remainder:** One float[V] scratch per call with reuse of exp by position; keep the former scale/gradient and the ready SFT donor.

## FIX-GB

**Code: not implemented.** The right gradient of MatMul still goes inner→column→row.

Proof: [00.TensorCore/Core/TensorOps.cs:688](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:688); origin of the line: `8a8cad4a2302`.

**Remainder:** Transfer the local gradB kernel from the experiment; do not change gradA/SIMD and the rest of the training order.

## FIX-NH

**Code: not implemented.** Policy and reference call the ordinary full model.Forward; the chosen scored rows are not passed to a separate output head.

Proof: [11.DPO/DpoTrainer.cs:1223](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1223); origin of the line: `8a8cad4a2302`.

**Remainder:** After the full context, choose the rows for the output head with a backward scatter; do not shorten the input context.

## FIX-RMS

**Code: not implemented.** MultiplyBroadcast calls FlatToIndices for each element, creating an array of coordinates.

Proof: [00.TensorCore/Core/TensorOps.cs:174](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:174); origin of the line: `8a8cad4a2302`.

**Remainder:** Compute the broadcast index without an array per element; keep the mapped backward and the RMS numbers.

## FIX-BR

**Code: not implemented.** BPE chooses MaxBy over CountPairs; there is no explicit objective of executable non-overlapping merges.

Proof: [01.Tokenizer/BpeTokenizer.cs:164](C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:164); origin of the line: `ff3edc7428fa`.

**Remainder:** Add only an explicit opt-in objective, keeping the legacy default; according to the experiment, part of EXAM is worse, therefore a general default is not permitted.

## FIX-KHC

**Code: not implemented.** The facade calls FeatureVector(source) and Label(source) separately; both methods do ParseText independently.

Proof: [12.SemanticCompiler/SemanticCompilerFacade.cs:248](C:/Projects/llm_mvp_core/12.SemanticCompiler/SemanticCompilerFacade.cs:248); origin of the line: `a6d9ef996088`.

**Remainder:** Add a common parse/extraction for one string and use it in the real facade. Do not change the labels in this optimisation.

## FIX-JO

**Code: not implemented.** In TrainOnExample of the executor and of the checker, a new JsonSerializerOptions is still created; the common checkpoint policy does not cover these calls.

Proof: [27.TranslationDomain/TranslationTrainedUnits.cs:462](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:462); origin of the line: `23c68ae11894`.

**Remainder:** A common immutable JSON policy for the named training readers; keep the compatibility of enum/restore.

## FIX-IDX

**Code: not implemented.** Each lesson checks for a duplicate through stagedIdentities.Any over the whole list.

Proof: [27.TranslationDomain/TranslationMachine.cs:328](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:328); origin of the line: `a28bc3551464`.

**Remainder:** Add a local HashSet of the pair ExampleId/UnitId next to the staged list; keep the order of first appearance and the atomic publication.

## FIX-N60

**Code: not implemented.** Builder unconditionally adds a negative verifier lesson for rejectedCandidate, even if it equals chosen.

Proof: [27.TranslationDomain/TranslationStructuredBatchBuilder.cs:154](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationStructuredBatchBuilder.cs:154); origin of the line: `b31e40a5b759`.

**Remainder:** Wrap only the verifier Add into an ordinal guard chosen!=rejectedCandidate; do not reduce the general multiplicity of other builders. According to the experiment, false accepts0→1: an extension of the admission requires a separate decision/repair.

## FIX-VA

**Code: not implemented.** TryParseIssue uses Split on the apostrophe and required=parts[1]; an inner apostrophe cuts the term off.

Proof: [27.TranslationDomain/TranslationTrainedUnits.cs:1486](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:1486); origin of the line: `23c68ae11894`.

**Remainder:** Extract the whole quoted term by the boundaries of the format. Check positive and negative meaning cases: do not hide the historical false rejects2/5.

## FIX-NKU

**Code: not implemented.** hasLoop enumerates foreach/for/while, but not DoStatement.

Proof: [12.SemanticCompiler/Prediction/FileActionKnn.cs:50](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/FileActionKnn.cs:50); origin of the line: `b10027649079`.

**Remainder:** Add do-while to the label generator, keep the control of a really needed loop. The loss 1→0 in the former experiment does not permit a general transfer without removing it/choosing the price.

## FIX-NG

**Code: not implemented.** Any IsPatternExpression inside if is considered a null-condition, including a direct int pattern.

Proof: [12.SemanticCompiler/Prediction/FileActionKnn.cs:33](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/FileActionKnn.cs:33); origin of the line: `b10027649079`.

**Remainder:** Narrow the recognition of a null guard to the intended pattern; keep the separate Train before/after and the former label families.

## FIX-RET

**Code: not implemented.** Train overwrites _weights[FlowRef]=BuildWeights(pair) and does not keep the compatible features of the former paraphrase.

Proof: [42.ProjectWikiDomain/PromptFlowGroundingModel.cs:23](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/PromptFlowGroundingModel.cs:23); origin of the line: `09509e960b34`.

**Remainder:** Merge the features only of compatible lessons of one flow; do not mix correction with paraphrase. Check the ordinary plan consumer and restore.

## FIX-WK

**Code: not implemented.** The unigram token and the bigram token_token are put into one vocabulary without a separate codec.

Proof: [42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:558](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:558); origin of the line: `986438b893de`.

**Remainder:** An explicit legacy/v2 codec and a checkpoint migration; a general default requires a decision on allocations +42.89%, snapshot +4.09%.

## FIX-WT

**Code: not implemented.** Labels still has 15 classes; SystemBoundaryMapperTraining/CrossStackBusinessFlowGraphTraining are absent.

Proof: [42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:25](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:25); origin of the line: `986438b893de`.

**Remainder:** Add two classes and an explicit NotProjectWiki fallback, a migration 15→17 with a repeated assessment of the gate. A failure of the gate and of the negative control forbids declaring the general transfer accepted.

## FIX-E2E

**Code: partly.** OrchestrationPlanOrchestrator generates PlanText and predicted_flow_ref, but does not execute the specialist from the catalogue of the chosen FlowRef.

Proof: [42.ProjectWikiDomain/OrchestrationPlanOrchestrator.cs:32](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanOrchestrator.cs:32); origin of the line: `1f925da57378`.

**Remainder:** Connect the assigned prompt→domain→unit dispatcher and repeat one panel after a cold restore. Plan generation and direct KNN tests do not replace the whole route.

## FIX-N63C

**Code: not implemented.** TrainCoreAsync keeps the original examples and encodes their Response after DPO; there is no ordinal replacement of rejected with chosen.

Proof: [14.ContinuousLearning/Training/IncrementalTrainer.cs:186](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:186); origin of the line: `e79ad635c4ce`.

**Remainder:** Add a correction projection after admission and before provenance/tokenSequences, and record both source identities. Do not confuse it with the existing DpoPairTrainingContentAuthority.Project: it checks the DPO pair, it does not rewrite the SFT lesson.

## TEST-COLLISION-REPAIR

**Code: not implemented.** The assigned CollisionRepairLearningTests/Fixture and a general comparison of completed receipts are not in Tests; the native Trainer remains available.

Proof: [04.TrainingLoop/Trainer.cs:67](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:67); origin of the line: `01b06b6c0334`.

**Remainder:** Add only the assigned coverage of the damaged donor according to 59/63:58Forward/10updates. Do not create a new scheduler and do not change gold.

## FIX-N63R

**Code: not implemented.** ReplayBuffer.Add removes the common oldest range; protection of the last lesson of a domain is absent.

Proof: [16.AutonomousLearning/Training/ReplayBuffer.cs:36](C:/Projects/llm_mvp_core/16.AutonomousLearning/Training/ReplayBuffer.cs:36); origin of the line: `dcc1a5c206e77`.

**Remainder:** On overflow, first evict the oldest row of a domain that has duplicates, then the common FIFO if all are unique; keep Sample/ratio/seed. The historical price and the different dose remain in the report.

## FIX-MS

**Code: not implemented.** TrainSupervisedNextTokenStep trains all targets with weight/sequenceLength; there is no response mask and no explicit target mode.

Proof: [04.TrainingLoop/Trainer.cs:143](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:143); origin of the line: `01b06b6c0334`.

**Remainder:** Introduce only the chosen response-target opt-in with identity in the SFT continuation. Do not change AllTargets/default; together with MC, a change of the target requires NewSftEpoch.

## TEST-POS

**Code: partly.** There is native Train and a row-by-row panel 128/32 with a check of 11→28 correct; this is coverage of FIX-PQ, not the assigned balanced 6+4 fixture of card 34.

Proof: [Tests/ExperimentFixes/PosQueryBigramPanelTests.cs:112](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/PosQueryBigramPanelTests.cs:112); origin of the line: `c913304a9647`.

**Remainder:** Keep the existing panel; add a 6+4 of its own, the order contrast and the facade check according to 34. Do not attribute them to the old test.

## TEST-SK

**Code: partly.** There is native TrainFromSource and 16 row-by-row before/after answers; the assigned two-family 6+4 panel/facade of card 37 is absent.

Proof: [Tests/ExperimentFixes/StructuralAstAnswerPanelTests.cs:126](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/StructuralAstAnswerPanelTests.cs:126); origin of the line: `b4fb340fb5cf`.

**Remainder:** Add the missing acquisition/facade contrast according to 37, keep the already existing historical AST panel. Do not declare StructuralKnn itself absent.

## TEST-ORDER

**Code: not implemented.** The native IncrementalTrainer executes DPO, then SFT; the assigned TrainingStageOrderLearningTests and the Or01 fixture are not in Tests.

Proof: [14.ContinuousLearning/Training/IncrementalTrainer.cs:658](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:658); origin of the line: `5f98eec4bc29`.

**Remainder:** Add the prescribed restored-state coverage of the stages according to 25. Keep the production order DPO→SFT; the narrow SFT→DPO candidate is not a general default.

## TEST-TCTX

**Code: not implemented.** The existing tests read BuildDefault and a non-empty string; there is no assigned AddEntry acquisition before/after under TTrainContext01.

Proof: [Tests/SemanticCompilerTests.cs:216](C:/Projects/llm_mvp_core/Tests/SemanticCompilerTests.cs:216); origin of the line: `7f4e3bbacc1f`.

**Remainder:** Create the pinned train/exam/gold and ContextualDictionaryLearningTests; check the training of the context choice, not only BuildDefault.

## TEST-TMEM

**Code: partly.** Native EN→RU training/translation and checkpoint tests exist; there is no separate pinned 24-row panel of two learned starts from 19.

Proof: [Tests/TranslationDomainTests.cs:412](C:/Projects/llm_mvp_core/Tests/TranslationDomainTests.cs:412); origin of the line: `53101093cb64`.

**Remainder:** Add its own EN→RU before/after/cold panel without substituting the checkpoint gold for the answers; take into account the current CAS/PAIR contract.

## TEST-E22

**Code: partly.** There is native dataset-router training of three masks and a refusal of an empty query; the sources/AutoLabel/6+4 acquisition panel of card 27 are not covered by this check.

Proof: [Tests/ExperimentFixes/DatasetRouterLearningStateTests.cs:81](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/DatasetRouterLearningStateTests.cs:81); origin of the line: `d3df5e257237`.

**Remainder:** Add the pinned 6 source lessons+4 exam, AutoLabel/provenance and the native extractor. Do not pass off the historical 450-row corpus as restored.

## How not to repeat the error of the index

The presence of a portable optimizer does not mean SFT continuation; a saved route label does not mean a call of the specialist; a common JSON policy for checkpoint does not mean reuse in the training ingress. In a card, the executor must name its own callable path, and the checker must read it up to the final consumer. An already existing test with a different set is kept and counted exactly in its own scope; it must neither be declared absent nor used to close an unwritten scenario.

One work item has one main status. «Tests were not run» is a characteristic of the evidence, not a replacement for the implementation status. When partial code exists, the next step names the concretely missing part. A technical gap does not require a decision by Luba; a decision is needed only for an explicitly named price or for a change of behaviour outside the already permitted conditions.
