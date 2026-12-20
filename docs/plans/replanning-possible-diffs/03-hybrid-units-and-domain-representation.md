# kNN, subject representations and the turning of a lesson into a working unit

The most essential difference of the routes: the former capability path used a trained memory of examples, the representation of the transformer, normalized roots, BM25 and the form of the phrase. The current simulation run of RP01 checks the training of a token policy and its free answer. The success of the first mechanism does not transfer automatically to the second; the absence of the hybrid path in the second does not prove that it is useless.

## G-01. A real former path of kNN functions was found; the exact recollection “from a matrix into a function” is not yet fully localized

Causal check of the mechanisms: [E-01/02/03](05-small-discriminating-experiments.md). The historical origin and the quality are two open questions.

The primary chain of documents outside the repository:

- `C:/Users/usr01/Documents/xiigen/llm mvp/orchestrator implementation/PLAN-KNN-MATRIX-INTEGRATION-v1.md:5–26`: two source signals, transformer embedding 0.55 and lexical score 0.45; the omissions of the E15 normalization, of E18 and of the third E25 signal are described.
- `.../PLAN-KNN-MATRIX-INTEGRATION-v3.md:18–29,71–80`: two consumers are distinguished, `MultiSubPhaseRouterUnit → HybridRanker` and `GeneratedCapabilityFlow → TransformerEmbeddingKnnLogicalUnit.ScoreCandidates`. The text describes an unavailable trained classifier and the absence of normalization in both paths. This is a historical diagnosis, not a statement about a current malfunction.
- `.../experiment_knn_state.json:2–37,116–128`, date 7 May: the composition is already 0.45/0.35/0.20, E15/project-23 roots and E25; the connection of the classifier as `ILogicalUnit` and the accumulation of its examples are noted. This is a historical register checked below against the code; its word `proven` by itself is not a proof.

The found git line:

1. `dc1eed214d`: 5 May, BPE + predicates + HNSW in `KnnLogicalUnit`.
2. `10b665a67d`: the integration of positive experiment optimizations into the trainer, learned units and orchestrator.
3. `a98afb7ccf065bf626dcf619c57c1d30863df85b`: 7 May, compiled prompt, E15/E25 ranking, switching E18/E24/E51A to the corresponding paths.
4. `57ecddffdc`: the transfer of the training files from project 21 into `18.CapabilityTraining`; in the shown git stat the files trainer/units are moved without a change of content. This is a transfer of a project, and not a proven transfer of the algorithm “from a matrix into a function”.
5. `61d25ab5c7`: the comments were corrected: `Return the selected stored example output verbatim` instead of a claim of a new learned output. The shown diff changes the description, not the algorithm of choice.
6. In the current code the functions survived: [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):217–293. `git branch --all --contains a98afb7ccf` includes the current branch.

**Classification:** an existing historical and current hybrid route is confirmed. The version “all this code was lost in the transfer of the branches” is refuted for the listed commit. The version “the current RP01 does not use this route” is confirmed below. The **exact** lineage of the experiments named by Luba, wrongly evaluated as failures exactly because of being placed into a matrix, remains not established. These found families are candidates, not a substitute for her recollection.

The cheapest missing check: find one concrete old experiment ID/diff of the transfer by the already found documents and neighbouring refs, then link it with the late raw result. A new broad series of runs is not needed for this. No repair is recommended until this concrete donor is determined.

## G-02. In the successful E34V2 the weight of the mixing function was fitted; the current consumer uses fixed weights and another set of signals

Causal check: [E-02/02b](05-small-discriminating-experiments.md), experimental pending; the candidates and features inside the contrast are the same.

The human effect: the former algorithm could learn to give almost all the weight to the subject tags if they distinguished the right episode better. The current function of the choice of the capability does not fit this weight on the data: its coefficients are set in the code.

