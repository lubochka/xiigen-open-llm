# 86. The applicability of the new conclusions to the whole registry of transfers

27 October 2026. The links of the current registry were checked: 62 ID, 56 different owner files. In all 56 owners an addressed block according to the category of the error was added; the external owners from fixes-based-on-experimentsperiments are included too. This is a full coverage of the applicability of the requirements in the documentation, **not 62 independent source/runtime audits**. The primary source/raw audit of this work is limited to P02/P08/P09 and to the existing consumers/tests named in 84. New tests and training were not performed.

The grounds are [84](84-reporting-sampling-cache-transfer-audit-2026-10-27.md), the execution is [85](85-reporting-sampling-cache-repair-plan-2026-10-27.md). The common contract 03 is updated. The code defects are established in a targeted way in 84; an analogy does not transfer the status of a defect/repair to all rows of this table.

## What is changed in every category

* **M:** For a DPO metric state the unit pair/step/panel, the weights and the phase. A counterexample of one step with margins [+1,-3]: the share of positive pairs is 0.5, the indicator of a positive average is 0; a coincidence of these counts on the original experiment does not make them one metric. The check calls the full writer with metric_definitions, and not only the internal builder. An unmeasured time of SFT is null, not 0; do not rewrite the historical receipts.
* **F:** Separate the exact bytes of prompt/response, the readout positions and the actual loss function. A saved skill may be diagnosed by the same reader, but response-position scoring does not mean response-only SFT. The counterexample of P08/P09: the native full-sequence TrainSupervisedNextTokenStep was executed with the erroneous phrase exact response masks. Do not change the original training target for the sake of making the label agree; keep the training, the state and a separate correcting receipt.
* **E:** Prove the call of the real recipient after the choice, and not the presence of a created constructor/bridge. The counterexample P08: the A/B TextGenerator is created, but the sampled answers are obtained outside it. For this card record the selected model/profile, the consumer method that was really called, the data of the answer and the recipient of the new lesson; an alternative route and restore are checked separately. A substitution of the nearest row/a gold table for the answer does not pass E2E even with a correct choice of the domain.
* **C:** The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent by one report.
* **T:** The saving in the training of the tokenizer is checked together with the result of the learned merges/IDs and the original training volume. Do not mix the number of presented repetitions with the number of unique fragments or token positions; every indicator has its own denominator. The control uses the learned tokenizer and the same real downstream reader, and not only the constructor. The resource window includes stages named beforehand, without ascribing writer allocations to the training algorithm.
* **Q:** Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

No ID is assigned additional model calls by this table. The requirements of the resource/unit of measurement apply to the metric that is actually claimed; an absent metric is NOT_MEASURED. The old experiments and their limits are preserved. The content of the full training fixture and the concrete owner remain in the original card.

| ID | Current owner | Added control |
|---|---|---|
| FIX-KDP | [74-knn-domain-constructor-transfer.md](74-knn-domain-constructor-transfer.md) | E |
| E2E-KDR | [74-knn-domain-constructor-transfer.md](74-knn-domain-constructor-transfer.md) | E |
| FIX-MC | [21-sft-optimizer-continuity.md](21-sft-optimizer-continuity.md) | M |
| FIX-IL | [55-supervised-ingress-length.md](../fixes-based-on-experimentsperiments/55-supervised-ingress-length.md) | F |
| FIX-SC | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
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
| FIX-CS | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-AC | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-RRD | [44-rms-row-reduce.md](44-rms-row-reduce.md) | C |
| FIX-MB | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-ATS | [45-attention-transpose-strides.md](45-attention-transpose-strides.md) | C |
| FIX-RPE | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
| FIX-SSR | [47-silu-sigmoid-reuse.md](47-silu-sigmoid-reuse.md) | C |
| FIX-SEXP | [41-neural-learning-resource-deltas.md](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | C |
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

## The connected recipes and the common executor

The training wordings are corrected in all six P cards that were found to refer to H64-RD and at the same time to call its SFT exact response masks: P08, P09, P75, P81, P99, P100. For H64-RD the loss is full-sequence; the response positions refer to the readout. This is not a blanket replacement of masked DPO or of the separate FIX-MS. The other matches of the phrase refer to other programs and are not redefined by this audit.

P08/P09 received the up-to-date result and a warning against a repeated launch; P02 received the writer/aggregation points that are not closed. P75/P100 received the requirement to distinguish explicitly a direct sampler from a called TextGenerator, P81 to distinguish conditional margins from the actual answer, P99 to distinguish an injected ID from the natural output. Program 36, the common contract 34 and the continuation prompt carry the same rule of producer/consumer and of training. The old text of the setup is marked as historical, it is not deleted.

The check of the coverage is by the set of 62 ID and by the actual files, and not by the number of identical templates. The addressed new conclusions from the source: P02 writer/aggregation, P08 sampler/consumer, P09 existing tests/the window of the resources. The data of the other transfers were not measured anew; their admission is not raised.

## A check of the recorded changes

The worker `/root/p08_transfer_audit` independently read all 56 new owner blocks, compared the 62 ID and the links with the registry and the map: it found no omissions. Then it checked the P08 sections of 85 within the documentary boundary: the real constructor/delegate, the native candidate B, the restoration of S1 and the budgets agree. This is an addressed documentary review, not a launch of the future tests.

The parent read the recorded files and resolved 467 local links in the new documents/added blocks: 0 missing paths. Git diff --check for the chosen tracked documents finished with exit0; this is a check of whitespace, not a build. The last remark of the worker about P75/P100 is withdrawn by an explicit direct prefill without Sample/Generate: the design 20Forward and 24Sample agree both with the cards and with the common table 36. The former design limit 12Forward did not cover the real generators; new launches are neither performed nor permitted by this.

