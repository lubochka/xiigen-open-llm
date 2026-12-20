# Register of results and candidates

[Plain explanation](SIMPLE-EXPLANATION.ru.md) · [Search](RETRIEVAL.md) · [Mathematics](BOOK-FORMULAS.md)

Here are 49 substantive sections of the summary list of candidates and separate cards of historical mechanisms. Coinciding C- and M-cards are different entry points to one material, not independent confirmations. The status of a candidate does not mean a transfer of the edit into the product. The level of checking of each card is stated separately.

## Quick list

| Card | Change | Type of result | Verified ground |
|---|---|---|---|
| [C-TRANSLATION-MEMORY-INGRESS-01](#c-translation-memory-ingress-01) | Pass the correspondences of phrase parts into the translation memory | Quality growth on the panel | summary study |
| [C-N-KU-01](#c-n-ku-01) | Take do-while into account when labelling C# advice | Gain with a loss | summary study |
| [C-NEURAL-FROZEN-TRANSPOSE-01](#c-neural-frozen-transpose-01) | Reuse the transposed frozen weights | Mechanics without mastering the task | summary study |
| [C-BPE-NO-MATCH-COPY-01](#c-bpe-no-match-copy-01) | Do not copy a BPE piece without a suitable pair | Lower costs | summary study |
| [C-N62-R1](#c-n62-r1) | Compare the frozen weights by byte ranges | Lower costs | summary study |
| [C-N62-R2](#c-n62-r2) | Use one buffer of exponentials per DPO backward pass | Lower costs | summary study |
| [C-E-OPT-STEP](#c-e-opt-step) | Read the AdamW step without copying the moments | Lower costs | summary study |
| [C-LF-03](#c-lf-03) | Copy the initial gradient once | Lower costs | summary study |
| [C-N63-INGRESS-LENGTH](#c-n63-ingress-length) | Set aside a too long lesson before the start of training | Mechanics without mastering the task | summary study |
| [C-N63-AR-CAP](#c-n63-ar-cap) | Keep the place of each domain in the replay memory | Partial training/transfer | summary study |
| [C-N63-CORRECTION-COLLISION](#c-n63-correction-collision) | Do not train again an answer already marked wrong | Partial training/transfer | summary study |
| [C-WIKI-TAXONOMY-01](#c-wiki-taxonomy-01) | Add the missing wiki training classes | Gain with a loss | summary study |
| [C-WIKI-MARGIN-01](#c-wiki-margin-01) | Count the margin from another class | Mechanics without mastering the task | summary study |
| [C-N60-E1](#c-n60-e1) | Do not give the checker a contradictory negative lesson | Gain with a loss | summary study |
| [C-LC-REF-CACHE](#c-lc-ref-cache) | Cache the evaluation of the frozen DPO reference | Lower costs | primary report |
| [C-RETENTION-M1-01](#c-retention-m1-01) | Merge the route features at a new lesson | Retention of the acquired | summary study |
| [C-T-TRAIN-CONTEXT-01](#c-t-train-context-01) | Pass the part-of-speech context into the dictionary entry | Quality growth on the panel | summary study |
| [C-E-SFT-RESPONSE-MASK](#c-e-sft-response-mask) | Train only the answer through the SFT mask | Benefit not shown | primary report |
| [C-E-SFT-MOMENT-CONTINUITY](#c-e-sft-moment-continuity) | Carry the AdamW moments between lessons | Retention of the acquired | raw and code |
| [C-E-DPO-VALID-LENGTH](#c-e-dpo-valid-length) | Remove the right padding separately for each DPO side | Lower costs | primary report |
| [C-KH-COST-01](#c-kh-cost-01) | Parse the training C# text once | Lower costs | summary study |
| [C-KH-EXT-01](#c-kh-ext-01) | Count the fit pairs before clearing the method memory | Retention of the acquired | summary study |
| [C-DPO-TOKENIZER-SNAPSHOT-01](#c-dpo-tokenizer-snapshot-01) | Make one closed snapshot of the tokenizer per preparation | Lower costs | summary study |
| [C-GRADB-LOCALITY-01](#c-gradb-locality-01) | Traverse the right gradient of the matrix multiplication by rows | Lower costs | primary report |
| [C-RMS-COORD-ALLOC-01](#c-rms-coord-alloc-01) | Compute the broadcast index without a temporary array | Lower costs | primary report |
| [C-BPE-WEIGHTED-CHUNKS-01](#c-bpe-weighted-chunks-01) | Store unique BPE pieces with multiplicity | Lower costs | primary report |
| [C-WIKI-FEATURES-ONCE-01](#c-wiki-features-once-01) | Build the features of a wiki lesson once for all epochs | Lower costs | summary study |
| [C-METHOD-KNN-TARGET-SCOPE-01](#c-method-knn-target-scope-01) | Do not mix the method body with nested functions in the target label | Quality growth on the panel | summary study |
| [C-AST-SIB-CACHE-01](#c-ast-sib-cache-01) | Cache the positions of neighbouring AST nodes | Lower costs | summary study |
| [C-NG01](#c-ng01) | Do not confuse a numerical pattern with a null check | Quality growth on the panel | summary study |
| [C-BPE-REALIZED-MERGE-COUNT-01](#c-bpe-realized-merge-count-01) | Choose a BPE pair by the number of executable replacements | Gain with a loss | primary report |
| [C-GRAD-ACCUM-COPY-01](#c-grad-accum-copy-01) | Remove the extra copy of the first gradient contribution | Lower costs | primary report |
| [C-FROZEN-BROADCAST-MAP-01](#c-frozen-broadcast-map-01) | Do not build a reverse map for a frozen broadcast | Lower costs | summary study |
| [C-VT-APOSTROPHE-01](#c-vt-apostrophe-01) | Keep an apostrophe inside a term of the checker | Gain with a loss | summary study |
| [C-RMS-ROW-REDUCE-01](#c-rms-row-reduce-01) | Sum the last axis by direct reading of the row | Lower costs | summary study |
| [C-ATTN-TRANSPOSE-STRIDES-01](#c-attn-transpose-strides-01) | Permute the axes of the attention heads by direct addressing | Lower costs | summary study |
| [C-JSON-OPTIONS-REUSE-01](#c-json-options-reuse-01) | Reuse the JSON settings for lessons | Lower costs | summary study |
| [C-DPO-SHIFTED-CONTEXT-01](#c-dpo-shifted-context-01) | Check the capacity by the shifted DPO input | Mechanics without mastering the task | summary study |
| [C-IDENTITY-TRAIN-INDEX-01](#c-identity-train-index-01) | Replace the search of a training record by an additional set of keys | Benefit not shown | summary study |
| [C-SILU-SIGMOID-REUSE-01](#c-silu-sigmoid-reuse-01) | Reuse the sigmoid denominator in SiLU | Gain with a loss | summary study |
| [C-HNSW-QUERY-NORM-REUSE-01](#c-hnsw-query-norm-reuse-01) | Compute the norm of an HNSW query once | Benefit not shown | summary study |
| [C-IDENTITY-M1-01](#c-identity-m1-01) | Search for the plan body only inside the chosen route | Quality growth on the panel | summary study |
| [C-KN-ROUTER-LEARNED-KEY-01](#c-kn-router-learned-key-01) | Normalize technology names identically at training and at query | Quality growth on the panel | summary study |
| [C-POS-QUERY-SET-ONCE-01](#c-pos-query-set-once-01) | Build the set of POS pairs of a query once | Lower costs | summary study |
| [C-FILE-STATIC-RECEIVER-01](#c-file-static-receiver-01) | Do not require a null check for a static field | Quality growth on the panel | summary study |
| [C-RMS-MEAN-BACKWARD-01](#c-rms-mean-backward-01) | Compute the address of the backward averaging by division | Lower costs | summary study |
| [C-SFT-EXP-REUSE-01](#c-sft-exp-reuse-01) | Reuse the softmax exponentials in the SFT gradient | Lower costs | summary study |
| [C-PARENT-ADOPTION-01](#c-parent-adoption-01) | Accept and automatically find the full trained bundle | Partial training/transfer | summary study |
| [C-N63-INGRESS-LENGTH-LEARNED-01](#c-n63-ingress-length-learned-01) | Admit short repeated lessons from a trained start | Partial training/transfer | summary study |
| [M-E18-DOMAIN-KNN](#m-e18-domain-knn) | E18: choose the domain of a query by predicates and neighbouring examples | Quality growth on the panel | raw and code |
| [M-E22-DATASET-KNN](#m-e22-dataset-knn) | E22: several data sets are chosen by separate votes | Quality growth on the panel | raw and code |
| [M-E23-TEMPLATE-PROJECTION](#m-e23-template-projection) | E23: selection of features before searching for a ready pattern | Quality growth on the panel | raw and code |
| [M-E24-ATTRIBUTED-ROUTING](#m-e24-attributed-routing) | E24: a late gain of segmentation does not prove the benefit of a trained KNN | Quality growth on the panel | raw and code |
| [M-E25-POS-BIGRAMS-PQ01](#m-e25-pos-bigrams-pq01) | E25/PQ01: a memory of POS patterns and a saving in reading the query | Partial training/transfer | raw and code |
| [M-E26-CONTEXT-DICTIONARY](#m-e26-context-dictionary) | E26: the meaning of an ambiguous word is chosen by context | Quality growth on the panel | raw and code |
| [M-E27-STRUCTURE-REORDER](#m-e27-structure-reorder) | E27: apply a scheme of word order known in advance | Quality growth on the panel | raw and code |
| [M-E33-STOP-RULE-NO-GAIN](#m-e33-stop-rule-no-gain) | E33: a useful stop rule already solved the panel without a gain from KNN | Benefit not shown | raw and code |
| [M-E40V2-TRUST-KNN](#m-e40v2-trust-knn) | E40V2: trust levels by seven features of the source | Quality growth on the panel | raw and code |
| [M-E09-AST-STRUCTURAL-KNN](#m-e09-ast-structural-knn) | E09: a structural AST neighbour and incomparable late denominators | Quality growth on the panel | raw and code |
| [M-P125-PHRASE-MEMORY-INGRESS](#m-p125-phrase-memory-ingress) | P125 and ingress: the ready parts of a lesson must reach the translation memory | Quality growth on the panel | raw and code |
| [M-P25-COLD-MEMORY-RESTORE](#m-p25-cold-memory-restore) | P25: restore the same translation memory in a new process | Retention of the acquired | primary report |
| [M-TTRAIN-CONTEXT-ACQUISITION](#m-ttrain-context-acquisition) | T-TRAIN: new entries distinguish a book and a booking thanks to the POS context | Quality growth on the panel | raw and code |
| [M-E06-ID-COLLISION-METRIC](#m-e06-id-collision-metric) | E06: the number 93.50% was an indicator of compressibility, not the accuracy of code | Gain with a loss | raw and code |
| [M-E13B-EXACT-EXPRESSION-MEMORY](#m-e13b-exact-expression-memory) | E13B: an exact memory of expressions with normalization and refusal on the new | Partial training/transfer | primary report |
| [M-E12-SIMD-SPARSE-COST](#m-e12-simd-sparse-cost) | E12: the same arithmetic is faster only for some of the sizes | Lower costs | raw and code |
| [M-E48-EARLY-TRANSFER](#m-e48-early-transfer) | E48: an early benefit of pre-training with an equal final | Partial training/transfer | raw and code |

<a id="c-translation-memory-ingress-01"></a>
## C-TRANSLATION-MEMORY-INGRESS-01: Pass the correspondences of phrase parts into the translation memory

**Stage:** memory, knn, pipeline. **Result:** Quality growth on the panel. **Ground:** summary study.

The loader started passing the correspondences of phrase parts set in the lesson into the memory of the Executor. After this the translator was able to compose new combinations from familiar parts, and saving and reloading reproduced the answers.

**Measurement:** 8 identical lessons: A 11/24 → B 19/24 right answers, no losses of right ones; wrongly accepted answers 1 → 3. A new empty instance after 8 lessons: 0/24 → 19/24.

**Boundary:** The phrase_mappings correspondences are already given in the lessons; this is training of a memory, not LoRA. Three edge answers were accepted wrongly; the result refers to the pinned EN→RU panel.

**Mathematical link:** From the described code, not a quote of the book: The saved correspondences of parts give a composition of familiar fragments; a universal formula of translation quality does not follow from this.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L11-L27)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/independent-review/review.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/independent-review/review.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/independent-review/review.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/independent-review/review.md)

<a id="c-n-ku-01"></a>
## C-N-KU-01: Take do-while into account when labelling C# advice

**Stage:** labeling, knn. **Result:** Gain with a loss. **Ground:** summary study.

The label teacher previously did not notice an already existing do-while loop and taught the memory to advise adding a loop. Adding DoStatement corrected these labels, but the majority of the three neighbours started to miss one really needed loop.

**Measurement:** After 4 lessons: A 1/4, B 3/4 right; the false advice to add a loop 3/3 → 0/3, the needed advice 1/1 → 0/1.

**Boundary:** do-while is not added to the features, k=3 is unchanged; the effect of the label majority does not prove structural generalization. There is no neural optimizer.

**Mathematical link:** From the described code, not a quote of the book: The answer of KNN depends on the vote of the y of the neighbours; the training y change, but not the distances and not the input representation.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L28-L65)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/product-change-proposal.diff](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/product-change-proposal.diff)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/preregistration.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/preregistration.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-A.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-A.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-B.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-B.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/comparison.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/commands.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/commands.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/order-check-BA/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/order-check-BA/comparison.json)

<a id="c-neural-frozen-transpose-01"></a>
## C-NEURAL-FROZEN-TRANSPOSE-01: Reuse the transposed frozen weights

**Stage:** lora, state, pipeline. **Result:** Mechanics without mastering the task. **Ground:** summary study.

Instead of repeatedly turning the frozen matrix around, Linear keeps a ready transposed copy. The volume of allocations decreased with matching saved results of the step, but this experiment did not show mastering of the task.

**Measurement:** 4 steps: allocations −1 507 392 bytes (−11.0%); 8 misses and 24 hits of the cache; 249 856 bytes retained. Exact answers 0/2 → 0/2.

**Boundary:** Separate 400 steps of LEARN-SANITY-PROBE gave 1/2, equal to a constant answer, with a different budget. A reset of the cache is needed when a weight is changed, restored or unfrozen; a speed-up is not established.

**Mathematical link:** From the described code, not a quote of the book: Y=XWᵀ stays the same if W does not change; the cache replaces the computation of the representation Wᵀ, not the function of the layer.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L66-L78)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/LEARN-SANITY-PROBE/probe-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/LEARN-SANITY-PROBE/probe-result.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/comparison.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/A/code-sign.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/A/code-sign.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/B/code-sign.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01/B/code-sign.json)
- [experiments-v2/RP01-MICRO/LFT01/experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01/one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/LFT01/experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01/one-factor.diff)

<a id="c-bpe-no-match-copy-01"></a>
## C-BPE-NO-MATCH-COPY-01: Do not copy a BPE piece without a suitable pair

**Stage:** tokenizer. **Result:** Lower costs. **Ground:** summary study.

A new list of tokens is created only at the first real merge. If there is no pair, the former list is returned, therefore the learned vocabulary and the splitting of the text remain the same with a smaller number of copies.

**Measurement:** Allocations −71.1% on code documentation and −69.1% on EN→RU; vocabulary 256 → 320, 64 merges, identical state hashes, reverse restoration 4/4.

**Boundary:** The read calling methods do not change the returned list; this is not a guarantee for future consumers. A causal time gain and the saving of the whole KNN chain are not measured.

**Mathematical link:** From the described code, not a quote of the book: If the pair p is not in the sequence s, MergeChunk(s,p)=s; the extra copy of this unchanged result is removed.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L79-L91)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/comparison.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/code-doc.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/code-doc.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/code-doc.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/code-doc.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/en-ru.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/en-ru.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/en-ru.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/en-ru.json)
- [experiments-v2/RP01-MICRO/BPE01/experiments-v2/RP01-MICRO/BPE-NO-MATCH-COPY-01/one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BPE01/experiments-v2/RP01-MICRO/BPE-NO-MATCH-COPY-01/one-factor.diff)

<a id="c-n62-r1"></a>
## C-N62-R1: Compare the frozen weights by byte ranges

**Stage:** state, lora, dpo. **Result:** Lower costs. **Ground:** summary study.

The check of the immutability of the frozen base compares byte ranges instead of an element-wise LINQ. A small reduction of allocations is observed, while the recorded hashes and metrics match.

**Measurement:** 3 764 969 984 → 3 764 879 480 allocated bytes: −90 504 (−0.002404%); GC0/1/2 +1 each.

**Boundary:** The mastering of the training targets was not measured. The large difference of ApplyOptimizer must not be attributed to this comparison; there is no independent runtime repeat.

**Mathematical link:** N/A: the check of bitwise equality is changed; the weight update formula does not change.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L92-L101)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/A/arm-result.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01/B/arm-result.json)

<a id="c-n62-r2"></a>
## C-N62-R2: Use one buffer of exponentials per DPO backward pass

**Stage:** dpo, backprop. **Result:** Lower costs. **Ground:** summary study.

The buffer of softmax exponentials is allocated once per call of the backward pass and fully overwritten at each position. The chosen and rejected computations keep separate buffers, and the recorded results match.

**Measurement:** Allocations −312 328 bytes (−0.0083%); peak +30 474 240 bytes; GC0/1/2 +1 each.

**Boundary:** The historical binding of the executed binary to the source is incomplete. The calculation of the number of arrays does not equal the whole measured saving; the quality of training answers is not measured.

**Mathematical link:** From the described code, not a quote of the book: pᵢ=exp(zᵢ)/Σⱼexp(zⱼ): a full overwrite of the temporary array keeps the same pᵢ and gradient.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L102-L112)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/A/arm-result.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/B/arm-result.json)

<a id="c-e-opt-step"></a>
## C-E-OPT-STEP: Read the AdamW step without copying the moments

**Stage:** optimizer, state, dpo. **Result:** Lower costs. **Ground:** summary study.

To fix the randomness, the step number is read from the verified metadata of the optimizer state. The full arrays of moments continue to be carried where saving and restoring are really needed.

**Measurement:** Allocations −467 944 bytes, GC0 −4; peak +204 546 048 bytes. The recorded states and loss matched, 16 adapters changed with an unchanged base.

**Boundary:** The historical binding of the binary is incomplete, some B hashes are placeholders. A new panel of training quality is absent; universal equivalence and a speed-up are not proven.

**Mathematical link:** N/A: reading t without copying m and v does not change the AdamW update itself.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L113-L123)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/measurement-erratum.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/measurement-erratum.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/study.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/study.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/A/arm-result.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/E-OPT-STEP-01/B/arm-result.json)

<a id="c-lf-03"></a>
## C-LF-03: Copy the initial gradient once

**Stage:** backprop. **Result:** Lower costs. **Ground:** summary study.

The outer copy of the initial gradient before the Tensor constructor is removed. The protective copy inside TensorStorage is kept, therefore the ownership of the data does not change.

**Measurement:** Allocations −646 816 bytes, GC0 −3; wall +1908.1644 ms, CPU +609.375 ms. The NLL of the first token decreased by 0.000285178, but the rank 221 and the wrong answer remained.

**Boundary:** The signal on the first token does not prove the quality of the full answer. One A/B with a fixed order and an incomplete binding of the binary does not establish the causality of time.

**Mathematical link:** From the described code, not a quote of the book: copy(copy(g)) and copy(g) give the same values with the protective copy kept; the gradient and the accumulation rule do not change.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L124-L134)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/measurement-erratum.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/measurement-erratum.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/study.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/study.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/A/arm-result.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01/B/arm-result.json)

<a id="c-n63-ingress-length"></a>
## C-N63-INGRESS-LENGTH: Set aside a too long lesson before the start of training

**Stage:** pipeline, dpo. **Result:** Mechanics without mastering the task. **Ground:** summary study.

The length of a lesson is checked before the state changes, and an unsuitable row is recorded as set aside. This allowed processing the short lessons, but right answers did not appear.

**Measurement:** A: 0 updates; B: 2 updates and 70 targets; the long row of 221 tokens is set aside. Right tokens of the answer and exact answers: 0.

**Boundary:** The training target remains open; B consumed more resources than the refusing A. The later N63IL is a separate experiment on a trained parent.

**Mathematical link:** N/A: the admission condition by length prevents a premature refusal, but by itself does not guarantee training.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L135-L139)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N63I/results/arms.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63I/results/arms.json)

<a id="c-n63-ar-cap"></a>
## C-N63-AR-CAP: Keep the place of each domain in the replay memory

**Stage:** memory, pipeline. **Result:** Partial training/transfer. **Ground:** summary study.

The replay buffer keeps at least one entry of each domain. A separate large probe retained some old tokens better, but showed regressions on other rows and gave no exact full answers.

**Measurement:** The original experiment: 9 updates, right tokens 0 → 0. The probe: 4600 updates; A07: A 2/49, B 15/49, C 4/49; EO02: A 1/49, B 15/49, C 3/49; exact full answers 0.

**Boundary:** B has +50% updates relative to A, input tokens +86.79%; C equalizes the updates, but not the order of lessons and the volume of tokens. There are regressions A01/N01/N02; the causal effect of capacity is not separated from the budget.

**Mathematical link:** From the described code, not a quote of the book: The distribution of lessons for replay changes, and therefore the mean gradient too; a guarantee of retaining the whole skill does not follow from keeping one entry.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L140-L146)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N63R/results/n63-ar-cap.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63R/results/n63-ar-cap.json)
- [experiments-v2/RP01-MICRO/N63R-PROBE/results/n63r-probe.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63R-PROBE/results/n63r-probe.json)

<a id="c-n63-correction-collision"></a>
## C-N63-CORRECTION-COLLISION: Do not train again an answer already marked wrong

**Stage:** pipeline, labeling, dpo. **Result:** Partial training/transfer. **Ground:** summary study.

When the domain and the query match, the old SFT answer equal to rejected is replaced by the corrected source with the origin preserved. In a separate probe this retained the preference and part of the tokens better, but both branches lost part of the original quality.

**Measurement:** The probe: 802 updates; before 22/23 right tokens, after A 20/23 and B 21/23. Margin +1.1252952 → A −0.119724035 / B +1.1151558; there are no full exact answers.

**Boundary:** The original B was not executed. On the exam 0 right tokens, the NLL of B is worse than A; the current sources do not fully attest the historical binary of the probe.

**Mathematical link:** From the described code, not a quote of the book: SFT raises log p(answer); if this answer is at the same time DPO.Rejected, the two training signals conflict. Removing the contradiction does not guarantee transfer to new queries.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L147-L157)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N63C/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63C/results/report.md)
- [experiments-v2/RP01-MICRO/N63C/results/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63C/results/candidate.md)
- [experiments-v2/RP01-MICRO/N63C/results/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63C/results/A/arm-result.json)
- [experiments-v2/RP01-MICRO/N63C-PROBE/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63C-PROBE/report.md)
- [experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json)

<a id="c-wiki-taxonomy-01"></a>
## C-WIKI-TAXONOMY-01: Add the missing wiki training classes

**Stage:** labeling, representation. **Result:** Gain with a loss. **Ground:** summary study.

Two new wiki topics get their own classes and a decoding into the needed units. The router chooses the needed topic more often, but one negative control got worse.

**Measurement:** Right choices 2/6 → 4/6, wrong 4/6 → 1/6, 1 refusal appeared; parameters 570 → 935, snapshot 9224 → 14 885 bytes.

**Boundary:** The control "translation" became wrong. Loading old snapshots with positional indices and the whole product router were not checked; the number of updates 3 against 7.

**Mathematical link:** From the described code, not a quote of the book: The prediction chooses y from the given set of classes: a missing class cannot be chosen until it is represented in the output space.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L158-L164)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/WT01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WT01/results/report.md)
- [experiments-v2/RP01-MICRO/WT01/results/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WT01/results/candidate.md)
- [experiments-v2/RP01-MICRO/WT01/results/A/report.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WT01/results/A/report.json)
- [experiments-v2/RP01-MICRO/WT01/results/B/report.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WT01/results/B/report.json)
- [experiments-v2/RP01-MICRO/WT01/results/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WT01/results/comparison.json)

<a id="c-wiki-margin-01"></a>
## C-WIKI-MARGIN-01: Count the margin from another class

**Stage:** representation, labeling. **Result:** Mechanics without mastering the task. **Ground:** summary study.

The best competitor is chosen among the classes different from the expected one, and the update is launched with a small margin. On uniform lessons the model started to always output the single training label, therefore the distinction of routes is not confirmed.

**Measurement:** A: 0 updates of 36 presentations; B: 1 of 36. B: 2 right and 2 wrong answers, like a constant answer; two negative controls moved from a refusal to an error.

**Boundary:** The training target is open; parameters 15 → 240, snapshot 1256 → 4474 bytes. WT01 is not a control for separating the composition of the data from the criterion.

**Mathematical link:** From the described code, not a quote of the book: margin=s_expected−max(s_other), where other≠expected; this corrects the update condition, but does not prove a trained distinction.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L165-L171)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/WM01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/report.md)
- [experiments-v2/RP01-MICRO/WM01/results/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/candidate.md)
- [experiments-v2/RP01-MICRO/WM01/results/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/report-for-user.md)
- [experiments-v2/RP01-MICRO/WM01/results/A/report.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/A/report.json)
- [experiments-v2/RP01-MICRO/WM01/results/B/report.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/B/report.json)
- [experiments-v2/RP01-MICRO/WM01/results/comparison.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WM01/results/comparison.json)

<a id="c-n60-e1"></a>
## C-N60-E1: Do not give the checker a contradictory negative lesson

**Stage:** labeling, memory. **Result:** Gain with a loss. **Ground:** summary study.

The checker's negative lesson is skipped when the substituted rejected literally equals chosen. The contradictory prohibition disappeared, but without a real negative example another error appeared.

**Measurement:** False refusals 1 → 0, false acceptances 0 → 1, right verdicts 3/4 in both arms. Lessons 6 → 5, state 6695 → 6544 bytes.

**Boundary:** An explicit negative example of the same marker is needed. This is training of the rules of the checking memory, not a confirmation of neural DPO.

**Mathematical link:** From the described code, not a quote of the book: One and the same input should not be assigned incompatible labels chosen and rejected; skipping a contradiction does not yet create knowledge of the right boundary of refusal.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L172-L178)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report.md)
- [experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report-for-user.md)
- [experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/pair-summary.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/pair-summary.json)
- [experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/A/arm-result.json)
- [experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/B/arm-result.json)

<a id="c-lc-ref-cache"></a>
## C-LC-REF-CACHE: Cache the evaluation of the frozen DPO reference

**Stage:** dpo, state. **Result:** Lower costs. **Ground:** primary report.

The evaluation of the reference is reused only for the same pair, tokenizer, mode and an unchanged reference model. The current trainable model is computed anew, therefore its graph and gradients remain fresh.

**Measurement:** 2 DPO updates each: allocations 7 331 104 632 → 6 010 567 464 bytes (−18.013%); TRAIN 46/46 and 44/44 in both arms, the final states matched.

**Boundary:** The phase counters are inconsistent, a stable speed-up is not proven; the chosen NLL got slightly worse in the same way. The common start contains only SFT weights, the historical optimizer/RNG are not saved.

**Mathematical link:** From the described code, not a quote of the book: log p_ref(y|x) is constant for identical x,y and a frozen reference; log p_policy(y|x) changes after a step and cannot be replaced by such a cache.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L179-L187)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report.md)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/candidate.md)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report-for-user.md)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/pair-summary.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/pair-summary.json)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/common/preparation.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/common/preparation.json)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/A/arm-result.json)
- [experiments-v2/RP01-MICRO/N61-REF-CACHE/results/B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/B/arm-result.json)

<a id="c-retention-m1-01"></a>
## C-RETENTION-M1-01: Merge the route features at a new lesson

**Stage:** memory, representation. **Result:** Retention of the acquired. **Ground:** summary study.

A new paraphrase supplements the input features of the route instead of fully replacing the old ones. The system keeps the former right answer and acquires a new variant of the query.

**Measurement:** After the new lesson A 3/4, B 4/4 right; input features A 8 → 8, B 8 → 12. In A one former right answer became wrong, which the overall share of 3/4 hides.

**Boundary:** The memory grows with new paraphrases. Contradicting corrections are not checked: the merge can keep outdated features.

**Mathematical link:** From the described code, not a quote of the book: w_new(token)=max(w_old(token),w_lesson(token)); a former input feature does not disappear because of its absence in the next lesson.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L188-L194)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report.md)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/candidate.md)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report-for-user.md)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/A/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/A/raw-answers.json)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/raw-answers.json)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/A/states.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/A/states.json)
- [experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/states.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/states.json)

<a id="c-t-train-context-01"></a>
## C-T-TRAIN-CONTEXT-01: Pass the part-of-speech context into the dictionary entry

**Stage:** representation, memory, knn. **Result:** Quality growth on the panel. **Ground:** summary study.

Two dictionary entries get a distinguishing part-of-speech context. The already existing reader was able to choose different meanings of the word book when this context is really written.

**Measurement:** On 4 queries A 2/4, B 4/4; on 3 unique inputs A 1/3, B 3/3. The price: 4 additional POS values and +1024 allocated bytes after training.

**Boundary:** Q1 and Q3 repeat one input. The loss of context by the real product writer is not proven; full phrases, other words, noisy POS and the benefit of KNN voting are not checked.

**Mathematical link:** From the described code, not a quote of the book: Different meanings cannot be stably distinguished by an identical input vector; adding the POS context makes the observed representations different.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L195-L201)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/candidate.md)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report-for-user.md)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/A/raw.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/A/raw.json)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/stages.txt](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/stages.txt)

<a id="c-e-sft-response-mask"></a>
## C-E-SFT-RESPONSE-MASK: Train only the answer through the SFT mask

**Stage:** dpo, backprop, pipeline. **Result:** Benefit not shown. **Ground:** primary report.

The mask excluded the contribution of the query to the SFT loss, keeping the original denominator and graph. On the already saturated common start almost no useful signal remained, while the imported moments continued to move the weights.

**Measurement:** Loss 0.0061 against 0.000042; NLL of the answers 0.000156 → 0.000159 and 0.000160 → 0.000164, the margin got worse on 3/4 of the tasks. A separate preparation of the common start: 1000 steps, teacher-forced exact rows 0/2 → 2/2.

**Boundary:** The mask gave no benefit on this start, the resources are almost the same. Free generation is unreadable; the result does not prove that response masking is useless in general.

**Mathematical link:** From the described code, not a quote of the book: L=−Σ_t mask_t·log p(y_t|prefix_t)/(T−1); with an almost zero new gradient the old AdamW moments still influence the step.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L202-L210)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/candidate.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/candidate.md)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report-for-user.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report-for-user.md)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/pair-summary.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/pair-summary.json)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/A/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/A/metrics.json)
- [experiments-v2/RP01-MICRO/MS01/results/attempt-0001/B/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MS01/results/attempt-0001/B/metrics.json)

<a id="c-e-sft-moment-continuity"></a>
## C-E-SFT-MOMENT-CONTINUITY: Carry the AdamW moments between lessons

**Stage:** optimizer, state, lora. **Result:** Retention of the acquired. **Ground:** raw and code.

A new training session gets not only the weights, but also the AdamW moments with the step number. On two competing lessons this kept a small error and the preference, which got worse with a clean optimizer.

**Measurement:** With the same start the L2 of the second update A 0.2299684 against B 0.0179196; NLL D-T1 0.00015603148 → A 0.00031151573 / B 0.0001555981. D1: +0.02023 → A −0.04153 / B +0.02803; 33/33 right tokens in both.

**Boundary:** One A/B and two competing rows; full free mastery of the task is not established. m,v,t are carried together, therefore everything cannot be attributed to the second moment alone; the price is 426 788 bytes and 1.40 ms per boundary.

**Mathematical link:** From the described code, not a quote of the book: AdamW: m←β₁m+(1−β₁)g, v←β₂v+(1−β₂)g², Δw=−η·m̂/(√v̂+ε). After a full reset the first step gives m̂=g and v̂=g², that is, approximately −η·sign(g), even with a small residual g, if |g|≫ε.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L211-L217)
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md)
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/metrics.json)
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/B/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/B/metrics.json)
- [04.TrainingLoop/Optimizers/AdamW.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/04.TrainingLoop/Optimizers/AdamW.cs#L72-L106)
- [35.ExperimentsV2/Experiments/Rp01Micro/MC01/Common/ContinuousLearning/MC01ConsumerBridge.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/Rp01Micro/MC01/Common/ContinuousLearning/MC01ConsumerBridge.cs#L198-L319)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md)
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/metrics.json)
- [experiments-v2/RP01-MICRO/MC01/results/attempt-0001/B/metrics.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/B/metrics.json)
- [04.TrainingLoop/Optimizers/AdamW.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/04.TrainingLoop/Optimizers/AdamW.cs)
- [35.ExperimentsV2/Experiments/Rp01Micro/MC01/Common/ContinuousLearning/MC01ConsumerBridge.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/Rp01Micro/MC01/Common/ContinuousLearning/MC01ConsumerBridge.cs)

<a id="c-e-dpo-valid-length"></a>
## C-E-DPO-VALID-LENGTH: Remove the right padding separately for each DPO side

**Stage:** dpo, attention, pipeline. **Result:** Lower costs. **Ground:** primary report.

Chosen and rejected are executed by their own actual length instead of a common length with empty positions. The active targets and masks are kept, while the extra work on the right padding disappears.

**Measurement:** 60 empty positions of 616 removed (−9.7%); allocations −7.75%. Loss, margin, active logits and gradient norms matched within the given tolerance.

**Boundary:** The final weights are not bitwise equal; peak +27% in one launch. A causal speed-up and an improvement of quality on new queries are not proven.

**Mathematical link:** From the described code, not a quote of the book: With a causal mask the future right padding positions do not take part in the probability of the preceding active token; removal is admissible if the prefix, the positions and the target mask are kept.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L218-L224)
- [experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md)

<a id="c-kh-cost-01"></a>
## C-KH-COST-01: Parse the training C# text once

**Stage:** representation, labeling, knn. **Result:** Lower costs. **Ground:** summary study.

One syntax tree is used both for the training label and for the feature vector. The repeated parse disappeared, while the labels, features and answers remained the same.

**Measurement:** Allocations −38 376 bytes, preparation −39.567 ms. Both arms learned from 0/4 to 4/4 against 2/4 for the constant answer; labels and features are bitwise equal.

**Boundary:** One launch per arm, CPU higher by one step of the counter. The quality improvement after the lessons is common to A and B, not an effect of removing the second parse.

**Mathematical link:** From the described code, not a quote of the book: An identical Parse(source) gives one and the same tree for both functions; reuse does not change the computed φ(x) and y.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L225-L231)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/KH-COST-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/KH-COST-01/report.md)

<a id="c-kh-ext-01"></a>
## C-KH-EXT-01: Count the fit pairs before clearing the method memory

**Stage:** pipeline, knn, state. **Result:** Retention of the acquired. **Ground:** summary study.

Before the memory is replaced, the number of really fit neighbouring pairs of methods of one file is counted. A set of several unrelated methods no longer passes admission and does not erase already learned answers.

**Measurement:** 4 methods from different files give 0 fit pairs: A lost 4/4 former right answers, B kept 4/4. The admission is more expensive by 0.358 ms.

**Boundary:** Sets with 1–3 fit pairs are also rejected. This is retention of what was learned earlier, not acquisition of a new skill on an empty set of pairs.

**Mathematical link:** From the described code, not a quote of the book: The number of methods does not equal the number of pairs with the same FileId and a consecutive IndexInFile; exactly the set of inputs of the trainer should be checked.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L232-L238)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/KHE/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KHE/results/report.md)

<a id="c-dpo-tokenizer-snapshot-01"></a>
## C-DPO-TOKENIZER-SNAPSHOT-01: Make one closed snapshot of the tokenizer per preparation

**Stage:** tokenizer, dpo, state. **Result:** Lower costs. **Ground:** summary study.

The preparation of several pairs lazily creates one immutable snapshot of the tokenizer after the initial checks. The pairs use the same snapshot, and with a tokenization observer it is reset.

**Measurement:** Copies 2 → 1; allocations −471 336 bytes (−11.88%). Fingerprints, lengths, loss, margin, weight shift and final weights matched bitwise.

**Boundary:** Preparation +374.8 ms and CPU +125 ms on one call. On one pair there is no saving; the correctness depends on the lifetime and the immutability of the snapshot.

**Mathematical link:** From the described code, not a quote of the book: An identical tokenizer state defines an identical mapping text→token IDs; the number of copies of the state must not change this mapping.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L239-L245)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/TS01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/TS01/results/attempt-0001/report.md)

<a id="c-gradb-locality-01"></a>
## C-GRADB-LOCALITY-01: Traverse the right gradient of the matrix multiplication by rows

**Stage:** backprop. **Result:** Lower costs. **Ground:** primary report.

The order of the nested loops of the gradient calculation is changed in order to read neighbouring memory elements in a row. The number of arithmetic operations and the result of training are preserved.

**Measurement:** 46 calls and 123 420 672 multiply-adds; the section 558.9 → 209.1 ms and 570.5 → 224.4 ms (−62.6% and −60.7%). The final weights are bitwise equal; allocations +32 456 bytes.

**Boundary:** Two measured updates, one launch per arm; other matrix shapes are not checked. A local speed-up of the section does not equal a proven speed-up of the whole system.

**Mathematical link:** From the described code, not a quote of the book: For Y=XW the gradient is dW=Xᵀ·dY; what changes is the traversal of one and the same sum over the indices, with the order of accumulation of each element kept.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L246-L252)
- [experiments-v2/RP01-MICRO/KGB/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KGB/results/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/KGB/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KGB/results/report.md)

<a id="c-rms-coord-alloc-01"></a>
## C-RMS-COORD-ALLOC-01: Compute the broadcast index without a temporary array

**Stage:** normalization, backprop. **Result:** Lower costs. **Ground:** primary report.

The coordinate of the second factor is computed by division and remainder, without an array of coordinates for each element. The values, the shape checks, the graph and the backward pass remain the same.

**Measurement:** 4 steps: allocations −1 290 240 bytes (−9.46%); weights, loss, answers and ranks matched bitwise. Time +12.9 ms, CPU +15.7 ms.

**Boundary:** This is a saving of allocations, not a proven speed-up. The peak of the process is higher by 176 128 bytes; the measurement lasts about 80 ms.

**Mathematical link:** From the described code, not a quote of the book: For an axis of size 1 broadcast always chooses coordinate 0; computing the same address by arithmetic keeps a_i·b_map(i).

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L253-L259)
- [experiments-v2/RP01-MICRO/RMS01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/RMS01/a001/results/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/RMS01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/RMS01/a001/results/report.md)

<a id="c-bpe-weighted-chunks-01"></a>
## C-BPE-WEIGHTED-CHUNKS-01: Store unique BPE pieces with multiplicity

**Stage:** tokenizer. **Result:** Lower costs. **Ground:** primary report.

A repeated piece of text is represented by one list of tokens and the number of repeats. The counting of pairs takes the multiplicity into account, therefore the vocabulary and the exam splitting remain the same with less work.

**Measurement:** Code-doc: 663 → 37 representatives, allocations 3 926 152 → 767 328; EN→RU: 471 → 27, 2 907 816 → 567 672. In both profiles −80.5%, identical trained states and outputs.

**Boundary:** On an almost unique corpus there may be no gain. This is preserving the result of tokenization with lower costs, not a measured improvement of the quality of translations.

**Mathematical link:** From the described code, not a quote of the book: Σ_occurrences n_s(pair)=Σ_unique_s multiplicity(s)·n_s(pair); with the order of first appearance preserved, the frequencies and the choice of the merge coincide.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L260-L266)
- [experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report.md)

