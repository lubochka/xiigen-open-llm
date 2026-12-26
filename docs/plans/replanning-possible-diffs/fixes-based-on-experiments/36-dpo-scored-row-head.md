# 36. Compute the language head only for the rows that take part in the DPO objective

**Q37 · The common switch-on is held.** In the ordinary policy and reference calls DpoTrainer first gets the full model.Forward, then scores the needed positions. This keeps the filtering of the scoring, but does not carry the selection of the rows into the output projection. The common mode is held.

The historical plan proposes `NHeadSelectedRowsLearningTests.cs` and `NHeadSelectionContractTests.cs`. At the slice `269916f26d1` these files are not in Git. The neighbouring current check is in [DpoExactPairMaterialTests.cs](<../../../../Tests/DpoExactPairMaterialTests.cs>). Until the limitation of the card is lifted, new tests under this proposal are not assigned.

**A good example for the acceptance.** Check at the place of the call at which moment the rows are selected: before the computation of the head or after the ready logits. **A bad example.** To count a mask of the ready logits, one and the same answer or a green DPO test as the introduction of the reduced projection. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q37>).

**The limit of the check, 16 November.** The historical 33/33 are the correct target positions of each of the two TRAIN rows under the reference prefix; `generate=0`, EXAM was not measured. This is a positive training readout, sufficient for the named comparison of equivalent output projections, but it is not a free answer. The equality of a small matrix computation and of its gradient with an independent oracle is an appropriate deterministic check. Do not turn it into a requirement of bitwise coincidence of all states, random answers and new training trajectories. Keep the historical identical weights as an observation. With a future separate assignment of the transfer the minimal training scenario of its own and the resource axis remain; P102, a new corpus, all domains and a full generation campaign do not become its preconditions. The present hold of the common mode is not lifted. [The justification](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-student-generation-and-test-boundaries.md>).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q37](01-registry.md#work-fix-nh). For the common switch-on the measured limitation of this row is in force. The return to the work follows the condition recorded for its domain. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-NH: Suspend the common transfer.** It entered the list because of a small saving. The training time loss is >5%; this is not a CPU growth allowed by the user.

- Accuracy: Both training rows 33/33 → 33/33; the final weights are identical.
- Useful result: Allocations 3 768 492 880 → 3 763 341 608 B (−0.1367%); peak −14.54%.
- Price and limitations: Time 34 925.9 → 39 406.1 ms (+12.83%); CPU +0.30%.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-nh).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN/CORE:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The rows that are spared do not change the meaning of the derivative

**Check `POST102-FIX-NH`. WRONG.** Only chosen/rejected are part of the objective, therefore the non-target vocabulary logits do not need a gradient.

**CORRECT.** The reduction concerns the sequence rows that are not scored, but inside a scored row the softmax normalizes the whole vocabulary. OneHot−softmax and the passing of the gradients into the shared parameters are kept.

**Addressed acceptance.** Check the objective/gradient/update parity separately on the assigned exact positions/mask with an independent oracle, then the ordinary consumer. ChangedCoordinateCount does not replace gradient equality, epsilon/decay are not excluded from the optimizer check. The spared resource window includes the actual required head rows.

