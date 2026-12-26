# 89. The applicability of the audit of P05/P10–P12 to the whole catalogue of transfers

**The check of the last edition:** a readback of 75 documents, 236 links, 0 missing paths; `git diff --check -- docs/plans/replanning-possible-diffs` finished with exit0. The worker additionally reconciled the training section of P11 in 88 with raw/source (a version of 101 lines, SHA256 `01053b5fd6f4f89a0e5b40eaaa6713a00553c5ab027755c7da9e34b8da003c5e`); it found a wrong `P1101/src/Program.cs`. The parent corrected it to the root `P1101/Program.cs`, reconciled the similar P05 address with the commit files and stated the P1101 BPE explicitly. These later addressed clarifications are a check by the parent, not an additional independent pass.

**The final readback:** the parent found all 56 blocks and checked 229 local links: 0 missing paths. The independent worker `/root/p08_transfer_audit` confirmed 62 unique ID, 56 owners and all owner links to 88. It also read the corrected edition of 88: AdamW400/scheduler0, the exact csproj/S0/BPE/config/reader and the budget 32F are preserved. This is a documentary check, not a runtime PASS.

28 October 2026. The list is reconciled with the current 62 stable ID and 56 owner files from [86](86-reporting-sampling-cache-card-coverage-2026-10-27.md). In all owners a block `audit-87-applicability` that relates to their mechanism is added. The four performed PRIMARY and the common entries of the executor are clarified separately. This is a full coverage of the requirements of the documentation, **not 62 independent audits of the implementation and not new results of launches**.

The primary sources of the new conclusions are [87](87-gradient-warmup-transfer-audit-2026-10-28.md); the concrete repair, the files, the counterexamples and the future budgets are [88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md). In the current session product code, tests, runners and results were not changed; builds and training were not launched.

## Which requirements are distributed

| Group | New check and reason |
|---|---|
| M | A separate identity of optimizer/scheduler/recipient: P12 imports AdamW400 at scheduler0, P10 uses fresh DPO0. A planned step and an effective change of the weights are not one and the same. |
| F | The actual loss, the trainable keys and the exact composition of the panel. P11 full-sequence embedding-only must not be described by a response mask and the former q/v keys. |
| E | The actual consumer/config after the routing; direct Warmup4 and factory Warmup0 are not one path. Restore requires the content of the snapshot, a hash alone is not sufficient. |
| C | The total budget, including the obligatory controls, the exceptions and the separate model/layer calls. P11: 59 model Forward, and not only the 40 of the main part. FD/oracle must influence the acceptance. |
| T | Unique control rows, an unchanged gold, different counters of calls/fragments/merges and the downstream result of real training. |
| Q | A unique RowId, unchanged Kind/gold, per-row retention and a constant-answer baseline. The P05 Count does not prevent duplicates; the identical 2/4 of P11 hide the loss of E2. |

For all groups execution complete, training performed, qualification, hypothesis and transfer admission are different fields. 1→0 after real training is a valid regression. The presence of a shift of the weights, a zero exit code or a right answer of S0 does not automatically close the training goal. An obligatory control is checked by a negative example on the same current writer/consumer, and not by a separate copy of the conditions only in the test.

## All owners

