# Former training: what was really measured and what it is comparable with

Date of the research: 16 October 2026. The current code: `codex/dpo-implementation`, the starting point `83590a462b2f8aedc9d3ab4cb775193eb9c25ce5`. This is a reading of the saved results and of the code, without repeated training or running of models.

## I-01. The May DPO report is positive, but the saved weights between steps 25 and 88 are identical

The influence of the mechanism: experimental pending, [E-16](05-small-discriminating-experiments.md). The match of the saved bytes is a source/artifact fact.

The repository holds a report of a run on 1 404 pairs: 88 batches of 16, vocabulary 2 048, context 96. The declared accuracy of the last batch is 1, the mean accuracy of the batches is 0.838068; the final reward margin is 0.05178295; the mean one is 0.02892760. The time of the whole run in the report is 860 816 ms. These numbers are really recorded; by themselves they do not prove a useful change of the model.

Source: [the saved run report of v309](../../../experiments-v2/INTERNAL-TRAIN-READY-V191/results/train-ready-v309-v307-plus-v308-plan-head16-full-20260512-004000/internal-train-ready-dpo-summary.json), lines 10–22. The file was read as JSON and not as an LFS pointer; it was added by the commit `a4297608f2a51aec21e4054ef897b56cfb206ac1` of 12 May. The input is given as `dpo-pairs-domain-v309-v307-plus-v308-plan-head16-trainable.jsonl`, SHA-256 `18A52F31385638748D38D559A13EF00A9F89A120F27F7EF4B340BD237E6D2938`.

The route was established by the [runner](../../../experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs), lines 44–57, 77–97, 146–153: new policy/reference → `StepMany` → mean of the batch results. The historical `11.DPO/DpoTrainer.cs` at the commit `691d353116`, lines 86–118: `margin = chosenReward - rejectedReward`; `accuracySum += margin > 0 ? 1f : 0f`. This is the share of pairs **of the current training batch** for which the policy, relative to the reference, gives a larger preference to chosen. This is not the share of correctly solved new tasks. `git diff 691d353116 a4297608f2 -- <trainer, runner, model, optimizer>` showed no differences of these four files: this is a binding of the saved artifacts to a commit, although the build provenance of the executed process itself is not in the summary.

Reading the binary files in `.../train-ready-v309-v307-plus-v308-plan-head16-full-20260512-004000/checkpoints/` established:

| Saved file | Length | SHA-256 |
|---|---:|---|
| `policy_step_000025.bin` | 1 188 744 | `7C3BFDACB17667843C7B9BC65FEB380489106059A3E5EB1D7A89FE4B55B5D77C` |
| `policy_step_000050.bin` | 1 188 744 | the same |
| `policy_step_000075.bin` | 1 188 744 | the same |
| `policy_step_000088.bin` | 1 188 744 | the same |

The code gives a concrete explanation of this observation. In the old `DpoTrainer.cs:255–263` `logits.Grad.Data[...] += (sm - oh) * scale` is written, then the method ends: there is no call of gradient propagation. In `04.TrainingLoop/Optimizers/AdamW.cs@691d353116:35–44` the parameters with `Grad == null` are skipped. In the old `Tensor.cs` the computational graph is traversed only by an explicit `Backward()`. The commit `8a8cad4a23026b7f007f99f5a979ce4bfe21d547` of 28 July added the policy graph and `logits.Backward(logits.Grad)` (`DpoTrainer.cs` of this commit, line 339), and also corrected the sign `sm-oh` to `oh-sm` (lines 329–335). The current [DpoTrainer.cs](../../../11.DPO/DpoTrainer.cs):1119 contains an explicit backward.

**Classification:** a confirmed defect of the old examined route and a match of the saved state at four points. This is **not** a defect found in the current RP01: in the current saved report all 16 permitted LoRA tensors change. Therefore v309 must not be used as a proof of the regression “earlier the model learned, now it stopped”.

Counter-evidence/boundary: there is no saved step 0 in the group that was read; the match 25/50/75/88 does not prove the state before the 25th step and does not refer to other May trainings, kNN or domain units. The numbers of different batches can differ even with identical weights, because the inputs change; the cause of the concrete numerical trajectory is not proven without execution.

The cheapest further check: find the source baseline and the build/source receipt of exactly v309, if steps 0–25 need to be closed. The conditional minimal correction is already present in the history of 28 July; rolling the current trainer back to the May one is forbidden. No new training is required for this check.

## I-02. The negative E09 has a positive late relative

Causal check: [E-03c/E-15](05-small-discriminating-experiments.md); the source conclusion does not close the quality question.

