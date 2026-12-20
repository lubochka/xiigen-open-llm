# CodeTraceBuilder of 19 May: the baseline and the nearest candidate contract-markers

2026-10-16. The author of the check: `/root/rp01_code_trace_astra`. Phase **READ_ONLY_RESEARCH**: a reading of source/history, the saved JSON/JSONL and bytes; the only change of this order is this Markdown. The neural network was not recomputed, tests/builds/inference/training/proxy were not started. The common index and log were not changed.

**The answer to the question of the packet:** in these two archives a comparable, provably improved learned result is not found. The baseline keeps a positive DPO preference on 38/50 heldout; the neighbouring contract-markers — on 32/50. However these are different exams: all chosen and 20/50 heldout rejected are changed. The decrease 0.76→0.64 must not be attributed to a change of the weights. Found are a useful deterministic trace builder, a separate DPO diagnostics and explicitly formulated contracts of the trace; a proof of an improvement of the own neural answer is absent.

## 1. The limit of the archive and the link with the continuation

The original lead from [report 28](28-code-trace-learning-donor.md) is checked by the content. Below A/B are only local designations of two saved conditions:

| Designation | Catalogue in `43.LearningLocalWikiData/artifacts/runner-metrics/` | DPO run suffix | Published report suffix |
|---|---|---|---|
| A | `2026-05-19-code-trace-builder-baseline-before-remediation` | `20260519092415` | `20260519102112` |
| B | `2026-05-19-code-trace-builder-batch-002-contract-markers` | `20260519104205` | `20260519104723` |

In each catalogue there are 57 files: one neural `policy_final.bin`, 50 JSON step summaries, the common DPO summary, raw pairs, pair diagnostics, the published manifest, the published JSON `policy.bin` and `tokenizer.json`. **The initial policy, the reference checkpoint, the run command and free generated answers are absent among these files.** The name baseline does not fill these gaps.

B is the candidate of the next remediation condition nearest by name/time. The similarity is confirmed by identical 100 prompt/id and a change of the contract text. But **an explicit reference A→B as a checkpoint continuation is not found**: both manifests have `parentUnitId`, `parentPolicyCheckpointPath`, `parentTokenizerPath = null` ([A manifest, 43–45][a-manifest], [B manifest, 43–45][b-manifest]). The latest registry also keeps them separately, `experimental_no_authority`, `checkpoint_allowed_as_continuation=false` ([B, 8936–8971][registry-b], [A, 15593–15628][registry-a]). This is metadata of the present classification, not a proof of a historical ban or of an actual start from zero.

A search of the exact names A/B in the tracked Markdown and in `43.LearningLocalWikiData` outside runner-metrics found the registry and the earlier written lead 28; it did not find a direct historical record "load A and get B". This is the limit of the indicated search, and not a statement about the absence of records in all personal journals/external catalogues. Other code-trace runs were not opened. B is analysed as a candidate of a related change of data, **not as an attested further training of A**.

HEAD at the reading: `d5c2409b24292d361593b8262b0c54997b15f539`. `git diff HEAD --stat` for both archives and the registry is empty. Both archives are entered by commit **dd22eb10bb4148e3124ffcbb97cf11a64dd3d5bc**, 2026-05-24. The addressed historical source windows are read at **89dc7a6adc2d6faebc8fd4476bb9409a61aea624**; the CodeTraceBuilder source is first seen in the history at **195840c0c4f01e685aeb5606d252c5df48fdc340**, 2026-05-20. These source/import SHAs are later than the run timestamps of 19 May and **are not a runtime-binary attestation**.

## 2. Corpus: the same program, changed preferences and exam

Over all 100 rows of the two `dpo-pairs.jsonl` `id`, `prompt`, `chosen`, `rejected` are matched. The split is restored by the saved pair diagnostics, and not guessed by the name of the catalogue ([A pairs][a-pairs], [B pairs][b-pairs], [A diagnostics][a-diag], [B diagnostics][b-diag]).

| Comparison A→B | Train, 50 rows | Heldout, 50 rows |
|---|---:|---:|
| Identical id / prompt | 50 / 50 | 50 / 50 |
| Fully identical chosen | 0 | 0 |
| Fully identical rejected | 30 | 30 |
| Chosen B contains the whole chosen A as a suffix | 30 | 30 |
| Identical chosen fields `methods`, `call_edges`, `value_flows` | 50 / 50 / 50 | 50 / 50 / 50 |

