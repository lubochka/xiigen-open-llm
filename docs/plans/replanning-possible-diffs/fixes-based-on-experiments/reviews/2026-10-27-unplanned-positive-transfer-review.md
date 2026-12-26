# Reconciliation of old positive results with the owners of the transfer

27 October 2026. Researcher: `/root/knn_repair_followup`. Mode: **READ_ONLY_RESEARCH + this Markdown**. Initial HEAD that was read: `797dfb5702c6d67f025164630352bf311e0b8e78`; later read-only HEAD: `7e50b52283c822ec4afa5b4150989b8542e8dcfd`. The repository changes in parallel; this is a slice of the files of the working tree that were read, not an attestation of a clean checkout or of all changes between these SHAs.

**In the old list that was looked through, no new positive transfer was found that at the same time lacks an owner plan and is not blocked by an established admission limit.** This review assigns no new FIX-IDs or owner documents. This is a conclusion about the coverage of the list by plans, not proof of implementation or of completed product integration, and not a repeated check of all historical runtimes.

The open limitations are kept:

- **OPT01/FIX-OSR and BWS01/FIX-BWS must not be automatically promoted as admissible small improvements.** Both keep an allocations gain, but the median process peak grew by more than 5%. The numbers and the uncertainty are given below. An explicit HOLD mark for the general transfer is needed under the current criteria 69; no new experiment is assigned by this.
- **HCL and SVD have owners for the repair of the experimental modules, but no proven production receiver.** This is an already recorded gap of the product plan, not a new mechanism discovered here. SVD additionally doubles the retained embeddings.
- **The late collision comparisons do not become a common training policy because of a positive separate metric.** The withdrawn conclusions 134–138 and the opposing deteriorations 144 remain limitations of the existing 59/63.
- P06/P07 and the latest changes of their primary sources are studied by the parent `/root`; this review takes into account that the rows exist, but does not issue an independent verdict on their content.

## 1. What exactly was counted and matched

The source of the list: [execution index](../../experimets/cards/00-execution-index.md), [required-changes](../../required-changes.md), the current [registry 01](../01-registry.md), [map 62](../62-successful-experiment-plan-coverage.md), [criteria 69](../69-transfer-admission-and-priority-2026-10-27.md), addressed owners and the additions 57/59/63/68/74/76/79/80/81.

| Checked set | Observed count | Meaning and limitation |
|---|---:|---|
| Index rows with the substring `RESULT_RECORDED` | 158 | Includes `RESULT_RECORDED_PARTIAL`; the presence of a result does not mean SUCCESS |
| Unique first reference IDs of these rows | 157 | TTQ02 appears twice: Q001 and a historical row without a number |
| Rows with a numeric first column among these 158 | 143 | These are 1–144 except 132; the absence of 132 here does not mean that its result is absent |
| Non-numeric RESULT rows | 15 | Q001–Q008 and 7 historical rows; 14 unique IDs |
| Numeric entries of map 62 | 143 | The full set 1–143; 132/DQ01 is explicitly analysed in 62:172 |
| Second-level headings of required-changes | 147 | This is the structure of the document, not the number of successful experiments, independent checks or runs |
| Stable ID rows of registry 01 | 62 | 60 old numeric rows + FIX-KDP and E2E-KDR |
| Unique owner paths of these 62 rows | 56 | All 56 target files exist; the existence of a file by itself does not prove the sufficiency of the plan |

Distribution of the 143 numeric RESULT rows: 1–131 and 133–143 are already in map 62; 144 is separately assigned in 63§8 and 69: 47.132/DQ01 is not lost: the acquired states are linked to the single FIX-SEP62 and its qualification; no new owner or second training is needed for it.

The non-numeric entries were reconciled by meaning, not only by the absence of a number:

| Entries | Already existing assignment / exception |
|---|---|
| TTQ01/SC02 | External 41, FIX-SC; map 62:71. Terminal qualification is not confirmed |
| TTQ02, including the repeat Q001 | FIX-SEP62,68/U7 and the later repairs; acquisition of T1 does not mean successful terminal qualification |
| FTR01 | FIX-LFT/55, its own late qualified ground; do not inherit the qualification of the early LF03 |
| PNL0407 |04:17,459 and a separate future Q126. Reading saved states with 0correct does not prove the absence of former updates and does not qualify the early resource A/B |
| WM02 | FIX-WT/14; map 62:42: 5/8 for both; false selections grow: no safe common margin policy was found |
| KDP01/KDR01 | Two existing IDs with owner74; their open source/oracle/restore contracts are already in 77/79/80; do not create a repeated plan |
| P01–P05 | Repairs 68/76/77/79/80; the results do not mean an admitted new common default |
| P06/P07 | Rows Q007/Q008 are taken into account; an independent primary audit of this part is outside the scope of this worker |

