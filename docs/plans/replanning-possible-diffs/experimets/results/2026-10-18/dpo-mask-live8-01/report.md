# The fractional DPO mask: a fix and 8 real lessons

**Right answers 0/24 → 0/24.** The user's criterion is met; NO_OBSERVED_GAIN. Gained: nothing; lost: nothing. 24/24 texts matched.

In each arm full independent policy/reference from one original C50, the native tokenizer, 4 blocks in each model; 16 LoRA tensors are trained, 39 base tensors of the policy and the whole reference are frozen. This is the real native DpoTrainer, with 8 accumulating optimizer updates and 24 independent answers each. The SFT-trained checkpoints of the previous experiments were not used. The historical 19/24 of the Executor memory belong to a different mechanism and are not affected.

The first 8 substantive pairs simulation-enru-500-v1 were taken; the full texts and IDs were frozen [before the launch](inputs/train8.jsonl). The intersection of TRAIN with the 24 eval prompts equals 0 ([receipt](train-eval-intersection.json)); the former bucket names do not mean a recall of this DPO. Gold was applied only after generation. [24 answers](answers.md), [raw before](before/raw-outputs.json), [raw after](after/raw-outputs.json), [evaluation](comparison.json). The zero at the absence of right translations is not explained by the number of lessons alone.

The ordinary exact-v2 uses binary response masks. Here an honestly labelled legacy-full-sequence-mean-v1 is activated: prompt/padding 0, the first response target 0.25, the rest 1. The native canonical preparation created IDs/admission; a separate experimental host assembled the legacy carrier and passed it to the existing public DpoTrainer. This is not the production CLI500 and not the exact-project profile. The friend-assembly access of Rp01SimulationDpo was used for the existing owners of admission. Governance Validate → content Project → LogicalDpoPreparedBatchMaterializer/DpoTrainerPairCustoms → the real translation lease → mutation capability were performed; external Teacher calls 0. The admissions and content fingerprints are in [admission](before/admission.json) and [the material](before/training-material.json); no validator was replaced.

The minimal edit of BackwardLogProbs: instead of the number of non-zero masks the denominator equals their sum; the contribution of a row is multiplied by its mask. This is the derivative of the already existing weighted mean. The native score, framing, admission, the optimizer, Embedding/Linear and the model parameters were not changed by this slice. The binary legacy and binary exact-sum derivatives matched bytewise before/after; real fractional masks are present in all 8 chosen pairs.

| Check | Before | After |
|---|---:|---:|
| Native finite difference: coordinate × h | 126/162 | 162/162 |
| Independent float64 oracle: coordinates | 42/54 | 54/54 |
| Changed LoRA tensors | 16/16 | 16/16 |
| Changed frozen base tensors | 0/39 | 0/39 |

At each step all 16 allowed tensors have non-zero finite first moments: the change does not reduce to weight decay. The original weights/RNG/config/tokenizer/token IDs matched; the base/reference hashes were checked after each step. [Validation](validation.json), [native guards before](before/component-guard.json) / [after](after/component-guard.json), [oracle](oracle-comparison.json). The number of guard rows is not the number of independent experiments. The All-zero/zero-token behaviour is kept in raw.

The effect of the edit in live training: at each of the 8 steps the first moments of 16/16/16/16/16/16/16/16 of the 16 allowed tensors changed relative to the baseline. The final weights of the policy differ. This is the influence of the derivative on the update of the weights, separately from the subject accuracy.

| Raw costs | Before | After |
|---|---:|---:|
| Loading of two models, ms | 3168.483 | 2458.977 |
| 8 steps with native publication, ms | 36113.990 | 34532.057 |
| 24 answers, ms | 112050.130 | 118468.410 |
| Full harness, ms | 155791.277 | 159018.760 |
| Mean DPO loss | 0.693 | 0.693 |
| Peak working set of the process, bytes | 1958367232 | 2199101440 |
| Observed sum of the group RAM, bytes | 1965518848 | 2181369856 |
| Publications of the eight steps, bytes | 383197151 | 383197154 |

Single measurements with JIT and the launch order do not prove a change of speed. The Step time includes the native forward/backward/optimizer/checkpoint publication; a separate pure optimizer time was not measured. The sampler observes the descendants and can miss short processes; the full peak of the group, of the build and the cost of the whole work of the agent were not measured. Cumulative allocations are not simultaneous RAM. GPU/VRAM N/A. Unit/Flow were not created; 4 blocks per model, 8 in total in policy/reference; 16 tensors of the policy are trained, and not 16 layers.

[Preregistration](preregistration.md), [commands](commands.md), [the exact list of text files](commit-files.txt). Baseline/after binaries, optimizer state and checkpoints are kept locally and excluded from the publication. Requested gpt-6-astra / ultra; there is no runtime attestation. The independent review is separate; commit/push were not performed.
