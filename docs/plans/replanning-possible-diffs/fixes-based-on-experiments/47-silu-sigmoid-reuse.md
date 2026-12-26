# FIX-SSR — a reuse of the SiLU denominator only in the training pass

### What the accepted transfer confirms · 15 November

**A good example.** For Q34 the one accepted step is enough. On the familiar T1 `C# result sign: 9-4 =` the right token remained, its logit changed from 5.654635 to 5.683066. Q32 has the same question and the same two values. Keep this reading next to the effect of each optimization in its own section of the code.

TensorOps saves the denominator with cacheBackwardDenominator and RequiresGrad. SwiGLU has the former path without a request for saving. The one presented T1 gave the first token 43 before and after the step 400 → 401. [The analysis of Q34](audits/2026-11-15/sixteen-pass-transfer-audit.md#case-q34).

The additional bytes of the forward pass and the expense of the whole step are separate observations. The retained first token of T1 serves as an example of reading a familiar answer. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/SIMPLE-EXPLANATION.ru.md:356>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-q34>).

**A good example.** To name the flags of the training branch and attribute the additional bytes precisely to the forward pass of the block. **A bad example.** To ascribe 14 808 bytes to the whole training step or to derive an update of every array from the change of the common fingerprint.


**A bad example.** To demand from a new training a literal reproduction of these logits or to count Q32 and Q34 as two different learned tasks. The acceptance shows the preservation of a specific answer.

<a id="q34-min"></a>
## Q34. One training step with a saved SiLU denominator

**Why we transfer it.** In SILU01 the time decreased from 22.1668 to 19.9589 ms (−9.96%). The allocations grew by 0.43%, the CPU stayed the same. On the training pair and on two held-out questions the accuracy stayed 1/2. The result concerns the training pass of this model. [The SILU01 report](../../../../experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md).

After Q35, pass the existing flag `training` from `TransformerBlock.Forward` through `SwiGLUFeedForward` into `TensorOps.Silu`. In a training call save the already computed denominator `1 + exp(-x)` until the backward pass and use it in the derivative. In the forward pass keep the original division. A call with the KV cache and the former overloads use the former path. The buffer belongs to one computation and is released together with its graph.