The old primary measurement: [E34V2 run of 30 April](../../../35.ExperimentsV2/results/E34V2-HYBRID-MATCHER/results/run-2026-04-30-001.json):5–17: `hit_at_1`, 0.7222 → 0.7778, relative +7.69%, `bestAlpha=0.10`, train 72 / val 18. [The late run of 1 May](../../../35.ExperimentsV2/results/E34V2-HYBRID-MATCHER/results/run-2026-05-01-001.json):7–17 contains the same result. These are primary saved JSON, not a number from the plan.

The old algorithm: [E34HybridMatcher.cs](../../../35.ExperimentsV2/Experiments/E34HybridMatcher.cs):88–112 combines the normalized BM25 and the maximum Jaccard over `FamilyCollapser` tags; lines 115–133 iterate alpha from 0.1 to 0.9 over the first half of validation. At alpha 0.1 the weights are BM25 0.1 and tag kNN 0.9. This is a tuning of the function on the data, although there is no neural DPO gradient in it.

An important limitation of the result: in `a91e9efcec:35.ExperimentsV2/Experiments/E34HybridMatcher.cs:28–35` the baseline is computed on all 18 val rows; `:41–52` alpha is tuned on the first half, enhanced is evaluated on the second. So +7.69% is not a clean paired effect on the same tasks. This is a concrete defect of the comparison in that version and not a basis for striking out the method. The later identical result in May does not correct the definition of the metric.

The current path: [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):181–203: embedding → HNSW candidates → `ScoreCandidates` → saved `example.Output`. In lines 225–238 the function uses a cosine-like vector score, lexical BM25 and the match of `PatternClassifier`; the exact formula: `vectorScore * 0.45 + normalizedLexical * 0.35 + patternScore * 0.20`. In :276–293 `TrainingVectorBuilder.NormalizeRoots` is used. Therefore this is **not the same algorithm** as E34V2 with tuned alpha and Jaccard tags, despite the common marker E34V2.

Classification: **a confirmed difference of the algorithms**; a possible loss of a useful tuning, but the causal link with RP01 is a hypothesis for now. Counter-evidence to the simple version “all the semantic processing was forgotten”: roots and the pattern signal are really present. Counter-evidence to the explanation of the current free generation: this selector is not called in it at all.

The cheapest discriminating question: on the same saved candidates and requests from the primary successful experiment, does the replacement of the fixed fusion by its tuned function change the choice? First the saved scores can be recomputed; if there are none, a separately permitted small call of the existing scorer will be needed. The conditional minimal repair is the transfer of only the confirmed function/parameters into its real consumer keeping the version of the space, not a replacement of the whole training.

## G-03. The structural kNN is a subject distance function, and not only a number of neighbours

Causal check: [E-01/03/15](05-small-discriminating-experiments.md), separately for the order of actions and C# AST, experimental pending.

The old E09 used five real-valued coordinates of the AST and HNSW, then voting: [E09ContextVectorKnn.cs](../../../34.Experiments/Experiments/E09ContextVectorKnn.cs):11–21,64–79. The new structural kNN keeps another set of features: node type, three parents, position, siblings, depth, scope, file ID and syntactic role. Its [StructuralKnn.cs](../../../12.SemanticCompiler/Prediction/StructuralKnn.cs):12–35 defines a special distance: a mismatch of the role costs 4, of the first parent 3, of the node type 2, of the second parent 2, of the third 1.5; the position and the depths add small penalties. Not all declared fields take part in the distance: for example FileId and SiblingCount are not used in this formula.

The route: `Train/TrainFromSource` saves the pairs “node context → next node” (:116–141); `Predict` computes this distance, takes the nearest ones and votes (:145–160). The history of the transfer to production: `27ae03266a` and `08ce8832c6` for structural/method/file-action functions. For method kNN Jaccard over `KindBag` is used, [MethodKnn.cs](../../../12.SemanticCompiler/Prediction/MethodKnn.cs):120–155.

This is real training of a memory of examples with a subject function. In the examined code the distance coefficients and k are fixed at creation; no gradient training of the distance, no LoRA projection of this function and no dynamic k policy were found here. This is a limitation of exactly these classes, not of all kNN of the project.

