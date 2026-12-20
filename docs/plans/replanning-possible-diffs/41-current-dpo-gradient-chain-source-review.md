# 41. The current exact DPO: the gradient up to q/v-LoRA by the sources

Date: 2026-10-16. Phase: **READ_ONLY_RESEARCH**. Executor: `/root/rp01_code_trace_astra`, one Astra ultra researcher, without nested workers.

In the four given sections **a concrete mathematical error is not found**. The sources support separate chosen/rejected graphs with summation into common leaves, the passing of the derivative through frozen weights, the right derivative of the current RmsNorm and the right transpositions of LoRA. These are meaningful counter-evidences to the simple hypothesis "the gradient breaks off or gets lost between the answers". This is not yet a numeric check of the composite derivative of exact DPO over the adapters and not an explanation of the quality of the free answers.

One concrete joint is open: whether **the gradient of the weighted exact DPO loss over q/v A/B before the optimizer** coincides with an independent finite difference, when several pairs and both answers of each pair work at the same time. The change of 16 tensors confirms the movement of the allowed parameters, but not the correctness of the magnitude and direction of this gradient. Not a single new experiment was executed in this packet.

## The version and the actual path

The research was started at `d5c2409b24292d361593b8262b0c54997b15f539`; at the final reading HEAD was `79082340f01b744cdf08185616f2bd818dbd06b8`. The addressed `git diff` between these SHAs and separately between HEAD and the working tree over the sources listed below did not show changes. This is a check of the chosen files, and not a statement on the cleanliness of the whole repository. The content of the sources is not an attestation of the binary of the already finished RP01 run.

In [CLI LoadModels, lines 315–332](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:315) two copies are loaded from the saved B0. [The production loader, lines 534–558](C:/Projects/llm_mvp_core/26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs:534) creates a new `LlmModel`, installs the adapters and imports the checkpoint. These are fresh model objects, and not a passing of the old forward graph.

[The configuration, lines 7–41](C:/Projects/llm_mvp_core/config/code-documentation/generation-v1.json:7): vocabulary 629, context 2048, hidden 512, 4 layers, 8 Q-heads / 2 KV-heads, FFN 1408, RMS epsilon `1e-5`; LoRA rank 8, alpha 16, dropout 0, targets `q_proj`, `v_proj`. The SHA256 of the read bytes of the configuration is `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40`, it coincides with the constant [CLI, line 15](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:15).

[The simulation caller, lines 108–131](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:108) requires independent policy/reference, forbids a non-zero dropout, freezes the reference, materializes the exact pairs and captures the really installed LoRA recipients. Then it creates `DpoTrainer.CreateForProjectLora` and calls `StepVector` on the chosen minibatch: [lines 160–186](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:160). The recipient check admits gradients only at the allowed A/B, forbids an alias with the reference and checks the frozen base: [DpoTrainer, lines 198–261](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:198).

Here "exact-v2" denotes the material `segmented-byte-BPE-v2` / framing `prompt-response-segments-no-separator-v2`. The version of the objective is separately named `response-sum-softplus-signal-weighted-v3`: [DpoExactPairMaterial, lines 19–22](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs:19). This is not the legacy mean-response branch.

Each exact pair contains separate ids of the form **`[1,T]`**, masks only 0/1; the validator rejects a first dimension other than 1: [lines 160–181](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs:160). Therefore the vector batch here is a list of pairs, and not one tensor `[N,T]`. The reading of the first sequence in `BackwardLogProbs` is not a skipping of the other batch rows in this caller. The number of tokens T depends on the material; 2048 is a limit, not a statement on the length of each pair.

## 1. Separate graphs and accumulation between pairs

[StepVectorCore, lines 864–923](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:864) first normalizes the weights of the pairs, then for each pair executes two reference forwards and two separate policy forwards. The reference is used as a constant score. Each policy forward returns a new graph and new logits: [lines 1002–1030](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1002).

For pair i the checked exact objective has the form:

```text
w_i = max(0.01, weight_i) / sum_j max(0.01, weight_j)
c_i = w_i * VectorSignal(teachingVector_i)
m_i = beta * ((S_policy_chosen - S_ref_chosen)
              - (S_policy_rejected - S_ref_rejected))
L = sum_i c_i * softplus(-m_i)
S = sum log p(response_token | preceding tokens)
```

`ObjectiveTerms` gives the derivative of softplus over the margin; chosen gets `beta * c_i * dLoss/dMargin`, rejected — its opposite: [lines 891–904](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:891), [1130–1140](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1130). `BackwardLogProbs` for exact uses the upstream without division by the number of targets; row i predicts token i+1, prompt/padding are excluded by the mask: [1036–1119](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1036). In this section there is no additional mean which would reduce the gradient of a long answer contrary to the objective.

