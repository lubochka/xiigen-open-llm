# Code-trace after the backward-fix: what is saved about the training

An intermediate research packet, 2026-10-16. Phase — READ_ONLY_RESEARCH: the saved data and the sources are read; new training, inference, tests and builds were not started. This file does not complete the general search for useful former mechanisms.

Exactly two historical catalogues inside `43.LearningLocalWikiData/artifacts/runner-metrics/` are researched:

- **A:** `2026-05-15-code-trace-batch-001-after-backward-fix`, DPO run `code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515135722`.
- **B:** `2026-05-15-code-trace-batch-001-50-optimizer-steps`, DPO run `code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515143246`.

From the present tree the saved JSON are read, and repeated evaluations are not executed. HEAD at the reading — `259c61769c3c66c9353f70d3dd569da19682067b`. The matching with the historical source snapshot and the recipients continues below; the date in the name of a run by itself does not attest the used runtime build.

## CT-01. A positive subject report and the neural preference are different measurements

Both `runner-reports/code-trace-builder-flow-batch-001-code-trace-builder-unit-section22.json` keep `weighted_accuracy: 1` and `CODE_TRACE_BUILDER_GATE_PASSED`, at the same time `completion_claim_allowed: false`, `exact_evidence_accuracy: UNKNOWN`, `hallucination_rate: UNKNOWN`. The neural fields of this same report are substantially narrower than the general verdict:

| Saved measurement | A | B |
|---|---:|---:|
| Training / control DPO rows | 50 / 50 | 50 / 50 |
| Elements of `batchSummaries` | 20 | 50 |
| `finalAccuracy` | 0,62 | 0,6600000113248825 |
| `heldOutAccuracy` | 0,6200000047683716 | 0,5600000023841858 |
| `heldOutRewardMargin` | 0,0019463715143501759 | 0,0034502565395087004 |

The source of the numbers is the corresponding `dpo-runs/code-trace-builder-unit/<run>/project-wiki-dpo-metric-summary.json`. These are positive saved margins and a subject metric, but not yet a causal before/after pair. One should neither attribute 100% to free neural generation nor declare the usefulness of the subject runner refuted. The exact definitions, the composition of the examples and the mutable state are checked separately.

## CT-02. What could be established about the recipient of the change of the weights

The continuation of the research was executed by `/root/rp01_code_trace_astra` (Astra ultra). In this part the saved bytes of both `checkpoints/policy_final.bin` are read; a model for the check was not created and forward was not called. The format is parsed as the number of tensors, then rank, dimensions and float32 little-endian — according to the historical `03.TransformerModel/LlmModel.cs:70–106` in commit `89dc7a6adc2d6faebc8fd4476bb9409a61aea624`.

Both files have 12 tensors and 1 188 744 bytes; the parse ended exactly at the end of the file. The comparison gives:

| Checkpoint area | Between the saved A and B |
|---|---|
| Tensors 0–10, in total 166 080 float | Byte-for-byte identical |
| Tensor 11, shape `[2048,64]`, 131 072 float | 131 071 values differ; the maximal absolute difference `0.03309109807014465` |
| Full SHA256 A | `8cabd7bceeccdb934f2e946b971745e71a426a060411b1498aeb6d832a199628` |
| Full SHA256 B | `6669ddc75d8416508b7478f782fe8b9e7687ad873aee46c45f75a29db7f9afab` |

The historical order of registration in `LlmModel.cs:27–38` — embedding, block, final norm, `lm_head`; `00.TensorCore/Layers/Module.cs:22–29` walks the registered parameters and the child modules. Therefore the last tensor corresponds to the **output head**. In the read model there are no installed LoRA: the runner creates an ordinary `LlmModel` with vocabulary 2048, hidden 64, one layer, four Q-heads and one KV-head (`ProjectWikiDpoMetricRunner.cs:85–97`). The fields LoRA rank 2 and dimensions 4096/96/2 layers in the published manifest belong to another, JSON artifact; they do not describe the found neural binary.

The saved difference of the head is positive evidence that the neural results here do not reduce to an identical file with a new name. It agrees with a really changed output transformation. But **A→B is not an established continuation of one training**: in both catalogues among the binary checkpoints only `policy_final.bin` is found; there is no original policy, `reference_base.bin` or before-checkpoint. The initial head and reference of these concrete launches cannot be restored from the read artifacts. We do not claim that all 131 071 differences arose exclusively from additional optimizer steps, or that A was the initial checkpoint of B.

