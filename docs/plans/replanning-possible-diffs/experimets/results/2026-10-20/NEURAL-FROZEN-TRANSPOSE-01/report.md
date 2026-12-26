# NEURAL-FROZEN-TRANSPOSE-01: the repeated transposition of frozen matrices during training is replaced by a single transposition

**A documentary refinement of 20.10.2026:** the interpretations and the limits of accounting of a separate sanity probe were reconciled with the saved raw, source and the new journal. The data and the experiment did not change; there was no new launch.

Domain: training of neural weights (supervised fine-tuning with LoRA adapters). Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: completed. Sources: [the passport card](../../../cards/NEURAL-FROZEN-TRANSPOSE-01.md), [raw data A](A/code-sign.json), [raw data B](B/code-sign.json), [comparison](comparison.json), [exit codes](execution.json), [build log](build.stdout), [launch decisions](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFT01/local-decisions.md).

## What was changed

One factor. The original method is `Linear.Forward` in `00.TensorCore/Layers/Linear.cs` (historical ref `62bcc8f`, lines 45–50). On each forward pass it calls `TensorOps.Transpose` for the weight matrix, including for the frozen layers, whose matrix does not change between steps. The lesson is written into the trainable arrays of the LoRA adapters; they are read by `Trainer.TrainSupervisedNextTokenStep`.

A is the original code without changes. B is only in the experimental copy: if the weight is frozen (`RequiresGrad = false`), the transposed matrix is taken from a field of the layer, and not computed anew; the edit is fully in [one-factor.diff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFT01/experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01/one-factor.diff). The switch branch and the counters are instrumentation of the launching program.

## What it was checked on

The same initial state (the seeds `62001` of the base and `62002` of the adapters, the same weight hashes before training in both arms). 1 transformer block, 2 adapter layers, 4 trainable and 12 frozen parameter arrays, vocabulary 256, context 64, hidden size 64.

The training set is 2 contrasted examples: `C# result sign: 9-4 =` → `+` and `C# result sign: 4-9 =` → `-`. Exactly 4 optimizer updates in the order 1,2,1,2. The exam is 2 new close tasks, with 2 presentations each before and after training in each arm.

The budget by the plan: 1 build, 2 training processes, 1 comparison. Actually the same. Beyond the budget, separately: the first attempt `Run.ps1` broke off on copying the sources (the Windows path length limit of 260 characters; training did not start); an auxiliary `Prepare-ShortPath.ps1` was added to bypass this limit; `Run.ps1` was written before the assignment to launch — a phase violation; the file is left as it is.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Exam: mean loss on the right answer (target NLL), 2 tasks | 8.015334 | 7.974560 | 8.015334 | 7.974560 | ΔA = ΔB = −0.040774; ΔB−ΔA = 0.000000 — training moved identically |
| Exam: exact hits, of 2 | 0 | 0 | 0 | 0 | no change in both arms |
| Loss at the training steps, 4 values | — | 6.620899 / 6.627405 / 6.547041 / 6.565409 | — | the same 4 values | matched element by element |

The actual exam answers, identical in all four states: for `C# result sign: 8-3 =` the right answer is `+` (code 43), `=` (code 61) was issued; for `C# result sign: 3-8 =` the right one is `-` (code 45), `=` (code 61) was issued.

The cost of the real training transition A0→A1 and B0→B1:

| Reading and scope | A | B | B−A |
|---|---:|---:|---:|
| Bytes allocated in the training thread | 13 647 840 | 12 140 448 | **−1 507 392 (−11.0 %)** |
| Misses / hits of the transposition cache | 0 / 0 | 8 / 24 | the mechanism worked as predicted |
| Kept in the cache, bytes | 0 | 249 856 | +249 856 — a constant memory fee |
| Garbage collections, generations 0/1/2 | 3 / 1 / 0 | 2 / 1 / 0 | one fewer in generation 0 |
| Training time, ms | 84.3133 | 84.57 | +0.2567; observation, the causal effect is not established |
| CPU time of the process, ms | 62.5 | 78.125 | +15.625; observation, the causal effect is not established |
| Peak working set of the process, bytes | 37 105 664 | 37 031 936 | −73 728; the whole process up to the end of TRAIN |