Restore [h64-silu/v1](../../../../experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1). Take one lesson T+ `C# result sign: 9-4 =` → `+`. Read the answer before and after one ordinary SFT step. Check that the step reached the backward pass through the saved value and finished with a finite loss. Record whether the learned sign was preserved. Do not demand a new percentage of speed-up or a coincidence of all weights. If an already learned answer is lost, check the lifetime of the buffer and the passing of `training`. After the target run and the elimination of a failure connected with the edit, go to Q32. [The initial experiment](../../../../experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md) · [The applicability of the sets](codex-158-learning-sets-transfer-coverage-2026-11-04.md#open-transfer-data).

The original architecture, the data and the full methodology of the experiment are kept below. For the present transfer the scope is set by this section.

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks CORE:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-SSR the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-SSR. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-SSR. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification from the new audit of 27 October: FIX-SSR

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** CORE under contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

Date: 22 October 2026, UTC. **Status: a limited candidate for the transfer, only a plan.** The ground is the completed **SILU-SIGMOID-REUSE-01 / SILU01-R1**. The code and the evidence were reconciled at [ebaf7760a36d43172bd88317ff469edfd09a615b](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). In this documentary session no training, no change of the product and no launch of tests was performed.

[The registry and the next ID](01-registry.md) · [the states](02-learning-state-and-fixtures.md) · [the execution](03-test-and-execution-contract.md#native-ab-transfer) · [the evidence and the novelty](04-evidence-and-novelty.md)

## 1. The measured gain with its price

In the forward pass SiLU computes the denominator \(d=1+\exp(-x)\) and the result \(x/d\); the current backward computes the same exponential again. SILU01 saved **the denominator** and then used \(1/d\) in the unchanged formula of the derivative. A shorter time of four real SFT updates from an already trained state was measured, with a bitwise equality of the results. The price is an additional **59 232 bytes** of allocations. One short run does not establish a causal percentage of speed-up.

| Reading of the initial experiment | A | B | Conclusion |
|---|---:|---:|---|
| Wall of four SFT updates | 22.1668 ms | 19.9589 ms | −2.2079 ms, −9.96%; an observed useful gain |
| Allocated during TRAIN | 13 639 760 B | 13 698 992 B | **+59 232 B**, +0.43%; the regression is mandatory in the report |
| CPU | 15.625 ms | 15.625 ms | An equality of one count, not an exact CPU estimate |
| GC0/1/2 | 2/0/0 | 2/0/0 | No change |
| Denominator arrays / payload | 0 / 0 B | 4 / 59 136 B | Four arrays of 14 784 B each; the headers added 96 B |
| Maximum cache payload of one forward | 0 B | 14 784 B | It is kept for the lifetime of the corresponding graph |
| Four losses and 896 trainable values | — | Bitwise equal to A | In both arms the trainable state really changes |
| Portable optimizer | 7 384 B | 7 384 B, the same digest | In both arms the optimizer step is 400→404 |
| 1024 BEFORE + 1024 AFTER logits | — | Bitwise equal to A | The same 1/2 TRAIN and 1/2 EXAM |
| Peak working set | 55 828 480 B | 55 828 480 B | The common maximum of the process, not a separate peak of each arm |

Primary sources: [raw.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/raw.json), [costs.csv](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/costs.csv), [per-row.csv](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/per-row.csv), [the report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md), [factor.patch](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/factor.patch). The source pin of the experiment: `fb9175cc752d41e1cb525e0609b7c96140940217`; tree `e448640bd1f2fe2c65adcc0b5ffcb02e7f5539e6`, 36 files and one factor in TensorOps. In this documentary check the raw arms and the parity themselves were read.

**Why the success is admitted:** a useful measured reduction of wall is already there; a growth of accuracy is not required for a success on this axis. **Why the status is limited:** A, then B were performed in one process, the order is fixed, there are no repetitions. A difference of 2.2079 ms over 14 784 removed Exp gives about 149 ns/Exp; the report itself admits that this is an overestimated value of the mechanical price. It is forbidden to declare a stable −9.96%, a speed-up of inference or a transfer to all models. The mathematical support is the preservation of forward/backward with an established lifetime of the input.

Historically the start was prepared once in 400 steps: the right answer T+ was acquired, before that both TRAIN rows were wrong. After the four new updates there is no additional learned answer; 1/2 TRAIN and 1/2 EXAM are preserved. This does not prove a general rule of the sign, but the comparison has a real trained «before» and a real continuation of the training.

**Novelty:** FIX-ATS/45 changes the addressing of attention, FIX-RRD/44 changes SumAlongAxis, FIX-RMS/30 changes MultiplyBroadcast. What changes here is the computation of the derivative of a non-linearity and the lifetime of its temporary array. Neighbouring kernel factors are not included in this A/B pair; their percentages are not summed.

## 2. The exact native recipient and the difference from the source-copy

In the original [RunArm, lines 762–814](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/Program.cs#L762-L814) the experimental switch was turned on **only for the four training updates of B**. At the BEFORE and AFTER readouts it was turned off in both arms. At the same time raw contains `silu_graph_nodes=4` on every readout panel: `RequiresGrad=true` also occurs when a model with attached LoRA is read.

Consequently, the rule «always cache with x.RequiresGrad» would extend the memory expense of inference beyond the measured experiment. **An explicit training-only opt-in was chosen** through the existing flag `training`. The old public overloads and inference with the KV cache stay without this cache. This is a plan for transferring the measured factor to the real consumer, not a new measured result. Keeping the denominator array absent does not promise a full equality of the native allocations of the old and the new overload: the expenses of the closure/call also get into separate readout metrics.

| File and existing section | Future change |
|---|---|
| [00.TensorCore/Core/TensorOps.cs:1129–1163](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/TensorOps.cs#L1129-L1163) | Add `public static Tensor Silu(Tensor x, bool cacheBackwardDenominator, CancellationToken cancellationToken)`. The old `Silu(x)` and `Silu(x, token)` delegate with `false`. The array is created only with the flag `true` **and** `x.RequiresGrad` |
| [03.TransformerModel/Layers/SwiGLUFeedForward.cs:37–53](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/Layers/SwiGLUFeedForward.cs#L37-L53) | Add `Forward(Tensor x, bool training, CancellationToken cancellationToken)`. It passes `training` into the new SiLU opt-in. Both former overloads delegate with `false` |
| [03.TransformerModel/TransformerBlock.cs:46–65](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/TransformerBlock.cs#L46-L65) | In the ordinary Forward, pass the already existing `training` into the new FFN overload. Only this call changes |
| [TransformerBlock.ForwardWithCache:68–95](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/TransformerBlock.cs#L68-L95) | Keep the call of the former FFN overload without the cache of denominators |
| [LlmModel.cs:219–259](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/03.TransformerModel/LlmModel.cs#L219-L259) | Forward and ForwardHidden already pass `training` into the block; a product edit is not needed |
| [Trainer.cs:67–142](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/04.TrainingLoop/Trainer.cs#L67-L142) | The consumer calls `model.Forward(training: true)`, then BackwardLoss and only after it optimizer.Step; a product edit is not needed |

**Exactly three product paths** are allowed: TensorOps.cs, SwiGLUFeedForward.cs, TransformerBlock.cs. The constructor `SwiGLUFeedForward(ModelConfig cfg)` and its registration of the gate/up/down modules are kept. No ModelConfig fields, checkpoint schema, model parameters, global switch, AsyncLocal mode or new model registry are added. The flag denotes the phase of the native call, not the arm, the gold, the domain or the result of a test; it is not chosen by `XIIGEN_FBE_ARM`.

In the new SiLU overload keep a separate local `float[]? denominators` for every result. With the flag switched off or with `RequiresGrad=false` the former path is performed. With the cache switched on:

1. In the former loop compute `float d = 1f + MathF.Exp(-x.Data[i])`, then exactly `x.Data[i] / d`, and save `d`. Do not replace the division with a multiplication by sigmoid.
2. The closure of this result reads its own array: `sigmoid = 1f / denominators[i]`.
3. Keep the order `upstream * sigmoid * (1f + x.Data[i] * (1f - sigmoid))`, Children/RequiresGrad, AccumulateGrad, the shape and the cancellation checks.
4. After the graph is released the array is not retained by a permanent store. The contract of the opt-in requires the input activation to stay unchanged between forward and backward. An array pool, another SiLU formula and a repeated training of the start state are not part of this factor.

Ordinary training calls of other learners also pass through this block, so the mathematical contract matters more widely than SFT. However, the DPO expenses and the quality of other domains were not measured here: the card does not declare a percentage of gain for them and does not launch them automatically. The priority and Next are determined only by [registry 01](01-registry.md).

## 3. The derivative, the lifetime of the input and floating point

For an unchanged \(x\):

\[
d(x)=1+\exp(-x),\quad s(x)=1/d(x),\quad
f(x)=x/d(x),\quad f'(x)=s(x)\,[1+x(1-s(x))].
\]

The **d** saved in forward is equal to the float denominator that the original backward computed again for the same x. The other operations and their order are preserved; the bitwise equality was measured on the runtime of the experiment. Restoring sigmoid as `(x/d)/x` gives 0/0 at x=0, and replacing forward with `x*s` may change the rounding. Both replacements are excluded.

The common support for the chain rule: [Proposition 9.4](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#proposition-9-4), [Proposition 9.6 and the FFN pullback](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0318-0324-ch09-mlm-graph-feedforward-and-softmax.md#proposition-9-6), [note 87 on the derivative of a smooth activation](https://github.com/lubochka/xiigen-planning/blob/d7b1704fd681fe0855afeb08ca5234433b5f9f6c/llm%20mvp/math-theory/giansalvo-transformer-vol1/notes/87-feedforward-gates-and-layernorm-motors.md). The SiLU formula above is derived here independently. These sources do not prove a runtime speed-up and do not permit replacing the SiLU derivative with a binary ReLU mask.

### Why the input must not be silently assumed to be unchanged for any caller

[Tensor.Data](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/00.TensorCore/Core/Tensor.cs#L15-L22) returns a mutable array. If it is changed between forward and backward, the saved d will come from the old x, while the other multiplier of the formula will come from the new one. The proof of equivalence does not hold then.

- The old overloads keep the former reading of the current input at backward. This is a limited compatibility of a mutable API, not a statement about the mathematical correctness of such a changed graph.
- The new opt-in requires a stable input. The chosen native path uses a fresh tensor of the gate projection; the following Multiply and Linear do not change its Data. [Trainer:117–135](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/04.TrainingLoop/Trainer.cs#L117-L135) calls backward before optimizer.Step. This is a checkable condition of the given synchronous path, not a guarantee for any caller.
- The test of two simultaneously live graphs in §5 protects from a common array and from the denominator of another graph. A static cache, a dictionary by Tensor and pooling are not introduced here.
- If a native review finds a new caller with `training=true` that changes the input before backward, it must not be included in this transfer covertly. The former mode is kept for it; the exact call site is recorded as a limitation of the integration. The main Trainer is not replaced with a copy of the learner.

The price of the cache is \(4N\) payload bytes per live activation of N elements plus the header of the array. In the experiment N=21×176=3696: 14 784 B per forward; four updates give 59 136 B of payload and 96 B of headers. One Exp per element of backward is removed. The forward Exp remains; a reading without backward gets no mathematical saving from this.

## 4. The ready S0, the data and the native restore

The only donor: [`experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1`](https://github.com/lubochka/llm_mvp_core/tree/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1). Contracts: [bundle](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1/bundle.json), [generation](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1/generation.json), [data.material](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1/data.material.json), [authority](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1/authority.json).

| Payload | Bytes | SHA-256 |
|---|---:|---|
| S0.weights.bin | 320620 | `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec` |
| S0.optimizer.bin | 7384 | `539d11e925bbff676d9e5969d8c7bfb4326ff93aa1b93f934e8ff9bbbafc15d0` |
| S0.rng.json | 765 | `13237c7cb87e6d20ddb3df4115c76cb2fd516ea310c06e328e1d0a4e0c5eb781` |
| data.source.jsonl | 126 | `7c05b6c5cf13f3596c09343236d2f8da41d03fbd17c4ec81a4307f9f6fe50f79` |

Bundle digest: `e2119091142292b32aa457e7ac6691302b55e38f9f0ca97ecb8bde07a2bab4ee`. Topology: `c8d4a2f9fc2a338c39618bd8f76146c799d99c5385b2e2629dce1bb2d19403e2`; LoRA identity: `53ac9cf859c32cef6d478e08a9fc4f7ab4258700eb3208a77463f214ace02ee4`. The stream is called **`frozen-transpose-probe-v1`**; this is the actual name of exactly this family. Do not rename it and do not replace it with the neighbouring attention-transpose donor: a coincidence of weights does not mean a coincidence of identities.

The loader repeats only the restore from [Program.cs:716–759](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/SILU01/Program.cs#L716-L759):

- `LlmModel` under base seed 62001; vocab=256, context=64, hidden=64, layers=1, heads=4, KV heads=2, FFN=176, RoPE=10000, RMS ε=1e−5.
- q/v LoRA: rank=4, alpha=8, dropout=0, seed=62002, the named stream. `LoraApplicator.ApplySeeded` is performed **before** LoadCheckpoint; loading the weights does not create the topology.
- Four trainable arrays and twelve frozen ones. The bindings are `model.GetCheckpointParameterEntries().Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))`, without guessing the order.
- AdamW: β1=.9, β2=.95, weightDecay=0, eps=1e−8; the portable import must return true, the saved step=400. The RNG is restored with the exact topology/LoRA identities.
- Trainer: batch=1, seq=64, warmup=0, total=400, maxLR=minLR=.001, gradClip=1, gradAccum=1, weightDecay=0. TotalSteps=400 is kept from the experiment on purpose; the constant LR excludes a drift of the schedule when the optimizer step continues 400→404.

| Role | ID | Full prompt | Answer / byte ID |
|---|---|---|---|
| TRAIN | T+ | `C# result sign: 9-4 =` | `+` / 43 |
| TRAIN | T- | `C# result sign: 4-9 =` | `-` / 45 |
| EXAM | E+ | `C# result sign: 8-3 =` | `+` / 43 |
| EXAM | E- | `C# result sign: 3-8 =` | `-` / 45 |

The TRAIN sequence is prompt+answer, UTF-8 byte IDs without BPE, EOS and an added separator: 22 tokens, 21 shifted targets. The order of the four updates: T+, T-, T+, T-; weight=1. EXAM is not trained on and does not choose a checkpoint or the number of steps. The future passport `Tests/Fixtures/ExperimentFixes/v1/SiluSigmoidReuse01/manifest.json` records all inputs/config/gold and the links to the original bytes; the binaries are not duplicated.

Before the first model call payload/hash, the absence of an LFS pointer in place of the data, the named topology, the portable import and the RNG identity are checked. If an input is missing, name the exact file and stop this arm **before the training**. It is forbidden to launch the 400-step producer or to use another family. A and B load their own instances from one S0; the historical preparation now costs zero updates.

## 5. The extended checks from the initial plan

The following files are **planned and are not implemented by this card for now**:

| Path | Purpose |
|---|---|
| `Tests/ExperimentFixes/SiluReuseContractTests.cs` | Two legacy Facts and five candidate-only Facts |
| `Tests/ExperimentFixes/SiluReuseLearningTests.cs` | One Fact `RestoredSft_TrainingOnlyCachePreservesState` |
| `Tests/ExperimentFixes/SiluReuseFixture.cs` | The native S0 loader, the fixed panel, the states and the receipts |
| `Tests/Fixtures/ExperimentFixes/v1/SiluSigmoidReuse01/manifest.json` | Hashes, configuration, independent gold |
| `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` / `Compare-NativeAB.ps1` | An extension of the future common runner for FIX-SSR; this is not a learner |

Namespace: `LlmFromScratch.Tests.ExperimentFixes`. **The common test harness must compile on A**, where the new overloads do not exist yet. The candidate-only Facts obtain the MethodInfo lazily **inside the selected Fact** by the exact signatures from §2. It is forbidden to refer to the new overload statically or to call the lookup in a type initializer during the discovery of A. On B the absence of the needed method is an error, not a Skip. The reflection only calls the real native overload from its assembly; the main learning Fact uses the former Trainer API.

### Two legacy Facts in both arms

In all gradient cases the input Tensors are created with `requiresGrad: true`; the exception is stated explicitly in FrozenAndFalseModes. Separate inputs and graphs are used for the two overloads, so that an accumulated Grad does not influence the comparison.

- `LegacyOverloads_MatchScalarForwardAndDerivative`: both former SiLU overloads; x=[−8, −2, −.5, 0, .5, 2, 8], upstream=[1, −2, .25, 3, −.75, 2, −1]. Independent scalar f and f′, the shape and the pullback through the public `Backward(Tensor)`. The expected forward is computed by division, not as x·sigmoid.
- `LegacyOverloads_PreserveLiveInputBackwardCompatibility`: the old forward on x=[−1, 0, 1], then an explicit change of x.Data before backward. Check the former derivative from the current x. This is a test of the compatibility of the old mutable API, **not** a proof of the correctness of the changed graph. The new training opt-in is not called here.

### Five candidate-only Facts

1. `TrainingCache_MatchesIndependentDerivative`: the new signature with `cacheBackwardDenominator=true`, the same finite inputs/upstream. Compare the pullback with an independent scalar gold and with a central finite difference of double f at ε=1e−4, absolute gradient tolerance=2e−3. The forward bits and backward on an unchanged input must coincide with the old API. The negative values and zero are kept in the set.
2. `TrainingCache_BelongsToEachForwardGraph`: two live graphs on x1=[−2, 0, 2] and x2=[3, −1, .5]; backward in the reverse order with each one's own upstream. Every result is equal to its independent gold. This checks the lifetime and the absence of a common cache.
3. `FrozenAndFalseModes_PreserveLegacyBehavior`: flag=false with RequiresGrad=true; flag=true with RequiresGrad=false. Forward is equal to legacy, RequiresGrad corresponds to the input, a frozen input gets no gradient. A source review confirms the absence of a denominator array in both switched-off modes. This contract is not passed off as a resource benchmark.
4. `TrainingCache_PreCancellationPreservesInput`: the token is cancelled before the operation; the source bytes are unchanged, no result is returned. Keep the old frequency of the checks in forward; do not introduce a new cancellable backward API.
5. `SwiGlu_TrainingOnlyOverloadPreservesForwardAndBackward`: one native `SwiGLUFeedForward(new ModelConfig { HiddenDim = 4, FfnHiddenDim = 8 })` created inside `Initializers.UseDeterministicSeed(62003UL)`; two separate input tensors of the shape [1,2,4] with the data [−1, −.5, 0, .5, 1, 1.5, −2, 2] and upstream [.5, −1, 1.5, 2, −.25, .75, −.5, 1]. The former overload (false) and the new one with training=true give the same forward values, input gradients and parameter gradients after a separate ZeroGrad. Do not use one input with an accumulated Grad. These are two pure FFN forward/backward, without an optimizer and a fit. The type must belong to the native TransformerModel, not to a copy from the test project.

**The main learning Fact:** the native Trainer + LlmModel + TensorOps + LoRA; one restore per arm, four BEFORE readouts with `model.Forward(training: false)`, four SFT updates with `training: true` through Trainer, four AFTER readouts with false. B chooses the new path through the native training flag itself; there is no experimental switch. Save the 16×256 final logits of both arms, the loss/rank/exact of all four rows, four training losses per arm, the final weights/optimizer/RNG, the TRAIN wall/CPU/allocations/GC and separate readout resources.

The main contracts: the already learned non-zero T+ before the updates, a real write of the trainable parameters, four updates and optimizer step=404, frozen without changes, a bitwise equality of the outputs and the state of A/B with the same runtime/ISA. The gold 43/45 is not replaced with the actual top-1. The same 1/2 is not called a learned rule of the sign. A reduction of the allocations must not be demanded: the measured price of the cache is positive. The future native resources are not promised in advance; a single speed run does not become a statistically stable effect.

**Budget:** two arms × four SFT = **8 updates, 168 shifted targets**, 16 main readout forwards; producer=0, DPO=0, teacher=0. The candidate-only contracts do not call Trainer/optimizer; the SwiGLU guard makes only two FFN forward/backward without a change of the weights. The existing guard from §6 does not train the model either. A: 4 test executions = 1 existing + 2 legacy + 1 learning. B: 9 = 1 existing + 2 legacy + 5 candidate + 1 learning. In total **13 executions in six processes** (existing/contracts/learning per arm), two Rebuild/discovery. The readout metrics do not extend the training budget.

The terminal receipts, the final weights, the portable optimizer and the RNG are saved in `artifacts/fbe/FIX-SSR/attempt-0001/learning/{A|B}/state/`. Compare and the report read these data without a new fit. The donor is not overwritten. A later E2E uses the saved state and a separately assigned readout and does not repeat the 400-step preparation.

## 6. The existing test and the addressed repair of failures

There are no fresh test results. The existing consumer smoke is [Tests/TransformerModelTests.cs:352–362](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/TransformerModelTests.cs#L352-L362), `LlmFromScratch.Tests.TransformerModelTests.TransformerBlock_Forward_OutputShape_Unchanged`. It calls the old `block.Forward(x)`, that is, training=false. **The expected shape is preserved**; the Fact is performed before and after the future change. In the TensorCoreTests.cs that was read there is no special SiLU gradient coverage; it is added by new Facts, not by a replacement of unrelated assertions.

| Possible future failure | Addressed repair | Inadmissible substitution |
|---|---|---|
| A wrong derivative at zero/negative | In TensorOps restore the denominator, the formula f′ and the order of the operations; check the absence of s=f/x | To delete zero, to take expected from actual, to loosen the tolerance without a ground |
| Legacy/inference got a cache or a changed output | The old SiLU/FFN overloads pass false; ForwardWithCache keeps the former call | To count RequiresGrad as an equivalent of training, to remove the negative guard |
| The training consumer does not call the new overload | Pass the existing training from TransformerBlock into the FFN and SiLU; check the B-DLL after the Rebuild | To call a copy of SiLU in the test or a product switch by arm |
| Two graphs influence each other | A local array in the closure of every result; correct the lifetime | A static cache, pooling or a substitution of the state by reflection |
| Restore refused or gave another S0 | The exact family, topology, RNG, LoRA before the loading and the portable AdamW mapping | To repeat the 400 steps or to take a similar donor |
| The speed gain was not repeated | Record the native result with all metrics; keep the limited status of the historical success | Repetitions beyond the budget or declaring a parity of quality to be a speed-up |

The build precondition [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite) is fulfilled before the first Tests build/discovery, identically for A/B. The reference Tests→35 is confirmed by the sources, but it is not a fresh message of the compiler. The archive Rp01Micro is excluded from 35 only by the conditional Compile Remove described there; Tests and the native components are not excluded, the whole solution is not repaired for the sake of this ID.

## 7. The initial two-stage comparison

The working root is **`C:/Projects/llm_mvp_core`**, the branch is `codex/dpo-implementation`. The [lifecycle 03§9](03-test-and-execution-contract.md#native-ab-transfer) applies. The allowlist for FIX-SSR contains **three product files from §2**: the former TensorOps-only rule is not sufficient for the chosen native wiring.

**Baseline:** a common harness commit without a product edit → Rebuild Tests Release → discovery of the four selected cases → existing A → legacy contracts A → learning A → terminal baseline-stage. **Candidate:** after the completion of A, the three assigned product changes, review and commit → Rebuild → discovery of nine cases → existing B → legacy/candidate contracts B → learning B → comparison. Other plans, families and the historical SILU01 host are not launched.

The commands after the implementation of these **future** helpers:

```powershell
Set-Location C:/Projects/llm_mvp_core
$ssrBaselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-SSR -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $ssrBaselineCommit
```

After a fully completed A and a separately assigned product diff:

```powershell
$ssrCandidateCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-SSR -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $ssrBaselineCommit -CandidateCommit $ssrCandidateCommit
```

The runner is **planned** for now. For FIX-SSR it assigns the exact existing FQN from §6; the two legacy FQNs from §5 with the prefix `LlmFromScratch.Tests.ExperimentFixes.SiluReuseContractTests.`; in B it adds the five named candidate Facts. Main filter: `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.SiluReuseLearningTests.RestoredSft_TrainingOnlyCachePreservesState`. Every process calls `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter <assigned-filter>` with a separate TRX/results path. Discovery reconciles the exact methods; zero discovered tests is an error. On A the new overload is not required either at the compilation or at the static initialization of discovery.

Output root: `artifacts/fbe/FIX-SSR/attempt-0001`; separate directories `baseline/A`, `contracts/A`, `learning/A`, `after/B`, `contracts/B`, `learning/B`. The baseline intent is created through CreateNew with `candidateCommit:null`; B writes a separate candidate-binding with the digest of the terminal A. The canonical HEAD/ancestry, the common input hashes, the native assembly names/locations/SHA/MVID for TensorCore, TransformerModel, TrainingLoop, LoRA and also runtime/ISA/config are recorded. The helpers and the fixed inputs do not change between the arms. A coincidence of the DLL path does not confirm that the B code was loaded.

The completed A is an input of B, not a reason to repeat A. Worktree, checkout/reset/stash and a cleanup of other owners' work are not used. An occupied attempt is read first; it is not deleted and not increased automatically. Every finally saves the actual counters, not_reached and the failure before the throw. The deadline is 5 minutes per test process and 15 minutes per Rebuild, without an automatic replay. A live run is observed by the initial handle. Compare/report admit a correction of the presentation of the same raw with an explicit new revision of the summary, without a new training.

## 8. The historical setup of the full comparison

The factor works inside the recipient of the training; the choice of the domain/flow/Unit belongs to [FIX-E2E](20-prompt-domain-e2e.md). The new training bool does not receive a semantic route authority. The assigned E2E uses the same saved trained state and the native identity, passes the real prompt to the right domain and refers to the SSR receipt as to a property of the kernel in its training path. Four direct model readouts are not declared to be the full chain prompt→domain. An additional training of the router and an automatic inclusion of all domains are not assigned here.

> A historical text of 02.11.2026. The scope in force is given in [Q34](#q34-min). Earlier it was required: read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/47-silu-sigmoid-reuse.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> **A future task: only FIX-SSR after a separate assignment of the introduction.** Read AGENTS.md, CLAUDE.md, this card, 03§1–9 and 02§10. Skills: docs/skills/architect-behavior-classifier-SKILL.md, trainable-architecture-decision-SKILL.md, intent-to-plan-SKILL.md, phase-planning-SKILL.md, plan-review-SKILL.md, generated-code-review-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md, human-communication-GLOSSARY.md. The model of the executor is the actual current model of the session by default, without an override.
>
> NAMED_CHECK SSR-TRAINING-SCOPE: WRONG — a cache only by RequiresGrad or a replacement of the division with x·sigmoid; CORRECT — a training-only opt-in with a native caller, a local denominator and the old uncached overloads. The budget is exactly 8 SFT and 16 main readouts, producer=0. Use h64-silu/v1 without a bootstrap. The Russian report.md and report-for-user.md, comparison.json and status.json are written into the exact output root of §7. Show the speed observation next to the additional allocations and all errors of EXAM. Any measured improvement of a useful reading is considered a success on this axis and profile; the other changes, including the deteriorations, are mandatory. This is not an automatic ProductReady.
>
> CODEX with astra 6 ultracode performs the role of the human in the choice and evaluates the quality of DPO; the external open Chinese model generates DPO only when there is a separate need. There are no new pairs here. For one launch keep one handle: exec_command.session_id → write_stdin with empty chars; a yielded functions.exec.cell_id → functions.wait; other tools by their real schema. Wait in portions of ≤60 s until the terminal in the same turn; do not end with the answer «жду» (I am waiting), do no blind polling and do not launch a second copy. The exact process and its terminal receipt are more important than an assumption of a failure because of an absent file.
>
> A direct STOP/NEXT immediately stops the work on the former ID, including the report, the commit and the cleanup. The next ID is taken from the current row of FIX-SSR in registry 01, not from the old ordinal number of the experiment. Do not continue the previous experiment after such an instruction. Do not delete existing results. The documentary publication does not assign a product integration, new runs or a broad CI.

The original extended plan required an exact native training-only path, a checked lifetime of the input, a numerical parity, a real optimizer step 400→404, the preservation of the old APIs and of the readout behaviour, and also a full table of resources. It does not declare that the model has learned arithmetic or that the single percentage of speed-up is guaranteed to carry over to production.
