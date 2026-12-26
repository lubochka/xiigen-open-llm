# Six weeks: history and the mechanisms already transferred

## Coverage and link with the previous audit

At the original slice `2227b2c99215c0b198101f8387eb216acafa6ce4` the list of **1 251 unique commits** for 5 October — 16 November 2026 was checked. The dates are grouped by `Asia/Jerusalem`; the end limit is the pinned commit of 16 November, 13:37:31 local time. These are six calendar weeks and the current part of 16 November, not a promise that every patch was read.

| Period | Commits |
|---|---:|
| 5–11 October | 82 |
| 12–18 October | 85 |
| 19–25 October | 252 |
| 26 October — 1 November | 285 |
| 2–8 November | 234 |
| 9–15 November | 295 |
| 16 November up to the original slice | 18 |
| **Total** | **1 251** |

The list was obtained page by page from the GitHub commit API with the pinned SHA. For the two added weeks 100 + 67 records and an empty third page were obtained; for the rest, ten pages of 100, then 84 and an empty twelfth. The union has no repeated SHAs. Commits with several parents: 32; 7 of them are in the two added weeks.

The original list of the past audit contains 1 075 SHAs at slice `23a29f0e6162d064a37116336be379e2f4be47cb`. The list file itself was read from the published previous audit and then compared by SHA: **all 1 075 are present**. Now **167** earlier commits and **9** later ones are added: 1 075 + 167 + 9 = 1 251. The nine later ones include five publications of the previous audit, the translator recipient, the Wiki recipient and two merges of the branch. Therefore all nine must not be called new transfers.

Machine-readable sources: [full list of SHAs](evidence/six-week-history.json), [comparison with the past audit](evidence/history-reconciliation.json); [original list of the past audit](../four-week-transfer-review/evidence/history-window.json). The history inventory is complete in the named window. The repeated deep analysis is targeted: the current gaps are considered in the main report; below are shown the early transferred mechanisms and the limits of their saved results. No native runs were performed by this section.

## What the two added weeks change in the picture of transfers

The first of the added weeks mainly contains the delivery of training material, state ownership, restoration and the preparation of the execution of S04. Such changes matter for training to work, but the number of these commits is not the number of skills the model acquired. On 13–18 October the history already shows the ordinary generation of Student, the saved continuation of LoRA, actual training calls and three corrections of the backward pass.

### Three corrections of the backward pass are already in the working code

