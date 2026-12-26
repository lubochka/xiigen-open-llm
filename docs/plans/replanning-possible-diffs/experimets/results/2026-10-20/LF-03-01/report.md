# LF-03: the initial gradient is copied once instead of twice

Domain: documentation of C# code. Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: completed. Sources: [the passport card](../../../cards/N62-neural-update-costs.md#queue-lf03), [the launch passport](study.json), [provenance](provenance.json), raw data [arm A](A/arm-result.json) and [arm B](B/arm-result.json), [input](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LF-03/train.jsonl), [the source manifest](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/LF-03/source-manifest.json).

## What was changed

One factor. The original method is `Tensor.Backward(Tensor)` in `00.TensorCore/Core/Tensor.cs` (line 99 at ref `62bcc8f`). There the initial gradient is copied twice: first by the external `initialGradient.Data.ToArray()`, then once more inside `TensorStorage`, which keeps its own `ToArray`.

A is the original copy. B: only the external `ToArray` was removed: `Grad = new Tensor(initialGradient.Data, initialGradient.Shape)`. The protective copy is in place, `TensorStorage` did not change, `Grad = initialGradient` is not assigned, no caches and pools were introduced. The shape check, the topological order, the arithmetic and the calls of all `BackwardFunc` are the same. Other experiments of the queue are not mixed in here: `DpoTrainer.cs` in arms A and B is identical and equal to the original.

The reachability path is kept: `StepVectorCore → BackwardLogProbs → logits.Backward(logits.Grad) → Tensor.Backward(Tensor) → автоград → ApplyOptimizer` (автоград = autograd). The former q/v-LoRA adapter of rank 8 is trained, 16 trainable tensors.

## What it was checked on

One lesson, without the common subtraction prefix: the unchanged bytes of the assigned set `fixtures/csharp-one-pair.jsonl`, the pair `simulation-csharp-doc-f06-008` about the postfix increment. The file was copied into Host-root as it is; the hash of the copy was reconciled with the source: `5b265faa…`. The provenance `simulation` and the original `csharp_runtime_verified=false` are kept.

The initial state is the real saved B0 `rp01-csharp-small/v1` of step 1, weights `a65887cc…`, manifest `c5f4f7da…`, 55 tensors and 39 base ones; three canonical loads per arm. The build: **four** full experimental libraries: TensorCore of 13 files, TrainingLoop, DPO, ContinuousLearning, in total 114 copied files plus a thin executable. The reference to `TensorCore.dll` is excluded, because a local project replaces it; in total 26 boundary references. The provenance check of the replaced assemblies, including TensorCore, passed in all projects of both arms.

The actual material: prompt 75 tokens, answer 46 tokens, rejected 43, row length 121, vocabulary 629.

The budget by the plan: one lesson and one `StepVector` per arm, in total 2 presentations, 2 optimizer calls, 4 forward passes of the policy, 4 forward passes of the reference, 4 backward passes of the policy; exam, generations, teacher, warmup and repetitions: zero; separately exactly 4 diagnostic forward passes of the policy. Actually the same: the phase counters show 2 calls of forward and backward passes and 1 call of `applyOptimizer` per arm, and the panel recorded 2 passes per arm. Beyond the budget, separately: the preparation script and the full-cycle script are tooling beyond the exact list of Host-root files.

## What came out

The training took place and matched fully in the arms.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Policy hash, all 55 tensors | `2ba6bd6d…` | `ef0222ed…` | `2ba6bd6d…` | `ef0222ed…` | matched bytewise |
| Changed adapter tensors, of 16 | — | 16 | — | 16 | a real writing of the parameters |
| Changed base tensors, of 39 | — | 0 | — | 0 | the base is frozen bitwise |
| Reference hash | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | the reference did not change |

Readback in both arms: optimizer step 1, the optimizer bytes equal the live ones, the fresh weights equal the live ones, the RNG state is reopened.

The diagnostic TRAIN panel, exactly two forward passes of the policy per arm; the values matched in the arms element by element:

| Diagnostic panel | before the update | after the update | Change |
|---|---:|---:|---:|
| Loss on the first token of the right answer | 6.814549566 | 6.814264389 | **−0.000285178** |
| Rank of the right first token of 629 | 221 | 221 | unchanged |
| Proposed token | 589 (` existing`) | 589 (` existing`) | unchanged |
| Exact hit of the first token | no | no | unchanged |

The cost of one real update:

| Reading and scope | A | B | B−A |
|---|---:|---:|---:|
| **Bytes allocated** | 1 848 491 176 | 1 847 844 360 | **−646 816** |
| Backward pass, where the edit lies, ms | 3 052.77 | 3 777.74 | +724.96 |
| Forward pass of the reference, ms | 2 818.20 | 3 451.05 | +632.85 — the factor does not change this |
| Forward pass of the policy, ms | 2 555.31 | 3 824.98 | +1 269.67 — the factor does not change this |
| `applyOptimizer`, ms | 756.46 | 725.15 | −31.31 — the factor does not change this |
| Total training time, ms | 15 270.30 | 17 178.46 | observation, causality not established |
| CPU time, ms | 14 406.25 | 15 015.63 | observation, causality not established |
| Peak working set of the process, bytes | 830 795 776 | 787 300 352 | −43 495 424, observation |
| Generation 0 garbage collections | 93 | 90 | three fewer |

## The gains and the deteriorations

There is a gain in allocations: **−646 816 bytes** per update. The card's computation: the removed array contains `4M` bytes per call, where `M` is the number of elements of the logits gradient; at the actual row length 121 and vocabulary 629 this is `4 × 121 × 629 = 304 436` bytes per call, and at two backward passes of the policy 608 872 bytes. The measured value is larger than the computation; I attribute the difference to nothing, and I do not call the computed bytes a memory measurement. There are three fewer generation 0 garbage collections.

The training did not change at all: the final weights, moments, both panels, the set of changed tensors matched; the base stayed bitwise frozen.

A worsening in time: in B the backward pass took 724.96 ms more. But the forward pass of the policy, which the factor does not touch, slowed down even more — by 1 269.67 ms, that is, this is the common difference of the processes, and not an effect of the edit.

A separately important observation about reliability: here the second arm turned out **slower** than the first, whereas in the three previous experiments of this card the second arm was faster. The change of sign at the same order A→B directly shows that the time axis in this setup measures the difference of the processes, and not the factor.

There is a positive sign of training and it is not zero: one update lowered the loss on the first token of the right answer by 0.000285178. This is small, but measurable and in the right direction. The proposed token and the rank of the right answer did not move in one step, and there is no exam here at all — the card sets it to zero.

## The limit of the conclusion and the candidate of a change

The measurement proves: the external copy of the initial gradient is pure overhead. Removing it does not change the training at all and deterministically removes about 647 KB of allocations per update, with the protective copy in `TensorStorage` kept.

The measurement does not prove a gain in time, CPU time and memory peak. In time the opposite direction is even visible here, and it is explained by the difference of the processes: the untouched forward pass of the policy slowed down more than the changed backward one. With one process per arm and a fixed order these axes are not resolved.

Also not measured: the quality of answers, the behaviour with long rows, where `M` is large and the saving would grow linearly, and the influence on the memory peak.

The transfer candidate: `00.TensorCore/Core/Tensor.cs`, the method `Tensor.Backward(Tensor)`: remove the external `ToArray`, keeping the protective copy in `TensorStorage`. The mandatory conditions, not checked by this experiment: no caller may rely on the array of the initial gradient being copied twice, and `TensorStorage` must keep its own copy further on. The main code is not changed by this experiment, the decision about the transfer is up to Luba.