The historical code explains the possible recipient: `DpoTrainer.cs:99–110` calls backward and AdamW over the policy parameters; `RmsNorm.cs:37–60` returns new Tensors from ready data without a backward link; `Tensor.cs:34–41` by default sets `requiresGrad=false`; `AdamW.cs:42–44` skips a parameter without a gradient. `lm_head` after the final norm remains trainable. This is a source-supported explanation of an identical backbone and a differing head, **not an attestation of the actually started build**. The extensive analysis of ProjectWiki query-planning from packet 25 is not repeated here.

For RP01 this is an exact candidate of a difference: in [packet 12](12-student-update-to-generation-path.md), S-01/S-03, the recipients are q/v-LoRA, and 39 base tensors, including `lm_head`, remain unchanged. From this comparison one should transfer the hypothesis about the role of a trainable output transformation, and not the old numeric head weights: their vocabulary/representation do not coincide with the current BPE. The cause of the bad generation of RP01 is not proven by this comparison.

## CT-03. This is not an experiment "the same data, more training"

Both `dpo-pairs.jsonl` are parsed in full as 100 saved records: lines 1–50 — train, 51–100 — heldout by ID. In all 100 positions between A and B `id`, `prompt`, `chosen` coincide. In each half **30 rejected of 50 are changed**: 10 each of the types `wrong_caller`, `invented_callee`, `incomplete_trace`. The first 20 pairs of each half (`missing_callee`, `missing_value_flow`) coincide fully.

| Raw bytes `dpo-pairs.jsonl` | SHA256 |
|---|---|
| A | `e682d791a8d823c69683e0105d0ed4b9049db65b67d6c6f6b83a0f1e3f78f11a` |
| B | `a550412b4ae3ca69898a3b9297856caaba0e05551b943e33f25fa050269307dd` |

Both manifests at the same time have an identical `sourceDatasetSha256=1BC58B776651A6DD941377825DB78A442287E03B6898971D6DDF2BEAB61DA9F8`. The source explains why: `CodeTraceBuilderManifestPublisher.cs:130–134` hashes the serialized **result.Cases**, and not the raw training/heldout texts. An equal manifest hash does not prove equal training data. Likewise `trainingStepCount=50` in both manifests is taken from `TrainingRowCount` (`:103`), and not from the number of optimizer updates; the exact count of the steps here should be read by the DPO summaries.

The content of the change is useful for the subject. For example, train pair-031 in A adds `Invented.Service->Invented.Repository`, whereas B keeps the real trace and adds a plausible call `CampaignController3.SaveCampaign->AuditTrailService.Record` and a false `auditTicket->returned`. Pair-041 in A keeps one method; B keeps the methods and the local transition to Normalize, but loses Persist/Repository. Such rejected localize **a wrong dependency** and **a break of the value path** better, although by themselves they do not yet prove the acquisition of this skill by the model. In both versions rejected also contains an explicit `[WRONG: ...]`; the marker and its explanation enter the neural answer, creating an alternative surface feature.

From `batchSummaries` the weights of the aggregates are recounted separately. A contains 20 records repeating the sizes 16/16/16/2; B — 50 records of 5 each. In both cases the sum `pairCount` = **250 presentations**: five passes each through the 50 saved train pairs. This is not 20 against 50 epochs and not 50 new unique examples per step. The minibatch size, the number of updates and 60% of the rejected differ, and the original identity policy/reference is not kept.

Therefore `heldOutAccuracy 0.62→0.56` and `heldOutRewardMargin 0.001946→0.003450` must not be used as a clean improvement or worsening because of the number of steps. For the unchanged 20 heldout in B there is a result of 12/20: 5/10 `missing_callee` and 7/10 `missing_value_flow`. In A `dpo-pair-diagnostics.jsonl` is absent, therefore a comparable A result on exactly these 20 rows is not established from the archive. A new evaluation was not conducted.

## CT-04. What accuracy and a positive margin mean

In the historical `11.DPO/DpoTrainer.cs:13,135–165,226–260` the margin is computed as `0.1 × ((policyChosen − referenceChosen) − (policyRejected − referenceRejected))`; each log-probability is averaged over the masked answer positions. Accuracy is the share of pairs with a margin strictly larger than zero. This is the direction of **a preference relative to the reference**, and not the share of freely generated right traces. A positive margin does not even require an absolute `policyChosen > policyRejected`.