Model layers: 1 block; this experiment does not use the Unit/Flow levels. The effort of preparing the lesson was not measured.

## The gains and the deteriorations

A gain on the memory axis: for the same training transition B allocated 1 507 392 bytes less (−11.0 %) at a fully identical training result. Matched: the hashes of the trainable weights after training (`8e54b1…`), of the optimizer moments (`5ca168…`), all 4 training losses and all logits before and after; the frozen weights did not change in either arm; the comparison found no divergences of state (`state_or_output_divergence` is empty). The counters confirmed the mechanism exactly: 8 misses (one for each frozen linear layer) and 24 hits at 4 steps.

A worsening on the memory axis: the cache permanently holds 249 856 bytes — this is 62 464 numbers, that is, all eight frozen matrices together in this configuration. The allocation saving of 1 507 392 bytes is about 6.03 times larger than the held payload of 249 856 bytes. These are different quantities: accumulated allocations and remaining memory; the composition of the full difference was not measured separately.

The accuracy did not grow: 0 of 2 both before and after in both arms. The four-step experiment did not show the mastering of the sign; it did not establish the cause of the zero. The decrease of the target NLL is a limited positive learning signal, not zero evidence. A separate saved [400-step probe](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LEARN-SANITY-PROBE/probe-result.json) gave TRAIN and EXAM 1/2 each against 0/2. It supports a partial trainability of the original learner, but not a full fit 2/2, not the B-cache at 400 steps and not an exact-state identity with this A/B. At step 400 TRAIN issued `+,+`, EXAM `-,-`: on each balanced pair, 1/2 is also obtained by a constant sign. This is a positive shift relative to the initial `=,=`, but not a proven rule of choosing the sign or a generalization.

**Accounting of the separate sanity probe.** One `probe-result.json` contains 400 updates and 20 row forwards on 0/4/20/100/400. The new journal describes start/terminate terminal sessions37 and38 (tool IDs, not proven OS/native PIDs). In `LEARN-SANITY-PROBE/Program.cs:135` CreateNew is located after the training, and `Run-Probe.ps1:4–9` does not check an existing output before build/Train. Therefore the integrity of the JSON and the empty run.log do not prove the absence of additional training or the final exit of each process. The total number of updates/forwards of the two attempts, whether the second attempt reached the native exe, and the producer of the raw are unknown; they can be declared neither 400 nor 800. This does not change the separate budget and the two exit0 of the original four-step A/B. [Primary links and analysis](../../../../2026-10-20-learning-signal-conflicts-evidence.md).

## The limit of the conclusion and the candidate of a change

In this profile reducing the repeated transposes lowered the allocations at a matching saved four-step trajectory. This is local evidence in favour of the candidate; the held cache payload grew.

Time, CPU and process peak were measured and are given above; by one observation with a fixed A→B their causal change due to the cache is not established. The CPU difference of 15.625 ms agrees with the coarse granularity of the counter, but this does not prove the cause; wall and CPU grew as observations. The peak includes the start and the first EXAM, therefore it does not equal the memory of TRAIN or of the cache. The automatic `local_success`/`regression` denote the direction of B−A and do not replace such a conclusion. New repetitions are not assigned. The transfer to DPO, big models, restore and a change of the base was not checked.

The transfer candidate: `00.TensorCore/Layers/Linear.cs`, the method `Linear.Forward`: reuse the transposed matrix only at `RequiresGrad = false`. The mandatory conditions of a future transfer, not checked by this experiment: an explicit lifetime of the cache and a reset at a restoration of the state, at a change of the base weight and at unfreezing; the behaviour when several models are trained at the same time. The main code is not changed by this experiment, the decision about the transfer is up to Luba.
