# The teaching vector: what really reaches the present optimizer

Date: 2026-10-16. READ_ONLY_RESEARCH. Core `259c61769c3c`, planning `959e3eb11c95`. The sources and the helper N26-B are read; its numeric proxy was not started here. There are no new product changes.

## The main conclusion in human language

The present RP01 really passes the teaching vector into DPO. But the trainer uses only **the number of its active coordinates**, turning it into a weight of the example from 1 to 2. The assignment of the coordinates, the sign and the size of the active value in this additional channel do not determine the direction of the change of the parameters.

This does not mean that the Student does not see the meaning of the training pair at all: the exact texts prompt/chosen/rejected are passed separately through tokens and masks. In question is exactly the promised additional role of the semantic vector, and not the existence of text DPO.

## The confirmed chain of the current RP01

1. [CodeDocumentationSimulationDpoExperiment.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs), lines 114–124: three texts are converted into `LogicalDpoPreferenceExample`, then into exact prepared batches. A separate TeachingVector is not set here.
2. [LogicalDpoPreparedBatchMaterializer.cs](../../../18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs), lines 14–20: the existing `PrepareExecution` is used, and not another trainer.
3. [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs), lines 1711–1745: at the absence of a vector `TrainingVectorBuilder.Build(preference.Prompt)` is called. The vector is copied; to each created `DpoVectorBatch` the weight **1** is assigned.
4. [TrainingVectorBuilder.cs](../../../23.SemanticCompilerAdapter/TrainingVectorBuilder.cs), lines 19–22, 47–61: in this overload the root dictionary is built for a separate prompt. This differs from the overload with a common dictionary and from the variant `DevelopmentPromptCompilation`. In this trainer the location of the coordinates later collapses into their number anyway.
5. The simulation runner `:183–186` calls `trainer.StepVector(selected, step, timing)` once per chosen minibatch.
6. [DpoTrainer.cs](../../../11.DPO/DpoTrainer.cs), lines 864–904: the relative weight of a pair is multiplied by `VectorSignal`; this coefficient multiplies the DPO derivative. All pairs are accumulated until one optimizer call (`:907–923`). `VectorSignal :1159–1165` counts `abs(value)>1e-6` and returns `clamp(1 + activeSlots/60, 1, 2)`.
7. `ApplyOptimizer :1218–1224` passes the allowed recipient bindings to [AdamW.cs](../../../04.TrainingLoop/Optimizers/AdamW.cs), lines 72–106. Present are the moments, their correction, the normalization through the square root of the second moment and a separate weight decay.

A simple source counterexample: at an identical number of active coordinates a permutation of these coordinates or a change of their signs does not change `VectorSignal`. This is a consequence of the formula, and not an executed test. The vector does not choose different LoRA recipients in this branch.

## What the new remark of the helpers specifies

The helper `26-NEW-ADAMW-SCALE-CANCELLATION-2026-10-16.md` correctly separates a shortcoming of the representation from a property of AdamW. At zero moments one common positive gradient multiplier almost cancels between the first moment and the root of the second: at a gradient substantially larger than epsilon a doubling of the gradient does not mean a doubling of the parameter step. This is **not an error of AdamW**.

However one must not transfer this unconditionally to any batch. In the real RP01 the contributions of several pairs are summed. Different coefficients of the pairs may change the direction of this sum; the history of the optimizer, a change of the coefficients between steps and small values near epsilon are also essential. Therefore the conclusion "the teaching vector does not affect the present training at all" is not proven.

Unknown are the distribution of activeSlots of the actually prepared present batches and the corresponding per-pair gradients. The saved metrics without these observations do not show the degree of the compensation. One must not compute a new proxy and call it an observation of the Student.

In this concrete preparation the weight of each batch equals 1. So the remark about the lower bound `max(0.01, Weight)` by itself does not explain the current Main500: no zero input weight is found here. For other callers the question remains.

## A separate trap of reading the indicators

In the exact path the loss is summed with the coefficient `vectorWeight × vectorSignal`, and RewardMargin and Accuracy — only with `vectorWeight` (`DpoTrainer :909–913`). Therefore a change of the composition/density of the vectors may change the scale of the training loss without a comparable change of the other metrics. A decrease or growth of such a loss between different corpora is not by itself an improvement or a worsening of the answers.

## What to check later and what should not be corrected at random

A future limited experiment must separate three interventions: the common scale of all examples; the relative weights of different examples; the actual meaning of the semantic coordinates. For each keep one B0, identical pairs, tokenizer, masks, reference and optimizer schedule. Compare the direction and the size of the change of the allowed parameters, then identical subject answers. Account separately for the first step with zero moments and the continuation with accumulated moments.

If only the norms of the gradients changed, and the answers did not, a mechanical effect is obtained, not a gain of ability. If an identical number of coordinates gives an identical contribution at a different domain meaning, this confirms the limitation of the additional channel, but does not justify an arbitrary increase of the learning rate. The design of the experiment is only described here; a separate allowed executor will execute it.

## The link with the general hypothesis

A concrete discrepancy is found between a rich semantic representation and its actual use in the training. It acts in the read RP01 path. But its causal contribution to the absence of a coherent answer is not yet singled out among the random B0, the frozen output head, the composition of DPO and the small number of updates. The comparison of the historical head-only learning and the present q/v-LoRA is in [25](25-historical-neural-learning-donor.md); these differences must not be merged into one inseparable repair.
