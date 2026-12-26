# TEST-ORDER — cover the order of DPO and SFT on one saved trained state

### Which conclusions about the order withstood the extension of the trajectory

In CDG63 (`c62acfd85fe`, experiment No. 139) by `heldoutMarginTwo`, A and B had −0.085819 and −0.107431 at step 290. At step 410 it became −0.069308 and −0.050965. The order of the arms changed with the extension of the same trajectories. In the subsequent CDG65 (`905d552b425`), out of 121 stops the share of right tokens is higher in A at 117, while the mean margin is higher only at 53. These measurements relate to the two schedules named and to the measure named. [The review of No. 139](../../../../experiments-v2/RP01-MICRO/CDG63/results-01/report.md) · [The continuation, No. 141](../../../../experiments-v2/RP01-MICRO/CDG65/results-01/report.md).

**A good example.** For a card about the order of the stages check which updated object the next executor got and when. For a description of the effect refer to the saved comparable steps. **A bad example.** To assign an order from one lucky moment, or to require in CI that the margin of the trainable part always wins after a given number of lessons. The old comparative conclusions of No. 134–138 are revised in the primary report.

### What the answer of the trained unit is checked for · 15 November

**A good example.** In the already measured pair D2 compare the preference for the right answer on one and the same request in the final states of the two schedules. The final chosen–rejected differences here are +0.075713 and +0.076331. A positive sign is kept by 2 of 4 pairs in both variants. State which result changed and in which comparison.

**A bad example.** To check the queue of the DPO/SFT calls, or to present only the reward before the update, and to declare an improvement of the answer given out. The measured shift of D2 is enough for a narrow conclusion about the score of this pair. A rebuilding of the regular schedule and a repetition of the original experiment are not part of this acceptance.