Further, the difference between the temporary graph and the common parameters is essential:

- [Tensor.Backward, lines 75–102](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:75) traverses the graph in reverse topological order; visited compares the objects by identity. The initial gradient **is copied** into the output Grad. The call `logits.Backward(logits.Grad)` does not add it once more to the output itself.
- [AccumulateGrad, lines 983–997](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:983) copies the first contribution into the leaf Grad and then executes `+=`. The second answer and the following pairs add the derivative to the same A/B. The parameter leaf does not propagate its already accumulated gradient back into another forward graph.
- `ApplyOptimizer` is called **after the whole foreach**, then `_policy.ZeroGrad()`: [lines 907–923](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:907). [Module.ZeroGrad, lines 60–63](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Module.cs:60) traverses the parameters; [Tensor.ZeroGrad, lines 56–61](C:/Projects/llm_mvp_core/00.TensorCore/Core/Tensor.cs:56) clears the existing Grad. There is no zeroing between chosen/rejected or between the pairs — here it would destroy the needed sum.

**The limit of the conclusion.** `ExecuteWithPublication` does not do an initial `ZeroGrad`: [lines 1227–1244](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1227). If an external caller passes a policy with trainable gradients non-zero in advance, the first step will include them. This is a property of the API, but not an established cause of RP01: the indicated caller loads fresh models, the Tensor constructor leaves Grad empty, normal previous steps clear it. A repeated backward over one and the same already used graph would also require a separate control of the intermediate gradients; the actual caller builds new graphs. These conditional scenarios should not be carried over to the observed run without evidence of such an input.

At an error before the publication is finished there is a rollback: [DpoTrainer, lines 1238–1250](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1238). The snapshot also saves and restores Grad, including null: [DpoTrainerStepSnapshot, lines 154–187](C:/Projects/llm_mvp_core/11.DPO/DpoTrainerStepSnapshot.cs:154). This is a counter-evidence to the assumption that any failed attempt necessarily leaves a partial gradient. The runtime scenario of an error was not reproduced here.

## 2. The frozen lm_head and base do not cut off the gradient to the input

The training path goes through the blocks, the final norm and lm_head: [LlmModel.Forward, lines 219–241](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:219). The head is created without bias: [line 109](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:109). The Q/K/V/O projections are also without bias: [CausalSelfAttention, lines 62–65](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:62).

[Linear.Forward, lines 45–60](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Linear.cs:45) computes `MatMul(input, Transpose(weight))`. In [MatMul, lines 644–698](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:644) the result requires a gradient if **at least one** operand requires it. `gradA = gradOutput * B^T` is computed at `a.RequiresGrad`, independently of `b.RequiresGrad`; the frozen `b.Data` are available for this. A ban of the gradient to the weights does not mean a ban of the gradient through their linear transformation.

For the head `H[1,T,512] * W^T[512,629]` this gives `dH = dLogits * W`. A frozen base located after a trained adapter similarly passes the derivative back. If the input of the first adapter is itself frozen, the derivatives of A/B are still computed by its values. Therefore "a frozen lm_head makes q/v-LoRA untrainable" contradicts the checked implementation.

This is not a statement that a random frozen head is a good decoder or that q/v-only rank 8 is enough for learning a language. Such limits of expressiveness and of initial knowledge remain separate from the connectivity of autograd.

## 3. RmsNorm: a check of the derivative for `[B,T,D]`

The current [RmsNorm, lines 29–40](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/RmsNorm.cs:29) uses linked TensorOps: `Pow(x,2) → Mean(axis:-1,keepDims:true) → AddScalar(eps) → RSqrt → MultiplyBroadcast(x,rms) → MultiplyBroadcast(normalized,gamma)`.

For one row `(b,t)` denote `s = (sum_j x_j² / D + eps)^(-1/2)`, `y_j = gamma_j*x_j*s`, `g_j = dL/dy_j`. Then:

```text
dL/dx_j = g_j*gamma_j*s
           - x_j*s^3/D * sum_k(g_k*gamma_k*x_k)
dL/dgamma_j = sum_(b,t)(g_(b,t,j)*x_(b,t,j)*s_(b,t))
```

The reading of the operations gives exactly this formula:

| Section | Checked correspondence to the formula |
|---|---|
| [Pow, lines 284–319](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:284), [AddScalar, 74–96](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:74) | `2*x` for the square; a unit derivative of adding epsilon. |
| [Mean, lines 532–581](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:532), [broadcast backward, 1049–1060](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1049) | The form `[B,T,1]`, a distribution of the upstream over D with the factor `1/D`. The used branch `keepDims:true` is checked. |
| [RSqrt, lines 398–426](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:398) | `-0.5 * upstream * result³`; after Pow and Mean a negative second term is obtained. |
| [MultiplyBroadcast, lines 145–208](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:145) | The indices are aligned on the right; the backward contribution into the broadcast operand is summed through `+=`. For `[B,T,1]` this is a sum over D, for `[D]` — over B and T. |

x has a direct and a normalizing path; the topological traversal and the additive accumulation add both before processing x. A frozen gamma disables only `dGamma`, keeping the first operand and the dependence on gamma.Data. In RP01 D=512 and B=1; the formula above also describes the checked implementation with a general B.

A useful historical change really exists: `git show 8a8cad4a23026b7f007f99f5a979ce4bfe21d547 -- 03.TransformerModel/Layers/RmsNorm.cs` shows the replacement of private helpers, which returned `new Tensor(data, shape)` without backward, with `TensorOps.MultiplyBroadcast`. The commit of 2026-07-28 is named `fix: connect LoRA adapters to live training path`. **This fix is already carried over into the current source**; the May head-only donor does not prove a present break in RmsNorm. In this packet the diff of this file is checked, and not the whole historical commit as a working build.

## 4. LoRA: the shapes, transpose and the executor of MatMul

The real [LoraLinear.Forward, lines 112–125](C:/Projects/llm_mvp_core/10.LoRA/LoraLinear.cs:112) computes:

```text
X [...,I], A [r,I], B [O,r], scale = alpha/r = 2
Z = X * A^T
DeltaY = scale * Z * B^T
Y = BaseLinear(X) + DeltaY
dB = scale * G^T * Z
dA = scale * (G*B)^T * X
dX_lora = scale * G * B * A
```

The sums in dA/dB go over the leading rows of X. [HeadDim](C:/Projects/llm_mvp_core/03.TransformerModel/Config/ModelConfig.cs:24) equals 512/8=64; from the configuration and [the constructors of the projections](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:62) follow q: A `[8,512]`, B `[512,8]`; v: A `[8,512]`, B `[128,8]`. Four layers × two targets × A/B give 16 allowed tensors.

In [MatMul, lines 593–700](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:593) the leading matrices of the input are traversed sequentially; for a two-dimensional right operand one weight matrix is used for all. Backward over the left operand computes `G*right^T`; over the right one — `left^T*G`, summing the rows and the leading matrices. This corresponds to the LoRA shapes above. The check does not declare correct an arbitrary broadcasting of all possible MatMul shapes.

[Transpose, lines 707–783](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:707) swaps two axes, and backward transposes the upstream back with the same axes. For A/B this is the two-dimensional case. New A-transpose/B-transpose nodes are created in each forward, only the leaves A/B remain common. [Dropout, lines 54–57](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Dropout.cs:54) at p=0 returns the input; a random dropout does not introduce differences chosen/rejected in this RP01 path.

The executor here is established by the calls, and not by the name of the launch mode. TensorOps directly calls **managed `SimdOps`**: [MatVecRowCore, lines 99–146](C:/Projects/llm_mvp_core/00.TensorCore/Core/SimdOps.cs:99) uses `float[]`, `System.Numerics.Vector<float>`, `Vector.Dot` and a scalar tail. [Transpose2DCore, lines 241–270](C:/Projects/llm_mvp_core/00.TensorCore/Core/SimdOps.cs:241) writes `dst[col*rows+row] = src[row*cols+col]`. In this chain there is no switch to a separate C++/BLAS kernel; JIT may execute .NET SIMD by hardware instructions. The comment of the caller on "native execution" does not by itself testify to another mathematical backend.

An initial B=0 at a non-zero A means **a zero dA on the first backward and a potentially non-zero dB**. After a change of B a contribution into dA appears. This follows from the formula and corresponds to [the initialization of A/B, lines 92–101](C:/Projects/llm_mvp_core/10.LoRA/LoraLinear.cs:92); such a first step is not a proof of a dead A. For checking A a separately fixed non-zero B is needed.

## What is already provided by the test sources — without a launch

