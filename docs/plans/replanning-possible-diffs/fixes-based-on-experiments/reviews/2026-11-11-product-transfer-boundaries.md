# Addition to the audit of 11 November 2026: selection and admission must be checked together

Core slice `009bf226174441fa0fbf0336e74ad2f2b7174d92`. It refers to [owner109](../109-p53-p55-transfer-plan-2026-10-30.md) and, in a targeted way, to [P54](../../experimets/cards/P54-phrase-composition.md), especially P54.1/P54.3/P54.6. The large P54 card was read in a targeted way, not in full; the old recipe and its history are not rewritten. Native tests/training/.NET were not run. A new independent exhaustive enumeration in Python was performed.

## The verified conflict

`TranslationPhraseCompositionPlanner.cs:108–160` keeps one best path by the maximum number of covered words, then the minimum number of phrase segments and the order of the source keys. `TranslationTrainedUnits.cs:1043–1063,1095–1099` first takes this single path, then checks coverage≥0.85 or spans≥2 and coverage≥0.50. Its scope: EN_RU, ≤8 words, without accepted word mappings (`1122–1143`).

For the input a1…a8 and keys [a1 a2],[a5 a6],[a2 a3 a4 a5 a6 a7] maximum coverage chooses 6/8 in one span and gets a refusal. The available [a1 a2]+[a5 a6] give 4/8 in two spans and pass the gate; the former greedy chose exactly them. For a1…a6 with keys [a1 a2],[a3 a4],[a2 a3 a4 a5] both variants cover 4 words, but minimising spans chooses the single span and again loses the admission of the two. The exhaustive enumeration has 5 non-overlapping variants in each case and does not use the product dynamic programming.

This shows the inconsistency of the optimisation and the current admission. Russian quality, the result of the tokenizer/facade and the final fallback on synthetic inputs are not proven. The next native regression must check exactly these boundaries, not pass off this replay as an execution of the product.

## Repair and check

1. Pin the learned keys/targets, the absence of exact hit/word mappings and the actual normalized inputs; the source of the target is the lessons, gold stays outside the reader.
2. Obtain the native chosen plan and gate for the two counterexamples; keep the current state before the intervention.
3. Reconcile the selection with the current admission: choose the best of the admissible ones or keep enough alternatives until the caller gate. A simple adjustment of the test expected value or a lowering of the threshold does not mend the conflict.
4. Keep the original full session-answer, the former lawful controls and the refusal when there is no admissible variant. Compare the cold restored state without new training.
5. Check with a mutation the return of the former single winner; separately keep the source/assembly/fixture identity and the real outcomes.
6. After the algorithm is chosen, measure its resource delta in matching windows. With a limited length the additional DP states may be small, but this is not a measured percentage.

## Strengthening of related cards according to the mechanism of the error

These are preventive requirements, not a claim that every neighbouring owner is broken.

- P54.1/P54.3/P54.6: keep admissible alternatives until the final sorting; test incomplete coverage and the number of spans together, not only the full 3/3 control.
- P60/P64 and any top-k/cascade cards: a useful candidate filtered out after the selection must not hide a lawful alternative without an explicit contract. A negative winner plus a lawful runner-up on the real caller are needed.
- KNN ties: record separately the order of neighbour selection and the order of voting. A correction of label-vote ties does not close tied distances at the top-k boundary. The default facade k/guards must coincide with the product; component k=1 does not become public proof.
- Cache transfers: constructor/restore/rollback/rejection are different lifetime paths of one owner. A warmed-up same-owner control is needed so that a new empty object does not mask the absence of invalidation.
- Resource transfers: a mutation that cancels the acceleration and keeps the answers must check the resource axis, not be required to turn red on semantic equivalence. State separately what the guard does not sense.

## Resource numbers of P54

Component6reads: 9248 versus 1344 bytes, +588.10%; dense4656 versus 224, +1978.57%; process6reads239488. The ratio 7904/239488≈3.3004% is not a product A/B: the windows and the actually executed branches differ, the process denominator includes the harness. An upper bound5% or a margin of 1.7 pp cannot be obtained from the lower/mixed estimate. This does not cancel the useful local session-result and the accepted restore; a general admission does not follow from one fraction. Archive `artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/claim-boundaries.md` already preserves these limits; owner109 must correspond to them.
