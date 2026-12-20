# N33: the gradients Embedding/bias and the first supervised step

16 October 2026. `READ_ONLY_RESEARCH`. The primary C# is read at core `019cb5a43e2fb817d4353c4218f6d5a90342ea0c`. The difference of this SHA from the previous `32ac6e741c` touched only research Markdown. Neither the code nor the runtime was changed by this research; there was not a single new launch.

## What is confirmed and what must be narrowed

**Embedding really copies the values without a backward-gradient path to its own table.** The expansion of the bias of an ordinary Linear works similarly. These are real limitations of the general training of these parameters. However in RP01 the base is frozen, and the main Linears use `useBias:false`: these two defects do not automatically explain the failed q/v LoRA experiment.

**The general supervised API with a positive warmup does not pass the first step because of a zero LR. But the found production caller already bypasses this condition by setting `WarmupSteps=0`.** Calling the whole incremental SFT blocked would be wrong. One pretraining example proposed by the helpers additionally has an inadmissible configuration and does not reach the checked condition.

## 1. Where the derivative is lost

[Embedding.cs:39](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Embedding.cs:39) copies the rows `Weight.Value.Data` into a new array and returns an ordinary `Tensor`. [Tensor.cs:39](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:39) by default creates it with `RequiresGrad=false`; there are no `Children` and `BackwardFunc` leading to Weight. The traversal of [Backward:64](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:64) cannot discover an absent link.

Registering a parameter in [Module.cs:18](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Module.cs:18) only keeps it in a dictionary. It does not add a derivative. Therefore the comment in [Linear.ExpandBias:84](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Linear.cs:84) that the bias gradient supposedly accumulates through `RegisterParameter` does not correspond to the registration mechanism. Copying the bias also returns an unlinked Tensor.

[AdamW.cs:79](C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamW.cs:79) skips parameters with `Grad == null`. For a fresh parameter that gets a signal only through these Forwards, a path to the gradient is absent. If someone separately wrote Grad manually, the behaviour of the optimizer will be different; the general conclusion "the parameter cannot be changed at all" is not made here.

A prediction of a future check: the sum of the output for IDs `[3,3,1]` must give each coordinate of row 3 the derivative 2, of row 1 — 1. For a Linear with two zero input rows the sum of the output must give the bias derivative 2. These are analytic expectations, not native results obtained here. Checking only `output.Grad` is not enough: exactly the gradient of the original parameter is needed.

## 2. Reachability in the current model and in the history

[LlmModel.Forward:225](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:225) really calls this Embedding. For an assumed training of the whole base from zero its disconnected derivative is essential: the other matrices may train, while the table stays the same. This is not a statement that training with fixed embeddings is impossible altogether.

An addressed search of `new Linear(` in C# outside Tests found eight creations in the ordinary Transformer chain; all are explicitly `useBias:false`. A live biased consumer is not found here, therefore the bias remains a conditional defect of the API. A search of exact calls of `TensorOps.Slice/Concat/Unsqueeze/Gather` outside Tests gave no matches; this is a narrow text check, not a proof of the absence of any indirect or external calls. Their generic backward must not be declared the cause of the current RP01 without a calling chain. The differentiable attention/DPO operations are considered separately in [41](41-current-dpo-gradient-chain-source-review.md) and [47](47-current-attention-backprop-and-position-contract.md).

The read versions of Embedding and Linear from the local refs `DesignToCode` and `language_translate` contain the same copies without backward. Their Trainer has no `TrainSupervisedNextTokenStep`. Therefore embedding/bias are inherited limitations, and not a proven new regression at the transfer into RP01. This is consistent with the fact that the old successes could train other matrices, a separate ProbeNeuralNetwork or a discrete memory. The historical successes are not cancelled.

## 3. The zero LR: the class and its production caller diverge

