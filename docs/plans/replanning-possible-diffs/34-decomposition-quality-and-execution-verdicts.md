# Decomposition and quality control: the choice of a function, its execution and PASS are different facts

Date: 2026-10-16. READ_ONLY_RESEARCH, core `259c61769c3c`. A comparison of the helper E32/E39 by the primary sources and the saved JSON. No new launches.

## E32: a useful kNN result and another product mechanism

[E32EpisodeDecomposer.cs](../../../35.ExperimentsV2/Experiments/E32EpisodeDecomposer.cs), lines 43–74, compares a constant median of the number of subtasks with a vote of the three nearest examples by family tags. [The saved result](../../../35.ExperimentsV2/results/E32-EPISODE-DECOMPOSER/results/run-2026-05-01-001.json) contains 72 TRAIN and 18 VALID: 9/18 → 10/18 exact answers. A tolerance of the error ±1 gives a separate 0.9444. One additional right answer is a real limited positive result of this panel, not a universal "+11% of planning quality".

[EpisodeCorpusLoader.Expand](../../../35.ExperimentsV2/Infrastructure/EpisodeCorpusLoader.cs), lines 182–192, unfolds the original episodes into variants of wordings and does not keep the GroupId. E32 divides the rows, and the fallback split groups only by the task type (`:17–36`). An isolation of the original episodes is not provided. The full list of the old train/valid IDs was not restored here and the experiment was not repeated.

In the present [EpisodeDecomposer.cs](../../../15.OrchestratorModel/EpisodeDecomposer.cs), lines 15–53, there is no such kNN. There is a fixed table of upper limits by TaskDomain and a split of the text by conjunctions. An important correction to the helper title "replaced by a constant": **the returned number is not always a constant**; it is the number of obtained parts limited by the table through `Take(targetCount)`. If there are more parts, the tail is not merged with the last part in this method, but cut off. This is a separate conditional risk of a loss of the goal.

`SplitByConjunctions :58–71` checks the independence of the second segment only, then accepts all parts or the whole original text. The accuracy of the count prediction from E32 must not be transferred to the semantic completeness of such a split. In [UniversalNineNodeDevelopmentFlow.cs](../../../21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs), lines 799–829, a real reflection bridge to the concrete `OrchestratorModel.EpisodeDecomposer` is found; the question is wider than one uncalled class. The fact of a call in a concrete historical process was not reproduced here.

## E39: the list of checks is chosen more usefully, but the completeness norm is not reached

In [the saved E39](../../../35.ExperimentsV2/results/E39-QUALITY-ORCHESTRATOR/results/run-2026-05-01-001.json) the F1 of the choice of checks grew from 0.7801 to 0.9378. At the same time recall=0.911 at the declared requirement ≥0.95, only 13 cases, `should_scale_up=true`, but `passed=true`.

This is explained by the code: [E39QualityOrchestrator.cs](../../../35.ExperimentsV2/Experiments/E39QualityOrchestrator.cs), lines 68–70, keeps the failure of recall as `ShouldScaleUp`. The common [ResultTypes.cs](../../../35.ExperimentsV2/Core/ResultTypes.cs), lines 53–69, counts `Passed` only by the gain of the main metric ≥5% and checks it first in `NextAction`. Therefore PASS does not mean the fulfilment of all declared requirements. The real improvement of F1 is kept at the same time; it can be neither denied nor extended to a guarantee of the quality of an answer.

## The product checker and the found consumer

[QualityOrchestrator.cs](../../../15.OrchestratorModel/QualityOrchestrator.cs), lines 16–29, lists a set of checks, but the method `Check :34–50` checks only the non-emptiness, the length of the string and the presence of the substring `return` for CODE_SERVICE. It does not execute the listed checks of the subject correctness. Consequently, the old F1 of **choosing** the checks is not a proof of their **execution**.

The primary comparison extends the helper, which left the concrete binding open: `UniversalNineNodeDevelopmentFlow.cs :837–857` loads the type `OrchestratorModel.QualityOrchestrator`, creates it through Activator and calls `Check`. At the absence of the type, a failed result or some exceptions the bridge returns null (`:843–851,859–862`). Not all exceptions are swallowed: heavy system errors are separately excluded from the allowed filter (`:865–885`).

For this concrete bridge `RunQualityArbiter :743–750` turns null into the string `quality=passed`. The returned `quality=failed[...]` also remains a text of the transformation with empty warnings. The node appends it to CurrentIdea and returns a successful envelope (`:63–97`). After a check of the structure and the identity of the nodes the flow forms `PASS` with the metric `executed_node_count` (`:265–359`).

**The meaning:** here PASS confirms the passing of the stations. From it one must not conclude that the subject check took place and that its result was positive. A quality failure is not turned into a separate refusal exactly in the read branch. This is a source-chain finding, and not a reproduced launch with a bad answer.

## The link with RP01 and the next distinguishing experiment

This path belongs to the universal development flow. No proof is found that its PASS was used as a scientific verdict of the present C#500/ENRU500. Therefore it is not declared the cause of the zero free answers or of a happened publication of bad weights.

For a future check of the decomposition several tasks with a number of independent requirements above/below the table limit are enough, separately from the quality of the count prediction. Count the kept/lost requirements and the actual cost of the subtasks. For the quality branch match separately a valid answer, a knowingly wrong long text with `return`, a refusal of the checker and an unavailable bridge; observe not only the text, but the decision of the next consumer. These scenarios are described, but not implemented and not started.

The positive E32/E39 remain evidence of local functions on their panels. The difference of the present path and the insufficient interpretation of the general PASS are independent questions; they do not require a general refusal of deterministic limits or of kNN.