B adds `trace_verdict`, method/caller/callee/value-flow/terminal-return contracts and an explicit phrase about returning the result through Persist to Save. For `invented_callee` and `incomplete_trace` the former contract markers also change; rejected changes only for these two types. For example, JSONL row 4 replaces the source-evidence marker with expanded contracts of a fictitious dependency; row 5 changes the wrong final transit from `side_effect` to `unpropagated` and appends the text of the missing return path. This is not just an additional epoch on the old pairs.

The core of the source-grounded trace in chosen remained identical, which is useful for localizing the intervention. But DPO compares the whole packed answer, including the added markers, therefore identical trace fields do not make the heldout unchanged. In these 50 heldout there is not a single fully coinciding triple prompt/chosen/rejected for a strict cross-run comparison.

Train contains ten domain names Campaign/Order/Client/DietPlan/MediaAsset/Task/Game/Article/Booking/Survey; heldout — Invoice/Profile/Message/Shipment/Ticket/Payment/Subscription/Report/Alert/Session. At a simple text normalization of the domain name from `*Controller` and of numeric suffixes all train prompts reduce to one template, and 50/50 heldout coincide with it. This is a read-only comparison of strings, not a new experiment. A success on such a heldout may show a transfer to other names in the same graph; it does not establish a transfer to new forms of calls or another code project.

Both manifests contain an identical `sourceDatasetSha256=1BC58B776651A6DD941377825DB78A442287E03B6898971D6DDF2BEAB61DA9F8`. The source explains that the hash is computed over `trainingResult.Cases`, and not over the raw preference corpus ([publisher, 125–129][publisher-hash]); the case arrays A/B really coincide. Therefore this hash does not refute the found change of chosen/rejected.

| Raw artifact | SHA256 |
|---|---|
| A `dpo-pairs.jsonl`, 219 493 bytes | `2c580e3060668c2e4a499bcf6d27fb273d85ed4eb0335df9e591c9ee389c42ad` |
| B `dpo-pairs.jsonl`, 290 293 bytes | `d4652b0a43ab50d2ecc2cb034014f93186140b93a2f42d0ce576199d58a94c46` |

## 3. Saved neural metrics: a useful discrimination, but an improvement is not shown

| Summary field | A baseline | B contract-markers |
|---|---:|---:|
| Train / heldout rows | 50 / 50 | 50 / 50 |
| Number of batch summaries | 50 | 50 |
| Size of each batch / sum of presentations | 5 / 250 | 5 / 250 |
| `finalLoss` | 0,686132019 | 0,692440752 |
| `finalAccuracy` | 0,680000016 | 0,460000011 |
| `finalRewardMargin` | 0,014275080 | 0,001597624 |
| `heldOutLoss` | 0,685803592 | 0,689037383 |
| `heldOutAccuracy` | 0,759999990 | 0,639999986 |
| `heldOutRewardMargin` | 0,014893983 | 0,008432736 |

Sources: summary A/B, lines 8–15 and the array `batchSummaries` ([A][a-summary], [B][b-summary]). The sum of presentations is recomputed only from the saved numbers. `final*` in the corresponding historical runner is the mean over all train step summaries, and not a separate last post-training train exam ([185–188][metric-averages]). For example, for B the final pair diagnostics give 22/50 train positives, whereas the mean `finalAccuracy` corresponds to 23/50. These are different measurements, not a contradiction of the data.

Over five consecutive windows of ten batch summaries the training accuracy stays A=0.68 and B=0.46. The mean margin decreases: A `0,015182858 → 0,013372913`, B `0,001694108 → 0,001513660`; the loss grows. This is not a pre/post assessment of one checkpoint on a frozen exam: each window contains training steps measured before the corresponding update. But the saved journal by itself also does not show a growing training score.

| Heldout rejected type, 10 pairs each | A positives | B positives | A mean margin | B mean margin |
|---|---:|---:|---:|---:|
| missing_callee | 9 | 9 | 0,028616896 | 0,027199269 |
| missing_value_flow | 9 | 7 | 0,023265295 | 0,019542780 |
| wrong_caller | 9 | 6 | 0,023128539 | 0,011106882 |
| invented_callee | 7 | 6 | 0,010434179 | 0,001142865 |
| incomplete_trace | 4 | 4 | −0,010974989 | −0,016828118 |

This detailing keeps the positive result of A: the preference metric discriminates the chosen pairs in three types 9/10 and in total 38/50. It also shows a concrete weak terminal-return type, which the overall 0.76 hid. For B no type has more positives in its new heldout, but this is not a causal assessment of the harm of the contract markers: the targets themselves changed, the reference/initial state is not known.