The name `finalAccuracy` also requires caution. A recount of the saved `batchSummaries` exactly reproduces `finalLoss`, `finalAccuracy`, `finalRewardMargin` as means over all historical steps with the weight `pairCount`. This is an aggregate of the trajectory, and not a separate final exam on all train rows. In B additionally per-pair diagnostics after the training are kept: train accuracy 33/50, mean margin `0.005150831276550889`; heldout accuracy 28/50, mean margin `0.0034502564650028943`. An insignificant difference of the last number from the summary corresponds to different orders of float averaging, and not to a new run.

The saved windows of a repeated presentation of the same train pairs give important counter-evidence to the idea of a strong growth:

| Run and saved window | Train accuracy | Mean margin | Mean loss |
|---|---:|---:|---:|
| A, the first window of 50 presentations | 0.62 | 0.003608470634 | 0.691382565498 |
| A, the fifth window of 50 presentations | 0.62 | 0.003586877771 | 0.691393721104 |
| B, the first window of 50 presentations | ≈0.66 | 0.005459753086 | 0.690441530943 |
| B, the fifth window of 50 presentations | ≈0.66 | 0.005187852774 | 0.690577536821 |

All five windows inside each run keep the same accuracy, and the mean margin decreases slightly monotonically. This is arithmetic of the already saved step reports, not five new experiments. Such a trajectory does not confirm a useful improvement of the neural preference from further training even on train. It does not cancel the presence of final positive margins and a differing head; it limits the causal conclusion.

B allows seeing the subject differences:

| Error in heldout B | Positive margins / 10 | Mean margin |
|---|---:|---:|
| Missed callee | 5 | −0.000479221344 |
| Missed value path | 7 | 0.006890535448 |
| Wrong caller | 6 | 0.007342748530 |
| Invented callee | 6 | 0.005811748840 |
| Incomplete trace | 4 | −0.002314529149 |

The data show where the relative preference is already favourable and where it is not. They do not contain an independent pre-training result, therefore 7/10 cannot be called an improvement from a smaller original value. Separately in the first saved step of A the margin is already `0.00405192375`, of B — `0.01208400633`; consequently one must not silently substitute a zero starting margin on the basis of a later source that copies the policy into the reference.

## CT-05. The subject answer is really built, but by another mechanism

In the read chain the source of `weighted_accuracy=1` is the minimum of three recalls in `ProjectWikiTrainingOrchestrator.cs:172–201` of the historical snapshot. `CodeTraceBuilderTrainingRunner.cs` in the present tree, lines 49–72 and 124–130, for each heldout row calls `_builder.Analyze(sourceText)` and compares the sets of the expected methods, call-edges and value-flows. A non-empty expected is assessed by recall; extra actual elements are not penalized separately by this formula. `wrongAnnotationRate=1` means the presence of `[WRONG:` in the data, and not a successful recognition of an error.

`CodeTraceBuilderUnit.cs:30–43,46–124` extracts the methods, searches for the names of calls, the arguments and the use of the result through regex/rules. Its output is concrete symbols and transitions suitable as a source of facts for documentation. `confidence=0.94` is assigned by a rule at the presence of methods and call-edges (`:34`), and is not calibrated by a neural answer. In `TrainAndEvaluateAsync` there is no update of this extractor by trainingRows: train is needed for checking the size and the contracts of the pairs. Such a deterministic tool can be useful independently of DPO; the presence of training in another place of the pipeline does not make its output neural generation.

There is a limit of the independence of the gold: the historical `CodeTraceBuilderDpoGenerator.cs:22–36` calls the same `_builder.Analyze` and puts its Methods/CallEdges/ValueFlows into the expected fields. Then the runner compares the extractor with derivatives of the same extractor. In the archive a success on 50 template heldout snippets with other domain names is kept; an independent manual or compiler-backed correctness of all expected is not established here. This is a useful check of the consistency of the trace, but an insufficient assessment of the completeness of understanding arbitrary C#.

The link of the artifacts is traced directly:

1. The historical `CodeTraceBuilderTrainingPipeline.cs:46–84` first gets the deterministic `run`, then separately executes the DPO metrics and publishes **`run.Value`**. The parameter neural model/checkpoint is not passed to the publisher.
2. `CodeTraceBuilderManifestPublisher.cs:59–70` of the present tree serializes the training result into `policy.bin` as JSON `kind=code_trace_builder_policy_state`, and into `tokenizer.json` it writes four field names. The content of both archive `policy.bin` and `tokenizer.json` is read and corresponds to this format.
3. The neural `policy_final.bin` lies in `dpo-runs/.../checkpoints/`; the manifest points to **another** `code-trace-builder-unit/.../policy.bin`. The presence of the manifest, `Trusted` and a successful registration does not prove the loading of the neural state into the answer generator.

In the considered direct callers the own subject trace is produced by `Analyze`, and the neural model is used for DPO scoring. A consumer that loads exactly these neural binaries and gives out of them a coherent free code-trace answer is not found in this limited chain; there are no saved free outputs either. This is not a statement about the absence of any such path in the whole repository. For RP01 the right transfer here is to check an explicit connection of the structural trace to the final answer, if such a composite serving is chosen; this is an independent hypothesis, and not a proven repair of the LoRA generation.

## CT-06. The token representation does not transfer as a ready language ability

In the historical `ProjectWikiDpoMetricRunner.cs:300–338,356–387` the text is split into words, brought to lowercase, the punctuation outside `_`/`-` is lost; the words are hashed into 2047 non-zero IDs. The prompt is limited to a quarter of the context 192, for a long answer the head/tail selection is applied (`:341–353`). This is a useful compact representation for a comparative score, but not a reversible tokenizer of source code or text. Even without a proof of a concrete hash collision the loss of the case and of the punctuation already does not allow restoring the original string unambiguously.

The archive `tokenizer.json` contains only `tokenizer_kind=code-trace-source-fields` and the fields `source_text`, `methods`, `call_edges`, `value_flows`; this is not a vocabulary table and not a decoder from neural ID to words. In the read pair of artifacts there is no own text-decoding path. Checks of the reversibility by launching the tokenizer were not executed: the conclusion is based on the source and the content of the saved JSON.

The exact version of this tokenizer in A/B remains unattested. The saved B diagnostics name `ChosenTokenCount=17` and `RejectedTokenCount=24` for pair-001; in the historical `BuildPairDiagnostic` these fields are counted through `ToHashSet`, that is they reflect **unique words**, and not the full causal token sequence. One should not compare them directly with the RP01 BPE context length. The present exact BPE/response-target properties of RP01 are already analysed in the packets [12](12-student-update-to-generation-path.md) and [14](14-data-quality-and-evaluation-alignment.md); the old lossy hashing is not an improvement that needs to be returned mechanically.

## CT-07. What can be taken from these launches for further research

**There is concrete useful material:** a source-grounded representation of methods, caller/callee and the value path; negative examples on five different semantic errors; a separate diagnostics of weak types; a saved differing output head. These are candidates for the training and the check of the explanation of C#, especially when "right" means showing where a value came from and where it went, and not only reproducing a common prefix of the answer.

**A useful acquisition of free neural generation is not established here.** Before/after of one checkpoint is not saved, 60% of the control rejected are changed, the within-run margins slightly worsen, the subject output is built by the extractor, reversible decoding is absent in the read path. Therefore the two runs must not be included in the list of proven former improvements of free generation. Likewise one must not derive from these limits that the structural extractor or the whole former project was useless.

The minimal future causal design — **only a proposal, not started and not allowed by this document**:

- After a separate direct permission of the user a cheaper executor takes one fixed initial checkpoint/reference/tokenizer and unchanged 20 train pairs plus 10 independent heldout: 4/2 examples of each of the five error types. The proposed ceiling is 10 updates per trainable branch, one seed; this is a diagnostic small design, not a proof of statistical robustness. The original weights and one and the same heldout are kept; no replacements of rejected between the compared states.
- The first check isolates the recipient: a no-update control, the allowed q/v-LoRA and a separately allowed output-head recipient at identical data and a fixed budget. The old head is not transferred through an incompatible vocabulary; the principle of training the output layer on the current representation is compared. An extension of the recipient requires an explicit permission as a separate experiment.
- Measured are the named tensor deltas, the before/after preference on the same pairs and a free answer on new small sources. For the latter the real methods/calls/value-flows are checked independently, including extra and invented links. `[WRONG:]` must not be the only difference between a right and a wrong answer; the independent gold is not created by the same assessed extractor.
- A check of the usefulness of the deterministic trace as an input of the final answer is conducted by a separate later comparison with fixed neural weights. Do not mix it with the recipient change: then it will be seen whether the gain came from the trained weights or from the additional factual trace.

