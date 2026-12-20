# DPO, LoRA, tokens and restoration of the state

Concrete paths that were read are compared here, not all historical implementations. The main historical neural anchor is v309; its saved weights are identical at the steps 25/50/75/88, therefore the positive numbers of the report do not become a reference of useful training. Details and primary files: [I-01](01-historical-experiments-and-comparability.md).

## D-01. The old trainer got a permission for all parameters, the current one only for the project LoRA

Causal check: [E-10/11/16](05-small-discriminating-experiments.md), experimental pending.

The old runner [Program.cs](../../../experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs):44–57 creates a model with hidden 64, 1 layer, FFN 128, 4 attention heads / 1 KV head, vocab 2 048, context 96. There `new LlmModel(cfg)` is called sequentially for the policy and the reference. There is no copying of the original policy into the reference in this route. The historical `Initializers.cs@a4297608f2:8–18` contains a common `Random(42)` and sequential samples; an identical config does not make both models one starting copy.

The old `DpoTrainer.cs@a4297608f2:107` calls `_optimizer.Step(_policy.Parameters(), lr:1e-5f)`. This is **the scope of parameters passed to the optimizer**, and not a proof of their change: the old skipping of backward is analyzed in I-01. Moreover, different random policy/reference allow a positive reference-relative margin even before training. This explanation is possible by the code; the source baseline margin of v309 was not measured in this investigation.

The current [simulation runner](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs):108–130 loads the saved parent, independently freezes the reference and captures `DpoProjectLoraRecipient`; :160 creates `CreateForProjectLora`. The saved reports show 39 unchanged base tensors and 16 changed permitted adapter tensors; for EN→RU 11 920 896 base elements and 53 248 LoRA elements are given. These are results that were read, not a new training.

Git boundaries: `8a8cad4a23` of 28 July connected LoRA to the live graph and backward; `1640de60c1ae0ccfc61f39f424bd0cbb922330e5` of 14 October strengthened exactly the LoRA recipient and the source-bound continuation. The current `DpoTrainer.cs:209–254` checks the boundary of the permitted parameters and the unchanged reference.

**Classification:** a confirmed difference of the model, of the parameterization and of the reference. A possible bottleneck is a narrow adaptation on top of an unfit base; this is a hypothesis, not a found single cause. The old v309 also constructed random models, therefore the explanation “earlier there necessarily was a ready pretrained base” is refuted by this anchor. The current cold-start owner [StartService.cs](../../../26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs):725–760 really creates `new LlmModel` and attaches LoRA. The RP01 experiment does not prove that exactly the rank, alpha or q/v coverage are chosen wrongly: there is no controlled comparison of these settings here.

The cheapest further check is to find a saved, really successful neural checkpoint with its source base and recipient; do not use v309 as such a checkpoint. Only after that does one contrast recipient/base make sense, keeping the data and the goal constant. The conditional correction is to change the confirmed bottleneck, and not base, rank, dataset and decoder at the same time.

## D-02. Tokenization and masks changed radically; the current path keeps the original answers

Causal check: [E-03/13](05-small-discriminating-experiments.md), experimental pending; different domains/consumers are not mixed.

Earlier in the [runner](../../../experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs):192–223 the strings were built as `Prompt + Chosen: + Chosen` and `Prompt + Rejected: + Rejected`. Then `RegexLikeWords` (:226–245) kept letters/digits/`_`/`-`, converted to lower case, a stable hash mapped the words to 2 047 buckets, `.Take(contextLen)` cut the sequence to 96. The mask was 1 on all kept positions, including the prompt and the different labels of the side of the pair.

The practical difference: the punctuation and the case of the code were lost, the two sides had different hints `Chosen`/`Rejected`, a long prompt could push out the answer itself. This is a bad basis for interpreting the preference margin as correctness of code or of translation. This research did not count how many v309 rows exactly were cut or collided by hash: the potential error channel is proven by the code, the frequency in the corpus is not.

The current route: [Materializer.cs](../../../18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs):14–19 → [LogicalDpoTrainingUnit.BuildBatch](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):2378–2380 → [DpoExactPairMaterial.cs](../../../11.DPO/Models/DpoExactPairMaterial.cs):32–46,64–87. The prompt and both answers are encoded as separate segments of one saved BPE; `Mask(PromptLength, ChosenLength, SequenceLength)` selects only the answer. The simulation runner :120–124 additionally checks the exact material, the sizes and the tokenizer identity before training.

Git boundary: `d81a2f29a6f3a13e591567ae0653d1878a996472` of 13 October: exact pairs and response-only targets. The old compact path still exists below `BuildBatch:2382–2398`, however the current simulation adapter explicitly requests `DpoExactPairMaterial.Version`; the presence of legacy code does not prove its use in this run.

**Classification:** a confirmed improvement of the preservation of the signal and an essential difference of the objective inputs. The hypothesis “RP01 still trains on the former hashed/cut words” is refuted in the route that was read. The subject AST/semantic vectorization from the former kNN paths is absent here: exact BPE keeps the text but does not add ready semantic relations.

