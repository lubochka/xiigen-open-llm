# A repeated audit of the execution of the transfers: what is corrected and what the checks still miss

Date: **27 October 2026**. The checked slice: `455398b082ddd1a88e6eb6ffe1daba56ea289611`. The 26 commit names of the list that was sent and the additional last commit KR `455398b082d` were checked. The area: the 17 transfers of [audit 64](64-transfer-execution-audit-2026-10-27.md), the repairs R1–R4 and their real consumers. This is a reading of the source files, the Git diff, the cards and the saved evidence; **builds, tests, mutations, inference and training were not launched in this audit**. The product files were not corrected.

**The main result:** the former defects of KS/KHE, the boundaries of ATS and the training core of SVD are corrected in the source files. However, four concrete defects of proof remain in R4: a random model is called a restored trained model; the RNG is compared through an incomplete `ToString()`; the final text of the plan is replaced by a check of the identifier; the relative cost of BW is used as protection of another factor, BPE. These are not four proven breakages of product algorithms. These are four cases when a green check or the entry "closed" does not confirm the required behaviour.

The next work is [plan 68](68-transfer-repair-followup-plan-2026-10-27.md), first the training state and the RNG. The positive effects already obtained in the original experiments are kept. This audit creates no new training results.

**Additionally, on Luba's next message:** the new `846144464a856cd3f118bcfc0165c8117b06c167` / TTQ02 was checked (§5 below). Its result was read, not reproduced. This is a new experimental commit and not one more production transfer. The new rule that training is mandatory for diagnostics is applied in the live contracts/index/passports of the experimets catalogue.

## 1. New findings

### FU-01 · P1 · The common training qualification is replaced by another experiment with 0/4 → 0/4

Source: [RestoredStateLearningQualificationTests.cs](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/RestoredStateLearningQualificationTests.cs:32), lines 32–75,116–133,136–215; the claim of closing is in [66](66-r4-row-evidence-2026-10-27.md), the section "CS, RRD, MB — the training qualification with a restored state", source lines 589–648.

