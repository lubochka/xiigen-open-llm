# A historical neural donor: ProjectWiki DPO and the limits of the found evidence

Date: 2026-10-16. Phase READ_ONLY_RESEARCH. The sources are read on `259c61769c3c66c9353f70d3dd569da19682067b` and in addressed chosen old commits. Training, inference, tests, builds or probes were not started here; only this Markdown changes. v309, E13/E18 and the translation memory are not researched again.

## ND-01. A real change of the neural state of ProjectWiki is found, but a generative success is not established by this chain

The primary [promotion report of query-planning, 19 May](../../../43.LearningLocalWikiData/artifacts/phase-metrics/2026-05-19-project-wiki-query-planning-promotion-025/PHASE-RESOURCE-REPORT.md) reports: training 50, heldout 50, final accuracy 0.9600000024, heldout accuracy 0.9800000191, heldout reward margin 0.0023556729. A reference to `batch-025-run-output.json`, pair diagnostics and a generated manifest are kept. The report also lists the previous batch-019/021/022/023/024, but this is not yet a comparison of one unchanged control set: in the description the shape rejected changes.

The result of the addressed check: **there are real differing neural checkpoints and saved positive preference metrics**. This is separate evidence that must not be devalued by the conclusion about v309. But 49/50 is a reference-relative preference, and the published subject plan was built by another, deterministic consumer. The full chain "the neural parameters changed → the own subject answer improved" is not found here yet.

The original address from the report: `C:/Users/usr01/Documents/xiigen/llm mvp/orchestrator extension/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/`. The repository copy is in `43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/`. Below exactly this chain is analysed, without a full catalogue of the other experiments.

### Sources and the binding to the history

For brevity further **R** is the repository folder of the series indicated above; **D** — `R/dpo-runs/project-wiki-query-planning-flow/`. These are addresses, and not newly created catalogues.

The raw `R/batch-025-run-output.json` is added by commit `dd22eb10bb4148e3124ffcbb97cf11a64dd3d5bc` on 24 May 2026, together with the transfer of LearningLocalWikiData. The code snapshot of this commit is read through `git show`, without a checkout. `195840c0c4f01e685aeb5606d252c5df48fdc340` of 20 May introduced the ProjectWiki orchestration units and already contains `logits.Backward`; this is a separate line of history, not only the July repair of DPO. `git branch --all --contains 195840c…` shows several local branches, including DesignToCode, DpoImplementation and claude/sonnet-local-wiki. A fetch and a full walk of these branches were not performed.

The date of the old results is 19 May; the import and the read snapshot — 24 May. In the JSON there is no SHA of the executed build. Therefore the code link is confirmed by the saved snapshot next to the artifacts and agrees with their format, but is not a proven attestation of that binary. The original external `batch-025-run-output.json` at the path from the report was not found at the check; the repository copy is read, and two independent copies are not declared a proof.

The main raw receipts:

- [batch-019-run-output.json](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/batch-019-run-output.json) — heldout 44/50, reference-relative margin 0,00185214996.
- [batch-022-run-output.json](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/batch-022-run-output.json), [batch-023-run-output.json](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/batch-023-run-output.json), [batch-025-run-output.json](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/batch-025-run-output.json) — each 49/50; they contain training/heldout pairs and separately `trainingRun`/`dpoMetrics`.
- [DPO summary 025](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/dpo-runs/project-wiki-query-planning-flow/project-wiki-query-planning-promotion-confirmation-025-project-wiki-query-planning-flow-20260519175259/project-wiki-dpo-metric-summary.json:8): lines 8–14 — epochs=1, learningRate≈5e−5, the initial policy from 023, the original reference from 023, initial policy/reference maxAbsDelta=0.05606907606; 15–22 — sizes and metrics.
- [pair diagnostics 025](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-project-wiki-query-planning-sequence-002-dpo/dpo-runs/project-wiki-query-planning-flow/project-wiki-query-planning-promotion-confirmation-025-project-wiki-query-planning-flow-20260519175259/dpo-pair-diagnostics.jsonl) — per-pair Split/PairId/Accuracy/RewardMargin, teacher-forced token counts, and not a free text of an answer.

### What was trained and how this differs from RP01