This is a design for distinguishing causes, and not a ready executor, an experimental result or a requirement to change the product immediately. The proposed number of updates, command and compute budget must be pinned in a future allowed work order before the launch.

## CT-08. Sources, the limits of the coverage and the next open source

The primary records of A: [summary](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-after-backward-fix/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515135722/project-wiki-dpo-metric-summary.json), [100 raw pairs](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-after-backward-fix/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515135722/dpo-pairs.jsonl), [binary](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-after-backward-fix/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515135722/checkpoints/policy_final.bin).

The primary records of B: [summary](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-50-optimizer-steps/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515143246/project-wiki-dpo-metric-summary.json), [100 raw pairs](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-50-optimizer-steps/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515143246/dpo-pairs.jsonl), [100 pair diagnostics](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-50-optimizer-steps/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515143246/dpo-pair-diagnostics.jsonl), [binary](../../../43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-15-code-trace-batch-001-50-optimizer-steps/dpo-runs/code-trace-builder-unit/code-trace-builder-flow-batch-001-code-trace-builder-unit-20260515143246/checkpoints/policy_final.bin).

Read exactly are the JSON metrics, pair contents, B diagnostics, both full neural binaries, both manifest/tokenizer, both section22 reports; for the JSON `policy.bin` the content with the format and the case fields is looked through. All 20/50 step summaries are used arithmetically; the separate `dpo_step_*.json` are not reread in full one by one. The full model/trainer/optimizer/normalization classes are not claimed read where addressed windows were extracted. In particular, for the metric runner the initialization, update/evaluation, diagnostics, tokenizer and serialization-result sections are read; for DPO — update, score and backward. This is one research packet, not 70 new launches, cycles or independent reviews.

The artifacts are entered into git commit `dd22eb10bb4148e3124ffcbb97cf11a64dd3d5bc` of 2026-05-24; this is established by `git log -- <two catalogues>`. The historical source snapshot `89dc7a6adc2d6faebc8fd4476bb9409a61aea624` of 2026-05-20 is read through `git show`. It already contains variants that are absent in the two runs: the saving of a reference checkpoint and additional summary fields; its generator also differs from the saved A/B rejected. Consequently **the source-import SHA is not a runtime-binary attestation**. The exact build, the full initial neural state and the historical decode consumer remain gaps. Neither a git checkout nor a build for the restore were executed.

At the final reading the repo HEAD is `d5c2409b24292d361593b8262b0c54997b15f539`; it changed from outside relative to the HEAD indicated at the beginning of the packet. The historical source conclusions above are bound to an explicit SHA, and the A/B bytes — to the indicated hashes. The continuation changed only this Markdown; the product code, training data, weights and runtime state did not change. The common index/study log is kept by the parent.

**Skill-load boundary:** found and read by address are `AGENTS.md`, `CLAUDE.md`, `architect-behavior-classifier`, `planning-session-startup`, `plan-review`, `generated-code-review`, `prompt-patch-authoring`, `output-readability-gate`, `human-readable-architecture-audit` under `docs/skills`; these are targeted excerpts by scope, evidence, recipient, causal isolation and the Russian explanation, not a full loading of multi-page files. `RTK.md` is read; Context Mode is applied for the analysis of the saved files. One big Context Mode call with an indexing intent was stopped after the absence of an answer; further short `ctx_execute` without indexing completed. The reading errors of the absent A diagnostics and of wrongly assumed source paths are corrected to the real paths; there was no runtime of experiments.

**The next exact source for the parent:** `43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-19-code-trace-builder-baseline-before-remediation/`. At this continuation only the name of the catalogue is confirmed, its content is not read. The subject question of the next bounded search is whether there are saved initial/reference and a comparable heldout that allow separating a useful learned change from a change of rejected. The name `baseline` by itself proves nothing of this. Packet 28 completes only the analysis of the two assigned runs; the general research of useful former mechanisms remains open.