<a id="c-wiki-features-once-01"></a>
## C-WIKI-FEATURES-ONCE-01: Build the features of a wiki lesson once for all epochs

**Stage:** representation. **Result:** Lower costs. **Ground:** summary study.

The features of each training row are computed before the loop of epochs and reused in 18 epochs. The order of updates and the trained state do not change.

**Measurement:** Allocations −1 170 784 bytes (−88.6%); time −54.6% in this pair. Both arms 0/4 → 4/4, the state and the confidences are bitwise equal.

**Boundary:** One launch per arm, CPU below the step of the counter. The cache is local to the call and does not create an additional gain in quality.

**Mathematical link:** From the described code, not a quote of the book: If φ(x) does not depend on the epoch or the current weights, computing φ(x) once is equivalent to building it again before the same updates.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L267-L273)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/WC01/results/attempt-001/report.ru.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/WC01/results/attempt-001/report.ru.md)

<a id="c-method-knn-target-scope-01"></a>
## C-METHOD-KNN-TARGET-SCOPE-01: Do not mix the method body with nested functions in the target label

**Stage:** labeling, representation, knn. **Result:** Quality growth on the panel. **Ground:** summary study.

For the target next method the features are collected only in the scope of the outer method. The bodies of local functions and lambdas are no longer attributed to it when choosing the training category.