Classification: **a confirmed difference of representations and functions**. A possible benefit of such a structural donor for code tasks requires keeping the input AST and the right consumer. It does not get the subject/object relations of a sentence being translated automatically. The minimal refuting step is to check whether this function distinguishes the critical contrast of the needed domain before training; a conditional repair is possible only in the corresponding domain mapper, and not by adding the name kNN to RP01.

## G-04. In the capability path a lesson is distributed over branches and becomes the memory of a unit; the simulation of RP01 does without this composition

Causal check: [E-06/07/08](05-small-discriminating-experiments.md), experimental pending.

Now in [DefaultLogicalCapabilityTrainer.cs](../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs):524–543 every branch plan gives `TrainingText`, `ChosenText`, `RejectedText`, `TeachingVector`; then replay is added. After the training (:949–969) `BuildKnnTrainingCorpus` creates a corpus, and `TransformerEmbeddingKnnLogicalUnit.Train` builds a working retrieval function on the trained model. In :3481–3501 the training text, the **chosen output**, predicate IDs and domain tags get into the memory of the unit. The creation of `GeneratedCapabilityFlowFactory` is in :1067; here there is a path from training to the unit/flow registration.

Here there are two different effects: a change of the parameters of the model and the saving of correct answers in memory. `TransformerEmbeddingKnnLogicalUnit.Train` (:114–153 in the units file) computes embeddings and builds HNSW; its own manifest honestly states `LoraAdapterCount:0`, `DpoStepCount:0`. This does not mean that the passed model was never trained: the training is with the previous owner. The execution (:198–203) outputs the saved answer of the chosen example, not a freely composed text. Therefore the successful behavior of such a unit is a real result of the system, but separating the contribution of DPO from memory needs a separate contrast.

The current RP01 has a different concrete route: [CodeDocumentationSimulationDpoExperiment.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs):114–130 turns flat simulation pairs into exact token batches; :160–186 calls one LoRA trainer by minibatches. There is no call of `DefaultLogicalCapabilityTrainer.TrainAndRegisterAsync`, no creation of a capability corpus and no `ScoreCandidates` here. [Evaluation.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs):80–96 calls likelihood and direct generation. For EN→RU [ResearchCheckpointEnRuAdapter.cs](../../../27.TranslationDomain/ResearchCheckpointEnRuAdapter.cs):25–37 calls `_student.Generate`, keeping even an illegible answer.

**Classification:** a confirmed difference of the acting routes. The current free-answer result does not check the success of the former composition of unit/flow, memory and kNN functions. But the absence of the graph/unit decomposition does not by itself explain the small size of the LoRA gradient; this is a separate hypothesis about a useful system answer. Correct saving of a DPO triple does not mean its automatic decomposition into trainable sub-functions of the graph.

The cheapest future contrast: on one and the same frozen checkpoint and set of inputs compare the direct Student with the already existing capability consumer; separately keep the memory constant when comparing before/after DPO. Only this will distinguish “a useful route was lost” and “the parameters did not acquire the needed skill”. The conditional repair is to restore the proven consumer bridge if exactly it was ordered and its benefit is confirmed. No new graph framework follows from these facts.

## Where the boundary of determinism runs

The reproducibility of kNN does not make it useless. Training of BPE, filling of memory, fitting of alpha, neural change of embeddings and a fixed mixing function are different mechanisms. In the code that was read the following are established:

| Mechanism | What changes from the data | What is fixed | Real output |
|---|---|---|---|
| `KnnLogicalUnit` | BPE vocabulary and HNSW examples | hash buckets, weight predicate=2, k at creation | output of the nearest example |
| Structural/method kNN | memory of structural pairs | formula distance/Jaccard and voting | next class/type |
| E34V2 | index and tuned alpha | FamilyCollapser/Jaccard/BM25 formulas | ranked type of episode |
| Transformer capability | passed model + embeddings of examples | fusion 0.45/0.35/0.20, pattern rule, confidence transform | saved chosen output |
| RP01 simulation | permitted LoRA matrices | reference, tokenizer, domain prompt contract | token likelihood / free answer |