The historical DPO defines success as `margin > 0`, where margin = `0,1 × ((policyChosen − referenceChosen) − (policyRejected − referenceRejected))` ([DpoTrainer, 138–165][dpo-metric]). This is a relative preference against the reference; it is not equal to the share of independently generated right traces and does not even require an absolute `policyChosen > policyRejected`. Initial/reference bytes are absent in A/B, therefore one cannot consider the initial margin zero or derive a gain of training from one positive final margin.

## 4. Checkpoint/parameter lineage: the head differs, a direct inheritance is not established

Both neural `checkpoints/policy_final.bin` have 1 188 744 bytes. The format is fully parsed up to EOF as 12 tensors: the number of parameters, rank, dimensions and float32, consistent with the historical `SaveWeights` ([LlmModel, 70–87][model-save]). This is a reading of the saved bytes without loading the model for computation.

| Tensors | Shape / number of floats | A against B |
|---|---|---|
| 0 | `[2048,64]`, 131 072 | Byte-for-byte identical |
| 1–10 | `[64]`, `[64,64]`, `[16,64]`, `[16,64]`, `[64,64]`, `[64]`, `[128,64]`, `[128,64]`, `[64,128]`, `[64]`; 35 008 in total | All byte-for-byte identical |
| 11 | `[2048,64]`, 131 072 | All 131 072 floats differ; max abs delta `0,0497647225856781`, mean abs delta `0,013181218740470166` |

In total the first 166 080 floats coincide. The last tensor corresponds to `lm_head` in the historical module registration order; the head is located after the final norm ([LlmModel, 23–48][model-order]). This is a narrow positive evidence of the presence of two different numeric policy states with an identical backbone and a different head. It **does not prove A→B training**, the absence of differences in the unsaved optimizer/reference or a gain of skill. Two independent launches with an identical initial part of the model may give the same picture.

| Neural artifact | SHA256 |
|---|---|
| A `policy_final.bin` | `665d097123c992f746a170b4bcc9f92e2c7cd6c656413d3b6c7f8ff77b47eb0b` |
| B `policy_final.bin` | `692fc29e8983778415ff6733aeff1ce269f9bcd3d1588512ba32f3b69be6e9c5` |

The historical runner sets the neural config vocabulary=2048, hidden=64, one transformer block, heads=4/KV=1, FFN=128 ([85–94][metric-config]); this is consistent with the binary shapes. The manifest at the same time declares vocabulary=4096, hidden=96, layers=2, q/v-LoRA rank2, but points to **another JSON policy artifact**, not the neural binary. These manifest parameters must not be carried over to the actual recipient of the DPO gradient. In the historical metric caller `DpoTrainer(policy, reference, …)` is used; the presence of q/v-LoRA in the JSON manifest is not a proof of LoRA training of these binaries.

In snapshot 89dc the runner can already load initial/reference, copy the fresh policy into the reference and save `reference_base.bin` ([96–129][metric-init], [171–183][metric-checkpoint]). In A/B there is no such file and no corresponding initialization/learning-rate summary fields. Therefore the defaults of the snapshot — five epochs, learning rate `5e-4` — do not attest the exact configuration of the run of 19 May; the saved 50×5 rows confirm only the number of presentations and steps. The snapshot also contains a later implementation of the generator, not coinciding verbatim with the A/B contract text.

The historical RmsNorm analysed earlier in 28 creates new tensors without a backward link up to the head ([37–60][rmsnorm]). This is a source-supported possible explanation of the identical backbone, and not a new runtime proof of an error and not a ground for declaring the whole run useless anew. The autograd analysis from 25/28 is not reproduced here.

## 5. Which result is really consumed

In the historical `CodeTraceBuilderDpoGenerator` the expected methods/edges/value-flows is created by `_builder.Analyze(seed.SourceText)` ([22–37][generator-gold]). `CodeTraceBuilderTrainingRunner` calls the same extractor on the heldout and counts the recall over these expected sets ([44–67][builder-eval]); a training of the extractor parameters is absent in this function. `Analyze` extracts the methods/transitions and sets the confidence by a rule: 0.94 at the presence of methods and call edges ([25–38][builder-analyze]).

In A and B the published `policy.bin` is a readable JSON `kind=code_trace_builder_policy_state`, with a training report and 50 identical case rows: method/call-edge/value-flow recall=1, confidence≈0.94, `CODE_TRACE_BUILDER_GATE_PASSED` ([A policy, 1–22][a-policy], [B policy, 1–22][b-policy]). This is a real positive result of structural extraction on the used template. But the gold and the consumer share the extractor; it is not an independent exam of the neural generation.