**Measurement:** After training A 2/4, B 4/4 right; target queries 0/2 → 2/2, two outer controls preserved. Allocations during training +1024 bytes.

**Boundary:** The input side of the pair, the Jaccard distance and k do not change. Called local functions were not checked, therefore the boundary of applicability remains narrow.

**Mathematical link:** From the described code, not a quote of the book: The definition of the target y of the next method changes; KNN looks for the same neighbours, but learns on the category of the corresponding syntactic scope.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L274-L280)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/report.md)

<a id="c-ast-sib-cache-01"></a>
## C-AST-SIB-CACHE-01: Cache the positions of neighbouring AST nodes

**Stage:** representation, knn. **Result:** Lower costs. **Ground:** summary study.

The position and the number of neighbouring nodes are computed once for each parent of the tree. The cache lives only inside the training on one tree, while the features and answers remain the same.

**Measurement:** Memory 0 → 5122 and 0 → 4106 pairs; 16 answers and the state fingerprints matched. Allocations −93.6% on the wide tree and −13.3% on the narrow one.

**Boundary:** The facade TrainStructuralKnn requires a separate integration. No new quality of answers is obtained by this factor; the results refer to two tree shapes.

**Mathematical link:** From the described code, not a quote of the book: For an unchanged tree position(node,parent) and childrenCount(parent) are constant; the cache returns the same components of φ(node).

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L281-L287)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/AST01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AST01/results/attempt-0001/report.md)