None of these mechanisms should be declared “all the kNN of the project”. The check of other domain learned distance/projection/negative-memory functions stays in the coverage map; this investigation is not enough to declare them absent in all branches.

## G-05. A new primary trace: the negative E07 did not check the declared addition of parent

By the pointer of the helper [E07StructuralContextToken.cs](../../../35.ExperimentsV2/Experiments/E07StructuralContextToken.cs):87–113,138–225,275–315 and the snapshot `88a880abf4` were read. The tier2 message says `ast_parent added`, but the learner uses one key `(BpeId, AstNodeType, AstDepth)`; parent/file/scope do not enter the decision. The BPE ordinal is applied to a map of uniform character positions, not to real token offsets. [Raw tier2](../../../35.ExperimentsV2/results/E07-STRUCTURAL-CONTEXT-TOKEN/results/run-2026-05-01-002.json):7–17 reports .1502→.131, −12.78% with this description. The snapshot of 7 May is confirmed; the exact build of 1 May is not established.

Classification: a source divergence of the description and the algorithm, a potentially wrong interpretation of a negative experiment. It is compatible with Luba's clarification, but does not establish a literal E07→kNN port. The recipient here is N-gram next-token, not the RP01 generator. Counter-evidence to an excessive conclusion: even a corrected structure may not help with a sparse memory. [E-03/03b](05-small-discriminating-experiments.md) change alignment and the parent key one at a time; quality effect experimental pending. Detailed sources: H-01 in [06](06-helper-findings-reconciliation.md).

## G-06. E51 confirms a different result of training: chosen predicates and route

The primary archived MD at `language_translate@f6032aff81f1f83de7c09cf9b9efe6b058dd12b9` report E51A overlap .205→1 and 100% trace on 13 V; E51B 100% on 4 TE and 2 CH. [E51A](../../../35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs):254–275: compiled prompt → domain → Jaccard neighbors → `best.RequiredPredicates`. :854–893 shows a familiar train CodeContext for all 13 V. [E51B](../../../35.ExperimentsV2/Experiments/E51BDynamicFlowMiniE2E.cs):210–240 really chooses subject/arbiter, but returns four substantive fields from `ExpectedHeldOutTraces`; :247 chooses a special branch by CH-ID. The diff of the chosen ref to HEAD of these two files is only license headers.

Classification: real saved positive results of a narrow memory/routing and a source limitation of the interpretation. Copying an oracle is not equal to training a generated Flow; a repetition of the context does not check unknown code. This is not a denial of the usefulness of kNN. The actual RP01 simulation does not call these experiment consumers. [E-06/07](05-small-discriminating-experiments.md) check unseen contexts, memory-label dependence, the real output supplier and ID invariance; experimental pending. The minimal correction depends on which consumer really must solve the task, and not on a replacement of the name PASS.

## G-07. The translation memory has additional functions that one DPO update does not create

[TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):70–114 keeps tokenizer corrections; :232–259: shared KNN, word/phrase/exact maps; :403–450 `TrainOnExample` writes chosen into the exact/signature/prefix/structure memory and word mappings. Gender alternate is an explicitly deterministic expansion of an example. The source confirms different recipients and mechanisms; the whole Execute/verifier/restore was not read in this pass, a successful separate EN→RU quality run is not tied to them here.

Classification: a confirmed presence of a domain memory and functions; its absence in the direct `ResearchCheckpointEnRuAdapter → _student.Generate` is a difference of paths. The causal benefit for the current EN→RU: experimental pending [E-08/09](05-small-discriminating-experiments.md). Counter-evidence to the simple version “connect kNN and everything will work”: a wrong memory/signature can copy an erroneous translation; a matched role/negation exam is needed. The conditional repair is only a confirmed bridge/representation, without declaring rule augmentation a training of LoRA.