The historical pipeline first launches the builder gate, then the DPO metrics, and after a successful return of the metric runner publishes the **builder training result**. In this snapshot there is no numeric DPO quality threshold between DPO and the publication ([46–84][pipeline]). Therefore `Trusted`/the publication of B at heldout 0.64 does not prove a neural quality pass. The current pipeline later added DPO thresholds; applying them retroactively to the launch of 19 May is not allowed.

The publisher serializes the builder report into `policy.bin`, writes into `tokenizer.json` only four field names and directs the manifest to these files ([54–65][publisher-state]). In the checked A/B there is no proven decode consumer which loaded the neural `policy_final.bin` and gave out its own trace. `ProjectWikiTrainingOrchestrator.FromCodeTrace` returns the builder verdict/the minimum of three recalls and separately the DPO fields ([172–202][orchestrator-result]). This is a consumer of the results of training/reporting, not a neural answer generator.

A separate limit of the tokenizer: the historical DPO runner splits the text into lowercase words and hashes them into `1…2047`, applying an answer mask and a limit of the context ([314–387][metric-tokenizer]). Such a vocabulary is not reversible into the original code/trace; the four-field published tokenizer is also not a BPE decoder. The diagnostics fields `ChosenTokenCount`/`RejectedTokenCount` in this source are **the number of different words** through a HashSet, not the number of really fed sequence positions ([248–263][diagnostic-tokens]). From a growth of such a count after the contracts one cannot compute the real length of the masked training without the exact historical tokenization/packing version.

## 6. Useful learning for RP01 and an unchecked small experiment

Three useful mechanisms are kept, each with its own limit of proof:

1. **Structural facts from the source.** The builder gives out concrete methods/caller-callee/return-use facts; they can be used as checkable evidence for documentation. The saved success belongs to the template extractor path and does not require attributing it to the neural network.
2. **A split of errors by semantic type.** The diagnostics reveals a stable weakness of `incomplete_trace`, despite the overall score of A above 0.75. This is more useful than one aggregate for choosing the next research; this conclusion is obtained from the saved data.
3. **An explicit return contract.** B makes the terminal-return and invented-dependency requirements visible in the training text, without changing the right trace fields. This is a useful representation of the goal and a checkable hypothesis for training. This archive does not confirm that such a record improved the weights or the own answers.

The difference from the current RP01: here another parameter recipient, a hash tokenizer and a separate deterministic consumer are found. One must not declare these 38/50 a ready donor of coherent free generation in B0 random/q-v LoRA/frozen lm_head, or carry over the manifest config as a description of the network that was trained.

**A future experiment — text only, NOT EXECUTED.** For a separate permission, fix one initial policy, one reference, tokenizer/packing/version and an independent small exam with a new call-graph shape. The two allowed training sets must differ exactly by the contract text; the source and the right trace fields are identical, the rejected errors are identical. Check both states on one unchanged preference exam and on the ordinary own-answer consumer. For the hash-only runner first honestly limit the conclusion to the preference metric: the absence of a reversible decode must not be closed by substituting a deterministic builder answer. Record the pre/post parameter recipients, the margin by types, the exact evidence/unconfirmed symbols in the own answer and separately a builder-only control. This document creates and allows no new DPO pairs, code or launches.

## 7. Open sources and actual coverage

**An addition of the parent after the return of the packet.** The PHASE-RESOURCE-REPORT.json indicated below is now read as a saved document: [the source](../../../43.LearningLocalWikiData/artifacts/phase-metrics/2026-05-19-dpo-runner-correction/PHASE-RESOURCE-REPORT.json):13–20. It itself lists the absence of baseline_id/comparison_run_id and reports a reference-copy correction, the invalidity of the old random-reference metrics and the status DATA_NEEDED for NegativeDpoGenerator/CodeTraceBuilder. The field stale_metrics_invalidated directly names negative-dpo batch009 and earlier DPO metric runs; the A/B of this report are not linked in it by name with the initialization. Therefore this is an important historical warning, but not a restored binary/init-lineage of A/B. The self-signature false_positive_risk=none is not an independent check.

The document has nine run summaries, of them four code-trace remediation with the indicated heldout0.42/0.52/0.52/0.52. Their raw corpora/checkpoints were not checked by this addition, therefore the numbers are not declared confirmed independent launches or a comparable curve. The document is entered by the same import commit dd22eb10bb of 24 May. Its next_action is read as historical text, and not as a permission of today's execution. The concrete command/build/init link A→B remains open; the named file is no longer considered an unread lead.

The next primary gap is **the historical command/run record of 19 May**, which could confirm the loading of A before B and the exact compiled version. The shown manifest/registry do not give such a link. If such a document appears, the next exact artifacts for matching will be the initial policy/reference it refers to, and not an arbitrarily chosen later successful run. Within the current packet the two archive roots, their raw pairs, metrics and binaries are already checked; the next series is not declared researched.

