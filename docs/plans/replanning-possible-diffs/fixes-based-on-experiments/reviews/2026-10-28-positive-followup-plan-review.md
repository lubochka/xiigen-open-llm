# Check of plan 92: the version, the remarks and the limit of acceptance

Date: 28.10.2026. Researcher independent of the author of 91/92: `/root/p08_transfer_audit`, the only worker, Astra ultra. Phase **READ_ONLY_RESEARCH + this Markdown**. Checked were documents 91/92, the addressed places of 85 and the sources/saved inputs relating to their orders. No new tests/builds/training/inference were performed; product, fixtures, raw and the parent's documents were not changed by this worker.

**Conclusion:** two concrete remarks on the original candidate are resolved in the final version of 92 that was read. In the checked area no remaining blocking errors in how the task is set were found. This is the acceptance of a bounded future plan, **not a runtime PASS, not an executed transfer and not permission to launch**. The general P08 stays HOLD on memory grounds.

## Recorded versions

| Document | Version read | Lines / bytes | SHA256 |
|---|---|---:|---|
| [92](../92-positive-transfer-followup-plan-2026-10-28.md) | The original candidate, before two clarifications | 75 / 22688 | `037a6f5bb78272d883b30b247fb731b4442ad9e834a698f4d856dc84de1b6518` |
| [92](../92-positive-transfer-followup-plan-2026-10-28.md) | **The final accepted task statement** | **77 / 23971** | **`3de119f448175a7c78080fb9251faaa8158c231e219d0cca8127e37c46f326bc`** |
| [91](../91-positive-transfer-followup-audit-2026-10-28.md) | Read in full; the hash did not change between readings | 51 / 14543 | `6a4fc7a26fdeb357c83ac1a44424f0ed77db9809e2863de31fee0d36845b91ef` |

The final 92 was read in full after the author confirmed the write. The repeated reading of the corrections is a continuation of **one** independent review, not a second audit or a separate cycle. The conclusion does not extend automatically to the next edition. 85 was read in a targeted way for the dedup of executed stages and the cancellation of the repeated assignment of 8800Sample; a full repeated audit of 85 was not performed.

## Two remarks and their actual closure

1. **Different JSON keys.** The original 92:20 proposed linking the records «by row_id» without distinguishing the files. The real reader [P08SamplerCompositionTests.cs:321–339](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/P08SamplerCompositionTests.cs:321) reads `after.json: rows[].id`, but `arms.json: model_samples[].row_id`. The final 92:20 now names both exact paths and the arm. An error of the future reader is prevented; data and dose are not changed.
2. **The E51 raw files are not in the checkout.** Both May11 JSON files at the historical paths returned `exists=false`. They are available as objects of the local commit `f6032aff81f1f83de7c09cf9b9efe6b058dd12b9`, not as ready test fixtures. The original 92:64 did not define the delivery of these inputs. The final 92:64 assigns two immutable future files, the exact source blob, size/SHA before parsing and BLOCKED_SOURCE without a fetch/latest/BuildEvidence fallback. This is a sufficient addressed route for the inputs; no fixtures were created by this work.

An independent reading through `git show <commit>:<path>` returned exit0 for both raw files. The hashes were computed on the source bytes, including the UTF-8 BOM `EF BB BF`, without converting line endings:

| Source inside commit f6032aff… | Size | SHA256 | Assigned future test fixture |
|---|---:|---|---|
| `experiments-v2/E51A-CODE-CONTEXT-PIPELINE/results/run-2026-05-11-194251.json` | 16657 | `dd423917e21b533fe8d64120041393e25c804429107ef522b485d5f3c901c8d3` | `Tests/Fixtures/ExperimentEvidence/E51/f6032aff81f1f83de7c09cf9b9efe6b058dd12b9/E51A.json` |
| `experiments-v2/E51B-DYNAMIC-FLOW-MINI-E2E/results/run-2026-05-11-194252.json` | 14651 | `73bafb92ca2e2f8aaebea98ca7aee68b60003f023ec794fdd9321cbc967fae87` | `Tests/Fixtures/ExperimentEvidence/E51/f6032aff81f1f83de7c09cf9b9efe6b058dd12b9/E51B.json` |

## What was checked for each item