| Read test | What counter-evidence its construction gives | What it does not close |
|---|---|---|
| [ResponseSumAndBackward…, lines 173–202](C:/Projects/llm_mvp_core/Tests/DpoExactPairMaterialTests.cs:173) | An independent score and a central difference over all toy logits; 1/2 response targets; the exclusion of prompt/padding; the difference of the sum from the mean. | The derivative over q/v A/B and the summation of separate pairs. |
| [MatMulBroadcastBackward…, lines 399–458](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:399) | Independent loop-reference gradients for A `[2,3,2]` and a common B `[2,2]`, a finite difference over B. | The composite DPO loss and the real RP01 sizes. |
| [RmsNorm_BackwardMatchesReference…, lines 795–875](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:795) | An independent formula and a finite difference input/gamma, B=2,T=3,D=4, a non-uniform gamma, the case x=0. | The full pipeline and the quality of a free answer. |
| [LoraAttention_AllProjectionBGradients…, lines 878–927](C:/Projects/llm_mvp_core/Tests/LoraTests.cs:878) | Each q/k/v/o separately, logits → final norm → adapter, a finite difference of B for a weighted-logits objective. | In each case rank 1, one target, B=0; the coordinate of the maximal numeric B-gradient is compared. There is no A-gradient, joint q/v, exact DPO or paired/minibatch accumulation. |

The presence of these sources is useful: the local derivatives and the former break are not forgotten. **In the current research the tests were not launched; a PASS result on the current HEAD is not claimed.** Their meaning also cannot be extended to a numeric check of the whole RP01 only by the names of the tests.

## A minimal future discriminating check — NOT EXECUTED

The goal is to close one composite numerical link, and not to check once more the fact of a change of the checkpoint. Only after a separate permission for execution can the following limited work be assigned to a cheaper executor.

1. Fix the current source/config, an independent frozen reference, dropout 0, the exact material and two short admitted pairs with a different length of response and padding. Keep the actual RP01 topology/q-v recipients; do not change the corpus and do not assess the learning of a language by these two pairs. Set the weights/vector signals in advance and use exactly the objective `L` above.
2. Before the optimizer, get the analytic gradient of the two chosen/rejected graphs of each pair. At an isolated measurement keep the coefficients c_i computed for the full set: a separate call of StepVector with one pair renormalizes the weight and will not give the needed comparison. Compare the sum of the separately measured contributions with the common minibatch gradient and with the reverse order of the pairs. Execute the comparison at identical initial weights and an explicit zero starting Grad; it distinguishes a loss, a doubling and a transfer of a contribution between graphs.
3. On coordinates of q/v A/B of the first and last layer chosen in advance, compare the analytic gradient with the central difference **of the full scalar L**, and not with the change of the weight after AdamW. The reference and the other parameters are unchanged. The separate states B=0 and a small fixed B≠0 distinguish the expected zero dA at the start and a really wrong derivative of A.
4. Before getting the result, fix h, the absolute/relative tolerance and a repeat with h/2 for the stability of float32. A coordinate with a numerically indistinguishable derivative does not confirm the correctness of the whole matrix. Do not pick only a lucky coordinate after the computation. Separately read the Grad limit after a successful step, if the execution of a step is part of a future authorization; for checking the derivative the optimizer is not required at all.

A divergence in this check would localize an error of the composition, even if the 16 tensors continue to change. A coincidence would give a stronger counter-evidence to this hypothesis, but would not prove the trainedness of a random base, the sufficiency of q/v-only LoRA, the quality of the data or the coherence of free generation.

## The residual limit and the next exact source

Within the four given sections an unclosed external native kernel is not found: the owner of the considered MatMul/Transpose is established down to the managed implementation. Numeric results of their composition are not obtained. The rest of the attention chain is not turned into a total audit: for example, the calls `RotaryEmbedding.Apply` and `RepeatInterleave` are located in [CausalSelfAttention, lines 149–158](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:149). Their full backward mathematics was not checked in this packet; this is a limit of the conclusion, and not a found defect.

If a next **source-only** packet exactly on the gradient chain is needed, the exact primary input is the call `RotaryEmbedding.Apply` on q/k in the indicated `CausalSelfAttention` and its implementation `03.TransformerModel/Layers/RotaryEmbedding.cs`. This is a proposal of the next limit; the file did not extend the current audit. The historical learned donor remains a separate open question of report 39 and was not supplemented here by new archives.

Coverage: read in an addressed way are the named caller, the exact material, Tensor/operations, LoRA, the relevant loader/config, the rollback part and four test fragments; one historical RmsNorm diff is checked. The canonical AGENTS/CLAUDE and the seven requested docs/skills were used by earlier read and additional addressed excerpts. A full loading of thousands of lines, a full audit of the core, an independent review by another agent and a runtime check are not claimed. Only this Markdown is created; product/code/data/weights/runtime were not changed by this research. Git commands were used only for reading. All future actions above remain design, and not executed results.
