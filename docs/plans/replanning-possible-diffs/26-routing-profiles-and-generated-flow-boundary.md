# 26. The training of a route profile, a DPO pair and a successful Flow are different results

16.10.2026. READ_ONLY_RESEARCH. The sources of core `259c61769c3c66c9353f70d3dd569da19682067b`, without a launch. This section continues the question about Unit/Flow and a hidden deterministic substitution; it does not declare every deterministic component an error.

## What RoutingTrainingRunner really trains

[RoutingTrainingRunner.cs](../../../26.TrainableRouter/Training/RoutingTrainingRunner.cs):19–35 passes trainingExamples to RoutingProfileTrainer and creates a Flow with BaselineKeywordCandidateGenerator. [RoutingProfileTrainer.cs](../../../26.TrainableRouter/Training/RoutingProfileTrainer.cs):32–72 collects for each ChosenUnitId a set of words from Prompt/TaskSlice/RequiredDirection/DomainHint. Repetitions are removed, frequencies are not kept. The threshold, prior and other metadata are taken from the registry (112–124); the training does not fit them. This is a real accumulation of features by labelled examples, but not a neural gradient and not a training of a negative contrast.

In [BaselineKeywordCandidateGenerator.cs](../../../26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs):36–63 the score equals the prior + the number of matched keyword substrings + fixed domain/direction boosts. The Flow checks the authority role of exactly the baseline candidate generator ([TrainableRoutingFlow.cs](../../../26.TrainableRouter/Training/TrainableRoutingFlow.cs):38–47); the name of the class does not hide this role. The route also has the confidence/score-gap gate (65–67). It must not be described as an unconditional choice of any first word.

### A concrete incompatibility of the train/query text

ProfileTrainer95–108 converts C#→csharp and .NET→dotnet before extracting the keyword. CandidateGenerator36 only brings the whole query to lowercase; there is no analogous conversion. Therefore the keyword `csharp` does not have to match the original text `C#`, although this is the same designation of the domain. The other prompt/metadata may contain the needed word, and the domain boost may compensate the difference. The frequency and the influence on the route are not measured. This is a narrow future check of identical designations, not a reason to rewrite the scorer as a whole.

The StopWords filter removes before/after and a number of verbs. In one domain this may reduce noise, in another — remove a law of the order of actions. Since the score uses a substring, and not a token-boundary match, a match of a part of another word may also add a hit. The effect is determined by concrete profiles and competing units; a general accuracy does not follow from this reading.

## Where the routing DPO pairs come from

Runner39–84 first evaluates evaluationExamples. The correctness counter compares the really chosen Unit with the expected one. But a separate DecisionRecord63–78 writes the expected ChosenUnitId for the accepted route, and forms the other candidates relative to this expected label. This may be useful correction material, and not an exact journal of which Unit the Flow really chose. These two fields must not be used interchangeably in the analysis of errors.

Then [RoutingDpoPairBuilder.cs](../../../26.TrainableRouter/Training/RoutingDpoPairBuilder.cs):19–36 chooses the most highly scored alternative candidate and creates the texts chosen/rejected. Rejected contains an explicit `[WRONG: ...]`. **This runner itself does not pass the obtained pairs back into the optimizer:** they are returned in the result together with profiles/cases. The feedback not found here does not prove the absence of all external consumers.

Since the pairs are formed from evaluationExamples, a future downstream that trains them must stop counting these same cases as an independent exam. A real such repeated training is not established in this research. An important already existing counterargument to the mixing: [CodeDocumentationRepositoryOwnedDpoTrainingModelServerClient.cs](../../../26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedDpoTrainingModelServerClient.cs):35–39 requires empty routing Cases/DpoPairs and exactly one RepositoryOwnedDpoPair. These are separate contracts; the routing builder is not declared the source of the current simulation500.

## What PASS means for GeneratedCapabilityFlow

[DefaultLogicalCapabilityTrainer.cs](../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs):7282–7335 contains a factory: at an allowed UseLearnedUnitWhenAvailable a Probationary-or-better retrieval unit is chosen; at its absence UniversalNineNodeDevelopmentFlow is used. In 7373–7396 the input is compiled, the CanonicalText is passed to the found Unit. This is a real call of the memory, not a return of a training receipt only.

After a non-empty successful output Flow7440–7470 sets the summary 0→1 and Verdict=PASS, translates the stored output through CapabilityResultTranslator and returns it. Here this PASS means a completed execution and a non-empty result. The method does not conduct an independent subject exam or a before/after quality comparison. A successful Flow by itself does not prove that the learned ranking became more accurate, that the Unit expressed new knowledge by its text or that the Flow learned a correction of an intermediate state.

In this Flow there is one called retrieval Unit. The full declared trainable many-to-many composition must not be transferred to it only by the interface ILogicalFlow. Other topology/flow implementations exist and require a separate analysis. The direct RP01 TextGenerator, on the contrary, does not call this Flow — [03](03-hybrid-units-and-domain-representation.md), [12](12-student-update-to-generation-path.md).

**A checked counter-evidence to a substitution of the text:** then [CapabilityResultTranslator.cs](../../../18.CapabilityTraining/CapabilityResultTranslator.cs):56–87,118–137 is read. This call keeps `knnOutput` and adds annotations if needed; at a non-empty output it does not replace it by a fixed answer. Therefore the hypothesis "in this current Flow the useful stored output is thrown away entirely by the translator" does not correspond to this code. The presence of added focus/prompt lines is still not acquired knowledge of the Unit.

## Small future contrasts

1. On one saved profile set C#/csharp and .NET/dotnet variants of an identical request. Record the hits, domain boost, score-gap, refusal or the chosen Unit. First check the actual loss of the feature, then the quality of the route on cases marked in advance. Do not change other words/metadata.
2. For the influence of negative examples keep the same positive profiles and define in advance an independent set of competing-unit cases. In a separate future variant enable only a trainable correction by exact routing pairs, do not change the extractor and the evaluator. A pair must not at the same time remain heldout. The presence of a pair without a call of its consumer is not counted as an executed training.
3. For the Flow compare two saved Unit states at the same compiler/factory/input and assess the content correctness of the actual output. PASS/0→1 separately from the quality. Assess the stored output and the added translator annotations separately: a statement in an annotation does not prove the presence of this ability in the learned answer. The branch of keeping the output is read, but the whole metadata parser of the translator is not audited separately.

There are no experiments. This file establishes the limits of three concrete mechanisms and of potential distortions; it does not declare any of them the cause of the failure of the neural RP01 without an observed consumer.
