# 81. The completeness of strengthening the cards after KNN repairs and P03–P05

The grounds are [79](79-followup-transfers-and-learning-audit-2026-10-27.md), the plan is [80](80-followup-repair-plan-2026-10-27.md). Only documents were changed; runtime was not performed.

## What is corrected and what the number of cards means

The check of the common false fragment found 21 PRIMARY cards. An additional search for variants of the wording revealed also P122: in total **22 cards with corrected native DPO defaults**. P01 is additionally clarified on the boundary of the SFT→DPO configuration/optimizer state: this is the 23rd file, but not one more match of the common fragment. The SFT-only P08/P09/P75/P76/P81/P99/P100 keep their settings; the word DPO in a ban on execution does not turn them into DPO setups.

For the new reader/qualification/closure risks **8 owner files for 9 stable ID** and the common 03/63/69 are strengthened in a targeted way. The other 53 ID are covered by the general contract 03 and by the earlier addressed requirements of 78; the EOS/neural optimizer parameters that do not apply to them were not written in artificially. This is a map of the applicability of all 62 ID, not 62 independent audits of the sources. P03/P04/P05 received up-to-date explanations of the result; the old data are preserved.

The entries 00-README, 00-execution-index and P-SERIES-CONTINUE are reconciled on Q008 on the basis of 3c4c3c771e5, which was read; P05 has a separate training repair. In docs/TESTING.md the live exact name of the census is corrected to StaysAtSeven. This is an edit of the selector in the documentation, not a performed test.

## Passport corrections

| Card | Change |
|---|---|
| [P02-warm-base.md](../experimets/cards/P02-warm-base.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P03-historical-score-lineage.md](../experimets/cards/P03-historical-score-lineage.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P04-preference-contrast.md](../experimets/cards/P04-preference-contrast.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P05-response-length-objective.md](../experimets/cards/P05-response-length-objective.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P06-teaching-vector-adamw.md](../experimets/cards/P06-teaching-vector-adamw.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P101-learning-budget.md](../experimets/cards/P101-learning-budget.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P105-frozen-reference.md](../experimets/cards/P105-frozen-reference.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P109-gold-validity.md](../experimets/cards/P109-gold-validity.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P11-autograd-reachability.md](../experimets/cards/P11-autograd-reachability.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P114-zero-weight-pair.md](../experimets/cards/P114-zero-weight-pair.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P119-learning-dynamics.md](../experimets/cards/P119-learning-dynamics.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P12-optimizer-boundaries.md](../experimets/cards/P12-optimizer-boundaries.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P121-project-adapter-selection.md](../experimets/cards/P121-project-adapter-selection.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P13-finite-ingress.md](../experimets/cards/P13-finite-ingress.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P15-retention-replay.md](../experimets/cards/P15-retention-replay.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P24-replay-selection.md](../experimets/cards/P24-replay-selection.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P68-pretrain-pipeline.md](../experimets/cards/P68-pretrain-pipeline.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P78-loss-plateau.md](../experimets/cards/P78-loss-plateau.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P86-fractional-response-mask.md](../experimets/cards/P86-fractional-response-mask.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P87-mixed-objectives.md](../experimets/cards/P87-mixed-objectives.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P89-density-stop.md](../experimets/cards/P89-density-stop.md) | Native DPO decay.01/no clipping; the separate SFT/ablation assignments are preserved |
| [P122](../experimets/cards/P122-root-channel-unicode-digits-operators.md) | One more form decay0/clip1 in the DPO budget is corrected; the counts and the factor are preserved |
| [P01](../experimets/cards/P01-trainable-recipient.md) | Continuation moments/step does not mean that SFT hyperparameters are inherited; do not repeat 800 SFT because of the DPO refusal |

## Applicability over the whole registry