<a id="c-ng01"></a>
## C-NG01: Do not confuse a numerical pattern with a null check

**Stage:** labeling, knn. **Result:** Quality growth on the panel. **Ground:** summary study.

A direct numerical comparison of an int parameter is no longer counted as protection against a null reference. The labeller stops hiding the needed advice about null, keeping the other conditions and features.

**Measurement:** Training labels 9/12 → 12/12 right; the target answer 0/1 → 1/1, three controls preserved. Memory in both arms 12 rows; allocations −1424 bytes.

**Boundary:** The binding of a check to a concrete receiver, the dominance of a check and composite patterns are not solved. A narrow class of direct comparisons of non-nullable int is measured.

**Mathematical link:** From the described code, not a quote of the book: A predicate about a numerical int does not establish the non-emptiness of another reference object; therefore it must not give the label "protection against null already exists".

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L288-L294)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/NG01/r/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/NG01/r/attempt-0001/report.md)

<a id="c-bpe-realized-merge-count-01"></a>
## C-BPE-REALIZED-MERGE-COUNT-01: Choose a BPE pair by the number of executable replacements

**Stage:** tokenizer. **Result:** Gain with a loss. **Ground:** primary report.

In a series of identical tokens only the non-overlapping replacements that MergeChunk will really perform are counted. On a small corpus a different merge was chosen, useful for lambdas, but worse for comments.

**Measurement:** Vocabulary 256 → 257: A learns //, B learns =>. Training corpus 27 → 24 against 27 → 23; lambda 12 → 12 against 12 → 9; comment 9 → 5 against 9 → 9; the whole panel A 20 tokens, B 21.