The historical `42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs@dd22eb10:30–43,94–138` sets by default hidden=64, layers=1, FFN=128, vocab=2048, context=192, heads=4/KV=1. New policy/reference are created through `new LlmModel`; at a continuation the saved files are loaded. Without an initial policy the reference is copied from the policy (`:105–134`). In the read `R/batch-002-run-output.json` it is directly written `fresh_random_policy`, `copied_from_fresh_policy`, initial delta=0. In 025 the source is checkpoint 023. Evidence of a separate language pretraining of this series is not found; the presence of a later state should not be called a pretrained language base without its lineage.

Actual training chain: `ProjectWikiDpoMetricRunner:144–176` → `DpoTrainer.StepMany` → `BackwardLogProbs` → `logits.Backward(logits.Grad)` (`11.DPO/DpoTrainer.cs@dd22eb10:308`) → AdamW over `_policy.Parameters()` (`:109`). There is no separate LoRA allowlist here. The input is hashed word IDs, not BPE: `ProjectWikiDpoMetricRunner:309–347` forms the common `prompt + Answer`, prompt budget 48, the response mask and the hash into 1…2047; `TakeAnswerTokens:350–362` at an excess of the budget keeps the beginning and the end of the answer. This representation is suitable for scoring given sequences, but a saved reversible vocabulary/decoder for free language is not seen in this runner.

**Actually a narrower part of the model changed than the optimizer lists.** On 023→025 below only the output head changes. The historical `03.TransformerModel/LlmModel.cs@dd22eb10:27–38,42–48` registers the token embedding, block, final norm, then `lm_head` and calls them in this order. `00.TensorCore/Layers/Module.cs:22–29` recursively lists the parameters; `Linear.cs:19–27` sets the weight `[out,in]`. The last tensor `[2048,64]` corresponds to `lm_head.weight`.

The primary source explains the limitation: `RmsNorm.cs@dd22eb10:37–60` in `MultiplyBroadcast` and `MultiplyGamma` returns `new Tensor(data, x.Shape)` without an autograd link; `Tensor.cs:26–41` by default `requiresGrad=false`. The final norm before the head cuts the gradient to the previous layers. This agrees with the binary delta. In `8a8cad4a23026b7f007f99f5a979ce4bfe21d547` of 28 July the helpers are replaced by the differentiable `TensorOps.MultiplyBroadcast`. There are no grounds to declare the old cut a desirable architecture or to roll back this repair.

The present RP01 trains q/v-LoRA and keeps the output head frozen: [DpoTrainer.cs:190–254](../../../11.DPO/DpoTrainer.cs:190), [CodeDocumentationSimulationDpoExperiment.cs:130–160](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:130), the summary of the measured state in [12, S-01](12-student-update-to-generation-path.md). **This is a real difference of the place of the adaptation: the former head against the present q/v.** The causal contribution to the quality is not measured; the size of the model, the data, the tokenizer, the objective and the consumer differ as well.

### The saved change of the weights: the bytes are read, and not only the summary

All four indicated `policy_final.bin` have a length of 1 188 744 bytes. The reference of each of 019/022/023/025 has SHA-256 `7C3BFDACB17667843C7B9BC65FEB380489106059A3E5EB1D7A89FE4B55B5D77C`. This is only the identity of this reference, not a repeated research of another series.

| Batch / run folder inside D | SHA-256 policy_final.bin |
|---|---|
| `project-wiki-query-planning-status-contract-lowlr-019-project-wiki-query-planning-flow-20260519172921` | `9341C477B6BD680E57ADE1F8816EC1075CA86416550DC937E20A7B7080AFE8A3` |
| `project-wiki-query-planning-validation-surface-lowlr-022-project-wiki-query-planning-flow-20260519174823` | `EF230B53D3508EAF247001E851E6F1325E2E4C52D6C1C998AD53B7D99F91DE16` |
| `project-wiki-query-planning-mixed-confirmation-023-project-wiki-query-planning-flow-20260519174947` | `B7E979EB556FE3F3DEC5D772DF6A8E9E75A23C3B7AEDAC8E8B6A5ED4BF8DB56D` |
| `project-wiki-query-planning-promotion-confirmation-025-project-wiki-query-planning-flow-20260519175259` | `779A6813875980736FCD0CA8185E18453F58229E526C656C1C3F9BBFFB6D167F` |