Nine owners from the neighbouring directory `fixes-based-on-experimentsperiments` are current references of the registry. They must not be thrown out as «an archive with a typo» with the corresponding mechanisms then declared unplanned.

## 2. Primary check of the most likely omissions

The following conclusions rest on a targeted reading of raw/report/source and of the current owner. The other rows of the list were matched at the level of the registry, the coverage map, required-changes and the existing reports; not all 157 unique IDs were attested again at the level of primary files.

### PA01: acceptance of the trained parent is already part of FIX-MC

Primary sources: [PA01 report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/report.md), [A raw](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/A/arm-result.json), [B raw](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/B/arm-result.json), [handoff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/accepted-parent-handoff.json), [host source](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/host/Program.cs).

Raw confirms the choice ordinal1→2 and optimizer start0→1000; after two local updates the steps are 2/1002. TRAIN response NLL before the continuation 6.689561930734801→4.766696420187372, correct response tokens0/40→3/40. The full TRAIN answers stay 0/2 before and after; EXAM correctness is not improved. Consequently this is a useful discovery/adoption delta of the saved state, not a proven acquisition of the full answer in two new lessons.

Source Program:115–118 creates identical baseline/candidate; 138–141 checks discovery before acceptance; 190–197 publishes the candidate only in B and calls the common `PrepareStartLatest`; 200–223 saves the handoff before the continuation; 226–239 performs exactly two SFT updates. The handoff contains `FROZEN_BEFORE_PARENT_CONTINUATION`, ordinal2, optimizer1000, localUpdates0. The historical 1000updates are not a new cost of this check and do not permit a repeat of the producer.

**The existing owner [21§8](../21-sft-optimizer-continuity.md):177–188 already assigns the required transfer**: native latest discovery before publication/after recovery, ordinal separately from the optimizer step, a repeated selector without update, refusal of a corrupt latest. Everything is added to the existing `ServerOwnedSftRoute_PublishesAndColdResumesWithoutRetraining` on the already created accepted states. The additional budget of this addition: 0Train/Forward/Backward/Generate, 0test processes. Therefore a separate importer, publisher, fixture, PA1000 or a new ID would duplicate the plan here. Native product qualification does not follow from the private H16 host.

### BWS01: a small allocation gain is covered; the peak regression rules out general admission

Primary sources: [verdict](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BWS01/results-01/verdict.json), [bridge](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BWS01/Bws01Bridge.cs); owner [60](../60-backward-softmax-scratch.md).

The verdict has six saved runs A/B/B/A/B/A, 10updates each. The start/final hash fields, losses and correctness coincide; the learned start66correct tokens over two rows is kept. Bridge:191–194 creates the project-LoRA trainer, 198–225 measures the window, 209 calls the real `StepVector`; this is not only an empty scratch microbenchmark. This check reads the saved data and code and does not repeat the 60updates.

Median allocated/update1,879,189,192.8→1,879,024,291.2B, a gain of 164,901.6B or 0.0087751463%. But the process peak median is **1,378,791,424→1,598,201,856B, +15.9132432%**. The overlap of the ranges and the noisy process-wide peak do not allow the whole growth to be attributed to the scratch change; at the same time they do not prove a safe ≤5% profile. The CPU exception does not extend to RAM. The conservative decision under 69 is HOLD of the general transfer, keeping the positive allocation axis.

Owner60:27 already explicitly shows both medians and the deterioration. 60:35–39 limits the code to one local scratch per backward without cache/ArrayPool, 60:47 assigns the unchanged BWS train fixture, 60:53–63 native contract/learning tests; 60:77–89 sets the budget, receipts and reuse of the result in E2E20 without new training. This is the existing full plan of the selected mechanism, which needs to apply the current admission limit; there is no new owner.

### OPT01: the resource result also does not mean automatic admission

Primary sources: [verdict](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OPT01/results-01/verdict.json), [bridge](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OPT01/Opt01Bridge.cs); owner [58](../58-optimizer-step-metadata-read.md).

The saved median allocated/update1,879,191,334.4→1,878,804,284.8B: −387,049.6B, −0.0205966041%. The verdict notes identical learning states in all runs and a qualified start. source:258 names the measured native path `ReadOptimizerStepForRandomState → AdamW.ReadPortableMetadata`; a general conclusion about the speed of the whole training does not follow from this.

From the saved `runs[].peak_working_set` the median was recalculated separately: **1,280,729,088→1,362,112,512B, +6.3544605%**. This is above 5%; the ranges overlap, a causal attribution of the peak is not established. Owner58:28 already warns about the higher maximum of B and the absence of a proven peak gain, but an explicit median limit is useful for admission69. Do not include OPT01 in the new admitted queue only for a small reduction of allocations.

