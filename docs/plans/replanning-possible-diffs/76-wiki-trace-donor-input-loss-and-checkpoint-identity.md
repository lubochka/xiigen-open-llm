# 76. The historical WikiTrace: the lost DPO input and two different "policies"

The boundary of the independent review: worker77 sent preliminary messages, but ended with a network access error before saving the final file. A completed independent acceptance of 76 is not claimed; the authority specification checked by the parent below is kept. The rest of the continuation is indicated in 80.

16 October 2026. READ_ONLY_RESEARCH. The research continues the trace from 70: whether there is a real run of the generated capability with an early stop. Instead of a confirmation of this event, another historical path is found with real saved DPO metrics and a concrete change of the training input. There are no new launches. The core at the reading: `793d7b755b23aac90445da3ac6661b1bff7e6672`.

**The main new difference:** in May the DPO for WikiTrace got a concrete trace and the original answers. In June correctness hints were added to them, and in July the concrete input and answers disappeared from the transformation — a template by the type of error remained. This is an exact history of the change of the algorithm of preparing a pair. It does not prove that exactly this caused the RP01 free-generation0/3, since RP01 uses another input. But it answers the question of where the meaningful part of a formerly working path could disappear at the transfer.

## 1. What is really recorded in the historical launch

Archive: [flow result](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/project-wiki-training-flow-result.json), [DPO summary](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/dpo-runs/wiki-trace-aggregator-unit/wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006-wiki-trace-aggregator-unit-20260525031407/project-wiki-dpo-metric-summary.json), [100 saved pairs](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/dpo-runs/wiki-trace-aggregator-unit/wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006-wiki-trace-aggregator-unit-20260525031407/dpo-pairs.jsonl), [100 diagnostics of pairs](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/dpo-runs/wiki-trace-aggregator-unit/wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006-wiki-trace-aggregator-unit-20260525031407/dpo-pair-diagnostics.jsonl). The JSON fields and all records are analysed fully; the output of the big summary was shortened, then the array was processed entirely in memory.

| Quantity | Saved fact | How to read |
|---|---|---|
| TRAIN / heldout |50 /50 rows | Not 100 independent families. |
| Training |8 epochs, 80 minibatches of 5 |400 presentations of 50 pairs; in the manifest the number 50 means rows. |
| Run accuracy |0.9875 |A weighted average accuracy during all 80 steps, not only of the last checkpoint. |
| The last step 80 |loss0.683270335; accuracy1; margin0.019869825 |A separate [dpo_step_000080.json](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/dpo-runs/wiki-trace-aggregator-unit/wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006-wiki-trace-aggregator-unit-20260525031407/checkpoints/dpo_step_000080.json). |
| Final heldout |accuracy1; loss0.675145507; margin0.036361873 |A saved preference assessment, not a free generation. |
| Initialization |fresh_random_policy; reference copied; initial max-delta0 |Not a proof of a pretrained language skill. |
| The total cost of the DPO runner |216295.6448ms; CPU183750ms; peak working set120.175781MiB |Not the time of one optimizer and not all memory of the PC. |

The computation 80×5=400 and the weighted accuracy0.9875 are done by the saved batchSummaries, and not by a new call of the model. [Section22 report](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/runner-reports/wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006-wiki-trace-aggregator-unit-section22.json) honestly leaves the accuracy/loss/margin delta as UNKNOWN and completion_claim_allowed=false. Its main accuracy1 cannot be automatically read as a proven growth 0→1: the external flow summary recorded baseline0, but a separate original subject exam is not confirmed by this field.

**A specification of independence:** each split contains 50 unique triples (prompt,chosen,rejected), but 40 of 50 heldout triples coincide verbatim with TRAIN when only the id field is excluded. This is a comparison of exact strings without normalization and without launching a tokenizer. The other 10 differ textually; the independence of their meaning families is not established. We do not zero the saved success of preference, but 100% here cannot be called 100% generalization to 50 new tasks.

## 2. The exact history of the disappearance of the concrete trace

Git snapshots and the diff of one file `42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs` are checked:

| Snapshot | What ToDpoMetricPair passes |
|---|---|
| `d172291008ae739ef71bc3fb099530acc9d667d3`, 25 May, lines 104–115 |Instruction + `pair.A`; then the original `pair.Chosen` and `pair.Rejected`. |
| `7a59f5d7eb6d083cbd93cb57a819e69d5f51114d`, 2 June, 106–129 |The trace and both sides are kept, but PREFERRED/REJECTED, CHOSEN_IS_CORRECT and the type of error are added; at the same time the order changes through interleave. |
| `777ead8dfc3dfc05bae34d7369e088770355784f`, 9 July, 107–135; the present [112–140](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs:112) |No `pair.A`, `pair.Chosen`, `pair.Rejected`; the texts depend on `RejectedType` and fixed markers. PairId is kept as an ID, but does not replace a meaningful prompt. |

This is not an assumption by the name of a commit: the corresponding bodies of the functions are read. In 5 groups of the May TRAIN there are 10 different rows each with an identical type of error. The present function cannot distinguish the real owners, traces and answer variants inside such a group: it does not read them. For a future study of training this is more essential than the simple number of 500 rows — different original situations may become one model task even before tokenization.

Not all differences can be attributed to the July edit: the correctness markers and the batch permutation appeared earlier. The May saved sides also already have GOOD/BAD and [WRONG:] — that experiment is not a clean control without hints. The historical metric tokenizer also limited the prompt to the first 48 lexical tokens at context192 and used hash IDs; the presence of the full text in the JSON does not prove the visibility of the whole trace to the model. The exact token survival was not measured by this reading.