| ID / owner | The new requirement and the way of applying it |
|---|---|
| [FIX-KDP](74-knn-domain-constructor-transfer.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [E2E-KDR](74-knn-domain-constructor-transfer.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-MC](21-sft-optimizer-continuity.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-IL](../fixes-based-on-experimentsperiments/55-supervised-ingress-length.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-SC](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-SEP](62-supervised-framing-and-learning-readout.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-KHE](26-method-knn-training-admission.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-KS](35-method-knn-target-scope.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-FSR](../fixes-based-on-experimentsperiments/51-file-label-and-pos-reader.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-IM](48-learned-route-body-identity.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-KR](49-router-learned-key-normalization.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-HCL](53-hierarchical-local-history.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-SVD](../fixes-based-on-experimentsperiments/53-hierarchical-history-and-directed-svd.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-PD](22-dpo-valid-length.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-LC](13-dpo-reference-cache.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-TS](28-dpo-tokenizer-snapshot.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-FBC](54-frozen-base-check-scope.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-OSR](58-optimizer-step-metadata-read.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-BWS](60-backward-softmax-scratch.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-IGC](61-initial-gradient-owned-copy.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-LFT](55-frozen-linear-transpose-cache.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-AGC](41-grad-accum-copy.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-FBM](42-frozen-broadcast-map.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-CS](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-AC](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-RRD](44-rms-row-reduce.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-MB](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-ATS](45-attention-transpose-strides.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-RPE](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-SSR](47-silu-sigmoid-reuse.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-SEXP](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-GB](29-matmul-right-gradient-locality.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-NH](36-dpo-scored-row-head.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-RMS](30-broadcast-coordinate-allocation.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-BPE](12-bpe-no-match-copy.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-BW](31-bpe-weighted-chunks.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-BR](40-bpe-realized-merge-objective.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-KHC](24-file-action-shared-parse.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-AST](38-structural-knn-sibling-cache.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-HNQ](50-hnsw-training-query-norm.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-PQ](51-pos-query-bigram-reuse.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-JO](46-training-json-options-reuse.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-IDX](52-translation-training-identity-index.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-N60](11-translation-verifier-admission.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-VA](43-verifier-apostrophe-learning.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-NKU](10-nku-do-while-label.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-NG](39-null-guard-training-label.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-RET](15-prompt-flow-retention.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-WC](33-wiki-training-feature-reuse.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-WK](32-wiki-feature-key-isolation.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-WT](14-wiki-routing-taxonomy.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-E2E](20-prompt-domain-e2e.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-N63C](17-dpo-sft-correction-collision.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-COLLISION-REPAIR](59-collision-repair-transfer.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [FIX-N63R](16-replay-domain-retention.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [FIX-MS](23-sft-response-mask.md) | Addressed block audit-79-followup in the owner + general 03; the exact mechanism and the limit are stated in the card itself |
| [TEST-POS](34-pos-bigram-learning-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-SK](37-structural-knn-learning-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-ORDER](25-dpo-sft-order-learning-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-TCTX](18-contextual-dictionary-learning-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-TMEM](19-translation-memory-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |
| [TEST-E22](27-predicate-dataset-router-learning-coverage.md) | General 03: qualified learning/unchanged consumer/reliable receipt/valid selector, when the corresponding path takes part; its own requirements of 78 are kept |

## The limits of the check

It is not claimed here that one and the same product defect was found in all the cards. The confirmed errors and closures have primary references in 79 and in the independent review. The number of rows is the coverage of the requirements, not a number of launches or of independent reviews.

The readback confirmed all 23 parameter edits (22 corrections and the clarification of P01), one new addressed block each in 11 planning files (8 owners+03/63/69), 62 unique ID/56 owners in the matrix and Q008 in all three entries of the queue. 2245 local file targets of links in 48 documents were checked: none are missing. This is a check that the files exist, not a semantic proof of all historical links or of future commands. The read-only git diff --check HEAD, taking CRLF into account, finished with code 0. Tests, builds, inference and training were not performed.