`SavedState()` generates the random numbers anew with seed4242, and `Restored()` carries the flat array over into a fresh model. The configuration V64/H16/L2 is without LoRA; the optimizer is new, step0→4. Neither the saved trained checkpoint nor the accumulated moments nor the RNG of the original experiment are loaded. The contract of the owner [41-neural, H64](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md#h64-rd-at-mb-rpe-silu-cs-ac) requires V256/H64/L1, LoRA q/v rank4, the restored moments step400→404 and the RNG of its own family.

The gold of the last tokens of the four Lessons: `[34,35,36,37]`. The pinned before is `[42,37,43,46]`, the after is `[22,22,22,22]`. An element-by-element comparison gives **0/4→0/4**. This is an arithmetic conclusion from the constants of the test and not our run. A move of a wrong answer does not replace an acquired skill. The tests are useful as a separate numerical regression and as repeatability, but they do not close the transfer of CS/RRD/MB onto an already trained state.

Additional gaps of the same proof:

- `Assert.NotEqual(fresh.ToBytes(), run.Optimizer)` can distinguish only step0 and step4. It does not prove the presence and the correctness of the arrays of moments.
- The full final parameters and the optimizer bytes are compared between two identical launches of the current implementation. This is B/B repeatability and not an independent A/B reference.
- Logits/losses before the last update do not define the whole state after it. A logical counterexample: change only the embedding of the unused token 63 after the fourth update; neither the Lessons nor the later queries use it, the embedding and the lm_head are separate. A repeatable corruption does not violate the B/B comparison. The counterexample **was not executed**.
- The equality of the optimizer bytes does not prove the RNG: a stream can change its cursor without an influence on the weights already computed.

**The correction:** restore the assigned S0, keep the useful synthetic checks under an honest purpose, qualify the factor separately on the former corpus and on the full typed state. In document 66 withdraw the closing of this axis; do not raise the LR, do not change the gold and do not launch a new bootstrap for the sake of a nonzero result.

### FU-02 · P1 · LC does not compare the internal state of the RNG

Source: [DpoReferenceScoreCacheTests.cs:209](C:/Projects/llm_mvp_core/Tests/DpoReferenceScoreCacheTests.cs:209), [LlmModelRandomState.cs:29](C:/Projects/llm_mvp_core/03.TransformerModel/Randomness/LlmModelRandomState.cs:29).

After two DPO steps the test compares `CaptureRandomState(...).ToString()`. The snapshot is a record with the field `Entries: IReadOnlyList<LlmModelRandomStateEntry>` without a deep serialization of its own. The string representation of the list does not enumerate the `ConsumedCursor`/seeds of every element. Therefore equal outer fields and an equal type of the list do not mean equal states of the streams. In addition, Dropout=0 does not exercise the consumption of random numbers.

The correct parts of the repair are kept: the policy parameters, the invariance of the reference, the optimizer bytes and step2 are compared. But the entry of 66 about a full RNG parity is premature. A counterexample for the future test: copy the snapshot and change only one `ConsumedCursor`, keeping the topology, the step and the other fields. A deep comparator must refuse; the present `ToString()` does not represent this change. We did not change the snapshot and did not launch the test.

**The correction:** compare the typed header and all entries by a stable key, including the number/uniqueness of the keys, the seeds and the cursor; check a deleted/superfluous entry and a change of one field separately. Do not switch on dropout and do not add DPO steps automatically: this is a separate change of the profile, while the comparator can be checked without training.

### FU-03 · P2 · IM: the identifier of the route is taken for the learned body of the answer

Source: [OrchestrationPlanTests.cs:266](C:/Projects/llm_mvp_core/Tests/OrchestrationPlanTests.cs:266), [TrainedRouteComposerUnit.cs:19](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs:19), [SerializeChosen:84](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs:84), [OrchestrationPlanMachine.cs:104](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:104).

The new `Mode1Grounding_AfterRestore_DeliversTheBodyOfTheGroundedRoute` requires FLOW-33 and the absence of foreign FlowRefs in `result.Value.PlanText`. The Composer itself prints `flow_ref` from the grounding, independently of the learned body. The `chosen.PlanText` proper is added separately in `SerializeChosen`.

If only `chosen.PlanText` is removed while the identifiers and the title are kept, all the listed assertions of the new Fact can still be satisfied. The test does not distinguish an empty body from the correct one, and it also does not detect an outdated body with the same FlowRef. This is a counterexample from the structure of the program, **not an executed mutation and not a claim that the current composer already loses the body**. The direct reader tests with the exact ShortPlanText/LongPlanText keep their value but do not check the final formatting after the restore.

**The correction:** on the donor already assigned compare the independent full bodies 10-a/00-b and title/route/metadata after Generate and after the real orchestrator consumer. No new training is needed. [Card 48](48-learned-route-body-identity.md) already forbade checking the title alone; now a concrete wrong implementation is defined that the oracle must reject.

### FU-04 · P2 · BPE: the relative price of the BW repeats does not protect against a superfluous no-match copy

Source: [BpeWeightedChunkTests.cs:222](C:/Projects/llm_mvp_core/Tests/BpeWeightedChunkTests.cs:222), [BpeTokenizer.cs:618](C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:618), [BpeNoMatchCopyTests.cs](C:/Projects/llm_mvp_core/Tests/BpeNoMatchCopyTests.cs).

The resource test compares a real Train on a 1×/8× text and requires `eight < once*1.5`. This is the protection of BW, the training on weighted representatives. The semantic BPE tests pin the old-state hashes and the IDs, but they do not require that the reference to the no-match list be preserved and do not measure the price of its copy separately.

The mathematical reason for the insensitivity: let R≥S>0 be the prices of 8× and 1× after the grouping, and let returning `new List<int>(ids)` instead of `ids` add the same Δ≥0 on the same representatives. Then `(R+Δ)/(S+Δ) ≤ R/S`: the defect makes the relative condition **easier** and not harder. The ordered vocabulary/merges/IDs are preserved at the same time. The equality of the added amounts refers to the same unique fragments and to the merge order of this corpus; this is not a statement about the absolute price of any corpus. The mutation was not launched.

**The correction:** keep the BW ratio as a separate check; for FIX-BPE add a no-match identity + match control and a paired measurement of the native Train with one changed factor and the same BW in both arms. Do not declare BPE closed on the ground of BW. The old positive observation of BPE itself is not refuted.

## 2. The current state of all 17 transfers

"The protection is visible" below means a reading of the concrete code/test. This is not a new successful launch. The historical counts of passed and mutation-fail from 66 are evidence of the author of the repair, unless there is a separate inspectable raw artifact.

| Transfer / current owner | What is now visible in the code | What still must not be declared closed |
|---|---|---|
| KS / [35](35-method-knn-target-scope.md) | After a refusal the memory and the answers are checked at once; there is no masking repair-Train; there are facade queries | A transfer of the narrow opt-in k=1 to the default k=5 without a ground of its own |
| KHE / [26](26-method-knn-training-admission.md) | The second admissible set, Guard, differs from Loop; a no-op of the repeated Train becomes visible | A universal generalization from the one class of the second set |
| ATS / [45](45-attention-transpose-strides.md) | R2 limits the direct formula to rank4/swap1↔2, keeping the generic fallback | Its own H64/LoRA restored qualification and the resource axis according to the owner |
| SVD / [57](57-native-transfer-contract-gaps.md) | R3 joins FitFixedTraining with the real Run and pins the directed readout | Do not extend the narrow corpus to a proof of the overall quality/readiness of the prompt routing |
| LC / [13](13-dpo-reference-cache.md) | Policy/reference/optimizer and the step are checked substantially more fully | FU-02; typed RNG; the other lifecycle items of the former owner do not disappear |
| CS / [57](57-native-transfer-contract-gaps.md) | The causal consumer and WithPast are protected; the old hypothesis about the insensitivity of the consumer is withdrawn on the basis of the repair evidence | FU-01; learned S0 and an A/B of the full state |
| RRD / [44](44-rms-row-reduce.md) | The Scalar/axis and consumer checks are supplemented with sensitive cases | FU-01; the restored RD01 and not a new random H16 |
| MB / [57](57-native-transfer-contract-gaps.md) | The Backward/consumer checks keep their usefulness | FU-01; the restored MB01 and the full state |
| BPE / [12](12-bpe-no-match-copy.md) | Independent old canonical hashes/IDs instead of repeatability alone | FU-04: the no-match resource axis |
| BW / [31](31-bpe-weighted-chunks.md) | The old hashes, the weights/order and the relative allocation bound | Separate its own effect from BPE; do not derive the native timing from the ratio of allocations |
| AST / [38](38-structural-knn-sibling-cache.md) | Multi-file facade memory, narrow/wide allocations, a 16-query gold panel | The direct predictor panel is not the whole user prompt→domain E2E |
| HNQ / [50](50-hnsw-training-query-norm.md) | 8 real lessons: the old 4 are preserved, the new 4 are learned; the owner cases of the norms | 56→14 is a calculation of the number of operations and not a CPU measurement; do not hide the allocations +56 B |
| PQ / [51](51-pos-query-bigram-reuse.md) | The Exact128/32 panel, 11/32→28/32, the order of the memory and the allocation check of the real reader | Do not ascribe an additional growth of accuracy to the resource; the other E2E limits of the owner |
| WC / [33](33-wiki-training-feature-reuse.md) | The Cold/trained hashes, the snapshot restore, the public warning of the gate | The training before/after readout behind the gate; the public50/50 runner must not be replaced by a repetition of 8/4 |
| KR / [49](49-router-learned-key-normalization.md) | The real writer, the whole TrainableRoutingFlow; the pinned bytes/SHA/provenance; the guard cases | The author's messages about broad-suite failures are not our run; bind the raw receipts |
| IM / [48](48-learned-route-body-identity.md) | After-restore mode/FlowRef and the absence of foreign IDs | FU-03: the full body/title and the state of the real recipient |
| HCL / [53](53-hierarchical-local-history.md) | The real E05 Run is pinned with accuracy0.8693467, it is separated from the baseline | The historical panel of 7 events/152 tokens/16 queries stays open, as 66 also states |

Separately: KR `RouterLearnedKeyReadingTests.Decide` already calls the real `TrainableRoutingFlow`; the former suspicion of a manual imitation of the guard does not apply to the current code. Do not create a new defect out of it.

## 3. The link with the commits that were sent

All 26 names of the attachment are matched with Git commits. Three refer to neighbouring documentary/experimental work and are not a new production transfer. The grouping below does not mean 26 independent audits.

| Area | The commits of the attachment |
|---|---|
| R1 KS/KHE | `71ca436a236e` |
| R2 ATS; R3 SVD | `4a7839d4c0bd`, `f9694321424a` |
| LC, CS, RRD/MB | `dc8eb29bd3a8`, `f04ba4dfe895`, `850b767904b6` |
| The common qualification; status reconciliation | `76c3b027280c`, `d847a109cc51`, `9f4e1bd2df2a` |
| BPE/BW | `9faff7c8947a`, `69d8ad11e25d` |
| AST | `ae9bd860b982`, `70f01980bacd`, `49a380c05604`, `b4fb340fb5cf` |
| HNQ | `10da6c84bd1f`, `17fd1446360b` |
| PQ | `bebc44f5d920`, `c913304a9647` |
| WC, KR, IM, HCL | `fe8ba12f3563`, `52d654fff811`, `5c4c55b18093`, `261bf0022387` |
| Neighbouring work, without a new production transfer in this audit | `48c324a94793` (the catalogue of 272), `8cfa50580f3e`, `6e58d068db4d` (N62) |
| Additionally the current HEAD, after the list that was sent | `455398b082d` (KR whole flow/payload provenance) |

The sources are not replaced by commit messages: the findings above are bound to the assertions and product consumers that were read. For the numerical group a separate packet was received from the single worker `/root/repair_numerical_audit` (Astra ultra): [the check of the numerical transfers and the review of IM/BPE](audits/2026-10-27-r4-numerical-followup.md). The parent checked the other rows and integrated the conclusions. This is one worker packet and not a set of "cycles".

## 4. The limits of the proof and the edit of the cards

In the `TestResults`, `.tmp`, `.codex-test-temp`, looked through to a limited extent, no raw logs/TRX were found that are addressable from the claims of the repair about mutations. This is **not proof that there are no logs anywhere else**. The numbers 7/7, 17/17, 32/32, 52/52 and the results of the mutation runs from 66 are not renamed into independently reproduced ones. The future repair must attach the source SHA, the exact command/filter, the terminal exit, the TRX and the raw observations; one final line does not replace them.

The common [contract 03§25](03-test-and-execution-contract.md#repair-followup-20261027) and 15 current owner cards for the 17 transfers are strengthened; CS/MB/SVD share 57. Concrete good/bad checks, the area of the success and the remainder of the work are defined in them. The old experiments and reports are kept. These documentary changes are not a permission to launch the whole plan, to change production or to consider the absent runtime evidence obtained.

## 5. The additional commit TTQ02: a real training result and the limitations of the accounting

Sources: [Program.cs](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/Program.cs:347), [metrics](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/metrics.json), [status](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/status.json), [the author's report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/report.md). No new results were obtained: below is a reconciliation of the raw with the path of the code and with the arithmetic of the counters.

Instead of the former 0updates, 60native SFT updates of T1 from W0 were performed, LR.003, AdamW .9/.95/decay.01/eps1e−8. The raw confirms T1 **0→22/23**, Q1 **0→0/29**, Q2 **0→2/21**; the last token is right only on T1. Therefore there is a local success of the training, but the primary qualification 2 of 3 is not passed. The wording about an error in the middle of T1 agrees with the saved readout; the absence of a transfer to Magnitude is not turned into an overall success.

**FT-01 · P2 · the cost of the training is undercounted by the name of the counter.** `forwards_performed=24` grows only in the explicit ReadRow. In `Trainer.TrainSupervisedNextTokenStep` there is one more native Forward for each of the 60updates. The full corrected run is **84Forward =60training+24diagnostic**. The saved `before-correction` contains 10updates/19diagnostic, that is, 29Forward more. The total of these two attempts is 70updates/113Forward; this is a derived accounting from the code and the raw and not a new runtime counter. In the card the separation is corrected. The future exact repair of experiment-reporting is the fields `training_forward_calls`, `diagnostic_forward_calls`, `total_forward_calls` and separate attempt totals. The correction of the metadata by itself does not require repeating the training.

**FT-02 · P2 · "byte for byte" is broader than the saved proof.** `StateDigest` in Program:185–195 hashes the sequence of the float bytes `GetCheckpointParameterEntries`. The raw shows the same digest trained/saved_auth `9dc0eb81…`; this is strong evidence that this projection of the model parameters is equal, given the same order. It does not include the names/shapes, the optimizer, the RNG and all bytes of the checkpoint file. Do not declare the preservation of the full training state verified. For future receipts add typed keys/shapes and separate optimizer/RNG if a continuation is claimed; here it is a repeat of the original preparation, a continuation of Wauth is not claimed.

**The correction of the stopping criterion is accepted on the basis of the source:** the joint-LF input is needed for the training, but the stop reads the exact-DPO response every 10updates. The first saved variant stopped at 10; the corrected one went through 60. These are different observations and not one run. The old output is kept. Do not claim that any frozen reader is useless: it is able to localize an error, but **under Luba's direct rule it does not satisfy the new programme of a training experiment without its own real Train**.

The passport [TTQ02](../experimets/cards/DPO-TERMINAL-TARGET-QUALIFIED-02.md), both its statuses in [the index](../experimets/cards/00-execution-index.md) and the continuation are updated: RESULT_RECORDED, qualification FAIL, NEXT Q002/P01-PRIMARY-01. A repeat only for the sake of changing the text of the passport is not assigned. The detailed separate packet is [the audit of diagnostic learning](../experimets/reviews/2026-10-27-diagnostic-learning-contract-review.md).

## 6. The later clarification of the cards and the limit of the check of the documents

On Luba's direct clarification the zero training budgets of the ten new P-passports were removed; the exact training/data/admission/Forward budgets are in [36](../experimets/36-diagnostic-learning-programmes.md). The historical P25 had only a 0Train readback, therefore [P25-LEARNED-RESTORE-02/Q125](../experimets/cards/P25-cold-restore.md#p25-learned-restore-02) is assigned separately: 8 lessons of the native memory and 72Flow before/after/in the new process of the restore. The old results are kept. Both KNN constructor cards received concrete negative cases: a lost payload, a wrong model/array of functions and the recording of a lesson to recipients that it does not belong to.

A static reconciliation of the documents: the paths of 1790 local links in 45 affected documents were checked, no missing targets were found; this is an existence-check of the paths and not a check of all anchors or of the operability of the referenced code. After the last edits the 69 links of the new packet and of P25 were checked again. The index contains Q001–Q125 exactly once each, without gaps; TTQ02 no longer has a current DESIGNED_NOT_RUN. In the ten corrected PRIMARY the links to 36 are visible and the former zero full training budget is absent. `git diff --check` on the two documentary catalogues finished without messages. These are static checks, **not tests/builds/training**.

During the work another executor continued the common checkout: after 846144464a8 there appeared 25fa8a1aca5 with P01, then 75107af930a1d4c55d60fa8a4ef7c01643f13cb0. This auditor and the worker did not perform publication commands. The scope of the check of the 17 transfers stays pinned at 455398b082d, that of TTQ02 at 846144464a8; the appearance of new commits does not mean a full audit of them. For navigation the P01 terminal receipt was additionally read: 800SFT are performed, the DPO admission is blocked, the DPO axis is open. The live index chooses the first Q without a fresh terminal training receipt and does not fix the next number forever. All changes of this assignment are Markdown; the product/runtime results of others are not ascribed to the audit.