[TrainingConfig.cs:17](C:/Projects/llm_mvp_core/04.TrainingLoop/TrainingConfig.cs:17) sets `WarmupSteps=100`. [CosineWithWarmup.GetLr:28](C:/Projects/llm_mvp_core/04.TrainingLoop/Schedulers/CosineWithWarmup.cs:28) returns 0 at step 0. [Trainer.TrainSupervisedNextTokenStep:125](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:125) first does backward/clip, then rejects LR<=0, clears the gradients and throws an exception. The control does not reach the optimizer and the increase of `_supervisedStep`. This is a property of a direct call with the defaults and fitting inputs.

But the found chain [ProductionSupervisedTrainingStepExecutor:27](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:27) gets the Trainer from [IncrementalTrainingSession.Build:403](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainingSession.cs:403). There it is explicitly written:

`var perCallConfig = trainingConfig with { WarmupSteps = 0 };`

Then a Trainer and a new AdamW are created. [IncrementalTrainer:505](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:505) applies LoRA, and [658](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:658) calls the supervised executor on the training examples. So the direct API defect is not equal to a blocking of this production route. This path of adapter training also cannot, without a change of the contract, be considered a full pretraining of the base.

A new Trainer has `_supervisedStep=0`, and there is no public restoration of this counter in the read class. But Build at the same time creates **a new optimizer**, and not just a new scheduler with kept moments. Therefore the proposed helper contrast "a new Trainer, the former optimizer" checks an isolated property of the class. To explain the production continuation, one must establish the whole sequence of restoration and the intended boundary of the sessions. Now this is a conditional hypothesis, not a found incident of a training reset.

## 4. Pretraining and a wrong configuration of a future probe

[Trainer:238](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:238) in pretraining allows LR=0, calls the optimizer, increases CompletedSteps. At finite values the counter/moments are updated, but the LR multipliers give a zero movement of the weights. This may be an ordinary first point of warmup and does not mean that all subsequent steps are useless. The step count and the number of non-zero changes of the weights are different indicators.

In `33-MICRO-AUTOGRAD-WARMUP-AND-LEARNING-IMPACT-2026-10-16.md` `TotalSteps=1, WarmupSteps=100` is proposed. [ValidatePretrainingConfiguration:302](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:302) rejects WarmupSteps>TotalSteps. Such a launch will stop before observing the zero optimizer step; it cannot be counted as a confirmation of N33-D.

For a future minimal mechanical example an agreed pair `TotalSteps=1, WarmupSteps=1` with correct batch/seq/context is admissible, or an observation of the first step of a longer admissible configuration. This is a proposal on the setup; nothing was launched and the settings were not changed. A zero LR does not guarantee the preservation of the weights at a NaN gradient: the arithmetic `0×NaN` separately requires a finite limit, which was not measured by this reading.

## A future check without mixing the factors

1. Separately check the derivative of Embedding and of the bias by the analytic expectation and a finite difference. Do not present the appearance of a gradient as an improvement of the language.
2. Separately match the direct SFT API with the defaults and the really configured incremental caller. Record the **effective** config, and not the original object before `with`.
3. For an experiment of training the base, allow and list its trainable parameters in advance, fix a positive LR in both arms. Change only the link of Embedding; measure train/heldout NLL, real free answers, errors and the full cost.
4. For the restoration hypothesis first find the actual session lifecycle and the saved model/optimizer/scheduler artifacts. Do not create an artificial reset for the sake of proving that it happens for the user.

Three inputs of N33 are considered: `33-NEW-AUTOGRAD-EMBEDDING-BIAS-AND-SUPERVISED-WARMUP-GAPS`, `33-NOVEL-AUTOGRAD-REACHABILITY-EMBEDDING-AND-BIAS`, `33-MICRO-AUTOGRAD-WARMUP-AND-LEARNING-IMPACT` of 2026-10-16. The reference of the second file to a separate `REACHABILITY-AND-SFT-EXPERIMENT` appeared in the next intake and requires its own reading. The old helper instructions on the roles and on the ban of writing core reports do not override the present research order of the user.