In the [old raw result](../../../experiments/results/RESULT-E09-scale1.json), lines 11–30, E09 has 45.31% → 31.25%, a difference of −14.06 **percentage points**, `passed=false`. In the [later summary of the set E01–E53](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/progress-final-format.json) `E09-STRUCTURAL-KNN` has a relative `improvement_pct=39.14`, `passed=true`, tier 2. Next to it `E13-METHOD-KNN` has a relative `improvement_pct=150`, `passed=true`. The percent formulas differ: −14.06 must not be subtracted from +39.14 as one metric.

These are not two runs of one unchanged algorithm. In the old code [E09ContextVectorKnn.cs](../../../34.Experiments/Experiments/E09ContextVectorKnn.cs), lines 11–21, a structural vector of five coordinates, HNSW and voting are defined. The new [E09StructuralKnn.cs](../../../35.ExperimentsV2/Experiments/E09StructuralKnn.cs), lines 26–98, builds structural vectors and trains `StructuralKnnPredictor`. The historical snapshot `88a880abf4` was checked too, the commit that added the summary of 7 May: the baseline is evaluated on the whole `val` (lines 45–53), kNN on `val.Take(500)` (lines 65–72). This is a confirmed incompatibility of the evaluation positions if val is longer than 500; it does not prove the uselessness of kNN. For the result of 1 May `tokens=5617` is saved, train 4 492 pairs, 0.2413 → 0.3507, +45.33%: [raw JSON](../../../35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-05-01-001.json):7–17.

The exact mechanism of the new distance and its connection are described in the [document about hybrid units](03-hybrid-units-and-domain-representation.md). The cheapest check is to get the baseline on the same saved evaluation positions if per-case predictions are available; only in their absence will a separately agreed repeat be needed. The conditional repair concerns the symmetric comparison and not the removal of kNN.

Classification: **a real difference of the implementations and a late positive report; not a proof of a single regression**. Counter-evidence to the final old `FAIL`: the same E13, called unfit in `PLAN-KNN-MATRIX-INTEGRATION-v3.md:49–57`, later has +150% in the May summary. The search must not be stopped at an early negative report. The concrete lineage named by Luba, “algorithm in a matrix → kNN function → successful training”, remains a separate, priority question: the match of the number E09 does not yet prove that it is exactly that one.

## I-03. There was a transfer of kNN into the product, and the corresponding commit is part of the current branch

Causal check of the acting consumer: [E-01/02/06](05-small-discriminating-experiments.md); the git presence by itself is not a quality effect.

The messages and the composition of the changes were read:

- `dc1eed214dd2bedee73ae2a08d03272dbbc0413c`, 5 May 2026: `KnnLogicalUnit` was added, the bridge BPE + predicates + HNSW.
- `a98afb7ccf065bf626dcf619c57c1d30863df85b`, 7 May: the compiled prompt was included into the training of capabilities and the fallback of the classifier, the signals E15/E25 were connected, E18/E24/E51A were switched to the paths of compiled prompt/project-23.
- `27ae03266a`: the structural kNN was transferred into `12.SemanticCompiler/Prediction/StructuralKnn.cs`.
- `08ce8832c6`: method/file-action kNN were transferred into `12.SemanticCompiler/Prediction`.

`git branch --all --contains a98afb7ccf` includes `codex/dpo-implementation`. This refutes the narrow version “this commit is not in the current history at all”. The presence of the commit does not prove that the concrete path of RP01 calls these functions. The actual connection and the structure of the trainable state are analyzed separately.

## How to read the further conclusions

The summaries above are the initial primary saved results and not a new check of execution. Each strong conclusion needs the code, the definition of the metric and the call route. A commit message about passed tests remains a historical message of the author until a separate log is found; there are no new tests here.

## I-04. The current RP01 measured a different effect

The next comparable contrasts: [E-04/08/10–14](05-small-discriminating-experiments.md), separately by domain; NOT RUN for now.

The saved [C# results](../../../.kiro/xiigen-slices/work/results/RP01-simulation-main500-execution-20261015/scientific-result.json) and [EN→RU results](../../../.kiro/xiigen-slices/work/results/RP01-enru-continuation-20261016/runtime-20261016-01/analysis-20261016-01/scientific-result.json) were read as JSON content. C#: 500 unique simulation pairs, 50 updates, all 16 LoRA tensors changed with the 39 base ones unchanged; preference 16/25 → 16/25, mean normalized difference +0.00122753; free answers 0/3 → 0/3. EN→RU: another 500 simulation pairs, step 50 → 100, preference 12/20 → 12/20 and +0.00011001; free answers 0/4 → 0/4.

This is the basis for the narrow conclusion “the parameters changed, there is a small movement of preference, the useful free behavior in these panels did not improve”. There is no comparable former free baseline here that would allow proving a regression. This must not be replaced by the v309 training accuracy, nor by kNN hit@1, nor by the number of green unit tests. Continued training, a correction of storage and an improvement of the practical answer are three different claims.