Commit [a392b6be8f8d](https://github.com/lubochka/llm_mvp_core/commit/a392b6be8f8dec1e2375e2eb4fe21c2f6e8950c6) added three narrow corrections. Their patches were read and compared with the current definitions at `2227b2c…`.

| Mechanism | Current place | What is kept | What the former experiment proves |
|---|---|---|---|
| Backward pass through the embedding table | [Embedding.Forward](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/00.TensorCore/Layers/Embedding.cs#L38-L81) | The output is linked to the weight; repeated token IDs sum the gradients into the table row; a frozen weight gets no gradient. | The full model really receives and applies the embedding gradient. |
| Backward pass through the bias | [Linear.ExpandBias](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/00.TensorCore/Layers/Linear.cs#L63-L100) | The broadcast is linked to the source bias; the contributions of the positions are summed; a frozen bias is kept. | The active component is corrected; in the C50 used the bias is switched off, therefore its full run does not show training of the bias. |
| Derivative of the fractional DPO mask | [DpoTrainer.BackwardLogProbs](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/11.DPO/DpoTrainer.cs#L1494-L1544) | The denominator is the sum of the masks; the contribution of each target is multiplied by its weight. The number of rows is consistent with the forward pass. | The derivative of the legacy weighted-mean profile is corrected. The ordinary exact-v2 with a binary mask is not turned into a new training profile by this experiment. |

According to the saved results of each of the three experiments, the subject correctness of the answers was **0/24 → 0/24**. This is not a ground for rolling back the gradient correction: the useful effect here consists in restoring the mathematically needed update path. But this is also not proof of an acquired translation.

In the [embedding metric-summary](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/embedding-sft8-01/metric-summary.json) after eight updates 55 parameters are available instead of 54; the embedding changed 38 400 coordinates, whereas before the correction it did not change. This fact and the zero quality of the answers do not contradict each other: a weight can be updated while the model does not yet output right answers.

The [Linear report](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/report.md) explicitly keeps the switched-off bias of the full model and separately shows the working gradient of the active component. The [DPO report](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/report.md) explicitly separates the legacy fractional mask from the ordinary exact-v2; all 16 allowed LoRA tensors have changed first moments after the correction. None of these numbers replaces the former 19/24 of the Executor memory: these are different mechanisms and different observations.

**Action for the transfer:** keep all three corrections. Do not create repeated implementations and do not assign a new eight-lesson A/B only to confirm an already published result. When a neighbouring training entry changes, it is enough to check that it really calls the existing corrected path; a new hypothesis about quality will need a separate ground.

### The filtering of contradictory translations is not a new missed transfer either

In [4132bf71c8ab](https://github.com/lubochka/llm_mvp_core/commit/4132bf71c8abae457fd934893c565d638876837e) the compatibility of the source is checked before the number of neighbours is limited. The current definition of [TranslationUnitContracts](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/27.TranslationDomain/TranslationUnitContracts.cs#L350-L377) keeps this order; the current [TranslationMemorySourceLaw](https://github.com/lubochka/llm_mvp_core/blob/2227b2c99215c0b198101f8387eb216acafa6ce4/27.TranslationDomain/TranslationMemorySourceLaw.cs) distinguishes the narrow former rule from the switchable field of English polarity. The registry already counts the later transfers as Q16/P64 and R36/P55. Adding a new card for the same mechanism is not required.

### A continuous LoRA state does not mean the publication of a trained ability

[bc55daea505e](https://github.com/lubochka/llm_mvp_core/commit/bc55daea505e581309e2d1e0c6d72ccef73d25e5) connected the offline runner to the existing DpoTrainer with one reference and a continuous optimizer inside a finite schedule. In the commit's own description the candidates stay private and the product model pointer is not published; the quality of the large run had not been measured then. This is a historical fact about the original transfer, not an assessment of today's readiness of all later paths. It must not be used as sufficient proof that the ordinary current recipient already reads the needed trained state.

## How the requested skills were applied

The current applicable sections were read; the sources are kept with Git blob SHAs in the working cache. The extensive universal requirements for S04 are not turned into a new programme of repeated experiments for this audit.

| Skill / rule | Application in this section |
|---|---|
| `architect-behavior-classifier-SKILL.md`, FAIL-46 and FAIL-57A | The completeness of the history is separated from the depth of code reading; the acceptance of a mechanism is tied to the current definition. |
| `planning-session-startup-SKILL.md`, questions 1–4 | The original slice and the accepted parts are named; the old report serves as a base, not as today's fact of execution. |
| `plan-review-SKILL.md`, checks of paths, repeats and outdated numbers | The SHAs of the previous list are compared literally; already implemented transfers are not assigned again. |
| `generated-code-review-SKILL.md`, layer 5 | Weight update, storage and measured quality are not mixed. |
| `learning-path-audit-SKILL.md` | The backward link between the output of the computation and the weights is checked, not only the presence of the method. |
| `output-readability-gate-SKILL.md` and `human-communication-GLOSSARY.md` | The topic "translation", the LoRA/KNN mechanism, the parameters and the measurements are separated; the number of tensors is not called layers. |
| `task-slice-golden-rule-SKILL.md` | The report is an independent assigned result; there are no recursive reviews for the sake of creating new stages. |
| `AGENTS.md` OP-73 and OP-77 | The assigned audit is brought to a readable conclusion; the old links are rechecked against the current tree. |

This section does not change the product code and does not declare a new native acceptance. It extends the history, keeps the useful proven changes and removes the grounds for transferring them again.