The archive was added by commit `34268629a2d8c13f42a70004c1189b2e9fd34f01`, which is an ancestor of the current HEAD. The original function coincides with the format of the saved pairs; this is a reconciliation of source/artifact, not an attestation of the really loaded binary.

## 3. Why the manifest with LoRA does not describe the found neural checkpoint

[The published manifest](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/wiki-trace-aggregator-unit/wiki-trace-aggregator-20260525031744/generated_capability_manifest.json) indicates vocab4096/context128/hidden96/layers2/Q4/KV4/LoRA rank2 and `trainingStepCount=50`. But [its policy.bin](C:/Projects/llm_mvp_core/43.LearningLocalWikiData/artifacts/runner-metrics/2026-05-25-wiki-trace-aggregator-z-cross-unit-sequence-signal-correction-batch-006/wiki-trace-aggregator-unit/wiki-trace-aggregator-20260525031744/policy.bin) is read as JSON: kind=`wiki_trace_aggregator_policy_state`, training_result with 50 cases, and not a tensor checkpoint.

This is exactly what [Publisher59–70](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorManifestPublisher.cs:59) does: it serializes the result and the description of the tokenizer fields. [Line 103](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorManifestPublisher.cs:103) fills TrainingStepCount with the number of training rows. SourceDatasetSha256 here hashes result.Cases, and not the original pairs ([130–134](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorManifestPublisher.cs:130)). These three classes of code — Publisher, TrainingRunner, Unit — changed from the archived 342686 to HEAD only by the license header.

The neural `policy_final.bin` and `reference_base.bin` are separately under the DPO checkpoints; the pipeline does not pass them to the Publisher. The historical ProjectWikiDpoMetricRunner@342686, lines 30–45/94–106, creates vocab2048/context192/hidden64/layers1/Q4/KV1 by default; the pipeline sets only 8 epochs and lr.001. The historical DpoTrainer@342686 uses AdamW by `policy.Parameters()` (lines 54/109/209), not a LoRA-only set established here. This is the same type of difference that is analysed in detail for the code trace in [28](28-code-trace-learning-donor.md), but the binary tensors of exactly this WikiTrace launch were not compared in 76.

**Consequence:** the manifest dimensions/LoRA rank/50 steps cannot be carried over as the settings of the successful neural network. The change of the output layer against q/v-LoRA remains a justified hypothesis from 28, and not a proven result of a tensor audit of this additional run.

## 4. What the subject result really outputs

[TrainingRunner49–66](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorTrainingRunner.cs:49) applies `_aggregator.Aggregate` to the heldout. The TrainingRows are checked for size/contract; this function does not train the aggregator on them. [Unit29–60](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorUnit.cs:29) collects the failed units and the remediation from the input traces, sets the stop by conditions and computes the confidence by a formula. This is a useful deterministic function of processing traces; its success is not an update of a neural state.

[Pipeline54–97](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs:54) first gets this result, then separately trains the DPO scorer and only after its gate publishes the `run.Value` of the subject runner. Therefore three facts must be separated: the correctness of the aggregator; the change of the DPO preference; the use of the neural weights by an ordinary recipient. The first and the second have their artifacts, the third is not established here for the found neural checkpoint.

The current reachability requires a separate caveat, found at the independent reconciliation 77 and read by the parent: [ProjectWikiDpoMetricRunner262–268](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs:262) refuses in the absence of a legal teacher admission authority. The regular CreateDpoMetricRunner in the pipeline sets only epochs/lr. Therefore the described order "DPO → publish" is confirmed by the historical run and the present conditional branch at an admitted injected runner; it does not prove the success of a default call today. No bypass of the admission or launch was executed.

This does not confirm the premature stop from 70: WikiTrace has its own 8-epoch ProjectWikiDpoMetricRunner, and not the generated-capability max5/window1. All 80 steps are saved in the found archive. Evidence of an actual early stop by the monitor remains not found in the limited search.

## 5. One future discriminating experiment — not launched

For the domain of processing traces fix a small set with identical types of defect, but different correct owners/orders/stop decisions. Before training close independent groups and remove the exact overlap TRAIN/EXAM. Compare two preparations of **the same pairs**: the saved concrete traces/answers and the present templates by RejectedType. Fix the tokenizer, the initial state, the optimizer, the number of updates, the order of the rows and the computational budget. The correctness markers must be equally controlled, otherwise this is an experiment about two changes at once.

Measure separately the preference on unseen contrasts and the answer of the real neural consumer, if it exists. Leave the deterministic Aggregate unchanged and show its own result separately. A change of an ordinary answer cannot be attributed to DPO if the endpoint keeps reading only the JSON report or computing the Aggregate from the inputs. At the beginning a written check of the checkpoint→consumer link is needed; not a new mandatory wide CI.

This experiment is not implemented and not executed yet. For RP01 its result would be limited to this domain; a check of q/v-LoRA against a trainable output head is another intervention, not part of this comparison.

## The limits of the search

A scoped search of text receipts by the convergence fields in .kiro results/artifacts/docs/plans found plans/source readback and another's one-step route, but not the needed max5/window1 run. Then a search of names without ignore discovered the Wiki archive. The first common output of the dpo_step paths exceeded the buffer; the incomplete list was not used as a full inventory. A repeated narrow search of only generated_capability_manifest in 43/runner-metrics successfully gave 167 files; their metadata are analysed, but these are not 167 independently researched experiments. One indicated run is considered in detail in 76. The binaries were not loaded into the model, not executed and not changed; there are no product changes.

