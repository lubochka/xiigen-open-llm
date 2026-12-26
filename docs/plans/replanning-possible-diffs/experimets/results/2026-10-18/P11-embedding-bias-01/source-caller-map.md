# The exact sources and the limit of the caller evidence

A read-only reading of the current HEAD `7be28a0d24937e3100af8ffa7701518e1022745c`. Not one listed trainer/model path was launched by this package; runtime only at the isolated TensorCore components.

| Source | Link and boundary |
|---|---|
| `00.TensorCore/Layers/Embedding.cs:36–55` | Forward copies the Weight rows into a new Tensor without RequiresGrad/Children/BackwardFunc. Native A confirmed the absence of a path to Weight. |
| `00.TensorCore/Layers/Linear.cs:47–87` | Forward performs Transpose→MatMul→Add; ExpandBias returns a copy. The comment about accumulation through RegisterParameter is not confirmed by the actual autograd: bias Grad null. |
| `00.TensorCore/Layers/Parameter.cs:17–21` | The constructor sets RequiresGrad=true. The harness explicitly fixed the flags after the deterministic values. |
| `00.TensorCore/Core/Tensor.cs:64–102` | The real Backward walks Children in topological order and calls BackwardFunc. The reachability from the scalar loss to the leaf was measured; not only the presence of numbers in Grad. |
| `00.TensorCore/Core/TensorOps.cs:38–67, 100–139, 507–527` | Add/Multiply/Sum register the real links; the loss and its backward are used in A/B. |
| `04.TrainingLoop/Trainer.cs:67–145` | The public TrainSupervisedNextTokenStep chooses the RequiresGrad parameters, does model.Forward, BackwardLoss, clip, optimizer.Step. If the embedding is left trainable, the chosen break hinders its gradient; this full step was not launched in the package. |
| `04.TrainingLoop/Trainer.cs:168–185` | The pretraining API also chooses the RequiresGrad parameters. The presence of a route is not performed training. |
| `03.TransformerModel/LlmModel.cs:104–109, 219–241` | Creates Embedding and calls it before the blocks; the lmHead Linear has useBias:false. |
| `14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:19–31` | ProductionSupervisedTrainingStepExecutor really calls TrainSupervisedNextTokenStep. |
| `14.ContinuousLearning/Training/IncrementalTrainer.cs:488–507` | Before the active incremental training it applies LoraApplicator.Apply to session.Model. |
| `10.LoRA/LoraApplicator.cs:475–476` | Apply sets BaseParameters.RequiresGrad=false. A frozen embedding must not get a gradient; the isolated frozen control reflects this. |
| `14.ContinuousLearning/Training/CodeDocumentationRepositoryOwnedPreparedBaselineJournal.cs:826–842` | The RP01 prepared-baseline restore with a LoRA config creates LlmModel, applies ApplySeeded, then loads the checkpoint. This conditional source path is separate from a hypothetical full trainable embedding. |
| `03.TransformerModel/Layers/CausalSelfAttention.cs:62–65` | The q/k/v/o projections are created useBias:false. |
| `03.TransformerModel/Layers/SwiGLUFeedForward.cs:28–30` | gate/up/down projections are created useBias:false. |

So, P11.1 applies to an intentionally trainable embedding. On the checked LoRA path the base is frozen. P11.2 applies to Linear(useBias:true), but the checked LlmModel does not create this bias branch. An ordinary subject consumer with a trainable bias is not established; there is no global proof of the absence of such a consumer. Documentation/programming/translation stay future subject checks, not domains reached by the current experiment.
