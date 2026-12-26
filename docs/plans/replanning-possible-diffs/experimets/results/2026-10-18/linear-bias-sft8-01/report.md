# Linear bias: the fix and 8 lessons on the live C50

**Right answers 0/24 → 0/24.** The user's criterion "not fewer right answers" is met. NO_OBSERVED_GAIN; gained: nothing, lost: nothing. 24/24 full texts matched.

In the full C50 bias is switched off. Therefore the 8 lessons check the absence of a worsening of the model after the change of the library, and not the training of an active bias in this model. Bias was not added. The result 0/24 of this neural model does not replace the former 19/24 of the Executor memory; the causes of the incoherent answers were not established here.

Before: the already performed [after of the previous experiment](../embedding-sft8-01/report.md), with the fixed Embedding. Its runtime, data, RNG and initial state were reconciled; the text receipts were copied without a change. There was no new training of the control. After: one new process: the original saved C50, the same native tokenizer, 4 blocks, 55 trainable tensors, 8 native SFT updates and 24 independent answers. The unchanged binary/source harness and Trainer.TrainSupervisedNextTokenStep were used; the parameters/seed/dropout=0/weightDecay=0 and the material are the same. All 8 losses and the final weights matched: true/true. [Checks](validation.json).

In both arms 0/8 right answers on the studied tasks and 0/16 on the others. The scorer counts the strict accepted matching and the successful generation by the native receipt separately; the absent fields of TranslationMachine are not used as a ground for a zero score. All answers are non-empty, but these are incoherent fragments, and not Russian translations. [The full table](answers.md), [raw before](before/raw-outputs.json), [raw after](after/raw-outputs.json), [comparison](comparison.json).

The change of the product is only in Linear.ExpandBias: the broadcast result is linked with the original Bias; backward sums over all positions. MatMul/Add and forward did not change. A frozen Weight does not hinder a trainable Bias; a frozen Bias gets no gradient. Embedding, DPO, the translation memory and thresholds were not changed by this slice.

| Active component Linear | Before | After |
|---|---|---|
| Numerical checks coordinate × h | 30/51 | 51/51 |
| Bias at a trainable Weight | Grad=null | [2.5, 4.5] |
| Bias at a frozen Weight | Grad=null | [2.5, 4.5] |
| Frozen Bias at a trainable Weight | Grad=null | Grad=null |
| Scalar bias / two branches | Grad=null / null | [2] / [5, 9] |
| Forward of all 6 cases | unchanged | bytewise equal: true |

All 6 cases after pass the forward/weight/bias oracle. Checked: repeated positions, scalar/vector, two branches, both frozen. 51 rows are coordinates at three values of h, not 51 independent experiments. The Weight control passes before and after; 21 bias rows before do not pass because of null. In a separate diagnostic bias-only update lr=.1: [0.1,-0.2] → [-0.15,-0.65000004]; the frozen Weight is unchanged. This is a small component step by the native gradient, not an additional lesson of Student and not another trainer. [Before](guard-before.json), [after](guard-after.json).

| Raw costs of C50 | Before, the saved launch | After, the new launch |
|---|---:|---:|
| 8 updates, ms | 24391.593 | 22725.334 |
| 24 answers, ms | 118968.047 | 104917.486 |
| The whole native harness, ms | 149435.764 | 133192.257 |
| Peak working set of the process, bytes | 1826639872 | 1496391680 |
| Maximal observed sum of the group RAM, bytes | 1836838912 | 1496264704 |
| Checkpoint, bytes | 47899519 | 47899519 |

Single measurements with JIT and different launch times do not prove a speed-up/slow-down. The sampler counts the observed child PIDs and can miss short processes; the full peak of the group, of the build and the whole work of the agent were not measured. Cumulative allocations are total allocations, not simultaneous RAM. GPU/VRAM N/A; Units/Flow were not created. Layers: 4 blocks; the 55 tensors are not called layers.

One guard build, one guard launch before, one focused TensorCore build, one guard after, one new full-model launch; the commands and exit codes are next to them. The Source/PDB/loaded DLLs were checked before the effects. The old checkpoints and the Embedding package are kept. [Preregistration](preregistration.md), [commands](commands.md), [the list of text files](commit-files.txt). Requested gpt-6-astra / ultra; a runtime attestation is absent. The independent review is separate; commit/push were not performed.