Apply [the single context 40](../experimets/40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

In a training check the actual logits/vector/mask from the restored state must get into the assigned trainer/reader; a canned tensor is allowed only in a separately named component test. A zero optimizer step delta and unchanged weights do not prove the absence of Backward. The receipt distinguishes measured/structural/unknown; this boundary of the P08 consumer already had to be corrected. A reading of the reference cache or of the learned memory that is provided for by the contract is allowed: what is checked is the actual hit/miss and the binding to the correct state/key. The prohibition concerns a substitution of the checked producer by an oracle prepared in advance, and not the mechanism of FIX-LC itself.

For FIX-NH the source data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

For a DPO metric state the unit pair/step/panel, the weights and the phase. A counterexample of one step with margins [+1,-3]: the share of positive pairs is 0.5, the sign of a positive average is 0; a coincidence of these counts on the original experiment does not make them one metric. The check calls the full writer with metric_definitions, and not only the internal builder. An unmeasured time of SFT is null, not 0; do not rewrite the historical receipts.

Applicability: FIX-NH. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check separately the optimizer step, the scheduler step and the number of updates really applied. The counterexample P12: the imported moments of AdamW400 are compatible with a new epoch scheduler0; P10, on the contrary, uses a fresh DPO0. Do not carry the fresh/import rule over from a neighbouring experiment. After a refusal reconcile the weights, the moments, the RNG and the executed Forward/Backward; a report about correct answers without the assigned training does not close the training goal.

Applicability: FIX-NH. Control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-NH

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN/CORE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

ID: **FIX-NH**. Status: **a documentary candidate of the transfer; the native implementation and the tests are not done yet**. Ground: `N-HEAD-01 / NH01`, the completed A/B from [commit 885745ba](https://github.com/lubochka/llm_mvp_core/commit/885745ba5c9ba22397e87a293951a12665d5a864); the current recipients were checked on `3acae42f7ef474e449737a57f0cf064921c4bbc7`. The order is only [01](01-registry.md): after FIX-GB, the next is FIX-RMS.

**The meaning of the change.** During training the model processes the whole context. However, DPO scores only the tokens of the answer. Now the last linear layer translates all time positions into the vocabulary, including the ones that are not scored. The plan moves the selection of the needed rows to the place **after** the full transformer/finalNorm, keeping the gradient back into the full hidden state. The context and the attention are not reduced. This is an inner mathematical operation of the existing learner, and not a new domain, Unit or mechanism for choosing a route.

The measured saving is **5 151 272 allocated bytes over two real DPO updates, −0.136693%**. This is a success on memory allocations under the user's rule. The small size of the effect is not a ground for throwing the candidate away. CPU and wall deteriorated; the readiness for a transfer into all profiles is not proven by this. The training topic is **documentation**; the profile is an English description of the order of the arguments of a C# method; the recipient is the policy q/v-LoRA of the model `rp01-csharp-small/v1`.

## 1. What was measured and what exactly was read

Primary sources: [A/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/results/attempt-0001/A/metrics.json), [B/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/results/attempt-0001/B/metrics.json), [study](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/study.json), [one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/one-factor.diff), [source manifest](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/source-manifest.json). Their data were checked by reading, there was no new execution.

| Reading | A: full head | B: selected rows | Conclusion |
|---|---:|---:|---|
| Allocated bytes, the whole measured training cycle | 3 768 492 880 | 3 763 341 608 | −5 151 272, −0.136693% |
| Allocated bytes inside StepVector No. 1 / No. 2 | 1 882 852 120 / 1 882 987 984 | 1 880 280 568 / 1 880 408 264 | −2 571 552 / −2 579 720 |
| CPU, ms | 31 296,875 | 31 390,625 | +93,75, +0,300% |
| Wall, ms | 34 925,9295 | 39 406,1281 | +4 480,1986, +12,828% |
| Process peak, bytes | 1 190 719 488 | 1 017 573 376 | −173 146 112; an observation of the whole process, not a proven causal saving of the head |
| GC0 / GC1 / GC2 | 223 / 16 / 10 | 224 / 16 / 10 | GC0 +1 |
| D-T1 and D-T2, each TRAIN row | 33/33 before → 33/33 after | 33/33 before → 33/33 after | The result that was acquired earlier is retained; there was no EXAM |
| Loss over the two updates | 0.3575644 / 0.3298104 | the same | These are different lessons, not an independent proof of an improvement of the quality of B |
| Reward margin | 1.1646881 / 1.2564831 | the same | A/B coincide |
| Final optimizer step; adapter delta L2 | 2; 0.0035133162132961774 | the same | The updates took place, the result was not obtained by simple reading |
| Final weights SHA256 in raw | `554ac64bb4ce644d7c6d7102123081a17b967e2d8a6574703332710da3870546` | the same | A coincidence of the recorded digests, not a binary restore performed anew |

TRAIN NLL D-T1 `0,00016606865 → 0,00016609755`, D-T2 `0,00016750232 → 0,00016793211` grew slightly in both arms. Do not write that B raised accuracy, lowered NLL or accelerated the training. One sequential A/B does not prove a stable time effect.

The [historical report](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/results/attempt-0001/report.md) recognizes the gain in allocations, but the candidate is rejected as too small. What changes here is the **interpretation of the admission into the plan**, the old report is kept. `comparison.json` on reading returns a Git LFS pointer (`oid sha256:03c99db4c050798f7c466d2b95b134fae8fad438ff8165db06ac78dd2d9c3d8f`, size 10850). Its payload and the large arrays/binaries were not materialized by this session. The statements of the report about eight bitwise comparisons of logits and 32 gradient records are marked `reported`, not `independently_recomputed`; the checked raw loss/margin/readouts/digest are a separate level of evidence.

Two corrected inaccuracies of the description:

- 124 is the **full length of the side**, the prompt is 91, the scored response targets are 33. This is not an answer of 124 tokens.
- `budgetActual.backwards=8` per arm is an erroneous aggregation. [Bridge:340–347](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/Common/ContinuousLearning/NHeadExperimentBridge.cs#L340-L347) writes `batches.Count * 4`. The sum of `timing.Backward.CompletedCalls` is 2+2=**4**, B `rowSelect.backwardCalls=4`; [native StepVector:900–905](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/11.DPO/DpoTrainer.cs#L900-L905) makes the chosen/rejected backward. Raw is not rewritten; the new receipt counts the actually completed calls.

## 2. The checked recipients and the chosen change

| Existing part | Now | What is planned |
|---|---|---|
| [LlmModel.Forward:218–242](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/03.TransformerModel/LlmModel.cs#L218-L242) | After all blocks/finalNorm: `x = _lmHead.Forward(x, cancellationToken);` for all T rows | The new `ForwardSelectedOutputRows(Tensor tokenIds, IReadOnlyList<int> rows, bool training, CancellationToken cancellationToken)` calls the existing full `ForwardHidden`, then the selection, then the same `_lmHead`. The ordinary Forward is kept |
| [TensorOps.AccumulateGrad](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/00.TensorCore/Core/TensorOps.cs#L981) | The accumulation of the gradient already exists; there is no separate selection for the head | The new `SelectTimeRowsForHead(Tensor x, IReadOnlyList<int> sourceRows, CancellationToken cancellationToken)` returns `[1,R,H]`, keeps a defensive copy of the indexes; the backward does a scatter-add into `[1,T,H]` through AccumulateGrad |
| [DpoTrainer:992–1031](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/11.DPO/DpoTrainer.cs#L992-L1031) | After CaptureBatch the exact carrier is validated; BatchLogProbs and ForwardPolicyBatchLogProbs call the full head | Only for an exact carrier that is already checked build separate chosen/rejected maps, call the reference with training=false, the policy with training=true; legacy stays full |
| [Score/backward:1036–1134](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/11.DPO/DpoTrainer.cs#L1036-L1134) | The logits row i scores `ids[i+1]`, mask[i+1]; exact sum, legacy mean | The compact row j reads the original row i=map[j], target ids[i+1]. Add a private selected-score helper; keep the old four-argument ComputeTargetLogProbs. The backward takes the map into account without a loss of the last selected row |

`PolicyLogProbGraph` gets a sixth field `int[]? OutputRowIndices`. **A compatible route is chosen:** keep the real five-argument constructor, which delegates to the six-parameter one with null. For the full graph the old callers/reflection continue to work; the selected graph passes the map explicitly. A simple optional sixth parameter is not enough for `Activator.CreateInstance`.

The algorithmic product diff is limited to three files: `00.TensorCore/Core/TensorOps.cs`, `03.TransformerModel/LlmModel.cs`, `11.DPO/DpoTrainer.cs`. The native `[1,T,H]`, the non-empty strictly increasing map, the bounds and the cancellation are checked before the computations of the selection. Duplicates/a permutation/an empty map/batch>1 are an explicit ArgumentException/ArgumentOutOfRangeException of the primitive. An incorrect exact carrier is rejected by the existing CaptureBatch **before** the permit/the model; a fallback must not hide an error of exact. An empty response is impossible for a valid exact according to [Validate/Match](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/11.DPO/Models/DpoExactPairMaterial.cs#L122-L181).

The path of participation: existing logical DPO materialization → captured exact carrier → `DpoTrainer.StepVector` → the full transformer with q/v adapters → selected head → DPO gradient → adapter AdamW update. Materialization, authority, objective version, tokenizer, reference state and publication remain a subject of the former contracts. This is not a new admission and not a bypass of the server gate. `BatchLogProbs` also serves EvaluateMany: the numeric answer for this caller must be kept. The measured saving of NH relates to training, a saving of EvaluateMany is not separately claimed.

Do not transfer `NHeadRowSelectDiagnostics`, the experiment observers/authority issuer or the source-copy host into the product. FIX-PD reduces the padding before the model, FIX-GB changes the MatMul backward, FIX-TS changes the preparation of the tokenizer; these are other factors. The changes of these plans that are already accepted separately are the same in A/B; for FIX-NH do not introduce them and do not roll them back.

```mermaid
classDiagram
    class DpoTrainer {
        StepVector()
        BuildScoredRowMap()
        BackwardLogProbs()
    }
    class LlmModel {
        ForwardHidden()
        ForwardSelectedOutputRows()
    }
    class TensorOps {
        SelectTimeRowsForHead()
        AccumulateGrad()
    }
    DpoTrainer --> LlmModel : full context and selected head
    LlmModel --> TensorOps : selection of the rows
    TensorOps --> LlmModel : gradient into the original positions
    note for DpoTrainer "The existing learner; the map and the graph field are planned"
    note for LlmModel "ForwardHidden exists; the selected API is planned"
    note for TensorOps "The new selection keeps the former accumulation of the gradient"
```

Legend: the classes exist; the new methods are explicitly marked in the table. The arrows show the call and the passing of the gradient back, not new semantic edges. The scenario exact: T124, prompt91 → rows90..122 → 33 rows of logits → two policy backward per pair. Legacy: the former Forward/mean without selection. Invalid exact: refusal before the first model call.

## 3. The mathematical ground and the domain limits

In the [native Linear](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/00.TensorCore/Layers/Linear.cs#L11-L50) W is stored as `[V,H]`, and the head of the model is `useBias:false`. Let us denote the full hidden state X[T,H] and the selection matrix S[R,T]. Then

`Z = X Wᵀ`, `Z_selected = (S X) Wᵀ = S (X Wᵀ)`.

For the same output gradient G[R,V]: `dX = Sᵀ G W`, `dW = Gᵀ S X`. A frozen head does not cancel dX: the upstream LoRA adapters are trained through it. With the same saved logits/masks the DPO log-softmax, sumTargets, the preference derivative and the signal weight keep the same loss function. The map is defined as `i ∈ [0,T−2]`, if `responseMask[i+1] > 0`, the target is `ids[i+1]`. The row i must not be selected by mask[i], and the last selected j must not be thrown away as if it were the full-sequence tail.

This is a derivation of our own from the associativity of the linear map and the chain rule; it supports the experiment, but does not replace it. A bitwise coincidence in floating point does not follow from the algebra for any new kernel: the native A/B below checks the same order of operations and the result on a concrete build.

**The key limitation:** S is applied after the full attention/finalNorm. The zero dX of the rows that are not selected relates to the output of the transformer; the gradients of the prompt positions inside the attention can be nonzero. To select the response tokens before the attention is another algorithm, a wrong one for this transfer. Do not reduce the prompt context and the q/v-LoRA dropout/RNG. The established profile has LoRA dropout0; a model with a head adapter, a row-mixing head, another batch shape or another runtime does not automatically get the statement of the measured success.

The algebra is not specific to C#, but the useful resource result was checked only in the given topic/profile. AST KNN, the POS order, translation and outer routing did not get a measurement of NH. Therefore the candidate stands among the resource factors that directly take part in training, and is not presented as a universal quality or a new routing.

## 4. The exact set and the restoration without a new training of the start

The source is the existing `experiments-v2/RP01-MICRO/NH01/train.jsonl`, SHA256 `91f9409b03dce081e9cd8f431f52fa4157715c44c9d8d22d561fe87fd79a8a95`, 848 bytes; two rows D-T1/D-T2. The full record of these rows is also given in [29§3](29-matmul-right-gradient-locality.md). There is one topic: documentation of the order of the arguments. The pairs change the order `first-second` / `second-first`, the right and the wrong English answers swap places; there is no translation/orchestration in TRAIN. The composition, the order, the raw text and the metadata `dataset_version=n62-csharp-subtraction-v1` are not edited by the executor.

The ready donor is `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-segmented/v1/`; the passport and all hashes are in [02§11](02-learning-state-and-fixtures.md#new-resource-fixtures) and [28§3](28-dpo-tokenizer-snapshot.md). In particular:

| Object | SHA256 and purpose |
|---|---|
| bundle.json | `da3f8dda39ff980c24013a27b8253a3861e8514e2cc16aee5b787cc41f42814d`; COMPLETE/learning_qualified |
| S0.weights.bin | `a3cad45680c0953ffd03ca52a32d80f0afa5547015e493907af6811cf85cd9c5`, 47 899 519 bytes; policy |
| S0.rng.json | `f819248e615f50e41c22db16d5fac5116809857d195d3b9d149c9b6ec580ba9b`; policy RNG |
| The saved digest of the adapter float values | `9cf24bf8b5e13144c20c28ed91215683cd58c7a94c116be1b2a75056c3568439`; **not** the hash of the weights file |
| B0 weights / manifest | `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911` / `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`; the independent frozen reference |

Model profile: V629/C2048/H512/L4/heads8/KV2/FFN1408, seed20261014, q/v rank8/alpha16/dropout0, 16 adapter tensors and 53 248 trainable elements. The initial policy/reference are built separately by the standard `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart`, the B0 identity is checked; only the policy gets the S0 weights/RNG. [Bridge:118–128,625–656](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/Common/ContinuousLearning/NHeadExperimentBridge.cs#L118-L128). The DPO optimizer is new, step0. S0.optimizer contains the historical SFT1000 and **is not imported** as a DPO continuation. Producer1000 is not repeated.

LearningRate1e-5, AdamW beta1/beta2/epsilon and weightDecay0.01 are the current native ProductionOptimizerSettings; beta DPO0.1. Save the full record and check the equality of A/B, do not change the settings for the sake of a coincidence with the historical number. Carriers: prompt91, sides124, padded124,33targets; digests D-T1 `7b96136c03f8d04797f3c9b6e93775468fb09b1d4065657eb535aac4d19199a3`, D-T2 `c82e8b8eccdaf4081efff76c502710475ebf05644ee45a34e58e2705469929d6`.

The future small fixtures: `Tests/Fixtures/ExperimentFixes/v1/NHeadSelectedRows01/{manifest.json,train.jsonl,historical-A.json,historical-B.json}`. The manifest points to the pinned source/evidence and to the read-only donor, it does not duplicate 48MB into every attempt. Before the model call check bytes/hash/length, tokenizer/topology/RNG and the native DLL identity. An LFS pointer instead of bytes, a missing bundle or an incompatibility is a concrete `blocked-input`, 0 training, without a search for an alternative. A check of a real restore is not claimed by this document.

## 5. One native A/B receipt, suitable for all assertions

The future files: `Tests/ExperimentFixes/NHeadSelectedRowsLearningTests.cs`, `NHeadSelectionContractTests.cs`; the common fixture loader and the two-stage runner from [03§13](03-test-and-execution-contract.md#nhead-native-transfer). For NH its own matrix 03§13 is in force; its filters/budget are not replaced by the matrix GB/RMS/BW from 03§9. Namespace `LlmFromScratch.Tests.ExperimentFixes`.

The main Fact is `NHeadSelectedRowsLearningTests.RestoredDpoPair_PreservesResponseLearning`. In both builds one test source calls the existing native DpoTrainer API; B differs only by the three product files of §2. Do not copy the experiment DpoTrainer into B. The native test-only admission is the existing TestLease/`DpoProjectLoraRecipient.Capture`/`DpoExecutionProfile.Capture`/`CreateForProjectLora` from [DpoStepVectorTimingTests:212–220](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/Tests/DpoStepVectorTimingTests.cs#L212-L220). There is no new public bypass of authority; this is a core-learning proof, not a production publication/admission proof.

For each arm:

1. Restore policy=S0, reference=B0, fresh DPO0. Read D-T1/D-T2 by teacher-forcing with the full head, like [Score in the bridge](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/experiments-v2/RP01-MICRO/NH01/Common/ContinuousLearning/NHeadExperimentBridge.cs#L499-L520): the input contains `ids[0..Length−2]`, the targets stay from the full carrier. 33/33 and exact=true on every row are mandatory. 0→0 or another start is not accepted.
2. Exactly two `StepVector`, with one batch each, D-T1 and then D-T2, steps1/2. Save the actual timing, loss/margin, the AdamW step, a nonzero adapter delta. Reference/base do not change.
3. Two full diagnostic TRAIN readouts after. Save their NLL/ranks/exact; a nonzero TRAIN and the completeness of the answer are mandatory. Save the keyed adapter values, the optimizer state, RNG and the final checkpoint. Do not generate free answers for the sake of a new reading.
4. Compare the A/B carriers/readouts/loss/margin/adapter floats/optimizer/RNG on one runtime; parity is expected. Do not compare Path/timestamps/arm as state. The before/after values are written even on an assertion failure; a field that was not performed is `not_reached`, not an invented zero.

`StepVector` already makes the publication. The native checkpoint filenames are taken from `BuildPolicyCheckpointFileName`/`BuildMetricsFileName`, the canonical writers are not called with an arbitrary name `after.rng.json`. The test-state snapshots are written by a separate test serializer after the measurement and are not presented as a canonical product checkpoint. The previous snapshots/results are kept.

The measurement of allocated/CPU/wall is the sum of two intervals around the real StepVector; the before/after readouts, the restore and the additional hash/export are moved outside. The native publication inside StepVector stays inside. The historical whole-loop included an additional observation; compare the native A/B with each other and show the historical values separately. −0.136693% does not turn into a mandatory threshold of CI, and a disappearance of the gain in the native receipt is not hidden. The parity must not be weakened for the sake of a resource gain.

**The main budget A+B:** 4 DPO updates,16 training forwards (8 reference+8 policy),8 backward,8 diagnostic TRAIN forwards,4 optimizer applications. Per arm: 2/8/4/4/2. 0 SFT/producer/EXAM/Generate/teacher calls. All checks of the result read one receipt; there is no separate fit for a report, E2E, a weight or a chart.

## 6. The exact repair of the existing tests and the new independent oracles

No runs were launched to look for fresh failures. Below is the checked contract and the expected risk during the transfer, not an invented current fail.

| Existing method, namespace LlmFromScratch.Tests | Risk / action |
|---|---|
| `DpoExactPairMaterialTests.ResponseSumAndBackward_MatchIndependentFiniteDifferencesWithPromptAndPaddingExcluded` (responseCount1/2) | The helper [lines 457–462](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/Tests/DpoExactPairMaterialTests.cs#L457-L462) calls the graph constructor5 through reflection. A direct record6 will break the setup before the gradient. Keep the real ctor5 in the product; the old independent finite differences and tolerance0.0002 stay |
| `DpoExactPairMaterialTests.EvaluateMany_ConsumesResponseSumWhilePublicAverageRemainsLegacyMean` | Checks a real additional caller. The exact EvaluateMany keeps the sum; the public average stays mean/full; do not change the independent expected |
| `DpoObjectiveConsistencyTests.LegacyJsonAndPublicAverage_AreUnchanged` | The old JSON and the legacy/full scoring are kept. The selection does not permit a change of the objective identity or of the serializer |

These are four existing cases/arm, **0 optimizer updates**. Their small inference calls are separate from the main budget: EvaluateMany-test10 model forwards/arm, legacy-average-test2/arm; the finite differences work with ready logits,0model forwards. In total 24 auxiliary tiny forwards A+B, not additional H512 readouts and not new successes. The test BPE setup of these existing methods is kept; its own operations are not part of the StepVector metric.

The new `NHeadSelectionContractTests` is executed **only in B**: the methods are absent in A. The common test source gets the new methods through unambiguous reflection signatures/typed delegates, so that the baseline A compiles without the new APIs. Resolve these signatures and create the delegates lazily inside the corresponding B-only Fact, without a static/module initializer: the discovery of A must not look for the absent API. The absence of a method during the execution of B is a fail, not a Skip. Exactly six Facts:

| New method | Given data and the independent expected |
|---|---|
| `SelectRows_ScattersNonuniformGradient` | X[1,4,2]=[[1,2],[3,4],[5,6],[7,8]], rows=[1,3], Y=[[3,4],[7,8]], upstream=[[2,3],[5,7]]; dX=[[0,0],[2,3],[0,0],[5,7]]. A second fresh selection/backward without ZeroGrad doubles the accumulated dX |
| `SelectedLinear_MatchesFullValuesAndBothGradients` | The same X, W[3,2]=[[1,0],[0,1],[1,-1]], rows=[1,3]. Y=[[3,4,-1],[7,8,-1]], G=[[1,2,3],[-1,4,2]]. dX of the selected rows=[[4,-1],[1,2]], of the others 0; dW=[[-4,-4],[34,40],[23,28]]. Compare with the full Linear and with a zero upstream of the rows that are not selected; the expected is set independently |
| `ScoredMaps_KeepShiftUnequalSidesAndLastTarget` | T6,prompt2; chosenMask=[0,0,1,1,0,0]→[1,2], rejectedMask=[0,0,1,1,1,0]→[1,2,3]. The last selected j takes part; the original row T−1 is never a target predictor |
| `SelectedScoreBackward_MatchesIndependentFiniteDifference` | fullLogits[1,6,3] with RequiresGrad=true, row i=[i,−i,i/10], ids=[0,0,1,2,1,0], mask=[0,0,1,1,1,0], rows[1,2,3], upstream−0.37. First SelectTimeRowsForHead(fullLogits, rows) → compactLogits[1,3,3], then the selected score and PolicyLogProbGraph with this map → BackwardLogProbs. The independent log-softmax loss is taken on the original full logits and only on the target pairs(1,1),(2,2),(3,1); finite difference eps0.001/tolerance0.0002. Compute the oracle in double before the division by 2×eps; do not increase the tolerance. Check the compact grad and the scatter into fullLogits.Grad, do not compute the expected value with the new helper |
| `Selection_CapturesMapAndPreservesFrozenInput` | rows=[1,3]; after the forward the caller changes them to [0,2]; the backward still gets into 1/3. A separate X RequiresGrad=false gives Y.RequiresGrad=false and does not create a path to X |
| `Selection_RejectsUnsupportedShapeIndicesAndCancellation` | shape[2,4,2]; empty; rows[1,1],[3,1],[-1],[4]; a token that is cancelled in advance. Check the named ArgumentException/ArgumentOutOfRangeException/OperationCanceledException without a partial gradient mutation |

The contract cases are 0 training/optimizer, they do not replace the learning receipt. The Primitive/mask delta is checked directly, and the whole LoRA gradient path is checked by the real main updates with the saving of the final native state. If an independent oracle that passed earlier fails only in B, repair selection/indexing/scatter or the caller contract, not the gold, target counts, test tolerance or dropout settings. If A fails too, save the baseline diagnostic and apply the limited [03§2](03-test-and-execution-contract.md); do not repair the whole solution. The common build precondition is [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite).

## 7. The feasibility of the future transfer and E2E

The extension of the common runner is assigned in [03§13](03-test-and-execution-contract.md#nhead-native-transfer). **One canonical root `C:/Projects/llm_mvp_core`, one branch `codex/dpo-implementation`; without worktrees/checkout/branch switch.** First the common harness commit A and its baseline/learning; only after the terminal A come the three product edits and commit B in the same root, then the candidate stage. Tests/fixtures/donor/runtime are the same; B is linked with the unchangeable A intent by a separate CreateNew candidate-binding. Output `C:/Projects/llm_mvp_core/artifacts/fbe/FIX-NH/attempt-0001/`. The SHA are taken from these concrete commits; the runner does not correct a mismatch by a reset/a copy/a change of the branch.

~~~powershell
# Stage A: before the change of the three product files
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-NH -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit

# Stage B: after the terminal A and a separate product commit in the same root/branch
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-NH -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

These are **planned commands of two stages**, the runner/tests are not created yet. Discovery: A5cases (4existing+1learning), B11 (4existing+6contract+1learning). Five test processes, grouped by stages: existingA → learningA; then after the product commit/Rebuild/discovery of B: existingB → contractsB → learningB. In total there are two Rebuild of the selected Tests project and two discovery; A is not repeated after the passage to B. The commands use the exact FQN, like 03; the whole Tests/solution is not launched. Learning watchdog15min/process, build15min, the others 5min; this is the upper limit of the waiting, not a number of additional steps. One handle is awaited by the regular wait≤60sec per call in the same turn until terminal, without a background sleep/polling script and without a duplicate run. A completed attempt returns the ready receipts; the formatter reads them without repeated training.

[20§12](20-prompt-domain-e2e.md#ks-nh-sk-e2e) links this factor with the former learned prompt→domain→receiver path: the row map is created only inside the DPO learner that is already chosen and admitted, prompt/metadata do not choose a foreign checkpoint/optimizer. On the former Q1–Q6 observe the absence of foreign DPO sessions; 0 new requests/trainings/H512 restores. The positive learner is checked once here. N-Head did not train the outer router and does not give a new FlowRef or a right to bypass the Wiki gate.

## 8. The prompt to the executor and a verifiable completion

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/36-dpo-scored-row-head.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Perform only the separately assigned FIX-NH. This document is now a plan.
Model of the executor: the actual default of the current session, without an override; the report is in Russian.
Read AGENTS.md/CLAUDE.md; docs/skills/architect-behavior-classifier-SKILL.md,
planning-session-startup-SKILL.md, phase-planning-SKILL.md, plan-review-SKILL.md,
code-examination-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md,
human-readable-architecture-audit-SKILL.md, human-communication-GLOSSARY.md; the common 01–04 and 36.
NAMED_CHECK NH-LEARNING-BOUNDARY:
WRONG: to cut the prompt before the attention, to count 0→0 as a success, to replace trainedS0 by B0,
to import SFT1000 moments into DPO, to copy telemetry/authority from the experiment,
to count response124, to require 8backward/arm, to break the graph ctor5 or to weaken the finite differences.
CORRECT: the full ForwardHidden, the selection before the head; policyS0/referenceB0/freshDPO0;
two fixed pairs, 33/33before/after, 2updates/4backward/arm; a compatible ctor5;
the three given product files, nativeB, all positive and negative axes are saved.
Any measured useful improvement is a success on its metric and profile; a growth of accuracy is not required.
The historical success does not mean that the new native result is already measured.
Do not look for a place/model/set/format: the paths, the runner, the budgets and the report are set by this card and by 03.
First read an existing attempt; use the terminal receipts without a new fit.
One launch is one handle; the regular wait in the same turn until terminal, no tight polling and no early final.
STOP/NEXT immediately: do not continue the former report, test, commit or correction.
The next ID is taken only from 01; do not delete and do not rewrite the old experiments/results.
~~~

The future `report.md` and `report-for-user.md` go into the named attempt folder according to 03§8. The criterion of completion: the exact product diff is checked, the existing independent tests are kept, the six contracts passed, the main native A/B is completed with a positive TRAIN and with the actual budget, all resource/quality deltas are visible, the real native recipient is confirmed. The measured historical candidate is kept regardless of the future decision of the user about the introduction; do not present a documentary publication as a performed transfer or as a general production PASS.

> Note of 22 November 2026 (executor): I moved the selection of the rows inside the output projection
> in the three assigned files. `00.TensorCore/Core/TensorOps.cs`: the new
> `SelectTimeRowsForHead` leaves the named time rows of the tensor `[1,T,H]`, keeps
> a defensive copy of the indexes and scatters the gradient back into the original positions through
> the existing accumulation. `03.TransformerModel/LlmModel.cs`: the new
> `ForwardSelectedOutputRows` calls the existing full `ForwardHidden`, then the selection
> of the rows, then the same `_lmHead`; the ordinary `Forward` was not touched. `11.DPO/DpoTrainer.cs`:
> `BuildScoredRowMap`, `ScoreSelectedSideLogProbs`, `RequireSelectedRowShape`,
> `BackwardSelectedLogProbs`, the sixth value of the graph `OutputRowIndices` and the record
> `ForwardRowCount`; the old material stays on the full projection.
>
> The set of the scored rows is taken from the already existing mechanism, and is not derived anew:
> the boundary of the rows is `11.DPO/DpoTrainer.cs:1645` (the end of `SideTargetRowCount`, moved out into the common
> `SideScoredRowCount`, which is now used both by the counting of the rows and by the builder of the map);
> the rule of the mask and of the target is `11.DPO/DpoTrainer.cs:1686-1691` (`AccumulateTargetLogProbs`:
> `mask.Data[i + 1]`, `ids.Data[i + 1]`, the logits row `i`); the mask itself is
> `11.DPO/DpoTrainer.cs:1457-1460` (`TargetMask`); the length of the side is
> `11.DPO/DpoTrainer.cs:1487-1505` (`SideUsefulLength`). That is, the map equals
> `{ i : 0 <= i <= usefulLength-2, mask[i+1] != 0 }`, exactly as §3 sets it.
>
> The coincidence with the former path is proven through the ordinary caller on one minimal
> pair: the preference score of the reduced path coincided with the former full path exactly
> (-11.130258) and with the independent reference in double precision within the tolerance of the card
> 0.0002, while the reference without the last target diverges by orders of magnitude; the gradients coincided
> element by element over all 16 entries of `model.Parameters()`, and separately both gradients of the linear
> layer coincided with the independently set numbers of §6 (`[[4,-1],[1,2]]` and
> `[[-4,-4],[34,40],[23,28]]`). The narrowness was checked on the actual work of the row-by-row kernel:
> 2 x 256 = 512 cells instead of 3 x 256 = 768; the bad example named by the card (to compute
> everything and then to cut) is caught by this check. Both sides are consistent: the map is built
> by one method and is given both to the frozen reference (`training: false`, `BatchLogProbs`) and to
> the trainable model (`training: true`, `ForwardPolicyBatchLogProbs`).
>
> Run with addressed method filters, 26 cases, 0 failures:
> `DpoExactPairMaterialTests.ResponseSumAndBackward_MatchIndependentFiniteDifferencesWithPromptAndPaddingExcluded`,
> `DpoExactPairMaterialTests.EvaluateMany_ConsumesResponseSumWhilePublicAverageRemainsLegacyMean`,
> `DpoObjectiveConsistencyTests.LegacyJsonAndPublicAverage_AreUnchanged`,
> `ActualEntrypoints_SelectProfileObjectiveAndPersistIdentity`,
> `MixedProfiles_ReportNoHomogeneousVersionAndKeepEachProfileLoss`,
> `UnequalWeightsAndSignals_ScaleReportedLossAndActualOptimizerMomentsBySameFactor`,
> `RealProjectLora_ImprovesChosenPreferenceAndChangesOnlyAllowedAdapterKeys`,
> `ComposedDpoGradientTests.AnalyticDerivativeOfRealPreferenceStep_AgreesWithIndependentCentralDifference`,
> `FrozenBaseReferenceAndReadout_StayIntactWhileOnlyAdaptersMove`,
> `LiveComparisons_ReproduceSavedExperimentEvidence`,
> `DpoValidLengthForwardTests.ShiftedUnequalPair_ForwardsEachSidesOwnLengthAndKeepsFullTargets`,
> `DpoValidLengthDropoutScopeTests.ZeroDropoutTakesOwnSideLengthWhileNonzeroDropoutKeepsThePaddedRow`,
> `DpoShiftedContextContractTests.ShiftedProfile_FeedsPrefixScoresShiftedTargetsAndAcceptsOneBeyondTheWindow`,
> `DpoTrainerOptimizerStateHandoffTests.ExactRecipient_RandomStateSnapshotReadsStepWithoutFullOptimizerExport`,
> plus the new `DpoScoredRowHeadTests` (two checks). The evidence and the exit codes of every step are in
> `artifacts/fbe/FIX-NH/q37-scored-row-head/console.txt` and the subfolder `steps`.
>
> A finding for the architect. §2 of the card lists three existing checks at risk,
> but after the card the checks of FIX-PD and FIX-SC appeared, which read the LENGTH OF THE INPUT of the model through
> the number of prediction rows. The reduced projection no longer returns one row per position
> of the input, therefore this channel of observation stopped working: two such checks failed
> (expected 8, actual 5; expected 2, actual 1), and the third one passed only by a coincidence of the numbers with
> a request of one token. I did not change the expected values; I replaced the channel by the measured
> `ForwardRowCount`, the width of the very tensor of tokens that the product gave to the model,
> so that a substitution of the common padded row for the side's own length is still caught.
> This is the only addition beyond the letter of the card, and it was made for the sake of keeping the strength of two
> already accepted checks. Also: the five-argument constructor of the graph had to be declared
> `public`, otherwise `Activator.CreateInstance` does not find it; this was caught by the new check.
>
> The number of the price written in the card (training time +12.83%) was accepted by the owner on 22 November
> 2026 and is not a gate; the historical number was not remeasured, the resource was not
> measured here.

## Addition of the audit of 22 November 2026 — keep the transferred factor in the new branch

The slice `299656ac7ab1efbd59615f1be39675efe5da7d76`. The main transfer is performed: exact policy/reference build the map of the scored rows; `LlmModel.ForwardSelectedOutputRows` selects the rows after the full attention/finalNorm and before the head. The current branch `DpoTrainer.BackwardLogProbs:1863–1866` with a non-empty `OutputRowIndices` immediately passes the work to `BackwardSelectedLogProbs`.

The later card 60 moved scratch out of the loop only in the old full-head backward. In the current selected path `DpoTrainer.cs:1964–1979` the array `expVals = new float[v]` is still created inside the loop. The executor of 60 honestly left this recipient outside its own narrow task; this is an omission in the planning of the composition of already accepted transfers, not a loss of a gradient and not a ground for cancelling 36 or 60.

The next separate small repair is to apply the already proven factor 60 to `BackwardSelectedLogProbs`: one local array after `cnt <= 0` and before the loop over the rows; `expSum` stays inside, the whole array is overwritten by every row. Keep the map, `ids[i+1]`, the mask, the sign of the derivative and the scatter. Do not introduce a pool, a common cache or a new mathematical factor.

The minimal check is one existing tiny exact-DPO fixture with two different selected rows: the non-empty map really switches on the selected path, both rows give the expected gradient, the scratch belongs to one call. Test 60 with `Assert.Null(GraphOutputRowIndices(graph))` keeps its check of the full path, but does not replace this case. A new training of the experiment and bitwise comparisons of the whole state are not needed.

The original `experiments-v2/RP01-MICRO/NH01/results/attempt-0001/report.md` was read: its measured saving of allocations is 5 151 272 bytes over two updates, with eight training Forward and four Backward per arm. This is a historical profile; the common resource effect of NH+BWS was not measured and the percentages are not added up. The old decision of the report about a too small gain is kept as history and does not cancel the current order of the owner to transfer the proven logic.
