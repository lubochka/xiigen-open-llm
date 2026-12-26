# A new stage: reconciliation of the done transfers and of the next consumer

Date: 16 November 2026. Window: **5 October to 16 November 2026**.

## What is pinned at M0

The published audit `48cc3e6be916d281e9986294b6752820aad60141`, planning `a987b85bb63ea52b13df733b6ab0609e29892bd0` is continued. Current product slice: [`2636cbf7d100`](https://github.com/lubochka/llm_mvp_core/commit/2636cbf7d100bad9f03274454c85ad93cc861585).

After the previous core publication the GitHub compare shows **3 commits and 61 changed files**. This is the starting inventory, not a finished acceptance of the behaviour.

| Commit | Claimed change to be checked |
|---|---|
| [`b2010765f28b`](https://github.com/lubochka/llm_mvp_core/commit/b2010765f28b2231253703259276e053558eac1f) | Accepted: whole-word comparison in the reader of the source marker of translation quality |
| [`4575e48709dc`](https://github.com/lubochka/llm_mvp_core/commit/4575e48709dc8a708ef3b9469243736028f5705f) | Accepted: the admission to training is decided by the admitting unit itself, and the entry distinguishes three states |
| [`2636cbf7d100`](https://github.com/lubochka/llm_mvp_core/commit/2636cbf7d100bad9f03274454c85ad93cc861585) | Accepted: the accumulated fact of training is not erased by a batch without new lessons |

Unlike the previous continuation, the delta contains product code. Therefore the former orders Q60/source-marker, Q11/A and S1/NEW-16.04 are first compared with the new code and the saved results. A successful narrow transfer is removed from repeated assignment; an unchecked neighbouring path is not declared corrected automatically.

## What we do next

1. **M1:** check these three transfers against the code and the primary saved results; continue the six-week inventory without counting the former commits again.
2. **M2:** check the remaining ordinary writer/reader and lifecycle paths, distinguish a new finding from the known queue. Correct the active small plan and the addressed cards, keeping the work IDs.
3. **M3:** an independent check of the document changes, synchronization of planning and reading of the published results.

The new angle is the meaning of a state transition at the real consumer: which trainer writes it, which ordinary caller delivers it and which reader uses it. The mere presence of a method, a model file or a green class does not replace this link.

## Restriction of the work

The current order is the audit, the correction plan and the improvement of the current cards. Product corrections and new training are not claimed by this checkpoint. Already accepted experiments are reused. Coverage percentages, a bit-for-bit comparison of models and a repeat of the scientific proof are not assigned. A new mandatory smoke is allowed only for a concrete gap that is not closed yet, and on the former minimal set.

Sections of the XIIGEN skills on the architecture of trainable decisions, planning, plan and code review, the transfer of the training signal, QA, test reliability, failure analysis and human communication from the pinned branch were applied. Their general broad test gates do not extend the user's direct restriction to minimal checks.

Machine-readable source slice: [source inventory](evidence/post-fix-source-inventory.json). **M0 is a saved intermediate result; the detailed conclusions are still in progress.**