**Boundary:** Only one merge; vocab320 and the KNN chain are not checked. This is a compromise between profiles, not a proof of an error of standard BPE.

**Mathematical link:** From the described code, not a quote of the book: For a series of length L there are L−1 neighbouring identical pairs, but MergeChunk with step 2 will perform floor(L/2) replacements; the criterion of choosing the pair changes.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L295-L301)
- [experiments-v2/RP01-MICRO/BR01/r/0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BR01/r/0001/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/BR01/r/0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BR01/r/0001/report.md)

<a id="c-grad-accum-copy-01"></a>
## C-GRAD-ACCUM-COPY-01: Remove the extra copy of the first gradient contribution

**Stage:** backprop. **Result:** Lower costs. **Ground:** primary report.

The first gradient contribution is passed to the Tensor constructor without an outer ToArray. The inner protective copy remains, and the following contributions are summed as before.

**Measurement:** One DPO update: 1 847 691 280 → 1 761 735 608 bytes (−85 955 672; −4.65%). Weights, loss, margin and the training panel matched bitwise.

**Boundary:** GC 110/10/4 → 114/14/8; the retained memory right after the step is higher by 28 461 768 bytes, after a full collection the difference is 1560. Multi-step throughput is not checked.

**Mathematical link:** From the described code, not a quote of the book: At the first contribution Grad=copy(g), then Grad+=g_next; removing the second identical copy does not change the sum of the derivatives.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L302-L308)
- [experiments-v2/RP01-MICRO/AGC1/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AGC1/results/report.md)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/AGC1/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AGC1/results/report.md)

<a id="c-frozen-broadcast-map-01"></a>
## C-FROZEN-BROADCAST-MAP-01: Do not build a reverse map for a frozen broadcast

**Stage:** backprop, normalization. **Result:** Lower costs. **Ground:** summary study.

If both factors do not require a gradient, only the forward multiplication is performed, without a table of indices for the backward pass. The branch with trainable inputs remains the same.

**Measurement:** 1 847 680 544 → 1 837 788 968 allocated bytes (−9 891 576; −0.535%); 40 frozen calls. The final weights, loss and answers are bitwise equal.

**Boundary:** Step +201.3 ms, CPU +1640.6 ms and more GC in one cold launch; a speed-up is not established. Long sequences and multi-step training are not checked.

**Mathematical link:** From the described code, not a quote of the book: The forward result a_i·b_map(i) is the same; if both RequiresGrad=false, the map table for a future backward pass is not used.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L309-L315)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/FBM1/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/FBM1/results/report.md)

<a id="c-vt-apostrophe-01"></a>
## C-VT-APOSTROPHE-01: Keep an apostrophe inside a term of the checker

**Stage:** labeling, memory. **Result:** Gain with a loss. **Ground:** summary study.

The parse of a remark extracts the whole term from the exact frame expected, including the inner apostrophe. The checker learned the whole term brother's, but the literal rule started to reject admissible variants.

**Measurement:** Keeping the term A 1/2, B 2/2; false acceptances 2/3 → 0/3, possessive forms 2/4 → 4/4. False refusals 0/5 → 2/5, overall accuracy 6/8 in both.

**Boundary:** In the original experiment ASCII brother's is expected; the admissible typographic brother’s and a paraphrase are rejected. The generator, the full translation flow and other languages are not checked.

**Mathematical link:** From the described code, not a quote of the book: Keeping the whole string label removes the parsing error; literal equality of terms is not equivalent to semantic equivalence of a translation.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L316-L322)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/QVA01/results/a01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/QVA01/results/a01/report.md)

<a id="c-rms-row-reduce-01"></a>
## C-RMS-ROW-REDUCE-01: Sum the last axis by direct reading of the row

**Stage:** normalization. **Result:** Lower costs. **Ground:** summary study.

For a suitable tensor shape the sum of the last axis is read sequentially without coordinate arrays. The order of addition is preserved, the other shapes use the former path.

**Measurement:** 4 updates: 13 640 016 → 12 984 816 bytes (−655 200; −4.8%). Loss, weights, optimizer step 404 and 16×256 logits are bitwise equal.

**Boundary:** Peak +245 760 bytes; the observed reduction of time of one cold pair does not establish causality. Other shapes, DPO and inference without training are not checked.

**Mathematical link:** From the described code, not a quote of the book: mean(x)=Σ_k x_k/D; the computation of the address of x_k changes, but not the order of the sum, the divisor D or the backward pass.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L323-L329)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/RD01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/RD01/a001/results/report.md)

<a id="c-attn-transpose-strides-01"></a>
## C-ATTN-TRANSPOSE-STRIDES-01: Permute the axes of the attention heads by direct addressing

**Stage:** attention, backprop. **Result:** Lower costs. **Ground:** summary study.

For the exchange of the second and the third axes of a four-dimensional tensor the address is computed arithmetically. The values themselves and the order of the permutation are kept, therefore the attention function does not change.

**Measurement:** 4 steps: 13 640 016 → 12 457 296 bytes (−1 182 720; −8.67%); on reads −645 120 bytes. Losses, parameters, optimizer and logits are bitwise equal.

**Boundary:** Training time +4.26 ms, CPU +31.25 ms in one cold pair. Other ranks, axes, lengths, inference without training and DPO are not checked.

**Mathematical link:** From the described code, not a quote of the book: T[b,a,c,d]→T′[b,c,a,d] is the same permutation of indices; the matrix of attention probabilities and its formula do not change.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L330-L336)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/AT01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AT01/a001/results/report.md)

<a id="c-json-options-reuse-01"></a>
## C-JSON-OPTIONS-REUSE-01: Reuse the JSON settings for lessons

**Stage:** pipeline, memory. **Result:** Lower costs. **Ground:** summary study.

The Executor uses one immutable set of JSON settings instead of creating a new one for each lesson. The parse and the learned translation memory remain the same, while there are fewer service objects.

**Measurement:** 8 lessons: 873 496 → 334 336 bytes (−539 160; −61.7%). Memory 0 → 8 exact correspondences, 16 phrases and 24 triples; both arms 19/24 right, the answers matched.

**Boundary:** Three edge answers were wrongly accepted in both arms; peak +1 703 936 bytes. A speed-up of one cold pair is not established, the other training paths are not checked.

**Mathematical link:** N/A: an identical parser configuration is reused; the mathematical model and the content of the lessons do not change.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L337-L343)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/JO1/a001/result/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/JO1/a001/result/report.md)

<a id="c-dpo-shifted-context-01"></a>
## C-DPO-SHIFTED-CONTEXT-01: Check the capacity by the shifted DPO input

**Stage:** dpo, pipeline. **Result:** Mechanics without mastering the task. **Ground:** summary study.

For predicting the next token the input contains all tokens except the last one, while the targets are kept in full. The corrected admission allowed executing a borderline lesson, but the needed final digits were not learned.

**Measurement:** Length 65 with a window of 64: A refuses twice and makes 0 updates, B 200. At length 64 the log-probs are identical, 224 gradient components within 3·10⁻⁷; exact answers 0/2 → 0/2.

**Boundary:** The training target is open, despite the change of four adapters. The equivalence is confirmed only on the assigned control lesson.

**Mathematical link:** From the described code, not a quote of the book: The input x₀…x_{T−2} predicts the targets x₁…x_{T−1}; the necessary condition of capacity is T−1≤contextLength with T≥2.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L344-L350)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/SC01/results/attempt-0001/report.ru.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/SC01/results/attempt-0001/report.ru.md)

<a id="c-identity-train-index-01"></a>
## C-IDENTITY-TRAIN-INDEX-01: Replace the search of a training record by an additional set of keys

**Stage:** memory, state. **Result:** Benefit not shown. **Ground:** summary study.

For checking already learned rows a separate set of keys is added instead of looking through the log. At the measured size the cost of creating and restoring the index exceeded the saving of four checks.

**Measurement:** The quality is the same: 11/24 → 19/24, all 96 answers are equal. Restoration 4 149 032 → 4 187 984 bytes (+0.94%); training 483 816 → 492 016 (+1.69%).

**Boundary:** 512 preparatory presentations, where the log grows, are not included in the A/B. The negative result refers to this size and does not prove the absence of benefit on a large log.

**Mathematical link:** From the described code, not a quote of the book: An asymptotic cheapening of the search does not remove the cost of building the additional index; with four queries it turned out greater than the benefit.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L351-L357)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/IDX01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/IDX01/a001/results/report.md)

<a id="c-silu-sigmoid-reuse-01"></a>
## C-SILU-SIGMOID-REUSE-01: Reuse the sigmoid denominator in SiLU

**Stage:** activation, backprop. **Result:** Gain with a loss. **Ground:** summary study.

In the training branch the sigmoid denominator is kept, so as not to compute the exponential again in the backward pass. The values and gradients matched, but additional memory was needed.

**Measurement:** 4 updates: 22.1668 → 19.9589 ms (−9.96%); +59 232 bytes. Four losses, 896 weights, 7384 bytes of optimizer and 2048 logits are bitwise equal.

**Boundary:** One run A→B; the size of the speed-up is overstated relative to the price of the removed exponentials, only the observed direction is confirmed. Inference without training was not checked.

**Mathematical link:** From the described code, not a quote of the book: SiLU(x)=xσ(x), the derivative σ(x)+xσ(x)(1−σ(x)); σ=1/(1+exp(−x)), therefore the same saved denominator gives the same formula.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L358-L364)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1/report.md)

<a id="c-hnsw-query-norm-reuse-01"></a>
## C-HNSW-QUERY-NORM-REUSE-01: Compute the norm of an HNSW query once

**Stage:** knn, retrieval. **Result:** Benefit not shown. **Ground:** summary study.

When traversing the graph the norm of the unchanged query is computed once and used in comparisons. On a graph of eight nodes the reduction of repeated computations gave no measured benefit.

**Measurement:** Norm constructions 56 → 14; all 24 answers and confidences are equal. Exact 8/8, close 3/3, composite 0/8, edge 0/5; time 3.1809 → 3.9071 ms, +56 bytes.

**Boundary:** The causality of the time difference is rejected: a stage without comparisons slowed down similarly, the warm panel gave the opposite sign. Large graphs are not checked.

**Mathematical link:** From the described code, not a quote of the book: cos(q,x)=(q·x)/(||q||·||x||): ||q|| is constant for one query, but saving arithmetic does not guarantee a smaller full cost on a small graph.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L365-L371)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/HNQ01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/HNQ01/results/report.md)

<a id="c-identity-m1-01"></a>
## C-IDENTITY-M1-01: Search for the plan body only inside the chosen route

**Stage:** retrieval, memory, knn. **Result:** Quality growth on the panel. **Ground:** summary study.

After the choice of the route, the search for a ready plan body is limited to the same route. This removed the output of a foreign body under the right title with an unchanged trained memory.

**Measurement:** Right answers A 2/3, B 3/3, no losses; the last search allocated 22 208 bytes less. The trained states and the training receipts matched.

**Boundary:** Without the filter a constant price of +8 bytes appears. The time difference of the first training +8.2 ms is not attributed to the factor; the panel is small.

**Mathematical link:** From the described code, not a quote of the book: argmax similarity(query,candidate) is taken over the candidates with the flowRef of the chosen route; incompatible, although similar, bodies are excluded.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L372-L378)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/report.md)