| Stable ID | Current document | Group |
|---|---|---|
| FIX-KDP | [74-knn-domain-constructor-transfer.md](74-knn-domain-constructor-transfer.md) | E |
| E2E-KDR | [74-knn-domain-constructor-transfer.md](74-knn-domain-constructor-transfer.md) | E |
| FIX-MC | [21-sft-optimizer-continuity.md](21-sft-optimizer-continuity.md) | M |
| FIX-IL | [55-supervised-ingress-length.md](../fixes-based-on-experimentsperiments/55-supervised-ingress-length.md) | F |
| FIX-SC | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-CS | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-AC | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-MB | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-RPE | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-SEXP | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-SEP | [62-supervised-framing-and-learning-readout.md](62-supervised-framing-and-learning-readout.md) | F |
| FIX-KHE | [26-method-knn-training-admission.md](26-method-knn-training-admission.md) | Q |
| FIX-KS | [35-method-knn-target-scope.md](35-method-knn-target-scope.md) | Q |
| FIX-FSR | [51-file-label-and-pos-reader.md](../fixes-based-on-experimentsperiments/51-file-label-and-pos-reader.md) | E |
| FIX-IM | [48-learned-route-body-identity.md](48-learned-route-body-identity.md) | E |
| FIX-KR | [49-router-learned-key-normalization.md](49-router-learned-key-normalization.md) | E |
| FIX-HCL | [53-hierarchical-local-history.md](53-hierarchical-local-history.md) | Q |
| FIX-SVD | [53-hierarchical-history-and-directed-svd.md](../fixes-based-on-experimentsperiments/53-hierarchical-history-and-directed-svd.md) | Q |
| FIX-PD | [22-dpo-valid-length.md](22-dpo-valid-length.md) | M |
| FIX-LC | [13-dpo-reference-cache.md](13-dpo-reference-cache.md) | M |
| FIX-TS | [28-dpo-tokenizer-snapshot.md](28-dpo-tokenizer-snapshot.md) | F |
| FIX-FBC | [54-frozen-base-check-scope.md](54-frozen-base-check-scope.md) | C |
| FIX-OSR | [58-optimizer-step-metadata-read.md](58-optimizer-step-metadata-read.md) | C |
| FIX-BWS | [60-backward-softmax-scratch.md](60-backward-softmax-scratch.md) | C |
| FIX-IGC | [61-initial-gradient-owned-copy.md](61-initial-gradient-owned-copy.md) | C |
| FIX-LFT | [55-frozen-linear-transpose-cache.md](55-frozen-linear-transpose-cache.md) | C |
| FIX-AGC | [41-grad-accum-copy.md](41-grad-accum-copy.md) | C |
| FIX-FBM | [42-frozen-broadcast-map.md](42-frozen-broadcast-map.md) | C |
| FIX-RRD | [44-rms-row-reduce.md](44-rms-row-reduce.md) | C |
| FIX-ATS | [45-attention-transpose-strides.md](45-attention-transpose-strides.md) | C |
| FIX-SSR | [47-silu-sigmoid-reuse.md](47-silu-sigmoid-reuse.md) | C |
| FIX-GB | [29-matmul-right-gradient-locality.md](29-matmul-right-gradient-locality.md) | C |
| FIX-NH | [36-dpo-scored-row-head.md](36-dpo-scored-row-head.md) | M |
| FIX-RMS | [30-broadcast-coordinate-allocation.md](30-broadcast-coordinate-allocation.md) | C |
| FIX-BPE | [12-bpe-no-match-copy.md](12-bpe-no-match-copy.md) | T |
| FIX-BW | [31-bpe-weighted-chunks.md](31-bpe-weighted-chunks.md) | T |
| FIX-BR | [40-bpe-realized-merge-objective.md](40-bpe-realized-merge-objective.md) | T |
| FIX-KHC | [24-file-action-shared-parse.md](24-file-action-shared-parse.md) | C |
| FIX-AST | [38-structural-knn-sibling-cache.md](38-structural-knn-sibling-cache.md) | C |
| FIX-HNQ | [50-hnsw-training-query-norm.md](50-hnsw-training-query-norm.md) | C |
| FIX-PQ | [51-pos-query-bigram-reuse.md](51-pos-query-bigram-reuse.md) | C |
| FIX-JO | [46-training-json-options-reuse.md](46-training-json-options-reuse.md) | C |
| FIX-IDX | [52-translation-training-identity-index.md](52-translation-training-identity-index.md) | C |
| FIX-N60 | [11-translation-verifier-admission.md](11-translation-verifier-admission.md) | Q |
| FIX-VA | [43-verifier-apostrophe-learning.md](43-verifier-apostrophe-learning.md) | Q |
| FIX-NKU | [10-nku-do-while-label.md](10-nku-do-while-label.md) | Q |
| FIX-NG | [39-null-guard-training-label.md](39-null-guard-training-label.md) | Q |
| FIX-RET | [15-prompt-flow-retention.md](15-prompt-flow-retention.md) | Q |
| FIX-WC | [33-wiki-training-feature-reuse.md](33-wiki-training-feature-reuse.md) | C |
| FIX-WK | [32-wiki-feature-key-isolation.md](32-wiki-feature-key-isolation.md) | E |
| FIX-WT | [14-wiki-routing-taxonomy.md](14-wiki-routing-taxonomy.md) | E |
| FIX-E2E | [20-prompt-domain-e2e.md](20-prompt-domain-e2e.md) | E |
| FIX-N63C | [17-dpo-sft-correction-collision.md](17-dpo-sft-correction-collision.md) | M |
| TEST-COLLISION-REPAIR | [59-collision-repair-transfer.md](59-collision-repair-transfer.md) | M |
| FIX-N63R | [16-replay-domain-retention.md](16-replay-domain-retention.md) | M |
| FIX-MS | [23-sft-response-mask.md](23-sft-response-mask.md) | F |
| TEST-POS | [34-pos-bigram-learning-coverage.md](34-pos-bigram-learning-coverage.md) | Q |
| TEST-SK | [37-structural-knn-learning-coverage.md](37-structural-knn-learning-coverage.md) | Q |
| TEST-ORDER | [25-dpo-sft-order-learning-coverage.md](25-dpo-sft-order-learning-coverage.md) | M |
| TEST-TCTX | [18-contextual-dictionary-learning-coverage.md](18-contextual-dictionary-learning-coverage.md) | Q |
| TEST-TMEM | [19-translation-memory-coverage.md](19-translation-memory-coverage.md) | Q |
| TEST-E22 | [27-predicate-dataset-router-learning-coverage.md](27-predicate-dataset-router-learning-coverage.md) | E |

## The direct cards and the navigation

P05: the main receipt repair `cb3c9dc...` is recognised; the full training goal remains OPEN, the remaining input/status cases are described separately. P10: the recorded positive gradient control is preserved, the reading-off of the gradient and the arithmetic of the margin of the tolerance are clarified. P11: native scatter-add is sound; FD 9/9 is preserved, the incomplete terminal acceptance, the full budget, the loss of E2 and the limit of the embedding-only conclusion are marked. P12: only a step0 correction, AdamW400/scheduler0, the direct/factory difference and the absence of a ready S1.

DESIGNED in a historical passport is not the next task. The index keeps RESULT_RECORDED and the current order of Q; a correction of the description does not reopen a performed run. The common 03, 69, the programs 34/36 and the continuation prompt pin the same limitations. A new independent program includes real training; a correction of a derived report of an existing trained attempt makes 0 new model calls and refers to its original training stage.

No hidden model budget is added by this table to any of the 62 ID. The old files and results are preserved. Every owner keeps its exact source, fixture, commands and limits; if a new control needs a model, the future author must recompute the whole budget in advance. A proven defect of one path is not transferred automatically to all groups.

## Check and limits

The worker `/root/p08_transfer_audit` performed an independent reading of P12 and of the first edition of 88; it found the wrong assignment of a fresh optimizer and a wrong name of the test project. The plan is corrected according to its source evidence. The primary packet is [the warmup audit](reviews/2026-10-28-warmup-first-update-source-audit.md). This is one independent addressed review; not a series of independent checks of all 62 implementations. The final static reconciliation of the recorded blocks and links is recorded after the readback, without launching product checks.