**Q47, how to read the result of the order of the stages.** A good example is to check the order of the calls and the origin of the two D2 scores by an automatic test. For the conclusion already made about the text, read the saved continuations. All four final greedy texts of A matched B, all eight readings stopped at the limit 64. A bad example is to derive an improvement of the free answer from the change of the margin 0.075713 → 0.076331, or to require the literal text of a greedy output from a model with a random selection of tokens. For the card of the phases this new run is not required. [The final readings of A](../../../../experiments-v2/RP01-MICRO/OR01/results/attempt-0001/A/evaluation/A1) · [The final readings of B](../../../../experiments-v2/RP01-MICRO/OR01/results/attempt-0001/B/evaluation/B1).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q47](01-registry.md#work-test-order). This is a separate task to check the training. The product executor takes it only by an assignment to this row. Compare the stages on one original trained state and the fixed lessons of OR01. Read the answer after each stage. Keep the regular order DPO → SFT. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN:** Keep the assigned lesson/RowId and before→factor→after by the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

In a training check the actual logits/vector/mask from the restored state must get into the assigned trainer/reader; a canned tensor is allowed only in a separately named component test. A zero optimizer step delta and unchanged weights do not prove the absence of Backward. The receipt distinguishes measured/structural/unknown; this boundary of the P08 consumer already had to be corrected. A reading of the reference cache or of the learned memory that is provided for by the contract is allowed: what is checked is the actual hit/miss and the binding to the correct state/key. The prohibition concerns a substitution of the checked producer by an oracle prepared in advance, and not the mechanism of FIX-LC itself.

For TEST-ORDER the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

For a DPO metric state the unit pair/step/panel, the weights and the phase. A counterexample of one step with margins [+1,-3]: the share of positive pairs is 0.5, the sign of a positive average is 0; a coincidence of these counts on the original experiment does not make them one metric. The check calls the full writer with metric_definitions, and not only the internal builder. An unmeasured time of SFT is null, not 0; do not rewrite the historical receipts.

Applicability: TEST-ORDER. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check separately the optimizer step, the scheduler step and the number of updates really applied. The counterexample P12: the imported moments of AdamW400 are compatible with a new epoch scheduler0; P10, on the contrary, uses a fresh DPO0. Do not carry the fresh/import rule over from a neighbouring experiment. After a refusal reconcile the weights, the moments, the RNG and the executed Forward/Backward; a report about correct answers without the assigned training does not close the training goal.

Applicability: TEST-ORDER. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification by the new audit of 27 October: TEST-ORDER

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**A clarification of the execution, 27 October 2026.** Both sequences begin with one full S0, but inside each arm the state between DPO and SFT is not reset. Otherwise two independent steps are checked instead of the order of training. The gold and the readout framing are pinned before both arms and are not taken from the last training target. The saved intermediate/final states and counters must distinguish a lost first step from an admissible close quality. The computation of the report uses the ready readouts without one more DPO/SFT.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Status: **a plan of a learning coverage of the native stages and a limited candidate for a change of the order**. The ground is `E-DPO-SFT-ORDER / OR01`, the state of the sources and the results `213f0c9b0568384632ab6bb5a67c57d6f17b3df9`. Date: 22 October 2026. The new document does not assign a transfer of the new order into production and does not repeat FIX-MC. The current stage is documentation: the product code was not changed; the build, the tests and the training were not launched.

The ID is `TEST-ORDER`; the destination file is `25-dpo-sft-order-learning-coverage.md`. Mandatory are [the map of the state](02-learning-state-and-fixtures.md), [the contract of the tests and the execution](03-test-and-execution-contract.md) and [the order of the registry](01-registry.md). The report and the prompt are in Russian; the model of the executor is the current model of the session by default.

Before the baseline A perform [the common native build precondition 02§10](02-learning-state-and-fixtures.md#native-build-prerequisite): exclude the archived Rp01Micro source from 35 only if it has actually got into Compile, keep the same build setup of A/B and check the origin of the types used. This is a plan of a limited repair of the build with 0 training; it was not executed in this session.

## 1. What exactly improved

[The original report](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/report.md) calls the result practically indistinguishable and denies the necessity of a code change. By the rule of the user this does not nullify the small measured useful changes. They must be kept as a narrow result, with all deteriorations stated at the same time.

The factor is **the order of the same updates**: A performs DPO on two pairs, then SFT on S1 and S2; B performs SFT on S1/S2, then DPO. In both arms the SFT optimizer is imported at step 1000, the DPO optimizer is new at step 0. This is not the comparison reset/import from FIX-MC.

The common trained start has already acquired the four TRAIN rows. Before/after both arms all 168 target tokens are right: 33 + 33 + 51 + 51. The number of right EXAM signs remained 2/4. Free generation is not proven by this result. The sources and the raw: [bridge](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/Common/ContinuousLearning/OR01ExperimentBridge.cs#L489-L735), [A metrics](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/A/metrics.json), [B metrics](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/B/metrics.json).

| EXAM, normalized margin | Before, both arms | A after | B after | B−A |
|---|---:|---:|---:|---:|
| D1 | −0.3759841919 | −0.3450298309 | −0.3450865746 | −0.0000567436 |
| D2 | +0.0704236031 | +0.0757131577 | +0.0763306618 | **+0.0006175041** |
| D3 | +0.2548995018 | +0.2577228546 | +0.2577686310 | **+0.0000457764** |
| D4 | −0.5447359085 | −0.5298433304 | −0.5296359062 | **+0.0002074242** |
| Sum | −0.5953969955 | −0.5414371490 | −0.5406231880 | **+0.0008139610** |

D1 and D4 remain wrong in both arms. D4 improved its margin but did not acquire the right sign; this is not "one more right answer". The sources are the receipts [A0](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/A/evaluation/A0/evaluation-receipt.json), [A1](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/A/evaluation/A1/evaluation-receipt.json), [B1](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/B/evaluation/B1/evaluation-receipt.json).

| Another axis | A | B | Limit |
|---|---:|---:|---|
| TRAIN NLL D-T1 after | 0.0010049138 | **0.0010041454** | Both are worse than the trained state before, 0.00085286517 |
| TRAIN NLL D-T2 after | **0.0011023176** | 0.0011023788 | B is slightly worse than A; both are worse than before, 0.0009121961 |
| TRAIN NLL S1 after | 0.00086734904 | **0.00086703146** | Both are worse than before, 0.00083031284 |
| TRAIN NLL S2 after | 0.0007804842 | **0.00078022026** | Both are worse than before, 0.0007639727 |
| Loss inside the DPO stage | **0.27748886** | 0.28123897 | It is higher in B; the stages start after a different preceding training |
| Reward margin inside the DPO stage | **1.4838266** | 1.4638367 | It is lower in B; the DPO pair accuracy of both stages = 1. This is not EXAM after |
| Sum of allocated bytes of the three stages | **4 446 214 024** | 4 446 680 160 | B costs 466136 bytes more |
| Time of the three stages | 21361.8362 ms | 20646.1753 ms | B is smaller by 715.6609 ms; one launch |
| Whole-process peak working set | 1132277760 bytes | 924786688 bytes | B is smaller by 207491072 bytes; not an isolated peak of the training |
| Whole-process CPU | **144375 ms** | 152359.375 ms | B costs 7984.375 ms more |

The time and the peak are positive observations of this pair, without a proven causal stable speed-up. The historical whole-process CPU/peak also included four Generate before and four after for each arm, 16 Generate in total; the new phase replay does not perform them. These whole-process numbers are not the isolated cost of the three updates. Different final weights and a changing loss are not a useful result by themselves. The result is limited to the four acquired rows, the four close EXAM pairs, the SFT LR 0.001 and the DPO LR 0.00001. A change of the rates or their "alignment" is another factor and is not assigned.

**Any measured improvement of a useful measure is counted as a success on this measure and domain; a growth of accuracy is not obligatory.** This card keeps such a success and does not turn it into a universal recommendation or a production PASS.

## 2. Where the code is and why a test transfer is chosen now

The real future recipient of the order is [`14.ContinuousLearning/Training/IncrementalTrainer.cs`](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/Training/IncrementalTrainer.cs#L472-L674), `TrainCoreAsync`. Now it:

1. Opens the transaction and marks the beginning of the mutation before the first change.
2. Attaches the final LoRA objects, takes a snapshot of the base/adapter bits and builds a frozen reference from the current policy.
3. Calls the DPO executor; checks the immutability of the reference, postDpoPermit and the completeness of the DPO artifact.
4. Calls `ProductionSupervisedTrainingStepExecutor` for the SFT rows, then checks and saves the final adapter.

[`IncrementalTrainingSessionBuilder.Build`:404–407](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/Training/IncrementalTrainingSession.cs#L404-L407) creates a fresh SFT optimizer before the stages; the old SFT moments are not imported. The native default is DPO→SFT, and not B.

The historical OR differs from this consumer **not only by the possibility of swapping the stages**:

- Bridge 489–497 loads S0 only into the policy. `LoadModels` 1094–1133 leaves the reference on the canonical B0 (`a65887…`), whereas product 544–551 clones the already current policy.
- Bridge 532–549 imports SFT 1000 and passes it to the native executor directly. The research A then applies these moments after DPO. `ResumeSft` from FIX-MC deliberately forbids this when there is an intermediate DPO mutation.
- OR uses the research content/admission and outputs of its own. They are not an accepted production training transaction, a checkpoint manifest or a permission to publish the model.

**The decision of this card:** add a permanent learning A/B test of the real native phases according to the original recipe. Do not add a new production order flag/endpoint, do not swap the current blocks, do not extend FIX-MC, do not bypass `postDpoPermit`. The data support the narrow candidate SFT→DPO; they did not check a new mixed-stage authority/provenance/publication contract. A separate product integration would require: an SFT admission of its own before the first mutation; both checks of revocation; a pinned reference identity before any stages; a full stage ledger; a recovery without a second update; a final-state manifest with both stages. The executor of this card does not invent this new product contract.

The test transfer differs from FIX-MC/PD/MS: it pins **the order of two different objectives on one policy**, a new family `h512-order-mixed/v1` and a shared-state replay. Neither the existing test of the optimizer nor the validity of its import checks this interaction.

## 3. The exact saved start and the inputs

The source is only `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-order-mixed/v1/` at the pinned commit. The state is COMPLETE; the producer has already performed 1000 SFT updates. The new test performs **0 producer/acquisition updates** and does not launch `Prepare.ps1`, `--prepare-shared` or the old `Run-With-Learning-Signal.ps1`.

| Artifact | Exact identity |
|---|---|
| S0.weights.bin | 47899519 bytes; SHA256 `d0c1af83fc39ed99873e1e2d6099aabc30b9e0f8220471c2aaff9785e50811b0` |
| S0.optimizer.bin | 426788 bytes; SHA256 `e26ae63d06c661482dfab15b9fa567786c4afdac2e567cb995bfae39c01554ba`; step 1000 |
| S0.rng.json | 1573 bytes; SHA256 `f819248e615f50e41c22db16d5fac5116809857d195d3b9d149c9b6ec580ba9b` |
| data.source.jsonl | 894 bytes; SHA256 `f384d42b0d4d0e2de795e034add9a789d6b2465d2e491985da7abdd7704610ef` |
| generation.json | SHA256 `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40` |
| tokenizer.json | SHA256 `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066` |
| B0 reference | manifest SHA256 `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`; weights SHA256 `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911` |

**The exact address of the reference B0:** `training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1/checkpoints/000001/manifest.json`, the weights are the neighbouring `weights.bin` of 47 899 519 bytes. [The native manifest of B0](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1/checkpoints/000001/manifest.json) sets `InitialBaselineNoUpdate`, step 1, the absence of a parent and the identities stated above. `manifestSha256` is the canonical identity of the manifest, the native reader checks it; this is not a declaration of the SHA-256 of an arbitrary JSON text.

**The settings of the execution separately from the file hash:** in the saved `generation.json` the field `runtimeCompatibility.configSha256` equals `8cf38d269f806356191c614ccbf3bcafdb3c7e339f02e9d77bdade4e9fcd68ae`, the topology is `f220de4520adbec3ddb8c23eabb0d485f6bb052f0c0dc9a50a8a5d9c3448cbfb`. This is the identity of the configuration V629/C2048/H512/L4/Q8/KV2/FF1408, q/v LoRA rank 8, alpha 16, dropout 0; base/adapter seed 20261014. The SHA-256 of the bytes of the configuration file remains `e1f960…`, and not `8cf38…`. The current `config/code-documentation/generation-v1.json` does not replace the pinned configuration until the exact bytes and these fields are checked.

The source of the identities is [bundle](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-order-mixed/v1/bundle.json) and [preparation](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-order-mixed/v1/preparation.json). This documentary check did not load the binary weights. At the test transfer check bytes/hash and a zero-update cold load before the training; a Git LFS pointer does not count as weights. An absence/incompatibility is `FIXTURE_UNAVAILABLE`, without the creation of a new start or a secret fallback.

Create `Tests/Fixtures/ExperimentFixes/v1/Or01/manifest.json`, `train.jsonl`, `exam.jsonl`, `historical-readouts.json`. The manifest refers to the existing binary bytes; a new copy of 47.9 MB is not needed. Source/EXAM are the exact [inputs.json](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/results/attempt-0001/inputs.json) and `inputs/exam.jsonl`, without normalization and without a change of the text.

TRAIN is only D-T1,D-T2,S1,S2. D-T1/D-T2 are opposite explanations of the order of subtraction in `Delta`; S1/S2 are the two corresponding C# sources. This is a historical narrow set about the order of subtraction in C#: two pairs of code descriptions and two lessons of reproducing the corresponding source. Both forms of the task are preserved verbatim. It does not prove a transfer between topics or the quality of the common router; translation, planning or new negative lessons must not be added here. The DPO framing is the original `prompt+chosen/rejected`, the SFT framing is `prompt+"\n"+response`. **DPO:** chosen contains 124 tokens, of them 33 target tokens of the answer. **SFT:** the joint sequence contains 68 tokens; the original executor trains on all 67 shifted targets. The mask of the 51 answer tokens is needed only for the readout. FIX-MS must not be applied automatically: training only on the 51 response targets would have changed a second factor. The EXAM gold is from the authored chosen/rejected, not from the output of B; EXAM is not passed to the optimizer or to the selection of the LR.

## 4. The native replay and the exact budget

The new files are `Tests/TrainingStageOrderLearningTests.cs` and the test-only helper `Tests/ExperimentFixes/TrainingStageOrderFixture.cs`. The class is `LlmFromScratch.Tests.TrainingStageOrderLearningTests`; the only new training test:
`RestoredMixedState_ReplaysBothOrdersAndPreservesLearnedResponses`.

Both arms use the product assemblies `04.TrainingLoop`, `11.DPO`, `14.ContinuousLearning`, `03.TransformerModel`, `10.LoRA` through the existing `Tests/LlmFromScratch.Tests.csproj`. Do not link the archived `OR01/Common` implementations and do not run `OR01Runner.dll`. Only the assembly of the test input, the restoration of the state, the order of the calls and the recording of the measurements are moved into the helper; Trainer, DpoTrainer and AdamW remain native.

### The connection points, without a search by the executor

| Action of the new helper | Concrete current API / sample |
|---|---|
| Load an independent pair of models | Create two `LlmModel` with the configuration of section 3; call `LoraApplicator.ApplyFreshSeededPair` with the root seed 20261014 and the streams `rp01-policy` / `rp01-reference`; for each of the two files call `LlmModel.ValidateFullCheckpointArtifact(stream, config, new FullCheckpointLoraTopology(8, ["q_proj", "v_proj"]), stream.Length, token)`, require `IsSuccess`, restore `stream.Position = 0`, then `LoadCheckpoint(stream)` loads S0 into the policy and B0 into the reference. The overload of the validator without the topology checks base-only and does not fit here; after the validation the stream stands at the end. The creation of the objects and the temporary initialization of the parameters do not count as training: all 55 tensors are replaced by the pinned weights before the readout. The sample of the attach is [ExactRecipientFixture](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/DpoTrainerOptimizerStateHandoffTests.cs#L150-L163); the full-artifact validation is [native evaluation](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs#L60-L66). |
| Restore tokenizer/RNG | `BpeTokenizer.Load(Stream)` reads the exact tokenizer; **0 BpeTokenizer.Train** in the main replay. The policy gets `RestoreRandomState` from S0 with `LlmModelRandomStateIdentity(topology, loraConfiguration)`. The LoraConfiguration SHA from the preparation is `4df9bab2d5115d8368c3f36fdf6c4f31ba8ed43bb65200c41a5c563795d02c35`. All reference parameters are frozen; the policy base parameters are frozen, only the 16 adapter parameters are trainable. |
| Form the DPO material | `LogicalDpoPreparedBatchMaterializer.Prepare` with two exact `LogicalDpoPreferenceExample`, then `DpoExactPairMaterial.CaptureAndValidate`. Keep the original `DeterministicGenerator` authorship of both sides; do not pretend to be a new external generation. The recipe is [Materialize/TrainingCarriers](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/OR01/Common/ContinuousLearning/OR01ExperimentBridge.cs#L876-L956), the algorithm of the materializer remains the product one. |
| A permission only inside the test | In the new helper declare a private `TestOrderMutationAdmissionIssuer : IDpoMutationAdmissionIssuer` after the sample of [TestDpoMutationAdmissionLease](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/DpoTrainerOptimizerStateHandoffTests.cs#L987-L996); its `AcquireDpoTrainerMutationPermit` returns a separate disposable permit. Call `DpoMutationAdmissionCapability.Issue` in the regular way from the friend test assembly. The existing private class from another test is not accessible and is not called. This is a permission of a low-level test, not a product admission and not a replacement of the learner. |
| Create a real DPO trainer | `DpoProjectLoraRecipient.Capture(policy, reference, attachedAdapters, lora)` → `DpoExecutionProfile.Capture(batch, recipient.Bindings)` → `DpoTrainer.CreateForProjectLora`. The sample is [ExactRecipient_UpdatesOnlyInstalledAdaptersAndExportsActualProfile](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/DpoTrainerOptimizerStateHandoffTests.cs#L40-L65). DPO continuation proof = null, the optimizer is fresh 0. The recipient requires independent objects, equal base bits and a frozen reference, but permits different LoRA weights in S0/B0; do not weaken its `RequireValid`. |
| Create a real SFT executor | `AdamWPortableState.FromBytes` → `TryImportPortableState` by the sorted named bindings of the same final adapter objects; a repeated export must match bit for bit and have step 1000. Create `IncrementalTrainingSession` and the internal `ProductionSupervisedTrainingStepExecutor`: [SupervisedTrainingExecution.cs](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/Training/SupervisedTrainingExecution.cs#L19-L32). This is a direct test of the native stage, without the product registry/transaction. |
| Read out EXAM | Two calls of `DpoTrainer.EvaluateAverageNextTokenLogProbability` per pair, margin = chosen − rejected. This is the same native scorer as in [the original evaluator](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoEvaluation.cs#L72-L88). Do not copy the implementation of log-prob into the test. For TRAIN, one `LlmModel.Forward` per row and an independent arithmetic of the response NLL/argmax by the pinned targets, as in `Score` bridge:959–992. For the time of the readout switch off the parameter RequiresGrad and then restore the flags without changing weights/RNG. |

Access to the internal API is already granted by `InternalsVisibleTo("LlmFromScratch.Tests")` in [DPO.csproj](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/11.DPO/DPO.csproj#L25-L27) and [ContinuousLearning.csproj](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/14.ContinuousLearning/ContinuousLearning.csproj#L28-L30). Do not make the APIs public and do not change the product permissions for the sake of the test. For H512 the saved bytes are used; the tiny tokenizer.Train from the sample `ExactRecipientFixture` **is not copied**.

The checkpoint directories of the native DPO are assigned in advance: `artifacts/fbe/TEST-ORDER/attempt-0001/A/checkpoints` and `B/checkpoints`. Keep the observer of the original OR: `RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack` and `RepositoryOwnedDpoRandomStateFile.WriteCreateNew` with **`RepositoryOwnedDpoRandomStateFile.BuildFileName(step)`**; capture/restore of the RNG are native callbacks. Writing `after-sft.rng.json` with this writer is inadmissible. In A the DPO checkpoint file is an intermediate state before SFT, in B it is written after all three stages. The final A/B hashes are always taken from the memory after the completion of each arm; the DPO file of A is not passed off as the result of A. All files remain test artifacts, they are not published in the registry.


Inside one test there are two independent sets of model/reference/tokenizer/trainer/optimizer. Between A/B only the immutable bytes of the inputs are common. This is a phase native replay: the historical expense was measured in two processes. Do not compare the new process peak/CPU with it as the same area of measurement.

First load both independent pairs and complete the common preflight of items 1–3 for A and B; only after it perform item 4, first for A, then for B. If the BEFORE of one arm is not qualified, **neither** gets an update. The numbers below set actions, not two independent automatic launches:

1. Check the exact fixture bytes/config/topology; load policy S0 / reference B0, restore the RNG. Record the 39 base / 16 adapter tensor hashes and the named parameter identities.
2. Perform four TRAIN readings. Before the training 168/168 and four whole teacher-forced response exact are required; otherwise the attempt is not comparable, and neither of the two update arms is launched.
3. Create both optimizers before the mutations, on the same final LoRA objects. The SFT import is 1000 (AdamW beta1=0.9, beta2=0.95, weightDecay=0, eps=1e-8), the DPO is fresh 0; the SFT Trainer has BatchSize 1, SeqLen 2048, Warmup 0, TotalSteps 1004, MaxLr = MinLr = 0.001, GradAccum 1, GradClipNorm 1; the DPO uses `DpoTrainer.ProductionOptimizerSettings`: LR 0.00001, weight decay 0.01 and the other native AdamW defaults, which are recorded in the manifest. The objective is `response-sum-softplus-signal-weighted-v3`; do not replace SUM by MEAN. The SFT weight decay remains 0. All settings are the same in A/B. Set the original exact carrier/mask/digest, dropout 0. The SFT scheduler is created fresh with a constant LR: the AdamW step changes 1000→1002, the separate Trainer._supervisedStep changes 0→2. The import of the optimizer is not declared a restoration of scheduler/cursor; with a constant rate this matches the original OR.
4. Read out the four EXAM pairs. Perform A=DPO,S1,S2 or B=S1,S2,DPO. The DPO is one `StepVector` on 2 pairs, the SFT is two `ProductionSupervisedTrainingStepExecutor.Execute`; no fake mutation and no lookup answers.
5. Read out the same four TRAIN and four EXAM pairs; check the frozen reference/base, the final steps DPO = 1 and SFT = 1002, finite parameters, the immutability of the input fixtures. Record the final weights digest and all per-row readouts. The result is saved only under artifacts/fbe, not in the model registry.

| Per arm | Number |
|---|---:|
| Producer/acquisition updates | 0 |
| DPO updates / SFT updates | 1 / 2 |
| DPO forward/backward | 8 / 4 |
| SFT forward/backward | 2 / 2 |
| TRAIN diagnostic forwards | 8 |
| EXAM scoring forwards (4 pairs × 2 sides × 2 states) | 16 |
| Generation / teacher / retry / warmup | 0 / 0 / 0 / 0 |

In total for two arms: **6 optimizer updates, 68 forward, 12 backward**. The loads of the four models and the checks of the hashes do not cause additional forward; BPE.Train is 0. The common data/score arithmetic does not launch the learner again. The free generation from the original experiment is not repeated here: it is not a positive ground of the candidate. All compared native outputs are computed after real updates; the test hashes/counters without training does not count as an execution of this card.

Assertions: equal initial weights/RNG; all four acquired TRAIN rows are preserved in A/B; 2/4 right signs are not passed off as 4/4; the D2 margin in B is higher than in A, as a pinned narrow useful axis. All other deltas are recorded without discarding the negative ones. The historical NLL/margins are reference readouts, not bits; for the comparison per score assign in advance abs tolerance 1e−5, showing the raw B−A separately. The delta must not be rounded to zero or passed off as statistical significance. If the current native implementation does not reproduce this narrow sign of improvement, do not recolour the test by selecting the LR/the data/the budget; keep `NOT_REPRODUCED` and the exact current source diff. The historical gain remains historical, a native transfer PASS is not given.

Conflicts with other cards are resolved as follows: FIX-MC is not used for this loader and does not get a permission to continue SFT through DPO; FIX-MS stays in `AllTargets` for both arms; the EXAM scorer does not use the training reference cache. If FIX-LC is already accepted, each arm still creates a fresh DpoTrainer and sees two different pairs exactly once: the cache begins empty, the reference forward remains 4 per arm. If FIX-PD is already accepted, its identical current native path is applied in A and B without an experimental alternative; source/version are recorded, the historical numeric tolerance is checked honestly. A mismatch with the history means `NOT_REPRODUCED`, it does not permit switching off the accepted correction or selecting new data. These dependencies do not require a new producer or an automatic change of the neighbouring plans.

Record the resources by the explicitly named boundaries of each stage. `StepVector` includes its own writing of the DPO checkpoint, the optimizer and the RNG through the observer; do not subtract it from the cost of the native DPO stage. The preparation of the final A.json/B.json and the readout are outside the update timer. The historical allocated bytes additionally included the extraction of the adapter values after the timer was stopped; record this difference in the manifest and do not pass off the new narrow allocation area as bitwise the same historical scope. Do not require the historical 715.66 ms/207 MB as CI thresholds. Additional attempts for the sake of a stable speedup are not assigned.

## 5. What to do with the existing tests and the potential failures

A fresh launch of the production tests was not performed; the list of the real current failures is not established. Do not declare tests "failing" by assumption. The following assertions are kept:

| Existing test | Why it is kept |
|---|---|
| `IncrementalTrainerDpoWiringTests.DurableDpoReference_IsIndependentFrozenExactPolicySnapshot` | The native default reference remains a snapshot of the current policy; the historical B0 is only a separate replay |
| `RevocationAndCancellationAfterDpoMutationPreventsSupervisedAndFinalAdapterMutation` | The post-DPO guard remains mandatory; TEST-ORDER does not change the order of the product |
| `RevocationBeforeSupervisedUpdateAllowsNoLaterAdapterMutation` | The SFT mutation does not get a bypass of the authority |
| `AdmittedFakeDpoAndFakeSupervisedStep_CreateDurableCandidateWithoutFinalRegistryPublication` | This is a plumbing test; keep it, but do not count it as a proof of learning |
| `DpoTrainerOptimizerStateHandoffTests`, `RetainedCheckpointBackedIncrementalTrainingSessionFactoryTests` | Do not rewrite their optimizer/factory recovery contracts to fit the research recipe |

Links: [wiring tests](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/IncrementalTrainerDpoWiringTests.cs#L359-L440), [postDpo guards](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/IncrementalTrainerDpoWiringTests.cs#L2685-L2770).

The exact existing filter is performed once before the test coverage is added and once after, with different folders:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.DurableDpoReference_IsIndependentFrozenExactPolicySnapshot|FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.RevocationAndCancellationAfterDpoMutationPreventsSupervisedAndFinalAdapterMutation|FullyQualifiedName=LlmFromScratch.Tests.IncrementalTrainerDpoWiringTests.RevocationBeforeSupervisedUpdateAllowsNoLaterAdapterMutation" --logger "trx;LogFileName=guards.trx" --results-directory artifacts/fbe/TEST-ORDER/attempt-0001/baseline
```

For the second pass replace only `baseline` by `compatibility`. Exactly 3 guard tests per pass. Their `RecordingDpoExecutor` does not perform a model forward/backward/optimizer update: one returns a synthetic failure, two write a synthetic artifact; SFT executor calls = 0. But each `TinyTrainingFixtureCL` calls `BpeTokenizer.Train("tiny tokenizer corpus", 256)`: **3 BPE Train per pass, 6 for both**, without merges at the vocabulary 256; they are not hidden behind "0 training". These are addressed checks of the admission and of the frozen reference on tiny fixtures, not H512 learning and not a positive ground of the result. The sources: [TinyTrainingFixtureCL](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/ContinuousLearningTests.cs#L7046-L7095), [RecordingDpoExecutor](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/Tests/IncrementalTrainerDpoWiringTests.cs#L5319-L5390). The other rows of the table set the contracts that are kept; their full classes are not assigned as an additional run.

If the new replay fails, distinguish: a missing donor; a wrong current assembly/carrier/RNG binding; a substantive regression of the native stage; the absence of a reproduction of the tiny delta. Correct the first two errors in the fixture/test adapter, keeping the original data. For the third/fourth record the concrete source/reference and the actual readouts as a candidate for a separate decision. Do not weaken the existing assertions, do not switch the test off, do not change the expected to fit the actual. A new product edit is not permitted by this assignment.

## 6. The connection with the prompt→domain E2E

TEST-ORDER trains the policy of code documentation; it does not train the router. The prompt must not select it by a keyword or by the known `D1` ID. In `20-prompt-domain-e2e.md` the single learned-routing→accepted native recipient path remains. The historical research checkpoints of OR are not registered as production children and are not substituted there.

The connection with the single E2E is limited to isolation: the existing checks of the translation, the orchestration, the Wiki and the unknown route must not load OR01, launch its training or register the research state as an accepted model. These are assertions over the already assigned calls of [section 8 of the E2E plan](20-prompt-domain-e2e.md#8-the-connection-of-the-additions-khcorderkhe-with-the-existing-route): without new requests, additional updates and a load of H512. The catalogue of topics and the training set of the router remain the former ones. The positive result of TEST-ORDER is checked by the native training test of section 4 itself; the absence of an outside call is not passed off as a new learning result. A new route to an accepted model after the mixed training is not assigned here: the historical OR01 does not check its admission and publication.

## 7. The command, the report and the executor

The new results: `artifacts/fbe/TEST-ORDER/attempt-0001/A.json`, `B.json`, `comparison.json`, `report.md`, `tests/TEST-ORDER.trx`. The old OR attempts, the producer and all experiments are kept. The planned command of the only training test after its implementation, from `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName=LlmFromScratch.Tests.TrainingStageOrderLearningTests.RestoredMixedState_ReplaysBothOrdersAndPreservesLearnedResponses" --logger "trx;LogFileName=TEST-ORDER.trx" --results-directory artifacts/fbe/TEST-ORDER/attempt-0001/tests
```

This command selects exactly one new training test. The compatibility of the current guards is checked by separate commands and logs according to section 5; their calls are not hidden in the budget of this test. If the existing output contains a terminal result, first read it and return the confirmed state; do not do auto-suffix/retry and do not delete the results.

```text
The task after the assignment: turn E-DPO-SFT-ORDER into one native training test.
The model: the current model of the session by default. The report: in Russian, following the template of section 8 of document 03.
Before A perform 02§10: the native build input/assembly check and only the assigned Compile Remove if necessary.
The build precondition is the same for A/B; do not change the archives and their own hosts.
Read: AGENTS.md, CLAUDE.md; the documents 01/02/03/20/21/23/25 of this package;
docs/skills/architect-behavior-classifier-SKILL.md, intent-to-plan-SKILL.md,
phase-planning-SKILL.md, plan-review-SKILL.md, code-examination-SKILL.md,
generated-code-review-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md,
human-readable-architecture-audit-SKILL.md, human-communication-GLOSSARY.md.
Change: the new Tests/fixtures named in sections 3–4 and the common build prerequisite02§10, if necessary;
other changes are not assigned; the outputs are in section 7.
Do not change the product order, API/permissions, the registry, the source experiments and the former results.
First restore both arms from h512-order-mixed/v1 and qualify BEFORE 168/168.
Then perform A: DPO→S1→S2, B: S1→S2→DPO; exactly 1 DPO + 2 SFT per arm.
The SFT trains on 67 targets, the mask 51 is only for the readout; the reference remains B0.
Give out for all rows BEFORE/AFTER, the useful changes and the deteriorations; do not require a growth of accuracy.
WRONG: repeat the 1000-step producer, replace B0 by S0, apply the response-mask,
make a fake update, extend FIX-MC, change the default order or weaken the guards.
CORRECT: the current native Trainer/DpoTrainer, the regular friend-test seam, the exact saved state,
6 updates/68 forward/12 backward in the main test; the guard BPE Train are taken into account separately.
Do not count 0→0, hashes alone or synthetic guards as a proof of training.
Wait for a live process by the regular wait/resume of the original handle until the terminal in the same turn.
Do not end the turn with "I am waiting", do not create a polling-loop/a second launch because of an empty file.
At a direct STOP/NEXT immediately stop the previous card: it is forbidden to finish writing it or to do its
tests, commit and cleanup. Quotes of former STOPs are evidence, not a command of this session.
Do not delete and do not overwrite old experiments/outputs; take the next ID from registry 01.
```

## Note of 23 November 2026: the learning coverage of the order of the stages is added

**What was added.** Two new files, the existing files were not changed:
`Tests/TrainingStageOrderLearningTests.cs` and the test setup
`Tests/ExperimentFixes/TrainingStageOrderFixture.cs`. The lost coverage
is restored: before this the names of the assigned check and of its setup occurred
only in the planning documents and in no code file.

**The main finding, which explains why the coverage was being lost.** The updated
trained state is not passed between the stages by a separate parameter. The preference
stage gets the model of the training session (the executor of the training,
`14.ContinuousLearning/Training/IncrementalTrainer.cs:683`), the supervised stage
gets the same session whole (in the same place, line 754), and between the end of the first
block (line 738) and the call of the second one (line 753) there is not a single reload
of the state. The decisive detail: the executor of the supervised stage **does not use**
the list of trainable parameters passed to it but trains the model of the session with the optimizer
of that same session (`14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:101-110`,
the explanation is in the comment there, lines 112-120). There is no observable object of the transfer
at all: there is an identity of the object and a change of the contents of its tensors in
place. From this it is visible why the "queue of stage calls" is the only thing that is
easy to check here, and why this card calls it a bad example.

**What exactly is checked.** The first check is the mechanics of the transfer: the next
executor gets the same live object of the model (reference identity), and
gets it in the updated form, that is, the contents of the trainable tensors at the input
of the second stage match the state after the first stage and differ from the
original one. The second check is a comparison of the preference for the right answer on one
and the same request in the final states of the two schedules (preferences, then
teacher; teacher, then preferences), and both sides are taken **after**
the update, which is confirmed by the fingerprint of the trainable state at the very point
of the measurement and not only by the step counter.

**What is deliberately NOT checked: the superiority of a schedule.** An expectation of the kind
"after such and such a number of lessons the trainable part must win" was deliberately
not written. The ground is in this same card: at step 290 one arm was ahead,
at step 410 the order of the arms changed with the extension of the same trajectories, and the card
directly calls assigning an order from one lucky moment a bad example.
The decisive argument: the final differences +0.075713 and +0.076331 named here
differ by six ten-thousandths, and an assertion about superiority on such a
gap would be an assertion of noise: such a check would turn red and green from
the weather and not from the code. Therefore the difference of the arms is recorded in the evidence as
an observation, **without an assertion about the sign**. On the tiny model this is seen directly:
each arm's own shift was about 6.1e-04, and the difference of the arms was
about 1.9e-06, that is, about three hundred times smaller. The row of the expectations of section 4
that the margin of the pair D2 is higher in arm B than in A is kept as a historical
observation and is not carried over into the check as a gate.

**Which checks were run.** The two new checks: 2 of 2 executed, 0 failures.
The preservation, with addressed method filters over the checks that read both training
stages and the transfer of the trained state: 8 of 8 executed, 0 failures. Three
corruptions, each with a mandatory rebuild after the source was restored: passing
the object before the update: the check of the mechanics turned red on the comparison of the fingerprints;
taking the compared value before the update: the comparison check turned red on
the fingerprint at the point of the measurement; passing to the second stage a copy of the model instead of the same
live object: the check of the mechanics turned red on the reference identity. The third
corruption is telling: both objects are structurally identical, the queue of the calls
is right, while the update of the first stage is silently thrown away, and a check of the queue
of the calls would have stayed green.

**The numbers of the card were not measured again.** The final differences +0.075713 and +0.076331,
the two positive pairs of four and the steps 290 and 410 are accepted by the owner; no new
measurements of these values were made.

**The pinned donor of section 3 is checked and usable, but was deliberately not used.**
All six fingerprints matched to the character, the comparison reference B0 also
matched, and these are real binary weights with a format mark of their own, and not
a pointer of the large file storage system. The donor was not loaded into these checks, because
the mechanics being checked is not determined by the size of the model, and the coverage was required to be
minimal and fast; the next executor who needs the letter
of section 3 does not have to check these fingerprints anew.

**The scope of the checks.** A full native repetition of the recipe of sections 3-4 on the donor
was not performed here, therefore the name, assigned by section 4, of the check about a restored
mixed state is not taken: this would have been an overstatement of the claim. The quality
of training, the free output of text, the transfer between topics and the readiness of the product
were not checked; there is no repetition of the original experiment, the updates of the donor producer are
zero. The evidence: `artifacts/fbe/TEST-ORDER/stage-order-coverage/console.txt` and
the subfolder `steps`.