<a id="c-kn-router-learned-key-01"></a>
## C-KN-ROUTER-LEARNED-KEY-01: Normalize technology names identically at training and at query

**Stage:** representation, retrieval, memory. **Result:** Quality growth on the panel. **Ground:** summary study.

The reader replaces C# with csharp and .NET with dotnet in the same way as the writer of the training profile. Already learned keys started to be found in the user query without a change of the memory.

**Measurement:** Right routes 2/4 → 4/4, refusals 2 → 0, wrong 0. Confidence of C# .NET: 0.200 → 0.440 with a threshold of 0.40; the memory is the same, 426 bytes.

**Boundary:** The price of the two replacements is not measured reliably. The training time difference does not belong to the factor, since the training of the arms is the same.

**Mathematical link:** From the described code, not a quote of the book: The agreement φ_train(text)=φ_query(text) for identical names prevents an artificial mismatch of keys; the threshold and the evaluation rule are kept.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L379-L385)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/KR01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KR01/results/report.md)

<a id="c-pos-query-set-once-01"></a>
## C-POS-QUERY-SET-ONCE-01: Build the set of POS pairs of a query once

**Stage:** representation, knn. **Result:** Lower costs. **Ground:** summary study.

The set of pairs of neighbouring POS labels of the query is built once before the comparison with all lessons. The distances and the voting do not change, therefore the answers of the memory are preserved.

**Measurement:** Memory 0 → 128 rows; 28/32 right in both arms, all 64 answers are equal. Reading allocations 3 050 752 → 1 799 040 bytes (−41%); time 20.5 → 16.1 ms.

**Boundary:** 26 of 32 exam rows occur verbatim in training, therefore a transfer of the skill is not proven. The time is measured by one pair of runs.

**Mathematical link:** From the described code, not a quote of the book: With a fixed query the set Q is the same for all candidates; reuse keeps the intersection and the union in the computation of the distance.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L386-L392)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md)

<a id="c-file-static-receiver-01"></a>
## C-FILE-STATIC-RECEIVER-01: Do not require a null check for a static field

**Stage:** labeling, knn. **Result:** Quality growth on the panel. **Ground:** summary study.

The labeller excludes an access to a field that Roslyn determined as static from the feature of access to the receiver. There are fewer false advices about null, but the labelling got substantially more expensive.

**Measurement:** Right answers 7/11 → 10/11, false null requirements 4 → 1; 3 assigned labels changed. Labelling 9.88 → 916.02 ms and 85 000 → 3 329 632 bytes.

**Boundary:** The whole gain is obtained on trained rows. The collision control is still wrong, since the input features do not see static; the price of semantic analysis is large.

**Mathematical link:** From the described code, not a quote of the book: An access to a static field does not require a non-empty receiver instance; such an operation by itself does not justify the label "add a null check".

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L393-L399)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/FSR01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/FSR01/a001/results/report.md)

<a id="c-rms-mean-backward-01"></a>
## C-RMS-MEAN-BACKWARD-01: Compute the address of the backward averaging by division

**Stage:** normalization, backprop. **Result:** Lower costs. **Ground:** summary study.

For averaging over the last kept axis the address of the incoming gradient is obtained by division of the flat index. Two temporary coordinate arrays disappear, while the factor and the accumulation of the gradient remain the same.

**Measurement:** 4 updates: 13 642 496 → 12 782 336 bytes, −860 160 = 21 504×40 bytes. Training matched bitwise; time 74.021 → 77.774 ms.

**Boundary:** A speed-up is not claimed. Only the guarded branch of consistent shapes is optimized; the other shapes keep the common code.

**Mathematical link:** From the described code, not a quote of the book: For mean over D elements each gets upstream/D; srcFlat//D chooses the same upstream with the last axis kept.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L400-L406)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/MB01/a001/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MB01/a001/results/report.md)

<a id="c-sft-exp-reuse-01"></a>
## C-SFT-EXP-REUSE-01: Reuse the softmax exponentials in the SFT gradient

**Stage:** backprop, pipeline. **Result:** Lower costs. **Ground:** summary study.

The exponentials are remembered when summing the denominator and then used in the gradient loop. The repeated computation disappears while the order of summation and all training results are kept.

**Measurement:** Over 4 updates 35 840 of 71 680 exponentials are removed; time 39.647 → 27.281 ms, on warm updates −1.245 ms. Training matched bitwise; the calculated addition is 4192 bytes.

**Boundary:** One pair with a rigid order, the overall difference is overstated by the cold start; the memory addition is not resolved by the measured spread. The start has only 3/40 right characters, there is no gain in accuracy from the factor.

**Mathematical link:** From the described code, not a quote of the book: pᵢ=eᵢ/Σⱼeⱼ, eᵢ=exp(zᵢ−max z); for cross-entropy ∂L/∂zᵢ=pᵢ−tᵢ, therefore the same eᵢ can be used in both loops.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L407-L413)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/report.md)

<a id="c-parent-adoption-01"></a>
## C-PARENT-ADOPTION-01: Accept and automatically find the full trained bundle

**Stage:** state, pipeline. **Result:** Partial training/transfer. **Ground:** summary study.

A verified candidate is accepted as a full bundle of weights, moments, step, vocabulary and randomness. The discovery chooses the last accepted bundle by the order of acceptance and really finds the trained start.

**Measurement:** The chosen bundle 1 → 2, AdamW step 0 → 1000; NLL of the training answers 6.689562 → 4.766696, rank 139.300 → 51.825, right characters 0/40 → 3/40.

**Boundary:** Full answers 0/2 in both arms, the exam and the control did not improve. This is a partial trained start and a mechanism of choosing an artefact; a transfer into the product is not done.

**Mathematical link:** N/A: the life cycle and the choice of the saved state are changed, not the training formula. The step number does not replace the order of acceptance of an artefact.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L414-L420)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/PA01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PA01/results/report.md)

<a id="c-n63-ingress-length-learned-01"></a>
## C-N63-INGRESS-LENGTH-LEARNED-01: Admit short repeated lessons from a trained start

**Stage:** pipeline, state. **Result:** Partial training/transfer. **Ground:** summary study.

A long row is set aside before the call of the trainer, and each presentation gets a unique number in the origin of the source. From the common trained parent this allowed executing the short lessons and slightly improving their tokens.

**Measurement:** A: refusal and 0 updates; B: 200 updates. Right characters 3/42 → 4/42, NLL 4.800814 → 4.727502; the rank of the control row got worse 96.52 → 100.97.

**Boundary:** Full answers 0/2, on the exam 0 right characters, 100 presentations of the long row stayed untrained. Two factors changed together: the admission and the uniqueness of the source.

**Mathematical link:** N/A: the admission and the distinction of presentations permit the execution of lessons, but by themselves do not guarantee a right full answer.