The cheapest check in case of doubt is to read the already saved material receipts for a concrete pair and compare the target counts with the source text. A conditional repair is needed only in case of an actual inconsistency; returning the old cutting/hash for the sake of the old high metric is not justified.

## D-03. Mean likelihood was replaced by the sum of response likelihood; the training vector is still a multiplier

Causal check: [E-04/05](05-small-discriminating-experiments.md), experimental pending.

The old `DpoTrainer.cs@691d353116:185–216` returned the mean log-prob over the masked positions; :267–273 reduced the teaching vector to the number of non-zero coordinates and a multiplier from 1 to 2. In v309 `StepMany` is called, that is, even this vector multiplier does not take part.

The current [DpoTrainer.cs](../../../11.DPO/DpoTrainer.cs):1002–1016 chooses the response mask and `sumTargets=true` for exact material; :1068 returns `sum`, otherwise the mean. :1134–1140 uses the numerically stable softplus form of DPO. :864–873 normalizes the weights of the pairs and multiplies the gradient by `VectorSignal`; :1159–1165 still uses only the number of non-zero coordinates. For two vectors with the same number of active coordinates the multiplier is the same, regardless of *which* coordinates are active.

This means: the semantic teaching vector in this concrete trainer is not an input learned projection, does not train a kNN distance function and does not turn the pair into a sub-function. It regulates the strength of an already given text preference. Such a scalar is not a defect by itself: for ordinary DPO the policy sees the full prompt/response anyway. But it does not fulfil the stronger expectation “relations and roles from the vector must become separate learned skills”.

The current evaluator [Evaluation.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs):80–88 deliberately reports the **mean** response log-prob and at the same time keeps counts/sums. Therefore the training reward margin and the evaluation normalized margin differ by definition. In particular their absolute numbers must not be compared between tokenizers and lengths without restoring the number of target tokens.

**Classification:** a confirmed difference of the objective and a confirmed limited role of the vector; the influence of sums/length on the failure is a hypothesis. Counter-evidence to a lost update: the current `BackwardLogProbs:1088,1119` uses the scale for sum/mean and calls a real backward; the raw results confirm the changes of LoRA.

A cheap falsifier: by the already saved per-case scores check whether the sign/scale of the movement depends on the lengths and whether the sum gap differs from the mean gap. No new forward calls are needed if the corresponding score JSON are saved. A conditional repair of the loss is allowed only after a wrong contract is revealed; the model must not be mended by replacing the name of a metric.

## D-04. The version about a lost restoration of the state is limited by direct counter-evidence

A further behavioral check: [E-09/14](05-small-discriminating-experiments.md). Source-scoped counter-evidence does not replace a replay of another owner.

The old v309 runner :55–57 began each run with new policy/reference/trainer, and :96–97 saved only the policy checkpoint. No import of optimizer/RNG/previous checkpoint was found in this runner. The words `v307-plus-v308` in the name of the source denote the composition of the data; by themselves they do not mean a continuation of the weights of the previous version.

The current runner [CodeDocumentationSimulationDpoExperiment.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs):109 gets the actual C50 for EN→RU, :150–156 saves optimizer/RNG, :165–171 restores and compares the state, :183–186 continues the same trainer by minibatches. The saved EN→RU `scientific-result.json:10–22` contains `fullStateReopenedAndEqualLive=true`, `separateFrozenC50ReferenceUnchanged=true`, the new global step 100 and 16 changed LoRA tensors.

**Classification:** the hypothesis “in the whole current run the update was a no-op / the reference is shared / AdamW was not restored” is refuted within the boundaries of the artifacts and of the path that were read. This is not a universal proof of the absence of any checkpoint bug. A cheap next check in case of a concrete suspicion is to compare the already saved state files and their owner receipt, and not to rerun the whole training automatically.

## D-05. Data quality: technical integrity confirms a different level than substantive independence

Causal check: [E-12](05-small-discriminating-experiments.md), separately by the semantic laws of the domain, experimental pending.

The current C# result directly limits the held-out: new instances of the same parameterized templates; the independence of the semantic families is not established. In the [EN→RU authoring summary](../../../training-data/dpo/translation-en-ru/simulation-enru-500-v1/authoring-summary.json) 20 categories of 25 rows each and `category_basis` were read directly: organizational categories do not prove semantic independence. The origin of both new corpora is **simulation**.

The saved raw triples and different hashes do not prove that rejected is a useful close error or that 500 rows give 500 new solutions. This research did not read all 1 000 new rows and the whole old v309 corpus, therefore there is no general verdict “the data are good/bad”. The primary figures support only a limited conclusion about a small preference shift on close tasks and the absence of a useful free answer in the small panels.

A cheap discriminating step is to compare manually one pair on a concrete failed semantic contrast with its target tokens and the nearest training templates. If the signal does not distinguish the needed law, the conditional minimal repair is the pair/family itself and its held-out contrast; if it does, the cause is searched further in recipient/consumer. This is not a new program of mass retraining.