At the return of the packet the worker left `43.LearningLocalWikiData/artifacts/phase-metrics/2026-05-19-dpo-runner-correction/PHASE-RESOURCE-REPORT.json` unread. The parent then read it; the result is indicated at the start of this section. This file is no longer an unread lead, but the exact link runner/init/reference is not restored. A new gradient-chain audit is not part of this packet.

Fully read are two raw pair files of 100 rows each, two diagnostics of 100 rows each, both summaries and their 50 batch rows, two neural binaries, two published JSON policies, manifest/tokenizer. The addressed registry entries are checked. The 50 separate `dpo_step_*.json` of each run are listed; their content was not reread one by one. The Historical/current source was read in addressed windows, and not as full projects. The sources of other runs, E09 and RuleTags are not repeated here.

The applicable AGENTS/CLAUDE and seven research skills are used within the limits of the earlier performed targeted loading; a full reading of the huge files and a new full reload are not claimed. The Byte/JSON analysis is a read-only processing of already saved artifacts. This is one bounded research packet, not new training cycles, not independent N passes and not a completion of the overall research.

[a-summary]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519092415/project-wiki-dpo-metric-summary.json:8> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L8-L22; the local file may differ"
[b-summary]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-batch-002-contract-markers/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519104205/project-wiki-dpo-metric-summary.json:8> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L8-L22; the local file may differ"
[a-pairs]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519092415/dpo-pairs.jsonl:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L100; the local file may differ"
[b-pairs]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-batch-002-contract-markers/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519104205/dpo-pairs.jsonl:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L100; the local file may differ"
[a-diag]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519092415/dpo-pair-diagnostics.jsonl:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L100; the local file may differ"
[b-diag]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-batch-002-contract-markers/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260519104205/dpo-pair-diagnostics.jsonl:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L100; the local file may differ"
[a-manifest]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/code-trace-builder-unit/code-trace-builder-20260519102112/generated_capability_manifest.json:25> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L25-L53; the local file may differ"
[b-manifest]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-batch-002-contract-markers/code-trace-builder-unit/code-trace-builder-20260519104723/generated_capability_manifest.json:25> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L25-L53; the local file may differ"
[a-policy]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/code-trace-builder-unit/code-trace-builder-20260519102112/policy.bin:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L22; the local file may differ"
[b-policy]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-batch-002-contract-markers/code-trace-builder-unit/code-trace-builder-20260519104723/policy.bin:1> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L1-L22; the local file may differ"
[registry-a]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/registry/PROJECT-WIKI-TRAINING-ASSET-REGISTRY.json:15593> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L15593-L15628; the local file may differ"
[registry-b]: <C:/Projects/llm_mvp_core/43.LearningLocalWikiData/registry/PROJECT-WIKI-TRAINING-ASSET-REGISTRY.json:8936> "Historical ref d5c2409b24292d361593b8262b0c54997b15f539, L8936-L8971; the local file may differ"
[publisher-hash]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderManifestPublisher.cs:125> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L125-L129; the local file may differ"
[metric-averages]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:185> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L185-L188; the local file may differ"
[dpo-metric]: <C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:138> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L138-L165; the local file may differ"
[model-save]: <C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:70> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L70-L87; the local file may differ"
[model-order]: <C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:23> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L23-L48; the local file may differ"
[metric-config]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:85> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L85-L94; the local file may differ"
[metric-init]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:96> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L96-L129; the local file may differ"
[metric-checkpoint]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:171> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L171-L183; the local file may differ"
[rmsnorm]: <C:/Projects/llm_mvp_core/03.TransformerModel/Layers/RmsNorm.cs:37> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L37-L60; the local file may differ"
[generator-gold]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderDpoGenerator.cs:22> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L22-L37; the local file may differ"
[builder-eval]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderTrainingRunner.cs:44> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L44-L67; the local file may differ"
[builder-analyze]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderUnit.cs:25> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L25-L38; the local file may differ"
[pipeline]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderTrainingPipeline.cs:46> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L46-L84; the local file may differ"
[publisher-state]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/CodeTraceBuilderManifestPublisher.cs:54> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L54-L65; the local file may differ"
[orchestrator-result]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs:172> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L172-L202; the local file may differ"
[metric-tokenizer]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:314> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L314-L387; the local file may differ"
[diagnostic-tokens]: <C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:248> "Historical ref 89dc7a6adc2d6faebc8fd4476bb9409a61aea624, L248-L263; the local file may differ"