Sources:
- [docs/plans/replanning-possible-diffs/required-changes.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md#L421-L426)

Primary paths for checking (the presence of a link does not raise the stated level of checking):
- [experiments-v2/RP01-MICRO/N63IL/results-after-fix/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N63IL/results-after-fix/report.md)

<a id="m-e18-domain-knn"></a>
## M-E18-DOMAIN-KNN: E18: choose the domain of a query by predicates and neighbouring examples

**Stage:** representation, memory, knn. **Result:** Quality growth on the panel. **Ground:** raw and code.

A simple rule by keywords was compared with a memory of labelled predicates of the query: the five nearest examples by Jaccard vote for the domain. The choice of the task class improved, not free code generation; the positive May result should be explained by the historical implementation, since the late runner of the same name was changed.

**Measurement:** Run 2026-05-01-002: 33/40 → 38/40 (82.5% → 95%); 200 synthetic examples in total, 160 train and 40 validation.

**Boundary:** 25 templates with slots, without a split by independent families. The predicates are extracted by simple English groups of features; this is not a learned neural encoder. The historical code is checked at SHA530c1e0; the full identity of all old binaries is not restored.

**Mathematical link:** The formula from the algorithm: J(P,Q)=|P∩Q|/|P∪Q|; the class is the majority among the k=5 nearest. BOOK-FORMULAS B04 explains the dependence of similarity on features; the book does not prove the numerical gain of E18.

Sources:
- [35.ExperimentsV2/results/E18-DOMAIN-CLASSIFIER/results/run-2026-05-01-002.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E18-DOMAIN-CLASSIFIER/results/run-2026-05-01-002.json)
- [35.ExperimentsV2/Infrastructure/DomainClassifier.cs](https://github.com/lubochka/llm_mvp_core/blob/530c1e0581fa854574bd8608a7576a80236f2ebd/35.ExperimentsV2/Infrastructure/DomainClassifier.cs#L25-L67)
- [35.ExperimentsV2/Experiments/E18DomainClassifier.cs](https://github.com/lubochka/llm_mvp_core/blob/530c1e0581fa854574bd8608a7576a80236f2ebd/35.ExperimentsV2/Experiments/E18DomainClassifier.cs#L70-L95)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e22-dataset-knn"></a>
## M-E22-DATASET-KNN: E22: several data sets are chosen by separate votes

**Stage:** representation, labeling, memory, knn. **Result:** Quality growth on the panel. **Ground:** raw and code.

Instead of the three most frequent data sets, neighbouring training examples are chosen by predicates and vote separately for each set. Training keeps the examples with several labels; these labels are created by AutoLabel, therefore the agreement with this labelling is measured.

**Measurement:** Late run 2026-05-07-002: macro-F1 0.4709 → 0.5646; train 360, validation 90. F1: Generic 1.00; CSharp 0.99; TypeScript 0; BugFix 0.82; Orchestration 0.57; Tests 0.

**Boundary:** This is a mean F1, not a percentage of right free answers. Two classes have F1=0; the labels are automatic. The result of E22 does not mean that its trained object was used in E24 or in a concrete user Flow.

**Mathematical link:** The actual rule: y_j=1[Σ_{i∈N3(q)} y_ij ≥2]; the neighbours are determined by the distance 1−Jaccard. This is a formula of the code, not a theorem of the book; link to BOOK-FORMULAS B04.

Sources:
- [35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json)
- [22.AgentAlgorithms/Context/PredicateDatasetRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs#L25-L90)
- [35.ExperimentsV2/Experiments/E22DatasetRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E22DatasetRouter.cs)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e23-template-projection"></a>
## M-E23-TEMPLATE-PROJECTION: E23: selection of features before searching for a ready pattern

**Stage:** representation, retrieval, pipeline. **Result:** Quality growth on the panel. **Ground:** raw and code.

The input predicates are limited by the vocabulary of a fixed library, then the pattern with the maximal Jaccard is chosen. This is a selection of a ready pattern without training of neural weights; the comparison was made with a random choice of a pattern of the suitable stack.

**Measurement:** Run 2026-05-01-002: template match 6/56 → 56/56, a library of 14 patterns. A separate syntax-parse metric 96.4% → 100%.

**Boundary:** The expected template is built from the same predicates. The random baseline is weak, the A/B does not isolate a separate contribution of the projection. A parse without errors does not prove the execution of the program or the correctness of its meaning.

**Mathematical link:** BOOK-FORMULAS B05: with R=P∩V, N=P\V, T⊆V we have J(P,T)=|R∩T|/(|R∪T|+|N|), and after projection the denominator is without |N|. Each score does not decrease, but the right ranking of all candidates is not guaranteed; this is a conclusion from the code.

Sources:
- [35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-05-01-002.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-05-01-002.json)
- [35.ExperimentsV2/Experiments/E23Beautifier.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E23Beautifier.cs#L57-L155)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e24-attributed-routing"></a>
## M-E24-ATTRIBUTED-ROUTING: E24: a late gain of segmentation does not prove the benefit of a trained KNN

**Stage:** representation, retrieval, pipeline. **Result:** Quality growth on the panel. **Ground:** raw and code.

The early E24 worsened the noise indicator, but there exists a late positive receipt of the new path of segmentation and routing. In the runner that was read, PredicateDatasetRouter is trained, while a separate AttributedSegmentRouter is measured without passing this memory to it; a known ExistingDomain has priority.

**Measurement:** May1: noise 0.4121 → 0.5626, attribution 11/16. May7: noise 0.4121 → 0.125, attribution 12/16, passed=true.

**Boundary:** Only five fixed cases. Noise depends on the lengths, attribution checks the first word; a short wrong fragment can get noise=0. A gain of a narrow metric of the new path is established, not a causal effect of KNN training and not a preservation of the whole meaning.

**Mathematical link:** From the code: noise=max(0,1−|expected|/|actual|). BOOK-FORMULAS B09 gives the general idea of the dependence of the result on the changed state; the concrete absence of passing the trained object is established by the source trace, not by differentiation.

Sources:
- [35.ExperimentsV2/results/E24-ATTRIBUTED-ROUTER/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E24-ATTRIBUTED-ROUTER/results/run-2026-05-01-001.json)
- [35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E24-ATTRIBUTED-ROUTER/results/run-2026-05-07-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E24-ATTRIBUTED-ROUTER/results/run-2026-05-07-001.json)
- [35.ExperimentsV2/Experiments/E24AttributedRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E24AttributedRouter.cs#L28-L101)
- [23.SemanticCompilerAdapter/AttributedSegmentRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/23.SemanticCompilerAdapter/AttributedSegmentRouter.cs#L82-L100)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e25-pos-bigrams-pq01"></a>
## M-E25-POS-BIGRAMS-PQ01: E25/PQ01: a memory of POS patterns and a saving in reading the query

**Stage:** representation, memory, knn. **Result:** Partial training/transfer. **Ground:** raw and code.

The rule baseline is replaced by a memory of POS sequences with a vote of three neighbours over sets of neighbouring POS pairs. The late PQ01 showed that the quality gain of its panel belongs entirely to familiar sequences, and separately reduced memory allocations by building the set of the query once.

**Measurement:** E25: 11/32 → 28/32. In PQ01 familiar: 9/26 → 26/26, new: 2/6 → 2/6. With identical answers of A/B the allocations of the trained read: 3 050 752 → 1 799 040 bytes (−41.0%).

**Boundary:** E25 changes the whole combination of memory, features and classifier; a separate causality of the bigrams is not isolated. POS pairs do not store the whole sequence, the multiplicity or the gender. The PQ01 overlap and allocations are checked against the primary report; a family-heldout translation is not measured.

**Mathematical link:** B(x)={(p_i,p_{i+1})}, d=1−J(B(x),B(z)); then majority top3. BOOK-FORMULAS B06/Proposition5.15 explains the importance of distinguishability of order, but does not prove the success of these features. PQ01 keeps the same function, reusing the ready B(query).

Sources:
- [35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json)
- [12.SemanticCompiler/Translation/PatternClassifier.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/12.SemanticCompiler/Translation/PatternClassifier.cs#L22-L113)
- [35.ExperimentsV2/Experiments/E25PatternClassifier.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E25PatternClassifier.cs#L20-L47)
- [experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#pos).

<a id="m-e26-context-dictionary"></a>
## M-E26-CONTEXT-DICTIONARY: E26: the meaning of an ambiguous word is chosen by context

**Stage:** representation, memory, retrieval. **Result:** Quality growth on the panel. **Ground:** raw and code.

The baseline chose the highest-priority translation of a word, while the improved reader took into account the parts of speech on the left and on the right. A suitable entry is found by the minimal context penalty in a dictionary prepared in advance; this result checks the choice of a meaning, not the acquisition of new meanings by a neural network.

**Measurement:** Run 2026-05-01-003: disambiguation 6/15 → 15/15; hard cases 6/6.

**Boundary:** BuildDefault creates ready dictionary entries; the comparison does not prove DPO acquisition. The real code chooses the nearest entry with priority at a tie, not a vote of k entries. Only 15 given cases.

**Mathematical link:** From the code: y(q)=y_argmin_e d(context(q),context(e)); the context distance is a sum of explicit penalties. The book does not prove the correctness of the default dictionary; the general link with B04 is the importance of the representation for search.

Sources:
- [35.ExperimentsV2/results/E26-CONTEXTUAL-DICTIONARY/results/run-2026-05-01-003.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E26-CONTEXTUAL-DICTIONARY/results/run-2026-05-01-003.json)
- [35.ExperimentsV2/Experiments/E26ContextualDictionary.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E26ContextualDictionary.cs)
- [35.ExperimentsV2/Infrastructure/ContextualDictionary.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Infrastructure/ContextualDictionary.cs#L27-L112)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#context).

<a id="m-e27-structure-reorder"></a>
## M-E27-STRUCTURE-REORDER: E27: apply a scheme of word order known in advance

**Stage:** representation, pipeline. **Result:** Quality growth on the panel. **Ground:** raw and code.

The baseline leaves the words in their former places; the improved algorithm applies a fixed transformation by the already given SourcePattern and POS. This is a useful reuse of the scheme of order, but recognizing the scheme from raw text and learning new rules are not checked by this experiment.

**Measurement:** Run 2026-05-01-001: exact match 2/7 → 7/7. Seven cases, six structures; a separate IsSVO=4/7.

**Boundary:** POS and SourcePattern are given by hand in the cases. IMPERATIVE_VS removes a pronoun, therefore not all branches are permutations. The modern minimal E27 correction in TranslationTrainedUnits solves a different, narrower task.

**Mathematical link:** BOOK-FORMULAS B07: for a pure change of order Y=P_sX; for the whole implementation Y=T_s(X), since some branches remove elements. This is a conditional transformation with a correct input scheme, not a theorem about a universal grammar.

Sources:
- [35.ExperimentsV2/results/E27-PATTERN-REORDERER/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E27-PATTERN-REORDERER/results/run-2026-05-01-001.json)
- [35.ExperimentsV2/Experiments/E27PatternReorderer.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E27PatternReorderer.cs#L24-L112)
- [35.ExperimentsV2/Infrastructure/PatternReorderer.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Infrastructure/PatternReorderer.cs#L12-L84)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e33-stop-rule-no-gain"></a>
## M-E33-STOP-RULE-NO-GAIN: E33: a useful stop rule already solved the panel without a gain from KNN

**Stage:** representation, knn, pipeline. **Result:** Benefit not shown. **Ground:** raw and code.

A simple baseline and the enhanced classifier gave the same maximal accuracy in the saved panel. The status failed refers to the absence of the required gain; it does not cancel the usefulness of the already existing stop rule.

**Measurement:** Run 2026-05-01-002: binary accuracy 100% → 100%, false-continue 0 → 0, passed=false; runtime 0 → 8.9 ms.

**Boundary:** The generator repeats 13 fixed templates; the universality of the rule is not proven. The phrase in notes about +1% false_continue_reduction contradicts the main fields and is not used as a result.

**Mathematical link:** The elementary bound Acc≤1 explains why on a panel with baseline Acc=1 a gain is impossible. This is the arithmetic of the metric, not a proof of quality on all future cases.

Sources:
- [35.ExperimentsV2/results/E33-STOP-SIGNAL-DETECTOR/results/run-2026-05-01-002.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E33-STOP-SIGNAL-DETECTOR/results/run-2026-05-01-002.json)
- [35.ExperimentsV2/Experiments/E33StopSignalDetector.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E33StopSignalDetector.cs)
- [35.ExperimentsV2/Compatibility/StopSignalDetector.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Compatibility/StopSignalDetector.cs)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#evidence).

<a id="m-e40v2-trust-knn"></a>
## M-E40V2-TRUST-KNN: E40V2: trust levels by seven features of the source

**Stage:** representation, labeling, memory, knn. **Result:** Quality growth on the panel. **Ground:** raw and code.

The simple rule "internal or official" was compared with KNN over seven features, including CI, tests, freshness and relevance to the topic. Labels HIGH/MEDIUM/LOW are given by hand in 14 templates, which repeat in the sample; there is no input indicator confidence here.

**Measurement:** Run 2026-05-01-002: 14/21 → 21/21; train 79, validation 21; LOW 4/4, MEDIUM 8/8, HIGH 9/9.

**Boundary:** Synthetic repeated templates and a stratified split. The success does not prove the truth of an arbitrary web source or of a model answer. The baseline and k5 differ; "labels from confidence" is a wrong description of this E40V2.

**Mathematical link:** From the code: d(x,z)=sqrt(Σ_j(x_j−z_j)^2), top5 and a vote. BOOK-FORMULAS B04 explains the dependence of the decision on the metric and the features; there is no mathematical guarantee of real trust in a source.

Sources:
- [35.ExperimentsV2/results/E40V2-TRUST-SCORER/results/run-2026-05-01-002.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E40V2-TRUST-SCORER/results/run-2026-05-01-002.json)
- [35.ExperimentsV2/Experiments/E40TrustScorerV2.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs#L22-L140)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#selection).

<a id="m-e09-ast-structural-knn"></a>
## M-E09-AST-STRUCTURAL-KNN: E09: a structural AST neighbour and incomparable late denominators

**Stage:** representation, memory, knn. **Result:** Quality growth on the panel. **Ground:** raw and code.

Instead of the n-gram/co-occurrence baseline, the next ID of the node type is predicted by the nearest structural vectors: role, parents, depth and position. A small launch gave a small positive result; in a larger comparison the baseline and KNN were evaluated on different numbers of transitions.

**Measurement:** Tier1 2026-04-30-001: 33.68% → 34.72%, 968 nodes, 773 train pairs. Tier2: 24.13% → 35.07%, but the current runner gives the baseline 1123 transitions against KNN 499.

**Boundary:** The field BpeId in the runner is a file-local ID of SyntaxKind, not a BPE token of text. The late percentage is not a matched A/B. The small runtime 0.5 → 54 ms; quality and speed are different indicators. The full historical binary lineage is not restored.

**Mathematical link:** From the code: d(x,z)=Σ_j w_j δ_j(x_j,z_j), then the majority of top5. This is a weighted search over features, not softmax attention. The general mathematical link is BOOK-FORMULAS B04.

Sources:
- [35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-04-30-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-04-30-001.json)
- [35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-05-01-001.json)
- [35.ExperimentsV2/Experiments/E09StructuralKnn.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E09StructuralKnn.cs)
- [12.SemanticCompiler/Prediction/StructuralKnn.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/12.SemanticCompiler/Prediction/StructuralKnn.cs#L27-L35)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#structure).

<a id="m-p125-phrase-memory-ingress"></a>
## M-P125-PHRASE-MEMORY-INGRESS: P125 and ingress: the ready parts of a lesson must reach the translation memory

**Stage:** memory, retrieval, knn, pipeline. **Result:** Quality growth on the panel. **Ground:** raw and code.

Eight lessons write the exact, phrase and KNN memory that the ordinary Flow reads; the correspondences of parts are provided by the teacher in advance. The ingress correction stopped losing phrase_mappings, therefore the existing composer was able to assemble new combinations of familiar actions and objects; there are no neural updates here.

**Measurement:** P125 B: 0/24 → 19/24; control A without lessons 0/24, target-swapped C 13/24. Ingress: 11/24 → 19/24; composition 0/8 → 8/8. Exact=8, phrases=16, KNN triples=24, WordMaps=0.

**Boundary:** The student did not derive the alignment on its own. Actual inference: exact→phrase→word→KNN→fallback. Edges 0/5; wrongly accepted after ingress 1→3: a negation and a question turn into a command. Neither BPE, nor LoRA, nor a neural probability matrix is changed.

**Mathematical link:** Formalization of the code: M[s]=t; T(a,o)=M_action[a] || M_object[o] with a suitable scheme and all important parts preserved. BOOK-FORMULAS B09 explains the necessity of the link writer→state→consumer; this is not a neural gradient and not a theorem of the general correctness of translation.

Sources:
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/train.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/train.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/score-summary.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/score-summary.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/before/raw-outputs.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/before/raw-outputs.json)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/after/raw-outputs.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/after/raw-outputs.json)
- [27.TranslationDomain.Tools/Program.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain.Tools/Program.cs#L4442-L4469)
- [27.TranslationDomain.Tools/Program.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain.Tools/Program.cs#L4682-L4699)
- [27.TranslationDomain/TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain/TranslationTrainedUnits.cs#L264-L330)
- [27.TranslationDomain/TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain/TranslationTrainedUnits.cs#L404-L455)
- [27.TranslationDomain/TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain/TranslationTrainedUnits.cs#L798-L858)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#translation).

<a id="m-p25-cold-memory-restore"></a>
## M-P25-COLD-MEMORY-RESTORE: P25: restore the same translation memory in a new process

**Stage:** state, memory, pipeline. **Result:** Retention of the acquired. **Ground:** primary report.

A new process loaded the saved P125 snapshot through native LoadCheckpointAsync and executed ordinary queries without new lessons. The author's and the independent checks report the equality of the state and of all 24 product answers; both the right translations and the former errors are preserved.

**Measurement:** 24/24 answers matched; the quality stayed 19/24, accepted 22/24. Exact=8, phrases=16, KNN triples=24; training, lessons, neural updates=0.

**Boundary:** A is the saved observations, not a simultaneously live old process. Cold means a new process/owner, not a cleared OS file cache. Other snapshots, languages, long retention and tokenizer/corpus-hash rejection were not checked; the raw checkpoints were not compared anew by this pass.

**Mathematical link:** A conditional notation: D(E(M))=M ⇒ f(q,D(E(M)))=f(q,M) with the former consumer and the other conditions. This is an explanation of the restoration and a checkable equality of the state; not a new optimizer step.

Sources:
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/report.md)
- [docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/independent-review/review.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/independent-review/review.md)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#translation).

<a id="m-ttrain-context-acquisition"></a>
## M-TTRAIN-CONTEXT-ACQUISITION: T-TRAIN: new entries distinguish a book and a booking thanks to the POS context

**Stage:** representation, memory, retrieval. **Result:** Quality growth on the panel. **Ground:** raw and code.

Both versions wrote book→«книга» (a book) and book→«бронировать» (to book); in A the contexts are empty, in B the parts of speech on the left and on the right are kept. The reader and the code are the same: the distinguishing context changes the distances to the entries, therefore the former tie is resolved in favour of the needed meaning.

**Measurement:** Before training both 0/4; after A 2/4, B 4/4. By unique inputs 1/3 → 3/3, since one query is repeated. For A the distances are 2 and 2, for B on the checked contexts 0 and 3.

**Boundary:** One word, two meanings, ready POS arrays, three unique contexts. This is a nearest-entry dictionary; the field k is not used for voting. The loss of these fields by a concrete production caller is not established; grammar/gender and neural training are not measured.

**Mathematical link:** From the code: argmin_e d(C(query),C(entry)). A general logical consequence: identical φ(x) give an identical answer of one deterministic reader; new context coordinates make the two meanings distinguishable. B06 gives an analogous bound of the loss of information about order, not a theorem of this dictionary.

Sources:
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/A/raw.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/A/raw.json)
- [experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json)
- [35.ExperimentsV2/Experiments/Rp01Micro/TTrainContext/ContextualDictionary.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/Rp01Micro/TTrainContext/ContextualDictionary.cs#L68-L112)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#context).

<a id="m-e06-id-collision-metric"></a>
## M-E06-ID-COLLISION-METRIC: E06: the number 93.50% was an indicator of compressibility, not the accuracy of code

**Stage:** representation, pipeline. **Result:** Gain with a loss. **Ground:** raw and code.

E06 in 34.Experiments compares a character stream with a stream of AST types and writes a normalized compressibility indicator into the field accuracy. In 35.ExperimentsV2 the number E06 means PageRank: a short ID does not identify the mechanism, therefore the result must be searched by path, implementation and run.

**Measurement:** RESULT-E06-scale3: accuracy_pct 49.53 → 93.50, in fact a bpc proxy; bpeBpc=3.533, astBpc=0.4547. Time 24.9 → 716 ms, allocations 0.94 → 10.75 MB.

**Boundary:** The AST stream contains node.Kind(), losing names and literals. This is not a full lossless size of the source and not a probability of correct generation. The improvement of the proxy is accompanied by larger time and allocations; the two E06 must not be mixed.

**Mathematical link:** Source metric: accuracy_pct=100·clamp(1−bpc/7,0,1), and astBpc=CE_per_node·nodes_per_char. This is the definition of the computed proxy from the code; the formulas of the book do not turn it into an accuracy of prediction.

Sources:
- [experiments/results/RESULT-E06-scale3.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments/results/RESULT-E06-scale3.json)
- [34.Experiments/Experiments/E06AstRoslyn.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/34.Experiments/Experiments/E06AstRoslyn.cs#L21-L115)
- [docs/plans/replanning-possible-diffs/01-historical-experiments-and-comparability.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/01-historical-experiments-and-comparability.md)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#evidence).

<a id="m-e13b-exact-expression-memory"></a>
## M-E13B-EXACT-EXPRESSION-MEMORY: E13B: an exact memory of expressions with normalization and refusal on the new

**Stage:** normalization, memory, retrieval. **Result:** Partial training/transfer. **Ground:** primary report.

Core writes the normalized left part of an expression and the ready continuation; at reading it uses an exact match of the key. The letter case and spaces may change, but an unknown formula causes a refusal, therefore a successful reproduction of familiar entries is not a derivation of a new rule.

**Measurement:** The original retrieval 30/30 training rows. Later heldout: known 20/20; new completions 0/10; correct refusals 10/10; the checked normalization variants are correct.

**Boundary:** The heldout report counts a refusal as correct behaviour, not as a right completion. Confidence=1 marks an exact match. The primary Markdown results and the source were read; new runtime and an independent generalization to unknown expressions are not claimed.

**Mathematical link:** From the code: M[n(partial)]=completion; lookup(q)=M[n(q)] if the key is present, otherwise a refusal. Normalization defines an equivalence of spellings, not an algebraic derivation; the general link with B09 is that the actual reader must consume the saved memory.

Sources:
- [experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/results/run-2026-05-07-001715.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/results/run-2026-05-07-001715.md)
- [experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/results/heldout-2026-05-07-075333/e13b-heldout-validation.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/results/heldout-2026-05-07-075333/e13b-heldout-validation.md)
- [23.SemanticCompilerAdapter/ExpressionCompletionCore.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/23.SemanticCompilerAdapter/ExpressionCompletionCore.cs#L59-L104)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#memory).

<a id="m-e12-simd-sparse-cost"></a>
## M-E12-SIMD-SPARSE-COST: E12: the same arithmetic is faster only for some of the sizes

**Stage:** pipeline. **Result:** Lower costs. **Ground:** raw and code.

Dense and sparse n-gram tables were compared, as well as ordinary and SIMD multiplication of a matrix by a vector. The total sum of time decreased due to the large matrix case; two smaller sub-experiments became slower, and language quality was not measured.

**Measurement:** Run 2026-05-01-001: total 480.5661 → 275.6392 ms (−42.64%). Sparse 8.5→21.8 ms; SIMD 64×64 68.0→115.6 ms; SIMD 512×64 404.1→138.3 ms, the best speedup≈2.9×.

**Boundary:** These are microbenchmarks, not the time of full training. Floating-point grouping can change the rounding; the result does not prove an unconditional benefit of SIMD or sparse storage. The comment «4–8×» is not confirmed by this raw.

**Mathematical link:** y_i=Σ_j W_ij x_j: SIMD groups the same products into blocks, sparse does not store zero contributions. Equivalence in exact arithmetic does not mean the same time; this is an explanation of the source kernel, not a new way of training weights.

Sources:
- [35.ExperimentsV2/results/E12-MATRIX-OPT/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E12-MATRIX-OPT/results/run-2026-05-01-001.json)
- [35.ExperimentsV2/Experiments/E12MatrixOpt.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E12MatrixOpt.cs)
- [35.ExperimentsV2/Core/SimdMatMul.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Core/SimdMatMul.cs#L17-L52)
- [35.ExperimentsV2/Core/SparseNgramTable.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Core/SparseNgramTable.cs)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#internals).

<a id="m-e48-early-transfer"></a>
## M-E48-EARLY-TRANSFER: E48: an early benefit of pre-training with an equal final

**Stage:** representation, backprop, state. **Result:** Partial training/transfer. **Ground:** raw and code.

A small network Embedding → Linear → ReLU → Linear first learned on former predicates. On part of the new data the preliminary start gave more right transitions, but the final accuracy coincided. This is an early transfer, not a successful LoRA or Transformer.

**Measurement:** After 56 new predicates about 14% →34%; final 30.36% in both variants; warm additionally used 600 former predicates.

**Boundary:** A small panel of predicate transitions; the former backward uses already updated matrices. A saving of new data does not equal a saving of the whole training. passed=false refers to the final.

**Mathematical link:** Theorem 9.5 of the book gives the gradient of a linear output; the derivation of transfer through the dot product requires fixed features and one SGD step. It is not an exact formula of this full network.

Sources:
- [35.ExperimentsV2/results/E48-DOMAIN-BOOTSTRAPPER/results/run-2026-05-01-001.json](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E48-DOMAIN-BOOTSTRAPPER/results/run-2026-05-01-001.json)
- [35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs)
- [35.ExperimentsV2/Core/ProbeNeuralNetwork.cs](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs)
- [docs/plans/replanning-possible-diffs/54-e48-early-learning-and-probe-gradient-boundary.md](https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/54-e48-early-learning-and-probe-gradient-boundary.md)

[The related section of the explanation](SIMPLE-EXPLANATION.ru.md#transfer).