Owner58 already assigns the native metadata read, the qualified fixture, tests, the immutability of optimizer/RNG and the final state. 58:117–129 limits the main A/B20updates/80training to Forward/40Backward/16diagnostic Forward and does not pass off the existing planned runner as ready. No new owner, repeat of the early E-OPT or separate microbenchmark is needed. The HOLD clarification does not permit the launch of these future 20updates.

### HCL01: the subject success of the reader has an owner; the production link stays open

Primary sources: [verdict](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/verdict.json), [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/report.md), [Program](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HCL01/Program.cs); owner [53](../53-hierarchical-local-history.md).

Kept are canonical correctness10/16→16/16 and semantic invariance under a permutation of local ID4/16→16/16. The latter is **consistency of the predictions under renumbering**, not accuracy4/16: in A the accuracy canonical/permuted is 10/16 for both; the wrong directions of transitions change. Source:344–353 remembers the last observed local state of each cluster; 385–404 compares the wrong `curLocal` with the history of exactly the predicted cluster. The recipient of the trained tables is this reader. Raw contains 24native Train/208native Predict and 128exam queries; an absence of target history did not occur.

Owner53:11 and 184–190 already limit the assignment of E05: the existing chain `ExperimentRunner → ExperimentsDispatcher.RunE05 → E05HierarchicalPrediction.Run`, a separate fixture7events/152tokens/16queries, semantic permutation, Observe/Predict/Reset and native tests. 53:3–5 takes into account the published repairs and keeps the open historical panel. A production prompt→domain consumer is not established. This open item is already explicitly recorded by map 62:185; a general mention of E2E20 does not close it. A new product route without found calling code and a separate ground would now be an invented integration.

SVD was not checked again here at raw/source: map 62:80,186 and the external owner53 already keep the directed-target success 2/5→5/5, the doubling of retained embeddings 120000→240000B and the limit E10. This is a known PARTIAL/HOLD product candidate, not a new undocumented capability.

## 3. The remaining groups of old results

| Group | Existing owner | Why no new transfer is added |
|---|---|---|
| Early N62-R1/R2, E-OPT, LF03 |54/58/60/61/55 and the qualified late FBQ/OPT/BWS/LFG/FTR | Early resource observations do not get an acquired-task proof from 0→0 or a PNL readout; the late grounds already have plans |
| BPE copy/weighted chunks, Wiki once/keys, AST, KNN/HNSW/PQ/identity |12/31/33/32/38/24/26/29/35/49/50/51/52 | The owner references are present; the subject limitations and resource trade-offs are kept. Not all raw files of this group were read again |
| E25/E09/E22 and P125/P25 |34/37/27/19 | Exact sets and training coverage are already assigned; the growth of readout cost, the synthetic scope and the remaining wrong admissions are not hidden |
| Collision1–143, including the paired/discrete readout |17/59/62/63 | Common schedules are not admitted on the basis of one endpoint; 133 is a correction of the reader, 141 the consistency of the paired effect, 142/143 the limits of contrast and retention |
| CDG68/144 |63§8 and 69:47 | Sign14/21→20/21 is useful, but Magnitude mean gold rank42.137931→54.620690 deteriorates by 29.62%; both arms 290updates. The common dose scheduler is HOLD |
| KDP/KDR diagnostics and restore |74/77/79/80 | Already existing corrections and open contracts, examined in a separate [source review](2026-10-27-knn-repairs-followup-source-review.md); not a new owner |

This is a table of assignments and limitations, not 157 independent studies, not 62 runtime checks and not evidence of full readiness of all 56 owners.

## 4. The result and the limit of the continuation

For the parent's planning: **0 new owner plans from this old slice**. Keep the 62 stable IDs; do not create duplicates of MC/OSR/BWS/HCL. In the admission addition, both raw peak medians of OPT/BWS and HOLD may be pinned in a targeted way; this is a change of a document, not a runtime permission. HCL/SVD stay known open product boundaries, not a closed end-to-end transfer. The new results of P06/P07 must get their own primary check by the parent.

Performed were the reading of sources, the parsing of saved JSON, arithmetic and the writing of this Markdown. No builds/tests/training/inference were run, no fixtures/hosts were created, no product/runner/data/weights, registry or owners were changed. The hash custody of all old binaries, the compatibility of the 56 owner plans with each current source change and all historical run logs were not checked here.

The target sections of AGENTS/CLAUDE and of the skills for architecture, planning, review, readability and prompt-authoring were read; a full reload of the giant instructions is not claimed. Context-mode was used for the initial compact study; the later targeted read-only reads and counts were done directly on the files. This worker created no additional agents. This is one research packet `/root/knn_repair_followup`, not several independent reviews.

