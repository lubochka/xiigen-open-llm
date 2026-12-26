# P11.1 / P11.2: the performed check of the real autograd

18 October 2026. **Both breaks are confirmed on the current TensorCore.** Embedding does not pass the gradient into the trainable Weight; Linear does not pass it into the trainable Bias, although the weight path works. The isolated executable B adds only the corresponding backward link and gets the expected gradients at a bytewise identical forward. These are two component comparisons in one launch; training and the subject quality were not measured.

| Subcase | Native A after loss.Backward() | Executable B | Check of B by finite difference |
|---|---|---|---|
| P11.1 Embedding, IDs `[1,1,2]` | Weight is absent from the loss graph; `Grad=null` | Weight is reachable; grad `[0,0,4,1,-2,4,0,0]` | 24/24 coordinate×h; max abs error 0.000238422 |
| P11.2 scalar bias, 2 positions | Weight reachable, grad `[5,-5]`; Bias unreachable, `Grad=null` | Bias grad `[-1]`, weight unchanged | Bias 3/3; max abs error 0.0000447034 |
| P11.2 vector bias, 2 positions | Weight grad `[5,-5,-5,10]`; Bias unreachable, `Grad=null` | Bias grad `[-1,3]`, weight unchanged | Bias 6/6; max abs error 0.0000745057 |

In A the missing gradient is not replaced by zero: the abs/rel error for the absent Tensor are null, and the reachability failure is recorded separately. There is no checked sign for it; `aSignMismatch=0` in the summary means the absence of comparable values, and not a sign agreement. The repeated ID in B sums two upstream contributions; the unused rows0/3 have existing zero gradients. B has the right signs on all checked coordinates.

The Weight control of Linear passes 18/18 in A and B; the values match exactly. The maximal abs error of the vector weight 0.000357632 is above the separate abs tolerance, but it passes the preselected rel tolerance. All 17 checked coordinates have a stable sweep of three h. In each active case the output A/B is bytewise identical; the numerical A/B matched too. Raw: [cases.json](cases.json), [coordinates.json](coordinates.json), [summary.json](summary.json).

Frozen Embedding Weight and frozen Linear Bias keep `Grad=null` in both arms. In the frozen-bias and biasless controls the weight gradient stays as expected. A separate native direct-leaf `Sum(Multiply(...))` reaches the trainable leaf and returns the oracle: this is a positive control of the working autograd. [controls.json](controls.json).

## What exactly was executed

HEAD `7be28a0d24937e3100af8ffa7701518e1022745c`. The existing Release TensorCore.dll SHA-256 `2d366af5850d81e71ccf2666c79a2f9299be8c59847df33824842cb64c439912`. Before the measurement six checksums of the PDB documents passed against the current Embedding.cs, Linear.cs, Parameter.cs, Module.cs, Tensor.cs, TensorOps.cs; the PDB identity matched the DLL; the hash of the loaded DLL matched the checked one. [native-provenance.json](native-provenance.json), [environment.json](environment.json).

A calls the native Embedding.Forward or Linear.Forward, then the real `TensorOps.Sum(TensorOps.Multiply(output, fixed_upstream))` and `loss.Backward()`. B also calls the same native forward. For Embedding it links the obtained output with Weight and executes the scatter-add callback; for Linear it links the existing expanded-bias child with Bias and executes the reduce-sum callback. The real Add, MatMul, Transpose and weight backward are not replaced. The real Tensor autograd walks the graph; the analytical oracle is never assigned to the measured Grad. B is an experimental implementation in [harness](harness/Program.cs); production is not fixed.

The shapes and all numbers are registered in [inputs.json](inputs.json), the conditions in [preregistration.md](preregistration.md). Freeze was performed `2026-10-18T14:43:21.2235430Z` before build/run. Float32 forward/loss/gradient; sweep h `{1e-2,3e-3,1e-3}*max(1,abs(theta))`, abs `3e-4`, rel `5e-3`, tiny `1e-7`; the condition abs OR rel. There is no separate float64 runtime in this package. The random initialization of the layers is overwritten by fully set numbers before forward; there are no stochastic operations in the measurement.

## Cost, accuracy and structure

| Group | Observation |
|---|---|
| Speed | Updates=0, the training speed and time-to-quality N/A. One loop of 1000 operations after 100 warmup per arm: Embedding A/B 3.3722/5.9272 μs, scalar Linear 7.3997/6.1750 μs, vector Linear 5.9923/6.5958 μs. The operation includes forward, scalar loss, backward and a reset of Grad; B additionally includes reflection hooks. These are single series of the harness; a faster scalar B does not prove a speed-up of the product, and A with a lost gradient is not full fast training. |
| Numerical correctness | The expected derivative in B is reached; the unchanged weight control and the frozen controls pass. The subject accuracy of documentation/programming/translation is not measured. The mechanisms are not named domains. |
| Memory | Harness WorkingSet and the lifetime peak at the end: 39.015625 MiB. The scope is only this process, all cases together; not the independent A/B peaks and not the whole group of build/the computer. The managed allocations of each timing series are kept in raw. VRAM N/A, there are no GPU calls; tokenizer/checkpoint/index/optimizer were not created. |
| Layers/levels | LlmModel was not created: model total/trainable layers N/A. By the separate rule of components, in each case one Embedding or Linear Module; trainable scalar parameters by flags:8/3/6 for the active Embedding/scalar/vector, 0/2/4 for the frozen controls. The flags A/B are identical; the reached leaves differ according to the table. Unit/Flow levels N/A, Unit/Flow were not created. |

Build of the harness only: exit0, 4.125 s, warnings/errors0. Run: exit0, 0.537 s; the internal measured duration of the process about 0.274 s. The full cost of the author's preparation and of all background processes is not measured. [The exact commands and exits](command-receipts.json), [build.log](build.log), [run.log](run.log), [timing-memory.json](timing-memory.json). The process preflight found no processes by the registered filter; other processes were not stopped.

## Where this can affect training

The read-only map of the current calls: [source-caller-map.md](source-caller-map.md). The public Trainer.TrainSupervisedNextTokenStep chooses the parameters with RequiresGrad=true and uses LlmModel.Forward→Embedding. Consequently, the break hinders exactly the training of the embedding when this leaf is intentionally trainable. For the checked ContinuousLearning SFT caller LoRA is applied first, freezing the base; this is not the same recipient. The RP01 adapter baseline also uses the ApplySeeded/frozen base. In the checked LlmModel, the attention and FFN Linear are created with useBias:false. Therefore these two component defects **are not proven as a cause of the quality of the current RP01**. Another supported bias-training consumer is not established in this package.

The next possible training is a separately assigned P11.4 with an explicit trainable embedding and the same A/B material, to check the real parameter update, then its own TEST output. For bias a concrete consumer is needed first that uses bias=true and trains it. No results of such training are claimed here.

The executor `/root/p86_native_mask_experiment`; requested `gpt-6-astra/ultra`; the runtime model is not attested. The full card P11 is read; the metric and the previously read applicable skill/strategy requirements were reused. The independent review is not yet performed. Production/the old runs/datasets/checkpoints did not change; tests/CI/coverage, training, git commit/push were not launched. 51 data rows are not 51 independent experiments.