The path of each binary is `D/<run-folder>/checkpoints/policy_final.bin`. The analysis 023→025 read the saved format from `LlmModel.cs@dd22eb10:70–107`: int parameter-count, rank/dimensions, float values. In both files there are 12 tensors and 297 152 numbers; the reader reached exactly 1 188 744/1 188 744 bytes. The indices 0…10 are equal by all float values. In index 11 `[2048,64]` 131 072/131 072 values differ; max absolute delta = **0.0005016028881073**. This is a reading of the artifacts in memory, not a loading of the model, inference or a new probe. A separate script/output JSON was not created.

For 025 additionally the HEAD LFS pointer is matched: `oid sha256:779a6813…167f`, `size 1188744`; it coincides with the read local binary. The pointer was not used instead of the content of the weights. The difference of the numbers proves a change of the state; it does not prove that all changed elements got a useful semantic gradient — AdamW includes weight decay as well.

### What 49/50 means and what an identical control panel shows

`DpoTrainer.EvaluateMany@dd22eb10:140–165` computes:

`margin = Beta × [(policyChosen − referenceChosen) − (policyRejected − referenceRejected)]`,

`accuracy = fraction(margin > 0)`.

`LogProbs:227–260` averages the masked response log-probabilities over the number of answer tokens. This is not the accuracy of writing a plan, not raw `policyChosen > policyRejected` and not the present summed DPO objective of RP01. The historical 49/50 is kept as a positive result of **this** metric. Translating it into 98% of own right answers is not allowed.

The read raw JSON/JSONL allow executing a narrower comparison **without executing the model**. For each heldout example the exact `(a, chosen, rejected)` are matched taking into account the case and the line breaks; PairId is used for joining with the saved diagnostics of its run. No tokenization was executed anew.

| Saved transition | Exactly identical raw triples | Sum of saved Accuracy before → after on these triples | Mean saved margin before → after |
|---|---:|---:|---:|
| 019→022 | 45/50 | 44 → 44 | 0,002165071765 → 0,002152091210 |
| 022→023 | 50/50 | 49 → 49 | 0,002359769905 → 0,002350332304 |
| 023→025 | 50/50 | 49 → 49 | 0,002350332304 → 0,002355672860 |

In 019→022 exactly five triples of the type `no_tests_or_validation_surface` are changed. Exactly therefore the total growth 44/50→49/50 must not be attributed to a better answer of the model on an unchanged exam. On 023→025 there is a real neural-state delta and a small positive shift of the mean preference margin (~0.00000534056), at the former 49/50. This is a narrow positive evidence of a change of the probabilistic behaviour on the saved panel. It does not establish new right free answers; the causality of useful training against decay/a numeric effect is not singled out separately here.

A counterargument to the negative general conclusion: an unchanged accuracy on an almost saturated panel does not mean that the training is useless. Already right preferences could have been strengthened. But after looking through this series one must not invent a stronger measured effect or pass off a changed rejected as an identical question.

## ND-02. The useful subject planner and the neural DPO diverge here by the recipient

**Status:** a confirmed separation of two paths. This explains the limits of the found positive receipt; it does not cancel the usefulness of the rules or of separate neural changes.

In `ProjectWikiQueryPlanningTrainingPipeline.cs@dd22eb10:51–61` first the domain runner is started, then separately the DPO metric runner. The publication conditions check both (`:67–79`), but `run.Value` is passed to the publisher, and not the DPO policy (`:82`).

`ProjectWikiQueryPlanningTrainingRunner.cs@dd22eb10:43–68` for heldout calls `_planner.PlanAsync(question)`. In `ProjectWikiQueryPlanningFlow.cs:130–169` the intent is determined through `ContainsAny` and fixed branches; `:30–56` assembles the steps/checks/answer shape. The read runner does not call the updated `LlmModel` and does not train the planner on `trainingRows` before the evaluation. The saved `trainingRun.queryPlanAccuracy` of 019/022/023/025 equals 1, separately from `dpoMetrics.heldOutAccuracy`.

In `ProjectWikiQueryPlanningManifestPublisher.cs@dd22eb10:51–65` the file with the name `policy.bin` is created through `File.WriteAllTextAsync` and contains the JSON `kind=query_planning_policy_state`, `training_result=...`; the tokenizer is a JSON with a list of fields. This is **another file** than the real binary `D/.../checkpoints/policy_final.bin`. The published artifact `R/project-wiki-query-planning-flow/project-wiki-query-planning-20260519175400/policy.bin` is read as well: 19 636 bytes, it begins with the indicated JSON. It must not be considered an export of trained transformer weights.