## 5. Later addressed review82/83 and the owner additions

After the main packet was written, the parent added [82](../82-positive-transfer-delta-audit-2026-10-27.md) and [83](../83-learned-bpe-boundary-transfer-addendum.md). On a separate order, their texts, the new lead-in notes 20/22/28/58/60/62/74, the corresponding sections of native carrier/tokenizer/score and the existing tests were read. HEAD during reading: `7e50b52283c822ec4afa5b4150989b8542e8dcfd`. The new documents are in the working tree; the match of HEAD does not mean that they are part of this commit. The sources of P06 and the full set of the other owner requirements were not checked again in this narrow follow-up.

**No concrete error was found in the assigned scope.** This is a static review of the plan, not an executed fixture, not a test PASS and not runtime qualification.

| Checked item | Primary support | Conclusion |
|---|---|---|
| Causal target shift | `11.DPO/DpoTrainer.cs:1116–1148`: mask and IDs are taken at `i+1`, logit row — `i`; `Tests/DpoExactPairMaterialTests.cs:173–202,456–457` |83:43 correctly sets `(j−1, IDs[j])`. ASCII `[97,98]` has `(row0,98)`; RU `[208,176,208,177]` with the mask `[0,0,1,1]` gives `(row1,208),(row2,177)` |
| Independent Score oracle V257 | The same native `ComputeTargetLogProbs`, called by the existing `Score(...,sum:true)` through reflection | For each evaluated row with one logit1 and 256logits0, `1−log(exp(1)+256)` is expected; the sum for n targets is formula 83:44. This is a computation on a given tensor, without model Forward/Generate; not accuracy and not end-to-end DPO parity |
| Learned merge and byte-gold | The saved `P0701/results/attempt-0001/gold-oracle.json` and `tokenizer-trained-state.json`; `BpeTokenizer.cs:42–79,125–143,556–575` | In the saved state merge97,98→256; Train sets the byte vocab and merges. The canonical Base64 Vocab stores the actual bytes. The length error through per-token Decode is confirmed by the static chain `P0701/Program.cs:585–606 → BpeTokenizer.Decode`; the new RU/HE cases stay NOT_RUN |
| The native guard already exists | `DpoExactPairMaterial.cs:30–46,64–90,120–146,166–181` | The private carrier encodes the three segments separately, requires non-empty response lengths and a round-trip; Validate compares the exact IDs and masks. 82 does not assign a false new runtime guard and does not change the framing |
| Existing learned segmentation test | `Tests/DpoExactPairMaterialTests.cs:49–58` | The test already performs a real BPE Train and compares joint/segmented IDs. 83 strengthens the link to the independent byte/target oracle and does not claim that such native coverage did not exist at all |
|35Encode and 8materializations | Test `Batch`:395–398 calls the native CreateBatch directly; CreateBatch:72–74 makes exactly 3Encode through EncodeSegment:142 |3before +4×3native +4×2joint +4×3native after Load =35. Train itself does not call the public Encode. The internal Save/Load capture and the external restore are counted separately; the companion tests/baseline are explicitly not passed off as zero cost |
| One owner and different framing | The new lead-in notes 22/28/62 and 83:17,58–60 | The receipt belongs to FIX-PD; FIX-TS/FIX-SEP reuse it. Joint-LF SFT is not replaced by segmented DPO; BPE is not imposed on the KNN-only profile. Product/route learning is not qualified by this |
| Explicit resource HOLD |58:3,30;60:3;82:53 | The parent made the requested clarification: OPT01+6.35446%peak and BWS01+15.91324%peak, keeping the allocation gain, the uncertainty of causality and the prohibition of an automatic general transfer. The need for an explicit mark named in §1–4 is now fulfilled in the documents |

The cost of 35Encode applies only to the new linked fixture for one future run and assumes reuse of the already obtained IDs for assertions. It does not permit adding repeated Encode calls for convenience, new model calls or retraining of the source. The material before and after restore may be checked by repeated assertions without a new Train. Baseline/companion tests keep a separate actual count, as 83:72 explicitly requires.

The RU/HE bytes in 83 are protective literal cases on the same ASCII BPE table trained once. Their correctness by construction is not presented as a measured gain of the RU/HE domain, translation, model or router. That this new coverage belongs to existing IDs does not extend the admissibility of the old resource transfers PD/TS and does not lift other conditions of 69.

In this follow-up only this review was changed. Builds/tests/train/inference, the native tokenizer fixture and the Score runtime were **not executed**. The agreement of the written future contract with the source that was read is confirmed; the implementation of the helper, the numerical error of the actual execution and the passing of the tests remain unverified.