| Item of 92 | Source/evidence reconciliation | Limit of acceptance |
|---|---|---|
| R30-S1, lines 16–26 | [The current generator Theory:62–117](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/P08SamplerCompositionTests.cs:62) really creates a carrier model and substitutes `savedRow.Logits` into Sampler:93. [Consumer restore:271–300](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/consumer-completion/Program.cs:271) contains a real config/base/LoRA/LoadCheckpoint/RestoreRandomState. All four after prompts have 21 IDs and 256 logits. | Replacement of exactly four existing cases: **4Generate/4prefill/4Sample,0decode/Backward/updates**. The native Sampler gets actual callback logits; saved logits are only the oracle. The tolerance is fixed in advance. No repeat of the eight old A/B consumers, no new SFT and no constructor-only proof. |
| R30-C1, lines 30–38 | [Learned Fact:300–443](C:/Projects/llm_mvp_core/Tests/CacheAwareForwardTests.cs:300) already restores P0901 S1; reads gold-oracle/arms-logits:387–405; performs ordinary:408 and empty-cache:413 for each of the four rows. [AssertLogitWindowClose:550–576](C:/Projects/llm_mvp_core/Tests/CacheAwareForwardTests.cs:550) uses abs2e−5. | Three windows 7/7/7, offsets0/7/14 and a separate empty cache per row add 12Forward. **4ordinary+4empty+12chunked=20Forward**,0Sample/Generate/Backward/updates. The old 21504=4×21×256 comparisons are kept. A second ordinary baseline is not needed; P0801 does not replace the provenance of P0901 even with equal bytes. |
| R30-S0, lines 42–44 | [UniformToken:252–262](C:/Projects/llm_mvp_core/Tests/TextGeneratorSeededSamplingTests.cs:252) really uses `randomValue <= accumulatedProbability`. For uniform4 the correct half-open intervals have ids `floor(4r)` at 0≤r<1. | The pure-oracle Theory calls only the helper: **0Forward/0Sample/0updates**. The exact boundaries 0/.25/.5/.75 and the neighbouring representable values are the distinguishing control. The full generator suite is not hidden in this budget. |
| R30-R1, lines 48–52 | [Consumer:304–309](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/consumer-completion/Program.cs:304) reads/imports optimizer404; after the work the export/check gives 404; the receipt keeps `parent_lineage.optimizer_step_after=404` and `optimizer_step_after_completion=404`. `_updates` is not incremented, and `calls.backward_calls` is literal0:509–510. [The old correction](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/consumer-completion-0001/evidence-boundary-correction.md:140) already explains the difference. | `optimizer_step_delta=0` from 404→404 is admissible as an observed delta, not as a count of every optimizer ever called. Backward stays structural/unknown without an invented observer. Pure projection/readback do not require a new host run. The zero dose is a check of the existing receipt, not a new programme without training. |
| R30-E1, lines 58–68 | Matched with [the previous source packet](2026-10-28-positive-candidate-delta-source-audit.md), including both E51 WriteEvidence surfaces and the generic ResultWriter/Runner. The new fixture hashes above match 92:64. | The E51-specific projection keeps the observed qualities, null+reason for synthetic values; the generic legacy export explicitly refuses `E51_QUALIFICATION_REQUIRED` before PASSED/NextAction/progress/ladder. `Core/ResultTypes.cs` and unrelated IDs do not change. The pure Evidence overload and the internal ready-result seam exclude Dispatch/BuildEvidence/Train from the addressed test class. **0Train/0model calls/0updates**; the present DynamicFlowE51Tests with live BuildEvidence are not part of this budget. |

For R30-R1 the preserved distinction of names matters: `optimizer_step_before=400` in parent_lineage refers to the original training, while serving BEFORE is **parent `optimizer_step_after=404`**. Plan 92:50 correctly requires 404→404 and the source of each value; a future reader must not compute 404−400 as the dose of the serving check. This is a clarification of the use of an existing record, not a new open defect of the plan.

## State inputs and admission

The existence of both actual BPE snapshots, the donor generation.json, P0901 gold-oracle.json/arms-logits.json, `Tests/LlmFromScratch.Tests.csproj` and `Tests/ExperimentFixes/P08SamplerCompositionReference.cs` was checked. For P0801 and P0901 the SHA of the three S1 files was recalculated separately; in all six checks the digest matched its **own** `metrics.json.learning.saved_state`:

| File | Size of each file | SHA256 |
|---|---:|---|
| S1.weights.bin | 320620 | `d4817625ffcd3d5cb5939d2793731881393dd814050f0d9fff6f0585647b1e78` |
| S1.optimizer.bin | 7384 | `7b35c9cf47f601f76d98e6cb8e4fc34a870ef35a5fd1ccc84c2e321f7d458aff` |
| S1.rng.json | 740 | `fd5ebc3cc4be30392246ed07eed86c10dd97b1320a3e3ddf6a8e555c228d206e` |

This is a check of bytes and provenance, not a call of LoadCheckpoint, not inference and not proof of the runtime compatibility of the future test. The recipe of both parent attempts contains T1,T2,T1,T2 and 400→404; the future checks are their continuation, not a new PRIMARY with zero training. A new stage with a missing/corrupt state must stop with BLOCKED_STATE, not train a replacement.

In 91:7 and 92:10 **HOLD P08** is correctly held: `(25872−10120)/10120·100 =155.6521739%` allocations on T2/E1/E2. This is not a CPU-only deterioration; the criterion of general admission is not met. The separate indicator 25936 for T1 and the mean paired difference 15803.2 do not replace each other. It is stated that the 8800Sample were already measured in 203ba60; there is no new repeat. In this check the whole resource statistics and the measuring host were not re-audited; what is confirmed is the consistency of the task statement/arithmetic and the preservation of the limitation, not a new performance measurement.

91 explicitly distinguishes the saved logs of someone else's execution from a new run by the auditor. 92:74 separates the 56owner docs/62ID from 62 code audits and does not add FIX-IDs. Matrix 93 and all 56 owner blocks were **not checked by this review**; a reference to them does not extend its scope. The full test corpus, other cards, native algorithms and the other branches were not audited again.

## The final limit of acceptance

The final version of 92 with SHA **`3de119f448175a7c78080fb9251faaa8158c231e219d0cca8127e37c46f326bc`** is agreed as a bounded order: the exact target methods, state, budget, writer routes and addressed test filters are set; the two obstacles found reader/input are removed. No new confirmed errors in how the task is set remain in this area. Any further change of source/dose requires a check of the actual diff and expense; this document does not promise a future green runtime and does not lift P08 HOLD.

Only this Markdown was changed. There are no product changes or runtime PASS in this work. After the write, the final 91/92 and this review were read: 37 local Markdown links, missing files 0. This is a check of path resolution, not a repeated source audit of each link. SHA92 stayed as given above.