The current diff from `dd22eb10` to `259c617…` for [the training runner](../../../42.ProjectWikiDomain/ProjectWikiQueryPlanningTrainingRunner.cs) and [the manifest publisher](../../../42.ProjectWikiDomain/ProjectWikiQueryPlanningManifestPublisher.cs) shows only five lines of the license header. Therefore this concrete gap of the recipients is kept in the current versions of these two files. The wider present serving/host of all wiki units is not researched by this limited reading.

**The human meaning:** the system could build plans correctly thanks to subject rules and at the same time really change the neural preference weights. From the general report one must not conclude that the first success was created by the second process. For RP01 this is a useful architectural difference: a subject deterministic consumer existed next to the neural learner, and the free-generation exam of RP01 requires the answer of exactly the Student.

**The cheapest next research check, without a launch:** find a saved receipt where the exact `policy_final.bin` 023/025 is loaded into the answer consumer and on an identical input its own output before/after is written, together with decoder/tokenizer. In the read sources of the series such a receipt is not found. Suitable primary places are the neighbouring files of this same run and the `42.ProjectWikiDomain` caller that accepts `ProjectWikiDpoMetricRunResult.PolicyCheckpointPath`, and not the same-named JSON `policy.bin`. As long as this link is not found, the donor remains confirmed for the mutable neural state/preference, but open for the own answer.

## A transferable question for RP01 — only a future design

The found difference that makes sense to check separately: **the place of the adaptation — the output head or q/v-LoRA**. The old receipt shows a change of the head; the present RP01 keeps it frozen. At a future separately allowed check one should keep one B0, reference, tokenizer, corpus, objective, optimizer schedule and decoder; change only the allowed recipient. The number of trainable parameters should be equalized or explicitly counted as part of the intervention: full-head against q/v-LoRA without such a control does not separate the location of the adaptation from its capacity. First a read-only selection of an already saved pair of runs with such a difference, if it exists. If it does not exist, the experiment is a separate order; this document does not start it.

The measurements must separate the change of the allowed tensors, the preference on identical raw/token inputs and the own subject answer. An improvement of the margin only is a preference effect only. A negative short result on a random B0 will not refute the usefulness of head adaptation on a trained language base. It is not proposed to transfer the old detached RmsNorm, the hash tokenizer or the historical gradient code for the sake of reproducing a positive number.

## The limits of the search and the next primary trace

**One strong series** is analysed in depth, and not a catalogue of the whole project: ProjectWiki query-planning 019→022→023→025, with two earlier initialization receipts 002/013. Inside it the neural state and the domain-quality claim are checked separately. The search before the choice included the names of artifacts, a short git log on the training and addressed sources; this is not a full audit of all refs.

In the RAG `09.09.26WorkLeft-RAG-01-dpo-legal-build.ndjson` the addresses of the lifecycle/measurement guides are found. The primary `../dpo legal build/active-codex-execution-plan-10-training-lifecycle.md:5,22–24` read by address contains the historical `dpo_status: NOT_STARTED` and lifecycle requirements; this is a plan, not the needed positive receipt. The helper `11-CROSS-BRANCH-REAL-LEARNING-RESULTS.md` is used only as a pointer; its general statements are not accepted instead of the bytes and the actual consumer. A new negative conclusion about all former experiments is not made from these files.

The briefly looked-through E28V2/E31V2/E44V2/E45V2 May1 JSON did not give a positive neural donor for going deeper; their mechanisms and late successors are not investigated in this packet, the old FAIL is not considered the last word. The commit `f70f306b3e` with the name "train result-gap adaptive model" is checked by the checkpoint: there are `missingPatternProfiles`/signal IDs there, and not neural weights; this useful memory signal does not replace the sought neural donor.

An open exact trace for the next search: `43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-after-backward-fix/` and further code-trace remediation runs. In one summary train/heldout 50/50, heldout accuracy≈0.62 and margin≈0.00194637 are already read; the byte-delta, an identical exam panel and the consumer of this **other** series are not yet checked. This is an address for further archaeology, not a proposal of a launch and not a declared second success.

The file is read back after the writing. The neighbouring 00/04/06/07 were not changed. This bounded packet does not complete the general search for historically useful training.
