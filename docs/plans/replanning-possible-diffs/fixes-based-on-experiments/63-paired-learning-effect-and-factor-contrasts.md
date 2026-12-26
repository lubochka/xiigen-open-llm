# Compare the training result by the paired difference and by correctly named factors

## A clarification of the linked acceptances of 24.11.2026

The repair of the comparison of identities `a949adb` stays closed. The new audit found neighbouring ways to lose the meaning of an observation: the identifier of a replacement exists by its format but goes beyond the size of its own batch (card 17), and a historical count of errors turns into a mandatory ceiling of quality (card 19). For the future consumers of this measuring instrument, check that an ID belongs to the real set and that the known successful rows are retained by ID; equal sums can hide an exchange of gained/lost. Do not require that a formerly wrong answer stay wrong. This is a clarification of the contract of neighbouring transfers, not a new repair of the helper and not a repeat of CDG. [Sources](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-24-transfer-recovery-audit-4913b4d).


## The current status — the repair of the lesson identity is completed

Checked at `a949adb6f44bae372541009c42be85ed10659e59`: [transfer a949adb](https://github.com/lubochka/llm_mvp_core/commit/a949adb6f44bae372541009c42be85ed10659e59) closes the task below. Before the subtraction the ordered MacroLessons and the lengths of both axes are compared; a mismatch gives FACTOR_CONTRAST_CELL_LESSON_IDENTITY_MISMATCH and zero contrasts. An independent recount of the published TRX: before 0/1, after 1/1, the family 6/6. The positive calculation of 61 lessons is kept. This is a recount of saved results and not a new runtime PASS of the auditor. [The detailed audit](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-24-latest-transfer-delta/02-findings-and-evidence.ru.md).

**A repeated repair and a repeat of CDG are not assigned.** Continue the unfinished transfers in the current queue; when using this helper, pass the identity of the observations together with the values. A comparison of different lessons by position is not allowed even when the length is equal. Always place the current status at the entry of the card, so that a historical task does not compete with the acceptance at the end of the file.

## The history of the task before a949adb — a small repair of the measuring instrument, 24 November 2026

[The fresh audit](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-24-transfer-completion-audit/02-findings-and-evidence.ru.md), code 504c2a6. `PairedLearningEffectSummary.cs` is already implemented; do not create it anew. In BuildCell:876–885 an incomplete lesson is skipped separately in each cell, the actual numbers are kept in MacroLessons. In SummarizeCells:1030–1050 only the lengths of the axis series are checked, then the values are subtracted by position. With A.MacroLessons=[230,232], B.MacroLessons=[231,232] the first difference joins different lessons, although the lengths are equal.

**The addressed repair:** before the contrast, reconcile the equality of the ordered MacroLessons and the agreement of the number of values of both axes with them; return a mismatch as a named refusal. Do not silently intersect the windows and do not change the historical statistics. **A good example:** lessons of the same name with the former positive calculation. **A bad example:** an equal number of points is considered sufficient, and 230 is compared with 231.

**The minimal check:** one model-free case of equal length/different lessons; reuse the existing positive scenario. Train/Forward/Generate0. The saved full 61 points of CDG67 are not refuted by this defect: their raw window 230…290 was independently recounted by the audit without a model; the values of the cells and of the contrasts are confirmed. This is a repair of a reused measuring instrument, not a new scientific experiment and not proof of a new improvement of the learner. The accompanying rule applies to 59/143 and to all paired comparisons: carry the identity of an observation together with its value, do not restore it from the position.


### No. 144. A check of the caption of a ratio

From the original points of CDG67/CDG68 the increase for 10 lessons equals 0.272443, for 60 it is 0.244340. In the table of No. 144 the caption speaks of a ratio to dose 60, but the inverse number 0.90 is given. In the direction named by the caption, 0.272443 / 0.244340 ≈ 1.115. **A good example.** Name the numerator, the denominator and the measure. Recompute the ratio from the values already saved. **A bad example.** Read 0.90 as ten to sixty and change the dose in the product on this ground. [The table of No. 144](../../../../experiments-v2/RP01-MICRO/CDG68/results-01/report.md) · [The analysis of the source curves](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-15-four-week-experiment-pass.md>).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN/METRIC:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Distinguish the scale, the denominator, the trajectory mean, last-pre-update and the final checkpoint; unknown is not 0. The negative witness is an identical outcome at gained/lost or a substitution of the final by the average; the positive one — the same raw give the right row-by-row output. A recount of the kept raw is a separate check of the meter with Train0; it does NOT replace the mandatory updates/training cycle of this card. Do not add new unassigned auxiliary training; a source proof, a scientific launch and a formatter check have different statuses.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-79-followup -->
## A clarification after the later corrections and P03–P05

P05: the increase of the axis B−A=0.00016108155 (+3.7327% relative to the shift of A) is kept as an observation; its smallness relative to the baseline −45.64 does not prove a numerical error. But 0→0 and a wrong retention reader do not allow it to be declared a qualified training gain. The raw length penalty policy is not equal to the DPO penalty: the reference subtraction zeroes the margin at policy=reference. A change of scorer2/4→3/4 on the same weights is not counted as an acquisition. Stability, numerical error and usefulness are separate statements.

The grounds are [79](79-followup-transfers-and-learning-audit-2026-10-27.md), the addressed plan is [80](80-followup-repair-plan-2026-10-27.md). This is a change of the requirements and of the status by the sources read; checks that were not applied are not declared passed. The card's own budgets and historical results are kept.
<!-- END audit-79-followup -->

**Addition on P02, 27 October:** [76/A27-M1–M2](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md) showed one more way to ascribe an effect to a factor by mistake: the final reward margin B/A includes the SFT shift already obtained, and the last returned StepMetrics describes the state before the last DPO update. In any future paired panel keep the phase and each stage's own before. The control: A pre-DPO=0, B pre-DPO=0.0027732193; the increase up to pre-update4 equals 0.0012550415/0.0012739184, and not the full final values. DPO Accuracy=(relative margin>0) is separate from the policy preference and from actual correct. This is a clarification of the interpretation/measuring instrument, not a ground for retraining CDG or introducing a scheduler.

26 October 2026. Source: `b917116b1b85f25df9a9e69a114cae29c336ba6b`. **A plan for supplementing the existing TEST-COLLISION-REPAIR/59 and FIX-SEP/62, without a new FIX-ID.** This documentary work performs no execution, new test launches, training or changes of the product.

The positive ground is experiment **141/CDG65**: the share of correct tokens gives one and the same sign of the difference of the variants at 117 of 121 points of the chosen window; margin does so at 68 of 121. No additional Forward were needed to record correct/total. Experiments **142/CDG66** and **143/CDG67** limit this transfer: margin is also fit for a large observed effect; the metrics give different sizes of the contributions of the name and of the rule. What is transferred is the measurement and its correct interpretation, and not a new schedule, a learner or a universal preference for one metric.

## 1. The measured grounds and the price

| Source | The measured useful property | Limitation |
|---|---|---|
| [141 report](../../../../experiments-v2/RP01-MICRO/CDG65/results-01/report.md), lines 47–85 | The window 290…410, 121 paired points: mean macro fraction Δ(A−B)=+0.0972426280152; 117 positive, 4 negative. Margin: −0.0225773716761; 53 positive, 68 negative. | This is one trajectory and a fixed panel, not 121 independent seeds. The metrics diverge in direction. The swing of the fraction difference, 0.269625, is larger than its mean; the stability of the sign does not give an exact estimate of the size of the effect. |
| [142 report](../../../../experiments-v2/RP01-MICRO/CDG66/results-01/report.md), lines 36–62,111; the source routing is clarified below | Additional Sign lessons: mean macro fraction Δ(B−A)=+0.208049596110; mean margin=+0.355069162826; both signs are positive at 121/121 points. Sign at the end 7/21→19/21. | 135 presentations changed, including 15 inside the window; with 15 common `corrected-second` there are in total 150 correct Sign in B against 15 in A. Abs deteriorated 22/23→11/23. This is a positive control of the measuring instrument and a success of Sign, not a safe common repair policy. |
| [143 report](../../../../experiments-v2/RP01-MICRO/CDG67/results-01/report.md), [source pairs](../../../../experiments-v2/RP01-MICRO/CDG67/host/CollisionRepairNameVersusRuleProbe.cs), lines 527–552 | The window 230…290: both contrasts C−D and B−D are positive by both metrics. | 12 fixed C# answers, 3 per cell. Fraction and margin change the order of the cells; the winner "name or rule" is not established. Sign is in the TRAIN of one arm; the panel as a whole is not an independent holdout. |

The historical 140/141 have 14814 measurement Forward each; the equality of their number confirms the absence of **additional** passes for the sake of fraction, and not the cheapness of the whole original setup. This plan forbids repeating these large runs for the sake of the transfer. The shares are taken from the already computed correct/denominator. The success of a useful axis is recognised together with the regressions; the absence of a growth of the overall accuracy does not erase the benefit of a correct measuring instrument.

The topic of these sources is training on answers about C# code; Abs/Sign/renamings/doubling are tasks and features inside the topic. The transfer of the numeric thresholds to translation, wiki routing, AST-kNN or free generation is not proven.

## 2. What is corrected relative to the former plans

The conclusion of 139 about the large amplitude of the level was an insufficient ground for considering any comparative effect unfit. For the chosen matched points one must analyse the **difference** and not compare the swing of each arm with one final difference. At the same time, 141 does not automatically restore the comparative conclusions 134–138: each old comparison needs compatible pairs, a phase and a window, and not one new good percentage on another panel.

140 keeps a useful narrow effect: the swing of the mean of five margins over 290…410 equals 0.136591/0.317982 instead of 0.249369/0.555212 for the single former pair. But the estimate "200/1080 pairs are needed" from report140 is an extrapolation and not a measured requirement for the set. A low correlation does not prove independence, and the law for the standard error must not be transferred automatically to the swing of dependent trajectories. Do not assign hundreds of new pairs or additional training for the sake of this estimate. The correlations ≈0.116/0.079 named in the report refer to the increments 171…410; do not present them as a calculation over the window 290…410.

The fixed endpoint59 still does not establish stability over time: there is no trajectory in its budget. In this case the conclusion "the stability is not measured" is right. If completed trajectories are already available, their analysis without calling the model is permitted; it is forbidden to demand new training or to throw away the available data because one of the metrics is called margin.

143 has a proven error in the **name of a contrast**, in line 54 of the report and in `CollisionRepairNameVersusRuleProbe.cs:983`: A−B is called the contribution of the rule under a similar name. According to the real matrix this is the contribution of the **name under the Sign rule**. The contribution of the rule under the Sign name is A−C. Do not rewrite the historical source/raw/report: in the new comparator and in the correcting report use the correct semantic coordinates, keeping the reference to the original error.

## 3. Where to transfer the code

| The exact future address | Purpose and boundary |
|---|---|
| `Tests/ExperimentFixes/SupervisedResponseReadout.cs`, owner 62 | Use the already provided correct/total, response mean-logP/NLL and the profile. `ResponseCorrectFraction = correct / (double)total` is computed only at total>0. No second Forward or Generate. |
| `Tests/ExperimentFixes/PairedLearningEffectSummary.cs`, namespace `LlmFromScratch.Tests.ExperimentFixes` | A new pure helper for the analysis of readings that are already recorded. It is located inside the existing Tests project with SDK compile; a separate project/ProjectReference is not needed. It contains no model factory, Trainer, tokenizer, scheduler or access to weights. |
| `Tests/ExperimentFixes/CollisionRepairLearningTests.cs`, owner 59 | Extend the existing `MetricAxesRemainIndependentAndWholeExactRequiresAllTokens` and `CompletedReceiptComparisonDoesNotInvokeModel`; `CompareCompletedReceipts` writes separate conclusions about the given endpoint and about the available trajectory. There is no new Fact/process. |
| `Tests/Fixtures/ExperimentFixes/v1/PairedReadout141143/manifest.json` | A future pointer to the six existing dose-curves with the source commit, the file hash, the exact window, the arm orientation, the ordered pair IDs and the profile. Not a new training set, not a copy of the weights and not newly invented examples. The sources are listed below. |

The connection with real training: [CDG65 source:1344,1371–1408](../../../../experiments-v2/RP01-MICRO/CDG65/host/CollisionRepairDiscreteReadoutProbe.cs) performs the native `Trainer.TrainSupervisedNextTokenStep`, then gets margin and correct/total from the same `SideScore`. The native update is [Trainer.cs:67–117](../../../../04.TrainingLoop/Trainer.cs); the scorer uses the real `LlmModel.Forward`. The error of the layer being corrected is a wrong conclusion about the training result after these updates, and not the absence of a new training algorithm. The production `Trainer`, the DPO loss, LoRA, the optimizer and the learned routing are not changed by this delta.

The planned signatures of the helper:

```csharp
PairedEffectSummary Summarize(
    IReadOnlyList<LearningReadoutPoint> left,
    IReadOnlyList<LearningReadoutPoint> right,
    EffectComparisonSpec spec);
FactorContrastSummary SummarizeCells(
    IReadOnlyList<NamedCellEffect> cells,
    FactorContrastSpec spec);
```

These are future types, not an existing API. `LearningReadoutPoint` contains experiment/run/arm, lesson/phase, the pair ID, correct, denominator, margin, the readout profile and the target-map identity. For historical traces the origin of profile/map is bound to the pinned source/fixture; do not invent digests that are absent from the JSON. `EffectComparisonSpec` sets the left/right arm, the window and the ordered panel **before** the value of the effect is read. `NamedCellEffect` distinguishes the semantic cells from arm A/B.

`phase` is a common section of the experiment set in advance, for example recovery171…410. The field `text`/lesson label describes the intervention and is kept as metadata, it **is not a key of mandatory equality**: in 141, in one matched lesson, one arm can perform `corrected` and the other a filler because of the different grain size of the block. These labels must not be equalised, and such points must not be thrown out. Matching is defined by the same lesson, the common phase and panel/profile/target-map, with an explicit difference of treatment.

## 4. The exact calculation and the mathematical ground

For each pair i and matched point t: `f_i(t)=correct_i(t)/denominator_i(t)`. The panel value is the **macro mean over the assigned pairs**, then `Δ(t)=mean_i f_left,i(t)−mean_i f_right,i(t)`. For margin, the same order of aggregation and a separate column. Do not replace macro with the pooled `Σcorrect/Σdenominator`: the lengths of the answers differ. Do not mix the no-separator historical profile with the SFT/LF profile of 62; its correctness was not measured by these dose-curves.

The output: the number of matched points, the full declared window, missing/duplicate/rejected points, mean/min/max Δ, positive/negative/zero counts, the sign of the mean, the majority sign and the majority fraction. Zero is counted in the common denominator; do not delete inconvenient points, do not change the window and epsilon after looking at the result. The majority fraction is the share of the most frequent **nonzero** sign among all matched points; when positive/negative are equal, write `tie` and do not choose a direction. Show separately the agreement with the sign of the mean: in the general case it does not have to coincide with the majority. These quantities are not a p-value, a confidence interval or a probability of generalization.

For a finite matched series, algebraically:

`Var(left−right) = Var(left) + Var(right) − 2 Cov(left,right)`.

Therefore large fluctuations of both levels can cancel out in the difference. The formula does not require independence and does not prove it. The observations of neighbouring training steps are correlated; do not derive statistical significance or an effective number of independent experiments from the 121 points. A deterministic replay is a separate contract. Neither 97% nor 100% from these sources is assigned as a universal threshold of production admission.

A reading of incompatible arm/pair/phase/profile/maps gives no numeric comparison. If there is no trajectory, the helper returns `trajectory_not_measured` and keeps the valid endpoint indicators. `0/0` does not turn into a zero accuracy. The Restore/retention gold stays set before the intervention, according to 57/62.

## 5. The correct matrix of 143 and its limitations

Here A/B/C/D are **cells**, not two training arms. Each cell holds the mean difference `(Sign-trained arm − Abs-trained arm)`:

| Cell | Name | Rule | Pairs | Fraction effect | Margin effect |
|---|---|---|---|---:|---:|
| A | contains Sign | sign | Sign, Signum, SignOf | +0.200813758191 | +0.463097191899 |
| B | without Sign | sign | Direction, Polarity, Orientation | −0.024794488002 | +0.114492666526 |
| C | contains Sign | doubling | SignDouble, SignTwice, SignScale | +0.082484900777 | −0.136917192428 |
| D | without Sign | doubling | Twice, Doubled, Scaled | −0.068304413128 | −0.188460355248 |

- The name under doubling: C−D = fraction+0.150789313905, margin+0.051543162820.
- The rule under a name without Sign: B−D = fraction+0.043509925126, margin+0.302953021774.
- The name under the Sign rule: A−B = fraction+0.225608246193, margin+0.348604525373.
- The rule under the Sign name: A−C = fraction+0.118328857414, margin+0.600014384327.

The values are rounded from the raw; the exact comparator computes from the unrounded records. These contrasts describe a concrete panel and not an identified universal causal effect of the name/rule. The letters of the names, the tokenization and the lengths differ; there is no independent random distribution of the factors. It is forbidden to reduce the two metrics to one conclusion "the model learns only the name" or "the rule is always more important" and to change tokenizer/kNN/LoRA on this ground.

For a cell, first average the 3 pairs at **each** of the 61 steps; only then compute the signs/the mean over time. `61` macro checkpoints and `183=3×61` pair-checkpoints are different denominators. Do not transfer the stability percentages from the prose of 143 without the corresponding definition. For example, the fraction of cell C has 54 positive and 7 negative macro points; its 122/183 in the report refers to the pooled pair-checkpoints. Both descriptions are admissible only under their own names.

Both main contrasts are positive **on average**, not at every point: C−D has 61+/0− for fraction and 55+/6− for margin; B−D has 57+/4− for fraction and 61+/0− for margin. The opposing points are kept next to the mean gain. The values of cell B are negative by fraction, although its contrast B−D is positive: "better than control D" does not mean an absolute improvement relative to the other training arm.

### The actual participation of Sign in TRAIN

[Source143:1229–1249,1270–1273,1447–1465](../../../../experiments-v2/RP01-MICRO/CDG67/host/CollisionRepairNameVersusRuleProbe.cs) shows: `corrected` chooses Abs or Sign by the factor of the arm, while `corrected-second` already feeds the correct Sign in both arms. In 142, 135 lessons are switched (15 in the window +120 after), but there are in total 150 correct Sign in B and 15 in A. In 143, 75 are switched, in total 90 in B and 15 in A. The common 15 stale-second stay a separate negative intervention and are not subtracted from the number of presentations. Therefore do not transfer the phrase of report142 "A was never trained on Sign" into the plan.

The first divergence is lesson 112 and not 171: the factor also acts inside the window 111…170. The check of the common prefix must cover 1…111. The stale `declaredDeviationsFromCard` in raw140–143 continues to name gap35/23; the current recipe is restored from the experiment-specific fields, the raw labels and the branching of the code, and this declaration is marked as historically wrong. The mapping of the new receipt is corrected, the original files stay unchanged.

## 6. The saved sources and the future checks

All paths below are relative to `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/`; enter these exact values into the future manifest. If a file is absent, do not look for another model and do not launch the producer. Access to the weights is not required for these assertions.

| File | Bytes | SHA256 |
|---|---:|---|
| `CDG65/results-01/A_grain_five_discrete/dose-curve.json` | 356067 | `5f821f528bc1be9d025b9bc268eaa38fe615e62b280929982d9d294bcb67037a` |
| `CDG65/results-01/B_grain_twenty_discrete/dose-curve.json` | 356049 | `ffe925a152dbc50d9ed652a23ec1486aef0cc2db24865fed42180084c3150d18` |
| `CDG66/results-01/A_repair_teaches_abs/dose-curve.json` | 356067 | `5f821f528bc1be9d025b9bc268eaa38fe615e62b280929982d9d294bcb67037a` |
| `CDG66/results-01/B_repair_teaches_sign/dose-curve.json` | 355265 | `b4e3bd4307c9c5f8ec05ee0e69e67ed2e6432f005355475c1e2a46b66184498d` |
| `CDG67/results-01/A_square_repair_teaches_abs/dose-curve.json` | 351756 | `a7374821b869fec24ae3e96850b40ed79ac74295259b98700fb5a67b79590fcb` |
| `CDG67/results-01/B_square_repair_teaches_sign/dose-curve.json` | 351691 | `7d72d7e119b15cc1ff52b7ae188b542db485f26daa2983e82d5d6e87c802e6c8` |

A141 and A142 coincide byte for byte: this is a saved replay, not two independent confirmations. Each file is a JSON array; use `lesson`, `text`, `signFamilyCorrect`, `signFamilyDenominator`, `signFamilyMargins`. The fields `chosenCorrectTokens`/`denominator` refer to the original row and not to the whole panel. In 141/142 the ordered panel is Sign, Signum, Direction, Polarity, SignOf with the denominators `[21,21,23,25,22]`; in 143 it is the order of the rows of the table in §5, the denominators `[21,21,22,23,25,25,20,19,19,19,18,20]`. The names/texts are taken from the pinned source lists and are not invented from the positional JSON. All 121/61 points must be present; missing/duplicate/permuted records are not silently corrected by sorting without a check of the identities.

In the existing metric Fact59, without additional model calls:

1. Recompute141 from the saved traces: the window 290…410 inclusive, 121 matched steps; 117/4 for fraction, 53/68 for margin at the orientation A−B. Keep both columns and do not choose the convenient one.
2. Recompute142: the same window length, the orientation B−A, both 121/121 positive; show together the regression of the original Abs, the 135 switched lessons and the full exposure150/15 correct-Sign, do not call the whole panel a holdout.
3. Recompute143: the window 230…290, 61 macro steps, 12 pairs in the declared order; check the four cell means and the four contrasts above. An assertion on the wrong label A−B must fail before the naming is corrected, and not change the raw.
4. Small synthetic cases in the same Fact: a common wave of the levels cancels out in Δ; swap arms changes the sign; zero/tie and a zero denominator keep their meaning; an absent point does not disappear silently; the majority and the mean sign can differ. A change of target-map/profile forbids joining.
5. `CompletedReceiptComparisonDoesNotInvokeModel` confirms the absence of model factory calls for this helper too. When a time series is absent, `CompareCompletedReceipts` does not launch the scorer for the sake of filling in the report.

The tolerance for raw-derived doubles is an absolute 1e−9; for integer counts and identities, exact equality. This is the tolerance of a repeated computation of saved numbers, not a threshold of usefulness or of an admissible regression. There are no new Facts/discovery/processes. Account separately for the additional filesystem/CPU expense of parsing the JSON; "0Forward" does not mean a zero execution time.

Repair59 keeps **58Forward/10Backward/10updates, 2Rebuild, 2discovery, 5test processes,25case executions**. FIX-SEP62 keeps its own Quality6Forward/0updates, the receipt is reused. The native model tests1–133 are not launched again because of this delta. There is no additional acquisition, trajectory, warmup or repeat of a completed experiment of another owner.

### What to do with failing checks

There is no fresh log of failures; below is a future classification, not a statement about a test that is red now. Replace the assertion "a large swing of the level makes any effect invalid" with a check of the matched Δ. Replace the assertion "margin is always worse than fraction" with the two saved controls 141/142. Correct the wrong contrast label143 by the coordinates. Do not weaken the assertions on token accuracy, on the deterioration of Abs, on the identities, on the native trainer/optimizer/RNG and on the actual call of the domain handler. The impossibility of reading a file is an error of the input evidence, not a failure of training and not a permission to train anew.

## 7. E2E and the handover to the executor

[Plan 20](20-prompt-domain-e2e.md) keeps the real prompt→domain→receiver calls. From a ready receipt one may transfer profile/panel/window, the metric axis and the scope of the measured effect. The field `answer_correct` is still filled in by the real domain answer/Generate; a fraction with a correct prefix does not replace it. The ranking of a C# panel does not establish the correctness of the router or the fitness for another domain. There are no new Q1–Q6 or model calls.

The future executor works in `C:/Projects/llm_mvp_core`, uses the default model of its own session and writes the Russian `report.ru.md` to the path already assigned to 59, `artifacts/fbe/TEST-COLLISION-REPAIR/attempt-0001/`. Read 03,57,59,62 and this document; skills: `architect-behavior-classifier`, `plan-review`, `generated-code-review`, `prompt-patch-authoring`, `output-readability-gate` and `human-communication-GLOSSARY` from `docs/skills`. The assignment of 63 is performed as a clarification of the chosen 59, not as an independent item of a new training queue.

```text
After a direct assignment to implement TEST-COLLISION-REPAIR, introduce this delta
into the common helper and the existing contract/comparison methods of 59. First use
the saved data and receipt62. Do not launch producer141–143, do not change TRAIN,
the weights, the old experiments and the native DPO/SFT objective for the sake of a new report.
Show any useful measured shift together with the opposing changes.
Do not ask a needless question about repeated training when the saved data are fit.
If the user gave STOP or the next ID, comply with it immediately:
do not continue this transfer under the guise of a report, a cleanup or a "useful improvement".
Wait for a real assigned process through its handle and a blocking
wait in the current turn, without a repeated launch, frequent polling and invented work.
```

The commands and filters are exactly those already assigned to 59, including the full FQN `LlmFromScratch.Tests.ExperimentFixes.CollisionRepairLearningTests.MetricAxesRemainIndependentAndWholeExactRequiresAllTokens`. When only the conclusion of a completed experiment is updated, an offline comparison of the existing receipts is enough; a new capture is not assigned. This card defines a future transfer; it is not itself a permission to launch it now.

<a id="dose144-boundary"></a>
## 8. Addition on 144: a useful effect of a dose does not define a common scheduler

**Clarification F15 of 26 November 2026.** The primary `experiment144.singleFactor` together with `doseSchedule` and `thirdLimitation` defines a replacement inside a fixed set of **60 repair lessons**: **Sign 0→10, Abs 60→50**, with 290 SFT updates in each arm. The ten Sign were not added on top of the former dose of Abs. The contradictory `declaredDeviationsFromCard[3]` about the interval **35/23** is kept as historical metadata; it does not define this transfer. Do not rewrite the raw and do not launch the experiment again. The improvement of Sign does not cancel the deterioration of the Magnitude mean gold rank in the table below and does not prove the quality of a free answer.

The following were read at slice 75107af930a: [report CDG68](../../../../experiments-v2/RP01-MICRO/CDG68/results-01/report.md) and [the raw](../../../../experiments-v2/RP01-MICRO/CDG68/results-01/n63c-probe.json). Raw:45664 bytes, SHA256 `180eefc4539f6d0fc8e1fbcf5183304708034c14be58ef1676a1db6a85bf705b`. There is no new FIX-ID: this is an addition to the existing measuring instrument 59/63. The code and the former results were not changed now, model calls were not performed.

| The final indicator | A | B | Interpretation |
|---|---:|---:|---|
| Sign, correct tokens |14/21|20/21|+42.86% relative to A, +28.57 p.p.; a useful result |
| Magnitude, correct tokens |6/29|10/29|+66.67%; a useful result |
| Abs, correct tokens |22/23|22/23|Preserved |
| Magnitude, mean rank of gold, less is better |42.13793103448276|54.62068965517241|A deterioration of 29.62%, it must not be hidden by the growth of the number of correct |
| SFT allocations |1812727224704B|1812557200544B|A decrease of 0.00938%; not peak RAM and not disk |
| SFT updates |290|290|There is no saving in the number of steps |
| SFT wall time |10227799.0991ms|12659206.9289ms|An observed growth of 23.77%; the causal share of the change of the algorithm is not established |
| DPO wall time |13956.7726ms|34235.3584ms|An observed growth of 145.30%; a comparison under an outside load |

The total budget of the raw: acquisition60SFT + arm580SFT +2DPO;18614 scoring Forward. The current analysis only reads this evidence. The report describes a total time of 385 minutes with an outside load: do not turn it into a clean CPU benchmark or into proof of the absence of a time regression.

Both time deltas are shown together with the gain and are not called CPU-time. The exclusion of CPU according to 69 is not used to hide the wall time; the decision HOLD already follows from the deterioration of the gold rank. For DPO, the same initial numerical state/update does not make the different observed times a causal effect of the later SFT dose.

The measuring instrument must keep at the same time the correct fraction, the gold rank, the NLL and the margin with the stated orientation. Their divergence is mathematically possible: a correction of several positions to rank1 does not exclude a large deterioration of the ranks of the others. Therefore the average rank is not computed from the share of correct and is not discarded after an inconvenient sign is found. Under the new [criterion 69](69-transfer-admission-and-priority-2026-10-27.md) a general transfer of the dose policy is not admitted: there is an opposing regression of more than 5%, besides the limitations of the causal conclusion.

The comparison of reports 143/144 also does not prove that a reduction of the overall training by a factor of 6 is safe: both arms of 144 performed the same 290updates, what changed was the content of a part of the lessons. The report itself records the competing dose of Abs, one seed, one pair in the adjudication, 61 dependent points and a common state of the optimizer. These are not 61 independent repeats. In the table of report144 the row "the ratio to dose 60" is ambiguous: 0.90 is `.244340/.272443`, that is effect 60/effect 10; effect 10/effect 60≈1.115. The caption of a future conclusion must explicitly contain the numerator and the denominator.

**The addressed delta of the future test 59, without new model calls:** in `MetricAxesRemainIndependentAndWholeExactRequiresAllTokens` add this completed receipt as a counterexample to "accuracy grew ⇒ the other indicators are safe". Check the original counts, the direction of the rank, the formulas relative/p.p., 290=290 and the two explicitly named fractions. There is no fresh log of a failure; if an old expectation declares the scheduler ready on the basis of Sign alone, it is this expectation that is corrected and not the raw or gold. `CompareCompletedReceipts` does not call the trainer when a field is absent: it sets NOT_MEASURED.

This is not a new experimental programme without training: source144 contains a real training section. The future unit only protects the correct reading of its result within the already assigned 59/63. A new experiment searching for doses 1…5, a new scheduler and a repeat of producer144 are not assigned here. E2E20 gets a limited metric receipt, and not a new routing policy or a universal training parameter.

> Note of 24 November 2026 (executor): the small repair of the transfer of the lesson identity
> is performed in the helper of the paired comparison (`Tests/ExperimentFixes/PairedLearningEffectSummary.cs`).
> Done: before the contrast is computed, a reconciliation was added of the ordered lesson numbers
> of the two cells and of the match of the number of values of EACH axis with the number of lessons of its own cell;
> on a mismatch a named refusal is returned,
> `FACTOR_CONTRAST_CELL_LESSON_IDENTITY_MISMATCH`, under the same contract as the former
> `FACTOR_CONTRAST_UNKNOWN_CELL` and `FACTOR_CONTRAST_CELL_LENGTH_MISMATCH`. The silent
> intersection of the windows is closed. One model-free negative case was added to the existing check
> "the measurement axes are independent, and a full answer requires all tokens"
> (lessons 230 and 232 against 231 and 232 with equal lengths 2/2); no new check was
> created, the positive scenario was reused and not duplicated.
> The numbers obtained: before the edit the helper returned on this input the refusal `NONE` and one
> computed contrast (the run failed 1 of 1); after the edit, the named refusal and 0
> contrasts (passed 1 of 1 on a forcibly rebuilt assembly, 0 build
> errors); the whole family of checks of this file passed 6 of 6; the former positive
> calculation is preserved bit for bit: the analysis of experiment 143 still gives 61 macro steps and
> the contrast "the name under the doubling rule" 0.15078931390406797 by the share of correct tokens and
> 0.05154316282011772 by the preference margin.
> What this is NOT: training, forward and backward passes, optimizer
> updates and generation are zero; the historical statistics of experiments 141, 142, 143 and
> 144 were not changed and not recomputed; the saved 61 points of experiment 143 are neither refuted
> nor confirmed anew by this repair; these runs do not establish a threshold of admission
> into the product. This is a repair of a reused measuring instrument and not
> a new scientific experiment. Evidence: `artifacts/fbe/LESSON-IDENTITY/attempt-0001/`.
